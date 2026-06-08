# Phân Tích Tính Năng Quản Lý NAV (NAV Calculation & Accounting)

Tài liệu này phân tích chi tiết quy trình tính toán Giá trị tài sản ròng (Net Asset Value - NAV) của các quỹ đầu tư, cơ chế hoạch toán tài sản/nợ phải trả và luồng xuất báo cáo báo cáo tài chính của hệ thống SmartFund.

---

## 1. Tổng Quan Luồng Đi Của Dữ Liệu (Mermaid Sơ Đồ Luồng)

Quy trình tính toán NAV thu thập dữ liệu giá trị tài sản từ danh mục đầu tư hiện tại (Portfolio Valuation), số dư tiền mặt của quỹ và các khoản nợ phải trả (Accrued Liabilities) để đưa ra định giá chính xác trên mỗi đơn vị chứng chỉ quỹ.

```mermaid
sequenceDiagram
    autonumber
    actor Specialist as Chuyên viên kế toán (Specialist / accountant)
    participant FE as Frontend (Next.js & Ant Design)
    participant BE as Backend API (Accounting Service)
    participant Portfolio as Portfolio Service
    participant FundBalance as Fund Balance Service
    participant DB as Cơ sở dữ liệu (Database)

    Specialist->>FE: Chọn ngày giao dịch (Trading Date) & Quỹ đầu tư (Fund Code)
    Specialist->>FE: Bấm nút "Tính toán NAV" (Calculate NAV)
    FE->>BE: POST /api/accounting/nav/calculate (CalculateNavRequest)

    Note over BE,Portfolio: 1. ĐỊNH GIÁ TÀI SẢN (ASSET VALUATION)
    BE->>Portfolio: Lấy giá trị danh mục đầu tư thực tế tại ngày giao dịch
    Portfolio-->>BE: Trả về Tổng giá trị chứng khoán nắm giữ (Market Value)
    BE->>BE: Cộng số dư tiền mặt hiện tại của Quỹ (Cash Balance)
    BE->>BE: Tổng tài sản (Total Assets) = Market Value + Cash Balance

    Note over BE,FundBalance: 2. HẠCH TOÁN NỢ PHẢI TRẢ (LIABILITIES)
    BE->>BE: Tính toán các khoản nợ dồn tích (Accrued Management Fees, Brokerage Fees, Taxes...)
    BE->>BE: Tổng nợ phải trả (Total Liabilities)

    Note over BE,FundBalance: 3. TÍNH TOÁN NAV TRÊN MỖI CHỨNG CHỈ QUỸ
    BE->>BE: Tính giá trị tài sản ròng (Net Asset Value) = Total Assets - Total Liabilities
    BE->>FundBalance: Lấy số lượng chứng chỉ quỹ đang lưu hành (Outstanding Shares)
    FundBalance-->>BE: Trả về số lượng CCQ đang lưu hành
    BE->>BE: NAV per Share = Net Asset Value / Outstanding Shares
    
    BE->>DB: Lưu kết quả tính toán vào bảng nav_calculation_runs (Status: Completed)
    BE-->>FE: Trả về NavCalculationDto (Tổng tài sản, Nợ, NAV, NAV/CCQ)
    FE-->>Specialist: Hiển thị kết quả tính toán thành công trực quan

    Note over Specialist,BE: 4. XUẤT BÁO CÁO TÀI CHÍNH NAV
    Specialist->>FE: Chọn Quỹ & Khoảng thời gian, click "Export" (PDF/Excel)
    FE->>BE: GET /api/accounting/nav/export?fundCode=...&format=pdf
    BE->>DB: Lấy lịch sử biến động NAV của Quỹ trong kỳ
    DB-->>BE: Trả về dữ liệu
    BE->>BE: Sinh file PDF/Excel báo cáo NAV chính thức
    BE-->>FE: Trả về File Blob (Binary)
    FE->>Specialist: Tự động tải xuống tệp báo cáo thành công
```

---

## 2. Chi Tiết Các Bước Thực Hiện & Code References

### 1. Kích hoạt tính toán NAV (Trang `/admin/accounting/nav`)
* **Frontend**: Màn hình kế toán tại [AccountingNavPage](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28admin%29/admin/accounting/nav/page.tsx).
* **Luồng xử lý**:
  * Chuyên viên kế toán chọn ngày giao dịch (`tradingDate` - mặc định là ngày hôm nay) và chọn Quỹ đầu tư tương ứng (`fundCode`).
  * Gọi API `calculateNav` ([accounting.ts](file:///D:/Source/SmartFund/smartfund-frontend/src/lib/api/accounting.ts#L41-L50)) gửi request POST đến **`/api/accounting/nav/calculate`**.

### 2. Thuật toán Tính toán NAV (Backend)
Công thức toán học được Backend thực thi để tính toán NAV trên mỗi đơn vị quỹ:

$$\text{Net Asset Value (NAV)} = \text{Total Assets} - \text{Total Liabilities}$$

Trong đó:
* **Total Assets (Tổng tài sản)**:
  * Tổng giá trị danh mục đầu tư (Số lượng cổ phiếu nắm giữ $\times$ Giá khớp lệnh thực tế cuối ngày giao dịch).
  * Số dư tiền mặt hiện tại trong tài khoản ngân hàng và tài khoản ký quỹ của quỹ đầu tư.
  * Các khoản phải thu (Cổ tức chưa về, tiền bán chứng khoán chờ về).
* **Total Liabilities (Tổng nợ phải trả)**:
  * Phí quản lý dồn tích trả cho công ty quản lý quỹ (Management Fee).
  * Phí giám sát trả cho ngân hàng giám sát (Custodian Fee).
  * Các chi phí giao dịch phát sinh dồn tích chưa thanh toán.
* **NAV trên mỗi đơn vị (NAV per Share)**:
  * Chia Giá trị tài sản ròng (NAV) cho tổng số lượng chứng chỉ quỹ đang lưu hành (`outstandingShares`).
  * Kết quả này là giá trị tham chiếu chính thức để Investor thực hiện mua/bán trong phiên giao dịch tiếp theo.

### 3. Xuất báo cáo tài chính & Lịch sử đối soát
* **Lịch sử tính toán**: Danh sách các lần chạy tính toán NAV hiển thị qua hook `getNavResults` gọi API **`GET /api/accounting/nav/results`**.
* **Xuất báo cáo (Export)**:
  * Hệ thống cho phép xuất báo cáo NAV ra các định dạng **PDF** hoặc **Excel** (`ExportFormat`) thông qua hàm `exportNavReport` ([funds.ts](file:///D:/Source/SmartFund/smartfund-frontend/src/lib/api/admin/funds.ts)).
  * Gọi API: **`/api/accounting/nav/export`** truyền kèm tham số `fundCode`, `format` và khoảng thời gian (`exportFromDate` - `exportToDate`).
  * Sử dụng hàm tiện ích `downloadBlob` ([export-utils.ts](file:///D:/Source/SmartFund/smartfund-frontend/src/lib/export-utils.ts)) để tự động kích hoạt tải xuống tệp trên trình duyệt của người dùng.

---

## 3. Các API Endpoints liên quan

| Method | Endpoint | Mô tả |
| :--- | :--- | :--- |
| **POST** | `/api/accounting/nav/calculate` | Kích hoạt tác vụ tính toán NAV cho một quỹ tại ngày giao dịch cụ thể |
| **GET** | `/api/accounting/nav/results` | Lấy danh sách lịch sử các lần chạy tính toán NAV (hỗ trợ phân trang và lọc) |
| **GET** | `/api/accounting/nav/export` | Xuất báo cáo biến động NAV định kỳ dưới dạng file PDF/Excel |

---

## 4. Câu Hỏi Thường Gặp (FAQ) & Kịch Bản Phản Biện Dự Án

Dưới đây là các câu hỏi thường gặp liên quan đến nghiệp vụ kế toán quỹ, dồn tích chi phí và xác định giá trị tài sản ròng phục vụ phản biện:

### Q1: Tại sao không tính toán NAV thời gian thực (Real-time NAV) liên tục trong ngày mà phải tính định kỳ vào cuối ngày giao dịch (sau giờ đóng cửa)?
* **Trả lời**: 
  1. **Độ biến động ảo**: Trong phiên giao dịch, giá khớp lệnh (Bid/Ask) của các cổ phiếu trong danh mục thay đổi liên tục từng giây. Nếu tính toán NAV real-time, giá trị NAV/CCQ sẽ biến động liên tục, không thể dùng làm giá trị giao dịch chính thức cho nhà đầu tư nạp/rút.
  2. **Quy tắc kế toán**: NAV của quỹ đầu tư phải phản ánh chính xác trạng thái tài sản theo giá đóng cửa chính thức (Close Price / Mark-to-Market) của ngày giao dịch đó sau khi sàn HOSE/HNX kết thúc phiên khớp lệnh định kỳ đóng cửa (ATC).
  3. **Đồng bộ chi phí**: Nhiều khoản nợ phải trả, phí dồn tích (phí quản lý, phí giám sát) và các giao dịch chuyển khoản ngân hàng chỉ được chốt sổ và hoạch toán đầy đủ sau khi kết thúc ngày làm việc. Do đó, NAV được tính toán một lần duy nhất vào cuối ngày để đảm bảo tính chính xác và pháp lý.

### Q2: Cơ chế trích trước chi phí dồn tích (Accrued Liabilities) như Phí quản lý (Management Fee) và Phí giám sát (Custodian Fee) được tính toán như thế nào hàng ngày để tránh NAV bị sụt giảm đột ngột vào cuối năm?
* **Trả lời**: Hệ thống áp dụng phương pháp kế toán dồn tích (Accrual Accounting):
  * Mặc dù các khoản phí quản lý quỹ (ví dụ 1.5%/năm) và phí ngân hàng giám sát (ví dụ 0.2%/năm) thường được thanh toán theo quý hoặc năm, nhưng Backend sẽ thực hiện **trích trước chi phí hàng ngày** (bằng cách lấy tỷ lệ phần trăm năm chia cho 365 ngày tương ứng và nhân với NAV của ngày hôm đó).
  * Khoản phí trích trước này được đưa vào mục **Total Liabilities (Tổng nợ phải trả)** trong lần tính toán NAV cuối ngày. Điều này đảm bảo chi phí được phân bổ đều đặn mỗi ngày, giúp đồ thị NAV/CCQ biến động mịn (smooth) và phản ánh đúng giá trị thực tế, bảo vệ quyền lợi của các nhà đầu tư gia nhập hoặc rút lui ở bất kỳ thời điểm nào trong năm.

### Q3: Các khoản tiền bán chứng khoán chưa về tài khoản (giao dịch T+2) hoặc cổ tức bằng tiền mặt đã chốt quyền nhưng chưa được chi trả được hoạch toán vào tài sản (Total Assets) thế nào?
* **Trả lời**: Hệ thống hoạch toán theo ngày giao dịch (Trade Date Accounting) thay vì ngày thanh toán (Settlement Date Accounting):
  * Khi quỹ bán cổ phiếu thành công tại ngày T, mặc dù tiền mặt thực tế phải đến ngày T+2 mới về tài khoản ngân hàng, hệ thống kế toán đã ghi nhận một khoản **Phải thu từ bán chứng khoán** (Receivables from sales of investment) nằm trong mục **Total Assets** ngay tại ngày T (T+0).
  * Đối với cổ tức bằng tiền mặt, ngay tại ngày giao dịch không hưởng quyền (Ex-dividend Date), hệ thống sẽ ghi giảm giá trị cổ phiếu tương ứng và ghi tăng một khoản **Phải thu cổ tức** (Dividend Receivables) trong danh mục tài sản, đảm bảo tổng giá trị tài sản ròng NAV không bị sụt giảm ảo do chênh lệch kỹ thuật của ngày chốt quyền.

