namespace FlowerShop.Api.Models;

/// <summary>Loại của một dòng phiếu nhập, để chủ shop biết tiền đi vào đâu.</summary>
public enum PurchaseGroup
{
    /// <summary>Hàng bán cho khách (hoa, phụ kiện... có trong bảng giá).</summary>
    Goods,

    /// <summary>Vật tư, nguyên liệu: giấy gói, ruy băng, xốp cắm...</summary>
    Supply,

    /// <summary>Kệ, dụng cụ, đồ dùng của shop.</summary>
    Equipment,

    /// <summary>Chi phí khác.</summary>
    Other,
}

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

    /// <summary>Cách bán trong bảng giá; null với vật tư / đồ dùng, hoặc khi hàng đó đã bị xóa.</summary>
    public int? OptionId { get; set; }

    public ProductOption? Option { get; set; }

    public PurchaseGroup Group { get; set; }

    /// <summary>Tên chụp lại lúc nhập, nên xóa hàng khỏi bảng giá thì phiếu cũ vẫn đủ.</summary>
    public string ItemName { get; set; } = string.Empty;

    public string? OptionName { get; set; }

    /// <summary>Số lượng mua về (để chủ shop tự theo dõi tiền nhập). Bằng 0 nghĩa là chỉ đổi giá.</summary>
    public int Quantity { get; set; }

    /// <summary>Giá nhập một đơn vị. Bắt buộc khi có số lượng.</summary>
    public decimal? CostPrice { get; set; }

    public decimal SalePrice { get; set; }

    // Giá trước phiếu này: để xem thay đổi giá và hoàn tác khi hủy phiếu.
    public decimal PreviousSalePrice { get; set; }

    public decimal? PreviousCostPrice { get; set; }
}
