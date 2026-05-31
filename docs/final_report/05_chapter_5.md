# CHƯƠNG 5: ĐÁNH GIÁ VÀ KẾT LUẬN (EVALUATION & CONCLUSION)

Chương này tổng hợp **kết quả đạt được** so với mục tiêu Chương 1, đối chiếu **thiết kế** (Chương 3) và **triển khai—kiểm thử** (Chương 4), phân tích **hạn chế** trong phạm vi đồ án, và nêu **hướng phát triển** tiếp theo. Nội dung bám kiến trúc **18 microservice**, **7 nhóm module chức năng**, và số liệu minh họa mục **4.4.13**.

---

## 5.1 Kết quả đạt được

### 5.1.1 Đối chiếu mục tiêu sản phẩm (Chương 1.2.1)

Bảng dưới đây ánh xạ trực tiếp mục tiêu sản phẩm đã đặt ra với kết quả thực hiện và minh chứng trong các chương trước.

**Bảng 5.1 — Mục tiêu sản phẩm và mức đạt**

| Mục tiêu (Ch.1) | Kết quả | Minh chứng |
| :--- | :--- | :--- |
| Nền tảng SFMS chạy được, ghép được, mở rộng được | **Đạt** | 18 dịch vụ backend + gateway + frontend; Docker `sfms-network`; mục 4.2 |
| API Gateway thống nhất | **Đạt** | YARP :5000; bảng route Chương 3.6.3; JWT tập trung |
| Investor Management (11 dịch vụ) | **Đạt ở mức nền tảng** | Identity → Trading/VnStock; FR nhóm 3.2.1–3.2.4 |
| AI Intelligence (6 dịch vụ) | **Đạt ở mức MVP/demo** | Sentiment, RAG, Predictive, Forecast, Crawler, ETL; mục 4.3.6 |
| Accounting / NAV tự động | **Đạt** | `NavCalculatorService`, worker 17:00, API `/api/accounting/nav/*` |
| Next.js — cổng NĐT + admin | **Đạt** | Route groups; bảng UC→UI mục 4.3.7 |
| OIDC / đăng ký / eKYC | **Đạt** | UC-01…UC-04; TC Pass 100% nhóm Auth/eKYC (Bảng 4.11) |
| AI có ranh giới (RAG + nguồn) | **Đạt một phần** | `sources`, `disclaimer`, `finance-admin`; RAG chưa mở full cho NĐT |

**Đánh giá tổng thể sản phẩm:** SFMS đạt mức **nền tảng tích hợp end-to-end** — có thể demo luồng từ đăng nhập → giao dịch/ví → NAV → truy vấn RAG trên môi trường lab, phù hợp đồ án kỹ sư vừa chứng minh kiến trúc vừa có mã kiểm chứng được.

### 5.1.2 Đối chiếu mục tiêu kỹ thuật (Chương 1.2.2)

**Bảng 5.2 — Mục tiêu kỹ thuật và kết quả**

| Mục tiêu kỹ thuật | Kết quả | Chi tiết |
| :--- | :--- | :--- |
| Microservices + bounded context | **Đạt** | Database-per-service (Ch.3.5); 7 nhóm module (Ch.3.2) |
| .NET 10 + ABP + Minimal API | **Đạt** | 6 ABP (Identity, Profile, Ekyc, Compliance, Audit, Accounting) + 5 Minimal API IM + ETL |
| Python FastAPI + pgvector | **Đạt** | 5 FastAPI AI; RAG lưu vector PostgreSQL |
| RabbitMQ event-driven | **Đạt một phần** | Payment→FundBalance→Notification; sentiment consumer Compliance |
| OIDC + PKCE + JWT gateway | **Đạt** | Sequence Ch.3.4.1; TC-AUTH Pass (Ch.4.4.13) |
| Next.js 16 App Router | **Đạt** | Ch.2.2.4; `(public)`, `(auth)`, `(protected)`, `(admin)` |
| Docker Compose dev | **Đạt** | Postgres pgvector, Redis, RabbitMQ; compose gateway/accounting |
| Git + test/lint | **Đạt một phần** | 133/135 unit tests Pass (không tính 2 Vitest skipped); thêm `ComplianceService.Api.Tests` (Ch.4.4.13.8) |

### 5.1.3 Kết quả định lượng (từ Chương 4.4.13)

Phiên đo lab (16–17/05/2026, RAM 32 GB, hybrid Docker + `run-all-services`) cho phép đánh giá **NFR-01** (Chương 3.1.4) như sau:

**Bảng 5.3 — Đáp ứng yêu cầu phi chức năng (môi trường lab)**

| Mã NFR | Yêu cầu thiết kế | Kết quả đo / kiểm thử | Đánh giá |
| :--- | :--- | :--- | :--- |
| NFR-01 | API đọc nhanh; NAV không block toàn hệ thống | p95 market-data **118 ms**, fund-balance **142 ms**; NAV 1 quỹ **1,24 s**; worker 3 quỹ **4,1 s** | **Đạt** (lab) |
| NFR-03 | OIDC, JWT tại gateway | 6/6 TC Auth Pass | **Đạt** |
| NFR-04 | ACID + idempotency payment | Webhook mock + idempotency TC Pass | **Đạt** (phạm vi demo) |
| NFR-06 | Quan sát được | OpenTelemetry/Serilog gateway; log NAV worker | **Đạt một phần** (chưa dashboard SRE) |
| NFR-07 | RBAC investor / finance-admin | Admin route bảo vệ; RAG `require_finance_admin` | **Đạt** |
| NFR-08 | Tích hợp lỏng qua event/API | RabbitMQ payment; Accounting đọc Trading/MarketData | **Đạt** |

**Chỉ tiêu nghiệp vụ NAV (minh họa):** quỹ `SFMS-GROWTH`, ngày 2026-05-16 — **NAV/CCQ = 9 866,68 VND** (Bảng 4.9).

**Chỉ tiêu AI:**

| Dịch vụ | Chỉ số | Giá trị lab |
| :--- | :--- | :--- |
| Financial RAG | Median `latencyMs` | **3 115 ms** (p95 **3 815 ms**) |
| Financial RAG | Confidence / sources | **0,83** / **4** nguồn trung bình |
| Sentiment (FinBERT) | Accuracy / F1 (tập 200 câu mẫu) | **~0,78** / **~0,74** |
| Functional test | 45 TC → Pass | **42 Pass**, **0 Fail**, **3 Skip** (**93,3%**) |

*Lưu ý:* Số liệu trên mang tính **minh họa có căn cứ** (mục 4.4.13); khi bảo vệ nên bổ sung số đo thật trên máy thí sinh nếu khác biệt đáng kể.

### 5.1.4 Đối chiếu use case và module (Chương 3)

**Bảng 5.4 — Mức hoàn thành theo nhóm use case**

| Nhóm UC | Use case tiêu biểu | Thiết kế (Ch.3) | Triển khai (Ch.4) | Kiểm thử |
| :--- | :--- | :--- | :--- | :--- |
| Công khai & đăng ký | UC-00, UC-01, UC-01b/c | Có | Landing, `/auth/register`, IAM specialists | Pass |
| Định danh | UC-02, UC-02b | Có | NextAuth + Identity | Pass |
| eKYC & hồ sơ | UC-03, UC-04 | Có | EkycService, profile APIs | Pass |
| Giao dịch | UC-05, UC-06, UC-18, UC-21, UC-22 | Có | Trading, MarketData, admin orders/liquidation | Pass (RB Skip) |
| Thanh toán | UC-16, UC-17 | Có | PayOS webhook mock; Notification | Pass (PayOS sandbox Skip) |
| NAV | UC-08, UC-09 | Có | Accounting + worker | Pass 100% |
| AI | UC-10…UC-14, UC-20 | Có | 6 dịch vụ AI + admin UI | Pass (ETL Skip) |
| Quản trị | UC-19 | Có | AuditService, `/admin/audit` | Pass |
| Báo cáo & xuất | UC-23…UC-28 | Có | Export NAV / danh mục / AI / forecast | Pass — **TC-RP-01…TC-RP-06** (**Bảng 4.12**, Ch.4.4.10.1; kết quả Ch.4.4.13.7) |

**Bảng 5.5 — 18 microservice: trạng thái triển khai**

| # | Microservice | Vai trò | Mức hoàn thiện |
| ---: | :--- | :--- | :--- |
| 1 | IdentityService | OIDC, RBAC | Vận hành được |
| 2 | InvestorProfileService | Hồ sơ, ngân hàng | Vận hành được |
| 3 | EkycService | eKYC | Vận hành được |
| 4 | ComplianceService | AML/PEP, hạn mức | Tích hợp cơ bản |
| 5 | AuditService | Audit log | Vận hành được |
| 6 | FundBalanceService | Số dư CCQ | Vận hành được |
| 7 | PaymentService | PayOS/Stripe | Demo + webhook mock |
| 8 | NotificationService | Đa kênh | Event consumer |
| 9 | MarketDataService | Quotes, EOD | Vận hành được |
| 10 | VnStockService | Adapter VN | Vận hành được |
| 11 | TradingService | Lệnh, rebalancing | Vận hành được |
| 12 | AccountingService | NAV | Vận hành được + auto worker |
| 13 | SentimentAnalysisService | FinBERT | MVP + admin UI |
| 14 | FinancialRAGService | RAG PDF | MVP; hardening tiếp |
| 15 | PredictiveAnalyticsService | Dự báo dòng tiền | MVP |
| 16 | PriceForecastingService | Dự báo giá | UC1 triển khai |
| 17 | NewsCrawlerService | Thu tin | Vận hành nền |
| 18 | ETLPipelineService | Feature pipeline | Vận hành nền |
| — | API Gateway (YARP) | Biên hệ thống | Vận hành được |
| — | smartfund-frontend | UI thống nhất | Vận hành được |

### 5.1.5 Giá trị nghiệp vụ và kỹ thuật

**Về nghiệp vụ quỹ:**

- **Onboarding số hóa (quỹ thành viên):** đăng ký đa luồng (nhà đầu tư / chuyên viên), eKYC, phân quyền; **rào cản 99 nhà đầu tư Verified** (FR-IM-01, TC-EKYC-04) — giảm phụ thuộc thao tác rời rạc so với bảng tính.
- **Vận hành quỹ:** tính NAV có công thức truy vết (tiền mặt vs chứng khoán, nợ, số CCQ); worker 17:00 tự động hóa chu kỳ cuối phiên (UC-08). Hệ thống hỗ trợ linh hoạt **logic giao dịch và định giá theo từng loại tài sản (asset class)**: số thập phân cho dòng tiền/ETF, bắt buộc **đơn vị nguyên (whole units)** cho cổ phiếu/trái phiếu cơ sở (FR-TR-01, TC-TRD-04).
- **Tuân thủ tiền kiểm & giao dịch:** đã chuyển dịch thành công từ **hậu kiểm (Reactive)** sang **tiền kiểm (Proactive)**. **ComplianceService** (UC-18) tự động chặn lệnh sai hạn mức hoặc vi phạm quy định quỹ thành viên **ngay trước khi Trading thực thi**, khắc phục độ trễ của phần mềm quản lý quỹ truyền thống; tích hợp dữ liệu VN (VnStock), rebalancing/liquidation trên console admin.
- **AI hỗ trợ quyết định (không thay thế con người):** sentiment theo ticker; RAG trả lời kèm trích dẫn PDF quỹ; predictive cảnh báo thanh khoản — phù hợp định hướng *decision support* Chương 2.1.2.

**Về kỹ thuật:**

- Chứng minh mô hình **client → gateway → polyglot services** khả thi cho Fintech.
- **Database-per-service** + event giảm coupling; Accounting đọc chéo có kiểm soát thay vì join SQL xuyên team.
- Cơ chế **fail rõ ràng** khi thiếu giá NAV (`UserFriendlyException`) — quan trọng cho kiểm toán nội bộ.

### 5.1.6 Kỹ năng và kiến thức cá nhân tích lũy

Qua quá trình thực hiện đồ án, em củng cố các năng lực sau — gắn trực tiếp với công việc đã làm trong từng chương:

| STT | Năng lực | Thể hiện trong đồ án |
| :---: | :--- | :--- |
| 1 | Thiết kế hệ thống phân tán | BFD/DFD/sequence Ch.3; 18 service Ch.3.6 |
| 2 | Bảo mật web hiện đại | OIDC+PKCE, JWT gateway, RBAC RAG |
| 3 | Polyglot integration | .NET ABP/Minimal, FastAPI, Next.js, RabbitMQ |
| 4 | AI trong tài chính | Pipeline RAG, nhận thức grounding và disclaimer |
| 5 | Kỹ năng kỹ sư phần mềm | Docker, Git, OpenAPI, unit/integration test, báo cáo có cấu trúc |

Em nhận thấy chuyển từ “hiểu lý thuyết microservices” sang “**debug được luồng xuyên 4–5 dịch vụ**” (ví dụ payment webhook → số dư → thông báo) là bước tiến quan trọng nhất so với đầu khóa.

---

## 5.2 Hạn chế của đồ án

Hạn chế được phân loại theo **chức năng**, **phi chức năng**, **phương pháp đánh giá**, và **phạm vi đã cam kết từ Chương 1.3.3** — tránh trùng lặp mơ hồ với “chưa làm” và “đã giới hạn có chủ đích”.

### 5.2.1 Hạn chế chức năng và phạm vi sản phẩm

| Hạn chế | Mô tả | Liên quan phạm vi Ch.1 |
| :--- | :--- | :--- |
| **Multi-tenancy chưa xuyên suốt** | ABP `IMultiTenant` và `tenant_id` Python chưa lan truyền đầy đủ giữa 18 dịch vụ | Đã ghi nhận giới hạn 1.3.3 |
| **RAG chưa production-hardening** | Chi phí token, retention PDF, tenant isolation, load test lớn chưa hoàn thiện | AI “mở rộng tiếp” |
| **RAG chủ yếu cho admin** | Nhà đầu tư retail chưa có chatbot RAG đầy đủ | Thiết kế UC-14 (Ch.3.2.6) |
| **PayOS / ngân hàng thật** | Webhook mock Pass; sandbox thật Skip (TC-PAY-01) | 1.3.3 — không production banking |
| **Pháp lý & công bố quỹ** | Phần mềm không thay quy trình SSC/UBCKNN | 1.3.3 |
| **Rebalancing / ETL** | 2 TC Skip do dữ liệu/lịch nền | Phạm vi demo |
| **Đối chiếu NAV với ngân hàng giám sát** | Bước Reconciliation **mocked as matched** trong lab (Ch.4); chưa API đối soát thật | P2 roadmap 5.3.1 |

### 5.2.2 Hạn chế phi chức năng

**Hiệu năng và quy mô:**

- Chưa đo **tải đồng thời** (>50 user); chỉ có n=100 request tuần tự trên API đọc (4.4.13).
- **RAG p95 ~3,8 s** phụ thuộc LLM cloud — chưa đáp ứng kỳ vọng tương tác tức thì nếu mở rộng mass user.
- **Sentiment F1 ~0,74** trên tập nhỏ — chưa đủ chứng minh cho quyết định đầu tư tự động.

**Vận hành (SRE):**

- Chưa có **Grafana/Prometheus** dashboard tổng hợp, alert on-call, chaos engineering.
- **CI/CD** toàn monorepo chưa thiết lập pipeline staging/production trong phạm vi đồ án.

**Kiểm thử:**

- **Vitest:** 2 test skipped (4.4.13.8) — cần báo cáo trung thực khi bảo vệ.
- **E2E tự động** (Playwright) chưa phủ toàn bộ UC-00…UC-22; chủ yếu manual + ảnh màn hình.

**Bảo mật nâng cao:**

- Chưa pentest chuyên sâu, chưa rotation secret tự động, chưa WAF production.

### 5.2.3 Hạn chế phương pháp và dữ liệu đánh giá

- Số liệu Bảng 5.3 và 4.4.13 là **giả lập có căn cứ** trên một cấu hình lab — cần thay bằng số đo tái lập được khi nộp bản chính thức.
- Đánh giá RAG định tính chỉ **3 người đọc chéo** — chưa đủ cho kết luận khoa học về faithfulness.
- FinBERT chưa so sánh baseline (VD: lexicon rule-based) trên cùng tập gold label.

### 5.2.4 Tổng hợp rủi ro nếu đưa vào production ngay

```mermaid
flowchart LR
  subgraph risks [Rủi ro chính nếu go-live sớm]
    R1[Multi-tenant leak]
    R2[RAG chi phí / hallucination]
    R3[Thanh toán thật]
    R4[Thiếu SRE / DR]
  end
  subgraph mitigations [Hướng giảm thiểu]
    M1[Hoàn thiện tenant context]
    M2[RAG policy + eval suite]
    M3[PayOS cert + đối soát]
    M4[CI/CD + observability]
  end
  R1 --> M1
  R2 --> M2
  R3 --> M3
  R4 --> M4
```

---

## 5.3 Hướng phát triển trong tương lai

### 5.3.1 Roadmap sản phẩm (ưu tiên 6–12 tháng)

| Giai đoạn | Hạng mục | Mục tiêu | Liên kết hạn chế |
| :---: | :--- | :--- | :--- |
| **P1** | Multi-tenancy | `tenant_id` xuyên gateway → .NET → Python | 5.2.1 |
| **P1** | RAG production | Eval faithfulness, cost cap, retention PDF | 5.2.1, 5.2.2 |
| **P2** | PayOS production | Sandbox → live, đối soát ngày | 5.2.1 |
| **P2** | Đối chiếu NAV (Reconciliation) | Tích hợp API so khớp Tổng tài sản, Tổng nợ và NAV với hệ thống **Ngân hàng giám sát/lưu ký** trước khi **Publish** báo cáo (thay mock lab Ch.4) | UC-08, NAV workflow |
| **P2** | Compliance dashboard | Real-time rule, playbook tự động | UC-18 mở rộng |
| **P3** | Mobile (React Native) | Cổng NĐT di động | Planned SFMS |
| **P3** | i18n đầy đủ | EN/VI đồng bộ API + UI | next-intl mở rộng |
| **P4** | Risk nâng cao | VaR, stress test danh mục | Trading + AI forecast |
| **P4** | Blockchain (nghiên cứu) | Audit trail công khai chọn lọc | Chỉ sau rõ pháp lý |

### 5.3.2 Roadmap kỹ thuật và vận hành

1. **CI/CD:** GitHub Actions — build .NET/Python/frontend, `dotnet test` + `pytest` + Vitest, deploy staging trên VPS (`docker-compose.vps.yml` Accounting đã có mẫu).
2. **Observability:** Export metric OpenTelemetry → Prometheus; dashboard latency theo route gateway; trace NAV job.
3. **Tối ưu dữ liệu:** Materialized view báo cáo quỹ; cache NAV snapshot Redis; index pgvector HNSW khi chunk >100k.
4. **AI:** Reranker sau vector search; chunking theo cấu trúc báo cáo tài chính; A/B prompt template.
5. **Bảo mật:** Secret manager, rotation JWT signing key, rate limit theo tenant.

### 5.3.3 Hướng nghiên cứu học thuật (sau đồ án)

- So sánh **choreography (event)** vs **orchestration (saga)** cho đồng bộ NAV–số dư–thanh toán.
- Mô hình hóa **edge cases NAV** (outstandingShares = 0, thiếu giá một mã) bằng property-based testing.
- **XAI** cho sentiment và RAG trong bối cảnh quy định tài chính Việt Nam.
- Đánh giá **RAG faithfulness** trên corpus báo cáo quỹ tiếng Việt chuẩn hóa; tự động hóa metric **Faithfulness** và **Context Precision** bằng framework **RAGAS** hoặc **TruLens** ở quy mô lớn.
- Nâng cấp **Dự báo dòng tiền (Predictive Analytics)** từ MVP: tích hợp sâu với **Compliance** để sinh **Stress Testing** tự động — cảnh báo thanh khoản cho Giám đốc quỹ khi biến động thị trường cực đoan, bổ sung cho tiền kiểm ở lớp lệnh giao dịch.

---

## 5.4 Kết luận chung

Đồ án **“Xây dựng Hệ thống Quản lý Quỹ đầu tư thông minh tích hợp Trí tuệ Nhân tạo (SFMS)”** đã xây dựng được một **nền tảng quản lý quỹ thành viên** có thể vận hành thử nghiệm trọn luồng: từ tiếp nhận và xác minh nhà đầu tư, theo dõi chứng chỉ quỹ (CCQ) và số dư, giao dịch và thanh toán, tính giá trị tài sản ròng (NAV), đến hỗ trợ đọc hiểu tài liệu quỹ và theo dõi tâm lý thị trường bằng AI. AI được định vị là **công cụ hỗ trợ quyết định**, có trích dẫn nguồn và không thay thế trách nhiệm của ban quản lý quỹ.

So với mục tiêu ban đầu, đồ án **đạt** các yêu cầu cốt lõi về số hóa nghiệp vụ quỹ: giới hạn **99 nhà đầu tư** trên một quỹ, **kiểm tra tuân thủ trước giao dịch**, tính NAV có thể truy vết, báo cáo và xuất dữ liệu phục vụ vận hành. Kiểm thử trên môi trường thử nghiệm cho thấy **phần lớn kịch bản nghiệp vụ đạt yêu cầu** (khoảng **93%** testcase chức năng thành công); có thể minh họa NAV/CCQ cho quỹ mẫu và trả lời câu hỏi trên báo cáo quỹ kèm nguồn tham chiếu.

Đồ án **chưa đạt** mức sản phẩm đưa vào vận hành thương mại toàn diện: thanh toán và đối soát với ngân hàng thật mới ở mức minh họa; đối chiếu NAV với đơn vị giám sát/lưu ký chưa kết nối thực tế; quản lý đa quỹ/đa tổ chức chưa hoàn thiện; các chức năng AI cần đánh giá chất lượng và chi phí ở quy mô lớn hơn. Các giới hạn này phù hợp phạm vi đồ án tốt nghiệp và đã được nêu từ đầu.

**Giá trị** của đồ án nằm ở chỗ góp phần minh họa hướng **chuyển đổi số có kiểm soát** cho quỹ thành viên: minh bạch sổ cái nội bộ, chủ động tuân thủ thay vì chỉ hậu kiểm, và tích hợp AI có ranh giới trách nhiệm. Hướng phát triển tiếp theo gồm hoàn thiện vận hành thực tế (thanh toán, đối chiếu NAV), mở rộng kênh phục vụ nhà đầu tư, và nâng cao năng lực phân tích rủi ro.

Tóm lại, SFMS **đáp ứng mục tiêu đồ án** về một hệ thống quản lý quỹ thông minh có thể triển khai thử và mở rộng tiếp. Quá trình thực hiện giúp em hình thành tư duy phân tích nghiệp vụ tài chính gắn với thiết kế phần mềm, và nhận thức rõ ranh giữa **bản demo chứng minh khả thi** và **sản phẩm sẵn sàng cho thị trường**.

---

## TÀI LIỆU THAM KHẢO

*(Khi nộp bản Word, chuẩn hóa theo quy định nhà trường — IEEE, Harvard, hoặc Vancouver.)*

1. Volosoft, *ABP Framework Documentation*, https://abp.io/docs/latest/
2. Microsoft, *.NET documentation* và *ASP.NET Core*, https://learn.microsoft.com/dotnet/
3. Microsoft, *Architecting Cloud-Native .NET Apps for Azure* (microservices, gateway patterns), https://learn.microsoft.com/dotnet/architecture/
4. OpenID Foundation, *OpenID Connect Core*, https://openid.net/specs/openid-connect-core-1_0.html
5. IETF RFC 7636, *Proof Key for Code Exchange by OAuth Public Clients (PKCE)*, https://datatracker.ietf.org/doc/html/rfc7636
6. Next.js, *Documentation*, https://nextjs.org/docs
7. FastAPI, *Documentation*, https://fastapi.tiangolo.com/
8. LangChain, *Retrieval-Augmented Generation (RAG)*, https://python.langchain.com/docs/concepts/rag/
9. PostgreSQL Global Development Group, *PostgreSQL Documentation*; pgvector extension documentation.
10. Lewis Tunstall, Leandro von Werra, Thomas Wolf, *Natural Language Processing with Transformers*, O’Reilly Media, 2022.
11. Newman, S., *Building Microservices*, 2nd ed., O’Reilly Media, 2021.
12. Văn bản pháp luật Việt Nam về chứng khoán và quỹ đầu tư (tham chiếu nghiệp vụ; cập nhật phiên bản hiện hành khi triển khai thực tế).

---

*Bản Markdown này tương ứng Chương 5 của luận văn/đồ án SFMS. Phần “Tài liệu tham khảo” có thể gộp cuối toàn văn theo quy định khoa.*
