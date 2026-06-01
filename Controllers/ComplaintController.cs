using KULSHI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KULSHI.Controllers
{
    [Authorize(Roles = "Admin,Orders_Manager")]
    public class ComplaintController : Controller
    {
        private readonly AppDbContext _db;

        public ComplaintController(AppDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var complaints = await _db.Complaints
                .Include(c => c.User)
                .Include(c => c.Order)
                .OrderBy(c => c.CreatedAt)                
                .ToListAsync();

            return View(complaints);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var complaint = await _db.Complaints.FindAsync(id);

            if (complaint != null)
            {
                _db.Complaints.Remove(complaint);
                await _db.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}