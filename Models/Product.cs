namespace FlowerShop.Api.Models;

/// <summary>Một loại hoa / mẫu hoa trên bảng giá. Giá nằm ở các kiểu bán (ProductOption): theo cành, theo bó...</summary>
public class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Mô tả ngắn hiện dưới tên trên bảng giá.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Thành phần hoa, ví dụ "Hồng đỏ, baby trắng" (dùng để vẽ hình minh họa khi chưa có ảnh).</summary>
    public string Flowers { get; set; } = string.Empty;

    public string PetalColor { get; set; } = "#d9506f";

    /// <summary>Ảnh chụp do chủ shop tải lên, dạng "/uploads/&lt;tên&gt;.jpg"; null thì dùng hình minh họa.</summary>
    public string? ImageUrl { get; set; }

    /// <summary>Tạm hết hàng: vẫn hiện trên bảng giá nhưng khách không đặt được.</summary>
    public bool IsSoldOut { get; set; }

    /// <summary>Ngừng bán: không hiện trên bảng giá, vẫn giữ lịch sử giá.</summary>
    public bool IsHidden { get; set; }

    /// <summary>Dịp hợp tặng (Sinh nhật, Khai trương...), để khách lọc theo dịp. Lấy trong ShopRules.GiftOccasions.</summary>
    public List<string> Occasions { get; set; } = [];

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<ProductOption> Options { get; set; } = [];
}
