# CHƯƠNG 5: ĐÁNH GIÁ VÀ KẾT LUẬN (EVALUATION & CONCLUSION)

Chương này tổng hợp **kết quả đạt được** so với mục tiêu đã nêu ở Chương 1, phân tích **hạn chế** còn tồn tại trong phạm vi đồ án và định hướng **phát triển tiếp theo**. Nội dung được căn cứ `docs/final_report/std_outline.md`, trạng thái triển khai trong `index.md` / `docs/project_overview.md`, cùng kết quả thiết kế—cài đặt—kiểm thử đã trình bày ở các chương trước.

---

## 5.1 Kết quả đạt được

### 5.1.1 Về mặt kỹ thuật (sản phẩm & kiến trúc)

Đối chiếu với mục tiêu kỹ thuật tại mục **1.2.2** (Chương 1), đồ án đã đạt được các kết quả chủ yếu sau:

| Mục tiêu kỹ thuật (rút gọn) | Kết quả đạt được | Minh chứng / ghi chú |
| :--- | :--- | :--- |
| Kiến trúc microservices + API Gateway | Đã thiết kế và triển khai luồng client → **YARP Gateway** → các dịch vụ .NET/Python | Chương 3 (kiến trúc), `gateway/`; route nhóm `/api/...` trong `index.md` |
| .NET 10 + ABP + Minimal APIs | Các dịch vụ nghiệp vụ tách bạch; Accounting/NAV có logic thực trong `NavCalculatorService` | Chương 4 (trích mã), module `modules/InvestorManagement`, `modules/Accounting` |
| Python FastAPI cho AI | Các dịch vụ AI độc lập; Financial RAG có API upload/query, Celery ingest, pgvector | Chương 3–4, `modules/AIIntelligence/services/` |
| OIDC/OAuth2 + JWT tại gateway | Luồng đăng nhập PKCE (NextAuth) và kiểm token tập trung | `docs/AUTHENTICATION_DATA_FLOW.md`, Chương 3 |
| Frontend Next.js 16 | Ứng dụng web với phân vùng route theo vai trò, tích hợp API qua gateway | `smartfund-frontend/`, Chương 4 |
| Hạ tầng Docker | Postgres, Redis, RabbitMQ phục vụ dev theo script vận hành | `modules/README-RUN-ALL.md` |

Theo bản đồ trạng thái trong `index.md`, các hạng mục sau thuộc nhóm **đã hoàn thành ở mức nền tảng dự án** (engineering baseline): chuyển dần sang microservices, nhóm dịch vụ quản lý nhà đầu tư, gateway, các module AI (sentiment, predictive, forecasting, crawler, ETL), xác thực frontend và website công khai.

**Đánh giá ngắn:** SFMS đạt được mức **“nền tảng tích hợp được”** (có thể chạy đa dịch vụ, có luồng bảo mật, có minh họa NAV và RAG), phù hợp định hướng đồ án kỹ sư: vừa chứng minh kiến trúc, vừa có phần mã có thể kiểm chứng.

### 5.1.2 Về mặt nghiệp vụ và giá trị sử dụng

* **Số hóa quy trình cốt lõi ở mức phát triển/demo:** đăng ký/đăng nhập OIDC, quản lý hồ sơ, eKYC, tra cứu thị trường, đặt lệnh (theo phạm vi triển khai), tính NAV qua `AccountingService`, và các tính năng AI hỗ trợ ra quyết định (sentiment, dự báo, RAG có nguồn).

* **Financial RAG:** đáp ứng nhu cầu **đọc hiểu tài liệu dài** với cơ chế trích dẫn và `disclaimer` trong response (Chương 4). Theo tài liệu dự án, kênh triển khai chính hiện hướng tới **quản trị quỹ**; việc mở rộng đầy đủ cho nhà đầu tư retail thuộc phần sản phẩm hóa tiếp theo.

* **Minh bạch vận hành một phần:** audit logging, compliance (theo mức tích hợp), logging/tracing trên gateway giúp quan sát hệ thống tốt hơn so với monolith không có cổng biên.

### 5.1.3 Về mặt cá nhân (kiến thức & kỹ năng tích lũy)

Qua đồ án, em củng cố và làm chủ các nhóm năng lực sau:

1. **Thiết kế hệ thống phân tán:** phân tách bounded context, database-per-service, định tuyến tập trung, xử lý lỗi thiếu dữ liệu giá khi tính NAV.
2. **Bảo mật ứng dụng web hiện đại:** OAuth2 Authorization Code + PKCE, Bearer JWT, phân quyền route (finance-admin cho RAG).
3. **Tích hợp đa ngăn xếp (polyglot):** .NET (ABP/Minimal), Python (FastAPI, Celery), TypeScript (Next.js, React Query).
4. **AI trong tài chính:** pipeline RAG (chunk–embed–retrieve–generate), nhận thức giới hạn hallucination và yêu cầu grounding.
5. **Kỹ năng công cụ:** Git, Docker Compose, đọc OpenAPI/Swagger, viết tài liệu kỹ thuật và báo cáo có cấu trúc.

---

## 5.2 Hạn chế của đồ án

### 5.2.1 Hạn chế chức năng & phạm vi triển khai

* **Đa khách hàng (multi-tenancy) chưa hoàn chỉnh xuyên suốt:** `index.md` ghi nhận các việc còn lại (entity `IMultiTenant`, middleware tenant cho Python, lan truyền tenant giữa dịch vụ). Điều này giới hạn mô hình SaaS đa AMC trên một cụm triển khai chung.

* **Financial RAG ở trạng thái “nâng cao / production-hardening”:** các hướng như tối ưu chi phí token, quản trị mô hình embedding/LLM theo môi trường, kiểm thử tải lớn, và chính sách lưu trữ tài liệu nhạy cảm vẫn cần tiếp tục — khớp mục *In Progress* trong `index.md` và `project_overview.md`.

* **Tích hợp ngân hàng & thanh toán thực tế:** theo Chương 1, phạm vi đồ án không bao gồm kết nối production tới ngân hàng; các luồng thanh toán mang tính minh họa.

* **Pháp lý & quy trình công bố quỹ:** hệ thống không thay thế quy trình pháp lý của cơ quan quản lý; dữ liệu và báo cáo mang tính nội bộ/kỹ thuật.

### 5.2.2 Hạn chế phi chức năng

* **Hiệu năng & chi phí AI:** latency RAG và chi phí gọi API embedding/LLM phụ thuộc nhà cung cấp và phần cứng; chưa có cam kết SLA cho số lượng người dùng đồng thời lớn.

* **Kiểm thử tự động toàn repo:** một số tầng test (ví dụ Vitest frontend) có thể gặp vướng hạ tầng; cần tách báo cáo “đã chạy được” và “đang blocked” một cách trung thực (tham chiếu `docs/AI/rag/checklist.md`).

* **Quan sát & vận hành (SRE) đầy đủ:** gateway đã có OpenTelemetry/Serilog theo mã nguồn, nhưng dashboard tổng hợp (Grafana/Prometheus), alert on-call, chaos test chưa được triển khai trong phạm vi đồ án.

### 5.2.3 Hạn chế về mặt phương pháp báo cáo

* Các số liệu định lượng (độ chính xác sentiment, p95 latency) cần được **đo trên cùng một môi trường** và ghi rõ cấu hình; tránh khái quát nếu chưa đo.

---

## 5.3 Hướng phát triển trong tương lai

### 5.3.1 Theo roadmap sản phẩm (`project_overview.md` / `index.md`)

* **Hoàn thiện Financial RAG:** tối ưu ingestion, chất lượng trích dẫn, chính sách retention tài liệu, kiểm thử tải; mở rộng use case theo từng vai trò người dùng.

* **Dashboard tuân thủ & giao dịch thời gian thực:** enhanced compliance monitoring, real-time trading analytics — các mục đang *In Progress* / kế hoạch trong tài liệu dự án.

* **Mô hình rủi ro danh mục nâng cao:** advanced portfolio risk modeling.

* **Đa ngôn ngữ (i18n):** hỗ trợ tiếng Anh/tiếng Việt đồng thời trên UI và tài liệu API.

* **Ứng dụng di động (React Native)** và **blockchain** (minh bạch giao dịch) theo mục *Planned* — chỉ nên triển khai sau khi có nghiệp vụ và pháp lý rõ ràng.

### 5.3.2 Theo roadmap kỹ thuật & vận hành

1. **Hoàn thiện multi-tenancy:** thực thi `IMultiTenant`, tenant resolver ở Python, header/context truyền giữa dịch vụ (theo `index.md` §7).
2. **CI/CD:** pipeline build/test/deploy lên môi trường staging; kiểm tra bảo mật dependency (SCA).
3. **Chuẩn hóa quan sát:** dashboard metric, log correlation id, SLO cho các API quan trọng.
4. **Tối ưu dữ liệu:** index bổ sung, materialized view cho báo cáo, cache chiến lược Redis.
5. **Mở rộng kiến thức AI:** đánh giá offline/online RAG (faithfulness, citation accuracy), thử nghiệm reranker, chunking thích ứng.

### 5.3.3 Hướng nghiên cứu học thuật (nếu tiếp tục sau đồ án)

* So sánh kiến trúc **event-driven** vs **orchestration** cho đồng bộ NAV và số dư.
* Ứng dụng **formal verification** nhẹ cho các công thức NAV tới trường hợp biên (số CCQ = 0, thiếu giá).
* Chính sách **giải thích AI (XAI)** cho kết quả sentiment và RAG trong bối cảnh quy định tài chính.

---

## 5.4 Kết luận chung

Đồ án **“Xây dựng Hệ thống Quản lý Quỹ đầu tư thông minh tích hợp Trí tuệ Nhân tạo (SFMS)”** đã hiện thực hóa một **nền tảng quản lý quỹ phân tán** có cổng API thống nhất, các microservice nghiệp vụ .NET, các dịch vụ AI Python, và frontend Next.js—đáp ứng phần lớn mục tiêu sản phẩm và mục tiêu kỹ thuật đã đặt ra ở Chương 1. Các hạn chế chủ yếu tập trung ở **đa tenant toàn phần**, **độ “production-ready” của AI/RAG**, và **tích hợp thanh toán—pháp lý ngoài phạm vi phần mềm**. Hướng phát triển tiếp theo đã được liên kết rõ với roadmap nội bộ của dự án và với các xu hướng Fintech (mobile, minh bạch, đa ngôn ngữ).

Em nhận thấy quá trình thực hiện đồ án không chỉ tạo ra một khối mã nguồn có cấu trúc, mà còn giúp hình thành tư duy **thiết kế theo miền**, **an toàn theo lớp**, và **đánh giá trung thực** giữa khả năng demo và yêu cầu vận hành thực tế—đây là nền tảng quan trọng khi tiếp tục học tập và làm việc trong lĩnh vực công nghệ tài chính.

---

## TÀI LIỆU THAM KHẢO

*(Khi nộp bản Word, chuẩn hóa theo quy định nhà trường — IEEE, Harvard, hoặc Vancouver.)*

1. Volosoft, *ABP Framework Documentation*, https://abp.io/docs/latest/
2. Microsoft, *.NET documentation* và *ASP.NET Core*, https://learn.microsoft.com/dotnet/
3. Microsoft, *Architecting Cloud-Native .NET Apps for Azure* (microservices, gateway patterns), https://learn.microsoft.com/dotnet/architecture/
4. OpenID Foundation, *OpenID Connect Core*, https://openid.net/specs/openid-connect-core-1_0.html
5. Next.js, *Documentation*, https://nextjs.org/docs
6. FastAPI, *Documentation*, https://fastapi.tiangolo.com/
7. LangChain, *Retrieval-Augmented Generation (RAG)*, https://python.langchain.com/docs/concepts/rag/
8. PostgreSQL Global Development Group, *PostgreSQL Documentation*; pgvector extension docs theo bản phát hành sử dụng.
9. Lewis Tunstall, Leandro von Werra, Thomas Wolf, *Natural Language Processing with Transformers*, O’Reilly Media, 2022.
10. Văn bản pháp luật Việt Nam về chứng khoán và quỹ đầu tư (tham chiếu nghiệp vụ; cập nhật theo phiên bản hiện hành khi áp dụng thực tế).

---

*Bản Markdown này có thể chuyển sang Word: các mục 5.1–5.4 tương ứng nội dung chính của Chương 5; phần “Tài liệu tham khảo” có thể đặt ở cuối toàn bộ luận văn theo quy định khoa.*
