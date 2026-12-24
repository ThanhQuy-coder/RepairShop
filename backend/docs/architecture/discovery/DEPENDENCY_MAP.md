# DEPENDENCY MAP – REPAIRSHOP BACKEND

> **Tài liệu Phase 0 – Architecture Discovery**  
> **Mục đích**: Phân tích toàn diện các tầng phụ thuộc thực tế: Project-to-Project, Namespace/`global::`, Cross-Layer, Domain Circular Dependencies, Application Handler Couplings và Persistence/Infrastructure Couplings.

---

## 1. Đồ thị Phụ thuộc Cấp Project (Compile-Time `.csproj`)

**Verified Fact**: Ở cấp `.csproj`, giải pháp có cấu trúc phân tầng sạch, **không có phụ thuộc vòng (Circular ProjectReference)**:

```mermaid
flowchart TD
    API["Backend.API"] --> APP["Backend.Application"]
    API --> INFRA["Backend.Infrastructure"]
    API --> SHD["Backend.Shared"]
    INFRA --> APP
    INFRA --> DOM["Backend.Domain"]
    INFRA --> SHD
    APP --> DOM
    APP --> SHD
    UT["Backend.UnitTests"] --> APP
    UT --> DOM
    UT --> INFRA
    IT["Backend.IntegrationTests"] --> API
    IT --> APP
    IT --> DOM
    IT --> INFRA
```

---

## 2. Phân tích Namespace & Global Namespace Coupling (`global::`)

**Verified Fact**: Mặc dù `.csproj` tách biệt sạch, bên trong từng assembly đang tồn tại hai hiện tượng làm mờ ranh giới module:

1. **Lệch tên Assembly vs Namespace**: Assembly là `Backend.*`, trong khi namespace chuẩn là `RepairShop.*` (riêng các migration từ `20261008121723` trở đi dùng `Backend.Infrastructure.Persistence.Migrations.*`).
2. **70 File mã nguồn bỏ trống khai báo `namespace` (nằm trong `global::`)** *(chưa tính `Program.cs` dùng top-level statements)*:
   - `Backend.API/Controllers/`: `InvoicesController`, `QuotesController` (2 files).
   - `Backend.Application/Common/Interfaces/`: `IInvoiceRepository`, `IPartRepository`, `IQuoteRepository`, `IWarrantyCodeGenerator` (4 files).
   - `Backend.Application/Modules/`:
     - `Appointments/Commands/`: `ConfirmAppointmentCommandHandler`, `ConvertAppointmentToTicketCommandHandler`, `RejectAppointmentCommand`, `RejectAppointmentCommandHandler` (4 files).
     - `Billing/`: Toàn bộ 5 files (`CreateInvoiceCommand(.cs/Handler.cs)`, `MarkInvoicePaidCommand(.cs/Handler.cs)`, `InvoiceResponse.cs`).
     - `Content/Commands/`: `DeleteServiceCommand.cs` (`ToggleServicePublishCommand`).
     - `Inventory/`: `UsePartCommand(.cs/Handler.cs)`, `UsePartResponse.cs`, `UsePartCommandValidator.cs` (4 files).
     - `Quotes/`: 10 files (`CreateQuote*`, `RejectQuote*`, `RespondQuote*`, `QuoteItemResponse`, `QuoteResponse`, `GetTicketQuotesQuery`, `CreateQuoteCommandValidator`, `RejectQuoteCommandValidator`).
     - `Tickets/`: 20 files (`AddRepairNote*`, `DeliverTicket*`, `FailQualityCheck*`, `GetTicketStatusHistoryQueryHandler`, `PassQualityCheck*`, `RecordCompletionNotes*`, `StartQualityCheck*`, `SubmitDiagnosisCommand`, `StatusHistoryResponse`, `GetTicketByIdQuery`, `GetTicketImagesQuery(.cs/Handler.cs)`, `GetTicketStatusHistoryQuery`, `FailQualityCheckCommandValidator`, `PassQualityCheckCommandValidator`, `SubmitDiagnosisCommandValidator`).
     - `Warranty/`: 6 files (`CreateWarrantyCommand(.cs/Handler.cs)`, `WarrantyResponse`, `GetWarrantyByTicketQuery(.cs/Handler.cs)`, `CreateWarrantyCommandValidator`).
   - `Backend.Infrastructure/Persistence/Configurations/`: 8 files (10 classes: `InspectionTemplate/Result/ItemResult`, `Inventory`, `Invoice`, `Part`, `QuoteItem`, `RepairTicketStatusHistory`, `TicketImage`, `TicketPart`).
   - `Backend.Infrastructure/Persistence/Repositories/`: 4 files (`InvoiceRepository`, `PartRepository`, `QuoteRepository`, `WarrantyCodeGenerator`).
3. **4 File khai báo sai Namespace so với vị trí thư mục/layer**:
   - [ArriveAppointmentCommand.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Appointments/Commands/ArriveAppointmentCommand.cs#L4): Nằm trong `Backend.Application` nhưng khai báo `namespace RepairShop.Domain.Modules.Appointments;`.
   - [QuoteItemType.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Common/Enums/QuoteItemType.cs): Nằm trong `Domain/Common/Enums/` nhưng khai báo `namespace RepairShop.Domain.Modules.Quotes.Enums;`.
   - [ImageType.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Tickets/ImageType.cs): Nằm trong `Domain/Modules/Tickets/` nhưng khai báo `namespace RepairShop.Domain.Modules.Tickets.Enums;`.
   - [NotificationService.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Repositories/NotificationService.cs): Nằm trong `Persistence/Repositories/` nhưng khai báo `namespace RepairShop.Infrastructure.Notifications;`.

---

## 3. Phụ thuộc Xuyên tầng (Cross-Layer Dependencies)

| Từ (Source) | Tới (Target) | Cơ chế / Bằng chứng | Nhận xét kiến trúc |
|---|---|---|---|
| `Backend.API` (21/26 Controllers) | `RepairShop.Infrastructure.Identity.AuthorizationPolicies` | Dùng hằng số policy trong `[Authorize(Policy = ...)]` | Tạo phụ thuộc biên dịch trực tiếp từ API Controllers vào Infrastructure |
| `Backend.API/Program.cs` | `RepairShop.Infrastructure.Persistence.Seeders.ApplicationDbContextInitialiser` | Resolve và chạy `InitialiseAsync` + `SeedAsync` lúc startup | Hợp lệ tại Composition Root, nhưng trộn khởi tạo/seed vào Web startup |
| `Backend.Application/Common/Interfaces` (6 interfaces) | `Backend.Application/Modules/*.DTOs` | `IAIService`, `IAIConsultationService`, `IAppointmentRepository`, `IRefreshTokenService`, `IReportsQueryService`, `ISlaQueryService` | Kéo theo Infrastructure triển khai phải biết trực tiếp các DTO tầng Application |
| `Backend.Infrastructure` (`SlaQueryService`) | `ICurrentUserService` | `SlaQueryService` đọc trực tiếp role và userId hiện tại để lọc dữ liệu | Đẩy logic phân quyền phạm vi dữ liệu vào lớp hạ tầng |

---

## 4. Phụ thuộc Xuyên Module & Vòng lặp trong `Backend.Domain`

**Verified Fact**: Dù `Backend.Domain` không phụ thuộc ngoài, các thư mục `Modules/*` bên trong lại tạo thành một đồ thị gắn kết chặt xoay quanh `RepairTicket`, với **5 cặp phụ thuộc vòng (Circular Namespace Dependencies)**:

```mermaid
flowchart LR
    T["Tickets (RepairTicket)"] <-->|"Customer.RepairTickets / Ticket.Customer"| C["Customers (Customer)"]
    T <-->|"Device.RepairTickets / Ticket.Device"| D["Devices (Device)"]
    T <-->|"Ticket.Quotes / Quote.RepairTicket"| Q["Quotes (Quote)"]
    C <-->|"Customer.Devices / Device.Customer"| D
    C <-->|"Customer.User / User.Customer"| ID["Identity (User)"]

    T -->|"CreateInvoice / internal Invoice"| B["Billing (Invoice)"]
    T -->|"UsePart / RecordAutoExport"| INV["Inventory (Part, Inventory)"]
    T -->|"WarrantyTickets / Warranty"| W["Warranty (Warranty)"]
    T -->|"CreateReview"| R["Reviews (Review)"]
    Q -->|"QuoteItem.Service"| CT["Content (Service)"]
    Q -->|"QuoteItem.Part"| INV
    SLA["SLA (TicketSLA)"] -->|"Navigation RepairTicket"| T
```

### Tác động Ràng buộc `internal` Constructor khi Tách Assembly
- `RepairTicket.CreateInvoice(...)` gọi `internal Invoice(...)` trong `Modules/Billing/Invoice.cs`.
- `RepairTicket.UsePart(...)` gọi `inventory.RecordAutoExport(...)` -> `internal InventoryTransaction(...)` trong `Modules/Inventory/InventoryTransaction.cs`, đồng thời tạo `TicketPart` giữ reference trực tiếp tới `Part`.
- `RepairTicket.CreateReview(...)` tạo `Review` (hiện constructor `public`, nhưng chỉ `RepairTicket` gọi).
- `RepairTicket.CreateWarranty(...)` tạo `Warranty` (constructor `public`).
- **Impact**: Hiện tại mọi module biên dịch chung trong `Backend.Domain.dll` nên các lời gọi `internal` và navigation EF Core hoạt động bình thường. Nếu tách `Backend.Domain` thành nhiều assembly riêng mà giữ nguyên cách gọi trực tiếp này, compiler sẽ báo lỗi ngay lập tức.

---

## 5. Phụ thuộc Xuyên Module trong `Backend.Application`

### 5.1 Giao tiếp Handler-to-Handler qua `IMediator` (3 điểm)
1. `Appointments` → `Tickets`: `ConvertAppointmentToTicketCommandHandler` gọi `CreateTicketCommand`.
2. `Warranty` → `Appointments`: `CreateWarrantyClaimCommandHandler` gọi `CreateAppointmentCommand`.
3. `Reports` → `Inventory`: `GetDashboardSummaryQueryHandler` gọi `GetInventoryDashboardQuery`.

### 5.2 Ma trận Phụ thuộc Repository / Service / Helper Xuyên Module

| Module nguồn | Handler / Component | Phụ thuộc sang Module khác | Kiểu phụ thuộc |
|---|---|---|---|
| **Identity** | `RegisterCommandHandler` | `ICustomerRepository` (`Customers`) | Ghi: `customer.LinkUser(user.Id)` nếu trùng SĐT |
| **Customers** | `CreateCustomerCommandHandler` | `IUserRepository` (`Identity`), `IAppointmentRepository` (`Appointments`) | Đọc `User` auto-link + gọi `ExecuteUpdateAsync` backfill `Appointment.CustomerId` |
| **Customers** | `GetCustomerTicketsQueryHandler` | `IRepairTicketRepository`, `TicketListItemResponse` (`Tickets`) | Đọc lịch sử ticket của khách |
| **Devices** | `CreateDeviceCommandHandler` | `ICustomerRepository` (`Customers`) | Kiểm tra khách hàng tồn tại |
| **Devices** | `GetDevicesByCustomerQueryHandler`, `GetDeviceRepairHistoryQueryHandler` | `IRepairTicketRepository`, `TicketListItemResponse` (`Tickets`), `ICustomerRepository` (`Customers`) | Đọc trạng thái active ticket & lịch sử sửa chữa |
| **Tickets** | `CreateTicketCommandHandler` | `ICustomerRepository` (`Customers`), `IDeviceRepository` (`Devices`) | Kiểm tra sở hữu thiết bị trước khi tạo phiếu |
| **Tickets** | `AssignTechnicianCommandHandler` | `IUserRepository` (`Identity`), `INotificationService` (`Notifications`) | Kiểm tra role Technician + gửi thông báo |
| **Tickets** | `SubmitDiagnosisCommandHandler` | `IDiagnosisSymptomRepository` (`Diagnostics`), `IPartRepository` & `IInventoryRepository` (`Inventory`), `IServiceRepository` (`Content`), `INotificationService` (`Notifications`) | Đọc tên/tồn kho xây chuỗi chẩn đoán + thông báo Receptionist |
| **Tickets** | `PassQualityCheckCommandHandler` | `IInspectionRepository` (`Inspections`), `ICustomerRepository` (`Customers`), `INotificationService` (`Notifications`) | Kiểm tra bắt buộc 3 checklist QA đạt chuẩn + thông báo khách |
| **Tickets** | `DeliverTicketCommandHandler` | `ICustomerRepository` (`Customers`), `INotificationService` (`Notifications`) | Thông báo khách hàng trong transaction |
| **Quotes** | `CreateQuoteCommandHandler` | `IRepairTicketRepository` & `IRepairStatusRepository` & `TicketNotificationHelper` (`Tickets`), `IServiceRepository` (`Content`), `IPartRepository` (`Inventory`), `ICustomerRepository` (`Customers`), `INotificationService` (`Notifications`) | Snapshot giá Service/Part, chuyển trạng thái `RepairTicket`, thông báo khách |
| **Quotes** | `ApproveQuoteCommandHandler`, `PublicApproveQuoteCommandHandler` | `IRepairTicketRepository`, `IRepairStatusRepository`, `ICustomerRepository`, `INotificationService` | Chuyển `RepairTicket` sang `IN_REPAIR`, thông báo Technician |
| **Inventory** | `UsePartCommandHandler` | `IRepairTicketRepository` (`Tickets`), `TicketAccessGuard`, `TicketPart` (`Tickets`) | Gọi `ticket.UsePart(...)` tạo `TicketPart` & trừ `Inventory` trong `IUnitOfWork` |
| **Billing** | `CreateInvoiceCommandHandler` | `IRepairTicketRepository` (`Tickets`), `QuoteStatus` (`Quotes`) | Đọc `Quote` đã duyệt, gọi `ticket.CreateInvoice` & `TrackNewInvoice` |
| **Warranty** | `CreateWarrantyCommandHandler` | `IRepairTicketRepository` (`Tickets`) | Gọi `ticket.CreateWarranty` & `TrackNewWarranty` |
| **Warranty** | `CreateWarrantyClaimCommandHandler` | `IRepairTicketRepository` (`Tickets`), `ICustomerRepository` (`Customers`), `IAppointmentRepository` (`Appointments`) | Xác thực điều kiện bảo hành, tạo lịch hẹn `WarrantyRevisit` |
| **Reviews** | `CreateReviewCommandHandler` | `IRepairTicketRepository` (`Tickets`), `ICustomerRepository` (`Customers`), `TicketAccessGuard` | Gọi `ticket.CreateReview` & `TrackNewReview` |
| **Inspections** | `InspectionHandlers` (`Get`, `Templates`, `Save`) | `IRepairTicketRepository` (`Tickets`), `ICustomerRepository` (`Customers`), `TicketAccessGuard` | Kiểm tra tồn tại ticket & quyền truy cập trước khi đọc/ghi checklist |
| **Appointments** | `Create/Confirm/Reject/Complete/MarkNoShow` | `ICustomerRepository` (`Customers`), `INotificationService` (`Notifications`), `IOtpGenerator` (`Auth` folder) | Sinh OTP tra cứu và gửi thông báo |

---

## 6. Phụ thuộc Xuyên Module trong `Backend.Infrastructure` & `Backend.API`

1. **`AppDbContext.SynchronizeTicketSlaLifecycleAsync`** ([AppDbContext.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/AppDbContext.cs#L67-L116)): Hook trực tiếp vào mọi lần `SaveChangesAsync()` để đọc `RepairTicket`, `RepairStatus`, `Device`, `SLAPolicy` và đóng/tạo `TicketSLA`.
2. **`RepairTicketRepository`** ([RepairTicketRepository.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Repositories/RepairTicketRepository.cs)): Dùng 13 `Include`/`ThenInclude` nối qua `Customer`, `Device`, `Quotes.Items`, `TicketParts.Part`, `Invoice`, `Warranty`, `Review`, `Users`, đồng thời quản lý `TrackNewInvoice`, `TrackNewWarranty`, `TrackNewReview`.
3. **Multi-Table LINQ Joins trong Repositories**:
   - `ServiceRepository.GetServiceRatingStatsAsync` join 5 bảng (`Reviews`, `RepairTickets`, `RepairStatuses`, `Quotes`, `QuoteItems`).
   - `ReviewRepository.GetByServiceIdAsync` join `Reviews`, `RepairTickets`, `RepairStatuses`, `Customers`, `Quotes`.
   - `WarrantyRepository` join `Warranties`, `RepairTickets`, `Devices`, `WarrantyPackages`, `Customers`.
   - `NotificationRepository.GetUserIdsByRoleAsync` truy vấn `Users` + `Roles`.
4. **Query Services & Workers đọc thẳng `AppDbContext`**: `ReportsQueryService`, `SlaQueryService`, `ServiceCatalogQueryService`, `SlaMonitoringWorker`, `AppointmentNoShowWorker`, `AIConsultationClient`.
5. **Controller Facades**: `TicketsController` dispatch command/query cho **7 module** (`Tickets`, `Quotes`, `Inventory`, `Inspections`, `Billing`, `Warranty`, `Reviews`); `PublicTrackingController` dispatch cho **3 module** (`Tickets`, `Quotes`, `Warranty`); `ServicesController` dispatch cho **2 module** (`Content`, `Reviews`).

### Bảng Bằng chứng Phụ thuộc (Evidence Table)

| Finding | Evidence | Relationship | Impact | Confidence |
|---|---|---|---|---|
| 5 cặp vòng lặp namespace trong `Backend.Domain` | [Customer.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Customers/Customer.cs), [Device.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Devices/Device.cs), [User.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Identity/User.cs), [Quote.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Quotes/Quote.cs), [RepairTicket.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Tickets/RepairTicket.cs) | Navigation properties 2 chiều cho EF Core | Không thể tách thẳng thành các assembly Domain riêng nếu chưa gỡ navigation chéo | High |
| `IRepairTicketRepository` giữ quyền track thực thể của 3 module khác | [IRepairTicketRepository.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Common/Interfaces/IRepairTicketRepository.cs) (`TrackNewInvoice`, `TrackNewWarranty`, `TrackNewReview`) | `Billing`, `Warranty`, `Reviews` ghi entity mới thông qua `RepairTicket` repository | Làm `Tickets` trở thành nút cổ chai về sở hữu dữ liệu và persistence | High |
| `Services` và `Reviews` gắn kết 2 chiều ở tầng Infrastructure & API | [ServiceRepository.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Repositories/ServiceRepository.cs), [ReviewRepository.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Repositories/ReviewRepository.cs), [ServicesController.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Controllers/ServicesController.cs#L58-L67) | Cả hai thực hiện SQL join 4–5 bảng xuyên `Content`/`Reviews`/`Tickets`/`Quotes` | Đòi hỏi Read Model hoặc API composition khi tách module | High |
