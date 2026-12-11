
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPortal.Data;
using MyPortal.Models;
using MyPortal.Services;
using MyPortal.ViewModels;
using System.Security.Claims;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UserManagementController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly PostgreSqlDbContext _context;
        private readonly EmailSender _emailSender;
        private readonly EmailPinService _pinService;

        private readonly string[] _allowedRoles =
        {
            "Registrar",
            "Instructor",
            "Student"
        };

        public UserManagementController(
            UserManager<IdentityUser> userManager,
            PostgreSqlDbContext context,
            EmailSender emailSender,
            EmailPinService pinService)
        {
            _userManager = userManager;
            _context = context;
            _emailSender = emailSender;
            _pinService = pinService;
        }

        // Display all registered users
        public async Task<IActionResult> Index()
        {
            var users = await _userManager.Users.ToListAsync();

            var userList = new List<UserManagementViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                userList.Add(new UserManagementViewModel
                {
                    Id = user.Id,
                    Email = user.Email ?? "",
                    Roles = string.Join(", ", roles),
                    Role = roles.FirstOrDefault() ?? "",

                    IsActive = !user.LockoutEnabled ||
                               !user.LockoutEnd.HasValue ||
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
            if (!_allowedRoles.Contains(model.Role))
            {
                ModelState.AddModelError(
                    "Role",
                    "Invalid user role.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var email = model.Email.Trim();

            var actorUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(actorUserId))
                return Forbid();

            var user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = false
            };

            var result = await _userManager.CreateAsync(
                user,
                model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            // Assign the selected role.
            var roleResult = await _userManager.AddToRoleAsync(
                user,
                model.Role);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            // Save the user's full name.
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

            // Generate an email verification PIN.
            if (!_pinService.TryGeneratePin(
                email,
                out var pin,
                out var retryAfter))
            {
                await _userManager.DeleteAsync(user);

                ModelState.AddModelError(
                    "",
                    $"Unable to generate a verification PIN. Please wait {retryAfter} seconds and try again.");

                return View(model);
            }

            try
            {
                // Generate a link to the registration verification page.
                var verificationUrl = Url.Action(
                    "VerifyRegistrationPin",
                    "Account",
                    new { email = email },
                    Request.Scheme);

                await _emailSender.SendEmailAsync(
                    email,
                    "Verify Your MyPortal Account",
                    $"""
                    <div style="font-family: Arial, sans-serif; line-height: 1.6;">
                        <h2>Welcome to MyPortal!</h2>

                        <p>
                            An administrator has created a MyPortal
                            account for you.
                        </p>

                        <p>
                            Your email verification PIN is:
                        </p>

                        <h1 style="color: #D98245; letter-spacing: 5px;">
                            {pin}
                        </h1>

                        <p>
                            This PIN expires in 5 minutes.
                        </p>

                        <p>
                            Open the verification page using the link below:
                        </p>

                        <p>
                            <a href="{verificationUrl}"
                               style="background-color: #D98245;
                                      color: white;
                                      padding: 12px 20px;
                                      text-decoration: none;
                                      border-radius: 6px;
                                      display: inline-block;">
                                Verify Email
                            </a>
                        </p>

                        <p>
                            After verifying your email, you can sign in
                            using the password provided by your administrator.
                        </p>

                        <p>
                            If you were not expecting this account,
                            please contact your administrator.
                        </p>
                    </div>
                    """);

                await SaveAuditLog(
                    actorUserId,
                    "Create",
                    "UserAccount",
                    user.Id,
                    $"Created a {model.Role} account and sent an email verification PIN."
                );

                TempData["SuccessMessage"] =
                    $"User account created successfully. An email verification PIN was sent to {email}.";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                _pinService.RemovePin(email);

                // Remove the account if the verification email
                // could not be delivered. The Admin can try again.
                await _userManager.DeleteAsync(user);

                await SaveAuditLog(
                    actorUserId,
                    "CreateFailed",
                    "UserAccount",
                    user.Id,
                    $"Account creation was rolled back because the verification email could not be sent to {email}."
                );

                TempData["ErrorMessage"] =
                    "The verification email could not be sent. The account was not created. Please check the email settings and try again.";

                return RedirectToAction(nameof(Index));
            }
        }

        // Change an existing user's role
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(string id, string role)
        {
            if (!_allowedRoles.Contains(role))
            {
                TempData["ErrorMessage"] = "Invalid user role.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
                return NotFound();

            var currentUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(currentUserId))
                return Forbid();

            var currentRoles = await _userManager.GetRolesAsync(user);

            if (currentRoles.Contains("Admin"))
            {
                TempData["ErrorMessage"] =
                    "Administrator roles cannot be changed here.";

                return RedirectToAction(nameof(Index));
            }

            if (currentRoles.Count == 1 && currentRoles.Contains(role))
            {
                TempData["ErrorMessage"] =
                    "The user already has this role.";

                return RedirectToAction(nameof(Index));
            }

            var previousRoles = string.Join(", ", currentRoles);

            var removeResult = await _userManager.RemoveFromRolesAsync(
                user,
                currentRoles);

            if (!removeResult.Succeeded)
            {
                TempData["ErrorMessage"] =
                    "Unable to update the user's existing role.";

                return RedirectToAction(nameof(Index));
            }

            var addResult = await _userManager.AddToRoleAsync(user, role);

            if (!addResult.Succeeded)
            {
                if (currentRoles.Any())
                {
                    await _userManager.AddToRolesAsync(
                        user,
                        currentRoles);
                }

                TempData["ErrorMessage"] =
                    "Unable to assign the selected role.";

                return RedirectToAction(nameof(Index));
            }

            await SaveAuditLog(
                currentUserId,
                "Update",
                "UserAccount",
                user.Id,
                $"Changed user role from {previousRoles} to {role}."
            );

            TempData["SuccessMessage"] =
                "User role updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Deactivate an account
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
                return NotFound();

            var currentUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(currentUserId))
                return Forbid();

            if (user.Id == currentUserId)
            {
                TempData["ErrorMessage"] =
                    "You cannot deactivate your own account.";

                return RedirectToAction(nameof(Index));
            }

            await _userManager.SetLockoutEnabledAsync(user, true);

            var result = await _userManager.SetLockoutEndDateAsync(
                user,
                DateTimeOffset.MaxValue);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] =
                    "Unable to deactivate the account.";

                return RedirectToAction(nameof(Index));
            }

            await SaveAuditLog(
                currentUserId,
                "Deactivate",
                "UserAccount",
                user.Id,
                "Deactivated a user account."
            );

            TempData["SuccessMessage"] =
                "User account deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Activate an account
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
                return NotFound();

            var currentUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(currentUserId))
                return Forbid();

            var wasInactive = user.LockoutEnabled &&
                              user.LockoutEnd.HasValue &&
                              user.LockoutEnd > DateTimeOffset.UtcNow;

            var result = await _userManager.SetLockoutEndDateAsync(
                user,
                null);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] =
                    "Unable to activate the account.";

                return RedirectToAction(nameof(Index));
            }

            if (wasInactive)
            {
                await SaveAuditLog(
                    currentUserId,
                    "Update",
                    "UserAccount",
                    user.Id,
                    "Activated a user account."
                );
            }

            TempData["SuccessMessage"] =
                "User account activated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Save an audit log record
        private async Task SaveAuditLog(
            string actorUserId,
            string action,
            string entityType,
            string entityId,
            string changeMetadata)
        {
            var auditLog = new AuditLog
            {
                ActorUserId = actorUserId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Timestamp = DateTime.UtcNow,
                ChangeMetadata = changeMetadata
            };

            _context.AuditLogs.Add(auditLog);

            await _context.SaveChangesAsync();
        }
    }
}
