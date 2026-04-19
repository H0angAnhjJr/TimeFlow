# TimeFlow – Hệ thống chấm công thông minh

Ứng dụng web + mobile chấm công cho doanh nghiệp, xây dựng bởi **Lương Việt Hoàng**.

## Stack công nghệ

- **.NET 9** (ASP.NET Core MVC + Web API)
- **SQL Server** + Entity Framework Core 9
- **ASP.NET Core Identity** (xác thực, phân quyền)
- **JWT Bearer** cho MAUI
- **.NET MAUI** (mobile app cho nhân viên)
- **HTML / CSS thuần** (Razor Views, không dùng Bootstrap)

## Cấu trúc solution

```
TimeFlow.sln
└── src/
    ├── TimeFlow.Core/    → entities, enums, DTOs
    ├── TimeFlow.Data/    → EF Core DbContext, Identity, services, migrations
    ├── TimeFlow.Web/     → ASP.NET Core MVC (landing + dashboard + admin)
    ├── TimeFlow.Api/     → Web API REST cho MAUI (JWT)
    └── TimeFlow.Maui/    → Mobile app (skeleton – cần cài MAUI workload)
```

## Chức năng

### Web (Admin / HR / Nhân viên)
- Landing page giới thiệu (giữ thiết kế gradient tím-hồng-cam)
- Đăng ký / đăng nhập qua Identity
- Dashboard cá nhân: giờ vào, lịch sử 7 ngày, số ngày công, tổng giờ
- Chấm công vào / ra (hỗ trợ GPS qua trình duyệt)
- Lịch sử chấm công 60 ngày
- Đơn nghỉ phép: tạo, theo dõi trạng thái
- Admin: dashboard tổng quan, danh sách nhân viên, báo cáo chấm công, duyệt đơn nghỉ

### API (cho MAUI)
- `POST /api/auth/login` – trả JWT
- `GET /api/attendance/today` – chấm công hôm nay
- `POST /api/attendance/check-in` – chấm công vào
- `POST /api/attendance/check-out` – chấm công ra
- `GET /api/attendance/history?days=30` – lịch sử
- `GET /api/attendance/dashboard` – thống kê (Admin/Manager)

### MAUI
- Màn hình đăng nhập
- Dashboard: chấm công vào/ra, xem giờ hôm nay
- Lưu JWT qua `SecureStorage`

## Yêu cầu môi trường

| Thành phần | Phiên bản |
|------------|-----------|
| .NET SDK | 9.0+ |
| SQL Server | 2019+ (hoặc Docker image) |
| MAUI Workload | `dotnet workload install maui` (cần cho TimeFlow.Maui) |
| Xcode | macOS khi build iOS/MacCatalyst |

## Cài đặt & chạy

### 1. Chạy SQL Server bằng Docker (khuyến nghị trên macOS)

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrong!Passw0rd" \
  -p 1433:1433 --name timeflow-sql \
  -d mcr.microsoft.com/mssql/server:2022-latest
```

> Password trong `appsettings.json` đã khớp. Đổi cả 2 nếu muốn password khác.

### 2. Áp dụng migrations (chỉ cần lần đầu)

```bash
cd "src/TimeFlow.Web"
dotnet ef database update --project ../TimeFlow.Data --startup-project .
```

> Khi khởi động Web lần đầu, `DbInitializer` cũng sẽ tự migrate và seed tài khoản demo.

### 3. Chạy Web

```bash
cd src/TimeFlow.Web
dotnet run
```

Mở http://localhost:5000 (hoặc cổng hiển thị trong console).

### 4. Chạy API (cho MAUI)

```bash
cd src/TimeFlow.Api
dotnet run
```

API chạy trên http://localhost:5055 – Swagger: http://localhost:5055/openapi/v1.json

### 5. Chạy MAUI (tuỳ chọn)

```bash
dotnet workload install maui
dotnet sln add src/TimeFlow.Maui/TimeFlow.Maui.csproj
cd src/TimeFlow.Maui
dotnet build -t:Run -f net9.0-maccatalyst   # macOS
# hoặc:
dotnet build -t:Run -f net9.0-android       # Android emulator
```

## Tài khoản demo

| Vai trò | Email | Mật khẩu |
|---------|-------|----------|
| Admin | `admin@timeflow.vn` | `Admin@123` |
| Nhân viên | `nhanvien@timeflow.vn` | `User@123` |

## Đường dẫn chính

| URL | Chức năng |
|-----|-----------|
| `/` | Landing page |
| `/Account/Login` | Đăng nhập |
| `/Account/Register` | Đăng ký |
| `/Dashboard` | Dashboard cá nhân |
| `/Attendance` | Chấm công vào/ra |
| `/Attendance/History` | Lịch sử chấm công |
| `/Leave` | Đơn nghỉ phép |
| `/Admin` | Dashboard quản trị |
| `/Admin/Employees` | Danh sách nhân viên |
| `/Admin/Reports` | Báo cáo chấm công |
| `/Admin/Leaves` | Duyệt đơn nghỉ |

## Ghi chú

- Font Inter tải qua Google Fonts CDN – cần có mạng khi mở trang
- Design system: gradient tím (#6C3FF5) → hồng (#EC4899) → cam (#F97316)
- Các trang tĩnh `index.html`, `style.css`, `main.js` ở thư mục gốc là phiên bản landing page độc lập (không thuộc ASP.NET), có thể giữ hoặc xoá tuỳ ý
