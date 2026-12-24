# INTER-MODULE COMMUNICATION DESIGN – REPAIRSHOP BACKEND

> **Bước thực hiện**: CHECKLIST 4 – Inter-module Communication Design  
> **Trạng thái**: Approved (Đã phê duyệt Phương án A cho `UNR-005` / `CNF-002` → `DEC-11`)  
> **Tài liệu đầu vào**:
> - [PHASE_1_DECISION_BASELINE.md](./PHASE_1_DECISION_BASELINE.md) (`Approved` – gồm `STR-01`..`STR-10`, `DEC-01`..`DEC-10`)
> - [CURRENT_ARCHITECTURE_ASSESSMENT.md](./CURRENT_ARCHITECTURE_ASSESSMENT.md) (`Approved` – giải quyết `ARC-006`, `ARC-007`, `ARC-008`)
> - [TARGET_MODULE_BOUNDARIES.md](./TARGET_MODULE_BOUNDARIES.md) (`Approved`)
> - [MODULE_DEPENDENCY_RULES.md](./MODULE_DEPENDENCY_RULES.md) (`Approved` – Bảng 18-Module DAG Allowlist)
> - [REQUEST_FLOW.md](../discovery/REQUEST_FLOW.md), [INTEGRATION_MAP.md](../discovery/INTEGRATION_MAP.md), [DEPENDENCY_MAP.md](../discovery/DEPENDENCY_MAP.md).

---

## 1. Triết lý Giao tiếp Liên Module trong RepairShop

RepairShop là một **Modular Monolith chạy trong cùng một tiến trình ASP.NET Core (`.NET 10`) trên một PostgreSQL database duy nhất** (`STR-06`, `STR-07`). Do đó, thiết kế giao tiếp liên module tuân thủ 4 nguyên tắc thực dụng:

1. **Không mặc định mọi thứ phải dùng Event**: Những tương tác cần câu trả lời tức thời (kiểm tra khách hàng tồn tại, lấy đơn giá linh kiện/dịch vụ, trừ tồn kho và nhận lại giá vốn ngay trong thao tác) phải dùng **gọi hàm đồng bộ qua hợp đồng công khai (`Contracts`)** để giữ luồng code tường minh, dễ debug và nhất quán.
2. **Không đưa Message Broker ngoài (Kafka/RabbitMQ) hay HTTP nội bộ vào giữa các modules** (tuân thủ Mục 4.3 – Chống Overengineering).
3. **Chỉ dùng Event khi cần đảo ngược sự phụ thuộc hoặc tách rời phản ứng phụ (Side-effects)**: Điển hình là gỡ hook ẩn `TicketSLA` khỏi `AppDbContext`, gỡ lời gọi trực tiếp `INotificationService` khỏi các module lõi (`ISS-005`), và phá vỡ vòng lặp liên kết SĐT giữa `Identity` ↔ `Customers` ↔ `Appointments`.
4. **Tuân thủ tuyệt đối Bảng 18-Module DAG Allowlist**: Mọi lời gọi đồng bộ chỉ đi từ module có chỉ số topo cao xuống `*.Contracts` của module có chỉ số topo thấp hơn.

---

## 2. Phân tích & Quy tắc Sử dụng 5 Phương thức Giao tiếp

### 2.1. Phương thức 1: Direct Public Interface (`I<Module>*Contract`)
Là các C# interface công khai đặt trong `RepairShop.Application.Modules.<TargetModule>.Contracts` và được triển khai bởi một `internal sealed class` trong `<TargetModule>.Application/Services/` (hoặc `<TargetModule>.Infrastructure`), đăng ký `Scoped` qua DI.

1. **Khi nào sử dụng?**:
   - Module gọi (Caller) cần **tra cứu dữ liệu tham chiếu tức thời** (theo ID hoặc theo lô IDs) từ module cấp dưới trên đồ thị DAG (ví dụ: `Quotes` gọi `IServiceCatalogContract.GetByIdsAsync` và `IInventoryReadContract.GetPartsByIdsAsync`; `Tickets` gọi `IDeviceLookupContract` & `ICustomerLookupContract`).
   - Caller cần yêu cầu module đích **kiểm tra điều kiện hoặc thực thi một hành động miền đồng bộ** có trả kết quả ngay (ví dụ: `Quotes` gọi `ITicketWorkflowContract.SubmitQuoteAsync` để chuyển phiếu sang `WAITING_APPROVAL`; `Tickets` gọi `IInventoryStockContract.ExportPartForTicketAsync`).
2. **Khi nào KHÔNG sử dụng?**:
   - Khi tạo ra phụ thuộc ngược chiều DAG (Module cấp dưới gọi lên Module cấp trên).
   - Khi bên phát sinh sự kiện không cần biết (và không nên quan tâm) có bao nhiêu module phụ trợ sẽ phản ứng theo sau (ví dụ gửi thông báo hoặc ghi nhận SLA).
   - Không bao giờ dùng để truyền hoặc trả về **Domain Entity** hay `IQueryable<T>`.
3. **Module nào sở hữu dữ liệu?**: Module cung cấp interface (`TargetModule`) giữ toàn quyền đọc/ghi bảng dữ liệu của mình; dữ liệu qua ranh giới luôn là **immutable Contract DTO** (`record`).
4. **Ai chịu trách nhiệm điều phối?**: Command/Query Handler của `CallerModule`.
5. **Cơ chế xử lý lỗi?**: Ném trực tiếp các ngoại lệ chuẩn hóa (`NotFoundException`, `ForbiddenException`, `DomainException` hoặc `ConflictException` như `InsufficientStockException`) lên call stack để Caller hoặc `ExceptionHandlingMiddleware` xử lý tức thời.
6. **Cơ chế transaction?**: Chia sẻ cùng phiên làm việc (scoped `AppDbContext` / transaction hiện hành của `IUnitOfWork` nếu có).
7. **Khả năng kiểm thử?**: Rất cao — Unit Test của `CallerModule` chỉ cần mock đúng 1 interface `I<Target>Contract` thay vì phải mock 3–4 internal repositories và dựng giả toàn bộ đồ thị Entity của module khác như hiện tại.
8. **Trade-offs**:
   - *Ưu điểm*: Đơn giản, hiệu năng cao nhất (gọi hàm in-memory, 0 overhead serialization), stack trace liền mạch, đảm bảo tính nhất quán tức thời.
   - *Nhược điểm*: Tạo phụ thuộc biên dịch một chiều từ `CallerModule` tới `TargetModule.Contracts` và gắn kết thời gian thực thi (temporal coupling).

---

### 2.2. Phương thức 2: Module Contracts & Inverted Ports (Dependency Inversion Contracts)
Mở rộng của khái niệm `Module Contracts` cho bài toán đặc thù: **Module cấp dưới sở hữu quy trình gốc nhưng cần kiểm tra một cổng điều kiện (Gate) hoặc làm giàu dữ liệu đọc từ Module cấp trên mà không được phép tạo vòng lặp phụ thuộc**. Interface (Port) được định nghĩa ngay trong `<LowerModule>.Contracts/Ports/`, còn class triển khai đặt trong `<HigherModule>`.

1. **Khi nào sử dụng?**:
   - Đúng **5 điểm nghẽn đảo chiều** đã xác minh tại RepairShop:
     1. `ITicketInspectionGate` (khai báo ở `Tickets.Contracts`, cài đặt ở `Inspections`): `PassQualityCheckCommandHandler` kiểm tra đã hoàn tất 3 checklist QA chưa.
     2. `ITicketInvoiceLookup` (khai báo ở `Tickets.Contracts`, cài đặt ở `Billing`): `DeliverTicketCommandHandler` kiểm tra hóa đơn đã thanh toán chưa và `GetTicketByIdQuery` điền trường `Invoice` trong `TicketResponse`.
     3. `ITicketReviewLookup` (khai báo ở `Tickets.Contracts`, cài đặt ở `Reviews`): `GetTicketByIdQuery` điền trường `Review` trong `TicketResponse`.
     4. `IDeviceActiveTicketLookup` (khai báo ở `Devices.Contracts`, cài đặt ở `Tickets`): `GetDevicesByCustomerQuery` điền cờ `IsConvertTicket`.
     5. `IServiceRatingLookup` (khai báo ở `Catalog.Contracts`, cài đặt ở `Reviews`): `GetServicesQuery` điền điểm đánh giá trung bình của từng dịch vụ.
2. **Khi nào KHÔNG sử dụng?**:
   - Không dùng tràn lan nếu chiều gọi tự nhiên đã xuôi theo DAG (`HigherModule → LowerModule.Contracts`).
   - Không dùng để thay đổi dữ liệu dây chuyền sang nhiều module (hãy dùng Event).
3. **Module nào sở hữu dữ liệu?**: Module cài đặt Port (`HigherModule`: `Inspections`, `Billing`, `Reviews`, `Tickets`) sở hữu dữ liệu bảng của mình và tự truy vấn kho lưu trữ nội bộ để trả lời Port.
4. **Ai chịu trách nhiệm điều phối?**: Handler của `LowerModule` gọi vào Port thông qua DI abstraction; Composition Root lắp ghép bản cài đặt lúc khởi động.
5. **Cơ chế xử lý lỗi?**: Bản cài đặt Port ném `DomainException` khi vi phạm điều kiện cổng (ví dụ chưa đủ 3 checklist QA hoặc hóa đơn chưa thanh toán), bảo toàn y nguyên mã lỗi HTTP `400 BadRequest` hiện tại.
6. **Cơ chế transaction?**: Đọc trực tiếp trên cùng kết nối/transaction hiện hành.
7. **Khả năng kiểm thử?**: Rất dễ mock Port trong Unit Test của `Tickets`, `Devices`, `Catalog`; có thể kiểm thử `Tickets` hoàn toàn độc lập mà không cần nạp `Billing` hay `Inspections`.
8. **Trade-offs**:
   - *Ưu điểm*: Xóa sạch 100% chu trình phụ thuộc vòng mà vẫn giữ nguyên vẹn JSON contract phức tạp như `TicketResponse` và `ServiceResponse`.
   - *Nhược điểm*: Tăng một bước gián tiếp khi đọc code ("Go to Implementation" thay vì thấy ngay class cụ thể).

---

### 2.3. Phương thức 3: Application-level Coordination (Cross-Module Use Case Orchestration)
Một Command Handler (hoặc Query Handler ở Tier 4 như `Reports`, `AIAdvisory`) đóng vai trò **nhạc trưởng (Orchestrator)**, mở giao dịch `IUnitOfWork` (đối với luồng ghi) và tuần tự gọi các `Contracts` của 2–3 modules liên quan để hoàn tất một nghiệp vụ xuyên module.

1. **Khi nào sử dụng?**:
   - Khi một thao tác của người dùng đòi hỏi **cập nhật nguyên tử (atomic all-or-nothing)** dữ liệu thuộc 2 modules khác nhau và kết quả bước 1 là đầu vào trực tiếp của bước 2.
   - Các trường hợp tiêu biểu tại RepairShop:
     - `ConvertAppointmentToTicketCommandHandler` (`Appointments`): Khóa `AcquireConversionLockAsync` → gọi `ITicketWorkflowContract.CreateTicketFromAppointmentAsync(...)` (`Tickets`) → đánh dấu `appointment.MarkComplete()` trong cùng 1 `IUnitOfWork`.
     - `UsePartCommandHandler` (`Tickets`): Kiểm tra phiếu ở `IN_REPAIR` → gọi `IInventoryStockContract.ExportPartForTicketAsync(...)` (`Inventory` trừ `QuantityOnHand` & thêm `InventoryTransaction`) → nhận lại `(UnitPrice, CostPrice)` để tạo `TicketPart` (`Tickets`) trong cùng 1 `IUnitOfWork`.
     - `CreateWarrantyClaimCommandHandler` (`Warranty`): Kiểm tra hạn bảo hành → kiểm tra phiếu gốc qua `Tickets.Contracts` → gọi `IAppointmentBookingContract.CreateWarrantyAppointmentAsync(...)` (`Appointments`).
2. **Khi nào KHÔNG sử dụng?**:
   - Không biến một Handler thành "siêu điều phối" gọi quá 3 modules cho các tác vụ phụ không nằm trên đường găng (như gửi thông báo hay cập nhật thống kê).
   - Cấm tuyệt đối Handler của Module A gửi trực tiếp `Internal Command` của Module B qua `IMediator.Send` nếu Command đó không thuộc `Contracts` công khai (thay thế 3 điểm gọi `IMediator.Send` chéo hiện tại bằng phương thức trên `*.Contracts` tường minh!).
3. **Module nào sở hữu dữ liệu?**: Mỗi module được gọi chỉ tự sửa bảng dữ liệu do chính nó sở hữu; Orchestrator không bao giờ chạm vào `I*Repository` của module kia.
4. **Ai chịu trách nhiệm điều phối?**: Handler sở hữu hành động nghiệp vụ khởi phát (nằm ở module tầng cao hơn trên DAG).
5. **Cơ chế xử lý lỗi?**: Bất kỳ module nào ném ngoại lệ sẽ tự động hủy bỏ (rollback) toàn bộ các thay đổi trước đó nhờ `IUnitOfWork`.
6. **Cơ chế transaction?**: Bọc tường minh bằng `await _unitOfWork.ExecuteInTransactionAsync(...)` (tương thích `NpgsqlRetryingExecutionStrategy`).
7. **Khả năng kiểm thử?**: Kiểm thử luồng điều phối bằng Unit Test (mock `IUnitOfWork` + các `Contracts`) và xác nhận tính nguyên tử rollback bằng Integration Test trên PostgreSQL container.
8. **Trade-offs**:
   - *Ưu điểm*: Đảm bảo ACID tuyệt đối không cần Saga phức tạp; luồng thực thi tuyến tính dễ đọc từ trên xuống dưới.
   - *Nhược điểm*: Thời gian giữ DB lock/transaction kéo dài bằng tổng thời gian các bước con (cần tuyệt đối tránh gọi HTTP ngoài như Cloudinary/FastAPI bên trong `ExecuteInTransactionAsync`!).

---

### 2.4. Phương thức 4: Domain Events (`IDomainEvent`)
Sự kiện miền **thuần túy nội bộ bên trong một Bounded Context duy nhất**, được ghi nhận vào danh sách `BaseEntity.DomainEvents` ngay khi một Aggregate Root thay đổi trạng thái hợp lệ.

1. **Khi nào sử dụng?**:
   - Khi một thay đổi trạng thái quan trọng trên Aggregate Root (như `RepairTicket` mới tạo hoặc chuyển `StatusId`) cần kích hoạt phản ứng nội bộ hoặc cần được tầng `Application` của chính module đó bắt lấy để dịch sang `Integration Event` phát ra ngoài một cách nhất quán mọi lúc (dù trạng thái phiếu được đổi từ bất kỳ Handler nào trong số 8 Handlers chuyển trạng thái của `Tickets`!).
2. **Khi nào KHÔNG sử dụng?**:
   - **Cấm dùng `Domain Event` để giao tiếp trực tiếp sang Module khác!** (Theo `MODULE_DEPENDENCY_RULES.md` Mục 1.1, Module B bị cấm nhìn thấy `RepairShop.Domain.Modules.<ModuleA>.Events.*`).
3. **Module nào sở hữu dữ liệu?**: 100% thuộc Module chứa Aggregate Root phát sự kiện.
4. **Ai chịu trách nhiệm điều phối?**: `AppDbContext.SaveChangesAsync()` thu thập `DomainEvents` từ các `BaseEntity` đang tracked và dispatch qua `IPublisher` (`MediatR`) ngay bên trong phạm vi lưu dữ liệu.
5. **Cơ chế xử lý lỗi?**: Chạy đồng bộ cùng luồng; nếu Domain Event Handler ném ngoại lệ, toàn bộ thao tác `SaveChangesAsync()` / transaction hiện tại bị rollback.
6. **Cơ chế transaction?**: **Luôn luôn nằm trong cùng Database Transaction** với thay đổi của Aggregate Root.
7. **Khả năng kiểm thử?**: Unit Test trên Aggregate Root có thể assert trực tiếp `Assert.Contains(ticket.DomainEvents, e => e is TicketStatusChangedDomainEvent)` mà không cần bất kỳ mock nào.
8. **Trade-offs**:
   - *Ưu điểm*: Không bao giờ bỏ sót sự kiện khi có nhiều Command cùng đổi trạng thái 1 thực thể (ví dụ `AssignTechnician`, `StartDiagnosis`, `ApproveQuote`, `PassQualityCheck`, `DeliverTicket` đều gọi chung hàm chuyển trạng thái của `RepairTicket` → tự động sinh `TicketStatusChangedDomainEvent`!).
   - *Nhược điểm*: Nếu lạm dụng dây chuyền nhiều tầng sẽ làm luồng `SaveChangesAsync` khó lần dấu hơn gọi hàm trực tiếp; do đó tại RepairShop chỉ dùng có chọn lọc cho các sự kiện chuyển trạng thái cốt lõi.

---

### 2.5. Phương thức 5: In-process Integration Events (`IIntegrationEvent`)
Là các `public sealed record` cài đặt `IIntegrationEvent` (kế thừa `MediatR.INotification`), đặt trong `RepairShop.Application.Modules.<SourceModule>.Contracts/Events/` để thông báo một sự thật nghiệp vụ đã xảy ra cho các module khác đăng ký lắng nghe (`INotificationHandler<TEvent>`).

Để giải quyết trọn vẹn cả hai bài toán thực tế của RepairShop (vừa cần ACID cho `SLA`/liên kết SĐT, vừa cần tách rời sau commit cho `Notifications` theo `ISS-005`), hệ thống phân tách rõ **2 chế độ phát Integration Event**:

- **5A. Pre-Commit (In-Transaction) Integration Event**:
  - Phát ngay trước khi đóng transaction chính:
    1. `TicketCreatedIntegrationEvent` & `TicketStatusChangedIntegrationEvent` (`Tickets` → `SLA` tự động tạo/hoàn thành `TicketSLA`, thay thế hoàn toàn hook ngầm trong `AppDbContext` – `ARC-007`).
    2. `UserRegisteredIntegrationEvent` (`Identity` → `Customers` tự động `LinkUser` theo SĐT).
    3. `CustomerCreatedIntegrationEvent` (`Customers` → `Appointments` backfill `CustomerId` cho các lịch hẹn cũ cùng SĐT).
- **5B. Post-Commit Integration Event**:
  - Được xếp vào hàng đợi tạm trong scope (`IPostCommitEventBuffer` / phát ngay sau khi `SaveChangesAsync` hoặc `ExecuteInTransactionAsync` đã commit xong):
    - Toàn bộ các sự kiện kích hoạt thông báo người dùng từ `Tickets`, `Quotes`, `Appointments`, `SLA` sang module `Notifications`!

1. **Khi nào sử dụng?**:
   - Khi Module nguồn (ví dụ `Identity`, `Customers`, `Tickets`, `Quotes`, `Appointments`) cần thông báo kết quả cho các module ở tầng cao hơn hoặc module phụ trợ (`Customers`, `Appointments`, `SLA`, `Notifications`) mà **không được phép biết hay phụ thuộc vào người nhận**.
2. **Khi nào KHÔNG sử dụng?**:
   - Khi Caller cần nhận giá trị trả về từ người nhận để quyết định bước tiếp theo.
3. **Module nào sở hữu dữ liệu?**: Mỗi Subscriber tự cập nhật bảng dữ liệu riêng của module mình thông qua repository nội bộ của chính nó.
4. **Ai chịu trách nhiệm điều phối?**: Cơ chế `MediatR` `IPublisher` kết hợp bộ điều phối sự kiện của `UnitOfWork` / `AppDbContext` (chi tiết lựa chọn kỹ thuật tại Mục 3 bên dưới).
5. **Cơ chế xử lý lỗi?**:
   - Với **5A (Pre-Commit)**: Lỗi ở Subscriber làm rollback toàn bộ transaction để giữ bất biến dữ liệu (ví dụ `RepairTicket` và `TicketSLA` luôn đồng bộ 100%).
   - Với **5B (Post-Commit)**: Giao dịch chính đã commit an toàn vào PostgreSQL; mỗi Subscriber (`Notifications`) được bọc `try/catch` + `LogError` độc lập để lỗi tạo thông báo hoặc rớt kết nối SignalR **không bao giờ** làm hỏng kết quả HTTP trả về cho người dùng nghiệp vụ chính!
6. **Cơ chế transaction?**: `5A` chia sẻ cùng DB transaction với Publisher; `5B` chạy trong transaction ngắn riêng biệt sau khi transaction chính đã commit.
7. **Khả năng kiểm thử?**: Có thể test Publisher độc lập (xác nhận event được phát ra với đúng payload) và test từng EventHandler của `SLA` / `Notifications` độc lập bằng cách truyền thẳng record Event vào `Handle(...)`.
8. **Trade-offs**:
   - *Ưu điểm*: Đạt mức Low Coupling cao nhất giữa các modules; dễ dàng thêm người nghe mới mà không sửa 1 dòng code nào của module nguồn.
   - *Nhược điểm*: Với chế độ `5B` (Post-Commit trong bộ nhớ), nếu tiến trình máy chủ sập nguồn đúng vào vài mili-giây sau khi commit DB nhưng trước khi lưu xong `Notification`, thông báo đó có thể bị mất (xem so sánh với Outbox ở Mục 3).

---

## 3. Đề xuất Giải quyết `UNR-005` / `CNF-002`: In-Process Dispatcher vs Transactional Outbox

Trong `PHASE_1_DECISION_BASELINE.md` (`CNF-002`), chúng ta đã ghi nhận sự căng thẳng giữa ghi chú gợi ý *Outbox Pattern* (`ISS-005`) với nguyên tắc **bảo toàn schema PostgreSQL hiện tại / không thêm hạ tầng thừa** (`STR-06`, Mục 4.3). Dưới đây là bảng phân tích để chốt phương án:

| Tiêu chí | Phương án A (Khuyến nghị): **Two-Phase In-Process Event Dispatcher (Không đổi DB Schema)** | Phương án B: **Transactional Outbox (`OutboxMessages` Table + Background Polling Worker)** |
|---|---|---|
| **Cơ chế hoạt động** | - Sự kiện `5A` (SLA, Link SĐT) chạy đồng bộ trong cùng DB transaction.<br>- Sự kiện `5B` (Notifications) được giữ trong bộ đệm theo HTTP/Worker Scope và phát ngay lập tức trong bộ nhớ ngay sau khi DB transaction vừa `CommitAsync()` xong. | Khi lưu nghiệp vụ chính, tuần tự hóa JSON các sự kiện `5B` ghi vào bảng mới `OutboxMessages` trong cùng transaction. Một `BackgroundService` mới quét bảng này mỗi vài giây để tạo `Notification` và đẩy SignalR. |
| **Tác động Database Schema** | **0 thay đổi schema** (tuân thủ 100% `STR-06`, không cần migration tạo bảng mới). | **Bắt buộc tạo bảng mới `OutboxMessages`** + index + cơ chế dọn rác bản ghi cũ. |
| **Độ trễ Thông báo Realtime** | **Tức thời (< 5ms)** — bảo toàn 100% kỳ vọng của `SignalRRealtimeScenarioTests` và `AppointmentNotificationScenarioTests` hiện tại (test chờ nhận SignalR ngay sau HTTP response!). | Trễ theo chu kỳ polling (1–5 giây), có nguy cơ làm **fail hoặc flaky** các Integration Tests hiện hữu đang kiểm tra `Notification` tồn tại ngay sau khi API trả về `200 OK`! |
| **Độ tin cậy & Rủi ro** | Đủ tin cậy cho Modular Monolith không gọi broker ngoài; chỉ mất thông báo phụ nếu toàn bộ OS/process crash đúng mili-giây giữa commit chính và lệnh insert `Notifications` ngay kế tiếp trên cùng PostgreSQL local/LAN. | Đảm bảo *At-least-once delivery* ngay cả khi sập nguồn giữa chừng, nhưng đòi hỏi xử lý idempotency phức tạp hơn cho tất cả handlers. |

> **Đề xuất (`UNR-005` – Chờ xác nhận)**: Chọn **Phương án A (Two-Phase In-Process Event Dispatcher – Không tạo bảng `OutboxMessages`)** vì giải quyết triệt để lỗi flush sớm `ISS-005` & coupling trực tiếp, giữ độ trễ realtime tức thời cho toàn bộ Integration Tests hiện có, và tuân thủ nghiêm ngặt nguyên tắc không đổi schema DB & không overengineer. *(Thiết kế interface `IIntegrationEventPublisher` đủ sạch để nếu tương lai hệ thống tách Microservices thực sự mới thay implementation sang Outbox mà không sửa code của các modules).*

---

## 4. Phân biệt Rạch ròi: Domain Event vs Integration Event vs Notification vs SignalR Message

Bốn khái niệm này **tuyệt đối không được đồng nhất** trong thiết kế và đặt tên class:

| Thuộc tính đối chiếu | 1. Domain Event | 2. Integration Event | 3. Notification | 4. SignalR Message |
|---|---|---|---|---|
| **Bản chất kiến trúc** | Sự kiện thay đổi trạng thái nội tại của một Aggregate Root. | Thông điệp hợp đồng công bố một sự kiện nghiệp vụ liên module. | **Thực thể dữ liệu bền vững** đại diện một mục trong hộp thư thông báo của người dùng. | **Gói tin truyền tải mạng thời gian thực** qua WebSocket tới trình duyệt. |
| **Phạm vi hiển thị** | **Private** bên trong 1 Module (`Domain.Modules.<M>.Events`). | **Public** giữa các Modules (`Application.Modules.<M>.Contracts.Events`). | **Private Entity** thuộc độc quyền Module `Notifications` (`Domain.Modules.Notifications`). | Biên giao tiếp **API → Frontend** (`Backend.API/Hubs/`). |
| **Có lưu vào PostgreSQL?** | **Không** (chỉ sống trên RAM trong `BaseEntity.DomainEvents`). | **Không** (theo PA.A In-process). | **CÓ** — lưu vào bảng `Notifications` (`IsRead`, `CreatedAt`...). | **Không** (ephemeral — gửi xong là hết). |
| **Số lượng sinh ra từ 1 hành động** | 1 sự kiện gắn với thay đổi trên thực thể. | 0 hoặc 1 sự kiện phát ra ranh giới module. | **0, 1 hoặc N bản ghi**: `0` nếu khách vãng lai chưa có `UserId`; `1` nếu báo cho 1 khách/KTV; `N` nếu báo cho toàn bộ `Receptionist`/`Admin`. | Tối đa bằng số kết nối WebSocket đang mở của những `UserId` tương ứng. |
| **Khi người dùng Offline?** | Không phụ thuộc online/offline. | Không phụ thuộc online/offline. | **Vẫn được lưu đầy đủ trong DB** để khi user đăng nhập lại gọi `GET /api/notifications` vẫn thấy. | Không có socket nhận; không báo lỗi. |
| **Chiến lược xử lý lỗi** | Ném lỗi → **Rollback** transaction nghiệp vụ. | Pre-commit: Rollback; Post-commit: Log lỗi độc lập, không rollback nghiệp vụ đã lưu. | Nếu lưu DB lỗi ở bước Post-commit → Log Error, giữ nguyên kết quả nghiệp vụ gốc. | Bọc `try/catch` → chỉ `LogWarning`, **giữ nguyên bản ghi `Notification` đã lưu trong DB**. |
| **Ví dụ cụ thể tại RepairShop** | `TicketStatusChangedDomainEvent` (khi `RepairTicket` chuyển sang `READY_FOR_PICKUP`). | `TicketReadyForPickupIntegrationEvent(TicketId, TicketCode, CustomerId)`. | Bản ghi dòng bảng `Notifications` với `Type = "TicketReadyForPickup"`, `UserId = customer.UserId`. | Sự kiện WebSocket `"ReceiveNotification"` đẩy JSON payload xuống kênh `user:{userId}`. |

```mermaid
flowchart LR
    DOM["1. Domain Event\nTicketStatusChangedDomainEvent\n(Private inside Tickets)"]
    INT_SYNC["2a. Pre-Commit Integration Event\nTicketStatusChangedIntegrationEvent\n(Tickets.Contracts -> SLA)"]
    INT_POST["2b. Post-Commit Integration Event\nTicketReadyForPickupIntegrationEvent\n(Tickets.Contracts -> Notifications)"]
    NTF_DB["3. Notification Entity\nINSERT INTO Notifications\n(Owned by Notifications Module)"]
    SIG["4. SignalR Message\nHub 'ReceiveNotification'\n(WebSocket to React Client)"]

    DOM -->|"Same DB Tx"| INT_SYNC
    DOM -->|"Queued until Commit"| INT_POST
    INT_POST -->|"If Customer has UserId"| NTF_DB
    NTF_DB -->|"Best-effort realtime push"| SIG
```

---

## 5. Bảng Ánh xạ Toàn bộ Tương tác Liên Module tại RepairShop

| Module Gọi / Phát | Module Đích / Nghe | Tình huống Nghiệp vụ | Cơ chế Hiện tại (Coupled) | Cơ chế Đích Được Chọn |
|---|---|---|---|---|
| `Identity` | `Customers` | Tự động liên kết `Customer` vãng lai trùng SĐT khi đăng ký `User` | Inject `ICustomerRepository` | **Pre-Commit Integration Event** (`UserRegisteredIntegrationEvent`) |
| `Customers` | `Identity` | Kiểm tra/liên kết `User` khi lễ tân tạo hồ sơ `Customer` | Inject `IUserRepository` | **Direct Public Interface** (`IUserLookupContract`) |
| `Customers` | `Appointments` | Backfill `CustomerId` vào lịch hẹn cũ cùng SĐT | Inject `IAppointmentRepository` | **Pre-Commit Integration Event** (`CustomerCreatedIntegrationEvent`) |
| `Devices` | `Customers` | Kiểm tra khách hàng tồn tại khi thêm thiết bị | Inject `ICustomerRepository` | **Direct Public Interface** (`ICustomerLookupContract`) |
| `Devices` | `Tickets` | Hiển thị cờ `IsConvertTicket` trong danh sách thiết bị | Inject `IRepairTicketRepository` | **Inverted Port** (`IDeviceActiveTicketLookup` đặt ở `Devices.Contracts`, `Tickets` cài đặt) |
| `Catalog` | `Reviews` | Hiển thị điểm sao trung bình trên danh sách `Service` | SQL JOIN 5 bảng trong `ServiceRepository` | **Inverted Port** (`IServiceRatingLookup` đặt ở `Catalog.Contracts`, `Reviews` cài đặt batch) |
| `Tickets` | `Customers`, `Devices`, `Identity`, `Catalog`, `Diagnostics` | Kiểm tra sở hữu máy, role KTV, triệu chứng & dịch vụ gợi ý | Inject 5 internal repositories | **Direct Public Interfaces** (`ICustomerLookupContract`, `IDeviceLookupContract`, `IUserLookupContract`, `IServiceCatalogContract`, `IDiagnosisSymptomContract`) |
| `Tickets` | `Inventory` | Kiểm tra tồn kho lúc chẩn đoán & xuất linh kiện lúc sửa (`UsePart`) | Gọi `ticket.UsePart` + `internal InventoryTransaction` | **Application Coordination + Contract** (`IInventoryReadContract`, `IInventoryStockContract.ExportPartForTicketAsync`) |
| `Tickets` | `Inspections`, `Billing`, `Reviews` | Kiểm tra đủ 3 checklist QA (`PassQualityCheck`), hóa đơn đã thu tiền (`DeliverTicket`) & ghép `TicketResponse` | Gọi `IInspectionRepository` & navigation `ticket.Invoice` / `ticket.Review` | **Inverted Ports** (`ITicketInspectionGate`, `ITicketInvoiceLookup`, `ITicketReviewLookup` tại `Tickets.Contracts`) |
| `Tickets` | `SLA` | Đóng `TicketSLA` bước cũ & mở `TicketSLA` bước mới khi đổi trạng thái | Hook ngầm trong `AppDbContext.SaveChangesAsync` | **Domain Event → Pre-Commit Integration Event** (`TicketCreatedIntegrationEvent`, `TicketStatusChangedIntegrationEvent`) |
| `Inspections` | `Tickets` | Kiểm tra quyền truy cập phiếu & lấy `DeviceType` của phiếu | Inject `IRepairTicketRepository` + `TicketAccessGuard` | **Direct Public Interface** (`ITicketLookupContract.GetAccessContextAsync`) |
| `Quotes` | `Tickets`, `Catalog`, `Inventory`, `Customers` | Lập báo giá (snapshot giá) & chuyển trạng thái phiếu khi lập/duyệt/từ chối | Sửa trực tiếp `RepairTicket` entity + inject 5 repos | **Application Coordination + Contracts** (`ITicketWorkflowContract`, `IServiceCatalogContract`, `IInventoryReadContract`, `ICustomerLookupContract`) |
| `Billing` | `Tickets`, `Quotes` | Tạo hóa đơn từ báo giá `Approved` cho phiếu `READY_FOR_PICKUP` | Gọi `ticket.CreateInvoice` (`internal`) + `TrackNewInvoice` | **Direct Public Interfaces** (`ITicketLookupContract`, `IQuoteLookupContract`) + tự lưu qua `IInvoiceRepository` |
| `Appointments` | `Tickets`, `Customers` | Chuyển lịch hẹn đã `Arrived` thành phiếu sửa chữa mới | `IMediator.Send(CreateTicketCommand)` + `IRepairTicketRepository` | **Application Coordination + Contract** (`ITicketWorkflowContract.CreateTicketFromAppointmentAsync`) |
| `Warranty` | `Tickets`, `Appointments`, `Customers` | Cấp bảo hành sau bàn giao & tạo lịch hẹn bảo hành tái sửa | Gọi `ticket.CreateWarranty` + `IMediator.Send(CreateAppointmentCommand)` | **Application Coordination + Contracts** (`ITicketLookupContract`, `IAppointmentBookingContract`) |
| `Reviews` | `Tickets`, `Quotes`, `Catalog`, `Customers` | Tạo đánh giá cho phiếu `DELIVERED` & lọc đánh giá theo dịch vụ | Gọi `ticket.CreateReview` + `TrackNewReview` | **Direct Public Interfaces** (`ITicketLookupContract`, `IQuoteLookupContract`, `ICustomerLookupContract`) |
| `Tickets`, `Quotes`, `Appointments`, `SLA` | `Notifications` | Gửi thông báo cho khách hàng, lễ tân, kỹ thuật viên, admin | Gọi trực tiếp `INotificationService` + `TicketNotificationHelper` | **Post-Commit Integration Events** (ngắn hạn cho phép quá độ qua `INotificationContract` theo từng bước migration) |
| `Reports`, `AIAdvisory` | Nhiều modules | Tổng hợp báo cáo quản trị & gom context tư vấn AI | Truy vấn trực tiếp `AppDbContext` xuyên 7–8 bảng | **Batch Read Contracts** *(kết hợp chiến lược Read Projection tại Checklist 5 – `UNR-007`)* |

---

## 6. Sequence Diagrams cho Các Workflow Liên Module Trọng yếu

### 6.1. Workflow 1: Chuyển Lịch hẹn sang Phiếu Sửa chữa & Khởi tạo `TicketSLA` Nguyên tử

```mermaid
sequenceDiagram
    participant API as AppointmentsController
    participant AH as ConvertAppointmentToTicketHandler\n(Appointments)
    participant UoW as IUnitOfWork (Shared)
    participant TC as ITicketWorkflowContract\n(Tickets)
    participant CD as Customers & Devices Contracts
    participant SLA as TicketSlaEventHandler\n(SLA)
    participant PG as PostgreSQL

    API->>AH: Send(ConvertAppointmentToTicketCommand)
    AH->>UoW: ExecuteInTransactionAsync()
    UoW->>PG: BEGIN TRANSACTION
    AH->>PG: AcquireConversionLockAsync (pg_advisory_xact_lock)
    AH->>AH: Verify Status == Arrived & HandledByUserId
    AH->>TC: CreateTicketFromAppointmentAsync(dto)
    TC->>CD: VerifyCustomerAndDeviceOwnershipAsync()
    TC->>TC: new RepairTicket(CHECKED_IN) + Raise TicketCreatedDomainEvent
    TC->>PG: SaveChangesAsync() (RepairTicket + History)
    TC->>SLA: Publish Pre-Commit TicketCreatedIntegrationEvent
    SLA->>PG: Match SLAPolicy & Add TicketSLA + SaveChangesAsync()
    TC-->>AH: TicketCreatedResultDto
    AH->>AH: appointment.MarkComplete()
    AH->>PG: SaveChangesAsync() (Appointment)
    UoW->>PG: COMMIT TRANSACTION
    AH-->>API: TicketResponse (200 OK)
```

---

### 6.2. Workflow 2: Kỹ thuật viên Xuất dùng Linh kiện (`POST /api/tickets/{id}/parts`)

```mermaid
sequenceDiagram
    participant API as TicketsController
    participant TH as UsePartCommandHandler\n(Tickets)
    participant UoW as IUnitOfWork (Shared)
    participant IC as IInventoryStockContract\n(Inventory)
    participant PG as PostgreSQL

    API->>TH: Send(UsePartCommand)
    TH->>TH: Load RepairTicket & TicketAccessGuard.EnsureCanAccess()
    TH->>TH: ticket.EnsureCanUsePart() (Status == IN_REPAIR)
    TH->>UoW: ExecuteInTransactionAsync()
    UoW->>PG: BEGIN TRANSACTION
    TH->>IC: ExportPartForTicketAsync(partId, qty, ticketId, userId)
    IC->>IC: Load Part & Inventory -> inventory.RecordAutoExport()
    alt Insufficient Stock
        IC-->>TH: Throw InsufficientStockException (409 Conflict)
        UoW->>PG: ROLLBACK
    else Stock Available
        IC->>PG: Save Inventory & InventoryTransaction
        IC-->>TH: ExportedPartSnapshotDto(PartName, UnitPrice, CostPrice)
        TH->>TH: ticket.AddUsedPart(partId, qty, unitPrice, costPrice)
        TH->>PG: Save TicketPart
        UoW->>PG: COMMIT TRANSACTION
    end
    TH-->>API: UsePartResponse (200 OK)
```

---

### 6.3. Workflow 3: Nghiệm thu QA Pass → Đóng/Mở SLA → Thông báo Khách hàng & SignalR

```mermaid
sequenceDiagram
    participant API as TicketsController
    participant TH as PassQualityCheckCommandHandler\n(Tickets)
    participant IG as ITicketInspectionGate\n(Impl by Inspections)
    participant SLA as TicketSlaEventHandler\n(SLA)
    participant BUS as PostCommitEventDispatcher
    participant NH as NotificationEventHandler\n(Notifications)
    participant HUB as SignalRNotificationPusher

    API->>TH: Send(PassQualityCheckCommand)
    TH->>TH: Load RepairTicket & EnsureCanAccess(Technician)
    TH->>IG: EnsureAllChecklistsPassedAsync(ticketId)
    IG-->>TH: Verified (Functional + Appearance + RepairVerification OK)
    TH->>TH: ticket.PassQualityCheck(READY_FOR_PICKUP)\n+ Raise TicketStatusChangedDomainEvent\n+ Enqueue TicketReadyForPickupIntegrationEvent
    TH->>SLA: Pre-Commit TicketStatusChangedIntegrationEvent\n(Complete QA_TESTING SLA & Open READY_FOR_PICKUP SLA)
    TH->>TH: Commit DB Changes (RepairTicket + History + TicketSLA)
    TH->>BUS: Dispatch Post-Commit Events
    BUS->>NH: Handle(TicketReadyForPickupIntegrationEvent)
    NH->>NH: Resolve UserId via Customers.Contracts (if linked)
    opt Customer has linked User account
        NH->>NH: Save Notification entity to DB
        NH->>HUB: PushToUserAsync(userId, "ReceiveNotification")
    end
    TH-->>API: TicketResponse (200 OK)
```

---

### 6.4. Workflow 4: Tư vấn Đa tác tử AI với Hậu kiểm Zero-Trust (`POST /api/ai/consult`)

```mermaid
sequenceDiagram
    participant API as AIAdvisoryController
    participant H as GetConsultationCommandHandler\n(AIAdvisory)
    participant C as AIConsultationClient\n(AIAdvisory Infra)
    participant M as Read Contracts\n(Catalog, Inventory, Appointments, Warranty, Tickets)
    participant EXT as FastAPI AI Service

    API->>H: Send(GetConsultationCommand)
    H->>C: GetConsultationAsync(actorType: GUEST | CUSTOMER)
    C->>C: Check AICircuitBreaker & SemaphoreSlim(2,2)
    C->>M: Fetch Services, In-Stock Parts, Available Slots, WarrantyPackages\n(+ Customer Tickets/Warranties if actor == CUSTOMER)
    M-->>C: Sanitized Read Contract DTOs (No SerialNumber / internal notes)
    C->>EXT: POST /v1/agents/execute [X-Internal-Api-Key]
    EXT-->>C: Raw AI Draft JSON
    C->>C: Zero-Trust Post-Validation\n(Filter unknown IDs, overwrite DB prices, regex sanitize)
    C-->>H: ConsultationResponse (or Unavailable with aiAvailable=false)
    H-->>API: 200 OK
```
