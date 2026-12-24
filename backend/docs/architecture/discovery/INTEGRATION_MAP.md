# INTEGRATION MAP – REPAIRSHOP BACKEND

> **Tài liệu Phase 0 – Architecture Discovery**  
> **Mục đích**: Tổng hợp toàn bộ cơ chế giao tiếp nội bộ giữa các module, tích hợp thời gian thực (SignalR), tích hợp dịch vụ bên ngoài (FastAPI AI Service, Cloudinary), những tích hợp không tồn tại (Email/SMS/Payment) và xử lý nền (Background Workers).

---

## 1. Bức tranh Tích hợp Tổng thể

```mermaid
flowchart TB
    subgraph InProcess["In-Process Backend (.NET 10)"]
        CTL["API Controllers"] --> MED["MediatR (3 Cross-Module Calls)"]
        CTL --> HUB["SignalR NotificationHub (/hubs/notifications)"]
        APP["Application Handlers"] --> REPO["Shared Repositories & Query Services"]
        APP --> NOTIF["NotificationService (DB + Push)"]
        NOTIF --> PUSHER["SignalRNotificationPusher"]
        PUSHER --> HUB
        W1["AppointmentNoShowWorker (5m)"] --> DBCTX["AppDbContext"]
        W2["SlaMonitoringWorker (5m)"] --> DBCTX
        W2 --> NOTIF
        DBCTX --> SLAHOOK["SynchronizeTicketSlaLifecycleAsync"]
    end

    DBCTX <-->|"Npgsql"| PG[("PostgreSQL")]
    APP -->|"IFileStorageService"| CLD["Cloudinary API / Local wwwroot fallback"]
    APP -->|"IAIService / IAIConsultationService"| AICLI["AIServiceClient / AIConsultationClient"]
    AICLI -->|"HTTP + X-Internal-Api-Key"| FASTAPI["FastAPI AI Service"]
```

---

## 2. Tích hợp Nội bộ giữa các Module (Internal Integrations)

**Verified Fact**: Tất cả giao tiếp nội bộ giữa các năng lực nghiệp vụ đều là **đồng bộ trong cùng tiến trình (synchronous in-process)**:
1. **Direct Repository & Entity Coupling**: Cơ chế chủ đạo — một handler inject nhiều `I*Repository` thuộc các module khác và gọi trực tiếp phương thức trên entity (ví dụ `CreateInvoiceCommandHandler` gọi `ticket.CreateInvoice(...)`, `UsePartCommandHandler` gọi `ticket.UsePart(...)`).
2. **MediatR Request/Response (`IMediator.Send`)**: 3 điểm duy nhất (`ConvertAppointmentToTicket` → `CreateTicket`; `CreateWarrantyClaim` → `CreateAppointment`; `GetDashboardSummary` → `GetInventoryDashboard`).
3. **Persistence-Level Implicit Hook**: `AppDbContext.SynchronizeTicketSlaLifecycleAsync` liên kết ngầm `Tickets` với `SLA` và `Devices` bên trong `SaveChangesAsync()`.
4. **Domain Events / Integration Events / Message Broker**: **`Not Found`**. Không có `INotification` của MediatR, không có bảng Outbox, không có RabbitMQ/Kafka/Azure Service Bus.

---

## 3. Tích hợp Thời gian thực: SignalR (`NotificationHub`)

- **Hub Endpoint**: `/hubs/notifications` tại [NotificationHub.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Hubs/NotificationHub.cs), bảo vệ bởi `[Authorize]` ở cấp lớp (chặn mọi kết nối ẩn danh).
- **Xác thực WebSocket**: Trong [Backend.Infrastructure/DependencyInjection.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/DependencyInjection.cs#L123-L135), `JwtBearerEvents.OnMessageReceived` trích xuất `access_token` từ query string `?access_token=...` cho các đường dẫn `/hubs`.
- **Quản lý Nhóm & Phát tin**:
  - Khi kết nối (`OnConnectedAsync`), client được gán vào group `user:{userId}` (dựa trên claim `"sub"`) và `role:{role}`.
  - `SignalRNotificationPusher` ([SignalRNotificationPusher.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Hubs/SignalRNotificationPusher.cs), Singleton) gửi sự kiện tên `"ReceiveNotification"`.
  - **Quan sát thực tế**: `NotificationService.CreateForRoleAsync` ([NotificationService.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Repositories/NotificationService.cs)) truy vấn danh sách `userId` của role rồi lặp gọi `CreateAsync` → `PushToUserAsync` cho từng người; phương thức `PushToRoleAsync` được định nghĩa nhưng **không bao giờ được gọi**. Mọi ngoại lệ khi push SignalR được `catch` và log Warning để không làm lỗi request chính.

---

## 4. Tích hợp Dịch vụ Ngoài (Verified External Integrations)

### 4.1 FastAPI AI Service (`Backend.Infrastructure/AI/*`)
Hệ thống giao tiếp với AI Service qua 2 Typed `HttpClient` đều gắn header mặc định **`X-Internal-Api-Key`** (lấy từ `AIService:InternalApiKey`, thiếu sẽ lỗi khởi động):

| Client & Interface | Endpoint AI Service | Timeout mặc định | Cơ chế chịu lỗi & Đồng thời | Đối tượng sử dụng |
|---|---|---|---|---|
| `AIServiceClient` (`IAIService`) | `POST /v1/advisory` | `TimeoutSeconds = 30` | `AICircuitBreaker` (`FailureThreshold = 3`, `Cooldown = 30s`). Lỗi `400`/`401` log Error/Critical và **không** tăng bộ đếm breaker; lỗi mạng/timeout/`5xx` tăng bộ đếm và trả `AIAdvisoryStatus.Unavailable`. | `POST /api/ai/advice` (`CustomerOrReceptionist`) |
| `AIConsultationClient` (`IAIConsultationService`) | `POST /v1/agents/execute` | `ConsultTimeoutSeconds = 60` | `AICircuitBreaker` + static `SemaphoreSlim(2, 2)` (`WaitAsync(5s)`) giới hạn tối đa 2 request song song tới Ollama/FastAPI. Trả `ConsultationResponse.Unavailable` khi lỗi. | `POST /api/ai/consult` (`AllowAnonymous`, 10 req/min/IP) |

- **Zero-Trust & Bảo mật Dữ liệu**:
  - `AIConsultationClient` tách biệt hoàn toàn `GUEST` và `CUSTOMER` (khách vãng lai không được tự tra lịch sử phiếu/bảo hành của user khác trừ khi nhập đúng mã tra cứu).
  - Loại bỏ trường nhạy cảm (`SerialNumber`, `ChangedByUser`, ghi chú nội bộ) trước khi gửi sang AI.
  - Sau khi AI trả về: đối chiếu `requestId`; loại bỏ mọi `serviceId`, `partId` (bắt buộc `InStock == true`), `packageId`, `timeSlotId` (bắt buộc `Available > 0`), `ticketCode`, `warrantyCode` không có trong context; ghi đè toàn bộ giá bằng `BasePrice`/`UnitPrice` từ PostgreSQL; `AIPriceRangeValidator` loại bỏ khoảng giá lệch quá `±50%` so với giá tham chiếu DB; lọc bỏ con số giá tiền (`PriceLeakPattern`) và từ ngữ khẳng định tuyệt đối (`CertaintyWordPattern`) trong câu trả lời văn bản.
- **Lưu ý kỹ thuật tại `AICircuitBreaker`** ([AICircuitBreaker.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/AI/AICircuitBreaker.cs#L43-L46)): Dù comment ghi *"Chỉ cho 1 request thăm dò tại 1 thời điểm"*, `case CircuitState.HalfOpen: return true;` hiện cho phép nhiều luồng đồng thời đi qua trong trạng thái `HalfOpen` cho đến khi có luồng đầu tiên gọi `RecordSuccess()` hoặc `RecordFailure()`.

### 4.2 Cloudinary File Storage (`CloudinaryFileStorageService`)
- **Cấu hình**: Đọc `CloudinarySettings` (`CloudName`, `ApiKey`, `ApiSecret`, `TimeoutMilliseconds` mặc định `30000`).
- **Hành vi Fallback Quan trọng**: Nếu bất kỳ thông số nào trong 3 thông số (`CloudName`, `ApiKey`, `ApiSecret`) bị thiếu hoặc trắng (`!_hasCloudinaryConfig`), service tự động lưu file xuống ổ đĩa cục bộ tại `{cwd}/wwwroot/uploads/{folder}/{guid}{ext}` và trả URL tương đối `/uploads/...`! *(Lưu ý: `appsettings.Development.json` hiện có sẵn thông số cấu hình nên môi trường dev cục bộ đang gọi lên Cloudinary thật.)*
- **Xử lý lỗi**: Nếu đã cấu hình Cloudinary mà upload bị lỗi (`result.Error != null` hoặc `HttpRequestException`) thì ném `InvalidOperationException`, nếu timeout (`TaskCanceledException`) thì ném `TimeoutException` (`504 GatewayTimeout`) — **không** fallback xuống đĩa khi Cloudinary lỗi runtime. Xóa ảnh (`DeleteImageAsync`) nuốt exception và log Warning.

### 4.3 Email, SMS & Cổng thanh toán
- **Email / SMS Provider**: **`Not Found`**. Không tồn tại bất kỳ tích hợp SMTP, MailKit, SendGrid hay SMS gateway nào. Lớp `OtpGenerator` trong `Modules/Auth/` chỉ sinh mã 6 chữ số cho `LookupToken` khi đặt lịch và trả trực tiếp trong payload JSON HTTP `201 Created` của `POST /api/appointments`.
- **Payment Gateway (VNPay, MoMo, Stripe...)**: **`Not Found`**. Thanh toán được ghi nhận thủ công qua `PATCH /api/invoices/{id}/pay` với 2 giá trị `PaymentMethod`: `Cash` hoặc `Transfer`.

---

## 5. Xử lý Nền (Background Processing – `BackgroundService`)

Hai worker được đăng ký qua `AddHostedService` trong [Backend.Infrastructure/DependencyInjection.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/DependencyInjection.cs#L86-L87), cả hai dùng `PeriodicTimer(TimeSpan.FromMinutes(5))` với vòng `do { ... } while (await timer.WaitForNextTickAsync)` (chạy **ngay lập tức** khi khởi động API, sau đó lặp mỗi 5 phút):

| Worker | File | Time Basis | Nghiệp vụ & Tác động DB / Notification |
|---|---|---|---|
| `AppointmentNoShowWorker` | [AppointmentNoShowWorker.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Appointments/AppointmentNoShowWorker.cs) | `IBusinessClock.Now.DateTime` (mặc định `"SE Asia Standard Time"`) | Đọc `Appointment:NoShowGraceMinutes` (15 phút). Tìm tối đa 500 `Appointment` ở trạng thái `Pending`/`Confirmed` đã quá `SlotEnd + grace`, gọi `appointment.MarkNoShow()` và `db.SaveChangesAsync()`. **Không gửi thông báo.** |
| `SlaMonitoringWorker` | [SlaMonitoringWorker.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/SLA/SlaMonitoringWorker.cs) | `DateTime.UtcNow` | Đọc `Sla:DueSoonThresholdPercent` (20%). Quét tối đa 500 `TicketSLA` chưa `Completed`. Nếu quá hạn (`MarkOverdue` trả `true`), gửi thông báo `SLA_OVERDUE` qua `INotificationService` cho tất cả `Admin`, tất cả `Receptionist` và `Technician` phụ trách (gọi `ReleaseOverdueNotification()` nếu gửi lỗi để retry chu kỳ sau); ngược lại cập nhật `OnTrack`/`DueSoon` qua `RefreshStatus`. Cuối chu kỳ gọi `db.SaveChangesAsync()`. |

### Bảng Bằng chứng Tích hợp (Evidence Table)

| Finding | Evidence | Relationship | Impact | Confidence |
|---|---|---|---|---|
| Không có Domain Event / Integration Event nội bộ | Quét toàn bộ `Backend.Domain` & `Backend.Application` | Giao tiếp xuyên module dùng trực tiếp Repository hoặc 3 lệnh `IMediator.Send` | Mọi side-effect (như SLA sync, Notification) gắn chặt vào luồng gọi trực tiếp | High |
| Không có Email/SMS provider dù có `IOtpGenerator` | [OtpGenerator.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Auth/OtpGenerator.cs), [CreateAppointmentCommandHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Appointments/Commands/CreateAppointmentCommandHandler.cs#L56-L97) | OTP 6 số chỉ dùng làm `LookupToken` trả qua HTTP response | Không phát sinh phụ thuộc hạ tầng mail/SMS khi refactor | High |
| Workers truy cập trực tiếp `AppDbContext` bỏ qua Application Handlers | [AppointmentNoShowWorker.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Appointments/AppointmentNoShowWorker.cs), [SlaMonitoringWorker.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/SLA/SlaMonitoringWorker.cs) | Tạo scope lấy `AppDbContext` để truy vấn và `SaveChangesAsync()` | Khi tách module `Appointments` và `SLA`, cần di chuyển worker vào Infrastructure của đúng module tương ứng | High |
