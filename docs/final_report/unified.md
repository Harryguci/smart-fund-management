# DANH MỤC HÌNH ẢNH

| Hình | Mô tả |
| :--- | :--- |
| Hình 1.1 | Giao diện trang chủ — cổng công khai (UC-00) |
| Hình 1.2 | Sơ đồ use case — tác nhân Khách |
| Hình 1.3 | Sơ đồ use case — tác nhân Nhà đầu tư |
| Hình 1.4 | Sơ đồ use case — tác nhân Chuyên viên / Quản trị |
| Hình 1.5 | Sơ đồ use case tổng quát |
| Hình 1.7–1.14 | Sơ đồ use case chi tiết (từng ca tiêu biểu) |
| Hình 1.23–1.30 | Biểu đồ hoạt động minh họa luồng tám ca tiêu biểu |
| Hình 1.15–1.19 | Môi trường phát triển |
| Hình 2.1 | DFD mức 0 — Sơ đồ ngữ cảnh |
| Hình 2.2 | BFD mức 1 — Phân rã chức năng |
| Hình 2.3 | DFD mức 1 — Tiến trình và kho dữ liệu |
| Hình 2.4–2.7 | Biểu đồ tuần tự |
| Hình 2.8 | ERD tổng thể hệ thống (quan hệ logic) |
| Hình 2.9–2.16 | ERD theo từng module dữ liệu |
| Hình 2.17 | Kiến trúc triển khai |
| Hình 3.1–3.21 | Giao diện các module — ánh xạ file tại `screenshots/README.md` |

DANH MỤC BẢNG BIỂU

| Bảng | Mô tả |
| :--- | :--- |
| Bảng 1.1–1.8 | Đặc tả tám ca sử dụng tiêu biểu |
| Bảng 1.9 | Danh mục ca sử dụng tổng hợp |
| Bảng 1.22 | Đối chiếu nhóm giải pháp quản lý quỹ trên thị trường và hệ thống |
| Bảng 2.1 | Đặc tả chức năng cơ sở |
| Bảng 2.2–2.3 | Thuộc tính thực thể (tóm tắt) |
| Bảng 2.4 | Ánh xạ module ↔ CSDL logic |
| Bảng 2.5.x | Đặc tả cột các bảng lõi |
| Bảng 3.1–3.12 | Kết quả kiểm thử |
| Bảng 3.8–3.9 | Hiệu năng và NAV mẫu (Chương 3) |

# LỜI MỞ ĐẦU

Trong bối cảnh nền kinh tế số phát triển, các mô hình **quỹ thành viên** và **quỹ tư nhân khép kín** đang đối mặt với bài toán quản trị đặc thù: theo dõi sổ cái nội bộ minh bạch, tuân thủ điều lệ quỹ và tính toán **Giá trị tài sản ròng (NAV)** chính xác. Đề tài này được thực hiện nhằm xây dựng nền tảng quản trị toàn diện, tích hợp **Trí tuệ nhân tạo** hỗ trợ quyết định (không thay thế con người).

Nội dung của đề tài sẽ được chia ra các phần như sau:

**Chương 1: Khảo sát và phân tích đề tài** — trình bày bài toán quản lý quỹ thành viên, khảo sát giải pháp tương tự, sơ đồ ca sử dụng, công nghệ và môi trường phát triển.

**Chương 2: Thiết kế hệ thống** — sơ đồ phân rã chức năng, đặc tả chức năng, biểu đồ tuần tự, mô hình thực thể - liên kết và thiết kế cơ sở dữ liệu.

**Chương 3: Cài đặt chương trình** — mô tả chức năng trên giao diện (mô tả / người thực hiện / thao tác), hình minh họa và đánh giá kiểm thử.

**Kết luận** — tổng kết những gì đã thực hiện, đánh giá sản phẩm và hướng phát triển.

# CHƯƠNG 1: KHẢO SÁT VÀ PHÂN TÍCH ĐỀ TÀI

Chương đầu tiên của đồ án đặt ra các mục tiêu và yêu cầu cần có của hệ thống, phân tích quy trình nghiệp vụ quản lý quỹ thành viên để xây dựng các module phù hợp với bài toán.

## 1.1 Mục tiêu và phạm vi của đồ án

### 1.1.1 Lý do chọn đề tài

#### Bối cảnh và vấn đề thực tiễn

Trong bối cảnh nền kinh tế số phát triển mạnh mẽ, các mô hình **quỹ thành viên (Member Fund)** và **quỹ tư nhân (Private Equity / Hedge Fund)** — với quy mô khép kín, thường từ **2 đến tối đa 99 nhà đầu tư** chuyên nghiệp — đang đặt ra bài toán quản trị đặc thù:

- Theo dõi sát sao từng **Chứng chỉ quỹ (CCQ)** trên **sổ cái nội bộ**, đảm bảo minh bạch giữa các thành viên góp vốn;
- Tuân thủ chặt chẽ **điều lệ quỹ** và quy định pháp luật về quỹ thành viên;
- Tính toán **Giá trị tài sản ròng (NAV)** chính xác, có thể kiểm toán và lặp lại (reproducibility).

Khác với **quỹ đầu tư mở đại chúng**, các mô hình khép kín ít dựa vào thanh khoản niêm yết công khai mà phụ thuộc nhiều vào năng lực vận hành, kiểm soát nội bộ và báo cáo kịp thời của **ban quản lý quỹ (AMC)**. Hệ thống được định hướng giải quyết bài toán quản trị minh bạch, khép kín cho các quỹ thành viên này.

Ở khía cạnh vận hành, nhiều quy trình nghiệp vụ cốt lõi vẫn tiềm ẩn rủi ro khi phụ thuộc vào **bảng tính thủ công** hoặc **phần mềm nguyên khối (monolith)** khó mở rộng:

| Quy trình | Rủi ro khi vận hành thủ công / hệ thống cũ |
| :--- | :--- |
| **eKYC / KYC** | Hồ sơ rời rạc, khó lưu vết, kiểm soát truy cập yếu |
| **Số dư CCQ & luồng tiền** | Dữ liệu không nhất quán giữa “đọc” và “ghi” |
| **Tính NAV** | Sai sót khi tổng hợp thủ công; khó truy vết nguồn giá |
| **Phân tích & báo cáo** | Đọc PDF dài thủ công; không theo dõi sentiment quy mô lớn |

Song song đó, **Trí tuệ nhân tạo (AI)** và **Xử lý ngôn ngữ tự nhiên (NLP)** đã trở thành công cụ khả thi trong Fintech: phân loại cảm xúc tin tức (FinBERT), dự báo dòng tiền, **Retrieval-Augmented Generation (RAG)** trả lời câu hỏi dựa trên văn bản nguồn có kiểm chứng. Tuy nhiên, việc tích hợp AI vào hệ thống lõi quản lý quỹ không chỉ là bài toán mô hình học máy, mà còn là bài toán **kiến trúc phần mềm**: phân tách dịch vụ, xác thực đa dịch vụ, quan sát được (observability), kiểm soát phạm vi dữ liệu theo quỹ.

#### Tính cấp thiết

Tính cấp thiết của đề tài đến từ **bốn nhóm lý do** chính:

1. **Nhu cầu chuyển đổi số có kiểm soát:** thị trường yêu cầu tự động hóa nhưng vẫn phải đảm bảo kiểm toán, phân quyền và **audit trail** (lưu vết thao tác bất biến).
2. **Áp lực tích hợp dữ liệu thị trường:** nhà đầu tư kỳ vọng tra cứu, đặt lệnh và theo dõi danh mục mượt mà; vận hành cần dịch vụ dữ liệu thị trường ổn định (ưu tiên **thị trường Việt Nam** qua VnStock).
3. **Khoảng trống “demo AI” và “hệ thống vận hành”:** sản phẩm khả thi cần **API Gateway** thống nhất, ranh giới microservice rõ, triển khai **Docker** trong môi trường phát triển hiện đại.
4. **Chuyển dịch từ hậu kiểm sang tiền kiểm:** hệ thống truyền thống chủ yếu ghi nhận sau khi giao dịch đã phát sinh. Hệ thống **kiểm tra hợp lệ lệnh** (eKYC, quy tắc số lượng) trước khi ghi nhận và tích hợp **dự báo dòng tiền** bằng AI — giúp AMC chủ động chuẩn bị thanh khoản thay vì chỉ đối soát khi sai sót đã xảy ra.

#### Ý nghĩa khoa học và thực tiễn

**Ý nghĩa thực tiễn:** Xây dựng hệ thống minh họa quy trình **end-to-end**: đăng ký/đăng nhập (OIDC) → eKYC → giao dịch CCQ → NAV → truy vấn RAG, qua **một cổng API** thống nhất — sát mô hình vận hành doanh nghiệp khi nhiều team (.NET, Python AI, frontend) cùng phát triển.

**Ý nghĩa học thuật:** Vận dụng kiến trúc phân tán (microservices), thiết kế theo miền (DDD) trên ABP, API tối giản (Minimal APIs) cho dịch vụ độ trễ thấp, kỹ thuật **RAG** và **pgvector** trong bối cảnh tài chính.

Xuất phát từ các vấn đề trên, đề tài **“Xây dựng Hệ thống Quản lý Quỹ đầu tư thông minh tích hợp Trí tuệ Nhân tạo”** được lựa chọn như điểm neo giữa bài toán nghiệp vụ tài chính và bài toán kỹ thuật phần mềm hiện đại.

### 1.1.2 Mục tiêu của đề tài

Đề tài **“Xây dựng Hệ thống Quản lý Quỹ đầu tư thông minh tích hợp Trí tuệ Nhân tạo”** nhằm xây dựng một **nền tảng quản lý quỹ thành viên** hiện đại, đáp ứng đầy đủ nhu cầu **vận hành, kiểm soát và báo cáo** của ban quản lý quỹ, đồng thời mang lại **tiện ích self-service** cho nhà đầu tư. Ngoài các nghiệp vụ cốt lõi (định danh, giao dịch chứng chỉ quỹ, tính giá trị tài sản ròng, tuân thủ), hệ thống còn hướng tới **tự động hóa quy trình** và **ứng dụng trí tuệ nhân tạo** để nâng cao hiệu quả kinh doanh, giảm sai sót thủ công và tăng minh bạch thông tin.

**Nhu cầu thực tế**

- Nhu cầu quản trị quỹ khép kín (tối đa 99 nhà đầu tư chuyên nghiệp) ngày càng đòi hỏi **sổ cái nội bộ tin cậy**, **tính NAV đúng kỳ** và **báo cáo kịp thời** thay vì phụ thuộc bảng tính rời rạc.
- Việc xây dựng một hệ thống thống nhất giúp công ty quản lý quỹ **đáp ứng nhanh** thao tác của nhà đầu tư (đăng ký, nộp hồ sơ định danh, theo dõi số dư, tải báo cáo) và **tối ưu quy trình nội bộ** (duyệt hồ sơ, kiểm tra trước giao dịch, công bố NAV).

**Giá trị vận hành và tính cạnh tranh**

- **Chuyển từ hậu kiểm sang tiền kiểm:** kiểm tra hợp lệ lệnh (eKYC, quy tắc số lượng) **trước khi** ghi nhận, hạn chế sai sót điều lệ quỹ đã phát sinh hậu quả.
- **Tự động hóa tính NAV cuối phiên:** giảm thời gian tổng hợp thủ công, tăng khả năng **truy vết** từng khoản mục khi đối chiếu và kiểm toán.
- Tuân thủ **quy mô và điều lệ quỹ thành viên** (bao gồm giới hạn số nhà đầu tư theo quy định) được AMC đảm bảo qua quy trình vận hành và kiểm soát nội bộ.
- **Trải nghiệm thống nhất** trên một cổng thông tin: nhà đầu tư và đội vận hành cùng làm việc trên dữ liệu nhất quán, hạn chế lệch số giữa các kênh.

**Tính sáng tạo và ứng dụng trí tuệ nhân tạo**

- Ứng dụng AI theo hướng **hỗ trợ quyết định**, không thay thế vai trò quản lý quỹ: đọc hiểu **báo cáo PDF dài** bằng hỏi–đáp có trích dẫn nguồn; theo dõi **tâm lý thị trường** qua tin tức; **dự báo dòng tiền** phục vụ chủ động thanh khoản.
- Góp phần giảm tải công việc lặp (đọc báo cáo, tổng hợp tin) để chuyên viên tập trung phân tích chiến lược và giám sát rủi ro.

**Mục tiêu ứng dụng theo nhóm người dùng**

| Đối tượng | Mục tiêu ứng dụng | Hiệu quả mong đợi |
| :--- | :--- | :--- |
| **Nhà đầu tư** | Tham gia quỹ trực tuyến: đăng ký, định danh điện tử, theo dõi số dư chứng chỉ quỹ, nạp vốn, đặt lệnh trong phạm vi cho phép, nhận thông báo và **tải báo cáo NAV đã công bố** | Minh bạch tài sản; giảm phụ thuộc email/điện thoại cho thao tác thường xuyên |
| **Ban quản lý quỹ (AMC)** | Vận hành danh mục, tính và công bố giá trị tài sản ròng, xuất báo cáo, tra cứu nhật ký kiểm toán, sử dụng công cụ trí tuệ nhân tạo trên console quản trị | Rút ngắn chu kỳ báo cáo; kiểm soát rủi ro và tuân thủ chủ động hơn |
| **Kiểm toán & kiểm soát** | eKYC, ghi nhận hành động quan trọng, kiểm tra hợp lệ lệnh cơ bản | Giảm rủi ro pháp lý và vận hành; có căn cứ truy vết khi thanh tra |

**Mục tiêu chức năng tổng hợp**

Hệ thống cần đảm bảo các nhóm nghiệp vụ sau hoạt động xuyên suốt, phục vụ mô hình **quỹ thành viên** tại thị trường Việt Nam:

1. **Quản lý nhà đầu tư:** mở tài khoản, hồ sơ, xác minh định danh điện tử, theo dõi số dư chứng chỉ quỹ và luồng tiền cá nhân.
2. **Quản lý tài sản danh mục:** theo dõi vị thế theo mã, sổ tiền mặt danh mục, định giá và xuất báo cáo danh mục phục vụ ban quản lý quỹ.
3. **Quản lý tiền:** **tiền vào** qua nạp PayOS (webhook); **tiền ra** đối với nhà đầu tư chủ yếu qua **bán chứng chỉ quỹ**; luồng **góp/rút vốn** cấp danh mục do chuyên viên ghi nhận trên console.
4. **Thị trường và giao dịch:** tra cứu giá, tin thị trường trong nước; ghi nhận lệnh mua/bán, phát hành/rút chứng chỉ quỹ theo quy tắc từng loại tài sản.
5. **Kiểm toán và kiểm soát:** kiểm tra hợp lệ lệnh (eKYC, quy tắc số lượng), lưu vết thao tác phục vụ kiểm tra nội bộ.
6. **Kế toán, công nợ và định giá:** quản lý khoản **phải trả** (phí quản lý, phí khác), tính giá trị tài sản ròng (tổng tài sản trừ nợ), đối chiếu trước công bố, phát hành báo cáo cho nhà đầu tư.
7. **Trí tuệ nhân tạo hỗ trợ:** phân tích tin tức, dự báo dòng tiền, hỗ trợ đọc hiểu tài liệu quỹ — luôn gắn với **nguồn dữ liệu kiểm chứng** và quyền phê duyệt của con người.

**Hiệu quả tổng thể cần đạt**

- **Về nghiệp vụ:** quy trình quỹ được số hóa, có thể mô tả bằng ca sử dụng và kiểm thử; dữ liệu chứng chỉ quỹ, NAV và báo cáo **nhất quán** trên toàn hệ thống.
- **Về kinh tế – vận hành:** giảm chi phí xử lý thủ công (nhập liệu, đối soát tay, đọc báo cáo dài); giảm rủi ro sai sót định giá và vi phạm hạn mức.
- **Về trải nghiệm:** nhà đầu tư và AMC có kênh tương tác rõ ràng, thông tin công bố **đúng thời điểm** và **đúng đối tượng** (ví dụ chỉ báo cáo NAV trạng thái đã công bố mới cho phép tải về).

*Chi tiết công nghệ triển khai và kiến trúc phần mềm được trình bày tại Chương 2; kết quả cài đặt, giao diện và thử nghiệm tại Chương 3.*

### 1.1.3 Đối tượng và phạm vi nghiên cứu

#### Đối tượng nghiên cứu

| Nhóm | Đối tượng | Vai trò nghiệp vụ |
| :--- | :--- | :--- |
| Người dùng | **Nhà đầu tư** cá nhân/tổ chức | Tham gia quỹ, self-service: eKYC, lệnh, ví, báo cáo |
| Người dùng | **Ứng viên chuyên viên quỹ** | Đăng ký nội bộ, chờ admin phê duyệt |
| Vận hành | **Quản trị viên / Chuyên viên quỹ** | NAV, trading, AI, audit |
| Hệ thống ngoài | **Nguồn thị trường, PayOS, LLM** | Dữ liệu giá, webhook thanh toán, embedding/LLM |

#### Phạm vi chức năng (trong đồ án)

- **Quản lý nhà đầu tư:** đăng ký/đăng nhập, hồ sơ, eKYC, nhật ký kiểm toán;
- **Quản lý tài sản danh mục:** vị thế theo mã (`positions`), sổ tiền mặt danh mục (`cash_ledger`), holdings kế toán; màn hình quản trị **Danh mục / Holdings** và định giá phục vụ báo cáo;
- **Quản trị danh mục & giao dịch:** đặt lệnh (kiểm tra eKYC và quy tắc số lượng trong dịch vụ giao dịch);
- **Thị trường & giao dịch:** tích hợp dữ liệu VN, đặt lệnh trong phạm vi demo/phát triển;
- **Quản lý tiền — tiền vào:** nạp qua **PayOS** (VietQR / cổng thanh toán, webhook có chữ ký, idempotency); cập nhật ví và phát hành chứng chỉ quỹ;
- **Quản lý tiền — tiền ra:** nhà đầu tư **bán chứng chỉ quỹ** (không có API rút PayOS production trong đồ án); chuyên viên ghi **luồng tiền danh mục** (góp vốn / rút vốn — `CapitalContribution` / `CapitalWithdrawal`) trên console;
- **Quản lý công nợ:** tạo, sửa, đánh dấu đã trả các khoản **phải trả** (`Liabilities`); trích phí theo lịch; ảnh hưởng `total_liabilities` khi tính NAV;
- **Kế toán NAV:** luồng tính/đồng bộ NAV (chi tiết thuật toán ở Chương 2–3);
- **Trí tuệ nhân tạo:** phân tích tâm lý thị trường, hỏi–đáp tài liệu quỹ (công khai và quản trị), dự báo dòng tiền và dự báo giá trên console quản trị.

#### Giới hạn phạm vi

| Giới hạn | Mô tả |
| :--- | :--- |
| Thanh toán ngân hàng production | Đã tích hợp PayOS (sandbox); chưa dùng key production trong repo |
| Pháp lý sản phẩm quỹ | Phần mềm không thay tư vấn pháp lý / cấp phép SSC |
| Thị trường | Ưu tiên VN (VnStock); không toàn cầu |
| Multi-tenancy | Đang hoàn thiện; không 100% xuyên 18 service |
| Hiệu năng | Chỉ số lab; không cam kết SLA doanh nghiệp |
| Đối chiếu lưu ký | Chưa triển khai |
| Rút tiền PayOS trực tiếp | Chỉ triển khai **nạp** (Deposit); enum Withdrawal trong Payment chưa có luồng API end-to-end — tiền ra qua bán CCQ và luồng danh mục |



## 1.2 Khảo sát hệ thống quản lý quỹ tương tự

Mục này khảo sát **các nhóm giải pháp phần mềm và quy trình vận hành** đang được dùng trong quản lý quỹ — từ mô hình thủ công, nền tảng quốc tế, đến kênh số hóa tại Việt Nam — rồi rút ra **khoảng trống** mà hệ thống nhắm tới (quỹ thành viên khép kín, tiền kiểm, AI có kiểm chứng).

### 1.2.1 Mục tiêu và phương pháp khảo sát

**Mục tiêu khảo sát:**

- Nắm **phân loại sản phẩm** trên thị trường (OMS/PMS, fund administration, cổng nhà đầu tư, fintech AI);
- Đối chiếu **chuỗi nghiệp vụ cốt lõi**: onboarding → giao dịch CCQ → NAV → báo cáo → tuân thủ;
- Xác định **điểm mạnh/yếu** của từng nhóm so với bài toán **quỹ thành viên 2–99 nhà đầu tư**;
- Làm cơ sở chọn phạm vi chức năng hệ thống (không sao chép toàn bộ nền tảng doanh nghiệp hạng nặng).

**Phương pháp:** tổng hợp tài liệu công khai của nhà cung cấp phần mềm quỹ, tài liệu nghiệp vụ nội bộ dự án (`docs/business/`), quy định về quỹ đầu tư tại Việt Nam, và đối chiếu với kiến trúc mã nguồn hệ thống đã triển khai. Khảo sát **không** đánh giá chi phí license hay triển khai production của từng vendor — chỉ phân tích **khả năng nghiệp vụ và mô hình kiến trúc**.

### 1.2.2 Phân loại giải pháp trên thị trường

Trên thị trường, phần mềm phục vụ quản lý quỹ thường được nhóm theo **vai trò trong chuỗi giá trị**, không phải một sản phẩm đơn lẻ:

| Nhóm | Vai trò chính | Đối tượng sử dụng |
| :--- | :--- | :--- |
| **A — OMS / PMS** (Order & Portfolio Management) | Ra lệnh, khớp lệnh, theo dõi vị thế, tái cơ cấu danh mục | Trader, PM, risk |
| **B — Fund Administration / Transfer Agency** | Tính NAV, đăng ký CCQ, đối chiếu custodian, báo cáo nhà đầu tư | Kế toán quỹ, ops |
| **C — Tuân thủ & rủi ro** | AML/PEP, hạn mức, kiểm tra trước/sau lệnh, stress test | Cán bộ tuân thủ |
| **D — Cổng nhà đầu tư / phân phối** | Self-service: xem NAV, mua/bán CCQ, nộp hồ sơ | Nhà đầu tư cá nhân |
| **E — Dữ liệu thị trường & nghiên cứu** | Giá EOD, tin, báo cáo phân tích | Toàn hệ thống |
| **F — Nền tảng tích hợp / “data hub”** | Hợp nhất dữ liệu đa nguồn, workflow doanh nghiệp | CIO, IT doanh nghiệp |

Một tổ chức quản lý quỹ lớn thường **tích hợp nhiều nhóm** qua interface file/API; quỹ nhỏ hoặc quỹ thành viên mới thành lập thường bắt đầu bằng **B + Excel** hoặc **một suite monolith** chưa tách miền.

### 1.2.3 Hệ thống quốc tế tiêu biểu

Các nền tảng sau đại diện cho **phân khúc doanh nghiệp** (institutional), được tham chiếu rộng rãi trong tài liệu ngành quản lý tài sản:

| Hệ thống / nhà cung cấp | Phạm vi nghiệp vụ nổi bật | Điểm mạnh | Hạn chế đối với bài toán đồ án |
| :--- | :--- | :--- | :--- |
| **Charles River IMS** (State Street) | OMS, PMS, compliance, báo cáo danh mục | Workflow đặt lệnh chuẩn institutional; tích hợp broker | Chi phí và độ phức tạp triển khai cao; không tập trung quỹ thành viên VN 99 NĐT |
| **Bloomberg AIM** | Portfolio, order, risk, dữ liệu Bloomberg | Dữ liệu thị trường đồng bộ mạnh | Phụ thuộc hệ sinh thái terminal; AI generative không phải lõi |
| **SimCorp Dimension** | Fund accounting, NAV, reporting đa quỹ | Chuỗi NAV–reporting trưởng thành | Triển khai dài, tùy biến nặng; ít phù hợp lab đồ án |
| **BlackRock Aladdin** | Risk, portfolio, operations, data platform | Nhìn toàn danh mục đa tài sản | Nền tảng “all-in-one” cho quy mô asset khổng lồ; vượt phạm vi đồ án |
| **SS&C / BNY Mellon (Fund services)** | Fund admin, transfer agency, NAV outsourcing | Quy trình đối chiếu custodian chuẩn | Mô hình thuê ngoài dịch vụ, ít minh họa kiến trúc microservice cho sinh viên |

**Nhận xét chung:** Nhóm A–F quốc tế giải quyết tốt **quy mô, tuân thủ và đối chiếu NAV** ở tổ chức lớn, nhưng:

- Triển khai theo **dự án tích hợp** (12–36 tháng), phụ thuộc đội chuyên gia vendor;
- **AI hỏi–đáp tài liệu quỹ (RAG)** và **sentiment real-time** thường là module bổ sung hoặc bên thứ ba, chưa gắn chặt OIDC self-service cho quỹ thành viên nhỏ;
- Không tự động hóa giới hạn số nhà đầu tư theo điều lệ quỹ thành viên Việt Nam — thường cần kiểm soát thủ công hoặc tùy biến.

### 1.2.4 Thực trạng thị trường Việt Nam

Tại Việt Nam, chuỗi quản lý quỹ thường chia **hai tầng**:

**Tầng 1 — Quỹ đầu tư mở đại chúng (retail):** Các công ty quản lý quỹ (CMF) vận hành quỹ mở với số lượng nhà đầu tư lớn, CCQ phân phối qua ngân hàng/CTCK. Kênh số hóa thường gồm:

- **Website/ứng dụng đặt lệnh** của CMF hoặc đại lý phân phối: tra cứu NAV công bố, đăng ký mua thêm/rút CCQ theo quy trình T+;
- **Core back-office** (thường là suite nội bộ hoặc giải pháp thuê ngoài): tính NAV, kết xuất báo cáo gửi **Ủy ban Chứng khoán Nhà nước (UBCKNN)**, đối chiếu ngân hàng giám sát;
- **eKYC** ngày càng bắt buộc theo hướng dẫn định danh điện tử, nhưng tích hợp **không thống nhất** giữa các CMF.

**Tầng 2 — Quỹ thành viên / quỹ hạn chế nhà đầu tư:** Quy mô nhỏ (2–99 nhà đầu tư chuyên nghiệp), CCQ **không giao dịch công khai** trên sàn. Thực tế vận hành thường gặp:

| Hiện trạng | Hệ quả vận hành |
| :--- | :--- |
| Sổ cái CCQ trên **Excel + email** | Khó audit, dễ lệch số khi nhiều người sửa |
| NAV tổng hợp **thủ công** từ file giá | Chậm, khó truy vết nguồn giá từng mã |
| Tuân thủ **hậu kiểm** | Lệnh vi phạm điều lệ chỉ phát hiện sau khi khớp |
| Báo cáo PDF **đọc thủ công** | AMC mất thời gian tổng hợp trước họp nhà đầu tư |
| Tích hợp thị trường VN **rời rạc** | Giá cổ phiếu lấy từ nhiều nguồn (file, API riêng) |

Hệ thống định vị **lấp khoảng trống tầng 2**: một nền tảng **thống nhất** cho sổ cái nội bộ, NAV, kiểm soát lệnh cơ bản và AI hỗ trợ đọc báo cáo — trong phạm vi triển khai lab có kiểm soát.

**So sánh với fintech chứng khoán Việt Nam (tiêu biểu):** Các ứng dụng giao dịch chứng khoán (mobile trading, robo-advisory đơn giản) mạnh về **UX retail** và **báo giá real-time**, nhưng **không** thay thế fund administration: thiếu sổ cái CCQ nội bộ, workflow duyệt eKYC cho quỹ thành viên, chuỗi NAV–đối chiếu–publish báo cáo theo kỳ quỹ. Hệ thống **không** cạnh tranh trực tiếp app trading retail mà **bổ sung lớp quản trị quỹ**.

### 1.2.5 Mô hình vận hành thủ công và phần mềm nguyên khối

**Mô hình 1 — Thủ công (Spreadsheet-centric):** PM gửi file đặt lệnh; kế toán quỹ nhập khớp lệnh vào Excel; NAV tính bằng công thức sheet; báo cáo Word/PDF soạn tay. Ưu điểm: chi phí ban đầu thấp. Nhược điểm: **không scale**, audit trail yếu, dễ sai khi thay đổi nhân sự.

**Mô hình 2 — Monolith nội bộ / ERP mở rộng:** Một codebase (hoặc ERP tài chính) gồm user, lệnh, số dư, NAV. Ưu điểm: triển khai nhanh trong một tổ chức. Nhược điểm: **khó tách AI** (Python) và **khó mở rộng** theo team; thêm module eKYC/RAG dễ làm “phình” coupling.

**Mô hình 3 — Tích hợp đa sản phẩm (best-of-breed):** OMS riêng + fund admin riêng + cổng NĐT riêng. Ưu điểm: chuyên sâu từng miền. Nhược điểm: **chi phí tích hợp** và **đồng bộ master data** (nhà đầu tư, mã CK, số CCQ).

Hệ thống chọn **microservices có gateway** — nằm giữa mô hình 2 và 3 ở quy mô lab: tách miền rõ (Identity, Trading, AI…) nhưng vẫn **một frontend** và **một điểm vào API** cho trải nghiệm thống nhất.

### 1.2.6 Bảng đối chiếu chức năng (Bảng 1.22)

*Bảng 1.22 — Đối chiếu nhóm giải pháp thị trường và định hướng của hệ thống*

| Tiêu chí | Thủ công / Excel | Suite quốc tế (A–F) | Cổng fintech retail VN | **Hệ thống (đồ án)** |
| :--- | :---: | :---: | :---: | :---: |
| Sổ cái CCQ nội bộ | Thủ công | Có (fund admin) | Không trọng tâm | **Có** (FundBalance) |
| Giới hạn 99 NĐT Verified | Thủ công | Cấu hình | Không áp dụng | **Chưa triển khai** |
| eKYC + workflow duyệt | Rời / giấy | Có | Một phần | **Có** (EkycService) |
| Kiểm tra hợp lệ lệnh (eKYC, quy tắc số lượng) | Hiếm | Có (mạnh) | Hạn chế | **UC-05, FR-TR** |
| NAV EOD + breakdown mã | Thủ công | Có (chuẩn) | Chỉ xem công bố | **UC-08 tự động** |
| Đối chiếu custodian | Email/file | Chuẩn nghiệp | N/A | **Chưa triển khai thật** |
| Cổng NĐT self-service | Email | Tùy triển khai | Mạnh (retail) | **Next.js investor** |
| Dữ liệu thị trường VN | File/API lẻ | Vendor quốc tế | Mạnh | **VnStock tích hợp** |
| RAG báo cáo PDF quỹ | Không | Module riêng / bên thứ ba | Không | **UC-13/14 + nguồn** |
| Tâm lý thị trường / dự báo | Không | Add-on | Tin tức đơn giản | **UC-10, UC-11, UC-12** |
| Kiến trúc mở rộng AI | Không | Khó tùy biến | API đóng | **FastAPI tách + gateway** |
| Chi phí / độ phức tạp | Thấp – rủi ro cao | Rất cao | Trung bình | **Lab, mã nguồn mở** |

### 1.2.7 Vai trò phần mềm quản lý quỹ trong chuỗi nghiệp vụ

Dù triển khai theo mô hình nào, phần mềm quản lý quỹ đều phải phục vụ bốn trụ cột:

| Hoạt động | Mô tả nghiệp vụ |
| :--- | :--- |
| Ghi nhận quyền sở hữu | Theo dõi **CCQ**, số dư, lịch sử mua/bán/rút trên **sổ cái nội bộ** |
| Kiểm soát & kiểm toán | eKYC, phân quyền, **audit trail** bất biến |
| Định giá & kế toán | Tính **NAV** — chỉ số trung tâm cho giá giao dịch CCQ |
| Thông tin thị trường | Dữ liệu giá, tin tức; hỗ trợ AMC giám sát danh mục |

**Đặc thù quỹ thành viên (2–99 NĐT chuyên nghiệp):** CCQ thường **không niêm yết** công khai; thanh khoản thấp; chuyển nhượng chủ yếu **nội bộ**. Phần mềm vừa tính NAV vừa là **sổ cái duy nhất** ghi tỷ lệ sở hữu — mọi phát hành, rút vốn, chuyển nhượng phải nhất quán với quy mô vốn và cơ sở chia NAV.

### 1.2.8 Công thức NAV và quy trình đối chiếu

**Công thức NAV (nghiệp vụ):**

\[
\text{NAV}_{\text{quỹ}}(t) = \sum_{i} V_i(t) - \text{Nợ phải trả}(t)
\]

\[
\text{NAV/CCQ}(t) = \frac{\text{NAV}_{\text{quỹ}}(t)}{\text{Số CCQ lưu hành}(t)}
\]

Trong đó \(V_i(t)\) là giá trị thị trường tài sản \(i\) (cổ phiếu, trái phiếu, tiền mặt, ETF…); **Nợ phải trả** gồm phí quản lý chưa trả, phí lưu ký, các khoản vay… — được quản lý trên module **Công nợ** (`Liabilities`, trạng thái Pending/Paid) và cộng vào `total_liabilities` khi tính NAV.

**Quy trình công bố (phạm vi đồ án):**

```mermaid
flowchart LR
  A[Tổng hợp vị thế và giá cuối phiên] --> B[Tính giá trị tài sản ròng]
  B --> C[Tạo bản nháp báo cáo]
  C --> D[Công bố cho nhà đầu tư]
```

Đối chiếu với ngân hàng lưu ký **chưa** triển khai trong sản phẩm; báo cáo mô tả tính toán và công bố trên dữ liệu nội bộ hệ thống.

### 1.2.9 Quy tắc nghiệp vụ tài sản

Khi đặt lệnh (UC-05), hệ thống áp dụng:

| Loại tài sản | Quy tắc số lượng | Lý do nghiệp vụ |
| :--- | :--- | :--- |
| Cổ phiếu, trái phiếu | **Đơn vị nguyên** (whole units) | Khớp lot giao dịch sàn |
| Tiền mặt, ETF | **Thập phân** (fractional) | Linh hoạt tái cơ cấu |

Vi phạm quy tắc số lượng → từ chối lệnh trước khi ghi TradingDB.

### 1.2.10 Công nghệ tài chính và trí tuệ nhân tạo trong chuỗi giá trị quỹ

Trên thị trường, AI trong tài chính thường xuất hiện ở ba dạng: **(i)** chatbot marketing/FAQ không bám tài liệu quỹ; **(ii)** scoring/risk black-box; **(iii)** research terminal (tin + biểu đồ) thiếu liên kết sổ cái CCQ và NAV. Hệ thống chọn hướng **decision support có kiểm chứng**: mọi câu trả lời RAG phải kèm đoạn trích PDF; sentiment và forecast hiển thị trên **console admin**, không tự động đặt lệnh.

| Năng lực | Thị trường phổ biến | Hệ thống | Giá trị vận hành |
| :--- | :--- | :--- | :--- |
| Tâm lý thị trường | Terminal tin tức, gắn tay | Phân tích tin (UC-10) | Theo dõi tâm lý theo mã trên cổng công khai và console quản trị |
| Dự báo dòng tiền | Báo cáo tĩnh quý | Dịch vụ dự báo (UC-11) | Hỗ trợ chủ động thanh khoản |
| Dự báo giá | Ứng dụng retail | Mô hình dự báo (UC-12, UC-28) | Tham khảo, không tự đặt lệnh |
| Hỏi–đáp tài liệu quỹ | Chatbot chung | RAG có trích dẫn (UC-13/14) | Hỏi–đáp báo cáo quỹ **có nguồn** |

AI trong hệ thống **không thay thế** AMC trong quyết định đầu tư; lệnh chỉ được ghi nhận khi đã **eKYC** và vượt qua **kiểm tra hợp lệ** trong dịch vụ giao dịch.

### 1.2.11 Vòng đời nhà đầu tư trên hệ thống

Sơ dưới đây là **biểu đồ hoạt động** (không phải sơ đồ use case) — mô tả thứ tự các bước tham gia quỹ.

```mermaid
flowchart TD
  R[Đăng ký UC-01] --> L[Đăng nhập UC-02]
  L --> K[Nộp eKYC UC-03/04]
  K --> V{eKYC Verified?}
  V -->|Không| W[Chức năng hạn chế]
  V -->|Có| T[Giao dịch: UC-05, UC-16]
  T --> N[Theo dõi NAV / báo cáo UC-25]
```

*Hình 1.23 — Biểu đồ hoạt động vòng đời nhà đầu tư.*

Mỗi bước chuyển trạng thái đều có thể ghi **audit** (UC-19) phục vụ kiểm toán nội bộ.

### 1.2.12 Kết luận khảo sát và định hướng của hệ thống

Từ khảo sát trên, có thể rút ra:

1. **Quỹ thành viên Việt Nam** cần giải pháp “vừa đủ” — không bắt buộc full-stack Aladdin/SimCorp, nhưng phải vượt Excel về **sổ cái, NAV, audit và eKYC**.
2. **Khoảng trống lớn nhất** nằm ở **kiểm soát lệnh chủ động**, **đối chiếu NAV có trạng thái**, và **AI bám tài liệu quỹ** thay vì chatbot chung.
3. **Kiến trúc microservice + gateway** phù hợp đồ án: minh họa cách tách .NET nghiệp vụ và Python AI mà vẫn một cổng cho frontend.
4. Hệ thống **không** nhắm thay thế hệ thống institutional đã triển khai, mà **mô hình hóa và hiện thực** chuỗi nghiệp vụ then chốt để làm bằng chứng kỹ thuật và nền tảng mở rộng (multi-tenant, custodian thật, **PayOS production banking** sau khi đã có tích hợp sandbox).

Mục **1.3** chuyển khảo sát thành **ca sử dụng** theo ba vai người dùng; **Chương 2** mô hình hóa luồng kỹ thuật và ánh xạ yêu cầu chức năng tương ứng.

## 1.3 Sơ đồ ca sử dụng

Hệ thống SmartFund phục vụ **ba nhóm người dùng** chính.

**Ký hiệu UML (sơ đồ ca sử dụng):** **tác nhân** (actor) — hình người que; **ca sử dụng** — hình elip (oval); **hệ thống** — khung `system boundary`; liên kết `-->` là quan hệ “tác nhân thực hiện ca”. Các sơ đồ dưới đây dùng **PlantUML** (`usecaseDiagram`). **Biểu đồ hoạt động** (hình chữ nhật, nhánh tuần tự) chỉ dùng ở mục 1.3.6 để minh họa luồng bên trong ca — không thay thế sơ đồ use case.

> **Phạm vi trình bày:** Mục 1.3 và Bảng 1.9 chỉ mô tả chức năng **đã cài đặt và kiểm thử** trên môi trường lab. Không đưa vào báo cáo các hạng mục chưa hoàn thiện end-to-end, gồm: tái cơ cấu danh mục tự động, thanh lý danh mục, pipeline thu tin theo lịch, đối chiếu với ngân hàng lưu ký thật, **tự động chặn số nhà đầu tư theo giới hạn 99 người đã xác minh** và **rút tiền PayOS trực tiếp**. **Nạp tiền qua PayOS** (tiền vào; VietQR / webhook) đã tích hợp; **tiền ra** nhà đầu tư qua **bán chứng chỉ quỹ**; **công nợ** và **luồng tiền danh mục** trên console quản trị. Môi trường đồ án dùng **PayOS sandbox**.

### 1.3.1 Bảng tác nhân

| Tác nhân | Mô tả nghiệp vụ |
| :--- | :--- |
| **Khách** | Người chưa đăng nhập: xem cổng thông tin công khai, tra cứu thị trường, tâm lý tin tức, hỏi đáp tài liệu quỹ công khai; chọn đăng ký hoặc đăng nhập. |
| **Nhà đầu tư** | Thành viên quỹ: đăng ký, định danh điện tử, nạp tiền, đặt lệnh chứng chỉ quỹ, theo dõi số dư, nhận thông báo, tải báo cáo đã công bố. |
| **Chuyên viên / Quản trị** | Ban quản lý quỹ và cán bộ vận hành: duyệt hồ sơ, tính và công bố giá trị tài sản ròng, nhật ký kiểm toán, công cụ trí tuệ nhân tạo, xuất báo cáo. |

### 1.3.2 Ca sử dụng với tác nhân Khách

| Mã | Tên ca sử dụng | Phạm vi | Mô tả ngắn |
| :--- | :--- | :--- | :--- |
| UC-00 | Xem cổng thông tin công khai | Khách | Trang chủ: giới thiệu, chỉ số thị trường, bản đồ ngành, tin tài chính, tâm lý thị trường, trợ lý hỏi đáp tài liệu quỹ công khai. |
| UC-06 | Tra cứu thị trường | Khách / Nhà đầu tư | Xem giá, chỉ số, tin — không yêu cầu giao dịch. |
| UC-14 | Hỏi đáp tài liệu quỹ | Khách (công khai) / Chuyên viên (đầy đủ) | Khách chỉ truy cập tài liệu và quỹ được công bố cho phép. |
| — | Chuyển sang tham gia quỹ | Khách → Nhà đầu tư | Liên kết đăng ký hoặc đăng nhập từ trang chủ. |

```plantuml
@startuml Hinh_1_2_Khach
left to right direction
skinparam actorStyle awesome
skinparam usecase {
  BackgroundColor #E8F4FC
  BorderColor #333
}

actor "Khách" as KH

rectangle "SmartFund" {
  usecase "UC-00\nXem cổng thông tin\ncông khai" as UC0
  usecase "UC-06\nTra cứu thị trường" as UC6
  usecase "UC-14\nHỏi đáp tài liệu quỹ\n(công khai)" as UC14
}

KH --> UC0
KH --> UC6
KH --> UC14

note right of KH
  Liên kết Đăng ký / Đăng nhập
  chuyển sang tác nhân
  Nhà đầu tư (UC-01, UC-02)
end note
@enduml
```

*Hình 1.2 — Sơ đồ use case — tác nhân Khách*

### 1.3.3 Ca sử dụng với tác nhân Nhà đầu tư

| Mã | Tên ca sử dụng | Mô tả ngắn |
| :--- | :--- | :--- |
| UC-01 | Đăng ký tham gia quỹ | Tạo tài khoản; kiểm tra email chưa tồn tại và thông tin hợp lệ |
| UC-02 | Đăng nhập | Xác thực tập trung; phân luồng bảng điều khiển nhà đầu tư hoặc quản trị |
| UC-03 / UC-04 | Định danh điện tử và hồ sơ | Nộp giấy tờ; theo dõi số dư chứng chỉ quỹ; cập nhật thông tin liên hệ |
| UC-05 | Đặt lệnh | Mua/bán chứng chỉ quỹ; kiểm tra eKYC và quy tắc số lượng trước khi ghi nhận |
| UC-06 | Tra cứu thị trường | Giá, chỉ số, tin tức |
| UC-16 | Nạp tiền qua PayOS | VietQR hoặc cổng thanh toán; xác nhận qua webhook có chữ ký |
| UC-17 | Thông báo | Thông báo trong ứng dụng sau sự kiện quan trọng |
| UC-25 | Tải báo cáo | Chỉ báo cáo giá trị tài sản ròng đã công bố |

Các ca **làm mới phiên đăng nhập** (UC-02b), **cập nhật hồ sơ** và **nhận thông báo** (UC-17) không tách bảng riêng; được mô tả ngắn trong luồng đăng nhập và quản lý hồ sơ.

```plantuml
@startuml Hinh_1_3_NhaDauTu
left to right direction
skinparam actorStyle awesome

actor "Nhà đầu tư" as ND

rectangle "SmartFund" {
  usecase "UC-01\nĐăng ký tham gia quỹ" as UC1
  usecase "UC-02\nĐăng nhập" as UC2
  usecase "UC-03/04\nĐịnh danh điện tử\nvà hồ sơ / số dư CCQ" as UC34
  usecase "UC-05\nYêu cầu phát hành /\nrút chứng chỉ quỹ" as UC5
  usecase "UC-06\nTra cứu thị trường" as UC6
  usecase "UC-16\nNạp tiền PayOS" as UC16
  usecase "UC-17\nNhận thông báo" as UC17
  usecase "UC-25\nTải báo cáo NAV\nđã công bố" as UC25
}

ND --> UC1
ND --> UC2
ND --> UC34
ND --> UC5
ND --> UC6
ND --> UC16
ND --> UC17
ND --> UC25
@enduml
```

*Hình 1.3 — Sơ đồ use case — tác nhân Nhà đầu tư*

### 1.3.4 Ca sử dụng với tác nhân Chuyên viên / Quản trị

| Mã | Tên ca sử dụng | Mô tả ngắn |
| :--- | :--- | :--- |
| UC-01b/c | Duyệt tài khoản chuyên viên | Đăng ký nội bộ ban quản lý quỹ; quản trị phê duyệt quyền |
| UC-03 | Duyệt định danh điện tử | Xét hồ sơ nhà đầu tư chờ duyệt |
| UC-08 / UC-09 | Tính và tra cứu giá trị tài sản ròng | Chạy tính thủ công; xem lịch sử (worker theo lịch là tùy chọn cấu hình) |
| UC-10–12 | Phân tích trí tuệ nhân tạo | Tâm lý thị trường, dự báo dòng tiền, dự báo giá |
| UC-13 / UC-14 | Tài liệu quỹ | Tải lên báo cáo; hỏi đáp có trích dẫn nguồn |
| UC-19 | Nhật ký kiểm toán | Tra cứu thao tác nhạy cảm |
| UC-23–28 | Xuất và công bố báo cáo | Báo cáo giá trị tài sản ròng, danh mục, phân tích |

```plantuml
@startuml Hinh_1_4_ChuyenVien
left to right direction
skinparam actorStyle awesome

actor "Chuyên viên /\nQuản trị" as CV

rectangle "SmartFund — Vận hành quỹ" {
  usecase "UC-03\nDuyệt định danh điện tử" as UC3
  usecase "UC-08/09\nTính và tra cứu NAV" as UC8
  usecase "UC-24\nTạo và công bố\nbáo cáo NAV" as UC24
  usecase "UC-29\nQuản lý danh mục tài sản" as UC29
  usecase "UC-30\nQuản lý công nợ" as UC30
  usecase "UC-31\nLuồng tiền danh mục" as UC31
  usecase "UC-13/14\nTài liệu quỹ / Hỏi đáp" as UC14
  usecase "UC-10–12\nAI: tâm lý, dự báo" as UC10
  usecase "UC-19\nNhật ký kiểm toán" as UC19
  usecase "UC-18\nDuyệt nạp tiền" as UC18
}

CV --> UC3
CV --> UC8
CV --> UC24
CV --> UC29
CV --> UC30
CV --> UC31
CV --> UC14
CV --> UC10
CV --> UC19
CV --> UC18
@enduml
```

*Hình 1.4 — Sơ đồ use case — tác nhân Chuyên viên / Quản trị*

### 1.3.5 Sơ đồ ca sử dụng tổng quát

```plantuml
@startuml Hinh_1_5_TongQuat
left to right direction
skinparam actorStyle awesome
skinparam packageStyle rectangle

actor "Khách" as KH
actor "Nhà đầu tư" as ND
actor "Chuyên viên /\nQuản trị" as CV
actor "PayOS" as PAY

rectangle "SmartFund" {
  package "Cổng công khai" {
    usecase "UC-00\nCổng thông tin" as UC0
    usecase "UC-06\nThị trường" as UC6
    usecase "UC-14\nHỏi đáp (khách)" as UC14K
  }
  package "Tham gia quỹ" {
    usecase "UC-01\nĐăng ký" as UC1
    usecase "UC-02\nĐăng nhập" as UC2
    usecase "UC-03/04\neKYC & hồ sơ" as UC34
    usecase "UC-05\nPhát hành / rút CCQ" as UC5
    usecase "UC-16\nNạp tiền" as UC16
    usecase "UC-25\nTải báo cáo" as UC25
  }
  package "Vận hành & kế toán" {
    usecase "UC-08\nTính NAV" as UC8
    usecase "UC-24\nCông bố báo cáo" as UC24
    usecase "UC-29–31\nTài sản, công nợ,\nluồng tiền" as UC29
    usecase "UC-13/14\nRAG tài liệu" as UC14
    usecase "UC-19\nKiểm toán" as UC19
  }
}

KH --> UC0
KH --> UC6
KH --> UC14K
KH --> UC1
ND --> UC1
ND --> UC2
ND --> UC34
ND --> UC5
ND --> UC16
ND --> UC25
ND --> UC6
CV --> UC2
CV --> UC34
CV --> UC8
CV --> UC24
CV --> UC29
CV --> UC14
CV --> UC19
PAY --> UC16
@enduml
```

*Hình 1.5 — Sơ đồ use case tổng quát hệ thống*

> **Ghi chú:** Nguồn giá thị trường phục vụ tra cứu và tính giá trị tài sản ròng; **tiền vào** qua **PayOS** (webhook); **tiền ra** nhà đầu tư qua bán chứng chỉ quỹ; **công nợ** và **luồng tiền danh mục** trên console quản trị. Chi tiết ở **Chương 2**.

### Bảng 1.9 — Danh mục ca sử dụng tổng hợp

| Mã | Tên ca sử dụng | Tác nhân chính | Nhóm nghiệp vụ |
| :--- | :--- | :--- | :--- |
| UC-00 | Xem cổng thông tin công khai | Khách | Giới thiệu và trải nghiệm công khai |
| UC-01 | Đăng ký tham gia quỹ | Nhà đầu tư | Định danh và tham gia |
| UC-01b/c | Đăng ký và duyệt chuyên viên | Chuyên viên / Quản trị | Định danh và tham gia |
| UC-02 | Đăng nhập | Nhà đầu tư, Chuyên viên / Quản trị | Định danh và tham gia |
| UC-02b | Làm mới phiên đăng nhập | Nhà đầu tư | Định danh và tham gia |
| UC-03 | Nộp và duyệt định danh điện tử | Nhà đầu tư, Chuyên viên / Quản trị | Định danh và tham gia |
| UC-04 | Quản lý hồ sơ và số dư chứng chỉ quỹ | Nhà đầu tư | Định danh và tham gia |
| UC-05 | Đặt lệnh mua/bán | Nhà đầu tư | Giao dịch |
| UC-06 | Tra cứu thị trường | Khách, Nhà đầu tư, Chuyên viên / Quản trị | Thị trường |
| UC-08 | Tính giá trị tài sản ròng | Chuyên viên / Quản trị | Kế toán quỹ |
| UC-09 | Tra cứu lịch sử giá trị tài sản ròng | Chuyên viên / Quản trị | Kế toán quỹ |
| UC-10 | Phân tích tâm lý thị trường | Chuyên viên / Quản trị | Trí tuệ nhân tạo |
| UC-11 | Dự báo dòng tiền | Chuyên viên / Quản trị | Trí tuệ nhân tạo |
| UC-12 | Dự báo giá | Chuyên viên / Quản trị | Trí tuệ nhân tạo |
| UC-13 | Tải lên tài liệu quỹ | Chuyên viên / Quản trị | Trí tuệ nhân tạo |
| UC-14 | Hỏi đáp tài liệu quỹ | Khách, Chuyên viên / Quản trị | Trí tuệ nhân tạo |
| UC-16 | Nạp tiền qua cổng PayOS | Nhà đầu tư | Thanh toán |
| UC-17 | Thông báo | Nhà đầu tư | Thanh toán / vận hành |
| UC-19 | Tra cứu nhật ký kiểm toán | Chuyên viên / Quản trị | Kiểm toán |
| UC-23 | Xuất báo cáo giá trị tài sản ròng nhanh | Chuyên viên / Quản trị | Báo cáo |
| UC-24 | Tạo và công bố báo cáo | Chuyên viên / Quản trị | Báo cáo |
| UC-25 | Tải báo cáo đã công bố | Nhà đầu tư | Báo cáo |
| UC-26 | Xuất báo cáo danh mục | Chuyên viên / Quản trị | Báo cáo |
| UC-27 | Xuất báo cáo phân tích (tài liệu Word) | Chuyên viên / Quản trị | Báo cáo |
| UC-28 | Xuất dự báo (bảng tính) | Chuyên viên / Quản trị | Báo cáo |
| UC-29 | Quản lý danh mục tài sản (holdings) | Chuyên viên / Quản trị | Danh mục / tài sản |
| UC-30 | Quản lý công nợ phải trả | Chuyên viên / Quản trị | Kế toán quỹ |
| UC-31 | Ghi nhận luồng tiền danh mục (góp/rút vốn) | Chuyên viên / Quản trị | Luồng tiền |

Chương 1 trình bày **tám ca sử dụng tiêu biểu** (Bảng 1.1–1.8); danh mục đầy đủ tại Bảng 1.9. Ánh xạ yêu cầu chức năng và biểu đồ tuần tự nằm ở **Chương 2**.

---

### Ca sử dụng Xem cổng thông tin công khai (UC-00)

```plantuml
@startuml Hinh_1_7_UC00
left to right direction
skinparam actorStyle awesome

actor "Khách" as KH

rectangle "SmartFund" {
  usecase "UC-00\nXem cổng thông tin\ncông khai" as UC0
}

KH --> UC0
@enduml
```

*Hình 1.7 — Sơ đồ use case UC-00 (xem cổng thông tin công khai)*

### Bảng 1.1 — Ca sử dụng xem cổng thông tin công khai

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Xem cổng thông tin công khai |
| **Tác nhân** | Khách |
| **Điều kiện đầu vào** | Không bắt buộc đăng nhập |
| **Các luồng sự kiện** | **Luồng chính:** ● Khách mở trang chủ SmartFund. ● Xem dải chỉ số thị trường (VN-Index và chỉ số tham chiếu), bản đồ hiệu suất theo ngành. ● Đọc tin tài chính mới nhất và khối phân tích tâm lý thị trường (các mã tiêu biểu). ● Chọn quỹ và đặt câu hỏi bằng tiếng Việt tại trợ lý hỏi–đáp tài liệu quỹ công khai. ● Nếu muốn tham gia quỹ, chọn **Bắt đầu miễn phí** hoặc **Đăng nhập**. **Luồng phụ:** Dịch vụ thị trường hoặc trí tuệ nhân tạo tạm ngưng — hiển thị thông báo, vẫn xem được phần giới thiệu tĩnh. |
| **Kết quả trả về** | Khách nắm được giá trị hệ thống, dữ liệu thị trường và có thể chuyển sang đăng ký hoặc đăng nhập. |

*Hình 1.1 — Giao diện trang chủ hệ thống (cổng công khai)*

### Ca sử dụng Đăng ký tham gia quỹ (UC-01)

```plantuml
@startuml Hinh_1_8_UC01
left to right direction
skinparam actorStyle awesome

actor "Khách /\nNhà đầu tư" as U

rectangle "SmartFund" {
  usecase "UC-01\nĐăng ký tham gia quỹ" as UC1
}

U --> UC1
@enduml
```

*Hình 1.8 — Sơ đồ use case UC-01 (đăng ký tham gia quỹ)*

### Bảng 1.2 — Ca sử dụng đăng ký tham gia quỹ

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Đăng ký tham gia quỹ |
| **Tác nhân** | Nhà đầu tư (hoặc Khách chuyển sang đăng ký) |
| **Điều kiện đầu vào** | Email chưa được sử dụng |
| **Các luồng sự kiện** | **Luồng chính:** ● Chọn chức năng đăng ký. ● Nhập họ tên, email, mật khẩu và thông tin hồ sơ theo biểu mẫu. ● Hệ thống kiểm tra tính hợp lệ (email, mật khẩu, trường bắt buộc). ● Tạo tài khoản ở trạng thái chờ hoàn tất định danh. ● Hiển thị hướng dẫn đăng nhập và nộp hồ sơ định danh điện tử. **Luồng phụ:** Email đã tồn tại hoặc dữ liệu không hợp lệ — hiển thị thông báo, không tạo tài khoản. |
| **Kết quả trả về** | Tài khoản được tạo; nhà đầu tư có thể đăng nhập và nộp hồ sơ định danh. |

### Ca sử dụng Đăng nhập (UC-02)

```plantuml
@startuml Hinh_1_9_UC02
left to right direction
skinparam actorStyle awesome

actor "Nhà đầu tư" as ND
actor "Chuyên viên /\nQuản trị" as CV

rectangle "SmartFund" {
  usecase "UC-02\nĐăng nhập" as UC2
}

ND --> UC2
CV --> UC2
@enduml
```

*Hình 1.9 — Sơ đồ use case UC-02 (đăng nhập)*

### Bảng 1.3 — Ca sử dụng đăng nhập

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Đăng nhập |
| **Tác nhân** | Nhà đầu tư; Chuyên viên / Quản trị |
| **Điều kiện đầu vào** | Đã có tài khoản trên hệ thống |
| **Các luồng sự kiện** | **Luồng chính:** ● Chọn đăng nhập. ● Hệ thống chuyển sang trang xác thực tập trung; nhà đầu tư nhập email và mật khẩu. ● Sau khi xác thực thành công, hệ thống ghi nhận phiên làm việc và điều hướng: nhà đầu tư vào khu vực tự phục vụ, chuyên viên quỹ vào khu vực quản trị. ● Khi phiên sắp hết hạn, hệ thống có thể làm mới phiên mà không bắt đăng nhập lại (UC-02b). **Luồng phụ:** Sai mật khẩu hoặc tài khoản bị khóa — hiển thị thông báo, không mở khu vực nghiệp vụ. |
| **Kết quả trả về** | Người dùng đăng nhập thành công và sử dụng các chức năng theo quyền được cấp. |

### Ca sử dụng Nộp hồ sơ định danh điện tử (UC-03, UC-04)

```plantuml
@startuml Hinh_1_10_UC03
left to right direction
skinparam actorStyle awesome

actor "Nhà đầu tư" as ND
actor "Chuyên viên /\nQuản trị" as CV

rectangle "SmartFund" {
  usecase "UC-03\nNộp hồ sơ eKYC" as UC3
  usecase "UC-03\nDuyệt eKYC" as UC3A
  usecase "UC-04\nQuản lý hồ sơ\nvà số dư CCQ" as UC4
}

ND --> UC3
ND --> UC4
CV --> UC3A
@enduml
```

*Hình 1.10 — Sơ đồ use case UC-03/04 (định danh điện tử và hồ sơ)*

### Bảng 1.4 — Ca sử dụng nộp hồ sơ định danh điện tử

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Nộp hồ sơ định danh điện tử và quản lý hồ sơ |
| **Tác nhân** | Nhà đầu tư; Chuyên viên / Quản trị (duyệt) |
| **Điều kiện đầu vào** | Đã đăng nhập |
| **Các luồng sự kiện** | **Luồng chính:** ● Nhà đầu tư tải lên giấy tờ tùy thân và ảnh chân dung. ● Hệ thống kiểm tra định dạng và đối chiếu thông tin cơ bản. ● Hồ sơ chuyển trạng thái chờ duyệt; chuyên viên quỹ xem và phê duyệt hoặc từ chối. ● Khi được duyệt, nhà đầu tư xem số dư chứng chỉ quỹ và cập nhật thông tin liên hệ (UC-04). **Luồng phụ:** Từ chối duyệt — giới hạn đặt lệnh và nạp tiền cho đến khi bổ sung hồ sơ. |
| **Kết quả trả về** | Hồ sơ đã xác minh cho phép tham gia giao dịch; hồ sơ bị từ chối thì thông báo rõ để nhà đầu tư xử lý. |

### Ca sử dụng Yêu cầu phát hành / rút chứng chỉ quỹ (UC-05)

```plantuml
@startuml Hinh_1_11_UC05
left to right direction
skinparam actorStyle awesome

actor "Nhà đầu tư" as ND

rectangle "SmartFund" {
  usecase "UC-05\nYêu cầu phát hành /\nrút chứng chỉ quỹ" as UC5
}

ND --> UC5
@enduml
```

*Hình 1.11 — Sơ đồ use case UC-05 (phát hành / rút CCQ)*

### Bảng 1.5 — Ca sử dụng đặt lệnh

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Đặt lệnh mua/bán chứng chỉ quỹ |
| **Tác nhân** | Nhà đầu tư |
| **Điều kiện đầu vào** | Đã hoàn tất định danh điện tử; đủ điều kiện theo điều lệ quỹ |
| **Các luồng sự kiện** | **Luồng chính:** ● Chọn loại tài sản và số lượng (cổ phiếu theo đơn vị nguyên; quỹ ETF hoặc tiền mặt cho phép số thập phân theo quy tắc nghiệp vụ). ● Hệ thống kiểm tra **eKYC** và **quy tắc số lượng** trong dịch vụ giao dịch. ● Nếu hợp lệ, ghi nhận lệnh và cập nhật số dư chứng chỉ quỹ; phát thông báo nếu cần. **Luồng phụ:** Chưa eKYC hoặc số lượng không hợp lệ — từ chối lệnh và hiển thị lý do. |
| **Kết quả trả về** | Lệnh được chấp nhận hoặc bị từ chối có giải thích; sổ cái nội bộ phản ánh đúng trạng thái. |

### Ca sử dụng Nạp tiền qua PayOS (UC-16)

```plantuml
@startuml Hinh_1_12_UC16
left to right direction
skinparam actorStyle awesome

actor "Nhà đầu tư" as ND
actor "PayOS" as PAY

rectangle "SmartFund" {
  usecase "UC-16\nNạp tiền qua PayOS" as UC16
  usecase "UC-18\nDuyệt nạp\n(khi cần)" as UC18
}

ND --> UC16
PAY --> UC16
@enduml
```

*Hình 1.12 — Sơ đồ use case UC-16 (nạp tiền PayOS)*

### Bảng 1.6 — Ca sử dụng nạp tiền qua PayOS

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Nạp tiền qua cổng PayOS |
| **Tác nhân** | Nhà đầu tư; PayOS (webhook xác nhận) |
| **Điều kiện đầu vào** | Đã đăng nhập; số tiền nạp lớn hơn 0 |
| **Các luồng sự kiện** | **Luồng chính:** ● Nhà đầu tư chọn số tiền và phương thức (**VietQR** hoặc **cổng thanh toán PayOS**). ● Hệ thống tạo đơn trên PayOS và hiển thị mã VietQR / liên kết thanh toán. ● Nhà đầu tư hoàn tất thanh toán trên PayOS. ● PayOS gửi webhook; hệ thống kiểm tra chữ ký và cập nhật trạng thái **một lần** (tránh trùng). ● Cập nhật số dư chứng chỉ quỹ và gửi thông báo trong ứng dụng (UC-17). **Luồng phụ:** Chữ ký webhook sai hoặc thanh toán thất bại — không tăng số dư; có thể theo dõi trạng thái trên trang chờ thanh toán. |
| **Kết quả trả về** | Số dư chứng chỉ quỹ tăng sau khi PayOS xác nhận; giao dịch đối soát được trên console quản trị. |

### Ca sử dụng Tính và công bố giá trị tài sản ròng (UC-08, UC-24)

```plantuml
@startuml Hinh_1_13_UC08
left to right direction
skinparam actorStyle awesome

actor "Chuyên viên /\nQuản trị" as CV
actor "Nhà đầu tư" as ND

rectangle "SmartFund" {
  usecase "UC-08\nTính giá trị\ntài sản ròng" as UC8
  usecase "UC-24\nTạo và công bố\nbáo cáo NAV" as UC24
  usecase "UC-25\nTải báo cáo\nđã công bố" as UC25
}

CV --> UC8
CV --> UC24
ND --> UC25
UC24 ..> UC8 : <<include>>
@enduml
```

*Hình 1.13 — Sơ đồ use case UC-08/24/25 (NAV và báo cáo)*

### Bảng 1.7 — Ca sử dụng tính và công bố giá trị tài sản ròng

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Tính và công bố giá trị tài sản ròng |
| **Tác nhân** | Chuyên viên / Quản trị |
| **Điều kiện đầu vào** | Đã có vị thế danh mục và giá thị trường cuối phiên |
| **Các luồng sự kiện** | **Luồng chính:** ● Chuyên viên chọn quỹ và kỳ tính, kích hoạt tính giá trị tài sản ròng. ● Hệ thống lấy danh mục và giá từ dịch vụ dữ liệu thị trường, tính tổng tài sản trừ nợ, chia cho số chứng chỉ quỹ lưu hành. ● Tạo bản nháp báo cáo (PDF, bảng tính); xem trước rồi **công bố** chính thức. ● Nhà đầu tư chỉ tải được báo cáo ở trạng thái đã công bố (UC-25). **Luồng phụ:** Thiếu giá một mã — cảnh báo, không công bố cho đến khi bổ sung. |
| **Kết quả trả về** | Có bản ghi giá trị tài sản ròng minh bạch; nhà đầu tư nhận báo cáo định kỳ đúng quy trình. |

### Ca sử dụng Hỏi đáp tài liệu quỹ (UC-14, UC-13)

```plantuml
@startuml Hinh_1_14_UC14
left to right direction
skinparam actorStyle awesome

actor "Khách" as KH
actor "Chuyên viên /\nQuản trị" as CV

rectangle "SmartFund — RAG" {
  usecase "UC-13\nTải tài liệu quỹ" as UC13
  usecase "UC-14\nHỏi đáp tài liệu\n(có trích dẫn)" as UC14
}

KH --> UC14
CV --> UC13
CV --> UC14
UC14 ..> UC13 : <<include>>
@enduml
```

*Hình 1.14 — Sơ đồ use case UC-13/14 (hỏi đáp tài liệu quỹ)*

### Bảng 1.8 — Ca sử dụng hỏi đáp tài liệu quỹ

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Hỏi đáp tài liệu quỹ có trích dẫn nguồn |
| **Tác nhân** | Khách (phạm vi công khai); Chuyên viên / Quản trị (đầy đủ, gồm tải tài liệu UC-13) |
| **Điều kiện đầu vào** | Khách: có tài liệu quỹ được phép công khai. Chuyên viên: đã đăng nhập; tài liệu đã xử lý xong. |
| **Các luồng sự kiện** | **Luồng chính (hỏi đáp):** ● Người dùng chọn quỹ, nhập câu hỏi bằng tiếng Việt. ● Hệ thống tìm các đoạn liên quan trong báo cáo đã lập chỉ mục. ● Trả lời kèm trích dẫn đoạn văn nguồn và mức tin cậy; không khẳng định thay quyết định đầu tư. **Luồng bổ sung (chuyên viên):** ● Tải lên báo cáo PDF quỹ; hệ thống tách đoạn và lập chỉ mục nền. ● Khi xử lý xong, tài liệu dùng cho hỏi đáp. **Luồng phụ:** Tài liệu lỗi hoặc chưa sẵn sàng — thông báo, không trả lời tự động. |
| **Kết quả trả về** | Câu trả lời có căn cứ từ tài liệu quỹ; giảm thời gian đọc báo cáo dài thủ công. |

### 1.3.6 Biểu đồ hoạt động (minh họa luồng bên trong ca)

Các sơ đồ sau dùng **hình chữ nhật và nhánh** (activity diagram / flowchart) để mô tả **trình tự thao tác** — bổ sung cho Bảng 1.1–1.8, **không** thay sơ đồ use case Hình 1.7–1.14.

**UC-00 — Cổng công khai (Hình 1.24)**

```mermaid
flowchart TD
  A[Khách truy cập trang chủ] --> B[Xem chỉ số và bản đồ ngành]
  B --> C[Đọc tin và tâm lý thị trường]
  C --> D[Hỏi trợ lý tài liệu công khai]
  D --> E{Tham gia quỹ?}
  E -->|Có| F[Đăng ký / đăng nhập]
  E -->|Không| G[Tiếp tục xem]
```

**UC-01 — Đăng ký (Hình 1.25)**

```mermaid
flowchart TD
  A[Chọn đăng ký] --> B[Nhập thông tin]
  B --> C{Hợp lệ?}
  C -->|Có| D[Tạo tài khoản]
  C -->|Không| E[Thông báo lỗi]
```

**UC-02 — Đăng nhập (Hình 1.26)**

```mermaid
flowchart TD
  A[Đăng nhập OIDC] --> B{Xác thực?}
  B -->|Có| C{Loại tài khoản?}
  C -->|NĐT| D[Dashboard nhà đầu tư]
  C -->|CV| E[Console quản trị]
  B -->|Không| F[Thông báo lỗi]
```

**UC-03/04 — eKYC (Hình 1.27)**

```mermaid
flowchart TD
  A[Nộp giấy tờ] --> B[Chờ duyệt]
  B --> C{Duyệt?}
  C -->|Có| D[Đủ quyền giao dịch]
  C -->|Không| E[Hạn chế chức năng]
```

**UC-05 — Phát hành / rút CCQ (Hình 1.28)**

```mermaid
flowchart TD
  A[Chọn Issuance hoặc Redemption] --> B[Kiểm tra eKYC]
  B --> C{Hợp lệ?}
  C -->|Có| D[Ghi nhận yêu cầu]
  C -->|Không| E[Từ chối]
```

**UC-16 — Nạp PayOS (Hình 1.29)**

```mermaid
flowchart TD
  A[Nhập số tiền] --> B[Tạo đơn PayOS]
  B --> C[Thanh toán VietQR / cổng]
  C --> D[Webhook xác nhận]
  D --> E[Cập nhật ví / CCQ]
```

**UC-08/24 — NAV và công bố (Hình 1.30)**

```mermaid
flowchart TD
  A[Tính NAV] --> B[Tạo báo cáo nháp]
  B --> C[Xem trước]
  C --> D[Công bố]
  D --> E[NĐT tải báo cáo]
```

## 1.4 Công nghệ sử dụng

Lựa chọn công nghệ bám **yêu cầu nghiệp vụ** Chương 1: tách miền quỹ/AI, bảo mật OIDC, vector cho RAG, event cho thanh toán/NAV.

### 1.4.1 Bảng tổng hợp nền tảng công nghệ

| Lớp | Công nghệ | Vai trò nghiệp vụ |
| :--- | :--- | :--- |
| **Backend lõi** | ASP.NET Core 10, ABP 10, Minimal APIs | ACID: Identity, eKYC, Accounting/NAV |
| **Backend nhẹ** | Minimal APIs (.NET) | Trading, Payment, MarketData — độ trễ thấp |
| **AI** | Python 3.11+, FastAPI, FinBERT, LangChain | RAG, sentiment, forecast — runtime tách |
| **Frontend** | Next.js 16, React 19, TypeScript, NextAuth | Cổng NĐT + console admin, PKCE |
| **CSDL** | PostgreSQL 16 + pgvector | 18 schema logic; embedding RAG |
| **Message** | RabbitMQ | Payment completed, NAV, sentiment shift |
| **Cache** | Redis | Market quote, session phụ |
| **Gateway** | YARP reverse proxy | JWT RS256, định tuyến `/api/*` |
| **Triển khai** | Docker Compose | Hạ tầng lab thống nhất |

### 1.4.2 Lý do chọn theo phân hệ

**Microservices thay monolith:** Mỗi bounded context (Identity, Trading, AI…) scale và deploy độc lập — phù hợp team đa ngôn ngữ (.NET + Python + TS).

**ABP cho miền phức tạp:** Identity, eKYC, Audit kế thừa module OIDC, permission, EF Core — giảm code lặp so với tự viết từ đầu.

**Python cho AI:** Ecosystem ML (transformers, LangChain) mạnh hơn .NET cho RAG/sentiment; tách process tránh ảnh hưởng latency API nghiệp vụ.

**PostgreSQL + pgvector:** Một engine cho OLTP quỹ và vector search — đơn giản vận hành lab; production có thể tách read replica.

**Next.js App Router:** SSR/ISR cho landing UC-00; route groups `(investor)` / `(admin)` tách UX.

*Chi tiết JWKS, Celery worker, policy gateway → **§2.4–2.5 và §2.12 Chương 2**.*

## 1.5 Cài đặt môi trường

### 1.5.1 Yêu cầu phần cứng & phần mềm

| Thành phần | Khuyến nghị | Ghi chú |
| :--- | :--- | :--- |
| CPU | ≥ 8 nhân | Chạy đồng thời 12+ process .NET + 6 AI |
| RAM | ≥ 16 GB | Docker Postgres + build frontend |
| Ổ đĩa | ≥ 30 GB trống | Image Docker, node_modules, model cache |
| OS | Windows 10/11 hoặc Linux | Đồ án phát triển trên Windows 11 |

| Công cụ | Phiên bản | Mục đích |
| :--- | :--- | :--- |
| Visual Studio 2022 / VS Code / Rider | — | .NET, Python, TypeScript |
| .NET SDK | **10.x** | 12 microservice .NET |
| Docker Desktop | Ổn định | Postgres pgvector, Redis, RabbitMQ |
| Node.js | **22+** | Runtime frontend |
| **bun** | Mới nhất | `bun install`, `bun dev` (thay npm khi có thể) |
| Python + uv/Poetry | **3.11+** | FastAPI AI services |
| Git | 2.x | Quản lý mã nguồn monorepo |

*Hình 1.15–1.19 — Môi trường: VS Code, Docker Desktop, terminal khởi động dịch vụ (bổ sung ảnh khi xuất Word).*

### 1.5.2 Dịch vụ Docker Compose

| Container | Cổng | Vai trò |
| :--- | :--- | :--- |
| `postgres` | 5432 | CSDL chính + extension pgvector |
| `redis` | 6379 | Cache market data |
| `rabbitmq` | 5672 / 15672 | Message broker + management UI |

File compose tham chiếu: `modules/InvestorManagement/docker-compose.yml` (hoặc tương đương trong repo).

### 1.5.3 Thứ tự khởi động trên máy phát triển

```text
1. docker compose up -d          # Postgres, Redis, RabbitMQ
2. run-all-services.bat          # (hoặc script tương đương) microservice .NET
3. Khởi động API Gateway
4. Khởi động Accounting + AI   # Python FastAPI workers
5. cd ứng dụng web (frontend) && bun dev
```

### 1.5.4 Định tuyến API (qua cổng tập trung)

Mọi API nghiệp vụ và OIDC (khi cấu hình qua gateway) dùng **đường dẫn tương đối** sau — không ghi base URL trong báo cáo; host/cổng do môi trường triển khai quyết định.

| Prefix / route | Dịch vụ đích |
| :--- | :--- |
| `/connect/*` | Identity (OIDC) |
| `/api/accounting/*` | Accounting |
| `/api/trading/*` | Trading |
| `/api/market-data/*` | MarketData |
| `/api/fund-balance/*` | FundBalance |
| `/api/payments/*` | Payment (gồm `POST /api/payments/webhook/PayOS`) |
| `/api/ekyc/*` | eKYC |
| `/api/investor-profile/*`, `/api/investors/v1/*` | InvestorProfile |
| `/api/rag/v1/*` | FinancialRAG |
| `/api/sentiment/v1/*` | Sentiment |
| `/api/predictive/*` | Predictive Analytics |
| `/swagger` | Tổng hợp OpenAPI gateway |

| Biến cấu hình (ý nghĩa) | Ghi chú |
| :--- | :--- |
| `NEXT_PUBLIC_API_URL` | Trỏ tới gateway; client gọi route `/api/*` |
| `NEXT_PUBLIC_AUTH_AUTHORITY` | Issuer OIDC — route `/connect/*` |
| Connection strings | Postgres per-service (18 DB logic) |

### 1.5.5 Ràng buộc môi trường thử nghiệm

- Chứng chỉ HTTPS dev (trust `dotnet dev-certs`);
- PayOS **sandbox** — không dùng key production trong repo;
- LLM/embedding API key qua `.env` local (không commit);
- Multi-tenant: cấu hình `fundId` mặc định cho demo.

**Kết luận:**

Chương 1 đã:

1. **Xác định** bài toán quỹ thành viên, mục tiêu sản phẩm–kỹ thuật, phạm vi và phương pháp nghiên cứu;
2. **Khảo sát** các nhóm giải pháp trên thị trường (OMS/PMS, fund admin, fintech VN, thủ công/monolith) và đối chiếu với định hướng của hệ thống (Bảng 1.22);
3. **Mô hình hóa** ca sử dụng theo ba vai người dùng, **tám ca tiêu biểu** (Bảng 1.1–1.8) và danh mục các ca đã triển khai (Bảng 1.9);
4. **Thống nhất** stack công nghệ và quy trình cài đặt môi trường phát triển.

**Chương 2** chuyển sang **thiết kế kỹ thuật**: sơ đồ phân rã chức năng, sơ đồ luồng dữ liệu, ánh xạ yêu cầu chức năng, biểu đồ tuần tự, mô hình thực thể - liên kết và kiến trúc 18 dịch vụ — phục vụ triển khai và kiểm thử tại **Chương 3**.

# CHƯƠNG 2: THIẾT KẾ HỆ THỐNG

Chương này trình bày thiết kế hệ thống, đặc tả các chức năng và cơ sở dữ liệu phục vụ các quy trình nghiệp vụ theo yêu cầu đã nêu ở Chương 1.

## 2.1 Sơ đồ phân rã chức năng và luồng dữ liệu

**BFD** (biểu đồ phân rã chức năng) mô tả **cây chức năng** của hệ thống — các nhánh ngang hàng, không thể hiện thứ tự thực thi. **DFD** (sơ đồ luồng dữ liệu) mô tả **tiến trình**, **kho dữ liệu** và luồng giữa tác nhân bên ngoài với hệ thống. Luồng nghiệp vụ tuần tự (đăng ký → eKYC → giao dịch) được trình bày ở **biểu đồ hoạt động / tuần tự** (mục 2.3, Chương 1), không vẽ vào BFD.

### 2.1.1 DFD mức 0 — Sơ đồ ngữ cảnh

Một tiến trình trung tâm **0.0 SmartFund** trao đổi dữ liệu với các thực thể bên ngoài:

```mermaid
flowchart LR
  INV((Nhà đầu tư))
  AMC((Đội vận hành))
  KH((Khách))
  MKT((Nguồn thị trường))
  PAY((PayOS))
  AIEXT((LLM / Embedding))

  P0(("0.0 SmartFund"))

  INV <-->|"Hồ sơ, lệnh, nạp tiền"| P0
  AMC <-->|"NAV, duyệt, RAG, báo cáo"| P0
  KH <-->|"Tra cứu công khai"| P0
  MKT -->|"Giá, tin"| P0
  PAY <-->|"Webhook thanh toán"| P0
  AIEXT <-->|"Embedding / LLM"| P0
```

*Hình 2.1 — DFD mức 0 (sơ đồ ngữ cảnh)*

### 2.1.2 BFD mức 1 — Phân rã chức năng

Phân rã **theo cây** (không dùng Bắt đầu/Kết thúc hay chuỗi B1→B2→B3). Sáu nhánh chính tương ứng các miền nghiệp vụ đã triển khai:

| Mã | Khối chức năng | Nội dung con |
| :---: | :--- | :--- |
| 1 | Định danh & tham gia quỹ | Đăng ký/đăng nhập OIDC, eKYC, hồ sơ |
| 2 | Ví & thanh toán | Nạp PayOS (tiền vào), luồng tiền danh mục (góp/rút vốn), số dư CCQ, thông báo |
| 3 | Thị trường & giao dịch | Market data/VnStock, tra cứu, đặt lệnh; quản lý danh mục tài sản (vị thế, sổ tiền) |
| 4 | Kế toán & báo cáo | Quản lý công nợ, tính NAV, lịch sử NAV, công bố/tải/xuất báo cáo |
| 5 | Trí tuệ nhân tạo | Crawler/ETL, sentiment, RAG, dự báo |
| 6 | Quản trị & cổng công khai | Console admin, audit; landing, tin thị trường, RAG khách |

```mermaid
flowchart TB
  ROOT["0. Hệ thống quản lý quỹ SmartFund"]

  ROOT --> F1["1. Định danh & tham gia quỹ"]
  ROOT --> F2["2. Ví & thanh toán"]
  ROOT --> F3["3. Thị trường & giao dịch"]
  ROOT --> F4["4. Kế toán & báo cáo"]
  ROOT --> F5["5. Trí tuệ nhân tạo"]
  ROOT --> F6["6. Quản trị & cổng công khai"]

  F1 --> F11["1.1 Đăng ký / đăng nhập OIDC"]
  F1 --> F12["1.2 eKYC & duyệt hồ sơ"]
  F1 --> F13["1.3 Quản lý hồ sơ NĐT"]

  F2 --> F21["2.1 Nạp tiền PayOS (tiền vào)"]
  F2 --> F22["2.2 Số dư & lịch sử CCQ"]
  F2 --> F23["2.3 Thông báo"]
  F2 --> F24["2.4 Luồng tiền danh mục (góp/rút vốn)"]

  F3 --> F31["3.1 Thu thập & tra cứu thị trường"]
  F3 --> F32["3.2 Đặt lệnh mua/bán"]
  F3 --> F33["3.3 Quản lý danh mục tài sản"]

  F4 --> F41["4.1 Quản lý công nợ phải trả"]
  F4 --> F42["4.2 Tính NAV"]
  F4 --> F43["4.3 Tra cứu & công bố báo cáo NAV"]
  F4 --> F44["4.4 Xuất báo cáo danh mục / phân tích"]

  F5 --> F51["5.1 Sentiment & tin"]
  F5 --> F52["5.2 RAG tài liệu quỹ"]
  F5 --> F53["5.3 Dự báo dòng tiền & giá"]

  F6 --> F61["6.1 Console quản trị"]
  F6 --> F62["6.2 Nhật ký kiểm toán"]
  F6 --> F63["6.3 Cổng thông tin công khai"]
```

*Hình 2.2 — BFD mức 1 (phân rã chức năng — cấu trúc cây)*

**Phụ thuộc nghiệp vụ** (không thể hiện trên BFD, mô tả bằng lời): nhánh **3.2** yêu cầu **1.2** đã Verified; **4.2** đọc vị thế/holdings và **4.1** (công nợ) từ AccountingDB, giá từ MarketDataDB; **2.1** cập nhật FundBalance qua sự kiện sau webhook; **tiền ra** phía nhà đầu tư chủ yếu qua **3.2** (bán CCQ), không qua rút PayOS; **5.x** hỗ trợ **6.1** và **6.3** nhưng không tự đặt lệnh.

### 2.1.3 DFD mức 1 — Tiến trình và kho dữ liệu

Bảng ánh xạ tiến trình ↔ CSDL logic (database-per-service):

| Tiến trình | Kho dữ liệu |
| :--- | :--- |
| P1 Định danh | IdentityDB |
| P2 Hồ sơ & eKYC | InvestorProfileDB, EkycDB |
| P3 Kiểm toán | AuditDB |
| P4 Ví & thanh toán | FundBalanceDB, PaymentDB |
| P5 Thị trường & trading | TradingDB, MarketDataDB |
| P6 NAV | AccountingDB (+ đọc D8, D9, D6) |
| P7 AI | RagDB, SentimentDB, … |
| P8 Cổng công khai | (đọc D9, D11; không ghi giao dịch) |

```mermaid
flowchart TB
  INV[Nhà đầu tư]
  AMC[Quản trị viên]
  KH[Khách]
  MKT[Nguồn thị trường]
  PAY[PayOS]

  subgraph stores["Kho dữ liệu"]
    D1[("D1 IdentityDB")]
    D2[("D2 InvestorProfileDB")]
    D3[("D3 EkycDB")]
    D5[("D5 AuditDB")]
    D6[("D6 FundBalanceDB")]
    D7[("D7 PaymentDB")]
    D8[("D8 TradingDB")]
    D9[("D9 MarketDataDB")]
    D10[("D10 AccountingDB")]
    D11[("D11 AI DBs")]
  end

  P1((P1 Định danh))
  P2((P2 Hồ sơ eKYC))
  P3((P3 Kiểm toán))
  P4((P4 Ví thanh toán))
  P5((P5 Trading MD))
  P6((P6 NAV))
  P7((P7 AI))
  P8((P8 Cổng công khai))

  INV --> P1
  P1 <--> D1
  INV --> P2
  AMC --> P2
  P2 <--> D2
  P2 <--> D3
  AMC --> P3
  P3 <--> D5
  INV --> P4
  PAY --> P4
  P4 <--> D6
  P4 <--> D7
  INV --> P5
  MKT --> P5
  P5 <--> D8
  P5 <--> D9
  P5 -->|"Cập nhật số dư"| D6
  AMC --> P6
  P6 <--> D10
  D8 -->|"Vị thế"| P6
  D9 -->|"Giá EOD"| P6
  D6 -->|"Số CCQ lưu hành"| P6
  AMC --> P7
  P7 <--> D11
  KH --> P8
  P8 --> D9
  P8 --> D11
```

*Hình 2.3 — DFD mức 1*


## 2.2 Đặc tả chi tiết các chức năng của hệ thống

Mục này mô tả **chức năng phần mềm** tương ứng các nhánh trên BFD (mục 2.1.2) và các ca sử dụng Chương 1. Mỗi chức năng được nêu bằng ngôn ngữ nghiệp vụ; mã yêu cầu chức năng (ví dụ `FR-ID-01`) chỉ dùng để đối chiếu với kiểm thử Chương 3.

### 2.2.1 Các nhóm chức năng chính

**1. Định danh và tham gia quỹ** — Dịch vụ định danh tập trung (OpenIddict trên nền ABP) cho phép đăng ký công khai, đăng nhập theo chuẩn OpenID Connect, phân quyền theo vai (nhà đầu tư, chuyên viên quỹ, quản trị viên). Hồ sơ nhà đầu tư lưu thông tin liên hệ và trạng thái tham gia quỹ.

**2. Xác minh điện tử (eKYC)** — Nhà đầu tư tải giấy tờ tùy thân và ảnh chân dung; hệ thống kiểm tra định dạng, trích xuất thông tin cơ bản, chuyển hồ sơ chờ chuyên viên duyệt. Chỉ khi trạng thái **Đã xác minh** mới được đặt lệnh và nạp tiền đầy đủ.

**3. Ví, thanh toán và thông báo** — **Tiền vào:** nạp qua cổng PayOS (mã VietQR hoặc trang thanh toán); sau webhook, cập nhật ví và phát hành chứng chỉ quỹ. **Tiền ra (nhà đầu tư):** chủ yếu qua **bán chứng chỉ quỹ**, không có luồng rút PayOS end-to-end trong đồ án. **Luồng tiền danh mục:** chuyên viên ghi góp vốn / rút vốn (`CapitalContribution` / `CapitalWithdrawal`) trên console. Thông báo khi thanh toán, duyệt hồ sơ hoặc công bố báo cáo.

**4. Thị trường, giao dịch và quản lý tài sản** — Thu thập giá và tin từ VnStock; tra cứu mã, chỉ số. Đặt lệnh mua/bán chứng chỉ quỹ (eKYC, quy tắc số lượng). **Quản lý tài sản:** theo dõi vị thế danh mục quỹ, sổ tiền mặt, holdings kế toán; định giá và xuất báo cáo danh mục.

**5. Kế toán, công nợ và giá trị tài sản ròng** — **Công nợ:** tạo/sửa khoản phải trả (phí quản lý, phí khác), đánh dấu đã trả, trích phí theo lịch — tham gia `total_liabilities` khi tính NAV. **NAV:** tổng tài sản trừ nợ, chia cho số chứng chỉ lưu hành; chạy lịch (17:00) hoặc thủ công; công bố báo cáo.

**6. Trí tuệ nhân tạo hỗ trợ quyết định** — Phân tích tâm lý tin tức (mô hình FinBERT), hỏi–đáp trên tài liệu quỹ có **trích dẫn nguồn** (kỹ thuật truy hồi tăng cường sinh văn bản), dự báo dòng tiền và dự báo giá trên console quản trị. Các chức năng này **không tự đặt lệnh** thay nhà đầu tư.

**7. Cổng công khai và quản trị** — Trang chủ cho khách: giới thiệu, chỉ số thị trường, tin, tâm lý, hỏi đáp tài liệu công khai. Console quản trị: duyệt eKYC, **danh mục/holdings**, **công nợ**, **luồng tiền**, tính và công bố NAV, trí tuệ nhân tạo, xuất báo cáo, **nhật ký kiểm toán**.

**Hạ tầng dùng chung:** Cổng API (YARP) xác thực token, định tuyến tới từng dịch vụ; giao diện web Next.js gọi API qua cổng; cơ sở dữ liệu PostgreSQL tách theo dịch vụ; Redis bộ nhớ đệm; RabbitMQ truyền sự kiện (thanh toán, thông báo).

### 2.2.2 Bảng 2.1 — Đặc tả chức năng cơ sở

*Bảng 2.1 — Đặc tả chức năng cơ sở của hệ thống*

#### Nhóm A — Định danh, hồ sơ và tham gia quỹ

| STT | Tên chức năng | Mã yêu cầu | Mô tả chi tiết |
| ---: | :--- | :--- | :--- |
| 1 | Đăng ký công khai | FR-ID-01 | Nhà đầu tư hoặc ứng viên chuyên viên điền biểu mẫu trên web; hệ thống tạo tài khoản và hồ sơ ban đầu sau khi kiểm tra email và dữ liệu hợp lệ. |
| 2 | Đăng nhập tập trung | FR-ID-02 | Đăng nhập qua OpenID Connect, luồng mã uỷ quyền kèm **Proof Key for Code Exchange** (chống đánh cắp mã); cấp token truy cập và làm mới phiên. |
| 3 | Phân quyền theo vai | FR-ID-03 | Ba nhóm chính: nhà đầu tư, chuyên viên quỹ, quản trị viên; mỗi API và màn hình kiểm tra quyền tương ứng. |
| 4 | Duyệt tài khoản chuyên viên | FR-ID-04 | Ứng viên chuyên viên đăng ký ở trạng thái chờ; quản trị viên phê duyệt hoặc từ chối trên màn hình quản trị. |
| 5 | Quản lý hồ sơ nhà đầu tư | FR-IP-01, FR-IP-02 | Xem và cập nhật thông tin cá nhân, liên hệ, tài khoản ngân hàng; tùy chọn hiển thị bảng điều khiển. |
| 6 | Nộp hồ sơ xác minh điện tử | FR-EK-01 | Tải lên căn cước/chứng minh và ảnh chân dung; lưu vào cơ sở dữ liệu eKYC. |
| 7 | Xử lý và duyệt eKYC | FR-EK-02, FR-EK-03 | Hệ thống kiểm tra định dạng và đối chiếu sơ bộ; chuyên viên **Duyệt** hoặc **Từ chối**; đồng bộ trạng thái sang hồ sơ nhà đầu tư. |

#### Nhóm B — Thanh toán và số dư chứng chỉ quỹ

| STT | Tên chức năng | Mã yêu cầu | Mô tả chi tiết |
| ---: | :--- | :--- | :--- |
| 8 | Tạo yêu cầu nạp tiền | FR-PY-01 | Nhà đầu tư nhập số tiền; hệ thống tạo đơn trên PayOS, hiển thị mã VietQR hoặc liên kết cổng thanh toán. |
| 9 | Xác nhận thanh toán | FR-PY-02, FR-PY-03 | PayOS gửi webhook; hệ thống kiểm tra chữ ký, **chỉ ghi nhận một lần** nếu webhook lặp; cập nhật trạng thái đơn và cộng số dư chứng chỉ quỹ. |
| 10 | Xem số dư và lịch sử | FR-FB-01…04 | Nhà đầu tư xem số dư, lịch sử nạp và biến động chứng chỉ quỹ; quản trị có màn hình ví tổng hợp. |
| 11 | Thông báo sự kiện | FR-NT-01 | Sau nạp tiền, duyệt eKYC, công bố báo cáo… hiển thị thông báo trong ứng dụng (và kênh phụ nếu cấu hình). |

#### Nhóm C — Thị trường và giao dịch

| STT | Tên chức năng | Mã yêu cầu | Mô tả chi tiết |
| ---: | :--- | :--- | :--- |
| 12 | Đồng bộ dữ liệu thị trường | FR-MD-01…03, FR-VN-01 | Lấy giá, nến cuối ngày, chỉ số tham chiếu từ nguồn Việt Nam; lưu cơ sở dữ liệu thị trường và bộ nhớ đệm Redis. |
| 13 | Tra cứu thị trường | FR-MD-01 | Khách, nhà đầu tư hoặc chuyên viên xem giá, chỉ số, tin (không bắt buộc đặt lệnh). |
| 14 | Đặt lệnh chứng chỉ quỹ | FR-TR-01, FR-TR-02 | Mua hoặc bán; bắt buộc eKYC **Đã xác minh**; kiểm tra quy tắc số lượng theo loại tài sản; ghi lệnh và cập nhật số dư nội bộ. |
| 15 | Định giá danh mục | FR-TR-05 | API tính giá trị danh mục phục vụ báo cáo (đọc vị thế và giá thị trường). |
| 16 | Xuất báo cáo danh mục | FR-TR-06 | Chuyên viên xuất báo cáo hiệu suất danh mục định dạng PDF, Excel hoặc tương đương. |

#### Nhóm D — Kế toán, giá trị tài sản ròng và báo cáo

| STT | Tên chức năng | Mã yêu cầu | Mô tả chi tiết |
| ---: | :--- | :--- | :--- |
| 17 | Tính giá trị tài sản ròng | FR-AC-01, FR-AC-04 | Đọc vị thế từ giao dịch, giá cuối phiên từ thị trường, số chứng chỉ lưu hành; áp dụng công thức NAV; lưu kết quả và chi tiết từng mã. |
| 18 | Tính tự động theo lịch | FR-AC-04 | Tiến trình nền chạy theo giờ cấu hình (mặc định 17:00) cho các quỹ active. |
| 19 | Tra cứu lịch sử NAV | FR-AC-05 | Chuyên viên xem các kỳ tính trước đó theo quỹ và ngày. |
| 20 | Tạo và công bố báo cáo NAV | FR-RP-02…05 | Tạo bản nháp báo cáo (HTML/PDF/Excel), xem trước, **công bố**; nhà đầu tư chỉ tải bản đã công bố. |
| 21 | Xuất nhanh bảng NAV | FR-RP-01, FR-FB-05 | Xuất lịch sử giá trị tài sản ròng theo khoảng ngày cho quản trị. |
| 22 | Xuất báo cáo phân tích | FR-RP-07, FR-RP-08 | Xuất tài liệu Word phân tích hoặc bảng dự báo giá (CSV) từ module dự báo. |

#### Nhóm E — Trí tuệ nhân tạo

| STT | Tên chức năng | Mã yêu cầu | Mô tả chi tiết |
| ---: | :--- | :--- | :--- |
| 23 | Phân tích tâm lý tin | FR-SA-01, FR-SA-02 | Phân loại tin tài chính theo mã; hiển thị trên cổng công khai và console quản trị. |
| 24 | Tải tài liệu quỹ | FR-RAG-01, FR-RAG-02 | Chuyên viên tải PDF báo cáo quỹ; hệ thống cắt đoạn, tạo vector, lưu chỉ mục (trạng thái đang xử lý / sẵn sàng). |
| 25 | Hỏi đáp tài liệu | FR-RAG-03 | Đặt câu hỏi tiếng Việt; tìm đoạn liên quan, sinh câu trả lời kèm **danh sách nguồn trích dẫn**; khách chỉ truy cập tài liệu công khai. |
| 26 | Dự báo dòng tiền | FR-PA-01 | Dự báo luồng tiền nộp/rút phục vụ quản trị thanh khoản (tham khảo). |
| 27 | Dự báo giá | FR-PF-01, FR-PF-02 | Dự báo chuỗi giá theo mã; xuất file cho báo cáo. |
| 28 | Thu thập tin và xử lý dữ liệu | FR-NC-01, FR-ETL-01 | Thu tin từ nguồn báo; pipeline trích xuất đặc trưng phục vụ mô hình (vận hành nền). |

#### Nhóm F — Quản trị và kiểm toán

| STT | Tên chức năng | Mã yêu cầu | Mô tả chi tiết |
| ---: | :--- | :--- | :--- |
| 29 | Nhật ký kiểm toán | FR-AU-01, FR-AU-02 | Ghi lại thao tác nhạy cảm (duyệt eKYC, công bố báo cáo, thao tác quỹ); chuyên viên tra cứu theo thời gian và người dùng. |
| 30 | Cổng thông tin công khai | FR-PUB-01 | Trang chủ: giới thiệu, chỉ số, bản đồ ngành, tin, khối tâm lý, trợ lý hỏi đáp; liên kết đăng ký/đăng nhập. |

#### Nhóm G — Quản lý tài sản, luồng tiền và công nợ

| STT | Tên chức năng | Mã yêu cầu | Mô tả chi tiết |
| ---: | :--- | :--- | :--- |
| 31 | Quản lý danh mục tài sản | FR-TR-07 | Chuyên viên xem vị thế theo mã (`positions`), sổ tiền mặt danh mục (`cash_ledger`), holdings kế toán; đối chiếu trước khi tính NAV và xuất báo cáo danh mục. |
| 32 | Theo dõi luồng tiền danh mục | FR-CF-01 | Ghi nhận **góp vốn** / **rút vốn** trên màn **Portfolio Holdings** (`portfolio_money_flows`); khác màn **Net Flows & Liquidity** (theo dõi/dự báo AI). |
| 33 | Quản lý công nợ phải trả | FR-LB-01 | Tạo, sửa, đánh dấu **đã trả** khoản phải trả (`Liabilities`); danh mục loại nợ (phí quản lý, phí khác); trích phí theo lịch; giá trị cộng vào `total_liabilities` khi tính NAV. |

> **Ghi chú phạm vi:** Các hạng mục **tái cơ cấu danh mục tự động**, **thanh lý danh mục**, **thu tin theo lịch đầy đủ**, **tự động chặn số nhà đầu tư theo điều lệ quỹ thành viên (giới hạn 99 người đã xác minh)** và **rút tiền PayOS trực tiếp (Withdrawal end-to-end)** **chưa** đưa vào phạm vi triển khai và kiểm thử báo cáo (xem mục 1.3). **Tiền ra** đối với nhà đầu tư: bán chứng chỉ quỹ; **tiền ra** cấp danh mục: luồng rút vốn trên console (FR-CF-01).

### 2.2.3 Yêu cầu phi chức năng

Yêu cầu phi chức năng mô tả **chất lượng hệ thống**, không phải một màn hình cụ thể.

| Mã | Tên yêu cầu | Mô tả | Cách hệ thống đáp ứng |
| :--- | :--- | :--- | :--- |
| NFR-01 | Hiệu năng đọc dữ liệu | API tra cứu giá, số dư, hồ sơ phải phản hồi nhanh trên môi trường lab | Bộ nhớ đệm Redis cho giá thị trường; tách tiến trình tính giá trị tài sản ròng khỏi API đọc |
| NFR-02 | Khả dụng giao diện | Trang web phản hồi ổn định khi nhiều thao tác đọc | Ứng dụng Next.js; tải lại dữ liệu theo từng màn hình |
| NFR-03 | Bảo mật truy cập | Chỉ người đã đăng nhập mới gọi API nghiệp vụ; token không thể giả mạo dễ dàng | Cổng API kiểm tra token ký số RS256 qua khóa công khai (JWKS); OpenID Connect tập trung |
| NFR-04 | Toàn vẹn dữ liệu | Giao dịch tiền và số dư không bị ghi đè sai khi lỗi mạng | Giao dịch cơ sở dữ liệu PostgreSQL; khóa chống trùng cho webhook thanh toán |
| NFR-05 | Mở rộng dịch vụ | Có thể thêm dịch vụ mới mà không sửa toàn bộ một chương trình | Kiến trúc microservice; mỗi dịch vụ một cơ sở dữ liệu logic |
| NFR-06 | Quan sát vận hành | Khi sự cố, có log để truy vết | Ghi log tập trung tại cổng API; mã tương quan giữa các bước |
| NFR-07 | Phân quyền chi tiết | Trí tuệ nhân tạo và báo cáo nhạy cảm chỉ dành cho chuyên viên/ quản trị | Ma trận quyền ABP; policy đặc biệt cho hỏi đáp tài liệu quỹ trên cổng |
| NFR-08 | Tích hợp lỏng lẻo | Các dịch vụ trao đổi sự kiện mà không gọi trực tiếp liên tục | Hàng đợi RabbitMQ: thanh toán hoàn tất, thông báo, v.v. |
| NFR-09 | Ngôn ngữ và trải nghiệm | Giao diện hỗ trợ tiếng Việt cho nghiệp vụ chính | Thư viện đa ngôn ngữ trên frontend |


## 2.3 Biểu đồ tuần tự

### 2.3.1 Biểu đồ tuần tự Đăng nhập OpenID

```mermaid
sequenceDiagram
  autonumber
  actor U as Người dùng
  participant B as Browser
  participant N as NextAuth
  participant I as IdentityService
  U->>B: Đăng nhập
  B->>N: start OAuth + PKCE
  B->>I: GET /connect/authorize
  U->>B: Credential
  I-->>B: redirect ?code
  N->>I: POST /connect/token
  I-->>N: access_token
  N-->>B: session
```

*Hình 2.4 — Biểu đồ tuần tự đăng nhập*

### 2.3.2 Biểu đồ tuần tự Gọi API qua cổng tập trung

```mermaid
sequenceDiagram
  participant FE as Next.js
  participant GW as Gateway
  participant BE as Microservice
  FE->>GW: HTTPS + Bearer JWT
  GW->>GW: JwtBearer JWKS
  GW->>BE: Forward
  BE-->>GW: JSON
  GW-->>FE: JSON
```

### 2.3.3 Biểu đồ tuần tự Tính NAV cuối phiên

```mermaid
sequenceDiagram
  participant SCH as Scheduler
  participant ACC as Accounting
  participant TR as Trading
  participant MD as MarketData
  participant FB as FundBalance
  SCH->>ACC: Trigger 17:00
  ACC->>TR: Holdings
  ACC->>MD: EOD prices
  ACC->>FB: Outstanding shares
  ACC->>ACC: NAV/CCQ
```

*Hình 2.5 — Biểu đồ tuần tự tính NAV*

### 2.3.4 Biểu đồ tuần tự Truy vấn RAG tài liệu quỹ

```mermaid
sequenceDiagram
  participant UI as Admin
  participant GW as Gateway
  participant RAG as FinancialRAG
  participant DB as pgvector
  participant LLM as LLM
  UI->>GW: POST query
  GW->>RAG: JWT finance-admin
  RAG->>DB: vector search
  RAG->>LLM: prompt+chunks
  RAG-->>UI: answer+sources
```

*Hình 2.6 — Biểu đồ tuần tự truy vấn RAG*

### 2.3.5 Biểu đồ tuần tự Nạp tiền qua webhook PayOS

Luồng dưới đây mô tả **tiền vào** (Deposit) qua PayOS. **Rút tiền** qua cổng thanh toán **chưa** có API end-to-end trong đồ án; tiền ra phía nhà đầu tư thực hiện qua **bán chứng chỉ quỹ**, còn rút vốn cấp danh mục qua module luồng tiền (FR-CF-01).

```mermaid
sequenceDiagram
  participant PAY as PayOS
  participant PY as Payment
  participant MQ as RabbitMQ
  participant FB as FundBalance
  participant NT as Notification
  PAY->>PY: Webhook
  PY->>MQ: PaymentCompleted
  MQ->>FB: Credit
  MQ->>NT: Notify
```

*Hình 2.7 — Biểu đồ tuần tự nạp tiền (PayOS → ví / chứng chỉ quỹ)*

### 2.3.6 Biểu đồ tuần tự Công bố báo cáo NAV

```mermaid
sequenceDiagram
  actor ADM as Admin
  actor INV as NĐT
  participant FB as FundBalance
  ADM->>FB: POST reports Draft
  ADM->>FB: PUT publish
  INV->>FB: GET Published list
  INV->>FB: Download PDF
```


## 2.4 Mô hình thực thể - liên kết

Mục 2.4 mô tả **cấu trúc dữ liệu** của SmartFund ở hai tầng: (1) **ERD tổng thể** — quan hệ logic giữa các thực thể nghiệp vụ trên toàn hệ thống; (2) **ERD và giải thích theo module** — chi tiết từng miền dữ liệu tương ứng dịch vụ triển khai. Đặc tả cột kiểu dữ liệu chi tiết hơn nằm ở mục 2.5; danh sách CSDL vật lý ở mục 2.6.

### 2.4.1 Nguyên tắc thiết kế dữ liệu

| Nguyên tắc | Ý nghĩa trong SmartFund |
| :--- | :--- |
| **Mỗi dịch vụ một CSDL logic** | Khoảng 18 schema/database (Identity, InvestorProfile, Trading, FundBalance, Payment, MarketData, Accounting, RAG, …) — tránh coupling schema và cho phép scale từng miền. |
| **Không khóa ngoại xuyên CSDL** | Liên kết giữa module dùng **mã định danh logic** (`UserId`, `InvestorId`, `fund_id`, `portfolio_id`) — đồng bộ qua API hoặc sự kiện, không `JOIN` trực tiếp giữa hai database. |
| **Quỹ — Danh mục 1–1** | Mỗi quỹ (`Fund`) gắn **một** danh mục đầu tư (`Portfolio`) — nền tảng tính giá trị tài sản ròng và báo cáo holdings. |
| **Sổ cái nhà đầu tư tách khỏi sổ danh mục** | Vị thế **danh mục quỹ** (Trading) và **chứng chỉ / ví nhà đầu tư** (FundBalance) là hai lớp dữ liệu; đồng bộ qua nghiệp vụ đặt lệnh, nạp tiền, phát hành chứng chỉ. |
| **NAV và báo cáo** | Kết quả tính NAV (`NavCalculations`) nằm ở Accounting; bản **công bố** báo cáo (`nav_reports`, artifacts) nằm ở FundBalance — phục vụ UC công bố và tải file. |

**Bảng 2.4 — Ánh xạ module nghiệp vụ ↔ CSDL logic (tóm tắt)**

| STT | Module / dịch vụ | CSDL (PostgreSQL) | Schema chính | Vai trò dữ liệu |
| ---: | :--- | :--- | :--- | :--- |
| 1 | IdentityService | `sfms_identity` | `public` | Tài khoản, vai, OpenID Connect |
| 2 | InvestorProfileService | `sfms_investor_profile` | `public` | Hồ sơ nhà đầu tư, ngân hàng, tài liệu |
| 3 | EkycService | `sfms_ekyc` | `ekyc` | Host eKYC (domain table đang mở rộng) |
| 4 | AuditService | `sfms_audit` | `audit` | Nhật ký kiểm toán bất biến |
| 5 | TradingService | `sfms_trading` | `trading` | Danh mục, lệnh, vị thế, chứng chỉ quỹ |
| 6 | FundBalanceService | `sfms_fund_balance` | `fund_balance` | Ví, số dư CCQ, báo cáo NAV đã công bố |
| 7 | PaymentService | `sfms_payment` | `public` | Giao dịch **nạp** PayOS (Deposit); webhook idempotent |
| 8 | MarketDataService | `sfms_market_data` | `market_data` | Mã CK, giá, nến EOD |
| 9 | AccountingService | `sfms_accounting` / `accounting` | `accounting` | Quỹ, holdings, **Liabilities**, NAV calculation |
| 10 | FinancialRAGService | `sfms_rag` | `rag` | Tài liệu PDF, chunk vector, log hỏi đáp |

### 2.4.2 ERD tổng thể hệ thống

Sơ đồ dưới đây là **mô hình khái niệm tổng hợp** — thể hiện thực thể và quan hệ **nghiệp vụ** mà các dịch vụ cùng tham chiếu. Đường nối biểu diễn liên kết logic (cùng khóa UUID/string), không phải ràng buộc FK vật lý giữa hai file database.

```mermaid
erDiagram
  USER ||--o| INVESTOR : "UserId"
  INVESTOR ||--o{ BANK_ACCOUNT : has
  INVESTOR ||--o{ ID_DOCUMENT : uploads
  INVESTOR ||--o{ WALLET : owns
  INVESTOR ||--o{ CERT_POSITION : holds
  INVESTOR ||--o{ PAYMENT_TXN : initiates
  FUND ||--|| PORTFOLIO : "1-1"
  PORTFOLIO ||--o{ POSITION : holds
  PORTFOLIO ||--o{ ORDER : places
  FUND ||--o{ HOLDING : "Accounting"
  FUND ||--o{ NAV_CALC : calculates
  FUND ||--o{ NAV_REPORT : publishes
  FUND ||--o{ RAG_DOCUMENT : indexes
  RAG_DOCUMENT ||--o{ RAG_CHUNK : split_into
  MARKET_SYMBOL ||--o{ EOD_BAR : prices
  HOLDING }o--|| MARKET_SYMBOL : "symbol"
  USER ||--o{ AUDIT_LOG : audited
  INVESTOR {
    uuid id PK
    uuid user_id UK
    string ekyc_status
    uuid fund_id optional
  }
  FUND {
    uuid id PK
    string code UK
    string currency
  }
  NAV_CALC {
    uuid id PK
    date trading_date
    decimal nav_per_share
  }
  PAYMENT_TXN {
    uuid id PK
    uuid investor_id
    string status
    string idempotency_key UK
  }
```

*Hình 2.8 — ERD tổng thể (quan hệ logic giữa các miền dữ liệu)*

**Luồng dữ liệu chính trên ERD tổng:**

1. **Onboarding:** `USER` (Identity) → `INVESTOR` (Profile) → trạng thái eKYC → cho phép `PAYMENT_TXN` và `ORDER`.
2. **Vận hành quỹ:** `FUND` ↔ `PORTFOLIO` (Trading) + `HOLDING` (Accounting) + giá `EOD_BAR` (MarketData) → `NAV_CALC`.
3. **Công bố:** `NAV_CALC` tham chiếu khi tạo `NAV_REPORT` + file đính kèm — nhà đầu tư tải qua FundBalance.
4. **AI:** `RAG_DOCUMENT` theo `fund_id`; `RAG_CHUNK` phục vụ truy vấn có nguồn (UC-13/14).
5. **Truy vết:** mọi thao tác nhạy cảm ghi `AUDIT_LOG` (user_id, entity_type, entity_id).

---

### 2.4.3 Module Định danh và Hồ sơ nhà đầu tư

**Dịch vụ:** IdentityService + InvestorProfileService.

**Vai trò:** Cấp tài khoản đăng nhập (OpenID Connect), lưu hồ sơ nhà đầu tư và tài khoản ngân hàng liên kết thanh toán; là “master” của `InvestorId` dùng xuyên suốt Payment, Trading, FundBalance.

| Thực thể / bảng | Khóa chính | Quan hệ nội bộ | Ghi chú nghiệp vụ |
| :--- | :--- | :--- | :--- |
| `AbpUsers` (+ bảng ABP/OpenIddict) | `Id` | 1–1 `AppInvestors` qua `UserId` | Email UK, mật khẩu hash, vai (investor/specialist/admin) |
| `AppSpecialistRegistrationRequests` | `Id` | `UserId` → user | Đăng ký chuyên viên chờ duyệt |
| `AppInvestors` | `Id` | 1–N `AppBankAccounts`; owned address | `ekyc_status`, thông tin liên hệ, `fund_id` tham gia |
| `AppBankAccounts` | `Id` | FK `InvestorId` | Tài khoản ngân hàng nhận/chi |
| `AppInvestorIdentityDocuments` | `Id` | `InvestorId` (indexed) | Metadata file CMND/CCCD đã upload |
| `DashboardPreferences` | `Id` | UK `InvestorId` | Tùy chọn hiển thị bảng điều khiển |

```mermaid
erDiagram
  ABP_USER ||--o| APP_INVESTOR : UserId
  APP_INVESTOR ||--o{ BANK_ACCOUNT : has
  APP_INVESTOR ||--o{ ID_DOC : has
  APP_INVESTOR ||--o| DASHBOARD_PREF : prefers
```

*Hình 2.9 — ERD module Định danh và Hồ sơ*

**Liên kết module khác:** `UserId`/`InvestorId` được Payment và Trading truyền trong API; không có FK sang `sfms_payment` hay `sfms_trading`.

---

### 2.4.4 Module Xác minh điện tử (eKYC)

**Dịch vụ:** EkycService — CSDL `sfms_ekyc`, schema `ekyc`.

**Vai trò:** Tiếp nhận và lưu trữ hồ sơ xác minh; đồng bộ trạng thái **Pending / Verified / Rejected** sang `AppInvestors.ekyc_status` (InvestorProfile) để khóa/mở đặt lệnh và nạp tiền.

Trong phạm vi đồ án, **luồng eKYC trên giao diện** đã triển khai (nộp ảnh, duyệt admin); lớp persistence domain riêng (`EkycSubmission`, `EkycDocument`…) đang dùng chung hạ tầng ABP của host và metadata tài liệu ở InvestorProfile. Mô hình logic:

| Thực thể (logic) | Thuộc tính chính | Quan hệ |
| :--- | :--- | :--- |
| `EkycSubmission` | `id`, `investor_id`, `status`, `submitted_at` | 1–N `EkycDocument` |
| `EkycDocument` | `type`, `storage_path`, `verified_flag` | thuộc một submission |
| `Investor` (profile) | `ekyc_status` | cập nhật khi duyệt |

```mermaid
erDiagram
  INVESTOR ||--o{ EKYC_SUBMISSION : submits
  EKYC_SUBMISSION ||--o{ EKYC_DOCUMENT : contains
```

*Hình 2.10 — ERD module eKYC (mô hình logic)*

---

### 2.4.5 Module Kiểm toán

**Dịch vụ:** AuditService — `sfms_audit.audit_logs` (Dapper, append-only).

**Vai trò:** Ghi nhận thao tác quản trị (duyệt eKYC, công bố báo cáo, thay đổi cấu hình…) phục vụ tra cứu UC-19; **không** sửa/xóa bản ghi.

| Cột tiêu biểu | Kiểu | Mô tả |
| :--- | :--- | :--- |
| `id` | UUID | PK |
| `timestamp` | timestamptz | Thời điểm |
| `user_id` | UUID | Người thực hiện (logic → Identity) |
| `action` | varchar | Tên hành động |
| `entity_type`, `entity_id` | varchar / UUID | Đối tượng bị tác động |
| `details` | jsonb/text | Ngữ cảnh bổ sung |
| `result` | varchar | Success / Fail |

Chỉ mục: `timestamp`, `user_id`, `(entity_type, entity_id)`, `action` — hỗ trợ lọc theo khoảng ngày trên UI admin.

*Hình 2.11 — ERD module Kiểm toán (một thực thể `audit_logs`)*

---

### 2.4.6 Module Giao dịch và Danh mục

**Dịch vụ:** TradingService — `sfms_trading`, schema `trading`.

**Vai trò:** Sổ lệnh và vị thế **cấp quỹ** — danh mục đầu tư, lệnh mua/bán, vị thế theo mã, sổ tiền mặt, phát hành/chuyển **chứng chỉ quỹ** nội bộ; nền cho báo cáo danh mục và đầu vào Accounting.

**Nhóm thực thể cốt lõi (đã dùng trong báo cáo):**

| Nhóm | Bảng tiêu biểu | Quan hệ |
| :--- | :--- | :--- |
| Danh mục | `portfolios`, `positions`, `cash_ledger` | `portfolio_id` → một quỹ (logic) |
| Luồng tiền | `portfolio_money_flows` | `CapitalContribution` (tiền vào) / `CapitalWithdrawal` (tiền ra) cấp danh mục |
| Lệnh | `orders`, `order_status_history`, `executions` | `order` → `portfolio` |
| Chứng chỉ quỹ | `fund_certificate_types`, `fund_certificate_balances`, `fund_certificate_transfers` | Số dư CCQ theo loại chứng chỉ |
| Phân bổ | `allocation_plans`, `allocation_targets` | Mục tiêu tỷ trọng danh mục |

Các bảng **tái cơ cấu / thanh lý / settlement** (`rebalance_*`, `liquidation_*`, …) có trong schema nhưng **ngoài phạm vi** kiểm thử báo cáo (mục 1.3).

```mermaid
erDiagram
  PORTFOLIO ||--o{ POSITION : holds
  PORTFOLIO ||--o{ ORDER : places
  ORDER ||--o{ EXECUTION : fills
  PORTFOLIO ||--o{ CERT_BALANCE : cert_units
  CERT_TYPE ||--o{ CERT_BALANCE : defines
```

*Hình 2.12 — ERD module Giao dịch (lõi)*

**Liên kết:** `portfolio_id` / mã quỹ tham chiếu Accounting `Holdings`; `InvestorId` xuất hiện ở FundBalance khi map lệnh subscription sang chứng chỉ nhà đầu tư.

---

### 2.4.7 Module Số dư quỹ, Ví và Thanh toán

**Dịch vụ:** FundBalanceService + PaymentService.

**Vai trò:** **Sổ cái nhà đầu tư** — ví tiền, số lượng chứng chỉ quỹ theo từng nhà đầu tư; **thanh toán** PayOS; **báo cáo NAV** đã công bố (Draft/Published) và file đính kèm.

**FundBalance (`fund_balance`):**

| Bảng | Khóa / quan hệ | Mô tả |
| :--- | :--- | :--- |
| `investor_wallet_balances` | PK (`investor_id`, `currency`) | Số dư tiền khả dụng |
| `investor_certificate_positions` | PK (`investor_id`, `fund_id`) | Số CCQ nắm giữ |
| `certificate_movements` | `id`, UK `idempotency_key` | Biến động phát hành/rút CCQ |
| `certificate_requests` | `id` | Yêu cầu mua/bán CCQ chờ xử lý |
| `fund_admin_summaries` | PK `fund_id` | Tóm tắt AUM/NAV phía quản trị |
| `nav_reports` | `id`, FK artifacts | Trạng thái Draft/Published, `valuation_date` |
| `nav_report_artifacts` | `report_id` → `nav_reports` | Blob PDF/XLSX/HTML |

**Payment (`sfms_payment`):**

| Bảng | Khóa | Mô tả |
| :--- | :--- | :--- |
| `PaymentTransactions` | `TransactionId` | `InvestorId`, số tiền, PayOS order code UK, `IdempotencyKey` UK, trạng thái |

```mermaid
erDiagram
  INVESTOR ||--o{ WALLET_BALANCE : owns
  INVESTOR ||--o{ CERT_POSITION : holds
  INVESTOR ||--o{ PAYMENT_TXN : pays
  FUND ||--o{ NAV_REPORT : publishes
  NAV_REPORT ||--o{ NAV_ARTIFACT : has_file
  PAYMENT_TXN }o--|| INVESTOR : InvestorId
```

*Hình 2.13 — ERD module Số dư quỹ và Thanh toán*

**Luồng đồng bộ:** Webhook PayOS hoàn tất → cập nhật `PaymentTransactions` → event → cộng `investor_wallet_balances` / phát hành CCQ (`certificate_movements`) — đảm bảo idempotency khi webhook lặp.

---

### 2.4.8 Module Dữ liệu thị trường

**Dịch vụ:** MarketDataService — `sfms_market_data`, schema `market_data`; cache Redis cho quote tức thời.

**Vai trò:** Cung cấp giá và nến cuối ngày (EOD) cho tra cứu thị trường (UC-06) và **định giá holdings** khi Accounting tính NAV.

| Bảng | Khóa | Mô tả |
| :--- | :--- | :--- |
| `market_symbols` | PK `symbol` | Registry mã, sàn, nguồn VnStock |
| `market_quotes` | `id` bigserial | Chuỗi giá intraday / last |
| `eod_bars` | UK (provider, exchange, symbol, bar_date) | OHLCV cuối phiên — **đầu vào NAV** |
| `price_overrides` | PK `symbol` | Giá thủ công admin khi thiếu EOD |
| `market_alert_rules`, `market_alert_events` | — | Cảnh báo biến động giá |

```mermaid
erDiagram
  MARKET_SYMBOL ||--o{ EOD_BAR : history
  MARKET_SYMBOL ||--o{ QUOTE : realtime
  MARKET_SYMBOL ||--o| PRICE_OVERRIDE : optional
```

*Hình 2.14 — ERD module Dữ liệu thị trường*

**Liên kết:** Accounting đọc `eod_bars` / `MarketPrices` theo `symbol` + `trading_date`; không FK — truy vấn theo mã và ngày.

---

### 2.4.9 Module Kế toán và Giá trị tài sản ròng (NAV)

**Dịch vụ:** AccountingService — schema `accounting` (CSDL `sfms_accounting` hoặc schema trong `sfms_fund_balance` tùy môi trường triển khai).

**Vai trò:** Master data quỹ, danh mục kế toán (holdings, nợ), lịch phí; **tính NAV** theo công thức Chương 1; lưu lịch sử `NavCalculations` (worker 17:00 hoặc tính thủ công UC-08).

| Bảng | Quan hệ | Mô tả |
| :--- | :--- | :--- |
| `Funds` | 1–N `FundShareClasses`, `Holdings`, `Liabilities` | Mã quỹ, tiền tệ |
| `FundShareClasses` | FK `FundId` | Số CCQ lưu hành, NAV khởi tạo |
| `Holdings` | FK `FundId` | `symbol`, `quantity`, `asset_class` (Stock/Bond/Cash/ETF) |
| `Liabilities` | FK `FundId` | Nợ phải trả: loại, số tiền, ngày phát sinh, hạn, trạng thái Pending/Paid; API và UI **Công nợ** |
| `MarketPrices` | theo symbol/date | Giá định giá tại ngày tính |
| `NavCalculations` | FK `FundId` | `total_assets`, `total_liabilities`, `nav_per_share`, JSON chi tiết |

```mermaid
erDiagram
  FUND ||--o{ SHARE_CLASS : has
  FUND ||--o{ HOLDING : owns
  FUND ||--o{ LIABILITY : owes
  FUND ||--o{ NAV_CALC : produces
  HOLDING }o--|| MARKET_PRICE : valued_by
```

*Hình 2.15 — ERD module Kế toán NAV*

**Liên kết:** Đọc vị thế/giá từ Trading và MarketData ở tầng ứng dụng; kết quả `nav_per_share` tham chiếu khi tạo `nav_reports` ở FundBalance.

---

### 2.4.10 Module Trí tuệ nhân tạo — RAG tài liệu quỹ

**Dịch vụ:** FinancialRAGService — `sfms_rag`, schema `rag`, extension **pgvector**.

**Vai trò:** Lưu PDF báo cáo quỹ, tách đoạn, embedding vector; phục vụ hỏi đáp có **nguồn trích dẫn** (UC-13 admin, UC-14 khách/chuyên viên).

| Bảng | Quan hệ | Mô tả |
| :--- | :--- | :--- |
| `rag_documents` | — | `fund_id`, `status` (processing/ready), `storage_path` |
| `rag_chunks` | FK `document_id` CASCADE | `content`, `embedding` vector (HNSW) |
| `rag_query_logs` | — | Câu hỏi, câu trả lời, `sources` JSON, độ trễ |

```mermaid
erDiagram
  RAG_DOCUMENT ||--o{ RAG_CHUNK : split_into
  RAG_DOCUMENT {
    uuid id PK
    string fund_id
    string status
  }
  RAG_CHUNK {
    uuid id PK
    vector embedding
    text content
  }
```

*Hình 2.16 — ERD module RAG tài liệu quỹ*

**Phân tách tenant:** Tài liệu **công khai** (khách) và **nội bộ** (chuyên viên) lọc theo `fund_id` + policy truy cập — không lưu chung bảng với Trading.

---

### 2.4.11 Tóm tắt toàn vẹn dữ liệu

| Miền | Thực thể “neo” | Module tiêu thụ |
| :--- | :--- | :--- |
| Con người | `USER`, `INVESTOR` | Toàn hệ thống |
| Quỹ | `FUND`, `PORTFOLIO` | Trading, Accounting, RAG, báo cáo |
| Sổ nhà đầu tư | `CERT_POSITION`, `WALLET`, `PAYMENT_TXN` | FundBalance, Payment |
| Giá thị trường | `EOD_BAR`, `MARKET_SYMBOL` | MarketData → Accounting |
| Kết quả kỳ | `NAV_CALC`, `NAV_REPORT` | Accounting → FundBalance → NĐT |
| Tri thức | `RAG_DOCUMENT`, `RAG_CHUNK` | AI, cổng công khai |
| Truy vết | `AUDIT_LOG` | Admin |

Thiết kế này bảo đảm **tách miền rõ** nhưng vẫn có **mạch nghiệp vụ khép kín** từ đăng ký → eKYC → nạp tiền → đặt lệnh → tính NAV → công bố báo cáo → hỏi đáp tài liệu, phù hợp các ca sử dụng Chương 1 và kiểm thử Chương 3.


## 2.5 Đặc tả các thực thể

*Mục 2.4 đã trình bày ERD tổng thể và phân tích theo module; mục 2.5 bổ sung **đặc tả cột** cho các thực thể lõi dùng trong kiểm thử và triển khai.*

### 2.5.1 Xác định các thực thể

`Users`, `Investor_Profile`, `Bank_Account`, `Fund`, `Portfolio`, `Fund_Order`, `Portfolio_Position`, `Fund_Position`, `Nav_Calculation`, `Payment`, `Rag_Document`, `Rag_Chunk`, `nav_reports`, `nav_report_artifacts`, …

### 2.5.2 Bảng 2.2 — Thuộc tính & quan hệ (tóm tắt)

| STT | Thực thể | Thuộc tính chính | Quan hệ |
| ---: | :--- | :--- | :--- |
| 1 | Users | id, email, password_hash, role | 1–1 Profile |
| 2 | Investor_Profile | id, user_id, ekyc_status | n Bank_Account |
| 3 | Fund | id, name | 1–1 Portfolio |
| 4 | Portfolio_Position | asset_class, quantity | n Portfolio |
| 5 | Nav_Calculation | nav_date, total_assets, nav_per_share | n Fund |
| 6 | Payment | amount, status, idempotency_key | n User |
| 7 | Rag_Chunk | embedding, content | n Document |

### 2.5.3 Bảng người dùng

| Cột | Kiểu | Ràng buộc |
| :--- | :--- | :--- |
| id | UUID | PK |
| email | VARCHAR | UK, NOT NULL |
| password_hash | VARCHAR | NOT NULL |
| normalized_user_name | VARCHAR | Index |

### 2.5.4 Bảng hồ sơ nhà đầu tư

| Cột | Kiểu | Ràng buộc |
| :--- | :--- | :--- |
| id | UUID | PK |
| user_id | UUID | FK → Users |
| full_name | VARCHAR | |
| ekyc_status | ENUM | Pending/Verified/Rejected |
| fund_id | UUID | FK optional |

### 2.5.5 Bảng vị thế quỹ và danh mục

| Cột | Kiểu | Ghi chú |
| :--- | :--- | :--- |
| id | UUID | PK |
| fund_id / portfolio_id | UUID | FK |
| asset_class | VARCHAR | Stock, Bond, Cash, ETF |
| quantity | DECIMAL(18,4) | FR-TR-01 whole vs fractional |
| as_of | TIMESTAMP | |

### 2.5.6 Bảng tính toán NAV

| Cột | Kiểu | Ghi chú |
| :--- | :--- | :--- |
| id | UUID | PK |
| fund_id | UUID | FK |
| trading_date | DATE | Index |
| total_assets | DECIMAL | VND |
| total_liabilities | DECIMAL | |
| nav_per_share | DECIMAL | NAV/CCQ |
| outstanding_shares | DECIMAL | |

### 2.5.7 Bảng báo cáo NAV

| Cột | Kiểu | Ghi chú |
| :--- | :--- | :--- |
| id | UUID | PK |
| fund_id | UUID | |
| status | VARCHAR | Draft / Published |
| valuation_date | DATE | |
| published_at_utc | TIMESTAMP | Nullable |


## 2.6 Thiết kế cơ sở dữ liệu tổng quan

### 2.6.1 Bảng 2.3 — Các CSDL logic (18 dịch vụ)

| CSDL | Dịch vụ |
| :--- | :--- |
| IdentityDB | IdentityService |
| InvestorProfileDB | InvestorProfileService |
| EkycDB | EkycService |
| AuditDB | AuditService |
| FundBalanceDB | FundBalanceService |
| PaymentDB | PaymentService |
| TradingDB | TradingService |
| MarketDataDB | MarketDataService |
| AccountingDB | AccountingService |
| RagDB | FinancialRAGService |
| SentimentDB, PredictiveDB, ForecastDB, NewsDB, EtlDB | AI services |

### 2.6.2 Cài đặt cơ sở dữ liệu vật lý

```bash
cd modules/InvestorManagement
docker compose up -d
# Image: pgvector/pgvector:pg14 — port 5432
# init-databases.sql tạo DB lần đầu
```

*Khi xuất Word: chèn ảnh DBeaver danh sách database + DDL tiêu biểu `nav_calculations`, `rag_chunks`.*

### 2.6.3 Chỉ mục & toàn vẹn

- UK: email, payment reference.
- Index: `nav_date`, `placed_at`, pgvector HNSW/IVFFlat.
- Idempotency: Payment webhook.


### 2.6.4 Kiến trúc triển khai hệ thống

#### Phân lớp

| Lớp | Thành phần |
| :--- | :--- |
| Presentation | Next.js 16, Ant Design 5 |
| Edge | YARP gateway — JWT, rate limit, OTel |
| Domain | 11 .NET IM + Accounting + 6 AI |
| Data | PostgreSQL, Redis, RabbitMQ |

```mermaid
flowchart TB
  FE[Next.js] --> GW[YARP Gateway]
  GW --> IM[InvestorManagement ×11]
  GW --> ACC[Accounting]
  GW --> AI[FastAPI ×5 + ETL]
  IM --> PG[(PostgreSQL)]
  AI --> PG
```

*Hình 2.17 — Kiến trúc triển khai*

#### Bảng định tuyến cổng API

| Prefix | Cluster |
| :--- | :--- |
| `/connect/*` | Identity |
| `/api/accounting/*` | Accounting |
| `/api/trading/*` | Trading |
| `/api/rag/v1/*` | FinancialRAG |
| `/api/sentiment/v1/*` | Sentiment |
| `/api/payments/*` | Payment |
| `/api/fund-balance/*` | FundBalance |
| `/api/ekyc/*` | eKYC |
| `/api/investor-profile/*` | InvestorProfile |
| `/api/market-data/*` | MarketData |
| `/api/predictive/*` | Predictive Analytics |

#### Họa tiết kiến trúc triển khai (tóm tắt)

Bảng dưới đây tóm tắt ánh xạ các họa tiết kiến trúc vào triển khai SFMS:

| Pattern | Áp dụng |
| :--- | :--- |
| API Gateway | YARP — single entry |
| Database per service | 18 schemas |
| Event-driven | RabbitMQ payment, notification |
| CQRS nhẹ | FundBalance read NAV từ Accounting |
| RAG pipeline | Chunk → embed → retrieve → generate |

**Kết luận:** Tổng kết lại, Chương 2 đã hoàn thiện thiết kế cơ sở dữ liệu và mô tả các chức năng cần thiết của hệ thống. Cơ sở dữ liệu được cài đặt với đủ các ràng buộc như khóa duy nhất, khóa chính và khóa ngoại trong từng miền dữ liệu.

# CHƯƠNG 3: CÀI ĐẶT CHƯƠNG TRÌNH

Chương 3 trình bày quá trình cài đặt phần mềm, mô tả các chức năng đã hiện thực trên giao diện và kết quả kiểm thử. Mỗi chức năng được mô tả theo **mô tả**, **người thực hiện** và **cách thao tác trên màn hình** — tương tự cách trình bày mẫu báo cáo tham khảo. Hình minh họa lấy từ bộ chụp `docs/final_report/screenshots/` (môi trường lab, ngày 19/05/2026); bảng ánh xạ đầy đủ nằm trong `screenshots/README.md`.

Môi trường cài đặt (máy phát triển, cơ sở dữ liệu, cổng API) đã nêu ở mục 1.5; chương này tập trung vào **hành vi người dùng** khi vận hành hệ thống SmartFund.

> **Đối chiếu ảnh — điểm cần lưu ý:** (1) Màn **eKYC** nhà đầu tư và **eKYC Processing** quản trị trong ảnh hiện trạng thái *coming soon* / *not implemented* (API/backend vẫn có trong kiểm thử lab). (2) **Góp/rút vốn danh mục** nằm trên **Portfolio Holdings**, không phải màn **Net Flows & Liquidity** (`14-admin-flows.png` — theo dõi & dự báo AI). (3) **Nạp tiền** nhà đầu tư thể hiện rõ trên **Balances** (PayOS, ManualBankTransfer); quản trị dùng **Deposit Approvals** để duyệt giao dịch chưa tự động khớp.

---

## 3.1 Các module về quản trị hệ thống

### 3.1.1 Module "Đăng ký"

- **Mô tả:** Cho phép người dùng tạo tài khoản tham gia hệ thống quỹ.
- **Người thực hiện:** Khách chưa có tài khoản; nhà đầu tư; ứng viên chuyên viên quỹ.
- Khi chọn **Bắt đầu miễn phí** hoặc **Đăng ký** từ trang chủ, người dùng điền họ tên, email, mật khẩu và thông tin hồ sơ theo biểu mẫu. Hệ thống kiểm tra email chưa tồn tại và các trường bắt buộc. Nếu hợp lệ, tài khoản được tạo ở trạng thái chờ hoàn tất xác minh điện tử; nếu không hợp lệ, hiển thị thông báo lỗi.
- Đăng ký chuyên viên quỹ: sau khi gửi hồ sơ, tài khoản ở trạng thái chờ quản trị viên phê duyệt.

![Hình 3.3 — Đăng ký nhà đầu tư](screenshots/03-register.png)

### 3.1.2 Module "Đăng nhập"

- **Mô tả:** Cho phép người đã có tài khoản đăng nhập vào hệ thống.
- **Người thực hiện:** Nhà đầu tư; chuyên viên / quản trị viên.
- Người dùng chọn **Đăng nhập**, nhập email và mật khẩu trên trang xác thực tập trung. Hệ thống kiểm tra thông tin; nếu đúng, chuyển tới **bảng điều khiển nhà đầu tư** hoặc **khu vực quản trị** tùy vai được cấp. Nếu sai, hiển thị thông báo và không mở các chức năng nghiệp vụ.

![Hình 3.2 — Đăng nhập OIDC](screenshots/02-signin-oidc.png)

### 3.1.3 Module "Xác minh điện tử (eKYC)"

**Nộp hồ sơ (nhà đầu tư)**

- **Mô tả:** Cho phép nhà đầu tư gửi giấy tờ tùy thân và ảnh chân dung để xác minh danh tính.
- **Người thực hiện:** Nhà đầu tư đã đăng nhập.
- Sau khi đăng nhập, nhà đầu tư vào mục **eKYC Verification**. Trên bản triển khai được chụp ảnh, màn hình hiển thị thông báo **Module coming soon** (đang tích hợp nhà cung cấp KYC); luồng backend và kiểm thử lab (UC-03) vẫn mô tả ở Chương 1.

![Hình 3.6 — eKYC nhà đầu tư (placeholder trên UI)](screenshots/06-ekyc.png)

**Duyệt hồ sơ (chuyên viên quỹ)**

- **Mô tả:** Chuyên viên xem danh sách hồ sơ chờ duyệt và quyết định chấp nhận hoặc từ chối.
- **Người thực hiện:** Chuyên viên / quản trị viên.
- Menu quản trị có mục **eKYC Processing** (Investor Management). Trên ảnh chụp, nội dung chính vẫn là placeholder *This section is not implemented yet*; khi hoàn thiện UI, chuyên viên sẽ **Duyệt** / **Từ chối** và đồng bộ trạng thái sang hồ sơ nhà đầu tư.

![Hình 3.17 — eKYC Processing (quản trị)](screenshots/17-admin-ekyc.png)

### 3.1.4 Module "Tra cứu nhật ký kiểm toán"

- **Mô tả:** Ghi lại các thao tác quan trọng (duyệt hồ sơ, công bố báo cáo, thao tác quỹ…) để phục vụ tra cứu sau này.
- **Người thực hiện:** Chuyên viên / quản trị viên.
- Tại mục **Nhật ký kiểm toán**, chuyên viên lọc theo thời gian, người dùng hoặc loại thao tác để xem lịch sử. Nhà đầu tư **không** truy cập màn hình này.

![Hình 3.15 — Nhật ký kiểm toán](screenshots/15-admin-audit.png)

---

## 3.2 Các module về cổng thông tin công khai

### 3.2.1 Module "Trang chủ và thông tin thị trường"

- **Mô tả:** Cung cấp thông tin giới thiệu quỹ, dữ liệu thị trường và điểm vào đăng ký/đăng nhập cho người chưa có tài khoản.
- **Người thực hiện:** Khách (chưa đăng nhập).
- Trang chủ hiển thị dải **chỉ số** (VN-INDEX, HNX, UPCOM, VN30), **bản đồ ngành**, **hiệu suất quỹ** (NAV/AUM), **tin tài chính** và khối giới thiệu SmartFund. Khách cuộn xem không cần đăng nhập; có nút **Start Investing Free** / **Sign in to Dashboard**.

![Hình 3.1 — Trang chủ cổng công khai](screenshots/01-landing.png)

### 3.2.2 Module "Hỏi đáp tài liệu quỹ (khách)"

- **Mô tả:** Cho phép khách đặt câu hỏi bằng tiếng Việt về tài liệu quỹ được công bố cho phép truy cập công khai.
- **Người thực hiện:** Khách.
- Trên trang chủ, khách chọn quỹ và nhập câu hỏi tại khối **Trợ lý tài liệu quỹ**. Hệ thống trả lời kèm **đoạn trích nguồn** từ báo cáo đã được đưa vào kho tài liệu. Khách không thực hiện giao dịch tại đây.

*Khối hỏi đáp tài liệu công khai (UC-14) nằm trên cùng trang chủ — xem Hình 3.1.*

---

## 3.3 Các module về nhà đầu tư

### 3.3.1 Module "Bảng điều khiển và hồ sơ cá nhân"

- **Mô tả:** Sau đăng nhập, nhà đầu tư xem tổng quan tài khoản và cập nhật thông tin liên hệ.
- **Người thực hiện:** Nhà đầu tư đã đăng nhập.
- **Dashboard** hiển thị chỉ số thị trường, **Total Portfolio Value**, **Cash Balance**, **Fund Holdings** (ví dụ VIETNAM-GROWTH-FUND, tỷ lệ sở hữu) và lối tắt **Subscribe to Fund** / **Market Sentiment**.

![Hình 3.4 — Bảng điều khiển nhà đầu tư](screenshots/04-investor-dashboard.png)

### 3.3.2 Module "Số dư, ví và chứng chỉ quỹ"

- **Mô tả:** Theo dõi **tiền mặt trong ví**, **chứng chỉ quỹ**, lịch sử nạp và yêu cầu phát hành/rút CCQ — gộp quản lý **tiền vào/ra** phía nhà đầu tư.
- **Người thực hiện:** Nhà đầu tư đã đăng nhập.
- Màn **Balances & History** gồm: (1) **Wallet Balances** — tổng số dư, tổng đã ghi có; (2) **Fund Certificates** — số CCQ, tỷ lệ sở hữu; (3) form **Request Subscription or Redemption** (Issuance / Redemption); (4) bảng **Recent Deposits** (PayOS, ManualBankTransfer, trạng thái Pending/Completed); (5) **Transaction History** (ví dụ bút toán **CertificateTrade** âm — tiền ra khi mua/rút CCQ).

![Hình 3.5 — Số dư, nạp tiền và chứng chỉ quỹ](screenshots/05-investor-balances.png)

### 3.3.3 Module "Nạp tiền (tiền vào)"

- **Mô tả:** Nạp qua PayOS (VietQR / ví điện tử) hoặc chuyển khoản thủ công; hiển thị và theo dõi trên **Balances** và được quản trị duyệt khi cần.
- **Người thực hiện:** Nhà đầu tư; chuyên viên duyệt ngoại lệ.
- Nhà đầu tư tạo lệnh nạp (menu **Deposit** hoặc khu vực deposits trên Balances). Sau PayOS, giao dịch **Completed** và cộng ví. Giao dịch **Pending** hoặc lệch số tiền chuyển sang **Deposit Approvals** (quản trị): duyệt VietQR PayOS, ghi **Record offline**, xem **History**.

![Hình 3.18 — Deposit Approvals (quản trị)](screenshots/18-admin-payments.png)

> **Tiền ra (nhà đầu tư):** Không có rút PayOS end-to-end. Thu hồi vốn qua **Redemption** / giao dịch **CertificateTrade** (mục 3.3.2). **Rút vốn** cấp danh mục: chuyên viên ghi trên **Portfolio Holdings** (mục 3.4.5).

### 3.3.4 Module "Yêu cầu phát hành / rút chứng chỉ quỹ"

- **Mô tả:** Nhà đầu tư gửi yêu cầu **Issuance (subscribe)** hoặc **Redemption**; đây là kênh ghi nhận tham gia/rút khỏi quỹ trên sổ CCQ (khác lệnh CK danh mục quỹ ở mục 3.4.8).
- **Người thực hiện:** Nhà đầu tư.
- Trên **Balances & History**, chọn hành động, số lượng CCQ, tham chiếu thanh toán (nếu có) và **Submit request**. Biến động hiển thị tại **Certificate Movements** và **Transaction History**.

*Minh họa: Hình 3.5 (form Request Subscription or Redemption).*

### 3.3.5 Module "Tải báo cáo đã công bố"

- **Mô tả:** Cho phép nhà đầu tư tải về báo cáo giá trị tài sản ròng đã được ban quản lý quỹ **công bố**.
- **Người thực hiện:** Nhà đầu tư.
- Tại mục **Báo cáo quỹ**, nhà đầu tư chỉ thấy các báo cáo ở trạng thái **Đã công bố**; chọn kỳ báo cáo và định dạng (PDF hoặc tương đương) để tải về. Báo cáo nháp hoặc chưa công bố không hiển thị.

*Nhà đầu tư tải bản **Published** tương tự màn quản trị Hình 3.10.*

### 3.3.6 Module "Xem tâm lý thị trường"

- **Mô tả:** Cho phép nhà đầu tư xem phân loại tâm lý tin tức theo mã chứng khoán.
- **Người thực hiện:** Nhà đầu tư (hoặc khách trên trang công khai tùy bố cục).
- Màn hình **Tâm lý thị trường** hiển thị nhãn (tích cực / trung tính / tiêu cực) và điểm số tham chiếu, hỗ trợ theo dõi tin tức nhanh. Đây là chức năng **tham khảo**, không tự động đặt lệnh.

![Hình 3.7 — Tâm lý thị trường (nhà đầu tư)](screenshots/07-investor-sentiment.png)

---

## 3.4 Các module về quản trị quỹ

### 3.4.1 Module "Quản lý ví và nhà đầu tư"

- **Mô tả:** Cho phép chuyên viên xem danh sách ví/số dư của nhà đầu tư trong quỹ.
- **Người thực hiện:** Chuyên viên / quản trị viên.
- Màn **Wallet Search** (Investor Management): tìm theo tên, email, số định danh; cột **Balance**, **Wallet currencies**, **Last activity**; nút **Open** xem chi tiết điều chỉnh ví.

![Hình 3.8 — Wallet Search](screenshots/08-admin-wallets.png)

### 3.4.2 Module "Tính giá trị tài sản ròng"

**Chạy tính thủ công**

- **Mô tả:** Cho phép chuyên viên chọn quỹ và ngày giao dịch để tính giá trị tài sản ròng và giá một chứng chỉ quỹ.
- **Người thực hiện:** Chuyên viên / quản trị viên.
- Màn **NAV Calculation**: chọn **Trading date**, **Fund**, bấm **Calculate NAV**; bảng **Recent NAV Calculations** có cột **Total assets**, **Total liabilities**, **NAV/share**; có **Export Report** (PDF, Excel, CSV, HTML).

![Hình 3.9 — NAV Calculation](screenshots/09-admin-nav.png)

**Tính tự động theo lịch**

- **Mô tả:** Hệ thống có thể tự tính giá trị tài sản ròng vào cuối ngày làm việc (mặc định khoảng 17:00) cho các quỹ đang hoạt động.
- **Người thực hiện:** Hệ thống (tự động); chuyên viên xem lại kết quả trên màn hình lịch sử.
- Sau khi chạy tự động, chuyên viên kiểm tra log/kết quả trên cùng màn hình NAV và xử lý quỹ nào tính lỗi (ví dụ thiếu giá).

### 3.4.3 Module "Tạo và công bố báo cáo quỹ"

- **Mô tả:** Cho phép chuyên viên tạo bản nháp báo cáo, xem trước và **công bố** chính thức cho nhà đầu tư.
- **Người thực hiện:** Chuyên viên / quản trị viên.
- Màn **Published NAV Reports**: **+ Create Report**, lọc fund/status; cột **Draft** / **Published**; thao tác Preview, Download (HTML/PDF/XLSX), **Publish**.

![Hình 3.10 — Published NAV Reports](screenshots/10-admin-nav-reports.png)

### 3.4.4 Module "Bảng điều khiển quản trị"

- **Mô tả:** Tổng quan AUM, số quỹ active, biểu đồ hiệu suất danh mục và cảnh báo.
- **Người thực hiện:** Chuyên viên / quản trị viên.
- **Admin Dashboard** hiển thị **Total AUM**, **Active Funds**, **Portfolio Performance Timeline**, liên kết **View full audit log**.

![Hình 3.16 — Admin Dashboard](screenshots/16-admin-dashboard.png)

### 3.4.5 Module "Quản lý danh mục tài sản và luồng tiền danh mục"

- **Mô tả:** Theo dõi **vị thế** danh mục quỹ và ghi **góp vốn / rút vốn** (`CapitalContribution` / `CapitalWithdrawal`) — bổ sung cho nạp PayOS từng nhà đầu tư.
- **Người thực hiện:** Chuyên viên / quản trị viên.
- Menu **Portfolio & Trading → Portfolio Holdings**: xem `positions`, `cash_ledger`; form chọn **Capital contribution** hoặc **Capital withdrawal**, nhập số tiền, nguồn/lý do, lưu vào `portfolio_money_flows`. (Chạy lại `capture-report-screenshots.mjs` để có file `20-admin-portfolio.png`.)

*Hình 3.19 — Portfolio Holdings (file `20-admin-portfolio.png` sau khi chụp lại; cấu trúc menu xác nhận trên UI).*

### 3.4.6 Module "Quản lý lệnh chứng khoán danh mục"

- **Mô tả:** Tạo, duyệt và theo dõi lệnh mua/bán mã CK trong danh mục quỹ (VCB, VIC, FPT…), tách khỏi lệnh CCQ nhà đầu tư.
- **Người thực hiện:** Chuyên viên / quản trị viên.
- **Order Management**: **+ New order**, **Settlements**, bảng ORDER / SIDE / QTY / EXECUTED; panel lịch sử trạng thái từng lệnh.

![Hình 3.20 — Order Management](screenshots/19-admin-orders.png)

### 3.4.7 Module "Quản lý công nợ phải trả"

- **Mô tả:** Quản lý **Debt & Payables** — phí quản lý và khoản phải trả khác; ảnh hưởng cột **Total liabilities** khi tính NAV (Hình 3.9).
- **Người thực hiện:** Chuyên viên / quản trị viên.
- Menu **NAV & Accounting → Debt & Payables**: tạo khoản nợ, sửa, **Mark paid**. (File `21-admin-liabilities.png` khi chụp lại script.)

*Hình 3.21 — Debt & Payables (file `21-admin-liabilities.png` sau khi chụp lại).*

---

## 3.5 Các module về trí tuệ nhân tạo

### 3.5.1 Module "Phân tích tâm lý tin tức"

- **Mô tả:** Phân loại tin tài chính theo mức độ tích cực / trung tính / tiêu cực cho từng mã.
- **Người thực hiện:** Chuyên viên / quản trị viên (xem); dữ liệu cũng hiển thị cho khách/nhà đầu tư ở mức tổng hợp.
- Trên màn hình **Tâm lý thị trường** (quản trị), chuyên viên chọn mã hoặc khoảng thời gian, xem biểu đồ và danh sách tin đã phân loại. Kết quả mang tính **hỗ trợ theo dõi**, không thay thế quyết định đầu tư của con người.

![Hình 3.12 — Market Sentiment (quản trị)](screenshots/12-admin-sentiment.png)

### 3.5.2 Module "Hỏi đáp tài liệu quỹ (chuyên viên)"

**Tải tài liệu**

- **Mô tả:** Cho phép chuyên viên đưa báo cáo PDF của quỹ vào kho tài liệu phục vụ hỏi đáp.
- **Người thực hiện:** Chuyên viên / quản trị viên.
- Tại mục **Trí tuệ nhân tạo — Tài liệu quỹ**, chọn quỹ và tải file PDF. Hệ thống hiển thị trạng thái **Đang xử lý** rồi **Sẵn sàng** khi đã lập chỉ mục xong.

**Đặt câu hỏi và nhận câu trả lời**

- **Mô tả:** Cho phép đặt câu hỏi tiếng Việt; câu trả lời kèm trích dẫn đoạn trong báo cáo nguồn.
- **Người thực hiện:** Chuyên viên / quản trị viên.
- Nhập câu hỏi (ví dụ về cơ cấu danh mục, rủi ro, kết quả kinh doanh). Hệ thống hiển thị câu trả lời và danh sách **nguồn trích dẫn** để kiểm chứng. Thời gian phản hồi phụ thuộc độ dài tài liệu và tải hệ thống (thường vài giây).

![Hình 3.11 — Financial RAG](screenshots/11-admin-rag.png)

### 3.5.3 Module "Dự báo dòng tiền (AI)"

- **Mô tả:** Dự báo luồng tiền nộp/rút và thanh khoản bằng mô hình học máy (UC-11) — **tham khảo**, không thay ghi sổ góp/rút thủ công.
- **Người thực hiện:** Chuyên viên / quản trị viên.
- **Flow Forecast** (`/admin/ai/forecast`): chọn quỹ, biểu đồ **AI Cash Flow Forecast**, **Liquidity Intelligence**, cấu hình scheduler và **Run now**.

![Hình 3.13 — Flow Forecast](screenshots/13-admin-forecast.png)

### 3.5.4 Module "Theo dõi thanh khoản (Net Flows)"

- **Mô tả:** Theo dõi subscription/redemption và dự báo AI trên một màn hình riêng — khác form **CapitalContribution** trên Portfolio Holdings.
- **Người thực hiện:** Chuyên viên / quản trị viên.
- **Net Flows & Liquidity** (`/admin/flows`): lọc theo thời gian/quỹ, bảng DATE / PORTFOLIO / TYPE / NET AMOUNT; widget **AI Forecast** và **Market Price Pulse**.

![Hình 3.14 — Net Flows & Liquidity](screenshots/14-admin-flows.png)

---

## 3.6 Đánh giá

### 3.6.1 Kết quả kiểm thử chức năng

Các chức năng ở mục 3.1–3.5 (gồm quản lý **tài sản danh mục**, **luồng tiền** và **công nợ** tại mục 3.4.5–3.4.7) được kiểm thử lại trên môi trường thử nghiệm theo **ca sử dụng** Chương 1. Mỗi kịch bản gắn mã ca (UC) để truy vết yêu cầu → thiết kế → kiểm chứng.

#### Bảng 3.1 — Đăng nhập và đăng ký (UC-02)

| ID | UC | Mục tiêu | Input | Kết quả mong đợi | Thực tế | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-AUTH-01 | UC-02 | Đăng nhập hợp lệ | Email/mật khẩu đúng | Vào được bảng điều khiển | Phiên đăng nhập thành công | Pass |
| TC-AUTH-02 | UC-02 | Sai mật khẩu | Credential sai | Thông báo lỗi | Hiển thị lỗi | Pass |
| TC-AUTH-04 | NFR-03 | Chưa đăng nhập | Không có phiên | Chuyển trang đăng nhập | Chuyển hướng đúng | Pass |
| TC-AUTH-05 | NFR-03 | Sau đăng nhập | Phiên hợp lệ | Xem được hồ sơ | Hiển thị hồ sơ | Pass |

#### Bảng 3.2 — Xác minh điện tử và hồ sơ (UC-03, UC-04)

| ID | UC | Mục tiêu | Input | Kết quả mong đợi | Thực tế | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-EKYC-01 | UC-04 | Nộp hồ sơ | Ảnh giấy tờ + chân dung | Chờ duyệt | Chờ duyệt | Pass |
| TC-EKYC-02 | UC-04 | File sai | Không phải ảnh | Từ chối | Báo lỗi | Pass |
| TC-PROF-01 | UC-04 | Cập nhật hồ sơ | Sửa liên hệ | Lưu thành công | Cập nhật được | Pass |

#### Bảng 3.3 — Thanh toán và thông báo (UC-16, UC-17)

| ID | UC | Mục tiêu | Kết quả mong đợi | Thực tế | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| TC-PAY-01 | UC-16 | Tạo đơn nạp PayOS | Mã / VietQR | Tạo đơn OK | Pass |
| TC-PAY-02 | UC-16 | Thanh toán thành công | Số dư tăng | +5.000.000 VND (lab) | Pass |
| TC-PAY-04 | UC-16 | Trùng xác nhận | Chỉ cộng một lần | Một lần cộng | Pass |
| TC-NTF-01 | UC-17 | Thông báo | Có thông báo trong app | Hiển thị | Pass |

#### Bảng 3.4 — Giao dịch và thị trường (UC-05, UC-06)

| ID | UC | Mục tiêu | Kết quả mong đợi | Thực tế | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| TC-MKT-01 | UC-06 | Xem giá mã | Giá hiển thị | Đúng dữ liệu | Pass |
| TC-TRD-01 | UC-05 | Chưa eKYC | Từ chối | Báo cần eKYC | Pass |
| TC-TRD-02 | UC-05 | Lệnh hợp lệ | Ghi nhận lệnh | Confirmed | Pass |
| TC-TRD-03 | UC-05 | Quy tắc số lượng | CP từ chối lẻ; quỹ chấp nhận | Đúng quy tắc | Pass |

#### Bảng 3.5 — Giá trị tài sản ròng (UC-08, UC-09)

| ID | UC | Mục tiêu | Kết quả mong đợi | Thực tế | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| TC-NAV-01 | UC-08 | Tính thành công | Giá trị/CCQ > 0 | ≈ 9.866,68 VND | Pass |
| TC-NAV-03 | UC-08 | Thiếu giá mã | Báo lỗi | Thông báo thiếu giá | Pass |
| TC-NAV-06 | UC-08 | Tính tự động 17:00 | Tính các quỹ active | 3/0 thành công/lỗi | Pass |

#### Bảng 3.6 — Trí tuệ nhân tạo (UC-10 … UC-14)

| ID | UC | Mục tiêu | Kết quả mong đợi | Thực tế | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| TC-SEN-01 | UC-10 | Tâm lý theo mã | Nhãn + điểm | Hiển thị đúng | Pass |
| TC-RAG-01 | UC-13 | Tải PDF | Sẵn sàng hỏi đáp | ready | Pass |
| TC-RAG-03 | UC-14 | Hỏi đáp | Trả lời + nguồn | ~3 s, 4 nguồn | Pass |

#### Bảng 3.7 — Kiểm toán (UC-19)

| ID | UC | Mục tiêu | Kết quả mong đợi | Thực tế | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| TC-AUD-01 | UC-19 | Tra nhật ký | Danh sách log | Hiển thị | Pass |
| TC-ADM-01 | FR-OP-02 | Phân quyền | NĐT không vào quản trị | Từ chối | Pass |

#### Bảng 3.12 — Báo cáo (UC-23 … UC-28)

| ID | UC | Mục tiêu | Kết quả mong đợi | Thực tế | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| TC-RP-01 | UC-23 | Xuất NAV | File tải được | XLSX/PDF OK | Pass |
| TC-RP-02 | UC-24 | Công bố | NĐT thấy bản công bố | Published | Pass |
| TC-RP-03 | UC-25 | NĐT tải báo cáo | PDF hợp lệ | Tải được | Pass |

**Bảng 3.11 — Tổng hợp (ma trận đầy đủ trên lab)**

| Nhóm | Tổng TC | Pass | Fail |
| :--- | ---: | ---: | ---: |
| Đăng nhập, đăng ký | 6 | 6 | 0 |
| eKYC, hồ sơ | 4 | 4 | 0 |
| Thanh toán | 5 | 5 | 0 |
| Giao dịch, thị trường | 4 | 4 | 0 |
| NAV | 6 | 6 | 0 |
| AI | 7 | 7 | 0 |
| Kiểm toán | 2 | 2 | 0 |
| Báo cáo | 6 | 6 | 0 |
| **Tổng** | **40** | **40** | **0** |

*Tái cơ cấu, thanh lý danh mục không nằm trong phạm vi kiểm thử báo cáo.*

### 3.6.2 Hiệu năng (môi trường thử nghiệm)

Trên máy lab (Windows 11, 32 GB RAM), đo thử thao tác đọc dữ liệu:

**Bảng 3.8 — Thời gian phản hồi điển hình**

| Thao tác | p50 (ms) | p95 (ms) |
| :--- | ---: | ---: |
| Xem giá một mã | 42 | 118 |
| Xem số dư | 56 | 142 |
| Xem hồ sơ | 38 | 95 |
| Tính giá trị tài sản ròng (một quỹ) | 890 | 1 420 |
| Hỏi đáp tài liệu | 2 100 | 3 650 |

**Bảng 3.9 — Kết quả tính NAV mẫu (quỹ lab)**

| Chỉ tiêu | Giá trị |
| :--- | :--- |
| Tổng tài sản | 12 458 750 000 VND |
| Tổng nợ | 125 400 000 VND |
| Số chứng chỉ lưu hành | 1 250 000 |
| **Giá trị trên một chứng chỉ** | **9 866,68 VND** |

Tính giá trị tài sản ròng và hỏi đáp chậm hơn vì tổng hợp nhiều dữ liệu; phù hợp chạy theo lịch hoặc ngoài giờ cao điểm.

### 3.6.3 Kết quả đạt được

Hệ thống đã hiện thực được các nhóm nghiệp vụ chính của quỹ thành viên:

- **Onboarding số:** đăng ký, đăng nhập, eKYC, nhật ký kiểm toán.
- **Vận hành quỹ:** quản lý **tài sản danh mục**, **tiền vào** (PayOS), **tiền ra** (bán chứng chỉ quỹ / luồng rút vốn danh mục), **công nợ**, tính và công bố giá trị tài sản ròng, đặt lệnh có kiểm tra hợp lệ, báo cáo cho nhà đầu tư.
- **Cổng công khai:** thị trường, tin, tâm lý, hỏi đáp tài liệu cho khách.
- **Hỗ trợ quyết định:** phân tích tâm lý, hỏi đáp tài liệu có nguồn, dự báo tham khảo.
- **Giao diện:** 18 màn hình minh họa trong thư mục ảnh báo cáo; đủ bám các ca sử dụng Chương 1.

### 3.6.4 Hạn chế

| Hạn chế | Mô tả |
| :--- | :--- |
| Môi trường thử | PayOS dùng môi trường thử nghiệm; chưa triển khai production đầy đủ |
| Đối chiếu ngân hàng lưu ký | Chưa đối chiếu tự động với số liệu custodian thật |
| Tải đồng thời | Chưa đo với hàng chục người dùng cùng lúc |
| Một số nghiệp vụ nâng cao | Tái cơ cấu, thanh lý danh mục chưa kiểm thử trong báo cáo |
| Hỏi đáp tài liệu | Thỉnh thoảng trả lời chưa đủ chi tiết dù vẫn có nguồn |

### 3.6.5 Kỹ năng tích lũy

Qua đồ án, các hướng kỹ năng được củng cố gồm: phân tích nghiệp vụ quỹ thành viên, thiết kế giao diện theo vai người dùng, tích hợp thanh toán và trí tuệ nhân tạo có kiểm chứng nguồn, cùng quy trình kiểm thử và viết báo cáo kỹ thuật — làm cơ sở cho triển khai thực tế sau này.

**Kết luận chương:** Chương 3 đã trình bày các module chức năng trên giao diện — trong đó có **quản lý tài sản danh mục**, **quản lý tiền** (tiền vào PayOS; tiền ra qua bán chứng chỉ quỹ và luồng góp/rút vốn danh mục), **quản lý công nợ** — minh họa bằng hình ảnh và đánh giá kết quả kiểm thử. Hệ thống đáp ứng các yêu cầu cốt lõi đã đặt ra ở Chương 1 và Chương 2 trong phạm vi môi trường thử nghiệm của đồ án.

# KẾT LUẬN

Đồ án đã hiện thực **hệ thống quản lý quỹ đầu tư thông minh** — nền tảng quản lý quỹ thành viên thông minh với **kiểm tra hợp lệ lệnh**, **NAV tự động** và **AI hỗ trợ quyết định** (RAG, sentiment, predictive). Báo cáo theo cấu trúc **Chương 1 (khảo sát & phân tích)**, **Chương 2 (thiết kế hệ thống)** và **Chương 3 (cài đặt chương trình)** nhằm làm rõ bài toán kinh doanh, nền tảng công nghệ và mô hình triển khai trước khi đánh giá kết quả thực nghiệm.

**Kiến nghị phát triển:**

| Ưu tiên | Hạng mục |
| :---: | :--- |
| P1 | Multi-tenancy; RAG production (RAGAS, cost cap) |
| P2 | PayOS live; đối chiếu NAV ngân hàng giám sát thật |
| P2 | CI/CD, Prometheus/Grafana |
| P3 | Mobile app; i18n đầy đủ |
| P4 | VaR, stress test; XAI cho RAG |

# TÀI LIỆU THAM KHẢO

1. Volosoft, *ABP Framework Documentation*, https://abp.io/docs/latest/
2. Microsoft, *ASP.NET Core*, https://learn.microsoft.com/aspnet/core/
3. Microsoft, *Architecting Cloud-Native .NET Apps*, https://learn.microsoft.com/dotnet/architecture/
4. OpenID Foundation, *OpenID Connect Core*, https://openid.net/specs/openid-connect-core-1_0.html
5. IETF RFC 7636, *PKCE*, https://datatracker.ietf.org/doc/html/rfc7636
6. Next.js, *Documentation*, https://nextjs.org/docs
7. FastAPI, https://fastapi.tiangolo.com/
8. LangChain, *RAG*, https://python.langchain.com/docs/concepts/rag/
9. PostgreSQL & pgvector documentation
10. Lewis Tunstall et al., *NLP with Transformers*, O'Reilly, 2022
11. Newman, *Building Microservices*, 2nd ed., O'Reilly, 2021
12. Văn bản pháp luật VN về quỹ đầu tư (phiên bản hiện hành)


*Khi xuất Word: đánh số hình/bảng, bổ sung Mục lục tự động, kiểm tra ảnh `screenshots/`.*
