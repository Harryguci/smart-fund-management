Nghiệp vụ Quản lý Danh mục đầu tư (Portfolio Management) được xem là "trái tim" của một quỹ đầu tư, nơi trực tiếp tạo ra lợi nhuận và gia tăng giá trị tài sản cho các nhà đầu tư. Đối với hệ thống Smart Fund Management System (SFMS), phân hệ **Quản lý Danh mục & Giao dịch (Portfolio & Transaction Management)** sẽ là nơi số hóa toàn bộ cơ chế này.

Dưới đây là báo cáo tổng quát về cơ chế quản trị danh mục của một quỹ đầu tư (đặc biệt áp dụng tốt cho mô hình Quỹ thành viên) và cách hệ thống SFMS hỗ trợ từng giai đoạn:

### 1. Phân tích và Tìm kiếm cơ hội đầu tư (Investment Analysis)

Đây là bước khởi đầu của cơ chế quản trị, do các Chuyên viên Phân tích Đầu tư (Investment Analyst) đảm nhiệm.

- **Cơ chế truyền thống:** Chuyên viên tiến hành phân tích toàn diện từ vĩ mô, ngành nghề cho đến tình hình tài chính của từng công ty cụ thể nhằm định vị cơ hội đầu tư hoặc phát hiện sớm các rủi ro. Họ thu thập thông tin, đánh giá báo cáo tài chính, biến động giá và các chính sách kinh tế để lọc ra các cổ phiếu/trái phiếu tiềm năng.
- **Ứng dụng trên SFMS:** Hệ thống trang bị phân hệ **AI Intelligence**, biến quá trình phân tích thủ công thành tự động hóa. Chuyên viên sử dụng **Financial RAG** để AI tự động đọc và trích xuất dữ liệu từ các báo cáo tài chính PDF, kết hợp với **Sentiment Analysis** để đánh giá tâm lý thị trường qua tin tức, từ đó đưa ra dự báo giá tài sản chính xác.

### 2. Ra quyết định và Phân bổ tài sản (Decision Making & Allocation)

Sau khi có kết quả phân tích, Ban quản lý quỹ (Fund Manager) sẽ tiến hành ra quyết định giải ngân.

- **Cơ chế truyền thống:** Việc ra quyết định mua mã chứng khoán nào, với tỷ trọng bao nhiêu phần trăm không được tùy tiện mà bắt buộc phải **tuân thủ nghiêm ngặt theo Điều lệ quỹ** đã cam kết với nhà đầu tư, cũng như các giới hạn đầu tư do pháp luật quy định.
- **Ứng dụng trên SFMS:** Khi Fund Manager thiết lập tỷ trọng danh mục (ví dụ: 60% cổ phiếu, 40% trái phiếu), phân hệ **Quản trị & Tuân thủ (Administration & Compliance)** của SFMS sẽ đóng vai trò gác cổng. Hệ thống sẽ kiểm tra các rào cản pháp lý và tự động chặn hoặc cảnh báo (Risk alerts) nếu lệnh đầu tư vượt quá hạn mức cho phép.

### 3. Thực thi Giao dịch và Quản lý lệnh (Trade Execution)

- **Cơ chế truyền thống:** Quỹ tiến hành đặt lệnh mua các tài sản tài chính trên thị trường (cổ phiếu, trái phiếu, hoặc đôi khi là bất động sản) để đưa vào danh mục.
- **Ứng dụng trên SFMS:** Phân hệ **Quản lý Danh mục & Giao dịch** sẽ quản lý tập trung toàn bộ các lệnh Mua/Bán (buy/sell orders) này. Hệ thống được tích hợp dữ liệu thị trường theo thời gian thực (Real-time market data) thông qua Redis, giúp chuyên viên giao dịch khớp lệnh ở mức giá tối ưu nhất.

### 4. Theo dõi và Giám sát Danh mục (Portfolio Monitoring)

- **Cơ chế truyền thống:** Thị trường luôn biến động, do đó công ty quản lý quỹ phải liên tục theo dõi, nghiên cứu thông tin để có phản ứng phù hợp. Đặc biệt, nếu quỹ đầu tư một khoản vốn lớn để nắm giữ tỷ lệ sở hữu đáng kể tại một công ty, quỹ **phải cử người đại diện tham gia vào Hội đồng quản trị** của công ty đó để trực tiếp giám sát và hỗ trợ điều hành.
- **Ứng dụng trên SFMS:** Dữ liệu thị trường được cập nhật liên tục vào hệ thống giúp cập nhật giá trị định giá của danh mục. Đồng thời, tính năng **Mô phỏng rủi ro (Portfolio Stress Testing)** bằng AI sẽ giúp chuyên viên đo lường xem danh mục hiện tại sẽ bị ảnh hưởng ra sao nếu thị trường xảy ra biến cố xấu.

### 5. Tái cơ cấu và Thoái vốn (Rebalancing & Divestment)

- **Cơ chế truyền thống:** Quỹ không nắm giữ tài sản mãi mãi. Khi các khoản đầu tư đã đạt được mức tỷ suất sinh lời đúng như kỳ vọng ban đầu (chốt lời), hoặc khi xuất hiện các yếu tố bất lợi trên thị trường (cắt lỗ), công ty quản lý quỹ phải **tiến hành thanh lý các khoản đầu tư (thoái vốn)**. Ngoài ra, thủ tục thanh lý toàn bộ danh mục cũng diễn ra khi quỹ đã kết thúc thời hạn hoạt động.
- **Ứng dụng trên SFMS:** Dựa trên các dự báo giá, AI của SFMS có thể tự động đẩy các **Khuyến nghị giao dịch (Trade Recommendations)** đến người quản lý để báo hiệu thời điểm thoái vốn tốt nhất. Khi tài sản được bán ra thu tiền mặt về, hệ thống sẽ tự động hạch toán ghi nhận doanh thu đầu tư.

### 6. Báo cáo Hiệu quả Danh mục (Reporting)

- **Cơ chế truyền thống:** Định kỳ, quỹ phải minh bạch hóa thành quả quản trị của mình bằng cách gửi báo cáo tình hình hoạt động cho các nhà đầu tư, trong đó hai nội dung quan trọng nhất là **Báo cáo chỉ số NAV và Chi tiết danh mục đầu tư hiện tại của quỹ**.
- **Ứng dụng trên SFMS:** Dữ liệu từ phân hệ Quản lý Danh mục sẽ được đồng bộ trực tiếp sang phân hệ **Kế toán & Định giá (NAV)** để tính toán giá trị tài sản ròng tự động. Sau đó, thông qua Cổng thông tin Nhà đầu tư, các báo cáo này sẽ được xuất bản (publish) thẳng lên Dashboard để nhà đầu tư tự tra cứu.
