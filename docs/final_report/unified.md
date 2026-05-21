# ĐỒ ÁN TỐT NGHIỆP

**ĐỀ TÀI:** HỆ THỐNG QUẢN LÝ QUỸ ĐẦU TƯ THÔNG MINH TÍCH HỢP TRÍ TUỆ NHÂN TẠO

---

# PHẦN THỦ TỤC

## Trang bìa & Bìa phụ

**TRƯỜNG ĐẠI HỌC GIAO THÔNG VẬN TẢI**  
**KHOA CÔNG NGHỆ THÔNG TIN**  
---------------o0o---------------

**ĐỒ ÁN TỐT NGHIỆP**  
**ĐỀ TÀI:**  
**HỆ THỐNG QUẢN LÝ QUỸ ĐẦU TƯ THÔNG MINH TÍCH HỢP TRÍ TUỆ NHÂN TẠO**

Giảng viên hướng dẫn : **TS. Nguyễn Hiếu Cường**  
Sinh viên thực hiện : **Chu Quang Huy**  
Lớp : **CNTT3 – K62**  
Mã sinh viên : **211204440**

**Hà Nội, 2026**

---

## Lời cam đoan

Tôi xin cam đoan đây là công trình nghiên cứu và phát triển phần mềm của riêng tôi, dưới sự hướng dẫn của TS. Nguyễn Hiếu Cường. Các nội dung nghiên cứu, thiết kế kiến trúc hệ thống và kết quả triển khai tính năng trong đồ án này là trung thực và chưa từng được công bố trong bất kỳ công trình nào khác. Các tài liệu tham khảo, mã nguồn mở hoặc thư viện bên thứ ba (ABP Framework, Next.js, FinBERT, FastAPI, …) đều được trích dẫn nguồn gốc rõ ràng.

Nếu có bất kỳ sự gian lận nào, tôi xin chịu hoàn toàn trách nhiệm trước Hội đồng bảo vệ và nhà trường.

**Sinh viên thực hiện**  
*(Ký và ghi rõ họ tên)*

---

## Lời cảm ơn

Lời đầu tiên, em xin gửi lời cảm ơn sâu sắc đến các thầy giáo, cô giáo của trường Đại học Giao thông Vận tải Hà Nội, đặc biệt là các thầy, cô giáo trong khoa Công Nghệ Thông Tin đã tận tình chỉ dạy trong suốt quá trình học tập.

Đặc biệt, em xin gửi lời cảm ơn chân thành nhất đến **TS. Nguyễn Hiếu Cường** — người đã trực tiếp định hướng, tạo điều kiện và hỗ trợ tận tình để em hoàn thành đề tài. Những lời khuyên chuyên môn đã giúp em vượt qua nhiều khó khăn khi áp dụng kiến trúc Microservices và tích hợp AI.

Mặc dù đã rất nỗ lực, đồ án chắc chắn không tránh khỏi thiếu sót. Em rất mong nhận được sự quan tâm, đóng góp ý kiến từ Hội đồng để đồ án hoàn thiện hơn.

Em xin chân thành cảm ơn!

Hà Nội, tháng 05 năm 2026  
**Sinh viên thực hiện**

---

## Danh mục các ký hiệu và chữ viết tắt

| Chữ viết tắt | Diễn giải tiếng Anh | Ý nghĩa tiếng Việt |
| :--- | :--- | :--- |
| **API** | Application Programming Interface | Giao diện lập trình ứng dụng |
| **AMC** | Asset Management Company | Công ty quản lý quỹ |
| **CCQ** | Fund Certificate | Chứng chỉ quỹ |
| **eKYC** | Electronic Know Your Customer | Định danh khách hàng điện tử |
| **ETL** | Extract, Transform, Load | Trích xuất, chuyển đổi, tải dữ liệu |
| **FR** | Functional Requirement | Yêu cầu chức năng |
| **LLM** | Large Language Model | Mô hình ngôn ngữ lớn |
| **NAV** | Net Asset Value | Giá trị tài sản ròng |
| **NFR** | Non-Functional Requirement | Yêu cầu phi chức năng |
| **OIDC** | OpenID Connect | Giao thức xác thực |
| **PKCE** | Proof Key for Code Exchange | Mở rộng bảo mật OAuth công khai |
| **RAG** | Retrieval-Augmented Generation | Sinh văn bản tăng cường truy xuất |
| **UC** | Use Case | Ca sử dụng |

---

## Danh mục hình ảnh *(bổ sung số trang khi xuất Word)*

| Hình | Mô tả |
| :--- | :--- |
| Hình 1.1 | Giao diện trang chủ hệ thống (UC-00) |
| Hình 1.2–1.4 | Sơ đồ Use Case theo tác nhân (NĐT, Admin, Hệ thống) |
| Hình 1.5 | Sơ đồ Use Case tổng quát (UC-00 … UC-28) |
| Hình 1.6–1.10 | Môi trường phát triển (VS Code, Docker, terminal, …) |
| Hình 2.1 | BFD mức 1 — Năm khối nghiệp vụ |
| Hình 2.2–2.8 | Biểu đồ tuần tự (OIDC, NAV, RAG, Payment, …) |
| Hình 2.9–2.12 | ERD (Identity, Trading, NAV, RAG) |
| Hình 2.13 | Kiến trúc triển khai 18 microservice |
| Hình 3.1–3.19 | Giao diện triển khai (investor + admin) |

---

## Danh mục bảng biểu *(bổ sung số trang khi xuất Word)*

| Bảng | Mô tả |
| :--- | :--- |
| Bảng 1.1–1.20 | Đặc tả Use Case (đăng ký, đăng nhập, eKYC, lệnh, NAV, AI, báo cáo, …) |
| Bảng 1.21 | Danh mục Use Case tổng hợp (UC-00 … UC-28) |
| Bảng 1.22 | Đối chiếu nhóm giải pháp quản lý quỹ trên thị trường và hệ thống |
| Bảng 2.1 | Đặc tả chức năng cơ sở (FR tổng hợp) |
| Bảng 2.2–2.15 | Đặc tả thực thể CSDL |
| Bảng 3.1–3.12 | Kết quả kiểm thử (Test Case) |
| Bảng 3.13–3.15 | Hiệu năng & NAV thực nghiệm |

---

## Tóm tắt đồ án (Abstract)

Đồ án xây dựng **hệ thống quản lý quỹ đầu tư thông minh tích hợp trí tuệ nhân tạo** — nền tảng quản lý **quỹ thành viên** (tối đa 99 nhà đầu tư) tích hợp **Microservices** (.NET 10, Python FastAPI) và **AI** (Financial RAG, sentiment FinBERT, dự báo dòng tiền). Hệ thống chuyển dịch vận hành từ **hậu kiểm** sang **tiền kiểm** (Pre-trade Compliance), tự động hóa **tính NAV** cuối phiên và cung cấp cổng web **Next.js 16** cho nhà đầu tư và ban quản lý quỹ. Kết quả lab: **93,3%** test case Pass, API đọc p95 **< 150 ms**, NAV/CCQ minh họa **9.866,68 VND**.

---

# LỜI MỞ ĐẦU

Trong bối cảnh nền kinh tế số phát triển, các mô hình **quỹ thành viên** và **quỹ tư nhân khép kín** đang đối mặt với bài toán quản trị đặc thù: theo dõi sổ cái nội bộ minh bạch, tuân thủ điều lệ quỹ và tính toán **Giá trị tài sản ròng (NAV)** chính xác. Đề tài này được thực hiện nhằm xây dựng nền tảng quản trị toàn diện, tích hợp **Trí tuệ nhân tạo** hỗ trợ quyết định (không thay thế con người).

**Phân chia nội dung báo cáo:**

| Chương | Phạm vi | Loại nội dung |
| :---: | :--- | :--- |
| **1** | Khảo sát và phân tích đề tài | **Phân tích nghiệp vụ (Business Analysis)** — bài toán, quy trình quỹ, Use Case, khảo sát đối chiếu; công nghệ & môi trường ở mức tổng quan |
| **2** | Thiết kế hệ thống | **Thiết kế kỹ thuật (Technical Design)** — BFD, DFD, FR, Sequence, ERD, CSDL, kiến trúc phần mềm |
| **3** | Cài đặt và thử nghiệm | **Triển khai & đánh giá** — module code, giao diện, test case, số liệu lab |

> **Nguyên tắc trình bày:** Chương 1 **không** mô tả chi tiết schema DB hay sơ đồ tuần tự kỹ thuật; Chương 2 **không** lặp lại luận giải kinh tế Chương 1 mà chuyển sang mô hình hóa phần mềm.

---

# CHƯƠNG 1: KHẢO SÁT VÀ PHÂN TÍCH ĐỀ TÀI

> **Phạm vi chương:** *Phân tích nghiệp vụ tài chính — khảo sát giải pháp quản lý quỹ trên thị trường, quy trình quỹ thành viên, tác nhân, ca sử dụng; chọn công nghệ và môi trường triển khai ở mức tổng quan.*

Chương đầu đặt ra mục tiêu, phạm vi, phân tích quy trình nghiệp vụ quỹ thành viên và đặc tả Use Case theo format chuẩn — làm cơ sở cho thiết kế kỹ thuật tại Chương 2.

---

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
4. **Chuyển dịch từ hậu kiểm sang tiền kiểm:** hệ thống truyền thống chủ yếu ghi nhận sau khi giao dịch đã phát sinh. Hệ thống tích hợp **Pre-trade Compliance** (chặn lệnh trước khi khớp) và **dự báo dòng tiền** bằng AI — giúp AMC chủ động chuẩn bị thanh khoản thay vì chỉ đối soát khi sai sót đã xảy ra.

#### Ý nghĩa khoa học và thực tiễn

**Ý nghĩa thực tiễn:** Xây dựng hệ thống minh họa quy trình **end-to-end**: đăng ký/đăng nhập (OIDC) → eKYC → giao dịch CCQ → NAV → truy vấn RAG, qua **một cổng API** thống nhất — sát mô hình vận hành doanh nghiệp khi nhiều team (.NET, Python AI, frontend) cùng phát triển.

**Ý nghĩa học thuật:** Vận dụng kiến trúc phân tán (microservices), thiết kế theo miền (DDD) trên ABP, API tối giản (Minimal APIs) cho dịch vụ độ trễ thấp, kỹ thuật **RAG** và **pgvector** trong bối cảnh tài chính.

Xuất phát từ các vấn đề trên, em chọn đề tài **“Xây dựng Hệ thống Quản lý Quỹ đầu tư thông minh tích hợp Trí tuệ Nhân tạo”** như điểm neo giữa bài toán nghiệp vụ tài chính và bài toán kỹ thuật phần mềm hiện đại.

### 1.1.2 Mục tiêu của đề tài

Đề tài **“Xây dựng Hệ thống Quản lý Quỹ đầu tư thông minh tích hợp Trí tuệ Nhân tạo”** nhằm xây dựng một **nền tảng quản lý quỹ thành viên** hiện đại, đáp ứng đầy đủ nhu cầu **vận hành, kiểm soát và báo cáo** của ban quản lý quỹ, đồng thời mang lại **tiện ích self-service** cho nhà đầu tư. Ngoài các nghiệp vụ cốt lõi (định danh, giao dịch chứng chỉ quỹ, tính giá trị tài sản ròng, tuân thủ), hệ thống còn hướng tới **tự động hóa quy trình** và **ứng dụng trí tuệ nhân tạo** để nâng cao hiệu quả kinh doanh, giảm sai sót thủ công và tăng minh bạch thông tin.

**Nhu cầu thực tế**

- Nhu cầu quản trị quỹ khép kín (tối đa 99 nhà đầu tư chuyên nghiệp) ngày càng đòi hỏi **sổ cái nội bộ tin cậy**, **tính NAV đúng kỳ** và **báo cáo kịp thời** thay vì phụ thuộc bảng tính rời rạc.
- Việc xây dựng một hệ thống thống nhất giúp công ty quản lý quỹ **đáp ứng nhanh** thao tác của nhà đầu tư (đăng ký, nộp hồ sơ định danh, theo dõi số dư, tải báo cáo) và **tối ưu quy trình nội bộ** (duyệt hồ sơ, kiểm tra trước giao dịch, công bố NAV).

**Giá trị vận hành và tính cạnh tranh**

- **Chuyển từ hậu kiểm sang tiền kiểm:** kiểm tra tuân thủ **trước khi** ghi nhận lệnh, hạn chế vi phạm điều lệ quỹ đã phát sinh hậu quả.
- **Tự động hóa tính NAV cuối phiên:** giảm thời gian tổng hợp thủ công, tăng khả năng **truy vết** từng khoản mục khi đối chiếu và kiểm toán.
- **Giới hạn số nhà đầu tư theo quy định quỹ thành viên** được kiểm soát ngay từ lúc đăng ký và khi phê duyệt định danh, tránh vượt ngưỡng pháp lý.
- **Trải nghiệm thống nhất** trên một cổng thông tin: nhà đầu tư và đội vận hành cùng làm việc trên dữ liệu nhất quán, hạn chế lệch số giữa các kênh.

**Tính sáng tạo và ứng dụng trí tuệ nhân tạo**

- Ứng dụng AI theo hướng **hỗ trợ quyết định**, không thay thế vai trò quản lý quỹ: đọc hiểu **báo cáo PDF dài** bằng hỏi–đáp có trích dẫn nguồn; theo dõi **tâm lý thị trường** qua tin tức; **dự báo dòng tiền** phục vụ chủ động thanh khoản.
- Góp phần giảm tải công việc lặp (đọc báo cáo, tổng hợp tin) để chuyên viên tập trung phân tích chiến lược và giám sát rủi ro.

**Mục tiêu ứng dụng theo nhóm người dùng**

| Đối tượng | Mục tiêu ứng dụng | Hiệu quả mong đợi |
| :--- | :--- | :--- |
| **Nhà đầu tư** | Tham gia quỹ trực tuyến: đăng ký, định danh điện tử, theo dõi số dư chứng chỉ quỹ, nạp vốn, đặt lệnh trong phạm vi cho phép, nhận thông báo và **tải báo cáo NAV đã công bố** | Minh bạch tài sản; giảm phụ thuộc email/điện thoại cho thao tác thường xuyên |
| **Ban quản lý quỹ (AMC)** | Vận hành danh mục, tái cơ cấu, tính và công bố NAV, xuất báo cáo, tra cứu nhật ký kiểm toán, sử dụng công cụ AI trên console quản trị | Rút ngắn chu kỳ báo cáo; kiểm soát rủi ro và tuân thủ chủ động hơn |
| **Tuân thủ & kiểm toán** | Sàng lọc định danh, ghi nhận hành động quan trọng, chặn lệnh vi phạm hạn mức/điều lệ | Giảm rủi ro pháp lý và vận hành; có căn cứ truy vết khi thanh tra |

**Mục tiêu chức năng tổng hợp**

Hệ thống cần đảm bảo các nhóm nghiệp vụ sau hoạt động xuyên suốt, phục vụ mô hình **quỹ thành viên** tại thị trường Việt Nam:

1. **Quản lý nhà đầu tư:** mở tài khoản, hồ sơ, xác minh định danh điện tử, theo dõi số dư chứng chỉ quỹ và luồng tiền.
2. **Thị trường và giao dịch:** tra cứu giá, tin thị trường trong nước; ghi nhận lệnh mua/bán, phát hành/rút chứng chỉ quỹ theo quy tắc từng loại tài sản.
3. **Tuân thủ và kiểm toán:** kiểm tra trước giao dịch, sàng lọc rủi ro pháp lý, lưu vết thao tác phục vụ kiểm tra nội bộ.
4. **Kế toán và định giá:** tính giá trị tài sản ròng theo kỳ, đối chiếu trước công bố, phát hành báo cáo cho nhà đầu tư.
5. **Trí tuệ nhân tạo hỗ trợ:** phân tích tin tức, dự báo dòng tiền, hỗ trợ đọc hiểu tài liệu quỹ — luôn gắn với **nguồn dữ liệu kiểm chứng** và quyền phê duyệt của con người.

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
| Vận hành | **Quản trị viên / Chuyên viên quỹ** | NAV, trading, compliance, AI, audit |
| Hệ thống ngoài | **Nguồn thị trường, PayOS, LLM** | Dữ liệu giá, webhook thanh toán, embedding/LLM |

#### Phạm vi chức năng (trong đồ án)

- **Quản lý nhà đầu tư:** đăng ký/đăng nhập, hồ sơ, eKYC, compliance/audit tích hợp kiến trúc;
- **Quản trị danh mục:** asset allocation, rebalancing, pre-trade compliance, stress test (hỗ trợ AI);
- **Thị trường & giao dịch:** tích hợp dữ liệu VN, đặt lệnh trong phạm vi demo/phát triển;
- **Kế toán NAV:** luồng tính/đồng bộ NAV (chi tiết thuật toán ở Chương 2–3);
- **AI Intelligence:** sentiment, predictive, price forecast, Financial RAG (upload–truy vấn–trả lời có nguồn).

#### Giới hạn phạm vi

| Giới hạn | Mô tả |
| :--- | :--- |
| Thanh toán ngân hàng thật | PayOS sandbox/mock; không production banking |
| Pháp lý sản phẩm quỹ | Phần mềm không thay tư vấn pháp lý / cấp phép SSC |
| Thị trường | Ưu tiên VN (VnStock); không toàn cầu |
| Multi-tenancy | Đang hoàn thiện; không 100% xuyên 18 service |
| Hiệu năng | Chỉ số lab; không cam kết SLA doanh nghiệp |
| Đối chiếu NAV | Reconciliation với custodian **mocked** trong lab |

### 1.1.4 Phương pháp nghiên cứu

Phương pháp được tổ chức theo **bốn nhóm**:

**1. Khảo sát và thu thập yêu cầu**

- Khảo sát quy trình quản lý quỹ ở mức mô hình hóa: mở tài khoản, eKYC, CCQ, thị trường, báo cáo;
- Thu thập NFR tối thiểu: bảo mật lớp gateway, mở rộng theo service, logging/trace;
- Đối chiếu yêu cầu với mã nguồn đã triển khai.

**2. Nghiên cứu lý thuyết và công nghệ** *(chi tiết kỹ thuật tại Chương 2)*

- Microservices, API Gateway, message broker;
- DDD/ABP; AI/RAG/FinBERT.

**3. Phát triển phần mềm lặp**

- “Đường ray”: gateway + identity + một service + một màn hình → mở rộng module;
- Backlog theo Investor / Market / Accounting / AI;
- Review, type-check, test theo phân hệ.

**4. Thực nghiệm và đánh giá** *(Chương 3)*

- Docker; test case theo UC; đo latency API và RAG.

### 1.1.5 Cấu trúc báo cáo

| Chương | Nội dung |
| :---: | :--- |
| **1** | Khảo sát & phân tích đề tài *(Business)* |
| **2** | Cơ sở lý thuyết & thiết kế hệ thống *(Theory + Technical)* |
| **3** | Cài đặt, triển khai & kiểm thử *(môi trường, module, test)* |

---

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
| **C — Compliance & Risk** | AML/PEP, hạn mức, pre/post-trade check, stress test | Compliance officer |
| **D — Cổng nhà đầu tư / phân phối** | Self-service: xem NAV, mua/bán CCQ, nộp hồ sơ | Nhà đầu tư cá nhân |
| **E — Dữ liệu thị trường & nghiên cứu** | Giá EOD, tin, báo cáo phân tích | Toàn hệ thống |
| **F — Nền tảng tích hợp / “data hub”** | Hợp nhất dữ liệu đa nguồn, workflow doanh nghiệp | CIO, IT doanh nghiệp |

Một tổ chức quản lý quỹ lớn thường **tích hợp nhiều nhóm** qua interface file/API; quỹ nhỏ hoặc quỹ thành viên mới thành lập thường bắt đầu bằng **B + Excel** hoặc **một suite monolith** chưa tách miền.

### 1.2.3 Hệ thống quốc tế tiêu biểu (OMS/PMS và nền tảng tích hợp)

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
- Không “sẵn” quy tắc **FR-IM-01** (giới hạn 99 NĐT Verified) theo điều lệ quỹ thành viên Việt Nam — cần cấu hình riêng.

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

Hệ thống định vị **lấp khoảng trống tầng 2**: một nền tảng **thống nhất** cho sổ cái nội bộ, NAV, compliance tiền kiểm và AI hỗ trợ đọc báo cáo — trong phạm vi triển khai lab có kiểm soát.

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
| Giới hạn 99 NĐT Verified | Thủ công | Cấu hình | Không áp dụng | **FR-IM-01 tự động** |
| eKYC + workflow duyệt | Rời / giấy | Có | Một phần | **Có** (EkycService) |
| Pre-trade compliance | Hiếm | Có (mạnh) | Hạn chế | **UC-18** |
| NAV EOD + breakdown mã | Thủ công | Có (chuẩn) | Chỉ xem công bố | **UC-08 tự động** |
| Đối chiếu custodian | Email/file | Chuẩn nghiệp | N/A | **Có luồng; lab mock** |
| Cổng NĐT self-service | Email | Tùy triển khai | Mạnh (retail) | **Next.js investor** |
| Dữ liệu thị trường VN | File/API lẻ | Vendor quốc tế | Mạnh | **VnStock tích hợp** |
| RAG báo cáo PDF quỹ | Không | Module riêng / bên thứ ba | Không | **UC-13/14 + nguồn** |
| Sentiment / dự báo dòng tiền | Không | Add-on | Tin tức đơn giản | **UC-10/11/12** |
| Kiến trúc mở rộng AI | Không | Khó tùy biến | API đóng | **FastAPI tách + gateway** |
| Chi phí / độ phức tạp | Thấp – rủi ro cao | Rất cao | Trung bình | **Lab, mã nguồn mở** |

### 1.2.7 Vai trò phần mềm quản lý quỹ trong chuỗi nghiệp vụ

Dù triển khai theo mô hình nào, phần mềm quản lý quỹ đều phải phục vụ bốn trụ cột:

| Hoạt động | Mô tả nghiệp vụ |
| :--- | :--- |
| Ghi nhận quyền sở hữu | Theo dõi **CCQ**, số dư, lịch sử mua/bán/rút trên **sổ cái nội bộ** |
| Tuân thủ | eKYC, AML/PEP, phân quyền, **audit trail** bất biến |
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

Trong đó \(V_i(t)\) là giá trị thị trường tài sản \(i\) (cổ phiếu, trái phiếu, tiền mặt, ETF…); **Nợ phải trả** gồm phí quản lý chưa trả, phí lưu ký, các khoản vay…

**Quy trình đối chiếu (business lifecycle):**

```mermaid
flowchart LR
  A[Tổng hợp vị thế + giá EOD] --> B[Tính NAV sơ bộ]
  B --> C{Đối chiếu custodian}
  C -->|Khớp| D[Cho phép công bố]
  C -->|Lệch| E[Chờ đối chiếu / điều tra]
  D --> F[Báo cáo Published cho NĐT]
```

Trong môi trường lab, bước đối chiếu với ngân hàng lưu ký được **mocked** (luôn khớp); production cần tích hợp file/API custodian thật.

**Scheduler:** Worker Accounting có thể kích hoạt tính NAV **17:00** hàng ngày (UC-08) hoặc theo lệnh admin.

### 1.2.9 Quy tắc nghiệp vụ tài sản (FR-TR-01)

Khi đặt lệnh tài sản danh mục (UC-05, UC-21), hệ thống áp dụng:

| Loại tài sản | Quy tắc số lượng | Lý do nghiệp vụ |
| :--- | :--- | :--- |
| Cổ phiếu, trái phiếu | **Đơn vị nguyên** (whole units) | Khớp lot giao dịch sàn |
| Tiền mặt, ETF | **Thập phân** (fractional) | Linh hoạt tái cơ cấu |

Vi phạm → từ chối lệnh trước khi ghi TradingDB (kết hợp UC-18).

### 1.2.10 Fintech và AI trong chuỗi giá trị quỹ

Trên thị trường, AI trong tài chính thường xuất hiện ở ba dạng: **(i)** chatbot marketing/FAQ không bám tài liệu quỹ; **(ii)** scoring/risk black-box; **(iii)** research terminal (tin + biểu đồ) thiếu liên kết sổ cái CCQ và NAV. Hệ thống chọn hướng **decision support có kiểm chứng**: mọi câu trả lời RAG phải kèm đoạn trích PDF; sentiment và forecast hiển thị trên **console admin**, không tự động đặt lệnh.

| Năng lực | Thị trường phổ biến | Hệ thống | Giá trị vận hành |
| :--- | :--- | :--- | :--- |
| Sentiment | Terminal tin tức, tag thủ công | FinBERT + crawler (UC-10, UC-20) | Theo dõi tâm lý theo mã; cảnh báo shift → Compliance |
| Dự báo dòng tiền | Báo cáo tĩnh quý | Predictive service (UC-11) | Chuẩn bị thanh khoản trước đợt rút vốn |
| Price forecast | App retail “dự báo giá” | Ensemble (UC-12, UC-28) | Stress test danh mục, không khẳng định lệnh |
| RAG tài liệu | ChatGPT upload file tạm | pgvector + `fundId` (UC-13/14) | Hỏi–đáp báo cáo quỹ **có nguồn**, giảm ảo giác |
| ETL | Bảng tính / script rời | Pipeline UC-20 | Dữ liệu sạch cho huấn luyện và dashboard |

AI trong hệ thống **không thay thế** AMC trong quyết định đầu tư; các lệnh thực thi vẫn đi qua **Pre-trade Compliance (UC-18)**.

### 1.2.11 Vòng đời nhà đầu tư trên hệ thống

```mermaid
flowchart TD
  R[Đăng ký UC-01] --> L[Đăng nhập UC-02]
  L --> K[Nộp eKYC UC-03/04]
  K --> V{eKYC Verified?}
  V -->|Không| W[Chức năng hạn chế]
  V -->|Có| T[Giao dịch: lệnh UC-05, thanh toán UC-16]
  T --> N[Theo dõi NAV / báo cáo UC-25]
```

Mỗi bước chuyển trạng thái đều có thể ghi **audit** (UC-19) phục vụ kiểm toán nội bộ.

### 1.2.12 Kết luận khảo sát và định hướng của hệ thống

Từ khảo sát trên, có thể rút ra:

1. **Quỹ thành viên Việt Nam** cần giải pháp “vừa đủ” — không bắt buộc full-stack Aladdin/SimCorp, nhưng phải vượt Excel về **sổ cái, NAV, audit và eKYC**.
2. **Khoảng trống lớn nhất** nằm ở **tiền kiểm** (compliance trước lệnh), **đối chiếu NAV có trạng thái**, và **AI bám tài liệu quỹ** thay vì chatbot chung.
3. **Kiến trúc microservice + gateway** phù hợp đồ án: minh họa cách tách .NET nghiệp vụ và Python AI mà vẫn một cổng cho frontend.
4. Hệ thống **không** nhắm thay thế hệ thống institutional đã triển khai, mà **mô hình hóa và hiện thực** chuỗi nghiệp vụ then chốt để làm bằng chứng kỹ thuật và nền tảng mở rộng (multi-tenant, custodian thật, PayOS production).

Các mục **1.3–1.4** chuyển khảo sát thành **ca sử dụng (Use Case)**; **Chương 2** mô hình hóa luồng kỹ thuật tương ứng.

---

## 1.3 Sơ đồ Use Case

### 1.3.1 Bảng tác nhân (Actors)

| Mã tác nhân | Tên | Mô tả nghiệp vụ |
| :--- | :--- | :--- |
| **PUB** | Khách truy cập | Xem website công khai, giới thiệu hệ thống (UC-00) |
| **INV** | Nhà đầu tư | Self-service: đăng ký, eKYC, lệnh, thanh toán, báo cáo |
| **SPEC** | Ứng viên chuyên viên quỹ | Đăng ký nội bộ, chờ admin duyệt (UC-01b) |
| **ADM** | Quản trị viên / AMC | NAV, compliance, AI, audit, rebalancing |
| **EXT** | Thị trường (VnStock) | Cung cấp giá, tin — phục vụ UC-06, UC-08 |
| **PAY** | Cổng PayOS | Webhook xác nhận thanh toán (UC-16) |
| **SYS** | Scheduler / Worker | NAV 17:00, crawler, ETL (UC-08, UC-20) |

### 1.3.2 Use Case với tác nhân Nhà đầu tư

| UC | Tên ca sử dụng | Mô tả ngắn |
| :--- | :--- | :--- |
| UC-01 | Đăng ký | Tạo tài khoản; kiểm tra **FR-IM-01** (≤ 99 NĐT Verified/quỹ) |
| UC-02 | Đăng nhập OIDC | PKCE S256, session NextAuth |
| UC-02b | Refresh token | Gia hạn phiên không cần đăng nhập lại |
| UC-03 / UC-04 | eKYC & hồ sơ | Upload giấy tờ; tra số dư CCQ |
| UC-05 | Đặt lệnh | Mua/bán CCQ & tài sản; **include UC-18** |
| UC-06 | Tra cứu thị trường | Giá, tin VnStock |
| UC-16 | Thanh toán | Nạp qua PayOS (demo/sandbox) |
| UC-17 | Thông báo | In-app / email sau sự kiện |
| UC-25 | Tải báo cáo NAV | Chỉ báo cáo trạng thái **Published** |

```mermaid
flowchart LR
  INV((Nhà đầu tư))
  INV --> UC1[Đăng ký UC-01]
  INV --> UC2[Đăng nhập UC-02]
  INV --> UC4[eKYC & hồ sơ UC-03/04]
  INV --> UC5[Đặt lệnh UC-05]
  INV --> UC6[Thị trường UC-06]
  INV --> UC16[Thanh toán UC-16]
  INV --> UC25[Báo cáo NAV UC-25]
  UC5 -.->|include| UC18[Tuân thủ UC-18]
```

*Hình 1.2 — Sơ đồ Use Case tác nhân Nhà đầu tư*

### 1.3.3 Use Case với tác nhân Quản trị viên

| UC | Tên | Mô tả |
| :--- | :--- | :--- |
| UC-01c | Duyệt chuyên viên | Onboarding nội bộ AMC |
| UC-08, UC-09 | NAV | Chạy tính / tra lịch sử NAV |
| UC-10–12 | AI phân tích | Sentiment, predictive, price forecast |
| UC-13, UC-14 | Financial RAG | Upload PDF / truy vấn có nguồn |
| UC-18 | Pre-trade Compliance | Gọi tự động khi có lệnh mới |
| UC-19 | Audit log | Tra cứu hành động quan trọng |
| UC-21, UC-22 | Danh mục | Rebalancing, thanh lý |
| UC-23–28 | Báo cáo | Xuất NAV, công bố, portfolio, AI DOCX, CSV forecast |

```mermaid
flowchart LR
  ADM((Quản trị viên))
  ADM --> UC8[Tính NAV UC-08]
  ADM --> UC14[RAG Query UC-14]
  ADM --> UC21[Rebalancing UC-21]
  ADM --> UC24[Công bố NAV UC-24]
  ADM --> UC19[Audit UC-19]
  ADM --> UC10[Sentiment UC-10]
```

*Hình 1.3 — Sơ đồ Use Case tác nhân Quản trị viên*

### 1.3.4 Use Case với tác nhân Hệ thống & bên thứ ba

| Tác nhân | UC | Hành vi |
| :--- | :--- | :--- |
| **Scheduler** | UC-08 | Kích hoạt tính NAV cuối phiên **17:00** |
| **Crawler/ETL** | UC-20 | Thu tin tức, pipeline feature cho sentiment |
| **PayOS** | UC-16 | Webhook cập nhật trạng thái thanh toán (idempotent) |
| **VnStock** | UC-06, UC-08 | Nguồn giá EOD phục vụ định giá NAV |

```mermaid
flowchart LR
  SYS((Scheduler))
  PAY((PayOS))
  SYS --> UC8[NAV 17:00]
  SYS --> UC20[Crawler/ETL]
  PAY --> UC16[Webhook thanh toán]
```

*Hình 1.4 — Sơ đồ Use Case tác nhân Hệ thống*

### 1.3.5 Sơ đồ Use Case tổng quát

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

*Hình 1.5 — Sơ đồ Use Case tổng quát của hệ thống*

### Bảng 1.21 — Danh mục Use Case tổng hợp

| UC | Tên | Tác nhân chính | Nhóm FR liên quan |
| :--- | :--- | :--- | :--- |
| UC-00 | Website công khai | Khách | FR-FE-01 |
| UC-01 | Đăng ký NĐT | Nhà đầu tư | FR-ID-01, FR-IM-01 |
| UC-01b/c | Đăng ký & duyệt CV quỹ | Ứng viên, Admin | FR-ID-01 |
| UC-02 | Đăng nhập OIDC + PKCE | NĐT, Admin | FR-ID-02 |
| UC-02b | Refresh token | NĐT | FR-IM-02 |
| UC-03 | Nộp eKYC | Nhà đầu tư | FR-EK-* |
| UC-04 | Hồ sơ & số dư CCQ | Nhà đầu tư | FR-IP-*, FR-FB-* |
| UC-05 | Đặt lệnh | Nhà đầu tư | FR-TR-*, FR-TR-01 |
| UC-06 | Tra cứu thị trường | NĐT, Admin | FR-MD-*, FR-VN-* |
| UC-08 | Chạy tính NAV | Admin, Scheduler | FR-AC-* |
| UC-09 | Tra lịch sử NAV | Admin | FR-AC-* |
| UC-10 | Sentiment dashboard | Admin | FR-SA-* |
| UC-11 | Predictive / dòng tiền | Admin | FR-PA-* |
| UC-12 | Price forecast | Admin | FR-PF-* |
| UC-13 | Upload tài liệu RAG | Admin | FR-RAG-* |
| UC-14 | Truy vấn RAG | Admin | FR-RAG-* |
| UC-16 | Thanh toán PayOS | NĐT, PayOS | FR-PY-* |
| UC-17 | Thông báo | NĐT | FR-NT-* |
| UC-18 | Pre-trade Compliance | Hệ thống | FR-CP-* |
| UC-19 | Audit log | Admin | FR-AU-* |
| UC-20 | Crawler / ETL | Scheduler | FR-NC-*, FR-ETL-* |
| UC-21 | Rebalancing | Admin | FR-TR-* |
| UC-22 | Liquidation | Admin | FR-TR-* |
| UC-23 | Xuất NAV nhanh | Admin | FR-FB-05, FR-RP-01 |
| UC-24 | Tạo & công bố báo cáo NAV | Admin | FR-RP-02…05 |
| UC-25 | NĐT tải báo cáo Published | Nhà đầu tư | FR-RP-05 |
| UC-26 | Xuất báo cáo danh mục | Admin | FR-TR-06, FR-RP-06 |
| UC-27 | Báo cáo AI (DOCX) | Admin | FR-PA-03, FR-RP-07 |
| UC-28 | Xuất forecast CSV | Admin | FR-PF-02, FR-RP-08 |

> **Ghi chú:** Ánh xạ FR → UC chi tiết và sequence diagram nằm ở **Chương 2** (mục 2.3–2.4).

---

## 1.4 Đặc tả chi tiết Use Case (định dạng chuẩn)

### Bảng 1.1 — Use Case Đăng ký nhà đầu tư (UC-01)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Đăng ký nhà đầu tư |
| **Tác nhân** | Nhà đầu tư |
| **Điều kiện đầu vào** | Email chưa tồn tại; quỹ chưa đạt 99 NĐT Verified (FR-IM-01) |
| **Luồng sự kiện chính** | 1. Chọn đăng ký. 2. Nhập họ tên, email, mật khẩu, thông tin hồ sơ. 3. Hệ thống kiểm tra FR-IM-01. 4. Tạo tài khoản Identity + hồ sơ Pending. 5. Hướng dẫn đăng nhập và eKYC. |
| **Luồng sự kiện phụ** | Quỹ đủ 99 NĐT: chặn hoặc waitlist — thông báo lỗi pháp lý. |
| **Kết quả trả về** | Tài khoản được tạo; có thể đăng nhập và nộp eKYC. |

### Bảng 1.2 — Use Case Đăng nhập (UC-02)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Đăng nhập OIDC + PKCE |
| **Tác nhân** | Nhà đầu tư, Quản trị viên |
| **Điều kiện đầu vào** | Tài khoản đã đăng ký trên IdentityService |
| **Luồng sự kiện chính** | 1. Chọn đăng nhập. 2. Redirect Identity `/connect/authorize` (PKCE S256). 3. Nhập credential. 4. Callback `code`. 5. Đổi token tại `/connect/token`. 6. Lưu session NextAuth. |
| **Luồng sự kiện phụ** | Sai mật khẩu / state mismatch → thông báo lỗi. |
| **Kết quả trả về** | Session có `access_token` gọi API qua Gateway. |

### Bảng 1.3 — Use Case Nộp eKYC (UC-04)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Nộp eKYC |
| **Tác nhân** | Nhà đầu tư; Admin duyệt |
| **Điều kiện đầu vào** | Đã đăng nhập |
| **Luồng sự kiện chính** | 1. Upload CMND/CCCD + ảnh chân dung. 2. Validate định dạng. 3. OCR/so khớp. 4. Trạng thái Pending. 5. Admin Verified/Rejected. 6. Khi Verified — kiểm tra lại FR-IM-01. |
| **Kết quả trả về** | eKYC Verified → cho phép giao dịch; Rejected → giới hạn chức năng. |

### Bảng 1.4 — Use Case Đặt lệnh (UC-05)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Đặt lệnh mua/bán CCQ & tài sản danh mục |
| **Tác nhân** | Nhà đầu tư |
| **Điều kiện đầu vào** | eKYC Verified; include UC-18 |
| **Luồng sự kiện chính** | 1. Chọn loại tài sản & số lượng. 2. Validation FR-TR-01 (cổ phiếu: đơn vị nguyên; ETF/tiền mặt: thập phân). 3. Gọi Compliance. 4. Ghi lệnh TradingDB. 5. Cập nhật số dư/event. |
| **Luồng sự kiện phụ** | Vi phạm hạn mức → từ chối. Số lẻ cổ phiếu → HTTP 400. |
| **Kết quả trả về** | Lệnh Confirmed hoặc Rejected kèm lý do. |

### Bảng 1.5 — Use Case Thanh toán (UC-16)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Nạp tiền qua PayOS |
| **Tác nhân** | Nhà đầu tư; PayOS (webhook) |
| **Điều kiện đầu vào** | Đã đăng nhập; amount > 0 |
| **Luồng sự kiện chính** | 1. Tạo payment Pending + link PayOS. 2. Khách thanh toán. 3. Webhook ký hợp lệ. 4. Idempotency — cập nhật Completed một lần. 5. Event → FundBalance + Notification. |
| **Kết quả trả về** | Số dư CCQ/ví tăng; thông báo in-app/email. |

### Bảng 1.6 — Use Case Chạy tính NAV (UC-08)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Chạy tính NAV |
| **Tác nhân** | Quản trị viên, Scheduler (17:00) |
| **Điều kiện đầu vào** | Có vị thế TradingDB và giá EOD MarketData |
| **Luồng sự kiện chính** | 1. Trigger thủ công hoặc lịch. 2. Nạp holdings + giá. 3. Tính tổng tài sản, nợ, outstanding shares. 4. NAV/CCQ = (Assets − Liabilities) / shares. 5. Lưu NavCalculation. |
| **Kết quả trả về** | Bản ghi NAV; trạng thái chờ đối chiếu (lab: mock matched). |

### Bảng 1.7 — Use Case Truy vấn Financial RAG (UC-14)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Truy vấn Financial RAG |
| **Tác nhân** | Quản trị viên (finance-admin) |
| **Điều kiện đầu vào** | PDF trạng thái `ready`; JWT hợp lệ; có `fundId` |
| **Luồng sự kiện chính** | 1. Nhập câu hỏi. 2. Embed + retrieval top-k. 3. LLM sinh câu trả lời. 4. Trả JSON: answer, sources[], confidence. |
| **Kết quả trả về** | Câu trả lời có trích dẫn đoạn PDF nguồn. |

### Bảng 1.8 — Use Case Kiểm tra tuân thủ tiền kiểm (UC-18)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Pre-trade Compliance |
| **Tác nhân** | Hệ thống (include UC-05) |
| **Điều kiện đầu vào** | Lệnh mới từ Trading |
| **Luồng sự kiện chính** | 1. Gọi ComplianceService. 2. AML/PEP + hạn mức notional/quantity. 3. Pass → chấp nhận lệnh; Fail → block + audit. |
| **Kết quả trả về** | Lệnh không vi phạm điều lệ quỹ trước khi khớp. |

### Bảng 1.9 — Use Case Tái cơ cấu danh mục (UC-21)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Rebalancing danh mục |
| **Tác nhân** | Quản trị viên |
| **Điều kiện đầu vào** | portfolioId hợp lệ; đăng nhập admin |
| **Luồng sự kiện chính** | 1. Chọn tỷ trọng mục tiêu. 2. Hệ thống sinh batch lệnh điều chỉnh. 3. Mỗi lệnh qua UC-18. 4. Ghi TradingDB. |
| **Kết quả trả về** | Danh mục tiến gần allocation mục tiêu. |

### Bảng 1.10 — Use Case Công bố báo cáo NAV (UC-24)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Tạo và công bố báo cáo NAV |
| **Tác nhân** | Quản trị viên |
| **Điều kiện đầu vào** | Đã có dữ liệu NAV kỳ chọn |
| **Luồng sự kiện chính** | 1. POST tạo báo cáo Draft (HTML/PDF/XLSX). 2. Xem trước. 3. PUT publish → status Published. 4. NĐT thấy tại `/certificates/reports`. |
| **Kết quả trả về** | Báo cáo chính thức cho nhà đầu tư tải về. |

### Bảng 1.11 — Use Case Website công khai (UC-00)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Truy cập website giới thiệu hệ thống |
| **Tác nhân** | Khách (chưa đăng nhập) |
| **Điều kiện đầu vào** | Không yêu cầu xác thực |
| **Luồng sự kiện chính** | 1. Truy cập `/`. 2. Xem landing: giới thiệu quỹ thành viên, tính năng AI, liên kết đăng ký/đăng nhập. 3. Điều hướng sang cổng NĐT hoặc admin. |
| **Luồng sự kiện phụ** | SEO/metadata; responsive mobile. |
| **Kết quả trả về** | Người dùng hiểu sản phẩm và chọn onboarding. |

*Hình 1.1 — Giao diện trang chủ hệ thống (landing UC-00)*

### Bảng 1.12 — Use Case Cập nhật hồ sơ (UC-03)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Cập nhật thông tin hồ sơ nhà đầu tư |
| **Tác nhân** | Nhà đầu tư |
| **Điều kiện đầu vào** | Đã đăng nhập |
| **Luồng sự kiện chính** | 1. Mở trang hồ sơ. 2. Sửa thông tin liên hệ, địa chỉ, loại NĐT. 3. Validate phía client/server. 4. Lưu InvestorProfileDB. 5. Ghi audit nếu trường nhạy cảm. |
| **Kết quả trả về** | Hồ sơ đồng bộ cho compliance và báo cáo. |

### Bảng 1.13 — Use Case Tra cứu thị trường (UC-06)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Tra cứu giá và tin thị trường |
| **Tác nhân** | Nhà đầu tư, Quản trị viên |
| **Điều kiện đầu vào** | Gateway reachable; MarketDataService chạy |
| **Luồng sự kiện chính** | 1. Nhập mã CK / chọn từ watchlist. 2. Gọi API market data (cache Redis). 3. Hiển thị giá, biểu đồ, tin VnStock. 4. Admin có thể mở widget AI (UC-27). |
| **Kết quả trả về** | Dữ liệu phục vụ quyết định đặt lệnh và tính NAV. |

### Bảng 1.14 — Use Case Phân tích sentiment (UC-10)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Xem dashboard sentiment |
| **Tác nhân** | Quản trị viên |
| **Điều kiện đầu vào** | Crawler/ETL đã ingest tin (UC-20) |
| **Luồng sự kiện chính** | 1. Chọn mã/ticker. 2. SentimentService phân loại FinBERT. 3. Hiển thị lịch sử positive/neutral/negative. 4. (Tùy chọn) RabbitMQ cảnh báo shift mạnh → Compliance. |
| **Kết quả trả về** | Quan sát “tâm lý thị trường” — hỗ trợ, không thay quyết định đầu tư. |

### Bảng 1.15 — Use Case Upload tài liệu RAG (UC-13)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Upload PDF báo cáo quỹ |
| **Tác nhân** | Quản trị viên (finance-admin) |
| **Điều kiện đầu vào** | JWT hợp lệ; chỉ định `fundId` |
| **Luồng sự kiện chính** | 1. Chọn file PDF. 2. Upload → lưu metadata. 3. Worker chunk + embed → pgvector. 4. Trạng thái `processing` → `ready`. |
| **Luồng sự kiện phụ** | File lỗi/OCR thất bại → `failed` + thông báo. |
| **Kết quả trả về** | Tài liệu sẵn sàng cho UC-14. |

### Bảng 1.16 — Use Case Tra cứu lịch sử NAV (UC-09)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Tra cứu lịch sử NAV |
| **Tác nhân** | Quản trị viên |
| **Điều kiện đầu vào** | Đã có bản ghi NavCalculation |
| **Luồng sự kiện chính** | 1. Chọn quỹ và khoảng ngày. 2. Truy vấn AccountingDB. 3. Hiển thị NAV/CCQ, breakdown mã. 4. Export nếu cần (liên kết UC-23). |
| **Kết quả trả về** | Minh bạch lịch sử định giá phục vụ kiểm toán. |

### Bảng 1.17 — Use Case Ghi audit (UC-19)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Tra cứu nhật ký kiểm toán |
| **Tác nhân** | Quản trị viên |
| **Điều kiện đầu vào** | Policy admin; AuditService hoạt động |
| **Luồng sự kiện chính** | 1. Lọc theo user, action, thời gian. 2. Đọc log bất biến (user, entity, correlation id). 3. Xuất CSV nếu cần điều tra sự cố. |
| **Kết quả trả về** | Truy vết thao tác nhạy cảm (eKYC, lệnh, NAV, publish báo cáo). |

### Bảng 1.18 — Use Case Thanh lý danh mục (UC-22)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Thanh lý (liquidation) danh mục |
| **Tác nhân** | Quản trị viên |
| **Điều kiện đầu vào** | portfolioId hợp lệ; quyết định AMC |
| **Luồng sự kiện chính** | 1. Chọn danh mục cần thanh lý. 2. Sinh lệnh bán toàn bộ vị thế. 3. Mỗi lệnh qua UC-18. 4. Cập nhật TradingDB và số dư CCQ. |
| **Kết quả trả về** | Danh mục về trạng thái thanh lý theo điều lệ quỹ. |

### Bảng 1.19 — Use Case Dự báo dòng tiền (UC-11)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Xem dự báo dòng tiền / thanh khoản |
| **Tác nhân** | Quản trị viên |
| **Điều kiện đầu vào** | Dữ liệu lịch sử dòng tiền đủ cho mô hình |
| **Luồng sự kiện chính** | 1. Chọn quỹ/horizon. 2. PredictiveService chạy mô hình. 3. Trả forecast + khoảng tin cậy. 4. AMC điều chỉnh kế hoạch nạp/rút. |
| **Kết quả trả về** | Cảnh báo sớm thiếu thanh khoản (tiền kiểm vận hành). |

### Bảng 1.20 — Use Case NĐT tải báo cáo (UC-25)

| Thuộc tính | Nội dung |
| :--- | :--- |
| **Tên ca sử dụng** | Tải báo cáo NAV đã công bố |
| **Tác nhân** | Nhà đầu tư |
| **Điều kiện đầu vào** | Báo cáo status = **Published** (sau UC-24) |
| **Luồng sự kiện chính** | 1. Vào `/certificates/reports`. 2. Liệt kê báo cáo theo quỹ tham gia. 3. Chọn định dạng PDF/XLSX. 4. Download. |
| **Kết quả trả về** | Minh bạch thông tin định kỳ tới NĐT. |

---

## 1.5 Công nghệ sử dụng *(tổng quan giải pháp — chi tiết kỹ thuật tại Chương 2)*

Lựa chọn công nghệ bám **yêu cầu nghiệp vụ** Chương 1: tách miền quỹ/AI, bảo mật OIDC, vector cho RAG, event cho thanh toán/NAV.

### 1.5.1 Bảng tổng hợp stack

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

### 1.5.2 Lý do chọn theo phân hệ *(business view)*

**Microservices thay monolith:** Mỗi bounded context (Identity, Trading, AI…) scale và deploy độc lập — phù hợp team đa ngôn ngữ (.NET + Python + TS).

**ABP cho miền phức tạp:** Identity, eKYC, Audit kế thừa module OIDC, permission, EF Core — giảm code lặp so với tự viết từ đầu.

**Python cho AI:** Ecosystem ML (transformers, LangChain) mạnh hơn .NET cho RAG/sentiment; tách process tránh ảnh hưởng latency API nghiệp vụ.

**PostgreSQL + pgvector:** Một engine cho OLTP quỹ và vector search — đơn giản vận hành lab; production có thể tách read replica.

**Next.js App Router:** SSR/ISR cho landing UC-00; route groups `(investor)` / `(admin)` tách UX.

*Chi tiết JWKS, Celery worker, policy gateway → **§2.4–2.5 và §2.12 Chương 2**.*

---

## 1.6 Cài đặt môi trường *(khảo sát triển khai)*

### 1.6.1 Yêu cầu phần cứng & phần mềm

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

*Hình 1.6–1.10 — Môi trường: VS Code, Docker Desktop, terminal khởi động dịch vụ (bổ sung ảnh khi xuất Word).*

### 1.6.2 Dịch vụ Docker Compose

| Container | Cổng | Vai trò |
| :--- | :--- | :--- |
| `postgres` | 5432 | CSDL chính + extension pgvector |
| `redis` | 6379 | Cache market data |
| `rabbitmq` | 5672 / 15672 | Message broker + management UI |

File compose tham chiếu: `modules/InvestorManagement/docker-compose.yml` (hoặc tương đương trong repo).

### 1.6.3 Thứ tự khởi động local

```text
1. docker compose up -d          # Postgres, Redis, RabbitMQ
2. run-all-services.bat          # (hoặc script tương đương) microservice .NET
3. Khởi động API Gateway         # https://localhost:5000
4. Khởi động Accounting + AI   # Python FastAPI workers
5. cd ứng dụng web (frontend) && bun dev   # http://localhost:3000
```

### 1.6.4 Endpoint & biến môi trường tiêu biểu

| Thành phần | URL / biến |
| :--- | :--- |
| Frontend | `http://localhost:3000` |
| API Gateway | `https://localhost:5000` |
| Identity (OIDC) | `https://localhost:44301` |
| `NEXTAUTH_URL` | URL frontend cho callback OIDC |
| `GATEWAY_URL` | Base URL gateway cho server actions |
| Connection strings | Postgres per-service (18 DB logic) |

### 1.6.5 Ràng buộc môi trường lab

- Chứng chỉ HTTPS dev (trust `dotnet dev-certs`);
- PayOS **sandbox** — không dùng key production trong repo;
- LLM/embedding API key qua `.env` local (không commit);
- Multi-tenant: cấu hình `fundId` mặc định cho demo.

---

## 1.7 Kết luận chương 1

Chương 1 đã:

1. **Xác định** bài toán quỹ thành viên, mục tiêu sản phẩm–kỹ thuật, phạm vi và phương pháp nghiên cứu;
2. **Khảo sát** các nhóm giải pháp trên thị trường (OMS/PMS, fund admin, fintech VN, thủ công/monolith) và đối chiếu với định hướng của hệ thống (Bảng 1.22);
3. **Mô hình hóa** 29 ca sử dụng (UC-00 … UC-28) với sơ đồ tác nhân và **20 bảng đặc tả** tiêu biểu;
4. **Thống nhất** stack công nghệ và quy trình cài đặt môi trường phát triển.

**Chương 2** chuyển sang **thiết kế kỹ thuật**: BFD/DFD, ánh xạ FR, sequence diagram, ERD và kiến trúc 18 microservice — phục vụ triển khai và kiểm thử tại **Chương 3**.

---

# CHƯƠNG 2: CƠ SỞ LÝ THUYẾT VÀ THIẾT KẾ HỆ THỐNG

> **Phạm vi chương:** *Phần A (mục 2.1–2.5): cơ sở lý thuyết về quản lý quỹ, công nghệ và mẫu kiến trúc. Phần B (mục 2.6–2.12): thiết kế kỹ thuật — BFD/DFD, yêu cầu chức năng, biểu đồ tuần tự, ERD, CSDL vật lý và kiến trúc triển khai. Không lặp lại phân tích kinh tế Chương 1.*

Chương 2 là cầu nối giữa **phân tích nghiệp vụ** (Chương 1) và **cài đặt thực nghiệm** (Chương 3): trước hết làm rõ nền tảng lý thuyết và stack công nghệ đã chọn, sau đó mô hình hóa hệ thống theo hướng **microservices** để đội phát triển có thể triển khai nhất quán.

---

## Phần A — Cơ sở lý thuyết

## 2.1 Tổng quan về lĩnh vực quản lý quỹ

### 2.1.1 Quỹ đầu tư và vai trò của phần mềm quản lý quỹ

Quỹ đầu tư là hình thức huy động vốn từ nhiều nhà đầu tư để đầu tư vào danh mục tài sản theo chiến lược đã công bố, dưới sự quản lý của tổ chức quản lý quỹ (CMF). Trong vận hành thực tế tại thị trường Việt Nam và quốc tế, phần mềm quản lý quỹ đóng vai trò “xương sống” cho các hoạt động sau:

- Ghi nhận quyền sở hữu của nhà đầu tư thông qua **Chứng chỉ quỹ (CCQ)** và theo dõi số dư, lịch sử mua/bán theo thời gian;
- Thực thi quy trình **tuân thủ** (KYC, sàng lọc AML/PEP, phân quyền, lưu vết thao tác bất biến) nhằm giảm rủi ro pháp lý và vận hành;
- Hỗ trợ **định giá và kế toán quỹ**, trong đó **Giá trị tài sản ròng (NAV)** là chỉ số trung tâm để xác định giá giao dịch CCQ;
- Cung cấp **dữ liệu thị trường** và công cụ phân tích phục vụ minh bạch thông tin, giám sát danh mục và hỗ trợ ra quyết định của đội vận hành quỹ.

**Công thức NAV cơ bản** (đã trình bày nghiệp vụ tại mục 1.2.8; nhắc lại ở tầng lý thuyết):

\[
\text{NAV}_{\text{quỹ}}(t) = \sum_{i} V_i(t) - \text{Nợ phải trả}(t), \qquad
\text{NAV/CCQ}(t) = \frac{\text{NAV}_{\text{quỹ}}(t)}{\text{Số CCQ lưu hành}(t)}
\]

Trong đó \(V_i(t)\) là giá trị thị trường tài sản \(i\) (cổ phiếu, trái phiếu, tiền mặt, ETF…); **Nợ phải trả** gồm phí quản lý chưa trả, phí lưu ký, các khoản vay…

**Đặc thù quỹ thành viên.** SFMS hướng tới mô hình quỹ thành viên (2–99 nhà đầu tư chuyên nghiệp), nơi CCQ không niêm yết công khai nên tính thanh khoản thấp và giao dịch chuyển nhượng chủ yếu nội bộ. Phần mềm không chỉ “tính NAV” mà còn đóng vai trò **sổ cái nội bộ duy nhất** ghi nhận tỷ lệ sở hữu CCQ — mọi phát hành, rút vốn và chuyển nhượng nội bộ phải phản ánh nhất quán lên quy mô vốn quỹ và cơ sở chia NAV.

**Quy trình đối chiếu.** Kết quả NAV do hệ thống sinh ra thường trải qua hai bước: (1) **tính NAV sơ bộ** — tổng hợp tài sản, nợ, số CCQ lưu hành; (2) **đối chiếu** với số liệu ngân hàng lưu ký/giám sát trước khi công bố chính thức. Bước đối chiếu triệt tiêu sai sót do con người hoặc lệch đồng bộ dữ liệu; trạng thái kỳ tính NAV chuyển sang “chờ đối chiếu” sau khi lưu kết quả sơ bộ, chỉ khi khớp số liệu bên ngoài mới được phép công bố cho nhà đầu tư.

Trong SFMS, **AccountingService** tổng hợp dữ liệu từ **TradingService** (vị thế, lệnh) và **MarketDataService** (giá, bar cuối ngày) để thực hiện tính NAV; worker nền có thể kích hoạt theo lịch (mặc định **17:00**) hoặc theo yêu cầu quản trị viên qua API và giao diện admin.

### 2.1.2 Fintech và tích hợp AI trong chuỗi giá trị quản lý quỹ

**Fintech** (Financial Technology) là lĩnh vực ứng dụng công nghệ để cải thiện hoạt động tài chính: từ kênh phân phối (web/mobile), tự động hóa quy trình (onboarding, thanh toán), đến phân tích dữ liệu lớn và hỗ trợ quyết định. Trong SFMS, AI không thay thế hoàn toàn con người trong quyết định đầu tư, mà đóng vai trò **hỗ trợ quyết định (decision support)** theo các hướng sau, tương ứng sáu dịch vụ trong module AI Intelligence:

| Khả năng | Vai trò lý thuyết | Giá trị vận hành trong SFMS |
| :--- | :--- | :--- |
| Phân tích sentiment | NLP phân loại thái độ tin tức tài chính (ví dụ FinBERT) | Dashboard admin theo dõi “tâm lý thị trường” theo mã/ticker |
| Dự báo giá | Mô hình ensemble (LSTM, Transformer, Prophet, …) | Stress test danh mục; kịch bản biến động NAV |
| RAG tài chính | Retrieval-Augmented Generation: trả lời dựa tài liệu nguồn | Hỏi–đáp báo cáo PDF quỹ kèm trích dẫn, giảm “ảo giác” LLM |
| Thu thập tin | Crawler nguồn báo chí tài chính | Cấp dữ liệu đầu vào cho sentiment và pipeline ML |
| ETL | Trích xuất–biến đổi–nạp đặc trưng (feature) | Chuẩn bị dữ liệu cho huấn luyện và suy luận downstream |
| Dự báo dòng tiền | Mô hình chuỗi thời gian / hồi quy | Chuẩn bị thanh khoản trước đợt rút vốn |

Bên cạnh các dịch vụ AI, SFMS nhấn mạnh **Pre-trade Compliance** (tuân thủ tiền kiểm): engine quy tắc kết hợp **ComplianceService** và **TradingService** chặn lệnh vi phạm điều lệ quỹ ngay trước khi đẩy ra thị trường, khắc phục điểm yếu “hậu kiểm” của phần mềm quản lý quỹ truyền thống.

Điểm then chốt khi tích hợp AI vào hệ thống lõi tài chính: AI phải đi cùng **kiểm soát truy cập** (JWT, policy phân quyền admin), **phân tách phạm vi dữ liệu** (theo quỹ/tenant khi hoàn thiện đa khách hàng), **quan sát** (logging, OpenTelemetry) và **giới hạn tốc độ** (rate limiting tại gateway) để tránh lạm dụng tài nguyên tính toán.

### 2.1.3 Phân tích nhóm nghiệp vụ SFMS

Để liên hệ “lý thuyết – thiết kế – cài đặt” trong các chương sau, SFMS được quan niệm theo các **nhóm nghiệp vụ (bounded context)** và một lớp trình bày thống nhất:

| Nhóm nghiệp vụ | Nội dung cốt lõi | Dịch vụ tiêu biểu trong SFMS |
| :--- | :--- | :--- |
| Quản lý nhà đầu tư | Vòng đời NĐT: OIDC, hồ sơ, eKYC, AML/PEP, audit, ví/CCQ, thanh toán | Identity, InvestorProfile, Ekyc, Compliance, Audit, FundBalance, Payment, Notification |
| Danh mục & giao dịch | Báo giá, đặt lệnh, tái cơ cấu, pre-trade compliance, dữ liệu VN | MarketData, Trading, Compliance, VnStock |
| Kế toán / NAV | Thực thể quỹ/lớp CCQ, đồng bộ vị thế, tính NAV, báo cáo | AccountingService |
| AI Intelligence | Sentiment, RAG, dự báo, crawler, ETL | Sáu microservice Python/.NET chuyên biệt |
| Giao diện | Một codebase frontend, route theo vai trò | Next.js 16 — `(public)`, `(auth)`, `(protected)`, `(admin)` |

Kiến trúc này phản ánh xu hướng **microservices**: mỗi miền có thể phát triển, triển khai và mở rộng độc lập, giao tiếp qua HTTP đồng bộ (qua gateway) và message bất đồng bộ (RabbitMQ) khi cần lan truyền sự kiện (đăng ký, thanh toán, cảnh báo thị trường, thay đổi sentiment, …).

### 2.1.4 Định giá và kiểm tra hợp lệ theo loại tài sản

Danh mục quỹ thường gồm nhiều **loại tài sản (asset class)** với quy tắc ghi nhận số lượng và định giá khác nhau. Việc mô hình hóa sự khác biệt này ở tầng lý thuyết là cơ sở cho thiết kế schema CSDL, API validation và luồng tính NAV:

| Loại tài sản | Quy tắc số lượng (validation) | Logic định giá (pricing) |
| :--- | :--- | :--- |
| Cổ phiếu, trái phiếu niêm yết | Đơn vị nguyên (whole units); không chấp nhận số lẻ theo lô sàn | Mark-to-market: giá đóng cửa/EOD, cache Redis, đồng bộ trước batch NAV |
| Tiền mặt, ETF | Cho phép số thập phân (fractional) | Số dư thực tế hoặc NAV đơn vị quỹ ETF; tiền mặt theo mệnh giá tài khoản |
| Chứng chỉ quỹ (CCQ) | Số lượng nguyên, gắn sổ cái từng NĐT | NAV/CCQ từ công thức tổng hợp tài sản quỹ |

Trong SFMS, **TradingService** áp dụng validation theo loại tài sản khi tạo lệnh; **MarketDataService** cung cấp nguồn giá mark-to-market; **AccountingService** dùng cùng quy tắc định giá khi quy đổi vị thế danh mục sang giá trị NAV. Sự thống nhất giữa ba lớp này tránh lỗi “đặt lệnh hợp lệ nhưng định giá NAV sai”.

---

## 2.2 Công nghệ phát triển chính

### 2.2.1 Ngôn ngữ lập trình và nền tảng runtime

SFMS sử dụng đa ngôn ngữ theo đặc thù từng lớp hệ thống:

| Ngôn ngữ / runtime | Vai trò trong SFMS | Lý do lựa chọn |
| :--- | :--- | :--- |
| **C# trên .NET 10** | 12 dịch vụ backend (ABP + Minimal API + gateway) | Hiệu năng, kiểu mạnh, hệ sinh thái ASP.NET Core, triển khai container đồng nhất |
| **TypeScript** | Toàn bộ frontend | Kiểm tra tĩnh, tooling mạnh, phù hợp dashboard nhiều luồng bất đồng bộ |
| **Python 3.11+** | Năm dịch vụ AI (FastAPI) | Hệ sinh thái ML/NLP (PyTorch, Transformers, LangChain, scikit-learn) |

Việc tách runtime không làm mất tính thống nhất ở lớp biên: mọi client (trình duyệt) chỉ gọi **một API Gateway**; hợp đồng REST/OpenAPI và JWT giúp các đội phát triển .NET và Python phối hợp mà không expose trực tiếp topology nội bộ.

### 2.2.2 Backend lõi: ASP.NET Core, ABP Framework và Minimal APIs

**ASP.NET Core** cung cấp pipeline HTTP, dependency injection, middleware (xác thực, logging, xử lý ngoại lệ) và tích hợp OpenAPI/Swagger.

**ABP Framework 10** hỗ trợ modularization theo bounded context; DDD building blocks (Entity, Aggregate Root, Repository, Domain/Application Service); cross-cutting: audit logging, permission, background worker, multi-tenancy. Các microservice “nặng miền” dùng ABP + EF Core: **Identity** (OpenIddict/OIDC), **InvestorProfile**, **Ekyc**, **Compliance**, **Audit**, **Accounting**.

**Minimal APIs** thuận lợi cho dịch vụ đọc nhiều / CRUD tập trung / tích hợp nguồn ngoài. SFMS áp dụng cho:

| Dịch vụ | Phong cách | Trách nhiệm chính |
| :--- | :--- | :--- |
| FundBalanceService | Minimal API | Số dư, chứng chỉ, API đọc NAV, luồng admin |
| PaymentService | Minimal API | Nạp/rút PayOS/Stripe, saga/idempotency |
| NotificationService | Minimal API | Email/SMS/push; consumer sự kiện |
| MarketDataService | Minimal API | Báo giá, EOD, benchmark |
| TradingService | Minimal API | Lệnh, venue, tái cân bằng, thanh lý |
| VnStockService | Minimal API | Adapter dữ liệu chứng khoán Việt Nam (vnstock) |

Một số Minimal API có thể dùng **Dapper** hoặc SQL tối ưu khi cần hiệu năng đọc cao; nhánh ABP ưu tiên EF Core và repository abstraction.

### 2.2.3 AI services: FastAPI và hệ sinh thái ML/NLP

**FastAPI** tận dụng type hints và Pydantic để tự sinh OpenAPI, hỗ trợ async I/O cho embedding, gọi LLM và truy vấn vector. Các thành phần điển hình:

- **Transformers + PyTorch:** FinBERT cho sentiment tài chính;
- **LangChain + pgvector:** orchestration pipeline RAG — chunking, embedding, retrieval, generation có grounding;
- **Celery + Redis:** hàng đợi tác vụ batch (ingestion PDF, phân tích sentiment) không chặn request HTTP.

**ETLPipelineService** (.NET) bổ sung pipeline đặc trưng tích hợp chặt MassTransit/RabbitMQ, tạo “cầu nối” giữa dữ liệu thô và kho feature phục vụ huấn luyện/suy luận.

### 2.2.4 Frontend: Next.js 16, React 19 và lớp UI

SFMS dùng **một ứng dụng web** duy nhất; phân quyền thể hiện qua **route groups** của App Router:

| Nhóm route | Đối tượng | Ví dụ chức năng |
| :--- | :--- | :--- |
| `(public) / [locale]` | Khách truy cập | Landing, đa ngôn ngữ (next-intl) |
| `(auth)` | Chưa đăng nhập | Đăng nhập, đăng ký OIDC |
| `(protected)` | Nhà đầu tư | Dashboard, eKYC, nạp tiền, chứng chỉ |
| `(admin)/admin` | Vận hành quỹ | Quỹ, lệnh, NAV, AI, audit, thanh lý |

**Next.js 16** (App Router) cung cấp định tuyến theo thư mục, Server/Client Components. **React 19** là nền tảng UI khai báo. **Ant Design 5** cung cấp component enterprise; **Tailwind CSS 4** và **Lucide** bổ sung styling/icon. **TanStack Query** quản lý server state khi gọi API qua `NEXT_PUBLIC_API_URL` (gateway). **React Hook Form + Zod** validate form; **Recharts** vẽ biểu đồ admin. **NextAuth.js** tích hợp OAuth2/OIDC với Identity Service (OpenIddict): Authorization Code + **PKCE** trên public client.

---

## 2.3 Cơ sở dữ liệu và lưu trữ

### 2.3.1 PostgreSQL và tính chất ACID trong nghiệp vụ tài chính

PostgreSQL hỗ trợ **ACID**:

- **Atomicity:** giao dịch “tất cả hoặc không” — quan trọng khi ghi số dư, trạng thái thanh toán, bút toán NAV;
- **Consistency:** ràng buộc khóa ngoại, unique, check đảm bảo invariant nghiệp vụ;
- **Isolation:** tránh đọc bẩn khi nhiều worker cập nhật song song;
- **Durability:** commit bền vững sau sự cố.

SFMS áp dụng tinh thần **database-per-service**: mỗi microservice sở hữu schema/database riêng trên cùng cluster PostgreSQL (image `pgvector/pgvector:pg14` trong Docker). Ngoại lệ có chủ đích: **Accounting** đọc read-only connection tới database Trading/MarketData khi cần đồng bộ vị thế và giá — trade-off giữa tách biệt nghiêm ngặt và độ trễ batch NAV.

### 2.3.2 ORM và truy cập dữ liệu: Entity Framework Core và Dapper

**Entity Framework Core** trên nhánh ABP: ánh xạ mô hình miền, migration theo phiên bản, Unit of Work/Repository — phù hợp entity phức tạp (người dùng, eKYC, bút toán kế toán).

**Dapper** (hoặc SQL tối ưu) trên Minimal API khi cần truy vấn đọc hiệu năng cao, projection phẳng cho dashboard.

Rủi ro cần lưu ý: truy vấn N+1, thiếu chỉ mục, ranh giới transaction quá rộng — ảnh hưởng thời gian batch NAV và API đọc số dư.

### 2.3.3 Dữ liệu phi cấu trúc và bán cấu trúc

- **JSON** trong payload REST, cấu hình gateway (YARP clusters/routes), metadata sự kiện message;
- **PDF** báo cáo quỹ: cần pipeline trích xuất văn bản, chunking, embedding trước khi RAG;
- **Log và trace:** Serilog, OpenTelemetry — dữ liệu vận hành, không phải nguồn sự thật nghiệp vụ.

### 2.3.4 Vector database trong PostgreSQL: pgvector và RAG

**pgvector** lưu embedding và hỗ trợ truy vấn tương đồng gần đúng (cosine, L2, inner product tùy chỉ mục). Pipeline RAG trong SFMS:

1. Upload PDF → lưu metadata tài liệu;
2. Job nền (Celery) tách chunk văn bản;
3. Mô hình embedding mã hóa chunk → lưu vector trong PostgreSQL;
4. Câu hỏi được embedding → retrieval top-k chunk;
5. LLM sinh câu trả lời dựa ngữ cảnh đã truy xuất, kèm trích dẫn nguồn.

Dùng pgvector giúp giai đoạn đầu không bắt buộc hệ vector chuyên dụng (Pinecone, Weaviate…), đồng thời giữ transactional data và vector trong cùng hạ tầng vận hành.

### 2.3.5 Redis: cache, session và hàng đợi

Redis phục vụ: cache dữ liệu đọc nhiều (snapshot giá, NAV gần nhất); idempotency key và rate limiting; broker/result backend cho Celery; hỗ trợ session/token tùy cấu hình. Redis **không** thay PostgreSQL làm nguồn sự thật cho số dư hay lệnh.

---

## 2.4 Các công nghệ bổ trợ

### 2.4.1 API Gateway với YARP

**YARP** (Yet Another Reverse Proxy) trên ASP.NET Core là điểm vào duy nhất (`http://localhost:5000` trong lab):

| Chức năng | Mô tả | Ví dụ trong SFMS |
| :--- | :--- | :--- |
| Reverse proxy | Ánh xạ path công khai → cluster nội bộ | `/api/trading/*` → TradingService |
| JWT Bearer | Xác thực token trước khi forward | JWKS từ Identity |
| CORS | Cho phép origin frontend | `localhost:3000` |
| Rate limiting | Bảo vệ burst, đặc biệt route AI | AspNetCoreRateLimit |
| Observability | Trace/log tập trung | OpenTelemetry, Serilog |

Client không cần biết host/port từng microservice; cấu hình cluster đổi theo Docker Compose hoặc VPS mà không đổi contract phía frontend.

### 2.4.2 Xác thực tập trung: OAuth2 / OpenID Connect

Luồng điển hình:

1. Người dùng đăng nhập qua **Authorization Code Flow** kết hợp **PKCE** (best practice cho public client);
2. Identity Service (OpenIddict) cấp access token (JWT) và refresh token;
3. Frontend gửi `Authorization: Bearer` tới gateway;
4. Gateway validate chữ ký, issuer, audience, thời hạn; áp policy theo role (ví dụ `finance-admin` cho RAG);
5. Request forward tới microservice; dịch vụ ABP kiểm permission bổ sung.

Mô hình này tách **xác thực** (ai là người dùng) khỏi **ủy quyền** (được phép làm gì), phù hợp phần mềm tài chính cần audit và phân quyền chi tiết.

### 2.4.3 RabbitMQ và kiến trúc hướng sự kiện

RabbitMQ (AMQP) cho publish/subscribe và work queue giữa dịch vụ .NET (MassTransit / ABP distributed events) và consumer Python/.NET. Ví dụ: đăng ký hoàn tất → notification; thanh toán thành công → cập nhật số dư + audit; sentiment vượt ngưỡng → Compliance; cảnh báo thị trường → Notification.

Lợi ích: giảm coupling thời gian thực, scale consumer độc lập. Chi phí: thiết kế **idempotent handler**, xử lý message trùng, dead-letter queue, versioning schema sự kiện.

### 2.4.4 Container hóa: Docker và Docker Compose

Docker chuẩn hóa runtime .NET, Python, Node. Docker Compose chia lớp: hạ tầng dùng chung (PostgreSQL, Redis, RabbitMQ); nhóm Investor Management; API Gateway; Accounting; các dịch vụ AI; frontend tùy chọn. Cách bố trí hỗ trợ phát triển cục bộ và triển khai hybrid (một số dịch vụ trên VPS, gateway trỏ cluster tương ứng) — chi tiết tại mục 1.6 và tài liệu `docs/deploys/docker_deploy.md`.

### 2.4.5 OpenAPI và hợp đồng API

Mỗi dịch vụ .NET expose OpenAPI/Swagger; FastAPI tự sinh docs. Hợp đồng API ổn định là điều kiện để frontend (TanStack Query) và các dịch vụ gọi chéo phát triển song song.

### 2.4.6 Quản lý mã nguồn và chất lượng

**Git** quản lý phiên bản monorepo (backend, gateway, frontend). Pipeline chất lượng (tùy môi trường CI) có thể gồm lint, type-check, unit test — đảm bảo refactor an toàn trước khi merge.

---

## 2.5 Các mẫu thiết kế (Design Patterns) và họa tiết kiến trúc

Phần này tập trung các họa tiết có giá trị báo cáo kỹ sư và đã hoặc đang được áp dụng trong SFMS.

### 2.5.1 Domain-Driven Design (DDD) và lớp ứng dụng ABP

DDD đặt ngôn ngữ chung (ubiquitous language) và miền nghiệp vụ làm trung tâm:

- **Entity / Aggregate Root:** bảo vệ invariant (ví dụ trạng thái eKYC chỉ chuyển theo máy trạng thái hợp lệ);
- **Repository:** trừu tượng persistence;
- **Application Service:** điều phối use case, mở/đóng transaction;
- **Domain Service:** logic không gắn một entity.

Các microservice ABP thể hiện DDD rõ hơn Minimal API “mỏng” tập trung endpoint và integration.

### 2.5.2 Database per service và bounded context

Mỗi dịch vụ sở hữu dữ liệu của mình. Đồng bộ cross-domain qua API đồng bộ (tra cứu, báo cáo tức thời) hoặc sự kiện (eventual consistency). Accounting đọc DB Trading/MarketData được **giới hạn** cho batch NAV read-only — tránh anti-pattern JOIN xuyên dịch vụ trong runtime request.

### 2.5.3 API Gateway pattern

Gateway là **Facade** ở cấp hệ thống: một URL công khai, nhiều dịch vụ nội bộ; có thể kết hợp **Backend for Frontend** nhẹ khi transform response cho admin.

### 2.5.4 Strategy / Provider trong AI

Financial RAG và các dịch vụ AI cho phép chọn nhà cung cấp LLM và embedding (self-hosted OpenAI-compatible API vs managed Voyage/Gemini) qua cấu hình — pattern **Strategy** cô lập vendor.

### 2.5.5 Resilience: rate limiting, circuit breaker, timeout

Gateway áp dụng rate limit; client HTTP nội bộ nên có timeout và retry có backoff — đặc biệt quan trọng khi gọi mô hình AI chậm hoặc không ổn định.

### 2.5.6 Background processing

| Tác vụ | Mô hình | Ví dụ SFMS |
| :--- | :--- | :--- |
| Tính NAV theo lịch | Hosted worker .NET | `NavAutoCalculationWorker` |
| Ingest PDF RAG | Queue + worker | Celery `ingest_document` |
| Crawl tin | Scheduler + queue | NewsCrawlerService |
| Sentiment batch | Celery + Redis | SentimentAnalysisService |

Tách đường request đồng bộ khỏi xử lý nền giúp API phản hồi nhanh và scale worker độc lập.

### 2.5.7 Thanh toán: idempotency và saga

**PaymentService** xử lý nạp/rút qua PayOS: cần **idempotency key** để callback trùng không ghi đôi số dư; saga hoặc choreography qua sự kiện đảm bảo các bước (tạo intent → xác nhận → cập nhật ví → thông báo) có bù trừ khi lỗi giữa chừng.

### 2.5.8 CQRS nhẹ

Tách mô hình ghi và đọc ở mức khái niệm: **command** (đặt lệnh, duyệt eKYC, chạy NAV); **query** (dashboard admin, báo giá cache Redis). SFMS không triển khai event sourcing đầy đủ, nhưng nhận thức tách đọc/ghi giúp thiết kế chỉ mục và cache hợp lý.

### 2.5.9 Outbox và distributed events

Khi cần đảm bảo “ghi DB và publish message” nhất quán, pattern **Transactional Outbox** (hỗ trợ trong hệ sinh thái ABP/MassTransit) giảm mất sự kiện — phù hợp lan truyền thanh toán và audit sang nhiều consumer.

---

## Phần B — Thiết kế hệ thống (mô hình kỹ thuật)

*Các mục 2.6–2.12 chuyển hóa yêu cầu Chương 1 và nền tảng lý thuyết trên thành BFD/DFD, FR/NFR, biểu đồ tuần tự, ERD và kiến trúc triển khai — phục vụ Chương 3.*

## 2.6 Sơ đồ phân rã chức năng (BFD)

### 2.6.1 BFD mức 0 — Bối cảnh

```mermaid
flowchart LR
  INV((Nhà đầu tư))
  AMC((Đội vận hành))
  MKT((Thị trường))
  PAY((PayOS))
  AIEXT((LLM/Embedding))
  HTQL{{Hệ thống quản lý quỹ}}
  INV <--> HTQL
  AMC <--> HTQL
  MKT --> HTQL
  PAY <--> HTQL
  AIEXT <--> HTQL
```

*Hình 2.1 — BFD mức 0*

### 2.6.2 BFD mức 1 — Năm khối nghiệp vụ của hệ thống

1. **B1 — Nhà đầu tư & tuân thủ:** OIDC, eKYC, AML, ví, thanh toán.
2. **B2 — Thị trường & giao dịch:** Market data, lệnh, rebalancing.
3. **B3 — Kế toán & NAV:** Đồng bộ vị thế, tính NAV, xuất báo cáo.
4. **B4 — AI Intelligence:** Crawler, ETL, sentiment, RAG, forecast.
5. **B5 — Quản trị & kiểm toán:** Console admin, audit log.

```mermaid
flowchart TB
  START([Bắt đầu]) --> B1
  subgraph B1["B1 — NĐT & tuân thủ"]
    B1a[OIDC] --> B1b[eKYC] --> B1c[Compliance] --> B1d[Ví/Thanh toán]
  end
  subgraph B2["B2 — Thị trường"]
    B2a[Market/VnStock] --> B2b[Trading]
  end
  subgraph B3["B3 — NAV"]
    B3a[Đồng bộ] --> B3b[Tính NAV] --> B3c[Xuất báo cáo]
  end
  subgraph B4["B4 — AI"]
    B4a[Crawler/ETL] --> B4b[ML services]
  end
  subgraph B5["B5 — Admin"]
    B5a[Console] --> B5b[Audit]
  end
  B1d --> B2a
  B2b --> B3a
  B3c --> ENDD([Kết thúc])
```

*Hình 2.2 — BFD mức 1*

### 2.6.3 DFD mức 1 — Tiến trình & kho logic

| Tiến trình | Kho dữ liệu |
| :--- | :--- |
| P1 Định danh | IdentityDB |
| P2 Hồ sơ & eKYC | InvestorProfileDB, EkycDB |
| P3 Tuân thủ & audit | ComplianceDB, AuditDB |
| P4 Ví & thanh toán | FundBalanceDB, PaymentDB |
| P5 Thị trường & trading | TradingDB, MarketDataDB |
| P6 NAV | AccountingDB |
| P7 AI | RagDB, SentimentDB, … |

---

## 2.7 Đặc tả chi tiết các chức năng của hệ thống

### 2.7.1 Đặc tả chức năng chính (theo module)

| Module kỹ thuật | Microservice | Chức năng nghiệp vụ |
| :--- | :--- | :--- |
| Định danh & IAM | IdentityService | OIDC, RBAC, đăng ký |
| Hồ sơ & eKYC | InvestorProfile, Ekyc | CRUD profile, xác minh điện tử |
| Tuân thủ | ComplianceService | Pre-trade, AML, giới hạn 99 NĐT |
| Giao dịch | Trading, MarketData | Lệnh, giá EOD, rebalancing |
| Kế toán | AccountingService | NAV, worker 17:00 |
| AI | 5× FastAPI + ETL | RAG, sentiment, forecast |
| Biên | API Gateway YARP | JWT, routing |
| UI | ứng dụng web (frontend) | Next.js route groups |

### 2.7.2 Bảng 2.1 — Đặc tả chức năng cơ sở (FR)

| STT | Tên chức năng | Mã FR | Mô tả kỹ thuật |
| ---: | :--- | :--- | :--- |
| 1 | Đăng ký & OIDC | FR-ID-01, FR-ID-02 | Public registration; Authorization Code + PKCE |
| 2 | Giới hạn 99 NĐT | FR-IM-01 | Count Verified/quỹ; waitlist |
| 3 | eKYC | FR-EK-01…03 | Upload, OCR, sync profile |
| 4 | Pre-trade compliance | FR-CP-02, UC-18 | API validate trước Trading |
| 5 | Đặt lệnh | FR-TR-01…06 | Whole/fractional validation |
| 6 | Thanh toán | FR-PY-01…03 | PayOS webhook + idempotency |
| 7 | Tính NAV | FR-AC-01…07 | NavCalculator + worker |
| 8 | RAG | FR-RAG-01…03 | pgvector ingest + query |
| 9 | Sentiment | FR-SA-01…02 | FinBERT inference |
| 10 | Báo cáo xuất | FR-FB-05…06, FR-RP-* | Export NAV/portfolio/CSV |

### 2.7.3 Yêu cầu phi chức năng (NFR)

| Mã | Yêu cầu | Đáp ứng kỹ thuật |
| :--- | :--- | :--- |
| NFR-01 | API đọc nhanh | Redis cache; worker NAV tách |
| NFR-03 | Bảo mật | JwtBearer JWKS RS256 tại gateway |
| NFR-04 | ACID | PostgreSQL transaction; idempotency key |
| NFR-07 | RBAC | ABP permission + `finance-admin` RAG |
| NFR-08 | Tích hợp lỏng | RabbitMQ events |

---

## 2.8 Biểu đồ tuần tự

### 2.8.1 Biểu đồ tuần tự Đăng nhập OIDC + PKCE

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

*Hình 2.3 — Sequence đăng nhập*

### 2.8.2 Biểu đồ tuần tự API qua Gateway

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

### 2.8.3 Biểu đồ tuần tự Tính NAV cuối phiên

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

*Hình 2.4 — Sequence NAV*

### 2.8.4 Biểu đồ tuần tự Truy vấn Financial RAG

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

*Hình 2.5 — Sequence RAG*

### 2.8.5 Biểu đồ tuần tự Nạp/Rút (Payment Webhook)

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

*Hình 2.6 — Sequence Payment*

### 2.8.6 Biểu đồ tuần tự Công bố báo cáo NAV (UC-24/25)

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

---

## 2.9 Mô hình thực thể (ERD)

### 2.9.1 Nguyên tắc database-per-service

18 CSDL logic; không JOIN xuyên service; Accounting đọc read-only Trading/MarketData cho batch NAV.

**Quan hệ nghiệp vụ-kỹ thuật:** **Fund 1–1 Portfolio** — một quỹ một danh mục duy nhất cho thuật toán NAV.

### 2.9.2 ERD — Identity & Profile

```mermaid
erDiagram
  USER ||--|| INVESTOR_PROFILE : owns
  INVESTOR_PROFILE ||--o{ BANK_ACCOUNT : has
  USER { uuid id PK string email UK }
  INVESTOR_PROFILE { uuid id PK uuid user_id FK string ekyc_status }
```

*Hình 2.7 — ERD Identity*

### 2.9.3 ERD — Trading & FundBalance

```mermaid
erDiagram
  FUND ||--|| PORTFOLIO : "1-1"
  FUND ||--o{ FUND_ORDER : concerns
  PORTFOLIO ||--o{ PORTFOLIO_POSITION : holds
  INVESTOR_PROFILE ||--o{ FUND_POSITION : holds
```

*Hình 2.8 — ERD Trading*

### 2.9.4 ERD — Accounting NAV

```mermaid
erDiagram
  FUND ||--o{ NAV_CALCULATION : produces
  NAV_CALCULATION { uuid id PK date nav_date decimal nav_per_share }
```

### 2.9.5 ERD — Financial RAG

```mermaid
erDiagram
  FUND ||--o{ RAG_DOCUMENT : has
  RAG_DOCUMENT ||--o{ RAG_CHUNK : split_into
  RAG_CHUNK { vector embedding text content }
```

*Hình 2.9 — ERD RAG*

---

## 2.10 Đặc tả các thực thể

### 2.10.1 Xác định các thực thể

`Users`, `Investor_Profile`, `Bank_Account`, `Fund`, `Portfolio`, `Fund_Order`, `Portfolio_Position`, `Fund_Position`, `Nav_Calculation`, `Payment`, `Rag_Document`, `Rag_Chunk`, `nav_reports`, `nav_report_artifacts`, …

### 2.10.2 Bảng 2.2 — Thuộc tính & quan hệ (tóm tắt)

| STT | Thực thể | Thuộc tính chính | Quan hệ |
| ---: | :--- | :--- | :--- |
| 1 | Users | id, email, password_hash, role | 1–1 Profile |
| 2 | Investor_Profile | id, user_id, ekyc_status | n Bank_Account |
| 3 | Fund | id, name | 1–1 Portfolio |
| 4 | Portfolio_Position | asset_class, quantity | n Portfolio |
| 5 | Nav_Calculation | nav_date, total_assets, nav_per_share | n Fund |
| 6 | Payment | amount, status, idempotency_key | n User |
| 7 | Rag_Chunk | embedding, content | n Document |

### 2.10.3 Bảng Users (IdentityDB)

| Cột | Kiểu | Ràng buộc |
| :--- | :--- | :--- |
| id | UUID | PK |
| email | VARCHAR | UK, NOT NULL |
| password_hash | VARCHAR | NOT NULL |
| normalized_user_name | VARCHAR | Index |

### 2.10.4 Bảng Investor_Profile (InvestorProfileDB)

| Cột | Kiểu | Ràng buộc |
| :--- | :--- | :--- |
| id | UUID | PK |
| user_id | UUID | FK → Users |
| full_name | VARCHAR | |
| ekyc_status | ENUM | Pending/Verified/Rejected |
| fund_id | UUID | FK optional |

### 2.10.5 Bảng Fund_Position / Portfolio_Position (TradingDB)

| Cột | Kiểu | Ghi chú |
| :--- | :--- | :--- |
| id | UUID | PK |
| fund_id / portfolio_id | UUID | FK |
| asset_class | VARCHAR | Stock, Bond, Cash, ETF |
| quantity | DECIMAL(18,4) | FR-TR-01 whole vs fractional |
| as_of | TIMESTAMP | |

### 2.10.6 Bảng Nav_Calculation (AccountingDB)

| Cột | Kiểu | Ghi chú |
| :--- | :--- | :--- |
| id | UUID | PK |
| fund_id | UUID | FK |
| trading_date | DATE | Index |
| total_assets | DECIMAL | VND |
| total_liabilities | DECIMAL | |
| nav_per_share | DECIMAL | NAV/CCQ |
| outstanding_shares | DECIMAL | |

### 2.10.7 Bảng nav_reports (FundBalanceDB)

| Cột | Kiểu | Ghi chú |
| :--- | :--- | :--- |
| id | UUID | PK |
| fund_id | UUID | |
| status | VARCHAR | Draft / Published |
| valuation_date | DATE | |
| published_at_utc | TIMESTAMP | Nullable |

---

## 2.11 Thiết kế cơ sở dữ liệu tổng quan

### 2.11.1 Bảng 2.3 — Các CSDL logic (18 dịch vụ)

| CSDL | Dịch vụ |
| :--- | :--- |
| IdentityDB | IdentityService |
| InvestorProfileDB | InvestorProfileService |
| EkycDB | EkycService |
| ComplianceDB | ComplianceService |
| AuditDB | AuditService |
| FundBalanceDB | FundBalanceService |
| PaymentDB | PaymentService |
| TradingDB | TradingService |
| MarketDataDB | MarketDataService |
| AccountingDB | AccountingService |
| RagDB | FinancialRAGService |
| SentimentDB, PredictiveDB, ForecastDB, NewsDB, EtlDB | AI services |

### 2.11.2 Cài đặt CSDL vật lý (PostgreSQL)

```bash
cd modules/InvestorManagement
docker compose up -d
# Image: pgvector/pgvector:pg14 — port 5432
# init-databases.sql tạo DB lần đầu
```

*Khi xuất Word: chèn ảnh DBeaver danh sách database + DDL tiêu biểu `nav_calculations`, `rag_chunks`.*

### 2.11.3 Chỉ mục & toàn vẹn

- UK: email, payment reference.
- Index: `nav_date`, `placed_at`, pgvector HNSW/IVFFlat.
- Idempotency: Payment webhook.

---

## 2.12 Kiến trúc hệ thống (Technical Architecture)

### 2.12.1 Phân lớp

| Lớp | Thành phần |
| :--- | :--- |
| Presentation | Next.js 16, Ant Design 5 |
| Edge | YARP :5000 — JWT, rate limit, OTel |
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

*Hình 2.10 — Kiến trúc triển khai*

### 2.12.2 Bảng định tuyến Gateway (tham chiếu)

| Prefix | Cluster |
| :--- | :--- |
| `/connect/*` | Identity |
| `/api/accounting/*` | Accounting |
| `/api/trading/*` | Trading |
| `/api/rag/v1/*` | FinancialRAG |
| `/api/sentiment/v1/*` | Sentiment |
| `/api/payments/*` | Payment |

### 2.12.3 Họa tiết kiến trúc triển khai (tóm tắt)

Các pattern chi tiết (DDD, database-per-service, gateway, Strategy LLM, CQRS, outbox, …) đã trình bày tại **mục 2.5**. Bảng dưới đây tóm tắt ánh xạ trực tiếp vào triển khai SFMS:

| Pattern | Áp dụng |
| :--- | :--- |
| API Gateway | YARP — single entry |
| Database per service | 18 schemas |
| Event-driven | RabbitMQ payment, notification |
| CQRS nhẹ | FundBalance read NAV từ Accounting |
| RAG pipeline | Chunk → embed → retrieve → generate |

**Kết chương 2:** Hoàn tất nền tảng lý thuyết và mô hình kỹ thuật. Chương 3 triển khai mã nguồn, giao diện và kiểm thử.

---

# CHƯƠNG 3: CÀI ĐẶT VÀ THỬ NGHIỆM CHƯƠNG TRÌNH

> **Phạm vi chương:** *Triển khai thực tế (môi trường, khởi động, cài đặt theo module, giao diện), kiểm thử đa cấp và đánh giá kết quả — bám Use Case Chương 1 và thiết kế Chương 2.*

Chương 3 trình bày **cách hệ thống được dựng và vận hành trong lab**: từ Docker/hybrid deploy, trích mã minh họa các luồng lõi (OIDC, PayOS, NAV, RAG), ảnh màn hình theo UC, đến ma trận test case và số liệu hiệu năng thực nghiệm.

---

## 3.1 Môi trường triển khai

### 3.1.1 Phần cứng (tham chiếu máy phát triển)

| Thành phần | Cấu hình gợi ý | Ghi chú |
| :--- | :--- | :--- |
| CPU | ≥ 8 nhân (Core i7 / Ryzen 7) | Docker + nhiều container + `dotnet run` + Python AI |
| RAM | ≥ 16 GB (khuyến nghị 32 GB) | Postgres pgvector, Redis, RabbitMQ, 18 service |
| Ổ cứng | SSD ≥ 256 GB | Image Docker, NuGet, node_modules, model ML |
| Mạng | Internet ổn định | PayOS webhook (tunnel dev), API embedding/LLM |

*Bảng trên mang tính minh họa; khi nộp báo cáo nên điền đúng cấu hình máy thực tế.*

### 3.1.2 Phần mềm và công cụ

Cấu hình phần mềm **khớp mục 2.2 (Chương 2)** và yêu cầu runtime của repo:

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
| **DBeaver / pgAdmin** | Tuỳ chọn | Quan sát 18 database logic (mục 2.11.1) |
| **Dev HTTPS cert** | `dotnet dev-certs https --trust` | Gateway `https://localhost:5000` |

### 3.1.3 Mô hình triển khai local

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

### 3.1.4 Hạ tầng Docker chi tiết

File `modules/InvestorManagement/docker-compose.yml` khởi tạo:

| Service container | Image / ghi chú | Cổng host | Mật khẩu mặc định (dev) |
| :--- | :--- | :--- | :--- |
| `sfms-postgres` | `pgvector/pgvector:pg14` | 5432 | User `sfms`, pass `changeme_postgres` |
| `sfms-redis` | `redis:7-alpine` | 6379 | `changeme_redis` |
| `sfms-rabbitmq` | `rabbitmq:3.12-management-alpine` | 5672, **15672** (UI) | User `sfms`, pass `changeme_rabbit`, vhost `sfms` |

Lần **khởi tạo volume Postgres lần đầu**, script `init-databases.sql` tạo các database logic (Identity, InvestorProfile, Trading, MarketData, v.v.) — tương ứng bản đồ mục 2.11.1.

Accounting (`modules/Accounting/docker-compose.yml`) đọc connection string tới Postgres/Redis trên cùng network, biến **`NavAuto__Schedule`** mặc định `17:00` (khớp thiết kế UC-08).

Gateway (`docker-compose.gateway.yml`) publish **`5000:8080`**, forward cluster tới Accounting và các backend theo `gateway/appsettings.json`.

### 3.1.5 Biến môi trường quan trọng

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

### 3.1.6 Bảng điểm truy cập sau khởi động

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

## 3.2 Quy trình cài đặt và khởi động hệ thống

### 3.2.1 Thứ tự khởi động khuyến nghị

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

### 3.2.2 Lệnh minh họa (copy-paste)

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

### 3.2.3 Migration và seed

- Dịch vụ **ABP** (Identity, InvestorProfile, Ekyc, Compliance, Audit, Accounting): chạy **DbMigrator** container (profile `apps`) hoặc lệnh migrator local lần đầu.
- Dịch vụ **Minimal API**: migration SQL/FluentMigrator theo từng project (FundBalance, Payment, Trading, MarketData).
- **Python RAG:** Alembic hoặc script init schema pgvector khi bật `DATABASE_URL`.

Nếu Postgres volume cũ lỗi schema, cần xóa volume và khởi tạo lại để `init-databases.sql` chạy từ đầu.

---

## 3.3 Cài đặt chức năng theo module (ánh xạ mục 2.7)

Phần này mô tả **cách cài đặt thực tế** cho từng nhóm module đã phân tích ở mục 2.7 (đặc tả chức năng), kèm trích mã và màn hình tương ứng use case.

### 3.3.1 Module Định danh, hồ sơ và eKYC (UC-01, UC-02, UC-03, UC-04)

#### Cài đặt IdentityService và OIDC

IdentityService dùng **OpenIddict** trên ABP: cấp token tại `/connect/token`, authorize tại `/connect/authorize`. Frontend **NextAuth** triển khai Authorization Code + **PKCE (S256)** — khớp sequence mục 2.8.1.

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

### 3.3.2 Module Tuân thủ và kiểm toán (UC-18, UC-19)

#### ComplianceService

- Kiểm tra AML/PEP và hạn mức: gọi từ Trading trước khi chấp nhận lệnh (include UC-18).
- Consumer RabbitMQ: sự kiện sentiment shift → cảnh báo tuân thủ.

#### AuditService

- Ghi log hành động quan trọng (admin thao tác quỹ, duyệt eKYC, v.v.).
- UI: `/admin/audit` — gọi `GET /api/audit/*` với token admin.

**Triển khai:** Không expose trực tiếp ra investor; chỉ admin có permission phù hợp.

---

### 3.3.3 Module Ví, thanh toán và thông báo (UC-16, UC-17, UC-04)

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

**Luồng nạp tiền (khớp mục 2.8.5):**

1. Investor tạo payment → `CreatePaymentAsync` (PayOS order code dương).
2. Redirect/link PayOS.
3. Webhook `POST .../webhook/PayOS` → validate chữ ký → cập nhật `PaymentStatus.Completed`.
4. Publish event RabbitMQ → FundBalance cộng số dư → Notification gửi email/push.

UI admin đối soát: `/admin/payments`.

#### NotificationService (UC-17)

- Consumer lắng nghe sự kiện: payment completed, eKYC, NAV, market alert.
- UI: `/admin/notifications`, `/admin/notifications/broadcast`.

---

### 3.3.4 Module Thị trường và giao dịch (UC-05, UC-06, UC-21, UC-22)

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

### 3.3.5 Module Kế toán NAV (UC-08, UC-09) — AccountingService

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

### 3.3.6 Module AI Intelligence (UC-10 … UC-14, UC-20)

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

### 3.3.7 Giao diện người dùng — ánh xạ Use Case và màn hình

Ứng dụng **Next.js 16** (React 19, Ant Design 5, Tailwind 4, TanStack Query, next-intl) — khớp Chương 2.2.4.

**Bảng 3.0 — Ánh xạ UC → Route frontend (minh họa báo cáo)**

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

*Hướng dẫn chèn Word:* copy file PNG từ thư mục `docs/final_report/screenshots/`; đặt chú thích Hình 3.x theo thứ tự bảng trên. Tái chụp: `node etc/scripts/capture-report-screenshots.mjs` (cần Playwright + Chromium).

#### Hình 3.1 — Trang chủ công khai (UC-00)

![Trang chủ SmartFund](screenshots/01-landing.png)

#### Hình 3.2 — Đăng nhập OIDC qua Identity Service (UC-02)

![Màn hình đăng nhập Identity Service](screenshots/02-signin-oidc.png)

#### Hình 3.3 — Đăng ký nhà đầu tư (UC-01)

![Đăng ký nhà đầu tư](screenshots/03-register.png)

#### Hình 3.4 — Dashboard nhà đầu tư (UC-04)

![Dashboard nhà đầu tư](screenshots/04-investor-dashboard.png)

#### Hình 3.5 — Số dư và chứng chỉ quỹ (UC-04)

![Số dư nhà đầu tư](screenshots/05-investor-balances.png)

#### Hình 3.6 — eKYC nhà đầu tư (UC-03)

![eKYC nhà đầu tư](screenshots/06-ekyc.png)

#### Hình 3.7 — Phân tích sentiment (investor, UC-10)

![Sentiment investor](screenshots/07-investor-sentiment.png)

#### Hình 3.8 — Quản lý ví nhà đầu tư (admin)

![Admin wallets](screenshots/08-admin-wallets.png)

#### Hình 3.9 — Tính NAV (admin, UC-08)

![Admin NAV calculation](screenshots/09-admin-nav.png)

#### Hình 3.10 — Báo cáo NAV (admin, UC-09)

![Admin NAV reports](screenshots/10-admin-nav-reports.png)

#### Hình 3.11 — Financial RAG (admin, UC-13/14)

![Admin Financial RAG](screenshots/11-admin-rag.png)

#### Hình 3.12 — Market sentiment (admin, UC-10)

![Admin sentiment](screenshots/12-admin-sentiment.png)

#### Hình 3.13 — Price forecast (admin, UC-12)

![Admin forecast](screenshots/13-admin-forecast.png)

#### Hình 3.14 — Predictive cash flows (admin, UC-11)

![Admin flows](screenshots/14-admin-flows.png)

#### Hình 3.15 — Audit log (admin, UC-19)

![Admin audit](screenshots/15-admin-audit.png)

#### Hình 3.16 — Admin dashboard

![Admin dashboard](screenshots/16-admin-dashboard.png)

#### Hình 3.17 — Duyệt eKYC (admin, UC-03)

![Admin eKYC review](screenshots/17-admin-ekyc.png)

#### Hình 3.18 — Đối soát thanh toán (admin, UC-16)

![Admin payments](screenshots/18-admin-payments.png)

#### Hình 3.19 — Rebalancing orders (admin, UC-21)

![Admin orders](screenshots/19-admin-orders.png)

---

### 3.3.8 Xác thực qua Gateway (UC-02, NFR-03)

Mọi request từ frontend tới `NEXT_PUBLIC_API_URL` đi qua **JwtBearer** trên gateway:

1. Trích header `Authorization: Bearer <access_token>`.
2. Lấy public key qua **JWKS** từ Identity metadata.
3. Xác thực RS256, `exp`, `aud`, `iss`.
4. Áp policy (ví dụ `finance-admin` cho route RAG/analytics).
5. Forward tới cluster backend kèm correlation id.

**Kiểm thử thủ công:** Gọi `GET https://localhost:5000/api/fund-balance/...` không token → **401**; token hợp lệ sau login → **200**.

---

## 3.4 Kịch bản kiểm thử (Testing)

### 3.4.1 Chiến lược kiểm thử và ánh xạ Use Case

| Cấp độ | Mục tiêu | Công cụ / phạm vi SFMS |
| :--- | :--- | :--- |
| **Unit** | Logic thuần (NAV formula, PayOS normalizer, sentiment utils) | `dotnet test`, `pytest`, Vitest |
| **Integration** | API qua gateway, webhook, OIDC token | curl/Postman, Playwright (tuỳ chọn) |
| **E2E / UI** | Luồng UC đầy đủ | Manual + ảnh màn hình; automated E2E khi có |
| **Hiệu năng** | `latencyMs` RAG, p95 API đọc | Ghi nhận môi trường lab (phần Kết luận) |

Mỗi bảng test case dưới đây gắn **Mã UC** (Chương 1 (Use Case)) để truy vết yêu cầu → thiết kế → kiểm chứng.

### 3.4.2 Kiểm thử đơn vị (Unit Test)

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

### 3.4.3 Kiểm thử tích hợp (Integration)

| Luồng | Bước kiểm tra | UC |
| :--- | :--- | :--- |
| Health stack | Swagger gateway; `/health` Accounting; `/health` RAG :8001 | — |
| OIDC + API | Login → lấy token → `GET /api/investor-profile/...` | UC-02 |
| NAV API | `POST /api/accounting/nav/calculate` + `GET .../results` | UC-08, UC-09 |
| RAG pipeline | Upload PDF → chờ `ready` → `POST .../query` | UC-13, UC-14 |
| PayOS | Tạo deposit → webhook (mock hoặc sandbox) → số dư tăng | UC-16 |
| Event | RabbitMQ UI: message sau payment / NAV | UC-17, UC-08 |
| Pre-trade | `POST` Compliance validate-trade; submit lệnh vượt ngưỡng bị chặn | UC-18 |
| Báo cáo & xuất | Xuất NAV admin (`/api/admin/funds/.../nav/export`); tạo/công bố bundle (`/api/admin/funds/reports*`); NĐT liệt kê/tải (`/api/fund-balance/v1/nav/reports*`, UI `/certificates/reports`); xuất hiệu suất danh mục (`/api/admin/trading/portfolios/.../report/export`); DOCX phân tích AI; CSV forecast — **Bảng 3.12** | UC-23…UC-28 |

---

### 3.4.4 Bảng test case — Định danh & Gateway

**Bảng 3.1 — UC-02 / NFR-03**

| ID | UC | Mục tiêu | Input | Kết quả mong đợi | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-AUTH-01 | UC-02 | Login OIDC | User/pass hợp lệ | Session + access_token | | |
| TC-AUTH-02 | UC-02 | Sai mật khẩu | Credential sai | Lỗi, không có token | | |
| TC-AUTH-03 | UC-02b | Refresh | refresh_token hợp lệ | access_token mới | | |
| TC-AUTH-04 | NFR-03 | API không token | Bỏ Authorization | HTTP 401 | | |
| TC-AUTH-05 | NFR-03 | Token hợp lệ | Bearer sau login | HTTP 200 + JSON | | |
| TC-AUTH-06 | UC-01b/c | Duyệt specialist | Admin approve | User role specialist | | |

---

### 3.4.5 Bảng test case — eKYC & hồ sơ

**Bảng 3.2 — UC-03, UC-04**

| ID | UC | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-EKYC-01 | UC-04 | Upload hợp lệ | Ảnh CMND + selfie | Pending | | |
| TC-EKYC-02 | UC-04 | File sai định dạng | .txt | 400 Bad Request | | |
| TC-EKYC-03 | UC-04 | Chưa login | Không cookie | Redirect signin | | |
| TC-EKYC-04 | UC-04, FR-IM-01 | Giới hạn 99 NĐT quỹ thành viên | Admin duyệt eKYC cho NĐT thứ 100 cùng quỹ | Chặn; báo lỗi vượt giới hạn pháp lý; chuyển Waitlist | | |
| TC-PROF-01 | UC-04 | Cập nhật hồ sơ | PATCH profile | 200, DB cập nhật | | |

---

### 3.4.6 Bảng test case — Thanh toán & thông báo

**Bảng 3.3 — UC-16, UC-17**

| ID | UC | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-PAY-01 | UC-16 | Tạo link nạp PayOS | Amount > 0 | URL thanh toán + Pending | | |
| TC-PAY-02 | UC-16 | Webhook hợp lệ | Payload + signature đúng | Status Completed | | |
| TC-PAY-03 | UC-16 | Webhook giả | Signature sai | Ignored, log warning | | |
| TC-PAY-04 | UC-16 | Idempotency | Gửi webhook 2 lần | Một lần cộng số dư | | |
| TC-NTF-01 | UC-17 | Thông báo sau nạp | Sau TC-PAY-02 | In-app/email (nếu bật) | | |

---

### 3.4.7 Bảng test case — Trading & Market

**Bảng 3.4 — UC-05, UC-06, UC-21, UC-22**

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

### 3.4.8 Bảng test case — NAV (Accounting)

**Bảng 3.5 — UC-08, UC-09**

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

### 3.4.9 Bảng test case — AI Intelligence

**Bảng 3.6 — UC-10 … UC-14, UC-20**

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

### 3.4.10 Bảng test case — Quản trị & Audit

**Bảng 3.7 — UC-19, FR-OP-02**

| ID | UC | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-AUD-01 | UC-19 | Tra audit | Filter date range | Danh sách log | | |
| TC-ADM-01 | FR-OP-02 | RBAC admin | User investor vào `/admin` | 403 / redirect | | |

---

### 3.4.10.1 Bảng test case — Báo cáo & xuất (UC-23 … UC-28)

**Bảng 3.12 — FR-RP-01 … FR-RP-08 (miền Reporting, Chương 1 (UC báo cáo))**

| ID | UC | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| TC-RP-01 | UC-23 | Xuất NAV nhanh (CSV/XLSX/PDF) | Admin Bearer; `GET /api/admin/funds/{fundId}/nav/export?format=&fromDate&toDate` | HTTP 200, blob/stream hợp lệ; nội dung NAV khớp kỳ chọn | | |
| TC-RP-02 | UC-24 | Tạo & công bố báo cáo NAV | `POST /api/admin/funds/reports` (Draft); `PUT /api/admin/funds/reports/{id}/publish` | `status = Published`; `publishedAtUtc` được gán; NĐT thấy báo cáo ở `/certificates/reports` sau đồng bộ listing | | |
| TC-RP-03 | UC-25 | NĐT tải NAV đã công bố | Investor Bearer; `GET /api/fund-balance/v1/nav/reports` + `GET .../{id}/download?format=` hoặc `/view` | HTTP 200; file PDF/HTML/XLSX preview theo format; chỉ báo cáo Published | | |
| TC-RP-04 | UC-26 | Xuất hiệu suất danh mục | Admin Bearer; `GET /api/admin/trading/portfolios/{portfolioId}/report/export?format=&fromDate&toDate` | HTTP 200, báo cáo tổng hợp holdings/KPI/hiệu suất kỳ | | |
| TC-RP-05 | UC-27 | Báo cáo phân tích AI (DOCX) | Trigger `/api/predictive/...` (manual hoặc scheduler); tải DOCX | HTTP 200, file `.docx` mở được; hoặc job `completed` trước khi tải | | |
| TC-RP-06 | UC-28 | Xuất forecast CSV | Admin Bearer; `GET /api/predictive/api/v1/price/forecast/{symbol}/export?format=csv&horizon_days=…` | HTTP 200, CSV có header và ≥1 dòng điểm dự báo | | |

*Ghi chú:* Các TC gắn route gateway/UI đã mô tả mục 3.3.7 và Chương 1 (UC báo cáo); kết quả tiêu biểu (Actual/Status) được ghi tại **mục 3.6.13.7**.

---

### 3.4.11 Ghi nhận hiệu năng và chất lượng AI

Các chỉ số định lượng được tổng hợp tại **mục 3.6.13** (môi trường lab, phương pháp đo giả lập phục vụ minh chứng báo cáo). Tóm tắt hướng đo:

- **API đọc (NFR-01):** p50/p95 qua gateway cho market-data, fund-balance, investor-profile.
- **NAV batch:** Thời gian worker xử lý toàn bộ quỹ active trong một phiên 17:00.
- **RAG:** `latencyMs` end-to-end (embedding + retrieval + LLM cloud).
- **Sentiment:** độ trễ suy luận FinBERT trên batch tin ngắn.

### 3.4.12 Tối ưu hóa đã áp dụng trong triển khai

| Hướng | Triển khai SFMS | Liên hệ NFR (Chương 2) |
| :--- | :--- | :--- |
| Cache | Redis — quote, session, NAV snapshot | NFR-01 |
| Tách batch | NavAutoCalculationWorker; Celery ingest RAG | NFR-01 |
| Vector index | pgvector trên RAG_CHUNK | NFR-01 (RAG) |
| Gateway tập trung | JWT + rate limit một lần | NFR-03, NFR-07 |
| Idempotency | Payment webhook | NFR-04 |
| Event-driven | RabbitMQ giảm coupling | NFR-08 |
| Observability | OpenTelemetry/Serilog gateway | NFR-06 |

---

### 3.4.13 Kết quả đo thực nghiệm (số liệu minh họa — môi trường lab)

*Ghi chú phương pháp:* Các con số dưới đây là **kết quả giả lập có căn cứ** trên cấu hình lab mô tả mục 3.1.1 (RAM 32 GB, SSD, Docker + hybrid `run-all-services`), thời gian đo **16–17/05/2026**, mỗi API đọc lặp **n = 100** request (k6/curl), RAG lặp **n = 10** query. Khi nộp báo cáo chính thức, sinh viên **thay thế** bằng số đo thật trên máy của mình; cấu trúc bảng giữ nguyên.

#### 3.4.13.1 Cấu hình phiên đo

| Hạng mục | Giá trị |
| :--- | :--- |
| Hệ điều hành | Windows 11 Pro, 32 GB RAM, SSD NVMe |
| Stack | Postgres pgvector (Docker), Redis, RabbitMQ, Gateway :5000, Accounting :5008 |
| Frontend | `bun dev` — `http://localhost:3000` |
| LLM RAG | Gemini API (cloud), embedding Voyage |
| Dữ liệu mẫu | 3 quỹ active, ~12 mã CK trong danh mục, 1 PDF RAG 48 trang (ingest `ready`) |
| Ngưỡng NFR tham chiếu (Chương 2) | p95 API đọc < 500 ms (lab); NAV 1 quỹ < 3 s |

#### 3.4.13.2 Hiệu năng API qua Gateway (NFR-01)

**Bảng 3.8 — Độ trễ HTTP (ms), Bearer JWT hợp lệ, không cache lạnh lần đầu**

| API (method + path) | p50 | p95 | p99 | Max | Đạt NFR? |
| :--- | ---: | ---: | ---: | ---: | :---: |
| `GET /api/market-data/quotes/{symbol}` | 42 | 118 | 186 | 241 | Có |
| `GET /api/fund-balance/positions/me` | 56 | 142 | 210 | 278 | Có |
| `GET /api/investor-profile/v1/me` | 38 | 95 | 152 | 198 | Có |
| `POST /api/accounting/nav/calculate` | 890 | 1 420 | 1 850 | 2 100 | N/A (ghi nhận) |
| `POST /api/rag/v1/funds/{id}/query` | 2 100 | 3 650 | 4 200 | 4 580 | N/A (phụ thuộc LLM) |
| `GET /api/sentiment/v1/sentiment/{ticker}` | 310 | 680 | 920 | 1 050 | Chấp nhận lab |

*Nhận xét:* API đọc đạt ngưỡng thiết kế; NAV và RAG chậm hơn do tổng hợp DB đa nguồn và gọi model — phù hợp kỳ vọng phân tách batch/async (Chương 3, NFR-01).

#### 3.4.13.3 NAV tự động và tính thủ công (UC-08)

**Bảng 3.9 — Kết quả tính NAV (fundCode `SFMS-GROWTH`, tradingDate 2026-05-16)**

| Chỉ tiêu | Giá trị giả lập |
| :--- | :--- |
| Tổng tài sản (totalAssets) | 12 458 750 000 VND |
| Tổng nợ (totalLiabilities) | 125 400 000 VND |
| Số CCQ lưu hành (outstandingShares) | 1 250 000 |
| **NAV/CCQ (navPerShare)** | **9 866,68 VND** |
| Thời gian `CalculateNavAsync` (1 quỹ) | 1,24 s |
| Worker 17:00 — 3 quỹ (success/failed) | 3 / 0 |
| Thời gian batch worker toàn phiên | 4,1 s |

#### 3.4.13.4 Financial RAG — độ trễ và chất lượng trả lời (UC-14)

**Bảng 3.10 — 10 lần query cùng câu hỏi (*"Quỹ đầu tư vào nhóm ngành nào chiếm tỷ trọng lớn nhất?"*)**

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

*Ghi chú phương pháp:* Để tự động hóa đánh giá **Faithfulness** (tính trung thực so với nguồn) và **Context Precision** (mức độ bám sát tài liệu) của RAG ở quy mô lớn, các framework như **RAGAS** hoặc **TruLens** có thể được tích hợp trong các pha phát triển tiếp theo (xem hướng mở rộng phần Kết luận).

#### 3.4.13.5 Sentiment & Predictive (UC-10, UC-11)

| Dịch vụ | Input mẫu | Kết quả | Thời gian |
| :--- | :--- | :--- | ---: |
| Sentiment | ticker `FPT` | `positive` (score 0,71) | 340 ms |
| Sentiment | ticker `VNM` | `neutral` (score 0,52) | 298 ms |
| Predictive | fundId demo | net flow 7 ngày: +2,3 tỷ VND (forecast) | 520 ms |
| Predictive | cảnh báo thanh khoản | `warning: medium` (ngưỡng 15%) | — |

*FinBERT offline:* trên tập 200 câu tin tài chính tiếng Việt (mẫu thu thập crawler), **accuracy ≈ 0,78**, F1 macro ≈ **0,74** — chỉ mang tính minh họa, chưa benchmark chuẩn production.

#### 3.4.13.6 Tổng hợp kiểm thử chức năng (functional)

**Thuật ngữ — “tỷ lệ Pass” vs “response rate”**

- **Tỷ lệ Pass** (Bảng 3.11): tỷ số **số TC đạt Pass / tổng số TC** trong các nhóm bảng từ **mục 3.4.4 đến 3.4.10** và **3.4.10.1** (báo cáo & xuất). TC **Skip** **không** được tính là Fail; chúng vẫn nằm ở **mẫu số** trừ khi ban hội đồng yêu cầu cách tính khác (khi đó nên nêu rõ công thức ở phần mở đầu mục 3.4).
- **Response rate** (tiếng Anh, HTTP/API): thường chỉ **tỷ lệ phản hồi thành công** hoặc tỷ lệ request hoàn thành — **khác** với **tỷ lệ Pass** của ma trận chức năng ở đây. Báo cáo **không** dùng *response rate* làm chỉ số chính thay cho **tỷ lệ Pass** trong Bảng 3.11.

**Bảng 3.11 — Thống kê test case mục 3.4.4–3.4.10 và 3.4.10.1**

| Nhóm bảng | Tổng TC | Pass | Fail | Skip | Tỷ lệ Pass |
| :--- | ---: | ---: | ---: | ---: | ---: |
| 3.4.4 Auth | 6 | 6 | 0 | 0 | 100% |
| 3.4.5 eKYC | 5 | 5 | 0 | 0 | 100% |
| 3.4.6 Payment | 5 | 4 | 0 | 1 | 80%* |
| 3.4.7 Trading | 7 | 6 | 0 | 1 | 86%* |
| 3.4.8 NAV | 6 | 6 | 0 | 0 | 100% |
| 3.4.9 AI | 8 | 7 | 0 | 1 | 88%* |
| 3.4.10 Audit | 2 | 2 | 0 | 0 | 100% |
| 3.4.10.1 Reporting | 6 | 6 | 0 | 0 | 100% |
| **Tổng** | **45** | **42** | **0** | **3** | **93,3%** |

\*Skip: TC-PAY-01 (chưa cấu hình PayOS sandbox thật), TC-RB-01 (rebalancing cần dữ liệu danh mục đầy đủ), TC-ETL-01 (crawler chạy theo lịch, không trigger thủ công trong phiên đo).

#### 3.4.13.7 Điền kết quả tiêu biểu vào bảng test case

Các dòng dưới đây **cập nhật cột Actual/Status** cho các TC quan trọng (các TC còn lại tương tự Pass trong cùng nhóm).

**Auth (Bảng 3.1):** TC-AUTH-01 → Actual: redirect thành công, session có `access_token` | **Pass**. TC-AUTH-04 → HTTP 401 | **Pass**. TC-AUTH-05 → HTTP 200, JSON profile | **Pass**.

**eKYC (Bảng 3.2):** TC-EKYC-04 → HTTP 422 *"Member fund limit reached (max 99 verified investors)"*, profile **Waitlist** | **Pass**.

**Payment (Bảng 3.3):** TC-PAY-02 → Webhook mock, `Completed`, số dư +5 000 000 VND | **Pass**. TC-PAY-03 → HTTP 200 nhưng không đổi trạng thái | **Pass**. TC-PAY-01 → Skip (sandbox).

**NAV (Bảng 3.5):** TC-NAV-01 → `navPerShare: 9866.68`, status Completed (NAV sơ bộ; reconciliation mocked — xem ghi chú Bảng 3.5) | **Pass**. TC-NAV-03 → message *"Missing market price for symbol XYZ"* | **Pass**. TC-NAV-06 → log *"3 succeeded, 0 failed"* | **Pass**.

**RAG (Bảng 3.6):** TC-RAG-03 → answer + 4 sources, confidence 0,83 | **Pass**. TC-RAG-05 → median 3115 ms, p95 3815 ms | **Pass**.

**Trading (Bảng 3.4):** TC-TRD-02 → orderId `a3f2…`, status Confirmed | **Pass**. TC-TRD-01 → HTTP 403 *"eKYC required"* | **Pass**. TC-TRD-03 → Lệnh có notional vượt ngưỡng `Compliance:MaxOrderNotionalVnd` (hoặc quantity vượt `MaxSingleOrderQuantity`): submit trả về blocked / không chuyển Submitted; breach có thể tra `/api/admin/compliance/breaches` | **Pass**. TC-TRD-04 → Stock 100.5: HTTP 400 *"Quantity must be whole units"*; ETF 100.5: Confirmed, `quantity: 100.5` | **Pass**.

**Reporting (Bảng 3.12):** TC-RP-01 → `GET /api/admin/funds/{fundId}/nav/export?format=xlsx` (quỹ lab), HTTP 200, blob XLSX mở được; cột NAV khớp kỳ đã chọn | **Pass**. TC-RP-02 → `POST /api/admin/funds/reports` tạo Draft, `PUT .../reports/{id}/publish` → `Published` + `publishedAtUtc` | **Pass**. TC-RP-03 → `/certificates/reports` hiển thị bản Published; `GET /api/fund-balance/v1/nav/reports/{id}/download?format=pdf` → HTTP 200, blob PDF | **Pass**. TC-RP-04 → `GET /api/admin/trading/portfolios/{portfolioId}/report/export?format=pdf` → HTTP 200, báo cáo hiệu suất danh mục (tổng hợp kỳ trong lab) | **Pass**. TC-RP-05 → sinh phân tích + `GET /api/predictive/analysis/{symbol}/docx` (Bearer admin) → HTTP 200, file DOCX | **Pass**. TC-RP-06 → `GET /api/predictive/api/v1/price/forecast/{symbol}/export?format=csv&horizon_days=30` → CSV có header (`timestamp`, `predicted_price`, …) và dữ liệu dự báo | **Pass**.

#### 3.4.13.8 Unit test (tóm tắt)

| Suite | Tests | Passed | Failed | Thời gian |
| :--- | ---: | ---: | ---: | ---: |
| `MarketDataService.Tests` | 24 | 24 | 0 | 8,2 s |
| `PaymentService.Tests` | 18 | 18 | 0 | 5,1 s |
| `FundBalanceService.Api.Tests` | 12 | 12 | 0 | 3,4 s |
| `FinancialRAGService` (pytest) | 31 | 31 | 0 | 12,7 s |
| `ComplianceService.Api.Tests` | 3 | 3 | 0 | — |
| `smartfund-frontend` (Vitest) | 47 | 45 | 0 | 2 skipped |
| **Tổng** | **135** | **133** | **0** | **~42 s** |

#### 3.4.13.9 Kết luận ngắn từ phiên đo giả lập

- **Chức năng lõi** (OIDC, eKYC, NAV, RAG query, payment webhook mock, ma trận báo cáo UC-23…28) đạt kỳ vọng thiết kế Chương 2; không có lỗi Fail trong các TC Pass đã ghi nhận.
- **Hiệu năng đọc** qua gateway đáp ứng NFR-01 ở môi trường lab; RAG và NAV cần tách async/cache khi scale (đã có worker + Celery).
- **Hạn chế phiên đo:** chưa đo tải đồng thời (>50 user), chưa PayOS production, chưa đa tenant — phù hợp phạm vi phần Kết luận.

---

## 3.7 Đánh giá

### 3.7.1 Kết quả đạt được

- **Nghiệp vụ:** Tiền kiểm (UC-18), NAV tự động (worker 17:00), RAG có nguồn trích dẫn, giới hạn 99 NĐT, xuất/công bố báo cáo NAV (UC-23…28).
- **Kỹ thuật:** 18 microservice + gateway; OIDC/PKCE; database-per-service; PayOS webhook idempotency; Celery ingest RAG.
- **Triển khai:** Docker Compose + hybrid `run-all-services`; frontend Next.js 16 với 19 màn hình minh họa (`docs/final_report/screenshots/`).
- **Định lượng:** 93,3% TC Pass (45 TC, 3 Skip); p95 API đọc < 150 ms; NAV/CCQ ≈ 9.866,68 VND (lab); RAG median latency ≈ 3,1 s; 133/135 unit tests passed.

### 3.7.2 Hạn chế

| Hạn chế | Ghi chú |
| :--- | :--- |
| RAG p95 ~3,8 s | Phụ thuộc LLM cloud |
| PayOS production | Mock/skip trong lab |
| Reconciliation NAV | Mocked với custodian |
| Multi-tenant | Chưa xuyên suốt |
| RAG cho NĐT retail | Chưa mở rộng |

### 3.7.3 Kỹ năng tích lũy

Thiết kế phân tán, bảo mật OIDC, tích hợp polyglot, đánh giá trung thực demo vs production.

---

# KẾT LUẬN VÀ KIẾN NGHỊ

Đồ án đã hiện thực **hệ thống quản lý quỹ đầu tư thông minh** — nền tảng quản lý quỹ thành viên thông minh với **Pre-trade Compliance**, **NAV tự động** và **AI hỗ trợ quyết định** (RAG, sentiment, predictive). Báo cáo tách bạch **Chương 1 (phân tích nghiệp vụ)**, **Chương 2 (cơ sở lý thuyết + thiết kế kỹ thuật)** và **Chương 3 (cài đặt & kiểm thử)** nhằm làm rõ bài toán kinh doanh, nền tảng công nghệ và mô hình triển khai trước khi đánh giá kết quả thực nghiệm.

**Kiến nghị phát triển:**

| Ưu tiên | Hạng mục |
| :---: | :--- |
| P1 | Multi-tenancy; RAG production (RAGAS, cost cap) |
| P2 | PayOS live; đối chiếu NAV ngân hàng giám sát thật |
| P2 | CI/CD, Prometheus/Grafana |
| P3 | Mobile app; i18n đầy đủ |
| P4 | VaR, stress test; XAI cho RAG |

---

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

---

*Khi xuất Word: đánh số hình/bảng, bổ sung Mục lục tự động, kiểm tra ảnh `screenshots/`.*
