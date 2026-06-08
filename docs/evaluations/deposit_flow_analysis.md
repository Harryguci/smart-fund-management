# Phân Tích Luồng Nạp Tiền (Deposit Flow) Từ Site Investor

Tài liệu này phân tích chi tiết luồng dữ liệu và quy trình nghiệp vụ nạp tiền của nhà đầu tư (Investor) trên hệ thống SmartFund, bắt đầu từ giao diện trang nạp tiền của Investor.

---

## 1. Tổng Quan Luồng Đi Của Dữ Liệu (Mermaid Sơ Đồ Luồng)

Luồng nạp tiền hỗ trợ hai hình thức chính (Deposit Flow):
1. **VietQR**: Hiển thị mã QR trực tiếp trên giao diện để người dùng quét và chuyển khoản ngân hàng thủ công.
2. **PayOS Checkout**: Điều hướng sang cổng thanh toán PayOS để thanh toán, sau đó đồng bộ kết quả.

```mermaid
sequenceDiagram
    autonumber
    actor Investor as Nhà đầu tư (Investor)
    participant FE as Frontend (Next.js)
    participant BE as Backend API
    participant PayOS as Cổng Thanh Toán PayOS
    participant VietQR as Dịch vụ VietQR.io

    Investor->>FE: Truy cập /deposit, nhập số tiền & chọn phương thức
    FE->>FE: Validate dữ liệu (Zod Schema)
    Investor->>FE: Bấm nút "Tiến hành nạp tiền" (Proceed)

    FE->>BE: POST /api/payments/v1/deposit (PaymentRequestDto)
    Note over FE,BE: Gửi kèm: investorId, amount, method, provider, depositFlow, idempotencyKey
    BE-->>FE: Trả về PaymentInitializationResponse (transactionId, checkoutUrl, providerData)

    alt Deposit Flow == "checkout" (Cổng thanh toán PayOS)
        FE->>Investor: Redirect sang checkoutUrl (PayOS)
        Investor->>PayOS: Thực hiện thanh toán thành công/thất bại
        PayOS->>Investor: Redirect về /deposit/return?transactionId=...
        Investor->>FE: Trang Return tải lên
        FE->>BE: POST /api/payments/v1/{transactionId}/sync
        Note over FE,BE: Đồng bộ trạng thái giao dịch ngay lập tức
        BE-->>FE: Trả về trạng thái giao dịch đã cập nhật
        FE->>FE: Invalidate cache (wallet, myDeposits, transaction)
        FE->>Investor: Hiển thị giao diện "Đang xử lý/Thành công" + nút Track
    else Deposit Flow == "vietqr" (Quét mã QR)
        FE->>VietQR: Tạo URL mã QR (img.vietqr.io) dựa trên bankId, accountNumber, transferContent, amount
        FE->>Investor: Hiển thị mã QR & thông tin chuyển khoản tại chỗ
        Investor->>FE: Click "Theo dõi giao dịch" (Track)
    end

    Investor->>FE: Chuyển hướng tới trang /deposit/[transactionId]
    loop Polling mỗi 5 giây
        FE->>BE: GET /api/payments/v1/{transactionId}
        BE-->>FE: Trả về PaymentTransaction (status, requiresManualReview, ...)
    end
    Note over Investor,FE: Khi status đạt Terminal (Completed / Failed / Cancelled), dừng Polling.
    FE->>FE: Invalidate cache ví tiền (investor, wallet) để cập nhật số dư mới
    FE->>Investor: Hiển thị kết quả cuối cùng (Thành công / Thất bại)
```

---

## 2. Chi Tiết Các Bước Thực Hiện & Code References

### Bước 1: Khởi tạo Yêu cầu Nạp tiền (Trang `/deposit`)
* **File nguồn**: [page.tsx](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28protected%29/deposit/page.tsx) import component [DepositForm](file:///D:/Source/SmartFund/smartfund-frontend/src/features/payment/components/deposit-form.tsx).
* **Validation**: Dữ liệu đầu vào được kiểm tra qua `depositSchema` (Zod):
  * `amount`: Số tiền nạp tối thiểu là `10,000 VND`.
  * `depositFlow`: Nhận một trong hai giá trị `"vietqr"` hoặc `"checkout"`.
* **Trình tự xử lý Submit**:
  * Khi click nút **Proceed**, hàm `onSubmit` ánh xạ `depositFlow` sang `PaymentMethod`:
    * `vietqr` $\rightarrow$ `PaymentMethod.BankTransfer`
    * `checkout` $\rightarrow$ `PaymentMethod.EWallet`
  * Thực hiện mutate thông qua hook [useInitiateDeposit](file:///D:/Source/SmartFund/smartfund-frontend/src/features/payment/queries/use-payment-queries.ts#L23-L35).
  * Gọi API backend: **`POST /api/payments/v1/deposit`** bằng hàm [initiateDeposit](file:///D:/Source/SmartFund/smartfund-frontend/src/lib/api/payment.ts#L15-L24).

### Bước 2: Xử lý phản hồi từ API Backend
Dựa trên loại `depositFlow` đã chọn, Frontend xử lý kết quả trả về từ `initiateMutation`:

#### Đối với luồng `checkout`:
* Điều hướng cửa sổ hiện tại sang link thanh toán của PayOS: `window.location.href = data.checkoutUrl`.
* Người dùng thực hiện thanh toán xong sẽ được redirect về trang `/deposit/return?transactionId=...` (hoặc `/deposit/cancel` nếu hủy thanh toán).
* Tại trang [DepositReturnPage](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28protected%29/deposit/return/page.tsx):
  * Trigger hàm [syncDeposit](file:///D:/Source/SmartFund/smartfund-frontend/src/lib/api/payment.ts#L40-L48) gửi request `POST /api/payments/v1/{transactionId}/sync` nhằm thông báo cho backend đồng bộ trạng thái giao dịch ngay lập tức với PayOS (phòng trường hợp Webhook cập nhật chậm).
  * Invalidate các React Query cache `paymentTransaction`, `myDeposits`, và `["investor", "wallet"]`.
  * Hiển thị nút dẫn sang trang theo dõi trạng thái `/deposit/[transactionId]`.

#### Đối với luồng `vietqr`:
* Frontend tự động chuyển sang bước hiển thị mã QR `setStep("QR_CODE")` ngay trên form mà không cần tải lại trang.
* Sử dụng hàm `buildQrImageUrl` để tạo đường dẫn ảnh QR code thông qua dịch vụ `img.vietqr.io` với cú pháp:
  `https://img.vietqr.io/image/{bankId}-{accountNumber}-print.png?amount={amount}&addInfo={transferContent}&accountName={accountName}`
* Hiển thị chi tiết số tài khoản, tên ngân hàng, số tiền và nội dung chuyển khoản chính xác để người dùng sao chép.
* Khi nhấn nút **Theo dõi giao dịch** (Track), hệ thống sẽ điều hướng người dùng sang trang `/deposit/[transactionId]`.

### Bước 3: Theo dõi Trạng thái Giao dịch (Trang `/deposit/[transactionId]`)
* **File nguồn**: [TransactionStatusPage](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28protected%29/deposit/%5BtransactionId%5D/page.tsx).
* Sử dụng hook [usePaymentTransactionStatus](file:///D:/Source/SmartFund/smartfund-frontend/src/features/payment/queries/use-payment-queries.ts#L37-L67) để lấy thông tin chi tiết giao dịch:
  * Gọi API **`GET /api/payments/v1/{transactionId}`**.
  * **Cơ chế Polling**: Hook tự động gọi lại API sau mỗi `5000ms` (5 giây) nếu trạng thái giao dịch chưa đạt trạng thái kết thúc (Terminal states bao gồm: `Completed`, `Failed`, `Cancelled`).
  * Khi giao dịch cập nhật thành công (`PaymentStatus.Completed`):
    * Hệ thống kích hoạt invalidate React Query key `["investor", "wallet"]` để cập nhật lại số dư ví mới trên thanh header/giao diện người dùng.
* **Xử lý đặc biệt**: Nếu giao dịch ở trạng thái `Processing` đồng thời có cờ `requiresManualReview` và là luồng `vietqr`, hệ thống hiển thị thông tin giao dịch đang được duyệt thủ công bởi kiểm soát viên ("Awaiting Specialist review").

---

## 4. Các API Endpoints liên quan

| Method | Endpoint | Mô tả |
| :--- | :--- | :--- |
| **POST** | `/api/payments/v1/deposit` | Khởi tạo giao dịch nạp tiền mới |
| **GET** | `/api/payments/v1/{transactionId}` | Lấy chi tiết & trạng thái của giao dịch |
| **POST** | `/api/payments/v1/{transactionId}/sync` | Đồng bộ trạng thái giao dịch với cổng PayOS khi hoàn thành |

---

## 5. Câu Hỏi Thường Gặp (FAQ) & Kịch Bản Phản Biện Dự Án

Dưới đây là các câu hỏi trọng tâm thường gặp từ hội đồng phản biện liên quan đến tính an toàn, hiệu năng và nghiệp vụ của luồng nạp tiền cùng câu trả lời kỹ thuật tương ứng:

### Q1: Làm thế nào để hệ thống ngăn chặn việc tạo trùng lặp giao dịch nạp tiền khi người dùng click liên tục vào nút "Tiến hành nạp tiền"?
* **Trả lời**: Hệ thống áp dụng cơ chế **Idempotency (Độ ổn định định danh)**. Ở phía Frontend, mỗi khi gửi yêu cầu nạp tiền, hệ thống sẽ sinh một mã `idempotencyKey` duy nhất qua hàm `randomId()` (UUID). Phía Backend lưu trữ khóa này để đảm bảo rằng nếu nhận được 2 request trùng `idempotencyKey` trong một khoảng thời gian ngắn, nó sẽ không tạo ra 2 giao dịch khác nhau mà trả về ngay kết quả giao dịch đã được tạo trước đó. Ngoài ra, nút bấm sẽ bị `disabled` trong suốt quá trình xử lý mutation (`initiateMutation.isPending`).

### Q2: Cơ chế "sync" (`/sync`) ở luồng PayOS Checkout giải quyết vấn đề gì và tại sao cần nó khi đã có Webhook từ PayOS?
* **Trả lời**: Webhook là cơ chế truyền dữ liệu bất đồng bộ (Asynchronous) và đôi khi có thể bị trễ hoặc thất bại do lỗi mạng giữa PayOS và SmartFund Backend. 
* Khi người dùng thanh toán xong trên cổng PayOS và được redirect trở lại Next.js (`/deposit/return`), luồng `sync` được gọi chủ động từ client để ép backend gọi trực tiếp API của PayOS truy vấn trạng thái và đồng bộ hóa tức thì vào cơ sở dữ liệu. Điều này giúp tối ưu hóa UX, giúp nhà đầu tư nhìn thấy kết quả nạp tiền ngay lập tức mà không phải chờ Webhook.

### Q3: Nếu Webhook từ PayOS bị lỗi hoàn toàn và người dùng tắt trình duyệt ngay sau khi chuyển khoản thành công trên PayOS thì tiền có vào tài khoản không?
* **Trả lời**: Có. Đối với PayOS, trạng thái giao dịch được lưu trữ trên cổng thanh toán của họ. Khi Webhook khôi phục hoặc khi người dùng quay lại lịch sử giao dịch nạp tiền (`/balances` hoặc `/deposit/[transactionId]`), hệ thống sẽ thực hiện đối soát tự động hoặc người dùng có thể kích hoạt đồng bộ thủ công để lấy trạng thái mới nhất từ PayOS. Số dư ví chỉ được cộng khi trạng thái thanh toán trên PayOS xác nhận là thành công (`Completed`).

### Q4: Cơ chế duyệt thủ công (Manual Review) của luồng VietQR hoạt động như thế nào?
* **Trả lời**: Đối với phương thức VietQR (Bank Transfer), hệ thống kiểm tra thông tin giao dịch nhận được qua kênh quét biến động số dư tài khoản ngân hàng (Bank Bot hoặc Webhook ngân hàng).
* Nếu phát hiện bất kỳ sự sai lệch nào như: **Sai số tiền nạp thực tế so với đăng ký**, hoặc **Sai nội dung chuyển khoản (transferContent)**, hệ thống sẽ chuyển giao dịch sang trạng thái `Processing` kèm cờ `requiresManualReview = true`.
* Lúc này giao diện investor sẽ hiển thị trạng thái *"Awaiting Specialist review"* (Chờ chuyên viên đối soát thủ công). Quản trị viên (Admin) sẽ dùng chức năng xác nhận hoặc từ chối tại trang Admin để hoàn tất giao dịch sau khi đối soát sao kê thực tế.

### Q5: Cơ chế Polling (gọi API liên tục mỗi 5s) ở trang chi tiết có ảnh hưởng gì tới hiệu năng của Backend không?
* **Trả lời**: Không đáng kể vì:
  1. Polling chỉ kích hoạt khi người dùng đang mở trang chi tiết giao dịch cụ thể (`/deposit/[transactionId]`) và trạng thái giao dịch chưa đạt trạng thái kết thúc (Terminal states).
  2. Ngay khi nhận trạng thái `Completed`, `Failed`, hoặc `Cancelled`, khoảng thời gian polling sẽ bị hủy (`refetchInterval` trả về `false`).
  3. Dữ liệu truy vấn theo `transactionId` được đánh index trong database, thời gian phản hồi cực nhanh và nhẹ.

