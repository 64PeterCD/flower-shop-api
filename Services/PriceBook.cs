using FlowerShop.Api.Data;
using FlowerShop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Services;

/// <summary>Ghi một lần đổi giá (phiếu) và cập nhật giá các kiểu bán; dùng cho "Đổi giá" và cho việc sửa giá trong form hoa.</summary>
public class PriceBook(AppDbContext db)
{
    /// <summary>
    /// Lưu phiếu rồi cập nhật giá. Gọi bên trong một transaction.
    /// Dòng có OptionId phải trỏ tới kiểu bán tồn tại; giá cũ được chụp lại vào dòng phiếu để xem lịch sử và hoàn tác.
    /// </summary>
    public async Task<ImportReceipt> RecordAsync(ImportReceipt receipt)
    {
        var ids = receipt.Lines.Where(line => line.OptionId != null).Select(line => line.OptionId!.Value).ToList();
        var current = await db.ProductOptions.AsNoTracking().Include(o => o.Product)
            .Where(o => ids.Contains(o.Id))
            .ToDictionaryAsync(o => o.Id);

        var priced = receipt.Lines.Where(line => line.OptionId != null).ToList();
        foreach (var line in priced)
        {
            var option = current[line.OptionId!.Value];
            line.Group = PurchaseGroup.Goods;
            line.ItemName = option.Product.Name;
            line.OptionName = option.DisplayName;
            line.PreviousSalePrice = option.Price;
            line.PreviousCostPrice = option.CostPrice;
        }

        db.ImportReceipts.Add(receipt);
        await db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        foreach (var line in priced)
        {
            var sale = line.SalePrice;
            var cost = line.CostPrice ?? current[line.OptionId!.Value].CostPrice;
            await db.ProductOptions
                .Where(o => o.Id == line.OptionId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(o => o.Price, sale)
                    .SetProperty(o => o.CostPrice, cost)
                    .SetProperty(o => o.PriceUpdatedAt, now));
        }

        return receipt;
    }

    /// <summary>Xóa các phiếu không còn dòng nào (sau khi xóa hoa / xóa kiểu bán).</summary>
    public Task RemoveEmptyReceiptsAsync() =>
        db.ImportReceipts.Where(r => !r.Lines.Any()).ExecuteDeleteAsync();
}
