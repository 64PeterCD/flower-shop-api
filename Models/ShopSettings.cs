namespace FlowerShop.Api.Models;

/// <summary>Thông tin shop hiện trên bảng giá (chỉ có một dòng, Id = 1). Chủ shop sửa ở mục Cửa hàng.</summary>
public class ShopSettings
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    public string Name { get; set; } = "Sắc Hoa";

    /// <summary>Một câu chào ngắn dưới tên shop, ví dụ "Hoa tươi về mỗi sáng".</summary>
    public string? Tagline { get; set; }

    public string? Phone { get; set; }

    /// <summary>Số Zalo để khách nhắn; để trống thì dùng số điện thoại.</summary>
    public string? ZaloPhone { get; set; }

    public string? Address { get; set; }

    public string? OpeningHours { get; set; }

    /// <summary>Ghi chú giao hàng, ví dụ "Giao trong xã, phí 20.000đ".</summary>
    public string? DeliveryNote { get; set; }

    /// <summary>Link Google Maps của shop, cho nút "Chỉ đường".</summary>
    public string? MapUrl { get; set; }

    /// <summary>Vài dòng cam kết hiện cạnh nút đặt hoa, mỗi dòng một ý (vd "Gọi xác nhận trước khi giao").</summary>
    public string? Highlights { get; set; }

    /// <summary>Chính sách đổi hoa, giao nhận, bảo mật do chủ shop viết; trống thì trang dùng bản mẫu.</summary>
    public string? Policy { get; set; }

    /// <summary>Điểm đánh giá trên Google Maps (chủ shop tự nhập), vd 5,0.</summary>
    public decimal? GoogleRating { get; set; }

    /// <summary>Số lượt đánh giá trên Google Maps.</summary>
    public int? GoogleReviewCount { get; set; }

    /// <summary>Logo riêng của shop (ảnh đã tải lên); để trống thì dùng hình mặc định.</summary>
    public string? LogoUrl { get; set; }

    /// <summary>Ảnh mã QR nhận chuyển khoản của shop, hiện cho khách mua tại quầy.</summary>
    public string? PaymentQrUrl { get; set; }

    /// <summary>Tên ngân hàng, số tài khoản, chủ tài khoản... để khách đối chiếu khi chuyển.</summary>
    public string? PaymentInfo { get; set; }

    /// <summary>Mã ngân hàng (BIN, 6 số) để app tự tạo VietQR có sẵn số tiền.</summary>
    public string? BankBin { get; set; }

    /// <summary>Số tài khoản nhận tiền; đi cùng <see cref="BankBin"/>.</summary>
    public string? BankAccount { get; set; }

    /// <summary>Tắt khi quá tải (Tết, 8/3...): khách vẫn xem bảng giá nhưng không gửi đơn được.</summary>
    public bool AcceptingOrders { get; set; } = true;

    /// <summary>Shop có giao tận nơi không; tắt thì khách chỉ chọn được "lấy tại shop".</summary>
    public bool DeliveryEnabled { get; set; } = true;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
