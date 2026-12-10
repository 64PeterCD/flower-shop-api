using FlowerShop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Data;

/// <summary>Dữ liệu ban đầu ghi cùng migration: danh mục và thông tin shop mặc định. Hoa mẫu nằm ở DemoData (lệnh seed-demo).</summary>
public static class SeedData
{
    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Slug = "hoa-tuoi", Name = "Hoa tươi", Description = "Mua lẻ theo cành hoặc cả bó, tự phối theo ý.", PetalColor = "#e05a7a" },
            new Category { Id = 2, Slug = "bo-hoa", Name = "Bó hoa", Description = "Bó gói sẵn cho sinh nhật, kỷ niệm, tặng người thương.", PetalColor = "#d9506f" },
            new Category { Id = 3, Slug = "gio-hop", Name = "Giỏ, hộp và lẵng", Description = "Hoa cắm sẵn, đặt lên bàn là đẹp.", PetalColor = "#8fa8e8" },
            new Category { Id = 4, Slug = "khai-truong", Name = "Hoa khai trương", Description = "Kệ hoa chúc mừng trước cửa hàng.", PetalColor = "#ee8a33" },
            new Category { Id = 5, Slug = "hoa-cuoi", Name = "Hoa cưới", Description = "Hoa cầm tay, hoa cài áo cho ngày trọng đại.", PetalColor = "#e9c9d2" },
            new Category { Id = 6, Slug = "hoa-chia-buon", Name = "Hoa chia buồn", Description = "Kệ hoa, vòng hoa viếng trang nghiêm.", PetalColor = "#e8e6f0" },
            new Category { Id = 7, Slug = "phu-kien", Name = "Phụ kiện và quà", Description = "Gấu bông, bình cắm, thiệp và quà đi kèm.", PetalColor = "#c9a0dc" });

        modelBuilder.Entity<ShopSettings>().HasData(new ShopSettings
        {
            Id = Models.ShopSettings.SingletonId,
            Name = "Sắc Hoa",
            Tagline = "Hoa tươi về mỗi sáng",
            AcceptingOrders = true,
            DeliveryEnabled = true,
            UpdatedAt = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc),
        });
    }
}
