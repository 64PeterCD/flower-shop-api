using System.ComponentModel.DataAnnotations;
using FlowerShop.Api.Models;

namespace FlowerShop.Api.Dtos;

public record UserDto(int Id, string Phone, string DisplayName, string Role)
{
    public static UserDto From(User user) => new(user.Id, user.Phone, user.DisplayName, user.Role);
}

/// <summary>Kết quả đăng nhập / đổi mật khẩu: JWT để gắn vào các request sau + thông tin chủ shop.</summary>
public record AuthResponse(string Token, DateTime ExpiresAt, UserDto User);

/// <summary>GET /api/auth/me: token mới (gia hạn) chỉ có khi token đang dùng sắp hết hạn.</summary>
public record MeResponse(UserDto User, string? Token, DateTime? ExpiresAt);

/// <summary>Đăng nhập chỉ kiểm tra "có nhập" — không báo số điện thoại nào có tài khoản.</summary>
public class LoginRequest
{
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [StringLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự.")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [StringLength(100)]
    public string Password { get; set; } = string.Empty;
}

public class ChangePasswordRequest
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu đang dùng.")]
    [StringLength(100)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới.")]
    [StringLength(100, MinimumLength = PasswordRules.MinLength, ErrorMessage = "Mật khẩu mới cần từ 6 đến 100 ký tự.")]
    public string NewPassword { get; set; } = string.Empty;
}

public static class PasswordRules
{
    /// <summary>Ngắn cho dễ nhớ; bù lại có khóa 15 phút sau 5 lần sai và giới hạn số lần thử theo IP.</summary>
    public const int MinLength = 6;
}
