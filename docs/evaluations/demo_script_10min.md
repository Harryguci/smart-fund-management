# Kịch Bản Demo & Phản Biện SmartFund — 10 Phút

Tài liệu này tổng hợp từ các phân tích nghiệp vụ tại [docs/evaluations](./) phục vụ trình bày và phản biện với client trong vòng **10 phút**.

---

## Thông Điệp Cốt Lõi (Mở Đầu 30 Giây)

> **SmartFund** là nền tảng quản lý quỹ đầu tư end-to-end: từ **định danh eKYC** → **nạp tiền** → **giao dịch chứng chỉ quỹ** → **vận hành danh mục & NAV** → **phân tích AI hỗ trợ quyết định** — với kiểm soát kép (Maker-Checker) và tuân thủ nghiệp vụ quỹ Việt Nam.

---

## Timeline 10 Phút

| Thời gian | Nội dung | Màn hình demo | Thông điệp |
|-----------|----------|---------------|------------|
| **0:00–0:30** | Mở đầu & bối cảnh | Slide kiến trúc | Hệ sinh thái khép kín, không chỉ là app đầu tư |
| **0:30–1:30** | Kiến trúc tích hợp | Sơ đồ luồng dữ liệu | 4 tầng: Định danh → Dữ liệu thị trường → AI quyết định → Giao dịch & kế toán |
| **1:30–3:30** | **Luồng Investor** | Đăng ký eKYC → Nạp tiền → Mua CCQ | Trải nghiệm nhà đầu tư an toàn, minh bạch |
| **3:30–6:00** | **Luồng vận hành quỹ** | Market Data → Lệnh giao dịch → NAV | Vận hành chuyên nghiệp, kiểm soát rủi ro |
| **6:00–8:30** | **Tính năng AI nổi bật** | Dự báo → Khuyến nghị → Chatbot RAG | AI hỗ trợ quyết định, không auto-trade |
| **8:30–9:30** | Độ tin cậy hệ thống | (nói, không cần demo) | Chống double-spend, idempotency, fallback |
| **9:30–10:00** | Kết luận & giá trị | Slide tổng kết | ROI cho quỹ & nhà đầu tư |

---

## Phần 1: Giới Thiệu Kiến Trúc (0:30–1:30)

**Lời dẫn:**

> SmartFund gồm 4 tầng tích hợp chặt:

```mermaid
graph LR
    A[Định danh & Ví] --> B[Dữ liệu thị trường]
    B --> C[AI Phân tích]
    C --> D[Vận hành & Kế toán]
    D --> A
```

1. **Tầng định danh & ví**: eKYC 4 bước, nạp tiền PayOS/VietQR
2. **Tầng dữ liệu**: Crawler tin tức → ETL → Feature Store; đồng bộ giá real-time
3. **Tầng AI**: FinBERT sentiment → Ensemble dự báo → Khuyến nghị → Báo cáo .docx
4. **Tầng vận hành**: Lệnh giao dịch Maker-Checker → NAV → Giao dịch CCQ

**Điểm nhấn cho client:** Microservices (C# ABP + Python FastAPI), API Gateway thống nhất, phù hợp mở rộng và tích hợp bên thứ ba.

**Tham chiếu:** [project_defense_master_guide.md](./project_defense_master_guide.md)

---

## Phần 2: Demo Luồng Investor (1:30–3:30) — ~2 Phút

### Bước 2.1: Đăng Ký eKYC (~45 giây)

**Thao tác demo:**

1. `/auth/register` → Upload CCCD
2. Hiển thị OCR tự động (họ tên, số ID)
3. Quét khuôn mặt 3 hướng (front → left → right)
4. Hoàn tất đăng ký

**Lời dẫn:**

> Quy trình 4 bước: OCR tài liệu → Rà soát → Active Liveness → Tạo tài khoản. Backend sinh `CompletionToken` dùng một lần — không thể giả mạo thông tin cá nhân qua API.

**Nếu client hỏi bảo mật:** Face Template (vector), không lưu ảnh thô lâu dài; token eKYC one-time use.

**Tham chiếu:** [ekyc_registration_flow_analysis.md](./ekyc_registration_flow_analysis.md)

---

### Bước 2.2: Nạp Tiền (~45 giây)

**Thao tác demo:**

1. `/deposit` → Nhập số tiền (≥ 10.000 VND)
2. Chọn **VietQR** hoặc **PayOS Checkout**
3. Theo dõi trạng thái polling 5 giây

**Lời dẫn:**

> Hai kênh thanh toán phổ biến tại Việt Nam. PayOS có sync chủ động khi redirect về — không phụ thuộc hoàn toàn webhook. Mỗi giao dịch có `idempotencyKey` chống click đúp.

**Tham chiếu:** [deposit_flow_analysis.md](./deposit_flow_analysis.md)

---

### Bước 2.3: Mua Chứng Chỉ Quỹ (~30 giây)

**Thao tác demo:**

1. `/certificates/request` → Chọn quỹ, số lượng CCQ
2. Hiển thị giá tạm tính = Units × NAV
3. Submit → Trạng thái `Submitted`

**Lời dẫn:**

> Giá khớp theo NAV chính thức cuối ngày / cut-off time — không dùng NAV real-time để tránh arbitrage. Specialist duyệt 2 bước: Approve → Execute.

**Tham chiếu:** [fund_certificate_transaction_flow.md](./fund_certificate_transaction_flow.md)

---

## Phần 3: Demo Vận Hành Quỹ (3:30–6:00) — ~2,5 Phút

### Bước 3.1: Market Data (~40 giây)

**Thao tác:** `/admin/market` — bảng giá polling 12 giây, Top Movers

**Lời dẫn:**

> Giá cập nhật theo lô, tối ưu cache. Scheduler chỉ chạy trong giờ giao dịch HOSE/HNX. Khi API đối tác lỗi → Last Known Good Price + cảnh báo, không crash.

**Tham chiếu:** [market_data_flow_analysis.md](./market_data_flow_analysis.md)

---

### Bước 3.2: Quản Lý Lệnh Giao Dịch (~50 giây)

**Thao tác:**

1. `/admin/orders/new` → Tạo lệnh Draft (FPT, Buy, Market)
2. Submit for Review → Approver Approve
3. Record Execution (số lượng & giá khớp)

**Lời dẫn:**

> Vòng đời: `Draft → Submitted → Approved → Executed`. RBAC tách quyền Create / Submit / Approve. Lệnh Approved phong tỏa tiền mặt — NAV không bị âm ảo.

**Tham chiếu:** [order_management_flow_analysis.md](./order_management_flow_analysis.md)

---

### Bước 3.3: Tính NAV (~40 giây)

**Thao tác:** `/admin/accounting/nav` → Chọn quỹ & ngày → Calculate NAV → Export PDF

**Lời dẫn:**

> NAV = Tổng tài sản − Nợ phải trả, chia số CCQ lưu hành. Phí quản lý trích dồn tích hàng ngày (accrual) — NAV mượn, không sụt đột ngột cuối năm. T+2 ghi nhận phải thu ngay tại ngày giao dịch.

**Tham chiếu:** [nav_management_flow_analysis.md](./nav_management_flow_analysis.md)

---

## Phần 4: Tính Năng AI Nổi Bật (6:00–8:30) — ~2,5 Phút

Đây là **điểm khác biệt** cần nhấn mạnh với client.

### 4.1 Chuỗi Dữ Liệu → AI (~30 giây)

```
Tin tức (CafeF/VnEconomy)
    → Crawler + Ticker Extractor
    → ETL Feature Store
    → FinBERT Sentiment
    → Ensemble Forecast
    → Khuyến nghị BUY/SELL/HOLD
    → Báo cáo .docx
```

**Tham chiếu:**

- [news_collection_flow_analysis.md](./news_collection_flow_analysis.md)
- [sentiment_analysis_flow_analysis.md](./sentiment_analysis_flow_analysis.md)

---

### 4.2 Dự Báo Giá Ensemble (~40 giây)

**Thao tác:** Trang chi tiết mã → biểu đồ forecast 30 ngày + confidence band

**Lời dẫn:**

> 4 mô hình song song: LSTM, Transformer, Prophet, LLM (DeepSeek). Trọng số động theo MAPE 7 ngày — mô hình tốt hơn được tăng trọng số. Confidence band rộng = rủi ro cao, chỉ tham khảo.

**Tham chiếu:** [price_forecasting_flow_analysis.md](./price_forecasting_flow_analysis.md)

---

### 4.3 Khuyến Nghị AI (~40 giây)

**Lời dẫn:**

> Tổng hợp 3 trụ: Dự báo giá + Định giá (DCF/PE/PB) + Sentiment. Xung đột tín hiệu → hạ nhãn (ví dụ rẻ nhưng xu hướng giảm → HOLD, không STRONG_BUY). **Không auto-trade** — Fund Manager tạo Draft Order thủ công.

**Tham chiếu:** [ai_recommendations_flow_analysis.md](./ai_recommendations_flow_analysis.md)

---

### 4.4 Chatbot RAG Hybrid (~50 giây)

**Thao tác demo câu hỏi:**

- Investor: *"Số dư ví của tôi hiện tại?"*
- Admin: *"Danh mục quỹ FPT lãi lỗ bao nhiêu % tuần này?"*

**Lời dẫn:**

> Hybrid Context: số liệu động gọi API trực tiếp (Balance, Trading, Market); tài liệu tĩnh tìm Vector DB. JWT cô lập dữ liệu — Investor không xem được tài sản người khác. Có source attribution, chống hallucination.

**Tham chiếu:** [rag_chatbot_flow_analysis.md](./rag_chatbot_flow_analysis.md)

---

### 4.5 Báo Cáo AI (~30 giây)

**Thao tác:** `/admin/ai-reports` → Regenerate HPG → Download .docx

**Lời dẫn:**

> Pre-generated qua Task Queue (HTTP 202), tránh timeout. File Word để Specialist chỉnh sửa trước khi gửi nhà đầu tư — AI là bản nháp, con người chốt.

**Tham chiếu:** [ai_report_management_flow_analysis.md](./ai_report_management_flow_analysis.md)

---

## Phần 5: Độ Tin Cậy — Nói Nhanh (8:30–9:30)

| Tình huống | Giải pháp |
|------------|-----------|
| Click đúp nạp tiền | `idempotencyKey` + disable nút |
| Tắt trình duyệt sau PayOS | Webhook + sync fallback |
| Mất mạng eKYC | Session lưu DB, resume từ bước dở |
| 2 tab bán CCQ vượt số dư | Double validation tại Execute |
| API giá sập | Last Known Good + graceful degradation |

**Lời dẫn:**

> Hệ thống thiết kế cho hành vi thực tế của người dùng và sự cố mạng — không chỉ happy path.

**Tham chiếu:** [client_robustness_scenarios.md](./client_robustness_scenarios.md)

---

## Phần 6: Kết Luận (9:30–10:00)

**3 giá trị cho client:**

1. **Tuân thủ nghiệp vụ quỹ**: Cut-off NAV, Maker-Checker, accrual, đối soát sổ cái
2. **AI thực chiến**: Ensemble + FinBERT + RAG live context — gắn với dữ liệu Việt Nam
3. **Sẵn sàng vận hành**: Thanh toán PayOS/VietQR, eKYC, báo cáo xuất PDF/Excel/DOCX

**Câu chốt:**

> SmartFund không thay thế Fund Manager — mà **tăng tốc, giảm sai sót và minh bạch hóa** toàn bộ vòng đời quỹ.

---

## Bộ Phản Biện Nhanh (Q&A Với Client)

### Nhóm Nghiệp Vụ & Pháp Lý

| Câu hỏi client | Trả lời ngắn |
|----------------|--------------|
| NAV biến động liên tục, investor có mua rẻ không? | Giá khớp theo NAV đóng cửa / cut-off (sau 14:30 → T+1), không dùng NAV real-time |
| AI khuyến nghị sai, ai chịu trách nhiệm? | Decision Support only + disclaimer; Maker-Checker; confidence < 60% → không Strong Buy/Sell |
| Tại sao Approve và Execute tách 2 bước CCQ? | Four-Eyes Principle — đối soát tiền nạp trước khi ghi sổ |
| Tiền mặt quỹ có bị âm khi lệnh Approved chưa khớp? | Phong tỏa số dư (Cash Reserve) khi Approved; chỉ trừ khi Record Execution |

### Nhóm Kỹ Thuật

| Câu hỏi client | Trả lời ngắn |
|----------------|--------------|
| Polling 12s thay vì WebSocket? | Đủ cho quỹ đầu tư; dễ cache, giảm tải khi scale |
| Báo cáo AI tại sao không real-time? | 30–90s/tác vụ; pre-gen + queue, phản hồi < 100ms khi xem |
| Chatbot có bịa số không? | Live API cho số liệu; Vector DB cho tài liệu; strict prompt + sources |
| FinBERT vs VADER? | Huấn luyện trên văn bản tài chính — hiểu ngữ cảnh chuyên ngành |
| Tại sao Ensemble 4 mô hình? | Mỗi mô hình mạnh một điều kiện thị trường; giảm overfitting đơn lẻ |

### Nhóm Bảo Mật

| Câu hỏi client | Trả lời ngắn |
|----------------|--------------|
| Investor A xem số dư Investor B qua chatbot? | JWT isolation — chỉ gọi API của user đang đăng nhập |
| Sửa OCR để gian lận CCCD? | Backend lấy dữ liệu từ EkycSession, không tin payload Bước 4 |
| Ảnh CCCD lưu thế nào? | Private storage; face → vector template, không reverse được |
| Specialist tự tạo lệnh và tự duyệt? | RBAC tách quyền; người approve khác người tạo (lệnh giá trị lớn) |

---

## Gợi Ý Chuẩn Bị Demo

### Tài Khoản Cần Sẵn

- 1 Investor đã eKYC, có số dư
- 1 Specialist + 1 Approver (admin)
- Dữ liệu mã FPT/HPG có forecast & báo cáo AI sẵn

### Tránh Trong 10 Phút

- Không chạy Regenerate All (chờ queue lâu)
- Không demo PayOS thật — dùng VietQR hoặc giao dịch đã Completed
- Không train lại model ML

### Plan B Nếu AI Chậm

- Mở báo cáo AI đã `completed`
- Show biểu đồ forecast đã cache
- Chatbot: câu hỏi số dư (API nhanh)

---

## Slide Đề Xuất (7 Slide)

1. **Title** — SmartFund: Nền tảng quản lý quỹ thông minh
2. **Kiến trúc 4 tầng** — sơ đồ Mermaid từ [project_defense_master_guide.md](./project_defense_master_guide.md)
3. **Investor Journey** — eKYC → Deposit → CCQ
4. **Fund Operations** — Orders → NAV → Reconciliation
5. **AI Stack** — News → Sentiment → Forecast → Recommendation → RAG
6. **Trust & Compliance** — Maker-Checker, idempotency, cut-off
7. **Tổng kết & Roadmap** — giá trị + bước tiếp theo (nếu có)

---

## Danh Mục Tài Liệu Tham Chiếu

| # | Tài liệu | Link |
|---|----------|------|
| 1 | Luồng Nạp Tiền | [deposit_flow_analysis.md](./deposit_flow_analysis.md) |
| 2 | Đăng Ký & eKYC | [ekyc_registration_flow_analysis.md](./ekyc_registration_flow_analysis.md) |
| 3 | Đồng Bộ Dữ Liệu Giá | [market_data_flow_analysis.md](./market_data_flow_analysis.md) |
| 4 | Giao Dịch CCQ | [fund_certificate_transaction_flow.md](./fund_certificate_transaction_flow.md) |
| 5 | Quản Lý Lệnh Giao Dịch | [order_management_flow_analysis.md](./order_management_flow_analysis.md) |
| 6 | Dự Báo Giá AI | [price_forecasting_flow_analysis.md](./price_forecasting_flow_analysis.md) |
| 7 | Khuyến Nghị Giao Dịch AI | [ai_recommendations_flow_analysis.md](./ai_recommendations_flow_analysis.md) |
| 8 | RAG Chatbot | [rag_chatbot_flow_analysis.md](./rag_chatbot_flow_analysis.md) |
| 9 | Phân Tích Cảm Xúc | [sentiment_analysis_flow_analysis.md](./sentiment_analysis_flow_analysis.md) |
| 10 | Quản Lý Báo Cáo AI | [ai_report_management_flow_analysis.md](./ai_report_management_flow_analysis.md) |
| 11 | Quản Lý Kế Toán NAV | [nav_management_flow_analysis.md](./nav_management_flow_analysis.md) |
| 12 | Thu Thập Tin Tức | [news_collection_flow_analysis.md](./news_collection_flow_analysis.md) |
| — | Cẩm nang tổng hợp | [project_defense_master_guide.md](./project_defense_master_guide.md) |
| — | Khả năng chống chịu client | [client_robustness_scenarios.md](./client_robustness_scenarios.md) |
