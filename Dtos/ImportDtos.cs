using System.ComponentModel.DataAnnotations;
using FlowerShop.Api.Models;

namespace FlowerShop.Api.Dtos;

// Các DTO trong file này chứa GIÁ NHẬP nên chỉ được trả về từ endpoint [Authorize(Roles = Admin)].

public record ImportLineDto(
    int Id,
    int? OptionId,
    PurchaseGroup Group,
    string ItemName,
    string? OptionName,
    int Quantity,
    decimal? CostPrice,
    decimal SalePrice,
    decimal PreviousSalePrice,
    decimal? PreviousCostPrice)
{
    public static ImportLineDto From(ImportLine line) => new(
        line.Id,
        line.OptionId,
        line.Group,
        line.ItemName,
        line.OptionName,
        line.Quantity,
        line.CostPrice,
        line.SalePrice,
        line.PreviousSalePrice,
        line.PreviousCostPrice);
}

public record ImportReceiptDto(
    int Id,
    string Code,
    DateOnly ImportDate,
    string? Supplier,
    string? Note,
    DateTime CreatedAt,
    int TotalQuantity,
    decimal TotalCost,
    bool CanUndo,
    List<ImportLineDto> Lines)
{
    public static ImportReceiptDto From(ImportReceipt receipt, bool canUndo) => new(
        receipt.Id,
        receipt.Code,
        receipt.ImportDate,
        receipt.Supplier,
        receipt.Note,
        receipt.CreatedAt,
        receipt.Lines.Sum(line => line.Quantity),
        receipt.Lines.Sum(line => line.Quantity * (line.CostPrice ?? 0)),
        canUndo,
        receipt.Lines.OrderBy(line => line.Id).Select(ImportLineDto.From).ToList());
}

public class ImportLineRequest
{
    /// <summary>Hàng trong bảng giá. Bỏ trống với vật tư / đồ dùng.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn hàng.")]
    public int? OptionId { get; set; }

    /// <summary>Loại của dòng không có trong bảng giá: Supply, Equipment hoặc Other.</summary>
    public PurchaseGroup? Group { get; set; }

    [StringLength(120, ErrorMessage = "Tên tối đa 120 ký tự.")]
    public string? Name { get; set; }

    [Range(0, 100_000, ErrorMessage = "Số lượng phải từ 0 đến 100.000.")]
    public int Quantity { get; set; }

    [Range(0, 100_000_000, ErrorMessage = "Giá nhập phải từ 0 đến 100.000.000 đồng.")]
    public decimal? CostPrice { get; set; }

    [Range(0, 100_000_000, ErrorMessage = "Giá bán tối đa 100.000.000 đồng.")]
    public decimal SalePrice { get; set; }
}

/// <summary>Chủ shop ghi một lần đổi giá / đợt hoa về (POST /api/imports).</summary>
public class CreateImportRequest
{
    public DateOnly ImportDate { get; set; }

    [StringLength(120, ErrorMessage = "Nơi lấy hoa tối đa 120 ký tự.")]
    public string? Supplier { get; set; }

    [StringLength(300, ErrorMessage = "Ghi chú tối đa 300 ký tự.")]
    public string? Note { get; set; }

    [Required, MinLength(1, ErrorMessage = "Cần ít nhất một giá để lưu.")]
    [MaxLength(200, ErrorMessage = "Một lần lưu tối đa 200 dòng.")]
    public List<ImportLineRequest> Lines { get; set; } = [];
}
