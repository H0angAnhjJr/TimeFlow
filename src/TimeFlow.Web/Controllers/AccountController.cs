using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TimeFlow.Core.Entities;
using TimeFlow.Core.Interfaces;
using TimeFlow.Data;
using TimeFlow.Data.Services;
using TimeFlow.Web.ViewModels;

namespace TimeFlow.Web.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly IAuditService _audit;
    private readonly IEmailService _email;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        IAuditService audit,
        IEmailService email,
        ILogger<AccountController> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _db = db;
        _audit = audit;
        _email = email;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (_signInManager.IsSignedIn(User))
        {
            var existing = await _userManager.GetUserAsync(User);
            if (existing != null)
                return RedirectToAction("Index", "Dashboard");
            await _signInManager.SignOutAsync();
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            await _audit.LogAsync("Login", "User", model.Email);
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);
            return RedirectToAction("Index", "Dashboard");
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản đã bị khoá do đăng nhập sai nhiều lần. Thử lại sau 15 phút.");
            _logger.LogWarning("Account locked out for {Email}", model.Email);
        }
        else
        {
            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng.");
        }
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (_signInManager.IsSignedIn(User))
            return RedirectToAction("Index", "Dashboard");
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(user, DbInitializer.RoleEmployee);

            var code = $"EMP{DateTime.UtcNow.Ticks % 10000:D4}";
            _db.Employees.Add(new Employee
            {
                UserId = user.Id,
                EmployeeCode = code,
                FullName = model.FullName,
                Position = "Nhân viên",
                DepartmentId = 1,
                ShiftId = 1,
                HireDate = DateTime.UtcNow,
                IsActive = true
            });
            await _db.SaveChangesAsync();
            await _audit.LogAsync("Register", "User", user.Id, $"New user {model.Email}");

            await _signInManager.SignInAsync(user, isPersistent: true);
            return RedirectToAction("Index", "Dashboard");
        }

        foreach (var err in result.Errors)
            ModelState.AddModelError(string.Empty, err.Description);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var email = User.Identity?.Name;
        await _signInManager.SignOutAsync();
        if (!string.IsNullOrEmpty(email))
            await _audit.LogAsync("Logout", "User", email);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user != null)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encoded = Uri.EscapeDataString(token);
            var resetUrl = Url.Action("ResetPassword", "Account",
                new { email = model.Email, token = encoded }, Request.Scheme);

            var body = $@"<p>Xin chào,</p>
<p>Bạn vừa yêu cầu đặt lại mật khẩu TimeFlow. Nhấn vào liên kết bên dưới để tạo mật khẩu mới:</p>
<p><a href=""{resetUrl}"">Đặt lại mật khẩu</a></p>
<p>Nếu không phải bạn yêu cầu, vui lòng bỏ qua email này.</p>
<p>— TimeFlow</p>";

            await _email.SendAsync(model.Email, "Đặt lại mật khẩu TimeFlow", body);
            await _audit.LogAsync("PasswordResetRequested", "User", model.Email);
        }

        TempData["Message"] = "Nếu email tồn tại, chúng tôi đã gửi hướng dẫn đặt lại mật khẩu.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? email, string? token)
    {
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
            return RedirectToAction(nameof(Login));
        return View(new ResetPasswordViewModel { Email = email, Token = token });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            TempData["Message"] = "Đã đặt lại mật khẩu thành công.";
            return RedirectToAction(nameof(Login));
        }

        var result = await _userManager.ResetPasswordAsync(user, model.Token, model.Password);
        if (result.Succeeded)
        {
            await _audit.LogAsync("PasswordReset", "User", user.Id);
            TempData["Message"] = "Đã đặt lại mật khẩu. Vui lòng đăng nhập.";
            return RedirectToAction(nameof(Login));
        }

        foreach (var err in result.Errors)
            ModelState.AddModelError(string.Empty, err.Description);
        return View(model);
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();
}
