# CHƯƠNG 2: CƠ SỞ LÝ THUYẾT (THEORETICAL BACKGROUND)

Chương này trình bày các kiến thức nền tảng phục vụ phân tích, thiết kế và triển khai **Smart Fund Management System (SFMS)** — nền tảng web quản lý quỹ đầu tư tích hợp trí tuệ nhân tạo. Nội dung được tổ chức theo năm mục: (i) bối cảnh nghiệp vụ quản lý quỹ và Fintech; (ii) công nghệ phát triển chính trên nền tảng web hiện đại; (iii) cơ sở dữ liệu và các dạng lưu trữ; (iv) công nghệ bổ trợ cho vận hành phân tán; (v) các mẫu thiết kế và họa tiết kiến trúc áp dụng trong dự án. Mỗi mục vừa giải thích khái niệm lý thuyết, vừa gắn trực tiếp với lựa chọn kỹ thuật và phạm vi triển khai của SFMS.

---

## 2.1 Tổng quan về lĩnh vực

### 2.1.1 Quỹ đầu tư và vai trò của phần mềm quản lý quỹ

**Quỹ đầu tư** là hình thức huy động vốn từ nhiều nhà đầu tư để đầu tư vào danh mục tài sản theo chiến lược đã công bố, dưới sự quản lý của tổ chức quản lý quỹ (công ty quản lý quỹ — CMF). Trong vận hành thực tế tại thị trường Việt Nam và quốc tế, phần mềm quản lý quỹ đóng vai trò “xương sống” cho các hoạt động sau:

- **Ghi nhận quyền sở hữu** của nhà đầu tư thông qua **Chứng chỉ quỹ (CCQ / Fund Certificate)** và theo dõi số dư, lịch sử mua/bán theo thời gian;
- **Thực thi quy trình tuân thủ** (KYC/eKYC, sàng lọc AML/PEP, phân quyền, lưu vết thao tác bất biến) nhằm giảm rủi ro pháp lý và vận hành;
- **Hỗ trợ định giá và kế toán quỹ**, trong đó **Giá trị tài sản ròng (NAV / Net Asset Value)** là chỉ số trung tâm để xác định giá giao dịch CCQ theo nguyên tắc kế toán quỹ;
- **Cung cấp dữ liệu thị trường và công cụ phân tích** phục vụ minh bạch thông tin, giám sát danh mục và hỗ trợ ra quyết định của đội vận hành quỹ.

**Công thức NAV cơ bản.** Tại một thời điểm định giá \(t\), NAV của quỹ thường được xác định theo quan hệ:

\[
\text{NAV}_{\text{quỹ}}(t) = \sum_{i} V_i(t) - \text{Nợ phải trả}(t)
\]

trong đó \(V_i(t)\) là giá trị thị trường của từng tài sản trong danh mục (cổ phiếu, trái phiếu, tiền mặt, v.v.) sau khi áp dụng giá đóng cửa hoặc giá tham chiếu theo quy chế quỹ. **NAV trên một CCQ** (NAV/CCQ) bằng NAV quỹ chia cho **số lượng CCQ đang lưu hành** tại cùng thời điểm. Việc tính NAV thường lặp theo chu kỳ (ví dụ cuối phiên giao dịch hằng ngày) và đòi hỏi tính **đúng – đủ – có thể kiểm chứng** khi đối chiếu kiểm toán: mỗi thành phần định giá phải truy vết được nguồn giá (thị trường, nhà cung cấp dữ liệu) và vị thế danh mục (sổ lệnh, số dư chứng khoán).

Trong SFMS, module **Accounting** chịu trách nhiệm tổng hợp dữ liệu từ dịch vụ **Trading** (vị thế, lệnh) và **Market Data** (giá, bar cuối ngày) để thực hiện tính NAV; worker nền có thể kích hoạt theo lịch (mặc định 17:00) hoặc theo yêu cầu quản trị viên qua API và giao diện admin.

### 2.1.2 Fintech và tích hợp AI trong chuỗi giá trị quản lý quỹ

**Fintech** (Financial Technology) là lĩnh vực ứng dụng công nghệ để cải thiện hoạt động tài chính: từ kênh phân phối (web/mobile), tự động hóa quy trình (onboarding, thanh toán), đến phân tích dữ liệu lớn và hỗ trợ quyết định. Trong bối cảnh SFMS, AI không thay thế hoàn toàn con người trong quyết định đầu tư, mà đóng vai trò **hỗ trợ quyết định** (decision support) theo các hướng sau, tương ứng sáu dịch vụ trong module AI Intelligence:

| Khả năng | Vai trò lý thuyết | Giá trị vận hành trong SFMS |
| :--- | :--- | :--- |
| **Phân tích sentiment** | NLP phân loại thái độ tin tức tài chính (ví dụ FinBERT) | Dashboard admin theo dõi “tâm lý thị trường” theo mã/ticker |
| **Dự báo dòng tiền** | Dự báo chuỗi thời gian trên lịch sử subscription/redemption | Cảnh báo thanh khoản, hỗ trợ lập kế hoạch dòng tiền quỹ |
| **Dự báo giá** | Mô hình ensemble (LSTM, Transformer, Prophet, …) | Kịch bản biến động giá tài sản phục vụ phân tích rủi ro |
| **RAG tài chính** | Retrieval-Augmented Generation: trả lời dựa trên tài liệu nguồn | Hỏi–đáp trên báo cáo PDF quỹ kèm trích dẫn, giảm “ảo giác” LLM |
| **Thu thập tin** | Crawler nguồn báo chí tài chính | Cấp dữ liệu đầu vào cho sentiment và pipeline ML |
| **ETL** | Trích xuất–biến đổi–nạp đặc trưng (feature) | Chuẩn bị dữ liệu cho huấn luyện và suy luận downstream |

Điểm then chốt khi tích hợp AI vào hệ thống lõi tài chính là AI phải đi cùng **kiểm soát truy cập** (JWT, policy `finance-admin` trên một số route), **phân tách phạm vi dữ liệu** (theo quỹ/tenant khi hoàn thiện đa khách hàng), **khả năng quan sát** (logging, OpenTelemetry) và **giới hạn tốc độ** (rate limiting tại gateway) để tránh lạm dụng tài nguyên tính toán.

### 2.1.3 Phân tích nhóm nghiệp vụ SFMS

Để liên hệ “lý thuyết – thiết kế – cài đặt” trong các chương sau, SFMS được quan niệm theo các **nhóm nghiệp vụ** (bounded context) và một lớp trình bày thống nhất, như sơ đồ tổng quan sau:

```mermaid
flowchart TB
    subgraph users [Người dùng]
        INV[Nhà đầu tư]
        STAFF[Nhân viên quỹ / Admin]
    end

    subgraph presentation [Lớp trình bày]
        FE[Ứng dụng web Next.js<br/>Cổng nhà đầu tư + Console quản trị]
    end

    subgraph edge [Lớp biên]
        GW[API Gateway YARP<br/>Xác thực JWT, định tuyến, rate limit]
    end

    subgraph domains [Miền nghiệp vụ — 18 dịch vụ backend]
        IM[Investor Management<br/>11 dịch vụ .NET]
        AI[AI Intelligence<br/>5 FastAPI + 1 ETL .NET]
        ACC[Accounting<br/>1 dịch vụ ABP]
    end

    subgraph infra [Hạ tầng dùng chung]
        PG[(PostgreSQL + pgvector)]
        RD[(Redis)]
        MQ[(RabbitMQ)]
    end

    INV --> FE
    STAFF --> FE
    FE --> GW
    GW --> IM
    GW --> AI
    GW --> ACC
    IM --> PG
    AI --> PG
    ACC --> PG
    IM --> RD
    IM -.->|sự kiện tích hợp| MQ
    AI -.-> MQ
```

| Nhóm nghiệp vụ | Nội dung cốt lõi | Dịch vụ tiêu biểu trong SFMS |
| :--- | :--- | :--- |
| **Investor Management** | Vòng đời nhà đầu tư: định danh OIDC, hồ sơ, eKYC, tuân thủ AML/PEP, kiểm toán, ví/số dư CCQ, thanh toán (PayOS), thông báo đa kênh | Identity, InvestorProfile, Ekyc, Compliance, Audit, FundBalance, Payment, Notification |
| **Market & Trading** | Báo giá, bar cuối ngày, benchmark; đặt lệnh, tái cân bằng danh mục, thanh lý lot thuế; dữ liệu thị trường Việt Nam | MarketData, Trading, VnStock |
| **Accounting / NAV** | Thực thể quỹ/lớp CCQ, đồng bộ vị thế, tính NAV tự động và tra cứu | AccountingService |
| **AI Intelligence** | Sentiment, RAG, dự báo dòng tiền/giá, crawler, ETL | Sáu microservice Python/.NET chuyên biệt |
| **Presentation** | Một codebase frontend với route theo vai trò: công khai, xác thực, nhà đầu tư, admin | `smartfund-frontend` (Next.js 16) |

Kiến trúc này phản ánh xu hướng **microservices**: mỗi miền có thể phát triển, triển khai và mở rộng độc lập, giao tiếp qua HTTP đồng bộ (qua gateway) và message bất đồng bộ (RabbitMQ) khi cần lan truyền sự kiện (đăng ký, thanh toán, cảnh báo thị trường, thay đổi sentiment, v.v.).

---

## 2.2 Công nghệ phát triển chính

### 2.2.1 Ngôn ngữ lập trình và nền tảng runtime

SFMS sử dụng **đa ngôn ngữ** theo đặc thù từng lớp hệ thống:

| Ngôn ngữ / runtime | Vai trò trong SFMS | Lý do lựa chọn |
| :--- | :--- | :--- |
| **C# trên .NET 10** | 12 dịch vụ backend (ABP + Minimal API + gateway) | Hiệu năng, kiểu mạnh, hệ sinh thái ASP.NET Core, triển khai container đồng nhất |
| **TypeScript** | Toàn bộ frontend | Kiểm tra tĩnh, tooling mạnh, phù hợp dashboard nhiều luồng bất đồng bộ |
| **Python 3.11+** | Năm dịch vụ AI (FastAPI) | Hệ sinh thái ML/NLP (PyTorch, Transformers, LangChain, scikit-learn) |

Việc tách runtime không làm mất tính thống nhất ở **lớp biên**: mọi client (trình duyệt) chỉ gọi một **API Gateway**; hợp đồng REST/OpenAPI và JWT giúp các đội phát triển .NET và Python phối hợp mà không expose trực tiếp topology nội bộ.

### 2.2.2 Backend lõi: ASP.NET Core, ABP Framework và Minimal APIs

**ASP.NET Core** là framework web đa nền tảng của Microsoft, cung cấp pipeline HTTP, dependency injection, middleware (xác thực, logging, xử lý ngoại lệ) và tích hợp OpenAPI/Swagger.

**ABP Framework** (phiên bản 10 trong dự án) là framework ứng dụng hướng miền trên ASP.NET Core, hỗ trợ:

- **Modularization** theo bounded context;
- **DDD building blocks**: Entity, Aggregate Root, Repository, Domain Service, Application Service;
- **Cross-cutting**: audit logging, permission, background worker, multi-tenancy (đang mở rộng dần trên toàn nền tảng).

Trong SFMS, các microservice “nặng miền” và yêu cầu quản trị danh tính–quyền hạn chuẩn sản phẩm dùng **ABP + Entity Framework Core**: **Identity** (OpenIddict/OIDC), **InvestorProfile**, **Ekyc**, **Compliance**, **Audit**, **Accounting**. Các dịch vụ này phù hợp khi cần entity phức tạp, migration có kiểm soát và tích hợp sẵn audit/permission.

**Minimal APIs** là phong cách khai báo endpoint gọn trên ASP.NET Core, thuận lợi cho dịch vụ **đọc nhiều / CRUD tập trung / tích hợp nguồn ngoài**. SFMS áp dụng cho:

| Dịch vụ | Phong cách | Trách nhiệm chính |
| :--- | :--- | :--- |
| **FundBalanceService** | Minimal API | Số dư, chứng chỉ, luồng quỹ phía admin, API đọc NAV |
| **PaymentService** | Minimal API | Nạp/rút qua cổng thanh toán (PayOS, Stripe), xử lý saga/idempotency |
| **NotificationService** | Minimal API | Email/SMS/push; consumer sự kiện cảnh báo thị trường |
| **MarketDataService** | Minimal API | Báo giá, EOD, benchmark, metric realtime |
| **TradingService** | Minimal API | Lệnh, venue, tái cân bằng, định giá danh mục, thanh lý |
| **VnStockService** | Minimal API | Adapter dữ liệu chứng khoán Việt Nam (tích hợp thư viện vnstock) |

Một số dịch vụ Minimal API có thể dùng **Dapper** hoặc truy vấn tối ưu trực tiếp khi cần hiệu năng đọc cao, trong khi nhánh ABP ưu tiên EF Core và repository abstraction.

### 2.2.3 AI services: FastAPI và hệ sinh thái ML/NLP

**FastAPI** tận dụng type hints và Pydantic để:

- Tự sinh **OpenAPI/Swagger** phục vụ kiểm thử và tích hợp qua gateway;
- Hỗ trợ **async I/O** cho thao tác I/O-bound (embedding, gọi LLM, truy vấn vector).

Các thành phần điển hình:

- **Transformers + PyTorch**: mô hình phân loại văn bản (FinBERT cho sentiment tài chính);
- **LangChain** (và vector store): orchestration pipeline RAG — chunking, embedding, retrieval, generation có grounding;
- **Celery + Redis** (ở dịch vụ sentiment và các job nền): hàng đợi tác vụ cho phân tích batch, ingestion PDF không chặn request HTTP.

Dịch vụ **ETLPipelineService** (.NET) bổ sung cho pipeline đặc trưng cần tích hợp chặt với hạ tầng .NET hoặc MassTransit, tạo thành “cầu nối” giữa dữ liệu thô và kho feature phục vụ huấn luyện/suy luận.

### 2.2.4 Frontend: Next.js 16, React 19 và lớp UI

SFMS dùng **một ứng dụng web duy nhất** (`smartfund-frontend`), không tách thành nhiều micro-frontend deploy riêng; phân quyền thể hiện qua **nhóm route** (route groups) của App Router:

| Nhóm route | Đối tượng | Ví dụ chức năng |
| :--- | :--- | :--- |
| `(public)` / `[locale]` | Khách truy cập | Trang giới thiệu, đa ngôn ngữ (next-intl) |
| `(auth)` | Người dùng chưa đăng nhập | Đăng nhập, đăng ký qua OIDC |
| `(protected)` | Nhà đầu tư | Dashboard, eKYC, nạp tiền, chứng chỉ, sentiment |
| `(admin)/admin` | Vận hành quỹ | Quỹ, lệnh, kế toán, rủi ro, AI, kiểm toán, ví, thanh lý |

**Next.js 16 (App Router)** cung cấp định tuyến theo thư mục, Server/Client Components, tối ưu tải và layout lồng nhau cho portal lớn.

**React 19** là nền tảng UI khai báo, component hóa dashboard và form.

**Ant Design 5** cung cấp bộ component enterprise (bảng, form, modal, notification) phù hợp console quản trị tài chính; kết hợp **Tailwind CSS 4** cho utility styling và **Lucide** cho icon bổ sung.

**TanStack Query** quản lý **server state** (cache, refetch, stale time, trạng thái loading/error) khi gọi API qua biến môi trường `NEXT_PUBLIC_API_URL` (gateway). **React Hook Form + Zod** validate form phía client; **Recharts** vẽ biểu đồ phân tích trên admin.

**NextAuth.js** tích hợp **OAuth2/OIDC** với Identity Service (OpenIddict trên ABP): quản lý phiên trình duyệt, chuyển access token kèm request API; authority có thể trỏ trực tiếp Identity hoặc qua gateway (`/connect/*`).

---

## 2.3 Cơ sở dữ liệu và lưu trữ

### 2.3.1 PostgreSQL và tính chất ACID trong nghiệp vụ tài chính

**PostgreSQL** là hệ quản trị CSDL quan hệ mã nguồn mở, hỗ trợ **ACID**:

- **Atomicity**: giao dịch “tất cả hoặc không” — quan trọng khi ghi số dư, trạng thái thanh toán, bút toán NAV;
- **Consistency**: ràng buộc khóa ngoại, unique, check đảm bảo invariant nghiệp vụ;
- **Isolation**: mức cô lập transaction tránh đọc bẩn khi nhiều worker cập nhật song song;
- **Durability**: commit bền vững sau sự cố.

SFMS áp dụng tinh thần **database-per-service**: mỗi microservice sở hữu schema/database riêng trên cùng cluster PostgreSQL (image `pgvector/pgvector` trong môi trường Docker), tránh coupling qua JOIN liên dịch vụ. Ngoại lệ có chủ đích: **Accounting** có thể đọc read-only connection tới database Trading/MarketData khi cần đồng bộ vị thế và giá — đây là trade-off giữa **tách biệt nghiêm ngặt** và **độ trễ đồng bộ** cho batch NAV.

### 2.3.2 ORM và truy cập dữ liệu: Entity Framework Core và Dapper

**Entity Framework Core** trên nhánh ABP:

- Ánh xạ mô hình miền sang schema quan hệ;
- Migration theo phiên bản, tích hợp Unit of Work/Repository của ABP;
- Phù hợp entity có quan hệ phức tạp (người dùng, quyền, hồ sơ eKYC, bút toán kế toán).

**Dapper** (hoặc SQL tối ưu) trên một số Minimal API khi cần truy vấn đọc hiệu năng cao, projection phẳng cho dashboard.

Rủi ro cần lưu ý khi dùng ORM: truy vấn N+1, thiếu chỉ mục, ranh giới transaction quá rộng — ảnh hưởng trực tiếp tới thời gian batch NAV và API đọc số dư.

### 2.3.3 Dữ liệu phi cấu trúc và bán cấu trúc

- **JSON** trong payload REST, cấu hình gateway (YARP clusters/routes), và metadata sự kiện message;
- **PDF báo cáo quỹ**: phi cấu trúc, cần pipeline trích xuất văn bản (OCR/text layer), chunking, embedding trước khi RAG;
- **Log và trace**: Serilog trên gateway, OpenTelemetry — dữ liệu vận hành phục vụ SRE, không phải nguồn sự thật nghiệp vụ.

### 2.3.4 Vector database trong PostgreSQL: pgvector và RAG

**pgvector** lưu **embedding** (vector số thực) và hỗ trợ truy vấn **tương đồng gần đúng** (cosine, L2, inner product tùy chỉ mục). Pipeline RAG trong SFMS:

1. Upload PDF → lưu metadata tài liệu;
2. Job nền tách **chunk** văn bản;
3. Mô hình embedding mã hóa chunk → lưu vector trong PostgreSQL;
4. Câu hỏi người dùng được embedding → **retrieval** top-k chunk;
5. LLM sinh câu trả lời dựa ngữ cảnh đã truy xuất, kèm **trích dẫn nguồn** nếu thiết kế yêu cầu minh bạch.

Dùng pgvector giúp giai đoạn đầu **không bắt buộc** hệ vector chuyên dụng (Pinecone, Weaviate, …), đồng thời giữ transactional data và vector trong cùng hạ tầng vận hành.

### 2.3.5 Redis: cache, session và hàng đợi

**Redis** phục vụ:

- **Cache** dữ liệu đọc nhiều (snapshot giá, NAV gần nhất);
- **Idempotency key** và rate limiting phía gateway/dịch vụ;
- **Broker/result backend** cho Celery trong AI;
- Hỗ trợ session/token tùy cấu hình triển khai.

Redis **không** thay PostgreSQL làm nguồn sự thật cho số dư hay lệnh; vai trò là **tăng tốc** và **giảm áp lực** lên DB.

---

## 2.4 Các công nghệ bổ trợ

### 2.4.1 API Gateway với YARP

**YARP (Yet Another Reverse Proxy)** trên ASP.NET Core đóng vai trò **điểm vào duy nhất** (`http://localhost:5000` trong môi trường phát triển). Gateway thực hiện:

| Chức năng | Mô tả | Ví dụ trong SFMS |
| :--- | :--- | :--- |
| **Reverse proxy** | Ánh xạ path công khai → cluster nội bộ | `/api/trading/*` → TradingService; `/api/accounting/*` → AccountingService |
| **JWT Bearer** | Xác thực token trước khi forward | JWKS từ Identity; từ chối request không hợp lệ |
| **CORS** | Cho phép origin frontend | Next.js `localhost:3000` |
| **Rate limiting** | Bảo vệ burst, đặc biệt route AI | AspNetCoreRateLimit |
| **Observability** | Trace/log tập trung | OpenTelemetry, Serilog sinks |

Client không cần biết host/port từng microservice; cấu hình cluster đổi theo Docker Compose hoặc VPS mà không đổi contract phía frontend.

### 2.4.2 Xác thực tập trung: OAuth2 / OpenID Connect

Luồng điển hình:

1. Người dùng đăng nhập qua **Authorization Code Flow** (kết hợp **PKCE** trên public client là best practice);
2. Identity Service (OpenIddict) cấp **access token** (JWT) và tùy cấu hình **refresh token**;
3. Frontend gửi `Authorization: Bearer` tới gateway;
4. Gateway validate chữ ký, issuer, audience, thời hạn; áp policy theo role (ví dụ `finance-admin` cho route analytics/RAG);
5. Request được forward tới microservice; dịch vụ ABP có thể kiểm permission bổ sung.

Mô hình này tách **xác thực** (ai là người dùng) khỏi **ủy quyền** (được phép làm gì), phù hợp phần mềm tài chính cần audit và phân quyền chi tiết.

### 2.4.3 RabbitMQ và kiến trúc hướng sự kiện

**RabbitMQ** (AMQP) cho phép publish/subscribe và work queue giữa dịch vụ .NET (MassTransit / ABP distributed events) và consumer Python/.NET. Ví dụ sự kiện nghiệp vụ:

- Đăng ký nhà đầu tư hoàn tất → kích hoạt notification;
- Thanh toán thành công → cập nhật số dư, ghi audit;
- Thay đổi sentiment vượt ngưỡng → Compliance consumer;
- Cảnh báo thị trường → Notification.

Lợi ích: giảm coupling thời gian thực, scale consumer độc lập. Chi phí: thiết kế **idempotent** handler, xử lý message trùng, dead-letter queue, versioning schema sự kiện.

### 2.4.4 Container hóa: Docker và Docker Compose

**Docker** chuẩn hóa runtime .NET, Python, Node. **Docker Compose** trong dự án thường chia lớp:

1. `modules/InvestorManagement/docker-compose.yml` — PostgreSQL, Redis, RabbitMQ, profile `apps` cho 11 dịch vụ .NET trên mạng `sfms-network`;
2. `docker-compose.gateway.yml` — API Gateway;
3. `modules/Accounting/docker-compose.yml` — Accounting gắn cùng mạng; hoặc `docker-compose.vps.yml` cho stack độc lập trên VPS;
4. AI services — compose/script riêng từng dịch vụ;
5. Frontend — container Node hoặc `bun dev` cục bộ.

Cách bố trí này hỗ trợ phát triển cục bộ và triển khai hybrid (một số dịch vụ trên VPS, gateway trỏ cluster address tương ứng).

### 2.4.5 OpenAPI và hợp đồng API

Mỗi dịch vụ .NET expose **OpenAPI/Swagger**; FastAPI tự sinh docs. Gateway có thể aggregate hoặc phục vụ kiểm thử tích hợp. Hợp đồng API ổn định là điều kiện để frontend (TanStack Query) và các dịch vụ gọi chéo (Accounting → MarketData HTTP) phát triển song song.

### 2.4.6 Quản lý mã nguồn và chất lượng

**Git** quản lý phiên bản monorepo `modules/`, `gateway/`, `smartfund-frontend/`. Pipeline chất lượng (tùy môi trường CI) có thể gồm `eslint`, `tsc --noEmit`, `vitest` phía frontend và build/test .NET/Python — đảm bảo refactor an toàn trước khi merge.

---

## 2.5 Các mẫu thiết kế (Design Patterns) và họa tiết kiến trúc

Phần này tập trung các họa tiết **có giá trị báo cáo kỹ sư** và **đã hoặc đang được áp dụng** trong SFMS, không liệt kê toàn bộ pattern trong mã nguồn.

### 2.5.1 Domain-Driven Design (DDD) và lớp ứng dụng ABP

**DDD** đặt **ngôn ngữ chung** (ubiquitous language) và **miền nghiệp vụ** làm trung tâm. Khối lý thuyết:

- **Entity / Aggregate Root**: bảo vệ invariant (ví dụ trạng thái eKYC chỉ chuyển theo máy trạng thái hợp lệ);
- **Repository**: trừu tượng persistence;
- **Application Service**: điều phối use case, mở/đóng transaction;
- **Domain Service**: logic không gắn một entity.

Các microservice ABP (Identity, Accounting, …) thể hiện DDD rõ hơn Minimal API “mỏng” tập trung endpoint và integration.

### 2.5.2 Database per service và bounded context

Mỗi dịch vụ sở hữu dữ liệu của mình. Đồng bộ cross-domain qua:

- **API đồng bộ** — tra cứu đơn giản, báo cáo tức thời;
- **Sự kiện** — lan truyền trạng thái dài hạn, eventual consistency chấp nhận được.

Accounting đọc DB Trading/MarketData là **anti-pattern** nếu lạm dụng; trong SFMS nó được giới hạn cho batch NAV có kiểm soát và read-only.

### 2.5.3 API Gateway pattern

Gateway là **Facade** ở cấp hệ thống: một URL công khai, nhiều dịch vụ nội bộ. Kết hợp **Backend for Frontend** nhẹ khi cần transform response cho admin (tùy triển khai).

### 2.5.4 Strategy / Provider trong AI

Financial RAG và các dịch vụ AI cho phép chọn **nhà cung cấp LLM** và **embedding** (self-hosted OpenAI-compatible API vs dịch vụ managed) qua cấu hình — pattern **Strategy** cô lập vendor, tránh rải `if/else` khắp codebase.

### 2.5.5 Resilience: rate limiting, circuit breaker, timeout

Gateway áp dụng rate limit; client HTTP nội bộ nên có timeout và retry có backoff. Mục tiêu: bảo vệ dịch vụ hạ nguồn, tránh retry storm, trả lỗi có cấu trúc (429, 503) thay vì treo request — đặc biệt quan trọng khi gọi mô hình AI chậm hoặc không ổn định.

### 2.5.6 Background processing

| Tác vụ | Mô hình | Ví dụ SFMS |
| :--- | :--- | :--- |
| Tính NAV theo lịch | Hosted worker .NET | `NavAutoCalculationWorker` (Accounting) |
| Ingest PDF RAG | Queue + worker | Celery hoặc job async FastAPI |
| Crawl tin | Scheduler + queue | NewsCrawlerService |
| Phân tích sentiment batch | Celery + Redis | SentimentAnalysisService |

Tách **đường request đồng bộ** khỏi **xử lý nền** giúp API phản hồi nhanh và scale worker độc lập.

### 2.5.7 Saga và idempotency (thanh toán)

**PaymentService** xử lý nạp/rút qua cổng bên thứ ba (PayOS): cần **idempotency key** để callback trùng không ghi đôi số dư; **saga** hoặc choreography qua sự kiện đảm bảo các bước (tạo intent → xác nhận → cập nhật ví → thông báo) có bù trừ khi lỗi giữa chừng.

### 2.5.8 CQRS nhẹ

**CQRS** tách mô hình ghi và đọc. SFMS áp dụng ở mức khái niệm:

- **Command**: đặt lệnh, duyệt eKYC, chạy tính NAV;
- **Query**: dashboard admin, báo giá cache Redis, API đọc số dư.

Không triển khai event sourcing đầy đủ, nhưng nhận thức tách đọc/ghi giúp thiết kế chỉ mục và cache hợp lý.

### 2.5.9 Outbox và distributed events (hướng tích hợp)

Khi cần đảm bảo “ghi DB và publish message” nhất quán, pattern **Transactional Outbox** (hỗ trợ trong hệ sinh thái ABP/MassTransit) giảm mất sự kiện — phù hợp lan truyền thanh toán và audit sang nhiều consumer.

---

## 2.6 Kết chương

Chương 2 đã củng cố nền tảng lý thuyết cho SFMS theo năm trụ cột: **nghiệp vụ quỹ, NAV và Fintech–AI** (mục 2.1); **công nghệ phát triển** đa runtime .NET/Python/TypeScript với ABP, Minimal API, FastAPI và Next.js (2.2); **lưu trữ** quan hệ ACID, pgvector cho RAG, Redis cho cache và hàng đợi (2.3); **hạ tầng phân tán** gateway YARP, OIDC, RabbitMQ, Docker (2.4); và **họa tiết thiết kế** DDD, microservices, gateway, resilience, xử lý nền, saga/idempotency (2.5). Chương 3 sẽ khai thác nền tảng này để phân tích yêu cầu, đặc tả use case, sơ đồ luồng nghiệp vụ/dữ liệu và thiết kế kiến trúc chi tiết của hệ thống SFMS.
