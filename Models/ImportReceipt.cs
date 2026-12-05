namespace FlowerShop.Api.Models;

/// <summary>
/// Một lần đổi giá: thường là lúc hoa về (ghi giá nhập, giá bán mới, có thể kèm số lượng mua về),
/// hoặc khi chủ shop sửa giá trực tiếp. Các phiếu chính là lịch sử giá của từng kiểu bán.
/// </summary>
public class ImportReceipt
{
    public int Id { get; set; }

    /// <summary>Mã phiếu hiển thị, suy ra từ Id nên không lưu trong database.</summary>
    public string Code => $"PN-{1000 + Id}";

    /// <summary>Ngày hoa về / ngày đổi giá (theo giờ Việt Nam), có thể ghi lùi ngày.</summary>
    public DateOnly ImportDate { get; set; }

    /// <summary>Nơi lấy hoa: nhà vườn, chợ đầu mối...</summary>
    public string? Supplier { get; set; }

    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<ImportLine> Lines { get; set; } = [];
}

public class ImportLine
{
    public int Id { get; set; }

    public int ReceiptId { get; set; }

    public int OptionId { get; set; }

    public ProductOption Option { get; set; } = null!;

    /// <summary>Số lượng mua về (để chủ shop tự theo dõi tiền nhập). Bằng 0 nghĩa là chỉ đổi giá.</summary>
    public int Quantity { get; set; }

    /// <summary>Giá nhập một đơn vị. Bắt buộc khi có số lượng.</summary>
    public decimal? CostPrice { get; set; }

    public decimal SalePrice { get; set; }

    // Giá trước phiếu này: để xem thay đổi giá và hoàn tác khi hủy phiếu.
    public decimal PreviousSalePrice { get; set; }

    public decimal? PreviousCostPrice { get; set; }
}
