namespace FlowerShop.Api.Models;

public enum OrderStatus
{
    /// <summary>Khách vừa gửi, shop chưa xử lý.</summary>
    New,

    /// <summary>Shop đã nhận làm.</summary>
    Preparing,

    /// <summary>Đã xong hoa: đang giao (đơn giao) hoặc chờ khách lấy (đơn lấy tại shop).</summary>
    Ready,

    Completed,

    Cancelled,
}

public enum Fulfillment
{
    /// <summary>Khách đến shop lấy.</summary>
    Pickup,

    /// <summary>Shop giao tận nơi.</summary>
    Delivery,

    /// <summary>Khách đang đứng ở shop: lấy ngay và trả tiền luôn.</summary>
    AtShop,
}

/// <summary>Đơn khách gửi từ bảng giá online (không cần tài khoản).</summary>
public class Order
{
    public int Id { get; set; }

    /// <summary>Mã đơn hiển thị cho khách, suy ra từ Id nên không lưu trong database.</summary>
    public string Code => $"HOA-{1000 + Id}";

    public string CustomerName { get; set; } = string.Empty;

    /// <summary>Số điện thoại đã chuẩn hóa (0xxxxxxxxx). Rỗng khi khách mua tại quầy không để lại số.</summary>
    public string Phone { get; set; } = string.Empty;

    public Fulfillment Fulfillment { get; set; }

    /// <summary>Địa chỉ giao, bắt buộc với đơn giao tận nơi.</summary>
    public string? Address { get; set; }

    /// <summary>Người nhận khi đặt tặng người khác.</summary>
    public string? ReceiverName { get; set; }

    public string? ReceiverPhone { get; set; }

    /// <summary>Ngày nhận hoa (lấy hoặc giao).</summary>
    public DateOnly DeliveryDate { get; set; }

    /// <summary>Giờ nhận "HH:mm", hoặc <see cref="ShopRules.AsapSlot"/> / <see cref="ShopRules.AtShopSlot"/>. Đơn cũ còn lưu khung giờ.</summary>
    public string DeliverySlot { get; set; } = string.Empty;

    public string? Occasion { get; set; }

    /// <summary>Ngân sách cho phần "shop làm theo ý".</summary>
    public decimal? Budget { get; set; }

    public string? ColorPreference { get; set; }

    /// <summary>Lời nhắn ghi lên thiệp.</summary>
    public string? CardMessage { get; set; }

    /// <summary>Khách dặn thêm shop.</summary>
    public string? Note { get; set; }

    /// <summary>Ghi chú riêng của chủ shop (đã gọi khách, đã cọc...). Khách không thấy.</summary>
    public string? ShopNote { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.New;

    /// <summary>Chủ shop đánh dấu đã nhận tiền (app không tự kiểm tra được chuyển khoản).</summary>
    public bool IsPaid { get; set; }

    /// <summary>Số tiền thật sự thu, chủ shop ghi khi khác tạm tính (hoa làm theo ý, bớt giá...).</summary>
    public decimal? FinalAmount { get; set; }

    /// <summary>Lúc đơn được tính là đã bán (đã thu tiền hoặc đã xong); dùng cho trang Doanh thu.</summary>
    public DateTime? SoldAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<OrderItem> Items { get; set; } = [];
}

/// <summary>Một dòng trong đơn. Tên và giá được chép lại lúc đặt nên đổi giá / xóa hoa sau này không làm sai đơn cũ.</summary>
public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public int? ProductId { get; set; }

    public int? OptionId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    /// <summary>Tên kiểu bán lúc đặt, ví dụ "Bó 10 cành".</summary>
    public string OptionName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }
}
