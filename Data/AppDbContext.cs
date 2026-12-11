using FlowerShop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ProductOption> ProductOptions => Set<ProductOption>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<User> Users => Set<User>();

    public DbSet<ImportReceipt> ImportReceipts => Set<ImportReceipt>();

    public DbSet<ImportLine> ImportLines => Set<ImportLine>();

    public DbSet<ShopSettings> ShopSettings => Set<ShopSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(c => c.Slug).HasMaxLength(60);
            entity.HasIndex(c => c.Slug).IsUnique();
            entity.Property(c => c.Name).HasMaxLength(80);
            entity.Property(c => c.Description).HasMaxLength(300);
            entity.Property(c => c.PetalColor).HasMaxLength(7);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(p => p.Name).HasMaxLength(120);
            entity.Property(p => p.Description).HasMaxLength(500);
            entity.Property(p => p.Flowers).HasMaxLength(200);
            entity.Property(p => p.PetalColor).HasMaxLength(7);
            entity.Property(p => p.ImageUrl).HasMaxLength(200);
            entity.Property(p => p.Occasions).HasDefaultValueSql("'{}'::text[]");

            // Không cho xóa danh mục còn hoa.
            entity.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductOption>(entity =>
        {
            entity.Property(o => o.Unit).HasMaxLength(20);
            entity.Property(o => o.Label).HasMaxLength(40);
            entity.Property(o => o.Price).HasPrecision(18, 0);
            entity.Property(o => o.CostPrice).HasPrecision(18, 0);
            entity.Ignore(o => o.DisplayName);

            // Xóa loại hoa thì xóa luôn các kiểu bán của nó.
            entity.HasOne(o => o.Product)
                .WithMany(p => p.Options)
                .HasForeignKey(o => o.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.Property(o => o.CustomerName).HasMaxLength(100);
            entity.Property(o => o.FinalAmount).HasPrecision(12, 0);
            entity.HasIndex(o => o.SoldAt);
            entity.Property(o => o.Phone).HasMaxLength(20);
            entity.Property(o => o.Address).HasMaxLength(250);
            entity.Property(o => o.ReceiverName).HasMaxLength(100);
            entity.Property(o => o.ReceiverPhone).HasMaxLength(20);
            entity.Property(o => o.DeliverySlot).HasMaxLength(30);
            entity.Property(o => o.Occasion).HasMaxLength(40);
            entity.Property(o => o.Budget).HasPrecision(18, 0);
            entity.Property(o => o.ColorPreference).HasMaxLength(80);
            entity.Property(o => o.CardMessage).HasMaxLength(300);
            entity.Property(o => o.Note).HasMaxLength(500);
            entity.Property(o => o.ShopNote).HasMaxLength(500);

            // Lưu enum dạng chữ ("New", "Delivery"...) cho dễ đọc khi xem bảng.
            entity.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(o => o.Fulfillment).HasConversion<string>().HasMaxLength(20);

            entity.Ignore(o => o.Code);
            entity.HasIndex(o => o.Status);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.Property(i => i.ProductName).HasMaxLength(120);
            entity.Property(i => i.OptionName).HasMaxLength(70);
            entity.Property(i => i.UnitPrice).HasPrecision(18, 0);

            entity.HasOne<Order>()
                .WithMany(o => o.Items)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // Đơn đã chép tên + giá nên xóa hoa vẫn giữ được đơn; chỉ bỏ liên kết.
            entity.HasOne<Product>()
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne<ProductOption>()
                .WithMany()
                .HasForeignKey(i => i.OptionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.Phone).HasMaxLength(20);
            entity.HasIndex(u => u.Phone).IsUnique();
            entity.Property(u => u.DisplayName).HasMaxLength(60);
            entity.Property(u => u.PasswordHash).HasMaxLength(200);
            entity.Property(u => u.Role).HasMaxLength(20);
        });

        modelBuilder.Entity<ImportReceipt>(entity =>
        {
            entity.Property(r => r.Supplier).HasMaxLength(120);
            entity.Property(r => r.Note).HasMaxLength(300);
            entity.Ignore(r => r.Code);
            entity.HasIndex(r => r.ImportDate);
        });

        modelBuilder.Entity<ImportLine>(entity =>
        {
            entity.Property(l => l.Group).HasConversion<string>().HasMaxLength(20);
            entity.Property(l => l.ItemName).HasMaxLength(120);
            entity.Property(l => l.OptionName).HasMaxLength(120);
            entity.Property(l => l.CostPrice).HasPrecision(18, 0);
            entity.Property(l => l.SalePrice).HasPrecision(18, 0);
            entity.Property(l => l.PreviousCostPrice).HasPrecision(18, 0);
            entity.Property(l => l.PreviousSalePrice).HasPrecision(18, 0);

            entity.HasOne<ImportReceipt>()
                .WithMany(r => r.Lines)
                .HasForeignKey(l => l.ReceiptId)
                .OnDelete(DeleteBehavior.Cascade);

            // Xóa hàng khỏi bảng giá không được làm mất tiền đã chi trong phiếu: chỉ bỏ liên kết.
            entity.HasOne(l => l.Option)
                .WithMany()
                .HasForeignKey(l => l.OptionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ShopSettings>(entity =>
        {
            entity.Property(s => s.Id).ValueGeneratedNever();
            entity.Property(s => s.Name).HasMaxLength(80);
            entity.Property(s => s.Tagline).HasMaxLength(120);
            entity.Property(s => s.Phone).HasMaxLength(20);
            entity.Property(s => s.ZaloPhone).HasMaxLength(20);
            entity.Property(s => s.Address).HasMaxLength(200);
            entity.Property(s => s.OpeningHours).HasMaxLength(120);
            entity.Property(s => s.DeliveryNote).HasMaxLength(300);
            entity.Property(s => s.PaymentQrUrl).HasMaxLength(200);
            entity.Property(s => s.PaymentInfo).HasMaxLength(200);
            entity.Property(s => s.BankBin).HasMaxLength(6);
            entity.Property(s => s.BankAccount).HasMaxLength(19);
            entity.Property(s => s.LogoUrl).HasMaxLength(200);
            entity.Property(s => s.MapUrl).HasMaxLength(500);
            entity.Property(s => s.Highlights).HasMaxLength(300);
            entity.Property(s => s.Policy).HasMaxLength(6000);
            entity.Property(s => s.GoogleRating).HasPrecision(2, 1);
        });

        SeedData.Apply(modelBuilder);
    }
}
