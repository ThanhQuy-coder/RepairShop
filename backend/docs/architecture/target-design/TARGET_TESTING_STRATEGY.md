# TARGET TESTING STRATEGY – REPAIRSHOP BACKEND

> **Bước thực hiện**: CHECKLIST 6 – Testing Architecture  
> **Trạng thái**: Approved (Đã phê duyệt Phương án A cho `UNR-008` → `DEC-14`)  
> **Ghi nhận thực thi Phase 1**: Tuân thủ quy tắc Mục 4.1 & Checklist 6, trong Phase 1 **chỉ thiết kế chiến lược kiểm thử, không triển khai test mới và không khởi chạy/thay đổi môi trường Docker hay Integration Tests**. (Lần chạy kiểm thử thực tế gần nhất ở cuối Phase 0 là bộ `Backend.UnitTests`: `169/169 Passed`; `Backend.IntegrationTests` đã biên dịch `0 lỗi` nhưng chưa thực thi).  
> **Tài liệu đầu vào**:
> - [PHASE_1_DECISION_BASELINE.md](./PHASE_1_DECISION_BASELINE.md) (`Approved` – gồm `STR-01`..`STR-10`, `DEC-01`..`DEC-13`, `DEC-OPS-DOCKER`)
> - [MODULE_DEPENDENCY_RULES.md](./MODULE_DEPENDENCY_RULES.md), [INTER_MODULE_COMMUNICATION.md](./INTER_MODULE_COMMUNICATION.md), [TARGET_PERSISTENCE_ARCHITECTURE.md](./TARGET_PERSISTENCE_ARCHITECTURE.md) (`Approved`)
> - [TESTING_OVERVIEW.md](../discovery/TESTING_OVERVIEW.md).

---

## 1. Kiến trúc Kim tự tháp Kiểm thử 7 Tầng cho Modular Monolith

Chiến lược kiểm thử của RepairShop được thiết kế trên nền tảng 2 project hiện hữu (`tests/Backend.UnitTests` và `tests/Backend.IntegrationTests`), mở rộng thành **7 cấp độ kiểm thử bổ trợ lẫn nhau** để bảo vệ từng bước tái cấu trúc tăng dần (`DEC-05`):

```mermaid
flowchart TB
    subgraph Fast["Chạy Không Cần Docker (< 10 giây) — tests/Backend.UnitTests"]
        L1["1. Domain Unit Tests\n(Aggregates, State Machine, Domain Events)"]
        L2["2. Application Unit Tests\n(Handlers, Validators, Guards, Mocked Contracts)"]
        L6["6. Architecture Tests\n(DAG Rules, Contracts Purity, I<Module>DbContext Isolation)"]
    end

    subgraph RealPG["Chạy Trên PostgreSQL Thật (Docker Desktop mặc định) — tests/Backend.IntegrationTests"]
        L3["3. Infrastructure Integration Tests\n(EF Mappings, Advisory Locks, xmin, Zero-Schema-Diff, Read Projections)"]
        L5["5. Module Integration Tests\n(Module Public Contracts + DB Transactions per Module)"]
        L4["4. API Integration Tests\n(Routes, JSON Contracts, Auth Matrix, SignalR, Error Mapping)"]
        L7["7. End-to-End Regression Tests\n(18 Existing Scenario Suites + New Re-quote & Stock Concurrency Flows)"]
    end

    L1 --> L2 --> L6 --> L3 --> L5 --> L4 --> L7
```

### Phân loại Chi tiết 7 Cấp độ Kiểm thử

| # | Cấp độ Kiểm thử | Vị trí Đặt | Đối tượng Kiểm tra | Phụ thuộc Ngoài / Mock | Tần suất Chạy |
|---|---|---|---|---|---|
| **1** | **Domain Unit Test** | `Backend.UnitTests/Modules/<M>/Domain/` | Bất biến của Aggregate Root (`RepairTicket`, `Quote`, `Inventory`, `Appointment`, `TicketSLA`), `RepairTicketStateMachine`, và việc phát sinh `IDomainEvent`. | **0 Mock, 0 DB** (thuần C# in-memory). | Sau mỗi lần sửa code. |
| **2** | **Application Unit Test** | `Backend.UnitTests/Modules/<M>/Application/` | Command/Query Handlers, `AbstractValidator<T>`, Access Guards (`TicketAccessGuard`, `QuoteAccessGuard`), Event Handlers. | Mock `I*Repository` nội bộ & `*.Contracts` bằng `Moq`. | Sau mỗi lần sửa code. |
| **3** | **Infrastructure Integration Test** | `Backend.IntegrationTests/Infrastructure/` | Ánh xạ EF Core 31 bảng, `CrossModuleForeignKeyConfiguration`, khóa `pg_advisory_xact_lock` (`Appointments` & `Inventories`), `xmin`, `.WhereNotDeleted()`, và 3 bộ `IReadOnlyDbContext` (`Reports`, `SLA`, `Reviews`). | PostgreSQL thật (`Testcontainers` trên Docker Desktop mặc định). | Sau mỗi lát cắt động tới Persistence. |
| **4** | **API Integration Test** | `Backend.IntegrationTests/Api/` | Bảo toàn URL routes (sau khi tách Controller theo `DEC-10`), HTTP Verbs, JSON schema, `ApiErrorResponse`, Cookie `repairshop_refresh_token`, 4 Roles × 6 Policies, SignalR Hub. | `CustomWebApplicationFactory` + `FakeFileStorageService` + Mock/Fallback AI. | Sau mỗi lát cắt động tới Controller / Middleware / Auth. |
| **5** | **Module Integration Test** | `Backend.IntegrationTests/Modules/<M>/` | Kiểm thử độc lập một Module qua bề mặt công khai (`I<Module>*Contract` hoặc MediatR Request của riêng module đó) xuống tới PostgreSQL thật. | PostgreSQL thật; các module tầng dưới giữ nguyên hoặc stub qua `*.Contracts`. | Khi hoàn thành tách xong 1 module. |
| **6** | **Architecture Test** | `Backend.UnitTests/Architecture/` | Kiểm tra tự động 7 luật phụ thuộc tầng, bảng 18-Module DAG Allowlist, tính thuần khiết của `Contracts/`, khóa `internal sealed`, và cấm truy cập `DbContext` trái phép. | Quét metadata/bytecode của 5 assemblies Backend (0 DB). | Bắt buộc chạy cùng mọi lần `dotnet test` UnitTests. |
| **7** | **Regression Test** | `Backend.IntegrationTests/Scenarios/` + `Backend.UnitTests/` | Bảo đảm 100% hành vi nghiệp vụ cũ không suy suyển: 18 lớp kịch bản E2E hiện có (`FullEndToEndScenarioTests` 17 bước, IDOR, SignalR, SLA...) + các ca hồi quy bổ sung. | Toàn bộ hệ thống in-process + PostgreSQL container (Docker Desktop). | Cuối mỗi Migration Step trước khi đóng bước. |

---

## 2. Giải quyết 6 Bài toán Kiểm chứng Trọng tâm của Modular Monolith

### 2.1. Module nào cần kiểm thử độc lập (Module-Level Testing Priority)?
Không dàn trải công sức như nhau cho cả 18 modules; mức độ kiểm thử độc lập được phân theo độ phức tạp bất biến nghiệp vụ và rủi ro coupling:
- **Nhóm Bắt buộc Kiểm thử Độc lập Toàn diện (Domain + Application + Module Integration Test)**:
  1. **`Tickets`**: Vòng đời 11 trạng thái, `UsePart` phối hợp tồn kho, phân quyền KTV (`TicketAccessGuard`), phát `TicketCreated`/`TicketStatusChanged` events *(lưu ý không chạm logic `ON_HOLD` đang đóng băng theo `ISS-007`)*.
  2. **`Inventory`**: Bất biến `QuantityOnHand >= 0`, `ExportPartForTicketAsync` qua `IInventoryStockContract` và khóa chống race condition `pg_advisory_xact_lock`.
  3. **`Quotes`**: Versioning (`Version`, `PreviousQuoteId`), luồng Re-quote (`NeedsRequote`), duyệt/từ chối công khai & đăng nhập.
  4. **`Appointments`**: Chống overbooking bằng `pg_advisory_xact_lock`, `xmin` concurrency, `LookupToken` SHA-256 (`OtpGenerator` – `DEC-08`), `AppointmentNoShowWorker`.
  5. **`Billing` & `Warranty`**: Khởi tạo độc lập `Invoice` (1-1 với ticket từ báo giá `Approved`) và `Warranty` + `WarrantyClaim` sau khi tách khỏi `RepairTicket`.
  6. **`SLA`**: Đồng bộ tự động đóng/mở `TicketSLA` qua Pre-Commit Event (thay thế hook `AppDbContext`) và `SlaMonitoringWorker`.
  7. **`AIAdvisory`**: Độc lập kiểm thử Zero-Trust post-validation, lọc thông tin nhạy cảm `GUEST` vs `CUSTOMER` và fallback `aiAvailable = false`.
- **Nhóm Kiểm thử Gọn nhẹ (Unit Test + API/Regression sẵn có)**: `Content`, `Catalog`, `Diagnostics`, `Inspections`, `Identity`, `Customers`, `Devices`, `Notifications`, `Reviews`, `Reports`.

---

### 2.2. Làm thế nào kiểm tra Dependency Rules & Lựa chọn Công cụ (`UNR-008` – Architecture Proposal)

Bộ **Architecture Tests** sẽ kiểm tra tự động 5 nhóm quy tắc từ [MODULE_DEPENDENCY_RULES.md](./MODULE_DEPENDENCY_RULES.md):
1. **Layer Rules**: `Backend.Domain` không tham chiếu bất kỳ assembly ngoài nào; `Domain.Common` và `Application.Common` có 0 tham chiếu tới `Modules.*`; Controllers trong `Backend.API` không tham chiếu `RepairShop.Infrastructure.*` hay `RepairShop.Domain.Modules.*`.
2. **Intra-Module Encapsulation**: Mọi `*CommandHandler`, `*QueryHandler`, `*EventHandler`, `*Validator`, `*Repository` trong các module đã chuyển đổi bắt buộc là **`internal` và `sealed`**.
3. **18-Module DAG Allowlist**: Với mỗi module nguồn `M` đã chuyển đổi, quét toàn bộ các kiểu thành viên, tham số constructor, field, property, return type và thân phương thức (IL local/call operands) để đảm bảo:
   - Không có bất kỳ tham chiếu nào tới `RepairShop.Domain.Modules.<Other>.*` hoặc `RepairShop.Infrastructure.Modules.<Other>.*`.
   - Mọi tham chiếu tới `RepairShop.Application.Modules.<Other>.*` bắt buộc phải nằm trong namespace con `.Contracts` **VÀ** `<Other>` phải nằm trong danh sách cho phép của `M` trên bảng DAG Allowlist!
4. **Contracts Purity Rules**: Không một interface hay DTO nào trong `*.Contracts` được phép có kiểu trả về hoặc thuộc tính là lớp kế thừa `BaseEntity`, thực thể trong `Backend.Domain.Modules.*`, hay `IQueryable<T>` / `DbSet<T>`.
5. **Incremental Enforcement (`DEC-05`)**: Danh sách `MigratedModules` trong bộ test sẽ được mở rộng thêm từng tên module ngay khi module đó hoàn thành refactoring ở Phase 2 (tránh báo đỏ giả trên các module chưa tới lượt chuyển đổi!).

#### Bảng So sánh Công cụ Cài đặt Architecture Tests (`UNR-008`)

| Tiêu chí | Phương án A (Khuyến nghị): **Bộ Kiểm tra Thuần `System.Reflection` + IL Bytecode Reader ngay trong `Backend.UnitTests`** | Phương án B: **Thêm Gói NuGet `NetArchTest.Rules` vào `Backend.UnitTests.csproj`** |
|---|---|---|
| **Tuân thủ `STR-07` (Giữ nguyên NuGet)** | **100% Tuân thủ**: Không cần cài thêm bất kỳ gói NuGet mới nào; chạy hoàn toàn offline trong sandbox. | Đòi hỏi phê duyệt bổ sung 1 dependency mới (`NetArchTest.Rules` + `Mono.Cecil`) vào `Backend.UnitTests.csproj`. |
| **Độ chính xác kiểm tra** | Kiểm tra đầy đủ BaseType, Interfaces, Fields, Properties, Constructors, Methods, Generic Arguments và đọc mảng `MethodBody.LocalVariables` / Metadata tokens của IL để bắt cả lệnh `new` cục bộ! | Có sẵn Fluent API và dùng `Mono.Cecil` quét sâu IL instructions, cú pháp ngắn gọn hơn đôi chút. |
| **Khả năng tùy biến cho Ma trận DAG 18 Modules** | **Rất linh hoạt**: Dễ dàng viết 1 `[Theory]` duy nhất chạy qua Dictionary `AllowedContractsByModule` và báo cáo chính xác tên Class + tên Member vi phạm. | Cũng cần viết vòng lặp C# bao ngoài vì Fluent API mặc định chỉ kiểm tra từng cặp namespace đơn lẻ. |

> **Đề xuất (`UNR-008` – Chờ xác nhận)**: Chọn **Phương án A (Thuần `System.Reflection` + IL Metadata Inspection trong `Backend.UnitTests` – Không thêm NuGet mới)** để tuân thủ tuyệt đối `STR-07` và chạy tức thì không phụ thuộc mạng. *(Nếu bạn muốn dùng `NetArchTest.Rules`, có thể chọn Phương án B).*

---

### 2.3. Làm thế nào kiểm tra Module KHÔNG truy cập trái phép dữ liệu Module khác?
Áp dụng 3 chốt chặn kiểm thử cho kiến trúc `DEC-12` & `DEC-13`:
1. **Architecture Test chặn `AppDbContext` trực tiếp**: Khẳng định **không một class nào** trong `RepairShop.Infrastructure.Modules.*` có constructor parameter hoặc field kiểu `AppDbContext`!
2. **Architecture Test khóa 1-1 `I<Module>DbContext`**: Khẳng định mọi class trong `RepairShop.Infrastructure.Modules.<M>.*` chỉ được phép tham chiếu duy nhất `I<M>DbContext` của chính module `<M>`, cấm tuyệt đối tham chiếu `I<Other>DbContext`.
3. **Architecture Test khóa Whitelist `IReadOnlyDbContext` (`DEC-13`)**: Khẳng định trong toàn bộ solution chỉ có **tối đa 3 class chỉ đọc được chỉ định tường minh** (`ReportsQueryService`, `SlaQueryService`, `ReviewQueryService`) được phép inject `IReadOnlyDbContext`, và bản thân interface `IReadOnlyDbContext` không được phép chứa bất kỳ phương thức nào mang tên `Save*`, `Add*`, `Update*`, `Remove*`, `Execute*`.

---

### 2.4. Làm thế nào kiểm tra Transaction, Concurrency & Event Consistency?
1. **Kiểm thử Rollback Xuyên Module (Atomicity Test trên PostgreSQL thật)**:
   - Ví dụ luồng `UsePart`: Giả lập lỗi hoặc vi phạm điều kiện sau khi `IInventoryStockContract.ExportPartForTicketAsync` đã trừ kho → xác nhận `IUnitOfWork` rollback sạch, `Inventories.QuantityOnHand` giữ nguyên giá trị ban đầu và **không** sinh dòng mồ côi trong `InventoryTransactions` hay `TicketParts`.
   - Ví dụ luồng `ConvertAppointmentToTicket`: Nếu `CreateTicketFromAppointmentAsync` ném `DeviceAlreadyHasActiveTicketException`, xác nhận `Appointment.Status` vẫn ở `Arrived` (không bị chuyển sang `Completed`).
2. **Kiểm thử Đồng bộ Pre-Commit vs Tách rời Post-Commit (`DEC-11`)**:
   - **Pre-Commit (`SLA`)**: Gọi bất kỳ API đổi trạng thái `RepairTicket` nào → truy vấn ngay DB xác nhận `TicketSLA` cũ đã `Completed` và `TicketSLA` mới đã được mở trong cùng 1 giao dịch (khớp 100% `SlaManagementScenarioTests`).
   - **Post-Commit (`Notifications`)**: Trong Unit/Integration Test, giả lập `NotificationRepository` hoặc `INotificationPusher` ném lỗi → xác nhận giao dịch chính (`DeliverTicket` / `CreateAppointment`) **vẫn commit thành công `200 OK` / `201 Created`**, không bị rollback ngược.
3. **Kiểm thử Đua tranh Đồng thời (`Concurrency Stress Test`)**:
   - Giữ nguyên `AppointmentConcurrencyScenarioTests` (5 luồng bắn song song vào slot `MaxCapacity = 2`).
   - Bổ sung kịch bản mới **`InventoryConcurrencyScenarioTests`**: Dùng `Task.WhenAll` bắn đồng thời 5 request `POST /api/tickets/{id}/parts` xuất mỗi lần `1` linh kiện trên một `Part` chỉ còn `QuantityOnHand = 2` → xác nhận nhờ `pg_advisory_xact_lock`, đúng 2 request nhận `200 OK`, 3 request nhận `409 Conflict` (`InsufficientStockException`) và tồn kho cuối cùng bằng đúng `0` (không bao giờ âm!).

---

### 2.5. Làm thế nào kiểm tra API Contract không bị thay đổi (`STR-09` & `DEC-10`)?
1. **OpenAPI / Route Snapshot Contract Test (Mới – Rất nhẹ trong `Backend.IntegrationTests`)**:
   - Trước khi tách bất kỳ Controller nào (`DEC-10`), chụp lại danh sách chuẩn hóa toàn bộ `(HttpMethod, RelativePathTemplate, AuthorizePolicies)` từ `EndpointDataSource` của ASP.NET Core (hoặc `/swagger/v1/swagger.json`) làm baseline tham chiếu.
   - Sau mỗi bước tách action từ `TicketsController`, `ServicesController`, `PublicTrackingController` sang Controller theo module, bài test tự động so khớp 1-1 tập hợp endpoints: nếu thiếu 1 route, lệch `{id:guid}` constraint, đổi HTTP verb, hoặc rơi mất `[Authorize]` / `[EnableRateLimiting]`, bài test sẽ **báo đỏ ngay lập tức**!
2. **JSON Payload & Error Format Verification**:
   - Toàn bộ 18 lớp kịch bản trong `Backend.IntegrationTests` tiếp tục deserialize phản hồi HTTP thật và kiểm tra cấu trúc `ApiErrorResponse` (`{ success, message, errors }`), Cookie `repairshop_refresh_token` và sự kiện SignalR `"ReceiveNotification"`.
3. **Kiểm chứng Quan sát Hành vi Rate Limiter (`ISS-012`)**:
   - Thiết kế 1 bài test chỉ đọc bắn 6 requests liên tiếp tới endpoint public lookup để ghi nhận thực tế trên `.NET 10` có trả `429 TooManyRequests` hay không (chỉ báo cáo kết quả cho người dùng theo đúng `DEC-ISS-HOLD`, không tự ý đổi thứ tự dòng lệnh trong `Program.cs` nếu chưa được yêu cầu).

---

### 2.6. Làm thế nào kiểm tra toàn bộ Workflow sau mỗi bước Migration?
Mỗi bước di chuyển ở Phase 2 đều phải vượt qua **Cổng Kiểm chứng 4 Bước (4-Stage Verification Gate)**:
1. **Stage 1 – Compile & Zero-Schema-Diff Gate**: Solution build `0 Error(s)`; nếu bước đó chạm vào Entity hoặc EF Configuration thì lệnh kiểm tra migration thử phải cho kết quả `Up()` / `Down()` rỗng hoàn toàn.
2. **Stage 2 – Fast Unit & Architecture Gate**: Chạy `Backend.UnitTests` (bao gồm 169+ bài test hiện có + Unit Test của module vừa tách + Architecture Tests cập nhật thêm module đó vào danh sách `MigratedModules`).
3. **Stage 3 – Targeted Module & API Contract Gate**: Chạy OpenAPI Route Snapshot Test + các kịch bản Integration Test liên quan trực tiếp đến module vừa di chuyển (trên Docker Desktop mặc định).
4. **Stage 4 – Full End-to-End Regression Gate**: Chạy trọn bộ 18+ lớp kịch bản trong `Backend.IntegrationTests` (đặc biệt `FullEndToEndScenarioTests` 17 bước xuyên suốt toàn hệ thống).

---

## 3. Quy chuẩn Vận hành với Docker Desktop Mặc định (`DEC-OPS-DOCKER` – Đã cập nhật)

> **Cập nhật Phase 2**: Người dùng đã chốt chuyển sang sử dụng **Docker Desktop mặc định** (`docker ...`), không sử dụng Docker context `kiri` nữa.

### 3.1. Quy tắc Lệnh Docker CLI
Sử dụng Docker Desktop mặc định để kiểm tra daemon và chạy Testcontainers:

```bash
# 1. Kiểm tra kết nối và trạng thái daemon Docker mặc định trước khi chạy test
docker info

# 2. Liệt kê các container đang chạy
docker ps

# 3. Nếu sử dụng Docker Compose cho môi trường kiểm thử phụ trợ
docker compose -f <compose-file> up -d
docker logs <container-name>
docker compose -f <compose-file> down
```

### 3.2. Cấu hình `Testcontainers.PostgreSql`
`CustomWebApplicationFactory` khởi tạo container `postgres:16-alpine` bằng `new PostgreSqlBuilder("postgres:16-alpine")` (xóa warning `CS0618`) và kết nối trực tiếp tới Docker Desktop daemon mặc định:

```powershell
# Chạy kiểm thử tích hợp (kèm cờ MSBuild an toàn trên môi trường Windows)
dotnet test tests/Backend.IntegrationTests/Backend.IntegrationTests.csproj --logger "console;verbosity=normal" -m:1 -p:UseSharedCompilation=false -nodeReuse:false
```

### 3.3. Quy tắc An toàn Môi trường & Dữ liệu
- **Tuyệt đối không chạy kiểm thử phá hủy (destructive tests) lên cơ sở dữ liệu phát triển/thật** (container test luôn cô lập hoàn toàn trên DB tạm `repairshop_test` do Testcontainers tự tạo và tự hủy trong `DisposeAsync()`).
- **Không tự ý xóa bất kỳ container hay volume nào không thuộc phiên Testcontainers vừa chạy** (cấm tuyệt đối các lệnh như `docker system prune`, `docker volume prune` hay xóa container đang chạy sẵn của người dùng).
- Trong mọi báo cáo thực thi ở Phase 2, phải ghi rõ: *(1) Đã chạy Integration Test hay chưa, (2) Docker daemon mặc định kết nối thành công chưa, và (3) Số lượng chính xác Passed / Failed / Skipped*.

---

## 4. Cải thiện Cô lập Dữ liệu Giữa Các Lớp Kịch bản Integration Tests

Trong `TESTING_OVERVIEW.md` (Mục 3.1), cả 18 lớp kịch bản hiện chia sẻ chung 1 `IntegrationTestCollection` và tích lũy dữ liệu nối tiếp nhau. Để tránh rủi ro nhiễu dữ liệu khi bổ sung Module Integration Tests mới mà vẫn giữ tốc độ chạy nhanh (chỉ khởi động container PostgreSQL 1 lần):
- **Giữ nguyên 18 lớp kịch bản E2E hiện có** chạy ổn định trên `CustomWebApplicationFactory` chung để không làm gãy bất kỳ giả định seed nào đang hoạt động.
- Đối với các **Module Integration Tests mới**, sử dụng mã định danh duy nhất cho mỗi bài test (unique `Phone`, `Email`, `Sku`, `SerialNumber`) để các bài test hoàn toàn độc lập với thứ tự chạy mà không cần gọi lệnh `TRUNCATE` xóa mất dữ liệu seed nền (`Roles`, `RepairStatuses`, `TimeSlotConfigs`, `SLAPolicies`).
