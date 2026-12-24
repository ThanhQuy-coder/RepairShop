# SYSTEM OVERVIEW – REPAIRSHOP BACKEND

> **Tài liệu Phase 0 – Architecture Discovery**  
> **Trạng thái**: Verified from source code (chỉ đọc, không chỉnh sửa mã nguồn)  
> **Phạm vi**: Solution `RepairShop.slnx` (tập trung vào 5 project Backend và 2 project Tests tại `c:\N\university\ThucTapTotNghiep\RepairShop`)

---

## 1. Mục đích Hệ thống & Bối cảnh Nghiệp vụ

**RepairShop** là hệ thống quản lý quy trình sửa chữa, linh kiện và bảo hành thiết bị điện tử cho cửa hàng sửa chữa (`Phone`, `Laptop`, `Tablet`, `Smartwatch`, `Electronics`). Hệ thống số hóa toàn bộ vòng đời xử lý dịch vụ từ lúc đặt lịch/tiếp nhận thiết bị đến khi bàn giao và hậu mãi bảo hành.

### Chuỗi giá trị nghiệp vụ cốt lõi (Verified Fact)
Theo [RepairTicketStateMachine.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Tickets/RepairTicketStateMachine.cs) và [RepairStatusCodes.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Common/RepairStatusCodes.cs), vòng đời phiếu sửa chữa (`RepairTicket`) đi qua **11 trạng thái**:

1. `CHECKED_IN` (Đã tiếp nhận) → `ASSIGNED` (Đã phân công kỹ thuật viên) → `DIAGNOSING` (Đang chẩn đoán)
2. `DIAGNOSING` → `WAITING_APPROVAL` (Chờ khách duyệt báo giá)
3. Từ `WAITING_APPROVAL` có thể rẽ nhánh sang:
   - `IN_REPAIR` (Đang sửa chữa)
   - `WAITING_PARTS` (Chờ linh kiện) → `IN_REPAIR`
   - `ON_HOLD` (Tạm dừng) ↔ `WAITING_APPROVAL`
   - `CLOSED_REJECTED` (Đã đóng – từ chối sửa, trạng thái kết thúc)
4. `IN_REPAIR` → `QA_TESTING` (Kiểm tra chất lượng) ↔ `IN_REPAIR` (khi QA Fail)
5. `QA_TESTING` → `READY_FOR_PICKUP` (Sẵn sàng giao khách) → `DELIVERED` (Đã bàn giao, trạng thái kết thúc)

Các năng lực hỗ trợ bao quanh vòng đời này gồm: đặt lịch hẹn & cấu hình khung giờ (`Appointments`), quản lý khách hàng & thiết bị (`Customers`, `Devices`), quản lý danh mục hãng/dòng máy (`Brand`, `DeviceModel`), danh mục dịch vụ & bài viết (`Content`), triệu chứng chẩn đoán (`Diagnostics`), kiểm tra chất lượng 3 checklist (`Inspections`), quản lý linh kiện & xuất nhập tồn (`Inventory`), xuất hóa đơn & ghi nhận thanh toán (`Billing`), gói bảo hành & yêu cầu bảo hành tái sửa (`Warranty`), thông báo thời gian thực (`Notifications` qua SignalR), giám sát SLA (`SLA`), báo cáo doanh thu/lợi nhuận (`Reports`), đánh giá dịch vụ (`Reviews`) và tư vấn AI (`AIAdvisory`).

---

## 2. Tổng quan Hệ sinh thái Repository

Toàn bộ repository tại root gồm ba ứng dụng chính cùng khối kiểm thử (xem [README.md](file:///c:/N/university/ThucTapTotNghiep/RepairShop/README.md)):

- **`frontend/`** *(ngoài phạm vi khảo sát chi tiết Phase 0)*: Ứng dụng SPA React 19 + TypeScript + Vite giao tiếp với Backend qua HTTP/REST và SignalR.
- **`backend/`** *(trọng tâm Phase 0)*: ASP.NET Core Web API (.NET 10), đóng vai trò trung tâm xử lý nghiệp vụ và truy cập dữ liệu.
- **`ai-service/`** *(ngoài phạm vi khảo sát chi tiết Phase 0)*: Dịch vụ Python 3.12 + FastAPI + LangGraph (+ Ollama local) cung cấp suy luận chẩn đoán và tư vấn đa tác tử (MAS).
- **`tests/`**: Hai project kiểm thử tự động cho Backend (`Backend.UnitTests` và `Backend.IntegrationTests`).

```mermaid
flowchart LR
    FE["Frontend (React 19 + Vite)"] -->|"HTTP REST + JWT Bearer"| API["Backend.API (ASP.NET Core .NET 10)"]
    FE <-->|"SignalR WebSocket (/hubs/notifications)"| API
    API --> APP["Backend.Application (CQRS / MediatR)"]
    APP --> DOM["Backend.Domain (Entities & Rules)"]
    APP <--> INFRA["Backend.Infrastructure (EF Core + Services)"]
    INFRA <-->|"Npgsql (TCP)"| PG[("PostgreSQL Database")]
    INFRA -->|"HTTPS SDK"| CLD["Cloudinary (Image Storage)"]
    INFRA -->|"HTTP POST + X-Internal-Api-Key"| AI["FastAPI AI Service (/v1/advisory, /v1/agents/execute)"]
```

> **Architectural Observation**: Theo [AIConsultationClient.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/AI/AIConsultationClient.cs) và [AIServiceClient.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/AI/AIServiceClient.cs), AI Service hoàn toàn **không kết nối trực tiếp vào PostgreSQL**. Backend tự tổng hợp context (dịch vụ, linh kiện, tồn kho, lịch trống, gói bảo hành, phiếu/bảo hành của khách) gửi qua HTTP và thực hiện hậu kiểm Zero-Trust trước khi trả về cho Frontend.

---

## 3. Trách nhiệm Chính của Backend

1. **Single Source of Truth cho Dữ liệu & Nghiệp vụ**: Quản lý toàn bộ trạng thái bền vững trên PostgreSQL (32 bảng) và bảo vệ các bất biến nghiệp vụ (state machine của `RepairTicket`, tính tồn kho `Inventory`, ràng buộc phiên bản báo giá `Quote`, điều kiện hóa đơn/bảo hành/đánh giá).
2. **Xác thực & Phân quyền**: Cấp phát JWT Access Token + HttpOnly Refresh Token Cookie (`repairshop_refresh_token`), áp đặt 4 vai trò (`Admin`, `Receptionist`, `Technician`, `Customer`) qua 6 `AuthorizationPolicies` và kiểm tra quyền sở hữu tài nguyên (IDOR Guards).
3. **Điều phối Workflow & Tác vụ nền**: Cung cấp 26 REST Controllers, 1 SignalR Hub (`/hubs/notifications`) và 2 Background Workers (`AppointmentNoShowWorker`, `SlaMonitoringWorker`).
4. **Cổng tích hợp an toàn**: Kiểm soát lưu trữ ảnh (Cloudinary hoặc fallback cục bộ `wwwroot/uploads`) và bảo vệ luồng gọi AI Service bằng Circuit Breaker, giới hạn đồng thời (`SemaphoreSlim(2,2)`), và hậu kiểm dữ liệu.

---

## 4. Technology Stack Thực tế (Verified from `.csproj` & `Program.cs`)

| Nhóm | Công nghệ / Gói thực tế | Phiên bản | Nguồn xác minh |
|---|---|---|---|
| Nền tảng Runtime | `.NET` (`net10.0`), `Nullable=enable`, `ImplicitUsings=enable` | .NET 10 | Tất cả 7 file `.csproj` |
| Web API & Tài liệu | `Microsoft.AspNetCore.OpenApi`, `Swashbuckle.AspNetCore` | `10.0.3` / `10.2.3` | [Backend.API.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Backend.API.csproj) |
| CQRS & Mediator | `MediatR` | `14.2.0` | [Backend.Application.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Backend.Application.csproj) |
| Validation | `FluentValidation`, `FluentValidation.DependencyInjectionExtensions` | `12.1.1` | [Backend.Application.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Backend.Application.csproj) |
| ORM & Database | `Microsoft.EntityFrameworkCore`, `Npgsql.EntityFrameworkCore.PostgreSQL` | `10.0.10` / `10.0.3` | [Backend.Infrastructure.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Backend.Infrastructure.csproj) |
| Xác thực & Mật khẩu | `Microsoft.AspNetCore.Authentication.JwtBearer`, `System.IdentityModel.Tokens.Jwt`, `BCrypt.Net-Next` | `10.0.10` / `8.22.0` / `4.2.0` | [Backend.Infrastructure.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Backend.Infrastructure.csproj) |
| Logging | `Serilog.AspNetCore`, `Serilog.Enrichers.Environment`, Sinks Console & File | `10.0.0` | [Backend.API.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Backend.API.csproj) |
| Lưu trữ ảnh ngoài | `CloudinaryDotNet` | `1.29.3` | [Backend.Infrastructure.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Backend.Infrastructure.csproj) |
| Realtime & Rate Limiting | ASP.NET Core SignalR & `Microsoft.AspNetCore.RateLimiting` (built-in) | .NET 10 | [Program.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Program.cs) |
| Kiểm thử | `xunit` (`2.9.3`), `Moq` (`4.20.72`), `FluentAssertions` (`8.10.0`), `Testcontainers.PostgreSql` (`4.14.0`), `Microsoft.AspNetCore.Mvc.Testing` (`10.0.11`) | Xem `.csproj` | [Backend.UnitTests.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/tests/Backend.UnitTests/Backend.UnitTests.csproj), [Backend.IntegrationTests.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/tests/Backend.IntegrationTests/Backend.IntegrationTests.csproj) |

> **Architectural Observation (Sai lệch tài liệu vs Code)**: [README.md](file:///c:/N/university/ThucTapTotNghiep/RepairShop/README.md#L91) ghi Backend dùng "ASP.NET Core Identity", nhưng mã nguồn thực tế **không** sử dụng `Microsoft.AspNetCore.Identity` hay `IdentityDbContext` (`Not Found`). Hệ thống tự cài đặt thực thể `User`, `Role`, `RefreshToken`, băm mật khẩu bằng `BCrypt.Net-Next` và sinh JWT thủ công qua `JwtTokenGenerator`.

---

## 5. Cấu trúc Solution & Projects (`RepairShop.slnx`)

Solution [RepairShop.slnx](file:///c:/N/university/ThucTapTotNghiep/RepairShop/RepairShop.slnx) quản lý **7 projects** (5 Backend + 2 Tests). Lưu ý thư mục vật lý trên đĩa là `backend/` (chữ thường), tên project/assembly là `Backend.*`, còn phần lớn namespace C# lại mang tiền tố `RepairShop.*`:

| Project (`.csproj`) | Thư mục vật lý | Namespace chính | Vai trò chính |
|---|---|---|---|
| `Backend.Domain` | `backend/Backend.Domain` | `RepairShop.Domain.*` | 32 Entities, 15 Enums, `RepairTicketStateMachine`, Domain Exceptions, Constants |
| `Backend.Shared` | `backend/Backend.Shared` | `RepairShop.Shared.Models` | Chỉ chứa 1 class `ApiErrorResponse` |
| `Backend.Application` | `backend/Backend.Application` | `RepairShop.Application.*` *(+ nhiều file `global::`)* | 20 thư mục `Modules/*`, 40 Interfaces, 3 Access Guards, 1 Pipeline Behavior |
| `Backend.Infrastructure` | `backend/Backend.Infrastructure` | `RepairShop.Infrastructure.*` *(+ migrations `Backend.Infrastructure.*` & một số file `global::`)* | `AppDbContext` (32 `DbSet`), `UnitOfWork`, 23 Repositories, 5 Services/Generators, 31 Migrations, 8 Seeders, AI/Cloudinary/JWT/Workers |
| `Backend.API` | `backend/Backend.API` | `RepairShop.API.*` *(+ `InvoicesController`, `QuotesController`, `Program` ở `global::`)* | `Program.cs`, `ExceptionHandlingMiddleware`, `NotificationHub`, 26 Controllers |
| `Backend.UnitTests` | `tests/Backend.UnitTests` | `Backend.UnitTests.*` | 19 file unit test (Domain, Application handlers/validators, AI client) |
| `Backend.IntegrationTests` | `tests/Backend.IntegrationTests` | `Backend.IntegrationTests.*` | 24 file `.cs` (18 lớp kịch bản E2E/Concurrency/Auth/SignalR với PostgreSQL container) |

---

## 6. Khái quát Luồng Xử lý Request & Thành phần Kỹ thuật Chính

Một HTTP Request điển hình đi vào `Backend.API` qua chuỗi middleware trong [Program.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Program.cs#L98-L127):

`ExceptionHandlingMiddleware` → `SerilogRequestLogging` → (`Swagger` nếu Development) → `HttpsRedirection` → `StaticFiles` → `Cors("AllowFrontend")` → `Authentication (JWT)` → `Authorization (Policies/Roles)` → `MapControllers()` → (`UseRateLimiter()`) → Controller Action → `IMediator.Send(...)` → `ValidationBehaviour<,>` → Command/Query Handler → Repository / Query Service / `IUnitOfWork` → `AppDbContext` (`SynchronizeTicketSlaLifecycleAsync` + PostgreSQL) → HTTP Response.

*(Chi tiết pipeline và các ngoại lệ đi thẳng `ISlaQueryService` hoặc `IRefreshTokenService` xem tại [REQUEST_FLOW.md](./REQUEST_FLOW.md).)*

### Bảng Bằng chứng Tổng quan (Evidence Table)

| Finding | Evidence | Relationship | Impact | Confidence |
|---|---|---|---|---|
| Backend tổ chức theo Clean Architecture 5 project + 2 test project | [RepairShop.slnx](file:///c:/N/university/ThucTapTotNghiep/RepairShop/RepairShop.slnx), 5 file `.csproj` trong `backend/` | `API` → `Application` + `Infrastructure` + `Shared`; `Infrastructure` → `Application` + `Domain` + `Shared`; `Application` → `Domain` + `Shared` | Độc lập compile-time theo tầng kỹ thuật, chưa tách assembly theo module nghiệp vụ | High |
| Tự cài đặt Auth thay vì ASP.NET Core Identity | [Backend.Infrastructure.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Backend.Infrastructure.csproj), [PasswordHasher.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Identity/PasswordHasher.cs), [JwtTokenGenerator.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Identity/JwtTokenGenerator.cs) | `User`, `Role`, `RefreshToken` được map trực tiếp trên `AppDbContext` | Đơn giản hóa schema và DI, không kéo theo bảng `AspNetUsers` | High |
| AI Service hoàn toàn tách DB và đi qua hậu kiểm Zero-Trust | [AIConsultationClient.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/AI/AIConsultationClient.cs), [AIServiceClient.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/AI/AIServiceClient.cs) | Backend đọc PostgreSQL, gửi context qua HTTP header `X-Internal-Api-Key`, tự ghi đè giá/ID trước khi trả về | AI có thể down hoặc gợi ý sai mà không phá vỡ dữ liệu giá/tồn kho của Backend | High |
