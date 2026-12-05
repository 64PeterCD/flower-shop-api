namespace FlowerShop.Api.Models;

public static class UserRoles
{
    /// <summary>Chủ shop: người duy nhất đăng nhập được.</summary>
    public const string Admin = "Admin";
}

/// <summary>Tài khoản chủ shop. Không có đăng ký trên web: tạo bằng lệnh `dotnet run -- create-owner`.</summary>
public class User
{
    public int Id { get; set; }

    /// <summary>Số điện thoại đăng nhập, đã chuẩn hóa (0xxxxxxxxx).</summary>
    public string Phone { get; set; } = string.Empty;

    public string DisplayName { get; set; } = "Chủ shop";

    /// <summary>Mật khẩu đã băm (PBKDF2 + salt ngẫu nhiên); không bao giờ lưu mật khẩu gốc.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public string Role { get; set; } = UserRoles.Admin;

    /// <summary>Số lần nhập sai liên tiếp; đủ 5 lần thì khóa đăng nhập 15 phút.</summary>
    public int FailedLogins { get; set; }

    public DateTime? LockedUntil { get; set; }

    /// <summary>Tăng lên khi đổi mật khẩu hoặc "đăng xuất mọi máy": token cũ mang số cũ sẽ bị từ chối.</summary>
    public int TokenVersion { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
