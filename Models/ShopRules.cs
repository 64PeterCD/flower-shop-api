using System.Globalization;
using System.Text.RegularExpressions;

namespace FlowerShop.Api.Models;

/// <summary>Quy tắc nghiệp vụ dùng chung của shop.</summary>
public static partial class ShopRules
{
    /// <summary>Khách cần gấp: shop làm ngay và báo lại giờ sớm nhất.</summary>
    public const string AsapSlot = "Càng sớm càng tốt";

    /// <summary>"Giờ nhận" của đơn mua tại quầy.</summary>
    public const string AtShopSlot = "Tại quầy";

    /// <summary>Tên ghi vào đơn khi khách tại quầy không để lại tên.</summary>
    public const string WalkInName = "Khách tại quầy";

    /// <summary>Các kiểu bán: một loại hoa có thể bán theo nhiều kiểu (vd. theo cành và theo bó).</summary>
    public static readonly string[] Units = ["cành", "bó", "giỏ", "hộp", "lẵng", "kệ", "chậu", "cái"];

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

    /// <summary>Dịp gắn được cho từng mẫu hoa (bỏ "Khác").</summary>
    public static readonly string[] GiftOccasions = Occasions.Where(o => o != "Khác").ToArray();

    /// <summary>Cho phép giờ hẹn lùi vài phút: khách chọn giờ rồi mới điền xong thông tin.</summary>
    public static readonly TimeSpan LateSubmitGrace = TimeSpan.FromMinutes(10);

    /// <summary>Đặt trước tối đa bao nhiêu ngày.</summary>
    public const int MaxDaysAhead = 60;

    /// <summary>Giờ Việt Nam (UTC+7, không có giờ mùa hè).</summary>
    public static DateTime NowInVietnam => DateTime.UtcNow.AddHours(7);

    public static DateOnly TodayInVietnam => DateOnly.FromDateTime(NowInVietnam);

    [GeneratedRegex(@"^([01]\d|2[0-3]):[0-5]\d$")]
    private static partial Regex TimePattern();

    /// <summary>Giờ nhận khách được chọn: "càng sớm càng tốt" hoặc giờ cụ thể dạng 24 giờ "HH:mm".</summary>
    public static bool IsValidTime(string slot) => slot == AsapSlot || TimePattern().IsMatch(slot);

    /// <summary>Giờ hẹn hôm nay đã trôi qua chưa (ngày khác thì không xét giờ).</summary>
    public static bool IsTimePassed(DateOnly date, string slot, DateTime nowInVietnam)
    {
        if (slot == AsapSlot || date != DateOnly.FromDateTime(nowInVietnam))
            return false;

        var time = TimeOnly.ParseExact(slot, "HH:mm", CultureInfo.InvariantCulture);
        return time.ToTimeSpan() < nowInVietnam.TimeOfDay - LateSubmitGrace;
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
