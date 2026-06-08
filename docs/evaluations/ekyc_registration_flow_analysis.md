# Phân Tích Luồng Đăng Ký và Xác Thực eKYC Từ Site Investor

Tài liệu này phân tích chi tiết quy trình đăng ký tài khoản mới kết hợp xác thực định danh điện tử (eKYC) của nhà đầu tư (Investor) trên hệ thống SmartFund. Quy trình kết hợp giữa giao diện Frontend (Next.js) và dịch vụ Backend (EkycService viết bằng C# / ABP Framework).

---

## 1. Tổng Quan Luồng Đi Của Dữ Liệu (Mermaid Sơ Đồ Luồng)

Quy trình đăng ký của Investor trải qua 4 bước (Step 1 đến Step 4) được điều khiển và đồng bộ chặt chẽ với Backend eKYC Session.

```mermaid
sequenceDiagram
    autonumber
    actor Investor as Nhà đầu tư (Investor)
    participant FE as Frontend (Next.js)
    participant BE_Ekyc as EkycService (ABP Backend)
    participant BE_Register as Public API (Registration)

    Note over Investor,FE: BƯỚC 1: Tải lên tài liệu định danh (Identity Document)
    Investor->>FE: Chọn File ảnh CMND/CCCD và bấm "Quét tài liệu"
    FE->>BE_Ekyc: POST /api/ekyc/sessions (Khởi tạo session nếu chưa có)
    BE_Ekyc-->>FE: Trả về Session ID
    FE->>BE_Ekyc: POST /api/ekyc/sessions/{id}/document (Tải ảnh tài liệu)
    Note over BE_Ekyc: 1. Trích xuất Face Template từ ảnh tài liệu<br/>2. Chạy OCR trích xuất thông tin chữ (Họ tên, Số ID, Ngày sinh...)
    BE_Ekyc-->>FE: Trả về thông tin OCR & Trạng thái session mới

    Note over Investor,FE: BƯỚC 2: Kiểm tra và chỉnh sửa thông tin OCR
    FE->>Investor: Hiển thị form chứa dữ liệu OCR đã trích xuất
    Investor->>FE: Chỉnh sửa các sai sót (nếu có) và bấm "Tiếp tục"
    FE->>BE_Ekyc: PUT /api/ekyc/sessions/{id} (Cập nhật dữ liệu OCR đã duyệt)
    BE_Ekyc-->>FE: Lưu thành công (Trạng thái: DocumentReviewed)

    Note over Investor,FE: BƯỚC 3: Xác thực khuôn mặt sống (Liveness & Face Match)
    FE->>Investor: Yêu cầu mở camera và quay khuôn mặt (Trực diện, Trái, Phải)
    FE->>BE_Ekyc: POST /api/ekyc/sessions/{id}/tracker (Bắt đầu theo dõi liveness)
    BE_Ekyc-->>FE: Trả về Tracker ID
    loop Lần lượt cho các hướng: front -> left -> right
        FE->>Investor: Yêu cầu hướng đầu theo chỉ dẫn
        FE->>FE: Chụp ảnh từ Camera feed -> Chuyển thành Base64
        FE->>BE_Ekyc: POST /api/ekyc/sessions/{id}/tracker/{trackerId}/feed (Ảnh Base64 + Hướng)
        Note over BE_Ekyc: So sánh khuôn mặt trong ảnh camera với Face Template từ CMND/CCCD<br/>(similarity >= matchingThreshold)
        BE_Ekyc-->>FE: Trả về kết quả khớp (Matched) / Thử lại (Retry)
    end
    FE->>BE_Ekyc: POST /api/ekyc/sessions/{id}/complete
    Note over BE_Ekyc: Đóng session & sinh ra ekycCompletionToken duy nhất
    BE_Ekyc-->>FE: Trả về ekycCompletionToken
    FE->>FE: Chuyển sang Bước 4

    Note over Investor,FE: BƯỚC 4: Nhập thông tin tài khoản & Hoàn tất
    Investor->>FE: Nhập Email, SĐT, Username, Password và bấm "Đăng ký"
    FE->>BE_Register: POST /api/registration/investor (Thông tin tài khoản + ekycSessionId + completionToken)
    Note over BE_Register: Backend Registration sẽ gọi ValidateCompletedSessionAsync<br/>xác thực tính toàn vẹn của token trước khi tạo tài khoản chính thức.
    BE_Register-->>FE: Đăng ký thành công
    FE->>Investor: Điều hướng về màn hình Đăng nhập (/auth/signin)
```

---

## 2. Chi Tiết Các Bước & Code References

### Bước 1: Upload và OCR tài liệu định danh (Identity Document)
* **Frontend**: Hàm `handleUploadDocument` trong [register/page.tsx](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28auth%29/auth/register/page.tsx#L123-L169).
  * Gọi `createRegistrationSession()` để khởi tạo eKYC Session.
  * Gửi ảnh tài liệu qua `uploadRegistrationDocument(sessionId, file)`.
* **Backend**: Phương thức `UploadDocumentAsync` trong [RegistrationSessionAppService.cs](file:///D:/Source/SmartFund/modules/InvestorManagement/services/EkycService/src/EkycService.Application/Registration/RegistrationSessionAppService.cs#L44-L66).
  * Trích xuất Face Template (vectơ đặc trưng khuôn mặt) từ tài liệu qua dịch vụ `_faceTemplateProvider.ExtractTemplateAsync`.
  * Trích xuất thông tin văn bản từ tài liệu qua OCR `_documentOcrProvider.ExtractIdentityDocumentAsync`.
  * Cập nhật thông tin OCR vào thực thể `RegistrationSession` để chuyển trạng thái sang `DocumentReviewed`.

### Bước 2: Duyệt và chỉnh sửa thông tin OCR
* **Frontend**: Hàm `handleSaveReview` trong [register/page.tsx](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28auth%29/auth/register/page.tsx#L171-L184).
  * Cho phép người dùng chỉnh sửa các trường thông tin sai lệch do chất lượng ảnh chụp không tốt.
  * Gửi dữ liệu đã cập nhật lên Backend qua API `updateRegistrationSession(sessionId, personalData)`.
* **Backend**: Phương thức `UpdateSessionAsync` trong [RegistrationSessionAppService.cs](file:///D:/Source/SmartFund/modules/InvestorManagement/services/EkycService/src/EkycService.Application/Registration/RegistrationSessionAppService.cs#L74-L88) cập nhật các trường thông tin OCR thực tế đã được nhà đầu tư rà soát vào cơ sở dữ liệu.

### Bước 3: Xác minh sinh trắc học khuôn mặt (Liveness Detection & Face Matching)
* **Frontend**: Hàm `captureDirection` trong [register/page.tsx](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28auth%29/auth/register/page.tsx#L186-L235).
  * Sử dụng API camera của HTML5 (`navigator.mediaDevices.getUserMedia`) vẽ khung hình lên `<canvas>` và xuất ra chuỗi Base64 (`image/jpeg`).
  * Gửi ảnh chụp khuôn mặt lần lượt theo 3 hướng: `front` (trực diện), `left` (quay trái), `right` (quay phải) lên backend qua `feedRegistrationTracker`.
* **Backend**: Phương thức `FeedTrackerAsync` trong [RegistrationSessionAppService.cs](file:///D:/Source/SmartFund/modules/InvestorManagement/services/EkycService/src/EkycService.Application/Registration/RegistrationSessionAppService.cs#L103-L146).
  * Chuyển đổi chuỗi Base64 nhận được thành mảng byte ảnh.
  * So khớp khuôn mặt thu được từ camera với `DocumentFaceTemplate` (ảnh CMND/CCCD đã trích xuất ở Bước 1) bằng cách gọi `_faceVerificationProvider.VerifyAsync`.
  * Nếu độ tương đồng (similarity) lớn hơn hoặc bằng ngưỡng quy định (`similarity >= matchingThreshold`), ghi nhận hướng đó là hợp lệ (`RecordSuccessfulDirection`).
  * Ghi nhật ký từng lần thử xác thực vào bảng `RegistrationVerificationAttempt` để theo dõi và chống gian lận.
* **Hoàn tất Session**: Khi tất cả các hướng yêu cầu được xác thực hợp lệ (`session.canComplete == true`), Frontend gọi `completeRegistrationSession(sessionId)`. Backend (phương thức `CompleteSessionAsync`) khóa session và sinh một chuỗi khóa bí mật `CompletionToken` lưu trữ tại DB.

### Bước 4: Tạo tài khoản & Liên kết thông tin eKYC
* **Frontend**: Hàm `handleSubmit` trong [register/page.tsx](file:///D:/Source/SmartFund/smartfund-frontend/src/app/%28auth%29/auth/register/page.tsx#L237-L272).
  * Thu thập tên tài khoản, mật khẩu, email và số điện thoại.
  * Gọi API công khai `registerInvestorPublic` gửi kèm `ekycSessionId` và `ekycCompletionToken`.
* **Backend**: Quá trình tạo tài khoản sẽ kiểm tra tính hợp lệ của Token thông qua `ValidateCompletedSessionAsync` trong [RegistrationSessionAppService.cs](file:///D:/Source/SmartFund/modules/InvestorManagement/services/EkycService/src/EkycService.Application/Registration/RegistrationSessionAppService.cs#L181-L200) để đảm bảo:
  1. Session này đã hoàn tất xác thực eKYC thành công (`Status == RegistrationSessionStatus.Completed`).
  2. Token được gửi lên khớp chính xác với Token do eKYC Service lưu trữ.
  3. Lấy ra dữ liệu cá nhân tin cậy (Họ tên, Ngày sinh, Số định danh) từ session để điền trực tiếp vào hồ sơ Investor mới, ngăn chặn người dùng chỉnh sửa thông tin gian lận qua các công cụ can thiệp API.

---

## 3. Các API Endpoints eKYC liên quan

| Method | Endpoint | Mô tả |
| :--- | :--- | :--- |
| **POST** | `/api/ekyc/sessions` | Tạo mới một phiên eKYC Session |
| **POST** | `/api/ekyc/sessions/{id}/document` | Tải lên ảnh CMND/CCCD và phân tích OCR |
| **PUT** | `/api/ekyc/sessions/{id}` | Cập nhật thông tin OCR sau khi người dùng rà soát |
| **POST** | `/api/ekyc/sessions/{id}/tracker` | Khởi động phiên theo dõi hành động quét khuôn mặt (Tracker) |
| **POST** | `/api/ekyc/sessions/{id}/tracker/{trackerId}/feed` | Gửi ảnh chụp khuôn mặt góc chỉ định để so khớp sinh trắc học |
| **POST** | `/api/ekyc/sessions/{id}/complete` | Hoàn thành phiên eKYC và nhận mã Token đối chứng |
| **POST** | `/api/ekyc/sessions/{id}/validate` | Xác thực tính hợp lệ của Token trước khi tạo tài khoản |

---

## 4. Câu Hỏi Thường Gặp (FAQ) & Kịch Bản Phản Biện Dự Án

Dưới đây là tổng hợp các câu hỏi phản biện cốt lõi liên quan đến bảo mật thông tin, độ chính xác sinh trắc học và kiến trúc an toàn dữ liệu của luồng đăng ký eKYC:

### Q1: Làm thế nào để ngăn chặn người dùng cố tình chỉnh sửa dữ liệu OCR (ví dụ: đổi Tên, số CCCD khác) ở Bước 2 để gian lận thông tin đăng ký tài khoản ở Bước 4?
* **Trả lời**: Mặc dù hệ thống cho phép sửa thông tin OCR ở Bước 2 (để khắc phục lỗi nhận diện ký tự do ảnh mờ), thông tin này vẫn được lưu trữ trực tiếp trong cơ sở dữ liệu của `EkycSession` trên Backend.
* Tại Bước 4, khi đăng ký tài khoản chính thức, Frontend gửi request kèm theo `ekycSessionId` và `completionToken`. Backend Registration Service sẽ gọi trực tiếp phương thức `ValidateCompletedSessionAsync` trên `EkycService` để đối chiếu Token và lấy dữ liệu cá nhân tin cậy đã lưu trong session trực tiếp từ cơ sở dữ liệu của Backend để điền vào hồ sơ Investor mới. Do đó, người dùng không thể can thiệp hay thay đổi thông tin cá nhân thông qua các công cụ chỉnh sửa API/Request Payload ở Bước 4.

### Q2: Hệ thống làm thế nào để chống tấn công giả mạo (Spoofing) bằng cách đưa ảnh chân dung in sẵn hoặc phát video từ điện thoại khác trước camera?
* **Trả lời**: Hệ thống kết hợp cơ chế **Quét khuôn mặt đa hướng chủ động (Active Liveness Detection)**:
  1. Trình duyệt bắt buộc người dùng quay mặt theo 3 hướng ngẫu nhiên/tuần tự: `front` (trực diện), `left` (bên trái), `right` (bên phải).
  2. Frontend chụp ngẫu nhiên các frame ảnh tại các thời điểm chỉ định và đẩy lên thông qua API `feed` kèm theo tham số `direction`.
  3. Cấp độ bảo mật Tracker (`trackerId`) quản lý trạng thái phiên trực tiếp trên Backend. Nếu người dùng không thực hiện đúng hướng yêu cầu trong khoảng thời gian xác định, hoặc gửi sai thứ tự ảnh, phiên tracking sẽ bị hủy và đánh giá thất bại.

### Q3: Nếu hai người dùng khác nhau đăng ký nhưng sử dụng chung một `CompletionToken` để vượt qua kiểm tra eKYC thì sao?
* **Trả lời**: Mỗi `EkycSession` chỉ sinh ra một `CompletionToken` duy nhất khi hoàn thành toàn bộ quy trình xác thực khuôn mặt thành công.
* Khi tiến hành đăng ký tài khoản, hệ thống sẽ kiểm tra xem `CompletionToken` đó đã được sử dụng hay chưa và cập nhật trạng thái session để đảm bảo tính chất **chỉ sử dụng một lần (One-time use)**. Hơn nữa, khóa chính và định danh của mỗi Session eKYC liên kết trực tiếp với hồ sơ duy nhất của Investor, không thể tái sử dụng token cho bất kỳ tài khoản nào khác.

### Q4: Việc lưu trữ ảnh chụp CMND/CCCD và ảnh sinh trắc học khuôn mặt của người dùng được bảo mật như thế nào để tránh rò rỉ dữ liệu nhạy cảm?
* **Trả lời**: 
  * Ảnh CMND/CCCD tải lên được lưu trữ dưới dạng mảng byte mã hóa hoặc lưu trữ trong các Cloud Storage private có phân quyền nghiêm ngặt.
  * Về mặt sinh trắc học, hệ thống không lưu trữ ảnh khuôn mặt thô dạng lâu dài mà chuyển đổi khuôn mặt thành các **Face Templates** (các vectơ đặc trưng số hóa biểu thị khoảng cách giữa các điểm mốc trên khuôn mặt). Các vector này chỉ có ý nghĩa đối với thuật toán so khớp nội bộ của hệ thống và không thể đảo ngược (reverse engineer) để khôi phục lại khuôn mặt gốc của người dùng.

### Q5: Trường hợp ảnh thẻ trên CCCD/CMND quá cũ (chụp từ nhiều năm trước) dẫn đến độ tương đồng thấp khi so khớp khuôn mặt hiện tại, hệ thống xử lý như thế nào?
* **Trả lời**: 
  * Dịch vụ so khớp khuôn mặt sử dụng ngưỡng tin cậy tương đối cao (`matchingThreshold` cấu hình trên Backend).
  * Trong trường hợp người dùng có thay đổi lớn về diện mạo (phẫu thuật, tăng giảm cân hoặc ảnh thẻ quá cũ) khiến độ tương đồng nằm dưới ngưỡng cho phép, hệ thống sẽ ghi nhận lịch sử các lần đối soát thất bại (`RegistrationVerificationAttempt`) kèm điểm số cụ thể. Sau số lần thử thất bại vượt mức quy định, hệ thống sẽ yêu cầu người dùng liên hệ với bộ phận hỗ trợ khách hàng để thực hiện xác minh danh tính ngoại tuyến (Offline Video Call / Manual verification) bởi chuyên viên hệ thống.

