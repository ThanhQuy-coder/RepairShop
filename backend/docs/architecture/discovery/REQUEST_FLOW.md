# REQUEST FLOW – REPAIRSHOP BACKEND

> **Tài liệu Phase 0 – Architecture Discovery**  
> **Mục đích**: Truy vết chu trình xử lý HTTP Request thực tế từ điểm vào `Backend.API` đến PostgreSQL / External Services, kèm sơ đồ tuần tự Mermaid cho 6 luồng nghiệp vụ tiêu biểu.

---

## 1. Chuỗi Middleware & Xử lý Lỗi Tổng quát

Theo [Program.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Program.cs#L98-L127), pipeline xử lý HTTP được đăng ký theo đúng thứ tự sau:

1. `app.UseMiddleware<ExceptionHandlingMiddleware>()` — Bọc toàn bộ pipeline phía sau để chuẩn hóa ngoại lệ về `ApiErrorResponse`.
2. `app.UseSerilogRequestLogging(...)` — Ghi log method, path, status code và elapsed time.
3. `if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }`
4. `app.UseHttpsRedirection()` → `app.UseStaticFiles()` (phục vụ ảnh cục bộ trong `wwwroot/uploads` khi Cloudinary fallback).
5. `app.UseCors("AllowFrontend")`
6. `app.UseAuthentication()` (JWT Bearer) → `app.UseAuthorization()` (6 Policies / Role)
7. `app.MapControllers()` → `app.UseRateLimiter()` *(chú ý `UseRateLimiter()` được gọi **sau** `MapControllers()`)*
8. `app.MapHub<NotificationHub>("/hubs/notifications")`

### Bảng Ánh xạ Ngoại lệ tại `ExceptionHandlingMiddleware` ([ExceptionHandlingMiddleware.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Middleware/ExceptionHandlingMiddleware.cs#L67-L133))

| Exception Type | HTTP Status Code | Nguồn phát sinh điển hình |
|---|---|---|
| `ValidationException` | `400 BadRequest` | `ValidationBehaviour`, `CreateQuoteCommandHandler`, `SaveInspectionCommandHandler` |
| `DomainException` (thường) | `400 BadRequest` | Entity invariants, `RepairTicketStateMachine`, Guards |
| `DomainException` (`SLOT_FULL*` hoặc `*đang PENDING*`) | `409 Conflict` | `CreateAppointmentCommandHandler` |
| `InvalidCredentialsException` | `401 Unauthorized` | `LoginCommandHandler` |
| `ForbiddenException` | `403 Forbidden` | `TicketAccessGuard`, `QuoteAccessGuard`, `NotificationAccessGuard`, `PublicQuoteActionHelper` |
| `NotFoundException` | `404 NotFound` | Handlers khi không tìm thấy entity |
| `EmailAlreadyExistsException`, `InvalidTicketTransitionException`, `InvalidTicketOperationException`, `InsufficientStockException`, `DeviceOwnershipMismatchException`, `DeviceAlreadyHasActiveTicketException`, `DbUpdateConcurrencyException` | `409 Conflict` | Handlers, `RepairTicket.UsePart`, EF Core `xmin` concurrency |
| `TimeoutException` | `504 GatewayTimeout` | `CloudinaryFileStorageService` |
| `UnauthorizedAccessException`, `InvalidOperationException`, `ArgumentException`, `KeyNotFoundException`, `_` | `500 InternalServerError` | Các handler ném raw BCL exception chưa được map! |

---

## 2. Truy vết 6 Luồng Request Đại diện

### Luồng 1: Đặt lịch hẹn mới với Advisory Lock & Notification (`POST /api/appointments`)
- **Entry**: `AppointmentsController.Create` (`[AllowAnonymous]`) → parse `AppointmentType` (chặn `WarrantyRevisit`) → gửi `CreateAppointmentCommand`.
- **Pipeline**: `ValidationBehaviour` chạy `CreateAppointmentCommandValidator`.
- **Handler**: `CreateAppointmentCommandHandler`:
  1. Kiểm tra `TimeSlotConfig` (`IsActive`, `AppliesTo`, `SlotStart > _clock.Now.DateTime`).
  2. Sinh OTP 6 số qua `IOtpGenerator` và băm SHA-256 (`LookupTokenHash`).
  3. Mở `IUnitOfWork.ExecuteInTransactionAsync`: gọi `AcquireSlotLockAsync` (`SELECT pg_advisory_xact_lock(...)`) → `CountBookedAsync` → kiểm tra `MaxCapacity` → `AddAsync(appointment)` → `NotificationService.CreateForRoleAsync("Receptionist")` *(lưu ý: gọi `SaveChangesAsync()` và đẩy SignalR trước khi `transaction.CommitAsync()`)* → `_appointmentRepo.SaveChangesAsync()`.
- **Response**: `201 Created` kèm `AppointmentResponse` (có `LookupToken` plaintext trả 1 lần duy nhất).

```mermaid
sequenceDiagram
    participant C as Client
    participant API as AppointmentsController
    participant H as CreateAppointmentCommandHandler
    participant UoW as UnitOfWork / AppDbContext
    participant NS as NotificationService
    participant PG as PostgreSQL

    C->>API: POST /api/appointments
    API->>H: IMediator.Send(CreateAppointmentCommand)
    H->>H: Validate slot & clock, generate OTP LookupToken
    H->>UoW: ExecuteInTransactionAsync
    UoW->>PG: BEGIN TRANSACTION
    H->>PG: SELECT pg_advisory_xact_lock(date:slotId)
    H->>PG: CountBookedAsync (Pending + Confirmed)
    H->>NS: CreateForRoleAsync("Receptionist")
    NS->>PG: SaveChangesAsync() (flush Notification + Appointment)
    NS-->>C: SignalR PushToUserAsync (trước Commit!)
    H->>PG: SaveChangesAsync()
    UoW->>PG: COMMIT
    API-->>C: 201 Created (LookupToken)
```

---

### Luồng 2: Chuyển Lịch hẹn sang Phiếu Sửa chữa (`POST /api/appointments/{id}/convert-to-ticket`)
- **Entry**: `AppointmentsController.Convert` (`[Authorize(Policy = "ReceptionistOrAdmin")]`) → `ConvertAppointmentToTicketCommand`.
- **Handler**: `ConvertAppointmentToTicketCommandHandler`:
  1. Xác thực `HandledByUserId == _currentUser.UserId` và `Status == Arrived` (nếu `WarrantyRevisit` thì lấy `CustomerId`/`DeviceId` từ `ParentTicket`).
  2. Trong `IUnitOfWork.ExecuteInTransactionAsync`: gọi `AcquireConversionLockAsync` (`pg_advisory_xact_lock`) → kiểm tra chưa có child ticket bảo hành → gọi **`_mediator.Send(new CreateTicketCommand(...))`**.
  3. `CreateTicketCommandHandler` kiểm tra sở hữu `Device`, đảm bảo không trùng active ticket, sinh mã `RT-yyyyMMdd-xxxx`, tạo `RepairTicket` (`CHECKED_IN`) + lịch sử đầu → gọi `SaveChangesAsync()`.
  4. `AppDbContext.SynchronizeTicketSlaLifecycleAsync` tự động tạo `TicketSLA` cho bước `CHECKED_IN`.
  5. Trở về handler cha: `appointment.MarkComplete()` → `SaveChangesAsync()` → Commit → `200 OK(TicketResponse)`.

---

### Luồng 3: Kỹ thuật viên Xuất dùng Linh kiện (`POST /api/tickets/{id}/parts`)
- **Entry**: `TicketsController.UsePart` (`[Authorize(Roles = "Technician")]`) → `UsePartCommand`.
- **Pipeline**: `ValidationBehaviour` chạy `UsePartCommandValidator` (`Quantity > 0`).
- **Handler**: `UsePartCommandHandler`:
  1. Tải `RepairTicket`, gọi `TicketAccessGuard.EnsureCanAccess` (chặn kỹ thuật viên khác).
  2. Tải `Part` và `Inventory`.
  3. Trong `IUnitOfWork.ExecuteInTransactionAsync`: gọi `ticket.UsePart(part, inventory, qty, userId)` → domain kiểm tra `Status == IN_REPAIR`, gọi `inventory.RecordAutoExport` (ném `InsufficientStockException` → `409` nếu thiếu) và tạo `TicketPart` snapshot giá `UnitPriceAtUse` / `CostPriceAtUse`.
  4. Gọi `TrackNewTicketPart` và `TrackNewTransaction` → `_ticketRepository.SaveChangesAsync()` → Commit → `200 OK(UsePartResponse)`.

```mermaid
sequenceDiagram
    participant T as Technician
    participant API as TicketsController
    participant H as UsePartCommandHandler
    participant G as TicketAccessGuard
    participant Dom as RepairTicket & Inventory
    participant PG as PostgreSQL

    T->>API: POST /api/tickets/{id}/parts
    API->>H: IMediator.Send(UsePartCommand)
    H->>PG: Load RepairTicket, Part, Inventory
    H->>G: EnsureCanAccess(ticket, currentUser)
    H->>PG: BEGIN TRANSACTION (UnitOfWork)
    H->>Dom: ticket.UsePart(part, inventory, qty, userId)
    Dom->>Dom: inventory.RecordAutoExport() & new TicketPart()
    H->>PG: TrackNewTicketPart + TrackNewTransaction + SaveChangesAsync()
    H->>PG: COMMIT
    API-->>T: 200 OK (UsePartResponse)
```

---

### Luồng 4: Khách Duyệt Báo giá Công khai qua Link Tra cứu (`PATCH /api/public/tickets/{ticketCode}/quotes/{quoteId}/approve`)
- **Entry**: `PublicTrackingController.ApproveQuote` (`[AllowAnonymous]`, `[EnableRateLimiting("PublicTrackingPolicy")]`) → `PublicApproveQuoteCommand`.
- **Pipeline**: `PublicApproveQuoteCommandValidator` kiểm tra regex `^RT-\d{8}-\d{4,}$`.
- **Handler**: `PublicApproveQuoteCommandHandler`:
  1. Tải ticket bằng `GetByTicketCodeForQuoteActionAsync`.
  2. `PublicQuoteActionHelper.EnsureCanRespond`: cho phép nếu JWT khớp `Customer.UserId` hoặc khớp số điện thoại đã chuẩn hóa; nếu không ném `ForbiddenException` (`403`).
  3. Kiểm tra ticket ở `WAITING_APPROVAL` và `quoteId` là báo giá mới nhất.
  4. Trong `IUnitOfWork.ExecuteInTransactionAsync`: `quote.Approve()` + `ticket.ApproveQuote(IN_REPAIR, actorUserId)` + `TrackNewStatusHistory` + `SaveChangesAsync()`.
  5. `AppDbContext.SynchronizeTicketSlaLifecycleAsync` tự đóng `TicketSLA` cũ (`WAITING_APPROVAL`) và mở `TicketSLA` mới (`IN_REPAIR`).
  6. Sau khi commit: gọi `_notificationService.CreateAsync` báo cho `ticket.TechnicianId` → `200 OK(PublicQuoteDto)`.

---

### Luồng 5: Xem Danh sách SLA (Bỏ qua MediatR) (`GET /api/sla/tickets`)
- **Entry**: `SlaDashboardController.GetTickets` (`[Authorize(Policy = "StaffOnly")]`).
- **Luồng thực tế**: Không qua `IMediator` và không qua `ValidationBehaviour`. Controller tự parse `slaStatus` và `deviceType` (trả `400` nếu lỗi), sau đó gọi trực tiếp `ISlaQueryService.GetTicketsAsync(...)`.
- **Infrastructure**: `SlaQueryService` đọc `ICurrentUserService` để giới hạn phạm vi (`Technician` chỉ thấy phiếu của mình, `Receptionist` chỉ thấy phiếu mình tiếp nhận, `Admin` thấy tất cả), truy vấn `AppDbContext.TicketSLAs` với `AsNoTracking()` và trả về `200 OK(SlaTicketListResponse)`.

---

### Luồng 6: Tư vấn Đa tác tử AI (`POST /api/ai/consult`)
- **Entry**: `AIAdvisoryController.Consult` (`[AllowAnonymous]`, `[EnableRateLimiting("PublicAiConsultPolicy")]`) → `GetConsultationCommand`.
- **Pipeline**: `GetConsultationCommandValidator` kiểm tra `DeviceType` thuộc 5 loại hợp lệ và độ dài mô tả ≤ 500 ký tự.
- **Handler**: `GetConsultationCommandHandler` xác định `ActorType` (`"CUSTOMER"` nếu có JWT `UserId`, ngược lại `"GUEST"`) → gọi `IAIConsultationService.GetConsultationAsync`.
- **Infrastructure (`AIConsultationClient`)**:
  1. Kiểm tra `AICircuitBreaker.CanExecute()` và xin slot vào `SemaphoreSlim(2, 2)` (tối đa 5 giây).
  2. Gom context từ PostgreSQL (`Services`, `Parts`/`Inventories`, `TimeSlotConfigs`/`Appointments`, `WarrantyPackages`, và chỉ lấy `Warranties`/`RepairTickets` nếu là `CUSTOMER` hoặc có mã tra cứu tường minh).
  3. Gọi `POST /v1/agents/execute` kèm header `X-Internal-Api-Key` (timeout 60s).
  4. Thực hiện hậu kiểm Zero-Trust (khớp `requestId`, lọc ID ngoài context, ghi đè toàn bộ giá và tồn kho từ DB, lọc từ ngữ chắc chắn/lộ giá qua Regex, ép `RequiresUserConfirmation = true`).
  5. Nếu AI lỗi/timeout/circuit open: ghi nhận lỗi và trả về `ConsultationResponse.Unavailable(...)` với HTTP **`200 OK`** (`aiAvailable = false`).

```mermaid
sequenceDiagram
    participant U as Guest / Customer
    participant API as AIAdvisoryController
    participant H as GetConsultationCommandHandler
    participant AIc as AIConsultationClient
    participant CB as AICircuitBreaker
    participant DB as PostgreSQL
    participant MAS as FastAPI (/v1/agents/execute)

    U->>API: POST /api/ai/consult (RateLimit: 10/min/IP)
    API->>H: IMediator.Send(GetConsultationCommand)
    H->>AIc: GetConsultationAsync(ActorType=GUEST/CUSTOMER)
    AIc->>CB: CanExecute()?
    alt Circuit Open or Timeout
        AIc-->>H: ConsultationResponse.Unavailable (AiAvailable=false)
    else Circuit Closed/HalfOpen
        AIc->>AIc: SemaphoreSlim(2,2).WaitAsync(5s)
        AIc->>DB: Query Services, Parts+Inventory, Slots, Packages, (Customer Tickets/Warranties)
        AIc->>MAS: POST /v1/agents/execute [X-Internal-Api-Key]
        MAS-->>AIc: JSON Draft Response
        AIc->>AIc: Zero-Trust Post-Validation (IDs, Prices, Regex Sanitizer)
        AIc-->>H: Validated ConsultationResponse
    end
    API-->>U: 200 OK
```

### Bảng Bằng chứng Luồng Request (Evidence Table)

| Finding | Evidence | Relationship | Impact | Confidence |
|---|---|---|---|---|
| `SlaDashboardController` bỏ qua hoàn toàn MediatR | [SlaDashboardController.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Controllers/SlaDashboardController.cs#L13-L43) | Gọi thẳng `ISlaQueryService` | Không đi qua `ValidationBehaviour`; cấu trúc bất nhất với 24 controller còn lại | High |
| Luồng `RepairTicket` đổi trạng thái tự động kích hoạt logic `SLA` trong `SaveChangesAsync` | [AppDbContext.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/AppDbContext.cs#L67-L116) | Mọi handler sửa `RepairTicket.StatusId` đều gián tiếp ghi `TicketSLAs` | Tạo tác dụng phụ ngầm ở Infrastructure mà handler không nhìn thấy | High |
| Luồng AI luôn degrade về `200 OK` (`aiAvailable=false`) khi AI Service lỗi | [GetConsultationCommandHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/AIAdvisory/Commands/GetConsultation/GetConsultationCommandHandler.cs#L48-L60), [AIConsultationClient.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/AI/AIConsultationClient.cs) | Exception/timeout từ FastAPI được chặn lại trước khi tới `ExceptionHandlingMiddleware` | Đảm bảo AI không làm gián đoạn nghiệp vụ lõi | High |
