using System.ComponentModel.DataAnnotations;
using FlowerShop.Api.Models;

namespace FlowerShop.Api.Dtos;

public record OrderItemDto(int? ProductId, int? OptionId, string ProductName, string OptionName, int Quantity, decimal UnitPrice, decimal LineTotal)
{
    public static OrderItemDto From(OrderItem item) => new(
        item.ProductId, item.OptionId, item.ProductName, item.OptionName, item.Quantity, item.UnitPrice, item.Quantity * item.UnitPrice);
}

/// <summary>Đơn đầy đủ cho chủ shop.</summary>
public record OrderDto(
    int Id,
    string Code,
    string CustomerName,
    string Phone,
    Fulfillment Fulfillment,
    string? Address,
    string? ReceiverName,
    string? ReceiverPhone,
    DateOnly DeliveryDate,
    string DeliverySlot,
    string? Occasion,
    decimal? Budget,
    string? ColorPreference,
    string? CardMessage,
    string? Note,
    string? ShopNote,
    OrderStatus Status,
    bool IsPaid,
    decimal ItemsTotal,
    decimal? FinalAmount,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    List<OrderItemDto> Items)
{
    public static OrderDto From(Order order) => new(
        order.Id,
        order.Code,
        order.CustomerName,
        order.Phone,
        order.Fulfillment,
        order.Address,
        order.ReceiverName,
        order.ReceiverPhone,
        order.DeliveryDate,
        order.DeliverySlot,
        order.Occasion,
        order.Budget,
        order.ColorPreference,
        order.CardMessage,
        order.Note,
        order.ShopNote,
        order.Status,
        order.IsPaid,
        order.Items.Sum(item => item.Quantity * item.UnitPrice),
        order.FinalAmount,
        order.CreatedAt,
        order.UpdatedAt,
        order.Items.OrderBy(item => item.Id).Select(OrderItemDto.From).ToList());
}

/// <summary>Trả cho khách sau khi gửi đơn: mã đơn và giá tính theo bảng giá lúc đặt.</summary>
public record OrderPlacedDto(string Code, DateOnly DeliveryDate, string DeliverySlot, decimal ItemsTotal, DateTime CreatedAt, List<OrderItemDto> Items)
{
    public static OrderPlacedDto From(Order order) => new(
        order.Code,
        order.DeliveryDate,
        order.DeliverySlot,
        order.Items.Sum(item => item.Quantity * item.UnitPrice),
        order.CreatedAt,
        order.Items.Select(OrderItemDto.From).ToList());
}

public class CreateOrderItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Món hoa không hợp lệ.")]
    public int OptionId { get; set; }

    [Range(1, 999, ErrorMessage = "Số lượng phải từ 1 đến 999.")]
    public int Quantity { get; set; }
}

/// <summary>Khách gửi đơn từ bảng giá (POST /api/orders). Có thể chọn món, hoặc chỉ ghi ngân sách để shop làm theo ý.</summary>
public class CreateOrderRequest
{
    /// <summary>Bắt buộc, trừ khi mua tại quầy.</summary>
    [StringLength(100, ErrorMessage = "Tên tối đa 100 ký tự.")]
    public string? CustomerName { get; set; }

    /// <summary>Bắt buộc, trừ khi mua tại quầy.</summary>
    [StringLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự.")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn cách nhận hoa.")]
    public Fulfillment? Fulfillment { get; set; }

    [StringLength(250, ErrorMessage = "Địa chỉ tối đa 250 ký tự.")]
    public string? Address { get; set; }

    [StringLength(100, ErrorMessage = "Tên người nhận tối đa 100 ký tự.")]
    public string? ReceiverName { get; set; }

    [StringLength(20, ErrorMessage = "Số điện thoại người nhận tối đa 20 ký tự.")]
    public string? ReceiverPhone { get; set; }

    /// <summary>Bỏ qua khi mua tại quầy.</summary>
    public DateOnly DeliveryDate { get; set; }

    /// <summary>"Càng sớm càng tốt" hoặc "HH:mm". Bỏ qua khi mua tại quầy.</summary>
    [StringLength(30)]
    public string? DeliverySlot { get; set; }

    [StringLength(40)]
    public string? Occasion { get; set; }

    [Range(10_000, 100_000_000, ErrorMessage = "Ngân sách từ 10.000 đến 100.000.000 đồng.")]
    public decimal? Budget { get; set; }

    [StringLength(80, ErrorMessage = "Màu thích tối đa 80 ký tự.")]
    public string? ColorPreference { get; set; }

    [StringLength(300, ErrorMessage = "Lời nhắn thiệp tối đa 300 ký tự.")]
    public string? CardMessage { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Note { get; set; }

    [MaxLength(50, ErrorMessage = "Một đơn tối đa 50 món.")]
    public List<CreateOrderItemRequest> Items { get; set; } = [];
}

/// <summary>Chủ shop cập nhật đơn (PUT /api/orders/{id}); gửi đủ các trường.</summary>
public class UpdateOrderRequest
{
    [Required(ErrorMessage = "Vui lòng chọn trạng thái.")]
    public OrderStatus? Status { get; set; }

    public DateOnly DeliveryDate { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn giờ nhận.")]
    [StringLength(30)]
    public string DeliverySlot { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "Địa chỉ tối đa 250 ký tự.")]
    public string? Address { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? ShopNote { get; set; }

    /// <summary>Bỏ trống thì giữ nguyên.</summary>
    public bool? IsPaid { get; set; }

    /// <summary>Số tiền thật thu. Bỏ trống thì giữ nguyên, 0 là bỏ (tính theo bảng giá).</summary>
    [Range(0, 100_000_000, ErrorMessage = "Số tiền từ 0 đến 100.000.000 đồng.")]
    public decimal? FinalAmount { get; set; }
}
