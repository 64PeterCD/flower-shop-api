using System.ComponentModel.DataAnnotations;
using FlowerShop.Api.Models;

namespace FlowerShop.Api.Dtos;

// ---------- Công khai (bảng giá cho khách): KHÔNG có giá nhập ----------

public record OptionDto(int Id, string Unit, string? Label, string Name, decimal Price)
{
    public static OptionDto From(ProductOption option) =>
        new(option.Id, option.Unit, option.Label, option.DisplayName, option.Price);
}

public record MenuProductDto(
    int Id,
    string Name,
    string Description,
    string Flowers,
    string PetalColor,
    string? ImageUrl,
    bool IsSoldOut,
    List<string> Occasions,
    List<OptionDto> Options)
{
    public static MenuProductDto From(Product product) => new(
        product.Id,
        product.Name,
        product.Description,
        product.Flowers,
        product.PetalColor,
        product.ImageUrl,
        product.IsSoldOut,
        product.Occasions,
        product.Options.OrderBy(o => o.SortOrder).ThenBy(o => o.Id).Select(OptionDto.From).ToList());
}

public record MenuCategoryDto(int Id, string Slug, string Name, string Description, string PetalColor, List<MenuProductDto> Products);

/// <summary>Toàn bộ bảng giá trong một lần gọi (khách mở link là có đủ, lưu lại được để xem khi mạng yếu).</summary>
public record MenuDto(ShopDto Shop, List<MenuCategoryDto> Categories, DateTime? PriceUpdatedAt);

// ---------- Chủ shop: có giá nhập, chỉ trả từ endpoint [Authorize(Roles = Admin)] ----------

public record OptionAdminDto(int Id, string Unit, string? Label, string Name, decimal Price, decimal? CostPrice, DateTime? PriceUpdatedAt)
{
    public static OptionAdminDto From(ProductOption option) =>
        new(option.Id, option.Unit, option.Label, option.DisplayName, option.Price, option.CostPrice, option.PriceUpdatedAt);
}

public record ProductAdminDto(
    int Id,
    string Name,
    string Description,
    string Flowers,
    string PetalColor,
    string? ImageUrl,
    bool IsSoldOut,
    bool IsHidden,
    int CategoryId,
    string CategoryName,
    DateOnly? LastImportDate,
    List<string> Occasions,
    List<OptionAdminDto> Options)
{
    public static ProductAdminDto From(Product product, DateOnly? lastImportDate) => new(
        product.Id,
        product.Name,
        product.Description,
        product.Flowers,
        product.PetalColor,
        product.ImageUrl,
        product.IsSoldOut,
        product.IsHidden,
        product.CategoryId,
        product.Category.Name,
        lastImportDate,
        product.Occasions,
        product.Options.OrderBy(o => o.SortOrder).ThenBy(o => o.Id).Select(OptionAdminDto.From).ToList());
}

/// <summary>Một mốc trong lịch sử giá của một loại hoa (mọi kiểu bán).</summary>
public record PriceHistoryDto(
    int ReceiptId,
    string ReceiptCode,
    DateOnly ImportDate,
    DateTime CreatedAt,
    int OptionId,
    string OptionName,
    int Quantity,
    decimal? CostPrice,
    decimal SalePrice,
    decimal PreviousSalePrice,
    decimal? PreviousCostPrice,
    string? Supplier,
    string? Note);

public class ProductOptionRequest
{
    /// <summary>Id kiểu bán đang có (để sửa); bỏ trống khi thêm kiểu bán mới.</summary>
    public int? Id { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn cách bán.")]
    public string Unit { get; set; } = "bó";

    [StringLength(40, ErrorMessage = "Ghi chú tối đa 40 ký tự.")]
    public string? Label { get; set; }

    [Range(500, 100_000_000, ErrorMessage = "Giá bán phải từ 500 đến 100.000.000 đồng.")]
    public decimal Price { get; set; }

    [Range(0, 100_000_000, ErrorMessage = "Giá nhập phải từ 0 đến 100.000.000 đồng.")]
    public decimal? CostPrice { get; set; }
}

/// <summary>Thêm (POST) hoặc sửa (PUT) một loại hoa cùng các kiểu bán của nó.</summary>
public class ProductRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tên hoa.")]
    [StringLength(120, ErrorMessage = "Tên tối đa 120 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? Description { get; set; }

    [StringLength(200, ErrorMessage = "Thành phần tối đa 200 ký tự.")]
    public string? Flowers { get; set; }

    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Màu hoa phải là mã hex dạng #rrggbb.")]
    public string PetalColor { get; set; } = "#d9506f";

    /// <summary>Chỉ nhận ảnh đã tải lên qua POST /api/uploads/image.</summary>
    [RegularExpression(@"^/uploads/[a-f0-9]{32}\.(jpg|png|webp)$", ErrorMessage = "Ảnh không hợp lệ, hãy chọn lại ảnh.")]
    public string? ImageUrl { get; set; }

    public bool IsSoldOut { get; set; }

    public bool IsHidden { get; set; }

    /// <summary>Dịp hợp tặng, mỗi dịp nằm trong ShopRules.GiftOccasions.</summary>
    [MaxLength(10)]
    public List<string> Occasions { get; set; } = [];

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn nhóm hoa.")]
    public int CategoryId { get; set; }

    [Required, MinLength(1, ErrorMessage = "Cần ít nhất một cách bán có giá.")]
    [MaxLength(10, ErrorMessage = "Tối đa 10 cách bán cho một loại hoa.")]
    public List<ProductOptionRequest> Options { get; set; } = [];
}

/// <summary>Bật / tắt nhanh "tạm hết" và "ngừng bán".</summary>
public class ProductStatusRequest
{
    public bool IsSoldOut { get; set; }

    public bool IsHidden { get; set; }
}
