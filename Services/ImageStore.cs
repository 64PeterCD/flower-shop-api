using System.Text.RegularExpressions;

namespace FlowerShop.Api.Services;

/// <summary>Lưu ảnh hoa chủ shop tải lên vào thư mục uploads/ (không commit), phục vụ ở đường dẫn /uploads/...</summary>
public partial class ImageStore
{
    public const string RequestPath = "/uploads";

    public const long MaxBytes = 5 * 1024 * 1024;

    public ImageStore(IConfiguration config, IWebHostEnvironment env)
    {
        Root = Path.GetFullPath(Path.Combine(env.ContentRootPath, config["Uploads:Path"] ?? "uploads"));
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    [GeneratedRegex(@"^/uploads/([a-f0-9]{32}\.(jpg|png|webp))$")]
    private static partial Regex OwnUrl();

    /// <summary>Đúng là đường dẫn ảnh do app này lưu (không nhận link ngoài).</summary>
    public static bool IsOwnUrl(string url) => OwnUrl().IsMatch(url);

    /// <summary>Nhận dạng ảnh theo vài byte đầu (không tin đuôi file hay Content-Type trình duyệt gửi).</summary>
    public static string? DetectExtension(ReadOnlySpan<byte> head)
    {
        if (head.Length >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF)
            return "jpg";

        if (head.Length >= 8 && head[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return "png";

        if (head.Length >= 12 && head[..4].SequenceEqual("RIFF"u8) && head[8..12].SequenceEqual("WEBP"u8))
            return "webp";

        return null;
    }

    /// <summary>Lưu ảnh với tên ngẫu nhiên, trả về đường dẫn "/uploads/&lt;tên&gt;".</summary>
    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken)
    {
        var name = $"{Guid.NewGuid():N}.{extension}";
        await using var file = File.Create(Path.Combine(Root, name));
        await content.CopyToAsync(file, cancellationToken);
        return $"{RequestPath}/{name}";
    }

    /// <summary>Xóa ảnh cũ (bỏ qua nếu không phải ảnh của shop hoặc đã mất).</summary>
    public void Delete(string? url)
    {
        if (url is null)
            return;

        var match = OwnUrl().Match(url);
        if (!match.Success)
            return;

        try
        {
            File.Delete(Path.Combine(Root, match.Groups[1].Value));
        }
        catch (IOException)
        {
            // Ảnh đang bị khóa / đã xóa: để lại cũng không sao.
        }
    }
}
