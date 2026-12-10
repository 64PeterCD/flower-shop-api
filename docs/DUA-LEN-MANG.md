# Đưa shop hoa lên mạng

Kết quả: khách ở bất cứ đâu mở một link là xem giá và đặt hoa, máy của bạn tắt cũng được.

| Phần | Chạy ở | Từ repo |
|---|---|---|
| Database PostgreSQL | Railway | |
| API + ảnh | Railway (dùng `Dockerfile`) | `flower-shop-api` |
| Giao diện | Cloudflare Pages | `flower-shop-manager` |

Giá cả và gói miễn phí của hai dịch vụ thay đổi theo thời gian, xem trang giá trước khi đăng ký. Railway thường chỉ cho dùng thử có hạn, sau đó tính tiền theo mức dùng.

**Không gửi mật khẩu, chuỗi kết nối hay khóa JWT cho ai, kể cả qua chat.** Dán thẳng vào trang quản trị của hosting.

## 1. Database và API (Railway)

1. Đăng nhập railway.com bằng GitHub → **New Project** → **Deploy PostgreSQL**.
2. Trong cùng project: **New** → **GitHub Repo** → `flower-shop-api`. Railway tự nhận `Dockerfile`.
3. Bấm chuột phải vào service API → **Attach volume**, đường dẫn gắn: `/data`. Thiếu bước này thì mỗi lần cập nhật app là **mất hết ảnh hoa**.
4. Tab **Variables** của service API, thêm (nếu service database không tên `Postgres` thì sửa tên trong `${{ }}`):

   | Tên | Giá trị |
   |---|---|
   | `ConnectionStrings__DefaultConnection` | `Host=${{Postgres.PGHOST}};Port=${{Postgres.PGPORT}};Username=${{Postgres.PGUSER}};Password=${{Postgres.PGPASSWORD}};GSS Encryption Mode=Disable` |
   | `Database__Name` | `${{Postgres.PGDATABASE}}` |
   | `Jwt__Key` | chuỗi ngẫu nhiên, tạo bằng lệnh bên dưới |
   | `Cors__AllowedOrigins__0` | địa chỉ giao diện ở bước 2, vd `https://shop-hoa.pages.dev` (không có `/` ở cuối) |

   Tạo khóa JWT (chép thẳng vào clipboard):

   ```powershell
   -join ((48..57) + (65..90) + (97..122) | Get-Random -Count 48 | ForEach-Object { [char]$_ }) | Set-Clipboard
   ```

5. **Settings → Networking → Generate Domain**. Ghi lại địa chỉ, vd `https://flower-shop-api-production.up.railway.app`.
6. Mở `<địa chỉ đó>/api/shop`, thấy chữ JSON là API đã chạy.

## 2. Giao diện (Cloudflare Pages)

1. dash.cloudflare.com → **Workers & Pages** → **Create** → **Pages** → nối GitHub, chọn `flower-shop-manager`.
2. Build command: `npm run build` — Output directory: `dist`.
3. Environment variables:
   - `VITE_API_URL` = `<địa chỉ API ở bước 1.5>/api`
   - `NODE_VERSION` = `22`
4. **Save and Deploy**. Địa chỉ nhận được (`https://....pages.dev`) là link gửi khách.
5. Quay lại Railway, kiểm tra `Cors__AllowedOrigins__0` đúng địa chỉ này.

Đổi `VITE_API_URL` thì phải deploy lại giao diện.

## 3. Tạo tài khoản chủ shop trên database mạng

Chạy từ máy của bạn, trong thư mục `flower-shop-api`. Lấy chuỗi kết nối công khai ở Railway: service Postgres → **Settings → Networking** (TCP Proxy) cho host và cổng; mật khẩu ở tab **Variables**.

```powershell
$env:ConnectionStrings__DefaultConnection = Read-Host "Dán chuỗi: Host=...;Port=...;Username=postgres;Password=...;SSL Mode=Require"
```

```powershell
$env:Database__Name = "railway"
```

```powershell
dotnet run --launch-profile http -- create-owner
```

Xong thì **đóng cửa sổ PowerShell đó**, để lần chạy sau không ghi nhầm vào database trên mạng. Mật khẩu trên mạng đặt khác mật khẩu dùng ở máy.

### Bản cho người khác dùng thử

Nếu link này để người ta góp ý (chưa bán thật): làm đúng bước trên nhưng đặt **số điện thoại và mật khẩu thử** (không dùng mật khẩu của bạn), và **không nhập số tài khoản ngân hàng thật**. Muốn có sẵn 15 loại hoa mẫu thì chạy thêm, trước khi đóng cửa sổ:

```powershell
dotnet run --launch-profile http -- seed-demo
```

Khi chuyển sang bán thật: xóa database Postgres trên Railway, tạo cái mới, làm lại bước tạo chủ shop (không chạy `seed-demo`).

## 4. Kiểm tra trước khi gửi link cho khách

- [ ] Đăng nhập được ở `/dang-nhap`.
- [ ] Thêm một loại hoa kèm ảnh, tải lại trang vẫn thấy ảnh.
- [ ] Mục **Shop**: tên, số điện thoại, ngân hàng + số tài khoản. **Quét thử mã QR, đúng tên của bạn.**
- [ ] Dùng điện thoại tắt Wi-Fi, đặt thử một đơn, thấy đơn hiện ở máy chủ shop.
- [ ] Redeploy API một lần, ảnh hoa vẫn còn (volume đúng).

## Dữ liệu đang có ở máy

Hoa, giá và đơn trong database ở máy **không tự chuyển** lên mạng. Cách đơn giản nhất là nhập lại hoa trên bản mạng. Muốn chuyển nguyên database thì cần `pg_dump` / `pg_restore` và chép cả thư mục `uploads/`.

## Sao lưu

Định kỳ chạy `pg_dump` database trên Railway (hoặc bật backup nếu gói đang dùng có).
