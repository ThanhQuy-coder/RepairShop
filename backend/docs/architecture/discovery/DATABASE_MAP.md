# DATABASE MAP – REPAIRSHOP BACKEND

> **Tài liệu Phase 0 – Architecture Discovery**  
> **Mục đích**: Tài liệu hóa đầy đủ `AppDbContext`, 32 thực thể & bảng PostgreSQL, khóa ngoại, hành vi cascade, chỉ mục, ràng buộc, lịch sử 31 migrations, cơ chế seed data và hàm ý sở hữu dữ liệu.

---

## 1. Tổng quan PostgreSQL & Cấu hình `AppDbContext`

- **Database Engine & Provider**: PostgreSQL sử dụng `Npgsql.EntityFrameworkCore.PostgreSQL` `10.0.3` + `Microsoft.EntityFrameworkCore` `10.0.10`.
- **DbContext duy nhất**: [AppDbContext.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/AppDbContext.cs) khai báo **32 `DbSet<T>`**, thiết lập `PropertyAccessMode.Field` và quét toàn bộ 32 `IEntityTypeConfiguration<T>` (từ 30 file trong `Persistence/Configurations/`).
- **Soft Delete (`DeletedAt`)**: 20/32 entity kế thừa `BaseEntity` có `DeletedAt`, **nhưng `AppDbContext` KHÔNG cài đặt Global Query Filter** (`HasQueryFilter` = `Not Found`). Lọc `DeletedAt == null` được viết thủ công rải rác ở một số repository (`BrandRepository`, `DeviceModelRepository`, `WarrantyPackageRepository`, `PartRepository.GetByIdAsync` — *nhưng thiếu trong `PartRepository.SearchAsync`/`ListAsync`, `DeviceRepository`, `CustomerRepository`, v.v.*).
- **Concurrency Token**: Duy nhất bảng `Appointments` cấu hình cột hệ thống PostgreSQL `xmin` (`builder.Property<uint>("xmin").IsRowVersion()`). Các bảng nhạy cảm đồng thời khác như `Inventories` và `RepairTickets` không có `RowVersion`.
- **SaveChangesAsync Interceptor nội bộ**: `AppDbContext.SaveChangesAsync` gọi `SynchronizeTicketSlaLifecycleAsync` để tự động hoàn thành `TicketSLA` cũ và tạo `TicketSLA` mới mỗi khi `RepairTicket` được thêm mới hoặc thay đổi `StatusId`.

---

## 2. Danh mục Đầy đủ 32 Bảng & Thực thể

| # | Module dự kiến | Bảng PostgreSQL | Entity (`BaseEntity`?) | PK (`Type`) | Đặc điểm Cột, Enum & Ghi chú | Indexes & Unique `[U]` |
|---|---|---|---|---|---|---|
| 1 | `Identity` | `Roles` | `Role` (No) | `Id` (`int`, Never) | `Name`(50, req), `Description`(255) | `[U] Name` |
| 2 | `Identity` | `Users` | `User` (Yes) | `Id` (`uuid`) | `FullName`(100), `Email`(150), `PasswordHash`(255), `Phone`(20), `IsActive`(def `true`) | `[U] Email`, `[U] Phone`, `RoleId` |
| 3 | `Identity` | `RefreshTokens` | `RefreshToken` (No) | `Id` (`uuid`) | `TokenHash`(128, req), `ExpiresAt`, `CreatedAt`, `RevokedAt` | `[U] TokenHash`, `UserId` |
| 4 | `Customers` | `Customers` | `Customer` (Yes) | `Id` (`uuid`) | `FullName`(100), `Phone`(20), `Email`(150), `Address`(255), `UserId`(`uuid?`) | `[U] Phone`, `[U] Email`, `[U] UserId` (filter `null`) |
| 5 | `Devices` | `Brands` | `Brand` (Yes) | `Id` (`uuid`) | `Name`(100), `Code`(50), `LogoUrl`(500), `Description`(500), `IsActive`(def `true`) | `[U] Code`, `Name`, `IsActive` |
| 6 | `Devices` | `DeviceModels` | `DeviceModel` (Yes) | `Id` (`uuid`) | `DeviceType`(string 20), `ModelName`(150), `ModelNumber`(100), `ReleaseYear`(`int?`) | `[U] (BrandId, DeviceType, ModelName)`, `DeviceType`, `(BrandId, DeviceType)` |
| 7 | `Devices` | `Devices` | `Device` (Yes) | `Id` (`uuid`) | `DeviceType`(string 20), `Brand`(50), `Model`(100), `SerialNumber`(100) | `[U] SerialNumber`, `CustomerId`, `DeviceModelId` |
| 8 | `Diagnostics` | `DiagnosisSymptoms` | `DiagnosisSymptom` (Yes) | `Id` (`uuid`) | `Name`(200), `DeviceType`(string 20), `IsActive`(def `true`), `SortOrder` | `(DeviceType, IsActive, SortOrder)` |
| 9 | `Tickets` | `RepairStatuses` | `RepairStatus` (No) | `Id` (`int`, Never) | `Code`(30), `Name`(50), `SortOrder`(def 0) | `[U] Code` |
| 10 | `Tickets` | `RepairTickets` | `RepairTicket` (Yes) | `Id` (`uuid`) | `TicketCode`(20), `DiagnosticDeposit`(`decimal(12,2)` def 0), `ConditionNotes`(1000), `RiskWarning`(500), `RootCause`(500), `RecommendedRepair`(1000), `RequiredPartsNote`(500) | `[U] TicketCode`, `StatusId`, `TechnicianId`, `CustomerId`, `ParentTicketId` |
| 11 | `Tickets` | `RepairTicketStatusHistories` | `RepairTicketStatusHistory` (No) | `Id` (`uuid`) | `Note`(255), `ChangedAt`(def `now()`) | `RepairTicketId` |
| 12 | `Tickets` | `TicketImages` | `TicketImage` (No) | `Id` (`uuid`) | `ImageUrl`(500), `ImageType`(string 20), `Caption`(255), `UploadedAt`(def `now()`) | `RepairTicketId`, `UploadedByUserId` |
| 13 | `Tickets` | `TicketParts` | `TicketPart` (No) | `Id` (`uuid`) | `Quantity`, `UnitPriceAtUse`(`decimal(12,2)`), `CostPriceAtUse`(`decimal(12,2)?`) | `RepairTicketId`, `PartId` |
| 14 | `Inspections` | `InspectionTemplates` | `InspectionTemplate` (Yes) | `Id` (`uuid`) | `Name`(255), `DeviceType`(string 30), `InspectionType`(string 30) — **Không dùng lúc runtime** | `(DeviceType, InspectionType, SortOrder)` |
| 15 | `Inspections` | `InspectionResults` | `InspectionResult` (Yes) | `Id` (`uuid`) | `TicketId`, `InspectionType`(string 30), `CreatedBy` | `[U] (TicketId, InspectionType)` |
| 16 | `Inspections` | `InspectionItemResults` | `InspectionItemResult` (No) | `Id` (`uuid`) | `TemplateId`(`uuid?`), `ItemNameSnapshot`(255), `Status`(40), `Note`(2000) | `InspectionResultId` |
| 17 | `Quotes` | `Quotes` | `Quote` (Yes) | `Id` (`uuid`) | `Description`(`text`), `TotalAmount`(`decimal(12,2)`), `Status`(string 20 def `Pending`), `Version`, `RejectReason`(255) | `[U] (RepairTicketId, Version)`, `RepairTicketId`, `CreatedByUserId`, `PreviousQuoteId` |
| 18 | `Quotes` | `QuoteItems` | `QuoteItem` (No) | `Id` (`uuid`) | `ItemType`(string 20), `Description`(255), `Quantity`, `UnitPrice`(`decimal(12,2)`) | `QuoteId`, `PartId`, `ServiceId` |
| 19 | `Inventory` | `Parts` | `Part` (Yes) | `Id` (`uuid`) | `Name`(150), `Sku`(50), `Category`(100), `CompatibleDeviceType`(20), `CostPrice`(`decimal(12,2)`), `UnitPrice`(`decimal(12,2)`), `Unit`(20 def `"cái"`), `MinStockThreshold` | `[U] Sku`, `Category` |
| 20 | `Inventory` | `Inventories` | `Inventory` (Yes) | `Id` (`uuid`) | `PartId`, `QuantityOnHand` (Không có `RowVersion`) | `[U] PartId` (+ `AK_Inventories_PartId`) |
| 21 | `Inventory` | `InventoryTransactions` | `InventoryTransaction` (No) | `Id` (`uuid`) | `Type`(string 20), `Quantity`, `RelatedTicketId`(`uuid?`), `CreatedAt`(def `now()`) | `PartId`, `RelatedTicketId`, `CreatedAt`, `PerformedByUserId` |
| 22 | `Billing` | `Invoices` | `Invoice` (Yes) | `Id` (`uuid`) | `TotalAmount`(`decimal(12,2)`), `PaymentMethod`(string 20 def `Cash`), `PaidAt` | `[U] RepairTicketId`, `CreatedByUserId`, `QuoteId` |
| 23 | `Warranty` | `WarrantyPackages` | `WarrantyPackage` (Yes) | `Id` (`uuid`) | `Name`(150), `Description`(500), `DurationMonths`, `Terms`(500), `IsActive`(def `true`) | `[U] Name`, `DeletedAt` |
| 24 | `Warranty` | `Warranties` | `Warranty` (Yes) | `Id` (`uuid`) | `WarrantyCode`(20), `StartDate`(`date`), `EndDate`(`date`), `Terms`(500), `Status`(string 20 def `Active`) | `[U] RepairTicketId`, `[U] WarrantyCode`, `WarrantyPackageId` |
| 25 | `Appointments` | `TimeSlotConfigs` | `TimeSlotConfig` (No) | `Id` (`uuid`) | `DayOfWeek`(`int?`), `SlotStart`(`time`), `SlotEnd`(`time`), `MaxCapacity`, `IsActive`(def `true`) | `(DayOfWeek, IsActive)` |
| 26 | `Appointments` | `Appointments` | `Appointment` (No) | `Id` (`uuid`) | `Status`(string 20), `Type`(string 30), `LookupTokenHash`(64), `AppointmentDate`(`date`), **`xmin` RowVersion** | `[U] LookupTokenHash`, `(AppointmentDate, TimeSlotId)`, `Phone`, `HandledByUserId`, `ParentTicketId`, `CustomerId`, `ConfirmedByUserId` |
| 27 | `Notifications` | `Notifications` | `Notification` (No) | `Id` (`uuid`) | `Type`(30), `Title`(200), `Message`(500), `RelatedEntityType`(30), `IsRead`(def `false`) | `(UserId, IsRead)` |
| 28 | `Reviews` | `Reviews` | `Review` (Yes) | `Id` (`uuid`) | `Rating`(`int`), `Comment`(500), `IsVisible`(def `true`), Check: `CK_Review_Rating` (`1..5`) | `[U] RepairTicketId` |
| 29 | `Content` | `Articles` | `Article` (Yes) | `Id` (`uuid`) | `Title`(200), `Content`(`text`), `ImageUrl`(500), `IsPublished`(def `false`) | `IsPublished`, `AuthorId` |
| 30 | `Content` | `Services` | `Service` (Yes) | `Id` (`uuid`) | `Name`(150), `Description`(`text?`), `BasePrice`(`decimal(12,2)?`), `DeviceType`(20), `ImageUrl`(500) | `DeviceType` |
| 31 | `SLA` | `SLAPolicies` | `SLAPolicy` (Yes) | `Id` (`uuid`) | `StatusCode`(50), **`DeviceType` (`integer?` — không chuyển string!)**, `DurationMinutes`, `IsActive` | `[U] (StatusCode, DeviceType)` |
| 32 | `SLA` | `TicketSLAs` | `TicketSLA` (Yes) | `Id` (`uuid`) | `StatusCode`(50), `StartedAt`, `DueAt`, `CompletedAt`, `OverdueNotifiedAt`, **`Status` (`integer` — không chuyển string!)** | `(RepairTicketId, Status)`, `SLAPolicyId` |

---

## 3. Ma trận Khóa ngoại & Ranh giới Sở hữu Dữ liệu

| Bảng nguồn (Child) | Cột FK | Bảng đích (Parent) | Quan hệ | `DeleteBehavior` | Xuyên Module? |
|---|---|---|---|---|---|
| `Users` | `RoleId` | `Roles` | N:1 | `Restrict` | No (`Identity`) |
| `RefreshTokens` | `UserId` | `Users` | N:1 | `Cascade` | No (`Identity`) |
| `Customers` | `UserId` | `Users` | 0..1:1 | `SetNull` | **Yes** (`Customers` → `Identity`) |
| `DeviceModels` | `BrandId` | `Brands` | N:1 | `Restrict` | No (`Devices`) |
| `Devices` | `CustomerId` | `Customers` | N:1 | **`Cascade`** | **Yes** (`Devices` → `Customers`) |
| `Devices` | `DeviceModelId` | `DeviceModels` | N:1 (opt) | `Restrict` | No (`Devices`) |
| `RepairTickets` | `CustomerId` | `Customers` | N:1 | `Restrict` | **Yes** (`Tickets` → `Customers`) |
| `RepairTickets` | `DeviceId` | `Devices` | N:1 | `Restrict` | **Yes** (`Tickets` → `Devices`) |
| `RepairTickets` | `ReceptionistId`, `TechnicianId` | `Users` | N:1 | `Restrict` | **Yes** (`Tickets` → `Identity`) |
| `RepairTickets` | `StatusId` | `RepairStatuses` | N:1 | `Restrict` | No (`Tickets`) |
| `RepairTickets` | `ParentTicketId` | `RepairTickets` | Self N:1 | `Restrict` | No (`Tickets`) |
| `RepairTicketStatusHistories` | `RepairTicketId` / `StatusId` / `ChangedByUserId` | `RepairTickets` / `RepairStatuses` / `Users` | N:1 | `Cascade` / `Restrict` / `Restrict` | **Yes** (`ChangedByUserId` → `Identity`) |
| `TicketImages` | `RepairTicketId` / `UploadedByUserId` | `RepairTickets` / `Users` | N:1 | `Cascade` / `Restrict` | **Yes** (`UploadedByUserId` → `Identity`) |
| `TicketParts` | `RepairTicketId` / `PartId` | `RepairTickets` / `Parts` | N:1 | `Cascade` / `Restrict` | **Yes** (`PartId` → `Inventory`) |
| `InspectionItemResults` | `InspectionResultId` | `InspectionResults` | N:1 | `Cascade` | No (`Inspections`) |
| `Quotes` | `RepairTicketId` / `CreatedByUserId` / `PreviousQuoteId` | `RepairTickets` / `Users` / `Quotes` | N:1 | **`Cascade`** / `Restrict` / `Restrict` | **Yes** (`Quotes` → `Tickets`, `Identity`) |
| `QuoteItems` | `QuoteId` / `PartId` / `ServiceId` | `Quotes` / `Parts` / `Services` | N:1 | `Cascade` / `Restrict` / `Restrict` | **Yes** (`PartId` → `Inventory`, `ServiceId` → `Content`) |
| `Inventories` | `PartId` | `Parts` | 1:1 | `Cascade` | No (`Inventory`) |
| `InventoryTransactions` | `PartId` (via `AK_Inventories_PartId` + FK `Parts`) / `PerformedByUserId` | `Inventories` & `Parts` / `Users` | N:1 | `Cascade` / `Restrict` / `Restrict` | **Yes** (`PerformedByUserId` → `Identity`) |
| `Invoices` | `RepairTicketId` / `QuoteId` / `CreatedByUserId` | `RepairTickets` / `Quotes` / `Users` | 1:1 / N:1 | **`Cascade`** / `Restrict` / `Restrict` | **Yes** (`Billing` → `Tickets`, `Quotes`, `Identity`) |
| `Warranties` | `RepairTicketId` / `WarrantyPackageId` | `RepairTickets` / `WarrantyPackages` | 0..1:1 / N:1 | **`Cascade`** / `Restrict` | **Yes** (`Warranty` → `Tickets`) |
| `Reviews` | `RepairTicketId` | `RepairTickets` | 0..1:1 | **`Cascade`** | **Yes** (`Reviews` → `Tickets`) |
| `TicketSLAs` | `RepairTicketId` / `SLAPolicyId` | `RepairTickets` / `SLAPolicies` | N:1 | **`Cascade`** / `Restrict` | **Yes** (`SLA` → `Tickets`) |
| `Appointments` | `CustomerId` / `TimeSlotId` / `ConfirmedByUserId` / `HandledByUserId` / `ParentTicketId` | `Customers` / `TimeSlotConfigs` / `Users` / `RepairTickets` | N:1 | `SetNull` / `Restrict` | **Yes** (`Appointments` → `Customers`, `Identity`, `Tickets`) |
| `Notifications` | `UserId` | `Users` | N:1 | `Cascade` | **Yes** (`Notifications` → `Identity`) |
| `Articles` | `AuthorId` | `Users` | N:1 | `Restrict` | **Yes** (`Content` → `Identity`) |

> **Architectural Observation (Thiếu FK vật lý trên một số cột liên kết)**: Các cột `InspectionResult.TicketId`, `InspectionResult.CreatedBy`, `InspectionItemResult.TemplateId`, `Review.CustomerId` và `InventoryTransaction.RelatedTicketId` được lưu dưới dạng `Guid` vô hướng (scalar), không có ràng buộc `FOREIGN KEY` trong EF Configuration. Ngược lại, `RepairTicket` đang giữ quan hệ `OnDelete(DeleteBehavior.Cascade)` tới 5 module khác (`Quotes`, `Invoices`, `Warranties`, `Reviews`, `TicketSLAs`).

---

## 4. Sơ đồ Quan hệ Dữ liệu Cốt lõi (ER Diagram)

```mermaid
erDiagram
    Users ||--o| Customers : "UserId (0..1)"
    Users }o--|| Roles : "RoleId"
    Customers ||--o{ Devices : "CustomerId (Cascade)"
    Brands ||--o{ DeviceModels : "BrandId"
    DeviceModels ||--o{ Devices : "DeviceModelId"
    Customers ||--o{ RepairTickets : "CustomerId"
    Devices ||--o{ RepairTickets : "DeviceId"
    RepairStatuses ||--o{ RepairTickets : "StatusId"
    RepairTickets ||--o{ RepairTickets : "ParentTicketId"
    RepairTickets ||--o{ Quotes : "RepairTicketId (Cascade)"
    Quotes ||--o{ QuoteItems : "QuoteId (Cascade)"
    Services ||--o{ QuoteItems : "ServiceId"
    Parts ||--o{ QuoteItems : "PartId"
    Parts ||--|| Inventories : "PartId"
    Parts ||--o{ InventoryTransactions : "PartId"
    RepairTickets ||--o{ TicketParts : "RepairTicketId (Cascade)"
    Parts ||--o{ TicketParts : "PartId"
    RepairTickets ||--o| Invoices : "RepairTicketId (Cascade)"
    Quotes ||--o{ Invoices : "QuoteId"
    RepairTickets ||--o| Warranties : "RepairTicketId (Cascade)"
    WarrantyPackages ||--o{ Warranties : "WarrantyPackageId"
    RepairTickets ||--o| Reviews : "RepairTicketId (Cascade)"
    RepairTickets ||--o{ TicketSLAs : "RepairTicketId (Cascade)"
    SLAPolicies ||--o{ TicketSLAs : "SLAPolicyId"
    TimeSlotConfigs ||--o{ Appointments : "TimeSlotId"
    Customers ||--o{ Appointments : "CustomerId"
    RepairTickets ||--o{ Appointments : "ParentTicketId"
```

---

## 5. Lịch sử Migrations & Cơ chế Seed Data Kép

### 5.1 Migrations (31 Migrations)
Nằm trong `backend/Backend.Infrastructure/Persistence/Migrations/`, kéo dài từ `20260808100345_InitialCreate` qua các mốc mở rộng `Authentication`, `CustomerDeviceApi`, `RepairTicketWorkflow`, `SeedRepairStatuses`, `DiagnosisAndQuoteWorkflow`, `InventoryTransaction`, `ServiceAndArticle`, `Review`, `AppointmentAndTimeSlotConfig`, `Notification`, `RefreshTokensAndQuoteVersioning`, `SlaManagement`, `DiagnosisSymptoms`, `TechnicianInspections`, `WarrantyPackages`, `AppointmentTypes` đến `20261106094812_AddBrandDeviceModelAndServiceImage` + `AppDbContextModelSnapshot.cs`.

### 5.2 Cơ chế Seed Data Song song (Compile-time `HasData` + Runtime `IDataSeeder`)
1. **7 EF Configuration có `HasData` (chạy qua Migrations)**:
   - `RoleConfiguration` (4 roles), `RepairStatusConfiguration` (11 statuses), `UserConfiguration` (1 Admin mặc định `11111111-...`), `ServiceConfiguration` (8 dịch vụ gốc), `ArticleConfiguration` (5 bài viết), `TimeSlotConfigConfiguration` (4 khung giờ), `WarrantyPackageConfiguration` (4 gói bảo hành).
2. **8 `IDataSeeder` chạy mỗi lần khởi động qua `ApplicationDbContextInitialiser.SeedAsync()`**:
   - `Order = 10`: `BrandAndDeviceModelSeeder`
   - `Order = 15`: `ServiceCatalogSeeder` (thêm dịch vụ mới và backfill `ImageUrl` cho 8 dịch vụ `HasData`)
   - `Order = 20`: `PartSeeder`
   - `Order = 25`: `DiagnosisSymptomSeeder`
   - `Order = 30`: `InventorySeeder` và `SlaPolicySeeder` *(trùng thứ tự `Order = 30`)*
   - `Order = 40`: `InventoryTransactionSeeder`
   - `Order = 50`: `ReviewSampleSeeder` (tự động bỏ qua nếu tên DB là `repairshop_test`; ngược lại tạo `Customer`, `Device`, `RepairTicket`, `Quote`, `Invoice`, `Review` mẫu).

### Bảng Bằng chứng Database (Evidence Table)

| Finding | Evidence | Relationship | Impact | Confidence |
|---|---|---|---|---|
| Không có global soft-delete filter trên `AppDbContext` | [AppDbContext.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/AppDbContext.cs#L58-L65) | Mỗi repository tự quyết định có lọc `DeletedAt == null` hay không | Rủi ro đọc nhầm bản ghi đã soft-delete (ví dụ `PartRepository.SearchAsync`, `DeviceRepository`) | High |
| `RepairTicket` cascade delete xuyên nhiều module | [RepairTicketConfiguration.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Configurations/RepairTicketConfiguration.cs#L783-L820), [TicketSLAConfiguration.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Configurations/TicketSLAConfiguration.cs#L97-L98) | Xóa `RepairTicket` kéo theo xóa `Quotes`, `Invoices`, `Warranties`, `Reviews`, `TicketSLAs` | Cần cân nhắc khi tách bảng sang schema/DbContext theo từng module | High |
| Duy nhất `Appointments` có `xmin` concurrency token | [AppointmentConfiguration.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Persistence/Configurations/AppointmentConfiguration.cs#L24) | Dùng PostgreSQL system column `xmin` | `Inventories` không có optimistic lock, dễ gặp race condition nếu trừ kho đồng thời | High |
