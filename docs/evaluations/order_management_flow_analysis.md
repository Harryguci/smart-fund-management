# Phân Tích Luồng Giao Dịch Tài Sản (Order Management Flow)

Tài liệu này phân tích chi tiết luồng xử lý và quản trị vòng đời lệnh giao dịch tài sản (Order Management) của quỹ đầu tư, bắt đầu từ khi tạo bản nháp lệnh, thẩm định, phê duyệt cho tới khi ghi nhận kết quả thực thi trên thị trường.

---

## 1. Tổng Quan Luồng Đi Của Dữ Liệu (Mermaid Sơ Đồ Luồng)

Vòng đời của một lệnh giao dịch tài sản (cổ phiếu, tài sản khác) tuân thủ quy trình nghiêm ngặt: `Draft` $\rightarrow$ `Submitted` $\rightarrow$ `Approved` $\rightarrow$ `PartiallyFilled` $\rightarrow$ `Completed` (hoặc `Cancelled`/`Rejected`).

```mermaid
sequenceDiagram
    autonumber
    actor Specialist as Chuyên viên (Specialist)
    actor Approver as Người Phê Duyệt (Approver)
    participant FE as Frontend (Next.js & Ant Design)
    participant BE as Backend API (Trading Service)
    participant DB as Cơ sở dữ liệu (Database)

    Note over Specialist,BE: PHẦN 1: TẠO MỚI LỆNH (DRAFT)
    Specialist->>FE: Truy cập /admin/orders/new, nhập thông tin lệnh
    Note over FE: Nhập: Mã (Symbol), Số lượng, Loại lệnh (Market/Limit),<br/>TIF (Day/GTC), Portfolio/Fund ID
    Specialist->>FE: Bấm "Create Draft"
    FE->>BE: POST /api/trading/v1/orders (Tạo lệnh nháp)
    BE->>DB: Lưu lệnh ở trạng thái "Draft"
    BE-->>FE: Trả về chi tiết lệnh (orderId, status: Draft)
    FE->>FE: Redirect sang /admin/orders/{orderId}

    Note over Specialist,BE: PHẦN 2: THẨM ĐỊNH & PHÊ DUYỆT (MAKER-CHECKER)
    Specialist->>FE: Click "Submit for Review" (Gửi duyệt)
    FE->>BE: POST /api/trading/v1/orders/{orderId}/submit
    BE->>DB: Cập nhật trạng thái = "Submitted"
    BE-->>FE: Trả về trạng thái mới

    Approver->>FE: Xem chi tiết lệnh ở trạng thái "Submitted"
    alt Lựa chọn 1: Từ chối lệnh
        Approver->>FE: Nhập lý do & click "Reject"
        FE->>BE: POST /api/trading/v1/orders/{orderId}/reject
        BE->>DB: Trạng thái = "Rejected" (Đóng luồng)
    else Lựa chọn 2: Phê duyệt lệnh
        Approver->>FE: Click "Approve"
        FE->>BE: POST /api/trading/v1/orders/{orderId}/approve
        BE->>DB: Trạng thái = "Approved" (Sẵn sàng thực thi)
    end
    BE-->>FE: Cập nhật trạng thái lệnh trên giao diện

    Note over Specialist,BE: PHẦN 3: THỰC THI LỆNH (EXECUTION)
    Specialist->>FE: Tiến hành khớp lệnh trên sàn, click "Record Execution"
    FE->>BE: POST /api/trading/v1/orders/{orderId}/executions (Gửi số lượng khớp & giá khớp)
    Note over BE: Tính toán khối lượng lũy kế:<br/>- Khớp một phần: Trạng thái = PartiallyFilled<br/>- Khớp toàn bộ: Trạng thái = Completed
    BE->>DB: Lưu thông tin khớp lệnh & Cập nhật trạng thái lệnh
    BE-->>FE: Trả về kết quả thực thi
```

---

## 2. Chi Tiết Các Bước Thực Hiện & Code References

### 1. Khởi tạo lệnh giao dịch (Trang `/admin/orders/new`)
* **Frontend**: [AdminCreateOrderPage](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28admin%29/admin/orders/new/page.tsx) hiển thị form tạo lệnh `OrderCreateForm`.
* **Tham số đầu vào**:
  * `side`: Mua (Buy) hoặc Bán (Sell).
  * `symbol`: Mã tài sản (Ví dụ: FPT, VNM, AAPL).
  * `quantity`: Số lượng giao dịch.
  * `type`: Loại lệnh (`Market`, `Limit`, `Stop`, `Stop Limit`).
  * `tif` (Time in Force): Giá trị hiệu lực của lệnh (`Day`, `GTC` - Good 'Til Canceled, `IOC` - Immediate Or Cancel, `FOK` - Fill Or Kill).
  * `portfolioId`: Định danh quỹ thực hiện giao dịch.
* **Tạo nháp**: Bấm Submit gọi API `createTradingOrder` gửi request POST tới **`/api/trading/v1/orders`** để tạo lệnh nháp (`Draft`), giúp chuyên viên có thời gian rà soát trước khi gửi duyệt chính thức.

### 2. Quản lý vòng đời và Phê duyệt lệnh (Trang `/admin/orders/[orderId]`)
* **Frontend**: [AdminOrderWorkflowPage](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28admin%29/admin/orders/%5BorderId%5D/page.tsx).
* **Quy trình luân chuyển trạng thái (State Transition)**:
  * **Submit (Gửi duyệt)**: Specialist bấm "Submit for Review" để gọi `submitTradingOrder` chuyển trạng thái sang `Submitted`. Bước này khóa tính năng sửa đổi thông thường của Specialist.
  * **Approve / Reject (Phê duyệt/Từ chối)**: Cấp quản lý (Approver) kiểm tra lệnh. Nếu đồng ý, gọi `approveTradingOrder` chuyển sang `Approved`. Nếu từ chối, gọi `rejectTradingOrder` kèm lý do chuyển sang `Rejected`.
  * **Amend (Sửa đổi lệnh)**: Nếu lệnh ở trạng thái `Draft`, Specialist có thể sửa đổi các tham số qua `amendTradingOrder`.
  * **Cancel (Hủy lệnh)**: Lệnh có thể bị hủy bất cứ lúc nào trước khi hoàn thành bằng cách gọi `cancelTradingOrder`.

### 3. Ghi nhận thực thi khớp lệnh (Record Execution)
* **Frontend**: Form `RecordExecutionForm` hiển thị khi lệnh ở trạng thái `Approved` hoặc `PartiallyFilled`.
* **Quy trình**: Specialist nhập số lượng khớp thực tế trên sàn chứng khoán (hoặc thị trường OTC) và mức giá khớp thực tế.
* **Backend**: Gọi API `recordTradingExecution` gửi request POST tới **`/api/trading/v1/orders/{orderId}/executions`**. Hệ thống sẽ cộng dồn khối lượng khớp:
  * Nếu tổng khối lượng khớp < khối lượng lệnh $\rightarrow$ Chuyển trạng thái sang `PartiallyFilled`.
  * Nếu tổng khối lượng khớp == khối lượng lệnh $\rightarrow$ Chuyển trạng thái sang `Completed`.
* **Phí & Thuế**: Specialist có thể ghi nhận các chi phí phát sinh (phí môi giới, thuế giao dịch) thông qua API `addTradingOrderCommission` (`POST /api/trading/v1/orders/{orderId}/commissions`).

### 4. Lệnh gộp thanh lý tài sản (Bulk Orders Liquidation)
* **Frontend**: Màn hình giám sát lệnh gộp tại `/admin/liquidation/bulk-orders` ([bulk-orders/page.tsx](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28admin%29/admin/liquidation/bulk-orders/page.tsx)).
* **Đặc điểm**: Khi giải thể quỹ hoặc tái cơ cấu danh mục lớn, hệ thống sinh ra một lô lệnh lớn (Bulk Batch) để bán hoặc mua tài sản hàng loạt.
* **Giám sát**: Trang này gọi API `getBulkOrderBatch` hiển thị tiến độ tạo lệnh thành công/thất bại, tổng số lượng và ước tính số tiền thu được (`estimatedProceeds`).

---

## 3. Các API Endpoints liên quan

| Method | Endpoint | Mô tả |
| :--- | :--- | :--- |
| **POST** | `/api/trading/v1/orders` | Tạo mới lệnh giao dịch (Mặc định ở trạng thái Draft) |
| **PUT** | `/api/trading/v1/orders/{id}/amend` | Sửa đổi các tham số của lệnh (Chỉ áp dụng khi còn là Draft) |
| **POST** | `/api/trading/v1/orders/{id}/submit` | Gửi lệnh nháp lên để cấp quản lý phê duyệt |
| **POST** | `/api/trading/v1/orders/{id}/approve` | Phê duyệt lệnh giao dịch, sẵn sàng đưa vào thực thi |
| **POST** | `/api/trading/v1/orders/{id}/reject` | Từ chối lệnh giao dịch kèm theo lý do từ chối |
| **POST** | `/api/trading/v1/orders/{id}/cancel` | Hủy bỏ lệnh giao dịch |
| **POST** | `/api/trading/v1/orders/{id}/executions` | Ghi nhận một phần hoặc toàn bộ kết quả khớp lệnh thực tế |
| **POST** | `/api/trading/v1/orders/{id}/commissions` | Ghi nhận chi phí giao dịch, phí môi giới |
| **GET** | `/api/trading/v1/bulk-batches/{batchId}` | Lấy chi tiết lô lệnh gộp giải thể/thanh lý tài sản |

---

## 4. Câu Hỏi Thường Gặp (FAQ) & Kịch Bản Phản Biện Dự Án

Dưới đây là các câu hỏi trọng tâm liên quan đến nghiệp vụ quản lý lệnh, phân quyền và đối soát giao dịch tài sản phục vụ phản biện:

### Q1: Làm thế nào để đảm bảo một Chuyên viên (Specialist) không thể tự tạo lệnh và tự phê duyệt (bỏ qua bước kiểm duyệt) để thực hiện giao dịch bất hợp pháp?
* **Trả lời**: Hệ thống phân quyền chặt chẽ theo vai trò (Role-Based Access Control - RBAC) ở cả hai đầu Frontend và Backend.
  * Phân quyền cụ thể qua các chính sách: `SmartFund.Portfolio.Orders.Create` (chỉ cho phép tạo draft), `SmartFund.Portfolio.Orders.Submit` (chỉ cho phép gửi duyệt), và `SmartFund.Portfolio.Orders.Approve` (chỉ cấp quản lý cấp cao mới có quyền phê duyệt).
  * Ở Backend, API kiểm tra tính hợp lệ của token JWT và đảm bảo rằng người gửi yêu cầu phê duyệt (`/approve`) khác với người khởi tạo lệnh nháp (`createdBy`) đối với các lệnh có giá trị lớn hơn hạn mức cho phép.

### Q2: Đối với một lệnh Limit mua cổ phiếu ở trạng thái "Approved" nhưng chỉ khớp được một phần (Partially Filled) trên sàn chứng khoán trước khi hết ngày giao dịch, hệ thống xử lý số lượng chưa khớp còn lại thế nào?
* **Trả lời**: 
  * Khi hết ngày giao dịch, Specialist hoặc hệ thống tự động quét và gọi API hủy bỏ phần lệnh chưa khớp còn lại (`cancelTradingOrder`).
  * Trạng thái lệnh sẽ được cập nhật từ `PartiallyFilled` sang trạng thái kết thúc (Terminal) là `Completed` (hoặc `Cancelled` tùy theo cấu hình kế toán quỹ) với khối lượng thực tế ghi nhận bằng chính khối lượng đã khớp lũy kế. Phần giá trị tiền chưa khớp sẽ được giải phóng (un-reserve) quay lại số dư khả dụng của quỹ.

### Q3: Sự khác biệt giữa việc ghi nhận khớp lệnh (Record Execution) trong luồng giao dịch này so với việc ghi đè giá (Price Override) trong bảng Market Intelligence là gì?
* **Trả lời**: Đây là hai nghiệp vụ hoàn toàn khác nhau:
  * **Record Execution (Ghi nhận thực thi)**: Là nghiệp vụ pháp lý/kế toán thực tế nhằm cập nhật số lượng nắm giữ cổ phiếu thực tế và trừ tiền mặt của quỹ đầu tư trong Database khi lệnh được khớp thành công trên thị trường.
  * **Price Override (Ghi đè giá)**: Chỉ là hành động điều chỉnh hiển thị giá tạm thời hoặc định giá lại tài sản (đặc biệt là tài sản kém thanh khoản - Illiquid Assets) trên giao diện để tính toán NAV ước tính của quỹ, hoàn toàn không tạo ra bất kỳ giao dịch mua/bán tài sản thực tế nào trên thị trường chứng khoán.

### Q4: Điều gì xảy ra nếu một lệnh trong lô lệnh gộp thanh lý tài sản (Bulk Orders Batch) bị lỗi (Failed) trong quá trình tạo lệnh hàng loạt?
* **Trả lời**: 
  * Tiến trình chạy bất đồng bộ tạo lệnh hàng loạt được quản lý bởi cấu trúc `BulkOrderBatch`.
  * Nếu một lệnh đơn lẻ trong lô bị lỗi (ví dụ do mã chứng khoán bị tạm ngừng giao dịch hoặc vượt quá room khối ngoại), hệ thống sẽ đánh dấu trạng thái lệnh đó là `FAILED` và tiếp tục tạo các lệnh còn lại trong lô.
  * Trên giao diện quản lý lô (`/admin/liquidation/bulk-orders`), Specialist sẽ theo dõi được tỷ lệ thành công (ví dụ: 98/100 lệnh thành công) và danh sách các lệnh lỗi để tiến hành sửa đổi thủ công hoặc tạo lại lệnh bù đắp.

