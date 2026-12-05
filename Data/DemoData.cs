using FlowerShop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Data;

/// <summary>Hoa mẫu để xem thử bảng giá (lệnh `dotnet run -- seed-demo`). Chỉ thêm khi chưa có loại hoa nào.</summary>
public static class DemoData
{
    public static async Task<int> AddAsync(AppDbContext db)
    {
        if (await db.Products.AnyAsync())
            return 0;

        var now = DateTime.UtcNow;
        Product Make(int category, string name, string flowers, string color, string description, params (string Unit, string? Label, decimal Price, decimal? Cost)[] options) => new()
        {
            CategoryId = category,
            Name = name,
            Flowers = flowers,
            PetalColor = color,
            Description = description,
            Options = options.Select((o, i) => new ProductOption
            {
                Unit = o.Unit,
                Label = o.Label,
                Price = o.Price,
                CostPrice = o.Cost,
                PriceUpdatedAt = now,
                SortOrder = i,
            }).ToList(),
        };

        var products = new List<Product>
        {
            Make(1, "Hồng đỏ Đà Lạt", "Hồng đỏ", "#c2274b", "Thân dài, cánh dày, nở bền.",
                ("cành", null, 12000, 7000), ("bó", "10 cành", 110000, 70000), ("bó", "20 cành", 210000, 140000)),
            Make(1, "Hồng kem", "Hồng kem", "#f0d9bd", "Sắc kem nhẹ nhàng, hợp phối bó cưới.",
                ("cành", null, 14000, 8000), ("bó", "10 cành", 130000, 80000)),
            Make(1, "Cúc mẫu đơn trắng", "Cúc mẫu đơn", "#ece8dc", "Bông tròn đầy, giữ tươi lâu.",
                ("cành", null, 15000, 9000), ("bó", "10 cành", 140000, 90000)),
            Make(1, "Hướng dương", "Hướng dương", "#f2b01e", "Bông lớn, rực rỡ, một cành đã đẹp.",
                ("cành", null, 25000, 15000), ("bó", "5 cành", 115000, 75000)),
            Make(1, "Cát tường", "Cát tường", "#d9b8e8", "Nhiều màu, cắm bình được lâu.",
                ("cành", null, 10000, 6000), ("bó", "10 cành", 90000, 60000)),
            Make(1, "Baby trắng", "Baby trắng", "#f5f5f0", "Điểm xuyết cho bó hoa thêm bồng.",
                ("bó", null, 60000, 35000)),
            Make(1, "Tulip hồng", "Tulip", "#f09ab5", "Nhập theo mùa, số lượng ít.",
                ("cành", null, 35000, 24000)),
            Make(2, "Bó hồng đỏ Tình Yêu", "Hồng đỏ, baby trắng, lá bạc", "#c2274b", "Gói giấy kraft, kèm thiệp viết tay.",
                ("bó", "nhỏ", 350000, 200000), ("bó", "lớn", 550000, 320000)),
            Make(2, "Bó hướng dương Nắng Sớm", "Hướng dương, cúc tana, lá bạc", "#f2b01e", "Tặng bạn bè, chúc mừng tốt nghiệp.",
                ("bó", null, 380000, 220000)),
            Make(2, "Bó tulip Hồng Pastel", "Tulip hồng, lá eucalyptus", "#f09ab5", "Tông hồng phấn dịu dàng.",
                ("bó", null, 520000, 330000)),
            Make(3, "Giỏ hoa Cẩm Tú Cầu", "Cẩm tú cầu xanh, hồng phấn, cúc mẫu đơn", "#8fa8e8", "Giỏ mây cắm sẵn, đầy đặn.",
                ("giỏ", null, 650000, 400000)),
            Make(3, "Hộp hoa Mùa Xuân", "Hồng spray, cát tường", "#e58bb8", "Hộp tròn gọn nhẹ, dễ mang đi tặng.",
                ("hộp", null, 590000, 350000)),
            Make(4, "Kệ hoa Phát Tài", "Đồng tiền cam, hồng vàng, lan vũ nữ", "#ee8a33", "Giao và dựng tận nơi.",
                ("kệ", "2 tầng", 1200000, 750000), ("kệ", "3 tầng", 1600000, 1000000)),
            Make(5, "Hoa cầm tay Thiên Thần", "Hồng trắng, baby, lá bạc", "#efd9de", "Kèm hoa cài áo chú rể. Hẹn trước 3 ngày.",
                ("bó", null, 850000, 500000)),
            Make(6, "Kệ hoa viếng Thanh Thản", "Cúc trắng, lay ơn trắng, lan", "#e8e6f0", "Trang nghiêm, giao trong ngày.",
                ("kệ", null, 900000, 550000)),
        };

        // Một mẫu tạm hết để thấy cách bảng giá hiển thị.
        products.Single(p => p.Name == "Bó tulip Hồng Pastel").IsSoldOut = true;

        db.Products.AddRange(products);
        await db.SaveChangesAsync();
        return products.Count;
    }
}
