using System.Globalization;
using System.Text.RegularExpressions;

namespace FlowerShop.Api.Models;

/// <summary>Quy tắc nghiệp vụ dùng chung của shop.</summary>
public static partial class ShopRules
{
    /// <summary>Các khung giờ nhận hoa (lấy tại shop hoặc giao). Front-end đọc danh sách này qua GET /api/shop.</summary>
    public static readonly string[] DeliverySlots =
    [
        "08:00 – 10:00",
        "10:00 – 12:00",
        "13:00 – 15:00",
        "15:00 – 17:00",
        "17:00 – 19:00",
        "19:00 – 21:00",
    ];

    /// <summary>Các kiểu bán: một loại hoa có thể bán theo nhiều kiểu (vd. theo cành và theo bó).</summary>
    public static readonly string[] Units = ["cành", "bó", "giỏ", "hộp", "lẵng", "kệ", "chậu"];

    /// <summary>Dịp tặng hoa khách chọn khi đặt.</summary>
    public static readonly string[] Occasions =
    [
        "Sinh nhật",
        "Kỷ niệm",
        "Tặng người yêu",
        "Khai trương",
        "Tốt nghiệp",
        "Cưới hỏi",
        "Chia buồn",
        "Khác",
    ];

    /// <summary>Đặt trong ngày thì phải trước giờ bắt đầu khung giờ ít nhất chừng này để shop kịp làm.</summary>
    public static readonly TimeSpan PrepTime = TimeSpan.FromMinutes(60);

    /// <summary>Đặt trước tối đa bao nhiêu ngày.</summary>
    public const int MaxDaysAhead = 60;

    /// <summary>Giờ Việt Nam (UTC+7, không có giờ mùa hè).</summary>
    public static DateTime NowInVietnam => DateTime.UtcNow.AddHours(7);

    public static DateOnly TodayInVietnam => DateOnly.FromDateTime(NowInVietnam);

    /// <summary>Khung giờ còn đặt được không: từ ngày mai luôn được; hôm nay phải còn đủ thời gian chuẩn bị.</summary>
    public static bool IsSlotOpen(DateOnly date, string slot, DateTime nowInVietnam)
    {
        var today = DateOnly.FromDateTime(nowInVietnam);
        if (date != today)
            return date > today;

        var start = TimeOnly.ParseExact(slot[..5], "HH:mm", CultureInfo.InvariantCulture);
        return nowInVietnam.TimeOfDay + PrepTime <= start.ToTimeSpan();
    }

    // Di động 10 số, máy bàn 11 số; luôn bắt đầu bằng 0 sau khi chuẩn hóa.
    [GeneratedRegex(@"^0\d{9,10}$")]
    private static partial Regex PhonePattern();

    [GeneratedRegex(@"[\s.\-()]")]
    private static partial Regex PhoneSeparators();

    /// <summary>Chuẩn hóa số điện thoại Việt Nam về dạng 0xxxxxxxxx (bỏ khoảng trắng, dấu chấm, +84). Trả null nếu không hợp lệ.</summary>
    public static string? NormalizePhone(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        var digits = PhoneSeparators().Replace(input, "");
        if (digits.StartsWith("+84", StringComparison.Ordinal))
            digits = "0" + digits[3..];
        else if (digits.StartsWith("84", StringComparison.Ordinal) && digits.Length == 11)
            digits = "0" + digits[2..];

        return PhonePattern().IsMatch(digits) ? digits : null;
    }

    /// <summary>Chuỗi rỗng / toàn khoảng trắng thành null, còn lại bỏ khoảng trắng hai đầu.</summary>
    public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
