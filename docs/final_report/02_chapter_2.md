# CHƯƠNG 2: CƠ SỞ LÝ THUYẾT (THEORETICAL BACKGROUND)

## 2.1 Tổng quan nghiệp vụ quản lý quỹ

Quỹ đầu tư là một hình thức huy động vốn từ nhiều nhà đầu tư để đầu tư vào các loại tài sản tài chính như cổ phiếu, trái phiếu, hoặc các công cụ phái sinh, nhằm mục đích sinh lời. Quá trình vận hành một quỹ đầu tư đòi hỏi các nghiệp vụ phức tạp, được quy định chặt chẽ bởi pháp luật:

*   **Chứng chỉ quỹ (Fund Certificate - CCQ)**: Là loại chứng khoán xác nhận quyền sở hữu của nhà đầu tư đối với một phần vốn góp của quỹ đại chúng.
*   **eKYC (Electronic Know Your Customer)**: Là quy trình định danh khách hàng điện tử. Thay vì phải đến quầy giao dịch, nhà đầu tư có thể xác thực danh tính thông qua thiết bị di động bằng cách nhận diện khuôn mặt và quét giấy tờ tùy thân.
*   **Giá trị tài sản ròng (Net Asset Value - NAV)**: NAV là thước đo giá trị của một quỹ đầu tư. Nó được tính bằng tổng giá trị tài sản (Assets) trừ đi tổng nợ phải trả (Liabilities) của quỹ đó. Trong quản lý quỹ, việc tính toán NAV (thường là hằng ngày) là thao tác sống còn để xác định giá mua/bán của Chứng chỉ quỹ vào ngày hôm đó.

## 2.2 Kiến trúc Microservices và API Gateway

### 2.2.1 Kiến trúc Microservices
Microservices là một phương pháp kiến trúc phần mềm, trong đó một ứng dụng lớn được xây dựng từ nhiều dịch vụ nhỏ (services) độc lập. Mỗi dịch vụ chạy trong một tiến trình riêng biệt và chịu trách nhiệm cho một chức năng nghiệp vụ cụ thể (ví dụ: Dịch vụ Kế toán, Dịch vụ Định danh).
*   **Ưu điểm**: Cho phép mở rộng (scale) từng dịch vụ độc lập tùy theo tải, áp dụng công nghệ phù hợp nhất cho từng bài toán (ví dụ: dùng .NET cho tính toán giao dịch tài chính tốc độ cao, dùng Python cho AI), và giảm thiểu rủi ro toàn hệ thống bị sập khi một module gặp lỗi.
*   **Mô hình Database-per-service**: SFMS áp dụng mô hình mỗi Microservice sở hữu một cơ sở dữ liệu (PostgreSQL) riêng biệt để đảm bảo tính đóng gói và toàn vẹn dữ liệu.

### 2.2.2 API Gateway
Để giải quyết vấn đề phân mảnh điểm mù giao tiếp giữa client và hàng loạt các dịch vụ nhỏ, hệ thống SFMS triển khai một **API Gateway**. Gateway đóng vai trò như một "cửa ngõ" duy nhất:
*   Định tuyến (Routing) request từ phía Frontend đến đúng Microservice cần thiết ở Backend.
*   Xử lý xác thực (Authentication), phân tích luồng truy cập và giới hạn tốc độ (Rate limiting).

## 2.3 Công nghệ phát triển chính

### 2.3.1 Công nghệ Backend
*   **C# và .NET 10**: Là ngôn ngữ và nền tảng chính để xây dựng các nghiệp vụ cốt lõi của hệ thống nhờ hiệu năng cao và tính ổn định.
*   **ABP Framework**: Một framework phát triển ứng dụng mã nguồn mở trên nền tảng ASP.NET Core, cung cấp sẵn các tính năng chuẩn mực về hệ thống định danh đa khách thuê (Multi-tenancy), phân quyền (Authorization) và kiểm toán (Audit Logging).
*   **Minimal APIs**: Được sử dụng ở các microservice vệ tinh (Market Data, Notification) cần phản hồi cực nhanh mà không yêu cầu cấu trúc lớp phức tạp.
*   **RabbitMQ**: Message broker đóng vai trò trung tâm trong kiến trúc hướng sự kiện (Event-driven Architecture), giúp các service truyền bản tin cho nhau (ví dụ: Dịch vụ Identity gửi thông điệp cho Dịch vụ EKYC) mà không cần gọi API đồng bộ.

### 2.3.2 Công nghệ Trí tuệ Nhân tạo (Python FastAPI)
Để thực thi các mô hình Trí tuệ nhân tạo (AI), Python là ngôn ngữ bắt buộc do hệ sinh thái thư viện phong phú (PyTorch, Transformers, LangChain). Khung **FastAPI** được lựa chọn vì hiệu năng xử lý bất đồng bộ cao để cung cấp các API gọi model dự đoán.

### 2.3.3 Công nghệ Frontend
*   **Next.js 16 (React 19)**: Framework React mạnh mẽ nhất hiện nay, hỗ trợ App Router và Server-Side Rendering (SSR) giúp nâng cao hiệu năng tải trang và bảo mật.
*   **Tailwind CSS & Radix UI**: Bộ công cụ xây dựng giao diện tùy chỉnh nhanh chóng, tạo trải nghiệm thân thiện (UI/UX) cho cả nhà đầu tư và quản trị viên.

## 2.4 Trí tuệ Nhân tạo trong Tài chính (AI in Finance)

Đồ án ứng dụng ba nền tảng công nghệ AI hiện đại nhất vào trong tài chính:

*   **Retrieval-Augmented Generation (RAG)**: Là kỹ thuật kết hợp giữa Khả năng tìm kiếm (Retrieval) và Trí tuệ nhân tạo tạo sinh (Generative AI). Hệ thống RAG trong SFMS sẽ tìm kiếm nội dung trong hàng nghìn trang tài liệu Báo cáo bạch của Quỹ (được mã hóa vector) để trả lời chính xác các câu hỏi của nhà đầu tư, giải quyết vấn đề "ảo giác" (hallucination) của các mô hình LLM.
*   **Phân tích cảm xúc tin tức (Sentiment Analysis) với FinBERT**: FinBERT là mô hình ngôn ngữ dựa trên kiến trúc BERT, được tinh chỉnh (fine-tuned) đặc biệt trên kho dữ liệu từ vựng tài chính. SFMS sử dụng FinBERT để quét các bài báo, nhận diện xu hướng thị trường là Tiêu cực, Tích cực hay Trung lập.
*   **Dự báo chuỗi thời gian (Time-series Forecasting)**: Sử dụng các thuật toán Machine Learning để học các biến động giá trị và dòng tiền trong quá khứ, từ đó đưa ra những gợi ý về việc đăng ký (Subscription) hoặc rút vốn (Redemption) cho ngày tiếp theo.

## 2.5 Cơ sở dữ liệu và Lưu trữ

*   **PostgreSQL**: Hệ quản trị cơ sở dữ liệu quan hệ mã nguồn mở mạnh mẽ, đảm bảo tính ACID cho các giao dịch tài chính.
*   **pgvector**: Một tiện ích mở rộng (extension) của PostgreSQL, cho phép lưu trữ và truy vấn khoảng cách giữa các "vector nhúng" (embeddings). Nó là thành phần cốt lõi để triển khai tìm kiếm bằng AI (Vector Search) cho mô hình RAG.
*   **Redis**: Hệ thống lưu trữ key-value trong bộ nhớ (in-memory), được SFMS sử dụng để lưu cache phiên làm việc và caching dữ liệu giá cổ phiếu lấy từ sàn chứng khoán theo thời gian thực (Real-time Market Data).
