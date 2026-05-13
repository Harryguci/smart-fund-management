# CHƯƠNG 4: CÀI ĐẶT VÀ THỬ NGHIỆM (IMPLEMENTATION & TESTING)

Chương này mô tả **môi trường triển khai**, các bước **cài đặt và minh họa cài đặt chức năng chính** (kèm trích đoạn mã nguồn thực tế trong repo), và **kịch bản kiểm thử** (đơn vị, tích hợp, bảng test case). Nội dung căn cứ `docs/final_report/std_outline.md`, hướng dẫn vận hành `modules/README-RUN-ALL.md`, `index.md`, `smartfund-frontend/README.md` và mã nguồn các dịch vụ Accounting / Financial RAG.

---

## 4.1 Môi trường triển khai

### 4.1.1 Phần cứng (tham chiếu máy phát triển)

| Thành phần | Cấu hình gợi ý | Ghi chú |
| :--- | :--- | :--- |
| CPU | Đa nhân (Intel Core i7 / AMD Ryzen 7 hoặc tương đương) | Docker + nhiều microservice đồng thời |
| RAM | ≥ 16 GB (khuyến nghị 32 GB) | Container Postgres/Redis/RabbitMQ + nhiều tiến trình `dotnet run` + Python |
| Ổ cứng | SSD ≥ 256 GB | Ảnh Docker, restore package NuGet/npm |
| Mạng | Kết nối Internet ổn định | Tải model/package; gọi API thị trường/embedding (nếu cấu hình) |

*Bảng trên mang tính minh họa; sinh viên nên điền đúng cấu hình máy thực tế khi nộp báo cáo.*

### 4.1.2 Phần mềm và công cụ

| Phần mềm | Phiên bản / ghi chú | Vai trò |
| :--- | :--- | :--- |
| Windows 10/11 hoặc Linux | Theo máy lab | Hệ điều hành dev |
| **.NET SDK** | **10.x** | Build/run gateway và microservice .NET |
| **Docker Desktop** | Bản ổn định gần nhất | Postgres, Redis, RabbitMQ |
| **Node.js** | 22+ (theo `smartfund-frontend/README.md`) | Build frontend |
| **pnpm** hoặc **bun** | pnpm 10+ / bun mới | Cài dependency frontend |
| **Python** | **3.11+** | AI services |
| **Poetry** hoặc **uv** | Theo từng service | Cài dependency Python (`poetry install` / `uv sync`) |
| **Git** | 2.x | Quản lý phiên bản mã nguồn |
| **IDE** | Visual Studio 2022 / Rider / VS Code | .NET, Python, TypeScript |
| **DBeaver** hoặc pgAdmin | Tuỳ chọn | Quan sát schema PostgreSQL |
| **HTTPS dev cert** | `dotnet dev-certs https --trust` (một lần) | Gateway/Identity HTTPS local |

### 4.1.3 Biến môi trường và tệp cấu hình quan trọng

- **Frontend:** Sao chép `.env.example` → `.env.local` (nếu repo cung cấp) hoặc tạo `.env.local` theo `smartfund-frontend/README.md` với các biến `NEXT_PUBLIC_API_URL`, `NEXT_PUBLIC_AUTH_AUTHORITY`, `NEXTAUTH_URL`, `NEXTAUTH_SECRET`, `AUTH_CLIENT_SECRET`, v.v.
- **AI / RAG:** `DATABASE_URL`, `VOYAGE_API_KEY`, `GEMINI_API_KEY` hoặc cấu hình LLM self-hosted, `CELERY_BROKER_URL` — theo `modules/AIIntelligence/services/FinancialRAGService/README.md`.
- **Chạy tập dịch vụ:** `modules/run-all-services.bat` (Windows) hoặc `run-all-services.sh` (Linux/macOS); tùy chọn `--infra-only` / `--skip-infra` — theo `modules/README-RUN-ALL.md`.

### 4.1.4 Điểm truy cập sau khi khởi động (tham chiếu)

| Thành phần | URL / cổng |
| :--- | :--- |
| API Gateway (HTTPS) | `https://localhost:5000` |
| Swagger gateway | `https://localhost:5000/swagger` |
| IdentityService (dev) | `https://localhost:44301` (thường gọi qua OIDC) |
| Frontend Next.js | `http://localhost:3000` (theo README frontend) |
| Financial RAG (trực tiếp, dev) | `http://localhost:8001` (khi chạy uvicorn; production qua gateway) |

---

## 4.2 Cài đặt các chức năng chính

### 4.2.1 Quy trình khởi động hệ thống (tổng quan)

1. **Khởi động hạ tầng:** `docker compose` cho Postgres, Redis, RabbitMQ (theo script trong `run-all-services`).
2. **Áp dụng migration / seed** cho từng dịch vụ theo README từng module (lần đầu hoặc khi đổi schema).
3. **Build .NET:** `dotnet build` trên solution/project gateway và các service cần chạy (script Windows dùng `--no-build` nên cần build trước khi expect chạy ổn).
4. **Chạy `run-all-services`:** mỗi dịch vụ một cửa sổ console (Windows) — theo `modules/README-RUN-ALL.md`.
5. **Python venv:** `modules/AIIntelligence/.venv` với `uvicorn`/`celery` sẵn sàng (theo ghi chú script `.bat`).
6. **Frontend:** trong thư mục `smartfund-frontend`:

```bash
cd smartfund-frontend
pnpm install
pnpm dev
```

*(Có thể dùng `bun install` / `bun dev` nếu môi trường đã cấu hình Bun.)*

### 4.2.2 Giao diện người dùng (UI/UX)

Ứng dụng **Next.js 16** tổ chức theo **nhóm route** (public, investor, admin) và UI **Tailwind + Radix** — theo `docs/project_overview.md` và `index.md`.

**Các màn hình nên chụp minh họa khi chèn vào báo cáo Word:**

| STT | Màn hình / luồng | Ghi chú |
| :---: | :--- | :--- |
| 1 | Trang marketing / landing | Giới thiệu SFMS |
| 2 | Đăng nhập OIDC | Form Identity / redirect |
| 3 | Đăng ký nhà đầu tư / chuyên viên | Luồng public registration |
| 4 | Dashboard nhà đầu tư | Số dư, thông báo |
| 5 | eKYC upload | Trạng thái hồ sơ |
| 6 | Admin — quỹ / RAG | Upload PDF, danh sách tài liệu `processing/ready/failed` |
| 7 | Admin — RAG Q&A | Câu trả lời + nguồn + confidence |
| 8 | Sentiment / dashboard AI khác | Theo phạm vi demo |

*(Chèn ảnh chụp màn hình tại các vị trí tương ứng trong bản Word.)*

### 4.2.3 Cài đặt tính toán NAV (AccountingService)

#### a) API kích hoạt tính NAV

`AccountingNavController` expose endpoint `POST api/accounting/nav/calculate`, gọi vào `INavCalculatorService.CalculateNavAsync`:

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

**Ý nghĩa:** tách lớp HTTP khỏi logic tính toán; validate đủ `FundId` hoặc `FundCode` trước khi gọi domain service.

#### b) Logic cốt lõi: định giá tài sản và xử lý thiếu giá

Đoạn sau minh họa vòng lặp holdings: **tiền mặt** cộng thẳng `Quantity`, chứng khoán lấy giá qua `IMarketPriceProvider`; nếu thiếu giá thì log và ném `UserFriendlyException`:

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

Sau đó dịch vụ nạp tổng nợ, xác định **số CCQ lưu hành** theo thứ tự ưu tiên (vị thế chứng chỉ, share class, ước lượng từ summary — phần tiếp theo trong cùng file), rồi tính `navPerShare = (totalAssets - totalLiabilities) / outstandingShares` khi `outstandingShares > 0`.

**Tối ưu / quan sát:** logging cảnh báo giúp định vị mã CK thiếu giá; truy vấn Npgsql trực tiếp trong calculator nhằm kiểm soát batch đọc holdings/liabilities (trade-off: cần cẩn trọng SQL và transaction theo `UnitOfWork`).

### 4.2.4 Cài đặt Financial RAG (FastAPI)

#### a) Định tuyến API nội bộ

Router gắn prefix `/funds` dưới `api_router`; ứng dụng mount `api_router` tại `/api/v1` — endpoint query đầy đủ: **`POST /api/v1/funds/{fund_id}/query`** (xem `app/main.py` và `app/api/v1/router.py`).

#### b) Endpoint query: kiểm cấu hình, gọi `query_fund`, trả về nguồn và disclaimer

Phần đầu hàm (khai báo route, dependency `require_finance_admin`, docstring):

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

Phần gọi `query_fund` và dựng `RagAnswerResponse` (có `latencyMs`, `disclaimer`, `sources`):

```249:277:modules/AIIntelligence/services/FinancialRAGService/app/api/v1/endpoints/rag.py
    started = time.perf_counter()
    async with AsyncSessionLocal() as session:
        answer, confidence, sources = await query_fund(
            fund_id=fund_id,
            tenant_id=current_user.tenant_id,
            question=body.question,
            session=session,
            language=body.language,
        )
    latency_ms = (time.perf_counter() - started) * 1000

    response = RagAnswerResponse(
        answer=answer,
        confidence=round(confidence, 2),
        conversationId=body.conversationId,
        latencyMs=round(latency_ms, 2),
        disclaimer="AI-generated answer. Verify with cited sources before acting.",
        sources=[
            RagSourceItem(
                documentId=doc_id,
                title=doc_title,
                page=page,
                snippet=snippet,
                score=score,
                chunkId=chunk_id,
            )
            for doc_id, doc_title, page, snippet, score, chunk_id in sources
        ],
    )
```

**Ý nghĩa:** (1) `require_finance_admin` bảo vệ route; (2) khi thiếu `DATABASE_URL` hoặc cấu hình AI, API trả về thông điệp rõ ràng thay vì lỗi không kiểm soát (xem các nhánh phía trên trong cùng file); (3) `latencyMs` phục vụ đo hiệu năng trong báo cáo; (4) `disclaimer` và `sources` phục vụ minh bạch RAG.

#### c) Upload PDF và hàng đợi ingest

Cùng file định nghĩa validate PDF, lưu file, tạo bản ghi `processing` và `enqueue` job Celery — phù hợp mô tả pipeline trong README dịch vụ RAG.

### 4.2.5 Xác thực qua Gateway (kiểm thử tích hợp)

Luồng **JWT tại gateway** và forward request đã được mô tả trong `docs/AUTHENTICATION_DATA_FLOW.md`. Khi kiểm thử thủ công:

1. Lấy access token sau đăng nhập NextAuth.
2. Gọi `https://localhost:5000/...` kèm header `Authorization: Bearer <token>`.
3. Quan sát HTTP status: `401/403` khi token sai/thiếu quyền; `200` khi hợp lệ.

---

## 4.3 Kịch bản kiểm thử (Testing)

### 4.3.1 Kiểm thử đơn vị (Unit Test)

| Hạ tầng | Lệnh gợi ý | Phạm vi |
| :--- | :--- | :--- |
| .NET | `dotnet test` trong thư mục project/solution chứa test | Domain/service layer |
| Python (RAG) | `pytest` trong `modules/AIIntelligence/services/FinancialRAGService` | API và mock `query_fund` (xem `tests/test_rag_api.py`) |
| Frontend | `pnpm type-check`, `pnpm lint`, `pnpm test` | TypeScript, lint, Vitest |

**Ghi chú:** Trong một số thời điểm, toàn bộ Vitest có thể bị ảnh hưởng bởi vấn đề hạ tầng test (đã ghi nhận trong `docs/AI/rag/checklist.md`); khi đó báo cáo nên nêu **thực tế** (pass/blocked) trung thực.

### 4.3.2 Kiểm thử tích hợp (Integration)

- **Health:** `GET https://localhost:5000/swagger` mở được; `GET http://localhost:8001/health` khi chạy RAG trực tiếp.
- **NAV:** `POST /api/accounting/nav/calculate` với body `TradingDate`, `FundCode`/`FundId` hợp lệ; kiểm tra JSON `NavCalculationDto`.
- **RAG:** upload PDF qua gateway (prefix `/api/rag/v1/...` theo cấu hình YARP), chờ trạng thái `ready`, sau đó `POST .../query` và đối chiếu `sources.length > 0` khi có tài liệu.

### 4.3.3 Bảng test case — NAV (minh họa)

**Bảng 4.1 — Kiểm thử API tính NAV**

| Test Case ID | Mục tiêu | Đầu vào (Input) | Kết quả mong đợi | Kết quả thực tế (Actual) | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| TC-NAV-01 | Tính NAV thành công khi đủ giá | `FundCode` hợp lệ, `TradingDate` có dữ liệu giá | HTTP 200, `navPerShare` > 0, `status` Completed | *(điền sau khi chạy)* | Pass/Fail |
| TC-NAV-02 | Từ chối khi thiếu FundId và FundCode | Body không có cả hai | HTTP 400, thông báo yêu cầu FundId hoặc FundCode | | Pass/Fail |
| TC-NAV-03 | Lỗi thân thiện khi thiếu giá thị trường | Symbol trong portfolio không có giá ngày chọn | HTTP 4xx / exception có message chứa symbol+date | | Pass/Fail |
| TC-NAV-04 | Tiền mặt không gọi giá | Holding `SecurityType=Cash` | `totalAssets` cộng đúng `Quantity` | | Pass/Fail |

### 4.3.4 Bảng test case — Financial RAG

**Bảng 4.2 — Kiểm thử API RAG**

| Test Case ID | Mục tiêu | Đầu vào | Kết quả mong đợi | Kết quả thực tế (Actual) | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| TC-RAG-01 | Truy vấn khi chưa cấu hình DB | Xóa `DATABASE_URL` hoặc môi trường tương đương | Thông báo cấu hình thiếu, không crash | | Pass/Fail |
| TC-RAG-02 | Truy vấn khi chưa cấu hình embedding/LLM | Thiếu key/provider | Trả lời giải thích thiếu cấu hình AI | | Pass/Fail |
| TC-RAG-03 | Upload không phải PDF | file `.txt` | HTTP 400 “Only PDF…” | | Pass/Fail |
| TC-RAG-04 | Upload file rỗng | PDF < 10 byte | HTTP 400 “empty or invalid” | | Pass/Fail |
| TC-RAG-05 | Query khi đã có tài liệu ready | Câu hỏi tiếng Việt/Anh có trong tài liệu | `answer` khớp ngữ cảnh, `sources` không rỗng | | Pass/Fail |
| TC-RAG-06 | Đo độ trễ | Cùng câu hỏi lặp 10 lần | Ghi `latencyMs` trung vị / p95 | | Đo được |

*Các case TC-RAG-01..02 phản chiếu test `tests/test_rag_api.py` trong repo.*

### 4.3.5 Bảng test case — Gateway & xác thực

**Bảng 4.3 — Kiểm thử bảo vệ route**

| Test Case ID | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- |
| TC-AUTH-01 | Không token gọi API bảo vệ | Bỏ header Authorization | 401 Unauthorized | | |
| TC-AUTH-02 | Token hết hạn | Dùng access token đã exp | 401 hoặc refresh flow | | |
| TC-AUTH-03 | Token hợp lệ | Bearer token sau login | 200 và payload đúng schema | | |

### 4.3.6 Ghi nhận hiệu năng & chất lượng AI (không cứng nhắc con số giả định)

- **RAG:** Sử dụng trường `latencyMs` trong response để ghi nhận thời gian end-to-end từng lần gọi; báo cáo nên nêu **môi trường** (GPU/CPU, local vs remote LLM) vì độ trễ phụ thuộc mạnh vào nhà cung cấp LLM.
- **Sentiment (FinBERT):** Nếu có đánh giá offline, nêu **kích thước tập**, metric (accuracy/F1) và pipeline tiền xử lý; nếu chưa đo, ghi “Chưa đánh giá định lượng trong phạm vi đồ án”.

### 4.3.7 Tối ưu hóa đã xem xét trong triển khai (tóm tắt)

| Hướng tối ưu | Áp dụng trong SFMS |
| :--- | :--- |
| Giảm tải DB | Redis cache cho dữ liệu đọc nhiều; tách batch NAV khỏi request đồng bộ |
| Vector search | pgvector + index phù hợp khối lượng chunk |
| Gateway | Rate limiting, JWT validation tập trung, OpenTelemetry/Serilog để đo trễ theo request |
| RAG | Ingest bất đồng bộ (Celery), tránh block API upload |

---

## 4.4 Kết chương

Chương 4 đã trình bày môi trường triển khai (4.1), các bước cài đặt và minh họa mã nguồn thực cho NAV và RAG (4.2), cùng chiến lược kiểm thử và bảng test case có cột **Kết quả thực tế** để sinh viên điền sau khi chạy thử nghiệm (4.3). Chương 5 sẽ tổng hợp đánh giá đạt được, hạn chế và hướng phát triển.
