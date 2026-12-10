# Sắc Hoa — API

Máy chủ cho app bảng giá và đặt hoa của **shop hoa nhỏ**: ASP.NET Core Web API (.NET 10) + EF Core + PostgreSQL. Giao diện ở project `flower-shop-manager`.

Bản gốc là bài thực hành môn Lập trình web, còn nguyên ở thẻ git `ban-bai-lab`.

## Ai dùng

| Ai | Đăng nhập | Làm gì |
|---|---|---|
| Khách (mở link shop gửi) | Không | Xem bảng giá, chọn hoa theo cành / bó, hoặc ghi ngân sách để shop làm theo ý, gửi đơn |
| Chủ shop | Số điện thoại + mật khẩu | Thêm hoa kèm ảnh, giá nhập / giá bán, đổi giá khi hoa về, xử lý đơn, sửa thông tin shop |

Không có đăng ký tài khoản qua web. Tài khoản chủ shop chỉ tạo được bằng lệnh trên máy cài app, nên không ai ngoài internet tự tạo được.

## Chạy lần đầu

Cần .NET SDK 10 và PostgreSQL (mặc định `localhost:5432`).

1. Đặt chuỗi kết nối và khóa ký JWT bằng **user-secrets** (lưu ngoài thư mục project, không bị commit):

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Username=postgres;Password=MAT_KHAU_POSTGRES"
   ```

   ```powershell
   dotnet user-secrets set "Jwt:Key" "CHUOI_NGAU_NHIEN_DAI_IT_NHAT_32_KY_TU"
   ```

2. Tạo tài khoản chủ shop (lệnh hỏi số điện thoại, tên hiển thị, mật khẩu; database và bảng được tạo luôn):

   ```powershell
   dotnet run --launch-profile http -- create-owner
   ```

   Chạy lại lệnh này với cùng số điện thoại là **đặt lại mật khẩu** (khi chủ shop quên). Tắt API đang chạy trước khi gõ lệnh.

3. (Tùy chọn) Thêm 15 loại hoa mẫu để xem thử; chỉ thêm khi shop chưa có hoa nào:

   ```powershell
   dotnet run --launch-profile http -- seed-demo
   ```

4. Chạy API:

   ```powershell
   dotnet run --launch-profile http
   ```

   API ở `http://localhost:5080`, Swagger UI ở `/swagger` (chỉ môi trường Development). File `FlowerShop.Api.http` có sẵn request mẫu.

Tên database lấy từ `Database:Name` (mặc định `shop_hoa`), ghi đè tên trong chuỗi kết nối. Bảng tự tạo / nâng cấp khi API khởi động (`Database:MigrateOnStartup`).

### Thử trên điện thoại cùng Wi-Fi

```powershell
dotnet run --launch-profile lan
```

Chạy giao diện bằng `npm run dev:lan`, trên điện thoại mở `http://<IP-của-máy>:3000`. Nếu Windows hỏi tường lửa, chỉ cho phép mạng **riêng tư**. Đây là chạy thử qua HTTP trong nhà; khách ở ngoài muốn đặt hoa thì phải đưa app lên hosting có HTTPS.

## Endpoint

| Method | URL | Chức năng | Quyền |
|---|---|---|---|
| GET | `/api/menu` | Toàn bộ bảng giá: thông tin shop, nhóm hoa, hoa, các cách bán. **Không có giá nhập** | Mở |
| GET | `/api/shop` | Thông tin shop (kèm mã QR nhận tiền), dịp tặng, đơn vị bán | Mở |
| GET | `/api/categories` | Nhóm hoa | Mở |
| POST | `/api/orders` | Khách gửi đơn (giá tính lại ở server theo bảng giá lúc đặt) | Mở, giới hạn số lần theo IP |
| POST | `/api/auth/login` | Đăng nhập bằng số điện thoại | Mở, giới hạn số lần |
| GET | `/api/auth/me` | Người đang đăng nhập; cấp token mới khi sắp hết hạn | Chủ shop |
| POST | `/api/auth/change-password`, `/api/auth/logout-all` | Đổi mật khẩu / đăng xuất mọi máy | Chủ shop |
| PUT | `/api/shop` | Sửa thông tin shop, bật tắt nhận đơn, giao hàng | Chủ shop |
| GET, POST, PUT, DELETE | `/api/products[/{id}]` | Hoa kèm các cách bán, giá nhập | Chủ shop |
| PUT | `/api/products/{id}/status` | Tạm hết / ẩn khỏi bảng giá | Chủ shop |
| GET | `/api/products/{id}/history` | Lịch sử giá một loại hoa | Chủ shop |
| GET, POST, DELETE | `/api/imports[/{id}]` | Đổi giá khi hoa về; xóa = hoàn tác lần lưu nhầm | Chủ shop |
| GET, PUT, DELETE | `/api/orders[/{id}]`, `/api/orders/new-count` | Xử lý đơn (chỉ xóa được đơn đã hủy) | Chủ shop |
| POST | `/api/uploads/image` | Tải ảnh hoa (JPG, PNG, WebP, tối đa 5 MB) | Chủ shop |

## Quy tắc đáng chú ý

- **Một loại hoa có nhiều cách bán** (`ProductOption`): cành, bó 10 cành, bó 20 cành, giỏ, hộp, lẵng, kệ, chậu. Mỗi cách một giá bán và giá nhập riêng.
- **Không quản lý tồn kho.** Hoa hao hụt khó cập nhật nên chủ shop chỉ bật "Tạm hết" khi cần.
- Giá nhập chỉ nằm trong DTO của endpoint `[Authorize(Roles = Admin)]`, gọi thẳng API công khai cũng không thấy.
- Đổi giá ở trang "Hoa về" hay sửa trong thông tin hoa đều ghi vào lịch sử; hoàn tác được khi chưa có lần đổi giá mới hơn.
- Doanh thu (`GET /api/reports/sales?from&to`, chủ shop): tính đơn đã thu tiền hoặc đã xong và không hủy; số tiền là `finalAmount` nếu chủ shop có ghi, không thì tạm tính theo bảng giá.
- Ba cách nhận: **mua tại quầy** (`AtShop`, không bắt buộc tên / số điện thoại / giờ), tới shop lấy, giao tận nơi. Hai cách sau chọn "Càng sớm càng tốt" (hôm nay) hoặc giờ cụ thể `HH:mm`, đặt trước tối đa 60 ngày; giờ đã qua quá 10 phút bị từ chối (giờ Việt Nam).
- Thanh toán: app chỉ **hiện** số tiền và mã QR (VietQR tạo từ ngân hàng + số tài khoản shop nhập, hoặc ảnh QR tải lên), không tự kiểm tra tiền vào. Chủ shop bấm "Đã nhận tiền" (`isPaid`).
- Giá trong đơn được chốt lúc đặt, đổi giá sau đó không ảnh hưởng.
- Lỗi trả theo chuẩn ProblemDetails, thông báo tiếng Việt.

## Bảo mật

- Mật khẩu băm bằng `PasswordHasher` của ASP.NET Core. Sai 5 lần liên tiếp thì khóa 15 phút; thêm giới hạn số lần theo IP.
- Token sống 90 ngày để chủ shop không phải đăng nhập liên tục. Đổi mật khẩu hoặc "đăng xuất mọi máy" làm mọi token cũ hết hiệu lực ngay.
- Đặt đơn giới hạn 10 lần / 10 phút mỗi IP (`RateLimits`), để hạn chế gửi đơn rác.
- Ảnh tải lên được kiểm tra theo nội dung file (không tin đuôi file), đặt tên ngẫu nhiên.
- Không commit mật khẩu hay khóa thật; `appsettings.json` chỉ có giá trị giữ chỗ.

## Khi đưa lên hosting

Các bước cụ thể (Railway + Cloudflare Pages): [docs/DUA-LEN-MANG.md](docs/DUA-LEN-MANG.md).

- Bắt buộc HTTPS. Đặt `ConnectionStrings__DefaultConnection`, `Jwt__Key`, `Cors__AllowedOrigins__0` bằng biến môi trường.
- Thư mục `uploads/` (`Uploads:Path`) phải nằm trên ổ đĩa **được giữ lại** qua các lần deploy, nếu không ảnh hoa sẽ mất.
- Đứng sau reverse proxy thì đặt `Proxy__Enabled=true` (Dockerfile đã đặt sẵn), nếu không mọi khách bị tính chung một IP khi giới hạn số lần.
- Sao lưu database định kỳ (`pg_dump`) cùng thư mục ảnh.

## Cấu trúc

```
Controllers/  Auth, Menu, Shop, Categories, Products, Imports, Orders, Uploads
Models/       Category, Product, ProductOption, ImportReceipt, Order, ShopSettings, User, ShopRules
Dtos/         dữ liệu vào / ra kèm kiểm tra
Services/     TokenService, PriceBook, ImageStore, OwnerCommands, RateLimitPolicies, LocalNetwork
Data/         AppDbContext, SeedData (nhóm hoa), DemoData (hoa mẫu)
Migrations/   sinh bởi dotnet ef
```

Đổi model thì tạo migration mới: `dotnet tool restore` rồi `dotnet ef migrations add TenThayDoi`.

## Chưa có

Cổng thanh toán tự xác nhận tiền đã vào, tự báo đơn mới qua tin nhắn / thông báo đẩy (app đang mở thì tự hỏi mỗi 15 giây), nhiều nhân viên với quyền riêng, báo cáo lãi lỗ, kiểm thử tự động nằm trong repo.
