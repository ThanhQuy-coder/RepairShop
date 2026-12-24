# MODULE CATALOG – REPAIRSHOP BACKEND

> **Tài liệu Phase 0 – Architecture Discovery**  
> **Mục đích**: Lập danh mục các năng lực nghiệp vụ thực tế đã cài đặt, ánh xạ đầy đủ Entities, Commands/Queries, Handlers, Interfaces, Controllers, Bảng DB, Dependencies và phân loại phần Dùng chung / Chưa rõ quyền sở hữu (`Unassigned / Shared / Uncertain`).

---

## 1. Đối chiếu Tổ chức Thư mục Hiện tại vs Năng lực Nghiệp vụ

**Architectural Observation**: Thư mục `Modules/*` hiện tại giữa `Backend.Domain` (15 thư mục), `Backend.Application` (20 thư mục), và `Backend.API/Controllers` (26 controllers) **không khớp 1-1** với nhau hay với 15 module ứng viên chiến lược:

| Năng lực Nghiệp vụ (17 nhóm) | `Domain/Modules/*` | `Application/Modules/*` | `API/Controllers/*` | Trạng thái Ranh giới |
|---|---|---|---|---|
| 1. Identity | `Identity` | `Identity`, `Users`, *(+ `Auth/OtpGenerator` nhầm chỗ)* | `AuthController`, `UsersController` | Phân tách `Identity`/`Users` nhân tạo; `Auth/OtpGenerator` thuộc `Appointments` |
| 2. Customers | `Customers` | `Customers` | `CustomersController` | Rõ ràng; thiếu `UpdateCustomerCommandHandler` |
| 3. Devices | `Devices` | `Devices` | `DevicesController`, `BrandsController`, `DeviceModelsController` | Gộp cả Master Catalog (`Brand`/`DeviceModel`) và `Device` của khách |
| 4. Tickets | `Tickets` | `Tickets` | `TicketsController`, `PublicTrackingController` | Trung tâm điều phối; `TicketsController` ôm endpoints của 7 modules |
| 5. Quotes | `Quotes` | `Quotes` | `QuotesController`, *(+ `TicketsController`, `PublicTrackingController`)* | Gắn chặt với `RepairTicket`, `Service`, `Part` |
| 6. Inventory | `Inventory` | `Inventory` | `InventoryController`, `PartsController`, *(+ `TicketsController` cho `UsePart`)* | `UsePartCommand` sửa trực tiếp `RepairTicket` & `TicketPart` |
| 7. Billing | `Billing` | `Billing` | `InvoicesController`, *(+ `TicketsController` cho `CreateInvoice`)* | `Invoice` khởi tạo qua `RepairTicket.CreateInvoice` |
| 8. Warranty | `Warranty` | `Warranty`, `WarrantyPackage` | `WarrantyController`, `WarrantyPackagesController`, *(+ `TicketsController`, `PublicTrackingController`)* | `WarrantyPackage` bị tách thư mục riêng ở `Application` dù cùng thuộc `Domain/Warranty` |
| 9. Appointments | `Appointments` | `Appointments`, *(+ `Auth/OtpGenerator`)* | `AppointmentsController`, `TimeSlotsController` | Có Worker riêng (`AppointmentNoShowWorker`) |
| 10. Notifications | `Notifications` | `Notifications` | `NotificationsController`, `NotificationHub` | `NotificationService` đặt nhầm trong `Persistence/Repositories` |
| 11. SLA | `SLA` | `SLA` | `SlaController`, `SlaDashboardController`, `SlaReportsController` | Gắn chặt vào `AppDbContext.SaveChangesAsync` (`SynchronizeTicketSlaLifecycleAsync`) |
| 12. Reports | *Not Found* | `Reports` | `ReportsController` | Read-model thuần, tổng hợp nhiều module qua `IReportsQueryService` |
| 13. Content | `Content` | `Content` | `ArticlesController`, `ServicesController` | **Chồng lấn lớn**: trộn CMS (`Article`) với Danh mục dịch vụ (`Service`) |
| 14. Reviews | `Reviews` | `Reviews` | `ReviewsController`, *(+ `TicketsController`, `ServicesController`)* | `Review` gắn với `RepairTicket`; query theo `Service` JOIN 5 bảng |
| 15. AIAdvisory | *Not Found* | `AIAdvisory` | `AIAdvisoryController` | Lớp điều phối + `Infrastructure/AI/*` đọc dữ liệu 7 modules |
| 16. Diagnostics *(Bổ sung)* | `Diagnostics` | `Diagnostics` | `DiagnosisSymptomsController` | **Uncertain Ownership**: liên quan `Tickets` (`SubmitDiagnosis`) và Catalog |
| 17. Inspections *(Bổ sung)* | `Inspections` | `Inspections` | *(Nằm trong `TicketsController`)* | **Uncertain Ownership**: checklist QA thuộc vòng đời `Tickets`; `InspectionTemplates` DB không dùng |

---

## 2. Danh mục Chi tiết 17 Năng lực Nghiệp vụ

### 2.1 Module Ứng viên: `Identity` (gồm `Identity` + `Users`)
- **Trách nhiệm nghiệp vụ**: Đăng ký tự phục vụ cho `Customer`, đăng nhập JWT + Refresh Token Cookie, xem/sửa hồ sơ cá nhân, quản trị tài khoản nhân viên/người dùng (`CreateUser`, bật/tắt `IsActive`, đổi `Role`).
- **Entities chính** (`Backend.Domain/Modules/Identity`): `User` (inherits `BaseEntity`), `Role` (lookup `int`), `RefreshToken`.
- **Commands & Queries**:
  - `Identity`: `LoginCommand`, `RegisterCommand`, `UpdateMyProfileCommand`, `GetProfileQuery`.
  - `Users`: `CreateUserCommand`, `SetUserStatusCommand`, `SetUserRoleCommand`, `GetUsersQuery`.
- **Handlers & Services**: `LoginCommandHandler`, `RegisterCommandHandler`, `UpdateMyProfileCommandHandler`, `GetProfileQueryHandler`, `CreateUserCommandHandler`, `SetUserStatusCommandHandler`, `SetUserRoleCommandHandler`, `GetUsersQueryHandler`, `GetUsersQuery` + `UserCommandHandlers.cs`. *Dead code*: `IAuthService` / `AuthService`, `LoginRequest`, `RegisterRequest`.
- **Interfaces**: `IUserRepository`, `IRoleRepository`, `IPasswordHasher`, `IJwtTokenGenerator`, `IRefreshTokenService`, `ICurrentUserService`.
- **Controllers & Endpoints**:
  - `AuthController` (`/api/auth`): `POST register`, `POST login`, `POST refresh-token`, `POST logout`, `GET me`.
  - `UsersController` (`/api/users`): `GET /`, `POST /`, `PATCH {id}/status`, `PATCH {id}/role`, `GET me` (trùng `auth/me`), `PATCH/PUT me`.
- **Trách nhiệm Database**: Bảng `Users`, `Roles`, `RefreshTokens`.
- **Phụ thuộc sang năng lực khác**: `RegisterCommandHandler` phụ thuộc `ICustomerRepository` để tự động liên kết `Customer` trùng số điện thoại nếu `Customer.UserId == null`.
- **Tích hợp ngoài**: `Not Found` (dùng BCrypt nội bộ và JWT).
- **Tests liên quan**: `LoginCommandHandler`, `RegisterCommandHandler`, `UpdateMyProfileCommandHandler` (UnitTests); `RoleAuthorizationMatrixTests`, `ExtendedModulesScenarioTests` (IntegrationTests).
- **Nhận xét ranh giới**: `Identity` và `Users` cùng thao tác trên `User` + `Role`; `Auth/OtpGenerator` chỉ phục vụ `Appointments`, không thuộc `Identity`.

### 2.2 Module Ứng viên: `Customers`
- **Trách nhiệm nghiệp vụ**: Quản lý hồ sơ khách hàng (tại quầy hoặc đã liên kết `User`), tra cứu theo SĐT và xem lịch sử phiếu sửa chữa của khách.
- **Entities chính**: `Customer` (`BaseEntity`).
- **Commands & Queries**: `CreateCustomerCommand`, `UpdateCustomerCommand` *(thiếu Handler!)*, `FindCustomerByPhoneQuery`, `GetCustomerByIdQuery`, `GetCustomersQuery`, `GetCustomerTicketsQuery`.
- **Handlers**: `CreateCustomerCommandHandler`, `FindCustomerByPhoneQueryHandler`, `GetCustomerByIdQueryHandler`, `GetCustomersQueryHandler`, `GetCustomerTicketsQueryHandler`. *(Thiếu `UpdateCustomerCommandHandler`.)*
- **Interfaces**: `ICustomerRepository`.
- **Controllers & Endpoints**: `CustomersController` (`/api/customers`): `GET /`, `GET {id}`, `GET {id}/tickets`, `PUT {id}` *(lỗi runtime do thiếu handler)*, `POST /`, `GET find-by-phone`.
- **Trách nhiệm Database**: Bảng `Customers` (FK `UserId` -> `Users` `SetNull`).
- **Phụ thuộc sang năng lực khác**: `CreateCustomerCommandHandler` đọc `IUserRepository` (auto-link `User` trùng SĐT) và gọi `IAppointmentRepository.UpdateCustomerIdAsync` (backfill lịch hẹn cũ); `GetCustomerTicketsQueryHandler` gọi `IRepairTicketRepository` và trả `TicketListItemResponse` (`Tickets`).
- **Tích hợp ngoài**: `Not Found`.
- **Tests liên quan**: `CreateCustomerCommandValidator` (UnitTests); `HappyPathScenarioTests`, `FullEndToEndScenarioTests` (IntegrationTests).

### 2.3 Module Ứng viên: `Devices`
- **Trách nhiệm nghiệp vụ**: Quản lý danh mục chuẩn (`Brand`, `DeviceModel`) và hồ sơ thiết bị vật lý thuộc khách hàng (`Device`), kèm lịch sử sửa chữa của thiết bị.
- **Entities chính**: `Brand`, `DeviceModel`, `Device` (đều kế thừa `BaseEntity`).
- **Commands & Queries**:
  - `Brand`: `GetBrandsQuery`, `GetBrandByIdQuery`, `CreateBrandCommand`, `UpdateBrandCommand`, `ToggleBrandActiveCommand`, `DeleteBrandCommand` (trong `BrandHandlers.cs`).
  - `DeviceModel`: `GetDeviceModelsQuery`, `GetDeviceModelByIdQuery`, `CreateDeviceModelCommand`, `UpdateDeviceModelCommand`, `ToggleDeviceModelActiveCommand`, `DeleteDeviceModelCommand` (trong `DeviceModelHandlers.cs`).
  - `Device`: `CreateDeviceCommand`, `UpdateDeviceCommand`, `GetDeviceByIdQuery`, `GetDevicesByCustomerQuery`, `GetDeviceRepairHistoryQuery`.
- **Interfaces**: `IBrandRepository`, `IDeviceModelRepository`, `IDeviceRepository`.
- **Controllers & Endpoints**: `BrandsController` (`/api/brands`, 7 endpoints), `DeviceModelsController` (`/api/device-models`, 7 endpoints), `DevicesController` (`/api/devices`, 5 endpoints).
- **Trách nhiệm Database**: Bảng `Brands`, `DeviceModels`, `Devices`.
- **Phụ thuộc sang năng lực khác**: `CreateDeviceCommandHandler` kiểm tra `ICustomerRepository`; `GetDevicesByCustomerQueryHandler` gọi `IRepairTicketRepository.GetDeviceIdsWithActiveTicketAsync` tính `IsConvertTicket`; `GetDeviceRepairHistoryQueryHandler` gọi `IRepairTicketRepository` + `ICustomerRepository`.
- **Tích hợp ngoài**: `Not Found`.
- **Tests liên quan**: `CatalogAndReviewTests` (UnitTests cho Brand/DeviceModel); `HappyPathScenarioTests`, `IdorRegressionTests` (IntegrationTests).
- **Nhận xét ranh giới**: *Hypothesis*: `Brand` và `DeviceModel` là Master Catalog dùng chung, trong khi `Device` gắn chặt vòng đời `Customer` (`OnDelete.Cascade` từ `Customer` -> `Device`).

### 2.4 Module Ứng viên: `Tickets`
- **Trách nhiệm nghiệp vụ**: Lõi điều phối tiếp nhận thiết bị, tình trạng máy đầu vào, ảnh trước/sau sửa, phân công KTV, chẩn đoán, ghi chú sửa chữa, nghiệm thu QA (pass/fail), bàn giao và tra cứu tiến độ công khai.
- **Entities & Domain Logic**: `RepairTicket` (`BaseEntity`), `RepairStatus`, `RepairTicketStatusHistory`, `TicketImage`, `TicketPart`, `RepairTicketStateMachine`, *(+ dead `TicketStatusExtensions`)*.
- **Commands & Queries**: 12 Commands (`CreateTicket`, `UpdateIntakeCondition`, `UploadTicketImage`, `AssignTechnician`, `StartDiagnosis`, `SubmitDiagnosis`, `AddRepairNote`, `RecordCompletionNotes`, `StartQualityCheck`, `PassQualityCheck`, `FailQualityCheck`, `DeliverTicket`) + 5 Queries (`GetTicketById`, `GetTickets`, `GetTicketImages`, `GetTicketStatusHistory`, `TrackTicketByCode`).
- **Helpers / Mappers**: `TicketMapper`, `TicketNotificationHelper`, `TicketAccessGuard`.
- **Interfaces**: `IRepairTicketRepository`, `IRepairStatusRepository`, `ITicketCodeGenerator`.
- **Controllers & Endpoints**:
  - `TicketsController` (`/api/tickets`): Chứa **23 endpoints**, trong đó ngoài 15 endpoint của `Tickets`, nó còn chứa endpoint thuộc `Quotes` (2), `Inventory/UsePart` (1), `Inspections` (3), `Billing/CreateInvoice` (1), `Warranty` (3), `Reviews` (1).
  - `PublicTrackingController` (`/api/public/tickets/{ticketCode}/tracking`): Endpoint tra cứu công khai có rate limit.
- **Trách nhiệm Database**: Bảng `RepairTickets`, `RepairStatuses`, `RepairTicketStatusHistories`, `TicketImages`, `TicketParts`.
- **Phụ thuộc sang năng lực khác**: Rất cao — `Customer`, `Device`, `User`, `DiagnosisSymptom`, `Part`/`Inventory`, `Service`, `InspectionResult`, `NotificationService`, `FileStorageService`, và tự động kích hoạt `TicketSLA` qua `AppDbContext`.
- **Tích hợp ngoài**: `IFileStorageService` (`CloudinaryFileStorageService`) khi upload ảnh ticket (`UploadTicketImageCommandHandler`).
- **Tests liên quan**: `RepairTicketStateMachineRegressionTests`, `DomainEntityRulesTests`, `PublicQuoteActionsTests` (UnitTests); hầu hết `Scenarios/*.cs` (IntegrationTests).

### 2.5 Module Ứng viên: `Quotes`
- **Trách nhiệm nghiệp vụ**: Lập báo giá theo phiên bản (`Version`), báo giá lại (`NeedsRequote`), và xử lý khách hàng duyệt/từ chối báo giá (cả authenticated lẫn public theo SĐT + mã phiếu).
- **Entities chính**: `Quote` (`BaseEntity`, Aggregate Root), `QuoteItem`.
- **Commands & Queries**: `CreateQuoteCommand`, `ApproveQuoteCommand`, `RejectQuoteCommand`, `PublicApproveQuoteCommand`, `PublicRejectQuoteCommand`, `GetTicketQuotesQuery`, *(+ dead `RespondQuoteCommand`)*.
- **Helpers / Mappers**: `QuoteMapper`, `PublicQuoteActionHelper`, `QuoteAccessGuard`.
- **Interfaces**: `IQuoteRepository` *(global::)*.
- **Controllers & Endpoints**: `QuotesController` (`/api/quotes/{id}/approve`, `/reject`), `TicketsController` (`POST/GET /api/tickets/{id}/quotes`), `PublicTrackingController` (`PATCH /api/public/tickets/{ticketCode}/quotes/{quoteId}/approve|reject`).
- **Trách nhiệm Database**: Bảng `Quotes`, `QuoteItems` (FK `PartId` -> `Parts`, `ServiceId` -> `Services`).
- **Phụ thuộc sang năng lực khác**: `CreateQuoteCommandHandler` đọc `Service`, `Part`, `Customer`, mutates `RepairTicket` (`SubmitQuote`), dùng `TicketNotificationHelper` và `INotificationService`. `ApproveQuoteCommandHandler` & `PublicApproveQuoteCommandHandler` mutate `RepairTicket.ApproveQuote` và đẩy thông báo tới `Technician`.
- **Tests liên quan**: `PublicQuoteActionsTests`, `CommandValidatorsTests` (UnitTests); `HappyPathScenarioTests`, `QuoteRejectedScenarioTests`, `IdorRegressionTests` (IntegrationTests).

### 2.6 Module Ứng viên: `Inventory`
- **Trách nhiệm nghiệp vụ**: Quản lý danh mục linh kiện (`Part`), tồn kho 1-1 (`Inventory`), lịch sử xuất/nhập/điều chỉnh (`InventoryTransaction`), cảnh báo tồn thấp và xuất dùng linh kiện vào phiếu sửa chữa (`UsePart`).
- **Entities chính**: `Part` (`BaseEntity`), `Inventory` (`BaseEntity`, Aggregate Root), `InventoryTransaction`.
- **Commands & Queries**: `CreatePartCommand`, `UpdatePartCommand`, `CreateInventoryTransactionCommand`, `UsePartCommand` *(global::)*; Queries: `GetInventoryDashboardQuery`, `GetInventoryQuery`, `GetInventoryTransactionsQuery`, `GetLowStockPartsQuery`, `GetPartByIdQuery`, `GetPartsListQuery`, *(+ dead `GetPartsQuery`)*.
- **Interfaces**: `IPartRepository` *(global::)*, `IInventoryRepository`.
- **Controllers & Endpoints**: `InventoryController` (`/api/inventory`, 5 endpoints), `PartsController` (`/api/parts`, 4 endpoints), `TicketsController` (`POST /api/tickets/{id}/parts`).
- **Trách nhiệm Database**: Bảng `Parts`, `Inventories`, `InventoryTransactions`.
- **Phụ thuộc sang năng lực khác**: `UsePartCommandHandler` phụ thuộc `IRepairTicketRepository`, `TicketAccessGuard`, gọi `ticket.UsePart(...)` tạo `TicketPart` (`Tickets`) và ghi `InventoryTransaction` (`Export`). `InventoryRepository.SearchTransactionsAsync` join với `Users`.
- **Tests liên quan**: `DomainEntityRulesTests`, `CommandValidatorsTests` (UnitTests); `UsePartStockScenarioTests`, `FullEndToEndScenarioTests` (IntegrationTests).

### 2.7 Module Ứng viên: `Billing`
- **Trách nhiệm nghiệp vụ**: Tạo hóa đơn cho phiếu sửa chữa ở trạng thái `READY_FOR_PICKUP` dựa trên tổng tiền `Quote` đã `Approved` và ghi nhận thanh toán (`Cash` / `Transfer`).
- **Entities chính**: `Invoice` (`BaseEntity`, constructor `internal`).
- **Commands & Queries**: `CreateInvoiceCommand`, `MarkInvoicePaidCommand` *(toàn bộ `Application/Modules/Billing` nằm ở `global::`)*.
- **Interfaces**: `IInvoiceRepository` *(global::)*.
- **Controllers & Endpoints**: `TicketsController` (`POST /api/tickets/{id}/invoice`), `InvoicesController` (`PATCH /api/invoices/{id}/pay`).
- **Trách nhiệm Database**: Bảng `Invoices` (1-1 với `RepairTickets`, FK `QuoteId` -> `Quotes`, `CreatedByUserId` -> `Users`).
- **Phụ thuộc sang năng lực khác**: `CreateInvoiceCommandHandler` phụ thuộc `IRepairTicketRepository` và tạo `Invoice` thông qua `ticket.CreateInvoice(...)` của `RepairTicket`.
- **Tích hợp ngoài**: `Not Found` (không tích hợp cổng thanh toán trực tuyến).
- **Tests liên quan**: `CoreModuleHandlersTests`, `DomainEntityRulesTests` (UnitTests); `HappyPathScenarioTests`, `FullEndToEndScenarioTests` (IntegrationTests).

### 2.8 Module Ứng viên: `Warranty` (gồm `Warranty` + `WarrantyPackage`)
- **Trách nhiệm nghiệp vụ**: Quản trị các gói bảo hành (`WarrantyPackage`), cấp phiếu bảo hành sau khi bàn giao (`DELIVERED`), tra cứu bảo hành công khai/khách hàng/nhân viên và tạo yêu cầu bảo hành tái sửa (`CreateWarrantyClaim`).
- **Entities chính**: `Warranty`, `WarrantyPackage` (cả hai kế thừa `BaseEntity`).
- **Commands & Queries**:
  - `Warranty`: `CreateWarrantyCommand`, `CreateWarrantyClaimCommand`, `GetMyWarrantiesQuery`, `GetWarrantyByTicketQuery`, `SearchWarrantyForStaffQuery`, `TrackWarrantyByCodeQuery`.
  - `WarrantyPackage`: `GetWarrantyPackagesQuery`, `CreateWarrantyPackageCommand`, `UpdateWarrantyPackageCommand`, `ToggleWarrantyPackageCommand`, `DeleteWarrantyPackageCommand` (trong `WarrantyPackageHandlers.cs`).
- **Interfaces**: `IWarrantyRepository`, `IWarrantyPackageRepository`, `IWarrantyCodeGenerator` *(global::)*.
- **Controllers & Endpoints**: `WarrantyController` (`/api/warranty/my`, `staff/search`), `WarrantyPackagesController` (`/api/warranty-packages`, 6 endpoints), `TicketsController` (`POST/GET {id}/warranty`, `POST {id}/warranty-claim`), `PublicTrackingController` (`GET /api/public/warranties/{warrantyCode}/tracking`).
- **Trách nhiệm Database**: Bảng `Warranties`, `WarrantyPackages`.
- **Phụ thuộc sang năng lực khác**: `CreateWarrantyCommandHandler` gọi `IRepairTicketRepository` (`ticket.CreateWarranty` + `TrackNewWarranty`); `CreateWarrantyClaimCommandHandler` gọi `IRepairTicketRepository`, `ICustomerRepository`, `IAppointmentRepository` và gửi `CreateAppointmentCommand` qua `IMediator`.
- **Tests liên quan**: `DomainEntityRulesTests`, `AISecurityAndResilienceTests` (UnitTests); `WarrantyClaimScenarioTests`, `ExtendedModulesScenarioTests` (IntegrationTests).

### 2.9 Module Ứng viên: `Appointments`
- **Trách nhiệm nghiệp vụ**: Cấu hình khung giờ (`TimeSlotConfig`), tra cứu slot trống theo ngày, đặt lịch công khai/khách hàng/bảo hành, tra cứu bằng `LookupToken`, xác nhận/từ chối/hủy/check-in/no-show/hoàn tất và chuyển lịch hẹn sang `RepairTicket`.
- **Entities chính**: `Appointment`, `TimeSlotConfig` (không kế thừa `BaseEntity`).
- **Commands & Queries**: `CreateAppointment`, `ConfirmAppointment`, `RejectAppointment`, `CancelAppointment`, `ArriveAppointment`, `MarkNoShowAppointment`, `CompleteAppointment`, `ConvertAppointmentToTicket`, 4 `TimeSlot` commands; `GetAvailableSlots`, `GetStaffAppointments`, `GetAppointmentDetail`, `GetMyAppointments`, `GetTimeSlots`, `LookupAppointment`.
- **Interfaces**: `IAppointmentRepository`, `ITimeSlotConfigRepository`, `IBusinessClock`, `IOtpGenerator` *(hiện đặt ở `Modules/Auth`)*.
- **Controllers & Endpoints**: `AppointmentsController` (`/api/appointments`, 12 endpoints), `TimeSlotsController` (`/api/time-slots`, 5 endpoints).
- **Trách nhiệm Database**: Bảng `Appointments` (có `xmin` row version và `pg_advisory_xact_lock`), `TimeSlotConfigs`.
- **Phụ thuộc sang năng lực khác**: `ConvertAppointmentToTicketCommandHandler` gọi `IMediator.Send(CreateTicketCommand)`; `CreateAppointmentCommandHandler` đẩy thông báo qua `INotificationService`.
- **Background Worker**: `AppointmentNoShowWorker` (`Backend.Infrastructure/Appointments/`) chạy mỗi 5 phút tự động chuyển `Pending`/`Confirmed` quá hạn sang `NoShow`.
- **Tests liên quan**: `CommandValidatorsTests` (UnitTests); `AppointmentConcurrencyScenarioTests`, `AppointmentNotificationScenarioTests` (IntegrationTests).

### 2.10 Module Ứng viên: `Notifications`
- **Trách nhiệm nghiệp vụ**: Lưu trữ thông báo người dùng, đánh dấu đã đọc (đơn lẻ/toàn bộ), đếm chưa đọc và đẩy thông báo realtime qua SignalR.
- **Entities chính**: `Notification` (không kế thừa `BaseEntity`).
- **Commands & Queries**: `MarkNotificationReadCommand`, `MarkAllNotificationsReadCommand`, `GetMyNotificationsQuery`, `GetUnreadCountQuery`.
- **Guard**: `NotificationAccessGuard`.
- **Interfaces & Services**: `INotificationRepository`, `INotificationService` (`NotificationService` nằm trong `Persistence/Repositories/`), `INotificationPusher` (`SignalRNotificationPusher` nằm trong `Backend.API/Hubs/`).
- **Controllers & Endpoints**: `NotificationsController` (`/api/notifications`, 4 endpoints) + `NotificationHub` (`/hubs/notifications`).
- **Trách nhiệm Database**: Bảng `Notifications`.
- **Phụ thuộc sang năng lực khác**: `NotificationRepository.GetUserIdsByRoleAsync` truy vấn `Users`/`Roles`; được hầu hết các module nghiệp vụ (`Tickets`, `Quotes`, `Appointments`, `SlaMonitoringWorker`) gọi qua `INotificationService`.
- **Tests liên quan**: `NotificationOwnershipScenarioTests`, `SignalRRealtimeScenarioTests`, `AppointmentNotificationScenarioTests` (IntegrationTests).

### 2.11 Module Ứng viên: `SLA`
- **Trách nhiệm nghiệp vụ**: Cấu hình chính sách SLA theo `(StatusCode, DeviceType)`, theo dõi thời hạn từng bước của `RepairTicket` (`TicketSLA`), cảnh báo `DueSoon`/`Overdue`, thống kê dashboard và phân tích tuân thủ SLA.
- **Entities chính**: `SLAPolicy`, `TicketSLA` (đều kế thừa `BaseEntity`).
- **Commands & Queries**: `CreateSlaPolicyCommand`, `UpdateSlaPolicyCommand`, `GetSlaPoliciesQuery`, `GetSlaSummaryQuery`, cộng thêm 3 phương thức gọi thẳng `ISlaQueryService` từ controller (`GetTicketsAsync`, `GetAnalyticsAsync`, `GetMyTicketsAsync`).
- **Interfaces**: `ISlaPolicyRepository`, `ISlaQueryService`.
- **Controllers & Endpoints**: `SlaController` (`/api/sla/policies`), `SlaDashboardController` (`/api/sla/tickets`, `/api/sla/my-tickets`, `/api/reports/sla-analytics`), `SlaReportsController` (`/api/reports/sla-summary`).
- **Trách nhiệm Database**: Bảng `SLAPolicies` (`DeviceType` lưu `integer?`), `TicketSLAs`.
- **Phụ thuộc & Hook ngầm**: `AppDbContext.SynchronizeTicketSlaLifecycleAsync` tự động hoàn thành/khởi tạo `TicketSLA` dựa trên `RepairTicket` + `Device` + `SLAPolicy`; `SlaQueryService` đọc chéo `RepairTickets`, `Customers`, `Devices`, `Users`, `RepairStatuses`; `SlaMonitoringWorker` (5 phút/lần) gọi `INotificationService` gửi cảnh báo `SLA_OVERDUE`.
- **Tests liên quan**: `SlaLifecycleTests` (UnitTests); `SlaManagementScenarioTests`, `RoleAuthorizationMatrixTests` (IntegrationTests).

### 2.12 Module Ứng viên: `Reports`
- **Trách nhiệm nghiệp vụ**: Cung cấp KPI tổng hợp dashboard, báo cáo doanh thu, hiệu suất kỹ thuật viên và báo cáo lợi nhuận gộp (`AdminOnly`).
- **Entities chính**: `Not Found` (không sở hữu bảng riêng).
- **Queries & Handlers**: `GetDashboardSummaryQuery`, `GetRevenueReportQuery`, `GetTechnicianPerformanceQuery`, `GetProfitReportQuery`.
- **Interfaces**: `IReportsQueryService` (`ReportsQueryService` trong `Persistence/Repositories/`).
- **Controllers & Endpoints**: `ReportsController` (`/api/reports`, 4 endpoints).
- **Phụ thuộc sang năng lực khác**: `GetDashboardSummaryQueryHandler` gọi `IMediator.Send(GetInventoryDashboardQuery)` (`Inventory`); `ReportsQueryService` đọc trực tiếp `RepairTickets`, `Invoices`, `Users`, `Quotes`, `QuoteItems`, `Services`, `TicketParts`, `Customers`.
- **Tests liên quan**: `RoleAuthorizationMatrixTests`, `FullEndToEndScenarioTests` (IntegrationTests).

### 2.13 Module Ứng viên: `Content` *(Chồng lấn với Catalog `Service`)*
- **Trách nhiệm nghiệp vụ**: Hiện gộp chung hai trách nhiệm khác biệt: (1) Quản lý bài viết/tin tức (`Article` - CMS) và (2) Quản lý danh mục dịch vụ sửa chữa (`Service` - bảng giá tham khảo, upload ảnh dịch vụ, tổng hợp điểm đánh giá dịch vụ).
- **Entities chính**: `Article`, `Service` (đều kế thừa `BaseEntity`).
- **Commands & Queries**:
  - `Article`: `CreateArticle`, `UpdateArticle`, `ToggleArticlePublish`, `DeleteArticle`, `GetArticles`, `GetArticleById` (`ArticleCommands.cs`, `ArticleQueries.cs`).
  - `Service`: `CreateService`, `UpdateService`, `UploadServiceImage`, `ToggleServicePublish` (trong `DeleteServiceCommand.cs`), `GetServices`, `GetServiceById`.
- **Validators**: `ImageFileValidator`, `CreateServiceCommandValidator`, `UpdateServiceCommandValidator`.
- **Interfaces**: `IArticleRepository`, `IServiceRepository`.
- **Controllers & Endpoints**: `ArticlesController` (`/api/articles`, 7 endpoints), `ServicesController` (`/api/services`, 7 endpoints — trong đó `GET {id}/reviews` điều hướng sang `Reviews`!).
- **Trách nhiệm Database**: Bảng `Articles`, `Services`.
- **Phụ thuộc sang năng lực khác**: `ServiceRepository.GetServiceRatingStatsAsync` join 5 bảng qua `Reviews`, `RepairTickets`, `RepairStatuses`, `Quotes`, `QuoteItems`; `ServicesController` gọi `GetServiceReviewsQuery` (`Reviews`).
- **Tích hợp ngoài**: `IFileStorageService` (`CloudinaryFileStorageService`) upload/xóa ảnh dịch vụ.
- **Tests liên quan**: `CatalogAndReviewTests` (UnitTests); `FullEndToEndScenarioTests`, `AIAdvisoryWithRealServiceTests` (IntegrationTests).

### 2.14 Module Ứng viên: `Reviews`
- **Trách nhiệm nghiệp vụ**: Khách hàng đánh giá 1–5 sao cho phiếu đã `DELIVERED`, xem đánh giá công khai (chung và theo dịch vụ) và Admin ẩn/hiện đánh giá.
- **Entities chính**: `Review` (`BaseEntity`, check constraint `1..5`).
- **Commands & Queries**: `CreateReviewCommand`, `ToggleReviewVisibilityCommand`, `GetReviewsQuery`, `GetServiceReviewsQuery`.
- **Interfaces**: `IReviewRepository`.
- **Controllers & Endpoints**: `ReviewsController` (`/api/reviews`, 4 endpoints), `TicketsController` (`POST {id}/review`), `ServicesController` (`GET {id}/reviews`).
- **Trách nhiệm Database**: Bảng `Reviews`.
- **Phụ thuộc sang năng lực khác**: `CreateReviewCommandHandler` phụ thuộc `IRepairTicketRepository` (`ticket.CreateReview` + `TrackNewReview`), `ICustomerRepository`, `TicketAccessGuard`; `ReviewRepository.GetByServiceIdAsync` join `RepairTickets`, `RepairStatuses`, `Customers`, `Quotes`.
- **Tests liên quan**: `CatalogAndReviewTests`, `DomainEntityRulesTests`, `CommandValidatorsTests` (UnitTests); `FullEndToEndScenarioTests`, `IdorRegressionTests` (IntegrationTests).

### 2.15 Module Ứng viên: `AIAdvisory`
- **Trách nhiệm nghiệp vụ**: Tư vấn chẩn đoán/báo giá nhanh (`/api/ai/advice`) và tư vấn hội thoại đa tác tử MAS (`/api/ai/consult`) có hậu kiểm dữ liệu thực từ DB.
- **Entities chính**: `Not Found` (stateless, không lưu lịch sử hội thoại xuống DB).
- **Commands & Handlers**: `GetAIAdviceCommand` / `Handler`, `GetConsultationCommand` / `Handler`.
- **Interfaces & Infrastructure**: `IAIService` (`AIServiceClient`), `IAIConsultationService` (`AIConsultationClient`), `IServiceCatalogQueryService` (`ServiceCatalogQueryService`), `IAICircuitBreaker` (`AICircuitBreaker`), `AIPriceRangeValidator`.
- **Controllers & Endpoints**: `AIAdvisoryController` (`/api/ai/advice`, `/api/ai/consult`).
- **Phụ thuộc sang năng lực khác**: `AIConsultationClient` đọc chéo `Service`, `Part`, `Inventory`, `TimeSlotConfig`, `Appointment`, `WarrantyPackage`, `Warranty`, `RepairTicket`, `Customer`.
- **Tích hợp ngoài**: HTTP `POST /v1/advisory` và `POST /v1/agents/execute` tới FastAPI AI Service với header `X-Internal-Api-Key`.
- **Tests liên quan**: `GetAIAdviceCommandHandlerTests`, `GetConsultationCommandHandlerTests`, `GetConsultationCommandValidatorTests`, toàn bộ 8 file trong `UnitTests/Infrastructure/AI/*`; `AIAdvisoryWithRealServiceTests` (IntegrationTests).

### 2.16 Năng lực Bổ sung: `Diagnostics` *(Uncertain Ownership)*
- **Trách nhiệm nghiệp vụ**: Quản lý danh mục triệu chứng chuẩn hóa theo `DeviceType` phục vụ bước chẩn đoán.
- **Entities chính**: `DiagnosisSymptom` (`BaseEntity`).
- **Commands & Queries**: `CreateDiagnosisSymptom`, `UpdateDiagnosisSymptom`, `ToggleDiagnosisSymptom`, `GetDiagnosisSymptoms` (`DiagnosisSymptomCommands.cs`, `GetDiagnosisSymptomsQuery.cs`).
- **Interfaces & Controllers**: `IDiagnosisSymptomRepository`; `DiagnosisSymptomsController` (`/api/diagnosis-symptoms`, 5 endpoints).
- **Trách nhiệm Database**: Bảng `DiagnosisSymptoms`.
- **Phụ thuộc**: Được `Tickets/SubmitDiagnosisCommand` đọc qua `IDiagnosisSymptomRepository.GetByIdsAsync`.
- **Tests liên quan**: *Not Found* (không có unit test hay integration test chuyên biệt cho `DiagnosisSymptomsController`).

### 2.17 Năng lực Bổ sung: `Inspections` *(Uncertain Ownership)*
- **Trách nhiệm nghiệp vụ**: Lưu và tra cứu kết quả kiểm tra checklist 3 loại (`Functional`, `Appearance`, `RepairVerification`) gắn chặt vào điều kiện đạt QA (`PassQualityCheck`) của `RepairTicket`.
- **Entities chính**: `InspectionTemplate` (`BaseEntity`), `InspectionResult` (`BaseEntity`), `InspectionItemResult`.
- **Commands & Queries**: `GetInspectionQuery`, `GetInspectionTemplatesQuery`, `SaveInspectionCommand` (trong `InspectionDtos.cs` & `InspectionHandlers.cs`).
- **Interfaces & Controllers**: `IInspectionRepository`; không có Controller riêng — gắn vào `TicketsController` (`GET/PUT /api/tickets/{id}/inspections/{type}`, `GET /api/tickets/{id}/inspection-templates/{type}`).
- **Trách nhiệm Database**: Bảng `InspectionTemplates` (**không được truy vấn lúc runtime** — `InspectionRepository.GetTemplatesAsync` sinh dữ liệu từ static catalog trong code), `InspectionResults`, `InspectionItemResults`.
- **Phụ thuộc**: `InspectionHandlers` gọi `IRepairTicketRepository`, `ICustomerRepository`, `TicketAccessGuard`; ngược lại `Tickets/PassQualityCheckCommandHandler` đọc `IInspectionRepository` để chặn chuyển sang `READY_FOR_PICKUP` nếu chưa đạt đủ 3 checklist.
- **Tests liên quan**: `CoreModuleHandlersTests` (`SaveInspectionCommandHandler` UnitTest); `ExtendedModulesScenarioTests`, `WorkflowHelpers` (IntegrationTests).

---

## 3. Phân loại Thành phần Dùng chung / Chưa rõ Quyền sở hữu (`Unassigned / Shared / Uncertain`)

| Thành phần | Vị trí | Phân loại | Lý do & Ghi chú |
|---|---|---|---|
| `ApiErrorResponse` | `Backend.Shared/Models/ApiErrorResponse.cs` | **Genuinely Shared** | Model chuẩn hóa JSON lỗi HTTP dùng chung cho `ExceptionHandlingMiddleware` |
| `BaseEntity`, `DomainException`, `Roles`, `DeviceType` | `Backend.Domain/Common/*` | **Shared Kernel (hiện tại)** | Khái niệm cốt lõi dùng trên toàn hệ thống |
| `RepairStatusCodes`, `QuoteStatus`, `QuoteItemType`, `SLAStatus`, `NotificationTypes`, `InsufficientStockException`, `InvalidTicket*Exception` | `Backend.Domain/Common/*` | **Misplaced / Module-Specific** | Đặt tại `Domain/Common` nhưng ngữ nghĩa thuộc riêng `Tickets`, `Quotes`, `SLA`, `Notifications`, `Inventory` |
| `ValidationBehaviour`, `ICurrentUserService`, `IBusinessClock`, `IUnitOfWork`, `IFileStorageService`, `IPasswordHasher`, `IJwtTokenGenerator`, `INotificationService`, `INotificationPusher`, Application Exceptions | `Backend.Application/Common/*` | **Shared Technical / Cross-Cutting** | Hạ tầng ứng dụng dùng chung; riêng `TicketAccessGuard`, `QuoteAccessGuard`, `NotificationAccessGuard` mang logic nghiệp vụ theo module |
| `OtpGenerator` (`IOtpGenerator`) | `Backend.Application/Modules/Auth/OtpGenerator.cs` | **Uncertain / Misplaced** | Đặt trong thư mục `Modules/Auth` nhưng chỉ được `Appointments` sử dụng để sinh `LookupToken` |
| `ServiceCatalogQueryService` | `Persistence/Repositories/ServiceCatalogQueryService.cs` | **Uncertain / Integration Read Adapter** | Đọc `Services` (`Content`) + `Parts`/`Inventories` (`Inventory`) phục vụ riêng `AIAdvisory` |
| `TicketCodeGenerator` vs `WarrantyCodeGenerator` | `ExternalServices/` vs `Persistence/Repositories/` | **Misplaced** | Thuật toán giống hệt nhau dùng `AppDbContext`, nhưng bị đặt ở 2 thư mục khác nhau và `WarrantyCodeGenerator` nằm ở `global::` |
| `PublicTrackingController` | `Backend.API/Controllers/PublicTrackingController.cs` | **Shared Public API Facade** | Cố tình tách khỏi `TicketsController` để cô lập endpoint `[AllowAnonymous]` cho `Tickets`, `Quotes`, `Warranty` |
| `TicketsController` | `Backend.API/Controllers/TicketsController.cs` | **Uncertain / Aggregated API Facade** | URL REST theo tài nguyên `/api/tickets/{id}/*` gom hành động của 7 năng lực nghiệp vụ vào 1 controller |
