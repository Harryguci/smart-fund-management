# Phân Tích Tính Năng Thu Thập Tin Tức (News Collection Flow)

Tài liệu này phân tích kiến trúc và luồng dữ liệu của tính năng thu thập tin tức (News Collection & Ingestion) trên hệ thống SmartFund. Tính năng này đóng vai trò là nguồn cấp thông tin đầu vào cho việc phân tích tâm lý thị trường (Sentiment Analysis) và làm giàu dữ liệu phục vụ báo cáo AI.

---

## 1. Tổng Quan Luồng Đi Của Dữ Liệu (Mermaid Sơ Đồ Luồng)

Quy trình thu thập tin tức gồm 3 tầng chính:
1. **NewsCrawlerService (FastAPI - Python)**: Thực hiện cào dữ liệu thô (Scrape) từ các trang tin tài chính Việt Nam (CafeF, VnEconomy) và phân loại mã chứng khoán (Ticker Extraction).
2. **ETLPipelineService (.NET Core / ABP Module)**: Định kỳ kéo dữ liệu mới từ Crawler để xử lý và nạp vào Feature Store (`SmartFund_ETL`).
3. **Frontend (Next.js)**: Hiển thị và lọc tin tức cho người dùng tại trang Tin tức `/news`.

```mermaid
sequenceDiagram
    autonumber
    participant Source as Trang Tin (CafeF/VnEconomy)
    participant Crawler as NewsCrawlerService (Python)
    participant ETL as ETLPipelineService (.NET)
    participant DB as SmartFund_ETL Feature Store
    participant FE as Frontend (Next.js)

    Note over Crawler,Source: PHẦN 1: CÀO TIN TỨC VÀ PHÂN LOẠI MÃ CHỨNG KHOÁN (INGESTION)
    loop Chạy định kỳ (Scheduler)
        Crawler->>Source: HTTP request lấy danh sách bài viết mới
        Source-->>Crawler: Trả về nội dung bài viết (HTML)
        Crawler->>Crawler: Parse HTML, trích xuất: Title, Content, Published Date
        Crawler->>Crawler: Chạy TickerExtractor trích xuất mã chứng khoán (Ví dụ: FPT, HPG)
        Crawler->>Crawler: Lưu bài viết thô vào Database cục bộ (crawled_articles)
    end

    Note over ETL,Crawler: PHẦN 2: TRÍCH XUẤT VÀ NẠP VÀO FEATURE STORE (ETL PIPELINE)
    loop Chạy định kỳ (ETL Cron)
        ETL->>Crawler: GET /api/v1/articles/changes?after_crawled_at=... (Keyset Pagination)
        Crawler-->>ETL: Trả về danh sách bài viết mới kèm theo mã chứng khoán
        ETL->>ETL: Làm sạch dữ liệu, chuẩn hóa định dạng (Transform)
        ETL->>DB: INSERT INTO etl_news_articles (Load)
    end

    Note over FE,DB: PHẦN 3: HIỂN THỊ VÀ TRUY VẤN TIN TỨC (NEWS BROWSER)
    FE->>ETL: GET /api/news/v1/articles?ticker=HPG&keyword=...
    ETL->>DB: Query các bài viết tương ứng
    DB-->>ETL: Trả về danh sách bài viết
    ETL-->>FE: Trả về ArticleListResponse
    FE->>FE: Hiển thị thẻ tin tức, đính kèm nguồn (Source), mã chứng khoán (Ticker)
```

---

## 2. Chi Tiết Các Bộ Phận & Code References

### Tầng 1: NewsCrawlerService (Python / FastAPI)
* **File nguồn**: Thư mục [NewsCrawlerService](file:///D:/Source/SmartFund/modules/AIIntelligence/services/NewsCrawlerService).
* **Crawl dữ liệu thô (Scraper)**:
  * [cafef_scraper.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/NewsCrawlerService/app/crawler/cafef_scraper.py) và [vneconomy_scraper.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/NewsCrawlerService/app/crawler/vneconomy_scraper.py) thực hiện phân tích cú pháp HTML (thường sử dụng BeautifulSoup hoặc Selectors) để lấy tiêu đề, nội dung, nguồn bài viết, và ngày xuất bản.
  * Tích hợp bộ giới hạn tần suất [rate_limiter.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/NewsCrawlerService/app/crawler/rate_limiter.py) để tránh bị các trang tin chặn IP (Block IP).
* **Trích xuất mã chứng khoán**:
  * [ticker_extractor.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/NewsCrawlerService/app/crawler/ticker_extractor.py) quét nội dung bài viết dựa trên danh sách từ điển mã chứng khoán (Regular Expressions/Pattern Matching) để phát hiện bài viết đang đề cập đến mã nào (ví dụ: phát hiện từ khóa "HPG" hoặc "Tập đoàn Hòa Phát" $\rightarrow$ gắn nhãn mã HPG).
* **Lập lịch (Scheduler)**:
  * [scheduler.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/NewsCrawlerService/app/workers/scheduler.py) quản lý chu kỳ cào tin tự động chạy ngầm.

### Tầng 2: ETLPipelineService (.NET)
* **File nguồn**: Thư mục [ETLPipelineService](file:///D:/Source/SmartFund/modules/AIIntelligence/services/ETLPipelineService).
* **Trích xuất (Extract)**:
  * Lớp [NewsApiExtractor.cs](file:///D:/Source/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Extractors/NewsApiExtractor.cs) định kỳ kéo dữ liệu mới qua endpoint `/api/v1/articles/changes`.
  * Áp dụng kỹ thuật **Keyset Pagination** dựa trên watermark `crawled_at` và `id` lưu trong bảng `ai.etl_watermarks` để chỉ lấy dữ liệu mới sinh ra kể từ lần đồng bộ trước, thay vì quét toàn bộ database (Full-catalog scan) gây chậm hệ thống.
* **Lưu trữ (Load)**:
  * Lớp [EtlNewsArticleLoader.cs](file:///D:/Source/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Loaders/EtlNewsArticleLoader.cs) thực hiện lưu trữ thông tin chuẩn hóa vào bảng `etl_news_articles` trong cơ sở dữ liệu `SmartFund_ETL` thông qua câu lệnh SQL `INSERT INTO etl_news_articles ... ON CONFLICT DO NOTHING`.

### Tầng 3: Trình duyệt tin tức (News Browser Frontend)
* **File nguồn**: Component [NewsBrowser.tsx](file:///D:/Source/SmartFund/smartfund-frontend/src/components/news/NewsBrowser.tsx).
* **Hoạt động**:
  * Cho phép người dùng hoặc Admin tìm kiếm tin tức theo từ khóa (`keyword`), lọc theo mã chứng khoán (`ticker`), hoặc theo nguồn tin (`source`).
  * Thực hiện gọi hàm `getArticles` từ [news.ts](file:///D:/Source/SmartFund/smartfund-frontend/src/lib/api/news.ts#L31-L46) đẩy request lên gateway để truy vấn dữ liệu từ Feature Store.

---

## 3. Các API Endpoints liên quan

| Method | Endpoint | Dịch vụ | Mô tả |
| :--- | :--- | :--- | :--- |
| **GET** | `/api/v1/articles/changes` | NewsCrawlerService | Lấy các bài viết mới cập nhật qua keyset pagination (Dành cho ETL) |
| **GET** | `/api/news/v1/articles` | Gateway / ETL | API công khai truy vấn danh sách tin tức (Dành cho Frontend) |
| **GET** | `/api/news/v1/articles/{id}` | Gateway / ETL | Lấy chi tiết bài viết cụ thể theo ID |

---

## 4. Câu Hỏi Thường Gặp (FAQ) & Kịch Bản Phản Biện Dự Án

Dưới đây là các câu hỏi thường gặp liên quan đến hiệu năng cào tin, tính toàn vẹn của dữ liệu và giải pháp tránh bị chặn IP từ nguồn tin phục vụ phản biện:

### Q1: Làm thế nào để Crawler tránh bị chặn IP (IP Ban / Anti-bot blocks) khi thực hiện thu thập dữ liệu với tần suất cao từ các trang báo lớn như CafeF?
* **Trả lời**: Hệ thống áp dụng 3 giải pháp bảo vệ chính trong [rate_limiter.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/NewsCrawlerService/app/crawler/rate_limiter.py) và cấu hình scraper:
  1. **Random Delay (Jitter)**: Thêm các khoảng thời gian chờ ngẫu nhiên giữa các lần gửi request liên tiếp (ví dụ từ 2 - 5 giây) để mô phỏng hành vi đọc tin của người dùng thực tế.
  2. **Rotate User-Agent**: Thay đổi liên tục chuỗi định danh trình duyệt (User-Agent header) trong các request để tránh bị nhận diện là bot tự động.
  3. **Cold Start Seed**: Database Migrator thực hiện seeding sẵn một tập dữ liệu bài viết thô ban đầu để tránh việc Crawler phải chạy quét ngược thời gian quá sâu (Massive historical crawling) ngay khi hệ thống vừa khởi động, tránh phát sinh đột biến lưu lượng truy cập lớn làm nguồn tin chặn IP.

### Q2: Tại sao luồng ETL sử dụng kỹ thuật Keyset Pagination (`after_crawled_at`, `after_id`) thay vì Offset Pagination (`Limit/Offset`) thông thường để lấy dữ liệu mới từ Crawler?
* **Trả lời**: Đối với dữ liệu lớn tăng trưởng liên tục như bài viết tin tức (có thể lên tới hàng trăm nghìn hoặc hàng triệu bài viết):
  * **Offset Pagination** (`OFFSET 100000 LIMIT 100`) yêu cầu database phải quét qua toàn bộ 100,000 bản ghi đầu tiên trước khi trả về 100 bản ghi mong muốn, gây tốn tài nguyên I/O và suy giảm hiệu năng nghiêm trọng ở các trang sau.
  * **Keyset Pagination** sử dụng cursor trực tiếp bằng cách so sánh điều kiện: `WHERE (crawled_at, id) > (last_crawled_at, last_id) ORDER BY crawled_at, id LIMIT 100`. Kỹ thuật này tận dụng tối đa chỉ mục phức hợp (`ix_crawled_articles_crawled_at_id`) để nhảy trực tiếp tới vị trí dữ liệu mới, thời gian thực thi luôn ổn định dưới 5ms bất kể dung lượng database lớn thế nào.

### Q3: TickerExtractor làm cách nào để trích xuất mã chứng khoán chính xác trong bài viết, và xử lý thế nào nếu gặp trường hợp nhập nhèm tên viết tắt (ví dụ từ "HPG" xuất hiện trong bài viết nhưng chỉ làm ví dụ chứ không phải bài phân tích về Hòa Phát)?
* **Trả lời**: 
  * [ticker_extractor.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/NewsCrawlerService/app/crawler/ticker_extractor.py) sử dụng các mẫu biểu thức chính quy (Regex) và từ điển ánh xạ để tìm kiếm mã cổ phiếu và tên doanh nghiệp đầy đủ trong tiêu đề và nội dung bài viết.
  * Đối với trường hợp nhập nhèm từ khóa, thuật toán tính trọng số (Weights) dựa trên vị trí xuất hiện (mã xuất hiện ở tiêu đề có trọng số cao hơn thân bài) và tần suất xuất hiện.
  * Các sai số nhỏ (nếu có) sẽ được triệt tiêu ở các bước phân tích tiếp theo (như RAG và Sentiment Analysis) nhờ cơ chế tổng hợp chỉ số cảm xúc chung (Aggregate Sentiment Score) của mã cổ phiếu trên nhiều nguồn tin khác nhau trong một khoảng thời gian, hạn chế tối đa ảnh hưởng từ một bài viết bị gán nhãn sai.

