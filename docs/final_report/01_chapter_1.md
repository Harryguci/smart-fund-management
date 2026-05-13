# CHƯƠNG 1: MỞ ĐẦU (INTRODUCTION)

## 1.1 Lý do chọn đề tài

Trong bối cảnh nền kinh tế số phát triển mạnh mẽ, thị trường tài chính và chứng khoán tại Việt Nam đang chứng kiến sự bùng nổ về số lượng nhà đầu tư cá nhân và tổ chức tham gia vào các quỹ đầu tư. Điều này kéo theo khối lượng dữ liệu giao dịch khổng lồ và yêu cầu các công ty quản lý quỹ phải xử lý thông tin một cách nhanh chóng, chính xác. Tuy nhiên, nhiều quy trình nghiệp vụ quan trọng trong quản lý quỹ hiện nay như định danh khách hàng, quản lý danh mục, và đặc biệt là tính toán Giá trị tài sản ròng (Net Asset Value - NAV) vẫn còn phụ thuộc vào các công cụ truyền thống, tốn nhiều thời gian và dễ xảy ra sai sót.

Đồng thời, sự tiến bộ của Trí tuệ Nhân tạo (AI), đặc biệt là Xử lý ngôn ngữ tự nhiên (NLP) và các mô hình học sâu, đã mở ra cơ hội lớn cho việc tự động phân tích dữ liệu tài chính. Tuy nhiên, việc áp dụng AI một cách bài bản vào một hệ thống lõi (core system) dành riêng cho quỹ đầu tư vẫn còn nhiều khoảng trống. Các hệ thống dạng khối (Monolith) cũ gặp khó khăn khi cần mở rộng quy mô (scale) hoặc tích hợp các thuật toán học máy phức tạp.

Xuất phát từ những bài toán thực tiễn nêu trên, em quyết định chọn đề tài **"Xây dựng Hệ thống Quản lý Quỹ đầu tư thông minh tích hợp Trí tuệ Nhân tạo (Smart Fund Management System - SFMS)"**. Việc xây dựng hệ thống trên kiến trúc Microservices hiện đại kết hợp với các công cụ AI không chỉ giúp tự động hóa quy trình nghiệp vụ chuyên sâu, mà còn nâng cao năng lực cạnh tranh cho các công ty quản lý quỹ thông qua việc cung cấp các công cụ phân tích thị trường tức thời.

## 1.2 Mục tiêu của đề tài

### 1.2.1 Mục tiêu về sản phẩm
*   **Xây dựng thành công nền tảng SFMS**: Hoàn thiện một hệ thống phần mềm có thể chạy thực tế, phân chia rõ ràng các module nghiệp vụ: Quản lý Nhà đầu tư (Investor Management), Kế toán quỹ (Accounting/NAV), và Trí tuệ Nhân tạo (AI Intelligence).
*   **Số hóa quy trình vận hành**: Tự động hóa quy trình đăng ký và định danh khách hàng điện tử (eKYC); tự động hóa công tác tính toán NAV hằng ngày theo chuẩn kế toán quỹ.
*   **Tích hợp năng lực AI**: Đưa vào sử dụng các mô hình AI phục vụ dự báo giá (Price Forecasting), phân tích cảm xúc tin tức (Sentiment Analysis) và Chatbot hỗ trợ đọc hiểu tài liệu quỹ (Financial RAG).

### 1.2.2 Mục tiêu về kỹ thuật
*   **Làm chủ kiến trúc Microservices**: Phân tích, thiết kế và triển khai thành công hệ thống dưới dạng các dịch vụ độc lập, giao tiếp với nhau thông qua API Gateway và hệ thống hướng sự kiện (RabbitMQ Message Broker).
*   **Làm chủ công nghệ Backend hiện đại**: Ứng dụng thành thạo .NET 10 cùng ABP Framework cho các dịch vụ đòi hỏi Domain-Driven Design (DDD), và ASP.NET Core Minimal APIs cho các dịch vụ cần độ trễ thấp.
*   **Áp dụng công nghệ AI tiên tiến**: Ứng dụng Python (FastAPI) vào việc triển khai mô hình học sâu, làm quen với cơ sở dữ liệu vector (pgvector) để thực hiện Retrieval-Augmented Generation (RAG).

## 1.3 Đối tượng và phạm vi nghiên cứu

### 1.3.1 Đối tượng nghiên cứu
*   **Người dùng cuối (End-users)**: Nhà đầu tư cá nhân và tổ chức muốn mua/bán Chứng chỉ quỹ (CCQ), tra cứu biến động thị trường và quản lý tài sản.
*   **Đội ngũ vận hành (Admin/Operators)**: Các chuyên viên quản lý quỹ, kiểm soát viên tuân thủ (Compliance), và nhân viên kế toán quỹ.

### 1.3.2 Phạm vi của đồ án
*   **Phạm vi chức năng**: 
    *   Tập trung hoàn thiện các tính năng cốt lõi: Mở tài khoản eKYC, đặt lệnh mua/bán CCQ, quản lý số dư (Fund Balance) và duyệt tự động hạn mức.
    *   Hoàn thiện mô-đun Trí tuệ nhân tạo (Sentiment Analysis, Predictive Analytics, Financial RAG).
*   **Giới hạn đề tài**:
    *   Hệ thống mô phỏng việc thanh toán qua cổng giả lập, chưa tích hợp kết nối trực tiếp đến ngân hàng thực tế do rào cản về bảo mật và pháp lý.
    *   Dữ liệu thị trường được lấy thực tế thông qua tích hợp API VnStock, tập trung vào thị trường chứng khoán Việt Nam.

## 1.4 Phương pháp nghiên cứu

Để thực hiện thành công đồ án, các phương pháp nghiên cứu sau đã được áp dụng:

*   **Phương pháp khảo sát và phân tích thực tiễn**: Tìm hiểu, thu thập tài liệu về nghiệp vụ quản lý quỹ, cách thức tính toán NAV, và quy trình eKYC chuẩn mực tại các công ty quản lý tài sản tại Việt Nam.
*   **Phương pháp nghiên cứu lý thuyết**: Nghiên cứu tài liệu học thuật và kỹ thuật từ các nguồn uy tín về Kiến trúc Microservices (Microservices Architecture Pattern), Domain-Driven Design (DDD) trong .NET, và các kỹ thuật Xử lý ngôn ngữ tự nhiên (NLP) phục vụ cho tài chính.
*   **Phương pháp phát triển phần mềm Agile**: Áp dụng chu trình phát triển phần mềm lặp lại (Iterative) và linh hoạt. Chia hệ thống thành nhiều dịch vụ nhỏ (services), triển khai và kiểm thử từng phần (Identity, Market Data, AI Pipelines) trước khi ghép nối lại qua API Gateway.
*   **Phương pháp thực nghiệm và đánh giá**: Triển khai hệ thống lên môi trường Docker container, tiến hành gọi API để kiểm thử tính đúng đắn của công thức tính NAV và đánh giá thời gian phản hồi (latency) của các mô hình AI RAG.
