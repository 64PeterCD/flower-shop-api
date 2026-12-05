using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace FlowerShop.Api.Services;

/// <summary>Giới hạn số lần gọi theo địa chỉ IP: chống spam đơn và dò mật khẩu.</summary>
public static class RateLimitPolicies
{
    public const string Orders = "orders";

    public const string Login = "login";

    public static IServiceCollection AddShopRateLimits(this IServiceCollection services, IConfiguration config)
    {
        var orders = config.GetValue("RateLimits:OrdersPer10Minutes", 10);
        var logins = config.GetValue("RateLimits:LoginsPer5Minutes", 10);

        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, cancellationToken) => new ValueTask(
                Results.Problem(
                        statusCode: StatusCodes.Status429TooManyRequests,
                        title: "Thao tác nhiều quá",
                        detail: "Bạn thao tác nhiều lần liên tiếp. Đợi vài phút rồi thử lại nhé.")
                    .ExecuteAsync(context.HttpContext));

            options.AddPolicy(Orders, http => RateLimitPartition.GetFixedWindowLimiter(
                ClientKey(http),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = orders, Window = TimeSpan.FromMinutes(10) }));

            options.AddPolicy(Login, http => RateLimitPartition.GetFixedWindowLimiter(
                ClientKey(http),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = logins, Window = TimeSpan.FromMinutes(5) }));
        });
    }

    // Khi đưa lên hosting sau reverse proxy cần bật ForwardedHeaders để có IP thật của khách.
    private static string ClientKey(HttpContext http) => http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
