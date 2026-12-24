# PHASE 1 – DECISION BASELINE

> **Bước thực hiện**: CHECKLIST 0 – Context Consolidation  
> **Trạng thái**: Approved (Đã được người dùng xác nhận thông qua)  
> **Nguồn đầu vào**:
> - Quyết định phê duyệt ưu tiên cao nhất: [UNRESOLVED_QUESTIONS_DECISIONS.md](../report/UNRESOLVED_QUESTIONS_DECISIONS.md), [Decision_to_approve_phase_0.md](../discovery/Decision_to_approve_phase_0.md), [ISS_EXECUTION_REPORT.md](../report/ISS_EXECUTION_REPORT.md)
> - Bộ tài liệu khảo sát Phase 0 (14 tài liệu kỹ thuật trong `backend/docs/architecture/discovery/`): [PHASE_0_DISCOVERY_REPORT.md](../discovery/PHASE_0_DISCOVERY_REPORT.md), [SYSTEM_OVERVIEW.md](../discovery/SYSTEM_OVERVIEW.md), [CURRENT_ARCHITECTURE.md](../discovery/CURRENT_ARCHITECTURE.md), [MODULE_CATALOG.md](../discovery/MODULE_CATALOG.md), [DEPENDENCY_MAP.md](../discovery/DEPENDENCY_MAP.md), [DATABASE_MAP.md](../discovery/DATABASE_MAP.md), [REQUEST_FLOW.md](../discovery/REQUEST_FLOW.md), [CQRS_CONVENTIONS.md](../discovery/CQRS_CONVENTIONS.md), [INTEGRATION_MAP.md](../discovery/INTEGRATION_MAP.md), [TESTING_OVERVIEW.md](../discovery/TESTING_OVERVIEW.md), [TECHNICAL_CONSTRAINTS.md](../discovery/TECHNICAL_CONSTRAINTS.md), [KNOWN_ISSUES.md](../discovery/KNOWN_ISSUES.md), [DISCOVERY_GLOSSARY.md](../discovery/DISCOVERY_GLOSSARY.md), [DISCOVERY_COVERAGE.md](../discovery/DISCOVERY_COVERAGE.md).

---

## Quy ước Phân loại Thông tin

Mọi nhận định trong tài liệu này và xuyên suốt Phase 1 tuân thủ nghiêm ngặt 3 nhãn phân loại:

| Nhãn | Ý nghĩa | Quy tắc xử lý |
|---|---|---|
| **Approved Decision** | Quyết định chiến lược hoặc quyết định kỹ thuật đã được người dùng phê duyệt chính thức. | Bắt buộc tuân thủ; không tự ý mở lại trừ khi phát hiện rủi ro nghiêm trọng có bằng chứng. |
| **Discovery Finding** | Sự thật kỹ thuật đã xác minh từ mã nguồn (Phase 0 Discovery + trạng thái sau đợt thực thi ISS Phase 0). | Dùng làm căn cứ thực tế khi đánh giá và thiết kế; không suy diễn từ tên thư mục. |
| **Unresolved Decision / Architecture Proposal** | Câu hỏi kiến trúc chưa được chốt chi tiết hoặc phương án đề xuất cho các bước tiếp theo của Phase 1. | Phải đánh dấu tường minh và trình người dùng xác nhận; tuyệt đối không coi là quyết định đã duyệt. |

---

## 1. Approved Decisions (Các Quyết định Kiến trúc Đã Phê duyệt)

### 1.1. Danh mục Toàn bộ Quyết định Đã Chốt

#### A. Nhóm Nguyên tắc Chiến lược (Strategic Principles `STR-01` .. `STR-10`)
- **`STR-01`**: Kiến trúc mục tiêu là **Modular Monolith** với **Clean Architecture** áp dụng độc lập bên trong từng business module (mỗi module sở hữu trách nhiệm `Domain`, `Application`, `Infrastructure` của mình).
- **`STR-02`**: Bảo toàn mô hình **CQRS** và thư viện **MediatR** (`14.2.0`).
- **`STR-03`**: Duy trì quy tắc phụ thuộc một chiều của Clean Architecture bên trong từng module (`Domain` không phụ thuộc `Application`/`Infrastructure`; `Application` không phụ thuộc implementation của `Infrastructure`).
- **`STR-04`**: Các module phải tối thiểu hóa phụ thuộc trực tiếp vào cài đặt nội bộ (internal Entities, Repositories, Handlers, Services) của module khác.
- **`STR-05`**: `Shared` / `Building Blocks` chỉ được chứa các thành phần kỹ thuật thực sự dùng chung, không trở thành nơi chứa nghiệp vụ tùy tiện.
- **`STR-06`**: Bảo toàn cơ sở dữ liệu **PostgreSQL** và schema hiện hữu (không tự ý thay đổi schema hay tách distributed database).
- **`STR-07`**: Giữ nguyên stack công nghệ, thư viện và quy ước kỹ thuật hiện có (`.NET 10`, EF Core, Npgsql, FluentValidation, Serilog, CloudinaryDotNet, BCrypt, JWT, SignalR, xUnit, Testcontainers — không thêm Kafka/RabbitMQ/Kubernetes/API Gateway/Distributed Saga).
- **`STR-08`**: Giữ nguyên toàn bộ logic nghiệp vụ và hành vi hệ thống đang hoạt động.
- **`STR-09`**: Bảo toàn tính tương thích của toàn bộ hợp đồng API (REST URLs, HTTP verbs, DTO JSON contracts, `ApiErrorResponse`, Cookie auth, SignalR hub contract).
- **`STR-10`**: Chuyển đổi kiến trúc theo lộ trình **tăng dần từng bước (Incremental Refactoring)**, tuyệt đối không viết lại toàn bộ (no big-bang rewrite).

#### B. Nhóm Quyết định Phê duyệt từ `UNRESOLVED_QUESTIONS_DECISIONS.md` (`DEC-01` .. `DEC-05`)
- **`DEC-01` (Tách `Content` và `Catalog`)**: Đồng ý tách danh mục dịch vụ sửa chữa (`Service`) ra khỏi module `Content`; giữ `Article` (bài viết CMS) trong module `Content` và hình thành module `Catalog`.
- **`DEC-02` (Tách `Diagnostics` và `Inspections`)**: Đồng ý tách `Diagnostics` (`DiagnosisSymptom`) và `Inspections` (`InspectionTemplate`, `InspectionResult`, `InspectionItemResult`) thành các thành phần/ranh giới riêng biệt thay vì gộp chung một khối.
- **`DEC-03` (Hợp nhất `Identity` + `Users` và di chuyển `OtpGenerator`)**: Đồng ý gộp `Identity` và `Users` thành một module `Identity` thống nhất; di chuyển `IOtpGenerator` / `OtpGenerator` ra khỏi `Auth`/`Identity`.
- **`DEC-04` (Hợp nhất `Warranty` + `WarrantyPackage`)**: Đồng ý hợp nhất `Application/Modules/WarrantyPackage` (cùng hạ tầng/API liên quan) vào chung module `Warranty`, đồng bộ với `Domain/Modules/Warranty`.
- **`DEC-05` (Chiến lược Cô lập Module & Thực thi Từng phần)**:
  - Tổ chức ranh giới module bằng **Namespace + Folder Boundaries + Architecture Tests** thay vì tách thành hàng loạt project `.csproj` nhỏ cho từng module ngay lập tức.
  - Khi chuyển sang thực thi Modular Monolith ở Phase 2+, bắt buộc **làm từng phần / từng module một** (không làm đồng loạt toàn bộ codebase), đảm bảo hệ thống biên dịch sạch và pass kiểm thử sau mỗi bước.
- **`DEC-06` (Phê duyệt tại Checklist 2 – Giải quyết `UNR-001a`)**: Chốt **Phương án A** — Giữ `Brand` và `DeviceModel` trong module **`Devices`** (cùng với `Device`).
- **`DEC-07` (Phê duyệt tại Checklist 2 – Giải quyết `UNR-001b`)**: Chốt **Phương án A** — Giữ **`Diagnostics`** (`DiagnosisSymptom`) là module độc lập cấp 1, tách biệt rõ với cả `Inspections` và `Catalog`.
- **`DEC-08` (Phê duyệt tại Checklist 2 – Giải quyết `UNR-002`)**: Chốt **Phương án A** — Chuyển `IOtpGenerator` / `OtpGenerator` vào nội bộ module **`Appointments`** (không đưa vào `Shared`).
- **`DEC-09` (Phê duyệt tại Checklist 3 – Giải quyết `UNR-003`)**: Chốt **Phương án A** — Giữ nguyên **5 project `.csproj` hiện hữu** (`Shared`, `Domain`, `Application`, `Infrastructure`, `API`) và tổ chức đồng bộ cây thư mục + namespace `Modules/<ModuleName>/` xuyên suốt các tầng.
- **`DEC-10` (Phê duyệt tại Checklist 3 – Giải quyết `UNR-006`)**: Chốt **Phương án A** — Tách các endpoints không thuộc `Tickets` khỏi `TicketsController` về đúng Controller của module sở hữu bằng route template giữ nguyên 100% URL gốc (`~/api/...`).
- **`DEC-11` (Phê duyệt tại Checklist 4 – Giải quyết `UNR-005` / `CNF-002`)**: Chốt **Phương án A** — Sử dụng **Two-Phase In-Process Event Dispatcher** (Pre-commit trong cùng DB transaction cho `SLA`/liên kết SĐT; Post-commit trong bộ nhớ ngay sau commit cho `Notifications`), không tạo thêm bảng `OutboxMessages` để bảo toàn 100% schema PostgreSQL.
- **`DEC-12` (Phê duyệt tại Checklist 5 – Giải quyết `UNR-004`)**: Chốt **Phương án A** — Giữ **1 lớp `internal sealed AppDbContext` vật lý** ở lõi để bảo toàn 32 migrations, snapshot và `IUnitOfWork`, đồng thời cô lập quyền ghi/đọc từng module qua **16 giao diện hẹp `I<Module>DbContext`** + Architecture Tests.
- **`DEC-13` (Phê duyệt tại Checklist 5 – Giải quyết `UNR-007`)**: Chốt **Phương án A (Hybrid)** — Toàn bộ 15 modules vận hành + `AIAdvisory` đọc qua Batch `*.Contracts` & Inverted Ports; chỉ cấp quyền `IReadOnlyDbContext` (`AsNoTracking`, 0 hàm ghi) theo whitelist cho 3 bộ truy vấn đa bảng nặng (`ReportsQueryService`, `SlaQueryService`, `ReviewQueryService`).
- **`DEC-14` (Phê duyệt tại Checklist 6 – Giải quyết `UNR-008`)**: Chốt **Phương án A** — Cài đặt bộ **Architecture Tests thuần `System.Reflection` + IL Metadata** ngay trong `Backend.UnitTests` (không cài thêm bất kỳ gói NuGet mới nào, tuân thủ 100% `STR-07`).

#### C. Nhóm Quyết định Xử lý Vấn đề Hiện hữu & Môi trường Kiểm thử (`ISS-*` & `OPS-*`)
- **`DEC-ISS-DONE` (`ISS-001`..`006`, `008`..`011`, `013`..`016`)**: Đã được phê duyệt và thực thi ổn định hóa ở cuối Phase 0 (xem mục 2.2), bao gồm: chuẩn hóa 100% file `namespace RepairShop.*` (`ISS-004`), chuyển secrets sang User Secrets (`ISS-003`), đưa lệnh gửi notification ra sau commit kèm định hướng dùng Event ở Modular Monolith (`ISS-005`), xóa `IAuthService` dead code (`ISS-008`), và tạo migration gỡ bảng `InspectionTemplates` không sử dụng (`ISS-015`).
- **`DEC-ISS-HOLD` (`ISS-007`, `ISS-012`, `ISS-017`)**: Đã chốt **giữ nguyên hiện trạng mã nguồn, không tự ý sửa đổi**:
  - `ISS-007`: Không can thiệp logic `ON_HOLD` / `RepairTicketStateMachine` / `TicketStatus.cs` vì người dùng sẽ chủ động cập nhật tính năng này.
  - `ISS-012`: Giữ nguyên vị trí `app.UseRateLimiter()` trong `Program.cs` và bộ đếm SĐT trong `AppointmentsController` (chỉ lưu ý trong thiết kế/kiểm thử).
  - `ISS-017`: Giữ nguyên `AICircuitBreaker.HalfOpen` và `Warranty.Void(reason)`.
- **`DEC-OPS-DOCKER` (Standard Docker Desktop — Đã cập nhật khi mở Phase 2)**: Chuyển sang sử dụng **Docker Desktop mặc định** (`docker ...`, không sử dụng Docker context `kiri` nữa) cho mọi thao tác kiểm tra container và chạy Integration Tests với `Testcontainers.PostgreSql`.

---

### 1.2. Phân loại Quyết định Đã Chốt theo 10 Nhóm Kiến trúc

| Nhóm Kiến trúc | Quyết định Đã Chốt (`Approved Decision`) | Mức ảnh hưởng tới Target Architecture | Những điểm còn để ngỏ (`Unresolved`) |
|---|---|---|---|
| **1. Module Boundary** | `DEC-01` (tách `Content` vs `Catalog`), `DEC-02` (tách `Diagnostics` và `Inspections`), `DEC-03` (gộp `Identity` + `Users`, tách `OtpGenerator` khỏi `Identity`), `DEC-04` (gộp `Warranty` + `WarrantyPackage`). | Định hình lại danh sách module mục tiêu từ 20 thư mục `Application/Modules` rời rạc về bộ Bounded Contexts chuẩn. | `UNR-001` (vị trí `Brand`/`DeviceModel`, cấp độ module của `Diagnostics`/`Inspections`), `UNR-002` (`OtpGenerator` ở `Shared` hay `Appointments`). |
| **2. Layer Architecture** | `STR-01`, `STR-03`: Mỗi module sở hữu `Domain`, `Application`, `Infrastructure` riêng theo Clean Architecture; giữ nguyên tầng `API` mỏng. | Bắt buộc phân tách lại `Common/Interfaces` (40 interfaces) và `Persistence/Repositories` (28 files) về đúng module sở hữu. | `UNR-003` (giữ 5 `.csproj` phân tầng hay gom folder theo module), `UNR-006` (cách tổ chức aggregated controllers như `TicketsController`). |
| **3. Dependency Rules** | `STR-03`, `STR-04`, `DEC-05`: Cấm phụ thuộc ngược tầng; cấm module A truy cập trực tiếp implementation nội bộ của module B; kiểm soát bằng Namespace + Folder Boundaries + Architecture Tests (`ISS-004` đã dọn sạch `global::`). | Là nền tảng để định nghĩa ma trận Allowed/Forbidden Dependencies ở Checklist 3 và bộ Architecture Tests ở Checklist 6. | Quy tắc chi tiết cho `Contracts` namespace/folder giữa các module (sẽ thiết kế ở Checklist 3). |
| **4. Database & Persistence** | `STR-06`: Giữ nguyên PostgreSQL duy nhất, giữ nguyên schema hiện hữu (31 bảng active sau `ISS-015`), bảo toàn `xmin`, `pg_advisory_xact_lock`, Npgsql `ExecutionStrategy` và seed data. | Loại bỏ phương án tách database vật lý theo module; yêu cầu thiết kế quyền sở hữu bảng (Table Ownership) trên cùng PostgreSQL DB. | `UNR-004` (1 `AppDbContext` dùng chung có ranh giới logic hay nhiều `ModuleDbContext`), xử lý FK/Cascade xuyên module và soft-delete filter. |
| **5. Inter-module Communication** | `STR-02`, `STR-04`, `STR-07`: Giao tiếp in-process đồng bộ hoặc qua event nội bộ; không dùng message broker phân tán (Kafka/RabbitMQ) hay HTTP nội bộ. | Bắt buộc thay thế việc một Handler inject 4–5 Repository của module khác và gọi `internal` constructor xuyên module. | `UNR-005` (chọn Public Contracts / MediatR Contracts vs Events cho từng cặp tương tác), `UNR-007` (cơ chế đọc tổng hợp cho `Reports`, `AIAdvisory`, `SLA`). |
| **6. Domain Events** | Ghi chú được duyệt ở `ISS-005`: Sau khi đã đưa notification ra ngoài commit tạm thời, thiết kế Modular Monolith cần dùng cơ chế Event để tách rời module nghiệp vụ khỏi `Notifications`. | Định hướng gỡ bỏ phụ thuộc trực tiếp vào `INotificationService` và hook ngầm `SynchronizeTicketSlaLifecycleAsync` trong `AppDbContext`. | `UNR-005` / `CNF-002` (dùng In-process Domain/Integration Events qua MediatR hay Transactional Outbox cần bảng DB mới). |
| **7. Shared Kernel / Building Blocks** | `STR-05`: Chỉ chứa thành phần kỹ thuật thực sự dùng chung; không chứa logic nghiệp vụ đặc thù của từng module. | Các hằng số/enum/exception đặt nhầm ở `Domain/Common` và `TicketAccessGuard`/`QuoteAccessGuard` ở `Application/Common` phải trả về đúng module. | `UNR-002` (`IOtpGenerator`), danh sách chính xác các kiểu được giữ trong Shared Kernel (`BaseEntity`, `DeviceType`, `Roles`, `ICurrentUserService`, `IUnitOfWork`...). |
| **8. Dependency Injection** | `STR-07`, `ISS-003` (User Secrets + chỉ bật EF sensitive logging khi `IsDevelopment()`), `ISS-008` (đã gỡ `IAuthService` thừa). | Thay thế 1 file `Infrastructure/DependencyInjection.cs` đăng ký tập trung mọi thứ bằng cơ chế đăng ký theo từng module (`Add<Module>Module`) vào Composition Root `Program.cs`. | Giao ước chuẩn cho Module Registration extension methods (sẽ thiết kế ở Checklist 3). |
| **9. Testing Strategy** | `DEC-05` (bắt buộc có Architecture Tests), `DEC-OPS-DOCKER` (dùng Docker Desktop mặc định), giữ `xUnit` + `Moq` + `Testcontainers.PostgreSql`. | Mở rộng từ 2 project test hiện tại sang bộ kiểm thử có Architecture Tests bảo vệ ranh giới module sau từng bước di chuyển. | Thư viện Architecture Test cụ thể (`NetArchTest.Rules` vs `ArchUnitNET` — cần lưu ý `STR-07` nếu phải xin phép thêm NuGet test package). |
| **10. Migration Strategy** | `STR-10`, `DEC-05`, `DEC-ISS-HOLD`: Chuyển đổi **từng phần / từng module một**, không big-bang; bảo toàn hành vi & API ở mọi bước; không đụng vùng `ISS-007`, `ISS-012`, `ISS-017`. | Quyết định trực tiếp thứ tự phân rã từ các module lá ít phụ thuộc đến cụm lõi `Tickets` ở Checklist 7. | Thứ tự lát cắt migration chi tiết và tiêu chí nghiệm thu từng bước (sẽ thiết kế ở Checklist 7). |

---

## 2. Discovery Findings (Tổng hợp Phát hiện Kiến trúc Hiện tại & Đối chiếu Sau Ổn định hóa)

### 2.1. Bảng Đối chiếu Trạng thái Pre-ISS (Tài liệu Discovery gốc) vs Post-ISS (Hiện trạng Thực tế Đầu Phase 1)

Do đợt thực thi `Decision_to_approve_phase_0.md` diễn ra ngay sau khi xuất bản bộ tài liệu `discovery/*.md`, Phase 1 ghi nhận chính xác sự thay đổi trạng thái sau đây để tránh dùng số liệu cũ:

| Hạng mục | Trạng thái trong `discovery/*.md` (Trước khi sửa ISS) | Trạng thái Hiện tại Đầu Phase 1 (Sau `ISS_EXECUTION_REPORT.md`) | Ý nghĩa với Phase 1 |
|---|---|---|---|
| Khai báo `namespace` | 70 file ở `global::` + 4 file sai namespace | **0 file nghiệp vụ ở `global::`** (chỉ còn top-level `Program.cs`); toàn bộ dùng `RepairShop.*` | Đã sẵn sàng để viết Architecture Tests theo namespace mà không bị mù ranh giới `global::`. |
| Số bảng DB & Migrations | 32 bảng, 31 migrations (bảng `InspectionTemplates` bị bỏ không) | **31 bảng active**, **32 migrations** (đã thêm `20261124200703_RemoveUnusedInspectionTemplatesTable`; class `InspectionTemplate` giữ làm in-memory model) | Thiết kế Persistence (Checklist 5) chỉ phân quyền sở hữu cho **31 bảng PostgreSQL thực tế**. |
| `Customers` Update API | Thiếu `UpdateCustomerCommandHandler` (`ISS-001`) | Đã có `UpdateCustomerCommandHandler` + `UpdateCustomerCommandValidator` | Module `Customers` đã đầy đủ chức năng CRUD trước khi refactor. |
| Luồng Re-quote (`Quotes`) | Lỗi gọi `TrackNewStatusHistory` vô điều kiện (`ISS-002`) + N+1 (`ISS-014`) | Đã sửa chỉ track khi `!isRequote` và tải batch `Part`/`Service` | Hành vi chuẩn để bảo toàn khi tách coupling `Quotes` ↔ `Tickets`. |
| Luồng Auth (`Identity`) | Sinh JWT 2 lần ở `AuthController`, còn dead code `IAuthService` (`ISS-008`), `CurrentUserService.Email` = `null` (`ISS-009`) | Đã xóa `IAuthService`/`AuthService`/`LoginRequest`/`RegisterRequest`, thêm `IssueRefreshTokenAsync`, sửa đọc claim `email` | Ranh giới module `Identity` gọn sạch hơn đáng kể. |
| Notification trong Transaction | `DeliverTicket` & `CreateAppointment` bắn SignalR/flush DB trước commit (`ISS-005`) | Đã dời lệnh gọi notification ra sau commit/`SaveChangesAsync()` | Vẫn còn phụ thuộc trực tiếp vào `INotificationService` — cần thiết kế Event ở Checklist 4. |
| Kiểm thử Unit Tests | 19 files, 68 test methods | **20 files, 169 test cases Pass 100%** (thêm `Phase0IssFixesTests.cs`) | Lưới an toàn cơ sở tốt hơn cho quá trình di chuyển từng phần. |

### 2.2. Các Sự thật Kiến trúc Cốt lõi Đang Tồn tại (Verified Discovery Findings)

1. **Cấu trúc Phân tầng Tập trung (`CURRENT_ARCHITECTURE.md`)**:
   - 5 project Backend (`Backend.Domain`, `Backend.Shared`, `Backend.Application`, `Backend.Infrastructure`, `Backend.API`) có đồ thị `.csproj` một chiều sạch, nhưng **không có ranh giới cô lập giữa các module bên trong mỗi assembly**.
   - 40 interface nằm chung tại `Backend.Application/Common/Interfaces/` (trong đó 6 interface trả trực tiếp DTO của `Modules/*/DTOs`); 28 repository/query service nằm chung tại `Backend.Infrastructure/Persistence/Repositories/`.
2. **Nút thắt Coupling Trung tâm quanh "God Aggregate" `RepairTicket` (`DEPENDENCY_MAP.md`)**:
   - **Tầng Domain**: 5 cặp phụ thuộc vòng hai chiều (`Tickets` ↔ `Customers`, `Tickets` ↔ `Devices`, `Tickets` ↔ `Quotes`, `Customers` ↔ `Devices`, `Customers` ↔ `Identity`); `RepairTicket` trực tiếp khởi tạo `internal Invoice` (`Billing`), gọi `inventory.RecordAutoExport` → `internal InventoryTransaction` (`Inventory`), tạo `Warranty` và `Review`.
   - **Tầng Application & Persistence**: `IRepairTicketRepository` tải đồ thị 13 nhánh `Include`/`ThenInclude` và kiêm luôn `TrackNewInvoice`, `TrackNewWarranty`, `TrackNewReview`. Nhiều handler inject 3–5 repository xuyên module (`CreateQuoteCommandHandler`, `SubmitDiagnosisCommandHandler`, `UsePartCommandHandler`, `PassQualityCheckCommandHandler`).
   - **Hook ngầm trong `AppDbContext`**: `SynchronizeTicketSlaLifecycleAsync` can thiệp vào mọi lệnh `SaveChangesAsync()` để đọc `RepairTicket` + `Device` + `SLAPolicy` và tự động đóng/mở `TicketSLA`.
3. **Bất đối xứng CQRS & Tổ chức Code (`CQRS_CONVENTIONS.md`, `REQUEST_FLOW.md`)**:
   - Tồn tại 3 kiểu tổ chức handler khác nhau (tách file, gộp file, multi-handler class / nested handler class `GetInspectionTemplatesQueryHandler`), file đặt nhầm chỗ (`GetTicketStatusHistoryQueryHandler` trong `Commands/`, `DeleteServiceCommand.cs` chứa `ToggleServicePublishCommand`), dead code (`RespondQuoteCommand`, `GetPartsQuery`, `TicketStatusExtensions`), và `SlaDashboardController` bỏ qua MediatR gọi thẳng `ISlaQueryService`.
4. **Truy vấn Đọc Xuyên Bảng & Aggregated Controllers (`MODULE_CATALOG.md`, `INTEGRATION_MAP.md`)**:
   - `ReportsQueryService`, `SlaQueryService`, `ServiceCatalogQueryService`, `AIConsultationClient`, `ServiceRepository.GetServiceRatingStatsAsync` và `ReviewRepository.GetByServiceIdAsync` truy vấn/JOIN trực tiếp từ 4 đến 8 bảng thuộc nhiều module.
   - `TicketsController` gom 23 endpoints của 7 năng lực nghiệp vụ; `PublicTrackingController` gom 3 năng lực; `ServicesController` gom `Service` và `Reviews`.
   - 2 Background Workers (`AppointmentNoShowWorker`, `SlaMonitoringWorker`) chạy chu kỳ 5 phút và truy cập trực tiếp `AppDbContext`.

---

## 3. Unresolved Decisions (Các Vấn đề Kiến trúc Chưa Được Quyết định)

Các mục dưới đây **chưa có quyết định phê duyệt cuối cùng** và cần được phân tích phương án / xác nhận trong Phase 1 (tuyệt đối không tự coi là đã chốt):

| Mã | Vấn đề chưa quyết định | Bối cảnh & Bằng chứng liên quan | Dự kiến giải quyết tại |
|---|---|---|---|
| **`UNR-001`** | **Phạm vi chi tiết của `Catalog`, `Devices`, `Diagnostics` và `Inspections`** | `DEC-01` chốt tách `Service` sang `Catalog` và `DEC-02` chốt tách `Diagnostics` với `Inspections`. Tuy nhiên cần chốt dứt điểm: (a) `Brand` và `DeviceModel` chuyển sang `Catalog` hay giữ ở `Devices`? (b) `Diagnostics` (`DiagnosisSymptom`) đứng thành module riêng cấp 1 hay gộp vào `Catalog`, và `Inspections` đứng thành module riêng cấp 1 tương tác với `Tickets` qua contract như thế nào? | **Checklist 2** (`TARGET_MODULE_BOUNDARIES.md`) |
| **`UNR-002`** | **Vị trí đích của `IOtpGenerator` / `OtpGenerator`** | `DEC-03` chốt dời khỏi `Auth`/`Identity`, cho phép đặt ở `Shared` hoặc `Appointments`. Hiện chỉ có `CreateAppointmentCommandHandler` dùng để sinh `LookupToken` 6 chữ số (không có SMS/Email). | **Checklist 2 & 3** |
| **`UNR-003`** | **Cách ánh xạ cấu trúc thư mục Module vào cấu trúc `.csproj` hiện tại** | `DEC-05` chốt dùng *Namespace + Folder Boundaries + Architecture Tests* và làm từng phần. Cần chốt: giữ 5 `.csproj` phân tầng hiện hữu (`Backend.Domain/Modules/<M>`, `Backend.Application/Modules/<M>`, `Backend.Infrastructure/Modules/<M>`) hay chuyển sang cây thư mục `Modules/<M>/{Domain,Application,Infrastructure,Contracts}` (và nếu gom cây thư mục thì biên dịch trong project nào để không phá vỡ các module chưa chuyển)? | **Checklist 3** (`TARGET_SOLUTION_STRUCTURE.md`) |
| **`UNR-004`** | **Chiến lược tổ chức `DbContext` trên PostgreSQL** | Câu hỏi 14.5b trong `PHASE_0_DISCOVERY_REPORT.md` chưa được trả lời trong file quyết định: Giữ một `AppDbContext` vật lý nhưng cô lập quyền truy cập qua interface/subset theo từng module, hay tách nhiều `ModuleDbContext` cùng trỏ vào schema `public` của PostgreSQL (và xử lý transaction đa module `IUnitOfWork` + `MigrationsHistory` ra sao)? | **Checklist 5** (`TARGET_PERSISTENCE_ARCHITECTURE.md`) |
| **`UNR-005`** | **Cơ chế Giao tiếp Liên Module & Xử lý Event nội bộ** | Cần xác định rõ khi nào dùng Public Module Interface/Contract đồng bộ (ví dụ kiểm tra khách hàng/thiết bị, trừ kho `UsePart`, tạo hóa đơn) và khi nào dùng In-process Domain/Integration Event (ví dụ đồng bộ `TicketSLA` thay cho hook trong `AppDbContext`, gửi `Notification` sau thay đổi trạng thái mà không cần bảng Outbox mới trừ khi được duyệt). | **Checklist 4 & 5** |
| **`UNR-006`** | **Tổ chức Controllers chia sẻ chung tiền tố URL (`/api/tickets/{id}/*`, `/api/services/{id}/reviews`, `/api/public/*`)** | API URL bắt buộc giữ nguyên (`STR-09`), nhưng `TicketsController` hiện điều phối 7 module. Cần chốt: tách thành các Controller theo từng module giữ nguyên `[Route("api/tickets/{id:guid}/...")]` hay giữ Controller ở tầng API mỏng gọi qua Public Contracts/Commands của từng module. | **Checklist 3 & 4** |
| **`UNR-007`** | **Chiến lược Read-Model cho các tác vụ đọc tổng hợp xuyên module (`Reports`, `AIAdvisory`, `SLA`, `Reviews`–`Services`)** | Nếu cấm truy cập trực tiếp `DbSet`/Entity nội bộ của module khác, cần chốt cách thực hiện các truy vấn tổng hợp 5–8 bảng mà không gây suy giảm hiệu năng (N+1 in-memory composition vs Read-Only Query Facade / SQL View / Projection chuyên biệt). | **Checklist 4 & 5** |
| **`UNR-008`** | **Bổ sung thư viện cho Architecture Tests** | `DEC-05` yêu cầu có Architecture Tests, trong khi `STR-07` yêu cầu không tự ý thay đổi NuGet dependencies nếu chưa được duyệt. Cần chốt dùng thư viện `NetArchTest.Rules` / `ArchUnitNET` (cần phê duyệt thêm 1 gói NuGet vào test project ở Phase 2) hay viết bộ kiểm tra Reflection thuần C# trên `System.Reflection` trong `Backend.UnitTests` (không cần thêm NuGet). | **Checklist 6** (`TARGET_TESTING_STRATEGY.md`) |

---

## 4. Architectural Constraints (Các Ràng buộc Kiến trúc & Vận hành Bắt buộc)

1. **Ràng buộc Thực thi Phase 1 (Zero Source/DB Mutation)**:
   - Tuyệt đối không chỉnh sửa mã nguồn `.cs`, `.csproj`, `.slnx`, cấu hình `appsettings*`, EF Core migrations hay dữ liệu PostgreSQL trong suốt Phase 1; chỉ xuất bản tài liệu thiết kế tại `backend/docs/architecture/target-design/`.
2. **Ràng buộc Công nghệ & Chống Overengineering**:
   - Cố định `.NET 10`, `MediatR 14.2.0`, `FluentValidation 12.1.1`, `EF Core 10.0.10`, `Npgsql 10.0.3`, `Serilog`, `CloudinaryDotNet`, `BCrypt.Net-Next`, `JwtBearer`, ASP.NET Core SignalR & RateLimiting, `xUnit`, `Moq`, `FluentAssertions`, `Testcontainers.PostgreSql`.
   - Không đưa vào Kafka, RabbitMQ, Kubernetes, API Gateway nội bộ, Service Mesh, Distributed Database, Distributed Transaction / Saga, AutoMapper/Mapster.
3. **Ràng buộc Đặc thù PostgreSQL & Schema 31 Bảng Active**:
   - Bảo toàn 31 bảng đang hoạt động cùng chuỗi 32 migrations hiện có, cột hệ thống `xmin` trên `Appointments`, khóa `pg_advisory_xact_lock` trong `AppointmentRepository`, kiểu lưu trữ `integer` của `SLAPolicy.DeviceType` & `TicketSLA.Status`, cơ chế `CreateExecutionStrategy()` của `UnitOfWork`, và quy trình seed kép (`7 HasData` + `8 IDataSeeder`).
4. **Ràng buộc Bảo toàn 100% API, Auth & Realtime Contracts**:
   - Giữ nguyên toàn bộ routes, HTTP methods, status codes, cấu trúc JSON request/response và `ApiErrorResponse` (`{ success, message, errors }`).
   - Giữ nguyên cơ chế JWT (`MapInboundClaims = false`, `RoleClaimType = "role"`, `?access_token=` cho `/hubs`), cookie `repairshop_refresh_token` (`HttpOnly`, `Secure`, `SameSite=Strict`, `Path="/api/auth"`), 4 vai trò (`Admin`, `Receptionist`, `Technician`, `Customer`), 6 `AuthorizationPolicies`, giới hạn upload 5 MB, 3 Rate Limiting policies và SignalR Hub `/hubs/notifications` (`ReceiveNotification`).
   - Bảo toàn cơ chế Zero-Trust post-validation và graceful degradation (`200 OK` với `aiAvailable = false`) cho AI Service.
5. **Ràng buộc Vùng Đóng băng Tạm thời (`ISS-007`, `ISS-012`, `ISS-017`)**:
   - Thiết kế và lộ trình migration phải tôn trọng việc không tự ý thay đổi logic `ON_HOLD` / `RepairTicketStateMachine` (`ISS-007`), thứ tự `UseRateLimiter()` (`ISS-012`), cũng như `AICircuitBreaker.HalfOpen` và `Warranty.Void` (`ISS-017`).
6. **Ràng buộc Môi trường Kiểm thử Docker**:
   - Mọi kịch bản hoặc hướng dẫn kiểm thử tích hợp dùng Docker/Testcontainers sử dụng **Docker Desktop mặc định** (`docker ...`, không dùng context `kiri`).

---

## 5. Potential Conflicts (Các Mâu thuẫn / Xung đột Tiềm ẩn Giữa Các Nguồn)

| Mã | Các nguồn liên quan | Mô tả mâu thuẫn / Độ lệch | Hướng xử lý đề xuất (Chờ xác nhận) |
|---|---|---|---|
| **`CNF-001`** | `discovery/*.md` vs `report/ISS_EXECUTION_REPORT.md` | Các tài liệu `discovery/*.md` mô tả trạng thái **trước** khi thực thi quyết định sửa lỗi Phase 0 (còn ghi 32 bảng, 70 file `global::`, thiếu `UpdateCustomerCommandHandler`, còn `IAuthService`...), trong khi mã nguồn thực tế hiện tại đã áp dụng 14 bản vá ISS theo phê duyệt của người dùng. | Sử dụng **trạng thái mã nguồn hiện tại sau `ISS_EXECUTION_REPORT.md`** làm baseline chuẩn cho toàn bộ Phase 1; khi trích dẫn `discovery/*.md` ở Checklist 1–7 sẽ ghi chú rõ những điểm đã được xử lý ở bước ổn định hóa. |
| **`CNF-002`** | Ghi chú `ISS-005` (*Outbox Pattern*) vs `STR-06` & Mục 4.3 (*Không đổi schema DB / Không overengineer*) | Ghi chú trong báo cáo `ISS-005` nhắc tới *"Domain Events / Outbox Pattern"*. Tuy nhiên, cài đặt Transactional Outbox đúng nghĩa đòi hỏi tạo bảng mới (ví dụ `OutboxMessages`) và background dispatcher mới — xung đột với nguyên tắc không tự ý thay đổi DB schema khi chưa được phê duyệt (`STR-06`, Checklist 5 & 7). | Tại **Checklist 4 & 5**, phân tích tách bạch 2 cấp độ: (1) **In-process Domain/Integration Events** (không đổi schema DB — ưu tiên mặc định cho Modular Monolith 1 DB) vs (2) **Transactional Outbox** (chỉ áp dụng nếu người dùng phê duyệt thêm bảng mới). |
| **`CNF-003`** | Ví dụ minh họa Mục 3.1 (`Modules/Tickets/{Domain,Application,Infrastructure}`) vs Hệ thống 5 `.csproj` hiện hữu & `DEC-05` | Nếu chuyển ngay sang cây thư mục vật lý `Modules/<Module>/{Domain,Application,Infrastructure}` nằm ngoài 5 `.csproj` hiện tại, sẽ phải tạo `.csproj` mới hoặc gom project — có nguy cơ biến thành big-bang refactor, trái với chỉ dẫn **làm từng phần bằng namespace + folder boundaries** trong `DEC-05`. | Prompt mục 3.1 đã nêu rõ *"Đây chỉ là ví dụ minh họa. Cấu trúc cuối cùng phải tuân thủ Decision Baseline"*. Tại **Checklist 3**, sẽ đối chiếu minh bạch phương án tổ chức `Modules/<Module>` đồng bộ bên trong các project hiện có so với phương án gom thư mục để đảm bảo tuân thủ 100% `DEC-05`. |
| **`CNF-004`** | `DEC-ISS-HOLD` (`ISS-007` không đụng `ON_HOLD` / `RepairTicketStateMachine`) vs Refactoring Module `Tickets` | `Tickets` là module trung tâm cần gỡ coupling với `Billing`, `Inventory`, `Quotes`, `Warranty`, `Reviews`, `SLA`, nhưng người dùng sắp tự cập nhật tính năng quanh `ON_HOLD` (`ISS-007`). | Xếp việc tái cấu trúc sâu bên trong `RepairTicket` xuống các bước sau trong **Checklist 7**, và khi tách interface/event quanh `RepairTicket` chỉ bóc tách các phương thức cross-module (`CreateInvoice`, `UsePart`, `CreateWarranty`, `CreateReview`) mà giữ nguyên 100% bảng chuyển trạng thái hiện tại. |
| **`CNF-005`** | `README.md` gốc vs Mã nguồn thực tế (`SYSTEM_OVERVIEW.md`) | `README.md` ghi hệ thống dùng *"ASP.NET Core Identity"*, nhưng mã nguồn thực tế tự quản lý `User`, `Role`, `RefreshToken` với `BCrypt.Net-Next` và `JwtTokenGenerator`. | Tuân thủ tuyệt đối sự thật từ mã nguồn (`Discovery Finding`), bỏ qua thông tin sai lệch trong `README.md`. |

---

## 6. Assumptions (Các Giả định Làm việc Cần Người dùng Xác nhận)

Để đảm bảo các bước tiếp theo (từ Checklist 1 đến Checklist 8) đi đúng ý đồ của bạn mà không tự ý suy diễn, Phase 1 đặt ra 6 giả định nền tảng sau đây để bạn xem xét xác nhận:

- **`ASM-001` (Baseline Mã nguồn)**: Toàn bộ đánh giá ở Checklist 1 và thiết kế ở Checklist 2–8 sẽ dựa trên **trạng thái codebase hiện tại (sau khi đã thực thi 14 mục ISS Phase 0)** thay vì đánh giá lại các lỗi đã được đóng (`ISS-001`, `ISS-002`, `ISS-004`, `ISS-008`, `ISS-015`...).
- **`ASM-002` (Phạm vi Tối ưu của Modular Monolith)**: Toàn bộ hệ thống Backend vẫn chạy trong **một tiến trình ASP.NET Core duy nhất (`Backend.API`)** kết nối tới **một cơ sở dữ liệu PostgreSQL duy nhất** (schema `public`); không xét đến kịch bản tách dịch vụ vật lý ra tiến trình riêng trong Phase 2.
- **`ASM-003` (Xử lý Quyết định Mở `UNR-001` .. `UNR-008`)**: Các câu hỏi chưa được chốt (`UNR-001` đến `UNR-008`) sẽ **không** bị tự động áp đặt ngầm; tại đúng bước thiết kế tương ứng (Checklist 2, 3, 4, 5, 6), tài liệu sẽ trình bày bảng so sánh phương án (kèm bằng chứng, trade-offs, rủi ro) để bạn chốt ở điểm dừng phê duyệt của bước đó.
- **`ASM-004` (Không Chạy Docker/Integration Tests trong Phase 1 nếu không cần thiết)**: Theo đúng quy tắc mục 4.1 và mục 6 (*"Nếu Phase 1 chỉ cần thiết kế Testing Strategy mà không cần chạy Integration Test, không được tự ý triển khai test hoặc thay đổi môi trường"*), Phase 1 sẽ không khởi chạy container hay chỉnh sửa môi trường, nhưng mọi quy trình kiểm thử thiết kế trong `TARGET_TESTING_STRATEGY.md` và `INCREMENTAL_MIGRATION_ROADMAP.md` sử dụng Docker Desktop mặc định (`docker ...`).
- **`ASM-005` (Bảo toàn Các thành phần Ngoài Backend)**: `frontend/` và `ai-service/` nằm ngoài phạm vi thay đổi; mọi thay đổi kiến trúc nội bộ Backend phải hoàn toàn trong suốt (transparent) đối với cả hai hệ thống này.
- **`ASM-006` (Thư mục Theo dõi Tiến độ)**: File `PHASE_1_PROGRESS.md` được đặt cùng thư mục thiết kế đích tại `backend/docs/architecture/target-design/PHASE_1_PROGRESS.md` để tập trung toàn bộ hồ sơ Phase 1 tại một nơi duy nhất.
