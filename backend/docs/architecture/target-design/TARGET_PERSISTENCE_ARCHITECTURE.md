# TARGET PERSISTENCE ARCHITECTURE – REPAIRSHOP BACKEND

> **Bước thực hiện**: CHECKLIST 5 – Database & Persistence Architecture  
> **Trạng thái**: Approved (Đã phê duyệt Phương án A cho cả `UNR-004` → `DEC-12` và `UNR-007` → `DEC-13`)  
> **Tài liệu đầu vào**:
> - [PHASE_1_DECISION_BASELINE.md](./PHASE_1_DECISION_BASELINE.md) (`Approved` – gồm `STR-01`..`STR-10`, `DEC-01`..`DEC-11`)
> - [CURRENT_ARCHITECTURE_ASSESSMENT.md](./CURRENT_ARCHITECTURE_ASSESSMENT.md) (`Approved` – giải quyết `ARC-004`, `ARC-007`, `ARC-009`, `ARC-010`)
> - [TARGET_MODULE_BOUNDARIES.md](./TARGET_MODULE_BOUNDARIES.md) (`Approved` – Ma trận sở hữu 31 bảng)
> - [MODULE_DEPENDENCY_RULES.md](./MODULE_DEPENDENCY_RULES.md) & [INTER_MODULE_COMMUNICATION.md](./INTER_MODULE_COMMUNICATION.md) (`Approved`)
> - [DATABASE_MAP.md](../discovery/DATABASE_MAP.md), [TECHNICAL_CONSTRAINTS.md](../discovery/TECHNICAL_CONSTRAINTS.md).

---

## 1. Chiến lược Tổ chức PostgreSQL & `DbContext` (`UNR-004` – Architecture Proposal)

### 1.1. Ràng buộc Nền tảng từ Discovery & Quyết định Đã Chốt
- **Một cơ sở dữ liệu PostgreSQL duy nhất (`STR-06`, Mục 4.3)**: Không tách database vật lý theo module, không đổi tên bảng/cột, giữ nguyên schema `public` và bảo toàn trọn vẹn chuỗi **32 EF Core migrations** cùng `AppDbContextModelSnapshot.cs` hiện hữu.
- **Tái cấu trúc từng phần (`DEC-05`, `DEC-09`)**: Hệ thống giữ 5 project `.csproj` và di chuyển từng module một; chiến lược `DbContext` phải cho phép các module đã refactor và các module chưa refactor cùng tham gia một giao dịch ACID (`IUnitOfWork` với `NpgsqlRetryingExecutionStrategy`) mà không gây xung đột kết nối.

### 1.2. Bảng So sánh Chiến lược `DbContext` (`UNR-004`)

| Tiêu chí | Phương án A (Khuyến nghị): **Một `AppDbContext` Vật lý Nội bộ + Cô lập qua Giao diện Hẹp theo Module (`I<Module>DbContext`)** | Phương án B: **Tách 16 Lớp `ModuleDbContext` Vật lý Riêng biệt** |
|---|---|---|
| **Cơ chế hoạt động** | Giữ 1 lớp `internal sealed class AppDbContext : DbContext` ở lõi `Backend.Infrastructure/Persistence/`. Mỗi module có bảng dữ liệu định nghĩa 1 `internal interface I<Module>DbContext` chỉ phơi bày đúng các `DbSet<T>` thuộc quyền sở hữu của module đó. DI đăng ký `I<Module>DbContext` trỏ về cùng instance `Scoped` của `AppDbContext`. | Tạo `TicketsDbContext`, `QuotesDbContext`, `InventoryDbContext`... (16 `DbContext` riêng cho 16 modules có bảng) cùng kết nối tới schema `public`. |
| **Bảo toàn 32 Migrations & Snapshot (`STR-06`)** | **100% Tương thích tức thì**: Không phải đập bỏ hay chia cắt `AppDbContextModelSnapshot.cs` và bảng `__EFMigrationsHistory`. | **Rủi ro đứt gãy rất cao**: Phải tách 1 snapshot thành 16 snapshots độc lập; dễ lệch với `__EFMigrationsHistory` đang có và dễ sinh lệnh xóa nhầm FK xuyên bảng. |
| **Giao dịch Đa Module (`IUnitOfWork` + Npgsql Retry)** | **Tự nhiên & Nguyên tử 100%**: Cả `ITicketsDbContext` và `IInventoryDbContext` dùng chung 1 `DbConnection` và 1 `DbTransaction` bên trong `AppDbContext`, tương thích hoàn hảo với `CreateExecutionStrategy()`. | **Phức tạp**: Phải tự điều phối chia sẻ `DbConnection` và gọi `Database.UseTransactionAsync(tx)` thủ công qua nhiều `DbContext` bên trong lambda retry của Npgsql. |
| **Khả năng Cô lập Dữ liệu giữa các Modules** | **Chặt chẽ ở Compile-Time + Architecture Tests**: `Billing` chỉ inject `IBillingDbContext` (chỉ thấy `DbSet<Invoice>`); Architecture Test cấm mọi class trong `Infrastructure/Modules/*` tham chiếu trực tiếp `AppDbContext` hoặc `I<OtherModule>DbContext`! | Chặt chẽ ở mức lớp `DbContext`, nhưng phải cấu hình lặp lại shadow/read-only entities nếu còn giữ FK vật lý trên cùng schema `public`. |
| **Di chuyển Từng bước (`DEC-05`)** | **Rất êm**: Tách xong `IContentDbContext` và `IBillingDbContext` ngay lập tức mà 14 modules còn lại chưa cần đụng tới. | Đòi hỏi cắt rời model khỏi `AppDbContext` ngay khi tạo `ModuleDbContext` mới, vướng ngay vào mạng lưới FK xuyên bảng hiện hữu. |

> **Đề xuất (`UNR-004` – Chờ xác nhận)**: Chọn **Phương án A (Single Internal `AppDbContext` + Per-Module `I<Module>DbContext` Facades + Architecture Tests)**.

```mermaid
flowchart TB
    subgraph ModTickets["Infrastructure/Modules/Tickets"]
        TRepo["RepairTicketRepository\n(internal sealed)"] --> ITDb["ITicketsDbContext\n(5 DbSets only)"]
    end

    subgraph ModInventory["Infrastructure/Modules/Inventory"]
        IRepo["InventoryRepository\n(internal sealed)"] --> IIDb["IInventoryDbContext\n(3 DbSets only)"]
    end

    subgraph ModBilling["Infrastructure/Modules/Billing"]
        BRepo["InvoiceRepository\n(internal sealed)"] --> IBDb["IBillingDbContext\n(1 DbSet: Invoices)"]
    end

    subgraph ModReports["Infrastructure/Modules/Reports"]
        RQS["ReportsQueryService\n(Read-Only Adapter)"] --> IRO["IReadOnlyDbContext\n(NoTracking IQueryable<T>, 0 Write APIs)"]
    end

    subgraph SharedCore["Infrastructure/Persistence (Shared Core)"]
        AppDb["internal sealed AppDbContext\n- Unified EF Model (31 Tables)\n- Pre-Commit Domain Event Dispatch\n- Post-Commit Event Buffer Flush"]
        UoW["UnitOfWork\n(NpgsqlRetryingExecutionStrategy)"]
    end

    ITDb -.->|"Resolved to same Scoped instance"| AppDb
    IIDb -.->|"Resolved to same Scoped instance"| AppDb
    IBDb -.->|"Resolved to same Scoped instance"| AppDb
    IRO -.->|"AsNoTracking wrapper"| AppDb
    UoW --> AppDb
```

---

## 2. Quyền Sở hữu Bảng Dữ liệu & Hạn chế Truy cập (Entity Ownership & Access Restrictions)

### 2.1. Quy tắc Sắt về Quyền Sở hữu Bảng (Single-Owner Law)
1. Mỗi bảng trong **31 bảng PostgreSQL active** thuộc quyền sở hữu của **đúng 1 Module duy nhất** (khớp 100% với Bảng Mục 2 của [TARGET_MODULE_BOUNDARIES.md](./TARGET_MODULE_BOUNDARIES.md)).
2. **Chỉ Module sở hữu mới được phép GHI (`Add`, `Update`, `Remove`, `ExecuteUpdateAsync`, `ExecuteDeleteAsync`)** lên bảng của mình thông qua `I<OwnModule>DbContext`.
3. **Loại bỏ hoàn toàn tracking hộ xuyên module (`ARC-010`)**:
   - Xóa `TrackNewInvoice`, `TrackNewWarranty`, `TrackNewReview` khỏi `IRepairTicketRepository` / `RepairTicketRepository`.
   - `InvoiceRepository` (`Billing`), `WarrantyRepository` (`Warranty`), `ReviewRepository` (`Reviews`) tự `AddAsync` và `SaveChangesAsync` thực thể của chính mình thông qua `IBillingDbContext`, `IWarrantyDbContext`, `IReviewsDbContext`.

### 2.2. Bảng Phân giao Giao diện `I<Module>DbContext` cho 16 Modules Có Bảng Dữ liệu

*(Hai module `17. Reports` và `18. AIAdvisory` không sở hữu bảng nào nên **không có** `I<Module>DbContext` ghi dữ liệu).*

| Module | Giao diện Persistence Hẹp (`internal`) | Các `DbSet<T>` Duy nhất Được Phơi bày |
|---|---|---|
| `1. Identity` | `IIdentityDbContext` | `Roles`, `Users`, `RefreshTokens` |
| `2. Content` | `IContentDbContext` | `Articles` |
| `3. Catalog` | `ICatalogDbContext` | `Services` |
| `4. Diagnostics` | `IDiagnosticsDbContext` | `DiagnosisSymptoms` |
| `5. Inventory` | `IInventoryDbContext` | `Parts`, `Inventories`, `InventoryTransactions` |
| `6. Notifications` | `INotificationsDbContext` | `Notifications` |
| `7. Customers` | `ICustomersDbContext` | `Customers` |
| `8. Devices` | `IDevicesDbContext` | `Brands`, `DeviceModels`, `Devices` (`DEC-06`) |
| `9. Tickets` | `ITicketsDbContext` | `RepairStatuses`, `RepairTickets`, `RepairTicketStatusHistories`, `TicketImages`, `TicketParts` |
| `10. Inspections` | `IInspectionsDbContext` | `InspectionResults`, `InspectionItemResults` |
| `11. Quotes` | `IQuotesDbContext` | `Quotes`, `QuoteItems` |
| `12. Billing` | `IBillingDbContext` | `Invoices` |
| `13. Appointments` | `IAppointmentsDbContext` | `TimeSlotConfigs`, `Appointments` *(kèm helper gọi `pg_advisory_xact_lock`)* |
| `14. Warranty` | `IWarrantyDbContext` | `WarrantyPackages`, `Warranties` |
| `15. Reviews` | `IReviewsDbContext` | `Reviews` |
| `16. SLA` | `ISlaDbContext` | `SLAPolicies`, `TicketSLAs` |

---

## 3. Tổ chức Schema, EF Core Configurations & Quản lý Migrations

### 3.1. Schema Organization (Bảo toàn 100% Schema Hiện hữu)
- Giữ nguyên toàn bộ 31 bảng trong schema mặc định `public` của PostgreSQL (`STR-06`).
- Không đổi tên bảng, tên cột, tên index/unique constraint hay kiểu dữ liệu (bao gồm giữ nguyên kiểu `integer` trên `SLAPolicies.DeviceType` và `TicketSLAs.Status`, giữ nguyên `xmin` trên `Appointments`).

### 3.2. Phân bổ EF Core Configurations theo Module
- Di chuyển từng file `IEntityTypeConfiguration<T>` từ thư mục phẳng `Persistence/Configurations/` về đúng `Backend.Infrastructure/Modules/<Module>/Persistence/Configurations/` (riêng `InspectionConfiguration.cs` tách gọn giữ `InspectionResultConfiguration` và `InspectionItemResultConfiguration` trong `Modules/Inspections/`).
- `AppDbContext.OnModelCreating` giữ nguyên `modelBuilder.UsePropertyAccessMode(PropertyAccessMode.Field)` và `modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly)` — tự động nạp đủ cấu hình của cả 16 modules mà không cần sửa đổi thủ công.

### 3.3. Migration Ownership & Cổng Kiểm chứng "Zero-Schema-Diff"
- Thư mục `Backend.Infrastructure/Persistence/Migrations/` (gồm 32 migrations lịch sử + `AppDbContextModelSnapshot.cs`) thuộc quyền quản lý của **Shared Persistence Core**.
- **Quy tắc Kiểm chứng Bắt buộc ở Phase 2 (Zero-Schema-Diff Gate)**:
  > Sau bất kỳ bước refactoring nào thay đổi Domain Entity (gỡ navigation property) hoặc di chuyển/cập nhật `IEntityTypeConfiguration<T>`, bắt buộc chạy kiểm tra thử:  
  > `dotnet ef migrations add TempVerifyNoSchemaChange --no-build -p backend/Backend.Infrastructure -s backend/Backend.API`  
  > File migration sinh ra **PHẢI có thân hàm `Up()` và `Down()` rỗng hoàn toàn** (chứng minh 0% thay đổi vật lý đối với PostgreSQL), sau đó xóa ngay file kiểm tra tạm bằng `dotnet ef migrations remove --force`.

---

## 4. Xử lý Quan hệ Xuyên Module (Gỡ Navigation C# nhưng Bảo toàn FK Vật lý PostgreSQL)

Đây là kỹ thuật trọng tâm để giải quyết đồng thời hai yêu cầu tưởng như đối lập: **xóa bỏ 5 chu trình vòng trong `Backend.Domain` (`ARC-004`)** nhưng **không làm thay đổi bất kỳ `FOREIGN KEY` hay `DeleteBehavior` nào trong PostgreSQL (`STR-06`)**.

### 4.1. Nguyên tắc Tách Quan hệ Nội bộ vs Quan hệ Xuyên Module
1. **Quan hệ Nội bộ Cùng Module (Intra-Module)**:
   - Được phép giữ đầy đủ C# Navigation Properties và backing fields `private readonly List<Child> _items = new()` (ví dụ: `RepairTicket` → `TicketImages` / `TicketParts` / `StatusHistories`; `Quote` → `QuoteItems`; `Inventory` → `InventoryTransactions`; `InspectionResult` → `InspectionItemResults`; `DeviceModel` → `Brand`).
2. **Quan hệ Xuyên Module (Cross-Module)**:
   - **Tại tầng `Domain`**: Xóa toàn bộ object/collection navigation properties trỏ sang module khác (`RepairTicket.Customer`, `Customer.RepairTickets`, `RepairTicket.Device`, `Device.RepairTickets`, `RepairTicket.Quotes`, `Quote.RepairTicket`, `RepairTicket.Invoice`, `RepairTicket.Warranty`, `RepairTicket.Review`, `Customer.User`, `User.Customer`, `TicketPart.Part`, `QuoteItem.Service`, `QuoteItem.Part`...). **Chỉ giữ lại thuộc tính khóa ngoại định danh kiểu vô hướng (`Guid` / `Guid?`)** như `CustomerId`, `DeviceId`, `RepairTicketId`, `PartId`, `ServiceId`, `UserId`!
   - **Tại tầng `Infrastructure/Persistence/`**: Để EF Core không hiểu nhầm việc xóa C# property là lệnh `DropForeignKey` trên DB, toàn bộ các ràng buộc khóa ngoại vật lý xuyên module hiện hữu được khai báo tập trung bằng **Navigationless Foreign Key API** của EF Core tại một file duy nhất `Backend.Infrastructure/Persistence/CrossModuleForeignKeyConfiguration.cs`:

```csharp
// Minh họa kỹ thuật Navigationless FK trong Shared Persistence Core:
// Domain.Tickets.RepairTicket KHÔNG CÒN thuộc tính Customer hay Device,
// nhưng PostgreSQL FK + Index + DeleteBehavior vẫn khớp 100% với AppDbContextModelSnapshot!
modelBuilder.Entity<RepairTicket>(b =>
{
    b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
    b.HasOne<Device>().WithMany().HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Restrict);
    b.HasOne<User>().WithMany().HasForeignKey(x => x.ReceptionistId).OnDelete(DeleteBehavior.Restrict);
    b.HasOne<User>().WithMany().HasForeignKey(x => x.TechnicianId).OnDelete(DeleteBehavior.Restrict);
});
```

- **Quy tắc cho tính năng mới trong tương lai**:
  - Giữ nguyên các `DeleteBehavior.Cascade` hiện hữu trên DB để không thay đổi schema (`STR-06`) — thực tế hệ thống chỉ dùng Soft Delete (`DeletedAt`) chứ không bao giờ gọi `Remove(repairTicket)` vật lý.
  - Mọi quan hệ xuyên module mới phát sinh sau này bắt buộc dùng `DeleteBehavior.Restrict` (hoặc scalar `Guid` như `InspectionResult.TicketId`), tuyệt đối không thêm `Cascade` mới xuyên module.

```mermaid
erDiagram
    Identity_Users ||..o| Customers_Customers : "UserId (DB FK SetNull | No C# Nav)"
    Customers_Customers ||..o{ Devices_Devices : "CustomerId (DB FK | No C# Nav)"
    Devices_Brands ||--o{ Devices_DeviceModels : "Intra-Module Nav"
    Devices_DeviceModels ||--o{ Devices_Devices : "Intra-Module Nav"
    Customers_Customers ||..o{ Tickets_RepairTickets : "CustomerId (DB FK | Scalar Guid in Domain)"
    Devices_Devices ||..o{ Tickets_RepairTickets : "DeviceId (DB FK | Scalar Guid in Domain)"
    Tickets_RepairTickets ||--o{ Tickets_StatusHistories : "Intra-Module Aggregate Child"
    Tickets_RepairTickets ||--o{ Tickets_TicketImages : "Intra-Module Aggregate Child"
    Tickets_RepairTickets ||--o{ Tickets_TicketParts : "Intra-Module Aggregate Child"
    Tickets_RepairTickets ||..o{ Quotes_Quotes : "RepairTicketId (DB FK | Scalar Guid)"
    Tickets_RepairTickets ||..o| Billing_Invoices : "RepairTicketId (DB FK | Scalar Guid)"
    Tickets_RepairTickets ||..o| Warranty_Warranties : "RepairTicketId (DB FK | Scalar Guid)"
    Tickets_RepairTickets ||..o| Reviews_Reviews : "RepairTicketId (DB FK | Scalar Guid)"
    Tickets_RepairTickets ||..o{ SLA_TicketSLAs : "RepairTicketId (DB FK | Scalar Guid)"
    Tickets_RepairTickets -.-> Inspections_Results : "TicketId (Logical Guid Only)"
```

---

## 5. Ranh giới Transaction, Đồng bộ Event & Kiểm soát Đồng thời (Concurrency)

### 5.1. Quy chuẩn Transaction & Tích hợp Two-Phase Event Dispatch (`DEC-11`)
1. **Gỡ bỏ hoàn toàn `SynchronizeTicketSlaLifecycleAsync` khỏi `AppDbContext.SaveChangesAsync()` (`ARC-007`)**:
   - Thay bằng vòng lặp thu thập `BaseEntity.DomainEvents` chuẩn: trước khi gọi `base.SaveChangesAsync(ct)`, `AppDbContext` lấy toàn bộ `IDomainEvent` từ `ChangeTracker`, xóa danh sách trên entity và publish đồng bộ qua `IPublisher`.
   - `Tickets` chuyển `TicketCreatedDomainEvent` / `TicketStatusChangedDomainEvent` thành Pre-Commit Integration Event để `SLA` tạo/đóng `TicketSLA` ngay trong cùng lần lưu / cùng transaction!
2. **Quy tắc dùng `IUnitOfWork` nhất quán (`ARC-011`)**:
   - **Thao tác ghi trên 1 Aggregate duy nhất** (ví dụ `CreateBrand`, `MarkInvoicePaid`, `SaveInspection`): Gọi `await _repo.SaveChangesAsync(ct)` — bản thân một lệnh `SaveChangesAsync()` của EF Core đã tự động chạy trong một implicit database transaction nguyên tử (bao gồm cả Pre-Commit `TicketSLA` sync!), sau đó flush bộ đệm Post-Commit Events (`Notifications`).
   - **Thao tác ghi phối hợp nhiều bước / nhiều modules hoặc có khóa `pg_advisory_xact_lock`** (ví dụ `CreateAppointment`, `ConvertAppointmentToTicket`, `UsePart`, `ApproveQuote`, `DeliverTicket`, `CreateWarranty`): **Bắt buộc** bọc trong `await _unitOfWork.ExecuteInTransactionAsync(async () => { ... }, ct)`. Bộ đệm Post-Commit Events chỉ được phát **sau khi** `transaction.CommitAsync()` hoàn tất thành công!

### 5.2. Kiểm soát Đồng thời (Concurrency Control) Không Đổi Schema
- **`Appointments` (Bảo toàn hiện trạng)**: Giữ nguyên sự kết hợp giữa khóa bi quan theo khung giờ/lịch hẹn `SELECT pg_advisory_xact_lock(hashtext(...))` và kiểm tra lạc quan qua cột hệ thống PostgreSQL `xmin` (`DbUpdateConcurrencyException` → `409 Conflict`).
- **`Inventory` (Bổ sung bảo vệ chống Race Condition mà không cần Migration – xử lý `ARC-010`)**:
  - Hiện bảng `Inventories` chưa có cột `xmin` trong snapshot. Để bảo vệ tuyệt đối luồng trừ tồn kho đồng thời (`UsePart` và `CreateInventoryTransaction`) mà **không cần tạo migration thay đổi cấu trúc bảng**, `InventoryRepository` áp dụng ngay cơ chế khóa giao dịch đặc thù PostgreSQL đã được kiểm chứng của dự án:
    `SELECT pg_advisory_xact_lock(hashtext(@partIdText))` bên trong `IUnitOfWork.ExecuteInTransactionAsync(...)` trước khi đọc `QuantityOnHand` và trừ kho!
  - Hiệu quả: 2 kỹ thuật viên bấm xuất cùng 1 mã linh kiện tại cùng mili-giây sẽ được PostgreSQL xếp hàng tuần tự theo đúng `PartId` (không chặn các linh kiện khác), ngăn chặn 100% lỗi âm kho mà không đụng 1 dòng schema DB nào.

### 5.3. Quy tắc Lọc Xóa mềm (`DeletedAt`) An toàn (`ARC-010`)
- **Không bật đột ngột `HasQueryFilter` toàn cục trên `AppDbContext`**: Vì các bản ghi lịch sử (`TicketPart`, `QuoteItem`, `Invoice`, `Warranty`) có thể tham chiếu tới một `Part`, `Service` hoặc `DeviceModel` đã bị xóa mềm sau đó; bật filter toàn cục sẽ làm rỗng dữ liệu lịch sử hoặc sai lệch báo cáo doanh thu quá khứ (`STR-08`).
- **Quy chuẩn áp dụng**: Cung cấp extension method dùng chung `query.WhereNotDeleted()` (`x => x.DeletedAt == null`) trên `IQueryable<T> where T : BaseEntity` và rà soát áp dụng đồng nhất cho toàn bộ các truy vấn danh sách/tìm kiếm hoạt động của các repository (`PartRepository.SearchAsync`, `DeviceRepository`, `CustomerRepository`, `BrandRepository`, `DeviceModelRepository`, `ServiceRepository`, `ArticleRepository`, `WarrantyPackageRepository`).

---

## 6. Chiến lược Truy vấn Đọc Xuyên Module (`UNR-007` – Architecture Proposal)

### 6.1. Phân tích Thực tế Các Tác vụ Đọc Xuyên Module (`ARC-009`)
Qua khảo sát mã nguồn, các truy vấn đọc liên module chia làm 2 nhóm có đặc tính hiệu năng rất khác nhau:
- **Nhóm 1 – Làm giàu ngữ cảnh quy mô nhỏ (Operational Enrichment)**: `GetTicketById`, `GetTickets` (trang 20 dòng), `GetServices`, `AIConsultationClient` (≤ 50 items). Chỉ cần ghép thêm tên khách hàng, thiết bị, hóa đơn, đánh giá cho một tập ID nhỏ đã xác định.
- **Nhóm 2 – Báo cáo & Lọc Phân trang Đa Bảng trên Tập dữ liệu Lớn (Analytical / Filtered Cross-Table Projections)**:
  1. `ReportsQueryService` (`GetProfitReportAsync`, `GetTechnicianPerformanceAsync`, `GetRevenueReportAsync`): Phải tính tổng doanh thu, giá vốn `TicketParts`, phân bổ theo `QuoteItems`/`Services` trên hàng nghìn hóa đơn theo khoảng ngày.
  2. `SlaQueryService` (`GetTicketsAsync`, `GetAnalyticsAsync`): Lọc đồng thời theo `SlaStatus` (bảng `TicketSLAs`), `DeviceType` (bảng `Devices`), `TechnicianId`/`ReceptionistId` (bảng `RepairTickets`) rồi mới phân trang `Skip/Take`.
  3. `ReviewRepository.GetByServiceIdAsync`: Lọc đánh giá của những phiếu có báo giá `Approved` chứa `ServiceId` chỉ định rồi phân trang.

### 6.2. Bảng So sánh Chiến lược Đọc Xuyên Module (`UNR-007`)

| Tiêu chí | Phương án A (Khuyến nghị): **Hybrid – Batch `*.Contracts` cho Nhóm 1 + Giao diện Chỉ đọc `IReadOnlyDbContext` Có Kiểm soát cho Nhóm 2** | Phương án B: **Cực đoan 100% qua `*.Contracts` trên RAM (Cấm mọi SQL JOIN xuyên bảng)** | Phương án C: **Tạo SQL Views trong PostgreSQL cho Nhóm 2** |
|---|---|---|
| **Cách thức thực hiện** | - **Nhóm 1 (15 modules vận hành + `AIAdvisory`)**: 100% gọi qua Batch Read Methods trên `*.Contracts` & Inverted Ports (`WHERE Id = ANY(@ids)`).<br>- **Nhóm 2 (Chỉ whitelisted cho 3 Read Query Adapters: `ReportsQueryService`, `SlaQueryService`, `ReviewQueryService`)**: Được phép inject `IReadOnlyDbContext` (chỉ cung cấp `IQueryable<T> Set<T>()` luôn gắn `.AsNoTracking()`, **0 hàm ghi/save**) để EF Core dịch sang đúng 1 câu SQL `JOIN`/`GROUP BY`/`LIMIT` trên PostgreSQL. | Mọi báo cáo và lọc phân trang đều phải tải toàn bộ IDs từ Module 1 lên RAM, truyền sang Module 2 lọc tiếp trên C#, rồi ghép và phân trang trong bộ nhớ ứng dụng. | Tạo các database views (`vw_profit_report`, `vw_sla_tickets`...) bằng EF Core migrations mới. |
| **Hiệu năng & Khả năng mở rộng** | **Tối ưu**: Vừa cô lập sạch 100% luồng nghiệp vụ vận hành, vừa giữ tốc độ SQL native cho báo cáo & phân trang đa điều kiện. | **Rất kém khi dữ liệu lớn**: Để lấy trang 1 gồm 20 dòng SLA theo `DeviceType = Laptop`, phải kéo hàng vạn dòng `TicketSLA` + `Device` lên RAM để lọc rồi cắt trang! | Tối ưu ngang PA.A. |
| **Bảo toàn Schema DB (`STR-06`)** | **0 thay đổi schema DB** (không cần tạo View hay Migration mới). | 0 thay đổi schema DB. | **Đòi hỏi tạo Migrations mới** mỗi khi sửa cột báo cáo. |
| **Kiểm soát Kiến trúc** | Khóa chặt bằng Architecture Test: **Chỉ duy nhất** các class `*QueryService` nằm trong danh sách cho phép tường minh mới được inject `IReadOnlyDbContext`; mọi CommandHandler và Repository thông thường bị cấm tuyệt đối! | Dễ viết luật test đồng phục nhưng đánh đổi bằng hiệu năng kém và code ghép nối phức tạp. | Đẩy coupling xuống tầng SQL script trong migrations, khó bảo trì hơn LINQ có kiểm tra kiểu biên dịch. |

> **Đề xuất (`UNR-007` – Chờ xác nhận)**: Chọn **Phương án A (Hybrid: Batch `*.Contracts` cho toàn bộ tương tác vận hành + Whitelisted `IReadOnlyDbContext` chỉ đọc không tracking cho 3 tác vụ báo cáo/lọc phân trang phức tạp)**.

---

## 7. Kiểm tra Tính Nhất quán của Kiến trúc Persistence (Self-Review Checklist 5)

- **Bảo toàn PostgreSQL & Schema (`STR-06`)**: Không thêm/xóa bảng, không đổi cột, bảo toàn toàn bộ 32 migrations, `xmin`, `pg_advisory_xact_lock` và Npgsql `ExecutionStrategy`.
- **Không còn tác dụng phụ ngầm**: Logic `TicketSLA` được bóc hoàn toàn khỏi `AppDbContext.SaveChangesAsync()` sang cơ chế Event tường minh đã duyệt (`DEC-11`).
- **Quyền sở hữu rõ ràng**: 31/31 bảng gắn chặt vào 16 giao diện `I<Module>DbContext` hẹp; `IRepairTicketRepository` chấm dứt hoàn toàn việc track thực thể hộ `Billing`, `Warranty`, `Reviews`.
- **Gỡ chu trình Domain an toàn**: Cắt 100% navigation object xuyên module trên C# Domain nhưng giữ nguyên vẹn 100% Foreign Keys vật lý trên PostgreSQL nhờ `CrossModuleForeignKeyConfiguration` + cổng kiểm tra migration rỗng.
