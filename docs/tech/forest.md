Việc tích hợp thêm AI để phân tích và dự báo giá (Price Forecasting) là một bước đi mang tính chiến lược xuất sắc. Nếu như các chức năng trước đây (như quản lý sổ cái, tính NAV) giúp hệ thống SFMS của bạn vận hành **ổn định và minh bạch**, thì tính năng AI Dự báo giá sẽ biến SFMS thành một **trợ lý đầu tư thông minh (Robo-Advisor)**, trực tiếp giúp quỹ tối ưu hóa lợi nhuận.

Tính năng này sẽ phục vụ trực tiếp cho nhóm người dùng là **Chuyên viên Phân tích Đầu tư (Investment Analyst)** và **Giám đốc Quản lý Quỹ (Fund Manager)**, giúp họ thu thập, giải thích dữ liệu và đưa ra các khuyến nghị Mua/Bán/Nắm giữ cổ phiếu, trái phiếu.

Dựa trên kiến trúc AI Intelligence hiện tại (sử dụng Python/FastAPI) và nghiệp vụ phân tích đầu tư, dưới đây là phân tích và danh sách các Use-case cốt lõi mà tính năng này cần đáp ứng:

### Phân tích logic tích hợp AI Dự báo giá vào SFMS

Để AI có thể dự báo giá chính xác, hệ thống SFMS sẽ kết hợp nhiều luồng dữ liệu (Data inputs) có sẵn trong kiến trúc của bạn:

1.  **Dữ liệu lịch sử & Real-time (Time-series Data):** Lấy từ PostgreSQL và Redis.
2.  **Dữ liệu cơ bản (Fundamental Data):** Tận dụng tính năng **Financial RAG** để AI tự động "đọc" báo cáo tài chính PDF, trích xuất các chỉ số doanh thu, lợi nhuận.
3.  **Dữ liệu tâm lý (Alternative Data):** Tận dụng tính năng **Sentiment Analysis** để đánh giá tin tức thị trường tốt/xấu.

---

### Danh sách các Use-case (UC) cho Tính năng AI Phân tích & Dự báo giá

Dưới đây là các Use-case cụ thể được thiết kế theo quy trình làm việc của một Chuyên viên Phân tích Đầu tư:

#### UC1: Dự báo xu hướng giá tài sản (Asset Price Forecasting)

- **Mục đích:** Dự đoán mức giá trong tương lai (ngắn hạn hoặc trung hạn) của một mã cổ phiếu/trái phiếu cụ thể đang nằm trong danh mục theo dõi.
- **Luồng hoạt động:**
  - Chuyên viên nhập một mã chứng khoán (VD: FPT, HPG) vào giao diện AI.
  - Mô hình Machine Learning (được viết bằng Python) phân tích chuỗi thời gian của giá trong quá khứ kết hợp với khối lượng giao dịch.
  - Hệ thống vẽ biểu đồ đường (Line chart) hiển thị đường giá thực tế và vùng "đám mây dự báo" (Forecast Confidence Interval) cho 1 tuần, 1 tháng tới.

#### UC2: Phân tích Định giá Giá trị thực (Automated Fair Value Valuation)

- **Mục đích:** Trả lời câu hỏi: _Mức giá hiện tại trên thị trường đang đắt hay rẻ so với giá trị thực của doanh nghiệp?_
- **Luồng hoạt động:**
  - AI kích hoạt module **Financial RAG** để quét các Báo cáo tài chính PDF gần nhất của doanh nghiệp.
  - AI tự động trích xuất dữ liệu, chạy các mô hình định giá kinh điển (như Chiết khấu dòng tiền - DCF, P/E, P/B).
  - Hệ thống đưa ra một mức "Giá mục tiêu" (Target Price) và so sánh trực tiếp với mức giá thị trường hiện tại trên Redis. Nếu giá thị trường thấp hơn giá trị thực 20%, hệ thống đánh dấu xanh (cơ hội).

#### UC3: Đánh giá tác động Tâm lý thị trường lên giá (Sentiment-Adjusted Price Impact)

- **Mục đích:** Điều chỉnh lại dự báo giá dựa trên các sự kiện hoặc tin tức nóng vừa xảy ra (thiên nga đen, thay đổi vĩ mô).
- **Luồng hoạt động:**
  - Hệ thống liên tục thu thập tin tức tài chính và chạy qua module **Sentiment Analysis** để chấm điểm cảm xúc (Tích cực/Tiêu cực/Trung lập).
  - Nếu phát hiện một tin tức cực kỳ tiêu cực (Ví dụ: Chủ tịch công ty X bị bắt), AI sẽ ngay lập tức tính toán mức độ ảnh hưởng và gạch bỏ mô hình dự báo tăng trưởng cũ, cập nhật lại một kịch bản giá giảm để chuyên viên kịp thời phản ứng.

#### UC4: Cảnh báo tự động và Khuyến nghị Giao dịch (AI Trade Recommendations)

- **Mục đích:** Hỗ trợ chuyên viên ra quyết định và tiến hành thanh lý (thoái vốn) đúng thời điểm.
- **Luồng hoạt động:**
  - Dựa trên kết quả từ UC1 (Dự báo), UC2 (Định giá) và UC3 (Tâm lý), AI tổng hợp lại thành một **Khuyến nghị hành động rõ ràng: MUA (Buy) / BÁN (Sell) / NẮM GIỮ (Hold)**.
  - Hệ thống tự động gửi thông báo (Alert) đến Giám đốc Quỹ: _"Cổ phiếu ABC đã đạt giá mục tiêu dự báo, khuyến nghị chốt lời"_ hoặc _"Dự báo giá mã XYZ sẽ đâm thủng mức cắt lỗ trong 3 ngày tới do tin tức xấu, khuyến nghị bán hạ tỷ trọng"_.

#### UC5: Mô phỏng Kịch bản Danh mục đầu tư (Portfolio Stress Testing)

- **Mục đích:** Đo lường rủi ro của toàn bộ quỹ dựa trên các kịch bản dự báo giá.
- **Luồng hoạt động:**
  - Chuyên viên chọn chức năng "Mô phỏng rủi ro".
  - Hệ thống sử dụng AI để giả lập kịch bản: _Nếu dự báo giá của 5 mã cổ phiếu chiếm tỷ trọng lớn nhất trong quỹ đồng loạt giảm 10%, thì chỉ số NAV của quỹ sẽ bị rớt xuống bao nhiêu?_
  - Từ kết quả mô phỏng, chuyên viên sẽ có cơ sở để tái cơ cấu lại danh mục nhằm bảo vệ tài sản cho các nhà đầu tư quỹ thành viên.

---

**Tóm tắt giá trị:**
Việc đưa bộ Use-cases này vào phân hệ **AI Intelligence** sẽ tạo ra sự kết nối hoàn hảo. Hệ thống SFMS của bạn giờ đây không chỉ giải quyết bài toán "Hậu kiểm" (kế toán, tính NAV ghi nhận những gì đã xảy ra) mà còn giải quyết bài toán "Tiền kiểm" (phân tích, dự báo để chủ động dẫn dắt tương lai tài sản của quỹ).
