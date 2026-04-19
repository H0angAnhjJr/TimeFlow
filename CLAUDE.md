# TimeFlow

Hệ thống chấm công & quản lý nhân sự cho doanh nghiệp Việt Nam. Sản phẩm cá nhân của **Lương Việt Hoàng**.

## Stack

| Layer | Công nghệ |
|---|---|
| Backend | .NET 9 (ASP.NET Core MVC + Web API) |
| Database | MySQL 9 + EF Core 9 (`Pomelo.EntityFrameworkCore.MySql`) — switch sang SQL Server qua `DbProvider=sqlserver` |
| Auth | ASP.NET Core Identity (cookie) cho Web · JWT Bearer cho API |
| Mobile | .NET MAUI (iOS + Android, MVVM) |
| Realtime | SignalR (`/hubs/attendance`) |
| Charts | Chart.js (CDN) |
| Logging | Serilog (Console + rolling file) |
| Frontend | HTML/CSS thuần, font Inter — **không Bootstrap** |

## Cấu trúc

```
TimeFlow.sln
├── src/TimeFlow.Core/   ← Entities, Enums, DTOs, Interfaces, Common
├── src/TimeFlow.Data/   ← AppDbContext, Identity, Services (impl), Seeding
├── src/TimeFlow.Web/    ← MVC Controllers, Views, Hubs, ViewModels
├── src/TimeFlow.Api/    ← REST Controllers + JWT cho MAUI
└── src/TimeFlow.Maui/   ← Mobile (LoginPage + 5 tab: Home/Attendance/History/Leave/Profile)
```

**Nguyên tắc Clean Architecture**: `Core` không tham chiếu project nào · `Data` ref `Core` · `Web`/`Api` ref `Data` + `Core` · `Maui` chỉ ref `Core`.

## Chạy dự án

### Yêu cầu
- .NET 9 SDK · MySQL 8/9 đang chạy `localhost:3306`
- (Tuỳ chọn cho mobile) Xcode + MAUI workload

### Khởi động
```bash
# 1. Tạo MySQL DB + user (1 lần)
mysql -u root -p <<SQL
CREATE DATABASE IF NOT EXISTS timeflow_db CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER IF NOT EXISTS 'timeflow'@'localhost' IDENTIFIED BY 'Timeflow@123';
GRANT ALL ON timeflow_db.* TO 'timeflow'@'localhost';
FLUSH PRIVILEGES;
SQL

# 2. Web (port 5158) — schema + seed tự tạo qua EnsureCreatedAsync()
dotnet run --project src/TimeFlow.Web --launch-profile http

# 3. API (port 5055) — cần thiết cho mobile
dotnet run --project src/TimeFlow.Api --launch-profile http
```

Web: <http://localhost:5158> · Swagger API: <http://localhost:5055/swagger>

### Mobile app
| Cách | Phù hợp |
|---|---|
| Mở web trên điện thoại qua WiFi: `http://<IP-LAN>:5158` | Demo nhanh (web đã responsive) |
| iOS Simulator: `dotnet build src/TimeFlow.Maui -f net9.0-ios && xcrun simctl install booted ...app && xcrun simctl launch booted com.luongviethoang.timeflow` | Dev trên Mac |
| APK Android: `dotnet publish src/TimeFlow.Maui -f net9.0-android -c Release` | Cài file lên Android phone |

> GPS check-in chỉ hoạt động trên `localhost` hoặc HTTPS (browser security).

### Lệnh tiện ích
```bash
dotnet build TimeFlow.sln                     # build all
mysql -u timeflow -p'Timeflow@123' timeflow_db   # truy vấn DB
# Reset DB (XOÁ DỮ LIỆU)
mysql -u root -p -e "DROP DATABASE timeflow_db; CREATE DATABASE timeflow_db CHARACTER SET utf8mb4;"
```

## Quy ước

### Đặt code
- **Entities** → `Core/Entities/` · **Enums** → `Core/Enums/` (mỗi enum 1 file) · **DTOs** → `Core/DTOs/`
- **Interfaces dịch vụ** → `Core/Interfaces/` (Dependency Inversion); implementation ở `Data/Services/`
- **Business logic** → `Data/Services/` (vd `AttendanceService`, `PayrollService`, `CheckOutReminderService`)
- **MVC ViewModels** → `Web/ViewModels/` (không phải `Models/`)
- **API Request/Response** → `Api/Models/`
- **DI registration** → `Web/Extensions/ServiceCollectionExtensions.cs`

### Database
- Schema sinh tự động bằng `EnsureCreatedAsync()` — chưa dùng EF Migrations
- Charset MySQL: `utf8mb4` (hỗ trợ tiếng Việt + emoji)
- Connection string + `DbProvider` (`mysql`/`sqlserver`) trong `appsettings.json`
- Khi cần migration thật:
  ```bash
  dotnet ef migrations add <Name> --project src/TimeFlow.Data --startup-project src/TimeFlow.Web
  ```

### Web (MVC)
- 3 layout: `_Layout` (sidebar dashboard) · `_LandingLayout` (marketing) · `_AuthLayout` (login/register)
- `AccountController` viết tay, không dùng Identity UI scaffold
- Cookie expire 14 ngày · `LoginPath = /Account/Login`
- Anti-forgery bắt buộc trên mọi POST

### API
- Route prefix `api/[controller]` · response **camelCase** (mặc định ASP.NET Core)
- JWT (HS256) — key/issuer/audience trong `appsettings.json` section `Jwt`, expire 30 ngày
- CORS mở mọi origin (chỉ dev)

### MAUI
- MVVM thuần, không CommunityToolkit.Mvvm
- ViewModel/Page register qua `MauiProgram.CreateMauiApp()`
- `ApiClient.BaseUrl` switch `10.0.2.2` (Android emulator) ↔ `localhost` (iOS sim)
- JWT lưu `SecureStorage`; fallback `Preferences` nếu Keychain entitlement không có
- iOS cần `Platforms/iOS/Info.plist` với `NSAppTransportSecurity > NSAllowsArbitraryLoads = true` (dev HTTP)

## Design System

| Token | Giá trị |
|---|---|
| Gradient brand | `#6C3FF5` → `#EC4899` → `#F97316` |
| Nền | `#FFFFFF` (card) · `#F9FAFB` (page) |
| Text | `#0F172A` (ink) · `#6B7280` (muted) |
| Status | OnTime `#10B981` · Late/Outside `#F97316` · Absent `#EF4444` · Pending `#3B82F6` |
| Bo góc | 12 / 20 / 28 / 32 px |
| Font | **Inter** (Web Google Fonts) · **OpenSans** (MAUI) |

CSS: `Web/wwwroot/css/app.css` (dashboard) + `landing.css` (marketing). Resources MAUI: `App.xaml`.

## Logic chính

### Ca làm việc
- 2 ca cố định: **Sáng 08:00–12:00** · **Chiều 13:00–17:00** (mỗi ca 4h, 1 ngày 8h full-time)
- Nhân viên `ShiftId = null` → linh hoạt (chấm cả 2 ca tuỳ ngày)
- Nhân viên `ShiftId = X` → part-time, chỉ ca X
- Mỗi `Attendance` record gắn 1 `ShiftId`; unique theo `(EmployeeId, Date, ShiftId)`

### Trạng thái check-in (`AttendanceStatus`)
- `OnTime` (0): trong khoảng `[shiftStart - 60min, shiftStart + tolerance]`
- `Late` (1): trong khoảng `(shiftStart + tolerance, shiftEnd]`
- `OutsideShift` (5): trước hoặc sau khoảng trên (vd nửa đêm)
- `Absent` (3): không check-in (đánh tự động bởi `AbsenceMarkingService` mỗi đêm)
- `OnLeave` (4) · `EarlyLeave` (2)

### Lương (`PayrollService`)
```
Tổng nhận = BaseSalary + OT − PhạtMuộn − KhấuTrừNghỉ
OT       = giờ làm > 8h/ngày × Hourly × 1.5
Hourly   = BaseSalary / (NgàyCôngChuẩn × 8)
PhạtMuộn = phútMuộn × 2.000 VND
```
Ngày công chuẩn = số ngày T2-T6 trong tháng.

### Background services
- `AbsenceMarkingService` — đánh "Vắng mặt" cho ca chưa chấm hôm qua
- `CheckOutReminderService` — gửi email nhắc check-out sau 18:00 (poll 15 phút)

## Tài khoản demo

| Email | Password | Role | Phòng ban / Ca |
|---|---|---|---|
| `admin@timeflow.vn` | `Admin@123` | Admin | Kỹ thuật / Linh hoạt |
| `manager.hr@timeflow.vn` | `Manager@123` | Manager | Nhân sự / Linh hoạt |
| `manager.sale@timeflow.vn` | `Manager@123` | Manager | Kinh doanh / Linh hoạt |
| `nhanvien@timeflow.vn` | `User@123` | Employee | Kỹ thuật / Linh hoạt |
| `nhanvien2@timeflow.vn` | `User@123` | Employee | Nhân sự / Linh hoạt |
| `nhanvien3@timeflow.vn` | `User@123` | Employee | Kinh doanh / Part-time sáng |
| `nhanvien4@timeflow.vn` | `User@123` | Employee | Kinh doanh / Part-time chiều |
| `nhanvien5@timeflow.vn` | `User@123` | Employee | Kỹ thuật / Linh hoạt |

Web + Mobile chia sẻ cùng database → đăng nhập bất kỳ tài khoản nào ở cả 2 nơi.

## Quy tắc cho AI

**Code style**
- Text UI: **tiếng Việt** · code identifier: **tiếng Anh**
- Không thêm comment cho code hiển nhiên — chỉ comment WHY khi thực sự cần
- Không thêm CSS framework (Bootstrap, Tailwind...) — dùng `app.css`/`landing.css` có sẵn

**Database & data**
- Không seed mock data inline — luôn qua `DbInitializer`
- Không commit `bin/`, `obj/`, log
- Không commit `appsettings.*.json` chứa mật khẩu thật → dùng User Secrets / env vars

**Khi chỉnh business logic**
- Đụng `Attendance` / `Payroll` → kiểm tra cả 3 nơi: Web Views, API endpoints, MAUI ViewModels
- Đụng `AttendanceStatus` enum → update mapping ở `AttendanceService`, all status switch trong views, `HomeViewModel.MapStatus` (MAUI)

**Khi reset database (dev)**
- Cookie cũ trong browser sẽ trỏ user không tồn tại → `Login` GET tự sign-out (đã handle)
- Yêu cầu user clear cookies / Incognito nếu vẫn loop
