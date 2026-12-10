using FlowerShop.Api.Data;
using FlowerShop.Api.Dtos;
using FlowerShop.Api.Models;
using FlowerShop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController(AppDbContext db) : ControllerBase
{
    /// <summary>
    /// POST /api/orders — khách gửi đơn từ bảng giá, không cần tài khoản.
    /// Chọn món trong bảng giá, hoặc chỉ ghi ngân sách + dịp để shop làm theo ý (hoặc cả hai).
    /// </summary>
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Orders)]
    public async Task<ActionResult<OrderPlacedDto>> Create(CreateOrderRequest request)
    {
        var shop = await ShopController.LoadAsync(db);
        if (!shop.AcceptingOrders)
        {
            var call = shop.Phone is null ? "" : $" Vui lòng gọi {shop.Phone}.";
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Shop tạm ngưng nhận đơn online",
                detail: $"Shop đang tạm ngưng nhận đơn online.{call}");
        }

        // Mua tại quầy: khách đứng ngay đó nên không bắt buộc tên, số điện thoại, ngày giờ.
        var atShop = request.Fulfillment == Fulfillment.AtShop;

        var name = ShopRules.Clean(request.CustomerName) ?? (atShop ? ShopRules.WalkInName : null);
        if (name is null)
            ModelState.AddModelError(nameof(request.CustomerName), "Vui lòng nhập tên.");

        var phone = ShopRules.NormalizePhone(request.Phone);
        if (phone is null && !(atShop && string.IsNullOrWhiteSpace(request.Phone)))
            ModelState.AddModelError(nameof(request.Phone), "Số điện thoại không hợp lệ (10 số, bắt đầu bằng 0).");

        string? receiverPhone = null;
        if (!string.IsNullOrWhiteSpace(request.ReceiverPhone))
        {
            receiverPhone = ShopRules.NormalizePhone(request.ReceiverPhone);
            if (receiverPhone is null)
                ModelState.AddModelError(nameof(request.ReceiverPhone), "Số điện thoại người nhận không hợp lệ.");
        }

        var address = ShopRules.Clean(request.Address);
        if (request.Fulfillment == Fulfillment.Delivery)
        {
            if (!shop.DeliveryEnabled)
                ModelState.AddModelError(nameof(request.Fulfillment), "Shop hiện chỉ nhận lấy hoa tại shop.");
            else if (address is null)
                ModelState.AddModelError(nameof(request.Address), "Vui lòng nhập địa chỉ giao hoa.");
        }

        var date = atShop ? ShopRules.TodayInVietnam : request.DeliveryDate;
        var time = atShop ? ShopRules.AtShopSlot : request.DeliverySlot ?? string.Empty;
        if (!atShop)
            ValidateSchedule(date, time);

        var occasion = ShopRules.Clean(request.Occasion);
        if (occasion is not null && !ShopRules.Occasions.Contains(occasion))
            ModelState.AddModelError(nameof(request.Occasion), "Dịp tặng không hợp lệ.");

        // Gộp các dòng trùng cách bán.
        var lines = request.Items
            .GroupBy(item => item.OptionId)
            .Select(group => (OptionId: group.Key, Quantity: Math.Min(999, group.Sum(item => item.Quantity))))
            .ToList();

        if (lines.Count == 0 && request.Budget is null)
            ModelState.AddModelError(nameof(request.Items), "Hãy chọn ít nhất một món trong bảng giá, hoặc ghi ngân sách để shop làm theo ý.");

        var ids = lines.Select(line => line.OptionId).ToList();
        var options = await db.ProductOptions.Include(o => o.Product)
            .Where(o => ids.Contains(o.Id) && !o.Product.IsHidden)
            .ToDictionaryAsync(o => o.Id);

        if (lines.Any(line => !options.ContainsKey(line.OptionId)))
            ModelState.AddModelError(nameof(request.Items), "Có món vừa bị shop gỡ khỏi bảng giá. Tải lại bảng giá rồi đặt lại.");

        var soldOut = options.Values.Where(o => o.Product.IsSoldOut).Select(o => o.Product.Name).Distinct().ToList();
        if (soldOut.Count > 0)
            ModelState.AddModelError(nameof(request.Items), $"Tạm hết: {string.Join(", ", soldOut)}. Bỏ món này ra rồi gửi lại.");

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var order = new Order
        {
            CustomerName = name!,
            Phone = phone ?? string.Empty,
            Fulfillment = request.Fulfillment!.Value,
            Address = request.Fulfillment == Fulfillment.Delivery ? address : null,
            ReceiverName = ShopRules.Clean(request.ReceiverName),
            ReceiverPhone = receiverPhone,
            DeliveryDate = date,
            DeliverySlot = time,
            Occasion = occasion,
            Budget = request.Budget,
            ColorPreference = ShopRules.Clean(request.ColorPreference),
            CardMessage = ShopRules.Clean(request.CardMessage),
            Note = ShopRules.Clean(request.Note),
            Items = lines.Select(line =>
            {
                var option = options[line.OptionId];
                return new OrderItem
                {
                    ProductId = option.ProductId,
                    OptionId = option.Id,
                    ProductName = option.Product.Name,
                    OptionName = option.DisplayName,
                    Quantity = line.Quantity,
                    UnitPrice = option.Price,
                };
            }).ToList(),
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, OrderPlacedDto.From(order));
    }

    /// <summary>GET /api/orders?status=New — 300 đơn gần nhất, mới nhất trước. Chỉ chủ shop.</summary>
    [Authorize(Roles = UserRoles.Admin)]
    [HttpGet]
    public async Task<ActionResult<List<OrderDto>>> GetAll([FromQuery] OrderStatus? status)
    {
        var query = db.Orders.AsNoTracking().Include(o => o.Items).AsQueryable();
        if (status is not null)
            query = query.Where(o => o.Status == status);

        var orders = await query.OrderByDescending(o => o.Id).Take(300).ToListAsync();
        return orders.Select(OrderDto.From).ToList();
    }

    /// <summary>GET /api/orders/new-count — số đơn mới chưa xử lý (app chủ shop hỏi định kỳ để hiện chấm đỏ).</summary>
    [Authorize(Roles = UserRoles.Admin)]
    [HttpGet("new-count")]
    public async Task<ActionResult<object>> NewCount() =>
        new { count = await db.Orders.CountAsync(o => o.Status == OrderStatus.New) };

    /// <summary>GET /api/orders/{id}</summary>
    [Authorize(Roles = UserRoles.Admin)]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> GetById(int id)
    {
        var order = await db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        return order is null ? OrderNotFound(id) : OrderDto.From(order);
    }

    /// <summary>PUT /api/orders/{id} — đổi trạng thái, ngày giờ, địa chỉ, ghi chú của shop. Chỉ chủ shop.</summary>
    [Authorize(Roles = UserRoles.Admin)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<OrderDto>> Update(int id, UpdateOrderRequest request)
    {
        var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null)
            return OrderNotFound(id);

        // Chỉ kiểm tra ngày giờ khi đổi, để vẫn đổi được trạng thái đơn đã trễ hẹn, đơn tại quầy, đơn theo khung giờ cũ.
        if (request.DeliveryDate != order.DeliveryDate || request.DeliverySlot != order.DeliverySlot)
            ValidateSchedule(request.DeliveryDate, request.DeliverySlot);

        var address = ShopRules.Clean(request.Address);
        if (order.Fulfillment == Fulfillment.Delivery && address is null)
            ModelState.AddModelError(nameof(request.Address), "Đơn giao tận nơi cần địa chỉ.");

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        order.Status = request.Status!.Value;
        order.IsPaid = request.IsPaid ?? order.IsPaid;
        if (request.FinalAmount is not null)
            order.FinalAmount = request.FinalAmount > 0 ? request.FinalAmount : null;
        var sold = order.Status != OrderStatus.Cancelled && (order.IsPaid || order.Status == OrderStatus.Completed);
        order.SoldAt = sold ? order.SoldAt ?? DateTime.UtcNow : null;
        order.DeliveryDate = request.DeliveryDate;
        order.DeliverySlot = request.DeliverySlot;
        order.Address = order.Fulfillment == Fulfillment.Delivery ? address : null;
        order.ShopNote = ShopRules.Clean(request.ShopNote);
        order.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return OrderDto.From(order);
    }

    /// <summary>DELETE /api/orders/{id} — chỉ xóa được đơn đã hủy. Chỉ chủ shop.</summary>
    [Authorize(Roles = UserRoles.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await db.Orders.FindAsync(id);
        if (order is null)
            return OrderNotFound(id);

        if (order.Status != OrderStatus.Cancelled)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Không thể xóa đơn",
                detail: "Chỉ xóa được đơn đã hủy. Hãy hủy đơn trước nếu muốn xóa.");
        }

        db.Orders.Remove(order);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private ObjectResult OrderNotFound(int id) => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Không tìm thấy đơn",
        detail: $"Không có đơn nào với mã {id}.");

    private void ValidateSchedule(DateOnly date, string slot)
    {
        if (!ShopRules.IsValidTime(slot))
        {
            ModelState.AddModelError(nameof(CreateOrderRequest.DeliverySlot), "Vui lòng chọn giờ nhận.");
            return;
        }

        if (date == default)
        {
            ModelState.AddModelError(nameof(CreateOrderRequest.DeliveryDate), "Vui lòng chọn ngày nhận hoa.");
            return;
        }

        var now = ShopRules.NowInVietnam;
        var today = DateOnly.FromDateTime(now);
        if (date > today.AddDays(ShopRules.MaxDaysAhead))
            ModelState.AddModelError(nameof(CreateOrderRequest.DeliveryDate), $"Chỉ nhận đặt trước tối đa {ShopRules.MaxDaysAhead} ngày.");
        else if (date < today)
            ModelState.AddModelError(nameof(CreateOrderRequest.DeliveryDate), "Ngày nhận hoa đã qua.");
        else if (slot == ShopRules.AsapSlot && date != today)
            ModelState.AddModelError(nameof(CreateOrderRequest.DeliverySlot), "\"Càng sớm càng tốt\" chỉ dùng cho hôm nay, hãy chọn giờ cụ thể.");
        else if (ShopRules.IsTimePassed(date, slot, now))
            ModelState.AddModelError(nameof(CreateOrderRequest.DeliverySlot), "Giờ này đã qua, hãy chọn giờ khác.");
    }
}
