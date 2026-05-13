# CHƯƠNG 2: CƠ SỞ LÝ THUYẾT (THEORETICAL BACKGROUND)

Chương này trình bày các kiến thức nền tảng phục vụ phân tích, thiết kế và triển khai **Smart Fund Management System (SFMS)**: (i) bối cảnh nghiệp vụ quản lý quỹ và Fintech; (ii) các công nghệ phát triển chính trên nền tảng web hiện đại; (iii) cơ sở dữ liệu và các dạng lưu trữ; (iv) công nghệ bổ trợ cho vận hành phân tán; (v) các mẫu thiết kế (design patterns) và họa tiết kiến trúc áp dụng trong dự án. Nội dung được căn cứ theo dàn bài chuẩn (`docs/final_report/std_outline.md`) và tài liệu kỹ thuật nội bộ (`docs/project_overview.md`, `index.md`).

---

## 2.1 Tổng quan về lĩnh vực

### 2.1.1 Quỹ đầu tư và vai trò của phần mềm quản lý quỹ

**Quỹ đầu tư** là hình thức huy động vốn từ nhiều nhà đầu tư để đầu tư vào danh mục tài sản theo chiến lược đã công bố, dưới sự quản lý của tổ chức quản lý quỹ. Trong vận hành thực tế, phần mềm đóng vai trò “xương sống” cho các hoạt động:

- **Ghi nhận quyền sở hữu** của nhà đầu tư thông qua **Chứng chỉ quỹ (CCQ / Fund Certificate)** và theo dõi số dư theo thời gian;
- **Thực thi quy trình tuân thủ** (KYC/eKYC, phân quyền, lưu vết thao tác) nhằm giảm rủi ro pháp lý và vận hành;
- **Hỗ trợ định giá và kế toán quỹ**, trong đó **Giá trị tài sản ròng (NAV / Net Asset Value)** là chỉ số trung tâm để xác định giá giao dịch CCQ theo nguyên tắc kế toán quỹ;
- **Cung cấp dữ liệu thị trường và công cụ phân tích** phục vụ minh bạch thông tin và hỗ trợ ra quyết định.

Một cách tổng quát, NAV được hiểu là bản đo lường giá trị thuần của quỹ tại thời điểm xác định, phụ thuộc vào định giá tài sản, nợ phải trả và số lượng chứng chỉ lưu hành. Việc tính NAV thường lặp theo chu kỳ (ví dụ hằng ngày) và đòi hỏi tính **đúng – đủ – có thể kiểm chứng** khi đối chiếu kiểm toán.

### 2.1.2 Fintech và tích hợp AI trong chuỗi giá trị quản lý quỹ

**Fintech** (Financial Technology) là lĩnh vực ứng dụng công nghệ để cải thiện hoạt động tài chính: từ kênh phân phối (web/mobile), tự động hóa quy trình, đến phân tích dữ liệu lớn. Trong bối cảnh SFMS, AI không thay thế hoàn toàn con người trong quyết định đầu tư, mà đóng vai trò **hỗ trợ** (decision support) theo các hướng tiêu biểu:

- **NLP / phân loại văn bản tài chính**: tóm tắt/đo lường tâm lý thị trường từ tin tức;
- **Dự báo và phát hiện bất thường** trên chuỗi thời gian (dòng tiền, thanh khoản, biến động giá) ở mức minh họa/MVP;
- **RAG**: trả lời câu hỏi dựa trên **tài liệu nguồn** (ví dụ báo cáo PDF) để giảm nguy cơ “bịa” thông tin so với chỉ dùng LLM đơn thuần.

Điểm then chốt là AI trong hệ thống lõi cần đi cùng **kiểm soát truy cập**, **phân tách phạm vi dữ liệu** (theo quỹ/tenant khi hệ thống hoàn thiện đa khách hàng) và **khả năng vận hành** (logging, tracing, giới hạn tốc độ gọi API).

### 2.1.3 Phân tích nhóm nghiệp vụ SFMS (khung lý thuyết áp dụng cho các chương sau)

Để liên hệ “lý thuyết – thiết kế – cài đặt”, SFMS được quan niệm theo các nhóm nghiệp vụ sau (thống nhất với `project_overview.md` và `index.md`):

| Nhóm nghiệp vụ | Nội dung cốt lõi |
| :--- | :--- |
| **Investor Management** | Định danh, hồ sơ, eKYC, tuân thủ, kiểm toán, số dư, thanh toán/thông báo |
| **Market & Trading** | Dữ liệu thị trường, đặt lệnh, tích hợp nguồn dữ liệu (ví dụ thị trường Việt Nam) |
| **Accounting / NAV** | Kế toán quỹ, định giá, tính NAV |
| **AI Intelligence** | Sentiment, predictive analytics, price forecasting, RAG, crawler, ETL |
| **Presentation** | Ứng dụng web Next.js, xác thực OIDC/OAuth2 |

---

## 2.2 Công nghệ phát triển chính

### 2.2.1 Ngôn ngữ lập trình và nền tảng runtime

* **C# trên .NET 10**: phù hợp cho các dịch vụ nghiệp vụ đòi hỏi hiệu năng, kiểu mạnh (strong typing), hệ sinh thái ASP.NET Core phong phú và khả năng triển khai đồng nhất trên Windows/Linux container.

* **TypeScript / JavaScript (phía frontend)**: TypeScript giúp giảm lỗi runtime nhờ kiểm tra tĩnh, phù hợp ứng dụng dashboard có nhiều luồng dữ liệu bất đồng bộ.

* **Python 3.11+ (phía AI services)**: được lựa chọn nhờ hệ sinh thái học máy/NLP (PyTorch, Transformers, LangChain…) và khả năng triển khai API nhanh bằng FastAPI.

### 2.2.2 Backend lõi: ASP.NET Core, ABP Framework và Minimal APIs

**ASP.NET Core** là framework web đa nền tảng của Microsoft, cung cấp pipeline HTTP, dependency injection, middleware (xác thực, logging, exception handling) và tích hợp OpenAPI.

**ABP Framework** là framework ứng dụng hướng miền trên ASP.NET Core, hỗ trợ các khối kiến trúc:

- **Modularization**: tổ chức theo module bounded context;
- **DDD building blocks**: thực thể (entity), aggregate, repository, domain service, application service;
- **Cross-cutting**: audit logging, permission, background jobs (tùy cấu hình), đa tenant (multi-tenancy) theo hướng sản phẩm ABP.

Trong SFMS, các microservice “nặng miền” (ví dụ Identity, Investor Profile, eKYC, Compliance, Audit, Accounting…) phù hợp với mô hình ABP + EF Core.

**Minimal APIs** là phong cách khai báo endpoint gọn trên ASP.NET Core, thuận lợi cho các dịch vụ **CRUD/read-heavy** hoặc **proxy nhẹ** tới nguồn dữ liệu thị trường. Trong kiến trúc SFMS, nhóm dịch vụ Minimal API thường gồm các bài toán như **Market Data**, **Trading**, **Fund Balance**, **Payment**, **Notification** (theo bản đồ module trong `index.md`).

### 2.2.3 AI services: FastAPI và hệ sinh thái ML/NLP

**FastAPI** là framework web hiện đại của Python, tận dụng type hints và Pydantic để:

- Tự sinh **OpenAPI/Swagger** phục vụ kiểm thử và tích hợp;
- Hỗ trợ **async I/O** cho các thao tác I/O-bound (gọi API embedding/LLM, đọc file, truy vấn DB bất đồng bộ).

Các thành phần AI điển hình trong SFMS:

- **Transformers + PyTorch**: phục vụ mô hình phân loại văn bản (ví dụ FinBERT cho sentiment tài chính);
- **LangChain (và tích hợp vector store)**: orchestration cho pipeline RAG (tách chunk, embedding, retrieval, generation);
- **Celery + Redis** (ở các dịch vụ cần xử lý nền): hàng đợi tác vụ cho ingestion PDF, job phân tích batch, v.v.

### 2.2.4 Frontend: Next.js 16, React 19 và lớp UI

**Next.js (App Router)** cung cấp mô hình định tuyến theo thư mục, hỗ trợ Server Components/Client Components, tối ưu trải nghiệm tải trang và tổ chức layout cho ứng dụng lớn (public site, investor area, admin portal).

**React 19** là nền tảng UI khai báo, phù hợp component hóa dashboard.

**Tailwind CSS** và **Radix UI** (theo `project_overview.md`) phục vụ xây dựng giao diện nhất quán, đạt chuẩn UI/UX cho ứng dụng tài chính (spacing, typography, accessibility primitives).

**TanStack Query (React Query)** (theo `index.md`) phục vụ quản lý **server state** (cache, refetch, trạng thái loading/error) khi gọi API qua gateway.

**NextAuth.js** hỗ trợ tích hợp **OAuth2/OIDC** với Identity Service, quản lý phiên và token ở lớp ứng dụng web.

---

## 2.3 Cơ sở dữ liệu và lưu trữ

### 2.3.1 PostgreSQL và tính chất ACID trong nghiệp vụ tài chính

**PostgreSQL** là hệ quản trị cơ sở dữ liệu quan hệ mã nguồn mở, hỗ trợ **ACID** (Atomicity, Consistency, Isolation, Durability). Đối với SFMS, ACID quan trọng ở các giao dịch “ghi nhận trạng thái” như số dư, lệnh, bút toán kế toán, trạng thái eKYC: cần đảm bảo giao dịch hoặc thành công hoàn toàn hoặc rollback nhất quán.

Theo định hướng kiến trúc microservices, SFMS áp dụng tinh thần **tách cơ sở dữ liệu theo dịch vụ** (database-per-service) để giảm coupling và cho phép đội/nhóm phát triển độc lập.

### 2.3.2 ORM và truy cập dữ liệu: Entity Framework Core

Đối với các dịch vụ .NET theo ABP, **Entity Framework Core (EF Core)** đóng vai trò ORM:

- Ánh xạ **mô hình miền** sang schema quan hệ;
- Hỗ trợ migration theo phiên bản;
- Tích hợp với unit of work/repository pattern của ABP.

Lợi ích lý thuyết: giảm SQL thủ công, tăng tốc phát triển; rủi ro cần lưu ý: tối ưu truy vấn (N+1 queries), chỉ mục (indexing), và chiến lược transaction boundary theo aggregate.

### 2.3.3 Dữ liệu phi cấu trúc và bán cấu trúc: JSON, tài liệu, log

- **JSON** được dùng rộng rãi trong payload REST/OpenAPI và cấu hình gateway; phù hợp tích hợp đa dịch vụ.
- **Tài liệu PDF** (báo cáo quỹ) là dữ liệu phi cấu trúc, cần pipeline trích xuất văn bản/chunking trước khi đưa vào embedding.
- **Log/trace** (ví dụ Serilog/OpenTelemetry ở gateway) là dữ liệu vận hành, phục vụ quan sát hệ thống.

### 2.3.4 Vector database trong PostgreSQL: pgvector và RAG

**pgvector** là extension cho phép lưu **embedding** (vector số thực) và thực hiện truy vấn gần đúng theo khoảng cách (ví dụ cosine/L2 tùy cấu hình). Trong lý thuyết RAG:

1. Văn bản được chia **chunk**;
2. Mỗi chunk được mã hóa thành vector bởi mô hình embedding;
3. Truy vấn người dùng được embedding và **retrieval** chọn top-k chunk gần nhất;
4. LLM sinh câu trả lời dựa trên ngữ cảnh đã truy xuất (**grounding**), kèm trích dẫn nguồn nếu thiết kế yêu cầu.

pgvector giúp SFMS **không bắt buộc** một hệ vector riêng biệt ở giai đoạn triển khai ban đầu, nhưng vẫn đạt được vector search trong cùng hạ tầng PostgreSQL.

### 2.3.5 Redis: cache, session và hàng đợi tác vụ

**Redis** là kho lưu trữ key-value in-memory, phổ biến cho:

- **Cache** dữ liệu đọc nhiều (ví dụ snapshot giá thị trường);
- **Session / token store** (tùy kiến trúc triển khai);
- **Broker/result backend** cho Celery trong các dịch vụ AI cần worker.

Redis không thay thế PostgreSQL cho dữ liệu giao dịch “nguồn sự thật” (source of truth), mà đóng vai trò **tăng tốc** và **giảm áp lực** lên DB.

---

## 2.4 Các công nghệ bổ trợ

### 2.4.1 API Gateway với YARP và các chính sách lớp biên

Theo triển khai thực tế của SFMS (`gateway/ApiGateway.csproj`), gateway sử dụng **YARP (Yet Another Reverse Proxy)** để định tuyến request tới các microservice nội bộ. Vai trò lý thuyết của gateway gồm:

- **Reverse proxy / routing**: ẩn topology dịch vụ phía sau một endpoint thống nhất;
- **Centralized cross-cutting**: JWT bearer authentication, CORS, rate limiting;
- **Resilience patterns** (theo mô tả kiến trúc dự án): circuit breaker, giới hạn lỗi lan truyền;
- **Observability**: OpenTelemetry instrumentation cho ASP.NET Core; logging với Serilog.

Các gói tham chiếu trong gateway (tiêu biểu): `Yarp.ReverseProxy`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `AspNetCoreRateLimit`, OpenTelemetry exporter/hosting/instrumentation, Serilog sinks.

### 2.4.2 Xác thực tập trung: OAuth2 / OpenID Connect (OIDC)

SFMS áp dụng mô hình client (Next.js) lấy token từ **Identity Provider** và gọi API qua gateway. Lý thuyết OIDC/OAuth2 gồm:

- **Authorization Code Flow** (kết hợp PKCE trên public client là best practice cho SPA/server apps tùy cấu hình);
- **Access token** mang quyền truy cập tài nguyên;
- **Refresh token** (nếu bật) để gia hạn phiên;
- **Scopes/roles** để phân quyền theo nghiệp vụ (ví dụ finance-admin cho các route AI).

### 2.4.3 RabbitMQ và kiến trúc hướng sự kiện

**RabbitMQ** là message broker AMQP, phục vụ giao tiếp **bất đồng bộ** giữa dịch vụ theo mô hình publish/subscribe hoặc work queue. Lợi ích lý thuyết:

- Giảm coupling thời gian thực (caller không phải chờ toàn bộ chuỗi xử lý);
- Tăng khả năng chịu tải bằng consumer scale-out;
- Phù hợp các sự kiện nghiệp vụ dài (ETL, crawl, phân tích batch).

Chi phí cần nhận thức: đảm bảo **idempotency**, xử lý trùng message, quan sát dead-letter queue, và chiến lược versioning schema sự kiện.

### 2.4.4 Container hóa: Docker và Docker Compose

**Docker** chuẩn hóa môi trường chạy (dependencies, port, volume), giúp tái lập triển khai giữa máy dev và CI. **Docker Compose** phù hợp khởi chạy tập container phụ trợ (PostgreSQL, Redis, RabbitMQ) theo tài liệu vận hành của dự án.

### 2.4.5 OpenAPI (Swagger) và hợp đồng API

**OpenAPI** là đặc tả mô tả REST API, hỗ trợ sinh tài liệu và client stub. Trong SFMS, Swagger tại gateway giúp đội phát triển xác minh route và schema nhanh trong môi trường phát triển.

### 2.4.6 Quản lý mã nguồn và chất lượng kỹ thuật

Theo định hướng đào tạo kỹ sư trong `std_outline.md`, SFMS áp dụng **Git** để quản lý phiên bản, review thay đổi, và (tùy pipeline) kiểm tra **lint/type-check/test** ở mức phù hợp phạm vi đồ án.

---

## 2.5 Các mẫu thiết kế (Design Patterns) và họa tiết kiến trúc

Phần này không nhằm liệt kê mọi pattern trong mã nguồn, mà tập trung các họa tiết **có giá trị báo cáo kỹ sư** (đúng tinh thần gợi ý trong `std_outline.md`: sequence, tối ưu, công cụ hiện đại).

### 2.5.1 Domain-Driven Design (DDD) và lớp ứng dụng ABP

**DDD** khuyến nghị đặt **miền nghiệp vụ** làm trung tâm thiết kế. Các khối lý thuyết thường dùng:

- **Entity / Aggregate Root**: đảm bảo biến đổi trạng thái theo invariant nghiệp vụ;
- **Repository**: trừu tượng hóa truy cập persistence;
- **Application Service**: điều phối use case, transaction boundary;
- **Domain Service**: logic không gắn gọn vào một entity.

Trong SFMS, các microservice ABP thể hiện DDD rõ hơn so với Minimal API “mỏng”.

### 2.5.2 Database per service và bounded context

**Database per service** giảm “chia sẻ DB trực tiếp” — nguyên nhân phổ biến của coupling khó gỡ. Thay vào đó, đồng bộ dữ liệu qua:

- API đồng bộ (ưu tiên cho query cross-service đơn giản);
- Sự kiện/message (ưu tiên cho propagation dài hạn).

### 2.5.3 API Gateway pattern và “single entry point”

**API Gateway** tập trung các policy biên (auth, rate limit, routing). Đây là biến thể của **Facade** ở lớp hệ thống: client chỉ biết gateway, không cần biết địa chỉ từng microservice.

### 2.5.4 Strategy / Provider pattern trong AI (điển hình RAG/LLM)

Trong các hệ AI tích hợp nhiều nhà cung cấp, pattern **Strategy** (hoặc **Provider**) cho phép chọn:

- Nhà cung cấp **LLM** (self-hosted OpenAI-compatible vs managed API);
- Nhà cung cấp **embedding** (hosted embedding model).

Lợi ích: cô lập phụ thuộc vendor, dễ thử nghiệm và đổi cấu hình theo môi trường (dev/staging) mà không lan tràn điều kiện `if` trong toàn bộ mã nguồn.

### 2.5.5 Resilience: rate limiting, circuit breaker, timeout

Ở lớp gateway và/hoặc client HTTP nội bộ, các họa tiết **rate limiting**, **circuit breaker**, **retry có kiểm soát** giúp:

- Bảo vệ dịch vụ hạ nguồn khỏi burst traffic;
- Tránh “retry storm” làm sập hệ thống;
- Cải thiện trải nghiệm người dùng bằng lỗi có cấu trúc (503/429) thay vì treo request.

### 2.5.6 Background processing: worker pool / message consumer

Với tác vụ dài (ingestion PDF, crawl tin, batch sentiment), mô hình **queue + worker** (Celery/Rabbit hoặc consumer .NET tùy dịch vụ) giúp tách **đường đi của request đồng bộ** khỏi **đường đi xử lý nền**, đúng nguyên tắc scale theo loại tải.

### 2.5.7 CQRS nhẹ (read model tối ưu) — ở mức khái niệm

**CQRS** (Command Query Responsibility Segregation) tách mô hình ghi và đọc. SFMS có thể áp dụng “CQRS nhẹ” ở một số bài toán:

- **Command**: ghi nhận lệnh, cập nhật trạng thái eKYC;
- **Query**: dashboard đọc nhiều, có cache Redis hoặc projection đơn giản.

Đồ án không nhất thiết triển khai CQRS đầy đủ event sourcing, nhưng việc nhận thức phân tách đọc/ghi giúp thiết kế API và chỉ mục DB hợp lý.

---

## 2.6 Kết chương

Chương 2 đã củng cố nền tảng lý thuyết cho SFMS: nghiệp vụ quỹ và Fintech (mục 2.1), công nghệ phát triển chính trên .NET/Python/Next.js (2.2), lưu trữ quan hệ + vector + cache (2.3), công nghệ bổ trợ vận hành phân tán và quan sát được (2.4), cùng các họa tiết thiết kế DDD/microservices/gateway/AI provider (2.5). Chương 3 sẽ sử dụng nền tảng này để phân tích yêu cầu, đặc tả use case và thiết kế kiến trúc – luồng xử lý chi tiết của hệ thống.
