# Phân Tích Tính Năng Đánh Giá Tâm Lý Thị Trường (Sentiment Analysis)

Tài liệu này phân tích chi tiết quy trình thu thập, xử lý và phân loại cảm xúc tin tức tài chính (Bullish / Bearish / Neutral) bằng mô hình máy học FinBERT phục vụ việc đánh giá tâm lý thị trường của hệ thống SmartFund.

---

## 1. Tổng Quan Luồng Đi Của Dữ Liệu (Mermaid Sơ Đỏ Luồng)

Hệ thống đánh giá tâm lý hoạt động dựa trên cơ chế kết hợp giữa cơ sở dữ liệu đặc trưng lưu sẵn (Feature Store) và phân tích thời gian thực (Real-time fallback) khi có yêu cầu truy vấn mới từ phía Client.

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng (Admin / Specialist)
    participant FE as Frontend (Next.js)
    participant BE as Backend API (Predictive Analytics)
    participant Service as SentimentService (FastAPI - Python)
    participant DB as Feature Store (SmartFund_ETL)
    participant Cache as Redis Cache
    participant Model as FinBERT Model (PyTorch)

    User->>FE: Xem trang tin tức, phân tích tâm lý hoặc chỉ số cảm xúc mã cổ phiếu
    FE->>BE: GET /api/predictive-analytics/sentiment/{symbol}
    BE->>Service: analyze_ticker(symbol)

    Note over Service,DB: BƯỚC 1: KIỂM TRA FEATURE STORE (NHANH NHẤT)
    Service->>DB: Truy vấn dữ liệu đặc trưng đã lưu (get_ticker_sentiment_from_feature_store)
    alt Có dữ liệu pre-calculated trong DB
        DB-->>Service: Trả về kết quả cảm xúc (Bullish/Bearish/Neutral)
    else Không có dữ liệu trong DB
        Note over Service,Cache: BƯỚC 2: KIỂM TRA CACHE TẠM THỜI (REDIS)
        Service->>Cache: Truy vấn Redis cache (sentiment:ticker:{symbol})
        alt Có trong Cache
            Cache-->>Service: Trả về kết quả lưu tạm
        else Lỡ Cache (Cache Miss)
            Note over Service,Model: BƯỚC 3: PHÂN TÍCH THỜI GIAN THỰC (REAL-TIME MODEL RUN)
            Service->>DB: Kéo các bài viết liên quan đến mã cổ phiếu trong 24h qua
            DB-->>Service: Trả về danh sách bài viết thô (Title + Summary + Content)
            loop Đối với từng bài viết
                Service->>Cache: Kiểm tra xem bài viết (URL) đã được phân tích chưa
                alt Chưa phân tích
                    Service->>Model: predict(text) - Đẩy văn bản vào mô hình FinBERT
                    Model-->>Service: Trả về xác suất cảm xúc (Ví dụ: Bullish: 0.8, Bearish: 0.1, Neutral: 0.1)
                    Service->>Cache: Lưu kết quả phân tích bài viết dạng cache (24h)
                else Đã phân tích
                    Cache-->>Service: Trả về kết quả cũ
                end
            end
            Service->>Service: Tính toán giá trị trung bình cộng xác suất (Aggregate Scores)
            Service->>Cache: Lưu kết quả tổng hợp của mã vào Redis
        end
    end

    Service-->>BE: Trả về TickerSentimentResult
    BE-->>FE: Trả về kết quả JSON
    FE-->>User: Hiển thị chỉ số Bullish/Bearish dạng thanh phần trăm trực quan kèm biểu tượng tâm lý tương ứng
```

---

## 2. Chi Tiết Các Bộ Phận & Code References

### 1. Phân Tích Cảm Xúc Bằng Mô Hình FinBERT
* **File nguồn**: [finbert_model.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/SentimentAnalysisService/app/ml/finbert_model.py).
* **Đặc điểm mô hình**:
  * FinBERT là một biến thể của mô hình BERT (Bidirectional Encoder Representations from Transformers) được tinh chỉnh (Fine-tuned) trên tập dữ liệu văn bản tài chính lớn. Nhờ đó, mô hình hiểu rất rõ các thuật ngữ chuyên ngành tài chính (Ví dụ: từ "bullish", "bearish", "restructuring" được nhận diện đúng tính chất tích cực/tiêu cực thay vì hiểu theo nghĩa thông thường).
  * Hàm `predict(text)` đưa ra phân phối xác suất cho 3 nhãn: **Bullish** (Tích cực - Thị trường giá lên), **Bearish** (Tiêu cực - Thị trường giá xuống), và **Neutral** (Trung lập).

### 2. Thuật toán Tổng Hợp Chỉ Số Cảm Xúc Mã (`SentimentService`)
* **File nguồn**: [sentiment_service.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/SentimentAnalysisService/app/services/sentiment_service.py).
* **Quy trình gộp chỉ số (`analyze_ticker`)**:
  * Để đưa ra một chỉ số cảm xúc tin cậy cho một mã cổ phiếu (ví dụ: HPG), hệ thống không chỉ dựa vào một bài báo duy nhất.
  * Hệ thống lấy tối đa 50 bài viết (`limit = 50`) liên quan đến mã chứng khoán đó trong vòng 24 giờ qua (`lookback_hours = 24`).
  * Thực hiện chạy FinBERT để tính xác suất cho từng bài viết.
  * Tính trung bình cộng các xác suất của tất cả bài viết để ra chỉ số cảm xúc cuối cùng của mã cổ phiếu đó:
    $$\text{Bullish\_Avg} = \frac{\sum_{i=1}^{N} \text{Bullish}_i}{N}$$
  * Cách tiếp cận này giúp hạn chế tối đa độ nhiễu và sai lệch từ một nguồn tin đơn lẻ.

### 3. Tối Ưu Hóa Hiệu Năng Bằng Cache Hai Cấp (Two-Level Caching)
* Do việc chạy suy luận mô hình NLP (Deep Learning Inference) rất tốn tài nguyên và thời gian, hệ thống tối ưu hóa qua hai cấp độ cache:
  1. **Cấp độ bài viết**: Lưu trữ kết quả phân tích của từng URL bài viết vào Redis. Nếu bài viết đó xuất hiện ở các truy vấn tiếp theo, hệ thống lấy ngay kết quả cũ mà không cần chạy lại mô hình FinBERT.
  2. **Cấp độ mã cổ phiếu**: Lưu chỉ số tổng hợp của mã (ví dụ: HPG trong 24h) vào Redis và Feature Store để phục vụ phản hồi tức thì cho các API định giá/khuyến nghị đầu tư.

---

## 3. Các API Endpoints liên quan

| Method | Endpoint | Dịch vụ | Mô tả |
| :--- | :--- | :--- | :--- |
| **POST** | `/api/sentiment/v1/analyze` | Sentiment Service | Phân tích cảm xúc của một đoạn văn bản thô bất kỳ |
| **GET** | `/api/sentiment/v1/ticker/{ticker}` | Sentiment Service | Lấy chỉ số tâm lý tổng hợp của một mã chứng khoán trong 24h |
| **GET** | `/api/sentiment/v1/ticker/{ticker}/history` | Sentiment Service | Lấy lịch sử biến động chỉ số tâm lý của mã chứng khoán |

---

## 4. Câu Hỏi Thường Gặp (FAQ) & Kịch Bản Phản Biện Dự Án

Dưới đây là các câu hỏi thường gặp liên quan đến thuật toán, hiệu năng và độ tin cậy của tính năng Đánh giá tâm lý thị trường phục vụ phản biện:

### Q1: Tại sao hệ thống lại sử dụng mô hình FinBERT mà không dùng các thư viện phân tích cảm xúc thông thường như VADER hay TextBlob?
* **Trả lời**: Các mô hình phân tích cảm xúc thông dụng (như VADER) được huấn luyện trên ngôn ngữ mạng xã hội thông thường và không thể hiểu đúng ngữ cảnh tài chính. 
* Ví dụ: Cụm từ *"Company laid off 10% of workforce"* (Công ty sa thải 10% nhân sự) đối với VADER sẽ bị đánh nhãn rất tiêu cực (Negative). Tuy nhiên, trong tài chính, việc sa thải nhân viên cắt giảm chi phí đôi khi lại là tín hiệu rất tích cực (Bullish) giúp tối ưu hóa lợi nhuận của doanh nghiệp. FinBERT được huấn luyện trực tiếp trên kho ngữ liệu văn bản tài chính khổng lồ (Financial Corporate Reports, Analyst Reports), do đó hiểu rất rõ các sắc thái ngữ nghĩa đặc thù của thị trường tài chính, mang lại độ chính xác vượt trội.

### Q2: Làm thế nào để giảm thiểu ảnh hưởng của tin giả (Fake News) hoặc các bài viết mang tính định kiến (Bias) làm lệch lạc chỉ số cảm xúc chung của mã cổ phiếu?
* **Trả lời**: Hệ thống áp dụng 2 lớp lọc:
  1. **Nguồn tin uy tín**: Hệ thống News Ingestion chỉ thu thập dữ liệu từ các trang báo tài chính chính thống đã được cấp phép (CafeF, VnEconomy), loại bỏ hoàn toàn các nguồn tin tự do từ mạng xã hội/diễn đàn.
  2. **Thuật toán trung bình cộng**: Chỉ số cảm xúc của mã cổ phiếu được tính bằng cách lấy trung bình cộng xác suất của tối đa 50 bài viết trong vòng 24 giờ. Cơ chế này giúp pha loãng (dilute) và giảm thiểu tối đa tác động tiêu cực nếu xuất hiện một vài bài viết mang thông tin lệch lạc hoặc Fomo ngắn hạn.

### Q3: Việc chạy suy luận mô hình Deep Learning (FinBERT) thời gian thực trên mỗi request rất tốn tài nguyên GPU/CPU và gây trễ (Latency). Hệ thống tối ưu hóa điều này như thế nào?
* **Trả lời**: 
  * Hệ thống tối ưu hóa bằng **Cache hai cấp độ**: Khi một bài viết đã được phân tích, kết quả xác suất cảm xúc của nó sẽ được lưu vào Redis cache dựa trên hash của URL bài viết (với thời gian sống TTL 24h). Khi có các truy vấn khác cùng tham chiếu đến bài viết này, hệ thống lấy ngay kết quả cũ mà không cần chạy lại mô hình.
  * Ngoài ra, trong luồng vận hành chính, các tác vụ tính toán cảm xúc được thực hiện định kỳ ở tầng ETL chạy nền (Offline processing) và lưu sẵn vào **Feature Store** (Bảng `etl_news_articles`). API định giá và khuyến nghị chỉ việc đọc trực tiếp dữ liệu từ Feature Store với độ trễ cực thấp (< 5ms) mà không cần phải chờ chạy mô hình real-time.

