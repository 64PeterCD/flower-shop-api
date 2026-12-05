using FlowerShop.Api.Data;
using FlowerShop.Api.Dtos;
using FlowerShop.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ShopController(AppDbContext db) : ControllerBase
{
    /// <summary>GET /api/shop — tên, số điện thoại, Zalo, giờ mở cửa... cho bảng giá.</summary>
    [HttpGet]
    public async Task<ActionResult<ShopDto>> Get() => ShopDto.From(await LoadAsync(db));

    /// <summary>PUT /api/shop — chủ shop sửa thông tin shop.</summary>
    [Authorize(Roles = UserRoles.Admin)]
    [HttpPut]
    public async Task<ActionResult<ShopDto>> Update(ShopRequest request)
    {
        var phone = OptionalPhone(request.Phone, nameof(request.Phone));
        var zalo = OptionalPhone(request.ZaloPhone, nameof(request.ZaloPhone));
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var shop = await LoadAsync(db);
        shop.Name = request.Name.Trim();
        shop.Tagline = ShopRules.Clean(request.Tagline);
        shop.Phone = phone;
        shop.ZaloPhone = zalo;
        shop.Address = ShopRules.Clean(request.Address);
        shop.OpeningHours = ShopRules.Clean(request.OpeningHours);
        shop.DeliveryNote = ShopRules.Clean(request.DeliveryNote);
        shop.AcceptingOrders = request.AcceptingOrders;
        shop.DeliveryEnabled = request.DeliveryEnabled;
        shop.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return ShopDto.From(shop);
    }

    /// <summary>Dòng thông tin shop luôn có (seed Id = 1); nếu lỡ bị xóa thì tạo lại mặc định.</summary>
    public static async Task<ShopSettings> LoadAsync(AppDbContext db)
    {
        var shop = await db.ShopSettings.FirstOrDefaultAsync(s => s.Id == ShopSettings.SingletonId);
        if (shop is not null)
            return shop;

        shop = new ShopSettings();
        db.ShopSettings.Add(shop);
        await db.SaveChangesAsync();
        return shop;
    }

    private string? OptionalPhone(string? input, string field)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        var phone = ShopRules.NormalizePhone(input);
        if (phone is null)
            ModelState.AddModelError(field, "Số điện thoại không hợp lệ (10 số, bắt đầu bằng 0).");
        return phone;
    }
}
