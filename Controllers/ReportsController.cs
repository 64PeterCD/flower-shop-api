using FlowerShop.Api.Data;
using FlowerShop.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Api.Controllers;

public record SalesDay(DateOnly Date, decimal Total, int Orders);

public record SalesItem(string ProductName, string OptionName, int Quantity, decimal Total);

public record SalesReport(
    decimal Total,
    int Orders,
    decimal Unpaid,
    int CustomWithoutAmount,
    List<SalesDay> Days,
    List<SalesItem> Items);

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = UserRoles.Admin)]
public class ReportsController(AppDbContext db) : ControllerBase
{
    private static readonly TimeSpan Vietnam = TimeSpan.FromHours(7); // không có giờ mùa hè

    /// <summary>
    /// GET /api/reports/sales?from=2026-12-01&amp;to=2026-12-31 — bán được bao nhiêu (ngày theo giờ Việt Nam).
    /// Một đơn được tính khi đã thu tiền hoặc đã xong, và không bị hủy.
    /// </summary>
    [HttpGet("sales")]
    public async Task<ActionResult<SalesReport>> Sales([FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        if (from == default || to < from || to.DayNumber - from.DayNumber > 366)
            ModelState.AddModelError(nameof(from), "Chọn khoảng thời gian tối đa một năm.");
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var start = DateTime.SpecifyKind(from.ToDateTime(TimeOnly.MinValue) - Vietnam, DateTimeKind.Utc);
        var end = DateTime.SpecifyKind(to.AddDays(1).ToDateTime(TimeOnly.MinValue) - Vietnam, DateTimeKind.Utc);
        var orders = await db.Orders.AsNoTracking().Include(o => o.Items)
            .Where(o => o.SoldAt >= start && o.SoldAt < end)
            .ToListAsync();

        static decimal ListPrice(Order order) => order.Items.Sum(i => i.Quantity * i.UnitPrice);
        static decimal Amount(Order order) => order.FinalAmount ?? ListPrice(order);

        var days = orders
            .GroupBy(o => DateOnly.FromDateTime(o.SoldAt!.Value + Vietnam))
            .OrderByDescending(g => g.Key)
            .Select(g => new SalesDay(g.Key, g.Sum(Amount), g.Count()))
            .ToList();

        var items = orders
            .SelectMany(o => o.Items)
            .GroupBy(i => (i.ProductName, i.OptionName))
            .Select(g => new SalesItem(g.Key.ProductName, g.Key.OptionName, g.Sum(i => i.Quantity), g.Sum(i => i.Quantity * i.UnitPrice)))
            .OrderByDescending(i => i.Total)
            .Take(20)
            .ToList();

        return new SalesReport(
            orders.Sum(Amount),
            orders.Count,
            orders.Where(o => !o.IsPaid).Sum(Amount),
            orders.Count(o => o.Budget != null && o.FinalAmount == null),
            days,
            items);
    }
}
