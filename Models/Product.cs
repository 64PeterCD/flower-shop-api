namespace FlowerShop.Api.Models;

public class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>Thành phần hoa, ví dụ "Hồng đỏ, baby trắng, lá bạc".</summary>
    public string Flowers { get; set; } = string.Empty;

    /// <summary>Đơn vị bán: cành, bó, giỏ... (xem ShopRules.Units).</summary>
    public string Unit { get; set; } = "bó";

    /// <summary>Giá bán hiện tại cho một đơn vị. Đây là giá khách và nhân viên nhìn thấy.</summary>
    public decimal Price { get; set; }

    /// <summary>Giá nhập gần nhất cho một đơn vị. CHỈ chủ shop được xem; null nếu chưa từng nhập qua phiếu.</summary>
    public decimal? CostPrice { get; set; }

    /// <summary>Lần cuối giá bán thay đổi (qua phiếu nhập hoặc sửa trực tiếp).</summary>
    public DateTime? PriceUpdatedAt { get; set; }

    public int Stock { get; set; }

    public string PetalColor { get; set; } = "#d9506f";

    /// <summary>Hiện ở mục "Sản phẩm nổi bật" trên trang chủ.</summary>
    public bool Featured { get; set; }

    /// <summary>Ẩn khỏi bảng giá và web (ngừng bán) nhưng vẫn giữ lịch sử đơn và phiếu nhập.</summary>
    public bool IsHidden { get; set; }

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;
}
