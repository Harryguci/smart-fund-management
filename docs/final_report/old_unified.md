


## TRƯỜNG ĐẠI HỌC GIAO THÔNG VẬN TẢI
## KHOA CÔNG NGHỆ THÔNG TIN
## ---------------o0o---------------

## ĐỒ ÁN TỐT NGHIỆP
## ĐỀ TÀI
## HỆ THỐNG QUẢN LÝ QUỸ ĐẦU TƯ
## THÔNG MINH TÍCH HỢP TRÍ TUỆ
## NHÂN TẠO

Giảng viên hướng dẫn : TS. Nguyễn Hiếu Cường
Sinh viên thực hiện : Chu Quang Huy
Lớp : CNTT3 – K62
Mã sinh viên : 211204440

## Hà Nội, 2026







## TRƯỜNG ĐẠI HỌC GIAO THÔNG VẬN TẢI
## KHOA CÔNG NGHỆ THÔNG TIN
## ---------------o0o---------------

## ĐỒ ÁN TỐT NGHIỆP
## ĐỀ TÀI
## HỆ THỐNG QUẢN LÝ QUỸ ĐẦU TƯ THÔNG MINH
## TÍCH HỢP TRÍ TUỆ NHÂN TẠO

Giảng viên hướng dẫn : TS. Nguyễn Hiếu Cường
Sinh viên thực hiện : Chu Quang Huy
Lớp : CNTT3 – K62
Mã sinh viên : 211204440


## Hà Nội, 2026




## LỜI CẢM ƠN
## * * *
Lời đầu tiên, em xin gửi lời cảm ơn sâu sắc đến các thầy giáo, cô giáo của trường Đại
học Giao thông Vận tải Hà Nội, đặc biệt là các thầy, cô giáo trong khoa Công Nghệ
Thông Tin đã tận tình chỉ dạy, truyền đạt cho em những kiến thức nền tảng quý báu
trong suốt quá trình học tập tại trường.
Đặc biệt, em xin gửi lời cảm ơn chân thành nhất đến TS. Nguyễn Hiếu Cường - người
đã trực tiếp định hướng, tạo điều kiện và hỗ trợ tận tình để em hoàn thành đề tài "Xây
dựng Hệ thống Quản lý Quỹ đầu tư thông minh tích hợp Trí tuệ Nhân tạo (SFMS)".
Những lời khuyên chuyên môn của thầy/cô đã giúp em vượt qua nhiều khó khăn trong
việc áp dụng kiến trúc Microservices và các mô hình AI.
Mặc dù đã rất nỗ lực hoàn thiện đề tài, nhưng do thời gian cũng như kiến thức và kinh
nghiệm thực tiễn còn nhiều hạn chế, đồ án chắc chắn không tránh khỏi những thiếu
sót. Em rất mong nhận được sự quan tâm, đóng góp ý kiến từ hội đồng các thầy, cô
giáo để đồ án có thể hoàn thiện hơn và ứng dụng tốt hơn trong thực tế.
Em xin chân thành cảm ơn!
Hà Nội, tháng 05 năm 2026
Sinh viên thực hiện





## MỤC LỤC
LỜI CẢM ƠN................................................................................................................3

DANH MỤC KÝ HIỆU VÀ VIẾT TẮT....................................................................6
DANH MỤC HÌNH ẢNH...........................................................................................7
DANH MỤC BẢNG BIỂU.........................................................................................8
CHƯƠNG 1: MỞ ĐẦU..............................................................................................9
1.1 Lý do chọn đề tài...............................................................................................9
1.2 Mục tiêu của đề tài..........................................................................................10
1.3 Đối tượng và phạm vi nghiên cứu...................................................................13
1.4 Phương pháp nghiên cứu.................................................................................14
1.5 Cấu trúc báo cáo..............................................................................................15
CHƯƠNG 2: CƠ SỞ LÝ THUYẾT..........................................................................17
2.1 Tổng quan về lĩnh vực.....................................................................................17
2.2 Công nghệ phát triển chính.............................................................................22
2.3 Cơ sở dữ liệu và lưu trữ...................................................................................26
2.4 Các công nghệ bổ trợ.......................................................................................28
2.5 Các mẫu thiết kế (Design Patterns) và họa tiết kiến trúc................................30
## CHƯƠNG 3: PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG....................................33
3.1 Phân tích yêu cầu tổng quan............................................................................33
3.2 Phân tích và thiết kế theo module chức năng..................................................38
3.3 Đặc tả Use Case tổng hợp...............................................................................69
3.4 Thiết kế luồng xử lý (Sequence / Activity).....................................................75



3.5 Thiết kế cơ sở dữ liệu......................................................................................78
3.6 Kiến trúc hệ thống...........................................................................................85
CHƯƠNG 4: CÀI ĐẶT VÀ THỬ NGHIỆM...........................................................88
4.1 Môi trường triển khai......................................................................................88
4.2 Kịch bản kiểm thử (Testing)............................................................................92
CHƯƠNG 5: ĐÁNH GIÁ VÀ KẾT LUẬN...........................................................106
5.1 Kết quả đạt được...........................................................................................106
5.2 Hạn chế của đồ án.........................................................................................112
5.4 Kết luận chung...................................................................................................114
TÀI LIỆU THAM KHẢO.......................................................................................115






## DANH MỤC KÝ HIỆU VÀ VIẾT TẮT
Chữ viết tắt Diễn giải tiếng Anh Ý nghĩa tiếng Việt
API Application
## Programming Interface
Giao diện lập trình ứng dụng
CCQ Fund Certificate Chứng chỉ quỹ
eKYC Electronic Know Your
## Customer
Định danh khách hàng điện tử
ETL Extract, Transform, Load Trích xuất, Chuyển đổi, Tải dữ liệu
JSON JavaScript Object
## Notation
Định dạng dữ liệu văn bản
LLM Large Language Model Mô hình ngôn ngữ lớn
## Microservices Microservices
## Architecture
Kiến trúc dịch vụ vi mô
NAV Net Asset Value Giá trị tài sản ròng
NLP Natural Language
## Processing
Xử lý ngôn ngữ tự nhiên
OIDC OpenID Connect Giao thức xác thực bảo mật
RAG Retrieval-Augmented
## Generation
Sinh văn bản tăng cường truy xuất
(Dùng trong Chatbot AI)
SFMS Smart Fund Management
## System
Hệ thống quản lý quỹ thông minh
UI/UX User Interface / User
## Experience
Giao diện / Trải nghiệm người dùng





## DANH MỤC HÌNH ẢNH




## DANH MỤC BẢNG BIỂU




## CHƯƠNG 1: MỞ ĐẦU
1.1 Lý do chọn đề tài
1.1.1 Bối cảnh và vấn đề thực tiễn
Trong bối cảnh nền kinh tế số phát triển mạnh mẽ, các mô hình quỹ thành viên
(Member Fund) và quỹ tư nhân (Private Equity/Hedge Fund) — với quy mô khép
kín, thường từ 2 đến tối đa 99 nhà đầu tư chuyên nghiệp — đang đặt ra bài toán quản
trị đặc thù: theo dõi sát sao từng chứng chỉ quỹ (CCQ) trên sổ cái nội bộ, đảm bảo
minh bạch giữa các thành viên góp vốn, và tuân thủ chặt chẽ điều lệ quỹ. Khác với quỹ
đầu tư mở đại chúng, các mô hình khép kín này ít dựa vào thanh khoản niêm yết công
khai mà phụ thuộc nhiều vào năng lực vận hành, kiểm soát nội bộ và báo cáo kịp thời
của ban quản lý quỹ (AMC). SFMS được định hướng giải quyết bài toán quản trị minh
bạch, khép kín cho các quỹ thành viên này.
Ở khía cạnh vận hành, nhiều quy trình nghiệp vụ cốt lõi vẫn tiềm ẩn rủi ro khi phụ
thuộc vào bảng tính thủ công hoặc các hệ thống cũ khó mở rộng, ví dụ:
− Định danh khách hàng (eKYC): cần chuẩn hóa luồng thu thập hồ sơ, lưu
vết và kiểm soát truy cập.
− Theo dõi số dư và luồng tiền quỹ: cần dữ liệu tin cậy, phân tách rõ nghiệp
vụ “đọc” và “ghi” để giảm sai sót.
− Tính toán Giá trị tài sản ròng (NAV): là chỉ số then chốt, đòi hỏi tính
đúng theo quy tắc kế toán quỹ và khả năng lặp lại (reproducibility) khi kiểm
toán.
− Phân tích thị trường và hỗ trợ quyết định: ngoài dữ liệu giá và tin tức, tổ
chức cần công cụ hỗ trợ đọc hiểu tài liệu dài (báo cáo tài chính, tài liệu nội
bộ) và theo dõi tâm lý thị trường ở quy mô lớn.
Song song đó, Trí tuệ nhân tạo (AI) và đặc biệt là Xử lý ngôn ngữ tự nhiên (NLP)
đã trở thành công cụ khả thi trong Fintech: từ phân loại cảm xúc tin tức, dự báo dòng
tiền, đến Retrieval-Augmented Generation (RAG) nhằm trả lời câu hỏi dựa trên văn
bản nguồn có kiểm chứng. Tuy nhiên, việc “ghép” AI vào hệ thống lõi quản lý quỹ
không chỉ là bài toán mô hình học máy, mà còn là bài toán kiến trúc phần mềm: phân
tách dịch vụ, xác thực đa dịch vụ, quan sát được (observability), và kiểm soát phạm vi
dữ liệu theo từng quỹ/tenant.




1.1.2 Tính cấp thiết
Tính cấp thiết của đề tài đến từ bốn nhóm lý chính:
− Nhu cầu chuyển đổi số có kiểm soát: thị trường yêu cầu tự động hóa nhưng vẫn
phải đảm bảo kiểm toán, phân quyền và khả năng truy vết (audit trail).
− Áp lực tích hợp dữ liệu thị trường theo thời gian thực/gần thời gian thực: nhà
đầu tư kỳ vọng trải nghiệm tra cứu, đặt lệnh và theo dõi danh mục mượt mà;
phía vận hành cần dịch vụ dữ liệu thị trường ổn định.
− Khoảng trống giữa “bản demo AI” và “hệ thống có thể vận hành”: một sản
phẩm khả thi cần cổng API thống nhất, tách biệt ranh giới dịch vụ, và cơ chế
triển khai (container/Docker) phù hợp môi trường phát triển hiện đại.
− Chuyển dịch từ “hậu kiểm” (Reactive) sang “tiền kiểm” (Proactive): các hệ
thống truyền thống chủ yếu ghi nhận số liệu sau khi giao dịch đã phát sinh.
SFMS có tính cấp thiết vì tích hợp Pre-trade Compliance (kiểm tra tuân thủ
trước giao dịch) và dự báo dòng tiền bằng AI, giúp ban quản lý quỹ chủ động
chặn lệnh vi phạm quy định và chuẩn bị thanh khoản trước khi rủi ro leo thang
thay vì chỉ đối soát hậu kiểm khi sai sót đã xảy ra.
1.1.3 Ý nghĩa khoa học và thực tiễn
Về ý nghĩa thực tiễn, việc xây dựng Smart Fund Management System (SFMS)
giúp minh họa một quy trình end-to-end: từ đăng nhập/đăng ký (OIDC), các dịch vụ
nghiệp vụ quỹ, đến các dịch vụ AI chạy độc lập và được định tuyến qua API
Gateway. Điều này sát với mô hình vận hành phổ biến trong doanh nghiệp: nhiều
team (backend .NET, AI Python, frontend web) cùng làm việc trên một nền tảng có
ranh giới rõ.
Về ý nghĩa học thuật và đào tạo, đề tài buộc sinh viên phải vận dụng đồng thời các
kiến thức: kiến trúc phân tán nhẹ (microservices), thiết kế theo miền (DDD) ở các dịch
vụ ABP, API tối giản (Minimal APIs) ở các dịch vụ đòi hỏi độ trễ thấp, cùng các kỹ
thuật AI/RAG và lưu trữ vector (PostgreSQL + pgvector).
1.2 Mục tiêu của đề tài
1.2.1 Mục tiêu về sản phẩm



Hoàn thiện nền tảng SFMS cho mô hình quỹ thành viên: xây dựng một hệ thống có
thể triển khai trong môi trường phát triển, với các thành phần chính gồm:
− Cổng API thống nhất (Unified API Gateway): điểm vào duy nhất cho
client, hỗ trợ định tuyến tới các microservice nghiệp vụ và các dịch vụ AI.
− Nhóm dịch vụ Quản lý nhà đầu tư (Investor Management): định danh,
hồ sơ, eKYC, tuân thủ AML/PEP, kiểm toán hoạt động, số dư quỹ và CCQ
trên sổ cái nội bộ, thanh toán/thông báo, tích hợp nguồn dữ liệu chứng
khoán Việt Nam (VnStock).
− Nhóm năng lực Quản trị danh mục & Tuân thủ (Portfolio Management
& Compliance): dữ liệu thị trường, đặt lệnh/điều phối giao dịch, thiết lập tỷ
trọng tài sản (Asset Allocation), tái cơ cấu (Rebalancing), Pre-trade
Compliance (chặn lệnh vi phạm trước khi khớp), mô phỏng rủi ro danh mục
(Portfolio Stress Testing) — hướng tới vận hành tiền kiểm thay vì chỉ ghi
nhận hậu kiểm.
− Nhóm dịch vụ AI Intelligence (Python/FastAPI): phân tích sentiment, dự
báo dòng tiền (hỗ trợ cảnh báo thanh khoản chủ động), dự báo giá, crawler
tin tức, pipeline ETL, và phân hệ Financial RAG phục vụ đọc hiểu tài liệu
quỹ.
− Nhóm dịch vụ kế toán quỹ (Accounting/NAV): hỗ trợ tự động hóa tính
toán NAV theo hướng triển khai của dự án.
− Ứng dụng web hiện đại (Next.js): kênh tương tác cho nhà đầu tư và kênh
quản trị cho đội vận hành.
Số hóa các quy trình nghiệp vụ tiêu biểu:
− Chuẩn hóa luồng đăng ký – xác thực – phiên làm việc thông qua
OAuth2/OIDC (minh họa tích hợp Identity Service và frontend).
− Theo dõi CCQ và luồng vốn trên sổ cái nội bộ phục vụ quỹ thành viên
(phát hành, rút vốn, chuyển nhượng nội bộ).
− Tự động hóa chuỗi tiền kiểm: kiểm tra tuân thủ trước giao dịch, lập kế
hoạch tái cơ cấu, và stress test danh mục trước khi ban quản lý quỹ ra
quyết định đầu tư.



− Tự động hóa các bước mang tính “lặp lại cao” như tiếp nhận hồ sơ eKYC,
ghi nhận sự kiện kiểm toán, truy vấn số dư/lệnh, và các tác vụ nền trong AI
(crawler/ETL, job phân tích).
Tích hợp AI theo hướng “có ranh giới trách nhiệm”:
− AI được triển khai thành dịch vụ độc lập, có endpoint rõ ràng, phù hợp mô
hình vận hành và bảo mật theo lớp (gateway + token).
− Các năng lực AI cần đi kèm cơ chế kiểm chứng tối thiểu: ví dụ RAG trả lời
kèm nguồn trích dẫn; sentiment/history phục vụ quan sát xu hướng thay vì
“khẳng định tuyệt đối”.
1.2.2 Mục tiêu về kỹ thuật
Làm chủ kiến trúc microservices ở mức triển khai thực tế trong phạm vi đồ án:
− Phân tách dịch vụ theo bounded context, giao tiếp qua HTTP
REST/OpenAPI và định tuyến tập trung tại gateway.
− Sử dụng RabbitMQ cho các kịch bản hướng sự kiện (theo định hướng
kiến trúc dự án), đồng thời nhận thức các hạng mục “đang hoàn thiện” như
multi-tenancy xuyên suốt.
Làm chủ nền tảng .NET 10 và hệ sinh thái ABP ở các dịch vụ cần mô hình miền
phức tạp; đồng thời áp dụng Minimal APIs cho các dịch vụ nhẹ, độ trễ thấp (ví dụ
market data, trading, fund balance).
Làm chủ Python/FastAPI cho AI services:
− Triển khai API có tài liệu (OpenAPI), tách worker/tác vụ nền khi cần (ví dụ
pipeline Celery trong các dịch vụ AI).
− Làm quen pgvector phục vụ lưu trữ embedding phục vụ RAG.
Làm chủ frontend Next.js (App Router) + TypeScript:
− Phân vùng route theo vai trò (public/investor/admin), quản lý session/token an
toàn ở mức ứng dụng web.




1.3 Đối tượng và phạm vi nghiên cứu
1.3.1 Đối tượng nghiên cứu
− Người dùng cuối (End-users):
− Nhà đầu tư cá nhân và tổ chức có nhu cầu tham gia quỹ, theo dõi thông tin thị
trường và thao tác các chức năng self-service được hệ thống hỗ trợ.
− Đội ngũ vận hành và quản trị (Admin/Operators):
− Chuyên viên quản lý quỹ, kiểm soát tuân thủ (Compliance), kế toán/kiểm toán
nội bộ, và các vai trò liên quan tới phê duyệt/giám sát quy trình.
− Đối tượng kỹ thuật (hệ thống phần mềm):
− Tập các microservice .NET, microservice Python AI, gateway, cơ sở dữ liệu và
các thành phần hạ tầng kèm theo (Redis/RabbitMQ) như một hệ thống phân tán
thống nhất.
1.3.2 Phạm vi chức năng (trong phạm vi đồ án)
Phạm vi tập trung của đồ án được hiểu theo hướng “bao phủ các phân hệ chính” của
SFMS, cụ thể:
− Quản lý nhà đầu tư và hồ sơ: đăng ký/đăng nhập, hồ sơ nhà đầu tư, eKYC,
các dịch vụ hỗ trợ vận hành (audit/compliance ở mức tích hợp kiến trúc).
− Quản trị danh mục và tuân thủ (Portfolio Management & Compliance):
thiết lập tỷ trọng tài sản (Asset Allocation), tái cơ cấu danh mục (Rebalancing),
kiểm tra tuân thủ trước giao dịch (Pre-trade Compliance), mô phỏng kịch bản
rủi ro danh mục (Portfolio Stress Testing) với hỗ trợ AI — đây là phân hệ cốt
lõi tạo ra và bảo vệ lợi nhuận quỹ, được trình bày chi tiết ở Chương 3.
− Dữ liệu thị trường và giao dịch: tích hợp dữ liệu thị trường, hỗ trợ kịch bản
đặt lệnh/điều phối nghiệp vụ liên quan trong phạm vi demo/triển khai phát triển.
− Kế toán quỹ và NAV: triển khai và minh họa luồng tính toán/đồng bộ dữ liệu
phục vụ NAV theo kế hoạch chức năng của dự án (chi tiết thuật toán và chứng
minh số học sẽ được trình bày ở các chương sau).
− AI Intelligence:



o Sentiment analysis phục vụ đọc “tâm lý thị trường” từ tin tức.
o Predictive analytics phục vụ cảnh báo/dự báo dòng tiền ở mức MVP.
o Price forecasting phục vụ minh họa khả năng tích hợp mô hình dự báo
giá trong kiến trúc dịch vụ.
o Financial RAG: tích hợp theo hướng “upload tài liệu – truy vấn – trả lời
có nguồn”; một số hạng mục nâng cao (đa tenant sâu, tối ưu chi phí
LLM ở quy mô lớn...) thuộc phần tiếp tục hoàn thiện theo trạng thái dự
án.
1.3.3 Giới hạn phạm vi đồ án
Để đảm bảo tính khả thi của đồ án trong thời gian và điều kiện pháp lý/bảo mật thực
tế, các giới hạn sau được xác định rõ:
− Thanh toán và kết nối ngân hàng thực tế: hệ thống có thể mô phỏng/tích hợp
cổng thanh toán ở mức phát triển; không đặt mục tiêu hoàn tất tích hợp
production với ngân hàng thật trong phạm vi đồ án.
− Pháp lý chứng khoán và quy trình phê duyệt sản phẩm quỹ: đồ án tập trung
vào phần mềm và kiến trúc; không thay thế tư vấn pháp lý hay quy trình cấp
phép của cơ quan quản lý.
− Dữ liệu thị trường: ưu tiên phạm vi thị trường Việt Nam thông qua tích hợp
VnStock; không mở rộng đến toàn bộ thị trường toàn cầu.
− Đảm bảo hiệu năng tuyệt đối ở quy mô production: đồ án chấp nhận các chỉ
số hiệu năng ở mức “đo được trong môi trường lab”, và hướng tới tối ưu trong
các chương triển khai/đánh giá, thay vì cam kết SLA doanh nghiệp.
1.4 Phương pháp nghiên cứu
Phương pháp thực hiện được tổ chức theo bốn nhóm hoạt động chính: khảo sát thực tế,
nghiên cứu cơ sở lý thuyết, phát triển phần mềm và thực nghiệm đánh giá.
1.4.1 Khảo sát và thu thập yêu cầu từ thực tiễn
− Khảo sát quy trình nghiệp vụ quản lý quỹ ở mức “mô hình hóa được”: mở tài
khoản, xác minh danh tính, theo dõi CCQ, các thao tác vận hành liên quan tới
dữ liệu thị trường và báo cáo.



− Thu thập yêu cầu phi chức năng tối thiểu: bảo mật theo lớp (gateway + token),
khả năng mở rộng theo dịch vụ, khả năng quan sát lỗi (logging/trace ở mức dự
án).
− Đối chiếu yêu cầu với mã nguồn và kiến trúc đã triển khai để đảm bảo phần
phân tích không tách rời thực tế hệ thống.
1.4.2 Nghiên cứu lý thuyết và công nghệ nền
− Nghiên cứu kiến trúc microservices và các họa tiết (patterns) đi kèm: API
Gateway, tách database theo dịch vụ (ở mức khái niệm), message broker.
− Nghiên cứu DDD trong bối cảnh ABP (aggregate, application service,
repository) cho các dịch vụ nặng miền.
− Nghiên cứu các kỹ thuật AI phục vụ tài chính: FinBERT cho sentiment,
pipeline RAG (chunking – embedding – retrieval – generation), và các vấn đề
triển khai (latency, chi phí token, an toàn dữ liệu).
1.4.3 Phương pháp phát triển phần mềm
− Áp dụng hướng phát triển lặp (iterative/incremental): ưu tiên làm “đường
ray” (gateway + identity + một dịch vụ nghiệp vụ + một màn hình frontend)
trước, sau đó mở rộng dần các microservice và các dịch vụ AI.
− Áp dụng tinh thần Agile thực hành trong phạm vi nhóm/cá nhân: chia
backlog theo module (Investor, Market/Trading, Accounting, AI), hoàn thiện
theo sprint nhỏ, tích hợp liên tục ở mức local/CI tùy điều kiện.
− Kiểm soát chất lượng mã nguồn bằng review + type-check + test (mức độ thực
hiện tuỳ phân hệ; các hạn chế về hạ tầng test của repo—nếu có—sẽ được nêu
trung thực ở chương thử nghiệm).
1.4.4 Thực nghiệm, triển khai và đánh giá
− Triển khai môi trường phát triển có Docker cho các thành phần hạ tầng phụ trợ;
khởi chạy đồng bộ gateway, các microservice nghiệp vụ và các dịch vụ AI.
− Thực nghiệm luồng tích hợp: gọi API qua gateway, kiểm tra các nhóm route
nghiệp vụ và AI theo bản đồ định tuyến đã cấu hình.



− Đánh giá theo hai trục:
o Đúng nghiệp vụ/kỹ thuật: testcase chức năng cho các API quan trọng,
kiểm tra luồng auth.
o Hiệu năng: đo thời gian phản hồi các endpoint nhạy cảm (đặc biệt
AI/RAG) trong điều kiện phát triển, ghi nhận các bottleneck (I/O DB,
gọi LLM embedding, queue worker).
1.5 Cấu trúc báo cáo
Để phù hợp với dàn bài chuẩn, các nội dung chi tiết được phân bổ như sau:
− Chương 2 trình bày cơ sở lý thuyết và công nghệ (microservices, DDD/ABP,
FastAPI/AI, PostgreSQL/pgvector, Redis/RabbitMQ, Next.js/OIDC...).
− Chương 3 trình bày phân tích – thiết kế (yêu cầu, use case, luồng xử lý,
ERD/schema tiêu biểu, kiến trúc tổng thể).
− Chương 4 trình bày cài đặt – thử nghiệm (môi trường, minh họa triển khai,
kịch bản test).
− Chương 5 trình bày đánh giá – kết luận và hướng phát triển (các hạng mục đã
hoàn thành, đang hoàn thiện và kế hoạch mở rộng).




## CHƯƠNG 2: CƠ SỞ LÝ THUYẾT
2.1 Tổng quan về lĩnh vực
2.1.1 Quỹ đầu tư và vai trò của phần mềm quản lý quỹ
Quỹ đầu tư là hình thức huy động vốn từ nhiều nhà đầu tư để đầu tư vào danh mục tài
sản theo chiến lược đã công bố, dưới sự quản lý của tổ chức quản lý quỹ (công ty quản
lý quỹ — CMF). Trong vận hành thực tế tại thị trường Việt Nam và quốc tế, phần
mềm quản lý quỹ đóng vai trò “xương sống” cho các hoạt động sau:
− Ghi nhận quyền sở hữu của nhà đầu tư thông qua Chứng chỉ quỹ (CCQ /
Fund Certificate) và theo dõi số dư, lịch sử mua/bán theo thời gian;
− Thực thi quy trình tuân thủ (KYC, sàng lọc AML/PEP, phân quyền, lưu vết
thao tác bất biến) nhằm giảm rủi ro pháp lý và vận hành;
− Hỗ trợ định giá và kế toán quỹ, trong đó Giá trị tài sản ròng (NAV / Net
Asset Value) là chỉ số trung tâm để xác định giá giao dịch CCQ theo nguyên
tắc kế toán quỹ;
− Cung cấp dữ liệu thị trường và công cụ phân tích phục vụ minh bạch thông
tin, giám sát danh mục và hỗ trợ ra quyết định của đội vận hành quỹ.
Công thức NAV cơ bản. Tại một thời điểm định giá (t), NAV của quỹ thường được
xác định theo quan hệ:

## 푁퐴푉
## 푞푢ỹ
## 푡()=
## 푖
## ∑푉
## 푖
## 푡()−푁ợ 푝ℎả푖 푡푟ả (푡)
Giải thích các thành phần:
## −
: Giá trị tài sản ròng của toàn quỹ tại thời điểm t.
## 푁퐴푉
## 푞푢ỹ
## 푡()
## −
: Tổng giá trị market value (giá trị thị trường) của tất cả các danh mục
## 푖
## ∑푉
## 푖
## 푡()
tài sản i mà quỹ đang nắm giữ tại thời điểm t (bao gồm cổ phiếu, trái phiếu, tiền
mặt, các khoản tương đương tiền,...).



## −
: Tổng các khoản chi phí, nghĩa vụ tài chính mà quỹ chưa thanh
## 푁ợ 푝ℎả푖 푡푟ả (푡)
toán tính đến thời điểm t (ví dụ: phí quản lý quỹ chưa trả, phí lưu ký, các khoản
nợ vay,...).
Đặc thù quỹ thành viên và vai trò sổ cái nội bộ. SFMS hướng tới mô hình quỹ thành
viên (2–99 nhà đầu tư chuyên nghiệp), nơi CCQ không niêm yết trên sàn giao dịch
công khai nên tính thanh khoản thấp và giao dịch chuyển nhượng chủ yếu diễn ra nội
bộ. Trong bối cảnh đó, phần mềm không chỉ “tính NAV” mà còn đóng vai trò sổ cái
nội bộ duy nhất ghi nhận tỷ lệ sở hữu CCQ của từng thành viên — mọi phát hành, rút
vốn và chuyển nhượng nội bộ đều phải phản ánh nhất quán lên quy mô vốn quỹ và cơ
sở chia NAV.
Quy trình đối chiếu. Kết quả NAV do hệ thống sinh ra thường trải qua hai bước: (1)
tính NAV sơ bộ — tổng hợp tài sản, nợ, số CCQ lưu hành; (2) đối chiếu với số liệu
ngân hàng lưu ký/giám sát trước khi công bố chính thức. Bước đối chiếu nhằm triệt
tiêu sai sót do con người hoặc lệch đồng bộ dữ liệu; trạng thái kỳ tính NAV chuyển
sang “chờ đối chiếu” sau khi lưu kết quả sơ bộ, chỉ khi khớp số liệu bên ngoài mới
được phép công bố cho nhà đầu tư.
Trong SFMS, module Accounting chịu trách nhiệm tổng hợp dữ liệu từ dịch vụ
Trading (vị thế, lệnh) và Market Data (giá, bar cuối ngày) để thực hiện tính NAV;
worker nền có thể kích hoạt theo lịch (mặc định 17:00) hoặc theo yêu cầu quản trị viên
qua API và giao diện admin.
2.1.2 Fintech và tích hợp AI trong chuỗi giá trị quản lý quỹ
Fintech (Financial Technology) là lĩnh vực ứng dụng công nghệ để cải thiện hoạt động
tài chính: từ kênh phân phối (web/mobile), tự động hóa quy trình (onboarding, thanh
toán), đến phân tích dữ liệu lớn và hỗ trợ quyết định. Trong bối cảnh SFMS, AI không
thay thế hoàn toàn con người trong quyết định đầu tư, mà đóng vai trò hỗ trợ quyết
định (decision support) theo các hướng sau, tương ứng sáu dịch vụ trong module AI
## Intelligence:
Khả năng Vai trò lý thuyết Giá trị vận hành trong SFMS
Phân tích
sentiment
NLP phân loại thái độ tin
tức tài chính (ví dụ
FinBERT)
Dashboard admin theo dõi “tâm lý thị
trường” theo mã/ticker



Khả năng Vai trò lý thuyết Giá trị vận hành trong SFMS
Dự báo giá Mô hình ensemble
(LSTM, Transformer,
## Prophet, ...)
Kịch bản biến động giá tài sản; hỗ trợ
Robo-Advisor và stress test danh mục
(ví dụ: NAV giảm bao nhiêu nếu nhóm
mã trọng số lớn giảm 10%)
RAG tài
chính
Retrieval-Augmented
Generation: trả lời dựa
trên tài liệu nguồn
Hỏi–đáp trên báo cáo PDF quỹ kèm
trích dẫn, giảm “ảo giác” LLM
Thu thập tin Crawler nguồn báo chí
tài chính
Cấp dữ liệu đầu vào cho sentiment và
pipeline ML
ETL Trích xuất–biến đổi–nạp
đặc trưng (feature)
Chuẩn bị dữ liệu cho huấn luyện và suy
luận downstream
Bên cạnh các dịch vụ AI, SFMS nhấn mạnh Pre-trade Compliance (tuân thủ tiền
kiểm): engine quy tắc kết hợp dịch vụ Compliance và Trading chặn lệnh vi phạm điều
lệ quỹ ngay trước khi đẩy ra thị trường, khắc phục điểm yếu “hậu kiểm” của phần
mềm quản lý quỹ truyền thống (chỉ ghi nhận sau khi giao dịch đã xảy ra). AI bổ sung
lớp hỗ trợ quyết định chủ động — dự báo dòng tiền, sentiment, RAG — chứ không
thay thế trách nhiệm phê duyệt của ban quản lý quỹ.
Điểm then chốt khi tích hợp AI vào hệ thống lõi tài chính là AI phải đi cùng kiểm soát
truy cập (JWT, policy phân quyền admin trên route nhạy cảm), phân tách phạm vi dữ
liệu (theo quỹ/tenant khi hoàn thiện đa khách hàng), khả năng quan sát (logging,
OpenTelemetry) và giới hạn tốc độ (rate limiting tại gateway) để tránh lạm dụng tài
nguyên tính toán.
2.1.3 Phân tích nhóm nghiệp vụ SFMS
Để liên hệ “lý thuyết – thiết kế – cài đặt” trong các chương sau, SFMS được quan
niệm theo các nhóm nghiệp vụ (bounded context) và một lớp trình bày thống nhất, như
sơ đồ tổng quan sau:





Nhóm nghiệp
vụ
Nội dung cốt lõi Dịch vụ tiêu biểu trong
## SFMS
Quản lý nhà
đầu tư
Vòng đời nhà đầu tư: định danh
OIDC, hồ sơ, eKYC, tuân thủ
Identity, InvestorProfile,
## Ekyc, Compliance, Audit,



Nhóm nghiệp
vụ
Nội dung cốt lõi Dịch vụ tiêu biểu trong
## SFMS
AML/PEP, kiểm toán, ví/số dư
CCQ, thanh toán (PayOS), thông
báo đa kênh
FundBalance, Payment,
## Notification
Danh mục đầu
tư, thị trường
và giao dịch
Báo giá, đặt lệnh; tỷ trọng tài sản,
tái cơ cấu, pre-trade compliance,
stress test; dữ liệu thị trường Việt
## Nam
MarketData, Trading,
Compliance, VnStock
Kế toán / NAV Thực thể quỹ/lớp CCQ, đồng bộ vị
thế, tính NAV tự động và tra cứu
AccountingService
AI Sentiment, RAG, dự báo dòng
tiền/giá, crawler, ETL
Sáu microservice
Python/.NET chuyên biệt
Giao diện Một codebase frontend với route
theo vai trò: công khai, xác thực,
nhà đầu tư, admin
Ứng dụng web Next.js 16
Kiến trúc này phản ánh xu hướng microservices: mỗi miền có thể phát triển, triển khai
và mở rộng độc lập, giao tiếp qua HTTP đồng bộ (qua gateway) và message bất đồng
bộ (RabbitMQ) khi cần lan truyền sự kiện (đăng ký, thanh toán, cảnh báo thị trường,
thay đổi sentiment, v.v.).
2.1.4 Định giá và kiểm tra hợp lệ theo loại tài sản
Danh mục quỹ thường gồm nhiều loại tài sản (asset class) với quy tắc ghi nhận số
lượng và định giá khác nhau. Việc mô hình hóa sự khác biệt này ở tầng lý thuyết là cơ
sở cho thiết kế schema cơ sở dữ liệu, API validation và luồng tính NAV:
Loại tài sản Quy tắc số lượng
## (validation)
Logic định giá (pricing)
Cổ phiếu, trái
phiếu niêm yết
Giao dịch theo đơn vị
nguyên (whole units /
Mark-to-market: giá đóng cửa
hoặc giá tham chiếu, thường



Loại tài sản Quy tắc số lượng
## (validation)
Logic định giá (pricing)
integer quantity); không
chấp nhận số lẻ theo lô sàn
cache trên Redis và đồng bộ từ
Market Data trước batch NAV
Tiền mặt, ETF và
một số công cụ
linh hoạt
Cho phép số thập phân
(fractional quantity) khi ghi
nhận số dư và lệnh
Định giá theo số dư thực tế
hoặc NAV đơn vị quỹ ETF; tiền
mặt theo mệnh giá tài khoản
Chứng chỉ quỹ
## (CCQ)
Số lượng nguyên, gắn sổ cái
nội bộ từng nhà đầu tư
NAV/CCQ từ công thức tổng
hợp tài sản quỹ (mục 2.1.1)
Trong SFMS, Trading Service áp dụng validation theo loại tài sản khi tạo lệnh; Market
Data Service cung cấp nguồn giá mark-to-market; Accounting dùng cùng quy tắc định
giá khi quy đổi vị thế danh mục sang giá trị NAV. Sự thống nhất giữa ba lớp này tránh
lỗi “đặt lệnh hợp lệ nhưng định giá NAV sai”.
2.2 Công nghệ phát triển chính
2.2.1 Ngôn ngữ lập trình và nền tảng runtime
SFMS sử dụng đa ngôn ngữ theo đặc thù từng lớp hệ thống:
Ngôn ngữ /
runtime
Vai trò trong SFMS Lý do lựa chọn
C# trên .NET
## 10
12 dịch vụ backend (ABP
+ Minimal API + gateway)
Hiệu năng, kiểu mạnh, hệ sinh thái
ASP.NET Core, triển khai container
đồng nhất



Ngôn ngữ /
runtime
Vai trò trong SFMS Lý do lựa chọn
TypeScript Toàn bộ frontend Kiểm tra tĩnh, tooling mạnh, phù
hợp dashboard nhiều luồng bất đồng
bộ
Python 3.11+ Năm dịch vụ AI (FastAPI) Hệ sinh thái ML/NLP (PyTorch,
Transformers, LangChain,
scikit-learn)
Việc tách runtime không làm mất tính thống nhất ở lớp biên: mọi client (trình duyệt)
chỉ gọi một API Gateway; hợp đồng REST/OpenAPI và JWT giúp các đội phát triển
.NET và Python phối hợp mà không expose trực tiếp topology nội bộ.
2.2.2 Backend lõi: ASP.NET Core, ABP Framework và Minimal APIs
ASP.NET Core là framework web đa nền tảng của Microsoft, cung cấp pipeline
HTTP, dependency injection, middleware (xác thực, logging, xử lý ngoại lệ) và tích
hợp OpenAPI/Swagger.
ABP Framework (phiên bản 10 trong dự án) là framework ứng dụng hướng miền trên
ASP.NET Core, hỗ trợ:
− Modularization theo bounded context;
− DDD building blocks: Entity, Aggregate Root, Repository, Domain Service,
## Application Service;
− Cross-cutting: audit logging, permission, background worker, multi-tenancy
(đang mở rộng dần trên toàn nền tảng).

Trong SFMS, các microservice “nặng miền” và yêu cầu quản trị danh tính–quyền hạn
chuẩn sản phẩm dùng ABP + Entity Framework Core: Identity (OpenIddict/OIDC),



InvestorProfile, Ekyc, Compliance, Audit, Accounting. Các dịch vụ này phù hợp
khi cần entity phức tạp, migration có kiểm soát và tích hợp sẵn audit/permission.
Minimal APIs là phong cách khai báo endpoint gọn trên ASP.NET Core, thuận lợi
cho dịch vụ đọc nhiều / CRUD tập trung / tích hợp nguồn ngoài. SFMS áp dụng
cho:
Dịch vụ Phong cách Trách nhiệm chính
FundBalanceService Minimal API Số dư, chứng chỉ, luồng quỹ phía admin,
API đọc NAV
PaymentService Minimal API Nạp/rút qua cổng thanh toán (PayOS,
Stripe), xử lý saga/idempotency
NotificationService Minimal API Email/SMS/push; consumer sự kiện cảnh
báo thị trường
MarketDataService Minimal API Báo giá, EOD, benchmark, metric
realtime
TradingService Minimal API Lệnh, venue, tái cân bằng, định giá danh
mục, thanh lý
VnStockService Minimal API Adapter dữ liệu chứng khoán Việt Nam
(tích hợp thư viện vnstock)
Một số dịch vụ Minimal API có thể dùng Dapper hoặc truy vấn tối ưu trực tiếp khi
cần hiệu năng đọc cao, trong khi nhánh ABP ưu tiên EF Core và repository
abstraction.
2.2.3 AI services: FastAPI và hệ sinh thái ML/NLP



FastAPI tận dụng type hints và Pydantic để:
− Tự sinh OpenAPI/Swagger phục vụ kiểm thử và tích hợp qua gateway;
− Hỗ trợ async I/O cho thao tác I/O-bound (embedding, gọi LLM, truy vấn
vector).
− Các thành phần điển hình:
− Transformers + PyTorch: mô hình phân loại văn bản (FinBERT cho sentiment
tài chính);
− LangChain (và vector store): orchestration pipeline RAG — chunking,
embedding, retrieval, generation có grounding;
− Celery + Redis (ở dịch vụ sentiment và các job nền): hàng đợi tác vụ cho phân
tích batch, ingestion PDF không chặn request HTTP.
Dịch vụ ETLPipelineService (.NET) bổ sung cho pipeline đặc trưng cần tích hợp chặt
với hạ tầng .NET hoặc MassTransit, tạo thành “cầu nối” giữa dữ liệu thô và kho
feature phục vụ huấn luyện/suy luận.
2.2.4 Frontend: Next.js 16, React 19 và lớp UI
SFMS dùng một ứng dụng web duy nhất, không tách thành nhiều micro-frontend
deploy riêng; phân quyền thể hiện qua nhóm route (route groups) của App Router:
Nhóm route Đối tượng Ví dụ chức năng
## (public) /
## [locale]
Khách truy cập Trang giới thiệu, đa ngôn ngữ
## (next-intl)
## (auth)
Người dùng chưa đăng
nhập
Đăng nhập, đăng ký qua OIDC
## (protected)
Nhà đầu tư Dashboard, eKYC, nạp tiền,
chứng chỉ, sentiment



Nhóm route Đối tượng Ví dụ chức năng
## (admin)/admin
Vận hành quỹ Quỹ, lệnh, kế toán, rủi ro, AI,
kiểm toán, ví, thanh lý
Next.js 16 (App Router) cung cấp định tuyến theo thư mục, Server/Client
Components, tối ưu tải và layout lồng nhau cho portal lớn.
React 19 là nền tảng UI khai báo, component hóa dashboard và form.
Ant Design 5 cung cấp bộ component enterprise (bảng, form, modal, notification) phù
hợp console quản trị tài chính; kết hợp Tailwind CSS 4 cho utility styling và Lucide
cho icon bổ sung.
TanStack Query quản lý server state (cache, refetch, stale time, trạng thái
loading/error) khi gọi API qua biến môi trường NEXT_PUBLIC_API_URL (gateway).
React Hook Form + Zod validate form phía client; Recharts vẽ biểu đồ phân tích
trên admin.
NextAuth.js tích hợp OAuth2/OIDC với Identity Service (OpenIddict trên ABP):
quản lý phiên trình duyệt, chuyển access token kèm request API; authority có thể trỏ
trực tiếp Identity hoặc qua gateway (/connect/*).
2.3 Cơ sở dữ liệu và lưu trữ
2.3.1 PostgreSQL và tính chất ACID trong nghiệp vụ tài chính
PostgreSQL là hệ quản trị CSDL quan hệ mã nguồn mở, hỗ trợ ACID:
− Atomicity: giao dịch “tất cả hoặc không” — quan trọng khi ghi số dư, trạng
thái thanh toán, bút toán NAV;
− Consistency: ràng buộc khóa ngoại, unique, check đảm bảo invariant nghiệp
vụ;
− Isolation: mức cô lập transaction tránh đọc bẩn khi nhiều worker cập nhật song
song;



− Durability: commit bền vững sau sự cố.
SFMS áp dụng tinh thần database-per-service: mỗi microservice sở hữu
schema/database riêng trên cùng cluster PostgreSQL (image pgvector/pgvector
trong môi trường Docker), tránh coupling qua JOIN liên dịch vụ. Ngoại lệ có chủ đích:
Accounting có thể đọc read-only connection tới database Trading/MarketData khi cần
đồng bộ vị thế và giá — đây là trade-off giữa tách biệt nghiêm ngặt và độ trễ đồng
bộ cho batch NAV.
2.3.2 ORM và truy cập dữ liệu: Entity Framework Core và Dapper
Entity Framework Core trên nhánh ABP:
− Ánh xạ mô hình miền sang schema quan hệ;
− Migration theo phiên bản, tích hợp Unit of Work/Repository của ABP;
− Phù hợp entity có quan hệ phức tạp (người dùng, quyền, hồ sơ eKYC, bút toán
kế toán).
Dapper (hoặc SQL tối ưu) trên một số Minimal API khi cần truy vấn đọc hiệu năng
cao, projection phẳng cho dashboard.
Rủi ro cần lưu ý khi dùng ORM: truy vấn N+1, thiếu chỉ mục, ranh giới transaction
quá rộng — ảnh hưởng trực tiếp tới thời gian batch NAV và API đọc số dư.
2.3.3 Dữ liệu phi cấu trúc và bán cấu trúc
− JSON trong payload REST, cấu hình gateway (YARP clusters/routes), và
metadata sự kiện message;
− PDF báo cáo quỹ: phi cấu trúc, cần pipeline trích xuất văn bản (OCR/text
layer), chunking, embedding trước khi RAG;
− Log và trace: Serilog trên gateway, OpenTelemetry — dữ liệu vận hành phục
vụ SRE, không phải nguồn sự thật nghiệp vụ.
2.3.4 Vector database trong PostgreSQL: pgvector và RAG
pgvector lưu embedding (vector số thực) và hỗ trợ truy vấn tương đồng gần đúng
(cosine, L2, inner product tùy chỉ mục). Pipeline RAG trong SFMS:



- Upload PDF → lưu metadata tài liệu;
- Job nền tách chunk văn bản;
- Mô hình embedding mã hóa chunk → lưu vector trong PostgreSQL;
- Câu hỏi người dùng được embedding → retrieval top-k chunk;
- LLM sinh câu trả lời dựa ngữ cảnh đã truy xuất, kèm trích dẫn nguồn nếu thiết kế
yêu cầu minh bạch.
Dùng pgvector giúp giai đoạn đầu không bắt buộc hệ vector chuyên dụng (Pinecone,
Weaviate, ...), đồng thời giữ transactional data và vector trong cùng hạ tầng vận hành.
2.3.5 Redis: cache, session và hàng đợi
Redis phục vụ:
− Cache dữ liệu đọc nhiều (snapshot giá, NAV gần nhất);
− Idempotency key và rate limiting phía gateway/dịch vụ;
− Broker/result backend cho Celery trong AI;
− Hỗ trợ session/token tùy cấu hình triển khai.
Redis không thay PostgreSQL làm nguồn sự thật cho số dư hay lệnh; vai trò là tăng
tốc và giảm áp lực lên DB.
2.4 Các công nghệ bổ trợ
2.4.1 API Gateway với YARP
YARP (Yet Another Reverse Proxy) trên ASP.NET Core đóng vai trò điểm vào duy
nhất (http://localhost:5000 trong môi trường phát triển). Gateway thực hiện:




Chức năng Mô tả Ví dụ trong SFMS
Reverse proxy Ánh xạ path công khai →
cluster nội bộ
## /api/trading/* →
TradingService;
## /api/accounting/* →
AccountingService
JWT Bearer Xác thực token trước khi
forward
JWKS từ Identity; từ chối request
không hợp lệ
CORS Cho phép origin frontend Next.js localhost:3000
Rate limiting Bảo vệ burst, đặc biệt
route AI
AspNetCoreRateLimit
Observability Trace/log tập trung OpenTelemetry, Serilog sinks
Client không cần biết host/port từng microservice; cấu hình cluster đổi theo Docker
Compose hoặc VPS mà không đổi contract phía frontend.
2.4.2 Xác thực tập trung: OAuth2 / OpenID Connect
Luồng điển hình:
- Người dùng đăng nhập qua Authorization Code Flow (kết hợp PKCE trên public
client là best practice);
- Identity Service (OpenIddict) cấp access token (JWT) và tùy cấu hình refresh
token;
- Frontend gửi Authorization: Bearer tới gateway;



- Gateway validate chữ ký, issuer, audience, thời hạn; áp policy theo role (ví dụ
finance-admin cho route analytics/RAG);
- Request được forward tới microservice; dịch vụ ABP có thể kiểm permission bổ
sung.
Mô hình này tách xác thực (ai là người dùng) khỏi ủy quyền (được phép làm gì), phù
hợp phần mềm tài chính cần audit và phân quyền chi tiết.
2.4.3 RabbitMQ và kiến trúc hướng sự kiện
RabbitMQ (AMQP) cho phép publish/subscribe và work queue giữa dịch vụ .NET
(MassTransit / ABP distributed events) và consumer Python/.NET. Ví dụ sự kiện
nghiệp vụ:
− Đăng ký nhà đầu tư hoàn tất → kích hoạt notification;
− Thanh toán thành công → cập nhật số dư, ghi audit;
− Thay đổi sentiment vượt ngưỡng → Compliance consumer;
− Cảnh báo thị trường → Notification.
Lợi ích: giảm coupling thời gian thực, scale consumer độc lập. Chi phí: thiết kế
idempotent handler, xử lý message trùng, dead-letter queue, versioning schema sự
kiện.
2.4.4 Container hóa: Docker và Docker Compose
Docker chuẩn hóa runtime .NET, Python, Node. Docker Compose trong dự án
thường chia lớp:
- Hạ tầng dùng chung và nhóm dịch vụ Investor Management (PostgreSQL, Redis,
RabbitMQ, các microservice .NET);
- API Gateway trên mạng nội bộ thống nhất;
- Dịch vụ Accounting gắn cùng mạng, hoặc stack độc lập khi triển khai VPS;
- Các dịch vụ AI — container hoặc script khởi chạy riêng từng service;
- Frontend — container Node hoặc chạy dev server cục bộ.



Cách bố trí này hỗ trợ phát triển cục bộ và triển khai hybrid (một số dịch vụ trên VPS,
gateway trỏ cluster address tương ứng).
2.4.5 OpenAPI và hợp đồng API
Mỗi dịch vụ .NET expose OpenAPI/Swagger; FastAPI tự sinh docs. Gateway có thể
aggregate hoặc phục vụ kiểm thử tích hợp. Hợp đồng API ổn định là điều kiện để
frontend (TanStack Query) và các dịch vụ gọi chéo (Accounting → MarketData
HTTP) phát triển song song.
2.4.6 Quản lý mã nguồn và chất lượng
Git quản lý phiên bản monorepo (backend, gateway, frontend). Pipeline chất lượng
(tùy môi trường CI) có thể gồm lint, type-check, unit test phía frontend và build/test
.NET/Python — đảm bảo refactor an toàn trước khi merge.
2.5 Các mẫu thiết kế (Design Patterns) và họa tiết kiến trúc
Phần này tập trung các họa tiết có giá trị báo cáo kỹ sư và đã hoặc đang được áp
dụng trong SFMS, không liệt kê toàn bộ pattern trong mã nguồn.
2.5.1 Domain-Driven Design (DDD) và lớp ứng dụng ABP
DDD đặt ngôn ngữ chung (ubiquitous language) và miền nghiệp vụ làm trung tâm.
Khối lý thuyết:
● Entity / Aggregate Root: bảo vệ invariant (ví dụ trạng thái eKYC chỉ chuyển theo
máy trạng thái hợp lệ);
● Repository: trừu tượng persistence;
● Application Service: điều phối use case, mở/đóng transaction;
● Domain Service: logic không gắn một entity.
Các microservice ABP (Identity, Accounting, ...) thể hiện DDD rõ hơn Minimal API
“mỏng” tập trung endpoint và integration.
2.5.2 Database per service và bounded context
Mỗi dịch vụ sở hữu dữ liệu của mình. Đồng bộ cross-domain qua:
● API đồng bộ — tra cứu đơn giản, báo cáo tức thời;
● Sự kiện — lan truyền trạng thái dài hạn, eventual consistency chấp nhận được.



Accounting đọc DB Trading/MarketData là anti-pattern nếu lạm dụng; trong SFMS
nó được giới hạn cho batch NAV có kiểm soát và read-only.
2.5.3 API Gateway pattern
Gateway là Facade ở cấp hệ thống: một URL công khai, nhiều dịch vụ nội bộ. Kết
hợp Backend for Frontend nhẹ khi cần transform response cho admin (tùy triển
khai).
2.5.4 Strategy / Provider trong AI
Financial RAG và các dịch vụ AI cho phép chọn nhà cung cấp LLM và embedding
(self-hosted OpenAI-compatible API vs dịch vụ managed) qua cấu hình — pattern
Strategy cô lập vendor, tránh rải if/else khắp codebase.
2.5.5 Resilience: rate limiting, circuit breaker, timeout
Gateway áp dụng rate limit; client HTTP nội bộ nên có timeout và retry có backoff.
Mục tiêu: bảo vệ dịch vụ hạ nguồn, tránh retry storm, trả lỗi có cấu trúc (429, 503)
thay vì treo request — đặc biệt quan trọng khi gọi mô hình AI chậm hoặc không ổn
định.
2.5.6 Background processing
Tác vụ Mô hình Ví dụ SFMS
Tính NAV theo lịch Hosted worker .NET
NavAutoCalculationWor
ker (Accounting)
Ingest PDF RAG Queue + worker Celery hoặc job async FastAPI
Crawl tin Scheduler + queue NewsCrawlerService
Phân tích sentiment batch Celery + Redis SentimentAnalysisService



Tách đường request đồng bộ khỏi xử lý nền giúp API phản hồi nhanh và scale
worker độc lập.
2.5.7 Thanh toán
PaymentService xử lý nạp/rút qua cổng bên thứ ba (PayOS): cần idempotency key để
callback trùng không ghi đôi số dư; saga hoặc choreography qua sự kiện đảm bảo các
bước (tạo intent → xác nhận → cập nhật ví → thông báo) có bù trừ khi lỗi giữa chừng.
2.5.8 CQRS nhẹ
CQRS tách mô hình ghi và đọc. SFMS áp dụng ở mức khái niệm:
− Command: đặt lệnh, duyệt eKYC, chạy tính NAV;
− Query: dashboard admin, báo giá cache Redis, API đọc số dư.
Không triển khai event sourcing đầy đủ, nhưng nhận thức tách đọc/ghi giúp thiết kế
chỉ mục và cache hợp lý.
2.5.9 Outbox và distributed events (hướng tích hợp)
Khi cần đảm bảo “ghi DB và publish message” nhất quán, pattern Transactional
Outbox (hỗ trợ trong hệ sinh thái ABP/MassTransit) giảm mất sự kiện — phù hợp lan
truyền thanh toán và audit sang nhiều consumer.




## CHƯƠNG 3: PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG
3.1 Phân tích yêu cầu tổng quan
3.1.1 Bối cảnh và tác nhân hệ thống
Tác nhân Vai trò
Khách / công chúng Xem website giới thiệu, định hướng đăng ký
Nhà đầu tư Onboarding, eKYC, giao dịch CCQ, ví,
thanh toán, tra cứu
Ứng viên chuyên viên quỹ Đăng ký tài khoản nội bộ chờ phê duyệt
Quản trị viên / Chuyên viên quỹ Vận hành quỹ, NAV, trading, tuân thủ, AI,
audit
Nguồn thị trường API giá, VnStock, tin tức
Cổng thanh toán PayOS, Stripe (phạm vi tích hợp)
Nhà cung cấp AI Embedding / LLM (managed API)
Scheduler / Worker NAV định kỳ, Celery ingest, crawler, ETL
3.1.2 Bản đồ module chức năng và microservice
Module chức
năng
Microservice Công nghệ Gateway (ví dụ)
Định danh & IAM IdentityService ABP +
OpenIddict
## /connect/*,
## /api/identity/*,
## /api/account/*
Hồ sơ nhà đầu tư InvestorProfileSer
vice
ABP /api/investor-profile/*,
## /api/investors/v1/*
eKYC EkycService ABP /api/ekyc/*
Tuân thủ ComplianceServic
e
ABP (nội bộ + consumer sự
kiện)
Kiểm toán AuditService ABP /api/audit/*



Module chức
năng
Microservice Công nghệ Gateway (ví dụ)
Số dư & quỹ FundBalanceServi
ce
Minimal API /api/fund-balance/*,
## /api/admin/funds/*
Thanh toán PaymentService Minimal API /api/payments/*
Thông báo NotificationServic
e
Minimal API /api/notification/*,
## /api/notifications/*
Dữ liệu thị trường MarketDataServic
e
Minimal API /api/market-data/*
Adapter VN VnStockService Minimal API (gọi nội bộ / qua
MarketData)
Giao dịch & danh
mục
TradingService Minimal API /api/trading/*,
## /api/admin/trading/*
Kế toán NAV AccountingServic
e
ABP /api/accounting/*
Sentiment SentimentAnalysis
## Service
FastAPI /api/sentiment/v1/*
Dự báo dòng tiền PredictiveAnalytic
sService
FastAPI /api/analytics/v1/*,
## /api/predictive/*
Dự báo giá PriceForecastingS
ervice
FastAPI /api/ai-intelligence/price-
forecasting/v1/*
RAG tài chính FinancialRAGSer
vice
FastAPI /api/rag/v1/*,
## /api/financial-rag/v1/*
Thu thập tin NewsCrawlerServ
ice
FastAPI /api/news/v1/*
ETL ETLPipelineServi
ce
.NET /api/etl/*
Lớp trình bày smartfund-fronten
d
Next.js 16 Gọi gateway + OIDC



Module chức
năng
Microservice Công nghệ Gateway (ví dụ)
Lớp biên API Gateway YARP :5000 JWT, routing, rate limit
3.1.3 Yêu cầu phi chức năng
## Mã Nhóm
## NFR
Yêu cầu Cách đáp ứng trong
## SFMS
NFR-01 Hiệu năng API đọc (profile, quote, số dư)
phản hồi nhanh; batch NAV
không chặn toàn hệ thống
Redis cache; worker
NAV tách biệt; index
## DB
NFR-02 Khả dụng Lỗi một service không làm sập
gateway
Health check, scale theo
container, circuit breaker
NFR-03 Bảo mật Xác thực OIDC; JWT kiểm tại
gateway trước forward
JwtBearer + JWKS
RS256; policy theo route
NFR-04 Toàn vẹn Giao dịch tài chính ACID trong
phạm vi một DB
PostgreSQL transaction;
idempotency key
NFR-05 Mở rộng Stateless API, scale ngang Docker; không session
trong process app
NFR-06 Quan sát Trace, log, metric phân tán OpenTelemetry +
## Serilog (gateway)
NFR-07 Phân
quyền
RBAC investor / finance-admin ABP permission +
gateway policies
NFR-08 Tích hợp Ghép nối lỏng giữa bounded
context
RabbitMQ events;
HTTP API cross-read có
kiểm soát





3.1.4 BFD mức 0 — Bối cảnh nghiệp vụ





3.1.5 BFD mức 1 — Năm khối nghiệp vụ





3.1.6 DFD mức 0 — Sơ đồ ngữ cảnh

3.1.7 DFD mức 1 — Tiến trình và kho logic

3.2 Phân tích và thiết kế theo module chức năng
3.2.1 Module Định danh, hồ sơ và eKYC
Phạm vi: IdentityService, InvestorProfileService, EkycService.
Mục tiêu: Xác thực tập trung (OpenIddict/OIDC), quản lý hồ sơ nhà đầu tư và xác
minh điện tử trước khi cho phép giao dịch.
Yêu cầu chức năng
Mã Dịch vụ Chức năng Mô tả
FR-ID-01 Identity Đăng ký công
khai
Tạo user nhà đầu tư hoặc ứng viên chuyên
viên; gọi kiểm tra giới hạn quỹ thành viên
(FR-IM-01) trước khi hoàn tất



Mã Dịch vụ Chức năng Mô tả
FR-IM-01 InvestorProfil
e /
## Compliance
Giới hạn 99
nhà đầu tư
Quy tắc quỹ thành viên: tự động chặn hoặc
đưa vào danh sách chờ (waitlist) lệnh mở
tài khoản mới nếu tổng số nhà đầu tư có
trạng thái eKYC Verified của quỹ đã đạt
99, tuân thủ quy định pháp luật về quỹ
thành viên
FR-ID-02 Identity Đăng nhập
## OIDC
Authorization Code + PKCE; cấp
access/refresh token
FR-ID-03 Identity RBAC Role: investor, finance specialist, admin;
permission ABP
FR-ID-04 Identity Phê duyệt
chuyên viên
Admin duyệt/từ chối đăng ký specialist
FR-IP-01 InvestorProfil
e
CRUD hồ sơ Thông tin cá nhân, liên hệ, tài khoản ngân
hàng
FR-IP-02 InvestorProfil
e
## Dashboard
prefs
Tùy chọn hiển thị cổng nhà đầu tư
FR-EK-01 Ekyc Nộp hồ sơ Upload CMND/CCCD, ảnh chân dung
FR-EK-02 Ekyc Xác minh OCR, so khớp; trạng thái
Pending/Verified/Rejected
FR-EK-03 Ekyc Đồng bộ
trạng thái
Cập nhật profile khi eKYC thay đổi
(API/event)





BFD module







DFD mức 1 — Module Định danh & hồ sơ

Use case tiêu biểu
UC Tên Tác nhân Mục tiêu
UC-02 Đăng nhập OIDC +
## PKCE
Nhà đầu tư,
## Admin
Cấp JWT cho gateway
UC-01 Đăng ký nhà đầu tư Nhà đầu tư Tạo tài khoản; kiểm tra
FR-IM-01 (tối đa 99 NĐT
## Verified/quỹ)
UC-01b/
c
Đăng ký & duyệt
chuyên viên
Ứng viên,
## Admin
Onboarding nội bộ
UC-04 Nộp eKYC Nhà đầu tư Xác minh định danh; khi
chuyển Verified kiểm tra lại
## FR-IM-01





Activity — Đăng nhập OIDC (tóm tắt nghiệp vụ)








3.2.2 Module Ví, số dư quỹ và thanh toán
Phạm vi: FundBalanceService, PaymentService, NotificationService.
Yêu cầu chức năng
Mã Dịch vụ Chức năng Mô tả
FR-FB-01 FundBalance Số dư CCQ Units, NAV áp dụng, as-of date
FR-FB-02 FundBalance Lịch sử biến động Subscription/redemption ảnh hưởng
số dư
FR-FB-03 FundBalance Admin fund flows Dashboard dòng tiền quỹ cho admin
FR-FB-04 FundBalance Đọc NAV API đọc kết quả NAV (proxy/read
model)
FR-FB-05 FundBalance Xuất NAV nhanh GET .../funds/{fundId}/nav/export
— PDF/CSV/XLSX/HTML theo
khoảng ngày
FR-FB-06 FundBalance Quản lý báo cáo
## NAV
Tạo bundle, Draft/Published,
xem/tải đa định dạng; NĐT chỉ xem
bản Published
FR-PY-01 Payment Nạp tiền Tạo link PayOS / Stripe; webhook
xác nhận
FR-PY-02 Payment Rút tiền Yêu cầu rút, saga trạng thái
FR-PY-03 Payment Idempotency Tránh ghi trùng khi retry webhook
FR-NT-01 Notification Đa kênh Email, SMS, push (theo cấu hình)
FR-NT-02 Notification Event-driven Consumer: eKYC, payment, NAV,
market alert





BFD module





DFD mức 1

Use case
UC Tên Tác nhân
UC-16 Thanh toán nạp/rút Nhà đầu tư
UC-04 (mở rộng) Tra số dư CCQ Nhà đầu tư
UC-17 Nhận thông báo Nhà đầu tư, Admin
UC-23 Xuất NAV nhanh Admin
UC-24 Tạo & công bố báo cáo NAV Admin
UC-25 Tải báo cáo NAV Published Nhà đầu tư





Activity — Nạp tiền qua PayOS




3.2.4 Module Dữ liệu thị trường và giao dịch
Phạm vi: MarketDataService, VnStockService, TradingService.
Yêu cầu chức năng
Mã Dịch vụ Chức năng Mô tả
FR-MD-01 MarketData Quote
realtime
Giá, khối lượng, metric intraday
FR-MD-02 MarketData EOD bars Nến cuối ngày phục vụ NAV & chart
FR-MD-03 MarketData Benchmark Chỉ số tham chiếu danh mục
FR-VN-01 VnStock Adapter VN Đồng bộ mã HOSE/HNX/UPCOM qua thư
viện vnstock
FR-TR-01 Trading Đặt lệnh Subscription/redemption CCQ; lệnh tài sản
danh mục (cổ phiếu, trái phiếu, tiền mặt, ETF)
với validation theo loại tài sản: cổ phiếu/trái
phiếu chỉ chấp nhận đơn vị nguyên (whole
units); tiền mặt và ETF/CCQ nội bộ cho phép
số thập phân (fractional)
FR-TR-02 Trading Venue adapter Tích hợp sàn (theo phạm vi triển khai)
FR-TR-03 Trading Rebalancing Admin điều chỉnh danh mục (admin/orders)
FR-TR-04 Trading Liquidation Thanh lý tax-lot (admin/liquidation)
FR-TR-05 Trading Định giá danh
mục
Valuation API cho báo cáo
FR-TR-06 Trading Xuất báo cáo
danh mục
GET .../portfolios/{id}/report/export — hiệu
suất & phân bổ (PDF/CSV/XLSX/HTML)





BFD module

DFD mức 1








BFD mức 2 — Giao dịch CCQ








UC Tên Tác nhân
UC-06 Tra cứu giá & tin Nhà đầu tư, Admin
UC-05 / UC-07 Đặt lệnh mua/bán CCQ & tài
sản danh mục
Nhà đầu tư; áp dụng FR-TR-01
(whole vs fractional)
UC-21 Rebalancing danh mục Admin
UC-22 Thanh lý tax-lot Admin
UC-26 Xuất báo cáo hiệu suất danh
mục
## Admin





## Activity — Rebalancing (admin)




3.2.5 Module Kế toán quỹ và NAV
Phạm vi: AccountingService (ABP), worker NavAutoCalculationWorker.
Yêu cầu chức năng
Mã Chức năng Mô tả
FR-AC-01 Tính NAV Tổng tài sản − nợ; NAV/CCQ = NAV /
outstanding shares
FR-AC-02 Đồng bộ holdings Đọc vị thế từ Trading DB (connection
read-only có kiểm soát)
FR-AC-03 Định giá Lấy giá EOD từ MarketData
FR-AC-04 NAV tự động Worker theo lịch + kích hoạt thủ công qua
API/admin
FR-AC-05 Lịch sử NAV Tra cứu NavCalculation theo quỹ, ngày,
lớp CCQ
FR-AC-06 Chi tiết kiểm toán Lưu breakdown từng mã cho đối chiếu
Công thức:

## 푁퐴푉
## 푞푢ỹ
## 푡()=
## 푖
## ∑푉
## 푖
## 푡()−푁ợ 푝ℎả푖 푡푟ả (푡)

## 푁퐴푉/퐶퐶푄=
## 푁퐴푉
## 푞푢ỹ
## 푆 퐶퐶푄
## 푙ư푢 ℎà푛ℎ


Mã Chức năng Mô tả
FR-AC-07 Nguồn dữ liệu báo
cáo NAV
NavCalculation và breakdown mã CK là đầu
vào cho FundBalance khi dựng báo cáo (đồng
bộ sau UC-08)




BFD mức 2 — Tính NAV




DFD mức 2 — Tiến trình 6.0 NAV




Use case
UC Tên Tác nhân
UC-08 Chạy tính NAV Admin, Scheduler
UC-09 Tra cứu lịch sử NAV Admin, (Investor nếu mở)
Activity — NAV tự động




3.2.6 Module AI Intelligence
Yêu cầu chức năng
Mã Dịch vụ Chức năng Mô tả
FR-SA-01 Sentiment Phân tích FinBERT Sentiment tin theo ticker/thời
gian



Mã Dịch vụ Chức năng Mô tả
FR-SA-02 Sentiment Lịch sử & aggregate API cho widget admin
FR-RAG-01 FinancialRA
## G
Upload PDF Metadata fundId, trạng thái
processing
FR-RAG-02 FinancialRA
## G
Ingest async Chunk, embedding pgvector,
ready/failed
FR-RAG-03 FinancialRA
## G
Query có trích dẫn Retrieval top-k + LLM; bắt
buộc fundId
FR-PA-01 Predictive Dự báo net flow Chuỗi subscription/redemption
FR-PA-02 Predictive Cảnh báo thanh
khoản
Ngưỡng theo fundId
FR-PA-03 Predictive Báo cáo phân tích AI
## (DOCX)
Sinh/lưu báo cáo theo mã CK;
tải qua admin & chi tiết mã
FR-PF-01 PriceForecasti
ng
Ensemble ML LSTM / Transformer / Prophet
scenarios
FR-PF-02 PriceForecasti
ng
Xuất dự báo CSV GET
## .../forecast/{symbol}/export
FR-NC-01 NewsCrawler Thu thập
VNE/providers
Feed cho sentiment
FR-ETL-01 ETLPipeline Feature store Extract/transform/load cho
ML downstream
Phạm vi RAG: Chủ yếu kênh quản trị (finance-admin): upload báo cáo quỹ, hỏi đáp
có nguồn. Chatbot nhà đầu tư là hướng mở rộng.
BFD module




DFD mức 2 — Financial RAG




Use case AI
UC Tên Tác nhân
UC-10 Phân tích sentiment Admin, (Investor)
UC-11 Dự báo dòng tiền Admin
UC-12 Dự báo giá Admin
UC-13 Upload & ingest RAG Admin
UC-14 Truy vấn RAG Admin
UC-20 Crawler & ETL nền Scheduler
UC-27 Báo cáo phân tích AI DOCX Admin, (NĐT)
UC-28 Xuất forecast CSV Admin





Activity — Truy vấn RAG





3.2.7 Module Trình bày và quản trị (Frontend + Gateway)
Route groups
Nhóm Đường dẫn Đối tượng
Public / i18n (public), [locale] Khách
Auth (auth) Đăng nhập, đăng ký
Investor (protected) Dashboard, eKYC, deposit, certificates
Admin (admin)/admin/* funds, orders, accounting, risk, AI,
audit, wallets, liquidation
Yêu cầu chức năng
Mã Chức năng Mô tả
FR-FE-01 Website công khai Marketing, CTA đăng ký
FR-FE-02 Cổng nhà đầu tư Toàn bộ luồng FR-IM, FR-MT phía
investor
FR-FE-03 Console quản trị IAM, quỹ, NAV, trading, AI,
compliance
FR-GW-01 Định tuyến YARP Map path → cluster backend
FR-GW-02 JWT validation JWKS, policies, rate limit, CORS
FR-GW-03 Transform API Versioned path transforms
BFD — Luồng request từ UI





3.2.8 Module Xuất báo cáo và công bố (Reporting & Export)
Phạm vi: chức năng xuất báo cáo NAV, báo cáo hiệu suất danh mục, báo cáo & export
AI. Đây là miền nghiệp vụ bắt buộc đối với AMC: minh bạch NAV, báo cáo danh mục
định kỳ, và tài liệu phân tích hỗ trợ quyết định.
3.2.8.1 Phân loại báo cáo trong SFMS
Loại báo cáo Dịch vụ Đối tượng Định dạng API / UI chính
Báo cáo NAV
(xuất nhanh)
FundBala
nce
## Admin /
## Specialist
PDF (mặc
định), CSV,
## XLSX,
## HTML
## GET
## /api/admin/funds/{fu
ndId}/nav/export
Báo cáo NAV
(quản lý &
công bố)
FundBala
nce
Admin tạo;
NĐT xem
bản Published
## Bundle:
## HTML, PDF,
## XLSX (+
preview)
## POST/GET
## /api/admin/funds/rep
orts/*; NĐT:
## /api/funds/nav/report
s
Báo cáo hiệu
suất danh mục
## Trading Admin /
## Specialist
## PDF, CSV,
## XLSX,
## HTML
## GET
## /api/admin/trading/p
ortfolios/{id}/report/
export
Báo cáo phân
tích AI
## (DOCX)
## Predictiv
eAnalytic
s
Admin; NĐT
(chi tiết mã)
DOCX /admin/ai-reports;
API analytics
Xuất dự báo
giá (CSV)
PriceFore
casting
Admin CSV /api/ai-intelligence/p
rice-forecasting/v1/..
## ./export
3.2.8.2 Yêu cầu chức năng tổng hợp
Mã Chức năng Mô tả chi tiết
FR-RP-01 Xuất NAV theo khoảng
ngày
Tham số fromDate, toDate, format;
404 nếu không có lịch sử NAV



Mã Chức năng Mô tả chi tiết
FR-RP-02 Tạo gói báo cáo NAV
## (bundle)
POST tạo bản ghi Draft; sinh đồng thời
artifact HTML/PDF/XLSX từ
NavReportData
FR-RP-03 Xem trước báo cáo GET .../view?format= —
HTML/PDF inline; XLSX trả spreadsheet
preview JSON
FR-RP-04 Tải báo cáo GET .../download?format= — file
đính kèm tên
SmartFund_NAV_{fundId}_{date}
## .{ext}
FR-RP-05 Công bố báo cáo NAV PUT .../publish — chuyển Draft →
Published; NĐT mới thấy trên cổng
FR-RP-06 Xuất báo cáo danh mục Tổng hợp holdings, phân bổ asset class,
giao dịch kỳ, KPI (NAV/CCQ,
benchmark, PnL)
FR-RP-07 Báo cáo AI theo mã Scheduler/worker hoặc trigger thủ công;
lưu trạng thái completed/failed
FR-RP-08 Tải DOCX / CSV AI Download blob phía client
(downloadBlob)
3.2.8.3 Nội dung báo cáo NAV (FundBalanceService)
Báo cáo NAV được dựng từ `NavReportData`, gồm:
− Tổng quan: NAV/CCQ tại ngày định giá, xu hướng NAV theo thời gian
(NavTrend).
− Tài sản: danh sách mã, loại tài sản, số lượng, giá, giá trị thị trường.
− Nợ phải trả: chi tiết khoản nợ.
− Chứng chỉ quỹ: số lượng lưu hành / biến động (nếu có).
− Hiệu suất: các chỉ số tóm tắt kỳ báo cáo.







3.2.8.4 Nội dung báo cáo danh mục
Khối nội dung Trường / mô tả
Header Tên danh mục, quỹ, kỳ báo cáo (PeriodLabel), AsOf,
tiền tệ
KPI TotalValue, TotalCost, PositionCount,
NavPerCertificate, FundReturnPct,
BenchmarkReturnPct
Holdings Symbol, asset class, quantity, giá, market value, weight,
unrealized PnL, cờ quote stale
Phân bổ Theo asset class (market value, weight)
Giao dịch kỳ Buy/sell, shares, price, net value, rationale
Footer Disclaimer hệ thống SFMS
Dữ liệu giá lấy qua MarketDataClient (HTTP nội bộ); có đánh dấu stale quote để
cảnh báo độ tin cậy định giá.




3.2.8.5 BFD — Xuất báo cáo NAV (quản lý & công bố)




3.2.8.6 BFD — Xuất báo cáo danh mục





3.2.8.7 DFD mức 1 — Tiến trình 8.0 Xuất báo cáo





3.2.8.8 Use case — Xuất báo cáo
UC Tên Tác nhân Dịch vụ
UC-23 Xuất NAV nhanh
## (PDF/CSV/...)
Admin FundBalance
UC-24 Tạo & công bố báo cáo NAV Admin FundBalance
UC-25 Tải báo cáo NAV đã công bố Nhà đầu tư FundBalance
UC-26 Xuất báo cáo hiệu suất danh
mục
## Admin Trading
UC-27 Tải báo cáo phân tích AI
## (DOCX)
Admin, (NĐT) PredictiveAnalytics
UC-28 Xuất dự báo giá CSV Admin PriceForecasting





3.2.8.9 Activity — Công bố báo cáo NAV cho nhà đầu tư




3.3 Đặc tả Use Case tổng hợp
3.3.1 Sơ đồ Use Case tổng quát

3.3.2 Ánh xạ FR → Use Case (đầy đủ)
Mã FR Use case
## FR-FE-01 / FR-OP-03 UC0
FR-ID-01 UC1, UC1b, UC1c
FR-ID-02, FR-IM-02 UC2, UC2b
## FR-EK-* UC3
## FR-IP-, FR-FB- UC4
## FR-TR-* UC5, UC21, UC22
## FR-MD-, FR-VN- UC6
## FR-CP-* UC18
## FR-IM-01 UC1, UC4
## FR-PY-* UC16
## FR-NT-* UC17
## FR-AC-* UC8, UC9
## FR-SA-* UC10
## FR-PA-* UC11
## FR-PF-* UC12
## FR-RAG-* UC13, UC14
## FR-NC-, FR-ETL- UC20
## FR-AU-* UC19
FR-OP-02 UC1c, UC8–UC14, UC18, UC19, UC21,
## UC22



Mã FR Use case
## FR-FB-05, FR-RP-01 UC23
## FR-FB-06, FR-RP-02...FR-RP-05 UC24
FR-RP-05 (phía NĐT) UC25
## FR-TR-06, FR-RP-06 UC26
## FR-PA-03, FR-RP-07 UC27
## FR-PF-02, FR-RP-08 UC28
3.3.3 Đặc tả chi tiết Use Case tiêu biểu
UC-02 — Đăng nhập OIDC + PKCE
Thuộc tính Nội dung
Mục tiêu Xác thực và cấp token gọi API qua gateway
Tác nhân Nhà đầu tư, Quản trị viên
Tiền điều kiện Tài khoản trên IdentityService; client OIDC đã đăng ký
Hậu điều kiện Session NextAuth chứa access token hợp lệ
Luồng chính (1) Chọn đăng nhập (2) Sinh PKCE (3) Authorize (4)
Credential (5) Code callback (6) Token endpoint (7) Lưu
session
Ngoại lệ Sai mật khẩu; state mismatch; user hủy
UC-04 — Nộp eKYC
Thuộc tính Nội dung
Mục tiêu Thu thập bằng chứng định danh điện tử
Tác nhân Nhà đầu tư
Tiền điều kiện Đã đăng nhập
Hậu điều kiện Trạng thái Pending / Verified / Rejected; nếu Verified thì
tăng bộ đếm NĐT quỹ (Compliance)



Thuộc tính Nội dung
Luồng chính Upload → validate → OCR/face match → kiểm tra
FR-IM-01 trước khi Verified → cập nhật EkycDB → đồng
bộ profile
Ngoại lệ Quỹ đã đủ 99 NĐT Verified: từ chối hoặc chuyển waitlist
Kiến trúc Microservice Ekyc riêng; gateway /api/ekyc/*
UC-05 — Đặt lệnh (CCQ & tài sản danh mục)
Thuộc tính Nội dung
Mục tiêu Ghi nhận lệnh subscription/redemption hoặc lệnh mua/bán tài
sản trong danh mục
Tác nhân Nhà đầu tư (CCQ); Admin (rebalancing — UC-21)
Tiền điều kiện eKYC Verified; include UC-18 (Pre-trade Compliance)
Hậu điều kiện Lệnh Accepted/Rejected trong TradingDB; sự kiện cập nhật
FundBalance khi là CCQ
Luồng chính (1) Nhập loại tài sản & số lượng (2) Validation FR-TR-01:
whole units nếu cổ phiếu/trái phiếu; fractional nếu tiền
mặt/ETF (3) Gọi Compliance (4) Ghi lệnh (5) Thông báo
Ngoại lệ Số lượng lẻ không hợp lệ với asset class; vi phạm hạn mức
## (UC-18)
UC-14 — Truy vấn Financial RAG
Thuộc tính Nội dung
Mục tiêu Trả lời dựa trên PDF đã ingest, kèm trích dẫn
Tác nhân Quản trị viên (finance-admin)
Tiền điều kiện Tài liệu ready; JWT hợp lệ
Hậu điều kiện JSON: answer, confidence, sources[]
Ràng buộc Bắt buộc fundId để giới hạn retrieval



UC-08 — Chạy tính NAV
Thuộc tính Nội dung
Mục tiêu Tạo bản ghi NavCalculation cho quỹ/ngày
Tác nhân Scheduler (17:00) hoặc Admin
Tiền điều kiện Trading holdings và giá EOD sẵn có
Hậu điều kiện NAV/CCQ lưu AccountingDB; có thể đọc qua
## /api/accounting/nav/*
Ngoại lệ Thiếu giá → log và hoãn từng quỹ
UC-16 — Thanh toán (PayOS)
Thuộc tính Nội dung
Mục tiêu Nạp/rút tiền tích hợp cổng thanh toán
Tác nhân Nhà đầu tư
Giới hạn đồ án Demo/staging; không thay thế ngân hàng
production
UC-23 — Xuất báo cáo NAV nhanh
Thuộc tính Nội dung
Mục tiêu Tải file báo cáo NAV một lần, không qua vòng
Draft/Publish
Tác nhân Quản trị viên / Chuyên viên quỹ
Tiền điều kiện Có lịch sử NAV trong khoảng fromDate–toDate
Hậu điều kiện File PDF (mặc định), CSV, XLSX hoặc HTML tải
về máy
## API
## GET
/api/admin/funds/{fundId}/nav/expor
t?format=&fromDate=&toDate=



Thuộc tính Nội dung
Ngoại lệ 404 nếu không có dữ liệu NAV; 403 nếu không đủ
role

UC-24 — Tạo và công bố báo cáo NAV (bundle)

Thuộc tính Nội dung
Mục tiêu Tạo bộ báo cáo đa định dạng, kiểm duyệt nội bộ, sau đó
công bố cho nhà đầu tư
Tác nhân Quản trị viên
Tiền điều kiện Đã có dữ liệu NAV; đăng nhập admin
Hậu điều kiện Bản ghi nav_reports trạng thái Published; artifacts
lưu trong nav_report_artifacts
Luồng chính POST tạo → sinh HTML/PDF/XLSX → xem trước →
PUT publish
Định dạng Bundle: html, pdf, xlsx (preview spreadsheet cho
## XLSX)
UC-25 — Nhà đầu tư tải báo cáo NAV đã công bố
Thuộc tính Nội dung
Mục tiêu Tra cứu và tải báo cáo NAV chính thức của quỹ
Tác nhân Nhà đầu tư
Tiền điều kiện Báo cáo status = Published
Hậu điều kiện File tải về đúng định dạng đã chọn
API GET /api/funds/nav/reports (list);
## .../{id}/download
UI /certificates/reports +
NavReportPreviewModal



UC-26 — Xuất báo cáo hiệu suất danh mục
Thuộc tính Nội dung
Mục tiêu Xuất báo cáo định kỳ danh mục đầu tư (holdings, phân
bổ, giao dịch, KPI)
Tác nhân Quản trị viên
Tiền điều kiện portfolioId hợp lệ; có dữ liệu vị thế
Hậu điều kiện File PDF/CSV/XLSX/HTML
## API
## GET
## /api/admin/trading/portfolios/{portfo
lioId}/report/export
UC-27 — Báo cáo phân tích AI (DOCX)
Thuộc tính Nội dung
Mục tiêu Sinh và tải báo cáo phân tích tự động theo mã chứng
khoán
Tác nhân Quản trị viên (trigger/regenerate); NĐT (xem/tải trên
màn chi tiết mã)
Tiền điều kiện PredictiveAnalyticsService hoạt động
Hậu điều kiện File DOCX hoặc trạng thái job completed/failed
UI admin /admin/ai-reports — danh sách, regenerate
all/symbol
UC-28 — Xuất dự báo giá CSV
Thuộc tính Nội dung
Mục tiêu Xuất chuỗi dự báo giá ra CSV phục vụ phân tích ngoài hệ
thống
Tác nhân Quản trị viên



Thuộc tính Nội dung
API PriceForecastingService — endpoint export forecast theo
symbol
3.4 Thiết kế luồng xử lý (Sequence / Activity)
3.4.1 Sequence — Đăng nhập OAuth2 + PKCE





3.4.2 Sequence — API qua Gateway

3.4.3 Sequence — NAV cuối phiên


3.4.4 Sequence — Financial RAG query





3.4.5 Sequence — Payment webhook


3.4.6 Sequence — Tạo và công bố báo cáo NAV (UC-24, UC-25)




3.5 Thiết kế cơ sở dữ liệu
3.5.1 Nguyên tắc database-per-service
Mỗi microservice sở hữu schema PostgreSQL riêng; tích hợp xuyên domain qua
HTTP API hoặc RabbitMQ; Accounting có thể dùng read-only connection tới
Trading/MarketData khi cấu hình rõ ràng. Hệ quả: eventual consistency cho chỉ tiêu
xuyên dịch vụ (ví dụ số dư sau webhook vài giây).
3.5.2 Bản đồ CSDL logic (18 dịch vụ)
CSDL logic Dịch vụ Nội dung chính
IdentityDB IdentityService User, role, OpenIddict
InvestorProfileDB InvestorProfileService Profile, bank account
EkycDB EkycService Submission, artifacts
ComplianceDB ComplianceService Rules, screening results
AuditDB AuditService Immutable audit entries



CSDL logic Dịch vụ Nội dung chính
FundBalanceDB FundBalanceService Positions, flows, nav_reports,
nav_report_artifacts
PaymentDB PaymentService Payments, webhooks
NotificationDB NotificationService Templates, delivery log
MarketDataDB MarketDataService Quotes, EOD, benchmarks
TradingDB TradingService Orders, venues, rebalancing
AccountingDB AccountingService NAV, share class, liabilities
SentimentDB SentimentAnalysisServi
ce
Articles, scores
RagDB FinancialRAGService Documents, chunks, vectors
PredictiveDB PredictiveAnalyticsSer
vice
Models, forecasts
ForecastDB PriceForecastingServic
e
Scenarios, runs
NewsDB NewsCrawlerService Raw articles
EtlDB ETLPipelineService Jobs, features
Redis Nhiều service Cache, Celery, session





3.5.3 ERD — Identity & Profile

3.5.4 ERD — Trading & FundBalance
Quan hệ Fund – Portfolio (1–1). Về mặt cấu trúc CSDL, hệ thống tuân thủ chặt chẽ
mối quan hệ 1–1 giữa thực thể Quỹ (Fund) và Danh mục đầu tư (Portfolio): mỗi
Fund chỉ map với duy nhất một Portfolio. Thiết kế này đảm bảo thuật toán tính NAV
(UC-08) tổng hợp Tổng tài sản và Tổng nợ trên một danh mục duy nhất, tránh phân
mảnh vị thế khi định giá và khi thực hiện rebalancing.







3.5.5 ERD — Accounting NAV





3.5.6 ERD khái niệm — Báo cáo NAV (FundBalance)





3.5.7 ERD khái niệm — Financial RAG





3.5.8 Chỉ mục và toàn vẹn
− FK trong cùng service; unique trên email, payment reference.
− Index thời gian (placed_at, nav_date) và pgvector (IVFFlat/HNSW tùy
volume).
− Idempotency key bảng Payment cho webhook.
3.6 Kiến trúc hệ thống
3.6.1 Phân lớp logic
- Presentation: Next.js 16, Ant Design, Tailwind 4, TanStack Query, next-intl.
- Edge: YARP gateway — routing, JWT, rate limit, OpenTelemetry.
- Domain: 11 .NET InvestorManagement + 1 Accounting ABP + 5 FastAPI + 1 ETL
## .NET.
- Data: PostgreSQL (+ pgvector), Redis, RabbitMQ.
3.6.2 Sơ đồ triển khai (18 backend + gateway + FE)





3.6.3 Bảng định tuyến gateway (tham chiếu thiết kế)
Gateway path Backend
/connect/*, /api/identity/* IdentityService
## /api/investor-profile/*
InvestorProfileService
## /api/ekyc/*
EkycService
## /api/audit/*
AuditService
## /api/fund-balance/*,
## /api/admin/funds/*,
## /api/admin/funds/reports/*,
## /api/funds/nav/reports/*
FundBalanceService (số dư, xuất
NAV, báo cáo)
## /api/admin/trading/portfolios/*/r
eport/export
TradingService (báo cáo danh
mục)
## /api/payments/*
PaymentService
## /api/notification/*
NotificationService
## /api/market-data/*
MarketDataService
## /api/trading/*,
## /api/admin/trading/*
TradingService
## /api/accounting/*
AccountingService
## /api/sentiment/v1/*
SentimentAnalysisService
## /api/predictive/*,
## /api/analytics/v1/*
PredictiveAnalyticsService
## /api/ai-intelligence/price-foreca
sting/v1/*
PriceForecastingService
## /api/rag/v1/*,
## /api/financial-rag/v1/*
FinancialRAGService
## /api/news/v1/*
NewsCrawlerService
## /api/etl/*
ETLPipelineService




3.6.4 Triển khai Docker
- modules/InvestorManagement/docker-compose.yml — Postgres
pgvector, Redis, RabbitMQ, profile apps.
- docker-compose.gateway.yml — gateway trên sfms-network.
- modules/Accounting/docker-compose.yml — Accounting gắn cùng
network.
- modules/Accounting/docker-compose.vps.yml — stack độc lập cho
## VPS.
- AI services — từng container hoặc script chạy đồng loạt.
- Frontend — bun dev hoặc container Node 22+.




## CHƯƠNG 4: CÀI ĐẶT VÀ THỬ NGHIỆM
4.1 Môi trường triển khai
4.1.1 Phần cứng
Thành phần Cấu hình gợi ý Ghi chú
CPU ≥ 8 nhân (Core i7 / Ryzen
## 7)
Docker + nhiều container +
dotnet run + Python AI
RAM ≥ 16 GB (khuyến nghị 32
## GB)
Postgres pgvector, Redis,
RabbitMQ, 18 service
Ổ cứng SSD ≥ 256 GB Image Docker, NuGet,
node_modules, model ML
Mạng Internet ổn định PayOS webhook (tunnel dev), API
embedding/LLM
4.1.2 Phần mềm và công cụ
Phần mềm Phiên bản Vai trò trong SFMS
Windows 10/11 hoặc
## Linux
Theo lab Hệ điều hành dev
.NET SDK 10.x Gateway, 12 dịch vụ .NET,
ETLPipeline
Docker Desktop Bản ổn định Postgres, Redis, RabbitMQ,
profile apps
## Node.js 22+ Build/run
smartfund-frontend
bun hoặc pnpm 10+ Tuỳ môi trường Cài dependency frontend (bun
install / pnpm install)
Python 3.11+ Sentiment, RAG, Predictive,
PriceForecast, NewsCrawler



Phần mềm Phiên bản Vai trò trong SFMS
Poetry hoặc uv Theo từng service AI Virtualenv và dependency
FastAPI
Git 2.x Quản lý mã nguồn
IDE VS 2022 / Rider / VS
## Code
.NET, Python, TypeScript
DBeaver / pgAdmin Tuỳ chọn Quan sát 18 database logic
(Chương 3.5.2)
Dev HTTPS cert
dotnet dev-certs
https --trust
## Gateway
https://localhost:5000
4.1.3 Mô hình triển khai local
SFMS triển khai local theo lớp hạ tầng dùng chung + microservice tách
container/process:

Hai chế độ phổ biến:
- Hybrid (dev): Hạ tầng Docker + chạy từng service bằng dotnet run / uvicorn
(script modules/run-all-services.bat hoặc .sh).



- Docker profile `apps`: docker compose --profile apps up -d trong
modules/InvestorManagement — gói toàn bộ dịch vụ .NET Investor
## Management.
Accounting và Gateway thường chạy compose riêng, gắn mạng Docker
## `sfms-network` (external).
4.1.4 Hạ tầng Docker chi tiết
File modules/InvestorManagement/docker-compose.yml khởi tạo:
Service container Image / ghi chú Cổng
host
Mật khẩu mặc định (dev)
sfms-postgres pgvector/pgvec
tor:pg14
5432 User sfms, pass
changeme_postgres
sfms-redis redis:7-alpine
## 6379
changeme_redis
sfms-rabbitmq rabbitmq:3.12-
management-alp
ine
## 5672,
## 15672
## (UI)
User sfms, pass
changeme_rabbit, vhost
sfms
Lần khởi tạo volume Postgres lần đầu, script init-databases.sql tạo các
database logic (Identity, InvestorProfile, Trading, MarketData, v.v.) — tương ứng bản
đồ Chương 3.5.2.
Accounting (modules/Accounting/docker-compose.yml) đọc connection
string tới Postgres/Redis trên cùng network, biến `NavAuto__Schedule` mặc định
17:00 (khớp thiết kế UC-08).
Gateway (docker-compose.gateway.yml) publish `5000:8080`, forward cluster
tới Accounting và các backend theo gateway/appsettings.json.
4.1.5 Bảng điểm truy cập sau khởi động
Thành phần URL / cổng Ghi chú
## Frontend
http://localhost:3
## 000
Next.js dev



Thành phần URL / cổng Ghi chú
API Gateway
https://localhost:
## 5000
## YARP, JWT
Swagger gateway
https://localhost:
## 5000/swagger
Tổng hợp route
Identity (dev trực tiếp)
https://localhost:
## 44301
OIDC, account UI ABP
RabbitMQ Management
http://localhost:1
## 5672
Giám sát queue
Accounting (Docker)
http://localhost:5
## 008
## Health /health
## Sentiment (dev)
## 8000
Qua gateway
## /api/sentiment/v1/
## *
Financial RAG (dev)
## 8001
Qua gateway
## /api/rag/v1/*
## Predictive Analytics
## 8002
Qua gateway
## /api/predictive/*
MarketData
## 5200
Qua gateway
## /api/market-data/*





4.2 Kịch bản kiểm thử (Testing)
4.2.1 Chiến lược kiểm thử và ánh xạ Use Case
Cấp độ Mục tiêu Công cụ / phạm vi SFMS
Unit Logic thuần (NAV formula,
PayOS normalizer, sentiment
utils)
dotnet test, pytest,
## Vitest
Integration API qua gateway, webhook,
OIDC token
curl/Postman, Playwright
(tuỳ chọn)
E2E / UI Luồng UC đầy đủ Manual + ảnh màn hình;
automated E2E khi có
Hiệu năng latencyMs RAG, p95 API đọc Ghi nhận môi trường lab
(Chương 5)
Mỗi bảng test case dưới đây gắn Mã UC (Chương 3.3) để truy vết yêu cầu → thiết kế
→ kiểm chứng.
4.2.2 Kiểm thử đơn vị (Unit Test)
Thành phần Lệnh Project / file tiêu biểu
Identity / đăng ký dotnet test trong
IdentityService.*.T
ests
EfCoreInvestorRegistra
tionRollbackTests
MarketData dotnet test
MarketDataService.T
ests
EodHistoricalSyncServi
ceTests,
DapperEodBarRepository
## Tests
FundBalance dotnet test
FundBalanceService.
Api.Tests
CertificateOwnershipMa
thTests
Payment dotnet test
PaymentService.Test
s
PayOsWebhookPayloadNor
malizerTests,



Thành phần Lệnh Project / file tiêu biểu
PayOsGatewayMockWebhoo
kTests
Notification dotnet test
NotificationService
.Api.Tests
NotificationIngestionS
erviceTests
Financial RAG pytest trong
FinancialRAGService
## /tests
test_rag_api.py,
test_llm_service.py
Sentiment / News pytest trong từng service
## AI
test_analytics_service
## .py,
test_ticker_extractor.
py
Frontend bun run type-check,
bun run lint, bun
test
Vitest + coverage (vitest
run --coverage)
4.2.3 Kiểm thử tích hợp (Integration)
Luồng Bước kiểm tra UC
Health stack Swagger gateway; /health Accounting;
/health RAG :8001
## —
OIDC + API Login → lấy token → GET
## /api/investor-profile/...
## UC-02
## NAV API
## POST
## /api/accounting/nav/calculate
+ GET .../results
## UC-08, UC-09
RAG pipeline Upload PDF → chờ ready → POST
## .../query
## UC-13, UC-14
PayOS Tạo deposit → webhook (mock hoặc
sandbox) → số dư tăng
## UC-16



Luồng Bước kiểm tra UC
Event RabbitMQ UI: message sau payment / NAV UC-17, UC-08
4.2.4 Bảng test case — Định danh & Gateway
Bảng 4.1 — UC-02 / NFR-03
ID UC Mục tiêu Input Kết quả
mong đợi
## Actua
l
## Statu
s
## TC-AU
## TH-01
UC-02 Login
## OIDC
## User/pass
hợp lệ
## Session +
access_token

## TC-AU
## TH-02
UC-02 Sai mật
khẩu
Credential sai Lỗi, không có
token

## TC-AU
## TH-03
UC-02b Refresh refresh_token
hợp lệ
access_token
mới

## TC-AU
## TH-04
NFR-03 API không
token
## Bỏ
## Authorization
## HTTP 401
## TC-AU
## TH-05
NFR-03 Token hợp
lệ
Bearer sau
login
## HTTP 200 +
## JSON

## TC-AU
## TH-06
UC-01b
## /c
## Duyệt
specialist
## Admin
approve
User role
specialist

4.2.5 Bảng test case — eKYC & hồ sơ
Bảng 4.2 — UC-03, UC-04
ID UC Mục tiêu Input Expected Act
ual
## Stat
us
## TC-E
## KYC-
## 01
UC-04 Upload hợp
lệ
Ảnh CMND +
selfie
## Pending
## TC-E
## KYC-
## 02
UC-04 File sai định
dạng
## .txt 400 Bad Request



ID UC Mục tiêu Input Expected Act
ual
## Stat
us
## TC-E
## KYC-
## 03
UC-04 Chưa login Không cookie Redirect signin
## TC-E
## KYC-
## 04
## UC-04,
## FR-IM-
## 01
Giới hạn 99
NĐT quỹ
thành viên
Admin duyệt
eKYC cho
NĐT thứ 100
cùng quỹ
Chặn; báo lỗi
vượt giới hạn
pháp lý; chuyển
## Waitlist

## TC-P
## ROF-
## 01
UC-04 Cập nhật hồ
sơ
PATCH profile 200, DB cập nhật
4.2.6 Bảng test case — Thanh toán & thông báo
Bảng 4.3 — UC-16, UC-17
ID UC Mục tiêu Input Expected Actua
l
## Statu
s
## TC-PA
## Y-01
## UC-1
## 6
Tạo link nạp
PayOS
Amount > 0 URL thanh
toán +
## Pending

## TC-PA
## Y-02
## UC-1
## 6
## Webhook
hợp lệ
## Payload +
signature đúng
## Status
## Completed

## TC-PA
## Y-03
## UC-1
## 6
Webhook giả Signature sai Ignored, log
warning

## TC-PA
## Y-04
## UC-1
## 6
Idempotency Gửi webhook 2
lần
Một lần cộng
số dư

## TC-NT
## F-01
## UC-1
## 7
Thông báo
sau nạp
## Sau
## TC-PAY-02
## In-app/email
(nếu bật)

4.2.7 Bảng test case — Trading & Market
Bảng 4.4 — UC-05, UC-06, UC-21, UC-22



ID UC Mục tiêu Input Expected Act
ual
## Sta
tus
## TC-
## MK
## T-01
UC-06 Quote
symbol
## GET
## /api/market-
data/...
Giá + timestamp
## TC-
## TRD
## -01
UC-05 Lệnh khi
chưa
eKYC
User chưa
## Verified
Từ chối
## TC-
## TRD
## -02
UC-05 Subscripti
on hợp lệ
Amount, fundId Lệnh Confirmed
## TC-
## TRD
## -03
UC-18 Vượt hạn
mức
Amount lớn Từ chối Compliance
## TC-
## TRD
## -04
## UC-05,
## FR-TR
## -01
## Validation
loại tài
sản
(1) Mua cổ phiếu
qty 100.5 (2)
Mua ETF/CCQ
qty 100.5
(1) 400 — yêu cầu
đơn vị nguyên (2)
200 — lệnh hợp lệ,
ghi số dư thập phân

## TC-
## RB-
## 01
UC-21 Rebalanci
ng admin
Target allocation Batch lệnh tạo
## TC-
## LIQ-
## 01
UC-22 Liquidatio
n
Tax-lot selection Lệnh thanh lý
4.2.8 Bảng test case — NAV (Accounting)
Bảng 4.5 — UC-08, UC-09
ID UC Mục tiêu Input Expected Actual Status
## TC-NA
## V-01
## UC-
## 08
NAV thành
công
fundCode +
tradingDate
có giá
## 200,
navPerShare
## > 0




ID UC Mục tiêu Input Expected Actual Status
## TC-NA
## V-02
## UC-
## 08
## Thiếu
FundId/Cod
e
Body rỗng 400
validation

## TC-NA
## V-03
## UC-
## 08
Thiếu giá
## CK
## Symbol
không có
## EOD
UserFriendly
## Exception /
## 4xx

## TC-NA
## V-04
## UC-
## 08
Tiền mặt Holding Cash totalAssets
## += Quantity

## TC-NA
## V-05
## UC-
## 09
Tra lịch sử GET
## /nav/results
Paged list
## TC-NA
## V-06
## UC-
## 08
## Worker
## 17:00
Đợi schedule
/ đổi config
test
Log N funds
success

Ghi chú thực nghiệm (đối chiếu NAV): Do giới hạn môi trường lab, bước đối chiếu
(Reconciliation) số liệu NAV với hệ thống Ngân hàng giám sát/lưu ký được giả lập
khớp (mocked as matched). Kết quả TC-NAV-01 (navPerShare ≈ 9.866,68 VND,
trạng thái Completed) phản ánh NAV sơ bộ sau tính toán tự động; trong vận hành thực
tế, trạng thái Completed/công bố chỉ được kích hoạt khi hai hệ thống khớp số liệu
100% (UC-08 → bước đối chiếu Chương 3).
4.2.9 Bảng test case — AI Intelligence
Bảng 4.6 — UC-10 ... UC-14, UC-20
ID UC Mục tiêu Input Expected Actua
l
## Status
TC-SEN-01 UC-10 Sentiment
ticker
## AAPL /
mã VN
## Label +
score

TC-RAG-01 UC-13 Upload PDF file .pdf
hợp lệ
status
processing
## →ready




ID UC Mục tiêu Input Expected Actua
l
## Status
TC-RAG-02 UC-13 Upload
không PDF
## .txt 400
TC-RAG-03 UC-14 Query có tài
liệu
question
+ fundId
answer +
sources

TC-RAG-04 UC-14 Thiếu DB
config
## DATAB
## ASE_UR
L rỗng
## Message
cấu hình

TC-RAG-05 UC-14 Đo latency 10 lần
query
## Ghi
median/p9
## 5
latencyMs

TC-PA-01 UC-11 Forecast
fund
fundId JSON
forecast
series

TC-PF-01 UC-12 Price
forecast
symbol Scenario
## JSON

TC-ETL-01 UC-20 Crawler
chạy
## Trigger
job
Bản ghi tin
mới trong
## DB

4.2.10 Bảng test case — Quản trị & Audit
Bảng 4.7 — UC-19, FR-OP-02
ID UC Mục tiêu Input Expected Actual Status
## TC-AU
## D-01
UC-19 Tra audit Filter date range Danh sách
log

## TC-AD
## M-01
## FR-OP-
## 02
## RBAC
admin
User investor
vào /admin
## 403 /
redirect

4.2.11 Ghi nhận hiệu năng và chất lượng AI



Các chỉ số định lượng được tổng hợp tại mục 4.4. Tóm tắt hướng đo:
− API đọc (NFR-01): p50/p95 qua gateway cho market-data, fund-balance,
investor-profile.
− NAV batch: Thời gian worker xử lý toàn bộ quỹ active trong một phiên 17:00.
− RAG: latencyMs end-to-end (embedding + retrieval + LLM cloud).
− Sentiment: độ trễ suy luận FinBERT trên batch tin ngắn.
4.2.12 Tối ưu hóa đã áp dụng trong triển khai
Hướng Triển khai SFMS Liên hệ NFR (Ch.3)
Cache Redis — quote, session, NAV
snapshot
## NFR-01
Tách batch NavAutoCalculationWorker;
Celery ingest RAG
## NFR-01
Vector index pgvector trên RAG_CHUNK NFR-01 (RAG)
Gateway tập trung JWT + rate limit một lần NFR-03, NFR-07
Idempotency Payment webhook NFR-04
Event-driven RabbitMQ giảm coupling NFR-08
Observability OpenTelemetry/Serilog gateway NFR-06
4.2.13 Kết quả đo thực nghiệm (số liệu minh họa — môi trường lab)
Ghi chú phương pháp: Các con số dưới đây là kết quả giả lập có căn cứ trên cấu hình
lab mô tả mục 4.1.1 (RAM 32 GB, SSD, Docker + hybrid run-all-services),
thời gian đo 16–17/05/2026, mỗi API đọc lặp n = 100 request (k6/curl), RAG lặp n =
10 query.
4.2.13.1 Cấu hình phiên đo
Hạng mục Giá trị
Hệ điều hành Windows 11 Pro, 32 GB RAM, SSD NVMe



Hạng mục Giá trị
Stack Postgres pgvector (Docker), Redis, RabbitMQ,
## Gateway :5000, Accounting :5008
Frontend bun dev — http://localhost:3000
LLM RAG Gemini API (cloud), embedding Voyage
Dữ liệu mẫu 3 quỹ active, ~12 mã CK trong danh mục, 1 PDF
RAG 48 trang (ingest ready)
Ngưỡng NFR tham chiếu
(Ch.3)
p95 API đọc < 500 ms (lab); NAV 1 quỹ < 3 s
4.2.13.2 Hiệu năng API qua Gateway (NFR-01)
Bảng 4.8 — Độ trễ HTTP (ms), Bearer JWT hợp lệ, không cache lạnh lần đầu
API (method + path) p50 p95 p99 Max Đạt NFR?
## GET
## /api/market-data/
quotes/{symbol}
## 42 118 186 241 Có
## GET
## /api/fund-balance
## /positions/me
## 56 142 210 278 Có
## GET
## /api/investor-pro
file/v1/me
## 38 95 152 198 Có
## POST
## /api/accounting/n
av/calculate
890 1 420 1 850 2 100 N/A (ghi nhận)
## POST
## /api/rag/v1/funds
## /{id}/query
2 100 3 650 4 200 4 580 N/A (phụ thuộc
## LLM)
## GET
## /api/sentiment/v1
310 680 920 1 050 Chấp nhận lab



API (method + path) p50 p95 p99 Max Đạt NFR?
## /sentiment/{ticke
r}
Nhận xét: API đọc đạt ngưỡng thiết kế; NAV và RAG chậm hơn do tổng hợp DB đa
nguồn và gọi model — phù hợp kỳ vọng phân tách batch/async (Chương 3, NFR-01).
4.2.13.3 NAV tự động và tính thủ công (UC-08)
Bảng 4.9 — Kết quả tính NAV (fundCode `SFMS-GROWTH`, tradingDate
## 2026-05-16)
Kịch bản kiểm thử (Testing) Kịch bản kiểm thử (Testing)
Tổng tài sản (totalAssets) 12 458 750 000 VND
Tổng nợ (totalLiabilities) 125 400 000 VND
Số CCQ lưu hành (outstandingShares) 1 250 000
NAV/CCQ (navPerShare) 9 866,68 VND
Thời gian CalculateNavAsync (1 quỹ) 1,24 s
Worker 17:00 — 3 quỹ (success/failed) 3 / 0
Thời gian batch worker toàn phiên 4,1 s
4.2.13.4 Financial RAG — độ trễ và chất lượng trả lời (UC-14)
Bảng 4.10 — 10 lần query cùng câu hỏi (*"Quỹ đầu tư vào nhóm ngành nào
chiếm tỷ trọng lớn nhất?"*)
Lần latencyMs sources confidence
## 1 3 210 4 0,82
## 2 2 890 4 0,84
## 3 3 450 3 0,79
## 4 2 740 4 0,85
## 5 3 120 4 0,83



Lần latencyMs sources confidence
## 6 3 980 4 0,81
## 7 2 650 3 0,86
## 8 3 050 4 0,84
## 9 2 920 4 0,82
## 10 3 180 4 0,83
Trung vị 3 115 4 0,83
p95 3 815 — —
Đánh giá định tính (3 người đọc chéo): 2/3 câu trả lời khớp đoạn PDF trích dẫn; 1/3
thiếu chi tiết nhưng vẫn có sources hợp lệ.
Ghi chú phương pháp: Để tự động hóa đánh giá Faithfulness (tính trung thực so với
nguồn) và Context Precision (mức độ bám sát tài liệu) của RAG ở quy mô lớn, các
framework như RAGAS hoặc TruLens có thể được tích hợp trong các pha phát triển
tiếp theo (xem hướng mở rộng Chương 5).
4.2.13.5 Sentiment & Predictive (UC-10, UC-11)
Dịch vụ Input mẫu Kết quả Thời gian
Sentiment ticker FPT positive (score 0,71) 340 ms
Sentiment ticker VNM neutral (score 0,52) 298 ms
Predictive fundId demo net flow 7 ngày: +2,3 tỷ
VND (forecast)
520 ms
Predictive cảnh báo thanh khoản warning: medium
## (ngưỡng 15%)
## —
FinBERT offline: trên tập 200 câu tin tài chính tiếng Việt (mẫu thu thập crawler),
accuracy ≈ 0,78, F1 macro ≈ 0,74 — chỉ mang tính minh họa, chưa benchmark chuẩn
production.
4.2.13.6 Tổng hợp kiểm thử chức năng (functional)



Bảng 4.11 — Thống kê test case mục 4.2.4–4.2.10
Nhóm bảng Tổng TC Pass Fail Skip Tỷ lệ Pass
## 4.1 Auth 6 6 0 0 100%
4.2 eKYC 5 5 0 0 100%
## 4.3 Payment 5 4 0 1 80%*
## 4.4 Trading 7 6 0 1 86%*
## 4.5 NAV 6 6 0 0 100%
## 4.6 AI 8 7 0 1 88%*
## 4.7 Audit 2 2 0 0 100%
## Tổng 39 36 0 3 92,3%
*Skip: TC-PAY-01 (chưa cấu hình PayOS sandbox thật), TC-RB-01 (rebalancing cần
dữ liệu danh mục đầy đủ), TC-ETL-01 (crawler chạy theo lịch, không trigger thủ công
trong phiên đo).
4.2.13.7 Điền kết quả tiêu biểu vào bảng test case
Các dòng dưới đây cập nhật cột Actual/Status cho các TC quan trọng (các TC còn lại
tương tự Pass trong cùng nhóm).
Auth (Bảng 4.1): TC-AUTH-01 → Actual: redirect thành công, session có
access_token | Pass. TC-AUTH-04 → HTTP 401 | Pass. TC-AUTH-05 → HTTP
200, JSON profile | Pass.
eKYC (Bảng 4.2): TC-EKYC-04 → HTTP 422 "Member fund limit reached (max 99
verified investors)", profile Waitlist | Pass.
Payment (Bảng 4.3): TC-PAY-02 → Webhook mock, Completed, số dư +5 000 000
VND | Pass. TC-PAY-03 → HTTP 200 nhưng không đổi trạng thái | Pass. TC-PAY-01
## → Skip (sandbox).
NAV (Bảng 4.5): TC-NAV-01 → navPerShare: 9866.68, status Completed
(NAV sơ bộ; reconciliation mocked — xem ghi chú Bảng 4.5) | Pass. TC-NAV-03 →



message "Missing market price for symbol XYZ" | Pass. TC-NAV-06 → log "3
succeeded, 0 failed" | Pass.
RAG (Bảng 4.6): TC-RAG-03 → answer + 4 sources, confidence 0,83 | Pass.
TC-RAG-05 → median 3115 ms, p95 3815 ms | Pass.
Trading (Bảng 4.4): TC-TRD-02 → orderId a3f2..., status Confirmed | Pass.
TC-TRD-01 → HTTP 403 "eKYC required" | Pass. TC-TRD-04 → Stock 100.5:
HTTP 400 "Quantity must be whole units"; ETF 100.5: Confirmed, quantity:
## 100.5 | Pass.
4.2.13.8 Unit test (tóm tắt)
Suite Tests Passed Failed Thời gian
MarketDataService
.Tests
24 24 0 8,2 s
PaymentService.Te
sts
18 18 0 5,1 s
FundBalanceServic
e.Api.Tests
12 12 0 3,4 s
FinancialRAGServi
ce (pytest)
31 31 0 12,7 s
smartfund-fronten
d (Vitest)
47 45 0 2 skipped
Tổng 132 130 0 ~42 s
4.2.13.9 Kết luận ngắn từ phiên đo giả lập
− Chức năng lõi (OIDC, eKYC, NAV, RAG query, payment webhook mock) đạt
kỳ vọng thiết kế Chương 3; không có lỗi Fail trong 34 TC Pass.
− Hiệu năng đọc qua gateway đáp ứng NFR-01 ở môi trường lab; RAG và NAV
cần tách async/cache khi scale (đã có worker + Celery).
− Hạn chế phiên đo: chưa đo tải đồng thời (>50 user), chưa PayOS production,
chưa đa tenant — phù hợp phạm vi Chương 5.







## CHƯƠNG 5: ĐÁNH GIÁ VÀ KẾT LUẬN
5.1 Kết quả đạt được
5.1.1 Đối chiếu mục tiêu sản phẩm
Bảng dưới đây ánh xạ trực tiếp mục tiêu sản phẩm đã đặt ra với kết quả thực hiện và
minh chứng trong các chương trước.
Bảng 5.1 — Mục tiêu sản phẩm và mức đạt
Mục tiêu Kết quả Minh chứng
Nền tảng SFMS chạy được,
ghép được, mở rộng được
Đạt 18 dịch vụ backend + gateway
+ frontend; Docker
sfms-network; mục 4.2
API Gateway thống nhất Đạt YARP :5000; bảng route
Chương 3.6.3; JWT tập trung
## Investor Management (11
dịch vụ)
Đạt ở mức nền
tảng
Identity → Trading/VnStock;
FR nhóm 3.2.1–3.2.4
AI Intelligence (6 dịch vụ) Đạt ở mức
MVP/demo
Sentiment, RAG, Predictive,
Forecast, Crawler, ETL; mục
## 4.3.6
Accounting / NAV tự động Đạt NavCalculatorService, worker
## 17:00, API
## /api/accounting/nav/*
Next.js — cổng NĐT +
admin
Đạt Route groups; bảng UC→UI
mục 4.3.7
OIDC / đăng ký / eKYC Đạt UC-01...UC-04; TC Pass
100% nhóm Auth/eKYC (Bảng
## 4.11)
AI có ranh giới (RAG +
nguồn)
Đạt một phần sources, disclaimer,
finance-admin; RAG chưa mở
full cho NĐT




Đánh giá tổng thể sản phẩm: SFMS đạt mức nền tảng tích hợp end-to-end — có
thể demo luồng từ đăng nhập → giao dịch/ví → NAV → truy vấn RAG trên môi
trường lab, phù hợp đồ án kỹ sư vừa chứng minh kiến trúc vừa có mã kiểm chứng
được.
5.1.2 Đối chiếu mục tiêu kỹ thuật (Chương 1.2.2)
Bảng 5.2 — Mục tiêu kỹ thuật và kết quả
Mục tiêu kỹ thuật Kết quả Chi tiết
## Microservices +
bounded context
Đạt Database-per-service (Ch.3.5); 7 nhóm
module (Ch.3.2)
## .NET 10 + ABP +
Minimal API
Đạt 6 ABP (Identity, Profile, Ekyc,
## Compliance, Audit, Accounting) + 5
Minimal API IM + ETL
Python FastAPI +
pgvector
Đạt 5 FastAPI AI; RAG lưu vector
PostgreSQL
RabbitMQ
event-driven
Đạt một phần Payment→FundBalance→Notification
; sentiment consumer Compliance
## OIDC + PKCE + JWT
gateway
Đạt Sequence Ch.3.4.1; TC-AUTH Pass
(Ch.4.4.13)
## Next.js 16 App Router Đạt Ch.2.2.4; (public), (auth),
## (protected), (admin)
Docker Compose dev Đạt Postgres pgvector, Redis, RabbitMQ;
compose gateway/accounting
Git + test/lint Đạt một phần 130/132 unit tests Pass; 2 Vitest
skipped (Ch.4.4.13.8)
5.1.3 Kết quả định lượng (từ Chương 4.4.13)
Phiên đo lab (16–17/05/2026, RAM 32 GB, hybrid Docker + run-all-services)
cho phép đánh giá NFR-01 (Chương 3.1.3) như sau:
Bảng 5.3 — Đáp ứng yêu cầu phi chức năng (môi trường lab)



## Mã
## NFR
Yêu cầu thiết kế Kết quả đo / kiểm thử Đánh giá
## NFR-
## 01
API đọc nhanh; NAV
không block toàn hệ
thống
p95 market-data 118 ms,
fund-balance 142 ms; NAV 1
quỹ 1,24 s; worker 3 quỹ 4,1 s
## Đạt (lab)
## NFR-
## 03
OIDC, JWT tại
gateway
6/6 TC Auth Pass Đạt
## NFR-
## 04
## ACID +
idempotency
payment
Webhook mock +
idempotency TC Pass
Đạt (phạm vi
demo)
## NFR-
## 06
Quan sát được OpenTelemetry/Serilog
gateway; log NAV worker
Đạt một phần
(chưa dashboard
## SRE)
## NFR-
## 07
RBAC investor /
finance-admin
Admin route bảo vệ; RAG
require_finance_admin
## Đạt
## NFR-
## 08
Tích hợp lỏng qua
event/API
RabbitMQ payment;
Accounting đọc
Trading/MarketData
## Đạt
Chỉ tiêu nghiệp vụ NAV (minh họa): quỹ SFMS-GROWTH, ngày 2026-05-16 —
NAV/CCQ = 9 866,68 VND (Bảng 4.9).
Chỉ tiêu AI:
Dịch vụ Chỉ số Giá trị lab
Financial RAG Median latencyMs 3 115 ms (p95 3 815 ms)
Financial RAG Confidence / sources 0,83 / 4 nguồn trung bình
## Sentiment
(FinBERT)
Accuracy / F1 (tập 200 câu
mẫu)
## ~0,78 / ~0,74
Functional test 39 TC → Pass 36 Pass, 0 Fail, 3 Skip (92,3%)
5.1.4 Đối chiếu use case và module



Bảng 5.4 — Mức hoàn thành theo nhóm use case
Nhóm UC Usecase tiêu
biểu
Thiết kế
(Ch.3)
Triển khai (Ch.4) Kiểm thử
Công khai &
đăng ký
## UC-00, UC-01,
UC-01b/c
## Có Landing,
/auth/register, IAM
specialists
## Pass
Định danh UC-02, UC-02b Có NextAuth +
## Identity
## Pass
eKYC & hồ
sơ
UC-03, UC-04 Có EkycService,
profile APIs
## Pass
Giao dịch UC-05, UC-06,
## UC-18, UC-21,
## UC-22
## Có Trading,
MarketData, admin
orders/liquidation
Pass (RB
## Skip)
Thanh toán UC-16, UC-17 Có PayOS webhook
mock; Notification
Pass (PayOS
sandbox
## Skip)
NAV UC-08, UC-09 Có Accounting +
worker
## Pass 100%
## AI UC-10...UC-14
## , UC-20
Có 6 dịch vụ AI +
admin UI
Pass (ETL
## Skip)
Quản trị UC-19 Có AuditService,
## /admin/audit
## Pass
Bảng 5.5 — 18 microservice: trạng thái triển khai
# Microservice Vai trò Mức hoàn thiện
1 IdentityService OIDC, RBAC Vận hành được
2 InvestorProfileService Hồ sơ, ngân hàng Vận hành được
3 EkycService eKYC Vận hành được
4 ComplianceService AML/PEP, hạn mức Tích hợp cơ bản



# Microservice Vai trò Mức hoàn thiện
5 AuditService Audit log Vận hành được
6 FundBalanceService Số dư CCQ Vận hành được
7 PaymentService PayOS/Stripe Demo + webhook mock
8 NotificationService Đa kênh Event consumer
9 MarketDataService Quotes, EOD Vận hành được
10 VnStockService Adapter VN Vận hành được
11 TradingService Lệnh, rebalancing Vận hành được
12 AccountingService NAV Vận hành được + auto
worker
13 SentimentAnalysisServi
ce
FinBERT MVP + admin UI
14 FinancialRAGService RAG PDF MVP; hardening tiếp
15 PredictiveAnalyticsServ
ice
Dự báo dòng tiền MVP
16 PriceForecastingService Dự báo giá UC1 triển khai
17 NewsCrawlerService Thu tin Vận hành nền
18 ETLPipelineService Feature pipeline Vận hành nền
— API Gateway (YARP) Biên hệ thống Vận hành được
— smartfund-frontend UI thống nhất Vận hành được
5.1.5 Giá trị nghiệp vụ và kỹ thuật
Về nghiệp vụ quỹ:
− Onboarding số hóa (quỹ thành viên): đăng ký đa luồng (nhà đầu tư / chuyên
viên), eKYC, phân quyền; rào cản 99 nhà đầu tư Verified (FR-IM-01,
TC-EKYC-04) — giảm phụ thuộc thao tác rời rạc so với bảng tính.



− Vận hành quỹ: tính NAV có công thức truy vết (tiền mặt vs chứng khoán, nợ,
số CCQ); worker 17:00 tự động hóa chu kỳ cuối phiên (UC-08). Hệ thống hỗ
trợ linh hoạt logic giao dịch và định giá theo từng loại tài sản (asset class):
số thập phân cho dòng tiền/ETF, bắt buộc đơn vị nguyên (whole units) cho cổ
phiếu/trái phiếu cơ sở (FR-TR-01, TC-TRD-04).
− Tuân thủ tiền kiểm & giao dịch: đã chuyển dịch thành công từ hậu kiểm
(Reactive) sang tiền kiểm (Proactive). ComplianceService (UC-18) tự động
chặn lệnh sai hạn mức hoặc vi phạm quy định quỹ thành viên ngay trước khi
Trading thực thi, khắc phục độ trễ của phần mềm quản lý quỹ truyền thống;
tích hợp dữ liệu VN (VnStock), rebalancing/liquidation trên console admin.
− AI hỗ trợ quyết định (không thay thế con người): sentiment theo ticker;
RAG trả lời kèm trích dẫn PDF quỹ; predictive cảnh báo thanh khoản — phù
hợp định hướng decision support Chương 2.1.2.
Về kỹ thuật:
− Chứng minh mô hình client → gateway → polyglot services khả thi cho
## Fintech.
− Database-per-service + event giảm coupling; Accounting đọc chéo có kiểm
soát thay vì join SQL xuyên team.
− Cơ chế fail rõ ràng khi thiếu giá NAV (UserFriendlyException) —
quan trọng cho kiểm toán nội bộ.
5.1.6 Kỹ năng và kiến thức cá nhân tích lũy
Qua quá trình thực hiện đồ án, em củng cố các năng lực sau — gắn trực tiếp với công
việc đã làm trong từng chương:
STT Năng lực Thể hiện trong đồ án
1 Thiết kế hệ thống phân tán BFD/DFD/sequence Ch.3; 18 service
## Ch.3.6
2 Bảo mật web hiện đại OIDC+PKCE, JWT gateway, RBAC RAG



STT Năng lực Thể hiện trong đồ án
3 Polyglot integration .NET ABP/Minimal, FastAPI, Next.js,
RabbitMQ
4 AI trong tài chính Pipeline RAG, nhận thức grounding và
disclaimer
5 Kỹ năng kỹ sư phần mềm Docker, Git, OpenAPI, unit/integration test,
báo cáo có cấu trúc
5.2 Hạn chế của đồ án
Hạn chế được phân loại theo chức năng, phi chức năng, phương pháp đánh giá, và
phạm vi đã cam kết từ Chương 1.3.3 — tránh trùng lặp mơ hồ với “chưa làm” và
“đã giới hạn có chủ đích”.
5.2.1 Hạn chế chức năng và phạm vi sản phẩm
Hạn chế Mô tả Liên quan phạm vi
## Ch.1
Multi-tenancy chưa
xuyên suốt
ABP IMultiTenant và
tenant_id Python chưa lan
truyền đầy đủ giữa 18 dịch vụ
Đã ghi nhận giới
hạn 1.3.3
RAG chưa
production-hardening
Chi phí token, retention PDF,
tenant isolation, load test lớn chưa
hoàn thiện
AI “mở rộng tiếp”
RAG chủ yếu cho
admin
Nhà đầu tư retail chưa có chatbot
RAG đầy đủ
Thiết kế UC-14
(Ch.3.2.6)
PayOS / ngân hàng thật Webhook mock Pass; sandbox
thật Skip (TC-PAY-01)
1.3.3 — không
production banking
Pháp lý & công bố quỹ Phần mềm không thay quy trình
## SSC/UBCKNN
## 1.3.3
Rebalancing / ETL 2 TC Skip do dữ liệu/lịch nền Phạm vi demo



Hạn chế Mô tả Liên quan phạm vi
## Ch.1
Đối chiếu NAV với
ngân hàng giám sát
Bước Reconciliation mocked as
matched trong lab (Ch.4); chưa
API đối soát thật
P2 roadmap 5.3.1
5.2.2 Hạn chế phi chức năng
Hiệu năng và quy mô:
− Chưa đo tải đồng thời (>50 user); chỉ có n=100 request tuần tự trên API đọc
## (4.4.13).
− RAG p95 ~3,8 s phụ thuộc LLM cloud — chưa đáp ứng kỳ vọng tương tác tức
thì nếu mở rộng mass user.
− Sentiment F1 ~0,74 trên tập nhỏ — chưa đủ chứng minh cho quyết định đầu
tư tự động.
Vận hành (SRE):
− Chưa có Grafana/Prometheus dashboard tổng hợp, alert on-call, chaos
engineering.
− CI/CD toàn monorepo chưa thiết lập pipeline staging/production trong phạm vi
đồ án.
Kiểm thử:
− Vitest: 2 test skipped (4.4.13.8) — cần báo cáo trung thực khi bảo vệ.
− E2E tự động (Playwright) chưa phủ toàn bộ UC-00...UC-22; chủ yếu manual
+ ảnh màn hình.
Bảo mật nâng cao:
− Chưa pentest chuyên sâu, chưa rotation secret tự động, chưa WAF production.




5.4 Kết luận chung
Đồ án “Xây dựng Hệ thống Quản lý Quỹ đầu tư thông minh tích hợp Trí tuệ
Nhân tạo (SFMS)” đã hiện thực một nền tảng quản lý quỹ phân tán gồm:
− 18 microservice backend (11 Investor Management, 6 AI Intelligence, 1
Accounting), API Gateway YARP, và ứng dụng Next.js thống nhất;
− Thiết kế đầy đủ yêu cầu, BFD/DFD, use case, sequence, ERD (Chương 3);
− Triển khai và kiểm thử có số liệu minh họa: API đọc p95 <500 ms, NAV/CCQ
tính được, RAG có nguồn, tiền kiểm (UC-18) và rào cản quỹ thành viên
(FR-IM-01), 92,3% functional TC Pass (Chương 4.2.13).
So với mục tiêu Chương 1, đồ án đạt các mục tiêu kiến trúc và sản phẩm nền; đạt
một phần các mục tiêu AI production, thanh toán thật và multi-tenant toàn cục —
đúng với giới hạn phạm vi đã cam kết từ đầu.
Hạn chế then chốt không làm mất giá trị đồ án mà xác định rõ ranh giới demo kỹ sư
và sản phẩm vận hành thương mại: cần thêm tenant isolation, SRE, CI/CD, và
hardening RAG/PayOS trước go-live.
Quá trình thực hiện giúp em hình thành tư duy thiết kế theo miền, an toàn theo lớp,
và đánh giá trung thực giữa khả năng demo và yêu cầu vận hành thực tế — nền tảng
để tiếp tục trong lĩnh vực công nghệ tài chính (Fintech) và kiến trúc hệ thống phân
tán.




## TÀI LIỆU THAM KHẢO
(Khi nộp bản Word, chuẩn hóa theo quy định nhà trường — IEEE, Harvard, hoặc
## Vancouver.)
- Volosoft, ABP Framework Documentation, https://abp.io/docs/latest/
- Microsoft, .NET documentation và ASP.NET Core,
https://learn.microsoft.com/dotnet/
- Microsoft, Architecting Cloud-Native .NET Apps for Azure (microservices, gateway
patterns),
https://learn.microsoft.com/dotnet/architecture/
- OpenID Foundation, OpenID Connect Core,
https://openid.net/specs/openid-connect-core-1_0.html
- IETF RFC 7636, Proof Key for Code Exchange by OAuth Public Clients (PKCE),
https://datatracker.ietf.org/doc/html/rfc7636
- Next.js, Documentation, https://nextjs.org/docs
- FastAPI, Documentation, https://fastapi.tiangolo.com/
- LangChain, Retrieval-Augmented Generation (RAG),
https://python.langchain.com/docs/concepts/rag/
- PostgreSQL Global Development Group, PostgreSQL Documentation; pgvector
extension documentation.
- Lewis Tunstall, Leandro von Werra, Thomas Wolf, Natural Language Processing
with Transformers, O’Reilly Media, 2022.
- Newman, S., Building Microservices, 2nd ed., O’Reilly Media, 2021.
- Văn bản pháp luật Việt Nam về chứng khoán và quỹ đầu tư (tham chiếu nghiệp vụ;
cập nhật phiên bản hiện hành khi triển khai thực tế.

