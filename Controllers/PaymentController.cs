using KULSHI.Models;
using KULSHI.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KULSHI.Controllers
{
    public class PaymentController : Controller
    {
        private readonly PayPalService _payPalService;
        private readonly AppDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public PaymentController(
            PayPalService payPalService,
            AppDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _payPalService = payPalService;
            _context = context;
            _userManager = userManager;
        }

   
        public async Task<IActionResult> Pay()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "User");

            var cartItems = await _context.CartItems
                .Include(c => c.ProductVariant)
                .Where(c => c.UserId == user.Id)
                .ToListAsync();

            if (!cartItems.Any())
                return RedirectToAction("Index", "Cart");

            decimal subTotal = cartItems.Sum(c => c.ProductVariant.Price * c.Quantity);

            int areaId = HttpContext.Session.GetInt32("AreaId") ?? 0;

            var area = await _context.Areas.FirstOrDefaultAsync(a => a.Id == areaId);

            if (area == null)
                return RedirectToAction("Index", "Cart");

            decimal total = subTotal + area.DeliveryFee;

            var approvalUrl = await _payPalService.CreateOrder(total);

            return Redirect(approvalUrl);
        }


        public async Task<IActionResult> Success(string token)
        {
            await _payPalService.CaptureOrder(token);

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "User");

            int govId = HttpContext.Session.GetInt32("GovernorateId") ?? 0;
            int areaId = HttpContext.Session.GetInt32("AreaId") ?? 0;

            string street = HttpContext.Session.GetString("StreetName") ?? "";
            string desc = HttpContext.Session.GetString("LocationDescription") ?? "";

            var cartItems = await _context.CartItems
                .Include(c => c.ProductVariant)
                .Where(c => c.UserId == user.Id)
                .ToListAsync();

            if (!cartItems.Any())
                return RedirectToAction("Index", "Cart");

            decimal subTotal = cartItems.Sum(c => c.ProductVariant.Price * c.Quantity);

            var area = await _context.Areas.FirstAsync(a => a.Id == areaId);

            decimal deliveryFee = area.DeliveryFee;

            var order = new Order
            {
                UserId = user.Id,
                GovernorateId = govId,
                AreaId = areaId,
                StreetName = street,
                LocationDescription = desc,
                SubTotal = subTotal,
                DeliveryFee = deliveryFee,
                TotalAmount = subTotal + deliveryFee,
                PaymentMethod = "PayPal",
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

            HttpContext.Session.Remove("GovernorateId");
            HttpContext.Session.Remove("AreaId");
            HttpContext.Session.Remove("StreetName");
            HttpContext.Session.Remove("LocationDescription");

            return RedirectToAction("Success", "Cart");
        }

        public IActionResult Cancel()
        {
            return Content("Payment Cancelled ❌");
        }
    }
}