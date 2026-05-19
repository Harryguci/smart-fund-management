# CHƯƠNG 1: MỞ ĐẦU (INTRODUCTION)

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

* **Chương 2** trình bày cơ sở lý thuyết và công nghệ (microservices, DDD/ABP, FastAPI/AI, PostgreSQL/pgvector, Redis/RabbitMQ, Next.js/OIDC…).
* **Chương 3** trình bày phân tích – thiết kế (yêu cầu, use case, luồng xử lý, ERD/schema tiêu biểu, kiến trúc tổng thể).
* **Chương 4** trình bày cài đặt – thử nghiệm (môi trường, minh họa triển khai, kịch bản test).
* **Chương 5** trình bày đánh giá – kết luận và hướng phát triển (các hạng mục đã hoàn thành, đang hoàn thiện và kế hoạch mở rộng).
