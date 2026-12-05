using System.ComponentModel.DataAnnotations;
using FlowerShop.Api.Models;

namespace FlowerShop.Api.Dtos;

// Các DTO trong file này chứa GIÁ NHẬP nên chỉ được trả về từ endpoint [Authorize(Roles = Admin)].

/// <summary>Một mặt hàng nhìn từ phía chủ shop.</summary>
public record InventoryItemDto(ProductDto Product, decimal? CostPrice, bool IsHidden, DateOnly? LastImportDate)
{
    public static InventoryItemDto From(Product product, DateOnly? lastImportDate) =>
        new(ProductDto.From(product), product.CostPrice, product.IsHidden, lastImportDate);
}

/// <summary>Một mốc trong lịch sử giá của một mặt hàng.</summary>
public record PriceHistoryDto(
    int ReceiptId,
    string ReceiptCode,
    DateOnly ImportDate,
    DateTime CreatedAt,
    int Quantity,
    decimal? CostPrice,
    decimal SalePrice,
    decimal PreviousSalePrice,
    string? Supplier,
    string? Note);

public record ImportLineDto(
    int ProductId,
    string ProductName,
    string Unit,
    int Quantity,
    decimal? CostPrice,
    decimal SalePrice,
    decimal PreviousSalePrice,
    decimal? PreviousCostPrice)
{
    public static ImportLineDto From(ImportLine line) => new(
        line.ProductId,
        line.Product.Name,
        line.Product.Unit,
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
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn loại hoa.")]
    public int ProductId { get; set; }

    [Range(0, 100_000, ErrorMessage = "Số lượng phải từ 0 đến 100.000.")]
    public int Quantity { get; set; }

    [Range(0, 100_000_000, ErrorMessage = "Giá nhập phải từ 0 đến 100.000.000 đồng.")]
    public decimal? CostPrice { get; set; }

    [Range(500, 100_000_000, ErrorMessage = "Giá bán phải từ 500 đến 100.000.000 đồng.")]
    public decimal SalePrice { get; set; }
}

/// <summary>Chủ shop ghi một đợt nhập hoa (POST /api/imports).</summary>
public class CreateImportRequest
{
    public DateOnly ImportDate { get; set; }

    [StringLength(120, ErrorMessage = "Nơi nhập tối đa 120 ký tự.")]
    public string? Supplier { get; set; }

    [StringLength(300, ErrorMessage = "Ghi chú tối đa 300 ký tự.")]
    public string? Note { get; set; }

    [Required, MinLength(1, ErrorMessage = "Phiếu nhập cần ít nhất một loại hoa.")]
    [MaxLength(100, ErrorMessage = "Một phiếu tối đa 100 dòng.")]
    public List<ImportLineRequest> Lines { get; set; } = [];
}
