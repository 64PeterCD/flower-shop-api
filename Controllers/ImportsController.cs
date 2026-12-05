using FlowerShop.Api.Data;
using FlowerShop.Api.Dtos;
using FlowerShop.Api.Models;
using FlowerShop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Controllers;

/// <summary>Phiếu nhập hoa. Toàn bộ chỉ dành cho chủ shop vì chứa giá nhập.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = UserRoles.Admin)]
public class ImportsController(AppDbContext db, PriceBook priceBook) : ControllerBase
{
    /// <summary>GET /api/imports — 200 phiếu gần nhất, mới nhất trước.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ImportReceiptDto>>> GetAll()
    {
        var receipts = await db.ImportReceipts.AsNoTracking()
            .Include(r => r.Lines).ThenInclude(l => l.Product)
            .OrderByDescending(r => r.Id)
            .Take(200)
            .ToListAsync();

        var latest = await LatestReceiptPerProductAsync();
        return receipts.Select(r => ImportReceiptDto.From(r, CanUndo(r, latest))).ToList();
    }

    /// <summary>GET /api/imports/{id}</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ImportReceiptDto>> GetById(int id)
    {
        var receipt = await LoadAsync(id);
        return receipt is null ? ReceiptNotFound(id) : ImportReceiptDto.From(receipt, CanUndo(receipt, await LatestReceiptPerProductAsync()));
    }

    /// <summary>POST /api/imports — ghi đợt hoa về: cộng tồn kho, cập nhật giá nhập / giá bán, lưu lịch sử.</summary>
    [HttpPost]
    public async Task<ActionResult<ImportReceiptDto>> Create(CreateImportRequest request)
    {
        if (request.ImportDate == default)
            ModelState.AddModelError(nameof(request.ImportDate), "Vui lòng nhập ngày hoa về.");
        else if (request.ImportDate > ShopRules.TodayInVietnam)
            ModelState.AddModelError(nameof(request.ImportDate), "Ngày nhập không được ở tương lai.");

        if (request.Lines.GroupBy(l => l.ProductId).Any(g => g.Count() > 1))
            ModelState.AddModelError(nameof(request.Lines), "Một loại hoa chỉ nên có một dòng trong phiếu.");

        if (request.Lines.Any(l => l.Quantity > 0 && l.CostPrice is null))
            ModelState.AddModelError(nameof(request.Lines), "Dòng có số lượng cần có giá nhập.");

        var ids = request.Lines.Select(l => l.ProductId).Distinct().ToList();
        var found = await db.Products.Where(p => ids.Contains(p.Id)).Select(p => p.Id).ToListAsync();
        foreach (var missing in ids.Except(found))
            ModelState.AddModelError(nameof(request.Lines), $"Sản phẩm mã {missing} không tồn tại.");

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        await using var transaction = await db.Database.BeginTransactionAsync();

        var receipt = await priceBook.RecordAsync(new ImportReceipt
        {
            ImportDate = request.ImportDate,
            Supplier = Clean(request.Supplier),
            Note = Clean(request.Note),
            Lines = request.Lines.Select(l => new ImportLine
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                CostPrice = l.CostPrice,
                SalePrice = l.SalePrice,
            }).ToList(),
        });

        await transaction.CommitAsync();

        var saved = await LoadAsync(receipt.Id);
        return CreatedAtAction(nameof(GetById), new { id = receipt.Id }, ImportReceiptDto.From(saved!, canUndo: true));
    }

    /// <summary>
    /// DELETE /api/imports/{id} — hoàn tác phiếu nhập nhầm: trừ lại tồn kho và trả giá cũ.
    /// Chỉ được khi chưa có phiếu mới hơn cho các loại hoa đó và hàng chưa bán bớt.
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Undo(int id)
    {
        var receipt = await db.ImportReceipts.Include(r => r.Lines).ThenInclude(l => l.Product).FirstOrDefaultAsync(r => r.Id == id);
        if (receipt is null)
            return ReceiptNotFound(id);

        if (!CanUndo(receipt, await LatestReceiptPerProductAsync()))
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Không thể hủy phiếu",
                detail: "Đã có phiếu mới hơn cho một số loại hoa trong phiếu này. Hãy ghi một phiếu mới để sửa giá.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var now = DateTime.UtcNow;

        foreach (var line in receipt.Lines)
        {
            var quantity = line.Quantity;
            var previousSale = line.PreviousSalePrice;
            var previousCost = line.PreviousCostPrice;
            var updated = await db.Products
                .Where(p => p.Id == line.ProductId && p.Stock >= quantity)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(p => p.Stock, p => p.Stock - quantity)
                    .SetProperty(p => p.Price, previousSale)
                    .SetProperty(p => p.CostPrice, previousCost)
                    .SetProperty(p => p.PriceUpdatedAt, now));

            if (updated == 0)
            {
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Không thể hủy phiếu",
                    detail: $"\"{line.Product.Name}\" đã bán bớt nên không trừ lại đủ {quantity}. Hãy ghi một phiếu mới để sửa.");
            }
        }

        db.ImportReceipts.Remove(receipt);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return NoContent();
    }

    private Task<ImportReceipt?> LoadAsync(int id) =>
        db.ImportReceipts.AsNoTracking().Include(r => r.Lines).ThenInclude(l => l.Product).FirstOrDefaultAsync(r => r.Id == id);

    private Task<Dictionary<int, int>> LatestReceiptPerProductAsync() =>
        db.ImportLines
            .GroupBy(l => l.ProductId)
            .Select(g => new { ProductId = g.Key, ReceiptId = g.Max(l => l.ReceiptId) })
            .ToDictionaryAsync(x => x.ProductId, x => x.ReceiptId);

    private static bool CanUndo(ImportReceipt receipt, Dictionary<int, int> latest) =>
        receipt.Lines.All(line => latest.GetValueOrDefault(line.ProductId) == receipt.Id);

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private ObjectResult ReceiptNotFound(int id) => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Không tìm thấy phiếu nhập",
        detail: $"Không có phiếu nhập nào với mã {id}.");
}
