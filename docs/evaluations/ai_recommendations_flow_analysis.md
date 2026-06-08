# Phân Tích Tính Năng AI Khuyến Nghị Đầu Tư (AI Recommendation Service)

Tài liệu này phân tích chi tiết quy trình tổng hợp tín hiệu và thuật toán đưa ra các khuyến nghị giao dịch (Buy/Sell/Hold) tự động dựa trên Trí tuệ nhân tạo (AI) và máy học của dịch vụ phân tích dự báo SmartFund.

---

## 1. Tổng Quan Luồng Đi Của Dữ Liệu (Mermaid Sơ Đồ Luồng)

Hệ thống khuyến nghị đầu tư tích hợp dữ liệu từ 3 trụ cột phân tích: Dự báo giá (Price Forecast), Định giá hợp lý (Fair Value Valuation) và Tâm lý thị trường (Sentiment Analysis).

```mermaid
sequenceDiagram
    autonumber
    actor Specialist as Chuyên viên (Specialist / Fund Manager)
    participant FE as Frontend (Next.js)
    participant BE as Backend API (Predictive Analytics)
    participant AI as RecommendationService (Python)
    participant Forecast as ForecastService (Dự Báo Giá)
    participant Valuation as ValuationService (Định Giá DCF/PE/PB)
    participant Sentiment as SentimentClient (Phân Tích Cảm Xúc)

    Specialist->>FE: Yêu cầu xem khuyến nghị của mã cổ phiếu (ví dụ: HPG) hoặc danh mục đầu tư
    FE->>BE: GET /api/v1/recommendations/{symbol}
    BE->>AI: generate_recommendation(symbol)

    Note over AI,Forecast: 1. TRÍCH XUẤT XU HƯỚNG DỰ BÁO GIÁ
    AI->>Forecast: generate_forecast(symbol)
    Forecast-->>AI: Trả về Trend (Tăng/Giảm/Đi ngang), Điểm tin cậy (Confidence)

    Note over AI,Valuation: 2. PHÂN TÍCH ĐỊNH GIÁ HỢP LÝ
    AI->>Valuation: calculate_fair_value(symbol, methods=["dcf", "pe", "pb"])
    Valuation-->>AI: Trả về Định giá hợp lý (Fair Value), Dư địa tăng trưởng (Upside %)

    Note over AI,Sentiment: 3. ĐÁNH GIÁ TÂM LÝ TIN TỨC
    AI->>Sentiment: get_ticker_sentiment(symbol, lookback_days=7)
    Sentiment-->>AI: Trả về Điểm cảm xúc (Sentiment Score: Tích cực/Tiêu cực)

    Note over AI: 4. TỔNG HỢP VÀ PHÂN BỔ TÍN HIỆU
    AI->>AI: Chạy thuật toán _generate_combined_recommendation<br/>Kết hợp [Trend] + [Upside %] + [Sentiment]
    AI->>AI: Xác định nhãn Khuyến nghị: BUY / STRONG_BUY / HOLD / SELL / STRONG_SELL
    
    AI-->>BE: Trả về kết quả Khuyến nghị chi tiết & Gợi ý phân bổ danh mục
    BE-->>FE: Trả về cấu trúc JSON
    FE-->>Specialist: Hiển thị nhãn khuyến nghị trực quan (Màu xanh/đỏ) kèm lý do chi tiết và điểm tin cậy
```

---

## 2. Chi Tiết Các Bộ Phận & Code References

### 1. Bộ Tạo Khuyến Nghị Tổng Hợp (`RecommendationService`)
* **File nguồn**: [recommendation_service.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/PriceForecastingService/app/services/recommendation_service.py).
* **Quy trình tổng hợp tín hiệu (`generate_recommendation`)**:
  1. **Dự báo giá (Price Forecast - UC1)**: Gọi `ForecastService` lấy xu hướng biến động giá trong 30 ngày tiếp theo (Tăng, Giảm, Đi ngang) và điểm tin cậy của mô hình máy học tổ hợp.
  2. **Định giá hợp lý (Valuation - UC2)**: Gọi `ValuationService` tính toán giá trị thực của cổ phiếu bằng cách kết hợp các phương pháp chiết khấu dòng tiền (DCF) và so sánh định giá P/E, P/B. Tính toán % chênh lệch với giá hiện tại (Upside/Downside %).
  3. **Tâm lý tin tức (Sentiment - UC3)**: Gọi `SentimentClient` phân tích cảm xúc từ các bài báo cào được trong 7 ngày gần nhất để xác định tâm lý thị trường đang lạc quan hay bi quan.
  4. **Quyết định Khuyến nghị (`_generate_combined_recommendation`)**:
     * Kết hợp các yếu tố trên để đưa ra hành động cụ thể: `STRONG_BUY` (Mua mạnh), `BUY` (Mua), `HOLD` (Nắm giữ), `SELL` (Bán), `STRONG_SELL` (Bán mạnh).

### 2. Khuyến nghị cấp Danh mục (Portfolio-level Recommendations)
* **Phương thức `generate_portfolio_recommendations`**:
  * Tiếp nhận danh sách các mã đang nắm giữ và tỷ trọng tương ứng `{symbol: weight}`.
  * Sinh khuyến nghị cho từng mã, sau đó tính toán điểm tin cậy trung bình có trọng số (`weighted_confidence`).
  * Xác định trạng thái cảm xúc chung của toàn danh mục đầu tư (Bullish, Bearish, Neutral) dựa trên tỷ lệ tín hiệu Mua/Bán để gợi ý kế hoạch tái cơ cấu danh mục (Rebalancing Insights) giúp tối ưu hóa lợi nhuận và phòng ngừa rủi ro.

---

## 3. Các API Endpoints liên quan

| Method | Endpoint | Dịch vụ | Mô tả |
| :--- | :--- | :--- | :--- |
| **GET** | `/api/v1/recommendations/{symbol}` | Price Forecasting | Lấy khuyến nghị chi tiết cho một mã chứng khoán |
| **POST** | `/api/v1/recommendations/portfolio` | Price Forecasting | Gửi danh mục tỷ trọng hiện tại để nhận đề xuất cơ cấu lại |

---

## 4. Câu Hỏi Thường Gặp (FAQ) & Kịch Bản Phản Biện Dự Án

Dưới đây là các câu hỏi thường gặp liên quan đến thuật toán tổng hợp tín hiệu, xử lý xung đột dữ liệu và tính thực tiễn của khuyến nghị AI phục vụ phản biện:

### Q1: Thuật toán giải quyết xung đột thế nào khi các tín hiệu đầu vào trái ngược nhau (Ví dụ: Định giá nói cổ phiếu đang rất rẻ - BUY, nhưng Dự báo giá ngắn hạn lại dự đoán giá giảm - SELL)?
* **Trả lời**: Hệ thống áp dụng ma trận chấm điểm có trọng số (Scoring Matrix with Weights) và quy tắc lọc rủi ro:
  * **Định giá (Valuation)** đại diện cho giá trị nội tại lâu dài của doanh nghiệp (Cơ bản).
  * **Dự báo giá (Forecast)** và **Tâm lý tin tức (Sentiment)** đại diện cho động lượng dòng tiền ngắn/trung hạn (Kỹ thuật/Tin tức).
* Quy tắc giải quyết xung đột:
  * Nếu cổ phiếu được định giá cực rẻ (Định giá hợp lý cao hơn thị giá > 20% - Undervalued) nhưng xu hướng ngắn hạn là giảm, thuật toán sẽ hạ nhãn từ `STRONG_BUY` xuống `BUY` hoặc `HOLD` và đưa ra khuyến nghị: *"Tích lũy dần cổ phiếu cho mục tiêu dài hạn, tránh mua đuổi trong ngắn hạn"*.
  * Nếu cổ phiếu đã quá đắt (Overvalued > 15%) nhưng tin tức đang đẩy giá tăng mạnh (Fomo), thuật toán sẽ khóa khuyến nghị ở mức `HOLD` hoặc `SELL` để bảo vệ quỹ khỏi rủi ro đu đỉnh bong bóng, ưu tiên quản trị rủi ro bảo toàn vốn lên hàng đầu.

### Q2: Các gợi ý tái cơ cấu danh mục (Portfolio Rebalancing Insights) được tính toán dựa trên cơ sở khoa học nào?
* **Trả lời**: 
  * Dựa trên **Lý thuyết danh mục đầu tư hiện đại (Modern Portfolio Theory - MPT)** kết hợp các điểm tin cậy số hóa của AI.
  * Hệ thống tính toán tỷ trọng rủi ro dựa trên tổng hợp các tín hiệu: Nếu tỷ lệ các tài sản có khuyến nghị `SELL` vượt quá 60% tổng giá trị danh mục, hệ thống sẽ gợi ý cơ cấu lại (Rebalancing) bằng cách giảm tỷ trọng của các mã Overvalued/Bearish và chuyển dòng vốn sang các mã Undervalued/Bullish hoặc tăng tỷ lệ giữ tiền mặt (Cash Buffer) để đảm bảo tính thanh khoản của quỹ.

### Q3: Các khuyến nghị giao dịch của AI có tự động tạo và khớp lệnh mua/bán trên sàn giao dịch không (Mô hình Auto-Trading)?
* **Trả lời**: Không. Hệ thống được thiết kế theo mô hình **Hỗ trợ quyết định (Decision Support System)**:
  * AI chỉ đưa ra các gợi ý và phân tích để Fund Manager (Người quản lý quỹ) tham khảo.
  * Để thực thi, Fund Manager phải chủ động xem xét và bấm nút chuyển đổi khuyến nghị thành một lệnh giao dịch nháp (`Draft Order`), từ đó kích hoạt luồng kiểm soát kép Maker-Checker (gửi duyệt $\rightarrow$ phê duyệt $\rightarrow$ khớp lệnh thủ công). Thiết kế này đảm bảo luôn có sự kiểm soát của con người đối với các quyết định phân bổ vốn lớn của quỹ, tuân thủ đúng quy định pháp luật về quản lý quỹ đầu tư.

