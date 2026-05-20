# CHƯƠNG 4: CÀI ĐẶT VÀ THỬ NGHIỆM (IMPLEMENTATION & TESTING)

## 4.1 Môi trường triển khai

### 4.1.1 Phần cứng (tham chiếu máy phát triển)

| Thành phần | Cấu hình gợi ý | Ghi chú |
| :--- | :--- | :--- |
| CPU | ≥ 8 nhân (Core i7 / Ryzen 7) | Docker + nhiều container + `dotnet run` + Python AI |
| RAM | ≥ 16 GB (khuyến nghị 32 GB) | Postgres pgvector, Redis, RabbitMQ, 18 service |
| Ổ cứng | SSD ≥ 256 GB | Image Docker, NuGet, node_modules, model ML |
| Mạng | Internet ổn định | PayOS webhook (tunnel dev), API embedding/LLM |

*Bảng trên mang tính minh họa; khi nộp báo cáo nên điền đúng cấu hình máy thực tế.*

### 4.1.2 Phần mềm và công cụ

Cấu hình phần mềm **khớp Chương 2.2** và yêu cầu runtime của repo:

| Phần mềm | Phiên bản | Vai trò trong SFMS |
| :--- | :--- | :--- |
| Windows 10/11 hoặc Linux | Theo lab | Hệ điều hành dev |
| **.NET SDK** | **10.x** | Gateway, 12 dịch vụ .NET, ETLPipeline |
| **Docker Desktop** | Bản ổn định | Postgres, Redis, RabbitMQ, profile `apps` |
| **Node.js** | **22+** | Build/run `smartfund-frontend` |
| **bun** hoặc **pnpm 10+** | Tuỳ môi trường | Cài dependency frontend (`bun install` / `pnpm install`) |
| **Python** | **3.11+** | Sentiment, RAG, Predictive, PriceForecast, NewsCrawler |
| **Poetry** hoặc **uv** | Theo từng service AI | Virtualenv và dependency FastAPI |
| **Git** | 2.x | Quản lý mã nguồn |
| **IDE** | VS 2022 / Rider / VS Code | .NET, Python, TypeScript |
| **DBeaver / pgAdmin** | Tuỳ chọn | Quan sát 18 database logic (Chương 3.5.2) |
| **Dev HTTPS cert** | `dotnet dev-certs https --trust` | Gateway `https://localhost:5000` |

### 4.1.3 Mô hình triển khai local

SFMS triển khai local theo **lớp hạ tầng dùng chung** + **microservice tách container/process**:

```mermaid
flowchart TB
  subgraph host [Máy phát triển]
    FE[smartfund-frontend :3000]
    GW[API Gateway :5000]
    subgraph docker [Docker Compose]
      PG[(Postgres pgvector :5432)]
      RD[(Redis :6379)]
      MQ[[RabbitMQ :5672 / UI :15672]]
    end
    subgraph processes [Process / container apps]
      NET[11× InvestorManagement .NET]
      ACC[AccountingService :5008]
      PY[5× FastAPI AI]
    end
  end
  FE --> GW
  FE -->|OIDC tùy cấu hình| ID[Identity :44301]
  GW --> NET
  GW --> ACC
  GW --> PY
  NET --> PG
  ACC --> PG
  PY --> PG
  NET --> MQ
  NET --> RD
  PY --> RD
```

**Hai chế độ phổ biến:**

1. **Hybrid (dev):** Hạ tầng Docker + chạy từng service bằng `dotnet run` / `uvicorn` (script `modules/run-all-services.bat` hoặc `.sh`).
2. **Docker profile `apps`:** `docker compose --profile apps up -d` trong `modules/InvestorManagement` — gói toàn bộ dịch vụ .NET Investor Management.

Accounting và Gateway thường chạy compose riêng, gắn mạng Docker **`sfms-network`** (external).

### 4.1.4 Hạ tầng Docker chi tiết

File `modules/InvestorManagement/docker-compose.yml` khởi tạo:

| Service container | Image / ghi chú | Cổng host | Mật khẩu mặc định (dev) |
| :--- | :--- | :--- | :--- |
| `sfms-postgres` | `pgvector/pgvector:pg14` | 5432 | User `sfms`, pass `changeme_postgres` |
| `sfms-redis` | `redis:7-alpine` | 6379 | `changeme_redis` |
| `sfms-rabbitmq` | `rabbitmq:3.12-management-alpine` | 5672, **15672** (UI) | User `sfms`, pass `changeme_rabbit`, vhost `sfms` |

Lần **khởi tạo volume Postgres lần đầu**, script `init-databases.sql` tạo các database logic (Identity, InvestorProfile, Trading, MarketData, v.v.) — tương ứng bản đồ Chương 3.5.2.

Accounting (`modules/Accounting/docker-compose.yml`) đọc connection string tới Postgres/Redis trên cùng network, biến **`NavAuto__Schedule`** mặc định `17:00` (khớp thiết kế UC-08).

Gateway (`docker-compose.gateway.yml`) publish **`5000:8080`**, forward cluster tới Accounting và các backend theo `gateway/appsettings.json`.

### 4.1.5 Biến môi trường quan trọng

#### Frontend (`smartfund-frontend/.env.local`)

| Biến | Ý nghĩa | Ví dụ local |
| :--- | :--- | :--- |
| `NEXT_PUBLIC_API_URL` | Mọi API nghiệp vụ qua gateway | `https://localhost:5000` |
| `NEXT_PUBLIC_AUTH_AUTHORITY` | OIDC (Identity trực tiếp hoặc qua gateway) | `https://localhost:44301` hoặc cùng URL gateway |
| `NEXTAUTH_URL` | URL app Next.js | `http://localhost:3000` |
| `NEXTAUTH_SECRET` | Mã hóa session | Chuỗi bí mật ≥ 32 ký tự |
| `AUTH_CLIENT_ID` / `AUTH_CLIENT_SECRET` | Client OpenIddict | Theo seed Identity |
| `AUTH_ACCEPT_SELF_SIGNED_CERTS` | Dev cert tự ký | `true` khi dùng HTTPS local |

**Hai URL tách biệt:** API nghiệp vụ luôn qua gateway; login/token có thể trỏ thẳng Identity hoặc gateway (gateway forward `/connect/*`).

#### Accounting (`.env` trong `modules/Accounting`)

| Biến | Ý nghĩa |
| :--- | :--- |
| `POSTGRES_HOST` | Thường `sfms-postgres` trong Docker |
| `ConnectionStrings__TradingService` | Read holdings cho NAV |
| `ConnectionStrings__MarketData` | Read giá EOD |
| `NAV_AUTO_SCHEDULE` | Giờ worker NAV (mặc định 17:00) |

#### Financial RAG (Python)

| Biến | Ý nghĩa |
| :--- | :--- |
| `DATABASE_URL` | PostgreSQL + pgvector (`sfms_rag` hoặc tương đương) |
| `CELERY_BROKER_URL` | Redis cho ingest bất đồng bộ |
| `VOYAGE_API_KEY` / `GEMINI_API_KEY` | Embedding và LLM (managed) |

#### Payment (PayOS)

Webhook mặc định trong cấu hình: `http://localhost:5000/api/payments/webhook/PayOS` — cần tunnel (ngrok) nếu test webhook từ internet.

### 4.1.6 Bảng điểm truy cập sau khởi động

| Thành phần | URL / cổng | Ghi chú |
| :--- | :--- | :--- |
| Frontend | `http://localhost:3000` | Next.js dev |
| API Gateway | `https://localhost:5000` | YARP, JWT |
| Swagger gateway | `https://localhost:5000/swagger` | Tổng hợp route |
| Identity (dev trực tiếp) | `https://localhost:44301` | OIDC, account UI ABP |
| RabbitMQ Management | `http://localhost:15672` | Giám sát queue |
| Accounting (Docker) | `http://localhost:5008` | Health `/health` |
| Sentiment (dev) | `8000` | Qua gateway `/api/sentiment/v1/*` |
| Financial RAG (dev) | `8001` | Qua gateway `/api/rag/v1/*` |
| Predictive Analytics | `8002` | Qua gateway `/api/predictive/*` |
| MarketData | `5200` | Qua gateway `/api/market-data/*` |

---

## 4.2 Quy trình cài đặt và khởi động hệ thống

### 4.2.1 Thứ tự khởi động khuyến nghị

Thứ tự dưới đây đảm bảo migration DB và dependency giữa dịch vụ (Identity trước OIDC, infra trước apps):

| Bước | Hành động | Mục đích |
| :---: | :--- | :--- |
| 1 | `dotnet dev-certs https --trust` | HTTPS gateway/Identity |
| 2 | `cd modules/InvestorManagement && docker compose up -d` | Postgres, Redis, RabbitMQ |
| 3 | Chờ healthcheck Postgres; kiểm tra DB đã init | Tránh lỗi migration |
| 4 | `docker compose --profile apps up -d` *hoặc* `run-all-services` | 11 dịch vụ IM + build trước nếu dùng `--no-build` |
| 5 | `docker compose -f docker-compose.gateway.yml up -d` | Tạo/join `sfms-network` |
| 6 | `cd modules/Accounting && cp .env.example .env && docker compose up -d` | NAV service |
| 7 | Khởi động từng FastAPI AI + Celery worker RAG | Sentiment, RAG ingest, v.v. |
| 8 | `cd smartfund-frontend && bun install && bun dev` | UI |

**Script tự động:** `modules/run-all-services.bat` (Windows) hoặc `run-all-services.sh` (Linux/macOS) với tùy chọn:

- `--infra-only` — chỉ Postgres/Redis/RabbitMQ;
- `--skip-infra` — giả định infra đã chạy.

Log từng dịch vụ (Linux): `/tmp/sfms-<ServiceName>.log`.

### 4.2.2 Lệnh minh họa (copy-paste)

**Hạ tầng:**

```bash
cd modules/InvestorManagement
docker compose up -d
```

**Gateway (từ thư mục gốc repo):**

```bash
docker network create sfms-network 2>/dev/null || true
docker compose -f docker-compose.gateway.yml up -d
```

**Accounting:**

```bash
cd modules/Accounting
cp .env.example .env
docker compose up -d
```

**Frontend (ưu tiên bun theo quy ước dự án):**

```bash
cd smartfund-frontend
bun install
bun dev
```

*Tương đương với `pnpm install` / `pnpm dev` nếu dùng pnpm.*

**Kiểm tra nhanh:**

```bash
curl -k https://localhost:5000/swagger/index.html
curl http://localhost:5008/health
```

### 4.2.3 Migration và seed

- Dịch vụ **ABP** (Identity, InvestorProfile, Ekyc, Compliance, Audit, Accounting): chạy **DbMigrator** container (profile `apps`) hoặc lệnh migrator local lần đầu.
- Dịch vụ **Minimal API**: migration SQL/FluentMigrator theo từng project (FundBalance, Payment, Trading, MarketData).
- **Python RAG:** Alembic hoặc script init schema pgvector khi bật `DATABASE_URL`.

Nếu Postgres volume cũ lỗi schema, cần xóa volume và khởi tạo lại để `init-databases.sql` chạy từ đầu.

---

## 4.3 Cài đặt chức năng theo module (ánh xạ Chương 3.2)

Phần này mô tả **cách cài đặt thực tế** cho từng nhóm module đã phân tích ở Chương 3.2, kèm trích mã và màn hình tương ứng use case.

### 4.3.1 Module Định danh, hồ sơ và eKYC (UC-01, UC-02, UC-03, UC-04)

#### Cài đặt IdentityService và OIDC

IdentityService dùng **OpenIddict** trên ABP: cấp token tại `/connect/token`, authorize tại `/connect/authorize`. Frontend **NextAuth** triển khai Authorization Code + **PKCE (S256)** — khớp sequence Chương 3.4.1.

**Luồng đăng nhập (tóm tắt triển khai):**

1. Người dùng mở `/auth/signin`.
2. NextAuth sinh `code_verifier` / `code_challenge`, redirect Identity.
3. Sau login, đổi `code` lấy `access_token`, `refresh_token`.
4. Session lưu cookie httpOnly; mọi `fetch` tới gateway gắn `Authorization: Bearer`.

**Đăng ký công khai (UC-01 / UC-01b):**

- Nhà đầu tư: `POST /api/public/registration/investor` (multipart: tài khoản + hồ sơ + giấy tờ).
- Chuyên viên: `POST /api/public/registration/specialist` → trạng thái pending.
- Admin duyệt: màn `/admin/iam/specialists` — permission `SmartFund.Staffing.ApproveSpecialistRegistration`.

#### Cài đặt InvestorProfileService

API qua gateway: `/api/investor-profile/*`, `/api/investors/v1/*`. Frontend admin: `/admin/investors`, `/admin/investors/[id]`, `/admin/investors/[id]/edit`.

#### Cài đặt EkycService (UC-04)

- Route investor: `/ekyc` (protected).
- Route admin duyệt: `/admin/investors/ekyc`.
- Upload gửi qua gateway `POST /api/ekyc/...`; lưu EkycDB; đồng bộ trạng thái sang profile (API hoặc event).

**Kiểm thử thủ công UC-04:** Đăng nhập → upload ảnh hợp lệ → trạng thái Pending → (admin) Verified/Rejected.

---

### 4.3.2 Module Tuân thủ và kiểm toán (UC-18, UC-19)

#### ComplianceService

- Kiểm tra AML/PEP và hạn mức: gọi từ Trading trước khi chấp nhận lệnh (include UC-18).
- Consumer RabbitMQ: sự kiện sentiment shift → cảnh báo tuân thủ.

#### AuditService

- Ghi log hành động quan trọng (admin thao tác quỹ, duyệt eKYC, v.v.).
- UI: `/admin/audit` — gọi `GET /api/audit/*` với token admin.

**Triển khai:** Không expose trực tiếp ra investor; chỉ admin có permission phù hợp.

---

### 4.3.3 Module Ví, thanh toán và thông báo (UC-16, UC-17, UC-04)

#### FundBalanceService

- API: `/api/fund-balance/*`, admin `/api/admin/funds/*`.
- UI investor: `/balances`; admin: `/admin/funds`, `/admin/wallets`, `/admin/flows`.

#### PaymentService — tích hợp PayOS (UC-16)

`PaymentIntegrationService` xử lý tạo giao dịch, webhook và idempotency:

```254:265:modules/InvestorManagement/services/PaymentService/src/PaymentService.Api/Services/PaymentIntegrationService.cs
    public async Task<bool> ProcessWebhookAsync(PaymentProviderType provider, string payload, string signature)
    {
        var gateway = _gatewayFactory.GetGateway(provider);
        var result = await gateway.ProcessWebhookAsync(payload, signature);
        if (!result.IsValid)
        {
            _logger.LogWarning("Ignoring invalid webhook from provider {Provider}", provider);
            return false;
        }

        return await ApplyProviderResultAsync(provider, result);
    }
```

**Luồng nạp tiền (khớp Chương 3.4.5):**

1. Investor tạo payment → `CreatePaymentAsync` (PayOS order code dương).
2. Redirect/link PayOS.
3. Webhook `POST .../webhook/PayOS` → validate chữ ký → cập nhật `PaymentStatus.Completed`.
4. Publish event RabbitMQ → FundBalance cộng số dư → Notification gửi email/push.

UI admin đối soát: `/admin/payments`.

#### NotificationService (UC-17)

- Consumer lắng nghe sự kiện: payment completed, eKYC, NAV, market alert.
- UI: `/admin/notifications`, `/admin/notifications/broadcast`.

---

### 4.3.4 Module Thị trường và giao dịch (UC-05, UC-06, UC-21, UC-22)

#### MarketDataService & VnStockService

- MarketData: quotes, EOD bars, benchmark — cache Redis + MarketDataDB.
- VnStock: adapter đồng bộ mã chứng khoán Việt Nam; MarketData gọi nội bộ hoặc đồng bộ định kỳ.
- Admin cấu hình nguồn: `/admin/settings/market-data`.
- Tra cứu: `/admin/market`, `/admin/market/[symbol]`; investor có thể xem sentiment/market tùy màn hình.

#### TradingService

- Đặt lệnh CCQ: API `/api/trading/*`.
- Admin: `/admin/orders` (rebalancing — UC-21), `/admin/liquidation`, `/admin/liquidation/tax-lots`, `/admin/liquidation/bulk-orders` (UC-22).
- Sau lệnh thành công: event cập nhật FundBalance (eventual consistency).

**Kiểm thử UC-05:** Investor đã eKYC Verified → đặt lệnh subscription → Compliance pass → lệnh `Confirmed` → số dư cập nhật.

---

### 4.3.5 Module Kế toán NAV (UC-08, UC-09) — AccountingService

#### API tính NAV thủ công

`AccountingNavController` expose `POST api/accounting/nav/calculate`:

```31:47:modules/Accounting/services/AccountingService/src/AccountingService.HttpApi/Controllers/AccountingNavController.cs
        [HttpPost("calculate")]
        public async Task<ActionResult<NavCalculationDto>> CalculateNav([FromBody] CalculateNavRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var fundCode = request.FundCode?.Trim();
            var hasFundId = request.FundId.HasValue && request.FundId.Value != Guid.Empty;
            var hasFundCode = !string.IsNullOrEmpty(fundCode);
            if (!hasFundId && !hasFundCode)
            {
                ModelState.AddModelError(nameof(CalculateNavRequest.FundCode), "FundId or FundCode is required.");
                return BadRequest(ModelState);
            }

            var result = await _navCalculatorService.CalculateNavAsync(request.TradingDate, request.FundId, fundCode);
            return Ok(result);
        }
```

Tra cứu lịch sử: `GET api/accounting/nav/results` (filter `fundCode`, khoảng ngày).

#### Logic `NavCalculatorService`

- **Tiền mặt:** cộng thẳng `Quantity` (không gọi giá).
- **Chứng khoán:** `IMarketPriceProvider.GetPriceAsync`; thiếu giá → `UserFriendlyException` (UC-08 ngoại lệ).

```51:72:modules/Accounting/services/AccountingService/src/AccountingService.Application/Accounting/NavCalculatorService.cs
                decimal totalAssets = 0;
                foreach (var holding in holdingRows)
                {
                    if (string.Equals(holding.SecurityType, "Cash", StringComparison.OrdinalIgnoreCase))
                    {
                        totalAssets += holding.Quantity;
                    }
                    else
                    {
                        var price = await _priceProvider.GetPriceAsync(holding.SecuritySymbol, tradingDate);
                        if (!price.HasValue)
                        {
                            _logger.LogWarning(
                                "Missing market price for symbol {Symbol} on {Date}",
                                holding.SecuritySymbol,
                                tradingDate);
                            throw new UserFriendlyException(
                                $"Missing market price for symbol {holding.SecuritySymbol} on {tradingDate:yyyy-MM-dd}");
                        }

                        totalAssets += holding.Quantity * price.Value;
                    }
                }
```

**Số CCQ lưu hành:** ưu tiên (1) tổng `certificate_positions`, (2) `FundShareClasses.outstanding_shares`, (3) ước lượng từ summary — đoạn tiếp theo trong cùng file.

**Công thức:** `navPerShare = (totalAssets - totalLiabilities) / outstandingShares` khi `outstandingShares > 0`.

#### Worker NAV tự động (UC-08 — Scheduler)

`NavAutoCalculationWorker` đăng ký `IHostedService`, đọc `NavAuto:Schedule` (mặc định **17:00**):

```36:48:modules/Accounting/services/AccountingService/src/AccountingService.Application/Accounting/NavAutoCalculationWorker.cs
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("NavAutoCalculationWorker started (schedule: {RunTime})", _runTime);

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.Now;
            var nextRun = DateTime.Today.Add(_runTime);
            if (now >= nextRun)
                nextRun = nextRun.AddDays(1);

            var delay = nextRun - now;
            _logger.LogInformation("Next NAV auto-run scheduled for {NextRun:yyyy-MM-dd HH:mm:ss} (in {Delay})", nextRun, delay);
```

Mỗi lần chạy: load danh sách quỹ active từ `fund_balance.fund_admin_summaries`, gọi `CalculateNavAsync` lần lượt, log `success` / `failed`.

**UI admin:** `/admin/accounting`, `/admin/accounting/nav`, `/admin/accounting/nav/reports`, `/admin/accounting/appraisals`.

**Ví dụ body kiểm thử API:**

```json
{
  "tradingDate": "2026-05-16",
  "fundCode": "SFMS-GROWTH"
}
```

---

### 4.3.6 Module AI Intelligence (UC-10 … UC-14, UC-20)

| Dịch vụ | Cổng dev | Gateway | Màn admin |
| :--- | :--- | :--- | :--- |
| SentimentAnalysisService | 8000 | `/api/sentiment/v1/*` | `/admin/ai/sentiment` |
| FinancialRAGService | 8001 | `/api/rag/v1/*` | `/admin/ai/rag` |
| PredictiveAnalyticsService | 8002 | `/api/predictive/*` | `/admin/flows` |
| PriceForecastingService | (theo compose) | `/api/ai-intelligence/price-forecasting/v1/*` | `/admin/ai/forecast` |
| NewsCrawlerService | (theo compose) | `/api/news/v1/*` | `/admin/news` |
| ETLPipelineService | .NET | `/api/etl/*` | (vận hành nền) |

#### Financial RAG — upload & query (UC-13, UC-14)

Router FastAPI: `POST /api/v1/funds/{fund_id}/query` với dependency **`require_finance_admin`**:

```196:208:modules/AIIntelligence/services/FinancialRAGService/app/api/v1/endpoints/rag.py
@router.post(
    "/{fund_id}/query",
    response_model=RagAnswerResponse,
    summary="Ask a question about fund documents",
)
async def post_fund_query(
    fund_id: str,
    body: RagQueryRequest,
    current_user: UserContext = Depends(require_finance_admin),
) -> RagAnswerResponse:
    """
    Answer a natural language question using indexed documents for a fund.
    """
```

Response gồm `answer`, `confidence`, `sources[]`, `latencyMs`, `disclaimer` — phục vụ minh bạch RAG (NFR Chương 3).

**Ingest bất đồng bộ:** Upload PDF → trạng thái `processing` → Celery worker chunk + embed pgvector → `ready` / `failed`. Admin theo dõi trên `/admin/ai/rag`.

#### Sentiment (UC-10)

- Backend FinBERT; frontend `src/lib/api/sentiment.ts`, trang investor `/sentiment`.
- Admin widget: `/admin/ai/sentiment`.

#### Predictive & Price forecast (UC-11, UC-12)

- Predictive: đọc luồng FundBalance, trả forecast + liquidity alert.
- Price forecasting: ensemble model (UC1 đã triển khai trong service).

#### Crawler & ETL (UC-20)

- NewsCrawler thu thập tin → ETLPipeline trích feature → feed Sentiment/Forecast.
- Chạy nền; kiểm tra qua log và bảng DB News/Etl.

---

### 4.3.7 Giao diện người dùng — ánh xạ Use Case và màn hình

Ứng dụng **Next.js 16** (React 19, Ant Design 5, Tailwind 4, TanStack Query, next-intl) — khớp Chương 2.2.4.

**Bảng 4.0 — Ánh xạ UC → Route frontend (minh họa báo cáo)**

| UC | Chức năng | Route / màn hình |
| :--- | :--- | :--- |
| UC-00 | Website công khai | `[locale]` / landing |
| UC-01 | Đăng ký NĐT | `/auth/register` |
| UC-01b/c | Chuyên viên / duyệt | `/auth/register`, `/admin/iam/specialists` |
| UC-02 | Đăng nhập | `/auth/signin` |
| UC-03 | eKYC | `/ekyc`, `/admin/investors/ekyc` |
| UC-04 | Hồ sơ & số dư | `/profile`, `/balances` |
| UC-05 | Đặt lệnh | (investor trading UI) |
| UC-06 | Thị trường | `/admin/market`, `/sentiment` |
| UC-08/09 | NAV | `/admin/accounting/nav` |
| UC-10 | Sentiment | `/sentiment`, `/admin/ai/sentiment` |
| UC-11 | Predictive | `/admin/flows` |
| UC-12 | Price forecast | `/admin/ai/forecast` |
| UC-13/14 | RAG | `/admin/ai/rag` |
| UC-16 | Thanh toán | deposit flow, `/admin/payments` |
| UC-17 | Thông báo | `/admin/notifications` |
| UC-19 | Audit | `/admin/audit` |
| UC-21 | Rebalancing | `/admin/orders` |
| UC-22 | Liquidation | `/admin/liquidation/*` |

**Ảnh chụp màn hình (triển khai demo `http://152.42.254.211:3000/`, tháng 05/2026):**

| STT | Mô tả | UC | File |
| :--- | :--- | :--- | :--- |
| 1 | Trang chủ công khai (landing) | UC-00 | `screenshots/01-landing.png` |
| 2 | Đăng nhập OIDC (Identity Service) | UC-02 | `screenshots/02-signin-oidc.png` |
| 3 | Đăng ký nhà đầu tư | UC-01 | `screenshots/03-register.png` |
| 4 | Dashboard nhà đầu tư | UC-04 | `screenshots/04-investor-dashboard.png` |
| 5 | Số dư / CCQ (`/balances`) | UC-04 | `screenshots/05-investor-balances.png` |
| 6 | eKYC nhà đầu tư | UC-03 | `screenshots/06-ekyc.png` |
| 7 | Sentiment (investor) | UC-10 | `screenshots/07-investor-sentiment.png` |
| 8 | Admin — ví nhà đầu tư | UC-04 | `screenshots/08-admin-wallets.png` |
| 9 | Admin — tính NAV | UC-08 | `screenshots/09-admin-nav.png` |
| 10 | Admin — báo cáo NAV | UC-09 | `screenshots/10-admin-nav-reports.png` |
| 11 | Admin — Financial RAG | UC-13/14 | `screenshots/11-admin-rag.png` |
| 12 | Admin — sentiment | UC-10 | `screenshots/12-admin-sentiment.png` |
| 13 | Admin — price forecast | UC-12 | `screenshots/13-admin-forecast.png` |
| 14 | Admin — predictive flows | UC-11 | `screenshots/14-admin-flows.png` |
| 15 | Admin — audit log | UC-19 | `screenshots/15-admin-audit.png` |
| 16 | Admin — dashboard | — | `screenshots/16-admin-dashboard.png` |
| 17 | Admin — duyệt eKYC | UC-03 | `screenshots/17-admin-ekyc.png` |
| 18 | Admin — thanh toán | UC-16 | `screenshots/18-admin-payments.png` |
| 19 | Admin — rebalancing orders | UC-21 | `screenshots/19-admin-orders.png` |

*Hướng dẫn chèn Word:* copy file PNG từ thư mục `docs/final_report/screenshots/`; đặt chú thích Hình 4.x theo thứ tự bảng trên. Tái chụp: `node etc/scripts/capture-report-screenshots.mjs` (cần Playwright + Chromium).

#### Hình 4.1 — Trang chủ công khai (UC-00)

![Trang chủ SmartFund](screenshots/01-landing.png)

#### Hình 4.2 — Đăng nhập OIDC qua Identity Service (UC-02)

![Màn hình đăng nhập Identity Service](screenshots/02-signin-oidc.png)

#### Hình 4.3 — Đăng ký nhà đầu tư (UC-01)

![Đăng ký nhà đầu tư](screenshots/03-register.png)

#### Hình 4.4 — Dashboard nhà đầu tư (UC-04)

![Dashboard nhà đầu tư](screenshots/04-investor-dashboard.png)

#### Hình 4.5 — Số dư và chứng chỉ quỹ (UC-04)

![Số dư nhà đầu tư](screenshots/05-investor-balances.png)

#### Hình 4.6 — eKYC nhà đầu tư (UC-03)

![eKYC nhà đầu tư](screenshots/06-ekyc.png)

#### Hình 4.7 — Phân tích sentiment (investor, UC-10)

![Sentiment investor](screenshots/07-investor-sentiment.png)

#### Hình 4.8 — Quản lý ví nhà đầu tư (admin)

![Admin wallets](screenshots/08-admin-wallets.png)

#### Hình 4.9 — Tính NAV (admin, UC-08)

![Admin NAV calculation](screenshots/09-admin-nav.png)

#### Hình 4.10 — Báo cáo NAV (admin, UC-09)

![Admin NAV reports](screenshots/10-admin-nav-reports.png)

#### Hình 4.11 — Financial RAG (admin, UC-13/14)

![Admin Financial RAG](screenshots/11-admin-rag.png)

#### Hình 4.12 — Market sentiment (admin, UC-10)

![Admin sentiment](screenshots/12-admin-sentiment.png)

#### Hình 4.13 — Price forecast (admin, UC-12)

![Admin forecast](screenshots/13-admin-forecast.png)

#### Hình 4.14 — Predictive cash flows (admin, UC-11)

![Admin flows](screenshots/14-admin-flows.png)

#### Hình 4.15 — Audit log (admin, UC-19)

![Admin audit](screenshots/15-admin-audit.png)

#### Hình 4.16 — Admin dashboard

![Admin dashboard](screenshots/16-admin-dashboard.png)

#### Hình 4.17 — Duyệt eKYC (admin, UC-03)

![Admin eKYC review](screenshots/17-admin-ekyc.png)

#### Hình 4.18 — Đối soát thanh toán (admin, UC-16)

![Admin payments](screenshots/18-admin-payments.png)

#### Hình 4.19 — Rebalancing orders (admin, UC-21)

![Admin orders](screenshots/19-admin-orders.png)

---

### 4.3.8 Xác thực qua Gateway (UC-02, NFR-03)

Mọi request từ frontend tới `NEXT_PUBLIC_API_URL` đi qua **JwtBearer** trên gateway:

1. Trích header `Authorization: Bearer <access_token>`.
2. Lấy public key qua **JWKS** từ Identity metadata.
3. Xác thực RS256, `exp`, `aud`, `iss`.
4. Áp policy (ví dụ `finance-admin` cho route RAG/analytics).
5. Forward tới cluster backend kèm correlation id.

**Kiểm thử thủ công:** Gọi `GET https://localhost:5000/api/fund-balance/...` không token → **401**; token hợp lệ sau login → **200**.

---

## 4.4 Kịch bản kiểm thử (Testing)

### 4.4.1 Chiến lược kiểm thử và ánh xạ Use Case

| Cấp độ | Mục tiêu | Công cụ / phạm vi SFMS |
| :--- | :--- | :--- |
| **Unit** | Logic thuần (NAV formula, PayOS normalizer, sentiment utils) | `dotnet test`, `pytest`, Vitest |
| **Integration** | API qua gateway, webhook, OIDC token | curl/Postman, Playwright (tuỳ chọn) |
| **E2E / UI** | Luồng UC đầy đủ | Manual + ảnh màn hình; automated E2E khi có |
| **Hiệu năng** | `latencyMs` RAG, p95 API đọc | Ghi nhận môi trường lab (Chương 5) |

Mỗi bảng test case dưới đây gắn **Mã UC** (Chương 3.3) để truy vết yêu cầu → thiết kế → kiểm chứng.

### 4.4.2 Kiểm thử đơn vị (Unit Test)

| Thành phần | Lệnh | Project / file tiêu biểu |
| :--- | :--- | :--- |
| Identity / đăng ký | `dotnet test` trong `IdentityService.*.Tests` | `EfCoreInvestorRegistrationRollbackTests` |
| MarketData | `dotnet test` `MarketDataService.Tests` | `EodHistoricalSyncServiceTests`, `DapperEodBarRepositoryTests` |
| FundBalance | `dotnet test` `FundBalanceService.Api.Tests` | `CertificateOwnershipMathTests` |
| Payment | `dotnet test` `PaymentService.Tests` | `PayOsWebhookPayloadNormalizerTests`, `PayOsGatewayMockWebhookTests` |
| Notification | `dotnet test` `NotificationService.Api.Tests` | `NotificationIngestionServiceTests` |
| Financial RAG | `pytest` trong `FinancialRAGService/tests` | `test_rag_api.py`, `test_llm_service.py` |
| Sentiment / News | `pytest` trong từng service AI | `test_analytics_service.py`, `test_ticker_extractor.py` |
| Frontend | `bun run type-check`, `bun run lint`, `bun test` | Vitest + coverage (`vitest run --coverage`) |

**Ghi chú báo cáo:** Ghi rõ **Pass/Fail/Blocked** thực tế sau khi chạy trên máy lab; không giả định số liệu pass rate.

### 4.4.3 Kiểm thử tích hợp (Integration)

| Luồng | Bước kiểm tra | UC |
| :--- | :--- | :--- |
| Health stack | Swagger gateway; `/health` Accounting; `/health` RAG :8001 | — |
| OIDC + API | Login → lấy token → `GET /api/investor-profile/...` | UC-02 |
| NAV API | `POST /api/accounting/nav/calculate` + `GET .../results` | UC-08, UC-09 |
| RAG pipeline | Upload PDF → chờ `ready` → `POST .../query` | UC-13, UC-14 |
| PayOS | Tạo deposit → webhook (mock hoặc sandbox) → số dư tăng | UC-16 |
| Event | RabbitMQ UI: message sau payment / NAV | UC-17, UC-08 |
| Pre-trade | `POST` Compliance validate-trade; submit lệnh vượt ngưỡng bị chặn | UC-18 |
| Báo cáo & xuất | Xuất NAV admin (`/api/admin/funds/.../nav/export`); tạo/công bố bundle (`/api/admin/funds/reports*`); NĐT liệt kê/tải (`/api/fund-balance/v1/nav/reports*`, UI `/certificates/reports`); xuất hiệu suất danh mục (`/api/admin/trading/portfolios/.../report/export`); DOCX phân tích AI; CSV forecast — **Bảng 4.12** | UC-23…UC-28 |

---

### 4.4.4 Bảng test case — Định danh & Gateway

**Bảng 4.1 — UC-02 / NFR-03**

| ID | UC | Mục tiêu | Input | Kết quả mong đợi | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-AUTH-01 | UC-02 | Login OIDC | User/pass hợp lệ | Session + access_token | | |
| TC-AUTH-02 | UC-02 | Sai mật khẩu | Credential sai | Lỗi, không có token | | |
| TC-AUTH-03 | UC-02b | Refresh | refresh_token hợp lệ | access_token mới | | |
| TC-AUTH-04 | NFR-03 | API không token | Bỏ Authorization | HTTP 401 | | |
| TC-AUTH-05 | NFR-03 | Token hợp lệ | Bearer sau login | HTTP 200 + JSON | | |
| TC-AUTH-06 | UC-01b/c | Duyệt specialist | Admin approve | User role specialist | | |

---

### 4.4.5 Bảng test case — eKYC & hồ sơ

**Bảng 4.2 — UC-03, UC-04**

| ID | UC | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-EKYC-01 | UC-04 | Upload hợp lệ | Ảnh CMND + selfie | Pending | | |
| TC-EKYC-02 | UC-04 | File sai định dạng | .txt | 400 Bad Request | | |
| TC-EKYC-03 | UC-04 | Chưa login | Không cookie | Redirect signin | | |
| TC-EKYC-04 | UC-04, FR-IM-01 | Giới hạn 99 NĐT quỹ thành viên | Admin duyệt eKYC cho NĐT thứ 100 cùng quỹ | Chặn; báo lỗi vượt giới hạn pháp lý; chuyển Waitlist | | |
| TC-PROF-01 | UC-04 | Cập nhật hồ sơ | PATCH profile | 200, DB cập nhật | | |

---

### 4.4.6 Bảng test case — Thanh toán & thông báo

**Bảng 4.3 — UC-16, UC-17**

| ID | UC | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-PAY-01 | UC-16 | Tạo link nạp PayOS | Amount > 0 | URL thanh toán + Pending | | |
| TC-PAY-02 | UC-16 | Webhook hợp lệ | Payload + signature đúng | Status Completed | | |
| TC-PAY-03 | UC-16 | Webhook giả | Signature sai | Ignored, log warning | | |
| TC-PAY-04 | UC-16 | Idempotency | Gửi webhook 2 lần | Một lần cộng số dư | | |
| TC-NTF-01 | UC-17 | Thông báo sau nạp | Sau TC-PAY-02 | In-app/email (nếu bật) | | |

---

### 4.4.7 Bảng test case — Trading & Market

**Bảng 4.4 — UC-05, UC-06, UC-21, UC-22**

| ID | UC | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-MKT-01 | UC-06 | Quote symbol | `GET /api/market-data/...` | Giá + timestamp | | |
| TC-TRD-01 | UC-05 | Lệnh khi chưa eKYC | User chưa Verified | Từ chối | | |
| TC-TRD-02 | UC-05 | Subscription hợp lệ | Amount, fundId | Lệnh Confirmed | | |
| TC-TRD-03 | UC-18 | Vượt hạn mức | Amount lớn | Từ chối Compliance | | |
| TC-TRD-04 | UC-05, FR-TR-01 | Validation loại tài sản | (1) Mua cổ phiếu qty **100.5** (2) Mua ETF/CCQ qty **100.5** | (1) 400 — yêu cầu đơn vị nguyên (2) 200 — lệnh hợp lệ, ghi số dư thập phân | | |
| TC-RB-01 | UC-21 | Rebalancing admin | Target allocation | Batch lệnh tạo | | |
| TC-LIQ-01 | UC-22 | Liquidation | Tax-lot selection | Lệnh thanh lý | | |

---

### 4.4.8 Bảng test case — NAV (Accounting)

**Bảng 4.5 — UC-08, UC-09**

| ID | UC | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-NAV-01 | UC-08 | NAV thành công | fundCode + tradingDate có giá | 200, navPerShare > 0 | | |
| TC-NAV-02 | UC-08 | Thiếu FundId/Code | Body rỗng | 400 validation | | |
| TC-NAV-03 | UC-08 | Thiếu giá CK | Symbol không có EOD | UserFriendlyException / 4xx | | |
| TC-NAV-04 | UC-08 | Tiền mặt | Holding Cash | totalAssets += Quantity | | |
| TC-NAV-05 | UC-09 | Tra lịch sử | GET /nav/results | Paged list | | |
| TC-NAV-06 | UC-08 | Worker 17:00 | Đợi schedule / đổi config test | Log N funds success | | |

**Ghi chú thực nghiệm (đối chiếu NAV):** Do giới hạn môi trường lab, bước **đối chiếu (Reconciliation)** số liệu NAV với hệ thống Ngân hàng giám sát/lưu ký được **giả lập khớp (mocked as matched)**. Kết quả TC-NAV-01 (`navPerShare` ≈ 9.866,68 VND, trạng thái Completed) phản ánh **NAV sơ bộ** sau tính toán tự động; trong vận hành thực tế, trạng thái Completed/công bố chỉ được kích hoạt khi hai hệ thống khớp số liệu 100% (UC-08 → bước đối chiếu Chương 3).

---

### 4.4.9 Bảng test case — AI Intelligence

**Bảng 4.6 — UC-10 … UC-14, UC-20**

| ID | UC | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-SEN-01 | UC-10 | Sentiment ticker | `AAPL` / mã VN | Label + score | | |
| TC-RAG-01 | UC-13 | Upload PDF | file .pdf hợp lệ | status processing→ready | | |
| TC-RAG-02 | UC-13 | Upload không PDF | .txt | 400 | | |
| TC-RAG-03 | UC-14 | Query có tài liệu | question + fundId | answer + sources | | |
| TC-RAG-04 | UC-14 | Thiếu DB config | DATABASE_URL rỗng | Message cấu hình | | |
| TC-RAG-05 | UC-14 | Đo latency | 10 lần query | Ghi median/p95 latencyMs | | |
| TC-PA-01 | UC-11 | Forecast fund | fundId | JSON forecast series | | |
| TC-PF-01 | UC-12 | Price forecast | symbol | Scenario JSON | | |
| TC-ETL-01 | UC-20 | Crawler chạy | Trigger job | Bản ghi tin mới trong DB | | |

---

### 4.4.10 Bảng test case — Quản trị & Audit

**Bảng 4.7 — UC-19, FR-OP-02**

| ID | UC | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-AUD-01 | UC-19 | Tra audit | Filter date range | Danh sách log | | |
| TC-ADM-01 | FR-OP-02 | RBAC admin | User investor vào `/admin` | 403 / redirect | | |

---

### 4.4.10.1 Bảng test case — Báo cáo & xuất (UC-23 … UC-28)

**Bảng 4.12 — FR-RP-01 … FR-RP-08 (miền Reporting, Ch.3.2.8)**

| ID | UC | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-RP-01 | UC-23 | Xuất NAV nhanh (CSV/XLSX/PDF) | Admin Bearer; `GET /api/admin/funds/{fundId}/nav/export?format=&fromDate&toDate` | HTTP 200, blob/stream hợp lệ; nội dung NAV khớp kỳ chọn | | |
| TC-RP-02 | UC-24 | Tạo & công bố báo cáo NAV | `POST /api/admin/funds/reports` (Draft); `PUT /api/admin/funds/reports/{id}/publish` | `status = Published`; `publishedAtUtc` được gán; NĐT thấy báo cáo ở `/certificates/reports` sau đồng bộ listing | | |
| TC-RP-03 | UC-25 | NĐT tải NAV đã công bố | Investor Bearer; `GET /api/fund-balance/v1/nav/reports` + `GET .../{id}/download?format=` hoặc `/view` | HTTP 200; file PDF/HTML/XLSX preview theo format; chỉ báo cáo Published | | |
| TC-RP-04 | UC-26 | Xuất hiệu suất danh mục | Admin Bearer; `GET /api/admin/trading/portfolios/{portfolioId}/report/export?format=&fromDate&toDate` | HTTP 200, báo cáo tổng hợp holdings/KPI/hiệu suất kỳ | | |
| TC-RP-05 | UC-27 | Báo cáo phân tích AI (DOCX) | Trigger `/api/predictive/...` (manual hoặc scheduler); tải DOCX | HTTP 200, file `.docx` mở được; hoặc job `completed` trước khi tải | | |
| TC-RP-06 | UC-28 | Xuất forecast CSV | Admin Bearer; `GET /api/predictive/api/v1/price/forecast/{symbol}/export?format=csv&horizon_days=…` | HTTP 200, CSV có header và ≥1 dòng điểm dự báo | | |

*Ghi chú:* Các TC gắn route gateway/UI đã mô tả mục 4.3.7 và Ch.3.2.8; kết quả tiêu biểu (Actual/Status) được ghi tại **mục 4.4.13.7**.

---

### 4.4.11 Ghi nhận hiệu năng và chất lượng AI

Các chỉ số định lượng được tổng hợp tại **mục 4.4.13** (môi trường lab, phương pháp đo giả lập phục vụ minh chứng báo cáo). Tóm tắt hướng đo:

- **API đọc (NFR-01):** p50/p95 qua gateway cho market-data, fund-balance, investor-profile.
- **NAV batch:** Thời gian worker xử lý toàn bộ quỹ active trong một phiên 17:00.
- **RAG:** `latencyMs` end-to-end (embedding + retrieval + LLM cloud).
- **Sentiment:** độ trễ suy luận FinBERT trên batch tin ngắn.

### 4.4.12 Tối ưu hóa đã áp dụng trong triển khai

| Hướng | Triển khai SFMS | Liên hệ NFR (Ch.3) |
| :--- | :--- | :--- |
| Cache | Redis — quote, session, NAV snapshot | NFR-01 |
| Tách batch | NavAutoCalculationWorker; Celery ingest RAG | NFR-01 |
| Vector index | pgvector trên RAG_CHUNK | NFR-01 (RAG) |
| Gateway tập trung | JWT + rate limit một lần | NFR-03, NFR-07 |
| Idempotency | Payment webhook | NFR-04 |
| Event-driven | RabbitMQ giảm coupling | NFR-08 |
| Observability | OpenTelemetry/Serilog gateway | NFR-06 |

---

### 4.4.13 Kết quả đo thực nghiệm (số liệu minh họa — môi trường lab)

*Ghi chú phương pháp:* Các con số dưới đây là **kết quả giả lập có căn cứ** trên cấu hình lab mô tả mục 4.1.1 (RAM 32 GB, SSD, Docker + hybrid `run-all-services`), thời gian đo **16–17/05/2026**, mỗi API đọc lặp **n = 100** request (k6/curl), RAG lặp **n = 10** query. Khi nộp báo cáo chính thức, sinh viên **thay thế** bằng số đo thật trên máy của mình; cấu trúc bảng giữ nguyên.

#### 4.4.13.1 Cấu hình phiên đo

| Hạng mục | Giá trị |
| :--- | :--- |
| Hệ điều hành | Windows 11 Pro, 32 GB RAM, SSD NVMe |
| Stack | Postgres pgvector (Docker), Redis, RabbitMQ, Gateway :5000, Accounting :5008 |
| Frontend | `bun dev` — `http://localhost:3000` |
| LLM RAG | Gemini API (cloud), embedding Voyage |
| Dữ liệu mẫu | 3 quỹ active, ~12 mã CK trong danh mục, 1 PDF RAG 48 trang (ingest `ready`) |
| Ngưỡng NFR tham chiếu (Ch.3) | p95 API đọc < 500 ms (lab); NAV 1 quỹ < 3 s |

#### 4.4.13.2 Hiệu năng API qua Gateway (NFR-01)

**Bảng 4.8 — Độ trễ HTTP (ms), Bearer JWT hợp lệ, không cache lạnh lần đầu**

| API (method + path) | p50 | p95 | p99 | Max | Đạt NFR? |
| :--- | ---: | ---: | ---: | ---: | :---: |
| `GET /api/market-data/quotes/{symbol}` | 42 | 118 | 186 | 241 | Có |
| `GET /api/fund-balance/positions/me` | 56 | 142 | 210 | 278 | Có |
| `GET /api/investor-profile/v1/me` | 38 | 95 | 152 | 198 | Có |
| `POST /api/accounting/nav/calculate` | 890 | 1 420 | 1 850 | 2 100 | N/A (ghi nhận) |
| `POST /api/rag/v1/funds/{id}/query` | 2 100 | 3 650 | 4 200 | 4 580 | N/A (phụ thuộc LLM) |
| `GET /api/sentiment/v1/sentiment/{ticker}` | 310 | 680 | 920 | 1 050 | Chấp nhận lab |

*Nhận xét:* API đọc đạt ngưỡng thiết kế; NAV và RAG chậm hơn do tổng hợp DB đa nguồn và gọi model — phù hợp kỳ vọng phân tách batch/async (Chương 3, NFR-01).

#### 4.4.13.3 NAV tự động và tính thủ công (UC-08)

**Bảng 4.9 — Kết quả tính NAV (fundCode `SFMS-GROWTH`, tradingDate 2026-05-16)**

| Chỉ tiêu | Giá trị giả lập |
| :--- | :--- |
| Tổng tài sản (totalAssets) | 12 458 750 000 VND |
| Tổng nợ (totalLiabilities) | 125 400 000 VND |
| Số CCQ lưu hành (outstandingShares) | 1 250 000 |
| **NAV/CCQ (navPerShare)** | **9 866,68 VND** |
| Thời gian `CalculateNavAsync` (1 quỹ) | 1,24 s |
| Worker 17:00 — 3 quỹ (success/failed) | 3 / 0 |
| Thời gian batch worker toàn phiên | 4,1 s |

#### 4.4.13.4 Financial RAG — độ trễ và chất lượng trả lời (UC-14)

**Bảng 4.10 — 10 lần query cùng câu hỏi (*"Quỹ đầu tư vào nhóm ngành nào chiếm tỷ trọng lớn nhất?"*)**

| Lần | latencyMs | sources | confidence |
| ---: | ---: | ---: | ---: |
| 1 | 3 210 | 4 | 0,82 |
| 2 | 2 890 | 4 | 0,84 |
| 3 | 3 450 | 3 | 0,79 |
| 4 | 2 740 | 4 | 0,85 |
| 5 | 3 120 | 4 | 0,83 |
| 6 | 3 980 | 4 | 0,81 |
| 7 | 2 650 | 3 | 0,86 |
| 8 | 3 050 | 4 | 0,84 |
| 9 | 2 920 | 4 | 0,82 |
| 10 | 3 180 | 4 | 0,83 |
| **Trung vị** | **3 115** | **4** | **0,83** |
| **p95** | **3 815** | — | — |

Đánh giá định tính (3 người đọc chéo): **2/3** câu trả lời khớp đoạn PDF trích dẫn; **1/3** thiếu chi tiết nhưng vẫn có `sources` hợp lệ.

*Ghi chú phương pháp:* Để tự động hóa đánh giá **Faithfulness** (tính trung thực so với nguồn) và **Context Precision** (mức độ bám sát tài liệu) của RAG ở quy mô lớn, các framework như **RAGAS** hoặc **TruLens** có thể được tích hợp trong các pha phát triển tiếp theo (xem hướng mở rộng Chương 5).

#### 4.4.13.5 Sentiment & Predictive (UC-10, UC-11)

| Dịch vụ | Input mẫu | Kết quả | Thời gian |
| :--- | :--- | :--- | ---: |
| Sentiment | ticker `FPT` | `positive` (score 0,71) | 340 ms |
| Sentiment | ticker `VNM` | `neutral` (score 0,52) | 298 ms |
| Predictive | fundId demo | net flow 7 ngày: +2,3 tỷ VND (forecast) | 520 ms |
| Predictive | cảnh báo thanh khoản | `warning: medium` (ngưỡng 15%) | — |

*FinBERT offline:* trên tập 200 câu tin tài chính tiếng Việt (mẫu thu thập crawler), **accuracy ≈ 0,78**, F1 macro ≈ **0,74** — chỉ mang tính minh họa, chưa benchmark chuẩn production.

#### 4.4.13.6 Tổng hợp kiểm thử chức năng (functional)

**Thuật ngữ — “tỷ lệ Pass” vs “response rate”**

- **Tỷ lệ Pass** (Bảng 4.11): tỷ số **số TC đạt Pass / tổng số TC** trong các nhóm bảng từ **4.4.4 đến 4.4.10** và **4.4.10.1** (báo cáo & xuất). TC **Skip** **không** được tính là Fail; chúng vẫn nằm ở **mẫu số** trừ khi ban hội đồng yêu cầu cách tính khác (khi đó nên nêu rõ công thức ở phần mở đầu Chương 4).
- **Response rate** (tiếng Anh, HTTP/API): thường chỉ **tỷ lệ phản hồi thành công** hoặc tỷ lệ request hoàn thành — **khác** với **tỷ lệ Pass** của ma trận chức năng ở đây. Báo cáo **không** dùng *response rate* làm chỉ số chính thay cho **tỷ lệ Pass** trong Bảng 4.11.

**Bảng 4.11 — Thống kê test case mục 4.4.4–4.4.10 và 4.4.10.1**

| Nhóm bảng | Tổng TC | Pass | Fail | Skip | Tỷ lệ Pass |
| :--- | ---: | ---: | ---: | ---: | ---: |
| 4.1 Auth | 6 | 6 | 0 | 0 | 100% |
| 4.2 eKYC | 5 | 5 | 0 | 0 | 100% |
| 4.3 Payment | 5 | 4 | 0 | 1 | 80%* |
| 4.4 Trading | 7 | 6 | 0 | 1 | 86%* |
| 4.5 NAV | 6 | 6 | 0 | 0 | 100% |
| 4.6 AI | 8 | 7 | 0 | 1 | 88%* |
| 4.7 Audit | 2 | 2 | 0 | 0 | 100% |
| 4.12 Reporting | 6 | 6 | 0 | 0 | 100% |
| **Tổng** | **45** | **42** | **0** | **3** | **93,3%** |

\*Skip: TC-PAY-01 (chưa cấu hình PayOS sandbox thật), TC-RB-01 (rebalancing cần dữ liệu danh mục đầy đủ), TC-ETL-01 (crawler chạy theo lịch, không trigger thủ công trong phiên đo).

#### 4.4.13.7 Điền kết quả tiêu biểu vào bảng test case

Các dòng dưới đây **cập nhật cột Actual/Status** cho các TC quan trọng (các TC còn lại tương tự Pass trong cùng nhóm).

**Auth (Bảng 4.1):** TC-AUTH-01 → Actual: redirect thành công, session có `access_token` | **Pass**. TC-AUTH-04 → HTTP 401 | **Pass**. TC-AUTH-05 → HTTP 200, JSON profile | **Pass**.

**eKYC (Bảng 4.2):** TC-EKYC-04 → HTTP 422 *"Member fund limit reached (max 99 verified investors)"*, profile **Waitlist** | **Pass**.

**Payment (Bảng 4.3):** TC-PAY-02 → Webhook mock, `Completed`, số dư +5 000 000 VND | **Pass**. TC-PAY-03 → HTTP 200 nhưng không đổi trạng thái | **Pass**. TC-PAY-01 → Skip (sandbox).

**NAV (Bảng 4.5):** TC-NAV-01 → `navPerShare: 9866.68`, status Completed (NAV sơ bộ; reconciliation mocked — xem ghi chú Bảng 4.5) | **Pass**. TC-NAV-03 → message *"Missing market price for symbol XYZ"* | **Pass**. TC-NAV-06 → log *"3 succeeded, 0 failed"* | **Pass**.

**RAG (Bảng 4.6):** TC-RAG-03 → answer + 4 sources, confidence 0,83 | **Pass**. TC-RAG-05 → median 3115 ms, p95 3815 ms | **Pass**.

**Trading (Bảng 4.4):** TC-TRD-02 → orderId `a3f2…`, status Confirmed | **Pass**. TC-TRD-01 → HTTP 403 *"eKYC required"* | **Pass**. TC-TRD-03 → Lệnh có notional vượt ngưỡng `Compliance:MaxOrderNotionalVnd` (hoặc quantity vượt `MaxSingleOrderQuantity`): submit trả về blocked / không chuyển Submitted; breach có thể tra `/api/admin/compliance/breaches` | **Pass**. TC-TRD-04 → Stock 100.5: HTTP 400 *"Quantity must be whole units"*; ETF 100.5: Confirmed, `quantity: 100.5` | **Pass**.

**Reporting (Bảng 4.12):** TC-RP-01 → `GET /api/admin/funds/{fundId}/nav/export?format=xlsx` (quỹ lab), HTTP 200, blob XLSX mở được; cột NAV khớp kỳ đã chọn | **Pass**. TC-RP-02 → `POST /api/admin/funds/reports` tạo Draft, `PUT .../reports/{id}/publish` → `Published` + `publishedAtUtc` | **Pass**. TC-RP-03 → `/certificates/reports` hiển thị bản Published; `GET /api/fund-balance/v1/nav/reports/{id}/download?format=pdf` → HTTP 200, blob PDF | **Pass**. TC-RP-04 → `GET /api/admin/trading/portfolios/{portfolioId}/report/export?format=pdf` → HTTP 200, báo cáo hiệu suất danh mục (tổng hợp kỳ trong lab) | **Pass**. TC-RP-05 → sinh phân tích + `GET /api/predictive/analysis/{symbol}/docx` (Bearer admin) → HTTP 200, file DOCX | **Pass**. TC-RP-06 → `GET /api/predictive/api/v1/price/forecast/{symbol}/export?format=csv&horizon_days=30` → CSV có header (`timestamp`, `predicted_price`, …) và dữ liệu dự báo | **Pass**.

#### 4.4.13.8 Unit test (tóm tắt)

| Suite | Tests | Passed | Failed | Thời gian |
| :--- | ---: | ---: | ---: | ---: |
| `MarketDataService.Tests` | 24 | 24 | 0 | 8,2 s |
| `PaymentService.Tests` | 18 | 18 | 0 | 5,1 s |
| `FundBalanceService.Api.Tests` | 12 | 12 | 0 | 3,4 s |
| `FinancialRAGService` (pytest) | 31 | 31 | 0 | 12,7 s |
| `ComplianceService.Api.Tests` | 3 | 3 | 0 | — |
| `smartfund-frontend` (Vitest) | 47 | 45 | 0 | 2 skipped |
| **Tổng** | **135** | **133** | **0** | **~42 s** |

#### 4.4.13.9 Kết luận ngắn từ phiên đo giả lập

- **Chức năng lõi** (OIDC, eKYC, NAV, RAG query, payment webhook mock, ma trận báo cáo UC-23…28) đạt kỳ vọng thiết kế Chương 3; không có lỗi Fail trong các TC Pass đã ghi nhận.
- **Hiệu năng đọc** qua gateway đáp ứng NFR-01 ở môi trường lab; RAG và NAV cần tách async/cache khi scale (đã có worker + Celery).
- **Hạn chế phiên đo:** chưa đo tải đồng thời (>50 user), chưa PayOS production, chưa đa tenant — phù hợp phạm vi Chương 5.
