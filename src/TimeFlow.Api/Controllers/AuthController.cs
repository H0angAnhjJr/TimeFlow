using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TimeFlow.Api.Models;
using TimeFlow.Api.Services;
using TimeFlow.Core.Interfaces;
using TimeFlow.Data;
using TimeFlow.Data.Services;

namespace TimeFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly TokenService _tokenService;
    private readonly RefreshTokenService _refreshTokens;
    private readonly IAuditService _audit;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        TokenService tokenService,
        RefreshTokenService refreshTokens,
        IAuditService audit)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
        _refreshTokens = refreshTokens;
        _audit = audit;
    }

    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null) return Unauthorized(new { message = "Email hoặc mật khẩu không đúng" });

        var check = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!check.Succeeded)
        {
            if (check.IsLockedOut) return Unauthorized(new { message = "Tài khoản bị khoá, thử lại sau 15 phút" });
            return Unauthorized(new { message = "Email hoặc mật khẩu không đúng" });
        }

        var (token, expiresAt) = await _tokenService.CreateTokenAsync(user);
        var refresh = await _refreshTokens.IssueAsync(user.Id);
        var roles = await _userManager.GetRolesAsync(user);
        await _audit.LogAsync("ApiLogin", "User", user.Id);

        return Ok(new LoginResponse(token, refresh.Token, expiresAt, user.Email ?? "", user.FullName ?? "", roles));
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<LoginResponse>> Refresh(RefreshRequest request)
    {
        var stored = await _refreshTokens.FindActiveAsync(request.RefreshToken);
        if (stored == null) return Unauthorized(new { message = "Refresh token không hợp lệ hoặc đã hết hạn" });

        var user = await _userManager.FindByIdAsync(stored.UserId);
        if (user == null) return Unauthorized(new { message = "Không tìm thấy người dùng" });

        await _refreshTokens.RevokeAsync(stored.Token);
        var (token, expiresAt) = await _tokenService.CreateTokenAsync(user);
        var newRefresh = await _refreshTokens.IssueAsync(user.Id);
        var roles = await _userManager.GetRolesAsync(user);

        return Ok(new LoginResponse(token, newRefresh.Token, expiresAt, user.Email ?? "", user.FullName ?? "", roles));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshRequest request)
    {
        await _refreshTokens.RevokeAsync(request.RefreshToken);
        return NoContent();
    }
}
