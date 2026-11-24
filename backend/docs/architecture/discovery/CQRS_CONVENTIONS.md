# CQRS & MEDIATR CONVENTIONS – REPAIRSHOP BACKEND

> **Tài liệu Phase 0 – Architecture Discovery**  
> **Phạm vi**: Cơ chế CQRS, đăng ký & điều phối MediatR (`14.2.0`), FluentValidation (`12.1.1`), DTO/Mapping và chiến lược Persistence/Transaction trong `Backend.Application` và `Backend.API`.

---

## 1. Tổng quan Mô hình CQRS & Đăng ký MediatR

**Verified Fact**:
- Backend sử dụng `MediatR` `14.2.0`, đăng ký qua `services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly))` trong [Backend.Application/DependencyInjection.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/DependencyInjection.cs#L15-L16).
- **Không có marker interface riêng** (như `ICommand<T>` hay `IQuery<T>` — `Not Found`). Mọi Command và Query đều dùng `record` (trừ vài `class` cũ không có ở Request) cài đặt trực tiếp `MediatR.IRequest<TResponse>` hoặc `MediatR.IRequest`.
- Pipeline chỉ có **1 Behavior duy nhất**: `ValidationBehaviour<TRequest, TResponse>` (Transient) tại [ValidationBehaviour.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Common/Behaviors/ValidationBehaviour.cs). Không có LoggingBehavior, PerformanceBehavior hay TransactionBehavior ở tầng MediatR.

---

## 2. Quy ước Tổ chức File & Đặt tên Thực tế

Qua kiểm tra toàn bộ 20 thư mục trong `Backend.Application/Modules/`, mã nguồn tồn tại **3 biến thể tổ chức song song**:

1. **Biến thể A – Tách file chuẩn (`Commands/`, `Queries/`, `DTOs/`, `Validators/`)**:
   - Mỗi use case tách riêng `*Command.cs` + `*CommandHandler.cs` (hoặc `*Query.cs` + `*QueryHandler.cs`).
   - Áp dụng ở: `AIAdvisory`, phần lớn `Appointments`, `Billing`, `Customers` (trừ 2 query), `Devices` (phần `Device`), `Identity`, phần lớn `Inventory` Commands, phần lớn `Quotes`, `Reviews` Commands, `SLA`, phần lớn `Tickets`, `Warranty` Commands.
2. **Biến thể B – Gộp Request + Handler (và đôi khi DTO) trong 1 file**:
   - Ví dụ: [StartDiagnosisCommand.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Tickets/Commands/StartDiagnosisCommand.cs), [SubmitDiagnosisCommand.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Tickets/Commands/SubmitDiagnosisCommand.cs), [GetTicketByIdQuery.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Tickets/Queries/GetTicketByIdQuery.cs), [FindCustomerByPhoneQuery.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Customers/Queries/FindCustomerByPhoneQuery.cs), [GetCustomerTicketsQuery.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Customers/Queries/GetCustomerTicketsQuery.cs), toàn bộ `Notifications`, hầu hết `Inventory/Queries/*`, `DiagnosisSymptomCommands.cs`, `ArticleCommands.cs`, `ArticleQueries.cs`, `TimeSlotCommands.cs`, `GetMyWarrantiesQuery.cs`, `SearchWarrantyForStaffQuery.cs`, `TrackWarrantyByCodeQuery.cs`.
3. **Biến thể C – Multi-Handler Class / File phẳng gom cả module**:
   - Một class handler cài đặt nhiều `IRequestHandler<,>`: `BrandHandlers` (6 requests, kèm 2 validators inline trong [BrandHandlers.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Devices/BrandHandlers.cs)), `DeviceModelHandlers` (6 requests, kèm 2 validators inline), `UpdateServiceCommandHandler` (2 requests), `GetServicesQueryHandler` (2 requests), `GetReviewsQueryHandler` (2 requests).
   - File phẳng chứa nhiều class handler: [InspectionHandlers.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Inspections/InspectionHandlers.cs) (đặc biệt `GetInspectionTemplatesQueryHandler` là **nested class** bên trong `GetInspectionQueryHandler`), [WarrantyPackageHandlers.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/WarrantyPackage/WarrantyPackageHandlers.cs), [UserCommandHandlers.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Users/Commands/UserCommandHandlers.cs).

### Bất nhất về Vị trí, Tên gọi & Namespace (Verified Fact)
- **File đặt nhầm thư mục**: [GetTicketStatusHistoryQueryHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Tickets/Commands/GetTicketStatusHistoryQueryHandler.cs) nằm trong `Tickets/Commands/` thay vì `Tickets/Queries/`.
- **File đặt sai tên**: [DeleteServiceCommand.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Content/Commands/DeleteServiceCommand.cs) thực chất định nghĩa `ToggleServicePublishCommand` và `ToggleServicePublishCommandHandler` (không có lệnh xóa Service).
- **Query gắn tên Command**: `AIAdvisory` dùng `GetAIAdviceCommand` và `GetConsultationCommand` (POST endpoint, chỉ đọc DB + gọi AI HTTP, không thay đổi trạng thái DB).
- **Thiếu Handler**: `UpdateCustomerCommand` ([UpdateCustomerCommand.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Customers/Commands/UpdateCustomerCommand.cs)) được gọi từ `CustomersController.Update`, nhưng **không có class Handler nào cài đặt `IRequestHandler<UpdateCustomerCommand, CustomerResponse>`**.
- **Dead Command**: `RespondQuoteCommand` / `RespondQuoteCommandHandler` không được bất kỳ controller hay handler nào gửi.

---

## 3. Cơ chế Dispatch (Controller → MediatR → Handler-to-Handler)

### 3.1 Từ API Controller
- **24/26 Controllers** chỉ inject `IMediator` và gọi `await _mediator.Send(...)` (gồm `SlaController`, `SlaReportsController`, `WarrantyPackagesController` dùng C# primary constructor).
- **2 ngoại lệ**:
  1. `SlaDashboardController`: Inject trực tiếp `ISlaQueryService` (bỏ qua MediatR cho cả 3 endpoint `GET /api/sla/tickets`, `GET /api/sla/my-tickets`, `GET /api/reports/sla-analytics`).
  2. `AuthController`: Inject `(IMediator mediator, IRefreshTokenService refreshTokens)`. Gửi `RegisterCommand` / `LoginCommand` qua MediatR (tạo JWT thứ nhất bị bỏ đi), sau đó gọi trực tiếp `_refreshTokens.IssueAsync(result.Email)` để tạo Refresh Token + JWT thứ hai.

### 3.2 Handler-to-Handler (`IMediator.Send` bên trong Application)
Trong toàn bộ `Backend.Application`, chỉ có **3 handler** inject `IMediator` để gọi handler thuộc module khác:

| Caller Handler (Module) | Request được gửi | Target Handler (Module) | Mục đích |
|---|---|---|---|
| `ConvertAppointmentToTicketCommandHandler` (`Appointments`) | `CreateTicketCommand` | `CreateTicketCommandHandler` (`Tickets`) | Tạo `RepairTicket` + `TicketSLA` bên trong transaction chuyển đổi lịch hẹn |
| `CreateWarrantyClaimCommandHandler` (`Warranty`) | `CreateAppointmentCommand` | `CreateAppointmentCommandHandler` (`Appointments`) | Tạo lịch hẹn `WarrantyRevisit` gắn `ParentTicketId` |
| `GetDashboardSummaryQueryHandler` (`Reports`) | `GetInventoryDashboardQuery` | `GetInventoryDashboardQueryHandler` (`Inventory`) | Lấy thống kê tồn kho (`TotalParts`, `LowStockCount`, `OutOfStockCount`) gộp vào Dashboard |

---

## 4. Pipeline Behavior & Validation Architecture

### 4.1 Luồng `ValidationBehaviour<TRequest, TResponse>`
1. Trước mỗi `Handle(...)`, `ValidationBehaviour` ([ValidationBehaviour.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Common/Behaviors/ValidationBehaviour.cs)) kiểm tra `IEnumerable<IValidator<TRequest>>`.
2. Nếu có validator, chạy đồng thời `Task.WhenAll(validators.Select(v => v.ValidateAsync(...)))`.
3. Nếu `failures.Count != 0`, ném `RepairShop.Application.Common.Exceptions.ValidationException(failures)` → `ExceptionHandlingMiddleware` trả `400 BadRequest`.

### 4.2 Độ phủ Validator & Các lớp Validation Khác (Verified Fact)
- **Không đồng đều**: Nhiều command quan trọng **không có** `AbstractValidator<T>`, ví dụ: `UpdateMyProfileCommand`, `CreateInvoiceCommand`, `MarkInvoicePaidCommand`, `SaveInspectionCommand`, `CreateSlaPolicyCommand`, `UpdateSlaPolicyCommand`, `CreateArticleCommand`, `UpdateArticleCommand`, `WarrantyPackage` commands, `ApproveQuoteCommand`, `DeliverTicketCommand`, `StartQualityCheckCommand`, `RecordCompletionNotesCommand`, `AddRepairNoteCommand`, `UploadTicketImageCommand`, `UpdateIntakeConditionCommand`, `DiagnosisSymptom` commands.
- **Validation thủ công (Imperative) trong Handler & Controller**:
  - `AppointmentsController.Create`, `SlaController.CreatePolicy`, `SlaDashboardController.GetTickets`: Parse enum trực tiếp tại controller, trả `BadRequest`.
  - `SaveInspectionCommandHandler.ValidateItems` & `CreateQuoteCommandHandler`: Tự ném `ValidationException` bằng tay khi kiểm tra item.
  - `ImageFileValidator` (`Modules/Content/Validators/`): Static helper kiểm tra đuôi file, double extension (`.php.jpg`), MIME type, dung lượng ≤ 5 MB, và magic bytes (`MZ`, `#!`, `\x7F\x45`), ném `DomainException` (được dùng bởi `CreateServiceCommandHandler` và `UpdateServiceCommandHandler` — **lưu ý `UploadTicketImageCommandHandler` không dùng `ImageFileValidator`**, chỉ kiểm tra `file.Length == 0` ở controller).
  - `CreateInvoiceCommandHandler`: Dùng `Enum.Parse<PaymentMethod>` không có `TryParse` và không có validator, nên giá trị sai sẽ gây `ArgumentException` (500).

---

## 5. DTO & Mapping Conventions

- **Không sử dụng thư viện mapping tự động** (AutoMapper / Mapster = `Not Found`).
- Toàn bộ ánh xạ thực hiện thủ công bằng C#:
  - **Static Extension / Mapper Classes**: `TicketMapper.ToResponse`, `QuoteMapper.ToResponse`, `InspectionMapper.ToResponse`, `AppointmentMappingExtensions.ToResponse`.
  - **Inline Projection trong Handler / Repository**: Đa số handler tự `new *Response(...)`; `AppointmentRepository.GetDetailByIdAsync` / `GetByLookupAsync` và `SlaQueryService` / `ReportsQueryService` project trực tiếp từ EF Core sang Application DTOs.
- **Bất nhất DTO**: Tồn tại hai record trùng tên `TicketImageResponse` trong cùng module `Tickets` ở 2 namespace khác nhau (`RepairShop.Application.Modules.Tickets.Commands.TicketImageResponse` và `RepairShop.Application.Modules.Tickets.DTOs.TicketImageResponse`).

---

## 6. Persistence Access Patterns & Transaction Management

### 6.1 Cách Handler truy cập Persistence
1. **Qua Repository (`I*Repository`)**: 23 cặp interface/implementation; phần lớn handler inject nhiều repository từ nhiều module khác nhau (ví dụ `SubmitDiagnosisCommandHandler` inject 4 repository thuộc 4 module; `CreateQuoteCommandHandler` inject 5 repository thuộc 5 module).
2. **Qua Query Service đọc chuyên biệt (`IReportsQueryService`, `ISlaQueryService`, `IServiceCatalogQueryService`)**: Truy vấn tổng hợp nhiều bảng trực tiếp trên `AppDbContext` ở tầng Infrastructure.
3. **N+1 Query Pattern ở tầng Application**: `GetInventoryDashboardQueryHandler`, `GetInventoryQueryHandler`, `GetLowStockPartsQueryHandler` đều lấy danh sách `Part` (500–1000 bản ghi) rồi chạy `foreach` gọi `_inventoryRepository.GetByPartIdAsync(part.Id)`. Tương tự `CreateQuoteCommandHandler` và `SubmitDiagnosisCommandHandler` gọi `GetByIdAsync` / `GetByPartIdAsync` trong vòng lặp.

### 6.2 `IUnitOfWork` vs `<Repo>.SaveChangesAsync()`
- Interface `IUnitOfWork` ([IUnitOfWork.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Common/Interfaces/IUnitOfWork.cs)) chỉ có duy nhất một phương thức: `Task ExecuteInTransactionAsync(Func<Task> operation, CancellationToken cancellationToken = default)`.
- Implementation `UnitOfWork` ([UnitOfWork.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/UnitOfWork.cs)) bọc `CreateExecutionStrategy().ExecuteAsync(...)` + `BeginTransactionAsync` + `CommitAsync` / `RollbackAsync`.
- **Thực tế sử dụng**: Chỉ có **10 handlers** inject `IUnitOfWork`:
  1. `CreateAppointmentCommandHandler` (kèm `AcquireSlotLockAsync`)
  2. `ArriveAppointmentCommandHandler`
  3. `ConvertAppointmentToTicketCommandHandler` (kèm `AcquireConversionLockAsync` + `_mediator.Send(CreateTicketCommand)`)
  4. `UsePartCommandHandler`
  5. `DeliverTicketCommandHandler`
  6. `ApproveQuoteCommandHandler`
  7. `RejectQuoteCommandHandler`
  8. `PublicApproveQuoteCommandHandler`
  9. `PublicRejectQuoteCommandHandler`
  10. `CreateWarrantyCommandHandler`
- Tất cả các handler còn lại gọi trực tiếp `await _<repo>.SaveChangesAsync()` (thực chất là `_context.SaveChangesAsync()` trên cùng scoped `AppDbContext`).
- **Xung đột giao dịch với `NotificationService`**: `NotificationService.CreateAsync` gọi `_repository.SaveChangesAsync()` ngay bên trong phương thức của mình. Khi `DeliverTicketCommandHandler` hoặc `CreateAppointmentCommandHandler` gọi `_notificationService` **bên trong** `ExecuteInTransactionAsync`, các thay đổi chưa save của handler bị flush sớm vào transaction hiện tại và SignalR push được bắn đi **trước khi** `transaction.CommitAsync()` thực sự thành công.

### Bảng Bằng chứng CQRS & MediatR (Evidence Table)

| Finding | Evidence | Relationship | Impact | Confidence |
|---|---|---|---|---|
| `ValidationBehaviour` là pipeline behavior duy nhất | [DependencyInjection.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/DependencyInjection.cs#L22), [ValidationBehaviour.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Common/Behaviors/ValidationBehaviour.cs) | Chạy trước mọi `IRequestHandler`, ném `ValidationException` | Chuẩn hóa lỗi 400 nếu có validator, nhưng nhiều command thiếu validator | High |
| Chỉ 3 luồng handler-to-handler dùng `IMediator` | [ConvertAppointmentToTicketCommandHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Appointments/Commands/ConvertAppointmentToTicketCommandHandler.cs), [CreateWarrantyClaimCommandHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Warranty/Commands/CreateWarrantyClaimCommandHandler.cs), [GetDashboardSummaryQueryHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Reports/Queries/GetDashboardSummaryQueryHandler.cs) | Handler gọi thẳng command/query của module khác | Phần lớn cross-module coupling xảy ra qua inject chéo repository thay vì MediatR | High |
| `UpdateCustomerCommand` không có Handler | [CustomersController.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Controllers/CustomersController.cs#L56), [UpdateCustomerCommand.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Customers/Commands/UpdateCustomerCommand.cs) | `PUT /api/customers/{id}` gửi `UpdateCustomerCommand` vào MediatR | Gây lỗi runtime khi gọi endpoint cập nhật khách hàng | High |
