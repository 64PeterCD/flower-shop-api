using System.Text.Json.Serialization;
using FlowerShop.Api.Data;
using FlowerShop.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Lệnh một lần (create-owner, seed-demo) hỏi đáp trên màn hình: tắt log SQL cho khỏi lẫn vào câu hỏi.
// Lỗi thật vẫn hiện vì được ném ra thành ngoại lệ.
if (args.Any(OwnerCommands.Names.Contains))
    builder.Logging.AddFilter("Microsoft", LogLevel.Warning).AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);

// 1. Database PostgreSQL. Mật khẩu thật đặt bằng user-secrets / biến môi trường, không ghi vào file được commit.
//    Database:Name (nếu có) thay tên database trong chuỗi kết nối, để bản sản phẩm dùng "shop_hoa"
//    mà không phải sửa chuỗi kết nối đang lưu (bản bài lab dùng "flower_shop").
var connection = new NpgsqlConnectionStringBuilder(
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Thiếu ConnectionStrings:DefaultConnection trong cấu hình."));
if (builder.Configuration["Database:Name"] is { Length: > 0 } databaseName)
    connection.Database = databaseName;

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connection.ConnectionString));

// 2. Controllers; enum (OrderStatus, Fulfillment) gửi/nhận dạng chữ như "New", "Delivery".
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<PriceBook>();
builder.Services.AddSingleton<ImageStore>();
builder.Services.AddShopRateLimits(builder.Configuration);

// 3. Đăng nhập bằng JWT (Authorization: Bearer <token>), chỉ chủ shop có tài khoản.
//    Token sống lâu (mặc định 90 ngày) để chủ shop không phải đăng nhập lại; mỗi request kiểm tra TokenVersion
//    nên đổi mật khẩu / "đăng xuất mọi máy" thu hồi được token cũ ngay.
//    Cấu hình đọc lười (lúc có request đầu tiên) để các lệnh `dotnet ef` vẫn chạy khi chưa đặt Jwt:Key.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IConfiguration>((options, config) =>
    {
        var jwt = JwtSettings.From(config);
        options.MapInboundClaims = false; // giữ nguyên tên claim ngắn: "sub", "name", "role", "tv"
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwt.SigningKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            RoleClaimType = TokenService.RoleClaim,
            NameClaimType = "name",
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;
                if (!int.TryParse(principal?.FindFirst("sub")?.Value, out var userId)
                    || !int.TryParse(principal?.FindFirst(TokenService.VersionClaim)?.Value, out var version))
                {
                    context.Fail("Token thiếu thông tin.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var current = await db.Users.Where(u => u.Id == userId).Select(u => (int?)u.TokenVersion).FirstOrDefaultAsync();
                if (current != version)
                    context.Fail("Phiên đăng nhập đã bị thu hồi.");
            },
        };
    });
builder.Services.AddAuthorization();

// 4. CORS: cho phép front-end (React/Vite) ở địa chỉ khác gọi API từ trình duyệt.
//    Khi chạy ở máy shop (Development) còn cho phép điện thoại cùng Wi-Fi mở front-end bằng IP mạng nội bộ.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
var allowLan = builder.Environment.IsDevelopment() && builder.Configuration.GetValue("Cors:AllowLocalNetwork", false);
builder.Services.AddCors(options =>
    options.AddPolicy("Frontend", policy => policy
        .SetIsOriginAllowed(origin => allowedOrigins.Contains(origin) || (allowLan && LocalNetwork.IsFrontendOrigin(origin)))
        .AllowAnyHeader()
        .AllowAnyMethod()));

// 5. Trên hosting, request đi qua proxy: lấy IP và https thật của khách từ X-Forwarded-*, nếu không mọi khách
//    bị tính chung một IP khi giới hạn số lần đặt / đăng nhập. Chỉ bật khi chắc chắn app nằm sau proxy.
var behindProxy = builder.Configuration.GetValue("Proxy:Enabled", false);
if (behindProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear(); // địa chỉ proxy của hosting không cố định
        options.KnownProxies.Clear();
    });
}

var app = builder.Build();

if (behindProxy)
    app.UseForwardedHeaders();

// Tạo / nâng cấp bảng khi khởi động: cài đặt cho shop mới chỉ cần chuỗi kết nối.
if (app.Configuration.GetValue("Database:MigrateOnStartup", true) || args.Any(OwnerCommands.Names.Contains))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

// Lệnh một lần: `dotnet run --launch-profile http -- create-owner` hoặc `-- seed-demo`.
if (args.FirstOrDefault(OwnerCommands.Names.Contains) is { } command)
{
    Environment.ExitCode = await OwnerCommands.RunAsync(command, app.Services);
    return;
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Flower Shop API v1"));
}

// Ảnh hoa chủ shop tải lên: tên file ngẫu nhiên nên cho trình duyệt lưu đệm lâu.
var images = app.Services.GetRequiredService<ImageStore>();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(images.Root),
    RequestPath = ImageStore.RequestPath,
    OnPrepareResponse = context =>
    {
        context.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        context.Context.Response.Headers.XContentTypeOptions = "nosniff";
    },
});

// Không dùng UseHttpsRedirection khi chạy trong máy / Wi-Fi shop: front-end gọi http:// nên redirect sang https sẽ làm hỏng CORS.
// Đưa lên hosting thì đặt sau reverse proxy có HTTPS.
app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication(); // đọc token -> biết "ai đang gọi"; phải đứng trước UseAuthorization
app.UseAuthorization();
app.MapControllers();

app.Run();
