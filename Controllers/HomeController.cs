using KULSHI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using System.Diagnostics;

namespace KULSHI.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public HomeController(AppDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _db.Categories
                .Include(c => c.Products)
                    .ThenInclude(p => p.Variants)
                .ToListAsync();

            var bannerImages = await _db.ProductImages
                .Select(p => p.ImageUrl)
                .ToListAsync();

            var trendingProducts = await _db.OrderItems
                .Include(o => o.ProductVariant)
                    .ThenInclude(v => v.Product)
                        .ThenInclude(p => p.Variants)
                            .ThenInclude(v => v.Images)
                .GroupBy(o => o.ProductVariant.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    TotalSold = g.Sum(x => x.Quantity)
                })
                .OrderByDescending(x => x.TotalSold)
                .Take(6)
                .ToListAsync();

            var productIds = trendingProducts.Select(x => x.ProductId).ToList();

            var products = await _db.Products
                .Include(p => p.Variants)
                    .ThenInclude(v => v.Images)
                .Where(p => productIds.Contains(p.Id))
                .ToListAsync();

            ViewBag.BannerImages = bannerImages;
            ViewBag.TrendingProducts = products;

            if (User.Identity.IsAuthenticated)
            {
                var userId = _userManager.GetUserId(User);

                var userOrders = await _db.Orders
                    .Where(o => o.UserId == userId)
                    .OrderByDescending(o => o.OrderDate)
                    .ToListAsync();

                ViewBag.UserOrders = userOrders;
            }

            return View(categories);
        }


        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendComplaint(Complaint model)
        {
            var userId = _userManager.GetUserId(User);

            Console.WriteLine("OrderId: " + model.OrderId);
            Console.WriteLine("Message: " + model.Message);

            var order = await _db.Orders
                .FirstOrDefaultAsync(o => o.Id == model.OrderId && o.UserId == userId);

            if (order == null)
            {
                Console.WriteLine("ORDER NOT FOUND");
                return RedirectToAction("Index");
            }

            model.UserId = userId;
            model.CreatedAt = DateTime.Now;

            _db.Complaints.Add(model);
            await _db.SaveChangesAsync();

            Console.WriteLine("Complaint Saved!");

            TempData["Success"] = "Complaint sent successfully.";
            return RedirectToAction("Index");
        }

        public IActionResult About()
        {
            return View();
        }

        public IActionResult Complaints()
        {
            var complaints = _db.Complaints
                .Include(c => c.User)
                .OrderByDescending(c => c.CreatedAt)
                .ToList();

            return View(complaints);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}