
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MyPortal.Services;
using MyPortal.ViewModels;
using System.Security.Claims;

namespace MyPortal.Controllers
{
    public class AccountController : Controller
    {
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

        // ==========================================
        // LOGIN
        // ==========================================

        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginViewModel());
        }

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

            // Check password and preserve Identity lockout protection.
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

            // Unverified accounts cannot log in.
            if (!user.EmailConfirmed)
            {
                ModelState.AddModelError(
                    "",
                    "Your email address has not been verified. Please verify your email before signing in.");

                return View(model);
            }

            // Sign in directly. No PIN is required during login.
            await _signInManager.SignInAsync(
                user,
                model.RememberMe);

            // Respect a valid local return URL.
            if (!string.IsNullOrEmpty(returnUrl) &&
                Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            // Redirect according to the user's role.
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

        // ==========================================
        // PUBLIC STUDENT REGISTRATION
        // ==========================================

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

            var email = model.Email.Trim();

            var user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = false
            };

            // Create account.
            var result = await _userManager.CreateAsync(
                user,
                model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        "",
                        error.Description);
                }

                return View(model);
            }

            // Assign the Student role.
            var roleResult = await _userManager.AddToRoleAsync(
                user,
                "Student");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(
                        "",
                        error.Description);
                }

                return View(model);
            }

            // Save the user's full name.
            var nameResult = await _userManager.AddClaimAsync(
                user,
                new Claim(ClaimTypes.Name, model.FullName.Trim()));

            if (!nameResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in nameResult.Errors)
                {
                    ModelState.AddModelError(
                        "",
                        error.Description);
                }

                return View(model);
            }

            // Generate registration verification PIN.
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
                await _emailSender.SendEmailAsync(
                    email,
                    "Verify Your MyPortal Account",
                    $"""
                    <div style="font-family: Arial, sans-serif;">
                        <h2>Welcome to MyPortal!</h2>

                        <p>Thank you for creating your account.</p>

                        <p>
                            Please enter the following PIN to verify
                            your email address:
                        </p>

                        <h1 style="color: #D98245; letter-spacing: 5px;">
                            {pin}
                        </h1>

                        <p>This PIN expires in 5 minutes.</p>

                        <p>
                            If you did not create this account,
                            you can ignore this email.
                        </p>
                    </div>
                    """);

                TempData["SuccessMessage"] =
                    "Your account was created! Please check your email for the verification PIN.";

                // Automatically open the verification page.
                return RedirectToAction(
                    nameof(VerifyRegistrationPin),
                    new { email });
            }
            catch
            {
                _pinService.RemovePin(email);

                // Remove the unverified account if email delivery fails.
                await _userManager.DeleteAsync(user);

                ModelState.AddModelError(
                    "",
                    "Your verification email could not be sent. Please check your email address and try registering again.");

                return View(model);
            }
        }

        // ==========================================
        // REGISTRATION EMAIL VERIFICATION
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> VerifyRegistrationPin(
            string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return RedirectToAction(nameof(Login));

            email = email.Trim();

            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
                return RedirectToAction(nameof(Register));

            if (user.EmailConfirmed)
            {
                TempData["SuccessMessage"] =
                    "Your email is already verified. You can now sign in.";

                return RedirectToAction(nameof(Login));
            }

            if (!_pinService.HasActivePin(email))
            {
                TempData["ErrorMessage"] =
                    "Your verification PIN has expired. Please request a new PIN from the administrator.";

                return RedirectToAction(nameof(Login));
            }

            return View("VerifyPin", new EmailPinViewModel
            {
                Email = email
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyRegistrationPin(
            EmailPinViewModel model)
        {
            if (!ModelState.IsValid)
                return View("VerifyPin", model);

            var email = model.Email.Trim();

            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
            {
                ModelState.AddModelError(
                    "",
                    "Account not found.");

                return View("VerifyPin", model);
            }

            if (user.EmailConfirmed)
            {
                TempData["SuccessMessage"] =
                    "Your email is already verified. You can now sign in.";

                return RedirectToAction(nameof(Login));
            }

            // Verify the registration PIN.
            if (!_pinService.VerifyPin(email, model.Pin))
            {
                ModelState.AddModelError(
                    "",
                    "Invalid or expired verification PIN.");

                return View("VerifyPin", model);
            }

            // Confirm the email using ASP.NET Identity.
            var confirmationToken =
                await _userManager.GenerateEmailConfirmationTokenAsync(user);

            var confirmResult =
                await _userManager.ConfirmEmailAsync(
                    user,
                    confirmationToken);

            if (!confirmResult.Succeeded)
            {
                _pinService.RemovePin(email);

                ModelState.AddModelError(
                    "",
                    "Unable to verify your email. Please contact the administrator.");

                return View("VerifyPin", model);
            }

            _pinService.RemovePin(email);

            TempData["SuccessMessage"] =
                "Your email has been successfully verified! You can now sign in using your email and password.";

            // Do not automatically sign the user in.
            return RedirectToAction(nameof(Login));
        }

        // ==========================================
        // LOGOUT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction(nameof(Login));
        }

        // ==========================================
        // ACCESS DENIED
        // ==========================================

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
