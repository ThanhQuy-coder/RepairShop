# CURRENT ARCHITECTURE ASSESSMENT – REPAIRSHOP BACKEND

> **Bước thực hiện**: CHECKLIST 1 – Current Architecture Assessment  
> **Trạng thái**: Approved (Đã được người dùng xác nhận thông qua)  
> **Tài liệu đầu vào**:
> - Baseline quyết định đã phê duyệt: [PHASE_1_DECISION_BASELINE.md](./PHASE_1_DECISION_BASELINE.md) (`Approved`)
> - Kết quả thực thi ổn định hóa Phase 0: [ISS_EXECUTION_REPORT.md](../report/ISS_EXECUTION_REPORT.md)
> - Bộ tài liệu khảo sát Phase 0: [CURRENT_ARCHITECTURE.md](../discovery/CURRENT_ARCHITECTURE.md), [MODULE_CATALOG.md](../discovery/MODULE_CATALOG.md), [DEPENDENCY_MAP.md](../discovery/DEPENDENCY_MAP.md), [DATABASE_MAP.md](../discovery/DATABASE_MAP.md), [CQRS_CONVENTIONS.md](../discovery/CQRS_CONVENTIONS.md), [REQUEST_FLOW.md](../discovery/REQUEST_FLOW.md), [INTEGRATION_MAP.md](../discovery/INTEGRATION_MAP.md), [TESTING_OVERVIEW.md](../discovery/TESTING_OVERVIEW.md), [TECHNICAL_CONSTRAINTS.md](../discovery/TECHNICAL_CONSTRAINTS.md), [KNOWN_ISSUES.md](../discovery/KNOWN_ISSUES.md).

---

## 1. Mục tiêu & Nguyên tắc Đánh giá

Tài liệu này đánh giá khách quan kiến trúc hiện tại của **RepairShop Backend** (trên trạng thái mã nguồn thực tế **sau đợt ổn định hóa 14 mục ISS cuối Phase 0**, theo giả định đã duyệt `ASM-001`) so với chiến lược mục tiêu đã phê duyệt: **Modular Monolith áp dụng Clean Architecture độc lập bên trong từng Business Module** (`STR-01`..`STR-10`, `DEC-01`..`DEC-05`).

### Thang phân loại chuẩn

| Classification | Ý nghĩa trong đánh giá này |
|---|---|
| **Compliant** | Đã đáp ứng đầy đủ nguyên tắc Modular Monolith & Clean Architecture mục tiêu; cần bảo toàn. |
| **Partially Compliant** | Có nền tảng đúng hướng nhưng còn lỗ hổng ranh giới, bất nhất hoặc rò rỉ phụ thuộc cần chỉnh sửa từng phần. |
| **Non-compliant** | Trái ngược trực tiếp với nguyên tắc cô lập module / sở hữu dữ liệu / Clean Architecture mục tiêu; bắt buộc thiết kế lại trong Phase 1 và refactor ở Phase 2. |
| **Unknown** | Chưa đủ bằng chứng thực thi runtime để kết luận chắc chắn trong phạm vi thiết kế tĩnh Phase 1. |

---

## 2. Ma trận Tổng hợp 12 Khía cạnh Kiến trúc

| # | Khía cạnh đánh giá | Phân loại | Điểm mạnh hiện có (Cần bảo toàn) | Khoảng cách chính so với Modular Monolith | Mã vấn đề liên quan |
|---|---|---|---|---|---|
| 1 | **Project Structure** | **Partially Compliant** | 5 project Backend + 2 project Test `.NET 10` biên dịch sạch; đã xử lý 100% file `global::` (`ISS-004`). | `Infrastructure` phẳng hoàn toàn (không chia theo module); lệch tiền tố Assembly (`Backend.*`) vs Namespace (`RepairShop.*`); `Backend.Shared` chỉ có 1 file. | `ARC-001` |
| 2 | **Layer Separation** | **Partially Compliant** | `Backend.Domain` thuần khiết (0 NuGet); `ExceptionHandlingMiddleware` xử lý lỗi tập trung (`ISS-006`). | Controllers tham chiếu trực tiếp `Infrastructure.Identity`; 6 interfaces ở `Application` lộ DTO xuống `Infrastructure`; `AppDbContext` chứa logic SLA; Workers bỏ qua `Application`. | `ARC-002`, `ARC-003`, `ARC-007` |
| 3 | **Dependency Direction** | **Partially Compliant** | Đồ thị `.csproj` một chiều sạch (**Compliant** ở cấp project), không có vòng lặp biên dịch giữa các `.csproj`. | **Non-compliant** ở cấp module nội bộ: 5 cặp phụ thuộc vòng hai chiều trong `Domain`; phụ thuộc hai chiều `Services` ↔ `Reviews` và `Tickets` ↔ `Inspections`; 3 file lệch path vs namespace. | `ARC-004`, `ARC-006` |
| 4 | **Module Cohesion** | **Non-compliant** | Một số thư mục (`Customers`, `Appointments`, `Notifications`, `Reviews`) có phạm vi nghiệp vụ khá rõ ở tầng `Application`. | Lệch pha số lượng module giữa `Domain` (15), `Application` (20) và `Infrastructure` (0); trộn `Content` với `Service` (`DEC-01`), tách rời `Identity`/`Users` + `Auth/OtpGenerator` (`DEC-03`), tách `Warranty`/`WarrantyPackage` (`DEC-04`), trộn `Brand`/`DeviceModel` với `Device` (`UNR-001`). | `ARC-005` |
| 5 | **Cross-module Coupling** | **Non-compliant** | Chỉ có 3 lời gọi qua `IMediator` ở tầng Application; tích hợp AI tách biệt qua HTTP + Zero-Trust. | Không có `Contracts` công khai hay Domain/Integration Events; handlers inject trực tiếp 3–5 repositories của module khác; `RepairTicket` gọi `internal` constructor của `Billing`/`Inventory`; đọc JOIN trực tiếp 4–8 bảng xuyên module. | `ARC-006`, `ARC-007`, `ARC-008` |
| 6 | **Database Ownership** | **Non-compliant** | Schema PostgreSQL 31 bảng active ổn định (`ISS-015` đã gỡ bảng thừa), có `xmin` và `pg_advisory_xact_lock` cho `Appointments`. | 1 `AppDbContext` phơi bày toàn bộ 31 `DbSet` cho mọi class ở `Infrastructure`; `IRepairTicketRepository` track entity của 3 module khác; `RepairTicket` giữ `Cascade Delete` sang 5 module; thiếu Global Soft-Delete Filter; `Inventories` thiếu concurrency token. | `ARC-009`, `ARC-010` |
| 7 | **CQRS Implementation** | **Partially Compliant** | `MediatR 14.2.0` + `ValidationBehaviour` gọn nhẹ; đã khắc phục lỗi thiếu handler `ISS-001`, lỗi Re-quote `ISS-002` và các vòng lặp N+1 chính `ISS-014`. | `SlaDashboardController` bỏ qua MediatR; tồn tại 3 kiểu tổ chức handler lộn xộn (có cả nested handler class), file đặt sai chỗ/sai tên, dead commands, thiếu `AbstractValidator` ở ~17 commands, dùng `IUnitOfWork` không nhất quán. | `ARC-011` |
| 8 | **Domain Model Organization** | **Partially Compliant** | Thực thể giàu hành vi (`private set`, domain methods, `RepairTicketStateMachine`), bảo vệ tốt bất biến nội bộ. | `RepairTicket` bị biến thành "God Aggregate" ôm hành vi khởi tạo của `Billing`, `Inventory`, `Warranty`, `Reviews`; không có Domain Events (`Not Found`); vùng `ON_HOLD` (`ISS-007`) & `Warranty.Void` (`ISS-017`) đang đóng băng chờ cập nhật. | `ARC-004`, `ARC-006` |
| 9 | **Dependency Injection** | **Non-compliant** | Lifetimes hợp lý (`Scoped` repos, `Singleton` clock/circuit-breaker); đã chuyển sang User Secrets & dev-only logging (`ISS-003`), gỡ `IAuthService` (`ISS-008`). | Đăng ký tập trung toàn cục tại 1 file `Infrastructure/DependencyInjection.cs` và 1 file `Application/DependencyInjection.cs`; các module chưa tự đóng gói đăng ký DI và data seeders của riêng mình. | `ARC-012` |
| 10 | **Shared Components** | **Non-compliant** | `ApiErrorResponse`, `BaseEntity`, `DomainException`, `ValidationBehaviour`, `ICurrentUserService`, `IUnitOfWork` là các building blocks hợp lệ. | `Domain/Common` và `Application/Common` đang bị lạm dụng làm nơi chứa 33+ module-specific interfaces, 3 module access guards, 4 module exceptions và nhiều hằng số/enum nghiệp vụ riêng (`STR-05`). | `ARC-013` |
| 11 | **Testing Architecture** | **Partially Compliant** | 169 Unit Tests pass 100% + 18 lớp kịch bản Integration Tests rất mạnh chạy trên PostgreSQL Testcontainers thật. | **0 Architecture Tests** (`DEC-05`); 18 lớp integration test dùng chung 1 DB tích lũy trạng thái tuần tự; `CustomWebApplicationFactory` cần nâng cấp constructor mới (`CS0618`). | `ARC-014` |
| 12 | **API Boundary** | **Partially Compliant** *(kèm 1 điểm **Unknown**)* | Hợp đồng REST JSON, Cookie Refresh Token, CORS, SignalR `/hubs/notifications` ổn định (`STR-09`). | `TicketsController` ôm 23 endpoints của 7 module; trùng endpoint `me` giữa `AuthController` và `UsersController`; rò rỉ parse/validate ở một số controllers; hành vi thực thi runtime của `app.UseRateLimiter()` đặt sau `app.MapControllers()` (`ISS-012`) thuộc diện **Unknown** cho tới khi chạy test 429 trên `.NET 10`. | `ARC-015` |

---

## 3. Đánh giá Chi tiết Từng Khía cạnh (1 → 12)

### 3.1. Project Structure — `Partially Compliant`
- **Discovery Finding**:
  - Solution [RepairShop.slnx](file:///c:/N/university/ThucTapTotNghiep/RepairShop/RepairShop.slnx) gồm 5 project mã nguồn (`Backend.Domain`, `Backend.Shared`, `Backend.Application`, `Backend.Infrastructure`, `Backend.API`) và 2 project test (`Backend.UnitTests`, `Backend.IntegrationTests`), tất cả dùng `net10.0`.
  - Sau `ISS-004`, toàn bộ file nghiệp vụ đã có khai báo `namespace RepairShop.*` tường minh (0 file nghiệp vụ ở `global::`).
  - Tuy nhiên, cấu trúc thư mục hiện cắt hoàn toàn theo **tầng kỹ thuật ở cấp trên cùng**, đặc biệt `Backend.Infrastructure` gom phẳng toàn bộ 30 file cấu hình vào `Persistence/Configurations/`, 28 repository/service vào `Persistence/Repositories/`, và 10 file seeder vào `Persistence/Seeders/` mà không hề có thư mục con theo module.
  - Tên project/assembly (`Backend.*`) không đồng nhất với gốc namespace (`RepairShop.*`), còn migrations sinh sau ngày `2026-10-08` lại mang namespace `Backend.Infrastructure.Persistence.Migrations`.
- **Đối chiếu Approved Decision (`DEC-05`)**: Việc không có hàng chục `.csproj` nhỏ là thuận lợi lớn, phù hợp với quyết định dùng **Namespace + Folder Boundaries + Architecture Tests**. Điểm thiếu hụt là cấu trúc folder/namespace hiện chưa đồng bộ giữa 3 tầng `Domain`, `Application`, `Infrastructure` cho từng module (`UNR-003`).

### 3.2. Layer Separation — `Partially Compliant`
- **Discovery Finding**:
  - `Backend.Domain` tuân thủ tốt Clean Architecture: không phụ thuộc EF Core, ASP.NET Core hay thư viện ngoài.
  - Ngược lại, ranh giới giữa `API`, `Application` và `Infrastructure` bị rò rỉ tại 5 điểm đã xác minh:
    1. **API → Infrastructure**: 21/26 Controllers trong `Backend.API/Controllers/` khai báo `using RepairShop.Infrastructure.Identity;` chỉ để truy cập hằng số chuỗi `AuthorizationPolicies` (ví dụ [TicketsController.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Controllers/TicketsController.cs#L2)).
    2. **Common Interfaces → Module Application DTOs → Infrastructure**: 6 interface trong `Backend.Application/Common/Interfaces/` (`IAppointmentRepository`, `IRefreshTokenService`, `IReportsQueryService`, `ISlaQueryService`, `IAIService`, `IAIConsultationService`) trả về DTO định nghĩa sâu trong `Application/Modules/*/DTOs`, buộc tầng `Infrastructure` phụ thuộc ngược vào DTO của từng use case.
    3. **Infrastructure đọc ngữ cảnh người dùng để phân quyền nghiệp vụ**: [SlaQueryService.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Repositories/SlaQueryService.cs) trực tiếp inject `ICurrentUserService` để rẽ nhánh lọc dữ liệu theo `Roles.Technician` / `Roles.Receptionist`.
    4. **Persistence Hook chứa nghiệp vụ xuyên module**: [AppDbContext.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/AppDbContext.cs#L67-L115) nhúng phương thức `SynchronizeTicketSlaLifecycleAsync` ngay trong `SaveChangesAsync()`.
    5. **Background Workers bỏ qua Application Layer**: [AppointmentNoShowWorker.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Appointments/AppointmentNoShowWorker.cs) và [SlaMonitoringWorker.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/SLA/SlaMonitoringWorker.cs) truy vấn trực tiếp `AppDbContext` và gọi `SaveChangesAsync()` thay vì gửi Command vào tầng `Application` của module tương ứng.

### 3.3. Dependency Direction — `Partially Compliant`
- **Discovery Finding**:
  - **Cấp `.csproj` (`Compliant`)**: `API` → `Infrastructure` & `Application` → `Domain` / `Shared` — hoàn toàn một chiều, không có chu trình.
  - **Cấp Namespace / Module nội bộ (`Non-compliant`)**:
    - Tồn tại **5 chu trình phụ thuộc hai chiều (Circular Dependencies)** ngay trong `Backend.Domain` do navigation properties hai chiều: `Tickets` ↔ `Customers`, `Tickets` ↔ `Devices`, `Tickets` ↔ `Quotes`, `Customers` ↔ `Devices`, `Customers` ↔ `Identity`.
    - Phụ thuộc hai chiều ở Application/Infrastructure giữa `Tickets` ↔ `Inspections` (`PassQualityCheckCommandHandler` gọi `IInspectionRepository`, trong khi `InspectionHandlers` gọi `IRepairTicketRepository` + `TicketAccessGuard`) và giữa `Catalog (Service)` ↔ `Reviews` (`ServiceRepository` join bảng `Reviews`, còn `ReviewRepository` & `ServicesController` gọi chéo nhau).
    - 3 file có khai báo `namespace` lệch với đường dẫn thư mục vật lý: [QuoteItemType.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Common/Enums/QuoteItemType.cs), [ImageType.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Tickets/ImageType.cs), [NotificationService.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Repositories/NotificationService.cs).

### 3.4. Module Cohesion — `Non-compliant`
- **Discovery Finding**:
  - Các thành phần của cùng một năng lực nghiệp vụ đang bị xé lẻ qua nhiều nơi: Entity ở `Domain/Modules/<X>`, Interface ở `Application/Common/Interfaces/I*`, Guard ở `Application/Common/Authorization/`, Handler ở `Application/Modules/<X>` (hoặc `<Y>`), Repository ở `Infrastructure/Persistence/Repositories/`, EF Config ở `Infrastructure/Persistence/Configurations/`, Seeder ở `Infrastructure/Persistence/Seeders/`.
  - Bốn điểm lệch ranh giới nghiệp vụ lớn đã được xác nhận bởi `DEC-01`..`DEC-04`:
    1. `Content` đang ôm cả `Article` (tin tức/bài viết CMS) lẫn `Service` (danh mục dịch vụ sửa chữa cốt lõi có giá tham chiếu và liên kết `QuoteItem`).
    2. `Identity` bị chia tách nhân tạo với `Users` ở `Application/Modules/Users`, trong khi thư mục `Application/Modules/Auth/` lại chỉ chứa `OtpGenerator.cs` phục vụ duy nhất cho `Appointments`.
    3. `Warranty` và `WarrantyPackage` nằm chung ở `Domain/Modules/Warranty` nhưng bị tách đôi ở `Application/Modules/Warranty` và `Application/Modules/WarrantyPackage`.
    4. `Diagnostics` và `Inspections` chưa có hợp đồng ranh giới rõ ràng với `Tickets` và `Catalog` (`DEC-02`, `UNR-001`), đồng thời `Devices` đang gộp cả dữ liệu danh mục chuẩn (`Brand`, `DeviceModel`) lẫn thiết bị cá nhân của khách (`Device`).

### 3.5. Cross-module Coupling — `Non-compliant`
- **Discovery Finding**:
  - Hệ thống **hoàn toàn chưa có** khái niệm Module Public Contract (`Contracts`) hay Domain/Integration Event (`0` event trong toàn solution).
  - Thay vì giao tiếp qua hợp đồng công khai, các module chọc thẳng vào ruột nhau qua 4 cơ chế:
    1. **Cross-Repository Injection tràn lan**: 19 nhóm handler trong `DEPENDENCY_MAP.md` (Mục 5.2) inject trực tiếp `I*Repository` của module khác. Điển hình [CreateQuoteCommandHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Quotes/Commands/CreateQuoteCommandHandler.cs) inject 6 dependencies xuyên 5 module (`Tickets`, `Quotes`, `Customers`, `Catalog/Service`, `Inventory`, `Notifications`); [SubmitDiagnosisCommand.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Tickets/Commands/SubmitDiagnosisCommand.cs) inject repositories của 4 module (`Tickets`, `Diagnostics`, `Inventory`, `Catalog/Service`) + `Notifications`.
    2. **Cross-Module `internal` Domain Calls**: [RepairTicket.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Tickets/RepairTicket.cs) gọi trực tiếp `internal Invoice(...)` của `Billing` và `inventory.RecordAutoExport(...)` → `internal InventoryTransaction(...)` của `Inventory`.
    3. **Direct Notification Service Coupling**: Mặc dù `ISS-005` đã đưa lệnh gọi ra sau commit, các handlers của `Tickets`, `Quotes`, `Appointments` và `SlaMonitoringWorker` vẫn gọi trực tiếp `INotificationService` (kèm `TicketNotificationHelper` tra cứu `ICustomerRepository` để tìm `UserId`).
    4. **Unbounded Cross-Table Read Joins**: `AIConsultationClient` đọc trực tiếp dữ liệu của **7 module** qua `AppDbContext` và repositories; `ReportsQueryService` đọc trực tiếp **8 bảng** của 5 module; `ServiceRepository` và `ReviewRepository` thực hiện LINQ JOIN 5 bảng xuyên `Catalog`, `Reviews`, `Tickets`, `Quotes`, `Customers`.

### 3.6. Database Ownership — `Non-compliant`
- **Discovery Finding**:
  - Sau migration `20261124200703_RemoveUnusedInspectionTemplatesTable` (`ISS-015`), PostgreSQL có **31 bảng active** được quản lý bởi một [AppDbContext.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/AppDbContext.cs) duy nhất.
  - Không có bất kỳ hàng rào kỹ thuật nào ngăn repository/service của module A truy vấn hoặc ghi đè `DbSet<T>` của module B. Thậm chí [IRepairTicketRepository.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Common/Interfaces/IRepairTicketRepository.cs) giữ luôn các hàm `TrackNewInvoice`, `TrackNewWarranty`, `TrackNewReview` thay cho repository của `Billing`, `Warranty`, `Reviews`, và `RepairTicketRepository` luôn kéo theo 13 lệnh `.Include`/`.ThenInclude` xuyên 7 module.
  - **Ràng buộc Cascade Delete xuyên module**: `RepairTicket` cấu hình `OnDelete(DeleteBehavior.Cascade)` sang `Quotes`, `Invoices`, `Warranties`, `Reviews`, `TicketSLAs`; `Customer` cấu hình `Cascade` sang `Devices`. Ngược lại, 5 cột liên kết (`InspectionResult.TicketId`, `InspectionResult.CreatedBy`, `InspectionItemResult.TemplateId`, `Review.CustomerId`, `InventoryTransaction.RelatedTicketId`) lại chỉ là `Guid` thuần không có FK.
  - **Rủi ro toàn vẹn đọc/đồng thời**: 20 thực thể kế thừa `BaseEntity` có `DeletedAt` nhưng `AppDbContext` không có `HasQueryFilter`, dẫn tới một số hàm đọc (như `PartRepository.SearchAsync`, `DeviceRepository`, `CustomerRepository`) chưa lọc bản ghi đã xóa mềm. Bảng `Inventories` chưa có optimistic concurrency token (`xmin`) dù chịu tác động trừ kho đồng thời trong `UsePartCommandHandler`.

### 3.7. CQRS Implementation — `Partially Compliant`
- **Discovery Finding**:
  - Điểm tích cực: Đã dùng nhất quán `MediatR 14.2.0` + `ValidationBehaviour<,>` và ánh xạ thủ công rõ ràng (không bị lệ thuộc AutoMapper). Các lỗi nghiêm trọng ở tầng handler (`ISS-001`, `ISS-002`, `ISS-006`, `ISS-010`, `ISS-013`, `ISS-014`) đã được xử lý triệt để.
  - Điểm chưa đạt chuẩn:
    - **Ngoại lệ bỏ qua CQRS**: [SlaDashboardController.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Controllers/SlaDashboardController.cs) gọi thẳng `ISlaQueryService` cho 3 endpoints, bỏ qua MediatR pipeline.
    - **Tổ chức Handler thiếu quy chuẩn thống nhất**: Trộn lẫn 3 phong cách (tách file chuẩn; gộp Command + Handler; gom nhiều `IRequestHandler` vào 1 class như `BrandHandlers`, `DeviceModelHandlers`, hoặc đặt **nested class** `GetInspectionTemplatesQueryHandler` bên trong `GetInspectionQueryHandler` tại [InspectionHandlers.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Inspections/InspectionHandlers.cs)).
    - **Rác cấu trúc & Đặt tên sai**: `GetTicketStatusHistoryQueryHandler.cs` nằm nhầm trong `Tickets/Commands/`; `DeleteServiceCommand.cs` thực chất chứa `ToggleServicePublishCommand`; trùng 2 record `TicketImageResponse` ở 2 namespace trong cùng module `Tickets`; còn dead code `RespondQuoteCommand(Handler)` và `GetPartsQuery`.
    - **Độ phủ Validator & Transaction chưa đồng đều**: Khoảng 17 commands chưa có `AbstractValidator<T>` (như `MarkInvoicePaid`, `UpdateMyProfile`, `CreateSlaPolicy`, `CreateArticle`, `WarrantyPackage` commands...); chỉ 10 handlers dùng `IUnitOfWork.ExecuteInTransactionAsync`, số còn lại gọi trực tiếp `<repo>.SaveChangesAsync()`.

### 3.8. Domain Model Organization — `Partially Compliant`
- **Discovery Finding**:
  - Các thực thể chính (`RepairTicket`, `Quote`, `Inventory`, `Appointment`, `Warranty`, `TicketSLA`) đóng gói tốt quy tắc nghiệp vụ thay vì Anemic Domain Model.
  - Tuy nhiên, `RepairTicket` đang bị quá tải vai trò (**God Aggregate**): ngoài vòng đời phiếu sửa chữa (`RepairTicketStatusHistory`, `TicketImage`, `TicketPart`), nó trực tiếp giữ tham chiếu và phương thức khởi tạo cho `Quote`, `Invoice`, `Warranty`, `Review`, đồng thời chịu sự chi phối của `Inventory` trong `ticket.UsePart(part, inventory, ...)`.
  - Hoàn toàn thiếu vắng **Domain Events** (`Not Found`), buộc mọi phản ứng dây chuyền (tạo `TicketSLA` khi đổi trạng thái phiếu, gửi `Notification`, liên kết `Customer`–`User`–`Appointment` cùng số điện thoại) phải viết cứng bằng lời gọi thủ tục xuyên module hoặc nhét vào `AppDbContext.SaveChangesAsync`.
  - *Lưu ý vùng đóng băng (`DEC-ISS-HOLD`)*: Bất nhất quanh trạng thái `ON_HOLD` và file chết `TicketStatus.cs` (`ISS-007`) cùng phương thức `Warranty.Void(string reason)` không lưu lý do (`ISS-017`) được ghi nhận nhưng **không** tự ý thay đổi logic nghiệp vụ.

### 3.9. Dependency Injection — `Non-compliant`
- **Discovery Finding**:
  - Toàn bộ đăng ký dịch vụ của cả 15–17 năng lực nghiệp vụ đang tập trung vào 2 phương thức tĩnh toàn cục: [Backend.Application/DependencyInjection.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/DependencyInjection.cs) (`AddApplication`) và [Backend.Infrastructure/DependencyInjection.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/DependencyInjection.cs) (`AddInfrastructure`).
  - Trong Modular Monolith mục tiêu (`STR-01`), mỗi module cần tự đóng gói cấu hình DI của riêng nó (ví dụ `AddTicketsModule`, `AddInventoryModule`...) để ẩn các implementation class (`internal sealed class *Repository`) khỏi các module khác. Hiện tại tất cả Repository đều là `public class` và đăng ký phẳng một chỗ.
  - Ngoài ra, `ApplicationDbContextInitialiser` quét reflection toàn bộ `IDataSeeder` trên một assembly chung (trong đó `InventorySeeder` và `SlaPolicySeeder` đang trùng `Order = 30`) và chạy tự động ở mọi lần khởi động `Program.cs`.

### 3.10. Shared Components — `Non-compliant`
- **Discovery Finding**:
  - Trái ngược với nguyên tắc `STR-05` (*Shared / Building Blocks chỉ chứa thành phần kỹ thuật thực sự dùng chung*):
    - Project `Backend.Shared` gần như bỏ trống (chỉ có duy nhất `ApiErrorResponse.cs`).
    - Ngược lại, `Backend.Domain/Common/` (8/12 files) chứa hằng số/enum/exception đặc thù của từng module: `RepairStatusCodes`, `InvalidTicketOperationException`, `InvalidTicketTransitionException` (`Tickets`), `QuoteStatus`, `QuoteItemType` (`Quotes`), `SLAStatus` (`SLA`), `NotificationTypes` (`Notifications`), `InsufficientStockException` (`Inventory`).
    - `Backend.Application/Common/` chứa **40 interfaces** (trong đó ~33 interfaces là repository/query-service/code-generator của riêng từng module), **3 static guards** (`TicketAccessGuard`, `QuoteAccessGuard`, `NotificationAccessGuard`) và **4 exceptions đặc thù nghiệp vụ** (`DeviceAlreadyHasActiveTicketException`, `DeviceOwnershipMismatchException`, `EmailAlreadyExistsException`, `InvalidCredentialsException`).
  - Hệ quả: Mọi module đều nhìn thấy toàn bộ repository interface và exception nội bộ của tất cả các module còn lại thông qua `using RepairShop.Application.Common.Interfaces;`.

### 3.11. Testing Architecture — `Partially Compliant`
- **Discovery Finding**:
  - Bộ kiểm thử hiện có là tài sản rất giá trị cho quá trình refactoring: `Backend.UnitTests` có **20 files / 169 test cases pass 100%** (mạnh ở state machine, domain rules, validators, AI resilience và các bản vá ISS Phase 0); `Backend.IntegrationTests` có **18 lớp kịch bản E2E** trên `postgres:16-alpine` kiểm chứng cả advisory lock đồng thời, IDOR/Role matrix và SignalR realtime.
  - Ba hạn chế lớn đối với lộ trình Modular Monolith:
    1. **Chưa có Architecture Tests (`Non-compliant` với `DEC-05`)**: Không có cơ chế tự động chặn PR/commit khi một handler ở Module A tham chiếu trực tiếp sang `Domain`/`Infrastructure`/internal `Application` của Module B.
    2. **Chia sẻ trạng thái DB tích lũy trong Integration Tests**: Cả 18 lớp test dùng chung `IntegrationTestCollection` chạy nối tiếp trên cùng 1 database mà không reset/cô lập dữ liệu theo module, làm tăng rủi ro phụ thuộc thứ tự chạy khi tách test theo module.
    3. **Chưa chuẩn hóa `CustomWebApplicationFactory` với Docker Desktop mặc định (`DEC-OPS-DOCKER`)**: [CustomWebApplicationFactory.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/tests/Backend.IntegrationTests/CustomWebApplicationFactory.cs) gọi `new PostgreSqlBuilder()` mặc định (đang có cả warning obsolete `CS0618`). *(Cập nhật Phase 2: sử dụng Docker Desktop mặc định, không dùng context `kiri`).*

### 3.12. API Boundary — `Partially Compliant` *(kèm 1 mục `Unknown`)*
- **Discovery Finding**:
  - Hợp đồng HTTP bên ngoài sạch, thống nhất định dạng lỗi `ApiErrorResponse` và phân quyền rõ qua 6 policies (`STR-09`).
  - Tuy nhiên ở phía tổ chức nội bộ tầng `Backend.API`:
    - [TicketsController.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Controllers/TicketsController.cs) đang là một "God Controller" với **23 endpoints** điều phối trực tiếp Commands/Queries của **7 module khác nhau** (`Tickets`, `Quotes`, `Inventory`, `Inspections`, `Billing`, `Warranty`, `Reviews`) chỉ vì chia sẻ chung tiền tố REST `/api/tickets/{id}/...`. Tương tự, `PublicTrackingController` điều phối 3 module và `ServicesController` điều phối 2 module (`UNR-006`).
    - Trùng lặp chức năng hồ sơ cá nhân giữa `GET /api/auth/me` (`AuthController`) và `GET /api/users/me` (`UsersController`) — đều cần giữ tương thích hợp đồng (`STR-09`) nhưng phải quy về cùng module `Identity` (`DEC-03`).
    - Một số controller tự thực hiện parse enum / kiểm tra hợp lệ thủ công trước khi gọi MediatR (`AppointmentsController.Create`, `SlaController.CreatePolicy`, `SlaDashboardController.GetTickets`), và `UploadTicketImageCommandHandler` chưa dùng bộ kiểm tra magic-bytes `ImageFileValidator` như bên `Service`.
  - **Điểm đánh giá `Unknown` (`ISS-012`)**: Trong [Program.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Program.cs#L125-L126), `app.UseRateLimiter()` được gọi sau `app.MapControllers()`. Do tuân thủ `DEC-ISS-HOLD` (không sửa code `ISS-012`) và chưa chạy kiểm thử tích hợp bắn vượt ngưỡng `429 TooManyRequests` trên `.NET 10`, mức độ hiệu lực thực tế lúc runtime của 3 `[EnableRateLimiting]` policies hiện vẫn ở trạng thái **Unknown** (cần bổ sung bài kiểm chứng ở chiến lược kiểm thử mà không tự ý đổi code khi chưa có lệnh).

---

## 4. Sơ đồ Trực quan Hóa Điểm Nghẽn Kiến trúc Hiện tại

```mermaid
flowchart TB
    subgraph API["Backend.API (26 Controllers)"]
        TC["TicketsController (23 endpoints -> 7 modules)"]
        SC["SlaDashboardController (Bypasses MediatR)"]
        OC["Other 24 Controllers (Import Infra.Identity)"]
    end

    subgraph APP["Backend.Application (20 Module Folders + Monolithic Common)"]
        CI["Common/Interfaces (40 Global Interfaces)"]
        CG["Common/Authorization & Exceptions (Module Guards/Exceptions)"]
        MH["Module Handlers (Inject 3-5 Cross-Module Repos)"]
    end

    subgraph DOM["Backend.Domain (15 Module Folders - 5 Bidirectional Cycles)"]
        RT["RepairTicket ('God Aggregate')"]
        CUST["Customer <-> Device <-> User"]
        QTE["Quote"]
        BIL["Invoice (internal ctor)"]
        INV["Inventory & InventoryTransaction (internal ctor)"]
        WAR["Warranty & Review"]
    end

    subgraph INFRA["Backend.Infrastructure (0 Module Folders - Flat Technical Buckets)"]
        DBC["Single AppDbContext (31 DbSets + Implicit TicketSLA Hook)"]
        RTR["RepairTicketRepository (13 Includes + TrackNewInvoice/Warranty/Review)"]
        QRY["Reports / SLA / AI / Service-Review Multi-Table Joins (4-8 tables)"]
        WRK["2 Background Workers -> Direct AppDbContext"]
    end

    TC --> MH
    OC --> MH
    SC -->|"Direct call"| QRY
    MH --> CI
    MH --> CG
    RT <--> CUST
    RT <--> QTE
    RT -->|"Calls internal ctor"| BIL
    RT -->|"Calls internal ctor"| INV
    RT --> WAR
    RTR --> DBC
    QRY --> DBC
    WRK --> DBC
```

---

## 5. Danh mục Có Cấu trúc Các Vấn đề Kiến trúc (`ARC-001` → `ARC-015`)

> **Lưu ý phân biệt**: Các mã `ISS-001`..`ISS-017` ở Phase 0 là các lỗi code/cấu hình cụ thể (14 mục đã đóng, 3 mục giữ nguyên theo `DEC-ISS-HOLD`). Các mã `ARC-001`..`ARC-015` dưới đây là **các vấn đề cấu trúc kiến trúc (Architectural Gaps)** cần được giải quyết bằng thiết kế ở Checklist 2–7.

| ID | Mô tả vấn đề | Evidence | Architectural Impact | Severity | Proposed Direction (Định hướng thiết kế ở các bước sau) |
|---|---|---|---|---|---|
| **`ARC-001`** | **Tầng `Infrastructure` phẳng hoàn toàn và lệch quy ước tên Assembly vs Namespace** | `Backend.Infrastructure/Persistence/{Repositories,Configurations,Seeders}`; tên assembly `Backend.*` vs namespace `RepairShop.*` ([CURRENT_ARCHITECTURE.md](../discovery/CURRENT_ARCHITECTURE.md#L61-L67)) | Không có ranh giới vật lý lẫn namespace theo module ở tầng hạ tầng; khó khóa phạm vi truy cập `internal` theo từng module. | **High** | Tổ chức lại thư mục & namespace theo từng module đồng bộ cả 3 tầng `Domain`, `Application`, `Infrastructure` tuân thủ `DEC-05` & giải quyết `UNR-003` tại **Checklist 3**. |
| **`ARC-002`** | **Rò rỉ phụ thuộc tầng từ `API` xuống `Infrastructure` và từ `Common/Interfaces` vào Module `DTOs`** | 21/26 Controllers `using RepairShop.Infrastructure.Identity;` (`AuthorizationPolicies`); 6 interfaces trong `Application/Common/Interfaces/` trả DTO của `Modules/*/DTOs` ([DEPENDENCY_MAP.md](../discovery/DEPENDENCY_MAP.md#L59-L67)) | Phá vỡ tính độc lập tầng; `API` bị buộc biết namespace nội bộ của `Infrastructure` và `Infrastructure` bị gắn chặt vào DTO riêng của use case. | **Medium** | Đưa hằng số tên Policy về Shared/Contracts; chuyển các repository/query interface về đúng module sở hữu (hoặc `Contracts` nếu dùng liên module) tại **Checklist 3**. |
| **`ARC-003`** | **Logic nghiệp vụ & phân quyền rò rỉ xuống `Infrastructure` (`SlaQueryService` & Background Workers)** | [SlaQueryService.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Repositories/SlaQueryService.cs) đọc `ICurrentUserService`; `AppointmentNoShowWorker` & `SlaMonitoringWorker` ghi thẳng `AppDbContext` ([INTEGRATION_MAP.md](../discovery/INTEGRATION_MAP.md#L83-L96)) | Tầng hạ tầng tự quyết định luật phân quyền theo vai trò và tự thay đổi trạng thái entity ngoài tầm kiểm soát của Application layer. | **Medium** | Đưa luật xác định phạm vi truy vấn lên Application Handler của `SLA`; đặt mỗi Worker vào `Infrastructure` của đúng module (`Appointments`, `SLA`) và điều phối qua Application/Domain service tại **Checklist 2 & 3**. |
| **`ARC-004`** | **5 chu trình phụ thuộc vòng hai chiều (Circular Dependencies) trong `Backend.Domain`** | Navigation hai chiều giữa `RepairTicket` ↔ `Customer` ↔ `Device` ↔ `User` và `RepairTicket` ↔ `Quote` ([DEPENDENCY_MAP.md](../discovery/DEPENDENCY_MAP.md#L70-L90)) | Ngăn cản hoàn toàn việc cô lập Domain giữa các module; thay đổi 1 thực thể kéo theo biên dịch và tải đồ thị của 4–5 module khác. | **High** | Cắt bỏ navigation object xuyên module trên Domain Entity, chỉ giữ khóa ngoại định danh dạng ID (`CustomerId`, `DeviceId`, `RepairTicketId`, `UserId`) tại **Checklist 2 & 5**. |
| **`ARC-005`** | **Phân mảnh & Chồng lấn Ranh giới Nghiệp vụ giữa các thư mục `Modules/*`** | `Content` trộn `Article` + `Service`; tách `Identity` + `Users` + `Auth/OtpGenerator`; tách `Warranty` + `WarrantyPackage`; trộn `Brand`/`DeviceModel` với `Device`; vai trò lửng lơ của `Diagnostics` & `Inspections` ([MODULE_CATALOG.md](../discovery/MODULE_CATALOG.md#L10-L31)) | Giảm độ gắn kết (Low Cohesion); một khái niệm nghiệp vụ nằm rải rác nhiều nơi hoặc hai khái niệm không liên quan bị bó chung. | **High** | Thực thi các quyết định đã duyệt `DEC-01`..`DEC-04` và chốt dứt điểm `UNR-001`, `UNR-002` trong bản thiết kế Bounded Contexts tại **Checklist 2**. |
| **`ARC-006`** | **`RepairTicket` đóng vai trò "God Aggregate" gọi trực tiếp `internal` constructors xuyên module** | [RepairTicket.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Tickets/RepairTicket.cs) khởi tạo `internal Invoice`, gọi `inventory.RecordAutoExport` (`internal InventoryTransaction`), tạo `Warranty` & `Review` *(lưu ý bảo toàn `ON_HOLD` theo `ISS-007`)* | Buộc `Tickets`, `Billing`, `Inventory`, `Warranty`, `Reviews` phải sống chung trong một không gian `internal` duy nhất; vi phạm trực tiếp nguyên tắc Aggregate Boundary của DDD. | **High** | Tách quyền khởi tạo `Invoice`, `InventoryTransaction`, `Warranty`, `Review` về đúng Aggregate/Domain của module sở hữu; `Tickets` chỉ cung cấp trạng thái/hợp đồng kiểm tra điều kiện hợp lệ (không đụng state machine `ON_HOLD` theo `CNF-004`) tại **Checklist 2 & 4**. |
| **`ARC-007`** | **Đồng bộ ngầm xuyên module trong `AppDbContext.SaveChangesAsync` (`SynchronizeTicketSlaLifecycleAsync`)** | [AppDbContext.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/AppDbContext.cs#L67-L115) tự đọc `RepairTicket`, `Device`, `SLAPolicy` để đóng/mở `TicketSLA` | Tạo side-effect ẩn ở tầng Persistence giữa `Tickets`, `Devices` và `SLA`; không thể tách rời Persistence của `Tickets` và `SLA` nếu còn giữ hook này. | **High** | Thay thế hook ngầm trong `AppDbContext` bằng cơ chế Domain Event / In-process Integration Event tường minh (trong cùng transaction DB để bảo toàn 100% hành vi test hiện có) tại **Checklist 4 & 5**. |
| **`ARC-008`** | **Handlers inject trực tiếp Repositories của nhiều module khác và gọi thẳng `INotificationService`** | 19 điểm coupling trong [DEPENDENCY_MAP.md](../discovery/DEPENDENCY_MAP.md#L107-L130) (`CreateQuoteCommandHandler`, `SubmitDiagnosisCommandHandler`, `UsePartCommandHandler`...); gọi trực tiếp `INotificationService` (`ISS-005` note) | Tạo mạng lưới phụ thuộc chằng chịt giữa các module; thay đổi cấu trúc lưu trữ nội bộ của 1 module làm gãy hàng loạt handlers của module khác. | **High** | Định nghĩa tầng `Contracts` mỏng cho giao tiếp đồng bộ bắt buộc và dùng In-process Events cho các tác vụ phản ứng phụ như gửi `Notifications` (`UNR-005`, `CNF-002`) tại **Checklist 4**. |
| **`ARC-009`** | **Truy vấn Đọc Tổng hợp JOIN trực tiếp 4–8 bảng xuyên module** | `ReportsQueryService`, `AIConsultationClient`, `SlaQueryService`, `ServiceCatalogQueryService`, `ServiceRepository.GetServiceRatingStatsAsync`, `ReviewRepository.GetByServiceIdAsync` ([DEPENDENCY_MAP.md](../discovery/DEPENDENCY_MAP.md#L137-L143)) | Cản trở việc đóng gói bảng dữ liệu nội bộ của từng module; nếu tách thô sang gọi lặp từng bản ghi ở Application sẽ gây lỗi hiệu năng N+1. | **Medium** | Thiết kế chiến lược Read-Model / Batch Module Query Contracts hoặc Read-Only SQL Projections có kiểm soát (`UNR-007`) tại **Checklist 4 & 5**. |
| **`ARC-010`** | **Không có ranh giới sở hữu trên `AppDbContext`, `IRepairTicketRepository` ôm tracking đa module, thiếu Soft-Delete Filter & Concurrency cho `Inventories`** | [AppDbContext.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/AppDbContext.cs) (31 public `DbSet`s, 0 `HasQueryFilter`); `IRepairTicketRepository` (`TrackNewInvoice/Warranty/Review`); `RepairTicket` `Cascade` 5 bảng; `Inventories` không có `xmin` ([DATABASE_MAP.md](../discovery/DATABASE_MAP.md#L10-L89)) | Vi phạm nguyên tắc Module Data Ownership; rủi ro đọc nhầm dữ liệu đã xóa mềm và tiềm ẩn race condition khi trừ kho đồng thời mà không đụng schema khi chưa được duyệt. | **High** | Phân định rõ 100% quyền sở hữu cho 31 bảng, trả quyền persist/track về đúng repository từng module, chốt chiến lược `DbContext` (`UNR-004`) và quy tắc khóa/lọc dữ liệu tại **Checklist 5**. |
| **`ARC-011`** | **Bất nhất quy ước CQRS, `SlaDashboardController` bỏ qua MediatR, thiếu Validators & lệch chuẩn Transaction** | `SlaDashboardController`; 3 biến thể tổ chức handler + nested class `GetInspectionTemplatesQueryHandler`; file đặt sai chỗ/tên; ~17 commands thiếu validator; chỉ 10 handlers dùng `IUnitOfWork` ([CQRS_CONVENTIONS.md](../discovery/CQRS_CONVENTIONS.md#L19-L106)) | Làm giảm tính đồng nhất khi bảo trì và mở rộng module; một số luồng bỏ qua validation pipeline chung. | **Medium** | Chuẩn hóa khuôn mẫu tổ chức `Commands/`, `Queries/`, `Validators/`, quy tắc dùng `IUnitOfWork` bên trong từng module và đưa 3 endpoints của `SlaDashboardController` về chuẩn CQRS tại **Checklist 3 & 5**. |
| **`ARC-012`** | **Đăng ký Dependency Injection & Seed Data tập trung toàn cục thay vì đóng gói theo Module** | `Backend.Application/DependencyInjection.cs`, `Backend.Infrastructure/DependencyInjection.cs`, `ApplicationDbContextInitialiser.cs` (`Order = 30` bị trùng giữa 2 seeders) ([CURRENT_ARCHITECTURE.md](../discovery/CURRENT_ARCHITECTURE.md#L92-L111)) | Không thể bật/kiểm thử độc lập từng module hoặc đặt phạm vi `internal` cho các dịch vụ hạ tầng của từng module. | **Medium** | Thiết kế chuẩn Module Registration (`Add<Module>Module`) tại Composition Root và phân tách quản lý seeder theo thứ tự phụ thuộc rõ ràng tại **Checklist 3**. |
| **`ARC-013`** | **`Domain/Common` và `Application/Common` bị biến thành nơi chứa các thành phần đặc thù của Module** | 8/12 files trong `Domain/Common/`, ~33/40 interfaces trong `Application/Common/Interfaces/`, 3 guards trong `Common/Authorization/`, 4 exceptions trong `Common/Exceptions/` ([MODULE_CATALOG.md](../discovery/MODULE_CATALOG.md#L235-L241)) | Vi phạm trực tiếp nguyên tắc đã duyệt `STR-05`; tạo điểm ghép nối toàn cục giả tạo (false shared kernel) giữa tất cả các module. | **High** | Tinh gọn `Shared` / `Common` chỉ giữ lại đúng các Building Blocks kỹ thuật & Shared Kernel tối giản; chuyển toàn bộ interface, guard, enum, exception nghiệp vụ về đúng module sở hữu tại **Checklist 3**. |
| **`ARC-014`** | **Thiếu hoàn toàn Architecture Tests và cần nâng cấp `CustomWebApplicationFactory` trên Docker Desktop** | 0 gói/bài test kiến trúc trong `tests/`; 18 lớp kịch bản chia sẻ chung 1 DB tích lũy trong [CustomWebApplicationFactory.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/tests/Backend.IntegrationTests/CustomWebApplicationFactory.cs) ([TESTING_OVERVIEW.md](../discovery/TESTING_OVERVIEW.md#L17-L52)) | Không có rào chắn tự động ngăn tái phát phụ thuộc chéo khi refactor từng bước (`DEC-05`). | **High** | Thiết kế bộ Architecture Tests (chốt `UNR-008`), chiến lược kiểm thử từng module và quy trình chạy Testcontainers trên Docker Desktop mặc định tại **Checklist 6**. |
| **`ARC-015`** | **Aggregated Controllers (`TicketsController`, `PublicTrackingController`, `ServicesController`) gom nhiều module & trạng thái `Unknown` của `UseRateLimiter`** | `TicketsController` (23 endpoints / 7 modules), `PublicTrackingController` (3 modules), `ServicesController` (2 modules); `Program.cs` L125–126 (`ISS-012` giữ nguyên theo `DEC-ISS-HOLD`) ([REQUEST_FLOW.md](../discovery/REQUEST_FLOW.md#L18)) | Gây phụ thuộc từ 1 file Controller vào 7 module; rủi ro chưa rõ về hiệu lực `[EnableRateLimiting]` trên `.NET 10` khi chưa chạy integration test 429. | **Low** | Thiết kế phương án phân tách Controller theo module (hoặc giữ API Facade mỏng chỉ gọi Public Contracts) mà **giữ nguyên 100% URL routes** (`UNR-006`) tại **Checklist 3**, và bổ sung kịch bản kiểm chứng HTTP 429 tại **Checklist 6**. |

---

## 6. Kết luận Đánh giá & Đầu vào cho Bước Tiếp theo

1. **Tổng kết hiện trạng**:
   - Nhờ nền tảng Domain giàu hành vi, đồ thị `.csproj` không vòng lặp, bộ kiểm thử tích hợp E2E mạnh và đợt dọn dẹp 14 mục ISS cuối Phase 0 (đặc biệt là xóa bỏ hoàn toàn `global::` ở `ISS-004`), RepairShop có **điều kiện rất thuận lợi để chuyển đổi từng bước (Incremental Migration)** mà không cần viết lại từ đầu.
   - Rào cản cốt lõi ngăn hệ thống trở thành Modular Monolith nằm ở **4 điểm tập trung**: (1) ranh giới module chưa đồng nhất và bị trộn lẫn (`ARC-005`), (2) cụm phụ thuộc xoắn chặt quanh `RepairTicket` ở cả Domain lẫn Application (`ARC-004`, `ARC-006`, `ARC-008`), (3) `Common/*` và `AppDbContext` toàn cục không phân quyền sở hữu dữ liệu + chứa hook SLA ngầm (`ARC-007`, `ARC-010`, `ARC-013`), và (4) thiếu Architecture Tests bảo vệ ranh giới (`ARC-014`).
2. **Sự sẵn sàng cho CHECKLIST 2 – Bounded Context & Module Boundary Design**:
   - Toàn bộ 15 vấn đề kiến trúc (`ARC-001`..`ARC-015`) đã có bằng chứng xác thực và ánh xạ rõ vào các bước thiết kế tiếp theo.
   - Ở **Checklist 2**, trọng tâm trực tiếp sẽ là giải quyết `ARC-004`, `ARC-005`, `ARC-006` (và đề xuất phương án chốt `UNR-001`, `UNR-002`) để định hình chính xác danh mục các Business Modules mục tiêu, Aggregate Roots, Entity Ownership và Public Contracts của từng module.
