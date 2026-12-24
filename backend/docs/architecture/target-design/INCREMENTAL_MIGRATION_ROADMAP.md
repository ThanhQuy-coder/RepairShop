# INCREMENTAL MIGRATION ROADMAP – REPAIRSHOP BACKEND

> **Bước thực hiện**: CHECKLIST 7 – Incremental Migration Strategy  
> **Trạng thái**: Approved (Đã phê duyệt thực thi — cập nhật sử dụng Docker Desktop mặc định thay cho `kiri`)  
> **Tài liệu đầu vào**:
> - [PHASE_1_DECISION_BASELINE.md](./PHASE_1_DECISION_BASELINE.md) (`Approved` – gồm `STR-01`..`STR-10`, `DEC-01`..`DEC-14`, `DEC-ISS-HOLD`, `DEC-OPS-DOCKER`)
> - [TARGET_MODULE_BOUNDARIES.md](./TARGET_MODULE_BOUNDARIES.md), [TARGET_SOLUTION_STRUCTURE.md](./TARGET_SOLUTION_STRUCTURE.md), [MODULE_DEPENDENCY_RULES.md](./MODULE_DEPENDENCY_RULES.md), [INTER_MODULE_COMMUNICATION.md](./INTER_MODULE_COMMUNICATION.md), [TARGET_PERSISTENCE_ARCHITECTURE.md](./TARGET_PERSISTENCE_ARCHITECTURE.md), [TARGET_TESTING_STRATEGY.md](./TARGET_TESTING_STRATEGY.md) (`Approved`).

---

## 1. Chiến lược & Nguyên tắc Chuyển đổi Từng bước (Zero Big-Bang)

Lộ trình chuyển đổi từ kiến trúc phân tầng tập trung hiện tại sang **Modular Monolith 18 Modules** được chia thành **12 lát cắt độc lập (`MIG-01` → `MIG-12`)**, thiết kế dựa trên **đồ thị phụ thuộc thực tế (Topological DAG `1 → 18`) và mức độ rủi ro coupling**, tuyệt đối không sắp xếp cảm tính theo số lượng file:

1. **Xây dựng dàn giáo bảo vệ trước, di chuyển module sau (`MIG-01`)**: Cài đặt sẵn Building Blocks, Two-Phase Event Dispatcher (`DEC-11`), `IReadOnlyDbContext` (`DEC-13`), bộ Architecture Tests tăng dần (`DEC-14`), OpenAPI Route Snapshot Test (`DEC-10`) và cấu hình `Testcontainers` với Docker Desktop mặc định ngay từ bước đầu tiên.
2. **Đi từ đáy đồ thị DAG lên trên (`Tier 0 → Tier 1`) trước khi chạm vào `Tickets` (`MIG-02` → `MIG-05`)**: Các module nền tảng (`Content`, `Catalog`, `Diagnostics`, `Identity`, `Notifications`, `Inventory`, `Customers`, `Devices`) phải công bố sẵn `*.Contracts` ổn định trước khi các module tầng trên chuyển sang gọi chúng.
3. **Bóc tách các mối nối ngầm & vệ tinh quanh `RepairTicket` theo từng vòng ngoài vào trong (`MIG-06` → `MIG-08`)**:
   - Gỡ hook ngầm `TicketSLA` khỏi `AppDbContext` trước (`MIG-06`).
   - Bóc các thực thể vệ tinh đang bị `RepairTicket` khởi tạo/track hộ (`Inspections`, `Billing`, `Reviews` ở `MIG-07`; `Quotes`, `Appointments`, `Warranty` ở `MIG-08`).
   - Sau khi các vệ tinh đã tự chủ, việc khóa ranh giới lõi `Tickets` (`MIG-09`) trở nên an toàn, ít xung đột nhất.
4. **Tôn trọng tuyệt đối vùng đóng băng (`DEC-ISS-HOLD`)**: Không thay đổi logic `ON_HOLD` / `RepairTicketStateMachine` / `TicketStatus.cs` (`ISS-007`), không tự ý đổi thứ tự `app.UseRateLimiter()` (`ISS-012`), không sửa logic `AICircuitBreaker.HalfOpen` và `Warranty.Void` (`ISS-017`).
5. **Mỗi lát cắt đều biên dịch 0 lỗi, 0 thay đổi DB schema và kiểm chứng độc lập**: Không bước nào được phép để solution ở trạng thái vỡ build sang bước sau.

### Sơ đồ Thứ tự Thực thi & Phụ thuộc Giữa 12 Lát cắt Migration

```mermaid
flowchart TD
    M01["MIG-01: Foundation, Shared Building Blocks,\nEvent Dispatcher, Docker Harness & ArchTest Engine"]
    M02["MIG-02: Tier 0 Catalog Split & Leaf Modules\n(Content, Catalog, Diagnostics)"]
    M03["MIG-03: Tier 0 IAM Consolidation\n(Merge Identity + Users, Move OtpGenerator)"]
    M04["MIG-04: Tier 1 Stock & Platform Services\n(Notifications, Inventory + Stock Advisory Lock)"]
    M05["MIG-05: Tier 1 Customer & Device Registry\n(Customers, Devices + Break 3 Domain Cycles)"]
    M06["MIG-06: Decouple AppDbContext SLA Hook\n(SLA Module + Pre-Commit Ticket Status Events)"]
    M07["MIG-07: Decouple Ticket Satellites Wave 1\n(Inspections, Billing, Reviews + Inverted Ports)"]
    M08["MIG-08: Decouple Ticket Satellites Wave 2\n(Quotes, Appointments, Warranty Merge)"]
    M09["MIG-09: Seal Core Tickets Module\n(Own UsePart/History Queries + Break Last 2 Cycles)"]
    M10["MIG-10: Complete Post-Commit Notification Events\n(Retire Direct Notification Helpers)"]
    M11["MIG-11: Tier 4 Analytics & AI Consultation\n(Reports, AIAdvisory + Final Common Cleanup)"]
    M12["MIG-12: Global 18/18 Architecture Lock,\nConcurrency Stress & Full E2E Regression Sign-off"]

    M01 --> M02
    M01 --> M03
    M03 --> M04
    M03 --> M05
    M02 --> M06
    M04 --> M06
    M05 --> M06
    M06 --> M07
    M04 --> M08
    M05 --> M08
    M07 --> M09
    M08 --> M09
    M09 --> M10
    M09 --> M11
    M10 --> M12
    M11 --> M12
```

---

## 2. Đặc tả Chi tiết 12 Bước Migration (`MIG-01` → `MIG-12`)

### `MIG-01` – Xây dựng Nền tảng Building Blocks, Event Dispatcher & Lưới Kiểm thử Kiến trúc
- **Mục tiêu**: Thiết lập khung hạ tầng dùng chung của Modular Monolith, gỡ phụ thuộc `API → Infrastructure` (`ARC-002`) và dựng sẵn 3 chốt chặn tự động (Architecture Test Engine, OpenAPI Route Snapshot, Docker Desktop harness) trước khi di chuyển bất kỳ module nghiệp vụ nào.
- **Module liên quan**: `Shared`, `Common` (`Domain`, `Application`, `Infrastructure`), `API`, `UnitTests`, `IntegrationTests` (0 module nghiệp vụ bị đổi logic).
- **Source Components bị ảnh hưởng**: `Roles`, `AuthorizationPolicies`, `BaseEntity`, `AppDbContext`, `UnitOfWork`, `Backend.Application/DependencyInjection.cs`, `CustomWebApplicationFactory`.
- **Dependencies**: None (Bước khởi đầu Phase 2).
- **Các file/project dự kiến thay đổi**:
  - `Backend.Shared`: Thêm `Authorization/Roles.cs`, `Authorization/AuthorizationPolicies.cs` (cập nhật `using` trên 21 Controllers).
  - `Backend.Domain`: Thêm `Common/IDomainEvent.cs`; bổ sung danh sách `_domainEvents` trên `BaseEntity.cs`.
  - `Backend.Application`: Thêm `[InternalsVisibleTo("Backend.Infrastructure")]`, `[InternalsVisibleTo("Backend.UnitTests")]`; thêm `Common/Events/IIntegrationEvent.cs`, `Common/Exceptions/ConflictException.cs`, `Common/Validation/ImageFileSecurityValidator.cs`; cập nhật `AddValidatorsFromAssembly(..., includeInternalTypes: true)`.
  - `Backend.Infrastructure`: Thêm `IReadOnlyDbContext.cs`, cơ chế dispatch Pre-Commit Domain Events + bộ đệm Post-Commit Events (`DEC-11`) trong `AppDbContext`/`UnitOfWork`; tách `SharedInfrastructureRegistration.cs`.
  - `tests/Backend.UnitTests`: Tạo `Architecture/ModularMonolithArchitectureTests.cs` (thuần `System.Reflection` + IL reader theo `DEC-14`, khởi tạo `MigratedModules = []`).
  - `tests/Backend.IntegrationTests`: Cập nhật `CustomWebApplicationFactory` dùng `new PostgreSqlBuilder("postgres:16-alpine")` với Docker Desktop mặc định và thêm `Api/ApiRouteContractSnapshotTests.cs` chụp toàn bộ bảng routes hiện hữu.
- **Các bước thực hiện**:
  1. Di chuyển hằng số `Roles` và `AuthorizationPolicies` sang `Backend.Shared`; xóa toàn bộ `using RepairShop.Infrastructure.Identity;` khỏi Controllers.
  2. Bổ sung `IDomainEvent` vào `BaseEntity` và tích hợp bộ điều phối sự kiện 2 pha vào `AppDbContext` + `UnitOfWork` (giữ nguyên hook SLA hiện tại cho tới `MIG-06`).
  3. Khai báo `IReadOnlyDbContext` bọc `AppDbContext` ở chế độ `AsNoTracking()`.
  4. Viết bộ kiểm thử `ModularMonolithArchitectureTests` kiểm tra trước các luật nền tảng (`Domain` thuần khiết, Controllers không import `Infrastructure`).
  5. Cập nhật `CustomWebApplicationFactory` (Docker Desktop mặc định) và chụp baseline cho `ApiRouteContractSnapshotTests`.
- **Điều kiện tiên quyết**: Phase 1 đã được phê duyệt đầy đủ; `docker info` hoạt động sẵn sàng.
- **Unit Test cần chạy**: Toàn bộ `Backend.UnitTests` (169 bài hiện có + các bài Architecture Tests nền tảng mới).
- **Integration Test cần chạy**: `ApiRouteContractSnapshotTests` + `HappyPathScenarioTests` trên Docker Desktop.
- **Regression Test cần chạy**: `RoleAuthorizationMatrixTests` (xác minh 6 policies sau khi dời `Roles`/`AuthorizationPolicies`).
- **Expected Result**: 0 lỗi biên dịch; Controllers hoàn toàn sạch bóng `using RepairShop.Infrastructure.*`; baseline bảng route API được khóa cứng.
- **Rollback Strategy**: `git checkout` / hoàn tác commit `MIG-01` (không có bất kỳ thay đổi DB nào).
- **Acceptance Criteria**: Solution build `0 Error(s)`; Architecture Tests nền tảng pass; `ApiRouteContractSnapshotTests` ghi nhận và khớp 100% endpoints của 26 Controllers; container test chạy đúng trên Docker Desktop mặc định.

---

### `MIG-02` – Tách `Content` vs `Catalog` và Chuẩn hóa Module Lá Tier 0 (`Diagnostics`)
- **Mục tiêu**: Thực thi quyết định `DEC-01` (tách `Article` ở `Content` và `Service` sang module mới `Catalog`) và `DEC-07` (cô lập `Diagnostics`), tạo 3 module hoàn chỉnh đầu tiên từ `Domain` → `Application` → `Infrastructure` → `API`.
- **Module liên quan**: `2. Content`, `3. Catalog`, `4. Diagnostics`.
- **Source Components bị ảnh hưởng**: `Article*`, `Service*`, `DiagnosisSymptom*`, `IArticleRepository`, `IServiceRepository`, `IDiagnosisSymptomRepository`, `ArticlesController`, `ServicesController`, `DiagnosisSymptomsController`.
- **Dependencies**: `MIG-01`.
- **Các file/project dự kiến thay đổi**:
  - `Backend.Domain/Modules/{Content,Catalog,Diagnostics}/`
  - `Backend.Application/Modules/{Content,Catalog,Diagnostics}/` (tạo `Catalog/Contracts/IServiceCatalogContract.cs`, `Ports/IServiceRatingLookup.cs`, `Diagnostics/Contracts/IDiagnosisSymptomContract.cs`; đổi tên `DeleteServiceCommand.cs` → `ToggleServicePublishCommand.cs`; chuyển 3 `I*Repository` vào `Persistence/` nội bộ).
  - `Backend.Infrastructure/Modules/{Content,Catalog,Diagnostics}/` (tạo `IContentDbContext`, `ICatalogDbContext`, `IDiagnosticsDbContext`, dời Repositories, Configurations, Seeders; tạo `AddContentModule`, `AddCatalogModule`, `AddDiagnosticsModule`; tạm cung cấp adapter `IServiceRatingLookup` giữ nguyên kết quả điểm đánh giá cho tới khi tách `Reviews` ở `MIG-07`).
  - `Backend.API`: Đăng ký 3 modules trong `Program.cs`; tách action `GET /api/services/{id}/reviews` sang `ReviewsController` bằng `[HttpGet("~/api/services/{id:guid}/reviews")]` (`DEC-10`).
- **Các bước thực hiện**:
  1. Dời `Service` sang `Domain/Modules/Catalog`, `Application/Modules/Catalog`, `Infrastructure/Modules/Catalog`.
  2. Chuẩn hóa `Content` (chỉ còn `Article`) và `Diagnostics` (`DiagnosisSymptom`) với `internal sealed` Handlers/Repositories và `I<Module>DbContext` riêng.
  3. Công bố `IServiceCatalogContract` và `IDiagnosisSymptomContract` cho các module tầng trên.
  4. Bật kiểm tra Architecture Tests cho `MigratedModules = ["Content", "Catalog", "Diagnostics"]`.
- **Điều kiện tiên quyết**: Hoàn tất `MIG-01`.
- **Unit Test cần chạy**: `CatalogAndReviewTests` + `ModularMonolithArchitectureTests`.
- **Integration Test cần chạy**: `ApiRouteContractSnapshotTests` + `ExtendedModulesScenarioTests` trên Docker Desktop.
- **Regression Test cần chạy**: `FullEndToEndScenarioTests` + kiểm chứng Zero-Schema-Diff Gate.
- **Expected Result**: 3 modules đầu tiên đạt chuẩn Modular Monolith 100%, 0 tham chiếu ngược vào nội bộ nhau.
- **Rollback Strategy**: Hoàn tác nhánh/commit `MIG-02`; DB không thay đổi.
- **Acceptance Criteria**: Architecture Tests xanh cho `Content`, `Catalog`, `Diagnostics`; `GET /api/services` và `GET /api/services/{id}/reviews` trả đúng y nguyên JSON cũ; Zero-Schema-Diff Gate ra migration rỗng.

---

### `MIG-03` – Hợp nhất `Identity` + `Users` và Di chuyển `OtpGenerator` (Tier 0 IAM)
- **Mục tiêu**: Thực thi `DEC-03` (gộp `Users` vào `Identity`) và `DEC-08` (chuyển `IOtpGenerator`/`OtpGenerator` sang `Appointments`), đóng gói hoàn chỉnh module gốc `Identity`.
- **Module liên quan**: `1. Identity` *(và nhận file `OtpGenerator` vào `13. Appointments`)*.
- **Source Components bị ảnh hưởng**: `Application/Modules/Identity`, `Application/Modules/Users`, `Application/Modules/Auth/OtpGenerator.cs`, `Infrastructure/Identity/*`, `UserRepository`, `RoleRepository`, `AuthController`, `UsersController`.
- **Dependencies**: `MIG-01`.
- **Các file/project dự kiến thay đổi**:
  - `Backend.Domain/Modules/Identity/`
  - `Backend.Application/Modules/Identity/` (gộp `Users` commands/queries; dời `EmailAlreadyExistsException`, `InvalidCredentialsException`, `IUserRepository`, `IRoleRepository`, `IPasswordHasher`, `IJwtTokenGenerator`, `IRefreshTokenService` khỏi `Common/`; tạo `Identity.Contracts/IUserLookupContract.cs` & `UserRegisteredIntegrationEvent.cs`; xóa thư mục `Modules/Users/` và `Modules/Auth/`).
  - `Backend.Application/Modules/Appointments/`: Nhận `IOtpGenerator` & `OtpGenerator`.
  - `Backend.Infrastructure/Modules/Identity/`: Tạo `IIdentityDbContext`, dời `UserRepository`, `RoleRepository`, `PasswordHasher`, `JwtTokenGenerator`, `RefreshTokenService`, Configurations và tạo `AddIdentityModule`.
- **Các bước thực hiện**:
  1. Dời `OtpGenerator` sang `Appointments` và xóa thư mục `Modules/Auth`.
  2. Gộp `Users` vào `Identity`; phát `UserRegisteredIntegrationEvent` (Pre-Commit) trong `RegisterCommandHandler` (kèm handler tạm tại `Customers` để giữ nguyên hành vi auto-link walk-in customer, cắt đứt việc `Identity` gọi `ICustomerRepository`!).
  3. Triển khai `IUserLookupContract` và `IIdentityDbContext`.
  4. Thêm `"Identity"` vào `MigratedModules` trong Architecture Tests.
- **Điều kiện tiên quyết**: Hoàn tất `MIG-01`.
- **Unit Test cần chạy**: `CoreModuleHandlersTests` (`Login`, `Register`), `UpdateMyProfileCommandHandlerTests`, `Phase0IssFixesTests`, `ModularMonolithArchitectureTests`.
- **Integration Test cần chạy**: `RoleAuthorizationMatrixTests`, `UnauthorizedAccessScenarioTests`, `ApiRouteContractSnapshotTests` trên Docker Desktop.
- **Regression Test cần chạy**: `FullEndToEndScenarioTests` (bước `/api/auth/register` & `/api/auth/login`).
- **Expected Result**: `Identity` có **0 phụ thuộc** vào bất kỳ module nghiệp vụ nào khác; auto-link khách vãng lai theo SĐT vẫn chạy nguyên tử trong cùng giao dịch.
- **Rollback Strategy**: Hoàn tác commit `MIG-03`.
- **Acceptance Criteria**: Architecture Tests xác nhận `Identity` thuộc Tier 0 (0 outbound module dependencies); toàn bộ bài test Auth/Role/RefreshToken pass 100%.

---

### `MIG-04` – Cô lập `Notifications` & `Inventory` (Tier 1 Platform & Stock Ledger)
- **Mục tiêu**: Đóng gói 2 module nền tảng Tier 1 (`Notifications` và `Inventory`), bổ sung khóa `pg_advisory_xact_lock` chống âm kho đồng thời cho `Inventories` (`ARC-010`) và công bố `IInventoryStockContract` chuẩn bị cho việc bàn giao `UsePart` về `Tickets`.
- **Module liên quan**: `5. Inventory`, `6. Notifications`.
- **Source Components bị ảnh hưởng**: `Notification*`, `Part*`, `Inventory*`, `NotificationService`, `SignalRNotificationPusher`, `InventoryRepository`, `PartRepository`.
- **Dependencies**: `MIG-03` (cần `Identity.Contracts/IUserLookupContract`).
- **Các file/project dự kiến thay đổi**:
  - `Backend.Domain/Modules/{Inventory,Notifications}/` (chuyển `InsufficientStockException` về `Inventory`, `NotificationTypes` về `Notifications.Contracts`).
  - `Backend.Application/Modules/Notifications/` (`Notifications.Contracts/INotificationContract.cs`, `INotificationPusher.cs`, `NotificationAccessGuard`, xóa truy vấn bảng `Users`/`Roles` trực tiếp bằng cách gọi `IUserLookupContract.GetUserIdsByRoleAsync`).
  - `Backend.Application/Modules/Inventory/` (`Inventory.Contracts/IInventoryReadContract.cs`, `IInventoryStockContract.cs`; xóa dead file `GetPartsQuery.cs`; tạm giữ `UsePartCommand` gọi qua `IInventoryStockContract` cho tới khi dời hẳn sang `Tickets` ở `MIG-09`).
  - `Backend.Infrastructure/Modules/{Inventory,Notifications}/`: Tạo `IInventoryDbContext`, `INotificationsDbContext`, sửa `SlaPolicySeeder` sang `Order = 35` để hết trùng `Order = 30` với `InventorySeeder`, thêm `AcquirePartLockAsync` (`pg_advisory_xact_lock`) vào `InventoryRepository`.
- **Các bước thực hiện**:
  1. Cô lập hoàn chỉnh `Notifications` (chỉ phụ thuộc `Identity.Contracts`); cập nhật `SignalRNotificationPusher` ở `API` cài đặt `INotificationPusher` từ `Notifications.Contracts`.
  2. Cô lập `Inventory` (trừ file chuyển tiếp `UsePart` sẽ dời ở `MIG-09`), cài đặt `IInventoryReadContract` và `IInventoryStockContract.ExportPartForTicketAsync` kèm khóa advisory lock theo `PartId`.
  3. Viết mới `InventoryConcurrencyScenarioTests` kiểm chứng xuất kho đồng thời.
  4. Thêm `"Notifications"` (và kiểm tra ranh giới `Inventory` ngoài `UsePart`) vào Architecture Tests.
- **Điều kiện tiên quyết**: Hoàn tất `MIG-03`.
- **Unit Test cần chạy**: `DomainEntityRulesTests` (`Part`, `Inventory`), `CommandValidatorsTests`, `ModularMonolithArchitectureTests`.
- **Integration Test cần chạy**: `UsePartStockScenarioTests`, `InventoryConcurrencyScenarioTests` (mới), `NotificationOwnershipScenarioTests`, `SignalRRealtimeScenarioTests` trên Docker Desktop.
- **Regression Test cần chạy**: `AppointmentNotificationScenarioTests`.
- **Expected Result**: `Notifications` hoàn toàn sạch phụ thuộc ngược; xuất linh kiện đồng thời không bao giờ gây race condition âm tồn kho.
- **Rollback Strategy**: Hoàn tác commit `MIG-04` (0 thay đổi schema DB).
- **Acceptance Criteria**: `SignalRRealtimeScenarioTests` và `InventoryConcurrencyScenarioTests` (5 luồng tranh 2 linh kiện cuối) pass 100%; Zero-Schema-Diff Gate rỗng.

---

### `MIG-05` – Cô lập `Customers` & `Devices` và Phá vỡ 3 Chu trình Vòng Domain Đầu tiên
- **Mục tiêu**: Đóng gói `Customers` và `Devices` (`DEC-06`: giữ `Brand` + `DeviceModel` trong `Devices`), đồng thời xóa bỏ 3 cặp navigation hai chiều (`User ↔ Customer`, `Customer ↔ Device`, `Customer/Device ← RepairTicket` chiều ngược) bằng `CrossModuleForeignKeyConfiguration`.
- **Module liên quan**: `7. Customers`, `8. Devices`.
- **Source Components bị ảnh hưởng**: `Customer*`, `Device*`, `Brand*`, `DeviceModel*`, `User.cs` (xóa nav `Customer` nếu có), `CrossModuleForeignKeyConfiguration.cs`.
- **Dependencies**: `MIG-03`.
- **Các file/project dự kiến thay đổi**:
  - `Backend.Domain/Modules/{Customers,Devices}/`: Gỡ navigation `Customer.User`, `Customer.Devices`, `Customer.RepairTickets`, `Device.Customer`, `Device.RepairTickets` (giữ nguyên navigation nội bộ `Device.DeviceModel` → `Brand`!).
  - `Backend.Infrastructure/Persistence/CrossModuleForeignKeyConfiguration.cs`: Khai báo navigationless FK cho `Customers.UserId` và `Devices.CustomerId`.
  - `Backend.Application/Modules/Customers/`: Tạo `ICustomerLookupContract`, `CustomerCreatedIntegrationEvent` (Pre-Commit để `Appointments` tự nhận backfill `CustomerId`, gỡ bỏ `IAppointmentRepository` khỏi `CreateCustomerCommandHandler`!).
  - `Backend.Application/Modules/Devices/`: Chuẩn hóa `BrandHandlers`/`DeviceModelHandlers`, tạo `IDeviceLookupContract` và cổng `IDeviceActiveTicketLookup` (do adapter bên `Tickets` cài đặt), áp dụng `.WhereNotDeleted()`.
  - Chuyển `GetCustomerTicketsQuery` và `GetDeviceRepairHistoryQuery` sang `Tickets` (giữ nguyên action route bằng `~/api/customers/{id:guid}/tickets` và `~/api/devices/{id:guid}/repair-history`).
- **Các bước thực hiện**:
  1. Cắt navigation C# xuyên module trên `Customer` và `Device`, chuyển cấu hình FK sang `CrossModuleForeignKeyConfiguration` và chạy ngay **Zero-Schema-Diff Gate**.
  2. Thay lời gọi trực tiếp `IUserRepository`/`IAppointmentRepository` trong `Customers` bằng `IUserLookupContract` và `CustomerCreatedIntegrationEvent`.
  3. Thay lời gọi `IRepairTicketRepository` trong `Devices` bằng cổng `IDeviceActiveTicketLookup`.
  4. Khóa `"Customers"` và `"Devices"` vào `MigratedModules` trong Architecture Tests.
- **Điều kiện tiên quyết**: Hoàn tất `MIG-03`.
- **Unit Test cần chạy**: `CatalogAndReviewTests` (`Brand`/`DeviceModel`), `Phase0IssFixesTests` (`UpdateCustomer`), `ModularMonolithArchitectureTests`.
- **Integration Test cần chạy**: `HappyPathScenarioTests`, `IdorRegressionTests`, `ApiRouteContractSnapshotTests` trên Docker Desktop.
- **Regression Test cần chạy**: `FullEndToEndScenarioTests` + **Zero-Schema-Diff Gate**.
- **Expected Result**: Xóa sạch 3/5 chu trình vòng trong `Backend.Domain`; `Customers` chỉ phụ thuộc `Identity.Contracts`; `Devices` chỉ phụ thuộc `Customers.Contracts`.
- **Rollback Strategy**: Hoàn tác commit `MIG-05`.
- **Acceptance Criteria**: `dotnet ef migrations add` kiểm tra thử sinh file rỗng 100%; Architecture Tests xanh cho `Customers` và `Devices`; `PUT /api/customers/{id}` và `GET /api/devices/by-customer/{id}` hoạt động chính xác.

---

### `MIG-06` – Bóc Hook Ngầm `TicketSLA` khỏi `AppDbContext` & Chuẩn hóa Module `SLA`
- **Mục tiêu**: Giải quyết rủi ro kiến trúc cao `ARC-007`, `ARC-003`, `ARC-011`: gỡ hoàn toàn `SynchronizeTicketSlaLifecycleAsync` ra khỏi `AppDbContext.SaveChangesAsync()`, chuyển sang Pre-Commit Integration Event của `Tickets` → `SLA`, và đưa 3 endpoints của `SlaDashboardController` về chuẩn CQRS MediatR.
- **Module liên quan**: `16. SLA` *(cùng điểm phát `DomainEvent` trên `RepairTicket` của `9. Tickets`)*.
- **Source Components bị ảnh hưởng**: `AppDbContext.cs`, `RepairTicket.cs`, `SLAPolicy*`, `TicketSLA*`, `SlaQueryService`, `SlaMonitoringWorker`, `SlaDashboardController`.
- **Dependencies**: `MIG-02`, `MIG-04`, `MIG-05`.
- **Các file/project dự kiến thay đổi**:
  - `Backend.Domain/Modules/Tickets/`: Phát `TicketCreatedDomainEvent` và `TicketStatusChangedDomainEvent` tại điểm tạo mới & đổi `StatusId` của `RepairTicket` *(không chạm vào bảng luật `RepairTicketStateMachine` hay `ON_HOLD` theo `ISS-007`)*.
  - `Backend.Application/Modules/Tickets/Contracts/Events/`: Công bố Pre-Commit `TicketCreatedIntegrationEvent` và `TicketStatusChangedIntegrationEvent`.
  - `Backend.Domain/Modules/SLA/` & `Backend.Application/Modules/SLA/`: Chuyển `SLAStatus` về `SLA`; tạo `TicketSlaSyncEventHandler` xử lý đóng/mở `TicketSLA` trong cùng transaction; tạo 3 Queries `GetSlaTicketsQuery`, `GetMySlaTicketsQuery`, `GetSlaAnalyticsQuery` (xử lý phân quyền theo `ICurrentUserService` ở Application thay vì trong `SlaQueryService`).
  - `Backend.Infrastructure/Modules/SLA/`: Tạo `ISlaDbContext`, chuyển `SlaQueryService` sang dùng `IReadOnlyDbContext` (thuộc whitelist 3 class của `DEC-13`), chuyển `SlaMonitoringWorker` gọi qua Application service, xóa hàm `SynchronizeTicketSlaLifecycleAsync` khỏi `AppDbContext.cs`!
- **Các bước thực hiện**:
  1. Gắn Domain Event phát tự động khi `RepairTicket` khởi tạo hoặc đổi trạng thái → dịch sang Pre-Commit Integration Event.
  2. Cài đặt `TicketSlaSyncEventHandler` bên trong `SLA` dùng `ISlaDbContext` và xóa hook cũ trong `AppDbContext`.
  3. Bọc 3 API của `SlaDashboardController` qua `IMediator.Send(...)`.
  4. Khóa `"SLA"` vào `MigratedModules` trong Architecture Tests.
- **Điều kiện tiên quyết**: Hoàn tất `MIG-02`, `MIG-04`, `MIG-05`.
- **Unit Test cần chạy**: `SlaLifecycleTests` + Unit Test mới cho `TicketSlaSyncEventHandler` + `ModularMonolithArchitectureTests`.
- **Integration Test cần chạy**: **`SlaManagementScenarioTests`**, `RoleAuthorizationMatrixTests` trên Docker Desktop.
- **Regression Test cần chạy**: `FullEndToEndScenarioTests` + Zero-Schema-Diff Gate.
- **Expected Result**: `AppDbContext.cs` hoàn toàn thuần túy kỹ thuật, không còn 1 dòng code nghiệp vụ SLA nào; `SlaDashboardController` tuân thủ 100% CQRS.
- **Rollback Strategy**: Hoàn tác commit `MIG-06`.
- **Acceptance Criteria**: `SlaManagementScenarioTests` và `FullEndToEndScenarioTests` pass 100%; `AppDbContext` có 0 tham chiếu tới `SLAPolicy`/`TicketSLA` trong logic `SaveChangesAsync`.

---

### `MIG-07` – Bóc tách Các Module Vệ tinh Đợt 1 (`Inspections`, `Billing`, `Reviews`) & Cài đặt Inverted Ports
- **Mục tiêu**: Giải phóng `RepairTicket` và `IRepairTicketRepository` khỏi trách nhiệm khởi tạo/tracking `Invoice` và `Review` (`ARC-006`, `ARC-010`), chuẩn hóa `Inspections` (`DEC-02`), cài đặt 4 Inverted Ports và tách các endpoints tương ứng khỏi `TicketsController` (`DEC-10`).
- **Module liên quan**: `10. Inspections`, `12. Billing`, `15. Reviews` *(cùng bề mặt `Tickets.Contracts`)*.
- **Source Components bị ảnh hưởng**: `Inspection*`, `Invoice*`, `Review*`, `RepairTicket.CreateInvoice/CreateReview`, `IRepairTicketRepository.TrackNewInvoice/TrackNewReview`, `PassQualityCheckCommandHandler`, `DeliverTicketCommandHandler`, `TicketsController`.
- **Dependencies**: `MIG-06`.
- **Các file/project dự kiến thay đổi**:
  - `Backend.Application/Modules/Tickets/Contracts/`: Tạo `ITicketLookupContract` và 3 cổng `ITicketInspectionGate`, `ITicketInvoiceLookup`, `ITicketReviewLookup`.
  - `Backend.Infrastructure` & `Application` của **`Inspections`**: Tách nested class `GetInspectionTemplatesQueryHandler` ra class độc lập; dùng `IInspectionsDbContext` và `ITicketLookupContract`; cài đặt `ITicketInspectionGate`; tách 3 endpoints sang `TicketInspectionsController` (`~/api/tickets/{id:guid}/...`).
  - `Backend.Domain`, `Application`, `Infrastructure` của **`Billing`**: Chuyển quyền khởi tạo `Invoice` về `Billing` (bỏ `RepairTicket.CreateInvoice` và `TrackNewInvoice`, xóa navigation `RepairTicket.Invoice`, giữ navigationless FK trong `CrossModuleForeignKeyConfiguration`); dùng `IBillingDbContext`; cài đặt `ITicketInvoiceLookup` và `IInvoiceReportingContract`; dời `POST /api/tickets/{id}/invoice` về `InvoicesController`.
  - `Backend.Domain`, `Application`, `Infrastructure` của **`Reviews`**: Tự khởi tạo & lưu `Review` trên `IReviewsDbContext` (bỏ `RepairTicket.CreateReview` và `TrackNewReview`, xóa navigation `RepairTicket.Review`); tạo `ReviewQueryService` dùng `IReadOnlyDbContext` (class thứ 2 trong whitelist `DEC-13`); cài đặt `ITicketReviewLookup` & `IServiceRatingLookup` (thay thế adapter tạm ở `MIG-02`); dời `POST /api/tickets/{id}/review` về `ReviewsController`.
- **Các bước thực hiện**:
  1. Công bố `ITicketLookupContract` và 3 Inverted Ports trên `Tickets.Contracts`.
  2. Tách tuần tự `Inspections` → `Billing` → `Reviews` sang cấu trúc module đích và cập nhật `PassQualityCheck`, `DeliverTicket`, `TicketMapper` gọi qua Ports.
  3. Tách các actions tương ứng khỏi `TicketsController` bằng route tuyệt đối `~/api/tickets/{id:guid}/...`.
  4. Khóa `"Inspections"`, `"Billing"`, `"Reviews"` vào `MigratedModules`.
- **Điều kiện tiên quyết**: Hoàn tất `MIG-06`.
- **Unit Test cần chạy**: `CoreModuleHandlersTests` (`CreateInvoice`, `MarkInvoicePaid`, `SaveInspection`), `CatalogAndReviewTests`, `Phase0IssFixesTests`, `ModularMonolithArchitectureTests`.
- **Integration Test cần chạy**: **`ApiRouteContractSnapshotTests`**, `QaFailedScenarioTests`, `ExtendedModulesScenarioTests`, `IdorRegressionTests` trên Docker Desktop.
- **Regression Test cần chạy**: `FullEndToEndScenarioTests` (kiểm chứng trọn luồng 3 inspections → QA pass → invoice → pay → deliver → review → `GET /api/tickets/{id}` trả đủ `Invoice` & `Review`!) + Zero-Schema-Diff Gate.
- **Expected Result**: `Tickets` không còn bất kỳ dòng tham chiếu nào sang `Inspections`, `Billing`, `Reviews`; `TicketResponse` JSON giữ nguyên từng trường.
- **Rollback Strategy**: Hoàn tác commit `MIG-07`.
- **Acceptance Criteria**: Architecture Tests xanh cho `Inspections`, `Billing`, `Reviews`; `ApiRouteContractSnapshotTests` khớp 100%; Zero-Schema-Diff Gate rỗng.

---

### `MIG-08` – Bóc tách Các Module Vệ tinh Đợt 2 (`Quotes`, `Appointments`, `Warranty`)
- **Mục tiêu**: Giải phóng nốt các phụ thuộc trực tiếp vào `RepairTicket` từ `Quotes`, `Appointments` và `Warranty` (hợp nhất `Warranty` + `WarrantyPackage` theo `DEC-04`), xóa cặp vòng lặp Domain `RepairTicket ↔ Quote` và hoàn tất tách Controller (`DEC-10`).
- **Module liên quan**: `11. Quotes`, `13. Appointments`, `14. Warranty`.
- **Source Components bị ảnh hưởng**: `Quote*`, `Appointment*`, `TimeSlot*`, `Warranty*`, `WarrantyPackage*`, `TicketsController`, `PublicTrackingController`.
- **Dependencies**: `MIG-04`, `MIG-05`, `MIG-07`.
- **Các file/project dự kiến thay đổi**:
  - `Tickets.Contracts`: Bổ sung `ITicketWorkflowContract` (`SubmitQuoteAsync`, `ApproveQuoteAsync`, `RejectQuoteAsync`, `CreateTicketFromAppointmentAsync`).
  - **`Quotes`**: Chuyển `QuoteStatus`, `QuoteItemType`, `QuoteAccessGuard` về `Quotes`; xóa dead `RespondQuoteCommand`; gỡ navigation `RepairTicket.Quotes` & `Quote.RepairTicket` (đưa FK vào `CrossModuleForeignKeyConfiguration`); gọi `IServiceCatalogContract`, `IInventoryReadContract`, `ITicketWorkflowContract`; dùng `IQuotesDbContext`; công bố `IQuoteLookupContract` (cập nhật `Billing` & `Reviews` dùng contract này); chuyển endpoints báo giá từ `TicketsController` về `QuotesController`.
  - **`Appointments`**: Dùng `IAppointmentsDbContext`, nhận `CustomerCreatedIntegrationEvent`, chuyển `AppointmentNoShowWorker` gọi qua Application service, dùng `ITicketWorkflowContract` thay cho `IMediator.Send(CreateTicketCommand)`, công bố `IAppointmentBookingContract`.
  - **`Warranty`**: Gộp `Application/Modules/WarrantyPackage` vào `Modules/Warranty` (`DEC-04`); tự khởi tạo `Warranty` và lưu qua `IWarrantyDbContext` (xóa `RepairTicket.CreateWarranty` & `TrackNewWarranty`, giữ nguyên `Warranty.Void` theo `ISS-017`); gọi `IAppointmentBookingContract` thay cho `IMediator.Send(CreateAppointmentCommand)`; công bố `IWarrantyReadContract`; dời 3 endpoints bảo hành từ `TicketsController` về `WarrantyController`.
- **Các bước thực hiện**:
  1. Triển khai `ITicketWorkflowContract` tại `Tickets` và tách `Quotes` (kèm gỡ vòng lặp `RepairTicket ↔ Quote`).
  2. Cô lập `Appointments` và công bố `IAppointmentBookingContract`.
  3. Hợp nhất `Warranty` + `WarrantyPackage` và chuyển sang dùng `Tickets.Contracts` + `Appointments.Contracts`.
  4. Khóa `"Quotes"`, `"Appointments"`, `"Warranty"` vào `MigratedModules`.
- **Điều kiện tiên quyết**: Hoàn tất `MIG-07`.
- **Unit Test cần chạy**: `PublicQuoteActionsTests`, `CommandValidatorsTests`, `Phase0IssFixesTests` (`ISS-002` Re-quote, `ISS-010`, `ISS-013`), `ModularMonolithArchitectureTests`.
- **Integration Test cần chạy**: `QuoteRejectedScenarioTests` (+ thêm test E2E Re-quote), `AppointmentConcurrencyScenarioTests`, `WarrantyClaimScenarioTests`, `ApiRouteContractSnapshotTests` trên Docker Desktop.
- **Regression Test cần chạy**: `FullEndToEndScenarioTests` + Zero-Schema-Diff Gate.
- **Expected Result**: `RepairTicket` hoàn toàn thoát khỏi vai trò "God Aggregate"; `TicketsController` chỉ còn đúng endpoints thuần túy của `Tickets`.
- **Rollback Strategy**: Hoàn tác commit `MIG-08`.
- **Acceptance Criteria**: Architecture Tests xanh cho `Quotes`, `Appointments`, `Warranty`; kịch bản Re-quote, đặt lịch đồng thời và bảo hành tái sửa pass 100%; Zero-Schema-Diff Gate rỗng.

---

### `MIG-09` – Đóng gói Hoàn chỉnh Module Lõi `Tickets` & Xóa Toàn bộ Chu trình Domain Còn lại
- **Mục tiêu**: Khóa chặt ranh giới cho module trung tâm `9. Tickets` (nhận chính thức `UsePartCommand`, gỡ nốt các navigation xuyên module cuối cùng trên `RepairTicket` & `TicketPart`, chuyển sang `ITicketsDbContext`).
- **Module liên quan**: `9. Tickets` *(phối hợp dọn file chuyển tiếp `UsePart` ở `5. Inventory`)*.
- **Source Components bị ảnh hưởng**: Toàn bộ `Domain/Modules/Tickets`, `Application/Modules/Tickets`, `RepairTicketRepository`, `RepairStatusRepository`, `TicketCodeGenerator`.
- **Dependencies**: `MIG-07`, `MIG-08`.
- **Các file/project dự kiến thay đổi**:
  - `Backend.Domain/Modules/Tickets/`: Gỡ nốt navigation `RepairTicket.Customer`, `RepairTicket.Device`, `RepairTicket.Receptionist`, `RepairTicket.Technician`, `TicketPart.Part` (chuyển hết sang `CrossModuleForeignKeyConfiguration`). Chuyển `RepairStatusCodes`, `InvalidTicketOperationException`, `InvalidTicketTransitionException` về `Tickets` *(tuyệt đối giữ nguyên logic `RepairTicketStateMachine` / `ON_HOLD` / `TicketStatus.cs` theo `ISS-007`!)*.
  - `Backend.Application/Modules/Tickets/`: Nhận `UsePartCommand(Handler/Validator)` (gọi `IInventoryStockContract.ExportPartForTicketAsync`), hợp nhất 2 record `TicketImageResponse` trùng lặp, chuyển `GetTicketStatusHistoryQueryHandler.cs` từ `Commands/` về `Queries/`, chuyển `TicketAccessGuard`, `DeviceAlreadyHasActiveTicketException`, `DeviceOwnershipMismatchException` về `Tickets`, thay toàn bộ repositories ngoài bằng `Identity.Contracts`, `Customers.Contracts`, `Devices.Contracts`, `Catalog.Contracts`, `Diagnostics.Contracts`, `Inventory.Contracts`.
  - `Backend.Infrastructure/Modules/Tickets/`: Tạo `ITicketsDbContext`, dời `RepairTicketRepository` (loại bỏ hoàn toàn `.Include` xuyên module cũ!), `RepairStatusRepository`, `TicketCodeGenerator`, 5 Configurations và tạo `AddTicketsModule`.
- **Các bước thực hiện**:
  1. Dời `UsePartCommand` về `Tickets` và khóa nốt `"Inventory"` 100% vào `MigratedModules`.
  2. Gỡ các C# navigation xuyên module còn lại trên `RepairTicket`/`TicketPart`, cập nhật `TicketMapper` nhận dữ liệu làm giàu qua Batch Lookup Contracts (`Customers`, `Devices`, `Inventory`) và Inverted Ports (`Billing`, `Reviews`).
  3. Đóng gói `ITicketsDbContext` + `AddTicketsModule` và khóa `"Tickets"` vào `MigratedModules`.
- **Điều kiện tiên quyết**: Hoàn tất `MIG-07` và `MIG-08`.
- **Unit Test cần chạy**: `RepairTicketStateMachineRegressionTests`, `DomainEntityRulesTests`, `Phase0IssFixesTests`, `ModularMonolithArchitectureTests`.
- **Integration Test cần chạy**: `HappyPathScenarioTests`, `StateMachineEnforcementProofTests`, `InvalidStateTransitionScenarioTests`, `UsePartStockScenarioTests`, `IdorRegressionTests` trên Docker Desktop.
- **Regression Test cần chạy**: **`FullEndToEndScenarioTests`** + **Zero-Schema-Diff Gate**.
- **Expected Result**: **0 chu trình phụ thuộc** trong toàn bộ `Backend.Domain`; 16/18 modules đã đạt chuẩn Modular Monolith hoàn chỉnh.
- **Rollback Strategy**: Hoàn tác commit `MIG-09`.
- **Acceptance Criteria**: Architecture Tests xanh cho cả `Inventory` và `Tickets` (16/18 modules); `Backend.Domain` đạt 100% cô lập giữa toàn bộ 16 thư mục module; Zero-Schema-Diff Gate rỗng.

---

### `MIG-10` – Chuyển đổi Đồng bộ sang Post-Commit Notification Integration Events (`DEC-11`)
- **Mục tiêu**: Thay thế các lời gọi `INotificationContract` / `TicketNotificationHelper` tạm thời từ `Tickets`, `Quotes`, `Appointments`, `SLA` bằng cơ chế **Post-Commit Integration Events** thuần khiết, cắt bỏ hoàn toàn sự phụ thuộc của các module nghiệp vụ vào `Notifications` mà **vẫn giữ `Notifications` chỉ phụ thuộc duy nhất `Identity.Contracts` trên bảng DAG Allowlist**.
- **Module liên quan**: `6. Notifications`, `9. Tickets`, `11. Quotes`, `13. Appointments`, `16. SLA`.
- **Source Components bị ảnh hưởng**: Các handlers phát thông báo trong 4 modules trên, `TicketNotificationHelper`, `NotificationEventHandlers` trong `Notifications`.
- **Dependencies**: `MIG-09`.
- **Các file/project dự kiến thay đổi**:
  - `Contracts/Events/` của `Tickets` (4 events), `Quotes` (3 events), `Appointments` (4 events), `SLA` (1 event) — **các module nguồn tự phân giải sẵn `RecipientUserId` (thông qua `Customers.Contracts` mà chúng vốn đã được phép gọi trên DAG!) trước khi đưa Event vào `IPostCommitEventBuffer`**.
  - `Backend.Application/Modules/Notifications/EventHandlers/`: Cài đặt các `INotificationHandler<TEvent>` nhận trực tiếp `RecipientUserId` (hoặc `RoleName` qua `IUserLookupContract` của `Identity.Contracts`), lưu bảng `Notifications` và đẩy SignalR.
  - Xóa `TicketNotificationHelper.cs` và rút `"Notifications"` khỏi danh sách DAG Allowlist của `Tickets`, `Quotes`, `Appointments`, `SLA`.
- **Các bước thực hiện**:
  1. Định nghĩa các Post-Commit Integration Events (mang sẵn `Guid? CustomerUserId` / danh sách `RecipientUserIds`) tại `Contracts/Events/` của 4 modules nguồn và xếp vào `IPostCommitEventBuffer`.
  2. Đăng ký các Event Handlers bên trong `Notifications` (chỉ dùng `INotificationRepository` + `IUserLookupContract` + `INotificationPusher`).
  3. Gỡ bỏ `INotificationService` / `INotificationContract` / `TicketNotificationHelper` khỏi toàn bộ handlers của `Tickets`, `Quotes`, `Appointments`, `SLA` và siết chặt bảng DAG Allowlist trong Architecture Tests.
- **Điều kiện tiên quyết**: Hoàn tất `MIG-09`.
- **Unit Test cần chạy**: Unit Tests cho bộ `NotificationEventHandlers` + test xác nhận lỗi ở Notification không làm rollback nghiệp vụ chính + `ModularMonolithArchitectureTests`.
- **Integration Test cần chạy**: `SignalRRealtimeScenarioTests`, `AppointmentNotificationScenarioTests`, `NotificationOwnershipScenarioTests`, `SlaManagementScenarioTests` trên Docker Desktop.
- **Regression Test cần chạy**: `FullEndToEndScenarioTests`.
- **Expected Result**: `Tickets`, `Quotes`, `Appointments`, `SLA` hoàn toàn không còn biết tới `Notifications`, đồng thời `Notifications` giữ nguyên vị trí Tier 1 (chỉ phụ thuộc `Identity.Contracts`).
- **Rollback Strategy**: Hoàn tác commit `MIG-10`.
- **Acceptance Criteria**: Toàn bộ kịch bản realtime SignalR và lưu hộp thư thông báo pass 100%; Architecture Tests xác nhận 0 module nghiệp vụ nào còn `using ...Notifications.*`.

---

### `MIG-11` – Cô lập Module Tier 4 (`Reports`, `AIAdvisory`) & Tinh gọn Dứt điểm `Common/`
- **Mục tiêu**: Đóng gói 2 module lá cuối cùng (`17. Reports` và `18. AIAdvisory`), hoàn tất dọn sạch `Domain/Common`, `Application/Common` và `Infrastructure/DependencyInjection.cs`.
- **Module liên quan**: `17. Reports`, `18. AIAdvisory`, `Common`.
- **Source Components bị ảnh hưởng**: `ReportsQueryService`, `GetDashboardSummaryQueryHandler`, `AIServiceClient`, `AIConsultationClient`, `ServiceCatalogQueryService`, `AICircuitBreaker` *(bảo toàn `HalfOpen` theo `ISS-017`)*.
- **Dependencies**: `MIG-09`.
- **Các file/project dự kiến thay đổi**:
  - `Backend.Application/Modules/Reports/` & `Backend.Infrastructure/Modules/Reports/`: Chuyển `ReportsQueryService` dùng `IReadOnlyDbContext` (class thứ 3 cuối cùng trong whitelist `DEC-13`), thay `IMediator.Send(GetInventoryDashboardQuery)` bằng `IInventoryReadContract.GetDashboardStatsAsync()`, tạo `AddReportsModule`.
  - `Backend.Application/Modules/AIAdvisory/` & `Backend.Infrastructure/Modules/AIAdvisory/`: Chuyển toàn bộ `Infrastructure/AI/*` và `ServiceCatalogQueryService` vào `Modules/AIAdvisory/`, đổi `AIConsultationClient` từ đọc trực tiếp `AppDbContext` sang gọi Read Contracts của `Catalog`, `Inventory`, `Appointments`, `Warranty`, `Tickets`, `Customers`; tạo `AddAiAdvisoryModule`.
  - Xóa các thư mục/file rỗng còn sót lại ở `Application/Common/Authorization/` và `Infrastructure/Persistence/Repositories/`.
- **Các bước thực hiện**:
  1. Cô lập `Reports` và `AIAdvisory` kèm `AddReportsModule` / `AddAiAdvisoryModule` trong `Program.cs`.
  2. Kiểm tra `Domain/Common` chỉ còn đúng 4 thành phần và `Application/Common` chỉ còn đúng 8 thành phần như thiết kế.
  3. Đưa `"Reports"` và `"AIAdvisory"` vào `MigratedModules` (đạt **18/18 modules**!).
- **Điều kiện tiên quyết**: Hoàn tất `MIG-09`.
- **Unit Test cần chạy**: Toàn bộ 11 files test AI (`GetAIAdvice*`, `GetConsultation*`, `AICircuitBreakerTests`, `AISecurityAndResilienceTests`...) + `ModularMonolithArchitectureTests`.
- **Integration Test cần chạy**: `AIAdvisoryWithRealServiceTests`, `RoleAuthorizationMatrixTests` (`Reports`), `ApiRouteContractSnapshotTests` trên Docker Desktop.
- **Regression Test cần chạy**: `FullEndToEndScenarioTests`.
- **Expected Result**: Cả 18/18 modules đều nằm gọn trong cấu trúc lát cắt chuẩn và tự đăng ký DI qua `Add<Module>Module`.
- **Rollback Strategy**: Hoàn tác commit `MIG-11`.
- **Acceptance Criteria**: Toàn bộ 11 suites Unit Tests của AI và báo cáo doanh thu/lợi nhuận pass 100%; `Common/` không còn chứa bất kỳ interface hay exception đặc thù nghiệp vụ nào.

---

### `MIG-12` – Khóa Chặt Toàn cục Architecture Tests & Nghiệm thu Hồi quy Toàn Hệ thống
- **Mục tiêu**: Chuyển `ModularMonolithArchitectureTests` sang chế độ kiểm soát toàn cục (100% assemblies, xóa danh sách loại trừ tạm thời), kiểm chứng hành vi `ISS-012` (chỉ quan sát báo cáo) và ký nghiệm thu toàn bộ hệ thống Modular Monolith.
- **Module liên quan**: Toàn bộ 18 Business Modules + `Shared` + `API` + Test Suites.
- **Source Components bị ảnh hưởng**: `tests/Backend.UnitTests/Architecture/*`, `tests/Backend.IntegrationTests/*`.
- **Dependencies**: `MIG-10`, `MIG-11`.
- **Các file/project dự kiến thay đổi**:
  - `tests/Backend.UnitTests/Architecture/ModularMonolithArchitectureTests.cs` (bật kiểm tra cứng trên mọi namespace `Modules.*`, kiểm tra `AppDbContext` `internal sealed`, kiểm tra whitelist đúng 3 class cho `IReadOnlyDbContext`).
  - `tests/Backend.IntegrationTests/Api/RateLimitingObservationTests.cs` (ghi nhận kết quả thực tế HTTP 429 cho `ISS-012` mà không tự ý sửa `Program.cs`).
- **Các bước thực hiện**:
  1. Bật toàn bộ các luật kiểm tra kiến trúc không ngoại lệ trên 18 modules.
  2. Thực hiện kiểm tra **Zero-Schema-Diff Gate** lần cuối đối với `AppDbContextModelSnapshot`.
  3. Thực thi toàn bộ Unit Tests + Architecture Tests và toàn bộ Integration Tests trên Docker Desktop.
- **Điều kiện tiên quyết**: Hoàn tất `MIG-10` và `MIG-11`.
- **Unit Test cần chạy**: 100% `Backend.UnitTests` (Domain + Application + AI + Architecture Tests).
- **Integration Test cần chạy**: 100% `Backend.IntegrationTests` (OpenAPI Route Snapshot + Concurrency Suites + Security/IDOR + SignalR + E2E) trên Docker Desktop.
- **Regression Test cần chạy**: Trọn bộ E2E 17 bước `FullEndToEndScenarioTests` và kiểm tra khởi động sạch `Backend.API` với User Secrets.
- **Expected Result**: Hệ thống đạt kiến trúc Modular Monolith hoàn chỉnh, 0 lỗi build, 0 thay đổi schema DB ngoài ý muốn, 0 thay đổi API contract, 100% bài test xanh.
- **Rollback Strategy**: Hoàn tác từng bước theo lịch sử Git nếu phát hiện sai lệch.
- **Acceptance Criteria**: Pass 100% cổng kiểm chứng 4 bước (4-Stage Verification Gate); sẵn sàng bàn giao kết thúc dự án refactoring.
