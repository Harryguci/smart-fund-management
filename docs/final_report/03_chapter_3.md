# CHƯƠNG 3: PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG (ANALYSIS & DESIGN)

## 3.1 Phân tích yêu cầu tổng quan

### 3.1.1 Bối cảnh và tác nhân hệ thống

| Tác nhân | Vai trò |
| :--- | :--- |
| **Khách / công chúng** | Xem website giới thiệu, định hướng đăng ký |
| **Nhà đầu tư** | Onboarding, eKYC, giao dịch CCQ, ví, thanh toán, tra cứu |
| **Ứng viên chuyên viên quỹ** | Đăng ký tài khoản nội bộ chờ phê duyệt |
| **Quản trị viên / Chuyên viên quỹ** | Vận hành quỹ, NAV, trading, tuân thủ, AI, audit |
| **Nguồn thị trường** | API giá, VnStock, tin tức |
| **Cổng thanh toán** | PayOS, Stripe (phạm vi tích hợp) |
| **Nhà cung cấp AI** | Embedding / LLM (managed API) |
| **Scheduler / Worker** | NAV định kỳ, Celery ingest, crawler, ETL |

### 3.1.2 Lý do và lợi ích phân tách microservice thay vì monolith

SFMS có thể được cài đặt về mặt lý thuyết dưới dạng **một ứng dụng nguyên khối (monolith)** — toàn bộ nghiệp vụ nhà đầu tư, giao dịch, kế toán NAV và AI nằm trong một codebase, một process và thường một cơ sở dữ liệu chung. Tuy nhiên, sau khi phân tích yêu cầu (mục 3.1.1) và đối chiếu với đặc thù triển khai thực tế của đồ án, nhóm thiết kế **chọn kiến trúc microservice** với 18 dịch vụ backend độc lập phía sau một API Gateway. Quyết định này được minh họa ở Bảng 3.1 và phân tích chi tiết tại các mục 3.1.2.1–3.1.2.3.

**Bảng 3.1 — So sánh động cơ thiết kế: monolith tập trung vs microservice trong SFMS**

| Tiêu chí | Monolith tập trung | Microservice (SFMS) | Hệ quả thiết kế |
| :--- | :--- | :--- | :--- |
| **Ranh giới nghiệp vụ** | Mọi module chia sẻ layer và schema | Mỗi bounded context (Identity, Trading, Accounting, AI…) là dịch vụ riêng | Giảm coupling; thay đổi eKYC không buộc build lại Trading |
| **Công nghệ** | Một ngôn ngữ/runtime cho toàn hệ | .NET 10 (ABP + Minimal API), Python FastAPI (AI), gateway YARP | AI dùng PyTorch/LangChain; nghiệp vụ tài chính dùng ACID .NET — khó gộp hợp lý vào một repo |
| **Mở rộng & tải** | Scale toàn bộ ứng dụng cùng lúc | Scale từng dịch vụ (MarketData đọc nhiều, worker NAV batch, RAG tính toán nặng) | Đáp ứng NFR-01, NFR-05: không over-provision toàn cluster vì một job NAV |
| **Khả dụng** | Lỗi runtime hoặc deploy lỗi có thể làm sập toàn portal | Lỗi một service (ví dụ Sentiment) không chặn gateway và các miền khác | Đáp ứng NFR-02: health check + circuit breaker theo cluster |
| **Dữ liệu** | Một DB, JOIN xuyên module dễ dẫn đến coupling | Database-per-service; tích hợp qua HTTP hoặc RabbitMQ | ACID trong phạm vi một giao dịch (NFR-04); eventual consistency có kiểm soát giữa miền |
| **Triển khai** | Một artifact, một chu kỳ release | Docker container độc lập; có thể bật profile `apps` từng nhóm | Phù hợp phát triển lặp: làm “đường ray” Identity → một nghiệp vụ → một màn hình trước khi mở rộng |

#### 3.1.2.1 Lý do cụ thể áp dụng cho SFMS

1. **Đa miền nghiệp vụ với chu kỳ thay đổi khác nhau.** Luồng nhà đầu tư (onboarding, eKYC, ví) ổn định hơn so với lớp AI (thử mô hình sentiment, thêm pipeline RAG, crawler tin). Gộp vào monolith khiến mỗi thử nghiệm AI đòi hỏi build và regression toàn hệ thống tài chính — chi phí không cân xứng trong phạm vi đồ án.

2. **Yêu cầu công nghệ không đồng nhất.** Mười hai dịch vụ .NET phục vụ OIDC (OpenIddict), entity phức tạp (ABP) hoặc API đọc tốc độ cao (Minimal API + Dapper). Năm dịch vụ FastAPI và một ETL .NET phụ thuộc hệ sinh thái Python/ML (embedding, vector search pgvector, Celery). Monolith đa ngôn ngữ trong một process là anti-pattern; microservice cho phép **chọn stack phù hợp từng miền** mà vẫn thống nhất contract qua gateway.

3. **Đặc tính tải và thời gian phản hồi khác biệt.** `MarketDataService` và `FundBalanceService` ưu tiên độ trễ đọc thấp; `AccountingService` chạy batch NAV cuối phiên; `FinancialRAGService` có độ trễ cao do gọi LLM. Tách service cho phép cấu hình Redis cache, worker nền và rate limit (NFR-06, NFR-08) **theo từng loại workload**, thay vì một thread pool chung dễ bị job nặng “đói” request nhẹ.

4. **Cô lập rủi ro tuân thủ và kiểm toán.** `ComplianceService` và `AuditService` cần ranh giới rõ: audit log bất biến, consumer sự kiện tuân thủ không nên chia sẻ transaction với `TradingService`. Microservice giúp **giới hạn blast radius** khi sửa logic giao dịch và duy trì dấu vết kiểm toán độc lập.

5. **Tích hợp bên ngoài theo adapter.** Cổng thanh toán (PayOS), nguồn VnStock, nhà cung cấp LLM là điểm thay đổi thường xuyên. `PaymentService`, `VnStockService` và các dịch vụ AI đóng vai trò **anti-corruption layer** — thay adapter không lan sang Identity hay Accounting.

#### 3.1.2.2 Lợi ích đạt được trong thiết kế SFMS

| Lợi ích | Mô tả | Minh họa trong hệ thống |
| :--- | :--- | :--- |
| **Triển khai độc lập** | Cập nhật một dịch vụ không redeploy 17 dịch vụ còn lại | Sửa rule Compliance hoặc export NAV ở FundBalance mà không chạm FastAPI RAG |
| **Mở rộng có chọn lọc** | Scale ngang container theo nút nghẽn | Thêm replica MarketData khi dashboard admin poll giá; worker sentiment scale riêng |
| **Phát triển song song** | Nhóm có thể làm việc trên repo/module tách biệt | InvestorManagement (11 .NET) và AIIntelligence (6 dịch vụ) song song, hợp đồng OpenAPI + JWT |
| **Quan sát phân tán** | Trace, log, metric theo service | OpenTelemetry tại gateway; Serilog từng dịch vụ — hỗ trợ debug luồng xuyên domain (Chương 3.4) |
| **Thay thế / thêm dịch vụ** | Gateway che topology nội bộ | Thêm `PriceForecastingService` hoặc đổi cluster backend mà frontend giữ `NEXT_PUBLIC_API_URL` |
| **Toàn vẹn cục bộ mạnh** | Transaction ACID trong một DB dịch vụ | Payment idempotency, ghi số dư FundBalance — không pha trộn với schema RAG |
| **Trải nghiệm client thống nhất** | Một frontend, một cổng OIDC/API | Next.js gọi gateway :5000; user không nhận biết 18 host backend |

#### 3.1.2.3 Đánh đổi đã ghi nhận

Microservice **không loại bỏ** độ phức tạp phân tán: cần quản lý eventual consistency (ví dụ số dư sau webhook vài giây), idempotency, retry và correlation id xuyên request. SFMS chấp nhận trade-off này vì phạm vi đồ án cần **minh họa kiến trúc Fintech hiện đại** (gateway, message broker, database-per-service) và vì quy mô 18 dịch vụ vẫn quản lý được bằng Docker Compose trong môi trường lab — chi phí vận hành cao hơn monolith nhỏ nhưng **lợi ích tách miền, tách công nghệ và cô lập lỗi** vượt trội đối với bài toán quản lý quỹ tích hợp AI.

---

### 3.1.3 Bản đồ module chức năng và microservice

| Module chức năng | Microservice | Công nghệ | Gateway (ví dụ) |
| :--- | :--- | :--- | :--- |
| **Định danh & IAM** | IdentityService | ABP + OpenIddict | `/connect/*`, `/api/identity/*`, `/api/account/*` |
| **Hồ sơ nhà đầu tư** | InvestorProfileService | ABP | `/api/investor-profile/*`, `/api/investors/v1/*` |
| **eKYC** | EkycService | ABP | `/api/ekyc/*` |
| **Tuân thủ** | ComplianceService | ABP | (nội bộ + consumer sự kiện) |
| **Kiểm toán** | AuditService | ABP | `/api/audit/*` |
| **Số dư & quỹ** | FundBalanceService | Minimal API | `/api/fund-balance/*`, `/api/admin/funds/*` |
| **Thanh toán** | PaymentService | Minimal API | `/api/payments/*` |
| **Thông báo** | NotificationService | Minimal API | `/api/notification/*`, `/api/notifications/*` |
| **Dữ liệu thị trường** | MarketDataService | Minimal API | `/api/market-data/*` |
| **Adapter VN** | VnStockService | Minimal API | (gọi nội bộ / qua MarketData) |
| **Giao dịch & danh mục** | TradingService | Minimal API | `/api/trading/*`, `/api/admin/trading/*` |
| **Kế toán NAV** | AccountingService | ABP | `/api/accounting/*` |
| **Sentiment** | SentimentAnalysisService | FastAPI | `/api/sentiment/v1/*` |
| **Dự báo dòng tiền** | PredictiveAnalyticsService | FastAPI | `/api/analytics/v1/*`, `/api/predictive/*` |
| **Dự báo giá** | PriceForecastingService | FastAPI | `/api/ai-intelligence/price-forecasting/v1/*` |
| **RAG tài chính** | FinancialRAGService | FastAPI | `/api/rag/v1/*`, `/api/financial-rag/v1/*` |
| **Thu thập tin** | NewsCrawlerService | FastAPI | `/api/news/v1/*` |
| **ETL** | ETLPipelineService | .NET | `/api/etl/*` |
| **Lớp trình bày** | smartfund-frontend | Next.js 16 | Gọi gateway + OIDC |
| **Lớp biên** | API Gateway | YARP :5000 | JWT, routing, rate limit |

### 3.1.4 Yêu cầu phi chức năng

| Mã | Nhóm NFR | Yêu cầu | Cách đáp ứng trong SFMS |
| :--- | :--- | :--- | :--- |
| NFR-01 | Hiệu năng | API đọc (profile, quote, số dư) phản hồi nhanh; batch NAV không chặn toàn hệ thống | Redis cache; worker NAV tách biệt; index DB |
| NFR-02 | Khả dụng | Lỗi một service không làm sập gateway | Health check, scale theo container, circuit breaker |
| NFR-03 | Bảo mật | Xác thực OIDC; JWT kiểm tại gateway trước forward | JwtBearer + JWKS RS256; policy theo route |
| NFR-04 | Toàn vẹn | Giao dịch tài chính ACID trong phạm vi một DB | PostgreSQL transaction; idempotency key |
| NFR-05 | Mở rộng | Stateless API, scale ngang | Docker; không session trong process app |
| NFR-06 | Quan sát | Trace, log, metric phân tán | OpenTelemetry + Serilog (gateway) |
| NFR-07 | Phân quyền | RBAC investor / finance-admin | ABP permission + gateway policies |
| NFR-08 | Tích hợp | Ghép nối lỏng giữa bounded context | RabbitMQ events; HTTP API cross-read có kiểm soát |

### 3.1.5 BFD mức 0 — Bối cảnh nghiệp vụ

```mermaid
flowchart LR
  subgraph External["Tác nhân & môi trường bên ngoài"]
    INV((Nhà đầu tư))
    AMC((Đội vận hành quỹ))
    MKT((Nguồn dữ liệu thị trường))
    PAY((Cổng thanh toán))
    AIEXT((Dịch vụ AI managed))
  end

  SFMS{{"SFMS — Quản lý quỹ & AI hỗ trợ"}}

  INV <-->|"Onboarding, CCQ, ví, thanh toán"| SFMS
  AMC <-->|"Quỹ, NAV, trading, RAG, tuân thủ"| SFMS
  MKT -->|"Giá, tin tức"| SFMS
  PAY <-->|"Webhook / callback"| SFMS
  AIEXT <-->|"Embedding / LLM"| SFMS
```

### 3.1.6 BFD mức 1 — Năm khối nghiệp vụ

```mermaid
flowchart TB
  START([Bắt đầu]) --> B1

  subgraph B1["B1 — Nhà đầu tư & tuân thủ"]
    B1a[Định danh OIDC]
    B1b[Hồ sơ & eKYC]
    B1c[Tuân thủ AML/PEP]
    B1d[Ví, thanh toán, thông báo]
    B1a --> B1b --> B1c --> B1d
  end

  subgraph B2["B2 — Thị trường & giao dịch"]
    B2a[Market data & VnStock]
    B2b[Lệnh, rebalancing, liquidation]
    B2a --> B2b
  end

  subgraph B3["B3 — Kế toán & NAV"]
    B3a[Đồng bộ vị thế & giá]
    B3b[Tính NAV / lớp CCQ]
    B3c[Xuất & công bố báo cáo NAV]
    B3a --> B3b --> B3c
  end

  subgraph B4["B4 — AI Intelligence"]
    B4a[Crawler & ETL]
    B4b[Sentiment / forecast / predictive]
    B4c[RAG tài liệu quỹ]
    B4a --> B4b
    B4a --> B4c
  end

  subgraph B5["B5 — Quản trị & kiểm toán"]
    B5a[Console admin]
    B5b[Audit log bất biến]
    B5a --> B5b
  end

  B1d --> B2a
  B2b --> B3a
  B3c --> ENDD([Kết thúc / báo cáo])
  B4b --> ENDD
  B5b -.->|Giám sát| B1
  B5b -.->|Giám sát| B2
  B5b -.->|Giám sát| B3
```

### 3.1.7 DFD mức 0 — Sơ đồ ngữ cảnh

```mermaid
flowchart LR
  INV[Nhà đầu tư]
  AMC[Quản trị viên]
  MKT[Nguồn thị trường]
  PAY[Cổng thanh toán]
  AIP[Nhà cung cấp AI]

  P0((0.0 SFMS))

  INV <-->|"Hồ sơ, lệnh, thanh toán"| P0
  AMC <-->|"Cấu hình, NAV, RAG"| P0
  MKT -->|"Giá, tin"| P0
  PAY <-->|"Giao dịch tiền"| P0
  P0 <-->|"Embedding / LLM"| AIP
```

### 3.1.8 DFD mức 1 — Tiến trình và kho logic

```mermaid
flowchart TB
  INV[Nhà đầu tư]
  AMC[Quản trị viên]
  MKT[Nguồn thị trường]
  PAY[Cổng thanh toán]

  subgraph Stores["Kho dữ liệu (database-per-service)"]
    D1[("D1: IdentityDB")]
    D2[("D2: InvestorProfileDB")]
    D3[("D3: EkycDB")]
    D4[("D4: ComplianceDB")]
    D5[("D5: AuditDB")]
    D6[("D6: FundBalanceDB")]
    D7[("D7: PaymentDB")]
    D8[("D8: TradingDB")]
    D9[("D9: MarketDataDB")]
    D10[("D10: AccountingDB")]
    D11[("D11: AI DBs + pgvector")]
  end

  P1((1.0 Định danh))
  P2((2.0 Hồ sơ & eKYC))
  P3((3.0 Tuân thủ & audit))
  P4((4.0 Ví & thanh toán))
  P5((5.0 Thị trường & trading))
  P6((6.0 NAV))
  P7((7.0 AI))

  INV --> P1
  P1 <--> D1
  INV --> P2
  P2 <--> D2
  P2 <--> D3
  P3 <--> D4
  P3 <--> D5
  AMC --> P3
  INV --> P4
  PAY --> P4
  P4 <--> D6
  P4 <--> D7
  INV --> P5
  MKT --> P5
  P5 <--> D8
  P5 <--> D9
  AMC --> P6
  P6 <--> D10
  P6 <--> D9
  AMC --> P7
  P7 <--> D11
```

---

## 3.2 Phân tích và thiết kế theo module chức năng

Phần này phân tích **từng module nghiệp vụ** với: yêu cầu chức năng (FR), BFD, DFD, use case và activity diagram cho luồng tiêu biểu.

---

### 3.2.1 Module Định danh, hồ sơ và eKYC

**Phạm vi:** IdentityService, InvestorProfileService, EkycService.  
**Mục tiêu:** Xác thực tập trung (OpenIddict/OIDC), quản lý hồ sơ nhà đầu tư và xác minh điện tử trước khi cho phép giao dịch.

#### Yêu cầu chức năng

| Mã | Dịch vụ | Chức năng | Mô tả |
| :--- | :--- | :--- | :--- |
| FR-ID-01 | Identity | Đăng ký công khai | Tạo user nhà đầu tư hoặc ứng viên chuyên viên; gọi kiểm tra giới hạn quỹ thành viên (FR-IM-01) trước khi hoàn tất |
| FR-IM-01 | InvestorProfile / Compliance | Giới hạn 99 nhà đầu tư | **Quy tắc quỹ thành viên:** tự động chặn hoặc đưa vào danh sách chờ (waitlist) lệnh mở tài khoản mới nếu tổng số nhà đầu tư có trạng thái eKYC **Verified** của quỹ đã đạt **99**, tuân thủ quy định pháp luật về quỹ thành viên |
| FR-ID-02 | Identity | Đăng nhập OIDC | Authorization Code + PKCE; cấp access/refresh token |
| FR-ID-03 | Identity | RBAC | Role: investor, finance specialist, admin; permission ABP |
| FR-ID-04 | Identity | Phê duyệt chuyên viên | Admin duyệt/từ chối đăng ký specialist |
| FR-IP-01 | InvestorProfile | CRUD hồ sơ | Thông tin cá nhân, liên hệ, tài khoản ngân hàng |
| FR-IP-02 | InvestorProfile | Dashboard prefs | Tùy chọn hiển thị cổng nhà đầu tư |
| FR-EK-01 | Ekyc | Nộp hồ sơ | Upload CMND/CCCD, ảnh chân dung |
| FR-EK-02 | Ekyc | Xác minh | OCR, so khớp; trạng thái Pending/Verified/Rejected |
| FR-EK-03 | Ekyc | Đồng bộ trạng thái | Cập nhật profile khi eKYC thay đổi (API/event) |

#### BFD module

```mermaid
flowchart TB
  S([Bắt đầu]) --> R{Loại người dùng?}
  R -->|Nhà đầu tư| REG[Đăng ký + xác minh email]
  R -->|Chuyên viên| REGS[Đăng ký chờ duyệt]
  REG --> CAP{Đã đủ 99 NĐT Verified?}
  CAP -->|Có| WL([Chặn / waitlist])
  CAP -->|Chưa| LOGIN[Đăng nhập OIDC]
  REGS --> WAIT[Trạng thái pending]
  WAIT --> APR{Admin phê duyệt?}
  APR -->|Có| LOGIN
  APR -->|Không| REJ([Từ chối])
  LOGIN --> PROF[Cập nhật hồ sơ InvestorProfile]
  PROF --> EKYC[Nộp eKYC]
  EKYC --> V{Verified?}
  V -->|Có| OK([Cho phép giao dịch])
  V -->|Chưa| HOLD([Giới hạn chức năng])
```

#### DFD mức 1 — Module Định danh & hồ sơ

```mermaid
flowchart LR
  U[Người dùng]
  ADM[Admin]

  P1((1.1 OIDC))
  P2((1.2 Hồ sơ))
  P3((1.3 eKYC))

  D1[("IdentityDB")]
  D2[("InvestorProfileDB")]
  D3[("EkycDB")]

  U -->|"Đăng ký / token"| P1
  P1 <--> D1
  U -->|"Profile data"| P2
  P2 <--> D2
  U -->|"Giấy tờ"| P3
  ADM -->|"Duyệt specialist"| P1
  P3 <--> D3
  P3 -->|"Trạng thái"| P2
```

#### Use case tiêu biểu

| UC | Tên | Tác nhân | Mục tiêu |
| :--- | :--- | :--- | :--- |
| UC-02 | Đăng nhập OIDC + PKCE | Nhà đầu tư, Admin | Cấp JWT cho gateway |
| UC-01 | Đăng ký nhà đầu tư | Nhà đầu tư | Tạo tài khoản; kiểm tra FR-IM-01 (tối đa 99 NĐT Verified/quỹ) |
| UC-01b/c | Đăng ký & duyệt chuyên viên | Ứng viên, Admin | Onboarding nội bộ |
| UC-04 | Nộp eKYC | Nhà đầu tư | Xác minh định danh; khi chuyển Verified kiểm tra lại FR-IM-01 |

#### Activity — Đăng nhập OIDC (tóm tắt nghiệp vụ)

```mermaid
flowchart TD
  A[Bắt đầu] --> B{Đã có session?}
  B -->|Có| Z[Vào ứng dụng]
  B -->|Không| C[Sinh PKCE verifier/challenge]
  C --> D[Redirect Identity /connect/authorize]
  D --> E[Nhập credential trên ABP Account]
  E --> F{Hợp lệ?}
  F -->|Không| G[Thông báo lỗi]
  F -->|Có| H[Callback authorization code]
  H --> I[Đổi code lấy token tại /connect/token]
  I --> J[Lưu session NextAuth httpOnly]
  J --> Z
  G --> A
```

**Luồng kỹ thuật đăng nhập:** Trình duyệt gọi NextAuth; NextAuth sinh `code_verifier` và `code_challenge` (S256), chuyển hướng tới IdentityService với `client_id`, `scope`, `state`. Sau khi người dùng xác thực, Identity trả `code` về callback; NextAuth gửi `POST /connect/token` kèm `code_verifier` để nhận `access_token`, `refresh_token`, `id_token`. Các API sau gửi `Authorization: Bearer` qua gateway; gateway lấy public key qua **JWKS**, xác thực chữ ký **RS256**, kiểm tra `exp`, `aud`, `iss` và map `sub`/roles sang policy.

---

### 3.2.2 Module Tuân thủ và kiểm toán

**Phạm vi:** ComplianceService, AuditService.  
**Mục tiêu:** Sàng lọc AML/PEP, xử lý vi phạm hạn mức; ghi nhận hành động quan trọng phục vụ truy vết.

#### Yêu cầu chức năng

| Mã | Dịch vụ | Chức năng | Mô tả |
| :--- | :--- | :--- | :--- |
| FR-CP-01 | Compliance | AML/PEP screening | Kiểm tra danh sách khi onboarding / định kỳ; đồng bộ đếm NĐT Verified phục vụ FR-IM-01 |
| FR-CP-02 | Compliance | Hạn mức lệnh | Validate trước/sau khi Trading ghi nhận lệnh |
| FR-CP-03 | Compliance | Sentiment shift | Consumer RabbitMQ: cảnh báo khi sentiment đổi mạnh |
| FR-AU-01 | Audit | Ghi log bất biến | User, action, entity, timestamp, correlation id |
| FR-AU-02 | Audit | Tra cứu | Lọc theo thời gian, user, loại hành động (admin) |

#### BFD module

```mermaid
flowchart TB
  E([Sự kiện: đăng ký / lệnh / sentiment]) --> S1[Sàng lọc AML/PEP]
  S1 --> R1{Vi phạm?}
  R1 -->|Có| B1[Đánh dấu breach + thông báo]
  R1 -->|Không| S2[Kiểm tra hạn mức]
  S2 --> R2{Đạt?}
  R2 -->|Không| B2[Từ chối / chờ duyệt thủ công]
  R2 -->|Có| OK([Cho phép tiếp tục])
  B1 --> LOG[Ghi AuditService]
  B2 --> LOG
  OK --> LOG
```

#### DFD mức 1

```mermaid
flowchart TB
  TR((Trading / Profile)) --> P1((2.1 Quy tắc tuân thủ))
  MQ[[RabbitMQ events]] --> P1
  P1 <--> D4[("ComplianceDB")]
  P1 -->|"Kết quả check"| TR
  AMC[Admin] --> P2((2.2 Tra audit))
  P2 <--> D5[("AuditDB")]
  P1 -.->|"Fan-out audit"| P2
```

#### Use case

| UC | Tên | Tác nhân |
| :--- | :--- | :--- |
| UC-18 | Kiểm tra hạn mức & tuân thủ | Hệ thống (include trong đặt lệnh) |
| UC-19 | Tra cứu nhật ký kiểm toán | Admin |

#### Activity — Kiểm tra trước lệnh

```mermaid
flowchart TD
  A[Lệnh mới từ Trading] --> B[Gọi Compliance API / policy nội bộ]
  B --> C{AML/PEP OK?}
  C -->|Không| D[Từ chối + audit]
  C -->|Có| E{Hạn mức OK?}
  E -->|Không| F[Trạng thái chờ / từ chối]
  E -->|Có| G[Chấp nhận lệnh]
  D --> H[Kết thúc]
  F --> H
  G --> H
```

---

### 3.2.3 Module Ví, số dư quỹ và thanh toán

**Phạm vi:** FundBalanceService, PaymentService, NotificationService.

#### Yêu cầu chức năng

| Mã | Dịch vụ | Chức năng | Mô tả |
| :--- | :--- | :--- | :--- |
| FR-FB-01 | FundBalance | Số dư CCQ | Units, NAV áp dụng, as-of date |
| FR-FB-02 | FundBalance | Lịch sử biến động | Subscription/redemption ảnh hưởng số dư |
| FR-FB-03 | FundBalance | Admin fund flows | Dashboard dòng tiền quỹ cho admin |
| FR-FB-04 | FundBalance | Đọc NAV | API đọc kết quả NAV (proxy/read model) |
| FR-FB-05 | FundBalance | Xuất NAV nhanh | `GET .../funds/{fundId}/nav/export` — PDF/CSV/XLSX/HTML theo khoảng ngày |
| FR-FB-06 | FundBalance | Quản lý báo cáo NAV | Tạo bundle, Draft/Published, xem/tải đa định dạng; NĐT chỉ xem bản Published |
| FR-PY-01 | Payment | Nạp tiền | Tạo link PayOS / Stripe; webhook xác nhận |
| FR-PY-02 | Payment | Rút tiền | Yêu cầu rút, saga trạng thái |
| FR-PY-03 | Payment | Idempotency | Tránh ghi trùng khi retry webhook |
| FR-NT-01 | Notification | Đa kênh | Email, SMS, push (theo cấu hình) |
| FR-NT-02 | Notification | Event-driven | Consumer: eKYC, payment, NAV, market alert |

#### BFD module

```mermaid
flowchart TB
  INV([Nhà đầu tư]) --> DEP{Loại giao dịch?}
  DEP -->|Nạp| P1[Tạo payment intent PayOS]
  DEP -->|Rút| P2[Yêu cầu rút + kiểm tra số dư]
  P1 --> WH[Webhook xác nhận]
  WH --> FB[Cập nhật FundBalance]
  P2 --> FB
  FB --> NAVL[Phản ánh vào báo cáo quỹ]
  FB --> NTF[Gửi Notification]
  NTF --> END([Hoàn tất])
```

#### DFD mức 1

```mermaid
flowchart LR
  INV[Nhà đầu tư]
  PAY[Cổng PayOS/Stripe]
  MQ[[Events]]

  P1((3.1 Thanh toán))
  P2((3.2 Số dư))
  P3((3.3 Thông báo))

  D6[("FundBalanceDB")]
  D7[("PaymentDB")]

  INV --> P1
  PAY --> P1
  P1 <--> D7
  P1 --> MQ
  MQ --> P2
  P2 <--> D6
  MQ --> P3
  P3 --> INV
```

#### Use case

| UC | Tên | Tác nhân |
| :--- | :--- | :--- |
| UC-16 | Thanh toán nạp/rút | Nhà đầu tư |
| UC-04 (mở rộng) | Tra số dư CCQ | Nhà đầu tư |
| UC-17 | Nhận thông báo | Nhà đầu tư, Admin |
| UC-23 | Xuất NAV nhanh | Admin |
| UC-24 | Tạo & công bố báo cáo NAV | Admin |
| UC-25 | Tải báo cáo NAV Published | Nhà đầu tư |

#### Activity — Nạp tiền qua PayOS

```mermaid
flowchart TD
  A[Bắt đầu nạp] --> B[Tạo payment record Pending]
  B --> C[Trả URL/link PayOS cho FE]
  C --> D[User thanh toán trên cổng]
  D --> E[Webhook tới PaymentService]
  E --> F{Chữ ký & idempotency OK?}
  F -->|Không| G[Reject + log]
  F -->|Có| H[Cập nhật Success]
  H --> I[Publish event]
  I --> J[FundBalance cộng số dư]
  J --> K[Notification email/push]
  K --> L[Kết thúc]
```

---

### 3.2.4 Module Dữ liệu thị trường và giao dịch

**Phạm vi:** MarketDataService, VnStockService, TradingService.

#### Yêu cầu chức năng

| Mã | Dịch vụ | Chức năng | Mô tả |
| :--- | :--- | :--- | :--- |
| FR-MD-01 | MarketData | Quote realtime | Giá, khối lượng, metric intraday |
| FR-MD-02 | MarketData | EOD bars | Nến cuối ngày phục vụ NAV & chart |
| FR-MD-03 | MarketData | Benchmark | Chỉ số tham chiếu danh mục |
| FR-VN-01 | VnStock | Adapter VN | Đồng bộ mã HOSE/HNX/UPCOM qua thư viện vnstock |
| FR-TR-01 | Trading | Đặt lệnh | Subscription/redemption CCQ; lệnh tài sản danh mục (cổ phiếu, trái phiếu, tiền mặt, ETF) với **validation theo loại tài sản**: cổ phiếu/trái phiếu chỉ chấp nhận **đơn vị nguyên** (whole units); tiền mặt và ETF/CCQ nội bộ cho phép **số thập phân** (fractional) |
| FR-TR-02 | Trading | Venue adapter | Tích hợp sàn (theo phạm vi triển khai) |
| FR-TR-03 | Trading | Rebalancing | Admin điều chỉnh danh mục (`admin/orders`) |
| FR-TR-04 | Trading | Liquidation | Thanh lý tax-lot (`admin/liquidation`) |
| FR-TR-05 | Trading | Định giá danh mục | Valuation API cho báo cáo |
| FR-TR-06 | Trading | Xuất báo cáo danh mục | `GET .../portfolios/{id}/report/export` — hiệu suất & phân bổ (PDF/CSV/XLSX/HTML) |

#### BFD module

```mermaid
flowchart TB
  subgraph Ingest["Thu thập giá"]
    VN[VnStockService fetch] --> MD[MarketDataService normalize]
    MD --> CACHE[Lưu DB + Redis cache]
  end

  subgraph Trade["Giao dịch"]
    O[Đặt lệnh CCQ] --> CP[Compliance check]
    CP --> EX[Ghi TradingDB]
    EX --> FB[Event cập nhật FundBalance]
  end

  subgraph Ops["Vận hành admin"]
    RB[Rebalancing plan] --> OR[Thực thi lệnh]
    LQ[Liquidation request] --> OR
  end

  CACHE --> NAV[Accounting đọc giá]
  EX --> NAV
```

#### DFD mức 1

```mermaid
flowchart TB
  MKT[Nguồn VN / API] --> P1((4.1 VnStock ingest))
  P1 --> P2((4.2 MarketData))
  P2 <--> D9[("MarketDataDB")]
  P2 --> RD[(Redis cache)]

  INV --> P3((4.3 Trading orders))
  P3 <--> D8[("TradingDB")]
  P3 --> P4((4.4 Compliance))
  P4 --> P3
  P3 -->|"Events"| D6[("FundBalanceDB")]
```

#### BFD mức 2 — Giao dịch CCQ

```mermaid
flowchart TB
  A0([Yêu cầu giao dịch]) --> A1[Xác thực & eKYC Verified]
  A1 --> A2[Nhập lệnh subscription/redemption]
  A2 --> A2b{Validation asset class<br/>whole / fractional}
  A2b -->|Không hợp lệ| AY
  A2b -->|Hợp lệ| A3[Compliance hạn mức]
  A3 -->|Đạt| A4[Ghi lệnh TradingDB]
  A3 -->|Không| AY([Từ chối])
  A4 --> A5[Cập nhật FundBalance + notify]
  A5 --> AZ([Hoàn tất])
```

#### Use case

| UC | Tên | Tác nhân |
| :--- | :--- | :--- |
| UC-06 | Tra cứu giá & tin | Nhà đầu tư, Admin |
| UC-05 / UC-07 | Đặt lệnh mua/bán CCQ & tài sản danh mục | Nhà đầu tư; áp dụng FR-TR-01 (whole vs fractional) |
| UC-21 | Rebalancing danh mục | Admin |
| UC-22 | Thanh lý tax-lot | Admin |
| UC-26 | Xuất báo cáo hiệu suất danh mục | Admin |

#### Activity — Rebalancing (admin)

```mermaid
flowchart TD
  A[Admin mở màn hình orders] --> B[Chọn quỹ & target allocation]
  B --> C[Hệ thống tính chênh lệch vị thế]
  C --> D{Xác nhận?}
  D -->|Không| Z[Hủy]
  D -->|Có| E[Tạo batch lệnh Trading]
  E --> F[Theo dõi trạng thái khớp]
  F --> G[Ghi audit + thông báo]
  G --> H[Kết thúc]
```

---

### 3.2.5 Module Kế toán quỹ và NAV

**Phạm vi:** AccountingService (ABP), worker **NavAutoCalculationWorker** (mặc định 17:00).

#### Yêu cầu chức năng

| Mã | Chức năng | Mô tả |
| :--- | :--- | :--- |
| FR-AC-01 | Tính NAV | Tổng tài sản − nợ; NAV/CCQ = NAV / outstanding shares |
| FR-AC-02 | Đồng bộ holdings | Đọc vị thế từ Trading DB (connection read-only có kiểm soát) |
| FR-AC-03 | Định giá | Lấy giá EOD từ MarketData |
| FR-AC-04 | NAV tự động | Worker theo lịch + kích hoạt thủ công qua API/admin |
| FR-AC-05 | Lịch sử NAV | Tra cứu NavCalculation theo quỹ, ngày, lớp CCQ |
| FR-AC-06 | Chi tiết kiểm toán | Lưu breakdown từng mã cho đối chiếu |

**Công thức:** \(\text{NAV}_{quỹ}(t) = \sum_i V_i(t) - \text{Nợ}(t)\); \(\text{NAV/CCQ} = \text{NAV}_{quỹ} / \text{Số CCQ lưu hành}\).

| Mã | Chức năng | Mô tả |
| :--- | :--- | :--- |
| FR-AC-07 | Nguồn dữ liệu báo cáo NAV | `NavCalculation` và breakdown mã CK là đầu vào cho FundBalance khi dựng báo cáo (đồng bộ sau UC-08) |

#### BFD mức 2 — Tính NAV

```mermaid
flowchart TB
  N0([Trigger: lịch 17:00 hoặc admin]) --> N1[Xác định fundId & ngày NAV]
  N1 --> N2[Nạp holdings từ Trading]
  N2 --> N3[Lấy giá EOD MarketData]
  N3 -->|Thiếu giá| NE([Log lỗi / hoãn])
  N3 -->|Đủ| N4[Tổng tài sản & nợ]
  N4 --> N5[Outstanding shares từ FundBalance]
  N5 --> N6[Tính NAV/CCQ & persist AccountingDB]
  N6 --> NZ([Publish event / API tra cứu])
```

#### DFD mức 2 — Tiến trình 6.0 NAV

```mermaid
flowchart TB
  SCH[Scheduler / Admin] --> P61((6.1 Nạp portfolio))
  P61 <--> D10a[("Holdings")]
  P61 --> P62((6.2 Định giá))
  MKT[MarketData] --> P62
  P62 --> P63((6.3 Tổng hợp))
  P63 <--> D10b[("Liabilities")]
  P63 --> P64((6.4 Ghi NAV))
  FB[FundBalance] -->|"Outstanding shares"| P64
  P64 <--> D10c[("NavCalculation")]
```

#### Use case

| UC | Tên | Tác nhân |
| :--- | :--- | :--- |
| UC-08 | Chạy tính NAV | Admin, Scheduler |
| UC-09 | Tra cứu lịch sử NAV | Admin, (Investor nếu mở) |

#### Activity — NAV tự động

```mermaid
flowchart TD
  A[Worker tick 17:00] --> B[Lấy danh sách quỹ active]
  B --> C{Với từng quỹ}
  C --> D[Gọi NavCalculator pipeline]
  D --> E{Thành công?}
  E -->|Có| F[Lưu NavCalculation + cache Redis]
  E -->|Không| G[Log chi tiết bước lỗi]
  F --> H[Notification admin nếu cấu hình]
  G --> H
  H --> C
  C -->|Hết| I[Kết thúc batch]
```

---

### 3.2.6 Module AI Intelligence

**Phạm vi:** Sáu dịch vụ — SentimentAnalysis, FinancialRAG, PredictiveAnalytics, PriceForecasting, NewsCrawler, ETLPipeline.

#### Yêu cầu chức năng

| Mã | Dịch vụ | Chức năng | Mô tả |
| :--- | :--- | :--- | :--- |
| FR-SA-01 | Sentiment | Phân tích FinBERT | Sentiment tin theo ticker/thời gian |
| FR-SA-02 | Sentiment | Lịch sử & aggregate | API cho widget admin |
| FR-RAG-01 | FinancialRAG | Upload PDF | Metadata fundId, trạng thái processing |
| FR-RAG-02 | FinancialRAG | Ingest async | Chunk, embedding pgvector, ready/failed |
| FR-RAG-03 | FinancialRAG | Query có trích dẫn | Retrieval top-k + LLM; bắt buộc fundId |
| FR-PA-01 | Predictive | Dự báo net flow | Chuỗi subscription/redemption |
| FR-PA-02 | Predictive | Cảnh báo thanh khoản | Ngưỡng theo fundId |
| FR-PA-03 | Predictive | Báo cáo phân tích AI (DOCX) | Sinh/lưu báo cáo theo mã CK; tải qua admin & chi tiết mã |
| FR-PF-01 | PriceForecasting | Ensemble ML | LSTM / Transformer / Prophet scenarios |
| FR-PF-02 | PriceForecasting | Xuất dự báo CSV | `GET .../forecast/{symbol}/export` |
| FR-NC-01 | NewsCrawler | Thu thập VNE/providers | Feed cho sentiment |
| FR-ETL-01 | ETLPipeline | Feature store | Extract/transform/load cho ML downstream |

**Phạm vi RAG:** Chủ yếu **kênh quản trị** (finance-admin): upload báo cáo quỹ, hỏi đáp có nguồn. Chatbot nhà đầu tư là hướng mở rộng.

#### BFD module

```mermaid
flowchart TB
  NC[NewsCrawler] --> ETL[ETLPipeline]
  ETL --> SA[SentimentAnalysis]
  ETL --> PF[PriceForecasting training data]
  FB[FundBalance flows] --> PA[PredictiveAnalytics]
  ADM[Admin upload PDF] --> RAG[FinancialRAG ingest]
  RAG --> Q[Query RAG + citations]
  SA --> DASH[Admin dashboards]
  PA --> DASH
  PF --> DASH
  Q --> DASH
```

#### DFD mức 2 — Financial RAG

```mermaid
flowchart TB
  ADM[Admin] --> P51((7.1 Upload PDF))
  P51 <--> D11a[("Document metadata")]
  P51 --> P52((7.2 Ingest Celery))
  P52 <--> D11b[("Chunks + vectors")]
  ADM --> P53((7.3 Query))
  P53 <--> D11b
  P53 --> LLM[LLM Provider]
  LLM --> P53
  P53 --> ADM
```

#### Use case AI

| UC | Tên | Tác nhân |
| :--- | :--- | :--- |
| UC-10 | Phân tích sentiment | Admin, (Investor) |
| UC-11 | Dự báo dòng tiền | Admin |
| UC-12 | Dự báo giá | Admin |
| UC-13 | Upload & ingest RAG | Admin |
| UC-14 | Truy vấn RAG | Admin |
| UC-20 | Crawler & ETL nền | Scheduler |
| UC-27 | Báo cáo phân tích AI DOCX | Admin, (NĐT) |
| UC-28 | Xuất forecast CSV | Admin |

#### Activity — Truy vấn RAG

```mermaid
flowchart TD
  A[Admin nhập câu hỏi + fundId] --> B[Gateway kiểm JWT finance-admin]
  B --> C[Embedding câu hỏi]
  C --> D[Vector search top-k trong phạm vi fund]
  D --> E{Có chunk?}
  E -->|Không| F[Trả lời không đủ ngữ cảnh]
  E -->|Có| G[Ghép prompt + gọi LLM]
  G --> H[Trả answer + sources + confidence]
  H --> I[Log query best-effort]
```

---

### 3.2.7 Module Trình bày và quản trị (Frontend + Gateway)

**Phạm vi:** `smartfund-frontend` (một repo, route groups) và API Gateway.

#### Route groups

| Nhóm | Đường dẫn | Đối tượng |
| :--- | :--- | :--- |
| Public / i18n | `(public)`, `[locale]` | Khách |
| Auth | `(auth)` | Đăng nhập, đăng ký |
| Investor | `(protected)` | Dashboard, eKYC, deposit, certificates |
| Admin | `(admin)/admin/*` | funds, orders, accounting, risk, AI, audit, wallets, liquidation |

#### Yêu cầu chức năng

| Mã | Chức năng | Mô tả |
| :--- | :--- | :--- |
| FR-FE-01 | Website công khai | Marketing, CTA đăng ký |
| FR-FE-02 | Cổng nhà đầu tư | Toàn bộ luồng FR-IM, FR-MT phía investor |
| FR-FE-03 | Console quản trị | IAM, quỹ, NAV, trading, AI, compliance |
| FR-GW-01 | Định tuyến YARP | Map path → cluster backend |
| FR-GW-02 | JWT validation | JWKS, policies, rate limit, CORS |
| FR-GW-03 | Transform API | Versioned path transforms |

#### BFD — Luồng request từ UI

```mermaid
flowchart LR
  U[User] --> FE[Next.js]
  FE -->|API REST + Bearer| GW[Gateway :5000]
  FE -->|OIDC| ID[Identity]
  GW --> SVC[Microservice]
  SVC --> DB[(PostgreSQL)]
```

---

### 3.2.8 Module Xuất báo cáo và công bố (Reporting & Export)

**Phạm vi:** chức năng **xuất báo cáo** phân tán trên **FundBalanceService** (báo cáo NAV), **TradingService** (báo cáo hiệu suất danh mục), **PredictiveAnalyticsService** / **PriceForecastingService** (báo cáo & export AI), và lớp trình bày Next.js (`export-utils`, modal xem trước). Đây là miền nghiệp vụ **bắt buộc** đối với AMC: minh bạch NAV, báo cáo danh mục định kỳ, và tài liệu phân tích hỗ trợ quyết định.

#### 3.2.8.1 Phân loại báo cáo trong SFMS

| Loại báo cáo | Dịch vụ | Đối tượng | Định dạng | API / UI chính |
| :--- | :--- | :--- | :--- | :--- |
| **Báo cáo NAV (xuất nhanh)** | FundBalance | Admin / Specialist | PDF (mặc định), CSV, XLSX, HTML | `GET /api/admin/funds/{fundId}/nav/export` |
| **Báo cáo NAV (quản lý & công bố)** | FundBalance | Admin tạo; NĐT xem bản Published | Bundle: HTML, PDF, XLSX (+ preview) | `POST/GET /api/admin/funds/reports/*`; NĐT: `GET /api/fund-balance/v1/nav/reports` (+ `/view`, `/download`) |
| **Báo cáo hiệu suất danh mục** | Trading | Admin / Specialist | PDF, CSV, XLSX, HTML | `GET /api/admin/trading/portfolios/{id}/report/export` |
| **Báo cáo phân tích AI (DOCX)** | PredictiveAnalytics | Admin; NĐT (chi tiết mã) | DOCX | UI `/admin/ai-reports`; `GET /api/predictive/analysis/{symbol}/docx` (gateway) |
| **Xuất dự báo giá (CSV)** | PredictiveAnalytics *(UC-28; PriceForecasting bổ trợ biểu đồ)* | Admin | CSV | `GET /api/predictive/api/v1/price/forecast/{symbol}/export?format=csv` |

**Lưu ý phân quyền:** Các endpoint admin yêu cầu role `admin`, `specialist`, `FinanceSpecialist`, `Backoffice` hoặc `Account`. Nhà đầu tư chỉ truy cập báo cáo NAV ở trạng thái **`Published`**.

#### 3.2.8.2 Yêu cầu chức năng tổng hợp

| Mã | Chức năng | Mô tả chi tiết |
| :--- | :--- | :--- |
| FR-RP-01 | Xuất NAV theo khoảng ngày | Tham số `fromDate`, `toDate`, `format`; 404 nếu không có lịch sử NAV |
| FR-RP-02 | Tạo gói báo cáo NAV (bundle) | `POST` tạo bản ghi Draft; sinh đồng thời artifact HTML/PDF/XLSX từ `NavReportData` |
| FR-RP-03 | Xem trước báo cáo | `GET .../view?format=` — HTML/PDF inline; XLSX trả spreadsheet preview JSON |
| FR-RP-04 | Tải báo cáo | `GET .../download?format=` — file đính kèm tên `SmartFund_NAV_{fundId}_{date}.{ext}` |
| FR-RP-05 | Công bố báo cáo NAV | `PUT .../publish` — chuyển Draft → Published; NĐT mới thấy trên cổng |
| FR-RP-06 | Xuất báo cáo danh mục | Tổng hợp holdings, phân bổ asset class, giao dịch kỳ, KPI (NAV/CCQ, benchmark, PnL) |
| FR-RP-07 | Báo cáo AI theo mã | Scheduler/worker hoặc trigger thủ công; lưu trạng thái completed/failed |
| FR-RP-08 | Tải DOCX / CSV AI | Download blob phía client (`downloadBlob`) |

#### 3.2.8.3 Nội dung báo cáo NAV (FundBalanceService)

Báo cáo NAV được dựng từ **`NavReportData`**, gồm:

- **Tổng quan:** NAV/CCQ tại ngày định giá, xu hướng NAV theo thời gian (`NavTrend`).
- **Tài sản:** danh sách mã, loại tài sản, số lượng, giá, giá trị thị trường.
- **Nợ phải trả:** chi tiết khoản nợ.
- **Chứng chỉ quỹ:** số lượng lưu hành / biến động (nếu có).
- **Hiệu suất:** các chỉ số tóm tắt kỳ báo cáo.

**Renderer tách lớp:** `NavExportPdfRenderer`, `NavExportCsvRenderer`, `NavExportExcelRenderer`, `NavExportHtmlRenderer` — cùng pattern với báo cáo danh mục (tách presentation khỏi truy vấn dữ liệu).

#### 3.2.8.4 Nội dung báo cáo danh mục (TradingService)

`PortfolioReportData` tổng hợp:

| Khối nội dung | Trường / mô tả |
| :--- | :--- |
| Header | Tên danh mục, quỹ, kỳ báo cáo (`PeriodLabel`), `AsOf`, tiền tệ |
| KPI | `TotalValue`, `TotalCost`, `PositionCount`, `NavPerCertificate`, `FundReturnPct`, `BenchmarkReturnPct` |
| Holdings | Symbol, asset class, quantity, giá, market value, weight, unrealized PnL, cờ quote stale |
| Phân bổ | Theo asset class (market value, weight) |
| Giao dịch kỳ | Buy/sell, shares, price, net value, rationale |
| Footer | Disclaimer hệ thống SFMS |

Dữ liệu giá lấy qua **MarketDataClient** (HTTP nội bộ); có đánh dấu **stale quote** để cảnh báo độ tin cậy định giá.

#### 3.2.8.5 BFD — Xuất báo cáo NAV (quản lý & công bố)

```mermaid
flowchart TB
  START([Admin chọn quỹ & khoảng ngày]) --> CH{Chế độ xuất?}

  CH -->|Xuất nhanh| Q1[GET nav/export?format=]
  Q1 --> R1[Renderer PDF/CSV/XLSX/HTML]
  R1 --> DL1[Tải file ngay]

  CH -->|Quản lý báo cáo| Q2[POST tạo NavReport Draft]
  Q2 --> GEN[Sinh artifacts: HTML, PDF, XLSX]
  GEN --> STORE[(nav_reports + nav_report_artifacts)]
  STORE --> PRE[Admin xem trước / tải thử]
  PRE --> PUB{Publish?}
  PUB -->|Có| PUBLISHED[Status = Published]
  PUB -->|Không| DRAFT[Giữ Draft]
  PUBLISHED --> INV[NĐT: danh sách & download]
  DRAFT --> END([Kết thúc])
  DL1 --> END
  INV --> END
```

#### 3.2.8.6 BFD — Xuất báo cáo danh mục

```mermaid
flowchart TB
  A[Admin chọn portfolio + kỳ] --> B[Nạp vị thế & lệnh TradingDB]
  B --> C[Lấy giá MarketData]
  C --> D[Tính KPI & phân bổ]
  D --> E{format?}
  E -->|pdf| F[PortfolioReportPdfRenderer]
  E -->|xlsx| G[PortfolioReportExcelRenderer]
  E -->|csv| H[PortfolioReportCsvRenderer]
  E -->|html| I[PortfolioReportHtmlRenderer]
  F --> J[Tải file]
  G --> J
  H --> J
  I --> J
```

#### 3.2.8.7 DFD mức 1 — Tiến trình 8.0 Xuất báo cáo

```mermaid
flowchart TB
  ADM[Quản trị viên]
  INV[Nhà đầu tư]
  ACC[(AccountingDB — NavCalculation)]
  FBDB[(FundBalanceDB — nav_reports)]

  P81((8.1 Thu thập dữ liệu NAV))
  P82((8.2 Render & lưu artifact))
  P83((8.3 Công bố / phân phối))

  ADM -->|"Tạo / xuất nhanh"| P81
  ACC -->|"NAV, holdings ref"| P81
  P81 --> P82
  P82 <--> FBDB
  P82 --> P83
  ADM -->|"Publish"| P83
  P83 -->|"Published only"| INV
  INV -->|"Download"| P83
```

#### 3.2.8.8 Use case — Xuất báo cáo

| UC | Tên | Tác nhân | Dịch vụ |
| :--- | :--- | :--- | :--- |
| UC-23 | Xuất NAV nhanh (PDF/CSV/…) | Admin | FundBalance |
| UC-24 | Tạo & công bố báo cáo NAV | Admin | FundBalance |
| UC-25 | Tải báo cáo NAV đã công bố | Nhà đầu tư | FundBalance |
| UC-26 | Xuất báo cáo hiệu suất danh mục | Admin | Trading |
| UC-27 | Tải báo cáo phân tích AI (DOCX) | Admin, (NĐT) | PredictiveAnalytics |
| UC-28 | Xuất dự báo giá CSV | Admin | PredictiveAnalytics *(export CSV gateway; PriceForecasting: API/biểu đồ bổ trợ)* |

#### 3.2.8.9 Activity — Công bố báo cáo NAV cho nhà đầu tư

```mermaid
flowchart TD
  A[Admin mở /admin/accounting/nav/reports] --> B[Chọn quỹ, fromDate, toDate]
  B --> C[Tạo báo cáo — POST /api/admin/funds/reports]
  C --> D[Hệ thống sinh HTML, PDF, XLSX — Draft]
  D --> E[Admin xem trước qua NavReportPreviewModal]
  E --> F{Duyệt nội dung?}
  F -->|Không| G[Giữ Draft / tạo lại]
  F -->|Có| H[PUT publish]
  H --> I[Trạng thái Published + publishedAtUtc]
  I --> J[NĐT thấy tại /certificates/reports]
  J --> K[Download định dạng đã chọn]
  K --> L[Kết thúc]
```

#### 3.2.8.10 Ánh xạ màn hình frontend

| UC | Route admin | Route nhà đầu tư |
| :--- | :--- | :--- |
| UC-23, UC-24 | `/admin/accounting/nav`, `/admin/accounting/nav/reports` | — |
| UC-25 | — | `/certificates/reports` |
| UC-26 | `/admin/funds/portfolio` (export từ ngữ cảnh danh mục) | — |
| UC-27 | `/admin/ai-reports`, widget trên `/admin/market/[symbol]` | Chi tiết mã (AIAnalysisReport) |
| UC-28 | `/admin/ai/forecast` | — |

---

## 3.3 Đặc tả Use Case tổng hợp

### 3.3.1 Sơ đồ Use Case tổng quát

```mermaid
flowchart TB
  subgraph Actors
    PUB((Khách))
    INV((Nhà đầu tư))
    SPEC((Ứng viên CV))
    ADM((Quản trị))
    EXT((Thị trường))
    PAY((Thanh toán))
    SYS((Scheduler))
  end

  subgraph UC_Public
    UC0[Website công khai]
  end

  subgraph UC_Identity
    UC1[Đăng ký NĐT]
    UC1b[Đăng ký chuyên viên]
    UC1c[Duyệt chuyên viên]
    UC2[Đăng nhập OIDC]
    UC2b[Refresh token]
    UC3[eKYC]
    UC4[Hồ sơ & số dư]
  end

  subgraph UC_Trade
    UC5[Đặt lệnh CCQ]
    UC6[Tra cứu thị trường]
    UC18[Tuân thủ]
    UC21[Rebalancing]
    UC22[Liquidation]
  end

  subgraph UC_Money
    UC16[Thanh toán]
    UC17[Thông báo]
  end

  subgraph UC_NAV
    UC8[Tính NAV]
    UC9[Tra NAV]
  end

  subgraph UC_AI
    UC10[Sentiment]
    UC11[Predictive]
    UC12[Price forecast]
    UC13[Upload RAG]
    UC14[Query RAG]
    UC20[Crawler/ETL]
  end

  subgraph UC_Gov
    UC19[Audit log]
  end

  subgraph UC_Report["Xuất báo cáo"]
    UC23[Xuất NAV nhanh]
    UC24[Tạo & công bố NAV]
    UC25[NĐT tải NAV Published]
    UC26[Xuất báo cáo danh mục]
    UC27[Báo cáo AI DOCX]
    UC28[Xuất forecast CSV]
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
  INV --> UC16
  INV --> UC17
  UC5 -.-> UC18
  ADM --> UC8
  ADM --> UC9
  ADM --> UC10
  ADM --> UC11
  ADM --> UC12
  ADM --> UC13
  ADM --> UC14
  ADM --> UC19
  ADM --> UC21
  ADM --> UC22
  ADM --> UC23
  ADM --> UC24
  ADM --> UC26
  ADM --> UC27
  ADM --> UC28
  INV --> UC25
  SYS --> UC8
  SYS --> UC20
  UC6 --> EXT
  UC16 --> PAY
  UC8 --> UC6
```

### 3.3.2 Ánh xạ FR → Use Case (đầy đủ)

| Mã FR | Use case |
| :--- | :--- |
| FR-FE-01 / FR-OP-03 | UC0 |
| FR-ID-01 | UC1, UC1b, UC1c |
| FR-ID-02, FR-IM-02 | UC2, UC2b |
| FR-EK-* | UC3 |
| FR-IP-*, FR-FB-* | UC4 |
| FR-TR-* | UC5, UC21, UC22 |
| FR-MD-*, FR-VN-* | UC6 |
| FR-CP-* | UC18 |
| FR-IM-01 | UC1, UC4 |
| FR-PY-* | UC16 |
| FR-NT-* | UC17 |
| FR-AC-* | UC8, UC9 |
| FR-SA-* | UC10 |
| FR-PA-* | UC11 |
| FR-PF-* | UC12 |
| FR-RAG-* | UC13, UC14 |
| FR-NC-*, FR-ETL-* | UC20 |
| FR-AU-* | UC19 |
| FR-OP-02 | UC1c, UC8–UC14, UC18, UC19, UC21, UC22 |
| FR-FB-05, FR-RP-01 | UC23 |
| FR-FB-06, FR-RP-02…FR-RP-05 | UC24 |
| FR-RP-05 (phía NĐT) | UC25 |
| FR-TR-06, FR-RP-06 | UC26 |
| FR-PA-03, FR-RP-07 | UC27 |
| FR-PF-02, FR-RP-08 | UC28 |

### 3.3.3 Đặc tả chi tiết Use Case tiêu biểu

#### UC-02 — Đăng nhập OIDC + PKCE

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Xác thực và cấp token gọi API qua gateway |
| **Tác nhân** | Nhà đầu tư, Quản trị viên |
| **Tiền điều kiện** | Tài khoản trên IdentityService; client OIDC đã đăng ký |
| **Hậu điều kiện** | Session NextAuth chứa access token hợp lệ |
| **Luồng chính** | (1) Chọn đăng nhập (2) Sinh PKCE (3) Authorize (4) Credential (5) Code callback (6) Token endpoint (7) Lưu session |
| **Ngoại lệ** | Sai mật khẩu; state mismatch; user hủy |

#### UC-04 — Nộp eKYC

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Thu thập bằng chứng định danh điện tử |
| **Tác nhân** | Nhà đầu tư |
| **Tiền điều kiện** | Đã đăng nhập; quỹ chưa đạt 99 NĐT Verified (FR-IM-01) |
| **Hậu điều kiện** | Trạng thái Pending / Verified / Rejected; nếu Verified thì tăng bộ đếm NĐT quỹ (Compliance) |
| **Luồng chính** | Upload → validate → OCR/face match → kiểm tra FR-IM-01 trước khi Verified → cập nhật EkycDB → đồng bộ profile |
| **Ngoại lệ** | Quỹ đã đủ 99 NĐT Verified: từ chối hoặc chuyển waitlist |
| **Kiến trúc** | Microservice Ekyc riêng; gateway `/api/ekyc/*` |

#### UC-05 — Đặt lệnh (CCQ & tài sản danh mục)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Ghi nhận lệnh subscription/redemption hoặc lệnh mua/bán tài sản trong danh mục |
| **Tác nhân** | Nhà đầu tư (CCQ); Admin (rebalancing — UC-21) |
| **Tiền điều kiện** | eKYC Verified; include UC-18 (Pre-trade Compliance) |
| **Hậu điều kiện** | Lệnh Accepted/Rejected trong TradingDB; sự kiện cập nhật FundBalance khi là CCQ |
| **Luồng chính** | (1) Nhập loại tài sản & số lượng (2) **Validation FR-TR-01**: whole units nếu cổ phiếu/trái phiếu; fractional nếu tiền mặt/ETF (3) Gọi Compliance (4) Ghi lệnh (5) Thông báo |
| **Ngoại lệ** | Số lượng lẻ không hợp lệ với asset class; vi phạm hạn mức (UC-18) |

#### UC-14 — Truy vấn Financial RAG

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Trả lời dựa trên PDF đã ingest, kèm trích dẫn |
| **Tác nhân** | Quản trị viên (finance-admin) |
| **Tiền điều kiện** | Tài liệu `ready`; JWT hợp lệ |
| **Hậu điều kiện** | JSON: answer, confidence, sources[] |
| **Ràng buộc** | Bắt buộc `fundId` để giới hạn retrieval |

#### UC-08 — Chạy tính NAV

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Tạo bản ghi NavCalculation cho quỹ/ngày |
| **Tác nhân** | Scheduler (17:00) hoặc Admin |
| **Tiền điều kiện** | Trading holdings và giá EOD sẵn có |
| **Hậu điều kiện** | NAV/CCQ lưu AccountingDB; có thể đọc qua `/api/accounting/nav/*` |
| **Ngoại lệ** | Thiếu giá → log và hoãn từng quỹ |

#### UC-16 — Thanh toán (PayOS)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Nạp/rút tiền tích hợp cổng thanh toán |
| **Tác nhân** | Nhà đầu tư |
| **Giới hạn đồ án** | Demo/staging; không thay thế ngân hàng production |

#### UC-23 — Xuất báo cáo NAV nhanh

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Tải file báo cáo NAV một lần, không qua vòng Draft/Publish |
| **Tác nhân** | Quản trị viên / Chuyên viên quỹ |
| **Tiền điều kiện** | Có lịch sử NAV trong khoảng `fromDate`–`toDate` |
| **Hậu điều kiện** | File PDF (mặc định), CSV, XLSX hoặc HTML tải về máy |
| **API** | `GET /api/admin/funds/{fundId}/nav/export?format=&fromDate=&toDate=` |
| **Ngoại lệ** | 404 nếu không có dữ liệu NAV; 403 nếu không đủ role |

#### UC-24 — Tạo và công bố báo cáo NAV (bundle)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Tạo bộ báo cáo đa định dạng, kiểm duyệt nội bộ, sau đó công bố cho nhà đầu tư |
| **Tác nhân** | Quản trị viên |
| **Tiền điều kiện** | Đã có dữ liệu NAV; đăng nhập admin |
| **Hậu điều kiện** | Bản ghi `nav_reports` trạng thái **Published**; artifacts lưu trong `nav_report_artifacts` |
| **Luồng chính** | POST tạo → sinh HTML/PDF/XLSX → xem trước → PUT publish |
| **Định dạng** | Bundle: `html`, `pdf`, `xlsx` (preview spreadsheet cho XLSX) |

#### UC-25 — Nhà đầu tư tải báo cáo NAV đã công bố

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Tra cứu và tải báo cáo NAV chính thức của quỹ |
| **Tác nhân** | Nhà đầu tư |
| **Tiền điều kiện** | Báo cáo `status = Published` |
| **Hậu điều kiện** | File tải về đúng định dạng đã chọn |
| **API** | `GET /api/funds/nav/reports` (list); `.../{id}/download` |
| **UI** | `/certificates/reports` + `NavReportPreviewModal` |

#### UC-26 — Xuất báo cáo hiệu suất danh mục

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Xuất báo cáo định kỳ danh mục đầu tư (holdings, phân bổ, giao dịch, KPI) |
| **Tác nhân** | Quản trị viên |
| **Tiền điều kiện** | `portfolioId` hợp lệ; có dữ liệu vị thế |
| **Hậu điều kiện** | File PDF/CSV/XLSX/HTML |
| **API** | `GET /api/admin/trading/portfolios/{portfolioId}/report/export` |

#### UC-27 — Báo cáo phân tích AI (DOCX)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Sinh và tải báo cáo phân tích tự động theo mã chứng khoán |
| **Tác nhân** | Quản trị viên (trigger/regenerate); NĐT (xem/tải trên màn chi tiết mã) |
| **Tiền điều kiện** | PredictiveAnalyticsService hoạt động |
| **Hậu điều kiện** | File DOCX hoặc trạng thái job completed/failed |
| **UI admin** | `/admin/ai-reports` — danh sách, regenerate all/symbol |

#### UC-28 — Xuất dự báo giá CSV

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Mục tiêu** | Xuất chuỗi dự báo giá ra CSV phục vụ phân tích ngoài hệ thống |
| **Tác nhân** | Quản trị viên |
| **API** | PriceForecastingService — endpoint export forecast theo `symbol` |

*(Các UC còn lại: UC-00 website, UC-01 đăng ký, UC-15 refresh, UC-17 thông báo, UC-18 tuân thủ, UC-19 audit, UC-20 ETL — cùng cấu trúc bảng, bám mô tả tại mục 3.2.)*

---

## 3.4 Thiết kế luồng xử lý (Sequence / Activity)

### 3.4.1 Sequence — Đăng nhập OAuth2 + PKCE

```mermaid
sequenceDiagram
  autonumber
  actor U as Người dùng
  participant B as Browser
  participant N as NextAuth
  participant I as IdentityService

  U->>B: Đăng nhập
  B->>N: start OAuth
  N->>N: code_verifier, challenge S256
  B->>I: GET /connect/authorize
  U->>B: Credential
  B->>I: Submit login
  I-->>B: redirect ?code&state
  B->>N: callback
  N->>I: POST /connect/token + verifier
  I-->>N: access_token, refresh_token
  N-->>B: httpOnly session
```

### 3.4.2 Sequence — API qua Gateway

```mermaid
sequenceDiagram
  participant FE as Next.js
  participant GW as API Gateway
  participant BE as Microservice

  FE->>GW: HTTPS + Bearer JWT
  GW->>GW: JwtBearer JWKS RS256
  GW->>GW: Policy theo route
  GW->>BE: Forward + X-Request-Id
  BE-->>GW: JSON
  GW-->>FE: JSON
```

### 3.4.3 Sequence — NAV cuối phiên

```mermaid
sequenceDiagram
  participant SCH as Scheduler
  participant ACC as AccountingService
  participant MD as MarketDataService
  participant TR as TradingService
  participant FB as FundBalanceService
  participant DB as AccountingDB

  SCH->>ACC: Trigger NAV job
  ACC->>TR: Load holdings
  ACC->>MD: EOD prices
  ACC->>FB: Outstanding shares
  ACC->>ACC: Calculate NAV/CCQ
  ACC->>DB: Persist NavCalculation
```

### 3.4.4 Sequence — Financial RAG query

```mermaid
sequenceDiagram
  participant ADM as Admin UI
  participant GW as Gateway
  participant RAG as FinancialRAGService
  participant DB as pgvector
  participant LLM as LLM

  ADM->>GW: POST .../funds/{id}/query
  GW->>RAG: Forward JWT
  RAG->>RAG: Embed question
  RAG->>DB: top-k search
  RAG->>LLM: prompt + chunks
  LLM-->>RAG: answer
  RAG-->>ADM: answer + sources
```

### 3.4.5 Sequence — Payment webhook

```mermaid
sequenceDiagram
  participant PAY as PayOS
  participant PY as PaymentService
  participant MQ as RabbitMQ
  participant FB as FundBalanceService
  participant NT as NotificationService

  PAY->>PY: Webhook signed
  PY->>PY: Idempotency check
  PY->>PY: Update payment Success
  PY->>MQ: PaymentCompleted event
  MQ->>FB: Credit balance
  MQ->>NT: Send notification
```

### 3.4.6 Sequence — Tạo và công bố báo cáo NAV (UC-24, UC-25)

```mermaid
sequenceDiagram
  autonumber
  actor ADM as Quản trị viên
  participant FE as Admin UI
  participant GW as Gateway
  participant FB as FundBalanceService
  participant DB as FundBalanceDB
  actor INV as Nhà đầu tư

  ADM->>FE: Chọn quỹ, khoảng ngày, Tạo báo cáo
  FE->>GW: POST /api/admin/funds/reports
  GW->>FB: Forward JWT
  FB->>FB: GetNavReportData + render HTML/PDF/XLSX
  FB->>DB: INSERT nav_reports + artifacts (Draft)
  FB-->>FE: 201 Created + reportId

  ADM->>FE: Xem trước / Publish
  FE->>GW: PUT .../reports/{id}/publish
  GW->>FB: PublishNavReport
  FB->>DB: status = Published
  FB-->>FE: 200 OK

  INV->>FE: /certificates/reports
  FE->>GW: GET /api/funds/nav/reports
  GW->>FB: List Published only
  FB-->>FE: Danh sách báo cáo
  INV->>FE: Download PDF
  FE->>GW: GET .../reports/{id}/download?format=pdf
  GW->>FB: Stream file bytes
  FB-->>INV: SmartFund_NAV_*.pdf
```

---

## 3.5 Thiết kế cơ sở dữ liệu

### 3.5.1 Nguyên tắc database-per-service

Mỗi microservice sở hữu schema PostgreSQL riêng; tích hợp xuyên domain qua **HTTP API** hoặc **RabbitMQ**; Accounting có thể dùng read-only connection tới Trading/MarketData khi cấu hình rõ ràng. Hệ quả: **eventual consistency** cho chỉ tiêu xuyên dịch vụ (ví dụ số dư sau webhook vài giây).

### 3.5.2 Bản đồ CSDL logic (18 dịch vụ)

| CSDL logic | Dịch vụ | Nội dung chính |
| :--- | :--- | :--- |
| IdentityDB | IdentityService | User, role, OpenIddict |
| InvestorProfileDB | InvestorProfileService | Profile, bank account |
| EkycDB | EkycService | Submission, artifacts |
| ComplianceDB | ComplianceService | Rules, screening results |
| AuditDB | AuditService | Immutable audit entries |
| FundBalanceDB | FundBalanceService | Positions, flows, **nav_reports**, **nav_report_artifacts** |
| PaymentDB | PaymentService | Payments, webhooks |
| NotificationDB | NotificationService | Templates, delivery log |
| MarketDataDB | MarketDataService | Quotes, EOD, benchmarks |
| TradingDB | TradingService | Orders, venues, rebalancing |
| AccountingDB | AccountingService | NAV, share class, liabilities |
| SentimentDB | SentimentAnalysisService | Articles, scores |
| RagDB | FinancialRAGService | Documents, chunks, vectors |
| PredictiveDB | PredictiveAnalyticsService | Models, forecasts |
| ForecastDB | PriceForecastingService | Scenarios, runs |
| NewsDB | NewsCrawlerService | Raw articles |
| EtlDB | ETLPipelineService | Jobs, features |
| Redis | Nhiều service | Cache, Celery, session |

### 3.5.3 ERD khái niệm — Identity & Profile

```mermaid
erDiagram
  USER ||--o{ USER_ROLE : has
  ROLE ||--o{ USER_ROLE : assigned
  USER ||--|| INVESTOR_PROFILE : owns
  INVESTOR_PROFILE ||--o{ BANK_ACCOUNT : has

  USER {
    uuid id PK
    string email UK
    string password_hash
  }
  INVESTOR_PROFILE {
    uuid id PK
    uuid user_id FK
    string status
  }
```

### 3.5.4 ERD khái niệm — Trading & FundBalance

**Quan hệ Fund – Portfolio (1–1).** Về mặt cấu trúc CSDL, hệ thống tuân thủ chặt chẽ mối quan hệ **1–1** giữa thực thể **Quỹ (Fund)** và **Danh mục đầu tư (Portfolio)**: mỗi Fund chỉ map với duy nhất một Portfolio. Thiết kế này đảm bảo thuật toán tính NAV (UC-08) tổng hợp **Tổng tài sản** và **Tổng nợ** trên một danh mục duy nhất, tránh phân mảnh vị thế khi định giá và khi thực hiện rebalancing.

```mermaid
erDiagram
  FUND ||--|| PORTFOLIO : "1-1"
  INVESTOR_PROFILE ||--o{ FUND_ORDER : places
  FUND ||--o{ FUND_ORDER : concerns
  PORTFOLIO ||--o{ PORTFOLIO_POSITION : holds
  INVESTOR_PROFILE ||--o{ FUND_POSITION : holds

  FUND {
    uuid id PK
    string name
  }
  PORTFOLIO {
    uuid id PK
    uuid fund_id FK UK
  }
  FUND_ORDER {
    uuid id PK
    string side
    string asset_class
    decimal quantity
    string status
  }
  PORTFOLIO_POSITION {
    uuid id PK
    string asset_class
    decimal quantity
    datetime as_of
  }
  FUND_POSITION {
    uuid id PK
    decimal units
    datetime as_of
  }
```

### 3.5.5 ERD khái niệm — Accounting NAV

```mermaid
erDiagram
  FUND ||--o{ SHARE_CLASS : has
  FUND ||--o{ NAV_CALCULATION : produces
  NAV_CALCULATION ||--o{ NAV_LINE_ITEM : contains

  NAV_CALCULATION {
    uuid id PK
    date nav_date
    decimal nav_per_share
    decimal total_assets
    decimal total_liabilities
  }
```

### 3.5.6 ERD khái niệm — Báo cáo NAV (FundBalance)

```mermaid
erDiagram
  FUND ||--o{ NAV_REPORT : publishes
  NAV_REPORT ||--o{ NAV_REPORT_ARTIFACT : contains

  NAV_REPORT {
    uuid id PK
    string fund_id
    string status
    date valuation_date
    datetime published_at_utc
  }

  NAV_REPORT_ARTIFACT {
    uuid id PK
    uuid report_id FK
    string format
    bytes file_bytes
    json preview_json
  }
```

*Bảng `nav_reports` / `nav_report_artifacts` nằm trong schema `fund_balance` của FundBalanceDB; trạng thái `Draft` | `Published` điều khiển hiển thị phía nhà đầu tư.*

### 3.5.7 ERD khái niệm — Financial RAG

```mermaid
erDiagram
  FUND ||--o{ RAG_DOCUMENT : has
  RAG_DOCUMENT ||--o{ RAG_CHUNK : split_into

  RAG_DOCUMENT {
    uuid id PK
    uuid fund_id FK
    string status
  }
  RAG_CHUNK {
    uuid id PK
    vector embedding
    text content
  }
```

### 3.5.8 Chỉ mục và toàn vẹn

- FK trong cùng service; unique trên email, payment reference.
- Index thời gian (`placed_at`, `nav_date`) và pgvector (IVFFlat/HNSW tùy volume).
- Idempotency key bảng Payment cho webhook.

---

## 3.6 Kiến trúc hệ thống

### 3.6.1 Phân lớp logic

1. **Presentation:** Next.js 16, Ant Design, Tailwind 4, TanStack Query, next-intl.
2. **Edge:** YARP gateway — routing, JWT, rate limit, OpenTelemetry.
3. **Domain:** 11 .NET InvestorManagement + 1 Accounting ABP + 5 FastAPI + 1 ETL .NET.
4. **Data:** PostgreSQL (+ pgvector), Redis, RabbitMQ.

### 3.6.2 Sơ đồ triển khai (18 backend + gateway + FE)

```mermaid
flowchart TB
  WEB[smartfund-frontend]
  GW[API Gateway :5000]

  subgraph IM["InvestorManagement ×11"]
    ID[Identity]
    IP[InvestorProfile]
    EK[Ekyc]
    CP[Compliance]
    AU[Audit]
    FB[FundBalance]
    PY[Payment]
    NT[Notification]
    MD[MarketData]
    TR[Trading]
    VS[VnStock]
  end

  subgraph AI["AIIntelligence ×6"]
    SE[Sentiment]
    RAG[FinancialRAG]
    PA[Predictive]
    PF[PriceForecast]
    NC[NewsCrawler]
    ET[ETL]
  end

  AC[AccountingService]

  subgraph Infra
    PG[(PostgreSQL)]
    RD[(Redis)]
    MQ[[RabbitMQ]]
  end

  WEB --> GW
  WEB --> ID
  GW --> IM
  GW --> AI
  GW --> AC
  IM --> PG
  AI --> PG
  AC --> PG
  IM --> MQ
  AI --> RD
```

### 3.6.3 Bảng định tuyến gateway (tham chiếu thiết kế)

| Gateway path | Backend |
| :--- | :--- |
| `/connect/*`, `/api/identity/*` | IdentityService |
| `/api/investor-profile/*` | InvestorProfileService |
| `/api/ekyc/*` | EkycService |
| `/api/audit/*` | AuditService |
| `/api/fund-balance/*`, `/api/admin/funds/*`, `/api/admin/funds/reports/*`, `/api/funds/nav/reports/*` | FundBalanceService (số dư, xuất NAV, báo cáo) |
| `/api/admin/trading/portfolios/*/report/export` | TradingService (báo cáo danh mục) |
| `/api/payments/*` | PaymentService |
| `/api/notification/*` | NotificationService |
| `/api/market-data/*` | MarketDataService |
| `/api/trading/*`, `/api/admin/trading/*` | TradingService |
| `/api/accounting/*` | AccountingService |
| `/api/sentiment/v1/*` | SentimentAnalysisService |
| `/api/predictive/*`, `/api/analytics/v1/*` | PredictiveAnalyticsService |
| `/api/ai-intelligence/price-forecasting/v1/*` | PriceForecastingService |
| `/api/rag/v1/*`, `/api/financial-rag/v1/*` | FinancialRAGService |
| `/api/news/v1/*` | NewsCrawlerService |
| `/api/etl/*` | ETLPipelineService |

### 3.6.4 Triển khai Docker (tóm tắt)

1. `modules/InvestorManagement/docker-compose.yml` — Postgres pgvector, Redis, RabbitMQ, profile `apps`.
2. `docker-compose.gateway.yml` — gateway trên `sfms-network`.
3. `modules/Accounting/docker-compose.yml` — Accounting gắn cùng network.
4. `modules/Accounting/docker-compose.vps.yml` — stack độc lập cho VPS.
5. AI services — từng container hoặc script chạy đồng loạt.
6. Frontend — `bun dev` hoặc container Node 22+.
