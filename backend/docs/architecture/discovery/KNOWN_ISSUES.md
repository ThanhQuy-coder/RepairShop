# KNOWN ISSUES – REPAIRSHOP BACKEND

> **Tài liệu Phase 0 – Architecture Discovery**  
> **Nguyên tắc**: Chỉ ghi nhận các vấn đề thực sự tồn tại đã được xác minh bằng mã nguồn (Evidence-based). Không gán lỗi chỉ vì hệ thống hiện tại chưa theo Modular Monolith.

---

## Bảng Tổng hợp Nhanh

| ID | Tiêu đề | Severity | Confidence | Thành phần chính |
|---|---|---|---|---|
| `ISS-001` | Thiếu `UpdateCustomerCommandHandler` gây crash runtime | **High** | High | `Customers` / `CustomersController` |
| `ISS-002` | `CreateQuoteCommandHandler` gọi `TrackNewStatusHistory` vô điều kiện khi Re-quote | **High** | High | `Quotes` / `Tickets` |
| `ISS-003` | `appsettings.Development.json` chứa secret thực + bật cứng `EnableSensitiveDataLogging()` | **High** | High | `API` / `Infrastructure` |
| `ISS-004` | 70 file thiếu `namespace` (`global::`) và 4 file sai `namespace` | **High** | High | Toàn bộ Backend |
| `ISS-005` | `NotificationService.CreateAsync` gọi `SaveChangesAsync()` sớm bên trong transaction & N+1 | **Medium** | High | `Notifications` / `Appointments` / `Tickets` |
| `ISS-006` | Raw BCL exceptions rơi xuống `500 InternalServerError` thay vì 400/401/404/409 | **Medium** | High | `Middleware` / nhiều Handlers |
| `ISS-007` | Mâu thuẫn `ON_HOLD` giữa `RepairTicket.StartRepair` và `RepairTicketStateMachine` + Dead code | **Medium** | High | `Domain/Tickets` |
| `ISS-008` | Sinh JWT 2 lần ở `AuthController` + Dead code `IAuthService`/`AuthService` | **Medium** | High | `Identity` / `AuthController` |
| `ISS-009` | `CurrentUserService.Email` luôn trả về `null` do lệch tên Claim | **Medium** | High | `Infrastructure/Identity` |
| `ISS-010` | Mất trường `Type` và `ParentTicketId` trong 2 Query Handler của `Appointments` | **Medium** | High | `Appointments/Queries` |
| `ISS-011` | `GetDeviceIdsWithActiveTicketAsync` không lọc trạng thái kết thúc | **Medium** | High | `RepairTicketRepository` / `Devices` |
| `ISS-012` | `app.UseRateLimiter()` đặt sau `app.MapControllers()` trong `Program.cs` | **Medium** | High | `Backend.API/Program.cs` |
| `ISS-013` | Thiếu `TicketAccessGuard` cho Technician ở endpoints ảnh, báo giá và bảo hành | **Medium** | High | `Tickets` / `Quotes` / `Warranty` |
| `ISS-014` | Truy vấn N+1 ở `Inventory`, `SubmitDiagnosis`, `CreateQuote`, `ReportsQueryService` | **Medium** | High | `Inventory` / `Tickets` / `Quotes` / `Reports` |
| `ISS-015` | Bảng `InspectionTemplates` bị bỏ qua hoàn toàn lúc runtime | **Low** | High | `Inspections` / `InspectionRepository` |
| `ISS-016` | Bất nhất validate `DeviceType` (thiếu `Tablet`/`Smartwatch`) và kiểu lưu `SLAPolicy.DeviceType` | **Low** | High | `Inventory` / `AIAdvisory` / `SLA` |
| `ISS-017` | `AICircuitBreaker.HalfOpen` không giới hạn 1 probe; `Warranty.Void` không lưu lý do | **Low** | High | `Infrastructure/AI` / `Domain/Warranty` |

---

## Chi tiết Từng Vấn đề

### `ISS-001` – Thiếu `UpdateCustomerCommandHandler` cho `PUT /api/customers/{id}`
- **Description**: `CustomersController.Update` gửi `UpdateCustomerCommand` qua `IMediator.Send`, nhưng không có bất kỳ class nào cài đặt `IRequestHandler<UpdateCustomerCommand, CustomerResponse>` trong toàn bộ solution. Gọi endpoint này sẽ văng exception từ MediatR (`500`).
- **Evidence**: [CustomersController.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Controllers/CustomersController.cs#L49-L58), [UpdateCustomerCommand.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Customers/Commands/UpdateCustomerCommand.cs).
- **Affected Components**: `CustomersController`, `Backend.Application/Modules/Customers`.
- **Architectural Impact**: Chức năng cập nhật khách hàng hoàn toàn không hoạt động.
- **Severity**: High | **Confidence**: High
- **Suggested Investigation for Later Phase**: Bổ sung `UpdateCustomerCommandHandler` + Validator + Integration Test trước khi tái cấu trúc module `Customers`.

### `ISS-002` – `CreateQuoteCommandHandler` gọi `TrackNewStatusHistory` vô điều kiện khi Re-quote
- **Description**: Khi `isRequote == true`, handler không gọi `ticket.SubmitQuote(...)` (không tạo `RepairTicketStatusHistory` mới), nhưng dòng 119 vẫn gọi `_ticketRepository.TrackNewStatusHistory(ticket.StatusHistories.Last())`, ép `EntityState.Added` lên bản ghi lịch sử đã có sẵn PK trong DB → nguy cơ lỗi duplicate primary key khi `SaveChangesAsync()`.
- **Evidence**: [CreateQuoteCommandHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Quotes/Commands/CreateQuoteCommandHandler.cs#L114-L120).
- **Affected Components**: `Quotes`, `Tickets`, `RepairTicketRepository`.
- **Architectural Impact**: Luồng Re-quote sau khi khách từ chối báo giá có rủi ro lỗi nghiêm trọng ở tầng persistence.
- **Severity**: High | **Confidence**: High
- **Suggested Investigation for Later Phase**: Chỉ gọi `TrackNewStatusHistory` bên trong nhánh `if (!isRequote)` và viết Integration Test đầy đủ cho kịch bản Re-quote.

### `ISS-003` – Lưu credentials thực trong `appsettings.Development.json` & bật cứng `EnableSensitiveDataLogging()`
- **Description**: File `appsettings.Development.json` đang chứa giá trị thật (không phải placeholder) cho `ConnectionStrings:DefaultConnection`, `Jwt:Secret`, `Cloudinary` và `AIService:InternalApiKey`. Đồng thời `AddInfrastructure` bật vô điều kiện `EnableDetailedErrors()`, `EnableSensitiveDataLogging()` và `LogTo(Console.WriteLine)` cho mọi môi trường.
- **Evidence**: [appsettings.Development.json](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/appsettings.Development.json), [Backend.Infrastructure/DependencyInjection.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/DependencyInjection.cs#L38-L43).
- **Affected Components**: `Backend.API`, `Backend.Infrastructure`.
- **Architectural Impact**: Rủi ro lộ secret và dữ liệu nhạy cảm ra log/console khi triển khai ngoài môi trường phát triển.
- **Severity**: High | **Confidence**: High
- **Suggested Investigation for Later Phase**: Chuyển secrets sang User Secrets / Environment Variables và chỉ bật `EnableSensitiveDataLogging` khi `IsDevelopment()`.

### `ISS-004` – 70 file thiếu `namespace` (`global::`) và 4 file sai `namespace`
- **Description**: 70 file `.cs` (chưa tính `Program.cs`) bỏ trống khai báo `namespace`; 4 file khác khai báo sai `namespace` so với vị trí thư mục/layer (điển hình `ArriveAppointmentCommand.cs` nằm ở `Backend.Application` nhưng khai báo `namespace RepairShop.Domain.Modules.Appointments;`). Ngoài ra tên assembly `Backend.*` lệch với namespace `RepairShop.*`.
- **Evidence**: Danh sách 70 file trong [DEPENDENCY_MAP.md](./DEPENDENCY_MAP.md#L25-L41); [ArriveAppointmentCommand.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Appointments/Commands/ArriveAppointmentCommand.cs#L4).
- **Affected Components**: `API`, `Application`, `Domain`, `Infrastructure`.
- **Architectural Impact**: Che giấu phụ thuộc xuyên module và làm quy tắc kiểm tra kiến trúc (`NetArchTest`/`ArchUnitNET`) khó áp dụng chính xác.
- **Severity**: High | **Confidence**: High
- **Suggested Investigation for Later Phase**: Chuẩn hóa namespace đồng bộ theo module/layer như bước dọn dẹp (hygiene) đầu Phase 1/2.

### `ISS-005` – `NotificationService.CreateAsync` tự gọi `SaveChangesAsync()` phá vỡ tính nguyên tử
- **Description**: `NotificationService.CreateAsync` gọi `_repository.AddAsync` + `_repository.SaveChangesAsync()` và đẩy SignalR ngay lập tức; `CreateForRoleAsync` lặp qua từng user gọi `CreateAsync`. Khi được gọi bên trong `ExecuteInTransactionAsync` (`CreateAppointmentCommandHandler`, `DeliverTicketCommandHandler`), nó flush toàn bộ `AppDbContext` sớm và gửi SignalR trước khi transaction DB commit.
- **Evidence**: [NotificationService.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Repositories/NotificationService.cs#L22-L60), [CreateAppointmentCommandHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Appointments/Commands/CreateAppointmentCommandHandler.cs#L86-L90), [DeliverTicketCommandHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Tickets/Commands/DeliverTicketCommandHandler.cs).
- **Affected Components**: `Notifications`, `Appointments`, `Tickets`, `SlaMonitoringWorker`.
- **Architectural Impact**: Client có thể nhận SignalR notification trước khi dữ liệu commit (hoặc nhận thông báo giả nếu transaction rollback sau đó).
- **Severity**: Medium | **Confidence**: High
- **Suggested Investigation for Later Phase**: Đưa notification dispatch ra sau commit hoặc thay bằng Domain/Outbox Event khi chuyển sang Modular Monolith.

### `ISS-006` – Ngoại lệ BCL thô rơi xuống HTTP `500 InternalServerError`
- **Description**: Một số handler ném `InvalidOperationException`, `UnauthorizedAccessException`, `ArgumentException` (`Enum.Parse` ở `CreateInvoiceCommandHandler`), `KeyNotFoundException`, hoặc `new Exception(...)` (`CancelAppointmentCommandHandler`) cho lỗi nghiệp vụ/input — không được map trong `ExceptionHandlingMiddleware`, dẫn tới trả `500` thay vì `400`/`401`/`404`/`409`.
- **Evidence**: [ExceptionHandlingMiddleware.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Middleware/ExceptionHandlingMiddleware.cs#L67-L133), [SubmitDiagnosisCommand.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Tickets/Commands/SubmitDiagnosisCommand.cs#L97-L131), [CreateInvoiceCommandHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Billing/Commands/CreateInvoiceCommandHandler.cs#L29).
- **Affected Components**: `Backend.API/Middleware`, nhiều Application Handlers.
- **Architectural Impact**: Sai lệch mã trạng thái HTTP REST và ghi nhầm lỗi nghiệp vụ thành `LogError` (500).
- **Severity**: Medium | **Confidence**: High
- **Suggested Investigation for Later Phase**: Thay bằng Domain/Application/Validation exceptions chuẩn và bổ sung validator cho `CreateInvoiceCommand`.

### `ISS-007` – Mâu thuẫn trạng thái `ON_HOLD` trong `RepairTicket` & Dead Code State Machine
- **Description**: `RepairTicket.StartRepair` (L229) cho phép trạng thái hiện tại là `ON_HOLD`, nhưng `RepairTicketStateMachine` chỉ cho phép `ON_HOLD -> WAITING_APPROVAL` (không cho `ON_HOLD -> IN_REPAIR`), đồng thời `RepairTicket` không có phương thức công khai nào chuyển sang `ON_HOLD`. Ngoài ra `TicketStatusExtensions` (`TicketStatus.cs`) và `InvalidTicketTransitionException` là mã chết có bảng chuyển trạng thái mâu thuẫn với `RepairTicketStateMachine`.
- **Evidence**: [RepairTicket.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Tickets/RepairTicket.cs#L225-L234), [RepairTicketStateMachine.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Tickets/RepairTicketStateMachine.cs), [TicketStatus.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Tickets/TicketStatus.cs).
- **Affected Components**: `Backend.Domain/Modules/Tickets`.
- **Architectural Impact**: Gây nhầm lẫn về các chuyển đổi trạng thái hợp lệ thực sự của nghiệp vụ `Tickets`.
- **Severity**: Medium | **Confidence**: High
- **Suggested Investigation for Later Phase**: Xác nhận nghiệp vụ cho `ON_HOLD` / `WAITING_PARTS` và dọn bỏ `TicketStatusExtensions` / `InvalidTicketTransitionException` nếu không dùng.

### `ISS-008` – Sinh JWT kép trong `AuthController` và dịch vụ chết `AuthService`
- **Description**: `AuthController.Register` và `Login` gửi Command vào MediatR (tạo JWT lần 1 trong handler), rồi bỏ JWT đó để gọi `_refreshTokens.IssueAsync(result.Email)` (truy vấn lại `Users`, lưu `RefreshToken`, sinh JWT lần 2). Trong khi đó `IAuthService` / `AuthService` được đăng ký DI nhưng không nơi nào sử dụng.
- **Evidence**: [AuthController.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Controllers/AuthController.cs), [Backend.Infrastructure/DependencyInjection.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/DependencyInjection.cs#L56), [AuthService.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Identity/AuthService.cs).
- **Affected Components**: `Identity`, `Backend.API`, `Backend.Infrastructure`.
- **Architectural Impact**: Dư thừa truy vấn DB + ký JWT mỗi lần login/register và giữ code chết trong DI.
- **Severity**: Medium | **Confidence**: High
- **Suggested Investigation for Later Phase**: Hợp nhất luồng phát hành Access + Refresh token trong module `Identity` và gỡ `IAuthService` thừa.

### `ISS-009` – `CurrentUserService.Email` luôn trả về `null`
- **Description**: `JwtTokenGenerator` phát claim `"email"` (`JwtRegisteredClaimNames.Email`), cấu hình JWT đặt `MapInboundClaims = false` (không map sang schema URI), nhưng `CurrentUserService.Email` lại tìm `ClaimTypes.Email` (`http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress`).
- **Evidence**: [JwtTokenGenerator.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Identity/JwtTokenGenerator.cs), [CurrentUserService.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Identity/CurrentUserService.cs), [Backend.Infrastructure/DependencyInjection.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/DependencyInjection.cs#L109).
- **Affected Components**: `Infrastructure/Identity`.
- **Architectural Impact**: Mọi logic sau này đọc `ICurrentUserService.Email` sẽ nhận `null`.
- **Severity**: Medium | **Confidence**: High
- **Suggested Investigation for Later Phase**: Đọc `"email"` (với fallback `ClaimTypes.Email`) tương tự cách đang làm cho `"role"`.

### `ISS-010` – `GetAppointmentDetailQueryHandler` và `LookupAppointmentQueryHandler` làm rơi `Type` và `ParentTicketId`
- **Description**: `AppointmentRepository.GetDetailByIdAsync` và `GetByLookupAsync` đã gán `Type` và `ParentTicketId` vào `AppointmentDetailResponse`, nhưng cả 2 Query Handler lại khởi tạo mới `new AppointmentDetailResponse(...)` và bỏ quên 2 tham số tùy chọn này, khiến chúng luôn trả về `"Repair"` và `null`.
- **Evidence**: [GetAppointmentDetailQueryHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Appointments/Queries/GetAppointmentDetailQueryHandler.cs), [LookupAppointmentQueryHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Appointments/Queries/LookupAppointmentQueryHandler.cs).
- **Affected Components**: `Appointments`.
- **Architectural Impact**: Lịch hẹn bảo hành (`WarrantyRevisit`) hiển thị sai loại khi xem chi tiết hoặc tra cứu.
- **Severity**: Medium | **Confidence**: High
- **Suggested Investigation for Later Phase**: Trả thẳng DTO từ repository hoặc truyền đủ `Type` và `ParentTicketId`.

### `ISS-011` – `RepairTicketRepository.GetDeviceIdsWithActiveTicketAsync` thiếu bộ lọc trạng thái
- **Description**: Phương thức `GetDeviceIdsWithActiveTicketAsync` truy vấn `_context.RepairTickets.Where(t => ids.Contains(t.DeviceId))` mà **không** lọc bỏ các phiếu đã kết thúc (`DELIVERED`, `CLOSED_REJECTED`), trái ngược với `GetActiveTicketByDeviceIdAsync`.
- **Evidence**: [RepairTicketRepository.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Repositories/RepairTicketRepository.cs#L167-L181).
- **Affected Components**: `RepairTicketRepository`, `GetDevicesByCustomerQueryHandler` (`DeviceResponse.IsConvertTicket`).
- **Architectural Impact**: Mọi thiết bị từng sửa xong vẫn bị đánh dấu `IsConvertTicket = true` khi lấy danh sách theo khách hàng.
- **Severity**: Medium | **Confidence**: High
- **Suggested Investigation for Later Phase**: Đồng bộ điều kiện lọc trạng thái kết thúc giống `GetActiveTicketByDeviceIdAsync`.

### `ISS-012` – Thứ tự Middleware `app.UseRateLimiter()` đặt sau `app.MapControllers()`
- **Description**: Trong `Program.cs`, `app.UseRateLimiter()` đứng ở dòng 126 sau `app.MapControllers()` (dòng 125). Đồng thời `AppointmentsController.Lookup` tự cài thêm bộ đếm `ConcurrentDictionary` theo số điện thoại trong bộ nhớ controller.
- **Evidence**: [Program.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Program.cs#L125-L126), [AppointmentsController.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.API/Controllers/AppointmentsController.cs#L19-L86).
- **Affected Components**: `Backend.API`, `PublicTrackingController`, `AIAdvisoryController`, `AppointmentsController`.
- **Architectural Impact**: Cần kiểm chứng hành vi thực thi RateLimiter trong ASP.NET Core 10 endpoint routing; bộ nhớ tĩnh trong `AppointmentsController` không chia sẻ được nếu scale nhiều instance.
- **Severity**: Medium | **Confidence**: High
- **Suggested Investigation for Later Phase**: Kiểm tra thứ tự middleware (`UseRouting`/`UseRateLimiter`/`MapControllers`) bằng integration test 429 cho `[EnableRateLimiting]`.

### `ISS-013` – Thiếu `TicketAccessGuard.EnsureCanAccess` cho Technician ở một số endpoint
- **Description**: `UploadTicketImageCommandHandler`, `GetTicketImagesQueryHandler`, `GetTicketQuotesQueryHandler` và `GetWarrantyByTicketQueryHandler` không gọi `TicketAccessGuard.EnsureCanAccess` khi người gọi là `Technician`, cho phép kỹ thuật viên B xem/upload vào phiếu của kỹ thuật viên A.
- **Evidence**: [UploadTicketImageCommandHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Tickets/Commands/UploadTicketImageCommandHandler.cs), [GetTicketImagesQueryHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Tickets/Queries/GetTicketImagesQueryHandler.cs), [GetTicketQuotesQuery.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Quotes/Queries/GetTicketQuotesQuery.cs), [GetWarrantyByTicketQueryHandler.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Warranty/Queries/GetWarrantyByTicketQueryHandler.cs).
- **Affected Components**: `Tickets`, `Quotes`, `Warranty`.
- **Architectural Impact**: Phân quyền IDOR cho vai trò `Technician` chưa nhất quán giữa các endpoint cùng thuộc `Tickets`.
- **Severity**: Medium | **Confidence**: High
- **Suggested Investigation for Later Phase**: Xác nhận với nghiệp vụ xem kỹ thuật viên có được xem ảnh/báo giá/bảo hành của phiếu không được giao hay không.

### `ISS-014` – Truy vấn N+1 và tải dư dữ liệu vào bộ nhớ
- **Description**: Các query `Inventory` (`GetInventoryDashboardQuery`, `GetInventoryQuery`, `GetLowStockPartsQuery`) lặp tới 500–1000 lần gọi `GetByPartIdAsync`; `SubmitDiagnosisCommand` và `CreateQuoteCommand` truy vấn từng item trong vòng lặp; `ReportsQueryService.GetTechnicianSummaryAsync` lặp qua từng kỹ thuật viên với 3 query riêng biệt và `GetRevenueReportAsync`/`GetProfitReportAsync` tải toàn bộ bản ghi tracked vào bộ nhớ.
- **Evidence**: [GetInventoryDashboardQuery.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Inventory/Queries/GetInventoryDashboardQuery.cs), [ReportsQueryService.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Repositories/ReportsQueryService.cs).
- **Affected Components**: `Inventory`, `Tickets`, `Quotes`, `Reports`.
- **Architectural Impact**: Suy giảm hiệu năng khi dữ liệu linh kiện/hóa đơn tăng lớn.
- **Severity**: Medium | **Confidence**: High
- **Suggested Investigation for Later Phase**: Tối ưu hóa truy vấn batch/projection theo từng module Infrastructure ở pha refactoring.

### `ISS-015` – Bảng `InspectionTemplates` không được sử dụng lúc runtime
- **Description**: `AppDbContext` có `DbSet<InspectionTemplate>` và EF migration đã tạo bảng `InspectionTemplates`, nhưng `InspectionRepository.GetTemplatesAsync` lại khởi tạo danh sách mẫu từ mảng tĩnh `InspectionCatalog.Items` trong code và không bao giờ truy vấn DB.
- **Evidence**: [InspectionRepository.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Repositories/InspectionRepository.cs), [InspectionConfiguration.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Configurations/InspectionConfiguration.cs).
- **Affected Components**: `Inspections`.
- **Architectural Impact**: Tạo bảng thừa (dead table) trong schema database nếu tiếp tục giữ ở code tĩnh.
- **Severity**: Low | **Confidence**: High
- **Suggested Investigation for Later Phase**: Quyết định giữ bảng DB + seeder hay dọn bỏ cấu hình bảng không dùng.

### `ISS-016` – Bất nhất danh sách `DeviceType` hợp lệ & Kiểu lưu trữ DB của SLA
- **Description**: `DeviceType` enum có 5 giá trị (`Phone`, `Laptop`, `Electronics`, `Tablet`, `Smartwatch`), nhưng `CreatePartCommandValidator` và `GetAIAdviceCommandValidator` chỉ cho phép 3 giá trị (`Phone`, `Laptop`, `Electronics`). Ngoài ra `SLAPolicy.DeviceType` và `TicketSLA.Status` lưu kiểu `integer` trong PostgreSQL trong khi mọi enum khác của hệ thống được chuyển thành `string`.
- **Evidence**: [CreatePartCommandValidator.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/Inventory/Validators/CreatePartCommandValidator.cs), [GetAIAdviceCommandValidator.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Application/Modules/AIAdvisory/Validators/GetAIAdviceCommandValidator.cs), [SLAPolicyConfiguration.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Configurations/SLAPolicyConfiguration.cs).
- **Affected Components**: `Inventory`, `AIAdvisory`, `SLA`.
- **Architectural Impact**: Không thể tạo linh kiện tương thích `Tablet`/`Smartwatch` qua API nếu validator không cập nhật; bất nhất kiểu cột DB của module `SLA`.
- **Severity**: Low | **Confidence**: High
- **Suggested Investigation for Later Phase**: Chuẩn hóa validator `DeviceType` dùng `Enum.TryParse<DeviceType>` (và giữ nguyên kiểu cột DB SLA nếu không đổi schema).

### `ISS-017` – `AICircuitBreaker` ở `HalfOpen` không giới hạn 1 probe & `Warranty.Void` không lưu `reason`
- **Description**: `AICircuitBreaker.CanExecute()` trả `true` cho mọi luồng khi ở trạng thái `HalfOpen` dù comment mô tả chỉ cho phép 1 request thăm dò. Bên cạnh đó, `Warranty.Void(string reason)` kiểm tra `reason` không rỗng nhưng không lưu giá trị `reason` vào bất kỳ property/cột nào.
- **Evidence**: [AICircuitBreaker.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/AI/AICircuitBreaker.cs#L43-L46), [Warranty.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Modules/Warranty/Warranty.cs#L43-L50).
- **Affected Components**: `Infrastructure/AI`, `Domain/Warranty`.
- **Architectural Impact**: Rủi ro nhiều request đồng thời thăm dò AI khi vừa hết cooldown; mất dấu vết lý do hủy bảo hành (hiện `Warranty.Void` chưa có endpoint gọi).
- **Severity**: Low | **Confidence**: High
- **Suggested Investigation for Later Phase**: Bổ sung cờ `_probeInFlight` cho `AICircuitBreaker` và xác định xem nghiệp vụ có cần endpoint `VoidWarranty` kèm cột `VoidReason` hay không.
