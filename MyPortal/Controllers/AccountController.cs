
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MyPortal.ViewModels;
using System.Security.Claims;

namespace MyPortal.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public AccountController(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _signInManager.PasswordSignInAsync(
                model.Email,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                // Preserve the originally requested local page.
                if (!string.IsNullOrEmpty(returnUrl) &&
                    Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                // Identify the logged-in user.
                var user = await _userManager.FindByEmailAsync(
                    model.Email);

                if (user != null)
                {
                    var roles = await _userManager.GetRolesAsync(user);

                    // Redirect according to user role.
                    if (roles.Contains("Admin"))
                        return RedirectToAction("Index", "Admin");

                    if (roles.Contains("Registrar"))
                        return RedirectToAction("Index", "Registrar");

                    if (roles.Contains("Instructor"))
                        return RedirectToAction("Index", "Instructor");

                    if (roles.Contains("Student"))
                        return RedirectToAction("Index", "Student");
                }

                return RedirectToAction("AccessDenied");
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError("",
                    "Account temporarily locked. Please try again later.");
            }
            else
            {
                ModelState.AddModelError("",
                    "Invalid email or password.");
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = new IdentityUser
            {
                UserName = model.Email,
                Email = model.Email,
                EmailConfirmed = false
            };

            var result = await _userManager.CreateAsync(
                user, model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            // Public registration always assigns Student role.
            var roleResult = await _userManager.AddToRoleAsync(
                user, "Student");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            // Save student's full name.
            var nameResult = await _userManager.AddClaimAsync(
                user,
                new Claim(ClaimTypes.Name, model.FullName));

            if (!nameResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in nameResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            return RedirectToAction("Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
