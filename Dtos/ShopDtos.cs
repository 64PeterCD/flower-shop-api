using System.ComponentModel.DataAnnotations;
using FlowerShop.Api.Models;

namespace FlowerShop.Api.Dtos;

/// <summary>Thông tin shop công khai, kèm các danh sách front-end cần (khung giờ, dịp, cách bán).</summary>
public record ShopDto(
    string Name,
    string? Tagline,
    string? Phone,
    string? ZaloPhone,
    string? Address,
    string? OpeningHours,
    string? DeliveryNote,
    string? LogoUrl,
    bool AcceptingOrders,
    bool DeliveryEnabled,
    string? PaymentQrUrl,
    string? PaymentInfo,
    string? BankBin,
    string? BankAccount,
    string[] Occasions,
    string[] Units,
    int MaxDaysAhead,
    string? MapUrl,
    string? Highlights,
    string? Policy,
    decimal? GoogleRating,
    int? GoogleReviewCount,
    string[] GiftOccasions)
{
    public static ShopDto From(ShopSettings shop) => new(
        shop.Name,
        shop.Tagline,
        shop.Phone,
        shop.ZaloPhone,
        shop.Address,
        shop.OpeningHours,
        shop.DeliveryNote,
        shop.LogoUrl,
        shop.AcceptingOrders,
        shop.DeliveryEnabled,
        shop.PaymentQrUrl,
        shop.PaymentInfo,
        shop.BankBin,
        shop.BankAccount,
        ShopRules.Occasions,
        ShopRules.Units,
        ShopRules.MaxDaysAhead,
        shop.MapUrl,
        shop.Highlights,
        shop.Policy,
        shop.GoogleRating,
        shop.GoogleReviewCount,
        ShopRules.GiftOccasions);
}

public class ShopRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tên shop.")]
    [StringLength(80, ErrorMessage = "Tên shop tối đa 80 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(120, ErrorMessage = "Câu chào tối đa 120 ký tự.")]
    public string? Tagline { get; set; }

    [StringLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự.")]
    public string? Phone { get; set; }

    [StringLength(20, ErrorMessage = "Số Zalo tối đa 20 ký tự.")]
    public string? ZaloPhone { get; set; }

    [StringLength(200, ErrorMessage = "Địa chỉ tối đa 200 ký tự.")]
    public string? Address { get; set; }

    [StringLength(120, ErrorMessage = "Giờ mở cửa tối đa 120 ký tự.")]
    public string? OpeningHours { get; set; }

    [StringLength(300, ErrorMessage = "Ghi chú giao hàng tối đa 300 ký tự.")]
    public string? DeliveryNote { get; set; }

    [StringLength(500, ErrorMessage = "Link bản đồ tối đa 500 ký tự.")]
    public string? MapUrl { get; set; }

    [StringLength(300, ErrorMessage = "Phần cam kết tối đa 300 ký tự.")]
    public string? Highlights { get; set; }

    [StringLength(6000, ErrorMessage = "Chính sách tối đa 6000 ký tự.")]
    public string? Policy { get; set; }

    [Range(1, 5, ErrorMessage = "Điểm đánh giá từ 1 đến 5.")]
    public decimal? GoogleRating { get; set; }

    [Range(0, 1_000_000, ErrorMessage = "Số đánh giá không hợp lệ.")]
    public int? GoogleReviewCount { get; set; }

    /// <summary>Đường dẫn ảnh QR đã tải lên qua POST /api/uploads/image; để trống là bỏ QR.</summary>
    [StringLength(200)]
    public string? PaymentQrUrl { get; set; }

    [StringLength(200, ErrorMessage = "Thông tin chuyển khoản tối đa 200 ký tự.")]
    public string? PaymentInfo { get; set; }

    [RegularExpression(@"^\d{6}$", ErrorMessage = "Mã ngân hàng không hợp lệ.")]
    public string? BankBin { get; set; }

    [RegularExpression(@"^[A-Za-z0-9]{4,19}$", ErrorMessage = "Số tài khoản gồm 4 đến 19 chữ số hoặc chữ cái, viết liền.")]
    public string? BankAccount { get; set; }

    /// <summary>Đường dẫn ảnh logo đã tải lên; để trống là dùng hình mặc định.</summary>
    [StringLength(200)]
    public string? LogoUrl { get; set; }

    public bool AcceptingOrders { get; set; } = true;

    public bool DeliveryEnabled { get; set; } = true;
}
