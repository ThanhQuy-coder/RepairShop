# TARGET MODULE BOUNDARIES – REPAIRSHOP BACKEND

> **Bước thực hiện**: CHECKLIST 2 – Bounded Context & Module Boundary Design  
> **Trạng thái**: Approved (Đã phê duyệt toàn bộ Phương án A cho Mục 3.3: `DEC-06`, `DEC-07`, `DEC-08`)  
> **Tài liệu đầu vào**:
> - [PHASE_1_DECISION_BASELINE.md](./PHASE_1_DECISION_BASELINE.md) (`Approved`)
> - [CURRENT_ARCHITECTURE_ASSESSMENT.md](./CURRENT_ARCHITECTURE_ASSESSMENT.md) (`Approved`)
> - [MODULE_CATALOG.md](../discovery/MODULE_CATALOG.md), [DEPENDENCY_MAP.md](../discovery/DEPENDENCY_MAP.md), [DATABASE_MAP.md](../discovery/DATABASE_MAP.md), [CQRS_CONVENTIONS.md](../discovery/CQRS_CONVENTIONS.md).

---

## 1. Nguyên tắc Phân định Ranh giới & Tổng quan Bounded Contexts

Thiết kế ranh giới module của RepairShop xuất phát từ **quyền sở hữu dữ liệu bền vững (Data Ownership)**, **bất biến nghiệp vụ (Business Invariants)** và **các quyết định đã phê duyệt (`DEC-01`..`DEC-05`)**, tuyệt đối không chia theo số lượng file hay tên controller hiện tại:

1. **Tuân thủ tuyệt đối các hợp nhất & phân tách đã duyệt (`Approved Decisions`)**:
   - `DEC-01`: Tách `Content` thành **`Content`** (quản lý bài viết CMS `Article`) và **`Catalog`** (quản lý danh mục dịch vụ sửa chữa `Service`).
   - `DEC-02`: Giữ **`Diagnostics`** và **`Inspections`** tách biệt nhau với hợp đồng giao tiếp tường minh.
   - `DEC-03`: Hợp nhất `Identity` + `Users` thành một module **`Identity`** duy nhất; tách `IOtpGenerator`/`OtpGenerator` ra khỏi `Identity`.
   - `DEC-04`: Hợp nhất `Warranty` + `WarrantyPackage` thành một module **`Warranty`** duy nhất.
2. **Mỗi bảng PostgreSQL có đúng 1 Module sở hữu duy nhất (Single Writer & Single Owner)**: Toàn bộ **31 bảng PostgreSQL active** (cùng 1 model tĩnh trong bộ nhớ `InspectionTemplate`) được phân giao 1-1 không chồng lấn.
3. **Đồ thị phụ thuộc không chu trình (Strict Directed Acyclic Graph – DAG)**: Gỡ bỏ toàn bộ 5 chu trình phụ thuộc vòng trong `Domain` và 3 chu trình ở `Application`/`Infrastructure` bằng **Dependency Inversion (Ports)** và **In-process Events**.

### Sơ đồ Kiến trúc Phân tầng Module Mục tiêu & Quan hệ Phụ thuộc (Acyclic DAG)

```mermaid
flowchart BT
    subgraph Tier0["Tier 0: Foundation & Master Data (0 Business Module Dependencies)"]
        ID["1. Identity\n(User, Role, RefreshToken)"]
        CNT["2. Content\n(Article)"]
        CAT["3. Catalog\n(Service)"]
        DIAG["4. Diagnostics\n(DiagnosisSymptom)"]
    end

    subgraph Tier1["Tier 1: Core Resources & Platform Services"]
        INV["5. Inventory\n(Part, Inventory, Transaction)"]
        NTF["6. Notifications\n(Notification + SignalR)"]
        CUS["7. Customers\n(Customer)"]
        DEV["8. Devices\n(Device, Brand*, DeviceModel*)"]
    end

    subgraph Tier2["Tier 2: Core Repair Workflow"]
        TCK["9. Tickets\n(RepairTicket, Status, History, Image, TicketPart)"]
    end

    subgraph Tier3["Tier 3: Ticket-Driven Operational Modules"]
        INSP["10. Inspections\n(InspectionResult, ItemResult)"]
        QTE["11. Quotes\n(Quote, QuoteItem)"]
        BIL["12. Billing\n(Invoice)"]
        APT["13. Appointments\n(Appointment, TimeSlotConfig)"]
        WAR["14. Warranty\n(Warranty, WarrantyPackage)"]
        REV["15. Reviews\n(Review)"]
        SLA["16. SLA\n(SLAPolicy, TicketSLA)"]
    end

    subgraph Tier4["Tier 4: Read Composition & AI Intelligence (0 Incoming Dependencies)"]
        RPT["17. Reports\n(Read-Only KPI & Profit)"]
        AIA["18. AIAdvisory\n(Stateless AI + Zero-Trust)"]
    end

    INV --> ID
    NTF --> ID
    CUS --> ID
    DEV --> CUS

    TCK --> ID
    TCK --> CAT
    TCK --> DIAG
    TCK --> INV
    TCK --> CUS
    TCK --> DEV

    INSP --> TCK
    QTE --> TCK
    QTE --> CAT
    QTE --> INV
    QTE --> CUS

    BIL --> TCK
    BIL --> QTE

    APT --> CUS
    APT --> TCK

    WAR --> CUS
    WAR --> TCK
    WAR --> APT

    REV --> TCK
    REV --> QTE
    REV --> CAT
    REV --> CUS

    SLA --> ID
    SLA --> CUS
    SLA --> DEV
    SLA --> TCK

    RPT --> ID
    RPT --> CAT
    RPT --> INV
    RPT --> TCK
    RPT --> QTE
    RPT --> BIL

    AIA --> CAT
    AIA --> INV
    AIA --> CUS
    AIA --> TCK
    AIA --> APT
    AIA --> WAR
```

> **Kiểm chứng Toán học Đồ thị Phụ thuộc (Topological Order `1 → 18`)**: Mọi cung phụ thuộc trực tiếp `Module(u) → Module(v)` trên đồ thị đều thỏa mãn `u > v`. Không tồn tại bất kỳ chu trình phụ thuộc nào (`0 cycles`). Các luồng thông báo ngược chiều (ví dụ `Identity` → `Customers` khi đăng ký tài khoản, `Customers` → `Appointments` khi tạo khách hàng, hoặc các module phát thông báo tới `Notifications` / đồng bộ `SLA`) đều đi qua **In-process Events** hoặc **Inverted Ports**.

---

## 2. Ma trận Quyền Sở hữu Toàn bộ Thực thể & Bảng Dữ liệu (100% Coverage)

| # | Bảng PostgreSQL (31 Active) | Domain Entity | Aggregate Root? | Module Sở hữu | Trạng thái Quyết định |
|---|---|---|---|---|---|
| 1 | `Roles` | `Role` | Lookup Root | **`Identity`** | Approved (`DEC-03`) |
| 2 | `Users` | `User` | **Yes** | **`Identity`** | Approved (`DEC-03`) |
| 3 | `RefreshTokens` | `RefreshToken` | **Yes** (gắn `UserId`) | **`Identity`** | Approved (`DEC-03`) |
| 4 | `Articles` | `Article` | **Yes** | **`Content`** | Approved (`DEC-01`) |
| 5 | `Services` | `Service` | **Yes** | **`Catalog`** | Approved (`DEC-01`) |
| 6 | `DiagnosisSymptoms` | `DiagnosisSymptom` | **Yes** | **`Diagnostics`** | Approved (`DEC-02`, `DEC-07`) |
| 7 | `Parts` | `Part` | **Yes** | **`Inventory`** | Discovery Baseline |
| 8 | `Inventories` | `Inventory` | **Yes** | **`Inventory`** | Discovery Baseline |
| 9 | `InventoryTransactions` | `InventoryTransaction` | Child của `Inventory` | **`Inventory`** | Discovery Baseline |
| 10 | `Notifications` | `Notification` | **Yes** | **`Notifications`** | Discovery Baseline |
| 11 | `Customers` | `Customer` | **Yes** | **`Customers`** | Discovery Baseline |
| 12 | `Brands` | `Brand` | **Yes** | **`Devices`** | Approved (`DEC-06` – Phương án A) |
| 13 | `DeviceModels` | `DeviceModel` | **Yes** | **`Devices`** | Approved (`DEC-06` – Phương án A) |
| 14 | `Devices` | `Device` | **Yes** | **`Devices`** | Discovery Baseline |
| 15 | `RepairStatuses` | `RepairStatus` | Lookup Root | **`Tickets`** | Discovery Baseline |
| 16 | `RepairTickets` | `RepairTicket` | **Yes** | **`Tickets`** | Discovery Baseline |
| 17 | `RepairTicketStatusHistories` | `RepairTicketStatusHistory` | Child của `RepairTicket` | **`Tickets`** | Discovery Baseline |
| 18 | `TicketImages` | `TicketImage` | Child của `RepairTicket` | **`Tickets`** | Discovery Baseline |
| 19 | `TicketParts` | `TicketPart` | Child của `RepairTicket` | **`Tickets`** | Discovery Baseline |
| 20 | `InspectionResults` | `InspectionResult` | **Yes** | **`Inspections`** | Approved (`DEC-02`) |
| 21 | `InspectionItemResults` | `InspectionItemResult` | Child của `InspectionResult` | **`Inspections`** | Approved (`DEC-02`) |
| — | *(In-memory `InspectionCatalog`)* | `InspectionTemplate` | Static Read Model | **`Inspections`** | Approved (`ISS-015`, `DEC-02`) |
| 22 | `Quotes` | `Quote` | **Yes** | **`Quotes`** | Discovery Baseline |
| 23 | `QuoteItems` | `QuoteItem` | Child của `Quote` | **`Quotes`** | Discovery Baseline |
| 24 | `Invoices` | `Invoice` | **Yes** *(tách khỏi `RepairTicket`)* | **`Billing`** | Architecture Proposal (gỡ `ARC-006`) |
| 25 | `TimeSlotConfigs` | `TimeSlotConfig` | **Yes** | **`Appointments`** | Discovery Baseline |
| 26 | `Appointments` | `Appointment` | **Yes** | **`Appointments`** | Discovery Baseline |
| 27 | `WarrantyPackages` | `WarrantyPackage` | **Yes** | **`Warranty`** | Approved (`DEC-04`) |
| 28 | `Warranties` | `Warranty` | **Yes** *(tách khỏi `RepairTicket`)* | **`Warranty`** | Approved (`DEC-04`) + gỡ `ARC-006` |
| 29 | `Reviews` | `Review` | **Yes** *(tách khỏi `RepairTicket`)* | **`Reviews`** | Architecture Proposal (gỡ `ARC-006`) |
| 30 | `SLAPolicies` | `SLAPolicy` | **Yes** | **`SLA`** | Discovery Baseline |
| 31 | `TicketSLAs` | `TicketSLA` | **Yes** | **`SLA`** | Discovery Baseline |
| — | *(0 bảng sở hữu)* | *(Read DTOs)* | None | **`Reports`** | Discovery Baseline |
| — | *(0 bảng sở hữu)* | *(Consultation Models)* | None | **`AIAdvisory`** | Discovery Baseline |

---

## 3. Phân tích Shared Concepts, Cross-Module Use Cases & Xử lý Xung đột Ranh giới

### 3.1. Shared Concepts (Khái niệm Dùng chung Hợp lệ vs Khái niệm Trả về Module)
- **Giữ trong Shared Kernel / Building Blocks (`STR-05`)**:
  - `BaseEntity` (audit/soft-delete gốc), `DomainException`, `NotFoundException`, `ForbiddenException`, `ValidationException`.
  - `DeviceType` enum (`Phone`, `Laptop`, `Electronics`, `Tablet`, `Smartwatch` — ngôn ngữ chung xuất hiện trong schema và hợp đồng của 7 module: `Devices`, `Catalog`, `Diagnostics`, `Inspections`, `Inventory`, `SLA`, `AIAdvisory`).
  - `Roles` (`Admin`, `Receptionist`, `Technician`, `Customer`) & `AuthorizationPolicies` (hằng số phân quyền cross-cutting cho `API` và `Application`).
  - Technical Ports: `ICurrentUserService`, `IBusinessClock`, `IUnitOfWork`, `IFileStorageService`, `ValidationBehaviour<,>`.
- **Trả về đúng Module Sở hữu (Loại khỏi `Domain/Common` và `Application/Common`)**:
  - Về **`Tickets`** (hoặc `Tickets.Contracts`): `RepairStatusCodes`, `InvalidTicketOperationException`, `InvalidTicketTransitionException` *(giữ nguyên code theo `ISS-007`)*, `DeviceOwnershipMismatchException`, `DeviceAlreadyHasActiveTicketException`, `TicketAccessGuard`.
  - Về **`Quotes`**: `QuoteStatus`, `QuoteItemType`, `QuoteAccessGuard`.
  - Về **`Inventory`**: `InsufficientStockException`.
  - Về **`Identity`**: `EmailAlreadyExistsException`, `InvalidCredentialsException`, `IPasswordHasher`, `IJwtTokenGenerator`, `IRefreshTokenService`.
  - Về **`Notifications`**: `NotificationTypes`, `NotificationAccessGuard`, `INotificationPusher`.
  - Về **`SLA`**: `SLAStatus`.

### 3.2. Cách Điều phối Các Cross-Module Use Cases Trọng yếu (Gỡ Coupling `RepairTicket`)

| Use Case Xuyên Module | Hiện trạng (Coupled) | Thiết kế Mục tiêu (Bounded & Acyclic) |
|---|---|---|
| **1. Đăng ký User ↔ Tạo Customer trùng SĐT** | `Identity` gọi `ICustomerRepository`; `Customers` gọi `IUserRepository` + `IAppointmentRepository` (vòng lặp 2 chiều). | `Customers` gọi 1 chiều `IUserLookupContract` (`Identity.Contracts`). Chiều ngược lại: `Identity` phát `UserRegisteredEvent` → `Customers` bắt event tự `LinkUser`; `Customers` phát `CustomerCreatedEvent` → `Appointments` bắt event backfill `CustomerId`. |
| **2. Kỹ thuật viên Xuất dùng Linh kiện (`POST /api/tickets/{id}/parts`)** | `UsePartCommandHandler` ở `Inventory` gọi `ticket.UsePart(part, inventory)` chạm `internal InventoryTransaction` + `TicketPart`. | Chuyển `UsePartCommandHandler` về **`Tickets`** (vì hành động gắn `TicketPart` vào phiếu đang `IN_REPAIR`). `Tickets` kiểm tra trạng thái phiếu, gọi `IInventoryStockContract.ExportForTicketAsync(...)` (`Inventory.Contracts`) để trừ kho & ghi `InventoryTransaction`, sau đó thêm `TicketPart` trong cùng `IUnitOfWork`. |
| **3. Lập / Duyệt / Từ chối Báo giá (`Quotes` ↔ `Tickets`)** | `Quotes` tải `RepairTicket` entity rồi gọi `ticket.AttachQuote`, `ticket.SubmitQuote`, `ticket.ApproveQuote`. | **`Quotes`** sở hữu trọn vẹn vòng đời `Quote`, gọi `ITicketWorkflowContract` (`Tickets.Contracts`) để yêu cầu chuyển trạng thái phiếu (`SubmitQuote` → `WAITING_APPROVAL`, `ApproveQuote` → `IN_REPAIR`) trong cùng transaction; `RepairTicket` không giữ `ICollection<Quote>`. |
| **4. Nghiệm thu QA (`PassQualityCheck`) & Bàn giao (`DeliverTicket`)** | `Tickets` gọi `IInspectionRepository` và đọc trực tiếp `ticket.Invoice.PaidAt`. | `Tickets` định nghĩa 2 cổng kiểm tra điều kiện (Inverted Ports) trong `Tickets.Contracts`: `ITicketInspectionGate` (do **`Inspections`** cài đặt) và `ITicketInvoiceLookup` (do **`Billing`** cài đặt, kiêm trả tóm tắt `TicketInvoiceSummary` cho `TicketResponse`). Chiều phụ thuộc giữ nguyên 1 chiều: `Inspections → Tickets` và `Billing → Tickets`. |
| **5. Xuất Hóa đơn / Cấp Bảo hành / Tạo Đánh giá** | Gọi `ticket.CreateInvoice`, `ticket.CreateWarranty`, `ticket.CreateReview` và lưu qua `IRepairTicketRepository.TrackNew*`. | **`Billing`**, **`Warranty`**, **`Reviews`** tự khởi tạo Aggregate Root của mình (`new Invoice(...)`, `new Warranty(...)`, `new Review(...)`) sau khi gọi `ITicketSummaryContract` (`Tickets.Contracts`) xác nhận trạng thái phiếu (`READY_FOR_PICKUP` / `DELIVERED`), và lưu qua chính Repository của module mình. |
| **6. Đồng bộ Vòng đời `TicketSLA`** | Hook ẩn `SynchronizeTicketSlaLifecycleAsync` trong `AppDbContext.SaveChangesAsync`. | Khi `RepairTicket` tạo mới hoặc đổi trạng thái, **`Tickets`** phát `TicketStatusChangedIntegrationEvent` đồng bộ trong cùng transaction; **`SLA`** lắng nghe và đóng/mở `TicketSLA` bằng chính repository của `SLA`. |

### 3.3. Các Quyết định Ranh giới Bổ sung Đã Phê duyệt (`DEC-06`, `DEC-07`, `DEC-08` – Đã chốt Phương án A)

Ba câu hỏi chi tiết về ranh giới từ `UNR-001` và `UNR-002` đã được người dùng chính thức phê duyệt theo **Phương án A**:

| Mã | Câu hỏi Ranh giới | Phương án A (**APPROVED**) | Phương án B (Đã loại bỏ) | Lý do Lựa chọn |
|---|---|---|---|---|
| **`DEC-06` (`UNR-001a`)** | **`Brand` và `DeviceModel` thuộc `Devices` hay `Catalog`?** | **Giữ `Brand` & `DeviceModel` trong module `Devices`** | Chuyển `Brand` & `DeviceModel` sang module `Catalog` (khiến `Devices` phải phụ thuộc thêm vào `Catalog.Contracts`) | **Evidence**: Trong DB (`DATABASE_MAP.md`), **chỉ duy nhất bảng `Devices`** có khóa ngoại `DeviceModelId` trỏ tới `DeviceModels` → `Brands`. Bảng `Services`, `Parts`, `DiagnosisSymptoms` hoàn toàn **không** tham chiếu `BrandId`/`DeviceModelId` (chỉ dùng `DeviceType`). Giữ ở `Devices` giúp độ gắn kết dữ liệu tối đa và giảm 1 cạnh phụ thuộc liên module. |
| **`DEC-07` (`UNR-001b`)** | **`Diagnostics` (`DiagnosisSymptom`) là module độc lập hay gộp vào `Catalog`?** | **Giữ `Diagnostics` là module độc lập cấp 1** (đối xứng với `Inspections` theo đúng câu chữ `DEC-02`: *"Đồng ý tách Diagnostics và Inspections"*) | Đưa `DiagnosisSymptom` vào chung module `Catalog` | **Evidence**: `DiagnosisSymptom` có Controller riêng (`/api/diagnosis-symptoms`), Seeder riêng, chu kỳ thay đổi gắn với nghiệp vụ kỹ thuật chẩn đoán hơn là bảng giá dịch vụ thương mại (`Service`), và `Domain`/`Application` hiện đã tách sẵn thư mục `Diagnostics`. |
| **`DEC-08` (`UNR-002`)** | **`IOtpGenerator` / `OtpGenerator` chuyển về `Appointments` hay `Shared`?** | **Chuyển vào nội bộ module `Appointments`** (đổi tên ngữ nghĩa nội bộ hoặc giữ `IOtpGenerator` trong `Appointments`) | Đặt `IOtpGenerator` + `OtpGenerator` vào `Shared` Building Blocks | **Evidence**: Hệ thống không có Email/SMS OTP (`INTEGRATION_MAP.md`). Chỉ duy nhất `CreateAppointmentCommandHandler` gọi `GenerateNumericOtp()` để tạo `LookupToken` 6 số. Theo nguyên tắc `STR-05` (*không đưa vào Shared thứ chỉ phục vụ 1 module*), đặt tại `Appointments` là chuẩn xác nhất; khi nào có module thứ 2 cần OTP mới nâng lên `Shared`. |

---

## 4. Đặc tả Chi tiết 18 Business Modules Mục tiêu (16 Mục Bắt buộc / Module)

### Module 1: `Identity` *(Approved Merge: `Identity` + `Users` – `DEC-03`)*
1. **Module Name**: `Identity`
2. **Business Purpose**: Quản lý định danh, xác thực tài khoản (JWT + Refresh Token) và quản trị người dùng/vai trò trên toàn hệ thống.
3. **Bounded Context**: Identity & Access Management (IAM) Context.
4. **Core Responsibilities**: Đăng ký tài khoản khách hàng; đăng nhập/đăng xuất/xoay vòng refresh token; xem và cập nhật hồ sơ cá nhân (`me`); Admin tạo tài khoản nhân sự, kích hoạt/vô hiệu hóa người dùng và gán vai trò.
5. **Owned Entities**: `User`, `Role`, `RefreshToken` (Bảng: `Users`, `Roles`, `RefreshTokens`).
6. **Aggregate Roots**: `User` (Aggregate Root chính), `RefreshToken` (quản lý vòng đời phiên đăng nhập theo `UserId`), `Role` (Lookup Root tĩnh).
7. **Commands**: `RegisterCommand`, `LoginCommand`, `UpdateMyProfileCommand`, `CreateUserCommand`, `SetUserStatusCommand`, `SetUserRoleCommand`, *(cùng các lệnh quản lý RefreshToken chuyển từ Controller vào Application nếu cần chuẩn hóa)*.
8. **Queries**: `GetProfileQuery`, `GetUsersQuery`.
9. **Domain Services**: `None` (quy tắc đóng gói trực tiếp trong `User` và `RefreshToken`).
10. **Application Services**: `IPasswordHasher`, `IJwtTokenGenerator`, `IRefreshTokenService` (gồm `IssueRefreshTokenAsync`, `RotateAsync`, `RevokeAsync`).
11. **Infrastructure Responsibilities**: `UserRepository`, `RoleRepository`, `PasswordHasher` (`BCrypt`), `JwtTokenGenerator`, `RefreshTokenService`, `CurrentUserService`, EF Configurations (`UserConfiguration`, `RoleConfiguration`, `RefreshTokenConfiguration` + seed Admin/Roles).
12. **Public Contracts (`Identity.Contracts`)**: `IUserLookupContract` (tra cứu thông tin tóm tắt `UserSummaryDto` theo `Id`, danh sách `Ids`, `Phone`, kiểm tra role `Technician`, lấy danh sách `UserId` theo `RoleName`), `UserRegisteredIntegrationEvent`.
13. **Dependencies**: `Shared` Building Blocks (0 phụ thuộc vào module nghiệp vụ khác).
14. **Events Published**: `UserRegisteredIntegrationEvent(Guid UserId, string FullName, string Email, string? Phone)`.
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Không quản lý hồ sơ giao dịch khách hàng tại quầy (`Customer`), không sinh mã `LookupToken` lịch hẹn (`OtpGenerator` — đã tách theo `DEC-03`), không lưu thông báo người dùng (`Notifications`).

---

### Module 2: `Content` *(Approved Split – `DEC-01`)*
1. **Module Name**: `Content`
2. **Business Purpose**: Quản lý nội dung bài viết truyền thông, tin tức và chia sẻ kiến thức sửa chữa trên website công khai.
3. **Bounded Context**: Content Management (CMS) Context.
4. **Core Responsibilities**: Tạo, chỉnh sửa, xuất bản/ẩn, xóa mềm và hiển thị danh sách/chi tiết bài viết (`Article`).
5. **Owned Entities**: `Article` (Bảng: `Articles`).
6. **Aggregate Roots**: `Article`.
7. **Commands**: `CreateArticleCommand`, `UpdateArticleCommand`, `ToggleArticlePublishCommand`, `DeleteArticleCommand`.
8. **Queries**: `GetArticlesQuery`, `GetArticleByIdQuery`.
9. **Domain Services**: `None`.
10. **Application Services**: `None` (dùng `ICurrentUserService` từ `Shared` để gán `AuthorId`).
11. **Infrastructure Responsibilities**: `ArticleRepository`, `ArticleConfiguration` (kèm `HasData` 5 bài viết mẫu).
12. **Public Contracts (`Content.Contracts`)**: `None` (không có module nào khác phụ thuộc vào `Content`).
13. **Dependencies**: `Shared` Building Blocks.
14. **Events Published**: `None`.
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Không quản lý danh mục dịch vụ sửa chữa và bảng giá (`Service` đã tách sang `Catalog` theo `DEC-01`).

---

### Module 3: `Catalog` *(Approved New Module – `DEC-01`)*
1. **Module Name**: `Catalog`
2. **Business Purpose**: Quản lý danh mục dịch vụ sửa chữa chuẩn hóa, đơn giá tham khảo (`BasePrice`) và hình ảnh dịch vụ hiển thị cho khách hàng và nhân viên.
3. **Bounded Context**: Repair Service Catalog Context.
4. **Core Responsibilities**: Thêm mới, cập nhật thông tin/giá tham khảo, tải ảnh minh họa, bật/tắt hiển thị (`IsActive`) và tra cứu danh mục dịch vụ theo `DeviceType`.
5. **Owned Entities**: `Service` (Bảng: `Services`). *(Lưu ý `UNR-001a`: Nếu người dùng chọn Phương án B, `Brand` và `DeviceModel` sẽ chuyển từ `Devices` sang đây).*
6. **Aggregate Roots**: `Service`.
7. **Commands**: `CreateServiceCommand`, `UpdateServiceCommand`, `UploadServiceImageCommand`, `ToggleServicePublishCommand` *(đổi tên file `DeleteServiceCommand.cs` cho khớp đúng bản chất)*.
8. **Queries**: `GetServicesQuery`, `GetServiceByIdQuery`.
9. **Domain Services**: `None`.
10. **Application Services**: `ImageFileValidator` (có thể nâng phần kiểm tra kỹ thuật file stream/magic-bytes lên `Shared` để dùng chung với `Tickets`).
11. **Infrastructure Responsibilities**: `ServiceRepository` *(tách bỏ câu lệnh SQL JOIN 5 bảng sang `Reviews`)*, `ServiceConfiguration` (`HasData` 8 dịch vụ gốc), `ServiceCatalogSeeder`.
12. **Public Contracts (`Catalog.Contracts`)**: `IServiceCatalogContract` (tra cứu batch `GetServicesByIdsAsync`, lấy danh sách dịch vụ active theo `DeviceType` cho `Tickets`, `Quotes`, `Reports`, `AIAdvisory`); định nghĩa Inverted Port `IServiceRatingLookup` (để `Reviews` cung cấp điểm đánh giá trung bình mà `Catalog` không phụ thuộc `Reviews`).
13. **Dependencies**: `Shared` Building Blocks (`IFileStorageService`, `DeviceType`).
14. **Events Published**: `None`.
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Không quản lý bài viết CMS (`Content`), không sở hữu hay lưu trữ đánh giá sao của khách hàng (`Reviews`), không quản lý linh kiện vật lý và tồn kho (`Inventory`).

---

### Module 4: `Diagnostics` *(Approved Separation – `DEC-02`; Cấp độ module xem `UNR-001b`)*
1. **Module Name**: `Diagnostics`
2. **Business Purpose**: Quản lý từ điển triệu chứng hư hỏng chuẩn hóa theo từng loại thiết bị để kỹ thuật viên chọn nhanh khi chẩn đoán.
3. **Bounded Context**: Diagnostic Knowledge Catalog Context.
4. **Core Responsibilities**: Tạo, sửa, bật/tắt, sắp xếp thứ tự (`SortOrder`) và truy vấn danh mục triệu chứng (`DiagnosisSymptom`) theo `DeviceType`.
5. **Owned Entities**: `DiagnosisSymptom` (Bảng: `DiagnosisSymptoms`).
6. **Aggregate Roots**: `DiagnosisSymptom`.
7. **Commands**: `CreateDiagnosisSymptomCommand`, `UpdateDiagnosisSymptomCommand`, `ToggleDiagnosisSymptomCommand`.
8. **Queries**: `GetDiagnosisSymptomsQuery`.
9. **Domain Services**: `None`.
10. **Application Services**: `None`.
11. **Infrastructure Responsibilities**: `DiagnosisSymptomRepository`, `DiagnosisSymptomConfiguration`, `DiagnosisSymptomSeeder`.
12. **Public Contracts (`Diagnostics.Contracts`)**: `IDiagnosisSymptomContract` (`GetActiveSymptomsByIdsAsync(IReadOnlyCollection<Guid> ids, DeviceType deviceType)` phục vụ `Tickets/SubmitDiagnosis`).
13. **Dependencies**: `Shared` Building Blocks (`DeviceType`).
14. **Events Published**: `None`.
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Không lưu kết quả chẩn đoán cụ thể của từng phiếu sửa chữa (`Tickets` sở hữu), không quản lý checklist nghiệm thu QA (`Inspections` sở hữu theo `DEC-02`).

---

### Module 5: `Inventory`
1. **Module Name**: `Inventory`
2. **Business Purpose**: Quản lý danh mục linh kiện (`Part`), số lượng tồn kho thực tế (`Inventory`) và sổ cái giao dịch nhập/xuất/điều chỉnh (`InventoryTransaction`).
3. **Bounded Context**: Parts & Stock Control Context.
4. **Core Responsibilities**: Tạo/sửa linh kiện (`Sku`, `CostPrice`, `UnitPrice`, `MinStockThreshold`); khởi tạo tồn kho 1-1; nhập kho, điều chỉnh tồn kho, xuất kho tự động cho phiếu sửa chữa; cảnh báo sắp hết/hết hàng và tra cứu lịch sử giao dịch kho.
5. **Owned Entities**: `Part`, `Inventory`, `InventoryTransaction` (Bảng: `Parts`, `Inventories`, `InventoryTransactions`).
6. **Aggregate Roots**: `Part` (thông tin thương mại/kỹ thuật linh kiện) và `Inventory` (Aggregate bảo vệ bất biến số lượng tồn kho `QuantityOnHand >= 0` và sinh `InventoryTransaction`).
7. **Commands**: `CreatePartCommand`, `UpdatePartCommand`, `CreateInventoryTransactionCommand`. *(Lưu ý: `UsePartCommand` điều phối gắn linh kiện vào phiếu sửa chữa được chuyển về `Tickets`, gọi sang `IInventoryStockContract`).*
8. **Queries**: `GetPartsListQuery`, `GetPartByIdQuery`, `GetInventoryQuery`, `GetInventoryDashboardQuery`, `GetLowStockPartsQuery`, `GetInventoryTransactionsQuery`. *(Loại bỏ dead file `GetPartsQuery.cs`).*
9. **Domain Services**: `None` (logic trừ kho `RecordAutoExport` nằm trong Aggregate `Inventory`).
10. **Application Services**: Thực thi `IInventoryStockContract` để xuất kho an toàn trong transaction.
11. **Infrastructure Responsibilities**: `PartRepository`, `InventoryRepository`, `PartConfiguration`, `InventoryConfiguration`, `InventoryTransactionConfiguration`, `PartSeeder`, `InventorySeeder`, `InventoryTransactionSeeder`.
12. **Public Contracts (`Inventory.Contracts`)**: `IInventoryReadContract` (lấy thông tin `Part` + tồn kho batch cho `Tickets`, `Quotes`, `Reports`, `AIAdvisory`; lấy thống kê dashboard tồn kho cho `Reports`) và `IInventoryStockContract` (`ExportPartForTicketAsync(Guid partId, int quantity, Guid ticketId, Guid performedByUserId)` trả về snapshot giá vốn/giá bán và ném `InsufficientStockException` nếu thiếu hàng).
13. **Dependencies**: `Identity.Contracts` (tra cứu tên nhân viên thực hiện giao dịch trong `GetInventoryTransactionsQuery`), `Shared`.
14. **Events Published**: `None` *(có thể mở rộng `LowStockDetectedEvent` trong tương lai nếu cần, hiện không thêm để tránh overengineering)*.
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Không sở hữu bảng `TicketParts`, không kiểm tra quyền truy cập phiếu hay trạng thái `IN_REPAIR` của `RepairTicket` (`Tickets` chịu trách nhiệm).

---

### Module 6: `Notifications`
1. **Module Name**: `Notifications`
2. **Business Purpose**: Lưu trữ bền vững thông báo trong hệ thống và phát thông báo thời gian thực (SignalR) tới người dùng/vai trò.
3. **Bounded Context**: User Notification & Realtime Delivery Context.
4. **Core Responsibilities**: Tạo thông báo cá nhân hoặc theo vai trò; đẩy sự kiện `"ReceiveNotification"` qua SignalR Hub; cho phép người dùng xem danh sách thông báo, đếm chưa đọc và đánh dấu đã đọc.
5. **Owned Entities**: `Notification` (Bảng: `Notifications`).
6. **Aggregate Roots**: `Notification`.
7. **Commands**: `MarkNotificationReadCommand`, `MarkAllNotificationsReadCommand`.
8. **Queries**: `GetMyNotificationsQuery`, `GetUnreadCountQuery`.
9. **Domain Services**: `None`.
10. **Application Services**: `NotificationAccessGuard`, các Event Handlers nội bộ tiêu thụ Integration Events từ các module nghiệp vụ để tạo & push thông báo.
11. **Infrastructure Responsibilities**: `NotificationRepository` *(bỏ truy vấn trực tiếp bảng `Users`/`Roles`, chuyển sang gọi `IUserLookupContract`)*, `NotificationService`, `NotificationConfiguration` *(cùng adapter `SignalRNotificationPusher` tại tầng API/Realtime)*.
12. **Public Contracts (`Notifications.Contracts`)**: `INotificationContract` (cung cấp giao diện gửi thông báo trong giai đoạn chuyển đổi từng phần trước khi toàn bộ các module chuyển hẳn sang phát Integration Events).
13. **Dependencies**: `Identity.Contracts` (`GetUserIdsByRoleAsync`), `Shared`.
14. **Events Published**: `None`.
15. **Events Consumed**: Các sự kiện nghiệp vụ sau commit từ `Appointments` (`AppointmentCreated`, `Confirmed`, `Rejected`, `MarkedNoShow`), `Tickets` (`TicketAssigned`, `DiagnosisCompleted`, `TicketReadyForPickup`, `TicketDelivered`), `Quotes` (`QuoteCreated`, `QuoteApproved`, `QuoteRejected`), `SLA` (`TicketSlaOverdue`).
16. **Explicitly Excluded Responsibilities**: Không chứa quy tắc nghiệp vụ quyết định *khi nào* phiếu sửa chữa hay lịch hẹn hợp lệ; không truy cập bảng `Customers` để dò tìm `UserId` (module phát sự kiện hoặc `Customers.Contracts` cung cấp sẵn).

---

### Module 7: `Customers`
1. **Module Name**: `Customers`
2. **Business Purpose**: Quản lý hồ sơ khách hàng (cả khách vãng lai tại quầy lẫn khách có tài khoản đăng nhập) và liên kết định danh theo số điện thoại.
3. **Bounded Context**: Customer Relationship Profile Context.
4. **Core Responsibilities**: Tạo mới, cập nhật hồ sơ khách hàng (`UpdateCustomerCommand`), tìm kiếm phân trang, tra cứu nhanh theo SĐT, và tự động liên kết `Customer.UserId` với tài khoản `Customer` có cùng SĐT.
5. **Owned Entities**: `Customer` (Bảng: `Customers`).
6. **Aggregate Roots**: `Customer`.
7. **Commands**: `CreateCustomerCommand`, `UpdateCustomerCommand`.
8. **Queries**: `GetCustomersQuery`, `GetCustomerByIdQuery`, `FindCustomerByPhoneQuery`. *(Lưu ý: `GetCustomerTicketsQuery` phục vụ `GET /api/customers/{id}/tickets` trả về danh sách phiếu sửa chữa được chuyển về `Tickets` để cắt vòng phụ thuộc `Customers ↔ Tickets`).*
9. **Domain Services**: `None`.
10. **Application Services**: Event handler xử lý `UserRegisteredIntegrationEvent` để tự động liên kết hồ sơ khách vãng lai trùng SĐT.
11. **Infrastructure Responsibilities**: `CustomerRepository`, `CustomerConfiguration`.
12. **Public Contracts (`Customers.Contracts`)**: `ICustomerLookupContract` (`GetByIdAsync`, `GetByUserIdAsync`, `GetUserIdByCustomerIdAsync`, `GetIdsByPhonesAsync`, `GetSummariesByIdsAsync`), `CustomerCreatedIntegrationEvent`.
13. **Dependencies**: `Identity.Contracts` (tra cứu tài khoản `User` khi lễ tân tạo hồ sơ khách hàng), `Shared`.
14. **Events Published**: `CustomerCreatedIntegrationEvent(Guid CustomerId, string Phone, Guid? UserId)`.
15. **Events Consumed**: `UserRegisteredIntegrationEvent` (từ `Identity`).
16. **Explicitly Excluded Responsibilities**: Không sở hữu thiết bị (`Devices`), không truy vấn bảng `RepairTickets` (`Tickets`), không trực tiếp chạy lệnh update bảng `Appointments` (`Appointments` tự lắng nghe `CustomerCreatedIntegrationEvent`).

---

### Module 8: `Devices` *(Xem ghi chú `UNR-001a` cho `Brand` & `DeviceModel`)*
1. **Module Name**: `Devices`
2. **Business Purpose**: Quản lý hồ sơ thiết bị vật lý thuộc sở hữu của từng khách hàng và danh mục hãng/dòng máy chuẩn liên kết trực tiếp với thiết bị.
3. **Bounded Context**: Customer Asset & Device Registry Context.
4. **Core Responsibilities**: Đăng ký thiết bị mới cho khách hàng (kiểm tra trùng `SerialNumber` và đối chiếu `DeviceModel` active), cập nhật thông tin thiết bị, liệt kê thiết bị theo khách hàng (kèm cờ `IsConvertTicket` cho biết đang có phiếu mở), và quản trị `Brand` / `DeviceModel` *(theo Phương án A của `UNR-001a`)*.
5. **Owned Entities**: `Device`, `Brand`*, `DeviceModel`* (Bảng: `Devices`, `Brands`*, `DeviceModels`*).
6. **Aggregate Roots**: `Device`, `Brand`*, `DeviceModel`*.
7. **Commands**: `CreateDeviceCommand`, `UpdateDeviceCommand`; `CreateBrandCommand`, `UpdateBrandCommand`, `ToggleBrandActiveCommand`, `DeleteBrandCommand`; `CreateDeviceModelCommand`, `UpdateDeviceModelCommand`, `ToggleDeviceModelActiveCommand`, `DeleteDeviceModelCommand`.
8. **Queries**: `GetDeviceByIdQuery`, `GetDevicesByCustomerQuery`; `GetBrandsQuery`, `GetBrandByIdQuery`; `GetDeviceModelsQuery`, `GetDeviceModelByIdQuery`. *(Lưu ý: `GetDeviceRepairHistoryQuery` cho `GET /api/devices/{id}/repair-history` chuyển về `Tickets` để cắt vòng phụ thuộc `Devices ↔ Tickets`).*
9. **Domain Services**: `None`.
10. **Application Services**: Định nghĩa cổng đảo ngược `IDeviceActiveTicketLookup` để xác định thiết bị đang có phiếu sửa chữa mở mà không cần tham chiếu module `Tickets`.
11. **Infrastructure Responsibilities**: `DeviceRepository`, `BrandRepository`, `DeviceModelRepository`, `DeviceConfiguration`, `BrandConfiguration`, `DeviceModelConfiguration`, `BrandAndDeviceModelSeeder`.
12. **Public Contracts (`Devices.Contracts`)**: `IDeviceLookupContract` (`GetByIdAsync`, `GetSummariesByIdsAsync`, kiểm tra quyền sở hữu `Device.CustomerId`), và interface port `IDeviceActiveTicketLookup` (để `Tickets` triển khai).
13. **Dependencies**: `Customers.Contracts`, `Shared` *(và `Catalog.Contracts` nếu người dùng chọn Phương án B ở `UNR-001a`)*.
14. **Events Published**: `None`.
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Không sở hữu lịch sử sửa chữa (`Tickets`), không chứa logic state machine của phiếu sửa chữa.

---

### Module 9: `Tickets`
1. **Module Name**: `Tickets`
2. **Business Purpose**: Điều phối vòng đời cốt lõi của phiếu sửa chữa (`RepairTicket`) từ lúc tiếp nhận máy (`CHECKED_IN`) đến khi hoàn tất bàn giao (`DELIVERED`).
3. **Bounded Context**: Core Repair Order Lifecycle Context.
4. **Core Responsibilities**: Tạo phiếu & sinh mã `RT-yyyyMMdd-xxxx`; cập nhật tình trạng đầu vào; tải/xem ảnh trước & sau sửa; phân công kỹ thuật viên; bắt đầu & gửi kết quả chẩn đoán; ghi nhận xuất dùng linh kiện (`TicketPart`); thêm ghi chú sửa chữa & ghi chú hoàn tất; bắt đầu QA, duyệt QA Pass/Fail; bàn giao thiết bị; xem lịch sử trạng thái và tra cứu tiến độ công khai.
5. **Owned Entities**: `RepairTicket`, `RepairStatus`, `RepairTicketStatusHistory`, `TicketImage`, `TicketPart` (Bảng: `RepairTickets`, `RepairStatuses`, `RepairTicketStatusHistories`, `TicketImages`, `TicketParts`).
6. **Aggregate Roots**: `RepairTicket` (Aggregate Root duy nhất quản lý `_statusHistories`, `_images`, `_ticketParts`), `RepairStatus` (Lookup Root tĩnh). *(Bảo toàn nguyên trạng bảng chuyển trạng thái hiện tại, bao gồm `ON_HOLD` theo `DEC-ISS-HOLD` / `ISS-007`).*
7. **Commands**: `CreateTicketCommand`, `UpdateIntakeConditionCommand`, `UploadTicketImageCommand`, `AssignTechnicianCommand`, `StartDiagnosisCommand`, `SubmitDiagnosisCommand`, `UsePartCommand` *(nhận từ `Inventory`)*, `AddRepairNoteCommand`, `RecordCompletionNotesCommand`, `StartQualityCheckCommand`, `PassQualityCheckCommand`, `FailQualityCheckCommand`, `DeliverTicketCommand`.
8. **Queries**: `GetTicketByIdQuery`, `GetTicketsQuery`, `GetTicketImagesQuery`, `GetTicketStatusHistoryQuery`, `TrackTicketByCodeQuery`, `GetCustomerTicketsQuery` *(nhận từ `Customers`)*, `GetDeviceRepairHistoryQuery` *(nhận từ `Devices`)*.
9. **Domain Services**: `RepairTicketStateMachine` *(cùng `TicketStatus.cs` đang giữ nguyên theo `ISS-007`)*.
10. **Application Services**: `TicketAccessGuard`, `TicketMapper`, cài đặt `ITicketWorkflowContract`, `ITicketLookupContract` và `IDeviceActiveTicketLookup`.
11. **Infrastructure Responsibilities**: `RepairTicketRepository` *(loại bỏ `TrackNewInvoice`, `TrackNewWarranty`, `TrackNewReview` và các `Include` sang bảng module khác)*, `RepairStatusRepository`, `TicketCodeGenerator`, 5 EF Configurations (`RepairTicket`, `RepairStatus` + `HasData`, `RepairTicketStatusHistory`, `TicketImage`, `TicketPart`).
12. **Public Contracts (`Tickets.Contracts`)**:
    - `ITicketLookupContract` (lấy ngữ cảnh ticket, kiểm tra quyền truy cập qua `EnsureCanAccess` / `EnsureCustomerOwnsTicket` cho `Inspections`, `Quotes`, `Billing`, `Warranty`, `Reviews`, `Appointments`).
    - `ITicketWorkflowContract` (chuyển trạng thái có kiểm soát từ module `Quotes`: `SubmitQuoteAsync`, `ApproveQuoteAsync`, `RejectQuoteAsync`; và tạo ticket từ `Appointments`: `CreateTicketFromAppointmentAsync`).
    - Inverted Ports do module tầng trên cài đặt: `ITicketInspectionGate` (cài đặt bởi `Inspections`), `ITicketInvoiceLookup` (cài đặt bởi `Billing`), `ITicketReviewLookup` (cài đặt bởi `Reviews`).
13. **Dependencies**: `Identity.Contracts`, `Customers.Contracts`, `Devices.Contracts`, `Catalog.Contracts`, `Diagnostics.Contracts`, `Inventory.Contracts`, `Shared` (`IFileStorageService`, `IUnitOfWork`).
14. **Events Published**:
    - Đồng bộ trong cùng transaction: `TicketCreatedDomainEvent`, `TicketStatusChangedDomainEvent(Guid TicketId, Guid DeviceId, string? OldStatusCode, string NewStatusCode, DateTime OccurredAtUtc)` (để `SLA` đóng/mở `TicketSLA`).
    - Sau commit (cho `Notifications`): `TicketAssignedIntegrationEvent`, `DiagnosisCompletedIntegrationEvent`, `TicketReadyForPickupIntegrationEvent`, `TicketDeliveredIntegrationEvent`.
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Không trực tiếp khởi tạo hay lưu `Quote` (`Quotes`), `Invoice` (`Billing`), `Warranty` (`Warranty`), `Review` (`Reviews`), `InspectionResult` (`Inspections`) hay `TicketSLA` (`SLA`).

---

### Module 10: `Inspections` *(Approved Separation – `DEC-02`)*
1. **Module Name**: `Inspections`
2. **Business Purpose**: Quản lý bộ tiêu chí kiểm tra thiết bị và kết quả 3 bài kiểm tra chất lượng bắt buộc (`Functional`, `Appearance`, `RepairVerification`) gắn với từng phiếu sửa chữa.
3. **Bounded Context**: Quality Assurance & Device Inspection Context.
4. **Core Responsibilities**: Cung cấp danh sách tiêu chí mẫu (`InspectionCatalog`) theo `(DeviceType, InspectionType)`; lưu/cập nhật kết quả kiểm tra và ghi chú bắt buộc cho từng hạng mục; xác nhận đủ điều kiện 3 checklist để phiếu sửa chữa vượt qua bước QA.
5. **Owned Entities**: `InspectionResult`, `InspectionItemResult` (Bảng: `InspectionResults`, `InspectionItemResults`) và `InspectionTemplate` (In-memory entity).
6. **Aggregate Roots**: `InspectionResult` (quản lý danh sách con `InspectionItemResult`).
7. **Commands**: `SaveInspectionCommand`.
8. **Queries**: `GetInspectionQuery`, `GetInspectionTemplatesQuery` *(tách khỏi nested class sang class độc lập chuẩn CQRS)*.
9. **Domain Services**: Logic kiểm tra tính đầy đủ và hợp lệ của 3 checklist (`Functional`, `Appearance`, `RepairVerification`).
10. **Application Services**: Cài đặt cổng `ITicketInspectionGate` (khai báo ở `Tickets.Contracts`) để phục vụ `PassQualityCheckCommandHandler`.
11. **Infrastructure Responsibilities**: `InspectionRepository`, `InspectionCatalog` (static templates), `InspectionResultConfiguration`, `InspectionItemResultConfiguration`.
12. **Public Contracts (`Inspections.Contracts`)**: Cài đặt `ITicketInspectionGate` (không có module nào khác gọi trực tiếp vào `Inspections`).
13. **Dependencies**: `Tickets.Contracts` (xác thực quyền truy cập ticket và lấy `DeviceType`), `Shared`.
14. **Events Published**: `None`.
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Không quản lý danh mục triệu chứng chẩn đoán (`Diagnostics` theo `DEC-02`), không tự thay đổi trạng thái `RepairTicket` (`Tickets` sở hữu).

---

### Module 11: `Quotes`
1. **Module Name**: `Quotes`
2. **Business Purpose**: Quản lý lập báo giá chi tiết (linh kiện + dịch vụ), quản lý phiên bản báo giá lại (`Version`, `NeedsRequote`) và tiếp nhận phản hồi duyệt/từ chối của khách hàng.
3. **Bounded Context**: Repair Quotation & Customer Approval Context.
4. **Core Responsibilities**: Tạo báo giá lần đầu hoặc báo giá lại (snapshot đơn giá `Service` và `Part`); cho phép khách hàng đăng nhập hoặc khách vãng lai (qua `TicketCode` + `Phone`) duyệt hoặc từ chối báo giá; tra cứu danh sách báo giá theo phiếu.
5. **Owned Entities**: `Quote`, `QuoteItem` (Bảng: `Quotes`, `QuoteItems`).
6. **Aggregate Roots**: `Quote` (quản lý `_items` và quy tắc chuyển trạng thái `Pending` → `Approved` / `QuoteRejected` → `NeedsRequote`).
7. **Commands**: `CreateQuoteCommand`, `ApproveQuoteCommand`, `RejectQuoteCommand`, `PublicApproveQuoteCommand`, `PublicRejectQuoteCommand`. *(Loại bỏ dead command `RespondQuoteCommand`).*
8. **Queries**: `GetTicketQuotesQuery`.
9. **Domain Services**: `None`.
10. **Application Services**: `QuoteAccessGuard`, `PublicQuoteActionHelper`, `QuoteMapper`.
11. **Infrastructure Responsibilities**: `QuoteRepository`, `QuoteConfiguration`, `QuoteItemConfiguration`.
12. **Public Contracts (`Quotes.Contracts`)**: `IQuoteLookupContract` (lấy báo giá `Approved` cho `Billing` xuất hóa đơn; lấy danh sách `ServiceId` của các báo giá đã duyệt để `Reviews` và `Reports` đối chiếu doanh thu/đánh giá theo dịch vụ).
13. **Dependencies**: `Tickets.Contracts` (`ITicketLookupContract`, `ITicketWorkflowContract`), `Catalog.Contracts` (`IServiceCatalogContract`), `Inventory.Contracts` (`IInventoryReadContract`), `Customers.Contracts` (`ICustomerLookupContract`), `Shared` (`IUnitOfWork`).
14. **Events Published**: `QuoteCreatedIntegrationEvent`, `QuoteApprovedIntegrationEvent`, `QuoteRejectedIntegrationEvent` (sau commit cho `Notifications`).
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Không sở hữu hóa đơn hay trạng thái thu tiền (`Billing`), không trực tiếp trừ tồn kho linh kiện (`Inventory` + `Tickets`).

---

### Module 12: `Billing`
1. **Module Name**: `Billing`
2. **Business Purpose**: Phát hành hóa đơn thanh toán từ báo giá đã được duyệt và ghi nhận trạng thái thu tiền (`Cash` / `Transfer`).
3. **Bounded Context**: Invoicing & Payment Settlement Context.
4. **Core Responsibilities**: Kiểm tra điều kiện phiếu sửa chữa đạt `READY_FOR_PICKUP` và có `Quote` đã duyệt để tạo `Invoice` (1-1 với phiếu); ghi nhận thời điểm thanh toán (`MarkPaid`); cung cấp trạng thái thanh toán cho bước bàn giao máy.
5. **Owned Entities**: `Invoice` (Bảng: `Invoices`).
6. **Aggregate Roots**: `Invoice` *(chuyển constructor từ `internal` phục vụ `RepairTicket` sang factory/constructor thuộc toàn quyền kiểm soát của `Billing`)*.
7. **Commands**: `CreateInvoiceCommand`, `MarkInvoicePaidCommand`.
8. **Queries**: *(Truy vấn hóa đơn hiện nhúng qua `ITicketInvoiceLookup` và báo cáo doanh thu qua `IInvoiceReportingContract`)*.
9. **Domain Services**: `None`.
10. **Application Services**: Cài đặt `ITicketInvoiceLookup` (kiểm tra `IsPaid` khi `DeliverTicket` và trả `TicketInvoiceResponse` cho `Tickets`).
11. **Infrastructure Responsibilities**: `InvoiceRepository`, `InvoiceConfiguration`.
12. **Public Contracts (`Billing.Contracts`)**: `IInvoiceReportingContract` (cung cấp dữ liệu hóa đơn đã thanh toán/chưa thanh toán theo kỳ cho `Reports`), cộng cài đặt `ITicketInvoiceLookup` của `Tickets.Contracts`.
13. **Dependencies**: `Tickets.Contracts`, `Quotes.Contracts`, `Shared`.
14. **Events Published**: `None` *(có thể bổ sung `InvoicePaidIntegrationEvent` nếu tương lai cần thông báo biên lai)*.
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Không sửa đổi bảng `Quotes` hay trạng thái `RepairTickets`, không tích hợp cổng thanh toán trực tuyến ngoài phạm vi hiện có (`STR-07`).

---

### Module 13: `Appointments` *(Đề xuất nhận `OtpGenerator` theo Phương án A của `UNR-002`)*
1. **Module Name**: `Appointments`
2. **Business Purpose**: Quản lý cấu hình khung giờ tiếp nhận, đặt lịch hẹn sửa chữa/bảo hành trực tuyến chống đặt quá tải (overbooking) và chuyển đổi lịch hẹn thành phiếu sửa chữa khi khách đến quầy.
3. **Bounded Context**: Booking & Time-Slot Scheduling Context.
4. **Core Responsibilities**: Quản trị `TimeSlotConfig`; tính slot trống theo ngày; đặt lịch kèm khóa giao dịch `pg_advisory_xact_lock` và sinh `LookupToken`; tra cứu/hủy lịch bằng `(LookupToken, Phone)`; lễ tân xác nhận/từ chối/check-in (`Arrived`)/đánh dấu `NoShow`; worker tự động quét `NoShow` quá hạn; chuyển đổi lịch hẹn sang `RepairTicket`.
5. **Owned Entities**: `Appointment`, `TimeSlotConfig` (Bảng: `Appointments` với `xmin` concurrency, `TimeSlotConfigs`).
6. **Aggregate Roots**: `Appointment`, `TimeSlotConfig`.
7. **Commands**: `CreateAppointmentCommand`, `ConfirmAppointmentCommand`, `RejectAppointmentCommand`, `CancelAppointmentCommand`, `ArriveAppointmentCommand`, `MarkNoShowAppointmentCommand`, `CompleteAppointmentCommand`, `ConvertAppointmentToTicketCommand`; `CreateTimeSlotCommand`, `UpdateTimeSlotCommand`, `ToggleTimeSlotCommand`, `DeleteTimeSlotCommand`.
8. **Queries**: `GetAvailableSlotsQuery`, `GetTimeSlotsQuery`, `GetStaffAppointmentsQuery`, `GetMyAppointmentsQuery`, `GetAppointmentDetailQuery`, `LookupAppointmentQuery`.
9. **Domain Services**: `None`.
10. **Application Services**: `IOtpGenerator` / `OtpGenerator` *(theo Phương án A của `UNR-002`)*, `AppointmentMappingExtensions`, Event handler nhận `CustomerCreatedIntegrationEvent` để backfill `CustomerId` theo SĐT.
11. **Infrastructure Responsibilities**: `AppointmentRepository` (chứa `AcquireSlotLockAsync`, `AcquireConversionLockAsync`), `TimeSlotConfigRepository`, `AppointmentConfiguration`, `TimeSlotConfigConfiguration` (`HasData` 4 khung giờ), `AppointmentNoShowWorker` *(chuyển sang gọi Application Command/Service thay vì ghi thẳng `AppDbContext`)*.
12. **Public Contracts (`Appointments.Contracts`)**: `IAppointmentBookingContract` (kiểm tra `HasOpenWarrantyAppointmentAsync`, tạo lịch hẹn `WarrantyRevisit` cho `Warranty`, và cung cấp khung giờ trống cho `AIAdvisory`).
13. **Dependencies**: `Customers.Contracts`, `Tickets.Contracts` (kiểm tra `ParentTicket` và gọi `ITicketWorkflowContract.CreateTicketFromAppointmentAsync`), `Shared` (`IBusinessClock`, `IUnitOfWork`).
14. **Events Published**: `AppointmentCreatedIntegrationEvent`, `AppointmentConfirmedIntegrationEvent`, `AppointmentRejectedIntegrationEvent`, `AppointmentMarkedNoShowIntegrationEvent` (sau commit cho `Notifications`).
15. **Events Consumed**: `CustomerCreatedIntegrationEvent` (từ `Customers`).
16. **Explicitly Excluded Responsibilities**: Không sở hữu thực thể `RepairTicket` sau khi đã chuyển đổi xong, không quản lý điều khoản hay thời hạn bảo hành (`Warranty`).

---

### Module 14: `Warranty` *(Approved Merge: `Warranty` + `WarrantyPackage` – `DEC-04`)*
1. **Module Name**: `Warranty`
2. **Business Purpose**: Quản trị danh mục các gói bảo hành mẫu và quản lý toàn bộ vòng đời phiếu bảo hành cấp cho thiết bị sau sửa chữa, bao gồm yêu cầu bảo hành tái sửa (`WarrantyClaim`).
3. **Bounded Context**: Post-Repair Warranty & Claim Management Context.
4. **Core Responsibilities**: CRUD gói bảo hành (`WarrantyPackage`); phát hành `Warranty` (sinh mã `WR-yyyyMMdd-xxxx`) cho phiếu đã `DELIVERED`; tra cứu bảo hành công khai, theo khách hàng và cho nhân viên; xác thực điều kiện còn hạn bảo hành để tạo lịch hẹn `WarrantyRevisit`.
5. **Owned Entities**: `WarrantyPackage`, `Warranty` (Bảng: `WarrantyPackages`, `Warranties`). *(Giữ nguyên hành vi `Warranty.Void` theo `DEC-ISS-HOLD` / `ISS-017`).*
6. **Aggregate Roots**: `WarrantyPackage`, `Warranty`.
7. **Commands**: `CreateWarrantyPackageCommand`, `UpdateWarrantyPackageCommand`, `ToggleWarrantyPackageCommand`, `DeleteWarrantyPackageCommand`; `CreateWarrantyCommand`, `CreateWarrantyClaimCommand`.
8. **Queries**: `GetWarrantyPackagesQuery`, `GetWarrantyByTicketQuery`, `GetMyWarrantiesQuery`, `SearchWarrantyForStaffQuery`, `TrackWarrantyByCodeQuery`.
9. **Domain Services**: `None`.
10. **Application Services**: `IWarrantyCodeGenerator`.
11. **Infrastructure Responsibilities**: `WarrantyPackageRepository`, `WarrantyRepository`, `WarrantyCodeGenerator`, `WarrantyPackageConfiguration` (`HasData` 4 gói), `WarrantyConfiguration`.
12. **Public Contracts (`Warranty.Contracts`)**: `IWarrantyReadContract` (cung cấp danh sách gói bảo hành active và thông tin bảo hành của khách/mã bảo hành cho `AIAdvisory`).
13. **Dependencies**: `Tickets.Contracts` (kiểm tra phiếu gốc `DELIVERED`, quyền truy cập và xem đã có phiếu bảo hành con chưa), `Customers.Contracts`, `Appointments.Contracts` (`IAppointmentBookingContract`), `Shared` (`IUnitOfWork`).
14. **Events Published**: `None`.
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Không trực tiếp quản lý slot thời gian đặt lịch (`Appointments`), không quản lý quy trình sửa chữa của phiếu con sau khi tiếp nhận (`Tickets`).

---

### Module 15: `Reviews`
1. **Module Name**: `Reviews`
2. **Business Purpose**: Quản lý đánh giá chất lượng dịch vụ (1–5 sao và nhận xét) của khách hàng cho các phiếu sửa chữa đã hoàn tất bàn giao.
3. **Bounded Context**: Customer Feedback & Service Rating Context.
4. **Core Responsibilities**: Khách hàng gửi đánh giá duy nhất 1 lần cho phiếu `DELIVERED` thuộc sở hữu của mình; hiển thị danh sách đánh giá công khai (toàn cửa hàng hoặc lọc theo `ServiceId`); Admin ẩn/hiện đánh giá vi phạm (`IsVisible`); tính điểm trung bình cho từng dịch vụ.
5. **Owned Entities**: `Review` (Bảng: `Reviews`).
6. **Aggregate Roots**: `Review`.
7. **Commands**: `CreateReviewCommand`, `ToggleReviewVisibilityCommand`.
8. **Queries**: `GetReviewsQuery`, `GetServiceReviewsQuery`.
9. **Domain Services**: `None`.
10. **Application Services**: Cài đặt `ITicketReviewLookup` (cho `Tickets`) và `IServiceRatingLookup` (cho `Catalog`).
11. **Infrastructure Responsibilities**: `ReviewRepository`, `ReviewConfiguration`, *(phần tạo dữ liệu `Review` mẫu trong `ReviewSampleSeeder`)*.
12. **Public Contracts (`Reviews.Contracts`)**: Cài đặt 2 cổng đảo ngược `ITicketReviewLookup` và `IServiceRatingLookup` (không có module nào phụ thuộc ngược vào `Reviews`).
13. **Dependencies**: `Tickets.Contracts`, `Quotes.Contracts`, `Catalog.Contracts`, `Customers.Contracts`, `Shared`.
14. **Events Published**: `None`.
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Không sửa đổi thực thể `Service` (`Catalog`) hay `RepairTicket` (`Tickets`).

---

### Module 16: `SLA`
1. **Module Name**: `SLA`
2. **Business Purpose**: Quản lý chính sách cam kết thời gian xử lý (`SLAPolicy`) cho từng bước quy trình sửa chữa và giám sát/cảnh báo vi phạm tiến độ (`TicketSLA`).
3. **Bounded Context**: Service Level Agreement Monitoring Context.
4. **Core Responsibilities**: Cấu hình `DurationMinutes` theo `(StatusCode, DeviceType)`; tự động đóng/mở bản ghi `TicketSLA` ngay khi `RepairTicket` đổi trạng thái; chạy nền kiểm tra chuyển trạng thái `OnTrack` → `DueSoon` → `Overdue` và phát cảnh báo; cung cấp SLA Dashboard phân quyền theo vai trò và báo cáo tỷ lệ tuân thủ SLA.
5. **Owned Entities**: `SLAPolicy`, `TicketSLA` (Bảng: `SLAPolicies`, `TicketSLAs` — bảo toàn kiểu cột `integer` trên PostgreSQL theo `STR-06`).
6. **Aggregate Roots**: `SLAPolicy`, `TicketSLA`.
7. **Commands**: `CreateSlaPolicyCommand`, `UpdateSlaPolicyCommand`, *(cùng command nội bộ cho `SlaMonitoringWorker`)*.
8. **Queries**: `GetSlaPoliciesQuery`, `GetSlaSummaryQuery`, và **3 Queries chuẩn hóa lại từ `SlaDashboardController`**: `GetSlaTicketsQuery`, `GetMySlaTicketsQuery`, `GetSlaAnalyticsQuery` *(đưa luật lọc theo `ICurrentUserService` từ `Infrastructure` lên `Application` để xử lý `ARC-003` & `ARC-011`)*.
9. **Domain Services**: Quy tắc khớp chính sách ưu tiên `DeviceType` cụ thể trước fallback `DeviceType = null`.
10. **Application Services**: Event Handler đồng bộ trong cùng transaction xử lý `TicketCreatedDomainEvent` & `TicketStatusChangedDomainEvent` (thay thế hoàn toàn hook ẩn trong `AppDbContext.SaveChangesAsync` – `ARC-007`).
11. **Infrastructure Responsibilities**: `SlaPolicyRepository`, `SlaQueryService` (chỉ nhận tham số lọc tường minh, không đọc `ICurrentUserService`), `SLAPolicyConfiguration`, `TicketSLAConfiguration`, `SlaPolicySeeder`, `SlaMonitoringWorker`.
12. **Public Contracts (`SLA.Contracts`)**: `None` (không có module nào phụ thuộc vào `SLA`).
13. **Dependencies**: `Tickets.Contracts`, `Devices.Contracts`, `Customers.Contracts`, `Identity.Contracts`, `Shared`.
14. **Events Published**: `TicketSlaOverdueIntegrationEvent` (từ worker gửi sang `Notifications`).
15. **Events Consumed**: `TicketCreatedDomainEvent`, `TicketStatusChangedDomainEvent` (từ `Tickets`).
16. **Explicitly Excluded Responsibilities**: Không được can thiệp hay chặn việc chuyển trạng thái của `RepairTicket`; không đặt logic trong `AppDbContext` chung.

---

### Module 17: `Reports`
1. **Module Name**: `Reports`
2. **Business Purpose**: Tổng hợp chỉ số vận hành (KPI Dashboard), báo cáo doanh thu, năng suất kỹ thuật viên và phân tích lợi nhuận gộp cho cấp quản lý (`Admin`).
3. **Bounded Context**: Management Reporting & Financial Analytics Context.
4. **Core Responsibilities**: Tính doanh thu hôm nay/tuần/tháng; thống kê doanh thu theo ngày/tháng (tách bạch hóa đơn đã thu và chưa thu); thống kê số ca hoàn tất/đang sửa và thời gian xử lý trung bình của kỹ thuật viên; tính lợi nhuận gộp và biên lợi nhuận theo phiếu & phân bổ theo từng dịch vụ.
5. **Owned Entities**: `None` (0 bảng sở hữu).
6. **Aggregate Roots**: `None`.
7. **Commands**: `None`.
8. **Queries**: `GetDashboardSummaryQuery`, `GetRevenueReportQuery`, `GetTechnicianPerformanceQuery`, `GetProfitReportQuery`.
9. **Domain Services**: Công thức phân bổ chi phí linh kiện theo tỷ trọng doanh thu dịch vụ trên từng phiếu.
10. **Application Services**: `IReportsQueryService` (tổng hợp dữ liệu chỉ đọc).
11. **Infrastructure Responsibilities**: `ReportsQueryService` (sử dụng Read Contracts hoặc Read-Only Projections không tracking theo chiến lược sẽ chốt tại Checklist 5 – `UNR-007`).
12. **Public Contracts (`Reports.Contracts`)**: `None` (module lá chỉ đọc).
13. **Dependencies**: Read contracts của `Tickets`, `Billing`, `Quotes`, `Catalog`, `Inventory`, `Identity`, `Shared`.
14. **Events Published**: `None`.
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Tuyệt đối không thực hiện bất kỳ thao tác ghi (INSERT/UPDATE/DELETE) nào lên cơ sở dữ liệu; không theo dõi SLA (`SLA` phụ trách).

---

### Module 18: `AIAdvisory`
1. **Module Name**: `AIAdvisory`
2. **Business Purpose**: Cung cấp trợ lý chẩn đoán sơ bộ và tư vấn hội thoại đa tác tử (MAS) kết hợp dữ liệu thực của cửa hàng thông qua cơ chế hậu kiểm Zero-Trust.
3. **Bounded Context**: AI-Assisted Diagnostic & Customer Consultation Context.
4. **Core Responsibilities**: Tổng hợp ngữ cảnh an toàn (ẩn thông tin nhạy cảm, phân tách `GUEST` vs `CUSTOMER`); gọi sang dịch vụ FastAPI ngoài với giới hạn đồng thời (`SemaphoreSlim(2,2)`) và ngắt mạch (`AICircuitBreaker`); hậu kiểm toàn bộ ID/giá/tồn kho/từ ngữ cam kết trước khi trả về; tự động fallback về `aiAvailable = false` (`200 OK`) khi AI Service gián đoạn.
5. **Owned Entities**: `None` (Stateless — 0 bảng sở hữu).
6. **Aggregate Roots**: `None`.
7. **Commands**: `GetAIAdviceCommand`, `GetConsultationCommand` *(giữ nguyên tên theo hiện trạng để tránh thay đổi không cần thiết, dù bản chất không ghi DB)*.
8. **Queries**: `None`.
9. **Domain Services**: `AIPriceRangeValidator` (kiểm tra độ lệch khoảng giá `±50%` và bộ lọc Regex chống lộ giá/cam kết cứng).
10. **Application Services**: `IAIService`, `IAIConsultationService`.
11. **Infrastructure Responsibilities**: `AIServiceClient`, `AIConsultationClient` *(chuyển từ đọc trực tiếp `AppDbContext` sang đọc qua các Module Read Contracts)*, `AICircuitBreaker` *(giữ nguyên logic `HalfOpen` theo `DEC-ISS-HOLD` / `ISS-017`)*, `ServiceCatalogQueryService`.
12. **Public Contracts (`AIAdvisory.Contracts`)**: `None` (module lá ở biên tích hợp ngoài).
13. **Dependencies**: Read contracts của `Catalog`, `Inventory`, `Appointments`, `Warranty`, `Tickets`, `Customers`, `Shared`.
14. **Events Published**: `None`.
15. **Events Consumed**: `None`.
16. **Explicitly Excluded Responsibilities**: Không bao giờ tự động tạo lịch hẹn thật hay thay đổi dữ liệu nghiệp vụ trong PostgreSQL (mọi gợi ý đặt lịch đều chỉ là `BookingDraft` với `RequiresUserConfirmation = true`).

---

## 5. Kiểm tra Tính Nhất quán của Thiết kế Ranh giới (Self-Review Checklist 2)

- **Độ phủ thực thể**: 31/31 bảng PostgreSQL đang hoạt động + 1 thực thể tĩnh `InspectionTemplate` đã có đúng 1 module chủ quản duy nhất.
- **Độ phủ API & Use Cases**: Mọi Command, Query, Background Worker và Seeder từ `MODULE_CATALOG.md` đã được gán về đúng module, không bỏ sót bất kỳ tính năng nào.
- **Tính phi chu trình (DAG)**: Toàn bộ 18 modules xếp thành thứ tự topo chặt chẽ từ `1` đến `18`, triệt tiêu hoàn toàn 5 vòng lặp Domain và các vòng lặp Application/Infrastructure hiện hữu.
- **Tuân thủ Quyết định Đã duyệt**: Phản ánh chính xác `DEC-01` (`Content` vs `Catalog`), `DEC-02` (`Diagnostics` vs `Inspections`), `DEC-03` (`Identity` + `Users`, tách `OtpGenerator`), `DEC-04` (`Warranty` + `WarrantyPackage`), và bảo toàn các vùng đóng băng `ISS-007`, `ISS-012`, `ISS-017`.
- **Minh bạch các điểm chờ chốt**: 3 chi tiết đề xuất (`UNR-001a`, `UNR-001b`, `UNR-002`) đã được trình bày rõ ràng kèm bảng so sánh tại Mục 3.3 để người dùng phê duyệt trước khi sang Checklist 3.
