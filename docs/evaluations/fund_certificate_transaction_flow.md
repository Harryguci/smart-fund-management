# Phân Tích Luồng Giao Dịch Chứng Chỉ Quỹ (Fund Certificate Transaction Flow)

Tài liệu này phân tích chi tiết quy trình giao dịch chứng chỉ quỹ (Mua/Phát hành - Issuance và Bán/Thu hồi - Redemption) giữa hai vai trò chính: Nhà đầu tư (Investor) và Chuyên viên quản lý (Specialist) trên hệ thống SmartFund.

---

## 1. Tổng Quan Luồng Đi Của Dữ Liệu (Mermaid Sơ Đồ Luồng)

Quy trình giao dịch chứng chỉ quỹ được quản lý thông qua cơ chế vòng đời yêu cầu (Request State Workflow) gồm 4 trạng thái chính: `Submitted` $\rightarrow$ `Approved` (hoặc `Rejected`) $\rightarrow$ `Executed`.

```mermaid
sequenceDiagram
    autonumber
    actor Investor as Nhà đầu tư (Investor)
    actor Specialist as Chuyên viên (Specialist)
    participant FE as Frontend (Next.js)
    participant BE as Backend API (Fund Balance Service)
    participant DB as Cơ sở dữ liệu (Database)

    Note over Investor,BE: PHẦN 1: INVESTOR TẠO YÊU CẦU GIAO DỊCH
    Investor->>FE: Truy cập /certificates/request, chọn Loại (Mua/Bán), Quỹ, Số lượng
    FE->>FE: Tính toán Giá trị tạm tính (Units * NAV của quỹ)
    Investor->>FE: Xác nhận thông tin và bấm gửi yêu cầu
    FE->>BE: POST /api/fund-balance/v1/certificates/requests (InvestorCertificateRequestSubmit)
    Note over BE: Khởi tạo yêu cầu giao dịch<br/>Trạng thái mặc định: Submitted
    BE->>DB: Lưu thông tin yêu cầu giao dịch
    BE-->>FE: Trả về chi tiết yêu cầu đã tạo (Status: Submitted)
    FE-->>Investor: Hiển thị thông báo gửi yêu cầu thành công

    Note over Specialist,BE: PHẦN 2: SPECIALIST DUYỆT VÀ THỰC THI GIAO DỊCH
    Specialist->>FE: Truy cập /admin/funds/certificates
    loop Polling mỗi 5 giây (nếu có pending request)
        FE->>BE: GET /api/fund-balance/v1/admin/certificates/requests
        BE->>DB: Lấy danh sách yêu cầu
        DB-->>BE: Trả về danh sách
        BE-->>FE: Hiển thị lên Bảng quản trị
    end

    alt Lựa chọn 1: Từ chối yêu cầu (Reject)
        Specialist->>FE: Nhập lý do từ chối & click "Từ chối" (Reject)
        FE->>BE: POST /api/fund-balance/v1/admin/certificates/requests/{id}/reject
        BE->>DB: Cập nhật trạng thái = Rejected, lưu lý do
        BE-->>FE: Trả về trạng thái Rejected
    else Lựa chọn 2: Phê duyệt (Approve) & Thực thi (Execute)
        Specialist->>FE: Nhập ghi chú & click "Phê duyệt" (Approve)
        FE->>BE: POST /api/fund-balance/v1/admin/certificates/requests/{id}/approve
        BE->>DB: Cập nhật trạng thái = Approved
        BE-->>FE: Trả về trạng thái Approved

        Specialist->>FE: Kiểm tra đối soát tiền nạp & click "Thực thi" (Execute)
        FE->>BE: POST /api/fund-balance/v1/admin/certificates/requests/{id}/execute
        Note over BE: Thực hiện cập nhật số dư thực tế:<br/>- Mua (Issuance): Cộng unitsBalance của Investor<br/>- Bán (Redemption): Trừ unitsBalance của Investor
        BE->>DB: Cập nhật trạng thái = Executed & Ghi nhận biến động số dư (Movement)
        BE-->>FE: Trả về trạng thái Executed (Hoàn tất giao dịch)
        FE->>FE: Invalidate cache ví & chứng chỉ quỹ của Investor
        FE-->>Specialist: Hiển thị thông báo thực thi thành công
    end
```

---

## 2. Chi Tiết Các Bước Thực Hiện & Code References

### 1. Vai trò Investor: Đăng ký giao dịch mua/bán chứng chỉ quỹ
* **Trang giao diện**: Màn hình tạo yêu cầu tại `/certificates/request` ([request/page.tsx](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28protected%29/certificates/request/page.tsx)).
* **Cơ chế tính giá**:
  * Khi Investor nhập số lượng chứng chỉ quỹ (`units`), Frontend lấy NAV hiện tại của quỹ (`selectedFundSummary.nav`) nhân với số lượng để ra giá trị tạm tính (`calculatedAmount`).
* **Đăng ký yêu cầu**:
  * Khi bấm **Submit**, hook `useSubmitInvestorCertificateRequest` ([use-investor-balances.ts](file:///D:/Source/SmartFund/smartfund-frontend/src/features/investor/queries/use-investor-balances.ts#L119-L130)) được gọi.
  * API gửi request POST: **`/api/fund-balance/v1/certificates/requests`** bằng hàm `submitInvestorCertificateRequest` ([investor-balances.ts](file:///D:/Source/SmartFund/smartfund-frontend/src/lib/api/investor-balances.ts#L142-L156)).
  * Trường `type` được ánh xạ thành `1` đối với `Issuance` (Mua) và `2` đối với `Redemption` (Bán).

### 2. Vai trò Specialist: Quản lý và xử lý vòng đời yêu cầu
* **Trang giao diện**: Quản lý chứng chỉ quỹ tại `/admin/funds/certificates` ([certificates/page.tsx](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28admin%29/admin/funds/certificates/page.tsx)).
* **Đồng bộ trạng thái (Polling)**:
  * Trang quản trị sử dụng hook `useAdminCertificateRequests` ([use-fund-certificates.ts](file:///D:/Source/SmartFund/smartfund-frontend/src/features/admin-ops/queries/use-fund-certificates.ts#L20-L35)) để truy vấn danh sách yêu cầu.
  * Tần suất Polling thông minh: Hệ thống tự động polling mỗi **5 giây** nếu danh sách có yêu cầu đang ở trạng thái chờ xử lý (`Submitted` hoặc `Approved`), ngược lại sẽ giãn cách ra **15 giây** để giảm tải hệ thống.
* **Xử lý Quy trình Duyệt (Workflow Decision)**:
  * **Approve (Phê duyệt)**: Specialist duyệt thông tin và ghi chú, gọi API `approveCertificateRequest` chuyển trạng thái yêu cầu từ `Submitted` sang `Approved`.
  * **Reject (Từ chối)**: Nếu yêu cầu không hợp lệ hoặc không khớp thông tin chuyển khoản thực tế, Specialist điền lý do từ chối và gọi API `rejectCertificateRequest` chuyển trạng thái yêu cầu sang `Rejected` (đóng luồng).
  * **Execute (Thực thi)**: Sau khi đã được duyệt (`Approved`), Specialist bấm nút thực thi gọi API `executeCertificateRequest`. Đây là bước thực hiện các nghiệp vụ thay đổi số dư thực tế trên sổ cái của Backend (cộng hoặc trừ số lượng chứng chỉ quỹ `unitsBalance` của Investor) và tạo ra bản ghi biến động số dư (`Movement`).

### 3. Công cụ đối soát và thống kê dành cho Specialist
* **Bảng cơ cấu sở hữu (Cap Table)**: Cho phép Specialist xem tỷ lệ sở hữu quỹ của từng nhà đầu tư thông qua truy vấn `useFundCertificateCapTable`. Dữ liệu này có thể được xuất ra file CSV bằng hàm `downloadCapTableCsv`.
* **Đối soát sổ cái (Ledger Reconciliation)**: Hook `useCertificateLedgerReconciliation` gọi API đối soát nhằm phát hiện các sai lệch giữa tổng số dư chứng chỉ quỹ thực tế và lịch sử giao dịch được lưu trong DB, đảm bảo tính toàn vẹn tài chính.

---

## 3. Các API Endpoints liên quan

| Method | Endpoint | Vai trò | Mô tả |
| :--- | :--- | :--- | :--- |
| **POST** | `/api/fund-balance/v1/certificates/requests` | Investor | Đăng ký yêu cầu mua/bán chứng chỉ quỹ mới |
| **GET** | `/api/fund-balance/v1/admin/certificates/requests` | Specialist | Lấy danh sách toàn bộ yêu cầu giao dịch |
| **POST** | `/api/fund-balance/v1/admin/certificates/requests/{id}/approve` | Specialist | Phê duyệt yêu cầu giao dịch chờ duyệt |
| **POST** | `/api/fund-balance/v1/admin/certificates/requests/{id}/reject` | Specialist | Từ chối yêu cầu giao dịch |
| **POST** | `/api/fund-balance/v1/admin/certificates/requests/{id}/execute` | Specialist | Thực thi giao dịch đã được phê duyệt, cập nhật số dư ví chứng chỉ quỹ |
| **GET** | `/api/fund-balance/v1/admin/certificates/reconciliation` | Specialist | Chạy tác vụ đối soát số dư và sổ cái giao dịch |

---

## 4. Câu Hỏi Thường Gặp (FAQ) & Kịch Bản Phản Biện Dự Án

Dưới đây là các câu hỏi thường gặp liên quan đến bảo mật, kiểm soát rủi ro và nghiệp vụ trong luồng giao dịch chứng chỉ quỹ phục vụ phản biện:

### Q1: Tại sao quy trình phê duyệt (`Approve`) và thực thi (`Execute`) lại được chia làm 2 bước riêng biệt thay vì tích hợp chung thành 1 nút bấm?
* **Trả lời**: Thiết kế này tuân thủ nguyên tắc **Kiểm soát kép (Four-Eyes Principle / Maker-Checker)** bắt buộc trong các hệ thống tài chính và quản lý quỹ:
  * **Bước Approve (Phê duyệt)**: Nhằm xác nhận tính hợp lệ về mặt hồ sơ và pháp lý (Ví dụ: Chuyên viên đối soát đã xác nhận tiền nạp của Investor đã thực sự vào tài khoản ngân hàng của quỹ).
  * **Bước Execute (Thực thi)**: Là bước trực tiếp can thiệp thay đổi số dư tài khoản trên sổ cái hệ thống. Việc tách rời giúp ngăn chặn lỗi vô tình click đúp, hoặc cho phép một kiểm soát viên cấp cao hơn (Checker) thực thi giao dịch sau khi chuyên viên vận hành (Maker) duyệt hồ sơ, giảm thiểu rủi ro gian lận hoặc sai sót vận hành nội bộ.

### Q2: Điều gì xảy ra nếu Investor tạo nhiều yêu cầu bán chứng chỉ quỹ (Redemption) vượt quá số dư thực tế họ đang sở hữu (Double-Spending)?
* **Trả lời**: Backend áp dụng kiểm tra số dư hai lớp (Double validation):
  1. **Lúc tạo yêu cầu (Submit)**: Frontend và Backend kiểm tra `unitsBalance` hiện tại của Investor. Nếu số lượng yêu cầu bán lớn hơn số lượng đang sở hữu, hệ thống sẽ từ chối tạo yêu cầu.
  2. **Lúc thực thi giao dịch (Execute)**: Tại thời điểm Specialist bấm nút *Execute*, Backend sẽ truy vấn và khóa tạm thời (Lock) số dư thực tế tại cơ sở dữ liệu để thực hiện trừ số dư. Nếu số dư thực tế lúc này thấp hơn số lượng thực thi (do một yêu cầu bán khác đã được thực thi trước đó), lệnh execute sẽ thất bại và trả về lỗi `InsufficientCertificateBalance`.

### Q3: Giá trị tạm tính khi tạo yêu cầu nạp/rút (Amount) và giá trị thực tế khi khớp lệnh được xử lý như thế nào nếu NAV của quỹ thay đổi?
* **Trả lời**: 
  * Khi Investor tạo yêu cầu, giá trị số tiền tạm tính được tính dựa trên NAV hiện tại hiển thị trên app.
  * Theo luật giao dịch quỹ, giá giao dịch thực tế sẽ phụ thuộc vào **Ngày khớp lệnh (Trade Date / Cut-off time)**. Khi Specialist thực hiện phê duyệt và thực thi giao dịch, hệ thống sẽ ghi nhận giá NAV chính thức của phiên giao dịch đó để thực hiện quy đổi và phân bổ số lượng chứng chỉ quỹ thực tế chính xác.

### Q4: Vai trò và tầm quan trọng của tính năng đối soát sổ cái (Ledger Reconciliation) đối với quản lý quỹ là gì?
* **Trả lời**: Ledger Reconciliation là cơ chế tự động kiểm tra chéo độ chính xác của cơ sở dữ liệu:
  * Nó kiểm tra tính toán: `Số dư đầu kỳ + Tổng các biến động tăng (Issuance) - Tổng các biến động giảm (Redemption) == Số dư hiện tại`.
  * Nếu kết quả đối soát phát hiện bất kỳ sự lệch pha (mismatch) nào, hệ thống sẽ lập tức gắn cờ cảnh báo cho Specialist để kiểm tra các tác vụ ghi khống số dư hoặc lỗi đồng bộ DB, đảm bảo tính minh bạch tối đa đối với kiểm toán và các nhà đầu tư.

