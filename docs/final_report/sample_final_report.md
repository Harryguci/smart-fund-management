TRƯỜNG ĐẠI HỌC GIAO THÔNG VẬN TẢI
KHOA CÔNG NGHỆ THÔNG TIN
---------------o0o---------------
ĐỒ ÁN TỐT NGHIỆP
ĐỀ TÀI
XÂY DỰNG WEBSITE TỰ ĐỘNG ĐIỀU CHỈNH GIÁ VÀ
DUYỆT ĐƠN THUÊ PHÒNG
Giảng viên hướng dẫn : TS. Trần Văn Dũng
Sinh viên thực hiện : Nguyễn Đức Hưng
Lớp : CNTT3 – K62
Mã sinh viên : 211242321
Hà Nội, 2025
TRƯỜNG ĐẠI HỌC GIAO THÔNG VẬN TẢI
KHOA CÔNG NGHỆ THÔNG TIN
---------------o0o---------------
ĐỒ ÁN TỐT NGHIỆP
ĐỀ TÀI
XÂY DỰNG WEBSITE TỰ ĐỘNG ĐIỀU CHỈNH GIÁ VÀ
DUYỆT ĐƠN THUÊ PHÒNG
Giảng viên hướng dẫn : TS. Trần Văn Dũng
Sinh viên thực hiện : Nguyễn Đức Hưng
Lớp : CNTT3 – K62
Mã sinh viên : 211242321
Hà Nội, 2025
1
LỜI CẢM ƠN
- * *
Lời đầu tiên, em xin gửi lời cảm ơn đến các thầy giáo, cô giáo của trường đại học
Giao Thông Vận Tải Hà Nội, đặc biệt là các thầy, cô giáo trong khoa Công Nghệ Thông
Tin đã tận tình chỉ dạy, truyền đạt cho em những kiến thức trong suốt quá trình học tập
tại trường.
Em cũng xin gửi lời cảm ơn sâu sắc đến thầy Trần Văn Dũng - là người trực tiếp
hướng dẫn, tạo điều kiện và giúp đỡ em trong suốt quá trình thực hiện đồ án tốt nghiệp.
Mặc dù trong quá trình thực hiện đề tài em đã rất cố gắng nhưng do trình độ còn
hạn chế về kiến thức, công nghệ cũng như nghiệp vụ nên trong quá trình thực hiện đề
tài còn có sự thiếu sót. Em rất mong nhận được sự chỉ bảo, đóng góp ý kiến của các thầy
cô để em có điều kiện bổ sung, hoàn thiện hơn đề tài sau này.
Em xin chân thành cảm ơn!
Hà Nội, ngày 26 tháng 05 năm 2025
Sinh viên thực hiện
Nguyễn Đức Hưng
2
MỤC LỤC
LỜI CẢM ƠN ....................................................................................................... 1
DANH MỤC HÌNH ẢNH .................................................................................... 4
DANH MỤC BẢNG BIỂU .................................................................................. 6
LỜI MỞ ĐẦ U ....................................................................................................... 7
CHƯƠNG 1: KHẢO SÁT VÀ PHÂN TÍCH ĐỀ TÀI ......................................... 8
1.1 Mục tiêu và phạm vi của đồ án .........................................................................8
1.2 Khảo sát một trang website quản lý đặt phòng tương tự ..................................8
1.3 Sơ đồ Usecase .................................................................................................11
Usecase với tác nhân khách hàng ...........................................................................11
Usecase với tác nhân nhân viên ..............................................................................12
Usecase với tác nhân quản trị viên .........................................................................13
Usecase Đăng ký .....................................................................................................13
Usecase Đăng nhập .................................................................................................15
Usecase Đặt phòng..................................................................................................16
Usecase Thanh toán ................................................................................................17
Usecase Cập nhật giá phòng tự động ......................................................................19
Usecase Tự động duyệt đặt phòng qua email .........................................................20
Usecase Báo cáo doanh thu ngày............................................................................21
Usecase Cập nhật thông tin khách hàng .................................................................23
1.4 Công nghệ sử dụng .........................................................................................24
1.5 Cài đặt môi trường ..........................................................................................25
CHƯƠNG 2: THIẾT KẾ HỆ THỐNG ............................................................... 27
2.1 Sơ đồ phân rã chức năng.................................................................................27
2.2 Đặc tả chi tiết các chức năng của hệ thống .....................................................28
2.3 Biểu đồ tuần tự ................................................................................................29
2.3.1 Biểu đồ tuần tự Đăng nhập .........................................................................29
2.3.2 Biểu đồ tuần tự Đăng ký .............................................................................30
2.3.3 Biểu đồ tuần tự Đặt phòng ..........................................................................30
2.3.4 Biểu đồ tuần tự Hủy đặt phòng ...................................................................31
2.3.5 Biểu đồ tuần tự Thêm nhân viên....................................................................31
2.3.6 Biểu đồ tuần tự Cập nhật thông tin nhân viên ...............................................32
2.3.7 Biểu đồ tuần tự Xóa nhân viên ......................................................................32
3
```
2.4 Mô hình thực thể (ERD) .................................................................................33
```
2.5 Đặc tả các thực thể ..........................................................................................34
2.5.1 Xác định các thực thể ..................................................................................34
2.5.2 Xác định các thuộc tính, quan hệ ................................................................34
2.6 Thiết kế cơ sở dữ liệu tổng quan ....................................................................35
2.6.1 Các bảng cơ sở dữ liệu chính ......................................................................35
2.6.2 Thiết kế các bảng trong cơ sở dữ liệu .........................................................35
2.6.3 Cài đặt cơ sở dữ liệu vật lý .........................................................................40
2.6.4 Biểu đồ cơ sở dữ liệu ..................................................................................44
CHƯƠNG 3: CÀI ĐẶT CHƯƠNG TRÌNH....................................................... 45
3.1 Các module về quản trị hệ thống ....................................................................45
3.1.1 Module “Đăng ký” ......................................................................................45
3.1.2 Module “Đăng nhập” ..................................................................................46
3.1.3 Module “Cập nhật phòng” ..........................................................................46
3.1.4 Module “Cập nhật dịch vụ” ........................................................................48
3.2 Các module về quản lý đặt phòng...................................................................50
3.2.1 Module “Cập nhật đơn đặt phòng” .............................................................50
3.2.2 Module “Tìm kiếm phòng theo trạng thái” .................................................52
3.2.3 Module “Xuất dữ liệu đặt phòng theo ngày” ..............................................53
3.3 Các module về khách hàng .............................................................................54
3.3.1 Module “Tìm kiếm phòng” .........................................................................54
3.3.2 Module “Xem thông tin phòng” .................................................................55
3.3.3 Module “Hủy/Cập nhật thông tin đơn đặt phòng” ......................................56
3.3.4 Module “Đặt phòng” ...................................................................................58
3.4 Các module về tự động hóa ............................................................................60
3.4.1 Module “Tự động điều chỉnh giá phòng” ...................................................60
3.4.2 Module “Tự động duyệt đơn đặt phòng” ....................................................63
3.5 Đánh giá ..........................................................................................................64
KẾT LUẬN ......................................................................................................... 65
TÀI LIỆU THAM KHẢO ................................................................................... 66
4
DANH MỤC HÌNH ẢNH
Hình 1.1. Giao diện trang chủ. ........................................................................................9
Hình 1.2. Giao diện trang profile.....................................................................................9
Hình 1.3. Giao diện trang đặt phòng. ............................................................................10
Hình 1.4. Sơ đồ use case với tác nhân khách hàng .......................................................11
Hình 1.5. Sơ đồ use case với tác nhân nhân viên. .........................................................12
Hình 1.6. Sơ đồ use case với tác nhân quản trị viên......................................................13
Hình 1.7. Sơ đồ use case đăng ký. .................................................................................13
Hình 1.8. Sơ đồ use case đăng nhập. .............................................................................15
Hình 1.9. Sơ đồ use case đặt phòng. ..............................................................................16
Hình 1.10. Sơ đồ use case thanh toán. ...........................................................................17
Hình 1.11. Sơ đồ use case cập nhật giá phòng tự động. ................................................19
Hình 1.12. Sơ đồ use case tự động duyệt phòng qua email. ..........................................20
Hình 1.13. Sơ đồ use case báo cáo doanh thu ngày. .....................................................21
Hình 1.14. Sơ đồ use case cập nhật thông tin khách hàng. ...........................................23
Hình 1.15. Giao diện Visual Studio Code. ....................................................................25
Hình 1.16. Giao diện Visual Studio...............................................................................26
Hình 1.17. Giao diện akaBot Studio. .............................................................................26
Hình 2.1. Sơ đồ phân rã chức năng. ..............................................................................27
Hình 2.2. Biểu đồ tuần tự đăng nhập. ............................................................................29
Hình 2.3. Biểu đồ tuần tự thống kê. ..............................................................................30
Hình 2.4. Biểu đồ tuần tự đặt phòng. ............................................................................30
Hình 2.5. Biểu đồ tuần tự hủy đặt phòng. .....................................................................31
Hình 2.6. Biểu đồ tuần tự thêm nhân viên. ....................................................................31
Hình 2.7. Biểu đồ tuần tự cập nhật thông tin nhân viên. ...............................................31
Hình 2.8. Biểu đồ tuần tự cập xóa nhân viên. ...............................................................32
```
Hình 2.9. Mô hình thực thể (ERD). ...............................................................................33
```
```
Hình 2.9. Mô hình thực thể (ERD). ...............................................................................33
```
```
Hình 2.10. Mô hình thực thể (ERD). .............................................................................33
```
Hình 2.10. Biểu đồ cơ sở dữ liệu. ..................................................................................44
Hình 3.1. Giao diện đăng ký. .........................................................................................45
5
Hình 3.2. Giao diện đăng nhập. .....................................................................................46
Hình 3.3. Giao diện cập nhật phòng. .............................................................................48
Hình 3.4. Giao diện cập nhật dịch vụ. ...........................................................................50
Hình 3.5. Giao diện cập nhật đơn đặt phòng. ................................................................51
Hình 3.6. Giao diện cập tìm kiếm phòng theo trạng thái. .............................................53
Hình 3.7. Giao diện xuất dữ liệu đặt phòng theo ngày. .................................................54
Hình 3.8. Giao diện tìm kiếm phòng. ............................................................................55
Hình 3.9. Giao diện xem thông tin phòng. ....................................................................56
Hình 3.10. Giao diện hủy/cập nhật thông tin đơn đặt phòng. .......................................57
Hình 3.11. Giao diện đặt phòng.....................................................................................58
Hình 3.12. Giao diện thanh toán. ...................................................................................59
Hình 3.13. Giao diện đặt tour thành công. ....................................................................59
Hình 3.14. Giao diện AkaBot Agent. ............................................................................60
Hình 3.16. Giao diện điều chỉnh giá phòng ...................................................................62
Hình 3.14. Giao diện AkaBot Agent. ............................................................................63
Hình 3.15. Email xác nhận bot chạy thành công ...........................................................63
6
DANH MỤC BẢNG BIỂU
Bảng 1.1. Bảng mô tả use case đăng ký. .......................................................................14
Bảng 1.2. Bảng mô tả use case đăng nhập. ...................................................................15
Bảng 1.3. Bảng mô tả use case đặt phòng. ....................................................................16
Bảng 1.4. Bảng mô tả use case thanh toán. ...................................................................17
Bảng 1.5. Bảng mô tả use case cập nhật giá phòng tự động. ........................................19
Bảng 1.6. Bảng mô tả use case tự động duyệt phòng qua email. ..................................20
Bảng 1.7. Bảng mô tả use case báo cáo doanh thu ngày. ..............................................22
Bảng 1.8. Bảng mô tả use case cập nhật thông tin khách hàng. ....................................23
Bảng 2.1. Bảng đặc tả chức năng cơ sở .........................................................................28
Bảng 2.2. Bảng các thuộc tính, quan hệ. .......................................................................34
Bảng 2.3. Các bảng trong cơ sở dữ liệu ........................................................................35
Bảng 2.4. Bảng users. ....................................................................................................35
Bảng 2.5. Bảng rooms ...................................................................................................36
Bảng 2.6. Bảng bookings...............................................................................................37
Bảng 2.7. Bảng payments. .............................................................................................37
Bảng 2.8. Bảng reviews. ................................................................................................38
Bảng 2.9. Bảng blog. .....................................................................................................38
Bảng 2.10. Bảng coupon. ..............................................................................................38
Bảng 2.11. Bảng coupon_rooms. ..................................................................................39
Bảng 2.12. Bảng services. .............................................................................................39
Bảng 2.13. Bảng service_booking. ................................................................................39
Bảng 2.14. Bảng rooms_avarage_price. ........................................................................40
7
LỜI MỞ ĐẦ U
Trong bối cảnh công nghệ số phát triển mạnh mẽ, các dịch vụ trực tuyến đang ngày càng
đóng vai trò quan trọng, đặc biệt trong ngành khách sạn, du lịch. Đề tài "Xây dựng
website tự động điều chỉnh giá và duyệt đơn thuê phòng" được thực hiện nhằm tạo ra
một nền tảng đặt phòng khách sạn hiện đại, linh hoạt, tích hợp các công nghệ mới như
RPA để nâng cao hiệu quả vận hành và trải nghiệm khách hàng.
Website Luxury Hotel không chỉ đáp ứng nhu cầu đặt phòng trực tuyến, mà còn hỗ trợ
khách sạn tự động hóa một số quy trình như điều chỉnh giá phòng theo thời điểm, duyệt
đơn đặt phòng, qua đó giảm tải công việc thủ công, tăng tốc độ xử lý và tối ưu hóa doanh
thu.
Đồ án tập trung xây dựng website với đầy đủ các chức năng đặt phòng, thanh toán, quản
```
lý phòng, đồng thời tích hợp nền tảng RPA (akaBot) để thực hiện tự động các tác vụ
```
liên quan đến điều chỉnh giá và duyệt đơn, đảm bảo hệ thống hoạt động thông minh, linh
hoạt, dễ dàng mở rộng trong tương lai.
Nội dung của đề tài sẽ được chia ra các phần như sau:
Chương 1: Khảo sát và phân tích đề tài
Trong chương này, em sẽ trình bày bài toán đặt ra về quản lý đặt phòng khách sạn, cách
giải quyết, giới hạn lại phạm vi bài toán. Cũng trong chương này, em sẽ trình bày các
khái niệm về công nghệ sử dụng để giải quyết bài toán. Đồng thời trình bày quy trình
nghiệp vụ về quản lý đặt phòng, bao gồm toàn bộ các nghiệp vụ liên quan đến khách
hàng.
Chương 2: Thiết kế hệ thống
Ởchương này em tập trung chủ yếu vào thiết kế hệ thống, đưa ra sơ đồ phân rã chức
năng, đặc tả các chức năng chính, đặc tả từng chức năng cơ sở, đưa ra mô hình quan hệ
thực thể, mô hình luồng dữ liệu, phân tích thiết kế cơ sở dữ liệu, đặc tả các thực thể, bộ
khóa duy nhất, các quan hệ và ràng buộc.
Chương 3: Cài đặt chương trình
Trong chương 3 này, em sẽ phân loại các module trong bài và đặc tả chi tiết từng module
đã được xây dựng trong website, qua đó giúp có cái nhìn tổng thể và toàn diện về hệ
thống.
Kết luận
Phần kết luận tổng kết những gì đã thực hiện, đánh giá về sản phẩm, cũng như hướng
phát triển đề tài trong tương lai..
8
CHƯƠNG 1: KHẢO SÁT VÀ PHÂN TÍCH ĐỀ TÀI
Chương đầu tiên của đồ án đặt ra các mục tiêu và yêu cầu cần có của website, phân
tích quy trình nghiệp vụ để xây dựng các module phù hợp với bài toán.
1.1 Mục tiêu và phạm vi của đồ án
❖ Đề tài "Xây dựng website tự động điều chỉnh giá và duyệt đơn thuê phòng" nhằm
xây dựng một hệ thống đặt phòng khách sạn hiện đại, đáp ứng đầy đủ các nhu
cầu quản lý, vận hành của khách sạn và tiện ích cho người sử dụng. Ngoài các
tính năng cơ bản, hệ thống còn tích hợp giải pháp tự động hóa quy trình với công
nghệ RPA để nâng cao hiệu quả kinh doanh, tiết kiệm chi phí vận hành và giảm
thiểu sai sót thủ công.
- Nhu cầu thực tế: Nhu cầu quản lý đặt phòng, điều chỉnh giá và duyệt đơn
trong khách sạn ngày càng lớn. Việc xây dựng một website đặt phòng khách
sạn chuyên nghiệp sẽ giúp khách sạn đáp ứng nhanh chóng và hiệu quả nhu
cầu của khách hàng và tối ưu quy trình vận hành.
- Tính cạnh tranh: Việc tích hợp các chức năng tự động hóa (auto-pricing, auto-
```
approve booking) giúp khách sạn rút ngắn thời gian xử lý đơn, giảm thiểu lỗi
```
thủ công, từ đó nâng cao trải nghiệm khách hàng và tăng sức cạnh tranh với
các đối thủ lớn trên thị trường.
- Tính sáng tạo: Ứng dụng đồng thời nền tảng website hiện đại (VueJS, .NET
```
Core) và công nghệ RPA (akaBot) giúp hệ thống vận hành linh hoạt, thông
```
minh, hỗ trợ các nghiệp vụ tự động hóa mà chưa nhiều đối thủ áp dụng.
- Ứng dụng công nghệ: Kết hợp nhiều công nghệ mới: giao diện web thân thiện,
```
bảo mật đa lớp, tích hợp các API dịch vụ (email, SMS, cloud...), đặc biệt sử
```
dụng RPA để tự động điều chỉnh giá và duyệt đơn, giải quyết các quy trình
lặp đi lặp lại nhanh chóng, hiệu quả, chính xác.
❖ Phạm vi đồ án :
Ứng dụng được thiết kế nhằm đáp ứng nhu cầu cho một khách sạn quy mô từ 50-
100 phòng, đáp ứng đầy đủ nghiệp vụ quản lý phòng, đặt phòng, dịch vụ, khách
hàng, báo cáo doanh thu và quản trị hệ thống. Website xây dựng với kiến trúc
```
tách biệt frontend (VueJS), backend (.NET Core), quản trị cơ sở dữ liệu trên SQL
```
```
Server Management Studio (SSMS) và tích hợp nền tảng RPA akaBot cho các
```
nghiệp vụ tự động hóa.
.
1.2 Khảo sát một trang website quản lý đặt phòng tương tự
9
❖ Giao diện website RIXOS:
- Giao diện trang chủ :
Hình 1.1. Giao diện trang chủ.
- Giao diện trang profile
Hình 1.2. Giao diện trang profile.
10
- Giao diện trang đặt phòng
Hình 1.3. Giao diện trang đặt phòng.
11
1.3 Sơ đồ Usecase
Usecase với tác nhân khách hàng
Hình 1.4. Sơ đồ use case với tác nhân khách hàng
12
Usecase với tác nhân nhân viên
Hình 1.5. Sơ đồ use case với tác nhân nhân viên.
13
Usecase với tác nhân quản trị viên
Hình 1. 6. Sơ đồ use case với tác nhân quản trị viên.
Usecase Đăng ký
Hình 1.7. Sơ đồ use case đăng ký.
14
Bảng 1.1. Bảng mô tả use case đăng ký.
Tên ca sử dụng Đăng ký
Tác nhân Khách hàng
Điều kiện đầu vào Có tài khoản gmail hợp lệ
Các luồng sự kiện Luồng sự kiện chính:
● Tác nhân chọn chức năng đăng ký vào hệ thống
● Hệ thống yêu cầu thông tin: họ và tên, gmail hợp
```
lệ, số điện thoại hợp lệ (nếu có), mật khẩu và nhập
```
lại mật khẩu
● Tác nhân nhập các thông tin theo yêu cầu
● Hệ thống sẽ kiểm tra sự hợp lệ của gmail và mật
khẩu. Nếu không hợp lệ sẽ thực hiện luồng phụ 1.
● Hệ thống lưu lại thông tin tài khoản đã đăng ký
Luồng sự kiện phụ:
Dừng việc đăng ký và trả về thông báo cho các tác nhân
Kết quả trả về Quá trình đăng ký thực hiện thành công, khách hàng được
sử dụng các chức năng theo quyền đã cấp
Tên ca sử dụng Đăng ký
15
Usecase Đăng nhập
Hình 1.8. Sơ đồ use case đăng nhập.
Bảng 1.2. Bảng mô tả use case đăng nhập.
Tên ca sử dụng Đăng nhập
Tác nhân Khách hàng, nhân viên, admin
Điều kiện đầu vào Có tài khoản gmail hợp lệ
Các luồng sự kiện Luồng sự kiện chính:
● Tác nhân chọn chức năng đăng ký vào hệ thống.
● Hệ thống yêu cầu thông tin: gmail, mật khẩu của
tài khoản đã đăng ký sử dụng.
● Tác nhân nhập các thông tin theo yêu cầu.
● Hệ thống sẽ kiểm tra sự tồn tại của thông tin đăng
nhập trong hệ thống. Nếu không hợp lệ sẽ thực
hiện luồng phụ 1.
● Hệ thống lưu lại thông tin tài khoản đã đăng ký
Luồng sự kiện phụ:
Dừng việc đăng ký và trả về thông báo cho các tác nhân.
Kết quả trả về Quá trình đăng nhập thực hiện thành công, khách hàng
được sử dụng các chức năng theo quyền đã cấp.
Tên ca sử dụng Đăng nhập
16
Usecase Đặt phòng
Hình 1.9. Sơ đồ use case đặt phòng.
Bảng 1.3. Bảng mô tả use case đặt phòng.
Tác nhân Khách hàng
Mô tả Khách hàng có thể xem thông tin phòng, kiểm tra phòng
trống và đặt phòng
Điều kiện trước Không
Luồng sự kiện chính ● Tác nhân chọn chức năng tìm kiếm phòng vào hệ
thống.
● Hệ thống sẽ đưa ra các lựa chọn về ngày check-in,
check-out, số người lớn, trẻ em, ...
● Tác nhân sẽ chọn các yêu cầu theo mong muốn.
● Chọn phòng phù hợp với yêu cầu bản thân, chọn
thêm các dịch vụ mong muốn và chọn các voucher
tương ứng. Sau đó chọn thanh toán.
● Hệ thống sẽ đưa ra thông tin phương thức thanh
toán nếu người dùng chưa từng thanh toán.
● Tác nhân điền đầy đủ thông tin hệ thống yêu cầu.
● Nếu các thông tin hợp lệ và tiền còn lại đủ cho việc
chi trả thì sẽ tiếp tục không thì sẽ thực hiện luồng
phụ 1.
● Hệ thống lưu thông tin thanh toán của khách hàng
● Gửi thông báo thanh toán thành công về mail và
thông tin của phòng khách hàng đã đặt.
17
Luồng phụ 1:
● Dừng việc thanh toán và trả về thông báo cho tác
nhân.
Luồng sự kiện rẽ nhánh Dừng việc thanh toán và trả về thông báo cho tác nhân
Kết quả Quá trình đặt phòng thành công, khách hàng nhận được
thông tin phòng đặt thành công qua gmail.
Usecase Thanh toán
Hình 1.10. Sơ đồ use case thanh toán.
Bảng 1.3. Bảng mô tả use case thanh toán.
Tên ca sử dụng Thanh toán
Tác nhân Khách hàng
Điều kiện đầu vào Khách hàng đã đặt phòng thành công
Các luồng sự kiện Luồng sự kiện chính:
● Khách hàng chọn phòng và thời gian lưu trú.
18
● Hệ thống hiển thị tổng chi phí, bao gồm giá
phòng, thuế, phí dịch vụ và bất kỳ chi phí bổ sung
nào.
● Khách hàng xác nhận thông tin đặt phòng.
```
● Khách hàng chọn phương thức thanh toán (thẻ tín
```
dụng, thẻ ghi nợ, ví điện tử, chuyển khoản ngân
```
hàng, v.v.).
```
```
● Khách hàng nhập thông tin thanh toán (số thẻ,
```
```
ngày hết hạn, mã bảo mật).
```
● Hệ thống xác minh thông tin và xử lý giao dịch.
● Nếu thanh toán thành công, hệ thống gửi xác nhận
đặt phòng và hóa đơn qua email hoặc SMS cho
khách hàng.
Nếu thanh toán thất bại, hệ thống hiển thị thông báo lỗi và
đề nghị khách hàng thử lại hoặc sử dụng phương thức
thanh toán khác.
Kết quả trả về Quá trình thanh toán thành công, khách hàng hoàn tất
thanh toán và nhận được xác nhận đặt phòng.
Tên ca sử dụng Thanh toán
19
Usecase Cập nhật giá phòng tự động
Hình 1.11. Sơ đồ use case cập nhật giá phòng tự động.
Bảng 1.5. Bảng mô tả use case cập nhật giá phòng tự động.
Tên ca sử dụng Cập nhật giá phòng tự động
Tác nhân akaBot
Điều kiện đầu vào Không
Các luồng sự kiện Luồng sự kiện chính:
● akaBot truy cập các website đặt phòng khách sạn khác để
```
thu thập dữ liệu giá phòng hiện tại (web scraping/calling
```
```
API).
```
● akaBot tổng hợp, xuất dữ liệu giá phòng tham khảo ra
file Excel.
● akaBot lấy danh sách các phòng trong cơ sở dữ liệu
khách sạn của mình.
```
● akaBot so khớp thông tin các phòng (theo loại phòng,
```
```
thời gian, dịch vụ...) với dữ liệu giá tham khảo.
```
● akaBot cập nhật giá mới cho từng phòng phù hợp vào hệ
```
thống quản trị khách sạn (gọi API hoặc cập nhật DB).
```
20
● Hệ thống lưu lại lịch sử cập nhật giá và thông báo kết
```
quả cập nhật (thành công/thất bại).
```
Kết quả trả về Hệ thống thông báo thành công hoặc thất bại khi akaBot cập
nhật giá phòng. Kết quả được gửi qua email của admin.
Usecase Tự động duyệt đặt phòng qua email
Hình 1.12. Sơ đồ use case tự động duyệt phòng qua email.
Bảng 1.6. Bảng mô tả use case tự động duyệt phòng qua email.
Tên ca sử dụng Tự động duyệt phòng qua email
Tác nhân akaBot
Điều kiện đầu vào akaBot đã kết nối hệ thống email quản trị khách sạn và có quyền
truy cập API quản lý phòng.
21
Các luồng sự kiện Luồng sự kiện chính:
```
● akaBot liên tục kiểm tra (hoặc nhận thông báo) có email
```
mới gửi đến hộp thư quản trị với nội dung yêu cầu duyệt
phòng.
● akaBot tự động đọc nội dung email, trích xuất các thông
```
tin cần thiết (mã đặt phòng, thông tin khách hàng, loại
```
```
phòng…).
```
```
● akaBot kiểm tra dữ liệu (nếu cần) và gọi API quản trị để
```
thực hiện duyệt phòng theo thông tin nhận được từ email.
```
● akaBot nhận lại kết quả trả về từ API (thành công/thất
```
```
bại) và lưu lại lịch sử duyệt đơn phòng vào hệ thống.
```
● Nếu cần, akaBot gửi email phản hồi hoặc cập nhật trạng
thái duyệt cho khách hàng hoặc quản trị viên.
Kết quả trả về Hệ thống thông báo thành công hoặc thất bại khi akaBot duyệt
phòng. Kết quả được gửi qua email của admin.
Usecase Báo cáo doanh thu ngày
Hình 1.13. Sơ đồ use case báo cáo doanh thu ngày.
22
Bảng 1.4. Bảng mô tả use case báo cáo doanh thu ngày.
Tên ca sử dụng Báo cáo doanh thu ngày
Tác nhân Nhân viên
Điều kiện đầu vào Nhân viên đã đăng nhập
Các luồng sự kiện Luồng sự kiện chính:
● Nhân viên chọn mục “Báo cáo doanh thu” từ
menu điều hướng.
● Nhân viên chọn hoặc nhập ngày mà họ muốn xem
doanh thu.
● Nhân viên nhấn nút “Tạo báo cáo” để hệ thống
truy xuất dữ liệu.
● Hệ thống tổng hợp doanh thu từ các đặt phòng và
dịch vụ bổ sung cho ngày đã chọn.
● Báo cáo bao gồm tổng doanh thu, doanh thu từ đặt
phòng, doanh thu từ dịch vụ, số lượng đặt phòng,
```
và các khoản chi phí (nếu có).
```
● Nhân viên có thể chọn để tải về báo cáo dưới dạng
PDF hoặc Excel hoặc in báo cáo.
Kết quả trả về Nhân viên có báo cáo doanh thu chi tiết trong khoảng thời
gian đã chọn.
Tên ca sử dụng Báo cáo doanh thu ngày
23
Usecase Cập nhật thông tin khách hàng
Hình 1.14. Sơ đồ use case cập nhật thông tin khách hàng.
Bảng 1.5. Bảng mô tả use case cập nhật thông tin khách hàng.
Tên ca sử dụng Cập nhật thông tin khách hàng
Tác nhân Nhân viên
Điều kiện đầu vào Nhân viên đã đăng nhập
Các luồng sự kiện Luồng sự kiện chính:
● Nhân viên chọn mục “Quản lý khách hàng” từ
menu điều hướng.
● Hệ thống hiển thị danh sách các khách hàng hiện
có trong hệ thống.
```
● Nhân viên nhập thông tin tìm kiếm (tên, số điện
```
```
thoại hoặc địa chỉ email) để tìm kiếm khách hàng.
```
● Nhân viên nhấp vào tên khách hàng trong danh
sách để xem thông tin chi tiết.
● Hệ thống hiển thị thông tin đầy đủ của khách hàng
```
đã chọn (họ tên, số điện thoại, địa chỉ, email, v.v.).
```
● Nhân viên chỉnh sửa các trường thông tin cần cập
```
nhật (ví dụ: số điện thoại, địa chỉ, ghi chú).
```
24
● Nhân viên nhấn nút “Cập nhật” để lưu thay đổi.
● Hệ thống kiểm tra tính hợp lệ của thông tin đã cập
```
nhật (ví dụ: định dạng số điện thoại, email).
```
● Nhân viên có thể quay lại danh sách khách hàng
hoặc thực hiện các tác vụ khác trong hệ thống.
● Hệ thống cập nhật thông tin khách hàng và sẵn
sàng cho các lần truy cập sau.
Kết quả trả về Thông tin khách hàng được cập nhật thành công trong hệ
thống, giúp cho việc quản lý và chăm sóc khách hàng hiệu
quả hơn.
Tên ca sử dụng Cập nhật thông tin khách hàng
1.4 Công nghệ sử dụng
- Javascript: JavaScript là ngôn ngữ lập trình được nhà phát triển sử dụng để
tạo trang web tương tác. Từ làm mới bảng tin trên trang mạng xã hội đến hiển
thị hình ảnh động và bản đồ tương tác, các chức năng của JavaScript có thể
cải thiện trải nghiệm người dùng của trang web. Là ngôn ngữ kịch bản phía
máy khách, JavaScript là một trong những công nghệ cốt lõi của World Wide
Web [1].
- VueJS: VueJS là một framework JavaScript hiện đại dùng để xây dựng giao
diện người dùng cho ứng dụng web. VueJS giúp phát triển các giao diện động,
linh hoạt, có khả năng tái sử dụng thành phần UI, giúp tăng tốc độ phát triển
và tối ưu trải nghiệm người dùng. VueJS phù hợp để phát triển các hệ thống
đặt phòng có nhiều tương tác và cập nhật dữ liệu theo thời gian thực. [2].
- .NET Core:: .NET Core là nền tảng lập trình đa nền tảng do Microsoft phát
triển, dùng để xây dựng các hệ thống backend mạnh mẽ, bảo mật, dễ mở rộng.
.NET Core hỗ trợ tốt các giao thức API RESTful, kết nối cơ sở dữ liệu và tích
hợp các dịch vụ bên ngoài, phù hợp với các dự án quản lý dữ liệu lớn như
website đặt phòng khách sạn. [3].
- SQL Server (SSMS): SQL Server là hệ quản trị cơ sở dữ liệu quan hệ mạnh
mẽ của Microsoft, dùng để lưu trữ, truy vấn, xử lý và bảo mật dữ liệu phòng,
```
khách hàng, giao dịch. SSMS (SQL Server Management Studio) là công cụ
```
quản lý, thao tác trực quan với database, hỗ trợ sao lưu và phục hồi dữ liệu
hiệu quả [4].
25
- RPA akaBot: akaBot là một nền tảng tự động hóa quy trình nghiệp vụ
```
(Robotic Process Automation – RPA) hàng đầu tại Việt Nam, được phát triển
```
bởi FPT Software. RPA là công nghệ sử dụng phần mềm robot để mô phỏng
các thao tác lặp đi lặp lại của con người trên giao diện máy tính, nhằm tự động
hóa các quy trình kinh doanh, nghiệp vụ trong doanh nghiệp.
- akaBot cung cấp môi trường thiết kế quy trình (akaBot Studio) với giao diện
kéo thả trực quan, cho phép người dùng không cần biết lập trình chuyên sâu
vẫn có thể tạo ra các kịch bản tự động hóa linh hoạt. Ngoài ra, akaBot hỗ trợ
```
quản lý và vận hành các robot (akaBot Center, akaBot Agent), giúp giám sát,
```
phân quyền và lên lịch thực hiện các nhiệm vụ tự động hóa một cách dễ
dàng[5].
1.5 Cài đặt môi trường
Sau đây em xin giới thiệu về cách cài đặt và cấu hình môi trường phát triển trên hệ
điều hành Microsoft Windows:
Môi trường :
- Visual Studio Code: là trình soạn thảo mã nguồn mở cho phép biên tập, soạn
thảo các đoạn code để hỗ trợ trong quá trình thực hiện, thiết kế website [6].
- Visual Studio: là trình soạn thảo mã nguồn mở cho phép biên tập, soạn thảo
các đoạn code để hỗ trợ trong quá trình thực hiện, thiết kế website [7].
- akaBot Studio: là trình soạn thảo mã nguồn mở cho phép biên tập, soạn thảo
các đoạn code để hỗ trợ trong quá trình thực hiện thiết kế RPA[8].
Hình 1.15. Giao diện Visual Studio Code.
26
Hình 1.16. Giao diện Visual Studio.
Hình 1.17. Giao diện akaBot Studio.
Kết luận: Tổng kết lại, ở chương này chúng ta đã phân tích nghiệp vụ, mục tiêu và yêu
cầu của phần mềm. Bên cạnh đó là chỉ ra những công nghệ sẽ được sử dụng suốt quá
trình xây dựng phần mềm.
27
CHƯƠNG 2: THIẾT KẾ HỆ THỐNG
Trong chương này, em sẽ thực hiện xây dựng hệ thống, đặc tả các chức năng, xây
dựng cơ sở dữ liệu phục vụ cho các quy trình nghiệp vụ, yêu cầu đã đề ra cho đồ án này.
2.1 Sơ đồ phân rã chức năng
Ởphần trên, chúng ta đã áp dụng phương pháp mô hình hoá quy trình để xây dựng
mô hình quy trình nghiệp vụ. Mục tiêu của phần phân tích chức năng này là đưa ra được
sơ đồ phân rã chức năng tổng quát của chương trình. Mô hình chức năng có mối quan
hệ chặt chẽ với mô hình quy trình, đó chính là các chức năng mà hệ thống đưa ra nhằm
hỗ trợ cho các bước nghiệp vụ. Từ các mô hình quy trình đó, chúng ta đưa ra được sơ
đồ phân rã chức năng dưới đây:
Hình 2.1. Sơ đồ phân rã chức năng.
28
2.2 Đặc tả chi tiết các chức năng của hệ thống
❖ Đặc tả chức năng chính:
- Quản lý người dùng: Đây là phần quản lý hệ thống của trang web, chịu trách
nhiệm quản lý người dùng và thông tin hệ thống.
- Quản lý phòng: Cung cấp các loại tour, lịch trình tour và các tour với các
thuộc tính của chúng.
- Quản lý hệ thống: Phần này liên quan đến quản lý tương tác của khách hàng
trên web.
- Quản lý bán hàng: Phần này liên quan đến quản lý việc bán hàng và ghi chép
liên quan đến giao dịch.
❖ Đặc tả chức năng cơ sở :
Bảng 2.1. Bảng đặc tả chức năng cơ sở.
STT Tên chức năng Miêu tả
1 Đăng ký và đăng nhập
- Tạo tài khoản, xác thực qua email/SMS, đăng nhập
bằng nhiều phương thức, hỗ trợ quên mật khẩu/khôi
phục.
2
Tìm kiếm và lọc
phòng
```
-Tìm kiếm phòng theo ngày, loại phòng, giá, tiện nghi;
```
lọc theo giá, diện tích, số người ở tối đa.
3 Xem chi tiết phòng
```
-Hiển thị chi tiết phòng (ảnh, mô tả, giá, diện tích, tiện
```
```
nghi, đánh giá, lịch sử giá, khuyến mãi hiện tại).
```
4 Đặt phòng
-Khách chọn phòng, nhập thông tin, chọn dịch vụ kèm
theo, xem tổng chi phí và nhận xác nhận sau khi thanh
toán.
5 Thanh toán trực tuyến
- Hỗ trợ nhiều phương thức thanh toán; bảo mật giao
dịch bằng cổng thanh toán.
6 Quản lý đặt phòng
- Nhân viên xem/cập nhật/hủy đặt phòng, quản lý tình
trạng phòng trống, xuất báo cáo theo thời gian.
7
Quản lý phòng và dịch
vụ
-Thêm/sửa/xóa phòng, quản lý các dịch vụ đi kèm, cấu
hình khuyến mãi, mã giảm giá, gói dịch vụ đặc biệt.
29
8 Báo cáo và phân tích
- Cung cấp báo cáo đặt phòng, doanh thu, phòng trống;
phân tích dữ liệu, dự báo xu hướng đặt phòng.
9
Quản lý người dùng
và phân quyền
- Tạo/sửa/xóa tài khoản nhân viên/quản trị viên, phân
quyền chi tiết, ghi lịch sử hoạt động người dùng.
10
Tự động điều chỉnh
giá phòng
- Lấy dữ liệu giá phòng thị trường, so sánh biến động,
tự động cập nhật giá lên hệ thống cho admin xác
nhận.
11
Tự động duyệt đơn đặt
phòng
- Tự động nhận và xử lý đơn đặt phòng, gửi thông báo
trạng thái duyệt cho nhân viên.
2.3 Biểu đồ tuần tự
2.3.1 Biểu đồ tuần tự Đăng nhập
Hình 2.2. Biểu đồ tuần tự đăng nhập.
30
2.3.2 Biểu đồ tuần tự Đăng ký
Hình 2.3. Biểu đồ tuần tự thống kê.
2.3.3 Biểu đồ tuần tự Đặt phòng
Hình 2.4. Biểu đồ tuần tự đặt phòng.
31
2.3.4 Biểu đồ tuần tự Hủy đặt phòng
Hình 2.5. Biểu đồ tuần tự hủy đặt phòng.
2.3.5 Biểu đồ tuần tự Thêm nhân viên
Hình 2.6. Biểu đồ tuần tự thêm nhân viên.
32
2.3.6 Biểu đồ tuần tự Cập nhật thông tin nhân viên
Hình 2.7. Biểu đồ tuần tự cập nhật thông tin nhân viên.
2.3.7 Biểu đồ tuần tự Xóa nhân viên
Hình 2.8. Biểu đồ tuần tự xóa nhân viên.
33
```
2.4 Mô hình thực thể (ERD)
```
```
Hình 2.9. Mô hình thực thể (ERD).
```
34
2.5 Đặc tả các thực thể
2.5.1 Xác định các thực thể
Các thực thể: users, rooms, bookings, payments, reviews, blog, coupon, coupon_rooms,
services, service_booking, rooms_avarage_price.
2.5.2 Xác định các thuộc tính, quan hệ
Bảng 2.2. Bảng các thuộc tính, quan hệ.
STT Thực thể Các thuộc tính
1 users
#UserId, name, email, password, phone,
address, image, status, created_at,
updated_at, ...
2 rooms
#RoomId, room_type, description, price,
image_url, status, quantity, quantities_left,
created_at, updated_at, ...
3 bookings
```
#BookingId, UserId (FK), RoomId (FK),
```
check_in_date, check_out_date,
booking_date, status, total_price,
discount_amount, quantity, created_at,
updated_at
4 payments
```
#PaymentId, BookingId (FK),
```
payment_method, payment_status, amount,
payment_date, created_at, updated_at
5 reviews
```
#ReviewId, UserId (FK), RoomId (FK),
```
rating, comment, created_at, updated_at
6 blog
```
#BlogId, UserId (FK), image, blog_title,
```
blog_author, blog_time, blog_description,
created_at, updated_at
7 coupon
#CouponId, coupon_name, coupon_code,
coupon_money, coupon_qty, status,
created_at, updated_at
```
8 coupon_rooms CouponId (FK), RoomId (FK), created_at
```
35
9 services
#ServiceId, name, description, price, status,
image_url, created_at, updated_at
10 service_booking
```
#ServiceBookingId, ServiceId (FK),
```
```
BookingId (FK)
```
11 rooms_avarage_price
#Id, room_type, price, avarage_price,
price_volatility, created_at, updated_at
2.6 Thiết kế cơ sở dữ liệu tổng quan
2.6.1 Các bảng cơ sở dữ liệu chính
Bảng 2.3. Các bảng trong cơ sở dữ liệu
STT Tên bảng Giải thích
1 users Bảng người dùng
2 rooms Bảng thông tin phòng
3 bookings Bảng đặt phòng
4 payments Bảng thanh toán
5 reviews Bảng đánh giá phòng của khách hàng
6 blog Bảng bài viết/blog của người dùng
7 coupon Bảng mã giảm giá
8 coupon_rooms Bảng liên kết mã giảm giá - phòng
9 services Bảng dịch vụ đi kèm phòng
10 service_booking Bảng liên kết dịch vụ với booking
11 rooms_avarage_price Bảng lưu giá phòng trung bình, biến động
2.6.2 Thiết kế các bảng trong cơ sở dữ liệu
```
❖ Bảng người dùng (users):
```
Bảng 2.4. Bảng users.
36
Tên
thực
thể
Kiểu dữ liệu Ràng buộc Mô tả Tên thực thể
UserId bigint Primary key
Mã người
dùng
UserId
```
name varchar(191) Not null Họ tên name
```
```
email varchar(191) Unique Email email
```
passwo
rd
```
varchar(191) Not null Mật khẩu password
```
```
phone varchar(191) Null
```
Số điện
thoại
phone
addres
s
```
varchar(191) Null Địa chỉ address
```
```
image varchar(191) Null
```
Ảnh đại
diện
image
status tinyint Not null Trạng thái status
created
_at
datetime Not null
Thời gian
tạo
created_at
update
d_at
datetime Not null
Thời gian
cập nhật
updated_at
```
❖ Bảng thông tin phòng (rooms):
```
Bảng 2.5. Bảng rooms.
STT Tên thực thể Kiểu dữ liệu Ràng buộc Mô tả
1 RoomId int Primary key Mã phòng
```
2 room_type varchar(191) Not null Loại phòng
```
3 description text Not null Mô tả
```
4 price decimal(10,2) Null Giá phòng
```
5 image_url varchar Not null Ảnh phòng
6 status tinyint Not null Tình trạng phòng
7 quantity int Not null Số lượng
8 quantities_left int Not null Số phòng còn lại
9 created_at datetime Not null Thời gian tạo
10 updated_at datetime Not null Thời gian cập nhật
37
```
❖ Bảng bookings (đặt phòng):
```
Bảng 2.6. Bảng bookings.
STT Tên thực thể Kiểu dữ liệu Ràng buộc Mô tả
1 BookingId int Primary key Mã đặt phòng
2 UserId bigint Foreign key Mã người dùng
3 RoomId int Foreign key Mã phòng
4 check_in_date datetime Not null Ngày nhận phòng
5 check_out_date datetime Not null Ngày trả phòng
6 booking_date datetime Not null Ngày đặt phòng
7 status tinyint Not null
Trạng thái đặt
phòng
```
8 total_price decimal(10,2) Null Tổng tiền
```
```
9 discount_amount decimal(10,2) Null Tiền giảm giá
```
10 quantity int Null
Số lượng phòng
đặt
11 created_at datetime Not null Thời gian tạo
12 updated_at datetime Not null Thời gian cập nhật
```
❖ Bảng payments (thanh toán):
```
Bảng 2.7. Bảng payments.
STT Tên thực thể Kiểu dữ liệu Ràng buộc Mô tả
1 PaymentId int Primary key Mã thanh toán
2 BookingId int Foreign key Mã đặt phòng
```
3 payment_method varchar(191) Not null
```
Phương thức thanh
toán
4 payment_status tinyint Null
Trạng thái thanh
toán
```
5 amount decimal(10,2) Null Số tiền thanh toán
```
6 payment_date datetime Null Ngày thanh toán
7 created_at datetime Not null Thời gian tạo
8 updated_at datetime Not null Thời gian cập nhật
38
```
❖ Bảng reviews (đánh giá):
```
Bảng 2.8. Bảng reviews.
STT Tên thực thể Kiểu dữ liệu Ràng buộc Mô tả
1 ReviewId bigint Primary key Mã đánh giá
2 UserId bigint Foreign key Mã người dùng
3 RoomId int Foreign key Mã phòng
4 rating int Not null Số sao đánh giá
5 comment varchar Null Bình luận
6 created_at datetime Not null Thời gian tạo
7 updated_at datetime Not null Thời gian cập nhật
```
❖ Bảng blog (bài viết):
```
Bảng 2.9. Bảng blog.
STT Tên thực thể Kiểu dữ liệu Ràng buộc Mô tả
1 BlogId int Primary key Mã bài viết
2 UserId bigint Foreign key Mã người dùng
3 image varchar Not null Ảnh
```
4 blog_title varchar(191) Null Tiêu đề
```
```
5 blog_author varchar(191) Null Tác giả
```
6 blog_time datetime Null Thời gian đăng
7 blog_description text Null Nội dung
8 created_at datetime Not null Thời gian tạo
9 updated_at datetime Not null Thời gian cập nhật
```
❖ Bảng coupon (mã giảm giá):
```
Bảng 2.10. Bảng coupon.
STT Tên thực thể Kiểu dữ liệu Ràng buộc Mô tả
1 CouponId int Primary key Mã giảm giá
```
2 coupon_name varchar(191) Not null Tên mã giảm giá
```
```
3 coupon_code varchar(191) Not null Mã code
```
```
4 coupon_money decimal(10,2) Null Số tiền giảm giá
```
39
5 coupon_qty int Null Số lượng mã
6 status int Not null Trạng thái
7 created_at datetime Not null Thời gian tạo
8 updated_at datetime Not null Thời gian cập nhật
```
❖ Bảng coupon_rooms (liên kết mã giảm giá - phòng):
```
Bảng 2.11. Bảng coupon_rooms.
STT Tên thực thể Kiểu dữ liệu Ràng buộc Mô tả
1 CouponId int Foreign key Mã giảm giá
2 RoomId int Foreign key Mã phòng
3 created_at datetime Not null Thời gian tạo
```
❖ Bảng services (dịch vụ):
```
Bảng 2.12. Bảng services.
STT Tên thực thể Kiểu dữ liệu Ràng buộc Mô tả
1 ServiceId bigint Primary key Mã dịch vụ
```
2 name varchar(255) Not null Tên dịch vụ
```
3 description text Null Mô tả dịch vụ
```
4 price decimal(10,2) Null Giá dịch vụ
```
5 status tinyint Null Trạng thái
6 image_url varchar Null Ảnh dịch vụ
7 created_at datetime Not null Thời gian tạo
8 updated_at datetime Not null Thời gian cập nhật
```
❖ Bảng service_booking (liên kết dịch vụ - đặt phòng):
```
Bảng 2.13. Bảng service_booking.
STT Tên thực thể Kiểu dữ liệu Ràng buộc Mô tả
1 ServiceBookingId bigint Primary key Mã liên kết
2 ServiceId bigint Foreign key Mã dịch vụ
3 BookingId int Foreign key Mã đặt phòng
40
```
❖ Bảng rooms_avarage_price (giá phòng trung bình)
```
Bảng 2.14. Bảng rooms_avarage_price.
STT Tên thực thể Kiểu dữ liệu Ràng buộc Mô tả
1 Id int Primary key Mã bản ghi
```
2 room_type varchar(191) Not null Loại phòng
```
```
3 price decimal(10,2) Not null Giá hiện tại
```
```
4 avarage_price decimal(10,2) Not null Giá trung bình
```
5 price_volatility int Not null Độ biến động giá
6 created_at datetime Not null Thời gian tạo
7 updated_at datetime Not null Thời gian cập nhật
2.6.3 Cài đặt cơ sở dữ liệu vật lý
❖ Bảng users
41
❖ Bảng rooms
❖ Bảng bookings
❖ Bảng payments
42
❖ Bảng reviews
❖ Bảng blog
❖ Bảng coupon
❖ Bảng coupon_rooms
43
❖ Bảng services
❖ Bảng service_booking
❖ Bảng rooms_avarage_price
44
2.6.4 Biểu đồ cơ sở dữ liệu
Hình 2.10. Biểu đồ cơ sở dữ liệu.
Kết luận: Tổng kết lại, ở chương 2, em đã xây dựng cơ sở dữ liệu và thực hiện mô tả
các chức năng cần thiết của website. Cơ sở dữ liệu đã được cài đặt và đảm bảo khai báo
đủ các ràng buộc như unique keys, khóa chính, khóa ngoại.
45
CHƯƠNG 3: CÀI ĐẶT CHƯƠNG TRÌNH
Ởchương 3 này, em sẽ thực hiện cài đặt các module, cài đặt môi trường. Cùng với
đó là mô tả các chức năng, người thực hiện, yêu cầu, thực thi các nhiệm vụ trên
view trực tiếp.
3.1 Các module về quản trị hệ thống
3.1.1 Module “Đăng ký”
- Mô tả: Cho phép người dùng vào đăng ký tài khoản.
- Người thực hiện: Người dùng.
- Khi người dùng muốn đặt phòng thì sẽ phải đăng ký để có tài khoản đăng nhập.
Khi đăng ký thành công thì thông tin khách hàng sẽ được lưu vào bảng “users”.
Hình 3.1. Giao diện đăng ký.
46
3.1.2 Module “Đăng nhập”
- Mô tả: Cho phép người dùng có tài khoản đăng nhập vào website.
- Người thực hiện: Người dùng.
- Người dùng đăng nhập bằng địa chỉ email đã đăng ký sau đó hệ thống sẽ kiểm
tra thông tin mà người dùng đăng nhập có trùng khớp không.
Hình 3.2. Giao diện đăng nhập.
3.1.3 Module “Cập nhật phòng”
Xem danh sách phòng
- Mô tả: Quản trị viên đăng nhập vào để xem quản lý các phòng.
- Người thực hiện: Quản trị viên.
- Khi quản trị viên muốn xem thông tin các phòng, hệ thống sẽ xuất dữ liệu từ bảng
“rooms” để lấy ra danh sách các phòng.
Thêm mới
- Mô tả: Quản trị viên chọn mục thêm mới.
- Người thực hiện: Quản trị viên.
- Khi quản trị viên nhập đầy đủ thông tin về phòng xong chọn lưu, hệ thống sẽ
kiểm tra thông tin và sẽ lưu vào bảng “rooms”.
47
Sửa thông tin
- Mô tả: Quản trị viên muốn xem chi tiết hoặc sửa thông tin về phòng.
- Người thực hiện: Quản trị viên.
- Khi quản trị viên muốn sửa đổi thông tin về phòng thì click vào nút “Sửa”. Hệ
thống sẽ lấy ra thông tin chi tiết về phòng đó. Sau khi quản trị viên sửa đổi thông
tin và click vào nút “Lưu” thì các thông tin sửa đổi sẽ được cập nhật lại trong
bảng.
Xóa phòng
- Mô tả: Quản trị viên muốn xóa phòng.
- Người thực hiện: Quản trị viên.
- Khi quản trị viên muốn xóa phòng thì click vào nút “Xóa”. Hệ thống sẽ hiển thị
thông báo hỏi bạn muốn xóa không, nếu ấn vào “Ok” thì hệ thống sẽ xóa phòng
đó ra khỏi bảng “rooms”.
48
Hình 3.3. Giao diện cập nhật phòng.
3.1.4 Module “Cập nhật dịch vụ”
Xem danh sách dịch vụ
- Mô tả: Quản trị viên đăng nhập vào để xem quản lý các dịch vụ.
- Người thực hiện: Quản trị viên.
- Khi quản trị viên muốn xem thông tin các dịch vụ, hệ thống sẽ xuất dữ liệu từ
bảng “services” để lấy ra danh sách các dịch vụ.
Thêm mới
- Mô tả: Quản trị viên chọn mục thêm mới.
- Người thực hiện: Quản trị viên.
- Khi quản trị viên nhập đầy đủ thông tin về dịch vụ xong chọn lưu, hệ thống sẽ
kiểm tra thông tin và sẽ lưu vào bảng “services”.
Sửa thông tin
- Mô tả: Quản trị viên muốn xem chi tiết hoặc sửa thông tin về dịch vụ.
- Người thực hiện: Quản trị viên.
- Khi quản trị viên muốn sửa đổi thông tin về dịch vụ thì click vào nút “Sửa”. Hệ
thống sẽ lấy ra thông tin chi tiết về dịch vụ đó. Sau khi quản trị viên sửa đổi thông
49
tin và click vào nút “Lưu” thì các thông tin sửa đổi sẽ được cập nhật lại trong
bảng.
Xóa tin tức
- Mô tả: Quản trị viên muốn xóa dịch vụ.
- Người thực hiện: Quản trị viên.
- Khi quản trị viên muốn xóa dịch vụ thì click vào nút “Xóa”. Hệ thống sẽ hiển thị
thông báo hỏi bạn muốn xóa không, nếu ấn vào “Ok” thì hệ thống sẽ xóa dịch vụ
đó ra khỏi bảng “services”.
50
Hình 3.4. Giao diện cập nhật dịch vụ.
3.2 Các module về quản lý đặt phòng
3.2.1 Module “Cập nhật đơn đặt phòng”
Xem danh sách đơn đặt
- Mô tả: Quản trị viên đăng nhập vào để xem, quản lý các đơn đặt.
- Người thực hiện: Quản trị viên.
- Khi quản trị viên muốn xem thông tin các đơn đặt, hệ thống sẽ xuất dữ liệu từ
bảng “bookings” để lấy ra danh sách các đơn đặt phòng.
Sửa thông tin
- Mô tả: Quản trị viên muốn xem chi tiết hoặc sửa thông tin về đơn đặt phòng.
- Người thực hiện: Quản trị viên hoặc nhân viên.
- Khi quản trị viên muốn sửa đổi thông tin về đơn đặt thì click vào nút “Sửa”. Hệ
thống sẽ lấy ra thông tin chi tiết về đơn đặt đó. Sau khi quản trị viên sửa đổi thông
tin và click vào nút “Lưu” thì các thông tin sửa đổi sẽ được cập nhật lại trong
bảng.
Xóa loại tour
- Mô tả: Quản trị viên muốn xóa đơn đặt phòng.
51
- Người thực hiện: Quản trị viên.
- Khi quản trị viên muốn xóa đơn đặt thì click vào nút “Xóa”. Hệ thống sẽ hiển thị
thông báo hỏi bạn muốn xóa không, nếu ấn vào “Ok” thì hệ thống sẽ xóa đơn đặt
đó ra khỏi bảng “bookings”.
Hình 3.5. Giao diện cập nhật đơn đặt phòng.
52
3.2.2 Module “Tìm kiếm phòng theo trạng thái”
Xem danh sách trạng thái các phòng
- Mô tả: Quản trị viên hoặc nhân viên đăng nhập vào để xem trạng thái các phòng.
- Người thực hiện: Quản trị viên hoặc nhân viên.
- Khi quản trị viên hoặc nhân viên muốn xem trạng thái các phòng hệ thống sẽ
trích xuất dữ liệu từ các bảng rooms và bookings ra.
Tìm kiếm phòng theo trạng thái
- Mô tả: Quản trị viên hoặc nhân viên muốn tìm kiếm phòng theo trạng thái.
- Người thực hiện: Quản trị viên hoặc nhân viên.
- Khi quản trị viên hoặc nhân viên muốn tìm kiếm phòng theo điều kiện cụ thể sẽ
ấn vào nút “Find available rooms” để tìm được phòng còn trống theo điều kiện
lọc.
-
53
Hình 3.6. Giao diện cập tìm kiếm phòng theo trạng thái.
3.2.3 Module “Xuất dữ liệu đặt phòng theo ngày”
Xuất dữ liệu đặt phòng theo ngày
- Mô tả: Quản trị viên đăng nhập vào để xem quản lý các đơn đặt theo ngày.
- Người thực hiện: Quản trị viên.
- Khi quản trị viên muốn xem thông tin các đơn đặt theo ngày, hệ thống sẽ xuất dữ
liệu từ bảng “bookings” để lấy ra danh sách các đơn đặt theo ngày.
54
Hình 3.7. Giao diện xuất dữ liệu đặt phòng theo ngày.
3.3 Các module về khách hàng
3.3.1 Module “Tìm kiếm phòng”
- Mô tả: Cho phép khách hàng tìm kiếm phòng mà mình muốn đặt.
- Người thực hiện: Khách hàng.
- Khi khách hàng tìm kiếm tour bằng các thông tin như loại phòng, loại giường,
kích thước, giá phòng rồi click vào nút “Advance search” thì hệ thống sẽ trả về
các danh sách phòng mà khách hàng cần tìm.
55
Hình 3.8. Giao diện tìm kiếm phòng.
3.3.2 Module “Xem thông tin phòng”
- Mô tả: Khách hàng muốn xem thông tin chi tiết của phòng để tham khảo trước
khi đặt phòng.
- Người thực hiện: Khách hàng.
- Khi khách hàng chọn xem chi tiết một phòng, hệ thống sẽ hiển thị đầy đủ thông
```
tin về phòng (tên phòng, loại phòng, giá, diện tích, tiện nghi, hình ảnh, trạng
```
```
thái, đánh giá...). Thông tin được lấy từ bảng “rooms” và trả về cho khách hàng.
```
56
Hình 3.9. Giao diện xem thông tin phòng.
3.3.3 Module “Hủy/Cập nhật thông tin đơn đặt phòng”
Xem thông tin người dùng
- Mô tả: Người dùng muốn xem hồ sơ cá nhân của mình thì phải đăng nhập vào
trang web.
- Người thực hiện: Khách hàng.
- Khi khách hàng muốn xem thông tin đơn đặt phòng cá nhân của mình, hệ thống
sẽ xuất dữ liệu từ bảng “bookings” để lấy ra thông tin cá nhân của mình.
Xem lịch sử đặt phòng
57
- Mô tả: Khách hàng muốn xem lịch sử đặt phòng của mình thì phải đăng nhập vào
trang web.
- Người thực hiện: Khách hàng.
- Khi người dùng muốn xem lịch sử đặt tour của mình, hệ thống sẽ xuất dữ liệu từ
bảng “bookings” để lấy ra danh sách đặt tour đã đặt.
Hủy đơn đặt phòng
- Mô tả: Khách hàng muốn hủy đơn đặt phòng hiện tại của mình.
- Người thực hiện: Khách hàng.
- Khi khách hàng hủy đơn đặt phòng hiện tại của mình sẽ bấm vào nút “Cancle”.
Sẽ có một thông báo xác nhận hiện lên nếu khách hàng bấm “OK” thì đơn đặt đó
sẽ được hủy và cập nhật dữ liệu vào bảng “bookings”
Yêu cầu hoàn tiền
- Mô tả: Khách hàng muốn yêu cầu hoàn tiền.
- Người thực hiện: Khách hàng.
- Khi khách muốn yêu cầu hoàn tiền sẽ bấm vào nút “Refund”.Nếu hệ thống xác
nhận thỏa mãn điều kiện hoàn tiền thì sẽ chấp nhận và cập nhật dữ liệu vào bảng
“bookings”.
Hình 3.10. Giao diện hủy/cập nhật thông tin đơn đặt phòng.
58
3.3.4 Module “Đặt phòng”
- Mô tả: Khách hàng muốn đặt phòng.
- Người thực hiện: Khách hàng.
- Khi khách hàng muốn đặt phòng khách sạn, đầu tiên sẽ nhấn nút “Booking Now”
xong sau đó điền các thông tin cần thiết rồi sau đó nhấn nút “Orders” thì các
thông tin sẽ được thêm vào bảng “bookings”.
Hình 3.11. Giao diện đặt phòng.
59
- Khi khách hàng đã nhấn vào nút “Orders” với phương thức thanh toán qua
VNPay sẽ chuyển sang giao diện thanh toán.
Hình 3.12. Giao diện thanh toán.
- Khi thanh toán thành công thì sẽ cập nhật lại trạng thái trong bảng “bookings”.
Hình 3.13. Giao diện đặt tour thành công.
60
3.4 Các module về tự động hóa
3.4.1 Module “Tự động điều chỉnh giá phòng”
Chạy bot để cập nhật giá phòng hiện tại
- Mô tả: Quản trị viên đăng nhập vào AkaBot Agent để chạy bot.
- Người thực hiện: AkaBot.
- Khi bot chạy hoàn tất, admin sẽ nhận được email thông báo bao gồm giá phòng
hiện tại và sự thay đổi so với giá phòng ở lần chạy bot cuối cùng.
Hình 3.14. Giao diện AkaBot Agent.
61
Hình 3.15. Email xác nhận bot chạy thành công.
Xem giá phòng
- Mô tả: Quản trị viên đăng nhập vào trang quản trị của hệ thống web để xem thông
tin giá phòng bot cập nhật.
- Người thực hiện: Quản trị viên.
- Khi bot chạy hoàn tất giá phòng trong “Market Price Tracking” ở trang quản trị
sẽ được cập nhật, admin có thể vào theo dõi và cập nhật giá phòng này.
62
Hình 3.16. Giao diện điều chỉnh giá phòng
Cập nhật điều chỉnh giá
- Mô tả: Quản trị viên muốn cập nhật giá phòng mà bot khảo sát được.
- Người thực hiện: Quản trị viên.
- Quản trị viên chọn một trong hai lựa chọn là “Apply to volatility change” để áp
dụng thay đổi giá phòng theo mức tăng % của bot khảo sát được hoặc chọn
“Change to market price” để cập nhật thành giá phòng mà bot khảo sát được.
Hình 3.17. Giao diện cập nhật giá phòng theo bot.
63
3.4.2 Module “Tự động duyệt đơn đặt phòng”
Tự động duyệt đơn đặt phòng
- Mô tả: Quản trị viên đăng nhập vào xác nhận đơn đặt.
- Người thực hiện: AkaBot.
- Khi người dùng đặt phòng sẽ gửi một email xác nhận tới quản trị viên để chờ
duyệt, lúc này bot sẽ vào duyệt những email này để xác nhận đặt phòng. Sau khi
duyệt đơn bot sẽ gửi email về cho admin thông báo trạng thái duyệt.
Hình 3.14. Giao diện AkaBot Agent.
Hình 3.14. Email xác nhận bot chạy thành công
64
3.5 Đánh giá
Dù đã cố gắng hoàn thiện phát triển hệ thống một cách đầy đủ, hệ thống hiện tại của
em vẫn còn một số nhược điểm. Về cơ bản, hệ thống cho phép admin quản lý các thông
tin phòng, loại phòng, khách hàng và thực hiện các thao tác cập nhật, sửa, xóa. Khách
hàng có thể tìm kiếm, xem thông tin và đặt phòng trực tuyến. Đặc biệt, hệ thống đã tích
```
hợp các module RPA (Robotic Process Automation) để tự động hóa các tác vụ như
```
điều chỉnh giá phòng theo biến động thị trường và duyệt đơn đặt phòng, giúp tiết kiệm
thời gian, giảm thiểu sai sót thủ công và nâng cao hiệu suất quản lý:
- Tính chính xác: Tính chính xác là yếu tố quan trọng đối với mọi phần mềm. Nhờ
RPA, các quy trình như cập nhật giá và duyệt đơn được thực hiện ổn định và
giảm lỗi so với thao tác thủ công. Tuy nhiên, hệ thống vẫn còn một số sai sót nhỏ
về thời gian và chưa đạt mức chính xác tuyệt đối.
- Tính hiệu quả: Việc ứng dụng RPA giúp tự động hóa nhiều công đoạn lặp đi lặp
lại, tiết kiệm nguồn lực, tăng tốc độ xử lý và nâng cao khả năng mở rộng khi số
lượng dữ liệu lớn. Tuy nhiên, do sử dụng nhiều thư viện, tốc độ xử lý tổng thể
vẫn có thể bị ảnh hưởng khi dữ liệu quá nhiều. Các chức năng đặt phòng online,
quản trị phòng, loại phòng và người dùng đã đáp ứng được yêu cầu cơ bản, hỗ
trợ quản lý và phục vụ khách hàng thuận tiện.
- Tính bảo mật, an toàn: Mật khẩu đã được mã hóa theo mã của người dùng.
Kết luận: Chương 3 đã trình bày quá trình cài đặt môi trường, xây dựng các module
chức năng phần mềm, đặc biệt là triển khai và ứng dụng các tính năng tự động hóa bằng
RPA, đồng thời đánh giá các tiêu chí cốt lõi của hệ thống. Việc ứng dụng RPA là điểm
nổi bật, tạo khác biệt rõ rệt về hiệu quả quản lý so với các hệ thống truyền thống.
65
KẾT LUẬN VÀ KIẾN NGHỊ
Trong quá trình thực hiện đề tài, do phải tiếp cận với nhiều công nghệ mới cũng
như việc tìm hiểu nghiệp vụ trong lĩnh vực còn mới với bản thân nên em đã gặp phải
không ít khó khăn. Tuy nhiên với sự giúp đỡ của thầy cô, bạn bè cùng với sự nỗ lực của
bản thân, đồ án đã tương đối hoàn thiện. Bên cạnh đó do thời gian thực hiện có hạn nên
một vài phần của đồ án chưa được khả quan như mong đợi cũng như có phần sơ sài.
Trong thời gian tới, đề tài sẽ tiếp tục được chỉnh sửa để khắc phục những hạn chế hiện
có, mở rộng chức năng các ứng dụng như hướng phát triển đã đề ra.
Kết thúc đề tài em đã tích góp được cho mình nhiều kinh nghiệm và kiến thức
quý báu. Những kiến thức này sẽ là những hành trang quý báu trong công việc tương lai
của bản thân. Một lần nữa, em xin cảm ơn các thầy, cô trong khoa đã giúp đỡ, tạo điều
kiện trong suốt quá trình học tập của em.
66
TÀI LIỆU THAM KHẢO
[1]. Tìm hiểu về Javascript: https://tenten.vn/tin-tuc/javascript-la-gi/
[2]. Tìm hiểu về VueJS: https://vuejs.org/guide/introduction
[3]. Tìm hiểu về dot Net Core :https://learn.microsoft.com/en-
us/aspnet/core/?view=aspnetcore-9.0
[4]. Tìm hiểu về SSMS: https://learn.microsoft.com/en-us/ssms/sql-server-
management-studio-ssms
[5]. Tìm hiểu về RPA AkaBot: https://docs.akabot.com/bin/view/Main/
[6]. Cài đặt Visual Studio Code: https://code.visualstudio.com/download
[7]. Cài đặt phần mềm Visual Studio Code: https://learn.microsoft.com/en-
us/visualstudio/windows/?view=vs-2022
[8]. Cài đặt phần mềm AkaBot Studio:
```
https://docs.akabot.com/bin/view/akaBot%20Studio/%5B2%5D%20Getting%2
```
0Started/%5B1%5D%20About%20akaBot%20Studio/