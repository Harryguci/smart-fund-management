# Phân Tích Tính Năng Quản Lý Báo Cáo AI (AI Report Management Flow)

Tài liệu này phân tích chi tiết quy trình quản lý, yêu cầu tạo lại (Regenerate) và tải xuống (Download) các báo cáo phân tích đầu tư sử dụng trí tuệ nhân tạo (AI Reports) của hệ thống SmartFund dành cho Admin/Specialist.

---

## 1. Tổng Quan Luồng Đi Của Dữ Liệu (Mermaid Sơ Đồ Luồng)

Luồng quản lý báo cáo AI hoạt động dựa trên cơ chế phân tách tác vụ (Asynchronous Task Queue). Khi quản trị viên yêu cầu tạo báo cáo, hệ thống đẩy tác vụ vào hàng đợi chạy nền (Background Workers) để tránh nghẽn luồng xử lý chính.

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Quản trị viên (Admin / Specialist)
    participant FE as Frontend (Next.js & Ant Design)
    participant BE as Backend API (Predictive Analytics)
    participant Queue as Hàng đợi tác vụ (Task Queue)
    participant Worker as Background Worker (Python / .NET)
    participant DB as Cơ sở dữ liệu & Storage

    Admin->>FE: Truy cập /admin/ai-reports
    FE->>BE: GET /api/predictive-analytics/reports (Xem trạng thái báo cáo)
    BE->>DB: Lấy danh sách trạng thái (Completed/Pending/Failed)
    DB-->>BE: Trả về danh sách
    BE-->>FE: Hiển thị lên bảng summary (Reports Summary)

    alt Tạo lại báo cáo cho một mã (Regenerate Single Symbol)
        Admin->>FE: Click "Regenerate" tại mã cổ phiếu (ví dụ: HPG)
        FE->>BE: POST /api/predictive-analytics/reports/generate (symbols: ["HPG"], force: true)
        BE->>Queue: Đẩy tác vụ tạo báo cáo HPG vào hàng đợi
        Queue-->>BE: Xác nhận nhận tác vụ
        BE-->>FE: Trả về trạng thái "pending" (Đang xử lý)
    else Tạo lại tất cả báo cáo (Regenerate All)
        Admin->>FE: Click "Regenerate All Reports"
        FE->>BE: POST /api/predictive-analytics/reports/generate (symbols: ["*"], force: true)
        BE->>Queue: Đẩy hàng loạt tác vụ tạo báo cáo vào hàng đợi
        Queue-->>BE: Xác nhận
        BE-->>FE: Trả về trạng thái "pending" cho toàn bộ danh mục
    end

    Note over Worker,DB: TIẾN TRÌNH XỬ LÝ NỀN (BACKGROUND PROCESSING)
    loop Xử lý tuần tự trong Queue
        Worker->>Queue: Lấy tác vụ tạo báo cáo (ví dụ: HPG) ra xử lý
        Worker->>Worker: Thu thập chỉ báo kỹ thuật, sentiment tin tức, chạy AI phân tích
        Worker->>Worker: Định dạng nội dung, sinh file tài liệu chính thức (.docx)
        Worker->>DB: Lưu file báo cáo vào Storage & Cập nhật trạng thái = Completed (has_file = true)
    end

    Note over Admin,DB: TẢI BÁO CÁO DOCX CHÍNH THỨC
    Admin->>FE: Click "Download DOCX"
    FE->>BE: GET /api/predictive-analytics/reports/{symbol}/download
    BE->>DB: Truy xuất file .docx từ Storage
    DB-->>BE: Trả về file binary
    BE-->>FE: Trả về file byte stream
    FE->>Admin: Tải file báo cáo HPG.docx về máy tính
```

---

## 2. Chi Tiết Các Bước Thực Hiện & Code References

### 1. Quản lý trạng thái báo cáo (Trang `/admin/ai-reports`)
* **Frontend**: Màn hình quản lý tại [AIReportsAdminPage](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28admin%29/admin/ai-reports/page.tsx).
* **Luồng xử lý**:
  * Khi mở trang, gọi API `listAnalysisReports` ([predictive-analytics.ts](file:///D:/Source/SmartFund/smartfund-frontend/src/lib/api/predictive-analytics.ts)) truy cập **`GET /api/predictive-analytics/reports`** để lấy thông tin trạng thái của các báo cáo.
  * Các trạng thái hiển thị:
    * `completed` (Màu xanh lá - Thành công, file DOCX sẵn sàng).
    * `pending` (Màu xanh dương - Đang trong hàng đợi xử lý).
    * `failed` (Màu đỏ - Tạo thất bại do lỗi mô hình hoặc lỗi kết nối).

### 2. Kích hoạt tạo báo cáo thủ công (Regenerate / Force Run)
* **Frontend**: Hàm `handleRegenerateSymbol` (cho một mã) và `handleRegenerateAll` (cho toàn bộ danh mục).
* **Backend**: Gọi API `triggerAnalysisReport` gửi request POST tới **`/api/predictive-analytics/reports/generate`**:
  * Gửi danh sách các mã (`symbols: [symbol]` hoặc `symbols: ["*"]` để chọn tất cả).
  * Gửi cờ `force_regenerate: true` để yêu cầu hệ thống bỏ qua cache cũ, buộc các mô hình AI phải chạy tính toán lại từ đầu trên dữ liệu thị trường mới nhất.
  * Backend tiếp nhận yêu cầu, đẩy tác vụ vào hàng đợi xử lý ngầm (Task Queue) và lập tức trả về mã HTTP `202 Accepted` kèm trạng thái `pending`. Điều này giúp giao diện người dùng không bị "đóng băng" (UI freeze) khi tiến trình tính toán AI kéo dài hàng phút.

### 3. Tải xuống file báo cáo DOCX
* **Frontend**: Nút **Download DOCX** đính kèm đường dẫn trực tiếp từ hàm `getAnalysisReportDocxUrl(symbol)`.
* **Backend**: Điểm cuối **`GET /api/predictive-analytics/reports/{symbol}/download`** truy xuất file `.docx` được sinh ra bởi worker từ hệ thống lưu trữ (Storage/S3/Local) và stream trực tiếp về máy người dùng dưới dạng tệp tải xuống chính thức.

---

## 3. Các API Endpoints liên quan

| Method | Endpoint | Dịch vụ | Mô tả |
| :--- | :--- | :--- | :--- |
| **GET** | `/api/predictive-analytics/reports` | Predictive Analytics | Lấy danh sách tổng hợp trạng thái các báo cáo AI hiện có |
| **POST** | `/api/predictive-analytics/reports/generate` | Predictive Analytics | Đẩy yêu cầu tạo/cập nhật lại báo cáo AI vào hàng đợi xử lý nền |
| **GET** | `/api/predictive-analytics/reports/{symbol}/download` | Predictive Analytics | Tải trực tiếp file báo cáo DOCX chính thức của mã chứng khoán |

---

## 4. Câu Hỏi Thường Gặp (FAQ) & Kịch Bản Phản Biện Dự Án

Dưới đây là các câu hỏi thường gặp liên quan đến hàng đợi tác vụ, xử lý sự cố và định dạng xuất báo cáo phục vụ phản biện:

### Q1: Tại sao không để Backend xử lý đồng bộ và trả về file báo cáo ngay lập tức khi Admin bấm nút "Regenerate" thay vì phải sử dụng Hàng đợi tác vụ (Task Queue)?
* **Trả lời**: Tiến trình sinh báo cáo AI tích hợp rất nhiều tác vụ nặng nề:
  1. Kéo dữ liệu giá lịch sử và tính toán các chỉ báo kỹ thuật.
  2. Thu thập và phân tích cảm xúc FinBERT trên hàng chục bài báo.
  3. Gửi truy vấn prompt phức tạp sang API mô hình ngôn ngữ lớn (LLM).
  4. Tạo tài liệu Word (.docx) định dạng chuyên nghiệp.
* Tổng thời gian xử lý có thể kéo dài từ 30 giây đến hơn 2 phút. Nếu xử lý đồng bộ (Synchronous) trên luồng xử lý web chính (Web Request Thread):
  * Trình duyệt hoặc Gateway sẽ bị ngắt kết nối do quá hạn thời gian (HTTP Timeout - thường là 30 giây).
  * Làm nghẽn và cạn kiệt tài nguyên (thread pool) của web server, khiến các người dùng khác không thể truy cập hệ thống.
* Do đó, hệ thống sử dụng kiến trúc bất đồng bộ (Asynchronous Task Queue). Khi bấm nút, Backend lập tức phản hồi mã `202 Accepted` để giải phóng Web Thread, đồng thời đẩy tác vụ vào hàng đợi để các Background Workers xử lý tuần tự mà không gây ảnh hưởng tới hiệu năng chung.

### Q2: Nếu một tác vụ sinh báo cáo trong hàng đợi bị lỗi (Ví dụ: do mất kết nối API LLM của bên thứ ba hoặc lỗi cú pháp tài liệu), hệ thống xử lý phục hồi và thông báo thế nào?
* **Trả lời**: 
  * Background Worker được thiết kế với cơ chế bắt lỗi toàn diện (`try-catch` block). Khi xảy ra ngoại lệ (Exception), worker sẽ ghi nhận log chi tiết lỗi, tự động cập nhật trạng thái của báo cáo mã đó trong Database thành `failed` (has_file = false).
  * Trên giao diện quản lý `/admin/ai-reports`, trạng thái sẽ tự động đổi sang nhãn `Failed` màu đỏ để báo hiệu cho quản trị viên biết. Quản trị viên có thể xem log hoặc đơn giản là bấm nút **Regenerate** để yêu cầu worker thử lại tác vụ sau khi đường truyền ổn định.

### Q3: Tại sao báo cáo AI lại được xuất dưới định dạng Word (.docx) mà không phải là định dạng PDF không cho phép chỉnh sửa để đảm bảo tính nguyên bản?
* **Trả lời**: Thiết kế này xuất phát từ nhu cầu thực tế của nghiệp vụ quản lý quỹ:
  * Báo cáo phân tích sinh ra bởi AI (dù thông minh đến đâu) vẫn chỉ mang tính chất tham chiếu và có xác suất sai lệch nhất định trong các nhận định định tính bằng chữ.
  * Trước khi gửi báo cáo chính thức tới các nhà đầu tư lớn hoặc trình lên Hội đồng đầu tư của quỹ, Chuyên viên (Specialist) hoặc Người quản lý quỹ (Fund Manager) cần có quyền rà soát, chỉnh sửa câu chữ, bổ sung các nhận định chuyên môn cá nhân hoặc cập nhật các biểu đồ nội bộ. Định dạng `.docx` là định dạng chuẩn chỉnh, phổ biến nhất giúp người dùng dễ dàng chỉnh sửa trực tiếp trên Microsoft Word trước khi tự tay lưu hành hoặc xuất bản sang PDF.

