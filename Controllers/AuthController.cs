using FlowerShop.Api.Data;
using FlowerShop.Api.Dtos;
using FlowerShop.Api.Models;
using FlowerShop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Controllers;

/// <summary>Chỉ chủ shop đăng nhập (bằng số điện thoại). Không có đăng ký trên web.</summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController(AppDbContext db, TokenService tokens) : ControllerBase
{
    public const int MaxFailedLogins = 5;

    public static readonly TimeSpan LockoutTime = TimeSpan.FromMinutes(15);

    // PasswordHasher của ASP.NET Core: PBKDF2-HMAC-SHA512, muối ngẫu nhiên cho từng mật khẩu, hash có đánh số phiên bản.
    private static readonly PasswordHasher<User> Hasher = new();

    // Hash giả để đăng nhập bằng số không tồn tại cũng tốn thời gian kiểm tra như số có thật.
    private static readonly string DummyHash = Hasher.HashPassword(new User(), "dummy-password-1");

    /// <summary>POST /api/auth/login — sai 5 lần liên tiếp thì khóa 15 phút; mỗi IP còn bị giới hạn số lần thử.</summary>
    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var phone = ShopRules.NormalizePhone(request.Phone);
        var user = phone is null ? null : await db.Users.FirstOrDefaultAsync(u => u.Phone == phone);
        var now = DateTime.UtcNow;

        if (user?.LockedUntil > now)
            return Locked(user.LockedUntil.Value - now);

        var result = Hasher.VerifyHashedPassword(user ?? new User(), user?.PasswordHash ?? DummyHash, request.Password);
        if (user is null || result == PasswordVerificationResult.Failed)
        {
            if (user is not null)
            {
                user.FailedLogins++;
                if (user.FailedLogins >= MaxFailedLogins)
                {
                    user.FailedLogins = 0;
                    user.LockedUntil = now + LockoutTime;
                }

                await db.SaveChangesAsync();
                if (user.LockedUntil > now)
                    return Locked(LockoutTime);
            }

            // Một câu chung cho "sai số" và "sai mật khẩu".
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Đăng nhập thất bại",
                detail: "Số điện thoại hoặc mật khẩu không đúng.");
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = Hasher.HashPassword(user, request.Password);

        user.FailedLogins = 0;
        user.LockedUntil = null;
        await db.SaveChangesAsync();
        return Issue(user);
    }

    /// <summary>GET /api/auth/me — front-end gọi khi mở app: xác nhận token và gia hạn nếu token sắp hết hạn.</summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<MeResponse>> Me()
    {
        var user = await CurrentUserAsync();
        if (user is null)
            return Unauthorized();

        var expiresAt = long.TryParse(User.FindFirst("exp")?.Value, out var exp)
            ? DateTimeOffset.FromUnixTimeSeconds(exp).UtcDateTime
            : DateTime.UtcNow;

        if (expiresAt - DateTime.UtcNow > TokenService.RenewWhenLessThan)
            return new MeResponse(UserDto.From(user), null, null);

        var (token, newExpiresAt) = tokens.Create(user);
        return new MeResponse(UserDto.From(user), token, newExpiresAt);
    }

    /// <summary>POST /api/auth/change-password — đổi mật khẩu; các máy khác bị đăng xuất, máy này nhận token mới.</summary>
    [Authorize]
    [HttpPost("change-password")]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<AuthResponse>> ChangePassword(ChangePasswordRequest request)
    {
        var user = await CurrentUserAsync();
        if (user is null)
            return Unauthorized();

        if (Hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(request.CurrentPassword), "Mật khẩu đang dùng không đúng.");
            return ValidationProblem(ModelState);
        }

        user.PasswordHash = Hasher.HashPassword(user, request.NewPassword);
        user.TokenVersion++;
        await db.SaveChangesAsync();
        return Issue(user);
    }

    /// <summary>POST /api/auth/logout-all — đăng xuất mọi máy (vd. mất điện thoại).</summary>
    [Authorize]
    [HttpPost("logout-all")]
    public async Task<IActionResult> LogoutAll()
    {
        var user = await CurrentUserAsync();
        if (user is null)
            return Unauthorized();

        user.TokenVersion++;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<User?> CurrentUserAsync() =>
        int.TryParse(User.FindFirst("sub")?.Value, out var id)
            ? await db.Users.FirstOrDefaultAsync(u => u.Id == id)
            : null;

    private AuthResponse Issue(User user)
    {
        var (token, expiresAt) = tokens.Create(user);
        return new AuthResponse(token, expiresAt, UserDto.From(user));
    }

    private ObjectResult Locked(TimeSpan remaining) => Problem(
        statusCode: StatusCodes.Status429TooManyRequests,
        title: "Tạm khóa đăng nhập",
        detail: $"Nhập sai nhiều lần. Thử lại sau {Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes))} phút.");
}
