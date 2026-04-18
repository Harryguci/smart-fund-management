Dưới đây là bản phân tích đặc tả chi tiết và sơ đồ luồng hoạt động (Activity Flow) cho **UC1 - Tính toán NAV tự động (Automated NAV Calculation)**. 

Đây là một trong những Use-case quan trọng nhất của phân hệ Kế toán & Định giá, đòi hỏi tốc độ xử lý và độ chính xác tuyệt đối từ Backend Core của hệ thống SFMS.

### 1. Đặc tả chi tiết Use-case 1 (UC1): Tính toán NAV tự động

| Thuộc tính | Mô tả chi tiết |
| :--- | :--- |
| **Tên Use-case** | Tính toán Giá trị Tài sản Ròng (NAV) tự động. |
| **Mã UC** | UC1 |
| **Tác nhân (Actor)** | **Chuyên viên (Kế toán quỹ / Vận hành quỹ):** Người kích hoạt và kiểm tra. |
| **Mục đích (Goal)** | Tự động hóa việc tính toán Giá trị Tài sản Ròng (NAV) trên mỗi Chứng chỉ quỹ (CCQ) của ngày giao dịch hiện tại với tốc độ cao, thay thế cho việc tính toán thủ công. |
| **Điều kiện tiên quyết** | 1. Chuyên viên đã đăng nhập vào SFMS với phân quyền Kế toán/Vận hành.<br>2. Dữ liệu thị trường (giá đóng cửa của cổ phiếu, trái phiếu) đã được cập nhật hoặc cache đầy đủ vào hệ thống (thông qua Redis/PostgreSQL).<br>3. Số liệu về Tổng số lượng CCQ đang lưu hành và các bút toán hạch toán thu/chi trong ngày đã được chốt. |
| **Luồng sự kiện chính** | **Bước 1:** Chuyên viên truy cập vào màn hình "Kế toán & Định giá (NAV)" trên Dashboard.<br>**Bước 2:** Chuyên viên chọn ngày giao dịch cần tính toán và nhấn nút "Tính toán NAV".<br>**Bước 3:** Hệ thống (Backend .NET 10.0) truy xuất cơ sở dữ liệu để tổng hợp **Tổng tài sản** (bao gồm giá trị danh mục đầu tư theo giá thị trường mới nhất, tiền mặt, và các khoản phải thu).<br>**Bước 4:** Hệ thống tổng hợp **Tổng nợ phải trả** (chi phí vận hành quỹ, thuế, phí quản lý, các khoản phải trả khác).<br>**Bước 5:** Core .NET thực hiện thuật toán: `(Tổng tài sản - Tổng nợ) / Tổng số lượng CCQ đang lưu hành`.<br>**Bước 6:** Hệ thống hiển thị kết quả tính toán NAV sơ bộ chi tiết trên màn hình dạng lưới dữ liệu (spreadsheet-like).<br>**Bước 7:** Chuyên viên kiểm tra lướt qua, nhấn "Lưu kết quả sơ bộ". |
| **Luồng thay thế / Ngoại lệ** | - **A1. Thiếu dữ liệu thị trường:** Nếu hệ thống không lấy được giá đóng cửa của một vài mã cổ phiếu trong danh mục, quá trình tính toán dừng lại. Hệ thống hiển thị cảnh báo đỏ trên UI yêu cầu chuyên viên đồng bộ lại giá thị trường hoặc nhập tay.<br>- **A2. Quỹ mới thành lập (Chưa có CCQ):** Mẫu số bằng 0. Hệ thống tự động gán giá trị NAV ban đầu theo mệnh giá (Ví dụ: 10,000 VNĐ/CCQ) dựa trên thiết lập của quỹ. |
| **Hậu điều kiện** | Kết quả NAV sơ bộ được lưu vào cơ sở dữ liệu PostgreSQL. Trạng thái của kỳ tính toán chuyển sang "Chờ đối chiếu" (Sẵn sàng cho UC2 - Đối chiếu với Ngân hàng giám sát). |

---

### 2. Sơ đồ Luồng hoạt động (Activity Diagram cho UC1)

Sơ đồ dưới đây mô tả sự tương tác tuần tự giữa **Chuyên viên (Frontend React.js)** và **Hệ thống SFMS (Backend .NET 10.0 & Database)** trong quá trình thực thi UC1.

```text
       CHUYÊN VIÊN (User/Frontend)                     HỆ THỐNG SFMS (Backend & DB)
      ─────────────────────────────                   ──────────────────────────────
                   │                                                │
  [Truy cập màn hình tính toán NAV]                                 │
                   │                                                │
                   ▼                                                │
  [Chọn Ngày giao dịch & Nhấn nút] ────────(Gửi Request)─────────>  │
  [      "Chạy tính toán NAV"    ]                                  ▼
                   │                              [Kiểm tra tính toàn vẹn dữ liệu đầu vào]
                   │                              (Giá thị trường, Số lượng CCQ, Thu/Chi)
                   │                                                │
                   │                                   ┌────────────┴────────────┐
                   │                                   │                         │
                   │                             [Dữ liệu Hợp lệ]          [Thiếu Dữ liệu]
                   │                                   │                         │
                   │                                   ▼                         ▼
                   │                      [Tổng hợp Tổng Tài Sản (A)]    [Trả về thông báo lỗi]
                   │                      [Tổng hợp Tổng Nợ (B)     ]            │
                   │                      [Lấy Tổng CCQ lưu hành (C)]            │
                   │                                   │                         │
                   │                                   ▼                         │
                   │                     [Core .NET chạy thuật toán:]            │
                   │                     [ NAV/CCQ = (A - B) / C    ]            │
                   │                                   │                         │
                   │                                   ▼                         │
  [Xem kết quả tính toán chi tiết]<──────(Trả về KQ tính toán)──────             │
  [hiển thị trên Data Grid       ]                                               │
                   │                                                             │
                   ▼                                                             │
  [Kiểm tra & Nhấn "Lưu kết quả" ] ────────(Gửi lệnh Save)─────────>             │
                   │                                                │            │
                   │                                                ▼            ▼
                   │                          [Lưu trạng thái NAV sơ bộ vào PostgreSQL]
                   │                          [Cập nhật trạng thái "Chờ đối chiếu"    ]
                   │                                                │
                   ▼                                                ▼
           (Kết thúc UC1)                                     (Hoàn tất xử lý)
           Chuyển sang UC2
```

**Tóm tắt giá trị mang lại:**
Bằng việc đưa UC1 vào hệ thống SFMS, những công việc trước đây Kế toán quỹ phải làm thủ công trên các file Excel khổng lồ giờ đây được tự động hóa hoàn toàn bằng sức mạnh tính toán của .NET Core. Điều này không chỉ triệt tiêu sai sót do con người (human error) mà còn rút ngắn thời gian chuẩn bị số liệu chỉ còn vài giây, giúp chuyên viên có nhiều thời gian hơn để tập trung vào bước **Đối chiếu (UC2)** với Ngân hàng giám sát nhằm bảo vệ tính minh bạch.