using FlowerShop.Api.Data;
using FlowerShop.Api.Dtos;
using FlowerShop.Api.Models;
using FlowerShop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Controllers;

/// <summary>Các lần đổi giá / đợt hoa về. Toàn bộ chỉ dành cho chủ shop vì chứa giá nhập.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = UserRoles.Admin)]
public class ImportsController(AppDbContext db, PriceBook priceBook) : ControllerBase
{
    /// <summary>GET /api/imports — 200 lần gần nhất, mới nhất trước.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ImportReceiptDto>>> GetAll()
    {
        var receipts = await Query().OrderByDescending(r => r.Id).Take(200).ToListAsync();
        var latest = await LatestReceiptPerOptionAsync();
        return receipts.Select(r => ImportReceiptDto.From(r, CanUndo(r, latest))).ToList();
    }

    /// <summary>GET /api/imports/{id}</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ImportReceiptDto>> GetById(int id)
    {
        var receipt = await Query().FirstOrDefaultAsync(r => r.Id == id);
        return receipt is null ? ReceiptNotFound(id) : ImportReceiptDto.From(receipt, CanUndo(receipt, await LatestReceiptPerOptionAsync()));
    }

    /// <summary>POST /api/imports — lưu giá mới (giá bán, giá nhập, có thể kèm số lượng mua về) và ghi lịch sử.</summary>
    [HttpPost]
    public async Task<ActionResult<ImportReceiptDto>> Create(CreateImportRequest request)
    {
        var today = ShopRules.TodayInVietnam;
        if (request.ImportDate == default)
            ModelState.AddModelError(nameof(request.ImportDate), "Vui lòng nhập ngày.");
        else if (request.ImportDate > today)
            ModelState.AddModelError(nameof(request.ImportDate), "Ngày không được ở tương lai.");
        else if (request.ImportDate < today.AddYears(-1))
            ModelState.AddModelError(nameof(request.ImportDate), "Chỉ ghi lùi tối đa một năm.");

        if (request.Lines.Where(l => l.OptionId != null).GroupBy(l => l.OptionId).Any(g => g.Count() > 1))
            ModelState.AddModelError(nameof(request.Lines), "Một cách bán chỉ nên có một dòng.");

        if (request.Lines.Any(l => l.Quantity > 0 && l.CostPrice is null))
            ModelState.AddModelError(nameof(request.Lines), "Dòng có số lượng cần có giá nhập.");

        foreach (var line in request.Lines.Where(l => l.OptionId == null))
        {
            if (ShopRules.Clean(line.Name) is null || line.Group is null or PurchaseGroup.Goods || line.Quantity <= 0 || line.CostPrice is null)
            {
                ModelState.AddModelError(nameof(request.Lines), "Vật tư, đồ dùng cần có loại, tên, số lượng và giá.");
                break;
            }
        }

        if (request.Lines.Any(l => l.OptionId != null && l.SalePrice < 500))
            ModelState.AddModelError(nameof(request.Lines), "Giá bán tối thiểu 500đ.");

        var ids = request.Lines.Where(l => l.OptionId != null).Select(l => l.OptionId!.Value).Distinct().ToList();
        var found = await db.ProductOptions.Where(o => ids.Contains(o.Id)).Select(o => o.Id).ToListAsync();
        if (ids.Except(found).Any())
            ModelState.AddModelError(nameof(request.Lines), "Có hoa vừa bị xóa. Tải lại trang rồi thử lại.");

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        ImportReceipt receipt;
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            receipt = await priceBook.RecordAsync(new ImportReceipt
            {
                ImportDate = request.ImportDate,
                Supplier = ShopRules.Clean(request.Supplier),
                Note = ShopRules.Clean(request.Note),
                Lines = request.Lines.Select(l => new ImportLine
                {
                    OptionId = l.OptionId,
                    Group = l.Group ?? PurchaseGroup.Goods,
                    ItemName = l.OptionId == null ? ShopRules.Clean(l.Name)! : string.Empty, // hàng bán: PriceBook tự điền
                    Quantity = l.Quantity,
                    CostPrice = l.CostPrice,
                    SalePrice = l.OptionId == null ? 0 : l.SalePrice,
                }).ToList(),
            });
            await transaction.CommitAsync();
        }

        var saved = await Query().FirstAsync(r => r.Id == receipt.Id);
        return CreatedAtAction(nameof(GetById), new { id = receipt.Id }, ImportReceiptDto.From(saved, canUndo: true));
    }

    /// <summary>
    /// DELETE /api/imports/{id} — hoàn tác lần lưu nhầm: trả lại giá cũ.
    /// Chỉ được khi chưa có lần đổi giá nào mới hơn cho các cách bán đó.
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Undo(int id)
    {
        var receipt = await db.ImportReceipts.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == id);
        if (receipt is null)
            return ReceiptNotFound(id);

        if (!CanUndo(receipt, await LatestReceiptPerOptionAsync()))
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Không thể hoàn tác",
                detail: "Đã có lần đổi giá mới hơn cho một số hoa trong lần này. Hãy đổi giá lại cho đúng.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var now = DateTime.UtcNow;

        foreach (var line in receipt.Lines.Where(l => l.OptionId != null))
        {
            var previousSale = line.PreviousSalePrice;
            var previousCost = line.PreviousCostPrice;
            await db.ProductOptions
                .Where(o => o.Id == line.OptionId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(o => o.Price, previousSale)
                    .SetProperty(o => o.CostPrice, previousCost)
                    .SetProperty(o => o.PriceUpdatedAt, now));
        }

        db.ImportReceipts.Remove(receipt);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return NoContent();
    }

    private IQueryable<ImportReceipt> Query() => db.ImportReceipts.AsNoTracking().Include(r => r.Lines);

    private Task<Dictionary<int, int>> LatestReceiptPerOptionAsync() =>
        db.ImportLines
            .Where(l => l.OptionId != null)
            .GroupBy(l => l.OptionId!.Value)
            .Select(g => new { OptionId = g.Key, ReceiptId = g.Max(l => l.ReceiptId) })
            .ToDictionaryAsync(x => x.OptionId, x => x.ReceiptId);

    private static bool CanUndo(ImportReceipt receipt, Dictionary<int, int> latest) =>
        receipt.Lines.All(line => line.OptionId == null || latest.GetValueOrDefault(line.OptionId.Value) == receipt.Id);

    private ObjectResult ReceiptNotFound(int id) => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Không tìm thấy",
        detail: $"Không có lần đổi giá nào với mã {id}.");
}
