using KULSHI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KULSHI.Controllers
{
    public class CartController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public CartController(AppDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "User");

            var cartItems = await _context.CartItems
                .Include(c => c.ProductVariant)
                    .ThenInclude(v => v.Product)
                .Include(c => c.ProductVariant)
                    .ThenInclude(v => v.Images)
                .Where(c => c.UserId == user.Id)
                .ToListAsync();

            ViewBag.Governorates = await _context.Governorates.ToListAsync();

            return View(cartItems);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(int variantId, int quantity)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "User");

            var variant = await _context.ProductVariants
                .FirstOrDefaultAsync(v => v.Id == variantId);

            if (variant == null)
                return NotFound();

            if (quantity < 1)
                quantity = 1;

            if (quantity > variant.Stock)
                quantity = variant.Stock;

            var existingItem = await _context.CartItems
                .FirstOrDefaultAsync(c =>
                    c.UserId == user.Id &&
                    c.ProductVariantId == variantId);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;

                if (existingItem.Quantity > variant.Stock)
                    existingItem.Quantity = variant.Stock;
            }
            else
            {
                _context.CartItems.Add(new CartItem
                {
                    UserId = user.Id,
                    ProductVariantId = variantId,
                    Quantity = quantity
                });
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Unauthorized();

            var cartItem = await _context.CartItems
                .Include(c => c.ProductVariant)
                .FirstOrDefaultAsync(c =>
                    c.Id == cartItemId &&
                    c.UserId == user.Id);

            if (cartItem == null)
                return NotFound();

            if (quantity < 1)
                quantity = 1;

            if (quantity > cartItem.ProductVariant.Stock)
                quantity = cartItem.ProductVariant.Stock;

            cartItem.Quantity = quantity;

            await _context.SaveChangesAsync();

            var itemTotal = cartItem.ProductVariant.Price * cartItem.Quantity;

            var cartTotal = await _context.CartItems
                .Where(c => c.UserId == user.Id)
                .Include(c => c.ProductVariant)
                .SumAsync(c => c.ProductVariant.Price * c.Quantity);

            return Json(new
            {
                itemTotal,
                cartTotal
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "User");

            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    c.UserId == user.Id);

            if (cartItem == null)
                return NotFound();

            _context.CartItems.Remove(cartItem);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> GetAreas(int governorateId)
        {
            var areas = await _context.Areas
                .Where(a => a.GovernorateId == governorateId)
                .Select(a => new
                {
                    a.Id,
                    a.Name,
                    a.DeliveryFee
                })
                .ToListAsync();

            return Json(areas);
        }

        public async Task<IActionResult> Checkout()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "User");

            var cartItems = await _context.CartItems
                .Include(c => c.ProductVariant)
                    .ThenInclude(v => v.Product)
                .Where(c => c.UserId == user.Id)
                .ToListAsync();

            if (!cartItems.Any())
                return RedirectToAction("Index");

            ViewBag.Governorates = await _context.Governorates.ToListAsync();

            return View(cartItems);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(
            int GovernorateId,
            int AreaId,
            string StreetName,
            string LocationDescription,
            string PaymentMethod)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "User");

            if (PaymentMethod == "PayPal")
            {
                HttpContext.Session.SetInt32("GovernorateId", GovernorateId);
                HttpContext.Session.SetInt32("AreaId", AreaId);
                HttpContext.Session.SetString("StreetName", StreetName);
                HttpContext.Session.SetString("LocationDescription", LocationDescription ?? "");

                return RedirectToAction("Pay", "Payment");
            }

            return await CreateOrder(user.Id, GovernorateId, AreaId, StreetName, LocationDescription, "Cash");
        }

        public async Task<IActionResult> CreateOrder(
            string userId,
            int GovernorateId,
            int AreaId,
            string StreetName,
            string LocationDescription,
            string paymentMethod)
        {
            var cartItems = await _context.CartItems
                .Include(c => c.ProductVariant)
                .Where(c => c.UserId == userId)
                .ToListAsync();

            if (!cartItems.Any())
                return RedirectToAction("Index");

            var area = await _context.Areas
                .FirstOrDefaultAsync(a => a.Id == AreaId && a.GovernorateId == GovernorateId);

            decimal subTotal = cartItems.Sum(c => c.ProductVariant.Price * c.Quantity);
            decimal deliveryFee = area.DeliveryFee;
            decimal total = subTotal + deliveryFee;

            var order = new Order
            {
                UserId = userId,
                GovernorateId = GovernorateId,
                AreaId = AreaId,
                StreetName = StreetName,
                LocationDescription = LocationDescription,
                SubTotal = subTotal,
                DeliveryFee = deliveryFee,
                TotalAmount = total,
                PaymentMethod = paymentMethod,
                PaymentState = Order.PaymentStatus.Paid,
                Status = Order.OrderStatus.Processing
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            foreach (var item in cartItems)
            {
                if (item.ProductVariant.Stock < item.Quantity)
                    throw new Exception("Not enough stock");

                var orderItem = new OrderItem
                {
                    OrderId = order.Id,
                    ProductVariantId = item.ProductVariantId,
                    Quantity = item.Quantity,
                    PriceAtPurchase = item.ProductVariant.Price
                };

                item.ProductVariant.Stock -= item.Quantity;

                _context.OrderItems.Add(orderItem);
            }

            _context.CartItems.RemoveRange(cartItems);

            await _context.SaveChangesAsync();

            return RedirectToAction("Success");
        }

        public IActionResult Success()
        {
            return View();
        }
    }
}