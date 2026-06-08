# Phân Tích Luồng Đồng Bộ Dữ Liệu Thị Trường (Market Data)

Tài liệu này phân tích chi tiết cơ chế đồng bộ dữ liệu thị trường (Market Data Sync) và cấu hình lập lịch báo cáo phân tích AI trong hệ thống SmartFund, dựa trên giao diện quản trị viên (Admin Terminal).

---

## 1. Tổng Quan Luồng Đi Của Dữ Liệu (Mermaid Sơ Đồ Luồng)

Luồng đồng bộ dữ liệu thị trường bao gồm hai phần chính:
1. **Đồng bộ giá & thông tin thị trường (Market Quotes Sync)**: Cập nhật giá theo thời gian thực (Real-time polling) từ frontend và cấu hình lập lịch từ backend.
2. **Lập lịch báo cáo phân tích AI (AI Reports Scheduler)**: Lập lịch tạo báo cáo định kỳ sử dụng học máy (AI) dựa trên biểu thức Cron.

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Quản trị viên (Admin)
    participant FE as Frontend (Next.js & Ant Design)
    participant BE_Market as Portfolio/Market Service
    participant BE_AI as Predictive Analytics Service
    participant Provider as Cổng dữ liệu tài chính (Data Provider API)

    Note over Admin,Provider: PHẦN 1: ĐỒNG BỘ DỮ LIỆU GIÁ THỊ TRƯỜNG (MARKET QUOTES)
    FE->>BE_Market: GET /api/market-data/symbols (Lấy danh sách mã chứng khoán theo dõi)
    BE_Market-->>FE: Trả về danh sách MarketSymbolConfig (Ví dụ: FPT, MWG, VIC...)
    
    loop Polling định kỳ mỗi 12 giây
        FE->>BE_Market: GET /api/market-data/quotes/batch?symbols=FPT,MWG,VIC...
        BE_Market-->>FE: Trả về danh sách báo giá khớp thời gian thực (Quotes)
    end

    alt Admin bấm nút "Sync Now" (Đồng bộ thủ công)
        Admin->>FE: Click "Sync Now"
        FE->>BE_Market: POST /api/market-data/sync (Trigger đồng bộ lập tức)
        BE_Market->>Provider: Pull dữ liệu thị trường mới nhất từ đối tác cung cấp dữ liệu tài chính
        Provider-->>BE_Market: Trả về dữ liệu giá mới nhất
        BE_Market-->>FE: HTTP 200 OK (Thành công)
    end

    alt Admin thay đổi cấu hình Scheduler
        Admin->>FE: Thay đổi tần suất Polling, thời gian chạy, ngày bỏ qua (Ignored Days)
        Admin->>FE: Bấm "Save Settings"
        FE->>BE_Market: PUT /api/market-data/scheduler-settings
        BE_Market-->>FE: Trả về cấu hình đã cập nhật thành công
    end

    Note over Admin,Provider: PHẦN 2: LẬP LỊCH TẠO BÁO CÁO PHÂN TÍCH AI (AI REPORTS)
    alt Admin bấm nút "Generate All Now" (Tạo báo cáo AI thủ công)
        Admin->>FE: Click "Generate All Now"
        FE->>BE_AI: POST /api/predictive-analytics/reports/generate (symbols: ["*"])
        Note over BE_AI: Đẩy tác vụ tạo báo cáo vào hàng đợi (Background Queue):<br/>Tính toán chỉ báo kỹ thuật + Phân tích tin tức + Dự báo AI
        BE_AI-->>FE: HTTP 202 Accepted (Đã xếp hàng đợi)
    end

    alt Admin thay đổi biểu thức Cron lập lịch tự động
        Admin->>FE: Cập nhật Trạng thái (Enable/Disable), Biểu thức Cron, Bộ lọc Ticker
        Admin->>FE: Bấm "Save Scheduler Settings"
        FE->>BE_AI: PUT /api/predictive-analytics/scheduler-settings
        BE_AI-->>FE: Lưu cấu hình thành công
    end
```

---

## 2. Chi Tiết Các Bộ Phận & Code References

### 1. Quản lý Danh sách Mã Chứng Khoán & Polling thời gian thực
* **Theo dõi danh mục (Watchlist)**: Ở trang `/admin/market` ([page.tsx](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28admin%29/admin/market/page.tsx)), hệ thống lấy danh sách mã chứng khoán đăng ký trong hệ thống bằng query `listMarketSymbols` thông qua React Query `["market-data", "symbols", "inventory"]`.
* **Cơ chế Polling cập nhật giá**: Dùng hook `useMarketQuotesBatch` cập nhật báo giá (`Quotes`) liên tục mỗi 12 giây (`refetchIntervalMs: 12_000`) nhằm hiển thị thông tin thay đổi giá, biểu đồ nhiệt và bảng xếp hạng biến động (Top Movers) chính xác nhất cho Admin.
* **Chi tiết mã (Symbol detail)**: Trang `[symbol]/page.tsx` ([page.tsx](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28admin%29/admin/market/%5Bsymbol%5D/page.tsx)) cung cấp cái nhìn sâu hơn về một mã cụ thể (`StockDetailView`), cho phép chuyên viên xem xét kỹ hơn các biến động và đưa ra quyết định ghi đè giá hoặc phân tích.

### 2. Thiết lập Lập lịch & Đồng bộ Dữ liệu thị trường (Data Sync)
* **Giao diện cấu hình**: Xem tại `/admin/settings/market-data` ([page.tsx](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28admin%29/admin/settings/market-data/page.tsx)).
* **Cấu hình Polling Interval & Thời gian hoạt động (UTC)**:
  * Cho phép Admin đặt chu kỳ quét (tính bằng giây, ví dụ 60 giây).
  * Đặt giờ bắt đầu (`startTimeUtc`) và giờ kết thúc (`endTimeUtc`) trùng với khung giờ giao dịch của sàn (HOSE, HNX, UPCOM) để tiết kiệm tài nguyên.
  * Chọn các ngày bỏ qua (`ignoredDaysOfWeek` - thường là Thứ Bảy & Chủ Nhật).
  * Gọi API: `updateSchedulerSettings` gửi request PUT cập nhật thông số lập lịch trên backend.
* **Đồng bộ thủ công**: Hàm `handleTriggerSync` gọi API `triggerSync` kích hoạt đồng bộ dữ liệu ngay lập tức từ nhà cung cấp dữ liệu (ví dụ: các nguồn API tài chính như SSI, Cafef, Vietstock hoặc các nguồn dữ liệu nước ngoài).

### 3. Tự động hóa Báo cáo Phân tích AI (AI Report Scheduler)
* **Pre-generated Reports**: Báo cáo phân tích AI không được tạo trực tiếp theo yêu cầu (on-the-fly) do quá trình phân tích kỹ thuật và xử lý ngôn ngữ tự nhiên (NLP) tin tức tốn nhiều thời gian và tài nguyên CPU/GPU. Thay vào đó, báo cáo được **tạo sẵn (pre-generated)** và lưu trữ dưới dạng cache trong Database và file vật lý **.docx**.
* **Cron Expression**: Admin thiết lập lập lịch tạo báo cáo tự động qua biểu thức Cron tiêu chuẩn (ví dụ: `0 6 * * 1-5` - lúc 6:00 sáng từ thứ Hai đến thứ Sáu hàng tuần).
* **Gọi API cập nhật cấu hình**: Hàm `handleUpdateAnalysisScheduler` gọi API `updateAnalysisSchedulerSettings`.
* **Kích hoạt tức thì**: Nút "Generate All Now" gọi `triggerAnalysisReport` để chạy ngay tiến trình tạo báo cáo cho toàn bộ các mã mà không cần chờ đến khung giờ lập lịch.

---

## 3. Các API Endpoints liên quan

| Method | Endpoint | Mô tả |
| :--- | :--- | :--- |
| **GET** | `/api/market-data/symbols` | Lấy danh sách mã chứng khoán đăng ký theo dõi |
| **POST** | `/api/market-data/symbols` | Thêm mới một mã chứng khoán theo dõi |
| **DELETE** | `/api/market-data/symbols/{symbol}` | Xóa mã chứng khoán khỏi danh mục theo dõi |
| **GET** | `/api/market-data/quotes/batch` | Lấy thông tin giá khớp (Quotes) theo lô |
| **POST** | `/api/market-data/sync` | Kích hoạt đồng bộ giá thị trường thủ công từ nguồn dữ liệu đối tác |
| **PUT** | `/api/market-data/scheduler-settings` | Cập nhật cấu hình bộ lập lịch đồng bộ giá thị trường |
| **PUT** | `/api/predictive-analytics/scheduler-settings` | Cập nhật cấu hình bộ lập lịch phân tích báo cáo AI |
| **POST** | `/api/predictive-analytics/reports/generate` | Kích hoạt tác vụ bất đồng bộ tạo báo cáo AI ngay lập tức |

---

## 4. Câu Hỏi Thường Gặp (FAQ) & Kịch Bản Phản Biện Dự Án

Dưới đây là các câu hỏi thường gặp liên quan đến độ trễ, lưu trữ và thiết kế tối ưu hệ thống dữ liệu tài chính phục vụ phản biện:

### Q1: Tại sao hệ thống sử dụng cơ chế Polling (12 giây/lần) từ phía Client để cập nhật giá thay vì kết nối WebSocket thời gian thực?
* **Trả lời**: WebSocket thích hợp cho các ứng dụng giao dịch tần suất cao (Day Trading) nhưng đòi hỏi duy trì kết nối liên tục, tốn băng thông và khó tối ưu hóa bộ nhớ đệm (Cache) trên Server khi có hàng nghìn client truy cập. 
* Đối với hệ thống quản lý quỹ đầu tư (SmartFund), chu kỳ cập nhật giá 12 giây là hoàn toàn đáp ứng tốt nhu cầu theo dõi giá danh mục đầu tư. Việc sử dụng HTTP Batch Polling giúp dễ dàng triển khai cache trên Gateway/Reverse Proxy (như Nginx/Cloudflare), giảm tải đáng kể cho Database và server chính khi số lượng người dùng đồng thời tăng cao.

### Q2: Tại sao báo cáo phân tích AI cần được tạo sẵn (Pre-generated) thay vì tạo theo thời gian thực (On-the-fly) khi người dùng yêu cầu?
* **Trả lời**: Tiến trình tạo báo cáo phân tích AI rất nặng nề, bao gồm nhiều công đoạn:
  1. Gọi API thu thập lịch sử giá (Historical Quotes) và tính toán hàng loạt chỉ báo kỹ thuật (SMA, EMA, RSI, MACD...).
  2. Thu thập và xử lý các bài báo/tin tức gần nhất liên quan đến mã chứng khoán, thực hiện phân tích cảm xúc (Sentiment Analysis).
  3. Gửi prompt tích hợp dữ liệu lên Mô hình ngôn ngữ lớn (LLM) hoặc chạy mô hình dự đoán để đưa ra khuyến nghị.
* Quy trình này mất từ 30 đến 90 giây tùy thuộc vào độ trễ của API bên thứ ba. Nếu tạo theo thời gian thực, request HTTP sẽ bị timeout và làm quá tải hệ thống nếu có nhiều người dùng cùng bấm nút xem báo cáo cùng một lúc. Do đó, hệ thống chọn phương pháp tạo sẵn (Pre-generation) theo lịch trình (cron job) hoặc xếp hàng đợi bất đồng bộ (Queue) khi Admin trigger thủ công. Người dùng xem báo cáo sẽ truy xuất trực tiếp từ Cache DB/Storage, phản hồi tức thì dưới 100ms.

### Q3: Tác dụng thực tế của việc cấu hình thời gian bắt đầu/kết thúc hoạt động (Start/End Time UTC) và ngày bỏ qua của Bộ lập lịch là gì?
* **Trả lời**: Thị trường chứng khoán Việt Nam chỉ giao dịch từ thứ Hai đến thứ Sáu, trong khung giờ từ 9:00 đến 15:00 hàng ngày (không bao gồm ngày lễ).
* Việc cấu hình thời gian chạy tự động (ví dụ: chỉ chạy trong khung giờ giao dịch đã quy đổi sang UTC) và bỏ qua thứ Bảy, Chủ Nhật giúp hệ thống tiết kiệm tài nguyên mạng, giảm số lượng request không cần thiết tới nhà cung cấp dữ liệu tài chính đối tác, tránh lãng phí chi phí API hoặc bị giới hạn băng thông (Rate limit).

### Q4: Nếu nhà cung cấp dữ liệu thị trường bên thứ ba bị gián đoạn dịch vụ (Outage), hệ thống xử lý thế nào để không ảnh hưởng đến trải nghiệm người dùng?
* **Trả lời**: 
  * Backend lưu trữ phiên bản dữ liệu thị trường thành công gần nhất (Last Known Good Value) trong Database. Khi API của bên thứ ba bị lỗi, hệ thống sẽ trả về dữ liệu cũ đã lưu và kèm theo thuộc tính đánh dấu thời điểm cập nhật lần cuối (`lastUpdatedAt`).
  * Giao diện người dùng sẽ hiển thị cảnh báo nhỏ dạng "Dữ liệu thị trường cập nhật chậm do lỗi kết nối" thay vì làm lỗi toàn bộ trang web hoặc trả về giá bằng 0.
  * Bộ lập lịch (Scheduler) tích hợp cơ chế thử lại (Retry with exponential backoff) để tự động khôi phục kết nối ngay khi dịch vụ của đối tác hoạt động trở lại.

