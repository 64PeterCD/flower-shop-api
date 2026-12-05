using System.Text;
using FlowerShop.Api.Data;
using FlowerShop.Api.Dtos;
using FlowerShop.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Services;

/// <summary>
/// Lệnh chạy một lần trên máy chủ (không mở web):
///   dotnet run --launch-profile http -- create-owner   tạo tài khoản chủ shop / đặt lại mật khẩu
///   dotnet run --launch-profile http -- seed-demo      thêm hoa mẫu để xem thử
/// </summary>
public static class OwnerCommands
{
    public static readonly string[] Names = ["create-owner", "seed-demo"];

    /// <summary>Program.cs đã migrate database trước khi gọi.</summary>
    public static async Task<int> RunAsync(string command, IServiceProvider services)
    {
        Console.OutputEncoding = Encoding.UTF8;
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return command switch
        {
            "create-owner" => await CreateOwnerAsync(db),
            "seed-demo" => await SeedDemoAsync(db),
            _ => 1,
        };
    }

    private static async Task<int> SeedDemoAsync(AppDbContext db)
    {
        var added = await DemoData.AddAsync(db);
        Console.WriteLine(added > 0
            ? $"Đã thêm {added} loại hoa mẫu."
            : "Đã có hoa trong bảng giá nên không thêm hoa mẫu.");
        return 0;
    }

    private static async Task<int> CreateOwnerAsync(AppDbContext db)
    {
        Console.Write("Số điện thoại đăng nhập: ");
        var phone = ShopRules.NormalizePhone(Console.ReadLine());
        if (phone is null)
        {
            Console.WriteLine("Số điện thoại không hợp lệ (10 số, bắt đầu bằng 0).");
            return 1;
        }

        var user = await db.Users.FirstOrDefaultAsync(u => u.Phone == phone);
        if (user is not null)
        {
            Console.Write($"Số {phone} đã có tài khoản. Đặt lại mật khẩu? (c/k): ");
            if (!string.Equals(Console.ReadLine()?.Trim(), "c", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Đã hủy, không đổi gì.");
                return 1;
            }
        }
        else
        {
            Console.Write("Tên hiện trong app (Enter để dùng \"Chủ shop\"): ");
            var name = ShopRules.Clean(Console.ReadLine());
            user = new User { Phone = phone, DisplayName = name is null ? "Chủ shop" : name[..Math.Min(name.Length, 60)] };
            db.Users.Add(user);
        }

        Console.Write($"Mật khẩu (ít nhất {PasswordRules.MinLength} ký tự): ");
        var password = ReadSecret();
        Console.Write("Nhập lại mật khẩu: ");
        var again = ReadSecret();

        if (password.Length < PasswordRules.MinLength || password.Length > 100)
        {
            Console.WriteLine($"Mật khẩu cần từ {PasswordRules.MinLength} đến 100 ký tự. Chưa lưu gì.");
            return 1;
        }

        if (password != again)
        {
            Console.WriteLine("Hai lần nhập không khớp. Chưa lưu gì.");
            return 1;
        }

        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        user.Role = UserRoles.Admin;
        user.FailedLogins = 0;
        user.LockedUntil = null;
        user.TokenVersion++; // đặt lại mật khẩu thì các máy đang đăng nhập phải đăng nhập lại

        await db.SaveChangesAsync();
        Console.WriteLine($"Xong. Đăng nhập trên web bằng số {phone} và mật khẩu vừa đặt.");
        return 0;
    }

    /// <summary>Đọc mật khẩu không hiện chữ (hiện dấu *). Khi đầu vào được chuyển hướng (script) thì đọc nguyên dòng.</summary>
    private static string ReadSecret()
    {
        if (Console.IsInputRedirected)
            return Console.ReadLine() ?? string.Empty;

        var buffer = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return buffer.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (buffer.Length > 0)
                {
                    buffer.Length--;
                    Console.Write("\b \b");
                }

                continue;
            }

            if (!char.IsControl(key.KeyChar))
            {
                buffer.Append(key.KeyChar);
                Console.Write('*');
            }
        }
    }
}
