# PHẦN THỦ TỤC (PRELIMINARIES)

*(Sinh viên copy phần này vào phần đầu của file Word)*

---

## 1. Trang bìa & Bìa phụ

**TRƯỜNG ĐẠI HỌC GIAO THÔNG VẬN TẢI**
**KHOA CÔNG NGHỆ THÔNG TIN**
---------------o0o---------------

**ĐỒ ÁN TỐT NGHIỆP**
**ĐỀ TÀI:**
**XÂY DỰNG HỆ THỐNG QUẢN LÝ QUỸ ĐẦU TƯ THÔNG MINH TÍCH HỢP TRÍ TUỆ NHÂN TẠO (SMART FUND MANAGEMENT SYSTEM - SFMS)**

Giảng viên hướng dẫn : TS. Trần Văn Dũng *(Hoặc [Tên Giảng viên HD của bạn])*
Sinh viên thực hiện : Nguyễn Đức Hưng *(Hoặc [Tên Sinh viên của bạn])*
Lớp : CNTT3 – K62 *(Hoặc [Tên lớp])*
Mã sinh viên : 211242321 *(Hoặc [Mã SV])*

Hà Nội, 2026

---

## 2. Lời cam đoan

Tôi xin cam đoan đây là công trình nghiên cứu và phát triển phần mềm của riêng tôi, dưới sự hướng dẫn của TS. Trần Văn Dũng *(Hoặc [Tên GVHD])*. Các nội dung nghiên cứu, thiết kế kiến trúc hệ thống và kết quả triển khai tính năng trong đồ án này là trung thực và chưa từng được công bố trong bất kỳ công trình nào khác. Các tài liệu tham khảo, mã nguồn mở hoặc thư viện bên thứ ba (như ABP Framework, Next.js, FinBERT, FastAPI) đều được trích dẫn nguồn gốc rõ ràng.

Nếu có bất kỳ sự gian lận nào, tôi xin chịu hoàn toàn trách nhiệm trước Hội đồng bảo vệ và nhà trường.

**Sinh viên thực hiện**
*(Ký và ghi rõ họ tên)*

---

## 3. Lời cảm ơn

Lời đầu tiên, em xin gửi lời cảm ơn sâu sắc đến các thầy giáo, cô giáo của trường Đại học Giao thông Vận tải Hà Nội, đặc biệt là các thầy, cô giáo trong khoa Công Nghệ Thông Tin đã tận tình chỉ dạy, truyền đạt cho em những kiến thức nền tảng quý báu trong suốt quá trình học tập tại trường.

Đặc biệt, em xin gửi lời cảm ơn chân thành nhất đến TS. Trần Văn Dũng *(Hoặc [Tên GVHD])* - người đã trực tiếp định hướng, tạo điều kiện và hỗ trợ tận tình để em hoàn thành đề tài "Xây dựng Hệ thống Quản lý Quỹ đầu tư thông minh tích hợp Trí tuệ Nhân tạo (SFMS)". Những lời khuyên chuyên môn của thầy/cô đã giúp em vượt qua nhiều khó khăn trong việc áp dụng kiến trúc Microservices và các mô hình AI.

Mặc dù đã rất nỗ lực hoàn thiện đề tài, nhưng do thời gian cũng như kiến thức và kinh nghiệm thực tiễn còn nhiều hạn chế, đồ án chắc chắn không tránh khỏi những thiếu sót. Em rất mong nhận được sự quan tâm, đóng góp ý kiến từ hội đồng các thầy, cô giáo để đồ án có thể hoàn thiện hơn và ứng dụng tốt hơn trong thực tế.

Em xin chân thành cảm ơn!

Hà Nội, ngày ... tháng ... năm 2026
**Sinh viên thực hiện**

---

## 4. Danh mục các ký hiệu và chữ viết tắt

| Chữ viết tắt | Diễn giải tiếng Anh | Ý nghĩa tiếng Việt |
| :--- | :--- | :--- |
| **API** | Application Programming Interface | Giao diện lập trình ứng dụng |
| **CCQ** | Fund Certificate | Chứng chỉ quỹ |
| **eKYC** | Electronic Know Your Customer | Định danh khách hàng điện tử |
| **ETL** | Extract, Transform, Load | Trích xuất, Chuyển đổi, Tải dữ liệu |
| **JSON** | JavaScript Object Notation | Định dạng dữ liệu văn bản |
| **LLM** | Large Language Model | Mô hình ngôn ngữ lớn |
| **Microservices** | Microservices Architecture | Kiến trúc dịch vụ vi mô |
| **NAV** | Net Asset Value | Giá trị tài sản ròng |
| **NLP** | Natural Language Processing | Xử lý ngôn ngữ tự nhiên |
| **OIDC** | OpenID Connect | Giao thức xác thực bảo mật |
| **RAG** | Retrieval-Augmented Generation | Sinh văn bản tăng cường truy xuất (Dùng trong Chatbot AI) |
| **SFMS** | Smart Fund Management System | Hệ thống quản lý quỹ thông minh |
| **UI/UX** | User Interface / User Experience | Giao diện / Trải nghiệm người dùng |

---

## 5. Tóm tắt đồ án (Abstract)

Sự phát triển mạnh mẽ của thị trường tài chính và chứng khoán đòi hỏi các công ty quản lý quỹ phải chuyển đổi số toàn diện để xử lý khối lượng dữ liệu khổng lồ và đáp ứng nhu cầu giao dịch theo thời gian thực của nhà đầu tư. Đồ án **"Xây dựng Hệ thống Quản lý Quỹ đầu tư thông minh tích hợp Trí tuệ Nhân tạo (Smart Fund Management System - SFMS)"** được thực hiện nhằm mục đích giải quyết bài toán cốt lõi này.

Đồ án tập trung nghiên cứu và áp dụng **kiến trúc Microservices** tiên tiến để xây dựng một nền tảng quản lý quỹ toàn diện. Hệ thống phân chia thành nhiều dịch vụ độc lập như Quản lý định danh (Identity/eKYC), Kế toán tính toán giá trị tài sản ròng (NAV), Quản lý danh mục và Cổng API trung tâm (API Gateway), giúp đảm bảo khả năng mở rộng và độ tin cậy cao. Phần Backend Core được phát triển với **.NET 10 (ABP Framework, Minimal APIs)**, kết hợp cùng giao diện Frontend hiện đại **Next.js 16**.

Đặc biệt, điểm nhấn của đồ án là việc nghiên cứu và đưa **Trí tuệ Nhân tạo (AI)** vào các nghiệp vụ tài chính. Đồ án sử dụng **Python (FastAPI)** để xây dựng phân hệ AI Intelligence độc lập, bao gồm:
1. **Financial RAG**: Hệ thống truy xuất và sinh câu trả lời tự động dựa trên tài liệu báo cáo quỹ phức tạp.
2. **Sentiment Analysis**: Phân tích cảm xúc thị trường từ dữ liệu tin tức sử dụng mô hình FinBERT.
3. **Predictive Analytics & Price Forecasting**: Cung cấp dự báo dòng tiền và xu hướng giá tài sản.

Kết quả, đồ án đã triển khai thành công một hệ thống quản lý quỹ hiện đại, không chỉ số hóa hoàn toàn quy trình mở tài khoản qua eKYC và tự động hóa quy trình nghiệp vụ tính NAV, mà còn tận dụng AI để hỗ trợ đưa ra các quyết định đầu tư thông minh, mang lại tính ứng dụng thực tiễn cao cho lĩnh vực công nghệ tài chính (Fintech).
