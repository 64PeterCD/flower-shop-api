using FlowerShop.Api.Data;
using FlowerShop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Services;

/// <summary>Ghi một lần đổi giá (phiếu) và cập nhật giá các kiểu bán; dùng cho "Đổi giá" và cho việc sửa giá trong form hoa.</summary>
public class PriceBook(AppDbContext db)
{
    /// <summary>
    /// Lưu phiếu rồi cập nhật giá. Gọi bên trong một transaction.
    /// Mỗi dòng phải có OptionId trỏ tới kiểu bán tồn tại; giá cũ được chụp lại vào dòng phiếu để xem lịch sử và hoàn tác.
    /// </summary>
    public async Task<ImportReceipt> RecordAsync(ImportReceipt receipt)
    {
        var ids = receipt.Lines.Select(line => line.OptionId).ToList();
        var current = await db.ProductOptions.AsNoTracking()
            .Where(o => ids.Contains(o.Id))
            .ToDictionaryAsync(o => o.Id);

        foreach (var line in receipt.Lines)
        {
            line.PreviousSalePrice = current[line.OptionId].Price;
            line.PreviousCostPrice = current[line.OptionId].CostPrice;
        }

        db.ImportReceipts.Add(receipt);
        await db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        foreach (var line in receipt.Lines)
        {
            var sale = line.SalePrice;
            var cost = line.CostPrice ?? current[line.OptionId].CostPrice;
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
