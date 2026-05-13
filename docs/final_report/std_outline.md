**OUTLINE tiêu chuẩn chi tiết cho FINAL REPORT**

### PHẦN THỦ TỤC (PRELIMINARIES)

1. **Trang bìa & Bìa phụ** (Theo mẫu của trường).
2. **Lời cam đoan:** Khẳng định tính trung thực và duy nhất của sản phẩm.
3. **Lời cảm ơn:** Cảm ơn giảng viên hướng dẫn (GVHD), nhà trường và gia đình.
4. **Danh mục các ký hiệu và chữ viết tắt:** (Ví dụ: API, RPA, EF Core, UI/UX...).
5. **Danh mục bảng biểu.**
6. **Danh mục hình vẽ.**
7. **Tóm tắt đồ án (Abstract):** Viết ngắn gọn (khoảng 1/2 đến 1 trang) về mục tiêu, công nghệ và kết quả chính.

---

### CHƯƠNG 1: MỞ ĐẦU (INTRODUCTION)

**1.1. Lý do chọn đề tài:** \* Nêu vấn đề thực tiễn (Ví dụ: Nhu cầu giải trí game 2D hoặc khó khăn trong quản lý giá thuê phòng thủ công).

- Tính cấp thiết và ý nghĩa của việc giải quyết vấn đề bằng công nghệ.
  **1.2. Mục tiêu của đề tài:** \* Mục tiêu về sản phẩm (Xây dựng thành công ứng dụng/game).
- Mục tiêu về kỹ thuật (Làm chủ công nghệ .NET, Unity, RPA, Design Patterns...).
  **1.3. Đối tượng và phạm vi nghiên cứu:** \* Đối tượng: Người chơi game hoặc chủ trọ/người thuê phòng.
- Phạm vi: Các tính năng cốt lõi sẽ thực hiện (và những gì chưa thực hiện).
  **1.4. Phương pháp nghiên cứu:** \* Phương pháp thu thập dữ liệu, khảo sát thực tế.
- Phương pháp xây dựng phần mềm (Mô hình Incremental, Agile...).

---

### CHƯƠNG 2: CƠ SỞ LÝ THUYẾT (THEORETICAL BACKGROUND)

_Đây là phần quan trọng minh chứng cho kiến thức nền tảng của kỹ sư._

**2.1. Tổng quan về lĩnh vực:** (Game Development hoặc Web Automation/E-commerce).
**2.2. Công nghệ phát triển chính:** \* Ngôn ngữ lập trình (C#, JavaScript).

- Framework/Engine (Unity cho Game; .NET Core, VueJS cho Web).
  **2.3. Cơ sở dữ liệu và lưu trữ:** \* SQL Server, Entity Framework Core.
- Dữ liệu phi cấu trúc (JSON, ScriptableObject).
  **2.4. Các công nghệ bổ trợ:** \* RPA (Robotic Process Automation) - Công cụ akaBot.
- Cơ chế Chunk Loading (đối với Game).
  **2.5. Các mẫu thiết kế (Design Patterns):** \* Giải thích lý do và cách áp dụng: Singleton, Factory, Strategy, Visitor....

---

### CHƯƠNG 3: PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG (ANALYSIS & DESIGN)

**3.1. Phân tích yêu cầu:** \* **Yêu cầu chức năng:** Mô tả chi tiết các module (Quản lý phòng, Tự động điều chỉnh giá, Chiến đấu, Nâng cấp nhân vật...).

- **Yêu cầu phi chức năng:** Hiệu năng, bảo mật, tính sẵn sàng.
  **3.2. Đặc tả Use Case:** \* Biểu đồ Use Case tổng quát.
- Đặc tả chi tiết các Use Case quan trọng (đăng nhập, duyệt đơn, đánh Boss...).
  **3.3. Thiết kế luồng xử lý (Activity/Sequence Diagrams):** \* Biểu đồ hoạt động (Activity Diagram) cho logic nghiệp vụ.
- Biểu đồ trình tự (Sequence Diagram) để thể hiện sự tương tác giữa các Objects/Components.
  **3.4. Thiết kế cơ sở dữ liệu:** \* Sơ đồ thực thể - liên kết (ERD).
- Thiết kế các bảng dữ liệu chi tiết (Physical Schema).
  **3.5. Kiến trúc hệ thống:** \* Sơ đồ kiến trúc (Client-Server, MVC hoặc kiến trúc lớp trong Unity).

---

### CHƯƠNG 4: CÀI ĐẶT VÀ THỬ NGHIỆM (IMPLEMENTATION & TESTING)

**4.1. Môi trường triển khai:** _ Cấu hình phần cứng, phần mềm (Visual Studio, Unity Editor, SQL Management Studio).
**4.2. Cài đặt các chức năng chính:** _ Mô tả các đoạn mã (Code Snippets) quan trọng và giải thích logic xử lý.

- Cài đặt giao diện người dùng (UI/UX) - Hình ảnh minh họa các màn hình chức năng.
  **4.3. Kịch bản kiểm thử (Testing):** \* Kiểm thử đơn vị (Unit Test).
- Kiểm thử tích hợp (Integration Test).
- Bảng kết quả kiểm thử (Test Case ID, Input, Expected Result, Actual Result, Status).

---

### CHƯƠNG 5: ĐÁNH GIÁ VÀ KẾT LUẬN (EVALUATION & CONCLUSION)

**5.1. Kết quả đạt được:** \* Về mặt kỹ thuật: Những gì đã hoàn thành theo mục tiêu ban đầu.

- Về mặt cá nhân: Những kiến thức và kỹ năng đã tích lũy được.
  **5.2. Hạn chế của đồ án:** _ Những lỗi chưa fix, tính năng chưa tối ưu (Ví dụ: Hiệu năng AI, bảo mật dữ liệu RPA...).
  **5.3. Hướng phát triển tương lai:** _ Nâng cấp công nghệ, mở rộng quy mô hệ thống hoặc phát hành thị trường.

---

### TÀI LIỆU THAM KHẢO & PHỤ LỤC

- **Tài liệu tham khảo:** Trích dẫn theo chuẩn (IEEE hoặc Harvard) các sách, website, docs công nghệ đã sử dụng.
- **Phụ lục (nếu có):** Hướng dẫn cài đặt, các đoạn mã nguồn dài hoặc dữ liệu khảo sát.

### Lưu ý cho sinh viên kỹ sư:

Sự khác biệt lớn nhất giữa báo cáo của Nguyễn Đức Hưng và Vũ Phúc Văn nằm ở **tính ứng dụng thực tế và quy trình nghiệp vụ**. Đối với một Kỹ sư CNTT, bạn nên chú trọng vào:

1. **Sequence Diagram:** Phải có để thể hiện khả năng thiết kế hệ thống logic.
2. **Tối ưu hóa:** Luôn có một phần nói về việc bạn đã tối ưu cái gì (tốc độ xử lý của Bot, FPS của Game, hoặc truy vấn SQL).
3. **Công cụ hiện đại:** Đề cập đến các công cụ quản lý mã nguồn (Git/GitHub) hoặc quy trình CI/CD nếu có.
