# TARGET SOLUTION STRUCTURE – REPAIRSHOP BACKEND

> **Bước thực hiện**: CHECKLIST 3 – Target Solution Architecture (Phần 1/2)  
> **Trạng thái**: Approved (Đã phê duyệt Phương án A cho cả `UNR-003` → `DEC-09` và `UNR-006` → `DEC-10`)  
> **Tài liệu song hành**: [MODULE_DEPENDENCY_RULES.md](./MODULE_DEPENDENCY_RULES.md)  
> **Tài liệu đầu vào**:
> - [PHASE_1_DECISION_BASELINE.md](./PHASE_1_DECISION_BASELINE.md) (`Approved` – gồm `STR-01`..`STR-10`, `DEC-01`..`DEC-08`)
> - [CURRENT_ARCHITECTURE_ASSESSMENT.md](./CURRENT_ARCHITECTURE_ASSESSMENT.md) (`Approved` – giải quyết `ARC-001`, `ARC-002`, `ARC-011`, `ARC-012`, `ARC-013`, `ARC-015`)
> - [TARGET_MODULE_BOUNDARIES.md](./TARGET_MODULE_BOUNDARIES.md) (`Approved` – 18 Business Modules).

---

## 1. Chiến lược Ánh xạ Cấu trúc Solution & Module (`UNR-003` – Architecture Proposal)

### 1.1. Bài toán Thiết kế
- **Vấn đề hiện tại (`ARC-001`)**: Solution [RepairShop.slnx](file:///c:/N/university/ThucTapTotNghiep/RepairShop/RepairShop.slnx) đang chia 5 project theo tầng kỹ thuật (`Backend.Shared`, `Backend.Domain`, `Backend.Application`, `Backend.Infrastructure`, `Backend.API`), nhưng bên trong không có ranh giới cô lập module đồng bộ (đặc biệt `Backend.Infrastructure` phẳng hoàn toàn và `Common/` giữ hầu hết interfaces).
- **Quyết định đã chốt (`DEC-05`)**: Tổ chức theo **Namespace + Folder Boundaries + Architecture Tests**, và bắt buộc thực hiện **từng phần / từng module một** (không big-bang refactor, không băm nhỏ thành hàng chục `.csproj`).

### 1.2. Bảng So sánh Phương án Vật lý cho Solution (`UNR-003`)

| Tiêu chí | Phương án A (Khuyến nghị): **Synchronized Module Slices bên trong 5 `.csproj` hiện hữu** | Phương án B1: **Gom vào 1 Project `Backend.Modules.csproj` (`Modules/<M>/{Domain,App,Infra}`)** | Phương án B2: **Tách `.csproj` riêng cho từng Module (`18 × 1` hoặc `18 × 3` `.csproj`)** |
|---|---|---|---|
| **Mô tả cấu trúc** | Giữ nguyên 5 project `.csproj` hiện tại. Bên trong mỗi project (`Domain`, `Application`, `Infrastructure`, `API`), tổ chức đồng bộ cây thư mục `Modules/<ModuleName>/` và namespace `RepairShop.<Layer>.Modules.<ModuleName>.*`. | Tạo 1 project lớn chứa cây `Modules/<ModuleName>/{Domain,Application,Infrastructure,Contracts}`. | Mỗi module có 1–3 file `.csproj` riêng biệt. |
| **Tuân thủ `DEC-05`** | **100% Tuân thủ**: Không đẻ thêm `.csproj`; dùng đúng Namespace + Folder Boundaries + Architecture Tests; di chuyển từng module một cực kỳ êm. | Tuân thủ một phần nhưng đòi hỏi tạo project mới / gom project cũ, gây xáo trộn lớn ngay bước đầu. | **Vi phạm `DEC-05`** (bùng nổ 18–54 file `.csproj`, thời gian build chậm gấp nhiều lần). |
| **Bảo vệ Clean Architecture ở Compile-Time (`STR-03`)** | **Rất mạnh**: Trình biên dịch C# chặn cứng `Domain` không bao giờ thấy EF Core / MediatR / ASP.NET Core, và `Application` không bao giờ thấy Npgsql / `AppDbContext`. | **Yếu hơn**: Do `Domain`, `Application`, `Infrastructure` nằm chung 1 `.csproj`, developer có thể gõ nhầm `using Microsoft.EntityFrameworkCore;` trong `Domain` nếu chưa chạy test. | Rất mạnh nhưng chi phí quản lý quá cao cho quy mô 1 nhóm phát triển. |
| **Khả năng Migration Từng phần (`STR-10`)** | **Tối ưu**: Chuyển xong Module `Content` sang chuẩn mới trong khi 17 module còn lại vẫn giữ nguyên vị trí cũ, solution vẫn build 0 lỗi và pass 100% tests. | Khó chuyển từng phần sạch vì phải duy trì song song project cũ và project `Modules` mới hoặc di chuyển hàng loạt. | Rất khó với cụm lõi `Tickets` do vướng `AppDbContext` và migrations hiện hữu. |
| **Tương thích EF Core CLI & Testcontainers** | **Giữ nguyên 100%** lệnh `dotnet ef ... -p backend/Backend.Infrastructure -s backend/Backend.API` và `CustomWebApplicationFactory`. | Phải cấu hình lại `MigrationsAssembly` và toàn bộ project references của 2 test projects. | Phức tạp hóa quản lý snapshot và migrations. |

> **Đề xuất (`UNR-003` – Chờ xác nhận)**: Chọn **Phương án A (Synchronized Module Slices bên trong 5 `.csproj` hiện hữu)**. Toàn bộ thiết kế chi tiết dưới đây trình bày theo Phương án A để bạn thẩm định và phê duyệt.

---

## 2. Cấu trúc Project, Folder Boundaries & Quy ước Namespace Chuẩn (Mục 3.1)

### 2.1. Sơ đồ Tổ chức Solution & Lát cắt Module Dọc (Vertical Module Slices)

```mermaid
flowchart TB
    subgraph SLN["RepairShop.slnx (5 Backend Projects + 2 Test Projects)"]
        API["Backend.API\nControllers/<Module>/*\nProgram.cs (Composition Root)"]
        INFRA["Backend.Infrastructure\nPersistence/ (Shared DbContext Core)\nModules/<Module>/{Persistence,Services,Workers,<Module>Module.cs}"]
        APP["Backend.Application\nCommon/ (Slim Building Blocks)\nModules/<Module>/{Contracts,Persistence,Commands,Queries,Validators,EventHandlers}"]
        DOM["Backend.Domain\nCommon/ (Slim Shared Kernel)\nModules/<Module>/{Entities,Enums,Events,Exceptions,Services}"]
        SHD["Backend.Shared\nModels/ (ApiErrorResponse)\nAuthorization/ (Roles, AuthorizationPolicies)"]
    end

    API --> INFRA
    API --> APP
    API --> SHD
    INFRA --> APP
    INFRA --> DOM
    INFRA --> SHD
    APP --> DOM
    APP --> SHD
```

### 2.2. Cây Thư mục Tổng thể của Solution Mục tiêu

```text
backend/
├── Backend.Shared/                                  # Assembly: Backend.Shared | Root NS: RepairShop.Shared
│   ├── Authorization/
│   │   ├── Roles.cs                                 # Hằng số 4 vai trò (chuyển từ Domain/Common để API & App dùng sạch)
│   │   └── AuthorizationPolicies.cs                 # Hằng số tên 6 policies (gỡ phụ thuộc API -> Infrastructure, xử lý ARC-002)
│   └── Models/
│       └── ApiErrorResponse.cs                      # Chuẩn lỗi JSON toàn hệ thống
│
├── Backend.Domain/                                  # Assembly: Backend.Domain | Root NS: RepairShop.Domain
│   ├── Common/                                      # CHỈ chứa Shared Kernel tối giản (4 thành phần)
│   │   ├── BaseEntity.cs                            # Thực thể gốc + IDomainEvent collection
│   │   ├── IDomainEvent.cs                          # Marker interface cho sự kiện miền nội bộ
│   │   ├── Enums/
│   │   │   └── DeviceType.cs                        # Ngôn ngữ chung xuyên 7 modules
│   │   └── Exceptions/
│   │       └── DomainException.cs                   # Ngoại lệ nghiệp vụ gốc
│   └── Modules/                                     # Đủ 16 modules có thực thể/domain logic (Reports & AIAdvisory chỉ có ở App/Infra)
│       ├── Identity/
│       ├── Content/
│       ├── Catalog/
│       ├── Diagnostics/
│       ├── Inventory/
│       ├── Notifications/
│       ├── Customers/
│       ├── Devices/
│       ├── Tickets/
│       ├── Inspections/
│       ├── Quotes/
│       ├── Billing/
│       ├── Appointments/
│       ├── Warranty/
│       ├── Reviews/
│       └── SLA/
│
├── Backend.Application/                             # Assembly: Backend.Application | Root NS: RepairShop.Application
│   ├── Common/                                      # CHỈ chứa Cross-Cutting Building Blocks (8 thành phần)
│   │   ├── Behaviors/
│   │   │   └── ValidationBehaviour.cs
│   │   ├── Events/
│   │   │   └── IIntegrationEvent.cs                 # Marker interface cho In-process Integration Events (kế thừa MediatR.INotification)
│   │   ├── Exceptions/
│   │   │   ├── ForbiddenException.cs
│   │   │   ├── NotFoundException.cs
│   │   │   └── ValidationException.cs
│   │   ├── Interfaces/
│   │   │   ├── IBusinessClock.cs
│   │   │   ├── ICurrentUserService.cs
│   │   │   ├── IFileStorageService.cs
│   │   │   └── IUnitOfWork.cs
│   │   └── Validation/
│   │       └── ImageFileSecurityValidator.cs        # Kiểm tra kỹ thuật MIME/extension/magic-bytes dùng chung cho upload ảnh
│   ├── DependencyInjection.cs                       # AddApplicationBuildingBlocks() (MediatR + FluentValidation scan)
│   └── Modules/                                     # Đủ 18 Business Modules đồng bộ tên gọi
│       ├── Identity/
│       ├── Content/
│       ├── Catalog/
│       ├── Diagnostics/
│       ├── Inventory/
│       ├── Notifications/
│       ├── Customers/
│       ├── Devices/
│       ├── Tickets/
│       ├── Inspections/
│       ├── Quotes/
│       ├── Billing/
│       ├── Appointments/
│       ├── Warranty/
│       ├── Reviews/
│       ├── SLA/
│       ├── Reports/
│       └── AIAdvisory/
│
├── Backend.Infrastructure/                          # Assembly: Backend.Infrastructure | Root NS: RepairShop.Infrastructure
│   ├── Common/                                      # Hạ tầng kỹ thuật dùng chung thực sự
│   │   ├── Identity/
│   │   │   └── CurrentUserService.cs                # Đọc HttpContext JWT claims -> cài đặt ICurrentUserService
│   │   ├── Storage/
│   │   │   ├── CloudinarySettings.cs
│   │   │   └── CloudinaryFileStorageService.cs      # Cài đặt IFileStorageService (+ local fallback)
│   │   └── Time/
│   │       └── BusinessClock.cs                     # Cài đặt IBusinessClock
│   ├── Persistence/                                 # Lõi EF Core PostgreSQL dùng chung (chi tiết ở Checklist 5)
│   │   ├── AppDbContext.cs                          # Thuần túy EF Core mapping + dispatch Domain Events (gỡ bỏ logic SLA!)
│   │   ├── UnitOfWork.cs                            # Cài đặt IUnitOfWork với Npgsql ExecutionStrategy
│   │   ├── Seeders/
│   │   │   ├── IDataSeeder.cs
│   │   │   └── ApplicationDbContextInitialiser.cs   # Chạy MigrateAsync + điều phối các IDataSeeder đã đăng ký
│   │   └── Migrations/                              # Bảo toàn chuỗi 32 migrations hiện hữu
│   ├── SharedInfrastructureRegistration.cs          # AddSharedInfrastructure(...)
│   └── Modules/                                     # Đủ 18 Business Modules — mỗi module tự đóng gói Persistence, Services, DI!
│       ├── Identity/
│       ├── Content/
│       ├── ... (18 modules)
│       └── AIAdvisory/
│
└── Backend.API/                                     # Assembly: Backend.API | Root NS: RepairShop.API
    ├── Controllers/                                 # Phân tách Controller khớp theo từng Module (xem Mục 2.4 - UNR-006)
    ├── Hubs/
    │   ├── NotificationHub.cs                       # /hubs/notifications
    │   └── SignalRNotificationPusher.cs             # Cài đặt INotificationPusher của module Notifications
    ├── Middleware/
    │   └── ExceptionHandlingMiddleware.cs
    └── Program.cs                                   # Composition Root duy nhất
```

### 2.3. Giải phẫu Chuẩn Bên trong Một Module (Ví dụ Cụ thể: Module `Tickets` và Module `Billing`)

Mỗi module phải tuân thủ cùng một khuôn mẫu thư mục và namespace dưới đây (giải quyết dứt điểm sự hỗn loạn 3 biến thể ở `ARC-011`):

```text
# 1. Tầng Domain của Module Tickets — Namespace: RepairShop.Domain.Modules.Tickets.*
Backend.Domain/Modules/Tickets/
├── Entities/
│   ├── RepairTicket.cs
│   ├── RepairStatus.cs
│   ├── RepairTicketStatusHistory.cs
│   ├── TicketImage.cs
│   └── TicketPart.cs
├── Enums/
│   ├── ImageType.cs
│   └── RepairStatusCodes.cs                         # Chuyển từ Domain/Common về đúng chủ sở hữu
├── Events/
│   ├── TicketCreatedDomainEvent.cs
│   └── TicketStatusChangedDomainEvent.cs
├── Exceptions/
│   ├── InvalidTicketOperationException.cs           # Chuyển từ Domain/Common
│   └── InvalidTicketTransitionException.cs          # Giữ nguyên code theo ISS-007
└── Services/
    └── RepairTicketStateMachine.cs                  # (+ TicketStatus.cs đóng băng theo ISS-007)

# 2. Tầng Application của Module Tickets — Namespace: RepairShop.Application.Modules.Tickets.*
Backend.Application/Modules/Tickets/
├── Contracts/                                       # PUBLIC SURFACE DUY NHẤT module khác được phép tham chiếu!
│   ├── DTOs/
│   │   ├── TicketAccessContextDto.cs
│   │   ├── TicketInvoiceSummaryDto.cs
│   │   └── TicketReviewSummaryDto.cs
│   ├── Events/
│   │   ├── TicketAssignedIntegrationEvent.cs
│   │   ├── DiagnosisCompletedIntegrationEvent.cs
│   │   ├── TicketReadyForPickupIntegrationEvent.cs
│   │   └── TicketDeliveredIntegrationEvent.cs
│   ├── Ports/                                       # Inverted Ports do module tầng trên (Inspections, Billing, Reviews) cài đặt
│   │   ├── ITicketInspectionGate.cs
│   │   ├── ITicketInvoiceLookup.cs
│   │   └── ITicketReviewLookup.cs
│   ├── ITicketLookupContract.cs
│   └── ITicketWorkflowContract.cs
├── Persistence/                                     # INTERNAL — Chỉ nội bộ module Tickets & Infrastructure/Modules/Tickets dùng!
│   ├── IRepairTicketRepository.cs                   # Chuyển từ Application/Common/Interfaces
│   ├── IRepairStatusRepository.cs
│   └── ITicketCodeGenerator.cs
├── Authorization/
│   └── TicketAccessGuard.cs                         # Chuyển từ Application/Common/Authorization (internal static)
├── Commands/                                        # Mỗi use case tách rõ Request + internal sealed Handler (+ Validator)
│   ├── CreateTicket/
│   │   ├── CreateTicketCommand.cs                   # public record (để API Controller gửi qua IMediator)
│   │   ├── CreateTicketCommandHandler.cs            # internal sealed class!
│   │   └── CreateTicketCommandValidator.cs          # internal sealed class!
│   ├── UsePart/                                     # Chuyển từ Inventory về Tickets
│   └── ...
├── Queries/
│   ├── GetTicketById/
│   ├── GetTicketStatusHistory/                      # Sửa lỗi đặt nhầm trong Commands/ trước đây
│   └── ...
├── DTOs/                                            # Response DTOs trả cho API của module Tickets (hợp nhất TicketImageResponse trùng)
└── Services/
    ├── TicketContractService.cs                     # internal sealed class cài đặt ITicketLookupContract & ITicketWorkflowContract
    └── TicketMapper.cs                              # internal static class

# 3. Tầng Infrastructure của Module Tickets — Namespace: RepairShop.Infrastructure.Modules.Tickets.*
Backend.Infrastructure/Modules/Tickets/
├── Persistence/
│   ├── Configurations/                              # 5 file EF Configuration của riêng 5 bảng thuộc Tickets
│   │   ├── RepairTicketConfiguration.cs
│   │   ├── RepairStatusConfiguration.cs
│   │   ├── RepairTicketStatusHistoryConfiguration.cs
│   │   ├── TicketImageConfiguration.cs
│   │   └── TicketPartConfiguration.cs
│   ├── RepairTicketRepository.cs                    # internal sealed class!
│   ├── RepairStatusRepository.cs                    # internal sealed class!
│   └── TicketCodeGenerator.cs                       # internal sealed class! (chuyển từ ExternalServices/)
└── TicketsModule.cs                                 # public static class TicketsModule { AddTicketsModule(...) }
```

**Quy tắc chuẩn hóa CQRS bên trong từng module (`ARC-011`)**:
- Không còn lớp Handler lồng nhau (`nested handler class` như `GetInspectionTemplatesQueryHandler` sẽ tách thành class độc lập).
- Không gom 6 handlers không liên quan vào 1 class duy nhất khi chỉnh sửa/di chuyển module; các module nhỏ CRUD đơn giản (như `Diagnostics`, `Content`) có thể gộp `Command + Handler + Validator` của **cùng 1 use case** trong 1 file (`CreateArticle.cs`) hoặc tách thư mục con theo feature, miễn là mỗi Handler class chỉ xử lý **đúng 1 Request** và được đánh dấu **`internal sealed`**.

---

### 2.4. Tổ chức API Controllers cho Các Route Dùng chung Tiền tố (`UNR-006` – Architecture Proposal)

- **Vấn đề hiện tại (`ARC-015`)**: `TicketsController` đang chứa 23 endpoints gọi vào 7 modules khác nhau; `PublicTrackingController` gọi 3 modules; `ServicesController` gọi 2 modules (`Catalog` + `Reviews`).
- **Ràng buộc cứng (`STR-09`)**: Tuyệt đối không thay đổi bất kỳ đường dẫn URL nào (ví dụ `POST /api/tickets/{id}/quotes`, `POST /api/tickets/{id}/invoice`, `GET /api/services/{id}/reviews` phải giữ nguyên 100%).

| Tiêu chí | Phương án A (Khuyến nghị): **Tách Controller theo Module với Route Tuyệt đối (`~/api/...`)** | Phương án B: **Giữ nguyên `TicketsController` làm Aggregated API Facade** |
|---|---|---|
| **Cách thực hiện** | Trong ASP.NET Core, tách các action không thuộc `Tickets` khỏi `TicketsController` về đúng Controller của module sở hữu bằng route template giữ nguyên URL gốc: ví dụ `QuotesController` thêm `[HttpPost("~/api/tickets/{id:guid}/quotes")]`, `InvoicesController` thêm `[HttpPost("~/api/tickets/{id:guid}/invoice")]`, `ReviewsController` thêm `[HttpPost("~/api/tickets/{id:guid}/review")]` & `[HttpGet("~/api/services/{id:guid}/reviews")]`, tạo `TicketInspectionsController` (`[Route("api/tickets/{id:guid}")]`). | Giữ nguyên 23 endpoints trong 1 file `TicketsController.cs`, cho phép `TicketsController` import Commands/Queries của cả 7 modules. |
| **Tương thích API Contract** | **Giữ nguyên 100%** HTTP URL, Verb, Route Constraints (`{id:guid}`), `[Authorize]`, `[EnableRateLimiting]`, Request/Response JSON. | Giữ nguyên 100%. |
| **Độ gắn kết & Cô lập Module** | **Cao**: Mỗi Controller trong `Backend.API/Controllers/<Module>/` chỉ phụ thuộc duy nhất vào **1 module** (`RepairShop.Application.Modules.<OwnModule>.*`). | **Thấp**: 1 file Controller vẫn bị buộc biết nội bộ Commands/DTOs của 7 modules khác nhau. |

> **Đề xuất (`UNR-006` – Chờ xác nhận)**: Chọn **Phương án A (Tách Controller theo Module nhưng bảo toàn 100% URL gốc bằng route template tương ứng)**. *(Lưu ý: `ExceptionHandlingMiddleware` cần giữ ánh xạ đầy đủ các ngoại lệ nghiệp vụ về đúng mã HTTP `400/401/403/404/409/504` hiện tại — có thể dùng interface/base class phân loại mã lỗi ở `Common/Exceptions` để Middleware không phải tham chiếu trực tiếp tới từng class exception riêng của từng module!)*

---

## 3. Thiết kế Shared Components – Tinh gọn và Ngăn Lạm dụng (Mục 3.2)

Tuân thủ nghiêm ngặt `STR-05` (*Shared / Building Blocks chỉ chứa thành phần kỹ thuật thực sự dùng chung*), bảng dưới đây giải trình lý do cho **từng thành phần** được phép nằm ở `Shared` / `Common`:

### 3.1. Danh mục Các Thành phần Được Phép Nằm trong Shared / Building Blocks

| Thành phần | Vị trí đích | Phân loại | Lý do bắt buộc nằm ở Shared thay vì thuộc 1 Module nghiệp vụ |
|---|---|---|---|
| `ApiErrorResponse` | `Backend.Shared/Models/` | Cross-cutting Contract | Định dạng JSON trả lỗi chuẩn duy nhất của toàn bộ HTTP pipeline (`ExceptionHandlingMiddleware`) và tích hợp test. |
| `Roles`, `AuthorizationPolicies` | `Backend.Shared/Authorization/` | Shared Security Constants | Hằng số tên vai trò & tên policy dùng xuyên suốt thuộc tính `[Authorize]` ở toàn bộ 26+ Controllers (`API`) và kiểm tra phân quyền ở nhiều modules (`Application`) mà không tạo phụ thuộc từ `API`/Module khác sang `Identity` hay `Infrastructure`. |
| `BaseEntity`, `IDomainEvent` | `Backend.Domain/Common/` | Building Blocks | Lớp cơ sở cung cấp `Id`, `CreatedAt`, `UpdatedAt`, `DeletedAt` và danh sách `DomainEvents` cho 20+ thực thể trên khắp 16 modules. |
| `DomainException` | `Backend.Domain/Common/Exceptions/` | Building Blocks | Ngoại lệ gốc đại diện vi phạm bất biến miền cho toàn bộ các modules, được `ExceptionHandlingMiddleware` ánh xạ thống nhất về `400`/`409`. |
| `DeviceType` | `Backend.Domain/Common/Enums/` | **Shared Kernel** | Khái niệm phân loại thiết bị cốt lõi của cửa hàng (`Phone`, `Laptop`, `Electronics`, `Tablet`, `Smartwatch`) xuất hiện trực tiếp trong bảng dữ liệu và quy tắc của **7 modules** (`Devices`, `Catalog`, `Diagnostics`, `Inspections`, `Inventory`, `SLA`, `AIAdvisory`). Không một module đơn lẻ nào độc quyền khái niệm này. |
| `ValidationBehaviour<,>` | `Backend.Application/Common/Behaviors/` | Cross-cutting Concern | Pipeline behavior kỹ thuật chặn trước mọi request MediatR của toàn hệ thống để chạy FluentValidation. |
| `IIntegrationEvent` | `Backend.Application/Common/Events/` | Building Blocks | Hợp đồng kỹ thuật gốc cho giao tiếp sự kiện nội bộ giữa các modules. |
| `NotFoundException`, `ForbiddenException`, `ValidationException`, *(+ `ConflictException` cơ sở)* | `Backend.Application/Common/Exceptions/` | Building Blocks | Các phân loại lỗi ứng dụng chuẩn tương ứng với ngữ nghĩa HTTP (`404`, `403`, `400`, `409`) để mọi module ném ra hoặc kế thừa mà `ExceptionHandlingMiddleware` xử lý được tổng quát không cần biết exception con của từng module. |
| `ICurrentUserService` (+ `CurrentUserService`) | `Application/Common/Interfaces/` & `Infrastructure/Common/Identity/` | Cross-cutting Abstraction | Trích xuất định danh người gọi (`UserId`, `Email`, `Role`, `Phone`) từ `HttpContext` hiện hành; gần như mọi module đều cần biết ai đang thực hiện thao tác mà không cần phụ thuộc vào logic đăng nhập của `Identity`. |
| `IBusinessClock` (+ `BusinessClock`) | `Application/Common/Interfaces/` & `Infrastructure/Common/Time/` | Cross-cutting Abstraction | Trừu tượng hóa đồng hồ hệ thống/múi giờ cửa hàng giúp kiểm thử tất định (deterministic testing) cho mọi module cần thời gian thực. |
| `IUnitOfWork` (+ `UnitOfWork`) | `Application/Common/Interfaces/` & `Infrastructure/Persistence/` | Shared Infrastructure | Bọc `NpgsqlRetryingExecutionStrategy` và giao dịch DB dùng chung cho mọi luồng ghi cần tính nguyên tử trên PostgreSQL. |
| `IFileStorageService` (+ `CloudinaryFileStorageService`) & `ImageFileSecurityValidator` | `Application/Common/` & `Infrastructure/Common/Storage/` | Shared Technical Adapter | Hạ tầng lưu trữ file đám mây/ổ đĩa và kiểm tra an toàn file nhị phân (magic bytes, MIME, kích thước ≤ 5MB) dùng chung cho cả `Tickets` (ảnh thiết bị) và `Catalog` (ảnh dịch vụ), không chứa quy tắc nghiệp vụ của riêng module nào. |

### 3.2. Bảng Trục xuất Các Thành phần Đặt nhầm khỏi `Common/` (Eviction Map – Xử lý `ARC-013`)

Toàn bộ các thành phần sau đây **bị loại bỏ khỏi `Common/`** và trả về đúng module sở hữu:

| Vị trí hiện tại (Sai nguyên tắc `STR-05`) | Thành phần cụ thể | Đích chuyển về (Module Sở hữu) |
|---|---|---|
| `Domain/Common/` | `RepairStatusCodes`, `InvalidTicketOperationException`, `InvalidTicketTransitionException` | **`Tickets`** (`Domain/Modules/Tickets/` & `Tickets.Contracts` nếu cần chia sẻ hằng số mã trạng thái) |
| `Domain/Common/` | `QuoteStatus`, `QuoteItemType` | **`Quotes`** (`Domain/Modules/Quotes/Enums/` & `Quotes.Contracts` nếu cần trong DTO hợp đồng) |
| `Domain/Common/` | `InsufficientStockException` | **`Inventory`** (`Domain/Modules/Inventory/Exceptions/`, kế thừa `ConflictException`/`DomainException`) |
| `Domain/Common/` | `SLAStatus` | **`SLA`** (`Domain/Modules/SLA/Enums/`) |
| `Domain/Common/` | `NotificationTypes` | **`Notifications`** (`Notifications.Contracts` hoặc nội bộ `Notifications` khi chuyển sang Events) |
| `Application/Common/Authorization/` | `TicketAccessGuard`, `QuoteAccessGuard`, `NotificationAccessGuard` | Lần lượt về **`Tickets`**, **`Quotes`**, **`Notifications`** (`internal static`) |
| `Application/Common/Exceptions/` | `EmailAlreadyExistsException`, `InvalidCredentialsException` | **`Identity`** (`Application/Modules/Identity/Exceptions/`) |
| `Application/Common/Exceptions/` | `DeviceAlreadyHasActiveTicketException`, `DeviceOwnershipMismatchException` | **`Tickets`** (`Application/Modules/Tickets/Exceptions/`) |
| `Application/Common/Interfaces/` | **36/40 Interfaces** (`IUserRepository`, `IRoleRepository`, `IPasswordHasher`, `IJwtTokenGenerator`, `IRefreshTokenService`, `ICustomerRepository`, `IDeviceRepository`, `IBrandRepository`, `IDeviceModelRepository`, `IRepairTicketRepository`, `IRepairStatusRepository`, `ITicketCodeGenerator`, `IQuoteRepository`, `IPartRepository`, `IInventoryRepository`, `IInvoiceRepository`, `IWarrantyRepository`, `IWarrantyPackageRepository`, `IWarrantyCodeGenerator`, `IAppointmentRepository`, `ITimeSlotConfigRepository`, `INotificationRepository`, `INotificationService`, `INotificationPusher`, `ISlaPolicyRepository`, `ISlaQueryService`, `IReportsQueryService`, `IArticleRepository`, `IServiceRepository`, `IReviewRepository`, `IAIService`, `IAIConsultationService`, `IServiceCatalogQueryService`, `IDiagnosisSymptomRepository`, `IInspectionRepository`, `IOtpGenerator`) | Chuyển 100% về `Application/Modules/<Module>/Persistence/` (hoặc `Services/`), đánh dấu **`internal`** (chỉ public những hợp đồng nằm trong `Contracts/`). |

*(Lưu ý kỹ thuật cho `internal` giữa `Backend.Application` và `Backend.Infrastructure`: Khai báo `[assembly: InternalsVisibleTo("Backend.Infrastructure")]` và `[assembly: InternalsVisibleTo("Backend.UnitTests")]` trên `Backend.Application` cho phép `Backend.Infrastructure` triển khai các `internal interface I*Repository` của từng module, trong khi Architecture Tests khóa chặt việc `Infrastructure.Modules.<ModuleA>` chỉ được phép triển khai/tham chiếu `Application.Modules.<ModuleA>`!)*

---

## 4. Thiết kế Composition Root & Cơ chế Đăng ký Module (Mục 3.4)

### 4.1. Giao ước Đăng ký Độc lập cho Từng Module (`Module Registration`)

Thay vì một hàm `AddInfrastructure` khổng lồ dài gần 200 dòng biết tất cả 23 repositories, mỗi module trong `Backend.Infrastructure/Modules/<Module>/<Module>Module.cs` cung cấp đúng **1 extension method công khai duy nhất**:

```csharp
namespace RepairShop.Infrastructure.Modules.Inventory;

public static class InventoryModule
{
    public static IServiceCollection AddInventoryModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1. Internal Persistence Repositories
        services.AddScoped<IPartRepository, PartRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();

        // 2. Public Module Contracts (cho các module tầng trên gọi)
        services.AddScoped<IInventoryReadContract, InventoryContractService>();
        services.AddScoped<IInventoryStockContract, InventoryContractService>();

        // 3. Module Data Seeders (theo thứ tự rõ ràng)
        services.AddScoped<IDataSeeder, PartSeeder>();
        services.AddScoped<IDataSeeder, InventorySeeder>();
        services.AddScoped<IDataSeeder, InventoryTransactionSeeder>();

        return services;
    }
}
```

Đối với các module có **Options / Background Workers / External HttpClients** riêng, chúng tự đóng gói bên trong hàm đăng ký của mình:
- **`AddIdentityModule`**: Bind `JwtSettings`, đăng ký `PasswordHasher`, `JwtTokenGenerator`, `RefreshTokenService`, `UserRepository`, `RoleRepository`, `IUserLookupContract`.
- **`AddAppointmentsModule`**: Bind `AppointmentOptions` (`NoShowGraceMinutes`), đăng ký `OtpGenerator` (`DEC-08`), `AppointmentRepository`, `TimeSlotConfigRepository`, `IAppointmentBookingContract` và `AddHostedService<AppointmentNoShowWorker>()`.
- **`AddSlaModule`**: Bind `SlaOptions` (`DueSoonThresholdPercent`), đăng ký `SlaPolicyRepository`, `SlaQueryService`, `SlaPolicySeeder` và `AddHostedService<SlaMonitoringWorker>()`.
- **`AddAiAdvisoryModule`**: Bind `AIServiceSettings`, đăng ký Singleton `IAICircuitBreaker`, 2 Typed `HttpClient` (`IAIService`, `IAIConsultationService` kèm header `X-Internal-Api-Key`).

### 4.2. Đăng ký MediatR, FluentValidation & Shared Infrastructure

- **`AddApplicationBuildingBlocks()`** (trong `Backend.Application/DependencyInjection.cs`):
  - Do tất cả 18 modules cùng nằm trong assembly `Backend.Application` (theo Phương án A của `UNR-003`), MediatR (`14.2.0`) và FluentValidation (`12.1.1`) chỉ cần **quét assembly `Backend.Application` đúng 1 lần** (`includeInternalTypes: true` cho `AddValidatorsFromAssembly` để tự động nhận các `internal sealed class *Validator`) và đăng ký `ValidationBehaviour<,>`.
  - Lợi ích: Không bị nhân bản pipeline behaviors, hỗ trợ đầy đủ cả `internal` Command/Query Handlers lẫn `internal` Event Handlers (`INotificationHandler<TEvent>`).
- **`AddSharedInfrastructure(configuration, isDevelopment)`** (trong `Backend.Infrastructure/SharedInfrastructureRegistration.cs`):
  - Đăng ký `AppDbContext` (Npgsql + chỉ bật `EnableDetailedErrors`/`EnableSensitiveDataLogging` khi `isDevelopment == true` theo `ISS-003`), `IUnitOfWork`, `IBusinessClock`, `ICurrentUserService`, `IFileStorageService` (`CloudinaryFileStorageService`), `ApplicationDbContextInitialiser`, và cấu hình middleware xác thực JWT Bearer + 6 `AuthorizationPolicies`.

### 4.3. Luồng Khởi tạo tại Composition Root (`Backend.API/Program.cs`) & Thứ tự Seed Data

```mermaid
sequenceDiagram
    participant P as Program.cs (Composition Root)
    participant DI as IServiceCollection
    participant APP as WebApplication
    participant INIT as ApplicationDbContextInitialiser
    participant PG as PostgreSQL

    P->>DI: AddApplicationBuildingBlocks() (MediatR + Validators + ValidationBehaviour)
    P->>DI: AddSharedInfrastructure(Configuration, IsDevelopment)
    P->>DI: AddIdentityModule() .. AddAiAdvisoryModule() (18 Modules)
    P->>DI: AddSignalR() + AddSingleton<INotificationPusher, SignalRNotificationPusher>()
    P->>APP: builder.Build()
    APP->>INIT: CreateScope -> InitialiseAsync()
    INIT->>PG: Database.MigrateAsync() (32 migrations)
    APP->>INIT: SeedAsync() (Ordered IDataSeeders: 10 -> 15 -> 20 -> 25 -> 30 -> 35 -> 40 -> 50)
    APP->>APP: Configure Middleware Pipeline & MapControllers / MapHub
    APP->>APP: Run() (Starts AppointmentNoShowWorker & SlaMonitoringWorker)
```

**Chuẩn hóa Thứ tự Khởi tạo Seed Data (`ARC-012`)**:
Sửa điểm trùng `Order = 30` đã phát hiện ở Phase 0 (`DATABASE_MAP.md` mục 5.2) thành dãy thứ tự đơn điệu tường minh khi các module tự đăng ký `IDataSeeder`:
- `10`: `BrandAndDeviceModelSeeder` (`Devices`)
- `15`: `ServiceCatalogSeeder` (`Catalog`)
- `20`: `PartSeeder` (`Inventory`)
- `25`: `DiagnosisSymptomSeeder` (`Diagnostics`)
- `30`: `InventorySeeder` (`Inventory`)
- `35`: `SlaPolicySeeder` (`SLA` — tách khỏi mức `30`)
- `40`: `InventoryTransactionSeeder` (`Inventory`)
- `50`: `ReviewSampleSeeder` (chỉ chạy ở môi trường dev/demo theo quy tắc hiện hữu, bỏ qua trên `repairshop_test`).
