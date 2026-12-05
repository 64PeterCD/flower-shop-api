using FlowerShop.Api.Data;
using FlowerShop.Api.Dtos;
using FlowerShop.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController(AppDbContext db) : ControllerBase
{
    /// <summary>GET /api/products?category=hoa-bo&amp;search=hong&amp;featured=true — danh sách, có lọc.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> GetAll([FromQuery] string? category, [FromQuery] string? search, [FromQuery] bool? featured)
    {
        var query = db.Products.AsNoTracking().Include(p => p.Category).Where(p => !p.IsHidden);

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category.Slug == category);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(keyword));
        }

        if (featured is not null)
            query = query.Where(p => p.Featured == featured);

        var products = await query.OrderBy(p => p.Id).ToListAsync();
        return products.Select(ProductDto.From).ToList();
    }

    /// <summary>GET /api/products/{id} — chi tiết một sản phẩm.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetById(int id)
    {
        var product = await db.Products.AsNoTracking().Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);

        // Mặt hàng đang ẩn chỉ chủ shop xem được; với người khác coi như không có.
        if (product is null || (product.IsHidden && !User.IsInRole(UserRoles.Admin)))
            return ProductNotFound(id);

        return ProductDto.From(product);
    }

    /// <summary>POST /api/products — thêm sản phẩm mới, trả 201 Created. Chỉ Admin.</summary>
    [Authorize(Roles = UserRoles.Admin)]
    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(ProductRequest request)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId))
            return CategoryInvalid();

        if (!ShopRules.Units.Contains(request.Unit))
            return UnitInvalid();

        var product = new Product { PriceUpdatedAt = DateTime.UtcNow };
        request.ApplyTo(product);
        db.Products.Add(product);
        await db.SaveChangesAsync();

        await db.Entry(product).Reference(p => p.Category).LoadAsync();
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, ProductDto.From(product));
    }

    /// <summary>PUT /api/products/{id} — thay toàn bộ thông tin sản phẩm. Chỉ Admin.</summary>
    [Authorize(Roles = UserRoles.Admin)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductDto>> Update(int id, ProductRequest request)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null)
            return ProductNotFound(id);

        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId))
            return CategoryInvalid();

        if (!ShopRules.Units.Contains(request.Unit))
            return UnitInvalid();

        var previousPrice = product.Price;
        request.ApplyTo(product);

        // Sửa giá bán trực tiếp cũng được ghi vào lịch sử giá (phiếu số lượng 0).
        if (product.Price != previousPrice)
        {
            product.PriceUpdatedAt = DateTime.UtcNow;
            db.ImportReceipts.Add(new ImportReceipt
            {
                ImportDate = ShopRules.TodayInVietnam,
                Note = "Sửa giá trực tiếp",
                Lines =
                [
                    new ImportLine
                    {
                        ProductId = product.Id,
                        Quantity = 0,
                        CostPrice = product.CostPrice,
                        SalePrice = product.Price,
                        PreviousSalePrice = previousPrice,
                        PreviousCostPrice = product.CostPrice,
                    },
                ],
            });
        }

        await db.SaveChangesAsync();

        await db.Entry(product).Reference(p => p.Category).LoadAsync();
        return ProductDto.From(product);
    }

    /// <summary>DELETE /api/products/{id} — xóa sản phẩm chưa từng được đặt, trả 204 No Content. Chỉ Admin.</summary>
    [Authorize(Roles = UserRoles.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null)
            return ProductNotFound(id);

        if (await db.OrderItems.AnyAsync(i => i.ProductId == id))
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Không thể xóa sản phẩm",
                detail: "Sản phẩm đã nằm trong đơn hàng nên không xóa được. Hãy chọn \"Ẩn\" nếu muốn ngừng bán.");
        }

        if (await db.ImportLines.AnyAsync(l => l.ProductId == id && l.Quantity > 0))
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Không thể xóa sản phẩm",
                detail: "Sản phẩm đã có trong phiếu nhập nên không xóa được (giữ lịch sử giá). Hãy chọn \"Ẩn\" nếu muốn ngừng bán.");
        }

        // Các dòng chỉnh giá (số lượng 0) bị xóa cùng sản phẩm; phiếu rỗng thì xóa luôn.
        var priceLines = await db.ImportLines.Where(l => l.ProductId == id).ToListAsync();
        var receiptIds = priceLines.Select(l => l.ReceiptId).ToList();
        db.ImportLines.RemoveRange(priceLines);
        db.Products.Remove(product);
        await db.SaveChangesAsync();
        db.ImportReceipts.RemoveRange(await db.ImportReceipts.Where(r => receiptIds.Contains(r.Id) && r.Lines.Count == 0).ToListAsync());
        await db.SaveChangesAsync();
        return NoContent();
    }

    private ObjectResult ProductNotFound(int id) => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Không tìm thấy sản phẩm",
        detail: $"Không có sản phẩm nào với mã {id}.");

    private ActionResult UnitInvalid()
    {
        ModelState.AddModelError(nameof(ProductRequest.Unit), $"Đơn vị bán phải là một trong: {string.Join(", ", ShopRules.Units)}.");
        return ValidationProblem(ModelState);
    }

    private ActionResult CategoryInvalid()
    {
        ModelState.AddModelError(nameof(ProductRequest.CategoryId), "Danh mục không tồn tại.");
        return ValidationProblem(ModelState);
    }
}
