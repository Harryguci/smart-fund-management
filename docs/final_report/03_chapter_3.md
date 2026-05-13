# CHƯƠNG 3: PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG (ANALYSIS & DESIGN)

## 3.1 Phân tích yêu cầu

Hệ thống SFMS được thiết kế nhằm đáp ứng cả nhu cầu của người dùng cuối (Nhà đầu tư) và đơn vị vận hành (Quản trị viên quỹ).

### 3.1.1 Yêu cầu chức năng
*   **Quản lý Nhà đầu tư**: Cho phép đăng ký tài khoản mới, thực hiện quy trình eKYC (xác thực khuôn mặt và giấy tờ), cập nhật thông tin cá nhân và quản lý số dư (Fund Balance).
*   **Quản lý Danh mục & Giao dịch**: Đặt lệnh mua/bán Chứng chỉ quỹ (CCQ). Hiển thị trực quan dữ liệu giá từ thị trường (VnStock).
*   **Kế toán quỹ (NAV Calculation)**: Tự động tổng hợp dữ liệu giao dịch và cập nhật NAV mỗi cuối ngày dựa trên sự biến động của giá tài sản trên sàn chứng khoán.
*   **Trợ lý AI & Phân tích**: Cung cấp Chatbot (RAG) giúp nhà đầu tư hỏi đáp trực tiếp về tài liệu quỹ. Hiển thị báo cáo tự động về chỉ số cảm xúc thị trường (Sentiment Index) hằng ngày.

### 3.1.2 Yêu cầu phi chức năng
*   **Hiệu năng**: Hệ thống tính toán NAV không được vượt quá 10 phút để xử lý cho 10.000 tài khoản. Các phản hồi từ API Gateway phải dưới 200ms.
*   **Tính sẵn sàng và bảo mật**: Áp dụng cơ chế JWT thông qua chuẩn OIDC. Mật khẩu phải được băm (hash). Microservices được thiết kế không có trạng thái (stateless) để dễ dàng triển khai đa bản sao (horizontal scaling).

## 3.2 Sơ đồ Use Case

Sơ đồ Use Case của hệ thống được chia làm hai nhóm đối tượng tác nhân (Actor) chính:

**1. Tác nhân Nhà đầu tư (Investor):**
*   Đăng ký / Đăng nhập hệ thống.
*   Thực hiện eKYC để kích hoạt tài khoản giao dịch.
*   Tra cứu thông tin Quỹ, Biến động giá, Tin tức thị trường.
*   Trò chuyện với AI Chatbot tài chính (RAG).
*   Đặt lệnh Mua (Subscription) / Bán (Redemption) CCQ.

**2. Tác nhân Quản trị viên (Admin/Operator):**
*   Quản lý danh sách Nhà đầu tư và Trạng thái eKYC.
*   Xác nhận các khoản thanh toán giao dịch.
*   Chạy tiến trình (Trigger) tính toán Kế toán quỹ (NAV) thủ công hoặc tự động.
*   Đăng tải tài liệu Quỹ (Bản cáo bạch) vào hệ thống (để AI trích xuất vector).
*   Giám sát hạn mức rủi ro danh mục (Compliance).

*[CHÈN HÌNH ẢNH SƠ ĐỒ USE CASE TỔNG QUÁT Ở ĐÂY]*

## 3.3 Thiết kế luồng xử lý (Sequence/Activity Diagrams)

Để làm rõ nguyên lý hoạt động của nền tảng SFMS, dưới đây là đặc tả các luồng nghiệp vụ phức tạp nhất thông qua sơ đồ tuần tự (Sequence Diagram).

### 3.3.1 Luồng thực hiện và phê duyệt eKYC
Quy trình định danh khách hàng điện tử yêu cầu sự kết hợp giữa hệ thống Identity và dịch vụ EkycService chuyên biệt.
1. Khách hàng tải lên ảnh CCCD/CMND và ảnh chụp khuôn mặt qua Frontend.
2. Frontend gọi qua API Gateway đến **EkycService**.
3. EkycService xử lý nhận diện AI, so khớp ảnh chụp và thông tin OCR trên giấy tờ.
4. Nếu hợp lệ, EkycService phát ra sự kiện `EkycVerifiedEvent` lên RabbitMQ.
5. **InvestorProfileService** (Microservice khác) bắt được sự kiện này, tiến hành cập nhật trạng thái hồ sơ tài khoản thành "Đã xác thực" (Active).

*[CHÈN HÌNH ẢNH SƠ ĐỒ SEQUENCE LUỒNG EKYC Ở ĐÂY]*

### 3.3.2 Luồng truy vấn AI Chatbot với Financial RAG
Đây là chức năng mang lại giá trị gia tăng lớn nhất cho trải nghiệm đầu tư thông minh.
1. Nhà đầu tư đặt câu hỏi liên quan đến tài chính/quỹ thông qua giao diện Chatbot.
2. API Gateway chuyển request đến **FinancialRAGService** (Python FastAPI).
3. Service này sử dụng mô hình học máy để chuyển câu hỏi văn bản thành Vector (Embedding).
4. Thực hiện lệnh truy vấn tương đồng (Cosine Similarity) vào cơ sở dữ liệu **pgvector** để lấy ra các đoạn văn bản tài liệu Quỹ có liên quan nhất.
5. Ghép câu hỏi gốc và ngữ cảnh vừa tìm được, gửi lên Mô hình ngôn ngữ (LLM) để tổng hợp ra câu trả lời cuối cùng và trả về cho Frontend.

*[CHÈN HÌNH ẢNH SƠ ĐỒ SEQUENCE LUỒNG RAG Ở ĐÂY]*

### 3.3.3 Luồng tính toán NAV (Net Asset Value) cuối ngày
1. Job Schedule (Cron) tại **AccountingService** kích hoạt vào cuối phiên giao dịch hằng ngày.
2. AccountingService gọi sang **MarketDataService** để kéo thông tin giá chốt phiên của tất cả các cổ phiếu đang nằm trong danh mục quỹ.
3. AccountingService gọi sang **FundBalanceService** để lấy thông tin tổng nợ hiện tại.
4. Hệ thống thực hiện công thức tính `(Tổng Tài Sản - Tổng Nợ) / Số lượng CCQ phát hành` và lưu kết quả NAV vào cơ sở dữ liệu Kế toán.

*[CHÈN HÌNH ẢNH SƠ ĐỒ SEQUENCE LUỒNG TÍNH NAV Ở ĐÂY]*

## 3.4 Thiết kế Cơ sở dữ liệu

Thay vì sử dụng một CSDL trung tâm phình to gây nghẽn cổ chai (bottleneck), SFMS sử dụng cơ chế **Database-per-service**:
*   `IdentityDB`: Chứa bảng User, Roles, Tokens phục vụ phân quyền.
*   `InvestorProfileDB`: Chứa thông tin hồ sơ `Investors`, `BankAccounts`, `IdentityDocuments`.
*   `TradingDB`: Quản lý các lệnh `Orders`, lịch sử giao dịch.
*   `AccountingDB`: Lưu trữ lịch sử `NavRecords`, sổ cái (ledger).
*   `AiIntelligenceDB` (PostgreSQL với extension pgvector): Lưu trữ bảng `Documents`, `DocumentChunks` cùng với trường kiểu Vector nhúng.

Sự tách biệt này buộc hệ thống phải tuân thủ nguyên tắc Eventual Consistency (Nhất quán cuối) giữa các CSDL, sử dụng Message Broker để đồng bộ dữ liệu chéo thay vì Join trực tiếp giữa các bảng.

*[CHÈN HÌNH SƠ ĐỒ ERD (ENTITY RELATIONSHIP DIAGRAM) CỦA CÁC DB QUAN TRỌNG Ở ĐÂY]*

## 3.5 Kiến trúc hệ thống tổng quát

Kiến trúc phần mềm SFMS được thiết kế theo hướng phân tán:

1. **Presentation Layer (Frontend)**: Ứng dụng Next.js kết nối HTTP(s) chuẩn REST.
2. **API Gateway Layer**: Unified API Gateway (cổng `localhost:5000`) là điểm tiếp nhận duy nhất.
3. **Business Microservices (.NET)**: Bao gồm IdentityService, InvestorProfileService, TradingService, AccountingService. Mỗi dịch vụ tự cô lập theo chuẩn DDD (Domain-Driven Design).
4. **AI Intelligence Microservices (Python)**: Gồm SentimentAnalysisService, PredictiveAnalyticsService, RAGService độc lập, tối ưu cho xử lý dữ liệu nặng.
5. **Infrastructure Layer**: Bao gồm hệ quản trị CSDL (PostgreSQL), Redis cho bộ nhớ đệm (Cache) tốc độ cao, và RabbitMQ làm trục xương sống trao đổi bản tin không đồng bộ giữa các Microservices.

*[CHÈN HÌNH ẢNH SƠ ĐỒ KIẾN TRÚC HỆ THỐNG MICROSERVICES Ở ĐÂY]*
