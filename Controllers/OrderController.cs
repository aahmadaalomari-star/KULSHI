using KULSHI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static NuGet.Packaging.PackagingConstants;

namespace KULSHI.Controllers
{
    public class OrderController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public OrderController(AppDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        [Authorize]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "User");

            var orders = await _context.Orders
                .Where(o => o.UserId == user.Id)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.ProductVariant)
                        .ThenInclude(v => v.Product)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }
        public async Task<IActionResult> Details(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "User");

            var orderQuery = _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.ProductVariant)
                        .ThenInclude(v => v.Product)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.ProductVariant)
                        .ThenInclude(v => v.Images)
                .Include(o => o.Governorate)
                .Include(o => o.Area)
                .Where(o => o.Id == id);

            if (!User.IsInRole("Admin") && !User.IsInRole("Orders_Manager"))
            {
                orderQuery = orderQuery.Where(o => o.UserId == user.Id);
            }

            var order = await orderQuery.FirstOrDefaultAsync();

            if (order == null)
                return NotFound();

            return View(order);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Orders_Manager")]
        public async Task<IActionResult> UpdateStatus(int id, Order.OrderStatus status)
        {
            var order = await _context.Orders.FindAsync(id);

            if (order == null)
                return NotFound();

            order.Status = status;

            await _context.SaveChangesAsync();

            return RedirectToAction("AdminOrders");
        }
        [Authorize(Roles = "Admin,Orders_Manager")]
        public async Task<IActionResult> AdminOrders(int? orderId)
        {
            var orders = _context.Orders
                .Include(o => o.User)
                .Include(o => o.Area)
                .Include(o => o.Governorate)
                .AsQueryable();

            if (orderId.HasValue && orderId > 0)
            {
                orders = orders.Where(o => o.Id == orderId.Value);
            }

            var result = await orders
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(result);
        }


    }
}