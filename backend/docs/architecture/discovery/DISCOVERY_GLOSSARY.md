# DISCOVERY GLOSSARY – REPAIRSHOP BACKEND

> **Tài liệu Phase 0 – Architecture Discovery**  
> **Mục đích**: Chuẩn hóa thuật ngữ kiến trúc, thuật ngữ nghiệp vụ đặc thù (Ubiquitous Language) của RepairShop và các nhãn đánh giá dùng xuyên suốt bộ tài liệu Phase 0.

---

## 1. Thuật ngữ Kiến trúc & Kỹ thuật trong Ngữ cảnh RepairShop

| Thuật ngữ | Định nghĩa cụ thể trong RepairShop |
|---|---|
| **Centralized Clean Architecture** | Kiến trúc hiện tại chia 5 project theo tầng kỹ thuật (`Domain`, `Shared`, `Application`, `Infrastructure`, `API`), dùng chung 1 `AppDbContext` và 1 DI container gốc. |
| **Modular Monolith** | Mục tiêu kiến trúc dài hạn đã được phê duyệt: một ứng dụng triển khai đơn lẻ nhưng chia thành các module nghiệp vụ độc lập, mỗi module tự sở hữu Domain, Application và Infrastructure của mình. |
| **Aggregate Root** | Thực thể gốc chịu trách nhiệm bảo vệ toàn vẹn bất biến cho cụm dữ liệu con (ví dụ: `RepairTicket`, `Quote` với `_items`, `Inventory` với `_transactions`). Một số child entity dùng `internal` constructor để ép khởi tạo qua Aggregate Root. |
| **CQRS & MediatR** | Tách biệt request ghi (`*Command`) và request đọc (`*Query`) qua `IMediator.Send(...)`, đi qua `ValidationBehaviour` trước khi tới `IRequestHandler`. |
| **Unit of Work (`IUnitOfWork`)** | Tại RepairShop, `IUnitOfWork` chỉ bọc `Database.CreateExecutionStrategy().ExecuteAsync(...)` cùng `BeginTransactionAsync`/`CommitAsync` để tương thích cơ chế retry của Npgsql, **không** đảm nhận `SaveChangesAsync`. |
| **Advisory Lock (`pg_advisory_xact_lock`)** | Cơ chế khóa giao dịch cấp PostgreSQL dùng trong `AppointmentRepository` (`AcquireSlotLockAsync`, `AcquireConversionLockAsync`) để tuần tự hóa đặt lịch và chuyển lịch hẹn sang phiếu sửa chữa. |
| **Optimistic Concurrency (`xmin`)** | Cột hệ thống `xid` của PostgreSQL được cấu hình làm `IsRowVersion()` duy nhất trên bảng `Appointments` để phát hiện cập nhật đồng thời (`DbUpdateConcurrencyException` → HTTP `409 Conflict`). |
| **Access Guard (IDOR Guard)** | 3 lớp static (`TicketAccessGuard`, `QuoteAccessGuard`, `NotificationAccessGuard`) kiểm tra quyền sở hữu/phân công tài nguyên tại tầng Application, ném `ForbiddenException` (`403`). |
| **Zero-Trust AI Post-Validation** | Cơ chế trong `AIServiceClient` và `AIConsultationClient` coi đầu ra của FastAPI/LLM là không đáng tin: loại bỏ mọi ID không nằm trong context gửi đi, ghi đè toàn bộ giá/tồn kho bằng dữ liệu PostgreSQL và lọc từ ngữ cam kết tuyệt đối. |
| **Circuit Breaker (`AICircuitBreaker`)** | Bộ ngắt mạch tự cài đặt (`Closed` → `Open` sau 3 lỗi liên tiếp, `Cooldown` 30 giây → `HalfOpen`) giúp Backend trả về `aiAvailable = false` thay vì lỗi 500 khi AI Service gặp sự cố. |
| **Global Namespace (`global::`)** | Trạng thái của 70 file `.cs` (chưa tính `Program.cs`) bị thiếu câu lệnh `namespace ...;`, khiến các class/interface đó nằm trực tiếp ở phạm vi toàn cục. |

---

## 2. Thuật ngữ Nghiệp vụ Đặc thù (Domain Ubiquitous Language)

### 2.1 Vai trò & Phân quyền ([Roles.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Domain/Common/Roles.cs), [AuthorizationPolicies.cs](file:///c:/N/university/ThucTapTotNghiep/RepairShop/backend/Backend.Infrastructure/Identity/AuthorizationPolicies.cs))
- **`Admin`**: Quản trị hệ thống; toàn quyền cấu hình danh mục, nhân sự, tồn kho, SLA, báo cáo doanh thu/lợi nhuận và kiểm duyệt.
- **`Receptionist`**: Nhân viên tiếp nhận; tạo khách hàng/thiết bị, xác nhận lịch hẹn, tiếp nhận phiếu (`CHECKED_IN`), gán kỹ thuật viên, lập báo giá, xuất hóa đơn/xác nhận thanh toán, bàn giao máy và cấp bảo hành.
- **`Technician`**: Kỹ thuật viên; xem phiếu được giao, thực hiện chẩn đoán, xuất linh kiện sử dụng, ghi nhận hoàn tất sửa chữa, điền 3 checklist kiểm tra và xác nhận QA Pass/Fail.
- **`Customer`**: Khách hàng đã có tài khoản (`User` liên kết `Customer` theo `UserId` hoặc số điện thoại); xem phiếu/lịch hẹn/bảo hành của mình, duyệt/từ chối báo giá, yêu cầu bảo hành và viết đánh giá.
- **`Guest`**: Người dùng chưa đăng nhập; có thể xem dịch vụ/bài viết/đánh giá/khung giờ trống, đặt lịch hẹn (nhận `LookupToken`), tra cứu lịch hẹn, tra cứu công khai phiếu/bảo hành và tư vấn AI công khai.

### 2.2 Vòng đời Phiếu Sửa chữa (`RepairStatusCodes`)
- **`CHECKED_IN`** (1): Thiết bị vừa được tiếp nhận (có thể ghi nhận `IntakeCondition` gồm `ConditionNotes`, `RiskWarning`, `DiagnosticDeposit`).
- **`ASSIGNED`** (2): Đã gán `TechnicianId` cho phiếu.
- **`DIAGNOSING`** (3): Kỹ thuật viên đang kiểm tra và chẩn đoán (`DiagnosisSymptom`, `DiagnosisResult`, `RootCause`, `RecommendedRepair`, `RequiredPartsNote`).
- **`WAITING_APPROVAL`** (4): Đã lập `Quote` (báo giá) chờ khách hàng duyệt hoặc từ chối.
- **`ON_HOLD`** (5): Trạng thái tạm dừng trên state machine (`WAITING_APPROVAL` ↔ `ON_HOLD`), hiện chưa có command chuyển vào trạng thái này.
- **`WAITING_PARTS`** (6): Đã duyệt báo giá nhưng đang chờ linh kiện (chú ý chưa có command chuyên biệt chuyển từ `WAITING_PARTS` → `IN_REPAIR` ngoài phương thức domain `StartRepair`).
- **`IN_REPAIR`** (7): Đang sửa chữa; cho phép xuất dùng linh kiện (`TicketPart`), thêm ghi chú sửa chữa và ghi `CompletionNotes`.
- **`QA_TESTING`** (8): Đang kiểm thử chất lượng sau sửa chữa; yêu cầu hoàn thành đủ 3 loại `InspectionResult` (`Functional`, `Appearance`, `RepairVerification`) trước khi `PassQualityCheck`.
- **`READY_FOR_PICKUP`** (9): Đạt QA; đủ điều kiện để lễ tân xuất `Invoice`.
- **`DELIVERED`** (10 – Terminal): Đã thanh toán hóa đơn (`PaidAt != null`) và bàn giao máy; đủ điều kiện tạo `Warranty` (BR-10) và `Review` (BR-11).
- **`CLOSED_REJECTED`** (11 – Terminal): Đóng phiếu do khách từ chối sửa (hiện chỉ xuất hiện trong nhánh dead code `RespondQuoteCommandHandler`; luồng reject quote chính giữ phiếu ở `WAITING_APPROVAL` để lập báo giá mới).

### 2.3 Thực thể & Khái niệm Nghiệp vụ Khác
- **`TicketCode` / `WarrantyCode`**: Mã định danh công khai dạng `RT-yyyyMMdd-xxxx` và `WR-yyyyMMdd-xxxx`.
- **`ParentTicketId` / `WarrantyRevisit`**: Liên kết ca bảo hành tái sửa (`AppointmentType.WarrantyRevisit`) và phiếu sửa chữa con tới phiếu gốc đã `DELIVERED`.
- **`Quote` Versioning (`Version`, `PreviousQuoteId`, `QuoteRejected`, `NeedsRequote`)**: Một phiếu có thể có nhiều phiên bản báo giá; khi khách từ chối (`QuoteRejected`), lễ tân tạo báo giá mới đánh dấu báo giá cũ là `NeedsRequote`.
- **`LookupToken` / `LookupTokenHash`**: Mã OTP 6 chữ số sinh bởi `OtpGenerator`, trả 1 lần cho khách đặt lịch để tra cứu/hủy lịch hẹn bằng cặp `(LookupToken, Phone)` đối chiếu SHA-256 hash.
- **`InspectionType`**: 3 bộ tiêu chí kiểm tra thiết bị: `Functional` (chức năng), `Appearance` (ngoại quan), `RepairVerification` (xác minh lỗi gốc đã sửa).
- **`SLAPolicy` & `TicketSLA`**: Chính sách thời gian cam kết (`DurationMinutes`) theo `StatusCode` và `DeviceType` (hoặc mặc định `null`), cùng bản ghi đếm ngược (`OnTrack`, `DueSoon`, `Overdue`, `Completed`) gắn cho mỗi bước của `RepairTicket`.
- **`MAS Consultation` (`BookingDraft`)**: Tư vấn đa tác tử AI (`/api/ai/consult`) trả về chẩn đoán, báo giá ước tính, gợi ý khung giờ đặt lịch nháp (`RequiresUserConfirmation = true`), bảo hành và tiến độ phiếu.

---

## 3. Quy ước Nhãn Đánh giá trong Tài liệu Phase 0

- **Verified Fact**: Khẳng định dựa trực tiếp trên mã nguồn, cấu hình `.csproj` hoặc EF Configuration đã đọc trong phiên làm việc.
- **Architectural Observation**: Nhận định kỹ thuật rút ra trực tiếp từ cấu trúc phụ thuộc và tương tác giữa nhiều thành phần đã xác minh.
- **Hypothesis / Candidate Boundary**: Giả thuyết về ranh giới module hoặc nguyên nhân thiết kế cần kiểm chứng thêm hoặc chốt ở Phase 1.
- **`Not Found` / `Not Verified` / `Partially Inspected` / `Requires Further Investigation`**: Trạng thái minh bạch khi một thành phần không tồn tại hoặc nằm ngoài phạm vi kiểm tra read-only của Phase 0.
