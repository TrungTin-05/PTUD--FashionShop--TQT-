using FashionShop___TQT.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace FashionShop___TQT.Controllers
{
    public class AuthController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            ILogger<AuthController> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated ?? false)
            {
                var currentUser = await _userManager.GetUserAsync(User);

                if (currentUser != null)
                {
                    var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");

                    if (isAdmin)
                    {
                        return RedirectToAction("Index", "Admin");
                    }
                }

                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string emailOrPhone, string password, bool rememberMe, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (string.IsNullOrWhiteSpace(emailOrPhone) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(string.Empty, "Email/Số điện thoại và mật khẩu không được để trống");
                return View();
            }

            try
            {
                var user = await _userManager.FindByEmailAsync(emailOrPhone);

                if (user == null)
                {
                    user = await _userManager.Users
                        .FirstOrDefaultAsync(u => u.PhoneNumber == emailOrPhone);
                }

                if (user == null)
                {
                    ModelState.AddModelError(string.Empty, "Email/Số điện thoại hoặc mật khẩu không chính xác");
                    return View();
                }

                var username = user.UserName ?? user.Email ?? emailOrPhone;

                var result = await _signInManager.PasswordSignInAsync(
                    username,
                    password,
                    rememberMe,
                    lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    _logger.LogInformation("Người dùng {0} đã đăng nhập thành công", username);

                    var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");

                    if (isAdmin)
                    {
                        _logger.LogInformation("Tài khoản {0} là Admin. Chuyển đến Admin Dashboard.", username);
                        return RedirectToAction("Index", "Admin");
                    }

                    return RedirectToLocal(returnUrl);
                }

                if (result.IsLockedOut)
                {
                    _logger.LogWarning("Tài khoản người dùng {0} đã bị khóa", username);
                    ModelState.AddModelError(string.Empty, "Tài khoản của bạn đã bị khóa. Vui lòng thử lại sau");
                    return View();
                }

                ModelState.AddModelError(string.Empty, "Email/Số điện thoại hoặc mật khẩu không chính xác");
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng nhập");
                ModelState.AddModelError(string.Empty, "Lỗi xảy ra khi đăng nhập. Vui lòng thử lại");
                return View();
            }
        }

        [HttpGet]
        public async Task<IActionResult> Register(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated ?? false)
            {
                var currentUser = await _userManager.GetUserAsync(User);

                if (currentUser != null)
                {
                    var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");

                    if (isAdmin)
                    {
                        return RedirectToAction("Index", "Admin");
                    }
                }

                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string fullName, string email, string phoneNumber, string password, string confirmPassword, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (string.IsNullOrWhiteSpace(fullName))
            {
                ModelState.AddModelError(nameof(fullName), "Họ và tên không được để trống");
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError(nameof(email), "Email không được để trống");
            }
            else if (!IsValidEmail(email))
            {
                ModelState.AddModelError(nameof(email), "Email không hợp lệ");
            }

            if (string.IsNullOrWhiteSpace(phoneNumber))
            {
                ModelState.AddModelError(nameof(phoneNumber), "Số điện thoại không được để trống");
            }
            else if (!IsValidPhoneNumber(phoneNumber))
            {
                ModelState.AddModelError(nameof(phoneNumber), "Số điện thoại không hợp lệ (phải có ít nhất 10 chữ số)");
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(nameof(password), "Mật khẩu không được để trống");
            }
            else if (password.Length < 6)
            {
                ModelState.AddModelError(nameof(password), "Mật khẩu phải có ít nhất 6 ký tự");
            }

            if (password != confirmPassword)
            {
                ModelState.AddModelError(nameof(confirmPassword), "Mật khẩu không khớp");
            }

            if (!ModelState.IsValid)
            {
                return View();
            }

            try
            {
                var existingEmail = await _userManager.FindByEmailAsync(email);

                if (existingEmail != null)
                {
                    ModelState.AddModelError(nameof(email), "Email này đã được sử dụng");
                    return View();
                }

                var existingPhone = await _userManager.Users
                    .FirstOrDefaultAsync(u => u.PhoneNumber == phoneNumber);

                if (existingPhone != null)
                {
                    ModelState.AddModelError(nameof(phoneNumber), "Số điện thoại này đã được sử dụng");
                    return View();
                }

                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    PhoneNumber = phoneNumber,
                    FullName = fullName
                };

                var result = await _userManager.CreateAsync(user, password);

                if (result.Succeeded)
                {
                    _logger.LogInformation("Người dùng mới {0} đã đăng ký thành công", email);
                    await _signInManager.SignInAsync(user, isPersistent: false);
                    return RedirectToLocal(returnUrl);
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đăng ký");
                ModelState.AddModelError(string.Empty, "Lỗi xảy ra khi đăng ký. Vui lòng thử lại");
                return View();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation("Người dùng đã đăng xuất");
            return RedirectToAction("Index", "Home");
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                email = email?.Trim() ?? "";

                if (string.IsNullOrWhiteSpace(email))
                    return false;

                if (!email.Contains("@"))
                    return false;

                if (!email.Contains("."))
                    return false;

                if (email.Count(c => c == '@') != 1)
                    return false;

                var parts = email.Split('@');

                if (parts.Length != 2)
                    return false;

                var username = parts[0];
                var domain = parts[1];

                if (username.Length < 2)
                    return false;

                if (!domain.Contains("."))
                    return false;

                var domainParts = domain.Split('.');

                if (domainParts.Length < 2)
                    return false;

                string tld = domainParts[domainParts.Length - 1];

                if (tld.Length < 2)
                    return false;

                if (domain.StartsWith(".") || domain.EndsWith("."))
                    return false;

                if (email.Contains(" "))
                    return false;

                if (!Regex.IsMatch(domain, @"^[a-zA-Z0-9.-]+$"))
                    return false;

                var addr = new System.Net.Mail.MailAddress(email);

                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        private bool IsValidPhoneNumber(string phoneNumber)
        {
            var digitsOnly = Regex.Replace(phoneNumber, @"\D", "");
            return digitsOnly.Length >= 10;
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }
    }
}