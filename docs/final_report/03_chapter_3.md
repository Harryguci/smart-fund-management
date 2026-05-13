# CHƯƠNG 3: PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG (ANALYSIS & DESIGN)

Chương này trình bày phân tích yêu cầu chức năng và phi chức năng; **sơ đồ luồng nghiệp vụ (BFD)** và **sơ đồ luồng dữ liệu (DFD)** ở các mức 0–1–2; **đặc tả use case** (tác nhân, sơ đồ, **ánh xạ FR → UC**, đặc tả chi tiết); thiết kế luồng xử lý (activity/sequence); thiết kế cơ sở dữ liệu theo hướng **database-per-service**; và kiến trúc tổng thể của **Smart Fund Management System (SFMS)**. Nội dung được căn cứ theo dàn bài chuẩn (`docs/final_report/std_outline.md`), bản đồ kiến trúc (`index.md`), tổng quan dự án (`docs/project_overview.md`) và luồng xác thực (`docs/AUTHENTICATION_DATA_FLOW.md`).

---

## 3.1 Phân tích yêu cầu

### 3.1.1 Yêu cầu chức năng

Yêu cầu chức năng được nhóm theo **bounded context** tương ứng các microservice và route trên **API Gateway** (tham chiếu `index.md`).

#### A. Nhóm Định danh & hồ sơ nhà đầu tư

| Mã | Chức năng | Mô tả | Ghi chú gateway / dịch vụ |
| :--- | :--- | :--- | :--- |
| FR-IM-01 | Đăng ký / đăng nhập | Người dùng đăng ký tài khoản (nhà đầu tư/chuyên viên theo luồng public), đăng nhập bảo mật | OAuth2/OIDC qua Identity; client NextAuth |
| FR-IM-02 | Quản lý phiên & token | Gia hạn access token, đăng xuất an toàn | Refresh token; revoke theo policy |
| FR-IM-03 | Hồ sơ nhà đầu tư | Xem/cập nhật thông tin hồ sơ được phép chỉnh sửa | `/api/investor-profile/*` |
| FR-IM-04 | eKYC | Nộp giấy tờ/ảnh, theo dõi trạng thái xác minh | `/api/ekyc/*` |
| FR-IM-05 | Số dư & chứng chỉ quỹ | Tra cứu số dư, lịch sử biến động liên quan CCQ | `/api/fund-balance/*` |
| FR-IM-06 | Thanh toán (phạm vi đồ án) | Ghi nhận/luồng thanh toán ở mức tích hợp demo | `/api/payment/*` |
| FR-IM-07 | Thông báo | Gửi/nhận thông báo giao dịch, nhắc hệ thống | `/api/notification/*`, `/api/notifications/*` |

#### B. Nhóm Thị trường & giao dịch

| Mã | Chức năng | Mô tả | Ghi chú |
| :--- | :--- | :--- | :--- |
| FR-MT-01 | Dữ liệu thị trường | Tra cứu giá, mã chứng khoán, dữ liệu phục vụ danh mục | MarketData; tích hợp nguồn VN qua VnStock (theo `index.md`) |
| FR-MT-02 | Đặt lệnh mua/bán | Tạo lệnh subscription/redemption CCQ (theo nghiệp vụ triển khai) | `/api/trading/*` |
| FR-MT-03 | Giám sát tuân thủ | Kiểm tra hạn mức, cảnh báo theo quy tắc | ComplianceService |

#### C. Nhóm Kế toán quỹ & NAV

| Mã | Chức năng | Mô tả | Ghi chú |
| :--- | :--- | :--- | :--- |
| FR-AC-01 | Tính NAV | Tổng hợp giá trị tài sản, nợ phải trả, số CCQ lưu hành; xuất NAV | AccountingService `/api/accounting/*` |
| FR-AC-02 | Kích hoạt tính NAV | Theo lịch (batch) hoặc kích hoạt thủ công (operator) | Phối hợp MarketData + FundBalance |

#### D. Nhóm AI Intelligence

| Mã | Chức năng | Mô tả | Ghi chú |
| :--- | :--- | :--- | :--- |
| FR-AI-01 | Sentiment | Phân tích sentiment tin tức/ticker | `/api/sentiment/*` |
| FR-AI-02 | Predictive analytics | Dự báo dòng tiền, cảnh báo thanh khoản (MVP) | `/api/predictive/*` |
| FR-AI-03 | Price forecasting | Dự báo giá/biến động theo mô hình triển khai | `/api/forecast/*` |
| FR-AI-04 | Financial RAG | Tải PDF quỹ, ingest chunk + embedding, hỏi đáp có trích dẫn nguồn | `/api/rag/v1/*`, `/api/financial-rag/v1/*` |
| FR-AI-05 | News crawler & ETL | Thu thập tin, làm sạch và đưa vào pipeline ML | Dịch vụ Python độc lập |

#### E. Nhóm Quản trị, kiểm toán & công khai

| Mã | Chức năng | Mô tả |
| :--- | :--- | :--- |
| FR-OP-01 | Kiểm toán hoạt động | Ghi nhận hành động quan trọng phục vụ truy vết |
| FR-OP-02 | Cổng quản trị | Quản lý quỹ, duyệt hồ sơ, dashboard AI theo vai trò finance-admin |
| FR-OP-03 | Website công khai | Giới thiệu sản phẩm, định hướng đăng ký/đăng nhập |

**Ghi chú phạm vi triển khai RAG:** Theo kiến trúc tài liệu dự án, Financial RAG phục vụ chủ yếu **kênh quản trị quỹ** (upload tài liệu, truy vấn theo ngữ cảnh quỹ). Luồng “chatbot cho nhà đầu tư” có thể được mở rộng trong tương lai nhưng không nhất thiết là phần cứng của mọi bản triển khai.

### 3.1.2 Yêu cầu phi chức năng

| Mã | Nhóm NFR | Yêu cầu | Cách đo / thiết kế đáp ứng |
| :--- | :--- | :--- | :--- |
| NFR-01 | Hiệu năng | API đọc thường xuyên (profile, market quote) phản hồi nhanh; batch NAV không block toàn hệ thống | Cache Redis; tách worker/batch; chỉ mục DB |
| NFR-02 | Khả dụng | Giảm “điểm chết đơn lẻ”: lỗi một microservice không làm sập toàn bộ gateway | Circuit breaker, health check, scale theo dịch vụ |
| NFR-03 | Bảo mật | Xác thực tập trung OIDC; gateway kiểm JWT trước khi forward | JwtBearer + JWKS; policy theo route |
| NFR-04 | Toàn vẹn dữ liệu | Giao dịch tài chính ghi nhận đúng ACID trong phạm vi một dịch vụ | PostgreSQL transaction; idempotency key cho job |
| NFR-05 | Khả năng mở rộng | Stateless service; scale ngang các instance API | Container hóa; không lưu session trong tiến trình app |
| NFR-06 | Quan sát được | Theo dõi request, log tập trung, trace phân tán | OpenTelemetry + Serilog trên gateway (theo `gateway/ApiGateway.csproj`) |
| NFR-07 | Tuân thủ & phân quyền | RBAC theo role/permission; phân tách route public/protected | ABP permission; gateway policies |

**Mục tiêu định lượng tham chiếu (điều chỉnh theo kết quả đo Chương 4):** Ví dụ thiết kế có thể đặt ngưỡng *p95* độ trễ gateway cho API đọc dưới vài trăm ms ở môi trường lab; NAV batch cho quy mô demo trong thời gian chấp nhận được. Các con số cụ thể nên được **đo lại và ghi nhận** trong chương thử nghiệm, tránh cam kết SLA production trong phạm vi đồ án.

### 3.1.3 Sơ đồ luồng nghiệp vụ (BFD — Business Flow Diagram)

**BFD** mô tả **chuỗi hoạt động nghiệp vụ** (ai làm gì, theo thứ tự nào) ở các mức độ trừu tượng tăng dần. Khác với DFD (tập trung **luồng dữ liệu** giữa tiến trình và kho dữ liệu), BFD phục vụ đối thoại với chuyên gia nghiệp vụ quỹ và làm cơ sở cho đặc tả use case.

**Quy ước ký hiệu trong các sơ đồ Mermaid dưới đây:**

| Ký hiệu / hình dạng | Ý nghĩa (BFD) |
| :--- | :--- |
| Hình thoi / nút bắt đầu–kết thúc | Điểm vào / điểm ra luồng |
| Hình chữ nhật bo góc | Bước nghiệp vụ (hoạt động) |
| Hình chữ nhật có nhãn `subgraph` | Nhóm chức năng nghiệp vụ |
| Mũi tên | Thứ tự thực hiện hoặc phụ thuộc |

#### 3.1.3.1 BFD mức 0 (bối cảnh nghiệp vụ)

Mức 0 thể hiện **toàn bộ phạm vi SFMS** như một “hộp đen” nghiệp vụ: các bên liên quan bên ngoài tương tác với hệ thống để thực hiện quản lý quỹ và phân tích hỗ trợ.

```mermaid
flowchart LR
  subgraph External["Tác nhân & môi trường bên ngoài"]
    INV((Nhà đầu tư))
    AMC((Đội vận hành quỹ / Tuân thủ))
    MKT((Nguồn dữ liệu thị trường))
    AIEXT((Nhà cung cấp dịch vụ AI tùy chọn))
  end

  SFMS{{"SFMS — Quản lý quỹ & AI hỗ trợ"}}

  INV <-->|"Đăng ký, eKYC, giao dịch CCQ, tra cứu"| SFMS
  AMC <-->|"Quản trị quỹ, NAV, tài liệu, giám sát"| SFMS
  MKT -->|"Giá, tin tức (API)"| SFMS
  AIEXT <-->|"Embedding / LLM (nếu dùng managed)"| SFMS
```

#### 3.1.3.2 BFD mức 1 (phân rã các khối nghiệp vụ chính)

Mức 1 mở “hộp đen” SFMS thành **năm khối nghiệp vụ** tương thích các nhóm FR tại mục 3.1.1: tiếp nhận nhà đầu tư; thị trường & giao dịch; kế toán & NAV; trí tuệ nhân tạo; quản trị & kiểm soát.

```mermaid
flowchart TB
  START([Bắt đầu luồng nghiệp vụ]) --> B1

  subgraph B1["B1 — Tiếp nhận & quản lý nhà đầu tư"]
    B1a[Đăng ký / đăng nhập OIDC]
    B1b[Quản lý hồ sơ]
    B1c[eKYC & cập nhật trạng thái]
    B1d[Số dư CCQ & thông báo]
    B1a --> B1b --> B1c --> B1d
  end

  subgraph B2["B2 — Thị trường & giao dịch"]
    B2a[Tra cứu giá / tin]
    B2b[Đặt lệnh mua-bán CCQ]
    B2c[Kiểm tra hạn mức / tuân thủ]
    B2a --> B2b --> B2c
  end

  subgraph B3["B3 — Kế toán quỹ & NAV"]
    B3a[Thu thập giá & danh mục]
    B3b[Tính NAV theo ngày / quỹ]
    B3c[Công bố / tra cứu kết quả]
    B3a --> B3b --> B3c
  end

  subgraph B4["B4 — AI Intelligence"]
    B4a[Thu thập tin & ETL]
    B4b[Sentiment / dự báo / forecasting]
    B4c[RAG: tài liệu quỹ & Q&A có nguồn]
    B4a --> B4b
    B4a --> B4c
  end

  subgraph B5["B5 — Quản trị & kiểm toán"]
    B5a[Phân quyền & audit log]
    B5b[Giám sát vận hành]
    B5a --> B5b
  end

  B1d --> B2a
  B2c --> B3a
  B3c --> ENDD([Kết thúc / báo cáo])
  B4b --> ENDD
  B4c --> ENDD
  B5b -.->|Giám sát| B1
  B5b -.->|Giám sát| B2
  B5b -.->|Giám sát| B3
  B5b -.->|Giám sát| B4
```

*Nét đứt `-.->` thể hiện giám sát song song, không chặn luồng nghiệp vụ chính.*

#### 3.1.3.3 BFD mức 2 (phân rã chi tiết hai luồng tiêu biểu)

**Quy tắc mức 2:** chọn **một–hai** luồng có giá trị báo cáo cao; tại đây phân rã **(A) Giao dịch CCQ** và **(B) Tính NAV cuối phiên**.

**(A) BFD mức 2 — Giao dịch chứng chỉ quỹ (mua/bán)**

```mermaid
flowchart TB
  A0([Nhà đầu tư gửi yêu cầu giao dịch]) --> A1[Xác thực phiên & quyền]
  A1 --> A2[Kiểm tra điều kiện hồ sơ / eKYC]
  A2 -->|Hợp lệ| A3[Nhập tham số lệnh subscription/redemption]
  A2 -->|Chưa hợp lệ| AX([Từ chối / yêu cầu bổ sung])
  A3 --> A4[Kiểm tra hạn mức & quy tắc Compliance]
  A4 -->|Đạt| A5[Ghi nhận lệnh & trạng thái]
  A4 -->|Không đạt| AY([Từ chối lệnh])
  A5 --> A6[Cập nhật số dư / thông báo]
  A6 --> AZ([Hoàn tất])
```

**(B) BFD mức 2 — Tính NAV**

```mermaid
flowchart TB
  N0([Kích hoạt NAV: lịch hoặc thủ công]) --> N1[Xác định quỹ & ngày giao dịch]
  N1 --> N2[Nạp danh mục & vị thế]
  N2 --> N3[Lấy giá đóng / định giá từng mã]
  N3 -->|Thiếu giá| NE([Báo lỗi / hoãn bước NAV])
  N3 -->|Đủ giá| N4[Tổng hợp tài sản & nợ]
  N4 --> N5[Xác định số CCQ lưu hành]
  N5 --> N6[Tính NAV/CCQ & lưu kết quả]
  N6 --> NZ([Kết thúc: công bố nội bộ / API])
```

---

### 3.1.4 Sơ đồ luồng dữ liệu (DFD — Data Flow Diagram)

**DFD** theo trường phái **Gane–Sarson / Yourdon** mô tả **tiến trình (bubble)**, **kho dữ liệu (data store)**, **luồng dữ liệu** và **tác nhân ngoài**. Trong báo cáo kỹ sư, DFD mức 0 trùng với **sơ đồ ngữ cảnh (context diagram)**; mức 1 phân rã các tiến trình chính; mức 2 phân rã một tiến trình quan trọng của mức 1.

**Quy ước trong Mermaid:**

| Ký hiệu | Ý nghĩa (DFD) |
| :--- | :--- |
| `((Tiến trình))` hoặc tròn | Tiến trình xử lý (process) |
| `[("D1: Tên kho")]` | Kho dữ liệu (data store) — tương ứng DB logic tại mục 3.4 |
| `[Tác nhân]` | Thực thể ngoài (external entity) |
| `-->|"Tên luồng dữ liệu"|` | Luồng dữ liệu có nhãn |

#### 3.1.4.1 DFD mức 0 — Sơ đồ ngữ cảnh (Context Diagram)

Một tiến trình duy nhất **0.0 SFMS** trao đổi dữ liệu với các thực thể bên ngoài.

```mermaid
flowchart LR
  INV[Nhà đầu tư]
  AMC[Quản trị viên quỹ]
  MKT[Nguồn thị trường / VnStock & API]
  AIP[Nhà cung cấp AI managed]

  P0((0.0 SFMS))

  INV <-->|"Yêu cầu dịch vụ, hồ sơ, lệnh; phản hồi trạng thái"| P0
  AMC <-->|"Cấu hình quỹ, NAV, tài liệu; báo cáo"| P0
  MKT -->|"Bản tin giá, tin tức"| P0
  P0 -->|"Truy vấn embedding/LLM"| AIP
  AIP -->|"Vector / văn bản sinh"| P0
```

#### 3.1.4.2 DFD mức 1 — Phân rã tiến trình chính

Mức 1 bóc **0.0** thành các tiến trình **1.0–5.0** và các kho **D1–D7** (database-per-service — khớp mục 3.4).

```mermaid
flowchart TB
  INV[Nhà đầu tư]
  AMC[Quản trị viên]
  MKT[Nguồn thị trường]

  subgraph Stores["Kho dữ liệu (logical)"]
    D1[("D1: IdentityDB")]
    D2[("D2: InvestorProfileDB")]
    D3[("D3: EkycDB")]
    D4[("D4: Trading & FundBalance DB")]
    D5[("D5: AccountingDB")]
    D6[("D6: MarketData cache/DB")]
    D7[("D7: RAG / Sentiment DB")]
  end

  P1((1.0 Định danh OIDC))
  P2((2.0 Hồ sơ & eKYC))
  P3((3.0 Lệnh & số dư CCQ))
  P4((4.0 Tính NAV))
  P5((5.0 AI: sentiment / forecast / RAG))

  INV -->|"Đăng ký / token"| P1
  P1 <-->|"User, role"| D1
  INV -->|"Hồ sơ"| P2
  AMC -->|"Duyệt / cấu hình"| P2
  P2 <-->|"Profile"| D2
  P2 <-->|"Hồ sơ eKYC"| D3

  INV -->|"Lệnh mua/bán"| P3
  P3 <-->|"Orders, positions"| D4
  MKT -->|"Quotes"| P4
  P4 <-->|"Giá tham chiếu"| D6
  P4 <-->|"Holdings, liabilities, NAV"| D5

  AMC -->|"PDF, câu hỏi"| P5
  P5 <-->|"Chunks, vectors, logs"| D7
  P5 -->|"Câu trả lời + nguồn"| AMC
  P3 -->|"Xác nhận lệnh"| INV
  P4 -->|"Bản ghi NAV"| AMC
```

*Gateway (YARP) có thể được mô hình hóa như **kênh vận chuyển** giữa client và các tiến trình 1.0–5.0; ở DFD cổ điển thường gộp vào biên hệ thống hoặc vẽ riêng ở mức triển khai (Chương 3.5).*

#### 3.1.4.3 DFD mức 2 — Phân rã tiến trình 4.0 (Tính NAV)

Mức 2 minh họa chi tiết **tiến trình 4.0** thành **4.1–4.4**, phản ánh logic trong `NavCalculatorService` (nạp vị thế → lấy giá → tổng tài sản/nợ → số CCQ → NAV).

```mermaid
flowchart TB
  AMC[Quản trị / Scheduler]
  MKT[Nguồn giá thị trường]

  D5a[("D5a: Holdings / portfolio")]
  D5b[("D5b: Liabilities")]
  D5c[("D5c: Share class / CCQ outstanding")]
  D5d[("D5d: NavCalculation records")]

  P41((4.1 Nạp danh mục & vị thế))
  P42((4.2 Định giá từng chứng khoán))
  P43((4.3 Tổng hợp tài sản & nợ))
  P44((4.4 Tính NAV & ghi kết quả))

  AMC -->|"fundId, ngày NAV"| P41
  P41 <-->|"Holding rows"| D5a
  P41 --> P42
  MKT -->|"Giá theo symbol/date"| P42
  P42 --> P43
  P43 <-->|"Tổng nợ"| D5b
  P43 --> P44
  P44 <-->|"Outstanding shares"| D5c
  P44 <-->|"NavCalculation"| D5d
  P44 -->|"NavCalculationDto"| AMC
```

#### 3.1.4.4 DFD mức 2 — Phân rã tiến trình 5.0 (Financial RAG)

Mức 2 cho **5.0** tách **upload**, **ingest nền**, **truy vấn** — khớp `FinancialRAGService` (API + Celery + `query_fund`).

```mermaid
flowchart TB
  AMC[Quản trị viên]

  D7a[("D7a: Document metadata")]
  D7b[("D7b: Chunks + embeddings")]
  D7c[("D7c: Query logs")]

  P51((5.1 Tiếp nhận PDF & enqueue))
  P52((5.2 Ingest: chunk & embed))
  P53((5.3 Truy vấn RAG & trả lời))

  AMC -->|"multipart PDF"| P51
  P51 <-->|"status=processing"| D7a
  P51 -->|"IngestionJob"| P52
  P52 <-->|"chunks, vectors"| D7b
  P52 -->|"status=ready/failed"| D7a

  AMC -->|"question, fundId"| P53
  P53 <-->|"top-k retrieval"| D7b
  P53 -->|"answer, sources, latency"| AMC
  P53 -.->|"best-effort log"| D7c
```

---

## 3.2 Đặc tả Use Case

### 3.2.1 Tác nhân (Actors)

| Actor | Mô tả |
| :--- | :--- |
| **Khách / công chúng** | Truy cập website công khai, đọc giới thiệu SFMS (chưa đăng nhập) |
| **Nhà đầu tư** | Đăng ký/đăng nhập, eKYC, tra cứu thị trường, đặt lệnh, theo dõi số dư, thanh toán (phạm vi demo), thông báo, xem sentiment/dự báo (nếu UI mở cho investor) |
| **Ứng viên chuyên viên** | Gửi hồ sơ đăng ký chuyên viên chờ phê duyệt (theo luồng public registration) |
| **Quản trị viên / Chuyên viên quỹ** | Quản lý quỹ, duyệt/từ chối hồ sơ & đăng ký chuyên viên, vận hành NAV, tài liệu RAG, dashboard AI, tuân thủ, audit |
| **Hệ thống bên ngoài** | Nguồn dữ liệu thị trường (API, VnStock), nhà cung cấp embedding/LLM (managed) |
| **Scheduler / Worker** | Job nền: NAV định kỳ, Celery ingest RAG, batch sentiment, crawler/ETL |

### 3.2.2 Sơ đồ Use Case tổng quát

Sơ đồ sau mô tả các nhóm chức năng chính và quan hệ “bao gồm/mở rộng” ở mức khái niệm. Khi chèn vào Word, có thể export hình từ Mermaid hoặc vẽ lại bằng Enterprise Architect theo cùng topology.

*Bổ sung so với phiên bản trước:* tác nhân **Khách**, **Ứng viên chuyên viên**, **Scheduler/Worker**; các use case **thanh toán, thông báo, tuân thủ, audit, đăng ký chuyên viên, website công khai, ETL/crawler nền**, và **gia hạn token**.

```mermaid
flowchart TB
  subgraph Actors
    PUB((Khách / công chúng))
    INV((Nhà đầu tư))
    SPEC((Ứng viên chuyên viên))
    ADM((Quản trị viên))
    EXT((Nguồn dữ liệu thị trường))
    AIEXT((Dịch vụ AI bên ngoài))
    SYS((Scheduler / Worker))
  end

  subgraph UC_Public["Nhóm công khai"]
    UC0[Xem website & giới thiệu]
  end

  subgraph UC_Reg["Nhóm đăng ký"]
    UC1[Đăng ký tài khoản nhà đầu tư]
    UC1b[Đăng ký chuyên viên chờ duyệt]
    UC1c[Phê duyệt / từ chối đăng ký chuyên viên]
  end

  subgraph UC_Investor["Nhóm Investor / Identity"]
    UC2[Đăng nhập OIDC]
    UC2b[Gia hạn token / refresh]
    UC3[Nộp eKYC]
    UC4[Tra cứu hồ sơ & số dư]
    UC5[Đặt lệnh mua/bán CCQ]
  end

  subgraph UC_Market["Nhóm Market / Trading"]
    UC6[Tra cứu giá & tin thị trường]
    UC7[Đặt lệnh giao dịch]
    UC18[Kiểm tra hạn mức & tuân thủ]
  end

  subgraph UC_PayNotif["Thanh toán & thông báo"]
    UC16[Thanh toán / ghi nhận giao dịch demo]
    UC17[Nhận & xem thông báo]
  end

  subgraph UC_Accounting["Nhóm Accounting / NAV"]
    UC8[Chạy tính NAV]
    UC9[Tra cứu lịch sử NAV]
  end

  subgraph UC_AI["Nhóm AI Intelligence"]
    UC10[Phân tích sentiment]
    UC11[Dự báo dòng tiền / thanh khoản]
    UC12[Dự báo giá]
    UC13[Tải PDF & ingest RAG]
    UC14[Truy vấn RAG theo quỹ]
    UC20[Thu thập tin & ETL / crawler nền]
  end

  subgraph UC_Gov["Quản trị & kiểm toán"]
    UC19[Tra cứu nhật ký kiểm toán]
  end

  PUB --> UC0
  INV --> UC1
  SPEC --> UC1b
  ADM --> UC1c

  INV --> UC2
  INV --> UC2b
  INV --> UC3
  INV --> UC4
  INV --> UC5
  INV --> UC6
  INV --> UC10
  INV --> UC16
  INV --> UC17

  UC5 -.->|bao gồm kiểm tra| UC18
  UC5 -.->|mở rộng| UC7

  ADM --> UC8
  ADM --> UC9
  ADM --> UC13
  ADM --> UC14
  ADM --> UC10
  ADM --> UC11
  ADM --> UC12
  ADM --> UC18
  ADM --> UC19

  SYS --> UC8
  SYS --> UC20
  UC13 -.->|hàng đợi ingest| SYS

  UC6 --> EXT
  UC8 --> UC6
  UC10 --> AIEXT
  UC14 --> AIEXT
  UC20 --> EXT
```

#### 3.2.2a Ánh xạ yêu cầu chức năng (FR) → Use case

| Mã FR (mục 3.1.1) | Use case tương ứng trên sơ đồ / đặc tả |
| :--- | :--- |
| FR-OP-03 | **UC0** — Website công khai |
| FR-IM-01 | **UC1**, **UC2** — Đăng ký, đăng nhập; đăng ký chuyên viên **UC1b** + **UC1c** (phê duyệt) |
| FR-IM-02 | **UC2b** — Refresh token (bổ sung đặc tả **UC-15**) |
| FR-IM-03 | **UC4** (hồ sơ) |
| FR-IM-04 | **UC3** — eKYC (**UC-04**) |
| FR-IM-05 | **UC4** (số dư CCQ) |
| FR-IM-06 | **UC16** — Thanh toán (**UC-16**) |
| FR-IM-07 | **UC17** — Thông báo (**UC-17**) |
| FR-MT-01 | **UC6** |
| FR-MT-02 | **UC5**, **UC7** |
| FR-MT-03 | **UC18** — Tuân thủ / hạn mức (**UC-18**) |
| FR-AC-01, FR-AC-02 | **UC8**, **UC9** |
| FR-AI-01 | **UC10** |
| FR-AI-02 | **UC11** |
| FR-AI-03 | **UC12** |
| FR-AI-04 | **UC13**, **UC14** |
| FR-AI-05 | **UC20** — Crawler & ETL nền (**UC-20**) |
| FR-OP-01 | **UC19** — Audit (**UC-19**) |
| FR-OP-02 | **UC1c**, **UC8–UC14**, **UC18**, **UC19** (các chức năng cổng quản trị) |

### 3.2.3 Đặc tả chi tiết một số Use Case tiêu biểu

*Quy ước mã:* trên sơ đồ Mermaid, nhãn **UC1…UC20** là tên hiển thị; trong bảng đặc tả dưới đây dùng mã **UC-xx** (hai chữ số) để tham chiếu chéo với mục **3.2.2a**. Ví dụ nút **UC3** (Nộp eKYC) tương ứng đặc tả **UC-04**.

#### UC-02 — Đăng nhập (OAuth2 Authorization Code + PKCE)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Xác thực người dùng và cấp access token để gọi API qua gateway |
| **Tác nhân chính** | Nhà đầu tư / Quản trị viên |
| **Tiền điều kiện** | Tài khoản tồn tại trên IdentityService; client OIDC đã đăng ký |
| **Hậu điều kiện thành công** | Session NextAuth có access token (và refresh token nếu cấu hình); người dùng vào được vùng bảo vệ |
| **Luồng chính** | (1) Chọn đăng nhập (2) Sinh PKCE (3) Redirect `/connect/authorize` (4) Nhập credential (5) Nhận authorization code (6) Đổi code lấy token (7) Lưu session an toàn |
| **Luồng ngoại lệ** | Sai mật khẩu; state không khớp; hủy đăng nhập |

*Nguồn kỹ thuật:* `docs/AUTHENTICATION_DATA_FLOW.md`.

#### UC-04 — Nộp eKYC

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Thu thập bằng chứng định danh điện tử, cập nhật trạng thái hồ sơ |
| **Tác nhân** | Nhà đầu tư |
| **Tiền điều kiện** | Đã đăng nhập |
| **Hậu điều kiện** | Hồ sơ ở trạng thái chờ duyệt / đã xác minh / từ chối (theo quy tắc nghiệp vụ) |
| **Ghi chú kiến trúc** | eKYC là microservice riêng; đồng bộ trạng thái có thể qua API hoặc message tùy triển khai |

#### UC-14 — Truy vấn Financial RAG (theo quỹ)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Trả lời câu hỏi dựa trên tài liệu đã ingest, kèm trích dẫn |
| **Tác nhân** | Quản trị viên (finance-admin) |
| **Tiền điều kiện** | Có tài liệu trạng thái “ready”; token hợp lệ |
| **Hậu điều kiện** | API trả JSON: câu trả lời, confidence, sources |
| **Ràng buộc** | Phải truyền ngữ cảnh quỹ (`fundId`, payload context) để giới hạn phạm vi retrieval |

#### UC-00 — Xem website công khai

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Giới thiệu SFMS, định hướng đăng ký/đăng nhập mà không cần tài khoản |
| **Tác nhân** | Khách / công chúng |
| **Tiền điều kiện** | Không |
| **Hậu điều kiện** | Người dùng có thể chuyển tới luồng đăng ký hoặc đăng nhập |
| **Luồng chính** | Truy cập trang chủ → đọc nội dung marketing → (tuỳ chọn) chọn Đăng ký / Đăng nhập |

#### UC-01 — Đăng ký tài khoản nhà đầu tư

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Tạo tài khoản nhà đầu tư qua luồng đăng ký public (multipart + thông tin hồ sơ theo API gateway) |
| **Tác nhân** | Nhà đầu tư |
| **Tiền điều kiện** | Chưa có phiên hoặc chưa có tài khoản hợp lệ |
| **Hậu điều kiện** | Tài khoản được tạo hoặc nhận thông báo bước tiếp theo (xác minh email / chờ duyệt — theo cấu hình Identity) |
| **Luồng ngoại lệ** | Trùng email, lỗi validate, lỗi upload giấy tờ |

#### UC-01b / UC-01c — Đăng ký & phê duyệt chuyên viên

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Ứng viên nộp hồ sơ; quản trị viên có quyền `ApproveSpecialistRegistration` phê duyệt hoặc từ chối |
| **Tác nhân** | Ứng viên chuyên viên; Quản trị viên |
| **Tiền điều kiện** | Endpoint public registration và portal admin IAM hoạt động |
| **Hậu điều kiện** | Trạng thái hồ sơ *pending* → *approved* / *rejected* với lý do |
| **Ghi chú** | Luồng mô tả trong `smartfund-frontend/README.md` (Admin → Specialist applications) |

#### UC-15 — Gia hạn phiên (Refresh token)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Lấy access token mới khi token cũ hết hạn, duy trì phiên làm việc |
| **Tác nhân** | Nhà đầu tư / Quản trị viên (qua NextAuth) |
| **Tiền điều kiện** | Có refresh token hợp lệ (nếu cấu hình `offline_access`) |
| **Hậu điều kiện** | Session được cập nhật; API gateway tiếp tục chấp nhận Bearer token mới |
| **Nguồn kỹ thuật** | `docs/AUTHENTICATION_DATA_FLOW.md` mục Token Refresh |

#### UC-16 — Thanh toán (phạm vi demo)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Ghi nhận hoặc mô phỏng luồng thanh toán liên quan giao dịch quỹ trong môi trường phát triển |
| **Tác nhân** | Nhà đầu tư; (tuỳ nghiệp vụ) Quản trị viên đối soát |
| **Tiền điều kiện** | PaymentService khả dụng; có token hợp lệ |
| **Hậu điều kiện** | Giao dịch thanh toán ở trạng thái xác định (thành công/thất bại demo) |
| **Giới hạn** | Không thay thế cổng ngân hàng production (đã nêu Chương 1) |

#### UC-17 — Nhận & xem thông báo

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Gửi/nhận thông báo (email/push/in-app theo triển khai) cho sự kiện: eKYC, lệnh, NAV, lỗi hệ thống |
| **Tác nhân** | Nhà đầu tư; Quản trị viên |
| **Tiền điều kiện** | NotificationService sẵn sàng; người dùng đã xác thực khi cần |
| **Hậu điều kiện** | Danh sách thông báo được cập nhật; trạng thái đã đọc (nếu có) |

#### UC-18 — Kiểm tra hạn mức & tuân thủ

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Áp dụng quy tắc hạn mức / rủi ro trước hoặc sau khi ghi nhận lệnh (theo policy ComplianceService) |
| **Tác nhân** | Hệ thống (tự động); Quản trị viên (cấu hình, xử lý ngoại lệ) |
| **Tiền điều kiện** | Quy tắc tuân thủ đã được định nghĩa trong phạm vi triển khai |
| **Hậu điều kiện** | Lệnh được chấp nhận, từ chối, hoặc chuyển trạng thái chờ xử lý thủ công |
| **Quan hệ** | Use case **bao gồm** (include) trong **Đặt lệnh** (UC5) trên sơ đồ |

#### UC-19 — Tra cứu nhật ký kiểm toán

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Ghi nhận và tra cứu hành động quan trọng phục vụ truy vết nội bộ |
| **Tác nhân** | Quản trị viên (quyền phù hợp) |
| **Tiền điều kiện** | AuditService hoạt động; có token finance/admin tùy route |
| **Hậu điều kiện** | Nhật ký được lọc theo thời gian/người dùng/hành động |

#### UC-20 — Thu thập tin & ETL nền (Crawler / Pipeline)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Thu thập tin tài chính, làm sạch và đưa dữ liệu vào pipeline phục vụ sentiment / mô hình ML |
| **Tác nhân** | Scheduler / Worker; có thể kích hoạt thủ công qua vận hành |
| **Tiền điều kiện** | NewsCrawlerService / ETLPipelineService cấu hình nguồn và hàng đợi |
| **Hậu điều kiện** | Dữ liệu mới trong kho phục vụ AI hoặc báo lỗi job có log |

#### UC-11 — Dự báo dòng tiền & cảnh báo thanh khoản (Predictive analytics)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Xem dự báo net flow, khoảng tin cậy hoặc cảnh báo thanh khoản theo `fundId` (MVP) |
| **Tác nhân** | Quản trị viên (finance-admin); có thể mở cho nhà đầu tư nếu cấu hình sản phẩm |
| **Tiền điều kiện** | PredictiveAnalyticsService và nguồn dữ liệu FundBalance hoạt động |
| **Hậu điều kiện** | API trả chuỗi dự báo / cảnh báo theo contract gateway `/api/predictive/*` |

#### UC-12 — Dự báo giá (Price forecasting)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Tra cứu dự báo giá / xu hướng tài sản theo mô hình triển khai |
| **Tác nhân** | Quản trị viên (thường); nhà đầu tư nếu có màn hình tương ứng |
| **Tiền điều kiện** | PriceForecastingService khả dụng |
| **Hậu điều kiện** | Phản hồi JSON theo route `/api/forecast/*` |

#### UC-13 — Tải tài liệu PDF & ingest RAG

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Đăng tải báo cáo PDF quỹ, tạo bản ghi `processing`, worker ingest chunk + embedding tới trạng thái `ready` / `failed` |
| **Tác nhân** | Quản trị viên (finance-admin) |
| **Tiền điều kiện** | `DATABASE_URL`, khóa embedding/LLM hợp lệ; Celery worker chạy khi ingest bất đồng bộ |
| **Hậu điều kiện** | Tài liệu xuất hiện trong danh sách có `errorMessage` nếu thất bại; sẵn sàng cho **UC-14** |
| **Ghi chú** | Chi tiết kỹ thuật: `modules/AIIntelligence/services/FinancialRAGService/README.md` |

---

## 3.3 Thiết kế luồng xử lý (Activity / Sequence Diagrams)

### 3.3.1 Sequence — Đăng nhập OAuth2 + PKCE (NextAuth ↔ IdentityService)

Luồng sau khớp mô tả trong `docs/AUTHENTICATION_DATA_FLOW.md` (rút gọn bước cho gọn báo cáo).

```mermaid
sequenceDiagram
  autonumber
  actor U as Người dùng
  participant B as Browser
  participant N as NextAuth (Next.js)
  participant I as IdentityService (OpenIddict)

  U->>B: Chọn Đăng nhập
  B->>N: Bắt đầu session OAuth
  N->>N: Sinh code_verifier, code_challenge (S256)
  B->>I: GET /connect/authorize (client_id, scope, PKCE, state)
  I-->>B: Trang đăng nhập ABP
  U->>B: Nhập username/password
  B->>I: Gửi credential
  I-->>B: Redirect callback ?code=&state=
  B->>N: Callback NextAuth
  N->>I: POST /connect/token (authorization_code + code_verifier)
  I-->>N: access_token, refresh_token, id_token
  N-->>B: Set session (httpOnly cookie / encrypted JWT)
  B-->>U: Vào ứng dụng đã xác thực
```

### 3.3.2 Sequence — Gọi API qua Gateway (JWT validation + forward)

```mermaid
sequenceDiagram
  autonumber
  participant FE as Frontend (Next.js)
  participant GW as API Gateway (YARP)
  participant BE as Backend Microservice

  FE->>GW: HTTPS + Authorization: Bearer access_token
  GW->>GW: JwtBearer: parse JWT, JWKS, RS256, exp/aud/iss
  GW->>GW: Áp dụng AuthorizationPolicy theo route
  GW->>BE: Forward + header correlation (ví dụ X-Request-Id)
  BE-->>GW: JSON response
  GW-->>FE: JSON response
```

*Chi tiết bước kiểm token:* trích `Authorization` header, lấy public key qua **JWKS**, xác thực chữ ký **RS256**, kiểm tra `exp`, `nbf`, `aud`, `iss`, trích `sub`/roles phục vụ authorization — theo `docs/AUTHENTICATION_DATA_FLOW.md` mục “API Gateway Token Validation”.

### 3.3.3 Activity — Quy trình eKYC (mức nghiệp vụ)

```mermaid
flowchart TD
  A[Bắt đầu] --> B{Đã đăng nhập?}
  B -- Không --> Z[Kết thúc: yêu cầu đăng nhập]
  B -- Có --> C[Chọn loại giấy tờ / tải ảnh]
  C --> D[Gửi hồ sơ lên EkycService qua Gateway]
  D --> E{Hợp lệ định dạng & kích thước?}
  E -- Không --> F[Trả lỗi cho người dùng]
  E -- Có --> G[Xử lý OCR / so khớp khuôn mặt theo policy]
  G --> H{Kết quả xác minh}
  H -- Đạt --> I[Cập nhật trạng thái hồ sơ: Verified]
  H -- Không đạt --> J[Trạng thái Rejected + lý do]
  I --> K[Kết thúc thành công]
  J --> K
  F --> Z
```

### 3.3.4 Sequence — Truy vấn Financial RAG (retrieve + generate)

```mermaid
sequenceDiagram
  autonumber
  actor ADM as Quản trị viên
  participant FE as Admin UI
  participant GW as API Gateway
  participant RAG as FinancialRAGService
  participant DB as PostgreSQL + pgvector
  participant LLM as LLM Provider

  ADM->>FE: Nhập câu hỏi + chọn ngữ cảnh quỹ
  FE->>GW: POST /api/rag/v1/funds/{fundId}/query + Bearer token
  GW->>RAG: Forward (JWT đã kiểm)
  RAG->>RAG: Embedding câu hỏi
  RAG->>DB: Vector search top-k chunks
  DB-->>RAG: Danh sách đoạn văn + metadata trang
  RAG->>LLM: Prompt = câu hỏi + ngữ cảnh trích xuất
  LLM-->>RAG: Câu trả lời + (tuỳ cấu hình) confidence
  RAG-->>GW: JSON answer + sources
  GW-->>FE: Hiển thị kèm trích dẫn
```

**Upload & ingest (bất đồng bộ):** `POST .../documents` có thể trả ngay bản ghi `processing`, worker Celery xử lý PDF → chunk → embedding → lưu vector → `ready`/`failed` (theo kiến trúc mô tả trong `modules/AIIntelligence/services/FinancialRAGService/README.md`).

### 3.3.5 Sequence — Tính NAV cuối phiên (khái niệm tích hợp)

```mermaid
sequenceDiagram
  autonumber
  participant SCH as Scheduler / Operator
  participant ACC as AccountingService
  participant MD as MarketDataService
  participant FB as FundBalanceService
  participant DB as AccountingDB

  SCH->>ACC: Trigger job NAV (theo lịch hoặc thủ công)
  ACC->>MD: Lấy giá chốt / định giá tài sản danh mục
  MD-->>ACC: Bảng giá & metadata
  ACC->>FB: Lấy số dư / nợ / chỉ tiêu phục vụ NAV
  FB-->>ACC: Dữ liệu nghiệp vụ
  ACC->>ACC: Áp dụng công thức NAV theo quy tắc kế toán quỹ
  ACC->>DB: Ghi NavRecord / bút toán liên quan
  ACC-->>SCH: Báo cáo hoàn tất / log lỗi từng bước
```

---

## 3.4 Thiết kế cơ sở dữ liệu

### 3.4.1 Nguyên tắc Database-per-service

SFMS áp dụng **mỗi microservice sở hữu schema/database riêng** (khái niệm database-per-service) nhằm:

- Giảm coupling trực tiếp giữa các team và các bảng dữ liệu;
- Cho phép scale và migration độc lập;
- Buộc tích hợp giữa bounded context qua **API** hoặc **sự kiện**, thay vì join SQL xuyên dịch vụ.

Hệ quả: cần thiết kế **nhất quán cuối (eventual consistency)** cho một số chỉ tiêu xuyên dịch vụ (ví dụ trạng thái hồ sơ sau eKYC).

### 3.4.2 Bản đồ CSDL logic (đặt tên theo mục đích)

| CSDL / schema logic | Dịch vụ tiêu biểu | Nội dung dữ liệu chính |
| :--- | :--- | :--- |
| **IdentityDB** | IdentityService | User, role, permission, token OIDC/OpenIddict |
| **InvestorProfileDB** | InvestorProfileService | Hồ sơ nhà đầu tư, thông tin liên hệ, liên kết user |
| **EkycDB** | EkycService | Hồ sơ eKYC, trạng thái, artifact OCR |
| **TradingDB** | TradingService | Lệnh, trạng thái khớp lệnh theo phạm vi triển khai |
| **FundBalanceDB** | FundBalanceService | Số dư CCQ, biến động số dư |
| **AccountingDB** | AccountingService | Bút toán, NAV record, tham chiếu định giá |
| **MarketDataDB** | MarketDataService | Cache series giá, metadata mã CK |
| **SentimentDB** | SentimentAnalysisService | Bài viết, sentiment aggregate/history |
| **RagDB** (`sfms_rag`) | FinancialRAGService | Metadata file, chunk, vector embedding |

*Tên thực tế của database trên PostgreSQL có thể khác theo biến môi trường; bảng trên là **logical view** phục vụ báo cáo.*

### 3.4.3 ERD khái niệm — Identity & Investor Profile (rút gọn)

```mermaid
erDiagram
  USER ||--o{ USER_ROLE : has
  ROLE ||--o{ USER_ROLE : assigned
  USER ||--|| INVESTOR_PROFILE : owns
  INVESTOR_PROFILE ||--o{ BANK_ACCOUNT : contains
  INVESTOR_PROFILE ||--o{ IDENTITY_DOCUMENT : contains

  USER {
    uuid id PK
    string email
    string password_hash
    datetime created_at
  }

  INVESTOR_PROFILE {
    uuid id PK
    uuid user_id FK
    string full_name
    string status
    datetime updated_at
  }
```

### 3.4.4 ERD khái niệm — Trading & Fund Balance (rút gọn)

```mermaid
erDiagram
  INVESTOR_PROFILE ||--o{ FUND_ORDER : places
  FUND ||--o{ FUND_ORDER : concerns
  INVESTOR_PROFILE ||--o{ FUND_POSITION : holds
  FUND ||--o{ FUND_POSITION : values

  FUND_ORDER {
    uuid id PK
    uuid investor_id FK
    uuid fund_id FK
    string side
    decimal amount
    string status
    datetime placed_at
  }

  FUND_POSITION {
    uuid id PK
    uuid investor_id FK
    uuid fund_id FK
    decimal units
    datetime as_of
  }
```

### 3.4.5 ERD khái niệm — Financial RAG (metadata + vector)

```mermaid
erDiagram
  FUND ||--o{ RAG_DOCUMENT : has
  RAG_DOCUMENT ||--o{ RAG_CHUNK : split_into

  RAG_DOCUMENT {
    uuid id PK
    uuid fund_id FK
    string filename
    string status
    string error_message
    datetime uploaded_at
  }

  RAG_CHUNK {
    uuid id PK
    uuid document_id FK
    int page
    text content
    vector embedding
  }
```

Kiểu `vector` biểu diễn cột **pgvector**; chiều vector (ví dụ 1024) theo mô hình embedding cấu hình trong dịch vụ.

### 3.4.6 Ràng buộc toàn vẹn & chỉ mục (gợi ý thiết kế)

- **Khóa ngoại** trong cùng một dịch vụ để đảm bảo quan hệ 1–n, n–1 hợp lệ.
- **Unique constraint** trên các trường tự nhiên (email user, mã lệnh nội bộ nếu có).
- **Index** cho các cột lọc theo thời gian (`placed_at`, `as_of`) và cho vector search (index phù hợp pgvector theo tài liệu ops).

---

## 3.5 Kiến trúc hệ thống

### 3.5.1 Mô hình phân lớp logic

SFMS là hệ **client–server phân tán**, không dùng MVC cổ điển đơn lớp, mà tách:

1. **Presentation layer:** Next.js (SSR/CSR tuỳ route), UI component, React Query.
2. **Edge / API layer:** API Gateway (YARP) — routing, authN/Z, rate limit, observability.
3. **Domain services layer:** microservice .NET (ABP hoặc Minimal API) và microservice Python (FastAPI).
4. **Data layer:** PostgreSQL (+ pgvector), Redis, message broker RabbitMQ.

### 3.5.2 Sơ đồ kiến trúc triển khai tổng quát

```mermaid
flowchart TB
  subgraph Client["Lớp trình bày"]
    WEB[Next.js 16 - smartfund-frontend]
  end

  subgraph Edge["Cổng API"]
    GW[API Gateway - YARP :5000]
  end

  subgraph DotNet["Microservices .NET"]
    ID[IdentityService]
    PR[InvestorProfileService]
    EK[EkycService]
    CP[ComplianceService]
    AU[AuditService]
    FB[FundBalanceService]
    PY[PaymentService]
    NT[NotificationService]
    MD[MarketDataService]
    TR[TradingService]
    AC[AccountingService]
  end

  subgraph Python["Microservices Python / FastAPI"]
    SE[SentimentAnalysisService]
    PA[PredictiveAnalyticsService]
    PF[PriceForecastingService]
    RAG[FinancialRAGService]
    NC[NewsCrawlerService]
    ET[ETLPipelineService]
  end

  subgraph Data["Hạ tầng dữ liệu"]
    PG[(PostgreSQL)]
    RD[(Redis)]
    MQ[[RabbitMQ]]
  end

  WEB -->|HTTPS REST + Bearer JWT| GW
  WEB -->|OAuth2/OIDC trực tiếp hoặc qua gateway| ID

  GW --> ID
  GW --> PR
  GW --> EK
  GW --> CP
  GW --> AU
  GW --> FB
  GW --> PY
  GW --> NT
  GW --> MD
  GW --> TR
  GW --> AC
  GW --> SE
  GW --> PA
  GW --> PF
  GW --> RAG
  GW --> NC
  GW --> ET

  ID --> PG
  PR --> PG
  EK --> PG
  TR --> PG
  AC --> PG
  RAG --> PG
  SE --> PG

  SE --> RD
  MD --> RD
  RAG --> RD

  ID --> MQ
  EK --> MQ
```

### 3.5.3 Phân nhánh route trên gateway (tham chiếu)

Bảng sau giúp độc giả liên hệ **thiết kế triển khai** với **đặc tả chức năng** (không thay thế file cấu hình YARP thực tế).

| Tiền tố path (ví dụ) | Nhóm nghiệp vụ |
| :--- | :--- |
| `/api/identity/*` | Định danh OIDC, user management |
| `/api/investor-profile/*` | Hồ sơ nhà đầu tư |
| `/api/ekyc/*` | eKYC |
| `/api/fund-balance/*` | Số dư quỹ |
| `/api/market-data/*`, `/api/trading/*` | Thị trường & giao dịch |
| `/api/accounting/*` | NAV / kế toán quỹ |
| `/api/sentiment/*`, `/api/predictive/*`, `/api/forecast/*` | AI phân tích |
| `/api/rag/v1/*`, `/api/financial-rag/v1/*` | Financial RAG |

---

## 3.6 Kết chương

Chương 3 đã hoàn thành phân tích yêu cầu (3.1, gồm **BFD** mục 3.1.3 và **DFD** mục 3.1.4 ở các mức 0–1–2), đặc tả use case với **ánh xạ FR → UC** (3.2.2a) và sơ đồ tổng quát bổ sung tác nhân/use case còn thiếu (3.2.2), đặc tả chi tiết (3.2.3), thiết kế luồng xử lý bằng sequence/activity (3.3), thiết kế dữ liệu theo database-per-service kèm ERD khái niệm (3.4), và kiến trúc phân tán qua gateway (3.5). Chương 4 sẽ trình bày môi trường triển khai, minh họa cài đặt và kịch bản kiểm thử dựa trên các luồng đã thiết kế.
