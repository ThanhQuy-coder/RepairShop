# MODULE DEPENDENCY RULES – REPAIRSHOP BACKEND

> **Bước thực hiện**: CHECKLIST 3 – Target Solution Architecture (Phần 2/2)  
> **Trạng thái**: Approved  
> **Tài liệu song hành**: [TARGET_SOLUTION_STRUCTURE.md](./TARGET_SOLUTION_STRUCTURE.md)  
> **Tài liệu đầu vào**:
> - [PHASE_1_DECISION_BASELINE.md](./PHASE_1_DECISION_BASELINE.md) (`STR-01`, `STR-03`, `STR-04`, `STR-05`, `DEC-05`..`DEC-08`)
> - [TARGET_MODULE_BOUNDARIES.md](./TARGET_MODULE_BOUNDARIES.md) (`Approved` – Đồ thị 18 Modules Acyclic DAG).

---

## 1. Bảy Quy tắc Phụ thuộc Cốt lõi (Core Dependency Laws)

Hệ thống quy tắc dưới đây kết hợp đồng thời **Clean Architecture theo chiều dọc** (giữa các tầng bên trong một module) và **Modular Monolith theo chiều ngang** (giữa 18 modules nghiệp vụ):

### 1.1. `Domain` được phép phụ thuộc vào đâu?
- **ĐƯỢC PHÉP**:
  - Chính namespace `RepairShop.Domain.Modules.<OwnModule>.*` của cùng module đó.
  - Shared Kernel tối giản tại `RepairShop.Domain.Common.*` (`BaseEntity`, `IDomainEvent`, `DeviceType`, `DomainException`) và các thư viện chuẩn của `.NET BCL` (`System.*`).
- **TUYỆT ĐỐI CẤM**:
  - Cấm tham chiếu `RepairShop.Domain.Modules.<OtherModule>.*` (cấm tuyệt đối navigation property hoặc lời gọi phương thức trực tiếp sang Entity/Enum/Service của module khác — xóa bỏ vĩnh viễn 5 chu trình vòng `ARC-004` và God Aggregate `ARC-006`).
  - Cấm tham chiếu `Backend.Application`, `Backend.Infrastructure`, `Backend.API`, `Backend.Shared` hoặc bất kỳ thư viện hạ tầng nào (EF Core, MediatR, FluentValidation, ASP.NET Core, JSON/HTTP libraries).

### 1.2. `Application` được phép phụ thuộc vào đâu?
- **ĐƯỢC PHÉP**:
  - `RepairShop.Domain.Modules.<OwnModule>.*` và `RepairShop.Domain.Common.*`.
  - Chính nội bộ `RepairShop.Application.Modules.<OwnModule>.*`.
  - Building Blocks tại `RepairShop.Application.Common.*` và `RepairShop.Shared.*` (`Roles`, `AuthorizationPolicies`).
  - **Duy nhất phần `Contracts` công khai** của các module cấp thấp hơn nằm trong danh sách cho phép của đồ thị DAG: `RepairShop.Application.Modules.<AllowedTargetModule>.Contracts.*`.
  - Các gói NuGet đã duyệt của tầng Application: `MediatR`, `FluentValidation`, `Microsoft.Extensions.Logging.Abstractions`.
- **TUYỆT ĐỐI CẤM**:
  - Cấm tham chiếu vào phần nội bộ của module khác (`Commands`, `Queries`, `Persistence`, `Validators`, `Services`, `Authorization`, `DTOs` ngoài `Contracts`) hoặc `Domain` của module khác!
  - Cấm tham chiếu `Backend.Infrastructure` hoặc `Backend.API`.

### 1.3. `Infrastructure` được phép phụ thuộc vào đâu?
- **ĐƯỢC PHÉP**:
  - Đối với `RepairShop.Infrastructure.Modules.<OwnModule>.*`:
    - `RepairShop.Domain.Modules.<OwnModule>.*` và `RepairShop.Domain.Common.*`.
    - `RepairShop.Application.Modules.<OwnModule>.*` (để triển khai `internal interface I*Repository` và `Contracts` của chính module mình).
    - `RepairShop.Application.Modules.<AllowedTargetModule>.Contracts.*` (chỉ khi một adapter hạ tầng như `AIConsultationClient` hoặc `ReportsQueryService` cần gọi Read Contract của module được phép).
    - Lõi hạ tầng dùng chung `RepairShop.Infrastructure.Persistence` (`AppDbContext`, `IDataSeeder`), `RepairShop.Infrastructure.Common.*`, `RepairShop.Application.Common.*`, `RepairShop.Shared.*`.
- **TUYỆT ĐỐI CẤM**:
  - Cấm `Infrastructure.Modules.<ModuleA>` tham chiếu `Domain.Modules.<ModuleB>`, `Application.Modules.<ModuleB>` (trừ `.Contracts` được phép) hay `Infrastructure.Modules.<ModuleB>`!
  - Cấm Repository/QueryService của Module A truy vấn trực tiếp hoặc gọi `.Include(...)` sang Entity thuộc quyền sở hữu của Module B (trừ cơ chế Read-Model được quy định tường minh tại Checklist 5).
  - Cấm tham chiếu `Backend.API`.

### 1.4. `API` được phép phụ thuộc vào đâu?
- **ĐƯỢC PHÉP**:
  - **Tại Controller của `<OwnModule>`**: Chỉ được tham chiếu `RepairShop.Application.Modules.<OwnModule>.*` (gửi Command/Query qua `IMediator`), `RepairShop.Application.Common.*` và `RepairShop.Shared.*` (`Roles`, `AuthorizationPolicies`, `ApiErrorResponse`).
  - **Duy nhất tại Composition Root (`Program.cs`)**: Được phép gọi `AddSharedInfrastructure(...)` và 18 phương thức `Add<Module>Module(...)` từ `RepairShop.Infrastructure.*` để lắp ráp DI container và chạy `ApplicationDbContextInitialiser`.
  - **Tại `Hubs/SignalRNotificationPusher.cs`**: Được phép triển khai `INotificationPusher` của `Notifications.Contracts`.
- **TUYỆT ĐỐI CẤM**:
  - Cấm Controllers gọi trực tiếp Repositories, `AppDbContext`, hay Query Services bỏ qua MediatR (chấm dứt ngoại lệ ở `SlaDashboardController` – `ARC-011`).
  - Cấm Controllers import `RepairShop.Infrastructure.*` (chấm dứt việc 21/26 Controllers `using RepairShop.Infrastructure.Identity` – `ARC-002`).
  - Cấm Controllers khởi tạo hoặc thay đổi trạng thái Domain Entities trực tiếp.

### 1.5. Module A được phép truy cập Module B đến mức nào?
- Module A **chỉ được phép nhìn thấy duy nhất** không gian tên `RepairShop.Application.Modules.<ModuleB>.Contracts` — và **chỉ khi** cặp `(Module A → Module B)` được liệt kê hợp lệ trong Bảng DAG Allowlist (Mục 3 bên dưới).
- Mọi thứ nằm ngoài thư mục `Contracts/` của Module B (bao gồm toàn bộ `Domain`, `Persistence/I*Repository`, `Commands`, `Queries`, `Validators`, `Mappers`, `Guards`, `Infrastructure`) đều là **Private Implementation Details** của Module B đối với Module A.

### 1.6. Quy tắc Thiết kế và Tham chiếu `Contracts` (`*.Contracts`)
Để ngăn `Contracts` trở thành "cửa sau" làm rò rỉ mô hình nội bộ, mọi kiểu đặt trong `RepairShop.Application.Modules.<Module>.Contracts` phải tuân thủ 5 điều luật:
1. **Chỉ chứa**:
   - Giao diện dịch vụ liên module (`I<Module>LookupContract`, `I<Module>WorkflowContract`, `I<Module>StockContract`...).
   - Cổng đảo ngược (**Inverted Ports**: ví dụ `ITicketInspectionGate`, `ITicketInvoiceLookup`, `ITicketReviewLookup`, `IDeviceActiveTicketLookup`, `IServiceRatingLookup`).
   - DTO bất biến (`public sealed record *Dto`) dùng riêng cho đầu vào/đầu ra của Contract.
   - Sự kiện tích hợp nội bộ (`public sealed record *IntegrationEvent : IIntegrationEvent`).
   - Hằng số/Enum công khai nếu thực sự là phần của giao thức liên module.
2. **TUYỆT ĐỐI CẤM xuất hiện trong `Contracts`**:
   - **Cấm** trả về hoặc nhận vào **Domain Entity** (ví dụ cấm trả `RepairTicket`, `Customer`, `Part`, `Quote` qua Contract!).
   - **Cấm** trả về `IQueryable<T>` hoặc `DbSet<T>`.
   - **Cấm** chứa bất kỳ logic xử lý nghiệp vụ hay phụ thuộc vào `Infrastructure`.
   - `Contracts` của Module B không được phép tham chiếu `Contracts` của module tầng cao hơn.

### 1.7. `Shared` (và `Common`) có được phép tham chiếu Module nghiệp vụ không?
- **TUYỆT ĐỐI KHÔNG (`FORBIDDEN`)**.
- Cả `Backend.Shared`, `RepairShop.Domain.Common`, `RepairShop.Application.Common` và `RepairShop.Infrastructure.Common` phải có **0 tham chiếu** tới bất kỳ `Modules.<AnyModule>` nào. Dòng phụ thuộc luôn chỉ đi một chiều từ `Modules/*` → `Common/Shared`.

---

## 2. Bảng Ma trận Allowed / Forbidden Dependencies

### 2.1. Ma trận Phụ thuộc Giữa Các Thành phần (Layer & Module Visibility Matrix)

Ký hiệu:
- `ALLOW`: Được phép tham chiếu trực tiếp.
- `DAG-ONLY`: Chỉ được phép nếu cặp `(SourceModule → TargetModule)` nằm trong bảng DAG Allowlist (Mục 3).
- `COMP-ROOT`: Chỉ cho phép duy nhất trong `Program.cs` (Composition Root), cấm trong Controllers/Middleware.
- `FORBID`: Cấm tuyệt đối (kiểm tra tự động bằng trình biên dịch C# và Architecture Tests).

| Nguồn (Caller) \ Đích (Callee) | `Shared` & `*.Common` | `ModuleA.Domain` | `ModuleA.App (Internal)` | `ModuleA.App.Contracts` | `ModuleA.Infra` | `ModuleB.Domain` | `ModuleB.App (Internal)` | `ModuleB.App.Contracts` | `ModuleB.Infra` |
|---|---|---|---|---|---|---|---|---|---|
| **`Shared` & `*.Common`** | `ALLOW` *(cùng/dưới tầng)* | `FORBID` | `FORBID` | `FORBID` | `FORBID` | `FORBID` | `FORBID` | `FORBID` | `FORBID` |
| **`ModuleA.Domain`** | `ALLOW` *(chỉ `Domain.Common`)* | `ALLOW` | `FORBID` | `FORBID` | `FORBID` | **`FORBID`** | **`FORBID`** | **`FORBID`** | **`FORBID`** |
| **`ModuleA.App.Contracts`** | `ALLOW` *(Shared/App.Common)* | `FORBID` *(cấm lộ Entity)* | `FORBID` | `ALLOW` | `FORBID` | **`FORBID`** | **`FORBID`** | **`FORBID`** *(giữ độc lập)* | **`FORBID`** |
| **`ModuleA.App (Internal)`** | `ALLOW` | `ALLOW` | `ALLOW` | `ALLOW` | `FORBID` | **`FORBID`** | **`FORBID`** | **`DAG-ONLY`** | **`FORBID`** |
| **`ModuleA.Infra`** | `ALLOW` | `ALLOW` | `ALLOW` | `ALLOW` | `ALLOW` | **`FORBID`** | **`FORBID`** | **`DAG-ONLY`** | **`FORBID`** |
| **`API.Controllers.<ModuleA>`** | `ALLOW` | **`FORBID`** | `ALLOW` *(chỉ gửi Request/DTO)* | `ALLOW` | **`FORBID`** | **`FORBID`** | **`FORBID`** | **`FORBID`** *(nếu tách theo PA.A)* | **`FORBID`** |
| **`API.Program.cs`** | `ALLOW` | `FORBID` | `ALLOW` | `ALLOW` | **`COMP-ROOT`** | `FORBID` | `ALLOW` | `ALLOW` | **`COMP-ROOT`** |

### 2.2. Quy tắc Khóa Hiển thị bằng C# Access Modifiers (`public` vs `internal`)

| Loại Thành phần | Access Modifier Bắt buộc | Lý do Kỹ thuật |
|---|---|---|
| Domain Entities, Domain Enums, Domain Services | `public` (bên trong `Backend.Domain`) | Cần cho EF Core reflection/mapping ở `Infrastructure` và dùng trong `Application` của cùng module; bị khóa chéo module bằng Architecture Tests. |
| Module `Contracts` Interfaces, Contract DTOs, Integration Events | `public` | Bề mặt giao tiếp hợp lệ giữa các modules. |
| MediatR `*Command`, `*Query` và API Response `*Response` | `public` | Cho phép `Backend.API` Controllers khởi tạo request gửi vào `IMediator` và serialize JSON trả về client. |
| `*CommandHandler`, `*QueryHandler`, `*EventHandler`, `*Validator`, `*Mapper`, `*AccessGuard` | **`internal sealed`** | Ẩn hoàn toàn khỏi `Backend.API` và khuyến khích tính đóng gói; MediatR & FluentValidation vẫn quét và thực thi bình thường. |
| Module Persistence Interfaces (`I*Repository`, `I*CodeGenerator`) | **`internal`** *(kèm `InternalsVisibleTo("Backend.Infrastructure")`)* | `Backend.API` không thể nhìn thấy bất kỳ Repository interface nào! |
| Repository Implementations, EF Configurations, Contract Implementations (`*ContractService`), Workers | **`internal sealed`** | Không một class nào ngoài `Backend.Infrastructure` (kể cả `Program.cs`) có thể khởi tạo hay ép kiểu trực tiếp; chỉ có `Add<Module>Module()` bên trong assembly mới đăng ký được chúng. |
| `<Module>Module` (`Add<Module>Module` DI extension) | `public static` | Điểm tiếp xúc duy nhất để `Program.cs` đăng ký module. |

---

## 3. Bảng Danh mục Hợp đồng Cho phép Giữa 18 Modules (Strict DAG Allowlist)

Mọi kiểm thử kiến trúc ở Phase 2 sẽ đối chiếu trực tiếp với bảng dưới đây. Một module ở cột **Module Nguồn** chỉ được phép có câu lệnh `using RepairShop.Application.Modules.<X>.Contracts` với các `<X>` nằm trong cột **Được phép Phụ thuộc vào `*.Contracts` của**:

| Thứ tự Topo | Module Nguồn | Tier | Được phép Phụ thuộc vào `*.Contracts` của (Allowlist) | Vai trò Inverted Ports Triển khai (nếu có) |
|---|---|---|---|---|
| **1** | `Identity` | Tier 0 | *(Không phụ thuộc module nghiệp vụ nào)* | — |
| **2** | `Content` | Tier 0 | *(Không phụ thuộc module nghiệp vụ nào)* | — |
| **3** | `Catalog` | Tier 0 | *(Không phụ thuộc module nghiệp vụ nào)* | Định nghĩa port `IServiceRatingLookup` |
| **4** | `Diagnostics` | Tier 0 | *(Không phụ thuộc module nghiệp vụ nào)* | — |
| **5** | `Inventory` | Tier 1 | `Identity` | — |
| **6** | `Notifications` | Tier 1 | `Identity` | — |
| **7** | `Customers` | Tier 1 | `Identity` | Lắng nghe `UserRegisteredIntegrationEvent` (`Identity`) |
| **8** | `Devices` | Tier 1 | `Customers` | Định nghĩa port `IDeviceActiveTicketLookup` |
| **9** | `Tickets` | Tier 2 | `Identity`, `Catalog`, `Diagnostics`, `Inventory`, `Customers`, `Devices` *(+ `Notifications` tạm thời trước khi chuyển hẳn sang Event)* | Triển khai `IDeviceActiveTicketLookup` (`Devices`); Định nghĩa 3 ports: `ITicketInspectionGate`, `ITicketInvoiceLookup`, `ITicketReviewLookup` |
| **10** | `Inspections` | Tier 3 | `Tickets` | Triển khai `ITicketInspectionGate` (`Tickets`) |
| **11** | `Quotes` | Tier 3 | `Catalog`, `Inventory`, `Customers`, `Tickets` *(+ `Notifications` tạm thời)* | — |
| **12** | `Billing` | Tier 3 | `Tickets`, `Quotes` | Triển khai `ITicketInvoiceLookup` (`Tickets`) |
| **13** | `Appointments` | Tier 3 | `Customers`, `Tickets` *(+ `Notifications` tạm thời)* | Lắng nghe `CustomerCreatedIntegrationEvent` (`Customers`) |
| **14** | `Warranty` | Tier 3 | `Customers`, `Tickets`, `Appointments` | — |
| **15** | `Reviews` | Tier 3 | `Catalog`, `Customers`, `Tickets`, `Quotes` | Triển khai `ITicketReviewLookup` (`Tickets`) và `IServiceRatingLookup` (`Catalog`) |
| **16** | `SLA` | Tier 3 | `Identity`, `Customers`, `Devices`, `Tickets` *(+ `Notifications` tạm thời)* | Lắng nghe `TicketCreated` & `TicketStatusChanged` |
| **17** | `Reports` | Tier 4 | `Identity`, `Catalog`, `Inventory`, `Tickets`, `Quotes`, `Billing` | — |
| **18** | `AIAdvisory` | Tier 4 | `Catalog`, `Inventory`, `Customers`, `Tickets`, `Appointments`, `Warranty` | — |

---

## 4. Sơ đồ Đường Phụ thuộc Hợp lệ vs Bị Cấm & Ví dụ Minh họa tại RepairShop

```mermaid
flowchart LR
    subgraph ModBilling["Module Billing (Tier 3)"]
        BCmd["CreateInvoiceCommandHandler\n(internal sealed)"]
        BImpl["TicketInvoiceLookupService\n(internal sealed : ITicketInvoiceLookup)"]
        BDom["Invoice Aggregate\n(Domain.Modules.Billing)"]
        BRepo["InvoiceRepository\n(Infra.Modules.Billing)"]
    end

    subgraph ModTickets["Module Tickets (Tier 2)"]
        TContract["Tickets.Contracts\n- ITicketLookupContract\n- ITicketInvoiceLookup (Port)"]
        TDlv["DeliverTicketCommandHandler\n(internal sealed)"]
        TDom["RepairTicket Aggregate\n(Domain.Modules.Tickets)"]
        TRepo["RepairTicketRepository\n(Infra.Modules.Tickets)"]
    end

    BCmd -->|"ALLOWED: Calls Contract"| TContract
    BImpl -.->|"ALLOWED: Implements Port"| TContract
    BCmd -->|"ALLOWED: Intra-module"| BDom
    BRepo -->|"ALLOWED: Intra-module"| BDom
    TDlv -->|"ALLOWED: Uses own Port"| TContract
    TDlv -->|"ALLOWED: Intra-module"| TDom

    BCmd x--x|"FORBIDDEN: Direct Entity/Repo access"| TDom
    BCmd x--x|"FORBIDDEN: TrackNewInvoice()"| TRepo
    TDom x--x|"FORBIDDEN: new Invoice() internal"| BDom
```

### Ví dụ Cụ thể Gắn với RepairShop: Gỡ Phụ thuộc Sai Quy tắc ở `Billing` ↔ `Tickets`

- **Hiện tại (Vi phạm Dependency Rules)**:
  - `RepairTicket.CreateInvoice(...)` trong `Domain.Modules.Tickets` gọi trực tiếp `internal Invoice(...)` trong `Domain.Modules.Billing` (phụ thuộc ngược từ Tier 2 lên Tier 3 ở tầng Domain!).
  - `CreateInvoiceCommandHandler` trong `Billing` inject `IRepairTicketRepository` của `Tickets`, đọc `ticket.Quotes` của `Quotes` và gọi `_ticketRepository.TrackNewInvoice(invoice)`!
- **Thiết kế Mục tiêu (Tuân thủ 100% Dependency Rules)**:
  1. `CreateInvoiceCommandHandler` (`Billing`) gọi `ITicketLookupContract.GetTicketForInvoicingAsync(ticketId)` (`Tickets.Contracts`) → xác nhận `Status == READY_FOR_PICKUP`, và gọi `IQuoteLookupContract.GetApprovedQuoteSummaryAsync(ticketId)` (`Quotes.Contracts`) → lấy `(QuoteId, TotalAmount)`.
  2. `CreateInvoiceCommandHandler` tự gọi `Invoice.Create(ticketId, quoteSummary.QuoteId, quoteSummary.TotalAmount, paymentMethod, userId)` trong `Billing.Domain` và lưu qua `IInvoiceRepository` của chính `Billing`!
  3. Ngược lại, khi `DeliverTicketCommandHandler` (`Tickets`) cần kiểm tra hóa đơn đã thanh toán chưa trước khi bàn giao máy, nó gọi `ITicketInvoiceLookup.GetByTicketIdAsync(ticketId)` (khai báo ngay trong `Tickets.Contracts`, do `Billing` đăng ký DI triển khai). `Tickets` hoàn toàn không có bất kỳ dòng `using` nào trỏ sang `Billing`!
