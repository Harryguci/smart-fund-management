# Phân Tích Tính Năng AI Dự Báo Giá (Price Forecasting Service)

Tài liệu này phân tích chi tiết kiến trúc, mô hình máy học và luồng xử lý dữ liệu của tính năng AI dự báo giá tài sản (Price Forecasting) trên hệ thống SmartFund. Tính năng này giúp các chuyên viên đầu tư đưa ra quyết định giao dịch dựa trên các dự báo xu hướng giá cổ phiếu trong tương lai.

---

## 1. Tổng Quan Luồng Đi Của Dữ Liệu (Mermaid Sơ Đồ Luồng)

Hệ thống dự báo giá kết hợp nhiều mô hình máy học chuyên biệt (Ensemble Learning) dựa trên dữ liệu giá lịch sử, chỉ báo kỹ thuật, các yếu tố cơ bản và dữ liệu tâm lý tin tức (Sentiment Data).

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Chuyên viên (Specialist / Admin)
    participant FE as Frontend (Next.js)
    participant BE as Backend API (Predictive Analytics / Forecasting)
    participant ML as EnsembleForecaster (Python - PyTorch/Prophet)
    participant DB as Feature Store (SmartFund_ETL)

    Admin->>FE: Xem trang chi tiết mã cổ phiếu, yêu cầu dự báo giá (ví dụ: HPG)
    FE->>BE: GET /api/predictive-analytics/forecast/{symbol}?horizon=30

    Note over BE,DB: THU THẬP DỮ LIỆU ĐẦU VÀO (DATA INGESTION)
    BE->>DB: Lấy lịch sử giá (OHLCV), các chỉ báo kỹ thuật (RSI, MACD)
    BE->>DB: Lấy chỉ số tâm lý tin tức gần nhất (News Sentiment) từ Sentiment Service
    DB-->>BE: Trả về dữ liệu tổng hợp (Features)

    Note over BE,ML: THỰC THI ENSEMBLE FORECASTING
    BE->>ML: Gửi dữ liệu đầu vào (historical_data, technical_indicators, sentiment_data)
    
    par Chạy song song 4 mô hình độc lập
        ML->>ML: 1. LSTM Neural Network (Dự đoán xu hướng kỹ thuật ngắn hạn)
    and
        ML->>ML: 2. Time Series Transformer (Dự đoán phụ thuộc chuỗi dài hạn)
    and
        ML->>ML: 3. DeepSeek LLM (Phân tích định tính tin tức & các chỉ số cơ bản)
    and
        ML->>ML: 4. Prophet (Phân tích xu hướng dài hạn & tính chu kỳ)
    end

    Note over ML: ÁP DỤNG TRỌNG SỐ ĐỘNG (ADAPTIVE WEIGHTING)
    ML->>ML: Tính sai số gần nhất của từng mô hình<br/>Tự động điều chỉnh trọng số (Weights: LSTM: 30%, Transformer: 30%, DeepSeek: 25%, Prophet: 15%)
    ML->>ML: Tính giá trị dự đoán trung bình có trọng số (Weighted Average Prediction)
    ML->>ML: Tính toán khoảng tin cậy (Confidence Intervals)
    
    ML-->>BE: Trả về kết quả dự báo 30 ngày (Giá trị dự đoán, Khoảng tin cậy, Sai số mô hình)
    BE-->>FE: Trả về kết quả JSON
    FE-->>Admin: Vẽ biểu đồ đường dự báo giá tương lai kèm khoảng mờ sai số (Confidence Band)
```

---

## 2. Chi Tiết Các Bộ Phận & Code References

### 1. Bộ Dự Báo Tổ Hợp (EnsembleForecaster)
* **File nguồn**: [ensemble_forecaster.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/PriceForecastingService/app/ml/ensemble_forecaster.py).
* **Kiến trúc tổ hợp (Ensemble)**:
  * Kết hợp 4 loại mô hình máy học có bản chất khác nhau để tối ưu hóa độ chính xác và giảm thiểu rủi ro sai lệch đơn lẻ (Overfitting):
    1. **LSTM Neural Network** ([price_lstm.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/PriceForecastingService/app/ml/price_lstm.py)): Thích hợp để nhận diện các mẫu đồ thị kỹ thuật (Technical Patterns) và biến động ngắn hạn.
    2. **TimeSeries Transformer** ([time_series_transformer.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/PriceForecastingService/app/ml/time_series_transformer.py)): Sử dụng cơ chế Attention để nắm bắt các mối liên hệ chuỗi thời gian dài hạn.
    3. **DeepSeek/LLM Forecaster** ([vllm_forecaster.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/PriceForecastingService/app/ml/vllm_forecaster.py)): Tiếp nhận các thông tin định tính (Tin tức, Báo cáo tài chính, Tâm lý thị trường) để điều chỉnh dự đoán phù hợp với tình hình thực tế.
    4. **Prophet**: Mô hình thống kê truyền thống của Meta, mạnh về phân tích xu hướng lớn (Trend) và tính chu kỳ của thị trường (Seasonality).
* **Trọng số động (Adaptive Weighting)**:
  * Trọng số mặc định được khởi tạo là: `LSTM` (30%), `Transformer` (30%), `DeepSeek` (25%), `Prophet` (15%).
  * Hệ thống tự động theo dõi sai số thực tế qua [model_evaluator.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/PriceForecastingService/app/ml/model_evaluator.py) và tự động tăng trọng số của mô hình đang có độ chính xác cao nhất gần đây.

### 2. Các chỉ số đánh giá (Evaluation Metrics)
* **RMSE** (Root Mean Squared Error): Đo lường sai lệch lớn giữa giá trị dự đoán và thực tế.
* **MAE** (Mean Absolute Error): Cho biết sai lệch trung bình tuyệt đối của các dự đoán.
* **MAPE** (Mean Absolute Percentage Error): Sai số theo tỷ lệ phần trăm, giúp chuyên viên dễ dàng hình dung độ chính xác tương đối của mô hình.

---

## 3. Các API Endpoints liên quan

| Method | Endpoint | Dịch vụ | Mô tả |
| :--- | :--- | :--- | :--- |
| **GET** | `/api/predictive-analytics/forecast/{symbol}` | Predictive Analytics | Yêu cầu dự báo giá cho mã cổ phiếu chỉ định |
| **POST** | `/api/predictive-analytics/models/train` | Price Forecasting | Trigger tác vụ huấn luyện lại (Retrain) các mô hình ML ngầm |

---

## 4. Câu Hỏi Thường Gặp (FAQ) & Kịch Bản Phản Biện Dự Án

Dưới đây là tổng hợp các câu hỏi thường gặp liên quan đến độ tin cậy, thuật toán và cơ chế đối soát của hệ thống dự báo giá AI phục vụ phản biện:

### Q1: Tại sao hệ thống lại sử dụng mô hình tổ hợp (Ensemble Learning) kết hợp cả 4 mô hình khác nhau thay vì chọn một mô hình mạnh nhất để dự báo giá?
* **Trả lời**: Thị trường tài chính chịu ảnh hưởng bởi rất nhiều yếu tố phức tạp và không có mô hình đơn lẻ nào có thể xử lý hoàn hảo trong mọi điều kiện:
  * **LSTM**: Xuất sắc trong nhận diện các mẫu biến động kỹ thuật ngắn hạn dựa trên giá quá khứ.
  * **TimeSeries Transformer**: Mạnh mẽ trong việc tìm ra các mối liên hệ xa và cấu trúc chuỗi thời gian dài hạn.
  * **DeepSeek (LLM)**: Mang lại góc nhìn định tính độc đáo thông qua việc phân tích cảm xúc tin tức vĩ mô và kết quả kinh doanh.
  * **Prophet**: Lọc nhiễu tốt để xác định xu hướng lớn và tính chu kỳ mùa vụ (Seasonality).
* Việc kết hợp (Ensemble) các mô hình này giúp giảm thiểu phương sai (Variance) và bù đắp khuyết điểm cho nhau. Ví dụ: khi thị trường đi ngang, Prophet và Transformer hoạt động ổn định; nhưng khi có tin tức sốc đột xuất, DeepSeek LLM sẽ nhanh chóng điều chỉnh hướng dự đoán, giúp hệ thống không bị bất ngờ bởi các sự kiện thiên nga đen.

### Q2: Cơ chế "Trọng số động" (Adaptive Weighting) tự động điều chỉnh tỷ lệ đóng góp của các mô hình hoạt động như thế nào?
* **Trả lời**: 
  * Định kỳ (hàng ngày/hàng tuần), thành phần [model_evaluator.py](file:///D:/Source/SmartFund/modules/AIIntelligence/services/PriceForecastingService/app/ml/model_evaluator.py) sẽ thực hiện chạy kiểm thử hồi cứu (Backtesting) trên dữ liệu thực tế vừa diễn ra.
  * Hệ thống tính toán chỉ số lỗi MAPE (Mean Absolute Percentage Error) của từng mô hình đơn lẻ trong 7 ngày gần nhất.
  * Mô hình nào có MAPE thấp nhất (độ chính xác cao nhất) sẽ được thuật toán tự động tăng trọng số (Weight) trong công thức tính toán kết quả trung bình có trọng số của ngày tiếp theo. Ngược lại, mô hình nào đang dự báo sai lệch nhiều sẽ bị giảm tỷ trọng đóng góp để tránh ảnh hưởng đến kết quả chung.

### Q3: Khoảng tin cậy (Confidence Band) trên biểu đồ dự báo biểu thị điều gì và nó giúp ích gì cho chuyên viên đầu tư?
* **Trả lời**: 
  * Khoảng tin cậy (thường cấu hình ở mức 95%) biểu thị mức độ không chắc chắn (Uncertainty) của dự báo theo thời gian.
  * Càng đi xa về tương lai (ví dụ ngày thứ 30), khoảng tin cậy sẽ càng phình to ra vì sai số tích lũy lớn dần.
  * Nếu khoảng tin cậy hẹp, điều đó cho thấy các mô hình trong tổ hợp đang đạt sự đồng thuận cao (Consensus) và thị trường đang có xu hướng rõ ràng, ít biến động mạnh. Nếu khoảng tin cậy rất rộng, Specialist sẽ biết rằng thị trường đang ở giai đoạn rủi ro cực cao và kết quả dự báo chỉ mang tính chất tham khảo, từ đó điều chỉnh giảm tỷ trọng phân bổ vốn để phòng ngừa rủi ro.

