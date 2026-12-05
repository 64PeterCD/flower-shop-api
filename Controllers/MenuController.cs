using FlowerShop.Api.Data;
using FlowerShop.Api.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Controllers;

/// <summary>Bảng giá cho khách: không cần đăng nhập, không có giá nhập.</summary>
[ApiController]
[Route("api/[controller]")]
public class MenuController(AppDbContext db) : ControllerBase
{
    /// <summary>GET /api/menu — thông tin shop + các nhóm hoa đang bán, mỗi loại kèm các kiểu bán và giá.</summary>
    [HttpGet]
    public async Task<ActionResult<MenuDto>> Get()
    {
        var shop = await ShopController.LoadAsync(db);

        var products = await db.Products.AsNoTracking()
            .Include(p => p.Options)
            .Where(p => !p.IsHidden && p.Options.Any())
            .OrderBy(p => p.Name)
            .ToListAsync();

        var categories = await db.Categories.AsNoTracking().OrderBy(c => c.Id).ToListAsync();

        var groups = categories
            .Select(c => new MenuCategoryDto(c.Id, c.Slug, c.Name, c.Description, c.PetalColor,
                products.Where(p => p.CategoryId == c.Id)
                    .OrderBy(p => p.IsSoldOut) // còn hàng lên trước
                    .Select(MenuProductDto.From)
                    .ToList()))
            .Where(group => group.Products.Count > 0)
            .ToList();

        var updatedAt = products.SelectMany(p => p.Options).Max(o => o.PriceUpdatedAt);

        Response.Headers.CacheControl = "no-cache";
        return new MenuDto(ShopDto.From(shop), groups, updatedAt);
    }
}
