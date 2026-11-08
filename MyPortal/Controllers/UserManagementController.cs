
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MyPortal.ViewModels;
using System.Security.Claims;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UserManagementController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;

        public UserManagementController(
            UserManager<IdentityUser> userManager)
        {
            _userManager = userManager;
        }

        // Display all registered users
        public async Task<IActionResult> Index()
        {
            var users = _userManager.Users.ToList();

            var userList = new List<MyPortal.ViewModels.UserManagementViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                userList.Add(new UserManagementViewModel
                {
                    Id = user.Id,
                    Email = user.Email ?? "",
                    Roles = string.Join(", ", roles),
                    IsActive = !user.LockoutEnd.HasValue ||
                               user.LockoutEnd <= DateTimeOffset.UtcNow
                });
            }

            return View(userList);
        }

        // Display Add User form
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // Process new user account
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserViewModel model)
        {
            string[] allowedRoles =
            {
                "Registrar",
                "Instructor",
                "Student"
            };

            if (!allowedRoles.Contains(model.Role))
            {
                ModelState.AddModelError("Role", "Invalid user role.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = new IdentityUser
            {
                UserName = model.Email,
                Email = model.Email,
                EmailConfirmed = false
            };

            var result = await _userManager.CreateAsync(
                user,
                model.Password
            );

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(
                user,
                model.Role
            );

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                return View(model);
            }

            var nameResult = await _userManager.AddClaimAsync(
                user,
                new Claim(ClaimTypes.Name, model.FullName)
            );

            if (!nameResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in nameResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                return View(model);
            }

            TempData["SuccessMessage"] =
                "User account created successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}