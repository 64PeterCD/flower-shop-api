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
    bool AcceptingOrders,
    bool DeliveryEnabled,
    string[] DeliverySlots,
    string[] Occasions,
    string[] Units,
    int PrepMinutes,
    int MaxDaysAhead)
{
    public static ShopDto From(ShopSettings shop) => new(
        shop.Name,
        shop.Tagline,
        shop.Phone,
        shop.ZaloPhone,
        shop.Address,
        shop.OpeningHours,
        shop.DeliveryNote,
        shop.AcceptingOrders,
        shop.DeliveryEnabled,
        ShopRules.DeliverySlots,
        ShopRules.Occasions,
        ShopRules.Units,
        (int)ShopRules.PrepTime.TotalMinutes,
        ShopRules.MaxDaysAhead);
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

    public bool AcceptingOrders { get; set; } = true;

    public bool DeliveryEnabled { get; set; } = true;
}
