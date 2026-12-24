# PHASE 1 – FINAL ARCHITECTURE DESIGN REPORT

> **Bước thực hiện**: CHECKLIST 8 – Final Architecture Review  
> **Trạng thái**: Approved (Hoàn tất toàn bộ Phase 1 Design Package – Đã phê duyệt chuyển sang Phase 2, sử dụng Docker Desktop mặc định)  
> **Cam kết Nguyên tắc Thực thi**: Phase 1 được thực hiện **100% dưới dạng Architecture Design Documentation**; không có bất kỳ thay đổi nào đối với source code C#, `.csproj`, `.slnx`, `appsettings*`, EF Core migrations hay database PostgreSQL trong suốt Phase 1.

---

## 1. Tóm tắt Kiến trúc Mục tiêu (Executive Summary)

Bản thiết kế đích chuyển đổi **RepairShop Backend** từ kiến trúc phân tầng tập trung (*Centralized Clean Architecture*) sang **Modular Monolith với Clean Architecture độc lập bên trong từng Business Module**, bảo toàn 100% hành vi nghiệp vụ, hợp đồng HTTP/SignalR, stack `.NET 10` và schema **31 bảng PostgreSQL active**:

1. **Cấu trúc Solution & Cô lập Module (`DEC-05`, `DEC-09`, `DEC-14`)**:
   - Giữ nguyên **5 project `.csproj` hiện hữu** (`Backend.Shared`, `Backend.Domain`, `Backend.Application`, `Backend.Infrastructure`, `Backend.API`) để trình biên dịch C# bảo vệ ranh giới tầng tự động, kết hợp đồng bộ cây thư mục + namespace `Modules/<ModuleName>/` và bộ **Architecture Tests thuần `System.Reflection` + IL Metadata** trong `Backend.UnitTests`.
   - Khóa các `*Handler`, `*Validator`, `*Mapper`, `*AccessGuard`, `I*Repository` và `*Repository` bằng modifier **`internal` / `internal sealed`**; mỗi module tự đóng gói đăng ký DI qua `Add<Module>Module()` vào Composition Root (`Program.cs`).
2. **18 Business Modules Phi chu trình (`DEC-01`..`DEC-04`, `DEC-06`..`DEC-08`)**:
   - Tổ chức thành **4-Tier Strict Acyclic DAG** (`1. Identity` → `18. AIAdvisory`, `0` chu trình phụ thuộc), tách bạch `Content` (`Article`) vs `Catalog` (`Service`), tách `Diagnostics` vs `Inspections`, hợp nhất `Identity` + `Users` (dời `OtpGenerator` về `Appointments`), giữ `Brand`/`DeviceModel` trong `Devices`, và hợp nhất `Warranty` + `WarrantyPackage`.
   - Gỡ bỏ `TicketsController` ôm 7 modules bằng cách tách các actions về Controller của module sở hữu nhưng **giữ nguyên 100% đường dẫn URL gốc (`~/api/...`)** (`DEC-10`).
3. **Giao tiếp Liên Module & Persistence (`DEC-11`, `DEC-12`, `DEC-13`)**:
   - Phối hợp **Direct Public Interface (`*.Contracts`)**, **5 Inverted Ports** (`ITicketInspectionGate`, `ITicketInvoiceLookup`, `ITicketReviewLookup`, `IDeviceActiveTicketLookup`, `IServiceRatingLookup`), và **Two-Phase In-Process Event Dispatcher** (Pre-Commit cho đồng bộ `TicketSLA` & liên kết SĐT; Post-Commit cho `Notifications` + SignalR — không thêm bảng `OutboxMessages`).
   - Giữ **1 lớp `internal sealed AppDbContext`** bảo toàn trọn vẹn 32 migrations, cô lập quyền ghi qua **16 giao diện hẹp `I<Module>DbContext`**, xóa navigation object xuyên module trên Domain (bảo toàn 100% FK PostgreSQL qua `CrossModuleForeignKeyConfiguration.cs`), thêm `pg_advisory_xact_lock` chống âm kho cho `Inventories`, và dùng `IReadOnlyDbContext` (`AsNoTracking`) theo whitelist đúng 3 class báo cáo/lọc đa bảng nặng (`ReportsQueryService`, `SlaQueryService`, `ReviewQueryService`).
4. **Lộ trình Chuyển đổi Tăng dần 12 Bước (`MIG-01` → `MIG-12`)**:
   - Triển khai theo thứ tự từ nền tảng kiểm thử/building blocks (`MIG-01`) → Tier 0/1 (`MIG-02`..`MIG-05`) → gỡ hook SLA (`MIG-06`) → bóc vệ tinh quanh `RepairTicket` (`MIG-07`..`MIG-08`) → đóng gói lõi `Tickets` (`MIG-09`) → hoàn tất Post-Commit Notification Events (`MIG-10`) → Tier 4 & chốt khóa toàn cục (`MIG-11`..`MIG-12`), kiểm chứng trên **Docker Desktop mặc định (`DEC-OPS-DOCKER`)**.

---

## 2. Kiểm tra Tính Nhất quán Toàn diện (Checklist 8 – 13 Tiêu chí Nghiệm thu)

| # | Tiêu chí Kiểm tra (Checklist 8 & Acceptance Criteria) | Trạng thái | Bằng chứng Đối chiếu Xuyên suốt Bộ Tài liệu Phase 1 |
|---|---|---|---|
| 1 | **Target Architecture tuân thủ Approved Decisions** | **Pass** | Tuân thủ đầy đủ `STR-01`..`STR-10`, toàn bộ 5 quyết định gốc `DEC-01`..`DEC-05`, 9 quyết định bổ sung `DEC-06`..`DEC-14` đã được phê duyệt qua từng Checklist 2–6, vùng đóng băng `DEC-ISS-HOLD`, và `DEC-OPS-DOCKER` (Docker Desktop mặc định). |
| 2 | **Module Boundaries không mâu thuẫn với nhau** | **Pass** | 18 Business Modules trong `TARGET_MODULE_BOUNDARIES.md` không trùng lặp nghiệp vụ; mọi mục chồng lấn (`Content`/`Catalog`, `Diagnostics`/`Inspections`, `Identity`/`Users`/`OtpGenerator`, `Warranty`/`WarrantyPackage`, `Devices`/`Brand`) đều đã phân định dứt điểm. |
| 3 | **Mỗi entity có ownership rõ ràng** | **Pass** | 100% **31 bảng PostgreSQL active** (+ `InspectionTemplate` in-memory) thuộc quyền sở hữu 1-1 của đúng 1 module qua 16 giao diện `I<Module>DbContext` (`TARGET_PERSISTENCE_ARCHITECTURE.md` Mục 2); 0 `TrackNew*` hộ trên `IRepairTicketRepository`. |
| 4 | **Dependency Rules nhất quán** | **Pass** | `MODULE_DEPENDENCY_RULES.md` thống nhất 100% giữa Clean Architecture theo chiều dọc, `*.Contracts` purity, `internal sealed` access modifiers, và bảng DAG Allowlist cho cả 18 modules. |
| 5 | **Không tồn tại dependency cycle trong thiết kế mục tiêu** | **Pass** | Kiểm chứng topo 1 → 18 trên đồ thị `TARGET_MODULE_BOUNDARIES.md`: mọi cung phụ thuộc trực tiếp đi từ chỉ số cao về thấp; 5 chu trình Domain & 3 chu trình Application bị triệt tiêu hoàn toàn bởi 5 Inverted Ports và Pre-Commit Events (`MIG-05`, `MIG-07`, `MIG-08`, `MIG-09`). |
| 6 | **Shared Components không chứa nghiệp vụ tùy tiện** | **Pass** | `TARGET_SOLUTION_STRUCTURE.md` Mục 3 thu gọn `Backend.Shared` còn 3 thành phần (`ApiErrorResponse`, `Roles`, `AuthorizationPolicies`), `Domain/Common` còn 4 thành phần (`BaseEntity`, `IDomainEvent`, `DeviceType`, `DomainException`), `Application/Common` còn 8 building blocks kỹ thuật; trục xuất 36/40 interfaces và toàn bộ module guards/enums/exceptions. |
| 7 | **Inter-module Communication có quy tắc rõ ràng** | **Pass** | `INTER_MODULE_COMMUNICATION.md` quy định đủ 8 tiêu chí cho 5 phương thức giao tiếp và bảng phân biệt 4 khái niệm (`Domain Event` vs `Integration Event` vs `Notification` vs `SignalR Message`), không đồng nhất sự kiện với notification hay WebSocket message. |
| 8 | **Database Strategy phù hợp Modular Monolith** | **Pass** | Giữ 1 PostgreSQL DB & 1 internal `AppDbContext` (`DEC-12`), không tự ý đổi schema (`CrossModuleForeignKeyConfiguration` + Zero-Schema-Diff Gate), bảo toàn `xmin`, `pg_advisory_xact_lock`, và giải quyết race condition tồn kho không cần migration (`TARGET_PERSISTENCE_ARCHITECTURE.md` Mục 5.2). |
| 9 | **Testing Strategy đủ khả năng kiểm chứng** | **Pass** | `TARGET_TESTING_STRATEGY.md` thiết kế đủ 7 tầng kiểm thử, Cổng kiểm chứng 4 bước, Architecture Tests mở rộng từng module (`DEC-14`), OpenAPI Route Snapshot Test, và quy trình `Testcontainers` trên Docker Desktop mặc định. |
| 10 | **Migration Roadmap có thứ tự hợp lý** | **Pass** | 12 lát cắt `MIG-01` → `MIG-12` đi theo thứ tự topo từ nền tảng (`Shared`/Tier 0/Tier 1) → gỡ hook SLA (`MIG-06`) → bóc vệ tinh quanh `Tickets` (`MIG-07`/`08`) → đóng gói lõi `Tickets` (`MIG-09`) → Events & Tier 4 (`MIG-10`..`12`). |
| 11 | **Mỗi migration step có Acceptance Criteria** | **Pass** | Cả 12/12 bước trong `INCREMENTAL_MIGRATION_ROADMAP.md` đều có đủ 14 trường bắt buộc: mục tiêu, phạm vi, dependencies, files dự kiến, các bước, điều kiện tiên quyết, Unit/Integration/Regression tests, Expected Result, Rollback Strategy và Acceptance Criteria. |
| 12 | **API contracts và business behavior được bảo toàn** | **Pass** | Giữ nguyên 100% URL routes (`~/api/...`), JSON DTOs (`TicketResponse`, `ServiceResponse`, `AppointmentResponse`, `ApiErrorResponse`), Cookie auth, 6 policies, SignalR hub và AI Zero-Trust fallback; bảo vệ bằng `ApiRouteContractSnapshotTests` + 18 lớp Integration Tests hiện hữu. |
| 13 | **Quyết định đã duyệt & vùng đóng băng được ghi nhận tường minh** | **Pass** | Toàn bộ 8 nhóm câu hỏi mở (`UNR-001`..`UNR-008`) đều đã được người dùng phê duyệt chính thức qua `DEC-06`..`DEC-14` (**0 điểm mở chưa quyết định còn sót lại**); 3 mục đóng băng (`ISS-007`, `ISS-012`, `ISS-017`) được giữ nguyên hoàn toàn trong thiết kế và lộ trình. |

---

## 3. Ma trận Truy vết End-to-End (`ARC-001`..`ARC-015` → Tài liệu Thiết kế → Bước Migration)

| Mã Vấn đề (Checklist 1) | Tài liệu Thiết kế Giải quyết | Bước Triển khai (Phase 2) | Cơ chế Kiểm chứng Hoàn tất |
|---|---|---|---|
| `ARC-001` (`Infrastructure` phẳng) | `TARGET_SOLUTION_STRUCTURE` | `MIG-02` .. `MIG-11` | `ModularMonolithArchitectureTests` |
| `ARC-002` (`API → Infra`, DTO rò rỉ) | `TARGET_SOLUTION_STRUCTURE`, `MODULE_DEPENDENCY_RULES` | `MIG-01` .. `MIG-08` | C# Compiler + Architecture Tests |
| `ARC-003` (`SlaQueryService` & Workers) | `TARGET_MODULE_BOUNDARIES`, `TARGET_PERSISTENCE_ARCHITECTURE` | `MIG-06`, `MIG-08` | `SlaManagementScenarioTests`, `RoleAuthorizationMatrixTests` |
| `ARC-004` (5 chu trình Domain) | `TARGET_MODULE_BOUNDARIES`, `TARGET_PERSISTENCE_ARCHITECTURE` | `MIG-05`, `MIG-08`, `MIG-09` | Architecture Tests (`0 Domain cycles`) + Zero-Schema-Diff Gate |
| `ARC-005` (Phân mảnh/chồng lấn Modules) | `TARGET_MODULE_BOUNDARIES` (`DEC-01`..`08`) | `MIG-02`, `MIG-03`, `MIG-07`, `MIG-08` | Architecture Tests (`18/18 Modules`) |
| `ARC-006` (`RepairTicket` God Aggregate) | `TARGET_MODULE_BOUNDARIES`, `INTER_MODULE_COMMUNICATION` | `MIG-07`, `MIG-08`, `MIG-09` | `FullEndToEndScenarioTests`, `DomainEntityRulesTests` |
| `ARC-007` (Hook SLA ngầm `AppDbContext`) | `INTER_MODULE_COMMUNICATION`, `TARGET_PERSISTENCE_ARCHITECTURE` | `MIG-06` | `SlaManagementScenarioTests` + kiểm tra `AppDbContext` sạch |
| `ARC-008` (Cross-repo & direct Notification) | `INTER_MODULE_COMMUNICATION` (`DEC-11`) | `MIG-03` .. `MIG-10` | DAG Allowlist ArchTest + `SignalRRealtimeScenarioTests` |
| `ARC-009` (Multi-table SQL JOINs) | `TARGET_PERSISTENCE_ARCHITECTURE` (`DEC-13`) | `MIG-06`, `MIG-07`, `MIG-11` | `IReadOnlyDbContext` Whitelist ArchTest + Profit/SLA Integration Tests |
| `ARC-010` (31 `DbSet` chung, `TrackNew*`, Stock race) | `TARGET_PERSISTENCE_ARCHITECTURE` (`DEC-12`) | `MIG-04`, `MIG-07`..`MIG-09` | `I<Module>DbContext` ArchTest + `InventoryConcurrencyScenarioTests` |
| `ARC-011` (Bất nhất CQRS, `SlaDashboardController`) | `TARGET_SOLUTION_STRUCTURE` | `MIG-02` .. `MIG-09` | `internal sealed` ArchTest + `SlaManagementScenarioTests` |
| `ARC-012` (DI & Seeders tập trung) | `TARGET_SOLUTION_STRUCTURE` | `MIG-01` .. `MIG-11` | Clean Startup Migrate + Ordered Seed Verification |
| `ARC-013` (`Common/` phình to trái `STR-05`) | `TARGET_SOLUTION_STRUCTURE` (Mục 3) | `MIG-01`, `MIG-03`, `MIG-09`, `MIG-11` | Architecture Tests (`Common` has 0 refs to `Modules.*`) |
| `ARC-014` (Thiếu ArchTest & Docker harness) | `TARGET_TESTING_STRATEGY` (`DEC-14`, `DEC-OPS-DOCKER`) | `MIG-01` .. `MIG-12` | `ModularMonolithArchitectureTests` + Docker Desktop |
| `ARC-015` (Aggregated Controllers & `ISS-012`) | `TARGET_SOLUTION_STRUCTURE` (`DEC-10`), `TARGET_TESTING_STRATEGY` | `MIG-01`, `MIG-02`, `MIG-07`, `MIG-08`, `MIG-12` | `ApiRouteContractSnapshotTests` + `RateLimitingObservationTests` |

---

## 4. Rủi ro Trọng yếu Khi Bước vào Phase 2 & Biện pháp Phòng ngừa

1. **Rủi ro Xóa nhầm Ràng buộc PostgreSQL khi Gỡ Navigation C# (`MIG-05`, `MIG-07`..`09`)**:
   - *Phòng ngừa*: Mỗi lát cắt chỉnh sửa Domain Entity đều phải chuyển ngay FK sang `CrossModuleForeignKeyConfiguration.cs` và bắt buộc chạy **Zero-Schema-Diff Gate** (`dotnet ef migrations add` thử nghiệm phải ra `Up()`/`Down()` rỗng 100%).
2. **Rủi ro Sai lệch Route / Policy khi Tách Actions khỏi `TicketsController` (`MIG-07`, `MIG-08`)**:
   - *Phòng ngừa*: Khóa baseline toàn bộ endpoints trước khi tách bằng `ApiRouteContractSnapshotTests` ngay tại `MIG-01`.
3. **Rủi ro Suy giảm Hiệu năng N+1 hoặc Mất Dữ liệu Trả về trên `TicketResponse`**:
   - *Phòng ngừa*: `TicketMapper` nhận dữ liệu ghép từ `Customers`, `Devices`, `Inventory`, `Billing`, `Reviews` qua các hàm **Batch Lookup (`GetSummariesByIdsAsync(IReadOnlyCollection<Guid> ids)`)**; kiểm chứng bằng `FullEndToEndScenarioTests` 17 bước.
4. **Rủi ro Testcontainers Kết nối Không Đúng Docker Daemon (`MIG-01`..`MIG-12`)**:
   - *Phòng ngừa*: Đảm bảo Docker Desktop đang chạy (`docker info`) trước khi thực thi `Backend.IntegrationTests`.

---

## 5. Danh mục Toàn bộ Bộ Tài liệu Phase 1 (`backend/docs/architecture/target-design/`)

| STT | Tài liệu | Checklist | Vai trò | Trạng thái |
|---|---|---|---|---|
| 0 | [PHASE_1_PROGRESS.md](./PHASE_1_PROGRESS.md) | Tracker | Bảng theo dõi tiến độ toàn Phase 1 | `Approved` |
| 1 | [PHASE_1_DECISION_BASELINE.md](./PHASE_1_DECISION_BASELINE.md) | Checklist 0 | Tổng hợp `STR-01`..`10`, `DEC-01`..`14`, ràng buộc & giả định | `Approved` |
| 2 | [CURRENT_ARCHITECTURE_ASSESSMENT.md](./CURRENT_ARCHITECTURE_ASSESSMENT.md) | Checklist 1 | Đánh giá 12 khía cạnh & 15 vấn đề kiến trúc `ARC-001`..`015` | `Approved` |
| 3 | [TARGET_MODULE_BOUNDARIES.md](./TARGET_MODULE_BOUNDARIES.md) | Checklist 2 | Thiết kế 18 Modules (16 mục/module), sở hữu 31 bảng, DAG | `Approved` |
| 4 | [TARGET_SOLUTION_STRUCTURE.md](./TARGET_SOLUTION_STRUCTURE.md) | Checklist 3 | Cấu trúc 5 `.csproj` + Module Slices, tinh gọn `Shared`, DI | `Approved` |
| 5 | [MODULE_DEPENDENCY_RULES.md](./MODULE_DEPENDENCY_RULES.md) | Checklist 3 | 7 luật phụ thuộc, ma trận Visibility & 18-Module DAG Allowlist | `Approved` |
| 6 | [INTER_MODULE_COMMUNICATION.md](./INTER_MODULE_COMMUNICATION.md) | Checklist 4 | 5 phương thức giao tiếp, phân biệt Event/Notification/SignalR | `Approved` |
| 7 | [TARGET_PERSISTENCE_ARCHITECTURE.md](./TARGET_PERSISTENCE_ARCHITECTURE.md) | Checklist 5 | `I<Module>DbContext`, Navigationless FK, Advisory Lock, Hybrid Read | `Approved` |
| 8 | [TARGET_TESTING_STRATEGY.md](./TARGET_TESTING_STRATEGY.md) | Checklist 6 | Kim tự tháp 7 tầng, ArchTests `System.Reflection`, Docker Desktop | `Approved` |
| 9 | [INCREMENTAL_MIGRATION_ROADMAP.md](./INCREMENTAL_MIGRATION_ROADMAP.md) | Checklist 7 | Lộ trình 12 lát cắt `MIG-01`..`MIG-12` với Acceptance Criteria | `Approved` |
| 10 | [PHASE_1_ARCHITECTURE_DESIGN_REPORT.md](./PHASE_1_ARCHITECTURE_DESIGN_REPORT.md) | Checklist 8 | Báo cáo tổng kết & kiểm tra nhất quán cuối Phase 1 | `Approved` |

> **Cổng Chuyển tiếp Phase 2**: Phase 1 chỉ chính thức khép lại khi bạn phê duyệt `INCREMENTAL_MIGRATION_ROADMAP.md` (Checklist 7) và `PHASE_1_ARCHITECTURE_DESIGN_REPORT.md` (Checklist 8). Sau khi có xác nhận, **Phase 2 – Incremental Refactoring** mới được phép bắt đầu triển khai từ lát cắt đầu tiên **`MIG-01`**.
