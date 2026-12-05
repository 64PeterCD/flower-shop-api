using System.Security.Claims;
using System.Text;
using FlowerShop.Api.Models;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FlowerShop.Api.Services;

/// <summary>Cấu hình JWT đọc từ mục "Jwt" (appsettings.json; khóa bí mật đặt bằng user-secrets).</summary>
public record JwtSettings(string Issuer, string Audience, string Key, int ExpiresDays)
{
    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Key));

    public static JwtSettings From(IConfiguration config)
    {
        var section = config.GetSection("Jwt");
        var key = section["Key"];

        if (string.IsNullOrWhiteSpace(key) || key.StartsWith("CHANGE_ME", StringComparison.Ordinal) || key.Length < 32)
        {
            throw new InvalidOperationException(
                "Chưa cấu hình Jwt:Key (cần ít nhất 32 ký tự). Chạy: dotnet user-secrets set \"Jwt:Key\" \"<chuỗi ngẫu nhiên dài>\"");
        }

        return new JwtSettings(
            section["Issuer"] ?? "FlowerShop.Api",
            section["Audience"] ?? "FlowerShop.Web",
            key,
            section.GetValue("ExpiresDays", 90));
    }
}

public class TokenService(IConfiguration config)
{
    /// <summary>Tên claim chứa vai trò; JwtBearer được cấu hình dùng cùng tên này để [Authorize(Roles = ...)] hoạt động.</summary>
    public const string RoleClaim = "role";

    /// <summary>Claim chứa TokenVersion của user; đổi mật khẩu / đăng xuất mọi máy làm token cũ mất hiệu lực.</summary>
    public const string VersionClaim = "tv";

    /// <summary>Token còn ít hơn chừng này thì GET /api/auth/me cấp token mới, để chủ shop mở app thường xuyên không phải đăng nhập lại.</summary>
    public static readonly TimeSpan RenewWhenLessThan = TimeSpan.FromDays(30);

    public (string Token, DateTime ExpiresAt) Create(User user)
    {
        var settings = JwtSettings.From(config);
        var expires = DateTime.UtcNow.AddDays(settings.ExpiresDays);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Expires = expires,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Name, user.DisplayName),
                new Claim(RoleClaim, user.Role),
                new Claim(VersionClaim, user.TokenVersion.ToString()),
            ]),
            SigningCredentials = new SigningCredentials(settings.SigningKey, SecurityAlgorithms.HmacSha256),
        };

        return (new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }
}
