using FlowerShop.Api.Data;
using FlowerShop.Api.Dtos;
using FlowerShop.Api.Models;
using FlowerShop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Controllers;

/// <summary>Quản lý hoa và giá (có giá nhập) — chỉ chủ shop. Khách xem bảng giá qua GET /api/menu.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = UserRoles.Admin)]
public class ProductsController(AppDbContext db, PriceBook priceBook, ImageStore images) : ControllerBase
{
    /// <summary>GET /api/products — mọi loại hoa (kể cả ngừng bán) kèm giá nhập và ngày hoa về gần nhất.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ProductAdminDto>>> GetAll()
    {
        var products = await Query().OrderBy(p => p.CategoryId).ThenBy(p => p.Name).ToListAsync();
        var lastImports = await LastImportDatesAsync();
        return products.Select(p => ProductAdminDto.From(p, lastImports.GetValueOrDefault(p.Id))).ToList();
    }

    /// <summary>GET /api/products/{id}</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductAdminDto>> GetById(int id)
    {
        var product = await Query().FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return ProductNotFound(id);

        var lastImports = await LastImportDatesAsync(id);
        return ProductAdminDto.From(product, lastImports.GetValueOrDefault(id));
    }

    /// <summary>POST /api/products — thêm loại hoa cùng các cách bán (cành, bó...).</summary>
    [HttpPost]
    public async Task<ActionResult<ProductAdminDto>> Create(ProductRequest request)
    {
        await ValidateAsync(request, existing: null);
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var now = DateTime.UtcNow;
        var product = new Product();
        ApplyFields(request, product);
        product.Options = request.Options.Select((o, index) => new ProductOption
        {
            Unit = o.Unit,
            Label = ShopRules.Clean(o.Label),
            Price = o.Price,
            CostPrice = o.CostPrice,
            PriceUpdatedAt = now,
            SortOrder = index,
        }).ToList();

        db.Products.Add(product);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, await LoadDtoAsync(product.Id));
    }

    /// <summary>
    /// PUT /api/products/{id} — sửa thông tin và các cách bán. Cách bán có Id thì sửa, không Id thì thêm,
    /// cách bán cũ không còn trong danh sách thì xóa. Đổi giá ở đây cũng được ghi vào lịch sử giá.
    /// </summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductAdminDto>> Update(int id, ProductRequest request)
    {
        var product = await db.Products.Include(p => p.Options).FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return ProductNotFound(id);

        await ValidateAsync(request, product);
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var oldImage = product.ImageUrl;
        ApplyFields(request, product);

        var now = DateTime.UtcNow;
        var priceLines = new List<ImportLine>();
        var keep = request.Options.Where(o => o.Id is not null).Select(o => o.Id!.Value).ToHashSet();
        var removed = product.Options.Where(o => !keep.Contains(o.Id)).ToList();
        db.ProductOptions.RemoveRange(removed);

        for (var index = 0; index < request.Options.Count; index++)
        {
            var input = request.Options[index];
            var option = input.Id is null ? null : product.Options.First(o => o.Id == input.Id);

            if (option is null)
            {
                product.Options.Add(new ProductOption
                {
                    Unit = input.Unit,
                    Label = ShopRules.Clean(input.Label),
                    Price = input.Price,
                    CostPrice = input.CostPrice,
                    PriceUpdatedAt = now,
                    SortOrder = index,
                });
                continue;
            }

            if (option.Price != input.Price || option.CostPrice != input.CostPrice)
            {
                priceLines.Add(new ImportLine
                {
                    OptionId = option.Id,
                    Quantity = 0,
                    CostPrice = input.CostPrice,
                    SalePrice = input.Price,
                    PreviousSalePrice = option.Price,
                    PreviousCostPrice = option.CostPrice,
                });
                option.Price = input.Price;
                option.CostPrice = input.CostPrice;
                option.PriceUpdatedAt = now;
            }

            option.Unit = input.Unit;
            option.Label = ShopRules.Clean(input.Label);
            option.SortOrder = index;
        }

        if (priceLines.Count > 0)
        {
            db.ImportReceipts.Add(new ImportReceipt
            {
                ImportDate = ShopRules.TodayInVietnam,
                Note = "Sửa giá trong thông tin hoa",
                Lines = priceLines,
            });
        }

        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            await db.SaveChangesAsync();
            if (removed.Count > 0)
                await priceBook.RemoveEmptyReceiptsAsync();
            await transaction.CommitAsync();
        }

        if (oldImage != product.ImageUrl)
            images.Delete(oldImage);

        return await LoadDtoAsync(id);
    }

    /// <summary>PUT /api/products/{id}/status — bật / tắt nhanh "tạm hết" và "ngừng bán".</summary>
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<ProductAdminDto>> UpdateStatus(int id, ProductStatusRequest request)
    {
        var updated = await db.Products
            .Where(p => p.Id == id)
            .ExecuteUpdateAsync(set => set
                .SetProperty(p => p.IsSoldOut, request.IsSoldOut)
                .SetProperty(p => p.IsHidden, request.IsHidden));

        return updated == 0 ? ProductNotFound(id) : await LoadDtoAsync(id);
    }

    /// <summary>
    /// DELETE /api/products/{id} — xóa hẳn loại hoa cùng lịch sử giá của nó. Đơn cũ vẫn giữ tên và giá đã chép.
    /// Muốn giữ lịch sử thì dùng "ngừng bán" (isHidden).
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null)
            return ProductNotFound(id);

        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            db.Products.Remove(product);
            await db.SaveChangesAsync();
            await priceBook.RemoveEmptyReceiptsAsync();
            await transaction.CommitAsync();
        }

        images.Delete(product.ImageUrl);
        return NoContent();
    }

    /// <summary>GET /api/products/{id}/history — lịch sử giá nhập / giá bán của mọi cách bán, mới nhất trước.</summary>
    [HttpGet("{id:int}/history")]
    public async Task<ActionResult<List<PriceHistoryDto>>> History(int id)
    {
        if (!await db.Products.AnyAsync(p => p.Id == id))
            return ProductNotFound(id);

        var lines = await db.ImportLines.AsNoTracking()
            .Where(l => l.OptionId != null && l.Option!.ProductId == id)
            .Join(db.ImportReceipts, l => l.ReceiptId, r => r.Id, (l, r) => new { Line = l, Receipt = r, l.Option!.Unit, l.Option!.Label })
            .OrderByDescending(x => x.Receipt.Id)
            .ThenBy(x => x.Line.Id)
            .Take(300)
            .ToListAsync();

        return lines.Select(x => new PriceHistoryDto(
                x.Receipt.Id,
                x.Receipt.Code,
                x.Receipt.ImportDate,
                x.Receipt.CreatedAt,
                x.Line.OptionId!.Value,
                ProductOption.NameOf(x.Unit, x.Label),
                x.Line.Quantity,
                x.Line.CostPrice,
                x.Line.SalePrice,
                x.Line.PreviousSalePrice,
                x.Line.PreviousCostPrice,
                x.Receipt.Supplier,
                x.Receipt.Note))
            .ToList();
    }

    private IQueryable<Product> Query() =>
        db.Products.AsNoTracking().Include(p => p.Category).Include(p => p.Options);

    private async Task<ProductAdminDto> LoadDtoAsync(int id)
    {
        var product = await Query().FirstAsync(p => p.Id == id);
        var lastImports = await LastImportDatesAsync(id);
        return ProductAdminDto.From(product, lastImports.GetValueOrDefault(id));
    }

    /// <summary>Ngày hoa về gần nhất của từng loại hoa (chỉ tính phiếu có số lượng).</summary>
    private Task<Dictionary<int, DateOnly?>> LastImportDatesAsync(int? productId = null) =>
        db.ImportLines
            .Where(l => l.OptionId != null && l.Quantity > 0 && (productId == null || l.Option!.ProductId == productId))
            .Join(db.ImportReceipts, l => l.ReceiptId, r => r.Id, (l, r) => new { l.Option!.ProductId, r.ImportDate })
            .GroupBy(x => x.ProductId)
            .Select(g => new { ProductId = g.Key, Date = g.Max(x => x.ImportDate) })
            .ToDictionaryAsync(x => x.ProductId, x => (DateOnly?)x.Date);

    private static void ApplyFields(ProductRequest request, Product product)
    {
        product.Name = request.Name.Trim();
        product.Description = request.Description?.Trim() ?? string.Empty;
        product.Flowers = request.Flowers?.Trim() ?? string.Empty;
        product.PetalColor = request.PetalColor.ToLowerInvariant();
        product.ImageUrl = request.ImageUrl;
        product.IsSoldOut = request.IsSoldOut;
        product.IsHidden = request.IsHidden;
        product.CategoryId = request.CategoryId;
        // Giữ đúng thứ tự trong danh sách dịp để bảng giá hiện thống nhất.
        product.Occasions = ShopRules.GiftOccasions.Where(request.Occasions.Contains).ToList();
    }

    private async Task ValidateAsync(ProductRequest request, Product? existing)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId))
            ModelState.AddModelError(nameof(request.CategoryId), "Nhóm hoa không tồn tại.");
        if (request.Occasions.Any(o => !ShopRules.GiftOccasions.Contains(o)))
            ModelState.AddModelError(nameof(request.Occasions), "Dịp tặng không hợp lệ.");

        for (var i = 0; i < request.Options.Count; i++)
        {
            var option = request.Options[i];
            if (!ShopRules.Units.Contains(option.Unit))
                ModelState.AddModelError($"Options[{i}].Unit", $"Cách bán phải là một trong: {string.Join(", ", ShopRules.Units)}.");

            if (option.Id is not null && existing?.Options.Any(o => o.Id == option.Id) != true)
                ModelState.AddModelError($"Options[{i}].Id", "Cách bán này không thuộc loại hoa đang sửa.");
        }

        var duplicate = request.Options
            .GroupBy(o => ProductOption.NameOf(o.Unit, o.Label).ToLowerInvariant())
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            ModelState.AddModelError(nameof(request.Options), $"\"{ProductOption.NameOf(duplicate.First().Unit, duplicate.First().Label)}\" bị lặp. Thêm ghi chú (vd. \"10 cành\") để phân biệt.");

        if (request.Options.Where(o => o.Id is not null).GroupBy(o => o.Id).Any(g => g.Count() > 1))
            ModelState.AddModelError(nameof(request.Options), "Một cách bán bị gửi hai lần.");
    }

    private ObjectResult ProductNotFound(int id) => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Không tìm thấy hoa",
        detail: $"Không có loại hoa nào với mã {id}.");
}
