using Library_Management_System.Models.VM.Admin;
using Library_Management_System.Models.VM.ApplicationUser;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Library_Management_System.Controllers
{
    [Authorize(Roles = "Admin")]
    [AutoValidateAntiforgeryToken]
    public class AdminController : Controller
    {
        private readonly IAdminService _adminService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        public AdminController(IAdminService adminService, UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            this._userManager = userManager;
            this._signInManager = signInManager;
            this._adminService = adminService;
        }
        private string CurrentUserId =>
                   User.FindFirstValue(ClaimTypes.NameIdentifier)!
                   ?? throw new UnauthorizedAccessException();

        //sign in functions 
        [AllowAnonymous, HttpGet]
        public IActionResult SingIn() => View();
        [AllowAnonymous, HttpPost]
        public async Task<IActionResult> SingIn(LoginVM model)
        {
            if (!ModelState.IsValid) return View(model);
            var admin = await _userManager.FindByEmailAsync(model.Email);

            if (admin == null || admin.IsDeleted || !await _userManager.IsInRoleAsync(admin, "Admin"))
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(model);
            }
            var result = await _signInManager.PasswordSignInAsync(admin, model.Password, model.RememberMe, lockoutOnFailure: true);
            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "This account is locked. Try again later.");
                return View(model);
            }
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Invalid Login");
                return View(model);
            }
            return RedirectToAction(nameof(Index));
        }

        //admin controller 
        public async Task<IActionResult> Index()
        {
            var result = await _adminService.GetAllAsync();
            return View(result.Data ?? new List<DisplayAdminVM>());
        }    
        [HttpGet]
        public IActionResult Create() => View();
        [HttpPost]
        public async Task<IActionResult> Create (RegisterVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _adminService.CreateAsync(model);
            if(!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error!);
                return View(model);
            }
            TempData["Success"] = "Admin created successfully.";
            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> Edit(string id )
        {
            var result = await _adminService.GetByIdAsync(id);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error!);
                return NotFound();
            }
            return View(new EditUserVM
            {
                Id = result.Data!.Id,
                Name = result.Data.Name,
                Email = result.Data.Email,
                Phone = result.Data.Phone
            });
        }
        [HttpPost]
        public async Task<IActionResult> Update( EditUserVM model)
        {
            if (!ModelState.IsValid) return View(nameof(Edit),model);

            var result = await _adminService.UpdateAsync( model);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error!);
                return View(nameof(Edit), model);
            }
            TempData["Success"] = "Admin updated successfully.";
            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            var result = await _adminService.DeleteAsync(id, CurrentUserId);

            if (result.Success) TempData["Success"] = "Admin deleted successfully.";
            else TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> GetById(string id)
        {
            var result = await _adminService.GetByIdAsync(id);
            if (!result.Success) return NotFound(); 
            return View(result.Data);
        }

    }
}
