using FlowerShop.Api.Data;
using FlowerShop.Api.Dtos;
using FlowerShop.Api.Models;
using FlowerShop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ShopController(AppDbContext db, ImageStore images) : ControllerBase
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
        var qr = ShopRules.Clean(request.PaymentQrUrl);
        if (qr is not null && !ImageStore.IsOwnUrl(qr))
            ModelState.AddModelError(nameof(request.PaymentQrUrl), "Ảnh QR không hợp lệ, hãy tải lại ảnh.");

        var logo = ShopRules.Clean(request.LogoUrl);
        if (logo is not null && !ImageStore.IsOwnUrl(logo))
            ModelState.AddModelError(nameof(request.LogoUrl), "Ảnh logo không hợp lệ, hãy tải lại ảnh.");

        // Link này hiện cho khách bấm, nên chỉ nhận link Google Maps.
        var map = ShopRules.Clean(request.MapUrl);
        if (map is not null && !IsGoogleMapsUrl(map))
            ModelState.AddModelError(nameof(request.MapUrl), "Dán link chia sẻ từ Google Maps (bắt đầu bằng https://maps.app.goo.gl/...).");

        var bin = ShopRules.Clean(request.BankBin);
        var account = ShopRules.Clean(request.BankAccount);
        if (bin is null != account is null)
            ModelState.AddModelError(nameof(request.BankAccount), "Chọn ngân hàng và nhập số tài khoản (cả hai), hoặc để trống cả hai.");

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var shop = await LoadAsync(db);
        var oldQr = shop.PaymentQrUrl;
        var oldLogo = shop.LogoUrl;
        shop.LogoUrl = logo;
        shop.MapUrl = map;
        shop.Highlights = ShopRules.Clean(request.Highlights);
        shop.Policy = ShopRules.Clean(request.Policy);
        shop.GoogleRating = request.GoogleRating is { } rating ? Math.Round(rating, 1) : null;
        shop.GoogleReviewCount = request.GoogleReviewCount;
        shop.PaymentQrUrl = qr;
        shop.PaymentInfo = ShopRules.Clean(request.PaymentInfo);
        shop.BankBin = bin;
        shop.BankAccount = account;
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
        if (oldQr != qr)
            images.Delete(oldQr);
        if (oldLogo != logo)
            images.Delete(oldLogo);
        return ShopDto.From(shop);
    }

    private static bool IsGoogleMapsUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url)
        && url.Scheme == Uri.UriSchemeHttps
        && (url.Host is "maps.app.goo.gl" or "maps.google.com"
            || (url.Host is "www.google.com" or "google.com" or "www.google.com.vn" or "goo.gl" && url.AbsolutePath.StartsWith("/maps")));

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
