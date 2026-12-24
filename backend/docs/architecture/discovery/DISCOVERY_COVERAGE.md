# DISCOVERY COVERAGE – REPAIRSHOP BACKEND

> **Tài liệu Phase 0 – Architecture Discovery**  
> **Mục đích**: Báo cáo minh bạch phạm vi đã khảo sát, mức độ bao phủ, các vùng chưa khảo sát, giới hạn của quy trình Read-Only và mức độ tin cậy tổng thể.

---

## 1. Bảng Theo dõi Mức độ Bao phủ Khảo sát

| Khu vực / Thành phần | Trạng thái | Khối lượng đã đọc | Ghi chú chi tiết |
|---|---|---|---|
| Solution & Project Files (`RepairShop.slnx`, 7 `.csproj`) | **Fully Inspected** | 100% (8/8 files) | Đã xác minh target framework, project references, NuGet versions |
| `Backend.Shared` | **Fully Inspected** | 100% (1/1 file) | `ApiErrorResponse.cs` |
| `Backend.Domain` | **Fully Inspected** | 100% (54/54 files) | Toàn bộ `Common/*` và 15 thư mục `Modules/*` (32 entities, 15 enums, 4 exceptions, state machines) |
| `Backend.Application` | **Fully Inspected** | 100% | Toàn bộ `DependencyInjection.cs`, `Common/*` (Guards, Behaviors, Exceptions, 40 Interfaces) và toàn bộ 20 thư mục `Modules/*` |
| `Backend.Infrastructure` (trừ `Migrations/`) | **Fully Inspected** | 100% | `DependencyInjection.cs`, `AppDbContext.cs`, `UnitOfWork.cs`, 30 Configurations, 28 Repositories/QueryServices, 10 Seeders, 7 AI files, 6 Identity files, 3 ExternalServices, 2 Workers, `BusinessClock` |
| `Backend.Infrastructure/Persistence/Migrations` | **Partially Inspected** | Danh sách 31 migrations + Snapshot & cấu trúc | Đã kiểm tra danh sách toàn bộ 31 migrations theo thời gian và đối chiếu schema cuối qua 32 `IEntityTypeConfiguration<T>` + `AppDbContext` |
| `Backend.API` (Code & Config) | **Fully Inspected** | 100% | `Program.cs`, `ExceptionHandlingMiddleware.cs`, `NotificationHub.cs`, `SignalRNotificationPusher.cs`, toàn bộ 26 Controllers, `appsettings.json`, `appsettings.Development.json` (chỉ kiểm tra khóa, không trích secret), `launchSettings.json` |
| `tests/Backend.UnitTests` | **Fully Inspected** | 100% (19/19 files) | Xác minh đầy đủ 68 test methods và các vùng chưa có unit test |
| `tests/Backend.IntegrationTests` | **Fully Inspected** | 100% (24/24 `.cs` files) | `CustomWebApplicationFactory`, `IntegrationTestCollection`, `TestDoubles/*`, toàn bộ 18 scenario classes + `WorkflowHelpers` |
| `agent.md` & `README.md` | **Fully Inspected** | 100% | Dùng đối chiếu bối cảnh và phát hiện sai lệch tài liệu (ví dụ ghi ASP.NET Identity trong README) |
| `backend/Backend.API/Logs/*.txt` | **Not Inspected** | 0% | Cố ý không dùng làm specification theo quy tắc trong `agent.md` |
| `frontend/` & `ai-service/` | **Not Inspected** | 0% (trừ hợp đồng HTTP từ phía Backend) | Nằm ngoài phạm vi Backend Phase 0 |
| Live PostgreSQL Runtime State | **Not Verified** | 0% | Không kết nối hay truy vấn DB thực tế theo chính sách Read-Only |

---

## 2. Giới hạn Khảo sát (Inspection Limitations)

1. **Không chạy biên dịch hoặc kiểm thử (`dotnet build` / `dotnet test`)**: Tuân thủ nghiêm ngặt chính sách **Strict Read-Only Source Code Policy** (Mục 3.1) để không ghi vào `bin/`/`obj/` và không khởi tạo Testcontainers/DB trong Phase 0. Toàn bộ phân tích dựa trên đọc trực tiếp mã nguồn tĩnh và đối chiếu chéo.
2. **Không kiểm tra hành vi Runtime của ASP.NET Core Routing với `UseRateLimiter()`**: Đã phát hiện thứ tự `app.MapControllers()` đứng trước `app.UseRateLimiter()` trong `Program.cs`, nhưng chưa chạy test HTTP 429 thực tế để xác nhận mức độ ảnh hưởng trên .NET 10 (`Requires Further Investigation`).
3. **Không kiểm tra dữ liệu thực tế trong PostgreSQL local**: Chưa kiểm tra dữ liệu bảng `InspectionTemplates` hoặc các bản ghi migration đã apply trên DB local thực tế.

---

## 3. Đánh giá Độ tin cậy Tổng thể (Overall Confidence)

- **Confidence Tổng thể**: **High** đối với toàn bộ cấu trúc tĩnh, thiết kế tầng, danh mục module, phụ thuộc biên dịch/namespace, schema EF Core, hợp đồng API, luồng xử lý request, tích hợp ngoài và độ phủ test của Backend.
- Các vùng đánh dấu `Requires Further Investigation` đã được tách bạch rõ để xử lý bằng kiểm thử thực thi hoặc quyết định kiến trúc ngay đầu Phase 1.
