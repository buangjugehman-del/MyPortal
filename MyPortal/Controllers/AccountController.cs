
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using MyPortal.Services;
using MyPortal.ViewModels;
using System.Security.Claims;

namespace MyPortal.Controllers
{
    public class AccountController : Controller
    {
        private const string PendingEmailKey = "PendingLoginEmail";
        private const string PendingSecurityStampKey = "PendingLoginSecurityStamp";
        private const string PendingReturnUrlKey = "PendingLoginReturnUrl";

        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly EmailSender _emailSender;
        private readonly EmailPinService _pinService;

        public AccountController(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            EmailSender emailSender,
            EmailPinService pinService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailSender = emailSender;
            _pinService = pinService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginViewModel());
        }

        // STEP 1: Validate email and password, then send or reuse PIN.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            if (!ModelState.IsValid)
                return View(model);

            var email = model.Email.Trim();

            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
            {
                ModelState.AddModelError(
                    "",
                    "Invalid email or password.");

                return View(model);
            }

            if (user.LockoutEnd.HasValue &&
                user.LockoutEnd > DateTimeOffset.UtcNow)
            {
                ModelState.AddModelError(
                    "",
                    "Your account is temporarily locked. Please try again later.");

                return View(model);
            }

            // Validate password without signing the user in.
            var passwordResult =
                await _signInManager.CheckPasswordSignInAsync(
                    user,
                    model.Password,
                    lockoutOnFailure: true);

            if (passwordResult.IsLockedOut)
            {
                ModelState.AddModelError(
                    "",
                    "Your account is temporarily locked. Please try again later.");

                return View(model);
            }

            if (!passwordResult.Succeeded)
            {
                ModelState.AddModelError(
                    "",
                    "Invalid email or password.");

                return View(model);
            }

            if (string.IsNullOrWhiteSpace(user.Email))
            {
                ModelState.AddModelError(
                    "",
                    "Your account does not have a valid email address.");

                return View(model);
            }

            // If a valid PIN already exists, reuse it.
            // Do not generate another PIN or show a cooldown error.
            if (_pinService.HasActivePin(user.Email))
            {
                await PreparePendingLogin(user, returnUrl);

                return RedirectToAction(nameof(VerifyPin));
            }

            // Generate a new PIN if no active PIN exists.
            if (!_pinService.TryGeneratePin(
                user.Email,
                out var pin,
                out var retryAfter))
            {
                ViewBag.PinCooldownSeconds = retryAfter;
                ViewBag.HasPendingPin = false;

                ModelState.AddModelError(
                    "",
                    $"Please wait {retryAfter} seconds before requesting another PIN.");

                return View(model);
            }

            try
            {
                await _emailSender.SendEmailAsync(
                    user.Email,
                    "Your MyPortal Login PIN",
                    $"""
                    <h2>MyPortal Login Verification</h2>
                    <p>Your verification PIN is:</p>
                    <h1>{pin}</h1>
                    <p>This PIN expires in 5 minutes.</p>
                    <p>If you did not request this PIN, please ignore this email.</p>
                    """);

                await PreparePendingLogin(user, returnUrl);

                return RedirectToAction(nameof(VerifyPin));
            }
            catch
            {
                _pinService.RemovePin(user.Email);
                ClearPendingLogin();

                ModelState.AddModelError(
                    "",
                    "Unable to send your verification PIN. Please try again later.");

                return View(model);
            }
        }

        // Store the successful password verification in Session.
        private async Task PreparePendingLogin(
            IdentityUser user,
            string? returnUrl)
        {
            HttpContext.Session.SetString(
                PendingEmailKey,
                user.Email!);

            HttpContext.Session.SetString(
                PendingSecurityStampKey,
                await _userManager.GetSecurityStampAsync(user));

            if (!string.IsNullOrEmpty(returnUrl) &&
                Url.IsLocalUrl(returnUrl))
            {
                HttpContext.Session.SetString(
                    PendingReturnUrlKey,
                    returnUrl);
            }
            else
            {
                HttpContext.Session.Remove(PendingReturnUrlKey);
            }
        }

        // Display PIN verification page.
        [HttpGet]
        public IActionResult VerifyPin()
        {
            var email = HttpContext.Session.GetString(PendingEmailKey);

            if (string.IsNullOrWhiteSpace(email))
                return RedirectToAction(nameof(Login));

            // Check that the PIN has not expired.
            if (!_pinService.HasActivePin(email))
            {
                ClearPendingLogin();

                TempData["ErrorMessage"] =
                    "Your verification PIN has expired. Please sign in again.";

                return RedirectToAction(nameof(Login));
            }

            return View(new EmailPinViewModel
            {
                Email = email
            });
        }

        // STEP 2: Verify PIN, then sign in.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyPin(
            EmailPinViewModel model)
        {
            var pendingEmail =
                HttpContext.Session.GetString(PendingEmailKey);

            var originalSecurityStamp =
                HttpContext.Session.GetString(PendingSecurityStampKey);

            if (string.IsNullOrWhiteSpace(pendingEmail) ||
                string.IsNullOrWhiteSpace(originalSecurityStamp))
            {
                ClearPendingLogin();

                TempData["ErrorMessage"] =
                    "Your login session has expired. Please sign in again.";

                return RedirectToAction(nameof(Login));
            }

            if (!string.Equals(
                pendingEmail,
                model.Email?.Trim(),
                StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(
                    "",
                    "Invalid login verification request.");

                return View(model);
            }

            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(pendingEmail);

            if (user == null)
            {
                _pinService.RemovePin(pendingEmail);
                ClearPendingLogin();

                return RedirectToAction(nameof(Login));
            }

            if (user.LockoutEnd.HasValue &&
                user.LockoutEnd > DateTimeOffset.UtcNow)
            {
                _pinService.RemovePin(pendingEmail);
                ClearPendingLogin();

                TempData["ErrorMessage"] =
                    "Your account is temporarily locked. Please try again later.";

                return RedirectToAction(nameof(Login));
            }

            // Check whether account credentials have changed.
            var currentSecurityStamp =
                await _userManager.GetSecurityStampAsync(user);

            if (!string.Equals(
                originalSecurityStamp,
                currentSecurityStamp,
                StringComparison.Ordinal))
            {
                _pinService.RemovePin(pendingEmail);
                ClearPendingLogin();

                TempData["ErrorMessage"] =
                    "Your account credentials have changed. Please sign in again.";

                return RedirectToAction(nameof(Login));
            }

            if (!_pinService.VerifyPin(user.Email!, model.Pin))
            {
                ModelState.AddModelError(
                    "",
                    "Invalid or expired PIN.");

                return View(model);
            }

            _pinService.RemovePin(user.Email!);

            // Confirm email after successful PIN verification.
            if (!user.EmailConfirmed)
            {
                var confirmationToken =
                    await _userManager.GenerateEmailConfirmationTokenAsync(user);

                var confirmResult =
                    await _userManager.ConfirmEmailAsync(
                        user,
                        confirmationToken);

                if (!confirmResult.Succeeded)
                {
                    ClearPendingLogin();

                    ModelState.AddModelError(
                        "",
                        "Unable to confirm your email. Please try again.");

                    return View(model);
                }
            }

            var savedReturnUrl =
                HttpContext.Session.GetString(PendingReturnUrlKey);

            ClearPendingLogin();

            await _signInManager.SignInAsync(
                user,
                isPersistent: false);

            if (!string.IsNullOrEmpty(savedReturnUrl) &&
                Url.IsLocalUrl(savedReturnUrl))
            {
                return Redirect(savedReturnUrl);
            }

            var roles = await _userManager.GetRolesAsync(user);

            if (roles.Contains("Admin"))
                return RedirectToAction("Index", "Admin");

            if (roles.Contains("Registrar"))
                return RedirectToAction("Index", "Registrar");

            if (roles.Contains("Instructor"))
                return RedirectToAction("Index", "Instructor");

            if (roles.Contains("Student"))
                return RedirectToAction("Index", "Student");

            await _signInManager.SignOutAsync();

            return RedirectToAction(nameof(AccessDenied));
        }

        private void ClearPendingLogin()
        {
            HttpContext.Session.Remove(PendingEmailKey);
            HttpContext.Session.Remove(PendingSecurityStampKey);
            HttpContext.Session.Remove(PendingReturnUrlKey);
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
                user,
                model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(
                user,
                "Student");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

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

            TempData["SuccessMessage"] =
                "Registration successful. You can now sign in using your email and password.";

            return RedirectToAction(nameof(Login));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
