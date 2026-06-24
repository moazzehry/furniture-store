using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using DAL.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using BLL.Services.EmailServices;

namespace E_LapShop.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailService _emailService;

        public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IEmailService emailService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
        }
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(string fullName, string email, string password)
        {
            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName
                };

                var result = await _userManager.CreateAsync(user, password);

                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "تم إنشاء الحساب بنجاح! يرجى تسجيل الدخول الآن";
                    return RedirectToAction("Auth", "Account");
                }

                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);
            }

            return View("Auth");
        }
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Auth()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string email, string password, bool rememberMe = false)
        {
            if (ModelState.IsValid)
            {
                var result = await _signInManager.PasswordSignInAsync(email, password, rememberMe, false);

                if (result.Succeeded)
                {
                    var user = await _userManager.FindByEmailAsync(email);
                    
                    // Check if user is admin
                    if (user != null && await _userManager.IsInRoleAsync(user, "Admin"))
                    {
                        TempData["AdminWelcomeMessage"] = $"مرحباً بك في لوحة التحكم {user?.FullName}! تم تسجيل الدخول بنجاح";
                        return RedirectToAction("Index", "Admin");
                    }
                    else if (user != null)
                    {
                        // Ensure FullName claim exists/updated for UI display
                        var claims = await _userManager.GetClaimsAsync(user);
                        var fullNameClaim = claims.FirstOrDefault(c => c.Type == "FullName");
                        if (fullNameClaim != null)
                        {
                            if (fullNameClaim.Value != (user?.FullName ?? string.Empty))
                                await _userManager.ReplaceClaimAsync(user!, fullNameClaim, new Claim("FullName", user?.FullName ?? string.Empty));
                        }
                        else
                        {
                            await _userManager.AddClaimAsync(user, new Claim("FullName", user?.FullName ?? string.Empty));
                        }
                        TempData["WelcomeMessage"] = $"مرحباً بك {user?.FullName}! تم تسجيل الدخول بنجاح";
                        return RedirectToAction("Index", "Furni");
                    }
                }

                ModelState.AddModelError("", "Invalid login attempt");
            }

            return View("Auth");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Furni");
        }

        // صفحة عرض جميع المستخدمين
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult AllUsers()
        {
            return View();
        }

        // Endpoint للتحقق من جميع المستخدمين في قاعدة البيانات (JSON)
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = _userManager.Users.ToList();
            var usersList = new List<object>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var claims = await _userManager.GetClaimsAsync(user);
                
                usersList.Add(new
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email,
                    UserName = user.UserName,
                    PhoneNumber = user.PhoneNumber,
                    Address = user.Address,
                    EmailConfirmed = user.EmailConfirmed,
                    Roles = roles,
                    Claims = claims.Select(c => new { Type = c.Type, Value = c.Value }).ToList(),
                    CreatedAt = user.ConcurrencyStamp // This is a placeholder, actual creation date isn't stored
                });
            }

            return Json(new
            {
                TotalUsers = users.Count,
                Users = usersList
            });
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Auth");

            var model = new E_LapShop.Models.ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                Address = user.Address
            };

            return View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(E_LapShop.Models.ProfileViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Auth");

            user.FullName = model.FullName ?? user.FullName;
            user.PhoneNumber = model.PhoneNumber;
            user.Address = model.Address;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                // Update or add FullName claim
                var claims = await _userManager.GetClaimsAsync(user);
                var fullNameClaim = claims.FirstOrDefault(c => c.Type == "FullName");
                if (fullNameClaim != null)
                {
                    if (fullNameClaim.Value != (user.FullName ?? string.Empty))
                        await _userManager.ReplaceClaimAsync(user, fullNameClaim, new Claim("FullName", user.FullName ?? string.Empty));
                }
                else
                {
                    await _userManager.AddClaimAsync(user, new Claim("FullName", user.FullName ?? string.Empty));
                }
                // Refresh sign-in so updated claims/values reflect immediately in UI
                await _signInManager.RefreshSignInAsync(user);
                
                TempData["Success"] = "تم تحديث بيانات الحساب بنجاح! ✅";
                return RedirectToAction(nameof(Profile));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
                TempData["Error"] = "حدث خطأ أثناء تحديث البيانات: " + error.Description;
            }

            return View(model);
        }

        // Forgot Password - GET
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // Forgot Password - POST
        [HttpPost]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                TempData["ErrorMessage"] = "يرجى إدخال عنوان البريد الإلكتروني.";
                return View();
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                // Don't reveal that the user does not exist for security reasons
                TempData["SuccessMessage"] = "إذا كان هناك حساب مسجل بهذا البريد الإلكتروني، فسيتم إرسال رابط إعادة تعيين كلمة المرور إليك.";
                return View();
            }

            // Generate password reset token
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            
            // Create reset link
            var resetLink = Url.Action("ResetPassword", "Account", 
                new { token = token, email = email }, Request.Scheme);

            // Send email with reset link
            var emailSent = await _emailService.SendPasswordResetEmailAsync(email, resetLink!);
            
            if (emailSent)
            {
                TempData["SuccessMessage"] = "تم إرسال رابط إعادة تعيين كلمة المرور إلى بريدك الإلكتروني. يرجى التحقق من صندوق الوارد والبريد المزعج.";
            }
            else
            {
                TempData["ErrorMessage"] = "حدث خطأ أثناء إرسال البريد الإلكتروني. يرجى المحاولة مرة أخرى لاحقاً.";
            }

            return View();
        }

        // Reset Password - GET
        [HttpGet]
        public async Task<IActionResult> ResetPassword(string token, string email)
        {
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(email))
            {
                TempData["ErrorMessage"] = "Invalid password reset link.";
                return RedirectToAction("Auth");
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                TempData["ErrorMessage"] = "Invalid password reset link.";
                return RedirectToAction("Auth");
            }

            ViewBag.Token = token;
            ViewBag.Email = email;
            return View();
        }

        // Reset Password - POST
        [HttpPost]
        public async Task<IActionResult> ResetPassword(string token, string email, string password, string confirmPassword)
        {
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(email) || 
                string.IsNullOrEmpty(password) || string.IsNullOrEmpty(confirmPassword))
            {
                TempData["ErrorMessage"] = "All fields are required.";
                ViewBag.Token = token;
                ViewBag.Email = email;
                return View();
            }

            if (password != confirmPassword)
            {
                TempData["ErrorMessage"] = "Passwords do not match.";
                ViewBag.Token = token;
                ViewBag.Email = email;
                return View();
            }

            if (password.Length < 6)
            {
                TempData["ErrorMessage"] = "Password must be at least 6 characters long.";
                ViewBag.Token = token;
                ViewBag.Email = email;
                return View();
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                TempData["ErrorMessage"] = "Invalid password reset link.";
                return RedirectToAction("Auth");
            }

            var result = await _userManager.ResetPasswordAsync(user, token, password);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Your password has been reset successfully. You can now sign in with your new password.";
                return RedirectToAction("Auth");
            }

            foreach (var error in result.Errors)
            {
                TempData["ErrorMessage"] = "Error: " + error.Description;
                break; // Show only the first error
            }

            ViewBag.Token = token;
            ViewBag.Email = email;
            return View();
        }
    }
}
