# CHƯƠNG 5: ĐÁNH GIÁ VÀ KẾT LUẬN (EVALUATION & CONCLUSION)

## 5.1 Kết quả đạt được

Trải qua quá trình nghiên cứu, thiết kế và phát triển, đồ án **"Xây dựng Hệ thống Quản lý Quỹ đầu tư thông minh tích hợp Trí tuệ Nhân tạo (SFMS)"** đã hoàn thành xuất sắc các mục tiêu đề ra ban đầu, đóng góp vào cả hai phương diện học thuật và thực tiễn kỹ thuật phần mềm:

### 5.1.1 Về mặt kỹ thuật hệ thống
*   **Chuyển đổi thành công sang Microservices**: Hệ thống đã chứng minh được sự ưu việt của việc sử dụng API Gateway kết hợp với các dịch vụ lõi độc lập. Sự cố ở một thành phần (ví dụ: module AI) hoàn toàn không ảnh hưởng đến khả năng đăng nhập hay giao dịch chứng chỉ quỹ của người dùng.
*   **Tích hợp đa ngôn ngữ lập trình hiệu quả**: Việc áp dụng .NET 10 cho các giao dịch cần độ chính xác cao và Python (FastAPI) cho các thuật toán học máy phức tạp đã tận dụng được tối đa thế mạnh của từng nền tảng, tạo nên một hệ sinh thái kỹ thuật đồng bộ.

### 5.1.2 Về mặt giá trị nghiệp vụ
*   **Tối ưu hóa nguồn lực nhân sự quỹ**: Các quy trình thủ công như xét duyệt eKYC, chốt số liệu giá cổ phiếu từ sở giao dịch, hay tính toán NAV cuối ngày đã được tự động hóa hoàn toàn.
*   **Nâng cao trải nghiệm nhà đầu tư**: Tính năng Financial RAG và Sentiment Analysis giúp những nhà đầu tư thiếu chuyên môn tài chính sâu có thể dễ dàng hiểu được các báo cáo phức tạp của quỹ và kịp thời nắm bắt xu hướng thị trường thông qua Chatbot.

## 5.2 Hạn chế của hệ thống

Bên cạnh các kết quả đạt được, phiên bản hiện tại của SFMS vẫn còn tồn tại một số hạn chế nhất định do giới hạn về nguồn lực và thời gian nghiên cứu:
*   **Chưa hoàn thiện Multi-tenancy**: Mặc dù ABP Framework có sẵn cơ chế đa khách thuê (Multi-tenancy) để nhiều Công ty quản lý quỹ cùng sử dụng trên một máy chủ, nhưng phần đồng bộ dữ liệu đa khách thuê sang các dịch vụ Python AI vẫn đang trong giai đoạn cấu hình (Configuration Only), chưa lọc dữ liệu cách ly hoàn toàn theo Tenant ID ở phía AI.
*   **Chi phí vận hành mô hình AI cao**: Hiện tại, tính năng RAG đang sử dụng phần cứng tiêu chuẩn để nhúng (Embedding) văn bản. Nếu triển khai cho hàng chục nghìn người dùng truy vấn đồng thời, hệ thống sẽ gặp hiện tượng nghẽn cổ chai (bottleneck) ở lớp xử lý LLM (Large Language Model) trừ khi được trang bị các máy chủ GPU đắt tiền.
*   **Tốc độ GraphRAG (nếu có)**: Các cấu trúc đồ thị tri thức tuy chính xác hơn nhưng yêu cầu thời gian sinh (Build Time) lâu, làm chậm quá trình nạp tài liệu mới vào hệ thống.

## 5.3 Hướng phát triển trong tương lai

Từ các điểm hạn chế đã phân tích, đồ án mở ra một số hướng phát triển đầy tiềm năng để hoàn thiện hệ thống SFMS thành một sản phẩm công nghệ tài chính (Fintech) có thể thương mại hóa:
1.  **Phát triển Ứng dụng Di động (Mobile App)**: Sử dụng React Native hoặc Flutter để xây dựng ứng dụng di động trên nền tảng iOS/Android, kế thừa toàn bộ hệ thống API Gateway có sẵn để giúp nhà đầu tư giao dịch dễ dàng hơn mọi lúc mọi nơi.
2.  **Ứng dụng Công nghệ Blockchain**: Ghi nhận toàn bộ các lịch sử giao dịch Chứng chỉ quỹ và sổ cái kế toán (Ledger) lên một Private Blockchain. Điều này giải quyết hoàn toàn bài toán về sự minh bạch, chống gian lận và tạo niềm tin tuyệt đối cho các cổ đông.
3.  **Hoàn thiện Multi-Tenancy**: Sửa đổi toàn bộ hệ thống lưu trữ của Python Services và Message Broker (RabbitMQ) để tự động nhận dạng và phân tách dữ liệu cho các công ty quản lý quỹ khác nhau (Tenant), tiến tới kinh doanh mô hình phần mềm dưới dạng dịch vụ (Software as a Service - SaaS).

---

## TÀI LIỆU THAM KHẢO

1.  **ABP Framework Documentation**, _"Mastering ABP Framework"_. Volosoft (2024).
2.  **Microsoft Learn**, _".NET Microservices: Architecture for Containerized .NET Applications"_. (2025).
3.  **Lewis Tunstall, Leandro von Werra, Thomas Wolf**, _"Natural Language Processing with Transformers"_. O'Reilly Media (2022).
4.  **LangChain Documentation**, _"Retrieval-Augmented Generation (RAG)"_.
5.  **Luật Chứng khoán Việt Nam**, _"Nghị định quy định chi tiết thi hành một số điều của Luật Chứng khoán về quỹ đầu tư chứng khoán"_.

*(Các tài liệu tham khảo cụ thể sẽ được chuẩn hóa format ở bản MS Word cuối cùng).*
