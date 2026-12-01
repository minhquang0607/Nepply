# 📝 Những thay đổi của Nepply

[English](CHANGELOG.en.md) · **Tiếng Việt** · [Trang chính](README.vi.md)

## 2.0.0-rc.3 — chưa phát hành

Bản phát hành thử thứ ba, chưa ký số. Ngày phát hành được ghi khi bản này lên trang Releases.

### Nâng cấp

- Nâng cấp từ `2.0.0-rc.2` có thể cài thẳng đè lên bản cũ (nên thoát rc.2 trước hoặc để Setup chờ app đóng). Nếu vẫn đang dùng `2.0.0-rc.1`, hãy gỡ rc.1 trước rồi mới cài bản này.

### Bảo mật

- Cập nhật bộ .NET đóng kèm lên 10.0.15 (từ 10.0.14), gồm các bản vá bảo mật của Microsoft từ tháng 11/2026.
- Chuyển **Tự kiểm tra cập nhật mỗi ngày** sang cơ chế chủ động bật (**mặc định tắt**) và khóa kiểm tra nền trước khi hoàn tất màn hình chào để không phát sinh kết nối mạng khi chưa có sự đồng ý.
- Đóng gói kèm `TERMS.md` trong cả bộ cài Setup và bản portable, bổ sung nút mở nhanh Điều khoản / Bảo mật trong Cài đặt và Điều khoản / Quyền riêng tư ngay trên màn hình chào.

### Cập nhật

- Mục **Có gì mới** trong cửa sổ cập nhật giờ là bản tóm tắt ngắn theo ngôn ngữ đang dùng trong Nepply, gom mọi phiên bản mới hơn bản bạn đang dùng. Bản phát hành trước khi có tóm tắt vẫn hiện ghi chú như cũ. Áp dụng từ bản phát hành sau bản này.

### Cài đặt và giao diện

- Danh sách màn hình trong Cài đặt hiển thị tên màn hình Windows dễ đọc thay cho tên kỹ thuật như `DISPLAY1`, `DISPLAY2` (chỉ gắn kèm mã màn hình khi hai màn hình trùng tên).
- Danh sách chọn card mạng trong Cài đặt và chế độ tự chọn card mạng cùng dùng một bộ lọc: ẩn các card đang tắt, loopback và switch ảo nội bộ (`vEthernet`, Hyper-V, Wi-Fi Direct, VirtualBox host-only, VMware, Kernel Debug, Teredo/ISATAP/6to4), ưu tiên card vật lý có gateway và dự phòng sang VPN đang hoạt động.
- Hộp thoại báo lỗi lưu bố cục giờ gắn đúng cửa sổ chủ, tiêu đề `Nepply` và biểu tượng cảnh báo.
- Định vị panel trên hệ thống nhiều màn hình khác tỷ lệ DPI giờ gọi thẳng `SetWindowPos` theo tọa độ vật lý khi cửa sổ đã có handle để tránh bước nhảy trung gian sai DPI.

### Desktop và hiệu năng

- Thay hoàn toàn `LibreHardwareMonitorLib` và mọi gói phụ thuộc kéo theo bằng bộ đọc cảm biến 100% user-mode của Windows (`DXCore` + `PDH` + `PowerProf` kèm `atiadlxx.dll` / `nvml.dll` cô lập từ `System32` trong `--sensor-host`), không dùng driver cấp nhân Ring-0, rút danh mục thư viện bên thứ ba đóng kèm xuống còn đúng `Hardcodet.NotifyIcon.Wpf 2.0.1` cùng 3 gói runtime/SDK của Microsoft và đưa bộ cài `Setup.exe` xuống ~55,35 MiB.
- Nâng cấp trích xuất biểu tượng `SHIL_JUMBO` sắc nét cho màn hình 4K (`88×88` px, tự loại bỏ biểu tượng 48×48 đóng góc kiểu cũ), xếp hạng tìm kiếm ưu tiên khớp chính xác/tiền tố/từ viết tắt/sai lệch 1 ký tự, gõ chữ tìm ngay an toàn bộ gõ IME (`Enter` mở kết quả đầu), ghim mục lên đầu lưới (`Ctrl + P`), thanh 4 chip lọc nhanh (**Tất cả · Ứng dụng · Thư mục · Tệp**), kéo tệp ra ứng dụng ngoài ở chế độ chỉ sao chép/liên kết an toàn, và vùng đệm 10 DIP ở đường ghép đa màn hình.
- Phím ghim mục lên đầu (**Ctrl + P**) đổi được trong **Cài đặt → Phím tắt** như các phím trong panel khác và được kiểm trùng; trước đó phím này cố định trong code.
- Đọc nhiệt độ và xung nhịp GPU qua DXCore giờ truyền đúng tham số đầu vào (chỉ số GPU vật lý, chỉ số engine); trước đó Windows luôn từ chối truy vấn nên nhiệt độ GPU chỉ có khi driver AMD/NVIDIA cung cấp.
- GPU đã chọn ở `2.0.0-rc.2` trở về trước dùng mã kiểu cũ của LibreHardwareMonitor nên không còn khớp GPU nào; app tự bỏ mã đó và quay về hiện tất cả GPU thay vì báo thiết bị đã ngắt.
- Biên dịch trình bảo vệ `Nepply.DesktopGuardian.exe` bằng `.NET 10 NativeAOT`, giảm dung lượng helper từ ~73,6 MiB xuống ~1,91 MiB.
- Tách nhánh các tiến trình phụ (`--restore-desktop`, `--desktop-host`, `--sensor-host`) trước khi nạp giao diện WPF; tạm dừng bộ đếm theo dõi cạnh khi khóa máy hoặc tắt màn hình và bật chế độ tiết kiệm điện `EcoQoS` khi panel đang ẩn.
- Nâng cấp nhận diện cửa sổ Desktop 3 tầng tương thích Windows 11 `24H2–26H2` (`Progman -> WorkerW -> SHELLDLL_DefView`), chờ ổn định trạng thái `SHGetSettings` để không bật/tắt kép khi Explorer bận, và giới hạn thời gian chờ lúc thoát ứng dụng ở mức 1,5 giây.
- Bỏ theo dõi sự kiện `LastWrite` và đối chiếu nhanh dấu vân tay thư mục trước chu kỳ 5 phút để không sinh tiến trình quét lại nền khi Desktop không thay đổi.
- Bo góc gốc Windows 11 (`DWMWCP_ROUND`) cho các hộp thoại phụ, bổ sung chữ gợi ý ô tìm kiếm Cài đặt và đồng bộ thanh trượt độ rộng cạnh trên.
- Một icon đơn lẻ vượt kích thước cho phép không còn làm cạn ngân sách ảnh của toàn bộ các icon Desktop đứng sau.
- Menu chuột phải Shell của mục Desktop hỗ trợ `Shift + chuột phải` để hiện các lệnh mở rộng (như *Copy as path* / *Open in Terminal*) và truyền tọa độ `ptInvoke` cùng cờ Unicode khi thực thi lệnh.
- Giảm cấp phát bộ nhớ tạm khi phân giải đường dẫn shortcut `.lnk`.

### Tài liệu và dùng thử cộng đồng

- Bổ sung [Điều khoản sử dụng](docs/legal/TERMS.md) song ngữ, [Hướng dẫn dùng thử](docs/TESTING.md) cho cộng đồng dev, mẫu báo cáo dùng thử `test-report`, và hướng dẫn chi tiết cách hoạt động/khôi phục khi ẩn icon Desktop trong [Hướng dẫn sử dụng](docs/USER_GUIDE.md).
- Thêm tài liệu kiến trúc tiếng Anh và sơ đồ tiến trình, trạng thái ẩn/khôi phục icon Desktop.

## 2.0.0-rc.2 — 10/11/2026

Bản phát hành thử thứ hai, phát hành ngày **10/11/2026**, chưa ký số.

### Nâng cấp từ 2.0.0-rc.1

- **Hãy gỡ `2.0.0-rc.1` trước khi cài bản này.** Khóa phiên chạy và dấu khôi phục icon Desktop đã đổi sang tên Nepply, nên bản mới không nhận ra rc.1 đang chạy hoặc icon do rc.1 ẩn. Cấu hình ở `%APPDATA%\Nepply` vẫn dùng được nếu bạn không chọn xóa dữ liệu khi gỡ.
- Bỏ phần chuyển đổi từ tên sản phẩm cũ: cấu hình, mục khởi động, shortcut và file bố cục của đời trước không còn được nhập.

### Bản Microsoft Store

- Chuẩn bị bản Microsoft Store: Microsoft ký gói sau khi duyệt, cập nhật qua Store. Bản này vẫn ẩn được icon Desktop, nhưng ẩn trực tiếp cửa sổ icon thay vì đổi cài đặt Windows, nên gỡ app không để lại gì. Bản Store không kiểm tra cập nhật qua GitHub. Setup và portable giữ nguyên.

### Bảo mật

- Cập nhật bộ .NET đóng kèm lên 10.0.14, gồm các bản vá bảo mật của Microsoft từ tháng 10/2026. Bản rc.1 dùng 10.0.12.

### Độ tin cậy

- Kiểm tra cập nhật hằng ngày thất bại khi có mạng sẽ thử lại sau 12 giờ thay vì đợi một ngày. Hai lần thất bại liên tiếp thì Nepply báo một lần ở khay hệ thống; bấm vào để mở Cài đặt cập nhật. Khi Windows báo không có mạng, Nepply không gửi gì và không tính là thất bại.
- Hai cảm biến trùng mã phần cứng không còn làm hỏng lượt đọc số đo: Nepply giữ cảm biến đầu tiên.
- Nếu tiến trình bảo vệ icon Desktop đang ẩn dừng đột ngột, panel giờ có thông báo và log ghi lại kèm mã thoát. Các lần ẩn hoặc khôi phục icon thất bại cũng được ghi log.

### Desktop và thao tác

- Một mục Desktop không đọc được không còn chặn cả danh sách: Nepply bỏ qua mục đó, vẫn hiện các mục khác và ghi lỗi vào log. Nếu mất cả một vị trí Desktop, danh sách cũ vẫn giữ trên màn hình như trước.

## 2.0.0-rc.1 — 02/11/2026

Bản phát hành thử công khai đầu tiên, phát hành ngày **02/11/2026**, chưa ký số. Danh sách dưới đây gom các thay đổi trong giai đoạn phát triển.

### Desktop và thao tác

- Mở panel từ cạnh màn hình hoặc phím tắt, ghim khi cần giữ mở. Không còn phím mở panel đặt sẵn vì các tổ hợp dễ bấm đều trùng ứng dụng khác; bạn tự đặt trong Cài đặt → Phím tắt và xóa được như mọi phím khác. Phím đã lưu từ bản trước được giữ nguyên.
- Tìm kiếm và mở các mục trên Desktop, sử dụng menu chuột phải của Windows.
- Mở shortcut trỏ tới ổ mạng mất kết nối không còn làm panel đơ.
- Chỉnh lưới bằng số cột × hàng, với kích thước panel thích ứng theo màn hình.
- Hạn chế tự mở panel khi trò chơi ẩn con trỏ để điều khiển nhân vật.
- Panel đã ghim vẫn mở khi bạn gõ phím ở ứng dụng khác (lúc Windows tạm ẩn con trỏ).
- Menu chuột phải của mục Desktop đóng lại khi bấm ra ngoài, giống menu ở khay hệ thống.
- Phím tắt trong tệp cài đặt phải có Ctrl hoặc Alt; tổ hợp chỉ có Shift sẽ trở về chưa đặt để không chặn việc gõ chữ bình thường.

### Giao diện và cá nhân hóa

- Giao diện sáng, tối hoặc theo hệ thống (mặc định theo Windows); bảng màu, hiệu ứng neon và ánh kim tương tác với chuột.
- Xem trước trên panel khi chỉnh cài đặt; Áp dụng để lưu, OK để lưu và đóng, Hủy để bỏ thay đổi chưa lưu.
- Hỗ trợ tám ngôn ngữ: Việt, Anh, Nhật, Đức, Trung giản thể, Nga, Pháp và Thái.
- Lần chạy đầu dùng ngôn ngữ hiển thị của Windows (tiếng Anh nếu Nepply chưa có ngôn ngữ đó) và màn chào cho chọn lại ngôn ngữ. Cài đặt cũ giữ nguyên ngôn ngữ đã dùng; Đặt lại cũng không đổi ngôn ngữ.
- Mục **Phím tắt** trong Cài đặt: đổi được mọi phím (mở/đóng, tìm, làm mới…) và thêm phím toàn cục mới để mở panel kèm tìm, ẩn/hiện icon Desktop, ghim panel và mở Cài đặt (mặc định chưa đặt).
- Cài đặt, menu khay và chế độ sửa bố cục chỉ còn tên chức năng; hướng dẫn sử dụng gom vào màn **Hướng dẫn**, mở lại được từ khay hoặc Cài đặt.
- Cỡ icon (nhỏ, vừa, lớn) lưu trong cài đặt hoặc layout nhập vào giờ được áp dụng; mặc định vẫn là cỡ vừa.

### Theo dõi hệ thống

- Các thẻ CPU, RAM, GPU/iGPU và tốc độ mạng; có thể bật/tắt theo nhu cầu.
- Phân biệt GPU/iGPU theo thông tin hệ thống; cảm biến không hỗ trợ có thể không hiển thị số đo.
- Mở panel là có số ngay: CPU, RAM và mạng hiện sau khoảng 0,2 giây, nhiệt độ và GPU giữ số gần nhất rồi cập nhật khi có số mới. Khi panel ẩn, tiến trình cảm biến được giữ 10 phút mà không đọc số liệu và khởi động sớm khi chuột tới gần cạnh; tắt theo dõi hoặc tắt cảm biến vẫn dừng nó ngay.
- Panel mở được khi di chuột từ góc thanh tác vụ lên dọc cạnh, và phản hồi nhanh hơn khi chuột tới cạnh.
- Mã nhận dạng GPU, màn hình hoặc mạng quá dài trong tệp cài đặt sẽ trở về chế độ tự chọn, thay vì làm cảm biến kẹt ở trạng thái đang kết nối lại.
- Khi không đọc được nhiệt độ, dấu — hiện màu nhạt và rê chuột sẽ thấy lý do.
- Nút **Sao chép chẩn đoán** (Cài đặt → Ứng dụng) chép phiên bản, Windows và thông tin cảm biến để dán khi báo lỗi; không chứa đường dẫn hay tên tài khoản.
- Tiến trình bảo vệ icon Desktop hiện tên rõ ràng trong Task Manager.

### Cập nhật và khôi phục

- Cửa sổ kiểm tra cập nhật hiển thị phiên bản, nội dung mới, tiến độ và lựa chọn thử lại khi gặp lỗi.
- Tùy chọn **Tự kiểm tra cập nhật mỗi ngày**, mặc định bật, chọn được ngay ở màn hình chào, chỉ báo ở khay hệ thống khi có bản mới.
- Công tắc tự khởi động trong Windows đang tắt thì Cài đặt báo ngay dưới ô chọn và chỉ chỗ bật lại; bật xong cảnh báo tự mất mà không cần mở lại app. Công tắc cũ còn sót từ lần cài trước không còn làm tắt mục mới.
- Khi bản đang dùng chưa tự cài được cập nhật (portable hoặc chưa ký số), cửa sổ cập nhật có nút **Mở trang tải** tới trang phát hành chính thức trên GitHub.
- Ghi chú phát hành trong cửa sổ cập nhật hiển thị dạng văn bản gọn thay vì ký hiệu Markdown thô.
- Bộ cài hỏi ngôn ngữ khi mở, chọn sẵn theo Windows: Việt, Anh, Nhật, Đức, Trung giản thể, Nga, Pháp và Thái. App dùng luôn ngôn ngữ đã chọn trong lần chạy đầu.
- Bộ cài có giao diện tối và hình ảnh Nepply. Trang thông tin chỉ hiện đúng ngôn ngữ đã chọn. Ô khởi động cùng Windows được chọn sẵn ở lần cài đầu, và bản cập nhật không đổi lựa chọn đó.
- Khi gỡ, bộ cài hỏi có xóa luôn cài đặt và nhật ký không (mặc định giữ lại), dọn thư mục giải nén trong Temp và bỏ công tắc tự khởi động của mục đã gỡ.
- Nút **Báo lỗi** (Cài đặt → Ứng dụng) chép chẩn đoán vào clipboard và mở form báo lỗi GitHub đã điền sẵn phiên bản Nepply và Windows.
- Hỗ trợ khôi phục icon Desktop khi ứng dụng kết thúc bất thường; vẫn có giới hạn nếu tiến trình hỗ trợ cũng bị dừng hoặc Explorer không hoạt động.

### Giới hạn hiện tại

- Chưa có bản phân phối ký số chính thức.
- Tự cài cập nhật EXE chưa được bật cho phát hành; portable chưa tự thay thế tệp ứng dụng.
- Chưa công bố bản Microsoft Store.
