# TESTING OVERVIEW – REPAIRSHOP BACKEND

> **Tài liệu Phase 0 – Architecture Discovery**  
> **Mục đích**: Mô tả cấu trúc hệ thống kiểm thử tự động (`Backend.UnitTests` và `Backend.IntegrationTests`), chiến lược mock/container DB, độ phủ hiện tại và các khoảng trống kiểm thử quan trọng.

---

## 1. Tổ chức các Project Kiểm thử

Solution [RepairShop.slnx](file:///c:/N/university/ThucTapTotNghiep/RepairShop/RepairShop.slnx) gồm 2 project test đều chạy trên `net10.0` và `xunit 2.9.3`:

| Project | Số lượng file `.cs` | Thư viện chính | Phạm vi tham chiếu |
|---|---|---|---|
| `tests/Backend.UnitTests` | **19 files** (68 `[Fact]`/`[Theory]` methods) | `xunit 2.9.3`, `Moq 4.20.72`, `coverlet.collector 6.0.4` | Tham chiếu `Backend.Application`, `Backend.Domain`, `Backend.Infrastructure` |
| `tests/Backend.IntegrationTests` | **24 files** (18 lớp kịch bản + `WorkflowHelpers` + 5 file hạ tầng) | `xunit 2.9.3`, `FluentAssertions 8.10.0`, `Microsoft.AspNetCore.Mvc.Testing 10.0.11`, `Testcontainers.PostgreSql 4.14.0`, `Microsoft.AspNetCore.SignalR.Client 10.0.12` *(cùng `SignalR.Common 11.0.0-rc.3.26522.148`)* | Tham chiếu cả 4 project Backend chính (`API`, `Infrastructure`, `Application`, `Domain`) |

- **Architecture Tests (`NetArchTest` / `ArchUnitNET`)**: **`Not Found`**. Hiện chưa có bất kỳ kiểm thử tự động nào kiểm soát ranh giới phụ thuộc giữa các tầng hoặc các module.

---

## 2. Chi tiết Unit Testing (`tests/Backend.UnitTests/`)

**Verified Fact**: 19 file unit test chia thành 3 nhóm rõ rệt:

1. **Domain (3 files)**:
   - `Domain/DomainEntityRulesTests.cs`: Kiểm tra quy tắc của `User`, `RefreshToken`, `Part`, `Inventory` (import, adjustment, auto-export, `InsufficientStockException`), `Quote`, vòng đời đầy đủ `RepairTicket`, `Invoice`, `Warranty`, `WarrantyPackage`, `Review`.
   - `Domain/SLA/SlaLifecycleTests.cs`: `SLAPolicy` và `TicketSLA` (`RefreshStatus`, idempotent `MarkOverdue`, `ReleaseOverdueNotification`, `Complete`).
   - `Domain/Tickets/RepairTicketStateMachineRegressionTests.cs`: Phủ 13 chuyển đổi hợp lệ, 14 chuyển đổi không hợp lệ và tính terminal của `DELIVERED` / `CLOSED_REJECTED`.
2. **Application (8 files)**:
   - `CatalogAndReviewTests.cs`: `BrandHandlers`, `DeviceModelHandlers`, `CreateServiceCommandHandler`, `UpdateServiceCommandHandler`, `ImageFileValidator` (kiểm tra file `.exe`, magic bytes giả mạo, double extension `.php.jpg`, > 5MB), `GetReviewsQueryHandler`, `GetServicesQueryHandler`.
   - `Handlers/CoreModuleHandlersTests.cs`: `LoginCommandHandler`, `RegisterCommandHandler` (bao gồm auto-link walk-in customer), `CreateInvoiceCommandHandler`, `MarkInvoicePaidCommandHandler`, `SaveInspectionCommandHandler`.
   - `Identity/UpdateMyProfileCommandHandlerTests.cs`, `Quotes/PublicQuoteActionsTests.cs`, `AIAdvisory/GetAIAdviceCommandHandlerTests.cs`, `AIAdvisory/GetConsultationCommandHandlerTests.cs`.
   - `Validators/CommandValidatorsTests.cs` & `GetConsultationCommandValidatorTests.cs`: Kiểm tra FluentValidation cho 13 validator *(lưu ý `CommandValidatorsTests` khẳng định `"Smartwatch"` bị từ chối ở `CreatePartCommandValidator` trong khi được chấp nhận ở `GetConsultationCommandValidator`)*.
3. **Infrastructure (8 files — 100% tập trung vào `AI/*`)**:
   - `AICircuitBreakerTests.cs` (dùng reflection chỉnh `_openedAt` để test `HalfOpen`), `AIConsultationClientTests.cs`, `AIPriceRangeValidatorTests.cs`, `AISecurityAndResilienceTests.cs` (kiểm tra lọc mã bảo hành/phiếu ảo, tách biệt `GUEST`/`CUSTOMER`, kèm `TrackWarrantyByCodeQueryHandler`), `AIServiceClientErrorHandlingTests.cs`, `AIServiceClientTests.cs`, `AIServiceClientTimeoutTests.cs` (test timeout thực tế 1s/6s), `AITestScenariosTests.cs`.
   - Sử dụng custom `HttpMessageHandler` stubs (`FakeHttpMessageHandler`, `StubHttpMessageHandler`, `DelayedHttpMessageHandler`, `ThrowingHttpMessageHandler`).

---

## 3. Chi tiết Integration Testing (`tests/Backend.IntegrationTests/`)

### 3.1 Kiến trúc Test Harness ([CustomWebApplicationFactory.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/tests/Backend.IntegrationTests/CustomWebApplicationFactory.cs))
- Khởi tạo container **`postgres:16-alpine`** thật thông qua `Testcontainers.PostgreSql` (yêu cầu Docker khi chạy test).
- Tất cả 18 lớp test dùng `[Collection(nameof(IntegrationTestCollection))]` nên **chia sẻ chung 1 instance PostgreSQL container và chạy tuần tự** trên cùng dữ liệu tích lũy (seed qua `TestUserSeeder` và các API call).
- Chỉ ghi đè **2 dịch vụ** trong `ConfigureWebHost`:
  1. `DbContextOptions<AppDbContext>` trỏ vào connection string của Testcontainer.
  2. `IFileStorageService` thay bằng `FakeFileStorageService` (trả URL giả `https://fake-storage.test/...`).
- **Điểm lưu ý quan trọng**:
  - `Program.cs` chạy `MigrateAsync()` và `SeedAsync()` thật trên container DB (riêng `ReviewSampleSeeder` bỏ qua nếu tên DB là `repairshop_test`).
  - `SlaMonitoringWorker` và `AppointmentNoShowWorker` vẫn chạy ngầm trong test host.
  - `IAIService` và `IAIConsultationService` **không** được mock/thay thế.

### 3.2 Các Kịch bản Kiểm thử Tích hợp Đã Xác minh (18 lớp)
- **End-to-End & Happy Path**: `FullEndToEndScenarioTests` (17 bước xuyên suốt từ `/api/auth/register` → ticket → chẩn đoán → quote → duyệt → linh kiện → 3 inspections → QA pass → invoice → pay → deliver → warranty → review → public tracking), `HappyPathScenarioTests` (kèm upload ảnh multipart và xác minh 8 bước `status-history`).
- **State Machine & Rework / Reject**: `StateMachineEnforcementProofTests`, `InvalidStateTransitionScenarioTests`, `QaFailedScenarioTests` (`IN_REPAIR` ↔ `QA_TESTING`), `QuoteRejectedScenarioTests`.
- **Concurrency & Locking**: `AppointmentConcurrencyScenarioTests` bắn đồng thời 5 request `POST /api/appointments` vào slot `MaxCapacity = 2` bằng `Task.WhenAll`, chứng minh `pg_advisory_xact_lock` cho đúng 2 `201 Created` và 3 `409 Conflict` (`SLOT_FULL`).
- **Security, IDOR & Role Matrix**: `IdorRegressionTests`, `UnauthorizedAccessScenarioTests`, `NotificationOwnershipScenarioTests`, `RoleAuthorizationMatrixTests` (kiểm chứng `401`/`403` cho tất cả vai trò và quyền sở hữu).
- **SignalR Realtime**: `SignalRRealtimeScenarioTests` mở kết nối `HubConnection` thật qua `CreateWebSocketClient()` tới `/hubs/notifications?access_token=...` và xác minh nhận sự kiện `ReceiveNotification` khi gán kỹ thuật viên.
- **Inventory, Warranty, SLA & Extended Modules**: `UsePartStockScenarioTests`, `WarrantyClaimScenarioTests` (dùng SQL trực tiếp sửa `EndDate` để test bảo hành hết hạn), `AppointmentNotificationScenarioTests`, `SlaManagementScenarioTests`, `ExtendedModulesScenarioTests`.
- **AI Advisory Integration**: `AIAdvisoryWithRealServiceTests` gọi thật `POST /api/ai/advice` (không skip, không mock), nhưng chỉ assert `StatusCode == 200 OK` (nên vẫn pass dù FastAPI đang tắt vì client fallback trả `200 OK` với `aiAvailable = false`).

---

## 4. Khoảng trống Kiểm thử Quan trọng (Testing Gaps)

1. **Không có Architecture Tests**: Không có bài test nào ngăn handler/repository vi phạm ranh giới giữa các module khi refactor.
2. **Thiếu test cho các đường dẫn bị lỗi hoặc bỏ ngỏ**:
   - Không có test nào gọi `PUT /api/customers/{id}` — dẫn đến lỗi **thiếu `UpdateCustomerCommandHandler`** không bị phát hiện bởi test suite.
   - Không có test tích hợp cho kịch bản **tạo báo giá lại (Re-quote)** (`CreateQuoteCommand` lần 2 sau `QuoteRejected`) — nên lỗi gọi `TrackNewStatusHistory` vô điều kiện trong `CreateQuoteCommandHandler` chưa từng bị bắt.
3. **Thiếu Unit Test cho tầng Infrastructure & đa số Handlers**: Toàn bộ 23 Repositories, `ReportsQueryService`, `SlaQueryService`, `ServiceCatalogQueryService`, `NotificationService`, `CloudinaryFileStorageService`, `RefreshTokenService`, 2 Workers (`AppointmentNoShowWorker`, `SlaMonitoringWorker`) và hầu hết command handlers của `Appointments`, `Tickets`, `Inventory`, `Customers`, `Devices`, `SLA`, `Warranty`, `Users` chưa có unit test cô lập.
4. **Endpoints chưa có Integration Test chuyên biệt**: `POST /api/ai/consult` (chỉ có unit test), `ArticlesController`, `DiagnosisSymptomsController`, `BrandsController`, `DeviceModelsController`.

### Bảng Bằng chứng Kiểm thử (Evidence Table)

| Finding | Evidence | Relationship | Impact | Confidence |
|---|---|---|---|---|
| Integration test dùng PostgreSQL thật qua Testcontainers | [CustomWebApplicationFactory.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/tests/Backend.IntegrationTests/CustomWebApplicationFactory.cs), [AppointmentConcurrencyScenarioTests.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/tests/Backend.IntegrationTests/Scenarios/AppointmentConcurrencyScenarioTests.cs) | Kiểm chứng trực tiếp các tính năng đặc thù PostgreSQL (`xmin`, `pg_advisory_xact_lock`, migration, seed) | Có bộ hồi quy End-to-End rất mạnh làm lưới an toàn khi tái cấu trúc | High |
| Không có Architecture Test & thiếu test cho `UpdateCustomer` / Re-quote | [Backend.UnitTests.csproj](file:///c:/N/university/ThucTapTotNghiep/RepairShop/tests/Backend.UnitTests/Backend.UnitTests.csproj), [QuoteRejectedScenarioTests.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/tests/Backend.IntegrationTests/Scenarios/QuoteRejectedScenarioTests.cs) | `QuoteRejectedScenarioTests` chỉ dừng ở bước reject quote chứ chưa tạo lại quote mới | Cần bổ sung architecture test và regression test trước/trong các pha refactor | High |
