# CURRENT ARCHITECTURE – REPAIRSHOP BACKEND

> **Tài liệu Phase 0 – Architecture Discovery**  
> **Mục đích**: Mô tả kiến trúc thực tế, phân tầng, ranh giới project, cơ chế Dependency Injection và các sai lệch đã xác minh so với quy ước Clean Architecture.

---

## 1. Phong cách Kiến trúc Hiện tại (Current Architecture Style)

**Verified Fact**: RepairShop Backend hiện được xây dựng theo phong cách **Centralized Layered Clean Architecture with Feature Folders** (Kiến trúc phân tầng Clean Architecture tập trung, kết hợp chia thư mục con `Modules/*` theo tính năng ở tầng `Domain` và `Application`).

Hệ thống **chưa phải là Modular Monolith** thực thụ vì:
1. Các ranh giới `.csproj` được cắt theo **tầng kỹ thuật toàn cục** (`Domain`, `Application`, `Infrastructure`, `API`, `Shared`), không cắt theo module nghiệp vụ.
2. Toàn bộ 40 interface ứng dụng nằm chung trong `Backend.Application/Common/Interfaces/`.
3. Toàn bộ 32 thực thể được quản lý bởi một `AppDbContext` duy nhất trong `Backend.Infrastructure/Persistence/AppDbContext.cs`, và 28 file repository/query service nằm chung trong `Backend.Infrastructure/Persistence/Repositories/`.
4. Các module tham chiếu trực tiếp entity, repository, DTO và access guard của nhau tự do trong cùng assembly.

---

## 2. Cấu trúc Project, Trách nhiệm Tầng & Chiều Phụ thuộc

### Đồ thị Phụ thuộc Project (`ProjectReference`)

```mermaid
flowchart TD
    UT["Backend.UnitTests"] --> API
    UT -.->|"Chỉ tham chiếu App/Dom/Infra"| APP["Backend.Application"]
    UT --> DOM["Backend.Domain"]
    UT --> INFRA["Backend.Infrastructure"]
    IT["Backend.IntegrationTests"] --> API["Backend.API"]
    IT --> INFRA
    IT --> APP
    IT --> DOM

    API --> APP
    API --> INFRA
    API --> SHD["Backend.Shared"]
    INFRA --> APP
    INFRA --> DOM
    INFRA --> SHD
    APP --> DOM
    APP --> SHD
```

*(Lưu ý: Trên sơ đồ thực tế từ [Backend.UnitTests.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/tests/Backend.UnitTests/Backend.UnitTests.csproj), `Backend.UnitTests` tham chiếu `Backend.Application`, `Backend.Domain`, `Backend.Infrastructure` — không tham chiếu `Backend.API`.)*

### Trách nhiệm Chi tiết Từng Project

1. **`Backend.Domain`** ([Backend.Domain.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Backend.Domain.csproj) — 54 files `.cs`, 0 NuGet, 0 ProjectReference):
   - Chứa `Common/` (`BaseEntity`, `Roles`, `RepairStatusCodes`, `NotificationTypes`, 4 Shared Enums, 4 Exceptions) và 15 thư mục `Modules/*` chứa 32 Entities, 11 Module Enums, `RepairTicketStateMachine`, `TicketStatusExtensions`.
   - **Không có** Value Object, Domain Event, hay Repository Interface (`Not Found`).
   - Sử dụng `private set` trên hầu hết thuộc tính và `internal` constructor trên 6 child entities (`Invoice`, `InventoryTransaction`, `QuoteItem`, `RepairTicketStatusHistory`, `TicketImage`, `TicketPart`) để ép khởi tạo qua Aggregate Root trong cùng assembly `Backend.Domain`.

2. **`Backend.Shared`** ([Backend.Shared.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Shared/Backend.Shared.csproj) — 1 file `.cs`, 0 NuGet, 0 ProjectReference):
   - Chỉ chứa [ApiErrorResponse.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Shared/Models/ApiErrorResponse.cs) (`Success`, `Message`, `Errors`). Không chứa building blocks hay base classes dùng chung nào khác.

3. **`Backend.Application`** ([Backend.Application.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Backend.Application.csproj) — tham chiếu `Backend.Domain`, `Backend.Shared`; NuGet: `MediatR`, `FluentValidation`):
   - `Common/`: 3 static Authorization Guards (`TicketAccessGuard`, `QuoteAccessGuard`, `NotificationAccessGuard`), `ValidationBehaviour<,>`, 7 Application Exceptions, 40 Interfaces.
   - `Modules/`: 20 thư mục tính năng chứa Commands, Queries, Handlers, DTOs, Validators, Mappers (`TicketMapper`, `QuoteMapper`, `InspectionMapper`, `AppointmentMappingExtensions`), Helpers (`TicketNotificationHelper`, `OtpGenerator`) và `IAuthService`/`AuthService` (dead code).

4. **`Backend.Infrastructure`** ([Backend.Infrastructure.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Backend.Infrastructure.csproj) — tham chiếu `Backend.Application`, `Backend.Domain`, `Backend.Shared`):
   - `Persistence/`: `AppDbContext` (32 `DbSet`), `UnitOfWork`, 30 EF Configuration files (32 classes), 31 Migrations + Snapshot, 28 file trong `Repositories/` (23 Repositories + 5 Query/CodeGen/Notification Services), 10 file trong `Seeders/` (`ApplicationDbContextInitialiser` + 8 `IDataSeeder`).
   - `Identity/`: `AuthorizationPolicies`, `CurrentUserService`, `JwtSettings`, `JwtTokenGenerator`, `PasswordHasher`, `RefreshTokenService`.
   - `AI/`: `AIServiceClient`, `AIConsultationClient`, `AICircuitBreaker`, `AIPriceRangeValidator`, `AIServiceContracts`, `AIServiceSettings`.
   - `ExternalServices/`: `CloudinaryFileStorageService`, `CloudinarySettings`, `TicketCodeGenerator`.
   - `Appointments/` & `SLA/` & `Time/`: `AppointmentNoShowWorker`, `SlaMonitoringWorker`, `BusinessClock`.

5. **`Backend.API`** ([Backend.API.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Backend.API.csproj) — tham chiếu `Backend.Application`, `Backend.Infrastructure`, `Backend.Shared`):
   - `Program.cs`: Composition Root và cấu hình HTTP Pipeline.
   - `Controllers/`: 26 REST Controllers.
   - `Middleware/`: `ExceptionHandlingMiddleware`.
   - `Hubs/`: `NotificationHub` (`/hubs/notifications`) và `SignalRNotificationPusher`.
   - `Filters/`: trống (chỉ có `.gitkeep`).

---

## 3. Dependency Injection & Application Composition Root

### 3.1 `Backend.API/Program.cs`
Theo [Program.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Program.cs#L20-L128):
- **Logging**: Bootstrap logger Serilog → `builder.Host.UseSerilog(...)` đọc từ cấu hình (`appsettings.json`: Console + File `Logs/log-.txt` rolling theo ngày, giữ 14 ngày).
- **Đăng ký Application & Infrastructure**: `AddApplication()`, `AddInfrastructure(builder.Configuration)`.
- **Upload Limit**: `FormOptions.MultipartBodyLengthLimit = 5 * 1024 * 1024` (5 MB).
- **Rate Limiting**: 3 policies với `RejectionStatusCode = 429`:
  - `PublicTrackingPolicy`: Fixed window **global** (không phân partition theo IP!), 20 req/phút, `QueueLimit = 0`.
  - `PublicAppointmentLookupPolicy`: Partition theo `RemoteIpAddress`, 5 req/phút/IP.
  - `PublicAiConsultPolicy`: Partition theo `RemoteIpAddress`, 10 req/phút/IP.
- **CORS**: Policy `"AllowFrontend"` cho phép `http://localhost:5174` và `http://localhost:5173` với `AllowAnyHeader()`, `AllowAnyMethod()`, `AllowCredentials()`.
- **SignalR**: `AddSignalR()`, `AddSingleton<INotificationPusher, SignalRNotificationPusher>()` (đăng ký ở `Backend.API` vì dùng `IHubContext<NotificationHub>`).
- **Khởi tạo DB lúc Startup** ([Program.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Program.cs#L111-L118)): Tạo scope lấy `ApplicationDbContextInitialiser`, chạy `InitialiseAsync()` (`Database.MigrateAsync()`) và `SeedAsync()` (chạy cả 8 `IDataSeeder` theo `Order` tăng dần) trên mọi môi trường.

### 3.2 `Backend.Application/DependencyInjection.cs`
Theo [Backend.Application/DependencyInjection.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/DependencyInjection.cs):
- `AddMediatR` quét toàn bộ assembly `Backend.Application`.
- `AddValidatorsFromAssembly` quét toàn bộ `AbstractValidator<T>` trong `Backend.Application`.
- `AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>))`.
- `AddScoped<IOtpGenerator, OtpGenerator>()`.

### 3.3 `Backend.Infrastructure/DependencyInjection.cs`
Theo [Backend.Infrastructure/DependencyInjection.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/DependencyInjection.cs):
- **DbContext**: `AddDbContext<AppDbContext>` dùng Npgsql (`MigrationsAssembly` = `Backend.Infrastructure`). Luôn bật `EnableDetailedErrors()`, `EnableSensitiveDataLogging()` và `LogTo(Console.WriteLine, LogLevel.Information)`.
- **Lifetimes**:
  - **Singleton**: `IBusinessClock` (`BusinessClock`), `IAICircuitBreaker` (`AICircuitBreaker`), plus `INotificationPusher` từ `API`.
  - **Hosted Services**: `SlaMonitoringWorker`, `AppointmentNoShowWorker` (dùng `IServiceScopeFactory` để tạo scope mới mỗi 5 phút).
  - **Typed HttpClient (Transient handler pipeline)**: `IAIService -> AIServiceClient` (`TimeoutSeconds = 30`), `IAIConsultationService -> AIConsultationClient` (`ConsultTimeoutSeconds = 60`), đều gắn header `X-Internal-Api-Key`.
  - **Scoped**: Toàn bộ 23 Repositories, `UnitOfWork`, `NotificationService`, `ReportsQueryService`, `ServiceCatalogQueryService`, `SlaQueryService`, `TicketCodeGenerator`, `WarrantyCodeGenerator`, `PasswordHasher`, `JwtTokenGenerator`, `RefreshTokenService`, `CurrentUserService`, `IAuthService -> AuthService` (unused), `CloudinaryFileStorageService`, `ApplicationDbContextInitialiser`, và toàn bộ 8 `IDataSeeder` (đăng ký qua reflection scan).
- **JWT & Authorization**:
  - `MapInboundClaims = false`, `ClockSkew = TimeSpan.Zero`, `RoleClaimType = "role"`.
  - `JwtBearerEvents.OnMessageReceived`: Đọc `access_token` từ query string khi path bắt đầu bằng `/hubs`.
  - 6 Policies (`AuthorizationPolicies`): `AdminOnly`, `StaffOnly` (`Admin, Receptionist, Technician`), `ReceptionistOrAdmin`, `TechnicianOrAdmin`, `InventoryViewers` (`Technician, Admin`), `CustomerOrReceptionist` (`Customer, Receptionist, Admin`).

---

## 4. Quy ước Kiến trúc Thực tế vs Các Sai lệch Đã Xác minh

### Quy ước đang được duy trì tốt (Verified Fact)
- Tầng `Backend.Domain` sạch phụ thuộc ngoài (0 NuGet, 0 tham chiếu framework web/EF Core).
- Đa số Controller (24/26) giữ vai trò mỏng: nhận HTTP request, gọi `_mediator.Send(...)` và trả `ActionResult`.
- Xử lý lỗi tập trung qua `ExceptionHandlingMiddleware` trả về định dạng thống nhất `ApiErrorResponse`.
- Tích hợp AI áp dụng nhất quán nguyên tắc context-first và zero-trust post-validation.

### Sai lệch đáng chú ý so với Clean Architecture / Quy ước dự án

| Finding | Evidence | Relationship | Impact | Confidence |
|---|---|---|---|---|
| `Backend.API` tham chiếu trực tiếp các class cụ thể trong `Backend.Infrastructure` | 21/26 Controllers `using RepairShop.Infrastructure.Identity;` ([TicketsController.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Controllers/TicketsController.cs#L2)), [Program.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Program.cs#L10) gọi `ApplicationDbContextInitialiser` | `Backend.API` vừa làm Composition Root vừa couple trực tiếp tới hằng số/lớp Infrastructure trong từng Controller | Gây vướng nếu muốn hạn chế `API` chỉ thấy abstractions của các module | High |
| Bỏ qua MediatR ở `SlaDashboardController` và gọi trùng ở `AuthController` | [SlaDashboardController.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Controllers/SlaDashboardController.cs#L13) inject `ISlaQueryService`; [AuthController.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Controllers/AuthController.cs) inject `IMediator` + `IRefreshTokenService`; [AuthService.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Identity/AuthService.cs) không được gọi | `AuthController` bỏ JWT từ `RegisterCommandHandler`/`LoginCommandHandler` để sinh JWT lần 2 qua `_refreshTokens.IssueAsync` | Phá vỡ tính nhất quán CQRS tại `SlaDashboardController` và tạo mã chết (`IAuthService`) + thao tác thừa tại `AuthController` | High |
| 70 file mã nguồn thiếu `namespace` (`global::`) và 4 file sai `namespace` | `ArriveAppointmentCommand` trong [ArriveAppointmentCommand.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Appointments/Commands/ArriveAppointmentCommand.cs#L4) khai báo `RepairShop.Domain.Modules.Appointments`; 4 interface trong `Common/Interfaces/`, toàn bộ `Billing`, 20 file `Tickets`, 10 file `Quotes`, 8 file `Configurations` thiếu `namespace` | Các symbol ở `global::` hiển thị khắp nơi mà không cần `using` | Che khuất ranh giới phụ thuộc giữa các module khi phân tích tĩnh bằng namespace | High |
| `AppDbContext.SaveChangesAsync` nhúng logic nghiệp vụ đồng bộ `TicketSLA` | [AppDbContext.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/AppDbContext.cs#L67-L116) | Mỗi khi `RepairTicket` thêm mới hoặc đổi `StatusId`, `AppDbContext` tự động đóng/tạo `TicketSLA` | Ràng buộc ngầm tầng Persistence giữa module `Tickets`, `Devices` và `SLA`; tách `DbContext` theo module sẽ phá vỡ cơ chế này nếu không thay thế bằng Domain/Integration Event | High |
| Truy cập ngược DTO từ `Common/Interfaces` và trộn lẫn Infrastructure | 6 interface trong `Backend.Application/Common/Interfaces/` trả DTO từ `Modules/*/DTOs`; `SlaQueryService` phụ thuộc `ICurrentUserService` | Hạ tầng biết cấu trúc DTO tầng Application và đọc ngữ cảnh HTTP user | Ranh giới Application–Infrastructure không thuần khiết; khó tách từng module độc lập | High |
