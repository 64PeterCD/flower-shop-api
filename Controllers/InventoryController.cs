using FlowerShop.Api.Data;
using FlowerShop.Api.Dtos;
using FlowerShop.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Controllers;

/// <summary>Kho và giá nhìn từ phía chủ shop (có giá nhập, kể cả mặt hàng đang ẩn).</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = UserRoles.Admin)]
public class InventoryController(AppDbContext db) : ControllerBase
{
    /// <summary>GET /api/inventory — mọi mặt hàng kèm giá nhập gần nhất và ngày nhập cuối.</summary>
    [HttpGet]
    public async Task<ActionResult<List<InventoryItemDto>>> GetAll()
    {
        var products = await db.Products.AsNoTracking().Include(p => p.Category)
            .OrderBy(p => p.CategoryId).ThenBy(p => p.Name)
            .ToListAsync();

        var lastImports = await db.ImportReceipts
            .SelectMany(r => r.Lines.Where(l => l.Quantity > 0), (r, l) => new { l.ProductId, r.ImportDate })
            .GroupBy(x => x.ProductId)
            .Select(g => new { ProductId = g.Key, Date = g.Max(x => x.ImportDate) })
            .ToDictionaryAsync(x => x.ProductId, x => x.Date);

        return products
            .Select(p => InventoryItemDto.From(p, lastImports.TryGetValue(p.Id, out var date) ? date : null))
            .ToList();
    }

    /// <summary>GET /api/inventory/{id}/history — lịch sử giá nhập / giá bán của một mặt hàng, mới nhất trước.</summary>
    [HttpGet("{id:int}/history")]
    public async Task<ActionResult<List<PriceHistoryDto>>> History(int id)
    {
        if (!await db.Products.AnyAsync(p => p.Id == id))
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Không tìm thấy mặt hàng", detail: $"Không có mặt hàng mã {id}.");
        }

        var receipts = await db.ImportReceipts.AsNoTracking()
            .Include(r => r.Lines.Where(l => l.ProductId == id))
            .Where(r => r.Lines.Any(l => l.ProductId == id))
            .OrderByDescending(r => r.Id)
            .Take(100)
            .ToListAsync();

        return receipts
            .Select(r =>
            {
                var line = r.Lines[0];
                return new PriceHistoryDto(r.Id, r.Code, r.ImportDate, r.CreatedAt, line.Quantity, line.CostPrice,
                    line.SalePrice, line.PreviousSalePrice, r.Supplier, r.Note);
            })
            .ToList();
    }
}
