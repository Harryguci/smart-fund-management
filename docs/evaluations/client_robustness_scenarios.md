# Đánh Giá Khả Năng Kháng Lỗi & Chống Chịu Va Đập Từ Client (Client Robustness Analysis)

Tài liệu này phân tích các tình huống thực tế (Edge cases / Race conditions) phát sinh từ phía Client (Trình duyệt của người dùng, lỗi mạng, hành vi bấm liên tục, tắt trình duyệt đột ngột) và chứng minh các giải pháp thiết kế kiến trúc giúp SmartFund vận hành ổn định và an toàn.

---

## 1. Tình huống 1: Người dùng click đúp (Double-Click) hoặc click liên tục vào nút "Nạp tiền"
* **Kịch bản thực tế**: Người dùng do mạng chậm hoặc sốt ruột bấm nút "Tiến hành nạp tiền" (Proceed) liên tiếp 2-3 lần.
* **Hậu quả nếu lỗi**: Backend tạo ra nhiều giao dịch nạp tiền trùng lặp với cùng số tiền trên cổng thanh toán PayOS, làm sai lệch báo cáo và gây bối rối cho người dùng khi thanh toán.
* **Giải pháp chống chịu của hệ thống**:
  1. **Frontend State Lock**: Ngay sau lần bấm đầu tiên, trạng thái `initiateMutation.isPending` được kích hoạt $\rightarrow$ nút bấm lập tức bị `disabled` và hiển thị trạng thái xoay tròn chờ xử lý (`t("processing")`), chặn hoàn toàn các click tiếp theo ở mức giao diện.
  2. **Idempotency Key (Backend Guard)**: Mỗi khi form nạp tiền submit ([deposit-form.tsx:L90](file:///D:/Source/SmartFund/smartfund-frontend/src/features/payment/components/deposit-form.tsx#L90)), Frontend sinh một mã định danh ngẫu nhiên `idempotencyKey` duy nhất (UUID). Mã này được gửi kèm lên Backend. Phía Backend áp dụng bộ lọc: nếu nhận được request trùng `idempotencyKey` trong cửa sổ thời gian ngắn, Backend sẽ không chèn dòng mới vào DB mà trả về ngay bản ghi giao dịch đã tạo ở request đầu tiên.

---

## 2. Tình huống 2: Người dùng tắt trình duyệt hoặc mất mạng ngay sau khi thanh toán thành công trên cổng PayOS
* **Kịch bản thực tế**: Người dùng chuyển khoản quét mã QR PayOS thành công, điện thoại đã trừ tiền, nhưng họ lập tức tắt trình duyệt điện thoại hoặc bị mất mạng và không được redirect về trang `/deposit/return`.
* **Hậu quả nếu lỗi**: Giao dịch không được cập nhật trạng thái thành công, tiền của Investor không được cộng vào số dư ví của SmartFund.
* **Giải pháp chống chịu của hệ thống**:
  * **Cơ chế Webhook độc lập**: Backend của SmartFund đăng ký Webhook trực tiếp với cổng thanh toán PayOS. Ngay khi giao dịch thanh toán thành công, PayOS gửi một lệnh gọi API signed (mã hóa ký số) trực tiếp tới Backend của SmartFund. Tiến trình xử lý webhook này chạy độc lập hoàn toàn với phiên làm việc (Session) của trình duyệt người dùng.
  * **Đồng bộ thủ công (Sync Fallback)**: Nếu Webhook bị trễ hoặc lỗi mạng giữa PayOS và SmartFund, khi người dùng mở lại app và vào mục lịch sử giao dịch (`/balances`), hệ thống cung cấp nút bấm **Sync** hoặc tự động trigger API `/sync` ([return/page.tsx:L22](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28protected%29/deposit/return/page.tsx#L22)) gọi sang PayOS lấy trạng thái thực tế mới nhất để cập nhật số dư tức thì.

---

## 3. Tình huống 3: Người dùng mất kết nối Internet giữa chừng khi đang quét khuôn mặt eKYC (Active Liveness)
* **Kịch bản thực tế**: Người dùng đã upload tài liệu thành công (Bước 1), đang thực hiện chụp ảnh khuôn mặt quay trái/quay phải (Bước 3) thì bị mất mạng (Rớt Wi-Fi/mất sóng 4G).
* **Hậu quả nếu lỗi**: Phiên theo dõi khuôn mặt bị đứt quãng, rác dữ liệu tracker hoặc người dùng phải chụp lại toàn bộ từ đầu gây ức chế.
* **Giải pháp chống chịu của hệ thống**:
  * **Tracker Session State Persistence**: Trạng thái eKYC của người dùng được quản lý tập trung trên DB của Backend (`EkycService` sử dụng bảng `RegistrationSession` lưu trữ trạng thái `Status = FaceVerificationInProgress`).
  * **Resume / Reconnect**: Khi kết nối Internet khôi phục, Frontend gọi API `GetSessionStatusAsync` ([RegistrationSessionAppService.cs:L68](file:///D:/Source/SmartFund/modules/InvestorManagement/services/EkycService/src/EkycService.Application/Registration/RegistrationSessionAppService.cs#L68)) để lấy lại trạng thái đã hoàn thành trước đó (ví dụ: đã khớp hướng `front`, đang chờ hướng `left`). Người dùng chỉ cần quét tiếp hướng còn thiếu mà không cần phải chụp lại ảnh CCCD từ đầu.

---

## 4. Tình huống 4: Investor cố tình mở nhiều tab để gửi đồng thời nhiều yêu cầu Bán chứng chỉ quỹ vượt quá số dư nắm giữ
* **Kịch bản thực tế**: Nhà đầu tư có 100 đơn vị CCQ. Họ mở 2 tab trình duyệt cùng lúc, nhập yêu cầu bán 80 CCQ ở cả 2 tab và click nút Submit gần như đồng thời để cố tình rút 160 CCQ.
* **Hậu quả nếu lỗi**: Số dư CCQ của Investor bị âm hoặc quỹ bị rút vượt mức cho phép.
* **Giải pháp chống chịu của hệ thống**:
  * **Optimistic Lock / Database Transaction Lock**: Phía Backend sử dụng cơ chế transaction lồng nhau (Unit of Work) và khóa hàng (Pessimistic/Optimistic Locking) khi thực hiện trừ số dư thực tế trong API `/execute`.
  * **Double Validation at Execution**: Dù cả 2 yêu cầu đều được tạo thành công ở trạng thái `Submitted` (vì lúc đó số dư vẫn là 100). Tuy nhiên, khi Specialist bấm **Execute** lệnh thứ nhất $\rightarrow$ số dư bị trừ đi 80 còn 20. Khi Specialist bấm **Execute** lệnh thứ hai, Backend kiểm tra số dư hiện tại (20) nhỏ hơn yêu cầu thực thi (80) $\rightarrow$ Lập tức ném lỗi và từ chối giao dịch, ghi nhận trạng thái giao dịch thứ hai là `Failed` (Thất bại do số dư không đủ).

---

## 5. Tình huống 5: Sự cố rớt mạng của đối tác cung cấp dữ liệu giá thị trường (Data Provider Outage)
* **Kịch bản thực tế**: API lấy giá chứng khoán của SSI/Cafef bị sập hoặc trả về lỗi 502/Gateway Timeout khi luồng Polling 12s của Admin đang chạy.
* **Hậu quả nếu lỗi**: Bảng theo dõi giá bị trống (Crash), các phép tính NAV bị sai lệch về 0, hoặc làm treo ứng dụng.
* **Giải pháp chống chịu của hệ thống**:
  * **Last Known Good Price Fallback**: Hệ thống lưu trữ giá của phiên thành công gần nhất vào DB. Khi API bên thứ ba gặp sự cố, Backend sẽ trả về giá trị lưu trữ cũ này kèm theo cờ đánh dấu timestamp cũ.
  * **Graceful Degradation**: Frontend nhận diện dữ liệu cũ và hiển thị cảnh báo nhỏ dạng "Dữ liệu thị trường tạm thời bị chậm", giữ nguyên giao diện đồ thị thay vì render lỗi hoặc hiển thị giá bằng 0, đảm bảo hoạt động kế toán NAV không bị gián đoạn hoàn toàn.
