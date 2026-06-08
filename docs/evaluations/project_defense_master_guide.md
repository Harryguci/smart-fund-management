# Cẩm Nang Tổng Hợp & Câu Hỏi Phản Biện Dự Án SmartFund (Master Defense Guide)

Tài liệu này đánh giá tổng quan các tài liệu phân tích nghiệp vụ tại [docs/evaluations](file:///D:/Source/SmartFund/docs/evaluations) và tổng hợp bộ câu hỏi phản biện tích hợp cấp dự án phục vụ cho hội đồng bảo vệ/phản biện sản phẩm.

---

## 1. Sơ Đồ Kiến Trúc Luồng Dữ Liệu Tích Hợp (System Integration Flow)

Sơ đồ dưới đây mô tả cách các thành phần trong 12 tài liệu phân tích tương tác và truyền dữ liệu lẫn nhau để tạo nên một hệ sinh thái quản lý quỹ SmartFund khép kín:

```mermaid
graph TD
    %% Tầng Thu thập & Định danh
    Sub1[1. Đăng ký & eKYC] -->|Verify Token| Sub2[2. Investor Profile]
    Sub3[3. Nạp tiền] -->|Cộng số dư| Sub4[4. Ví tiền Investor]

    %% Tầng Dữ liệu thị trường & Tin tức
    Sub5[5. Thu thập Tin tức] -->|Tin tức thô| Sub6[6. Phân tích Cảm xúc - FinBERT]
    Sub7[7. Đồng bộ Giá thị trường] -->|Giá OHLCV & Technicals| Sub8[8. Dự báo Giá AI - Ensemble]
    Sub6 -->|Sentiment Score| Sub8
    
    %% Tầng Khuyến nghị & Quyết định
    Sub8 -->|Trend & Confidence| Sub9[9. Khuyến nghị AI - Buy/Sell/Hold]
    Sub6 -->|Sentiment Score| Sub9
    Sub9 -->|Gợi ý| Sub10[10. Quản lý Lệnh Giao dịch]

    %% Tầng Giao dịch CCQ & Hoạch toán
    Sub4 -->|Thanh toán mua CCQ| Sub11[11. Giao dịch Chứng chỉ Quỹ]
    Sub10 -->|Ghi nhận Khớp lệnh| Sub12[12. Quản lý NAV & Kế toán]
    Sub11 -->|Cập nhật số CCQ lưu hành| Sub12
    Sub12 -->|Giá trị CCQ mới| Sub11

    %% Chatbot RAG
    Sub12 -->|Live Context| Sub13[FastAPI RAG Chatbot]
    Sub4 -->|Live Context| Sub13
    Sub6 -->|Live Context| Sub13
    Sub7 -->|Live Context| Sub13
```

---

## 2. Danh Mục Các Tài Liệu Phân Tích (Evaluations Catalog)

| # | Tài Liệu Phân Tích | Phạm Vi | Link File |
| :--- | :--- | :--- | :--- |
| 1 | **Luồng Nạp Tiền** | PayOS Checkout, VietQR, Đồng bộ & Polling trạng thái | [deposit_flow_analysis.md](file:///D:/Source/SmartFund/docs/evaluations/deposit_flow_analysis.md) |
| 2 | **Đăng Ký & eKYC** | OCR tài liệu, Active Liveness, So khớp khuôn mặt, Đăng ký | [ekyc_registration_flow_analysis.md](file:///D:/Source/SmartFund/docs/evaluations/ekyc_registration_flow_analysis.md) |
| 3 | **Đồng Bộ Dữ Liệu Giá** | Real-time Polling 12s, Lập lịch Scheduler hoạt động theo sàn giao dịch | [market_data_flow_analysis.md](file:///D:/Source/SmartFund/docs/evaluations/market_data_flow_analysis.md) |
| 4 | **Giao Dịch CCQ** | Vòng đời Yêu cầu CCQ (Issuance/Redemption), Maker-Checker, Đối soát | [fund_certificate_transaction_flow.md](file:///D:/Source/SmartFund/docs/evaluations/fund_certificate_transaction_flow.md) |
| 5 | **Quản Lý Lệnh Giao Dịch** | Lệnh giao dịch tài sản (Draft $\rightarrow$ Submitted $\rightarrow$ Executed), Khớp lệnh | [order_management_flow_analysis.md](file:///D:/Source/SmartFund/docs/evaluations/order_management_flow_analysis.md) |
| 6 | **Dự Báo Giá AI** | Ensemble Learning (LSTM + Transformer + DeepSeek + Prophet), Trọng số động | [price_forecasting_flow_analysis.md](file:///D:/Source/SmartFund/docs/evaluations/price_forecasting_flow_analysis.md) |
| 7 | **Khuyến Nghị Giao Dịch AI** | Tổng hợp tín hiệu (Định giá + Dự báo + Cảm xúc), Cơ cấu lại danh mục | [ai_recommendations_flow_analysis.md](file:///D:/Source/SmartFund/docs/evaluations/ai_recommendations_flow_analysis.md) |
| 8 | **RAG Chatbot** | Dynamic Context (Holdings, Portfolio) + Vector Retrieval, Chống ảo tưởng | [rag_chatbot_flow_analysis.md](file:///D:/Source/SmartFund/docs/evaluations/rag_chatbot_flow_analysis.md) |
| 9 | **Phân Tích Cảm Xúc** | FinBERT NLP Model, Cào dữ liệu tin tức, Cache hai cấp độ | [sentiment_analysis_flow_analysis.md](file:///D:/Source/SmartFund/docs/evaluations/sentiment_analysis_flow_analysis.md) |
| 10 | **Quản Lý Báo Cáo AI** | Lập lịch hàng đợi bất đồng bộ (Task Queue), Generator Word .docx | [ai_report_management_flow_analysis.md](file:///D:/Source/SmartFund/docs/evaluations/ai_report_management_flow_analysis.md) |
| 11 | **Quản Lý Kế Toán NAV** | Công thức tính toán NAV ròng, Dồn tích chi phí hàng ngày (Accrual) | [nav_management_flow_analysis.md](file:///D:/Source/SmartFund/docs/evaluations/nav_management_flow_analysis.md) |
| 12 | **Thu Thập Tin Tức** | Crawler Python (FastAPI), Phân loại Ticker, Keyset Pagination | [news_collection_flow_analysis.md](file:///D:/Source/SmartFund/docs/evaluations/news_collection_flow_analysis.md) |

---

## 3. Bộ Câu Hỏi Phản Biện Tích Hợp Hệ Thống (Integrated System Defense Q&A)

Dưới đây là các câu hỏi phản biện mở rộng mang tính liên kết giữa các dịch vụ (Cross-service integration) và quy định pháp lý vận hành hệ thống tài chính:

### Q1: Khi giá tài sản biến động mạnh trên thị trường dẫn đến thay đổi NAV dồn dập, làm thế nào để đảm bảo giá trị chứng chỉ quỹ được cập nhật chính xác cho Investor mà không gây ra tình trạng mua/bán chênh lệch giá (Arbitrage)?
* **Trả lời**: 
  * Hệ thống áp dụng quy tắc **Giá đóng cửa (Closing Price)** và **Khung thời gian khớp lệnh (Cut-off Time)**:
    1. Yêu cầu giao dịch chứng chỉ quỹ gửi trong ngày giao dịch T chỉ được ghi nhận tạm thời.
    2. Giá giao dịch thực tế sẽ không lấy giá trị NAV tính toán tức thời (real-time) mà sử dụng giá NAV tính toán chính thức cuối ngày sau khi thị trường đóng cửa (hoặc theo kỳ công bố NAV).
    3. Mọi yêu cầu gửi sau Cut-off time (ví dụ sau 14:30 ngày T) sẽ tự động bị đẩy sang khớp theo giá NAV công bố của ngày T+1, loại bỏ hoàn toàn khả năng nhà đầu tư lợi dụng giá trị cập nhật chậm của hệ thống để mua/bán chênh lệch giá.

### Q2: Sự liên kết giữa luồng "Quản lý Lệnh Giao Dịch tài sản" của Specialist và luồng "Tính toán NAV" hoạt động như thế nào để đảm bảo số dư tiền mặt của quỹ không bị âm ảo?
* **Trả lời**:
  * Khi Specialist khởi tạo và được phê duyệt một lệnh Mua tài sản (`Approved`), hệ thống lập tức thực hiện **Phong tỏa số dư tiền mặt (Cash Reserve)** tương ứng với giá trị lệnh trong cơ sở dữ liệu kế toán (`Total Liabilities`).
  * Khi tính toán NAV cuối ngày, số tiền phong tỏa này được coi là một khoản nợ dồn tích (Liabilities).
  * Chỉ khi lệnh được ghi nhận khớp lệnh thành công (`Record Execution`), số tiền này mới chính thức bị trừ và chuyển hóa thành tài sản chứng khoán nắm giữ. Nếu lệnh bị hủy (`Cancelled`), tiền phong tỏa sẽ được giải phóng ngay lập tức. Cơ chế này đảm bảo không bao giờ xảy ra tình trạng chi tiêu vượt mức số dư tiền mặt thực tế của quỹ.

### Q3: Tại sao RAG Chatbot cần kết nối thời gian thực (Live Context Client) với các dịch vụ thay vì chỉ tìm kiếm ngữ cảnh trên Vector Database?
* **Trả lời**:
  * Vector Database cực kỳ phù hợp để tìm kiếm các thông tin văn bản phi cấu trúc (ví dụ: Quy chế hoạt động của quỹ, định hướng đầu tư). Tuy nhiên, Vector Database là dữ liệu tĩnh và cập nhật chậm.
  * Đối với các câu hỏi mang tính động và chính xác về con số (Ví dụ: "Số dư tài khoản của tôi hiện tại là bao nhiêu?", "Quỹ FPT tăng trưởng bao nhiêu % tuần này?"), việc tìm kiếm trên VectorDB sẽ cho ra câu trả lời lỗi thời hoặc sai lệch (hallucination).
  * Do đó, RAG Chatbot sử dụng cơ chế lai (Hybrid Context Ingestion): Sử dụng mô hình Router để phân tách ý định; với câu hỏi về số liệu, nó gọi trực tiếp API của các dịch vụ (Trading, Balance, Market Data) để lấy dữ liệu JSON chính xác tại giây đó, sau đó format thành văn bản để LLM trả lời, đảm bảo tính cập nhật và chính xác tuyệt đối.

### Q4: Nếu mô hình dự báo giá AI (Forecasting) đưa ra khuyến nghị SAI dẫn đến quỹ đầu tư bị thua lỗ nặng nề, hệ thống xử lý trách nhiệm pháp lý và quản trị rủi ro như thế nào?
* **Trả lời**:
  * Về mặt pháp lý: Mọi khuyến nghị của AI (BUY/SELL/HOLD) chỉ mang tính chất **Tư vấn hỗ trợ quyết định (Decision Support)**, không phải là quyết định giao dịch tự động. Giao diện luôn hiển thị các cảnh báo rủi ro (Disclaimer).
  * Về mặt vận hành: Hệ thống thiết lập luồng phê duyệt Maker-Checker. Quyết định giao dịch cuối cùng thuộc về con người (Fund Manager).
  * Về mặt kỹ thuật rủi ro: Mô hình có khoảng tin cậy (Confidence Band). Nếu độ tin cậy dưới ngưỡng (ví dụ < 60%), hệ thống sẽ chặn không cho phép đề xuất tín hiệu mạnh (Strong Buy/Strong Sell) mà chuyển về trạng thái trung lập (Hold) để bảo vệ quỹ.
