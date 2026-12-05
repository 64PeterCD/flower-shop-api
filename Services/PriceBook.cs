using FlowerShop.Api.Data;
using FlowerShop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Services;

/// <summary>Ghi phiếu nhập và cập nhật giá / tồn kho; dùng cho phiếu nhập và cho việc sửa giá trực tiếp.</summary>
public class PriceBook(AppDbContext db)
{
    /// <summary>
    /// Lưu phiếu rồi cập nhật từng mặt hàng. Gọi bên trong một transaction.
    /// Mỗi dòng phải có ProductId trỏ tới sản phẩm tồn tại; giá cũ được chụp lại vào dòng phiếu.
    /// </summary>
    public async Task<ImportReceipt> RecordAsync(ImportReceipt receipt)
    {
        var ids = receipt.Lines.Select(line => line.ProductId).ToList();
        var current = await db.Products.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        foreach (var line in receipt.Lines)
        {
            line.PreviousSalePrice = current[line.ProductId].Price;
            line.PreviousCostPrice = current[line.ProductId].CostPrice;
        }

        db.ImportReceipts.Add(receipt);
        await db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        foreach (var line in receipt.Lines)
        {
            // Cộng tồn bằng một câu UPDATE để không ghi đè lượng vừa trừ do khách đặt cùng lúc.
            var quantity = line.Quantity;
            var sale = line.SalePrice;
            var cost = line.CostPrice ?? current[line.ProductId].CostPrice;
            await db.Products
                .Where(p => p.Id == line.ProductId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(p => p.Stock, p => p.Stock + quantity)
                    .SetProperty(p => p.Price, sale)
                    .SetProperty(p => p.CostPrice, cost)
                    .SetProperty(p => p.PriceUpdatedAt, now));
        }

        return receipt;
    }
}
