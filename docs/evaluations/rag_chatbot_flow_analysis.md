# Phân Tích Tính Năng Chatbot RAG (Financial RAG Service)

Tài liệu này phân tích chi tiết kiến trúc và luồng dữ liệu của tính năng Trợ lý ảo / Chatbot RAG (Retrieval-Augmented Generation) trên hệ thống SmartFund. Tính năng này cho phép cả Nhà đầu tư (Investor) và Quản trị viên (Admin) truy vấn thông tin tài chính, số dư và báo cáo bằng ngôn ngữ tự nhiên với độ chính xác cao nhờ tích hợp dữ liệu hệ thống thời gian thực.

---

## 1. Tổng Quan Luồng Đi Của Dữ Liệu (Mermaid Sơ Đồ Luồng)

Quy trình xử lý một câu hỏi RAG kết hợp thông minh giữa việc trích xuất tài liệu dạng phi cấu trúc (Unstructured Documents) và truy vấn dữ liệu có cấu trúc thời gian thực (Structured Live Context) từ các dịch vụ khác của hệ thống.

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng (Admin / Investor)
    participant FE as Frontend (Next.js)
    participant RAG as FinancialRAGService (FastAPI - Python)
    participant Service as Các Dịch Vụ Hệ Thống (Trading, Balance, Market)
    participant VectorDB as Vector Database (Chứa Document Chunks)
    participant LLM as LLM Provider (Gemini / OpenAI API)

    User->>FE: Nhập câu hỏi (Ví dụ: "Lợi nhuận quỹ FPT của tôi hiện tại là bao nhiêu?")
    FE->>RAG: POST /api/rag/v1/query (Câu hỏi + Context UI)

    Note over RAG: PHẦN 1: ROUTING & THU THẬP BỐI CẢNH ĐỘNG (LIVE CONTEXT)
    RAG->>RAG: Phân tích Ý định (Routing), Ngôn ngữ & Trích xuất ngày tháng
    
    alt Nếu là Investor hỏi về tài sản của họ
        RAG->>Service: Gọi API lấy số dư ví và chứng chỉ sở hữu (Balance Service)
    else Nếu là Admin hỏi về danh mục quỹ
        RAG->>Service: Gọi API lấy chi tiết danh mục, lãi/lỗ (Portfolio & Trading Service)
    end
    RAG->>Service: Gọi API lấy giá thị trường và tin tức mới nhất (Market Data Service)
    Service-->>RAG: Trả về dữ liệu dạng cấu trúc (JSON)
    RAG->>RAG: Chuẩn hóa dữ liệu JSON thành văn bản ngữ cảnh (Structured Context Texts)

    Note over RAG,VectorDB: PHẦN 2: TRUY VẤN TÀI LIỆU DẠNG PHI CẤU TRÚC (VECTOR RETRIEVAL)
    RAG->>RAG: Sinh Embedding Vector cho câu hỏi của người dùng
    RAG->>VectorDB: Thực hiện tìm kiếm tương đồng (Semantic Search) trên các tài liệu đã tải lên
    VectorDB-->>RAG: Trả về các đoạn tài liệu khớp nhất (Snippets) kèm độ tương đồng (Score)

    Note over RAG,LLM: PHẦN 3: TỔNG HỢP VÀ THẾ HỆ TRẢ LỜI (GENERATION)
    RAG->>RAG: Gộp [Ngữ cảnh hệ thống thực tế] + [Đoạn tài liệu trích xuất] + [Câu hỏi gốc] vào Prompt
    RAG->>LLM: Gửi Prompt yêu cầu tạo câu trả lời
    LLM-->>RAG: Trả về câu trả lời bằng ngôn ngữ tự nhiên (Answer)
    RAG->>RAG: Log truy vấn phục vụ Audit & Đánh giá hiệu năng
    RAG-->>FE: Trả về RagAnswerResponse (Câu trả lời + Danh sách nguồn tham chiếu)
    FE-->>User: Hiển thị câu trả lời trực quan trên giao diện chat
```

---

## 2. Chi Tiết Các Bộ Phận & Code References

### 1. Bộ Điều Phối Truy Vấn (Query Orchestrator)
* **File nguồn**: [query_orchestrator.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/FinancialRAGService/app/services/query_orchestrator.py).
* **Luồng xử lý chính (`execute_fund_query`)**:
  * **Xác định ngôn ngữ phản hồi**: Hàm `resolve_response_language` đảm bảo câu trả lời khớp với ngôn ngữ người dùng hỏi (Tiếng Việt/Tiếng Anh).
  * **Routing & Phân tích Ý định**: Hàm `effective_document_focus` phân tích xem câu hỏi hướng vào tài liệu tĩnh (như điều lệ quỹ, PDF tải lên) hay dữ liệu động (như số dư ví, giá cổ phiếu, danh mục đầu tư).
  * **Thu thập bối cảnh động (Live Context Injection)**:
    * Nếu là **Admin**: Gọi `fetch_portfolio_context_text` lấy tình hình lãi lỗ danh mục từ Trading Service; gọi `fetch_fund_nav_history_summary_text` lấy lịch sử NAV.
    * Nếu là **Investor**: Gọi `fetch_investor_holdings_context_text` lấy số dư ví và số lượng chứng chỉ quỹ thực tế đang nắm giữ.
    * Thu thập thông tin giá thị trường hiện tại (`fetch_market_context_texts`) và tin tức thị trường tương ứng (`fetch_etl_news_context_texts` / `fetch_news_context_texts`).

### 2. Tìm Kiếm Ngữ Cảnh & So Khớp Tài Liệu (Retrieval)
* **File nguồn**: [rag_service.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/FinancialRAGService/app/services/rag_service.py).
* **Cách hoạt động**:
  * Đối với các câu hỏi về tài liệu (PDF, báo cáo hoạt động quỹ):
    * Hệ thống sử dụng [embedding_service.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/FinancialRAGService/app/services/embedding_service.py) để chuyển câu hỏi thành vectơ số hóa.
    * Thực hiện tìm kiếm Vector (Semantic Search) trên cơ sở dữ liệu Postgres (PGVector) hoặc Elasticsearch để tìm các đoạn tài liệu (chunks) có ý nghĩa tương tự.
    * Gộp các nguồn này lại qua hàm `_merge_sources` để tránh trùng lặp tài liệu tham chiếu.

### 3. Tạo Câu Trả Lời (LLM Generation)
* **File nguồn**: [llm_service.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/FinancialRAGService/app/services/llm_service.py).
* **Cách hoạt động**:
  * Xây dựng System Prompt định hướng cho LLM đóng vai trò là "Trợ lý phân tích tài chính thông minh của SmartFund".
  * Định dạng thông tin đầu vào một cách rõ ràng: phân tách phần dữ liệu từ hệ thống (ví dụ: Số dư ví hiện tại của User, Danh mục quỹ đầu tư thực tế) và phần dữ liệu tham khảo từ tài liệu.
  * Yêu cầu mô hình chỉ trả lời dựa trên thông tin được cung cấp, không tự ý suy đoán (chống ảo tưởng - Hallucination).

---

## 3. Các API Endpoints liên quan

| Method | Endpoint | Vai trò | Mô tả |
| :--- | :--- | :--- | :--- |
| **POST** | `/api/rag/v1/query` | RAG API | Tiếp nhận câu hỏi, thực hiện RAG và trả về câu trả lời cho người dùng |
| **POST** | `/api/rag/v1/documents` | Admin | Tải lên tài liệu PDF/văn bản quỹ mới để phân mảnh và lưu vào VectorDB |
| **DELETE** | `/api/rag/v1/documents/{id}` | Admin | Xóa tài liệu khỏi hệ thống dữ liệu RAG |

---

## 4. Câu Hỏi Thường Gặp (FAQ) & Kịch Bản Phản Biện Dự Án

Dưới đây là các câu hỏi thường gặp liên quan đến bảo mật thông tin, chống ảo tưởng (Hallucination) và tối ưu hóa tốc độ phản hồi của Chatbot RAG phục vụ phản biện:

### Q1: Làm thế nào để đảm bảo tính an toàn dữ liệu và bảo mật thông tin, ngăn việc một Nhà đầu tư (Investor) hỏi Chatbot về tài sản hoặc số dư của một Nhà đầu tư khác?
* **Trả lời**: Hệ thống áp dụng cơ chế phân quyền ngữ cảnh động (Dynamic Context Isolation):
  * Chatbot RAG không tự ý đọc toàn bộ database để tìm kiếm số dư. Khi người dùng gửi câu hỏi, hệ thống dựa vào token JWT đính kèm trong header để xác định danh tính (`userId`).
  * Trình điều phối RAG (`investor_holdings_context_client.py`) chỉ gọi API lấy số dư của **chính user đang đăng nhập** và chỉ đưa dữ liệu cá nhân này vào ngữ cảnh prompt (Live Context). LLM hoàn toàn không có quyền truy cập hay nhìn thấy bất kỳ dữ liệu nào của người dùng khác, loại bỏ hoàn toàn nguy cơ rò rỉ dữ liệu chéo (Data Leakage).

### Q2: Các mô hình ngôn ngữ lớn (LLM) thường bị lỗi "ảo tưởng" (Hallucination) - tự bịa ra thông tin khi không biết. Làm thế nào để SmartFund kiểm soát được việc Chatbot trả lời sai lệch thông tin tài chính của quỹ?
* **Trả lời**: Hệ thống áp dụng 3 biện pháp kiểm soát nghiêm ngặt:
  1. **Strict Context Constraints**: Trong System Prompt gửi cho LLM, hệ thống quy định rõ: *"Chỉ được phép trả lời dựa trên các dữ liệu ngữ cảnh thực tế được cung cấp bên dưới. Nếu thông tin không có trong ngữ cảnh, hãy trả lời rõ ràng là 'Tôi không tìm thấy thông tin này trong tài liệu hệ thống' và không được tự ý bịa ra số liệu"*.
  2. **Gắn thẻ Nguồn (Source Attribution)**: Câu trả lời trả về cho frontend luôn đi kèm danh sách nguồn trích dẫn (`sources` chứa tên file PDF, số trang, hoặc đường dẫn bài viết). Người dùng có thể đối chiếu trực tiếp nguồn gốc của câu trả lời.
  3. **Ưu tiên dữ liệu có cấu trúc**: Đối với số liệu tính toán (như NAV, lợi nhuận, số dư), RAG nạp trực tiếp giá trị tính toán từ database thông qua API hệ thống thay vì dựa vào việc LLM đọc văn bản tĩnh, đảm bảo độ chính xác tuyệt đối của các con số tài chính.

### Q3: Việc gọi đồng thời nhiều dịch vụ hệ thống (Market Data, Trading, Balance) kết hợp tìm kiếm Vector và gọi LLM API có làm cho tốc độ trả lời của Chatbot bị chậm không?
* **Trả lời**: 
  * Để tối ưu hóa thời gian phản hồi, trình điều phối RAG sử dụng cơ chế xử lý bất đồng bộ (`asyncio.gather`) để gọi song song các API lấy ngữ cảnh động (giá thị trường, tin tức, số dư) thay vì gọi tuần tự (blocking).
  * Đối với LLM, hệ thống có thể cấu hình cơ chế truyền dữ liệu dạng luồng (Streaming Response) giúp hiển thị câu trả lời dạng gõ chữ từng ký tự đến người dùng ngay lập tức, cải thiện đáng kể trải nghiệm người dùng (UX) và giảm cảm giác phải chờ đợi.

