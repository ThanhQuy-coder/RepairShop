# PHASE 0 DISCOVERY REPORT – REPAIRSHOP BACKEND

> **Trạng thái**: Hoàn tất Phase 0 – Architecture Discovery (Chờ phê duyệt chuyển sang Phase 1)  
> **Phạm vi**: Toàn bộ Backend `.NET 10` (`RepairShop.slnx`) tại `c:\N\university\ThucTapTotNghiep\RepairShop`  
> **Chính sách**: 100% Read-Only Source Code Inspection — không chỉnh sửa code, cấu hình hay database.

---

## 1. Objective

Thực hiện khảo sát kiến trúc toàn diện (Architecture Discovery) cho **RepairShop Backend** nhằm xây dựng bộ cơ sở tri thức kỹ thuật chuẩn xác về kiến trúc hiện tại, ranh giới năng lực nghiệp vụ, ma trận phụ thuộc, sở hữu dữ liệu, quy ước CQRS/MediatR, tích hợp ngoài, hệ thống kiểm thử, ràng buộc kỹ thuật và các vấn đề hiện hữu — làm nền tảng tin cậy cho **Phase 1** trong lộ trình chuyển đổi dần sang **Modular Monolith với Clean Architecture nội bộ từng module**.

---

## 2. Scope

Khảo sát bao phủ toàn bộ 5 project Backend (`Backend.Domain`, `Backend.Shared`, `Backend.Application`, `Backend.Infrastructure`, `Backend.API`) và 2 project kiểm thử (`Backend.UnitTests`, `Backend.IntegrationTests`) trong [RepairShop.slnx](file:///c:/N/university/ThucTapTotNghiep/RepairShop/RepairShop.slnx). Không khảo sát mã nguồn `frontend/`, `ai-service/`, file log runtime trong `Logs/`, và không thực thi thao tác ghi lên mã nguồn hay PostgreSQL. Chi tiết độ phủ xem tại [DISCOVERY_COVERAGE.md](./DISCOVERY_COVERAGE.md).

---

## 3. Discovery Summary

| Chỉ số định lượng đã xác minh | Giá trị |
|---|---|
| Solution & Target Framework | `RepairShop.slnx` — 7 projects `.NET 10` (`net10.0`) |
| Tầng Domain (`Backend.Domain`) | 54 files `.cs`, **32 Entities**, 15 thư mục `Modules/*`, 15 Enums, 0 Value Objects, 0 Domain Events |
| Tầng Application (`Backend.Application`) | **20 thư mục `Modules/*`**, **40 Interfaces**, 3 Access Guards, 1 MediatR Pipeline Behavior |
| Tầng Infrastructure (`Backend.Infrastructure`) | 1 `AppDbContext` (**32 `DbSet`**), 32 `IEntityTypeConfiguration` (30 files), **31 Migrations**, 23 Repositories, 5 Services/Generators, 8 `IDataSeeder` (+ 7 EF `HasData`), 2 Background Workers |
| Tầng API (`Backend.API`) | **26 Controllers**, 1 `ExceptionHandlingMiddleware`, 1 SignalR Hub (`/hubs/notifications`) |
| Kiểm thử (`tests/`) | **19 files UnitTests** (68 tests) + **24 files IntegrationTests** (18 lớp kịch bản + PostgreSQL Testcontainers), **0 Architecture Tests** |
| Bất nhất Namespace | **70 files thiếu `namespace` (`global::`)** + 4 files sai `namespace` + Assembly `Backend.*` vs Namespace `RepairShop.*` |
| Vấn đề đã xác minh | **17 Issues** (`4 High`, `10 Medium`, `3 Low`) — xem [KNOWN_ISSUES.md](./KNOWN_ISSUES.md) |

---

## 4. Current Architecture Findings

Chi tiết tại [SYSTEM_OVERVIEW.md](./SYSTEM_OVERVIEW.md) và [CURRENT_ARCHITECTURE.md](./CURRENT_ARCHITECTURE.md).

- Hệ thống đang áp dụng **Centralized Layered Clean Architecture with Feature Folders**, không phải Modular Monolith: ranh giới `.csproj` cắt theo tầng kỹ thuật toàn cục, dùng chung 1 `AppDbContext` và 1 Composition Root.
- `Backend.Domain` sạch phụ thuộc ngoài và cài đặt các thực thể giàu hành vi (`private set`, `internal` child constructors, `RepairTicketStateMachine`).
- Tồn tại các sai lệch tầng đáng chú ý: 21/26 Controllers import trực tiếp `RepairShop.Infrastructure.Identity.AuthorizationPolicies`; `SlaDashboardController` bỏ qua MediatR gọi thẳng `ISlaQueryService`; `AuthController` vừa gửi MediatR Command vừa gọi `IRefreshTokenService` dẫn đến sinh JWT 2 lần (bỏ chết `IAuthService`); `AppDbContext.SaveChangesAsync` nhúng trực tiếp logic đồng bộ vòng đời `TicketSLA`.

---

## 5. Module Discovery Results

Chi tiết đầy đủ từng thành phần xem tại [MODULE_CATALOG.md](./MODULE_CATALOG.md).

- Đã đối chiếu 15 module ứng viên chiến lược với **17 năng lực nghiệp vụ thực tế** đang vận hành:
  - 15 năng lực tương ứng danh mục chiến lược: `Identity` (gộp `Identity` + `Users`), `Customers`, `Devices` (gộp `Brand`/`DeviceModel` catalog + `Device` khách hàng), `Tickets`, `Quotes`, `Inventory`, `Billing`, `Warranty` (gộp `Warranty` + `WarrantyPackage`), `Appointments`, `Notifications`, `SLA`, `Reports`, `Content`, `Reviews`, `AIAdvisory`.
  - **2 năng lực bổ sung chưa nằm trong danh sách ứng viên**: `Diagnostics` (`DiagnosisSymptom`) và `Inspections` (`InspectionTemplate`, `InspectionResult`, `InspectionItemResult`) — cần quyết định giữ riêng hay sáp nhập.
- **Chồng lấn & Sai vị trí nổi bật**:
  - `Content` đang trộn lẫn bài viết CMS (`Article`) với danh mục dịch vụ sửa chữa cốt lõi (`Service`).
  - `Modules/Auth/OtpGenerator.cs` đặt nhầm tên `Auth`, thực chất chỉ phục vụ tạo `LookupToken` cho `Appointments`.
  - `TicketsController` đang đóng vai trò API facade cho 7 năng lực nghiệp vụ khác nhau (23 endpoints).

---

## 6. Dependency Analysis

Chi tiết và sơ đồ đầy đủ tại [DEPENDENCY_MAP.md](./DEPENDENCY_MAP.md).

- **Cấp `.csproj`**: Sạch, không có phụ thuộc vòng.
- **Cấp Domain**: Có **5 cặp vòng lặp namespace** do EF navigation 2 chiều (`Customers` ↔ `Identity`, `Customers` ↔ `Devices`, `Customers` ↔ `Tickets`, `Devices` ↔ `Tickets`, `Quotes` ↔ `Tickets`). `RepairTicket` đóng vai trò "God Aggregate" gọi trực tiếp `internal` constructors của `Billing.Invoice` và `Inventory.InventoryTransaction`.
- **Cấp Application**: Chỉ có **3 lời gọi Handler-to-Handler qua `IMediator`** (`Appointments` → `Tickets`, `Warranty` → `Appointments`, `Reports` → `Inventory`); phần lớn coupling xảy ra qua việc một handler inject nhiều repository xuyên module (tiêu biểu `CreateQuoteCommandHandler`, `SubmitDiagnosisCommandHandler`, `UsePartCommandHandler`, `PassQualityCheckCommandHandler`).
- **Cấp Infrastructure & Global Namespace**: 70 files ở `global::` làm mờ ranh giới phụ thuộc; `ServiceRepository` và `ReviewRepository` thực hiện SQL JOIN 4–5 bảng xuyên module; `AIConsultationClient` đọc dữ liệu từ 7 modules.

---

## 7. Database Findings

Chi tiết 32 bảng, FK matrix và sơ đồ ER tại [DATABASE_MAP.md](./DATABASE_MAP.md).

- PostgreSQL là nguồn dữ liệu duy nhất với 32 bảng, 31 migrations và cơ chế seed kép (`7 HasData` + `8 IDataSeeder`).
- **Không có Global Query Filter** cho `DeletedAt`; bộ lọc soft-delete cài đặt không đồng nhất giữa các repository.
- Duy nhất `Appointments` có concurrency token `xmin`; `Inventories` không có optimistic concurrency control.
- `RepairTicket` đang giữ `DeleteBehavior.Cascade` sang `Quotes`, `Invoices`, `Warranties`, `Reviews` và `TicketSLAs`. Một số cột liên kết (`InspectionResult.TicketId`, `Review.CustomerId`, `InventoryTransaction.RelatedTicketId`) chỉ là scalar `Guid` không có FK vật lý.
- Bảng `InspectionTemplates` đã tạo trong DB nhưng bị bỏ qua hoàn toàn lúc runtime (`InspectionRepository` dùng mảng tĩnh trong code).

---

## 8. CQRS and MediatR Findings

Chi tiết tại [CQRS_CONVENTIONS.md](./CQRS_CONVENTIONS.md) và truy vết 6 luồng chuẩn tại [REQUEST_FLOW.md](./REQUEST_FLOW.md).

- Dùng `MediatR 14.2.0` không có marker interface riêng; tổ chức code trong `Modules/*` tồn tại 3 biến thể song song (tách file, gộp file, multi-handler class — có cả `GetInspectionTemplatesQueryHandler` lồng bên trong `GetInspectionQueryHandler`).
- `ValidationBehaviour` là pipeline behavior duy nhất, nhưng nhiều command chưa có `AbstractValidator`.
- `IUnitOfWork` chỉ dùng để bọc `ExecutionStrategy` + `BeginTransactionAsync` tại **10 handlers**; mọi handler còn lại gọi `<repo>.SaveChangesAsync()`. `NotificationService.CreateAsync` tự gọi `SaveChangesAsync()` ngay bên trong transaction ngoài, làm flush context và đẩy SignalR trước khi commit.

---

## 9. Integration Findings

Chi tiết tại [INTEGRATION_MAP.md](./INTEGRATION_MAP.md).

- **Nội bộ**: Không có Domain Event / Integration Event (`Not Found`); đồng bộ `Tickets` → `SLA` dựa vào hook trong `AppDbContext.SaveChangesAsync`.
- **SignalR**: `/hubs/notifications` yêu cầu JWT qua `?access_token=`, phát sự kiện `"ReceiveNotification"` theo `user:{userId}`.
- **AI Service**: `AIServiceClient` (`/v1/advisory`) và `AIConsultationClient` (`/v1/agents/execute`) kết nối qua HTTP + `X-Internal-Api-Key`, bảo vệ bằng `AICircuitBreaker`, `SemaphoreSlim(2,2)` và hậu kiểm Zero-Trust chặt chẽ.
- **Cloudinary**: Upload ảnh ticket/dịch vụ, tự động fallback về `wwwroot/uploads/` nếu thiếu cấu hình Cloudinary.
- **Email / SMS / Payment Gateway**: **`Not Found`**.
- **Background Workers**: `AppointmentNoShowWorker` và `SlaMonitoringWorker` chạy mỗi 5 phút qua `PeriodicTimer`, truy cập trực tiếp `AppDbContext`.

---

## 10. Testing Findings

Chi tiết tại [TESTING_OVERVIEW.md](./TESTING_OVERVIEW.md).

- Bộ `Backend.IntegrationTests` mạnh về kịch bản thực tế trên PostgreSQL container thật (Concurrency `pg_advisory_xact_lock`, IDOR/Role Matrix, SignalR WebSocket, State Machine, E2E 17 bước).
- `Backend.UnitTests` tập trung tốt vào `Domain` (`RepairTicketStateMachine`, `SLAPolicy`) và `Infrastructure/AI/*`.
- **Khoảng trống lớn**: Không có Architecture Tests; chưa có test cho `PUT /api/customers/{id}` (`ISS-001`) và kịch bản Re-quote (`ISS-002`); hầu như chưa có unit test cho Repositories, Query Services, Workers và nhiều Application Handlers.

---

## 11. Known Issues

Đã xác minh **17 vấn đề** trong [KNOWN_ISSUES.md](./KNOWN_ISSUES.md), nổi bật:
- **High (4)**: `ISS-001` thiếu `UpdateCustomerCommandHandler`; `ISS-002` lỗi `TrackNewStatusHistory` khi Re-quote; `ISS-003` lộ cấu hình/secret thực trong `appsettings.Development.json` + `EnableSensitiveDataLogging()`; `ISS-004` 70 file thiếu namespace (`global::`) + 4 file sai namespace.
- **Medium (10)**: `ISS-005` `NotificationService` flush transaction sớm; `ISS-006` raw BCL exceptions trả 500; `ISS-007` mâu thuẫn `ON_HOLD` + dead code state machine; `ISS-008` sinh JWT 2 lần + `AuthService` chết; `ISS-009` `CurrentUserService.Email` luôn `null`; `ISS-010` rơi mất `Type`/`ParentTicketId` ở 2 query `Appointments`; `ISS-011` `GetDeviceIdsWithActiveTicketAsync` thiếu lọc status; `ISS-012` thứ tự `UseRateLimiter()`; `ISS-013` thiếu `TicketAccessGuard` cho Technician ở 4 handlers; `ISS-014` truy vấn N+1.
- **Low (3)**: `ISS-015` bảng `InspectionTemplates` không dùng; `ISS-016` lệch validator `DeviceType` & kiểu cột DB SLA; `ISS-017` `HalfOpen` của `AICircuitBreaker` & `Warranty.Void(reason)` không lưu lý do.

---

## 12. Technical Constraints

Chi tiết tại [TECHNICAL_CONSTRAINTS.md](./TECHNICAL_CONSTRAINTS.md): Phải giữ nguyên `.NET 10`, MediatR, FluentValidation, PostgreSQL + 32 bảng + 31 migrations + `xmin` + `pg_advisory_xact_lock`, toàn bộ REST API routes/DTOs/Error format, JWT/Cookie `repairshop_refresh_token`, 4 Roles / 6 Policies, SignalR contract và cơ chế `ExecutionStrategy` của Npgsql.

---

## 13. Discovery Coverage

Độ phủ **100%** trên toàn bộ mã nguồn Backend C# (`Domain`, `Shared`, `Application`, `Infrastructure` ngoài migrations, `API`) và toàn bộ 2 project `tests/`; khảo sát cấu trúc migrations và đối chiếu 32 configurations; không chạy `dotnet build`/`test` và không truy cập `frontend/`, `ai-service/`, `Logs/` hay DB live. Độ tin cậy tổng thể: **High**. Chi tiết tại [DISCOVERY_COVERAGE.md](./DISCOVERY_COVERAGE.md) và thuật ngữ tại [DISCOVERY_GLOSSARY.md](./DISCOVERY_GLOSSARY.md).

---

## 14. Unresolved Questions (Cần Chốt Trước / Trong Phase 1)

1. **Ranh giới `Content` vs `Catalog` (`Service`)**: Tách `Service` (dịch vụ sửa chữa cốt lõi) ra khỏi `Content` (`Article` CMS) thành một module `Catalog` (có thể cùng `Brand`, `DeviceModel`, `DiagnosisSymptom`), hay giữ nguyên module `Content`?
2. **Quyền sở hữu `Diagnostics` và `Inspections`**: Hai năng lực này sẽ được giữ là module độc lập, hay đưa `Inspections` vào trong module `Tickets` và `Diagnostics` vào `Tickets` / `Catalog`?
3. **Hợp nhất `Identity` + `Users` và vị trí `OtpGenerator`**: Hợp nhất `Identity` và `Users` thành một module `Identity` duy nhất, đồng thời di chuyển `IOtpGenerator`/`OtpGenerator` ra khỏi `Auth` về `Shared` hoặc `Appointments`?
4. **Hợp nhất `Warranty` + `WarrantyPackage`**: Đưa `Application/Modules/WarrantyPackage` vào chung module `Warranty` như cách `Domain/Modules/Warranty` đang tổ chức?
5. **Chiến lược Cô lập Vật lý của Modular Monolith**:
   - Tổ chức ranh giới module bằng **nhiều `.csproj` riêng cho từng module** hay dùng **namespace/folder boundaries + Architecture Tests (`NetArchTest`/`ArchUnitNET`)** trong số lượng project tinh gọn?
   - Chiến lược với EF Core: giữ một `AppDbContext` dùng chung có kiểm soát hay tách `DbContext` theo từng module (và cách thay thế hook `SynchronizeTicketSlaLifecycleAsync` cũng như `internal` constructors của `Invoice`/`InventoryTransaction`)?
6. **Xử lý lỗi hiện hữu (`ISS-001`, `ISS-002`, `ISS-004`...)**: Có cho phép một bước *Pre-refactoring Stabilization & Namespace Hygiene* (sửa 2 bug High, chuẩn hóa 70 file `global::`, thêm Architecture Tests) trước khi tách module không?

---

## 15. Recommendations for Phase 1

1. **Chốt Danh mục Module Mục tiêu (Bounded Contexts)**: Giải quyết các câu hỏi mục 14.1–14.4 dựa trên [MODULE_CATALOG.md](./MODULE_CATALOG.md) và [DATABASE_MAP.md](./DATABASE_MAP.md) (đặc biệt tách bạch `Content/Article` khỏi `Service`, xử lý `Diagnostics`, `Inspections`, `Reports`, `AIAdvisory`).
2. **Thiết kế Cơ chế Giao tiếp Liên Module & Gỡ Coupling `RepairTicket`**:
   - Xác định hợp đồng công khai (Module Public API / Integration Queries / In-process Events) để thay thế 5 vòng lặp navigation Domain, lời gọi `internal` xuyên module (`Invoice`, `InventoryTransaction`), `IRepairTicketRepository` ôm quyền track đa module, và hook `SynchronizeTicketSlaLifecycleAsync` trong `AppDbContext`.
   - Thiết kế Read Model / Composition cho `Reports`, `AIAdvisory`, `Service`–`Reviews` thay cho SQL JOIN chéo trực tiếp.
3. **Thiết lập Lưới An toàn Trước khi Di chuyển Code**:
   - Đề xuất kế hoạch bổ sung **Architecture Tests** (cấm tham chiếu nội bộ chéo module) và test hồi quy cho `UpdateCustomer` + Re-quote dựa trên nền tảng `Backend.IntegrationTests` hiện có.
4. **Lộ trình Tái cấu trúc Từng bước (Incremental Roadmap)**: Sắp xếp thứ tự tách từ các module ít phụ thuộc nhất (`Content/Article`, `Notifications`, `Diagnostics`, `WarrantyPackage`, `Identity`) trước khi xử lý cụm lõi gắn kết chặt (`Tickets` – `Quotes` – `Inventory` – `Billing` – `Warranty` – `SLA`).

---

## 16. Final Conclusion

Phase 0 – Architecture Discovery cho RepairShop Backend đã hoàn thành đầy đủ với bằng chứng trực tiếp từ mã nguồn. Hệ thống hiện tại có nền tảng domain giàu hành vi và bộ kiểm thử tích hợp PostgreSQL rất vững chắc, nhưng đang chịu độ kết dính cao tập trung quanh `RepairTicket`, `AppDbContext`, `TicketsController` và hiện tượng thiếu `namespace` trên 70 file. Toàn bộ 14 tài liệu khám phá đã sẵn sàng làm ngữ cảnh chuẩn cho **Phase 1** sau khi người dùng xem xét và phê duyệt các câu hỏi kiến trúc mở ở Mục 14.
