using KULSHI.Models;
using KULSHI.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KULSHI.Controllers
{
    
        [Authorize(Roles = "Admin,Product_Manager")]
    public class ProductController : Controller
    {
        private readonly AppDbContext _context;

        public ProductController(AppDbContext context)
        {
            _context = context;
        }


        public async Task<IActionResult> Index(string search, int? categoryId)
        {
            var products = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Variants)
                    .ThenInclude(v => v.Images)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                products = products.Where(p =>
                    p.Name.Contains(search) ||
                    p.Description.Contains(search));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                products = products.Where(p => p.CategoryId == categoryId.Value);
            }

            ViewBag.Categories = await _context.Categories.ToListAsync();
            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;

            return View(await products.ToListAsync());
        }


        public IActionResult Create()
        {
            ViewBag.Categories = _context.Categories.ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = _context.Categories.ToList();
                return View(model);
            }

            _context.Products.Add(model);
            await _context.SaveChangesAsync();

            return RedirectToAction("AddVariant", new { productId = model.Id });
        }


        public IActionResult AddVariant(int productId)
        {
            ViewBag.ProductId = productId;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVariant(ProductVariant model, List<IFormFile>? images)
        {
            var product = await _context.Products.FindAsync(model.ProductId);

            if (product == null)
                return NotFound();

            var exists = _context.ProductVariants.Any(v =>
                v.ProductId == model.ProductId &&
                v.Color == model.Color &&
                v.Size == model.Size);

            if (exists)
            {
                ModelState.AddModelError("", "This variant already exists.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ProductId = model.ProductId;
                ViewBag.ProductName = product.Name;
                return View(model);
            }

            _context.ProductVariants.Add(model);
            await _context.SaveChangesAsync();

            if (images != null && images.Any())
            {
                foreach (var file in images)
                {
                    if (file.Length > 0)
                    {
                        var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
                        var filePath = Path.Combine(
                            Directory.GetCurrentDirectory(),
                            "wwwroot/images",
                            fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        _context.ProductImages.Add(new ProductImage
                        {
                            ImageUrl = "/images/" + fileName,
                            ProductVariantId = model.Id
                        });
                    }
                }

                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Edit", new { id = model.ProductId });
        }


        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products
                .Include(p => p.Variants)
                    .ThenInclude(v => v.Images)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
                return NotFound();

            var vm = new ProductEditVM
            {
                Product = product,
                Variants = product.Variants.ToList()
            };

            ViewBag.Categories = _context.Categories.ToList();

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProductEditVM vm)
        {
            var product = await _context.Products
                .Include(p => p.Variants)
                    .ThenInclude(v => v.Images)
                .FirstOrDefaultAsync(p => p.Id == vm.Product.Id);

            if (product == null)
                return NotFound();

            product.Name = vm.Product.Name;
            product.Description = vm.Product.Description;
            product.CategoryId = vm.Product.CategoryId;

            foreach (var variantVm in vm.Variants)
            {
                var existingVariant = product.Variants
                    .FirstOrDefault(v => v.Id == variantVm.Id);

                if (existingVariant != null)
                {
                    existingVariant.Color = variantVm.Color;
                    existingVariant.Size = variantVm.Size;
                    existingVariant.Price = variantVm.Price;
                    existingVariant.Stock = variantVm.Stock;
                }
            }

            foreach (var variant in product.Variants)
            {
                var files = Request.Form.Files
                    .Where(f => f.Name == $"variantImages_{variant.Id}");

                foreach (var file in files)
                {
                    if (file.Length > 0)
                    {
                        var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
                        var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images", fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        _context.ProductImages.Add(new ProductImage
                        {
                            ImageUrl = "/images/" + fileName,
                            ProductVariantId = variant.Id
                        });
                    }
                }
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }


        [HttpPost]
        public async Task<IActionResult> DeleteImage(int id, int productId)
        {
            var image = await _context.ProductImages.FindAsync(id);

            if (image != null)
            {
                var filePath = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot",
                    image.ImageUrl.TrimStart('/'));

                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);

                _context.ProductImages.Remove(image);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Edit", new { id = productId });
        }
        [HttpPost]
        public async Task<IActionResult> UploadImagesAjax(int variantId, List<IFormFile> images)
        {
            var variant = await _context.ProductVariants
                .Include(v => v.Images)
                .FirstOrDefaultAsync(v => v.Id == variantId);

            if (variant == null)
                return Json(new { success = false });

            int totalImages = variant.Images.Count + images.Count;

            if (totalImages > 10)
                return Json(new { success = false, message = "Maximum 10 images allowed" });

            List<object> uploaded = new();

            foreach (var file in images)
            {
                if (file.Length > 0)
                {
                    var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
                    var filePath = Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "wwwroot/images",
                        fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    var image = new ProductImage
                    {
                        ImageUrl = "/images/" + fileName,
                        ProductVariantId = variantId
                    };

                    _context.ProductImages.Add(image);
                    await _context.SaveChangesAsync();

                    uploaded.Add(new { id = image.Id, url = image.ImageUrl });
                }
            }

            return Json(new { success = true, images = uploaded });
        }
        [HttpPost]
        public async Task<IActionResult> DeleteImageAjax(int id)
        {
            var image = await _context.ProductImages.FindAsync(id);
            if (image == null)
                return Json(new { success = false });

            var filePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                image.ImageUrl.TrimStart('/'));

            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);

            _context.ProductImages.Remove(image);
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products
                .Include(p => p.Variants)
                    .ThenInclude(v => v.Images)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product != null)
            {
                foreach (var variant in product.Variants)
                {
                    foreach (var image in variant.Images)
                    {
                        var filePath = Path.Combine(
                            Directory.GetCurrentDirectory(),
                            "wwwroot",
                            image.ImageUrl.TrimStart('/'));

                        if (System.IO.File.Exists(filePath))
                            System.IO.File.Delete(filePath);
                    }
                }

                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }

            return Ok();
        }
    }
}