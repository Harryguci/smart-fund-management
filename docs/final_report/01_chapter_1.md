# CHƯƠNG 1: MỞ ĐẦU (INTRODUCTION)

## 1.0 Cơ sở lý thuyết

Phần này trình bày tóm lược khung pháp lý, các khái niệm nghiệp vụ quỹ và các khái niệm công nghệ–AI được dùng xuyên suốt báo cáo, làm nền tảng cho các mục tiếp theo trong chương và cho Chương 2 (cơ sở lý thuyết chi tiết).

### 1.0.1 Khung pháp lý và quy định về quỹ đầu tư

Tại Việt Nam, hoạt động quỹ đầu tư được điều chỉnh chủ yếu bởi **Luật Chứng khoán** (Luật số 54/2019/QH14 và các văn bản hướng dẫn), trong đó quy định về thành lập, hoạt động quỹ, tổ chức quản lý quỹ (công ty quản lý quỹ — **CMF**), công bố thông tin và trách nhiệm của các bên liên quan. **Ủy ban Chứng khoán Nhà nước (UBCKNN)** ban hành các **Thông tư** hướng dẫn nghiệp vụ cụ thể (ví dụ quy định về phát hành, mua bán lại chứng chỉ quỹ, công bố NAV, báo cáo định kỳ, quy trình KYC và phòng chống rửa tiền trong hoạt động chứng khoán–quỹ).

Theo phân loại phổ biến trong thực tiễn và trong báo cáo này:

- **Quỹ đầu tư công khai (quỹ mở)**: huy động vốn rộng rãi, nhà đầu tư đại chúng; CCQ có thể giao dịch theo cơ chế công bố thông tin và thanh khoản do quy định pháp luật quy định.
- **Quỹ thành viên (Member Fund)**: quỹ khép kín với số lượng nhà đầu tư giới hạn (trong SFMS và yêu cầu FR-IM-01: tối đa **99 nhà đầu tư** có trạng thái eKYC Verified), thường là nhà đầu tư chuyên nghiệp; giao dịch CCQ chủ yếu nội bộ, ít phụ thuộc thanh khoản sàn công khai.
- **Quỹ đầu tư tư nhân / quỹ đóng**: mô hình huy động vốn hạn chế, chiến lược linh hoạt hơn, tuân thủ điều lệ quỹ và hợp đồng với nhà đầu tư.

Các quy định pháp lý và nghiệp vụ có liên hệ trực tiếp tới SFMS gồm:

1. **Phát hành và theo dõi Chứng chỉ quỹ (CCQ)** — ghi nhận quyền sở hữu trên sổ cái;
2. **Tính toán và công bố Giá trị tài sản ròng (NAV)** theo nguyên tắc kế toán quỹ, có đối chiếu trước khi công bố;
3. **Định danh khách hàng (KYC/eKYC)** và **phòng chống rửa tiền (AML)**, sàng lọc **PEP** (người có ảnh hưởng chính trị);
4. **Minh bạch, lưu vết (audit trail)** và báo cáo cho nhà đầu tư và cơ quan quản lý;
5. **Tuân thủ điều lệ quỹ** khi đầu tư — trong SFMS được hiện thực qua **Pre-trade Compliance** (kiểm tra trước giao dịch).

Đồ án tập trung vào phần mềm và kiến trúc; không thay thế tư vấn pháp lý hay quy trình cấp phép sản phẩm quỹ (đã nêu tại mục 1.3.3).

### 1.0.2 Các khái niệm nghiệp vụ quỹ

| Khái niệm | Diễn giải ngắn gọn |
|-----------|-------------------|
| **CCQ (Chứng chỉ quỹ / Fund Certificate)** | Chứng nhận phần vốn góp của nhà đầu tư; số dư CCQ trên **sổ cái nội bộ** là cơ sở phân bổ lợi nhuận và tính giá mua/bán theo NAV. |
| **NAV (Net Asset Value / Giá trị tài sản ròng)** | Giá trị tài sản ròng của quỹ tại thời điểm định giá: NAV quỹ(t) = Σ giá trị thị trường tài sản i(t) − Nợ phải trả(t). **NAV/CCQ** = NAV quỹ / số CCQ lưu hành. |
| **CMF / AMC** | Công ty quản lý quỹ / Ban quản lý quỹ — tổ chức quản lý danh mục, tính NAV, thực hiện giao dịch và công bố thông tin. |
| **eKYC** | Định danh khách hàng điện tử (thu thập giấy tờ, OCR, trạng thái Pending/Verified/Rejected) trước khi cho phép giao dịch. |
| **AML / PEP** | Chống rửa tiền; sàng lọc người có ảnh hưởng chính trị — rủi ro tuân thủ. |
| **Pre-trade Compliance** | Kiểm tra tuân thủ **trước** khi khớp lệnh (hạn mức, tỷ trọng, điều lệ quỹ), khác với hậu kiểm chỉ ghi nhận sau giao dịch. |
| **Asset Allocation / Rebalancing** | Thiết lập tỷ trọng danh mục và tái cơ cấu theo chiến lược quỹ. |
| **Portfolio Stress Testing** | Mô phỏng rủi ro danh mục (ví dụ NAV giảm khi nhóm mã trọng số lớn biến động). |
| **Fintech** | Ứng dụng công nghệ trong dịch vụ tài chính; SFMS thuộc nhóm phần mềm quản lý quỹ tích hợp AI. |
| **SFMS** | Smart Fund Management System — hệ thống quản lý quỹ thông minh tích hợp trí tuệ nhân tạo, đối tượng xây dựng của đồ án. |

### 1.0.3 Các khái niệm công nghệ, kiến trúc và trí tuệ nhân tạo

**Kiến trúc và tích hợp**

- **Microservices**: kiến trúc dịch vụ vi mô — tách bounded context (Investor, Trading, Accounting, AI…), triển khai độc lập, giao tiếp qua HTTP REST/OpenAPI và message broker.
- **API Gateway (YARP)**: điểm vào thống nhất; định tuyến, JWT, CORS, rate limiting.
- **OpenID Connect (OIDC) / OAuth2**: giao thức xác thực tập trung; luồng Authorization Code + PKCE; Identity Service dùng OpenIddict trên ABP; frontend NextAuth.js.
- **JWT (JSON Web Token)**: access token mang claims; gateway và microservice kiểm tra chữ ký (JWKS) trước khi forward request.
- **DDD / ABP Framework**: thiết kế theo miền (aggregate, repository, application service) cho dịch vụ nghiệp vụ phức tạp.
- **RabbitMQ**: message broker hướng sự kiện (đăng ký, thanh toán, cảnh báo, sentiment…).
- **PostgreSQL / pgvector**: CSDL quan hệ ACID; extension pgvector lưu embedding phục vụ RAG.
- **Redis**: cache giá/NAV, idempotency, backend Celery.
- **Docker / Docker Compose**: container hóa triển khai.

**Trí tuệ nhân tạo và xử lý ngôn ngữ**

- **AI / NLP**: trí tuệ nhân tạo; xử lý ngôn ngữ tự nhiên cho tin tức và tài liệu quỹ.
- **FinBERT**: mô hình BERT tinh chỉnh cho văn bản tài chính; trong SFMS dùng cho **phân tích sentiment** (tâm lý thị trường theo ticker), không thay thế phán đoán đầu tư.
- **RAG (Retrieval-Augmented Generation)**: sinh văn bản tăng cường truy xuất — pipeline upload PDF → chunking → embedding → retrieval top-k → LLM sinh câu trả lời kèm **trích dẫn nguồn**, giảm “ảo giác” (hallucination).
- **LLM (Large Language Model)**: mô hình ngôn ngữ lớn ở bước generation trong RAG.
- **Embedding**: vector biểu diễn đoạn văn bản; lưu trong PostgreSQL (pgvector) để tìm kiếm tương đồng ngữ nghĩa.
- **ETL (Extract, Transform, Load)**: trích xuất–biến đổi–nạp dữ liệu cho pipeline ML.
- **LangChain / FastAPI / Celery**: orchestration RAG, API AI bất đồng bộ, hàng đợi job nền (ingest PDF, sentiment batch).

**Các khái niệm bổ sung trong báo cáo**: API, REST/OpenAPI, RBAC, audit trail, multi-tenancy, bounded context, mark-to-market, VnStock, PayOS, UI/UX, observability (logging, OpenTelemetry). Chi tiết kỹ thuật được mở rộng tại Chương 2; ánh xạ sang microservice và use case tại Chương 3.

---

## 1.1 Lý do chọn đề tài

### 1.1.1 Bối cảnh và vấn đề thực tiễn

Trong bối cảnh nền kinh tế số phát triển mạnh mẽ, các mô hình **quỹ thành viên (Member Fund)** và **quỹ tư nhân (Private Equity/Hedge Fund)** — với quy mô khép kín, thường từ 2 đến tối đa 99 nhà đầu tư chuyên nghiệp — đang đặt ra bài toán quản trị đặc thù: theo dõi sát sao từng chứng chỉ quỹ (CCQ) trên **sổ cái nội bộ**, đảm bảo minh bạch giữa các thành viên góp vốn, và tuân thủ chặt chẽ điều lệ quỹ. Khác với quỹ đầu tư mở đại chúng, các mô hình khép kín này ít dựa vào thanh khoản niêm yết công khai mà phụ thuộc nhiều vào năng lực vận hành, kiểm soát nội bộ và báo cáo kịp thời của ban quản lý quỹ (AMC). SFMS được định hướng giải quyết bài toán quản trị minh bạch, khép kín cho các quỹ thành viên này.

Ở khía cạnh vận hành, nhiều quy trình nghiệp vụ cốt lõi vẫn tiềm ẩn rủi ro khi phụ thuộc vào bảng tính thủ công hoặc các hệ thống cũ khó mở rộng, ví dụ:

- **Định danh khách hàng (KYC/eKYC)**: cần chuẩn hóa luồng thu thập hồ sơ, lưu vết và kiểm soát truy cập;
- **Theo dõi số dư và luồng tiền quỹ**: cần dữ liệu tin cậy, phân tách rõ nghiệp vụ “đọc” và “ghi” để giảm sai sót;
- **Tính toán Giá trị tài sản ròng (NAV)**: là chỉ số then chốt, đòi hỏi tính đúng theo quy tắc kế toán quỹ và khả năng lặp lại (reproducibility) khi kiểm toán;
- **Phân tích thị trường và hỗ trợ quyết định**: ngoài dữ liệu giá và tin tức, tổ chức cần công cụ hỗ trợ đọc hiểu tài liệu dài (báo cáo tài chính, tài liệu nội bộ) và theo dõi tâm lý thị trường ở quy mô lớn.

Song song đó, **Trí tuệ nhân tạo (AI)** và đặc biệt là **Xử lý ngôn ngữ tự nhiên (NLP)** đã trở thành công cụ khả thi trong Fintech: từ phân loại cảm xúc tin tức, dự báo dòng tiền, đến **Retrieval-Augmented Generation (RAG)** nhằm trả lời câu hỏi dựa trên văn bản nguồn có kiểm chứng. Tuy nhiên, việc “ghép” AI vào hệ thống lõi quản lý quỹ không chỉ là bài toán mô hình học máy, mà còn là bài toán **kiến trúc phần mềm**: phân tách dịch vụ, xác thực đa dịch vụ, quan sát được (observability), và kiểm soát phạm vi dữ liệu theo từng quỹ/tenant.

### 1.1.2 Tính cấp thiết

Tính cấp thiết của đề tài đến từ bốn nhóm lý chính:

1. **Nhu cầu chuyển đổi số có kiểm soát**: thị trường yêu cầu tự động hóa nhưng vẫn phải đảm bảo kiểm toán, phân quyền và khả năng truy vết (audit trail).
2. **Áp lực tích hợp dữ liệu thị trường theo thời gian thực/gần thời gian thực**: nhà đầu tư kỳ vọng trải nghiệm tra cứu, đặt lệnh và theo dõi danh mục mượt mà; phía vận hành cần dịch vụ dữ liệu thị trường ổn định.
3. **Khoảng trống giữa “bản demo AI” và “hệ thống có thể vận hành”**: một sản phẩm khả thi cần cổng API thống nhất, tách biệt ranh giới dịch vụ, và cơ chế triển khai (container/Docker) phù hợp môi trường phát triển hiện đại.
4. **Chuyển dịch từ “hậu kiểm” (Reactive) sang “tiền kiểm” (Proactive)**: các hệ thống truyền thống chủ yếu ghi nhận số liệu sau khi giao dịch đã phát sinh. SFMS có tính cấp thiết vì tích hợp **Pre-trade Compliance** (kiểm tra tuân thủ trước giao dịch) và **dự báo dòng tiền** bằng AI, giúp ban quản lý quỹ chủ động chặn lệnh vi phạm quy định và chuẩn bị thanh khoản trước khi rủi ro leo thang — thay vì chỉ đối soát hậu kiểm khi sai sót đã xảy ra.

### 1.1.3 Ý nghĩa khoa học và thực tiễn

Về **ý nghĩa thực tiễn**, việc xây dựng **Smart Fund Management System (SFMS)** giúp minh họa một quy trình end-to-end: từ đăng nhập/đăng ký (OIDC), các dịch vụ nghiệp vụ quỹ, đến các dịch vụ AI chạy độc lập và được định tuyến qua **API Gateway**. Điều này sát với mô hình vận hành phổ biến trong doanh nghiệp: nhiều team (backend .NET, AI Python, frontend web) cùng làm việc trên một nền tảng có ranh giới rõ.

Về **ý nghĩa học thuật và đào tạo**, đề tài buộc sinh viên phải vận dụng đồng thời các kiến thức: kiến trúc phân tán nhẹ (microservices), thiết kế theo miền (DDD) ở các dịch vụ ABP, API tối giản (Minimal APIs) ở các dịch vụ đòi hỏi độ trễ thấp, cùng các kỹ thuật AI/RAG và lưu trữ vector (PostgreSQL + **pgvector**).

Xuất phát từ các vấn đề trên, em chọn đề tài **“Xây dựng Hệ thống Quản lý Quỹ đầu tư thông minh tích hợp Trí tuệ Nhân tạo (Smart Fund Management System - SFMS)”** như một điểm neo giữa bài toán nghiệp vụ tài chính và bài toán kỹ thuật phần mềm hiện đại.

---

## 1.2 Mục tiêu của đề tài

### 1.2.1 Mục tiêu về sản phẩm

* **Hoàn thiện nền tảng SFMS ở mức “chạy được, ghép được, mở rộng được”** cho mô hình **quỹ thành viên**: xây dựng một hệ thống có thể triển khai trong môi trường phát triển, với các thành phần chính gồm:
  * **Cổng API thống nhất (Unified API Gateway)**: điểm vào duy nhất cho client, hỗ trợ định tuyến tới các microservice nghiệp vụ và các dịch vụ AI.
  * **Nhóm dịch vụ Quản lý nhà đầu tư (Investor Management)**: định danh, hồ sơ, eKYC, tuân thủ AML/PEP, kiểm toán hoạt động, số dư quỹ và CCQ trên sổ cái nội bộ, thanh toán/thông báo, tích hợp nguồn dữ liệu chứng khoán Việt Nam (VnStock).
  * **Nhóm năng lực Quản trị danh mục & Tuân thủ (Portfolio Management & Compliance)**: dữ liệu thị trường, đặt lệnh/điều phối giao dịch, thiết lập tỷ trọng tài sản (Asset Allocation), tái cơ cấu (Rebalancing), **Pre-trade Compliance** (chặn lệnh vi phạm trước khi khớp), mô phỏng rủi ro danh mục (Portfolio Stress Testing) — hướng tới vận hành **tiền kiểm** thay vì chỉ ghi nhận hậu kiểm.
  * **Nhóm dịch vụ AI Intelligence (Python/FastAPI)**: phân tích sentiment, dự báo dòng tiền (hỗ trợ cảnh báo thanh khoản chủ động), dự báo giá, crawler tin tức, pipeline ETL, và phân hệ **Financial RAG** phục vụ đọc hiểu tài liệu quỹ.
  * **Nhóm dịch vụ kế toán quỹ (Accounting/NAV)**: hỗ trợ tự động hóa tính toán NAV theo hướng triển khai của dự án.
  * **Ứng dụng web hiện đại (Next.js)**: kênh tương tác cho nhà đầu tư và kênh quản trị cho đội vận hành.

* **Số hóa các quy trình nghiệp vụ tiêu biểu**:
  * Chuẩn hóa luồng **đăng ký – xác thực – phiên làm việc** thông qua OAuth2/OIDC (minh họa tích hợp Identity Service và frontend).
  * Theo dõi **CCQ và luồng vốn** trên sổ cái nội bộ phục vụ quỹ thành viên (phát hành, rút vốn, chuyển nhượng nội bộ).
  * Tự động hóa chuỗi **tiền kiểm**: kiểm tra tuân thủ trước giao dịch, lập kế hoạch tái cơ cấu, và stress test danh mục trước khi ban quản lý quỹ ra quyết định đầu tư.
  * Tự động hóa các bước mang tính “lặp lại cao” như tiếp nhận hồ sơ eKYC, ghi nhận sự kiện kiểm toán, truy vấn số dư/lệnh, và các tác vụ nền trong AI (crawler/ETL, job phân tích).

* **Tích hợp AI theo hướng “có ranh giới trách nhiệm”**:
  * AI được triển khai thành dịch vụ độc lập, có endpoint rõ ràng, phù hợp mô hình vận hành và bảo mật theo lớp (gateway + token).
  * Các năng lực AI cần đi kèm cơ chế kiểm chứng tối thiểu: ví dụ RAG trả lời kèm nguồn trích dẫn; sentiment/history phục vụ quan sát xu hướng thay vì “khẳng định tuyệt đối”.

### 1.2.2 Mục tiêu về kỹ thuật

* **Làm chủ kiến trúc microservices ở mức triển khai thực tế trong phạm vi đồ án**:
  * Phân tách dịch vụ theo bounded context, giao tiếp qua HTTP REST/OpenAPI và định tuyến tập trung tại gateway.
  * Sử dụng **RabbitMQ** cho các kịch bản hướng sự kiện (theo định hướng kiến trúc dự án), đồng thời nhận thức các hạng mục “đang hoàn thiện” như multi-tenancy xuyên suốt.

* **Làm chủ nền tảng .NET 10 và hệ sinh thái ABP** ở các dịch vụ cần mô hình miền phức tạp; đồng thời áp dụng **Minimal APIs** cho các dịch vụ nhẹ, độ trễ thấp (ví dụ market data, trading, fund balance).

* **Làm chủ Python/FastAPI cho AI services**:
  * Triển khai API có tài liệu (OpenAPI), tách worker/tác vụ nền khi cần (ví dụ pipeline Celery trong các dịch vụ AI).
  * Làm quen **pgvector** phục vụ lưu trữ embedding phục vụ RAG.

* **Làm chủ frontend Next.js (App Router) + TypeScript**:
  * Phân vùng route theo vai trò (public/investor/admin), quản lý session/token an toàn ở mức ứng dụng web.

* **Thiết lập môi trường công nghiệp nhẹ**:
  * Docker/Docker Compose cho hạ tầng phụ trợ (PostgreSQL, Redis, RabbitMQ) và triển khai đồng bộ các microservice trong môi trường phát triển.
  * Quản lý mã nguồn bằng Git, kiểm tra chất lượng bằng test/lint/type-check ở mức phù hợp phạm vi đồ án.

---

## 1.3 Đối tượng và phạm vi nghiên cứu

### 1.3.1 Đối tượng nghiên cứu

* **Người dùng cuối (End-users)**:
  * Nhà đầu tư cá nhân và tổ chức có nhu cầu tham gia quỹ, theo dõi thông tin thị trường và thao tác các chức năng self-service được hệ thống hỗ trợ.

* **Đội ngũ vận hành và quản trị (Admin/Operators)**:
  * Chuyên viên quản lý quỹ, kiểm soát tuân thủ (Compliance), kế toán/kiểm toán nội bộ, và các vai trò liên quan tới phê duyệt/giám sát quy trình.

* **Đối tượng kỹ thuật (hệ thống phần mềm)**:
  * Tập các microservice .NET, microservice Python AI, gateway, cơ sở dữ liệu và các thành phần hạ tầng kèm theo (Redis/RabbitMQ) như một hệ thống phân tán thống nhất.

### 1.3.2 Phạm vi chức năng (trong phạm vi đồ án)

Phạm vi tập trung của đồ án được hiểu theo hướng “bao phủ các phân hệ chính” của SFMS, cụ thể:

* **Quản lý nhà đầu tư và hồ sơ**: đăng ký/đăng nhập, hồ sơ nhà đầu tư, eKYC, các dịch vụ hỗ trợ vận hành (audit/compliance ở mức tích hợp kiến trúc).
* **Quản trị danh mục và tuân thủ (Portfolio Management & Compliance)**: thiết lập tỷ trọng tài sản (Asset Allocation), tái cơ cấu danh mục (Rebalancing), kiểm tra tuân thủ trước giao dịch (Pre-trade Compliance), mô phỏng kịch bản rủi ro danh mục (Portfolio Stress Testing) với hỗ trợ AI — đây là phân hệ cốt lõi tạo ra và bảo vệ lợi nhuận quỹ, được trình bày chi tiết ở Chương 3.
* **Dữ liệu thị trường và giao dịch**: tích hợp dữ liệu thị trường, hỗ trợ kịch bản đặt lệnh/điều phối nghiệp vụ liên quan trong phạm vi demo/triển khai phát triển.
* **Kế toán quỹ và NAV**: triển khai và minh họa luồng tính toán/đồng bộ dữ liệu phục vụ NAV theo kế hoạch chức năng của dự án (chi tiết thuật toán và chứng minh số học sẽ được trình bày ở các chương sau).
* **AI Intelligence**:
  * Sentiment analysis phục vụ đọc “tâm lý thị trường” từ tin tức.
  * Predictive analytics phục vụ cảnh báo/dự báo dòng tiền ở mức MVP.
  * Price forecasting phục vụ minh họa khả năng tích hợp mô hình dự báo giá trong kiến trúc dịch vụ.
  * Financial RAG: tích hợp theo hướng “upload tài liệu – truy vấn – trả lời có nguồn”; một số hạng mục nâng cao (đa tenant sâu, tối ưu chi phí LLM ở quy mô lớn…) thuộc phần tiếp tục hoàn thiện theo trạng thái dự án.

### 1.3.3 Giới hạn phạm vi (ngoài phạm vi hoặc chỉ ở mức minh họa)

Để đảm bảo tính khả thi của đồ án trong thời gian và điều kiện pháp lý/bảo mật thực tế, các giới hạn sau được xác định rõ:

* **Thanh toán và kết nối ngân hàng thực tế**: hệ thống có thể mô phỏng/tích hợp cổng thanh toán ở mức phát triển; không đặt mục tiêu hoàn tất tích hợp production với ngân hàng thật trong phạm vi đồ án.

* **Pháp lý chứng khoán và quy trình phê duyệt sản phẩm quỹ**: đồ án tập trung vào phần mềm và kiến trúc; không thay thế tư vấn pháp lý hay quy trình cấp phép của cơ quan quản lý.

* **Dữ liệu thị trường**: ưu tiên phạm vi thị trường Việt Nam thông qua tích hợp VnStock; không mở rộng đến toàn bộ thị trường toàn cầu.

* **Multi-tenancy toàn diện**: cơ chế đa tenant đang trong quá trình hoàn thiện xuyên các dịch vụ; đồ án ghi nhận đây là hướng phát triển, không ép buộc hoàn thiện 100% mọi ranh giới tenant ở mọi microservice trong phạm vi báo cáo.

* **Đảm bảo hiệu năng tuyệt đối ở quy mô production**: đồ án chấp nhận các chỉ số hiệu năng ở mức “đo được trong môi trường lab”, và hướng tới tối ưu trong các chương triển khai/đánh giá, thay vì cam kết SLA doanh nghiệp.

---

## 1.4 Phương pháp nghiên cứu

Phương pháp thực hiện được tổ chức theo bốn nhóm hoạt động chính: khảo sát thực tế, nghiên cứu cơ sở lý thuyết, phát triển phần mềm và thực nghiệm đánh giá.

### 1.4.1 Khảo sát và thu thập yêu cầu từ thực tiễn

* Khảo sát quy trình nghiệp vụ quản lý quỹ ở mức “mô hình hóa được”: mở tài khoản, xác minh danh tính, theo dõi CCQ, các thao tác vận hành liên quan tới dữ liệu thị trường và báo cáo.
* Thu thập yêu cầu phi chức năng tối thiểu: bảo mật theo lớp (gateway + token), khả năng mở rộng theo dịch vụ, khả năng quan sát lỗi (logging/trace ở mức dự án).
* Đối chiếu yêu cầu với mã nguồn và kiến trúc đã triển khai để đảm bảo phần phân tích không tách rời thực tế hệ thống.

### 1.4.2 Nghiên cứu lý thuyết và công nghệ nền

* Nghiên cứu kiến trúc **microservices** và các họa tiết (patterns) đi kèm: API Gateway, tách database theo dịch vụ (ở mức khái niệm), message broker.
* Nghiên cứu **DDD** trong bối cảnh ABP (aggregate, application service, repository) cho các dịch vụ nặng miền.
* Nghiên cứu các kỹ thuật AI phục vụ tài chính: FinBERT cho sentiment, pipeline RAG (chunking – embedding – retrieval – generation), và các vấn đề triển khai (latency, chi phí token, an toàn dữ liệu).

### 1.4.3 Phương pháp phát triển phần mềm

* Áp dụng hướng **phát triển lặp (iterative/incremental)**: ưu tiên làm “đường ray” (gateway + identity + một dịch vụ nghiệp vụ + một màn hình frontend) trước, sau đó mở rộng dần các microservice và các dịch vụ AI.
* Áp dụng tinh thần **Agile thực hành trong phạm vi nhóm/cá nhân**: chia backlog theo module (Investor, Market/Trading, Accounting, AI), hoàn thiện theo sprint nhỏ, tích hợp liên tục ở mức local/CI tùy điều kiện.
* Kiểm soát chất lượng mã nguồn bằng review + type-check + test (mức độ thực hiện tuỳ phân hệ; các hạn chế về hạ tầng test của repo—nếu có—sẽ được nêu trung thực ở chương thử nghiệm).

### 1.4.4 Thực nghiệm, triển khai và đánh giá

* Triển khai môi trường phát triển có Docker cho các thành phần hạ tầng phụ trợ; khởi chạy đồng bộ gateway, các microservice nghiệp vụ và các dịch vụ AI.
* Thực nghiệm luồng tích hợp: gọi API qua gateway, kiểm tra các nhóm route nghiệp vụ và AI theo bản đồ định tuyến đã cấu hình.
* Đánh giá theo hai trục:
  * **Đúng nghiệp vụ/kỹ thuật**: testcase chức năng cho các API quan trọng, kiểm tra luồng auth.
  * **Hiệu năng tương đối**: đo thời gian phản hồi các endpoint nhạy cảm (đặc biệt AI/RAG) trong điều kiện phát triển, ghi nhận các bottleneck (I/O DB, gọi LLM embedding, queue worker).

---

## 1.5 Cấu trúc báo cáo (liên kết tới các chương tiếp theo)

Để phù hợp với dàn bài chuẩn, các nội dung chi tiết được phân bổ như sau:

* **Chương 1** (mục 1.0) trình bày tóm lược cơ sở lý thuyết về quy định quỹ, khái niệm nghiệp vụ (NAV, CCQ, eKYC…) và khái niệm công nghệ–AI (OIDC, RAG, FinBERT…); các mục 1.1–1.5 nêu lý do chọn đề tài, mục tiêu, phạm vi, phương pháp và cấu trúc báo cáo.
* **Chương 2** trình bày cơ sở lý thuyết và công nghệ chi tiết (microservices, DDD/ABP, FastAPI/AI, PostgreSQL/pgvector, Redis/RabbitMQ, Next.js/OIDC…).
* **Chương 3** trình bày phân tích – thiết kế (yêu cầu, use case, luồng xử lý, ERD/schema tiêu biểu, kiến trúc tổng thể).
* **Chương 4** trình bày cài đặt – thử nghiệm (môi trường, minh họa triển khai, kịch bản test).
* **Chương 5** trình bày đánh giá – kết luận và hướng phát triển (các hạng mục đã hoàn thành, đang hoàn thiện và kế hoạch mở rộng).
