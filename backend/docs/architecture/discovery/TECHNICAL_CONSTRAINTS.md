# TECHNICAL CONSTRAINTS – REPAIRSHOP BACKEND

> **Tài liệu Phase 0 – Architecture Discovery**  
> **Mục đích**: Ghi nhận toàn bộ ràng buộc kỹ thuật, nền tảng, database, bảo mật, cấu hình và quy ước hiện hữu cần được bảo toàn hoặc tính đến trong các pha tái cấu trúc tiếp theo.

---

## 1. Ràng buộc Nền tảng & Dependencies (Phải bảo toàn)

1. **Target Framework & Trình biên dịch**:
   - Toàn bộ 7 project trong [RepairShop.slnx](file:///c:/N/university/ThucTapTotNghiep/RepairShop/RepairShop.slnx) chạy `.NET 10` (`net10.0`) với `<Nullable>enable</Nullable>` và `<ImplicitUsings>enable</ImplicitUsings>`.
2. **Thư viện Cốt lõi Đã Chốt**:
   - **MediatR `14.2.0`** & **FluentValidation `12.1.1`**: Bảo toàn mô hình CQRS dispatch và `ValidationBehaviour`.
   - **EF Core `10.0.10` + Npgsql `10.0.3`**: Bảo toàn PostgreSQL ORM.
   - **Tự quản lý Auth**: Dùng `BCrypt.Net-Next 4.2.0`, `System.IdentityModel.Tokens.Jwt 8.22.0` và `Microsoft.AspNetCore.Authentication.JwtBearer 10.0.10` (không dùng ASP.NET Identity).
   - **Serilog `10.0.0`**, **CloudinaryDotNet `1.29.3`**, **Swashbuckle `10.2.3`**, **xUnit `2.9.3` + Moq + FluentAssertions + Testcontainers.PostgreSql `4.14.0`**.
   - **Không dùng** AutoMapper/Mapster hay Polly (tái cấu trúc không nên tự ý thay thế nếu chưa có phê duyệt).

---

## 2. Ràng buộc Cơ sở dữ liệu & PostgreSQL (Nguyên tắc #6)

1. **Bảo toàn PostgreSQL & Schema 32 Bảng**: Toàn bộ 31 migrations hiện tại trong `Backend.Infrastructure/Persistence/Migrations/` và 32 bảng tương ứng là schema đang vận hành.
2. **Phụ thuộc Tính năng Đặc thù PostgreSQL**:
   - `AppointmentConfiguration` sử dụng cột hệ thống `xmin` của PostgreSQL làm `IsRowVersion()`.
   - `AppointmentRepository` gọi trực tiếp SQL `SELECT pg_advisory_xact_lock(hashtext(...))` để tuần tự hóa đặt lịch và chuyển lịch hẹn sang phiếu sửa chữa.
   - **Hệ quả**: Hệ thống **không tương thích** với EF InMemory hay SQLite; mọi bài kiểm thử tích hợp bắt buộc chạy trên PostgreSQL thật (qua `Testcontainers.PostgreSql` `postgres:16-alpine`).
3. **Npgsql ExecutionStrategy & Transaction**:
   - Mọi transaction tường minh phải bọc qua `_context.Database.CreateExecutionStrategy().ExecuteAsync(...)` như [UnitOfWork.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/UnitOfWork.cs) để không xung đột với cơ chế retry của Npgsql.
4. **Cơ chế Seed Kép lúc Startup**:
   - `Program.cs` chạy `Database.MigrateAsync()` và `IDataSeeder` (`Order` 10 → 50) trên mọi môi trường khi khởi động; các thay đổi về bảng hoặc dữ liệu danh mục phải giữ tương thích với các `HasData` và `IDataSeeder` idempotent này.

---

## 3. Ràng buộc Hợp đồng API, Xác thực & Bảo mật (Nguyên tắc #8, #9)

1. **Tương thích Hợp đồng HTTP & Realtime**:
   - Bảo toàn URL routes của 26 Controllers, HTTP verbs, payload JSON `camelCase`, cấu trúc lỗi `ApiErrorResponse` (`{ success, message, errors }`) từ `ExceptionHandlingMiddleware`, và SignalR hub `/hubs/notifications` với sự kiện `"ReceiveNotification"`.
   - Bảo toàn cookie Refresh Token tên `repairshop_refresh_token` (`HttpOnly = true`, `Secure = true`, `SameSite = Strict`, `Path = "/api/auth"`, `Expires = +30d`).
2. **Xác thực & Phân quyền**:
   - Bảo toàn 4 vai trò (`Admin`, `Receptionist`, `Technician`, `Customer`) và 6 `AuthorizationPolicies`.
   - `JwtBearerOptions` cố định `MapInboundClaims = false`, `ClockSkew = TimeSpan.Zero`, `RoleClaimType = "role"`, và trích xuất `?access_token=` cho đường dẫn `/hubs`.
   - `CurrentUserService` đọc `sub` (`UserId`), `"role"` (`Role`), `phone_number` (`Phone`).
3. **Giới hạn Bảo mật & Tài nguyên**:
   - Giới hạn multipart upload tối đa **5 MB** ở cả `FormOptions` (`Program.cs`) và `[RequestSizeLimit]` / `ImageFileValidator`.
   - Bảo toàn 3 Rate Limiting policies (`PublicTrackingPolicy` 20/phút, `PublicAppointmentLookupPolicy` 5/phút/IP, `PublicAiConsultPolicy` 10/phút/IP — trả `429 TooManyRequests`) và giới hạn tra cứu 5 req/phút theo SĐT trong `AppointmentsController`.
   - Bảo toàn CORS `"AllowFrontend"` (`http://localhost:5173`, `http://localhost:5174` với `AllowCredentials()`).

---

## 4. Ràng buộc Cấu hình & Môi trường

| Khóa cấu hình | Mức độ | Hành vi khi thiếu / Giá trị mặc định | Nguồn |
|---|---|---|---|
| `ConnectionStrings:DefaultConnection` | **Bắt buộc** | Ném `InvalidOperationException` lúc startup | `Infrastructure/DependencyInjection.cs` |
| `Jwt` (`Secret`, `Issuer`, `Audience`, `ExpiryMinutes`) | **Bắt buộc** | Ném `InvalidOperationException` lúc startup (`ExpiryMinutes` mặc định 60) | `Infrastructure/DependencyInjection.cs`, `JwtSettings.cs` |
| `AIService` (`BaseUrl`, `TimeoutSeconds`, `ConsultTimeoutSeconds`) & `AIService:InternalApiKey` | **Bắt buộc** | Ném `InvalidOperationException` lúc startup nếu thiếu section hoặc `InternalApiKey` | `Infrastructure/DependencyInjection.cs` |
| `Cloudinary` (`CloudName`, `ApiKey`, `ApiSecret`, `TimeoutMilliseconds`) | Tùy chọn | Thiếu một trong 3 credentials sẽ tự động fallback lưu ảnh vào `wwwroot/uploads/` | `CloudinaryFileStorageService.cs` |
| `Appointment:NoShowGraceMinutes` | Tùy chọn | Mặc định `15` phút | `AppointmentNoShowWorker.cs` |
| `Appointment:TimeZone` | Tùy chọn | Mặc định `"SE Asia Standard Time"` (cần lưu ý kiểm tra tương thích ID múi giờ Windows/Linux khi container hóa) | `BusinessClock.cs` |
| `Sla:DueSoonThresholdPercent` | Tùy chọn | Mặc định `20` (%) | `SlaMonitoringWorker.cs` |

*(Ghi chú bảo mật: `appsettings.Development.json` hiện đang lưu các giá trị cấu hình thực cho DB, JWT, Cloudinary và InternalApiKey thay vì để placeholder/User Secrets; tài liệu Phase 0 không sao chép bất kỳ giá trị secret nào.)*

---

## 5. Ràng buộc Kiến trúc Nội tại Ảnh hưởng trực tiếp đến Modularization

1. **Ràng buộc biên dịch `internal` trong `Backend.Domain`**: `RepairTicket` gọi trực tiếp `internal Invoice(...)` (`Billing`) và `inventory.RecordAutoExport` → `internal InventoryTransaction(...)` (`Inventory`). Việc tách `Backend.Domain` thành các assembly riêng đòi hỏi phải thiết kế lại cơ chế khởi tạo/giao tiếp qua abstraction hoặc domain service/event thay vì gọi thẳng `internal` xuyên module.
2. **Hook `SynchronizeTicketSlaLifecycleAsync` trong `AppDbContext.SaveChangesAsync`**: Mọi refactor tách `RepairTicket` và `TicketSLA` khỏi `AppDbContext` chung phải giữ nguyên hành vi đóng SLA cũ và mở SLA mới đồng bộ/nhất quán cho toàn bộ các integration test hiện có (`SlaManagementScenarioTests`, `FullEndToEndScenarioTests`).
3. **Chuẩn hóa Namespace & Assembly**: Bất kỳ chiến lược tách module nào cũng phải xử lý dứt điểm 70 file đang ở `global::` và 4 file sai namespace trước hoặc ngay đầu quá trình cấu trúc lại.
