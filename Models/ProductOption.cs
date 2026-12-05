namespace FlowerShop.Api.Models;

/// <summary>
/// Một kiểu bán của một loại hoa, có giá riêng. Ví dụ hồng đỏ: "cành" 12.000đ, "bó" + ghi chú "10 cành" 110.000đ.
/// </summary>
public class ProductOption
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    /// <summary>Đơn vị bán, một trong ShopRules.Units.</summary>
    public string Unit { get; set; } = "bó";

    /// <summary>Ghi chú thêm cho kiểu bán, ví dụ "10 cành", "nhỏ", "2 tầng". Có thể để trống.</summary>
    public string? Label { get; set; }

    /// <summary>Giá bán hiện tại: khách và nhân viên nhìn thấy.</summary>
    public decimal Price { get; set; }

    /// <summary>Giá nhập gần nhất. CHỈ chủ shop xem được.</summary>
    public decimal? CostPrice { get; set; }

    public DateTime? PriceUpdatedAt { get; set; }

    /// <summary>Thứ tự hiện trên bảng giá (0 trước).</summary>
    public int SortOrder { get; set; }

    /// <summary>Tên hiển thị: "Cành", "Bó 10 cành". Không lưu trong database.</summary>
    public string DisplayName => NameOf(Unit, Label);

    public static string NameOf(string unit, string? label)
    {
        var head = unit.Length == 0 ? unit : char.ToUpper(unit[0]) + unit[1..];
        return string.IsNullOrWhiteSpace(label) ? head : $"{head} {label.Trim()}";
    }
}
