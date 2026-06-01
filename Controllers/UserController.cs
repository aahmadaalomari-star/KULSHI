using KULSHI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KULSHI.Controllers
{
    public class UserController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly AppDbContext _context;
        public UserController(UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            RoleManager<IdentityRole> roleManager, AppDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _context = context;
        }
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index()
        {
            var data = await _userManager.Users.ToListAsync();
            return View(data);
        }
        public IActionResult AccessDenied()
        {
            return View();
        }
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(Vw_Login_Account model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.User_Email);
            if (user == null)
            {
                ModelState.AddModelError("", "Invalid login attempt."); 
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user.UserName, 
                model.Password,
                isPersistent: true,
                lockoutOnFailure: true
            );

            if (!result.Succeeded)
            {
                if (result.IsLockedOut)
                {
                    ModelState.AddModelError("", "User account is locked.");
                }
                else if (result.IsNotAllowed)
                {
                    ModelState.AddModelError("", "User is not allowed to sign in.");
                }
                else
                {
                    ModelState.AddModelError("", "Invalid login attempt.");
                }
                return View(model);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(Vw_User_Account model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);

            }
            var cleanUsername = model.User_Name.Trim().Replace(" ", "_");   
            var cleanUserEmail = model.User_Email.Replace(" ", "");
            var cleanPhoneNumber = model.PhoneNumber.Replace(" ", "");
            var info_user = new IdentityUser
            {             
                UserName = cleanUsername,
                Email = cleanUserEmail,
                PhoneNumber = cleanPhoneNumber

            };
            var result = await _userManager.CreateAsync(info_user, model.Password);
            if (result.Succeeded)
            {
                await _signInManager.SignInAsync(info_user, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }
            foreach (var err in result.Errors)
            {
                ModelState.AddModelError("", err.Description);
            }
            return View(model);
        }
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult CreateRole()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateRole(RoleCreateVM modle)
        {
            if (!ModelState.IsValid)
                return View(modle);
            var role_name = modle.Role_Name?.Trim();
            if (string.IsNullOrWhiteSpace(role_name))
            {
                ModelState.AddModelError("Role_Name", "Role name cannot be White Space.");
                return View(modle);
            }
            var roleExist = await _roleManager.RoleExistsAsync(role_name);
            if (roleExist)
            {
                ModelState.AddModelError("Role_Name", "Role already exists.");
                return View(modle);
            }
            var result = await _roleManager.CreateAsync(new IdentityRole(role_name));
            if (result.Succeeded)
            {
                TempData["Success"] = "Role created successfully.";
                return RedirectToAction("CreateRole");
            }
            return View();
        }
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ManageRole(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
                return NotFound();
            var model = new UserRoleVM()
            {
                UserId = user.Id,
                UserEmail = user.Email
            };
            var roles = await _roleManager.Roles.ToListAsync();
            foreach (var i in roles)
            {
                model.Roles.Add(new RoleCheckboxVM
                {
                    RoleName = i.Name,
                    IsSelected = await _userManager.IsInRoleAsync(user, i.Name)
                });
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ManageRole(UserRoleVM model)
        {
            var user = await _userManager.FindByIdAsync(model.UserId);
            if (user == null)
                return NotFound();
            var userRoles = await _userManager.GetRolesAsync(user);
            foreach (var role in model.Roles)
            {
                if (role.IsSelected && !userRoles.Contains(role.RoleName))
                {
                    await _userManager.AddToRoleAsync(user, role.RoleName);
                }
                else if (!role.IsSelected && userRoles.Contains(role.RoleName))
                {
                    await _userManager.RemoveFromRoleAsync(user, role.RoleName);
                }
            }
            TempData["Success"] = "User roles updated successfully.";
            return RedirectToAction("index");
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (!User.Identity.IsAuthenticated)
                return RedirectToAction("Login");

            var user = await _userManager.GetUserAsync(User);

            var orders = await _context.Orders
                .Where(o => o.UserId == user.Id)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var cartCount = await _context.CartItems
                .Where(c => c.UserId == user.Id)
                .SumAsync(c => (int?)c.Quantity) ?? 0;

            ViewBag.OrdersCount = orders.Count;
            ViewBag.CartCount = cartCount;
            ViewBag.TotalSpent = orders.Sum(o => o.TotalAmount);
            ViewBag.LastOrder = orders.FirstOrDefault();

            return View(user);
        }
        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login");

            var model = new EditProfileVM
            {
                UserName = user.UserName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber
            };

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(EditProfileVM model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login");

            var cleanUsername = model.UserName
                ?.Trim()
                .Replace(" ", "_");

            var cleanEmail = model.Email
                ?.Trim()
                .Replace(" ", "");

            var cleanPhone = model.PhoneNumber
                ?.Trim()
                .Replace(" ", "");

            var existingEmail = await _userManager.FindByEmailAsync(cleanEmail);
            if (existingEmail != null && existingEmail.Id != user.Id)
            {
                ModelState.AddModelError("Email", "This email is already in use.");
                return View(model);
            }

            var existingUsername = await _userManager.FindByNameAsync(cleanUsername);
            if (existingUsername != null && existingUsername.Id != user.Id)
            {
                ModelState.AddModelError("UserName", "This username is already taken.");
                return View(model);
            }

            user.UserName = cleanUsername;
            user.Email = cleanEmail;
            user.PhoneNumber = cleanPhone;

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                TempData["Success"] = "Profile updated successfully 🔥";
                return RedirectToAction("Profile");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(model);
        }
    }
}
