# Kế hoạch phát hành Nepply 2.0.0

Cập nhật 01/12/2026. Đây là kế hoạch duy nhất từ hiện tại đến sau bản chính thức. Làm từng giai đoạn theo thứ tự; giai đoạn sau chỉ bắt đầu khi giai đoạn trước đạt điều kiện **Xong khi**.

Đánh dấu một mục khi đã hoàn tất và kiểm chứng thật, không đánh dấu theo dự đoán. **[Bạn]** là việc chỉ Minh Quang làm được (tài khoản, duyệt, máy thật); **[AI]** là việc code hoặc tài liệu trong repo do đội ngũ AI (Codex, Claude) làm; **[Cả hai]** cần phối hợp.

| Giai đoạn | Mục tiêu | Trạng thái |
| --- | --- | --- |
| 0 | Nền tảng đã có | Xong |
| 1 | Sửa các lỗi nhỏ từ đợt rà soát | Xong |
| 2 | Đưa code lên GitHub | Xong |
| 3 | Chuẩn bị repo công khai | Xong; còn tùy chọn thêm CodeQL vào ruleset |
| 3A | Sửa lỗi từ các lượt cài thử | Xong; bạn báo đạt ngày 02/11/2026 |
| 4 | Phát hành `2.0.0-rc.1` và `2.0.0-rc.2` chưa ký | Xong (`rc.1` công khai ngày 02/11/2026, `rc.2` ngày 10/11/2026); vòng dùng thử cộng đồng chuyển sang giai đoạn 6A |
| 5 | Xin chữ ký số | Xong: SignPath từ chối, đã chọn Microsoft Store |
| 6 | Đưa Nepply lên Microsoft Store | **Tạm gác** từ 14/11/2026; phần chuẩn bị của AI giữ nguyên trong repo |
| 6A | Cộng đồng dev dùng thử bản RC | Đang làm: mã nguồn `2.0.0-rc.3` đã gồm PR #38/#39 và đóng phạm vi; chờ bạn thử tay, test Live `rc.3`, tạo tag, mở Discussions và đăng lời mời |
| 7 | Hoàn thiện chất lượng | Bài đo giao diện 24 giờ đạt; script đo app thật đã có, chờ chạy 24 giờ; F-08 chờ số đo; các mục audit nhỏ khác đã xong; còn các mục của bạn |
| 8 | Nghiệm thu trên máy thật | Chưa làm |
| 9 | Phát hành `2.0.0` | Đã tạo lại ảnh README; phần còn lại chờ hướng phát hành chốt sau giai đoạn 6A |
| 10 | Trả nợ kỹ thuật sau 2.0.0 | Chưa làm |

## Quyết định đã chốt

- Bản chính là `2.0.0`. Trước đó phát hành `2.0.0-rc.1` chưa ký để đủ điều kiện SignPath, vì dự án phải **đã phát hành** ở dạng sẽ được ký. Bản ổn định luôn phải có chữ ký.
- Phương án không chọn: phát hành `2.0.0` chưa ký rồi ký từ `2.0.1`, vì bản ổn định chưa ký sẽ bị Smart App Control chặn.
- Ngày 02/11/2026, sau khi SignPath từ chối, bạn chọn Microsoft Store làm kênh có chữ ký. Bản `2.0.0` có chữ ký phát hành qua Store. Setup và portable trên GitHub vẫn chưa ký; cách ghi nhãn chúng ở `2.0.0` chốt tại giai đoạn 9.
- Tag cũ `v1.0.0-beta.1` đã xóa ngày 30/10/2026. Chỉ tạo tag mới lúc phát hành.
- Ngày 14/11/2026 bạn chốt: **tạm gác bản MSIX/Microsoft Store**, cho cộng đồng dev dùng thử bản RC trên GitHub trước rồi mới tính tiếp. Mã và tài liệu Store (`Build-Msix.ps1`, `packaging/msix`, `STORE_LISTING.md`) giữ nguyên, không xóa. Vì Store từng là kênh có chữ ký của `2.0.0`, cách phát hành và ghi nhãn `2.0.0` (chờ Store, hay ra bản chưa ký) phải chốt lại sau giai đoạn 6A.
- `FileVersion`: RC thứ N dùng `2.0.0.N`, bản ổn định dùng `2.0.0.100`. Luôn đổi đồng thời trong `Nepply.csproj` và `Nepply.DesktopGuardian.csproj`.
- Bản dịch tiếng Việt của bộ cài do repo tự giữ, dịch từ `Default.isl` của Inno Setup 7.1.0.

## Giai đoạn 0. Nền tảng đã có

- [x] `.github/SECURITY.md`, `CODE_OF_CONDUCT.md`, issue templates, chính sách ký mã tiếng Anh, Dependabot cho NuGet.
- [x] Workflow `release.yml`: tag `vX.Y.Z` → build trên GitHub runner → Release **nháp** chưa ký. Đã chạy thật với tag `v2.0.0-rc.1` ngày 02/11/2026.
- [x] Luồng ký uninstaller (`-SignedUninstallerDirectory`), kiểm chữ ký cập nhật theo nhà phát hành + CA (`Get-SignerPolicy.ps1`).
- [x] Cửa sổ cập nhật có nút mở trang tải; ngôn ngữ đầu tiên theo Windows; bộ cài 8 ngôn ngữ; nút Báo lỗi; ghi chú phát hành dạng văn bản.
- [x] `.gitattributes`, `.editorconfig`, kiểm format trong CI, CodeQL.

## Giai đoạn 1. Sửa các lỗi nhỏ từ đợt rà soát

Kết quả rà 30/10/2026: build từ clone sạch đạt; cấy 20 lỗi thử thì 17 bị bắt, 3 lọt, 1 trong số bị bắt làm test treo. Sau khi sửa: cả 3 lỗi đã lọt đều bị bắt, thêm 5 lỗi cấy mới ở phần tải cập nhật và màn chào cũng bị bắt, test treo hoặc crash đều báo đúng tên.

- [x] **[AI]** Màn chào: giữ ngôn ngữ đang xem trước khi Windows đổi cài đặt giao diện. Trước đây `PreferenceChanged` áp lại ngôn ngữ đã lưu.
- [x] **[AI]** Thêm timeout cho từng nhóm test, báo đúng vị trí bị treo. Trước đây CI chờ hết 20 phút mà không biết test nào hỏng.
- [x] **[AI]** Sửa test giới hạn kích thước file cài đặt: dùng JSON hợp lệ quá 2 MiB, vì test cũ đạt nhờ lỗi parse.
- [x] **[AI]** Thêm test `IsAllowedPath` từ chối thư mục khác `Nepply`.
- [x] **[AI]** Tách phần tải bản cập nhật để test tự động được checksum, kích thước và redirect mà không cần chữ ký thật.
- [x] **[AI]** Bật `ContinuousIntegrationBuild` trên CI để build tái lập được ở mọi thư mục.
- [x] **[AI]** Chuyển các test logic thuần về bộ core. Một số test trước đây CI không chạy ở bộ nào.

**Xong khi:** các lỗi cấy thử đã lọt đều bị test bắt; toàn bộ test và gate đạt.

## Giai đoạn 2. Đưa code lên GitHub

- [x] **[Bạn]** Xem diff hai nhánh; bỏ qua commit format `f80d742` vì chỉ đổi khoảng trắng. Không còn cần: cả hai nhánh đã merge từ lâu.
- [x] **[AI]** Push `fix/release-readiness` và `chore/pro-polish`, mở PR #8 và #9. Lần chạy đầu cho thấy CI đỏ vì hết dung lượng artifact, không phải vì lỗi code; đã sửa workflow để upload không chặn các gate. CI của cả hai PR xanh.
- [x] **[Cả hai]** Merge #8 vào `main`, đổi base của #9 sang `main`, rồi merge #9. `main` ở `e1d92e8` chứa đủ commit của cả hai PR; Verify chạy tay trên commit này xanh. GitHub không xử lý sự kiện push của lần merge #9 nên #9 kẹt ở Open và đã được đóng tay ngày 31/10/2026. Dòng "Closed with unmerged commits" trên trang #9 là dữ liệu cũ.
- [x] **[AI]** Xác nhận push lên `main` tự chạy Verify trở lại: merge #10 (`a0b0525`) tự chạy Verify #54, xanh.
- [x] **[Cả hai]** Release nháp "Nepply 1.0.0" và các nhánh cũ không còn ở repo `Nepply`; chúng nằm lại trong kho lưu trữ Private `Nepply-archive` từ ngày 02/11/2026.
- [x] **[Bạn]** Chạy thử bộ cài trên máy của bạn: trang thông báo và chữ tiếng Việt hiển thị đúng, cài và gỡ được. Đã làm trong giai đoạn 3A.

**Xong khi:** `main` có đủ thay đổi và CI xanh.

## Giai đoạn 3. Chuẩn bị repo công khai

Rà nội dung trước khi chuyển Public, vì sau đó nội dung có thể đã bị lưu lại ở nơi khác. Repo đã Public ngày 02/11/2026 sau lần quét 100 commit sạch. Các mục cài đặt bên dưới đã xong trước khi tạo tag.

### Quyết định về lịch sử Git

- [x] **[Cả hai]** Xóa link liên hệ cá nhân cũ khỏi lịch sử: ngày 02/11/2026 viết lại 91 commit, thay link bằng trang Issues rồi force push `main` và `fix/release-readiness`. Mọi mã commit đã đổi; quét toàn bộ object của hai nhánh này không còn link, đối chứng trên lịch sử cũ tìm thấy link. 10 commit từng mang tên `MQuang07` nay có tác giả Minh Quang.
- [x] **[Cả hai]** Xử lý bản cũ còn sót: `refs/pull/1` đến `refs/pull/12` vẫn giữ commit cũ có link và không tự xóa được, nên ngày 02/11/2026 repo cũ được đổi tên thành `Nepply-archive` (vẫn Private, còn đủ PR, lịch sử Actions và Release nháp), rồi tạo repo `Nepply` mới và chỉ đẩy `main`. Repo mới có đúng một ref; commit cũ `46cd02f` trả về 404.
- [ ] **[Bạn]** Luôn giữ `Nepply-archive` ở Private vì nó vẫn chứa link. Đừng push các nhánh local cũ lên repo mới. Chỉ xóa kho này khi chắc chắn không cần xem lại.
- [x] **[AI]** Rà toàn bộ lịch sử: quét 86 commit trên mọi nhánh ngày 01/11/2026, không thấy mẫu khóa hay token, đường dẫn máy cá nhân, email cá nhân hay file nhạy cảm từng được thêm. Đối chứng: cùng cách quét tìm đúng 19 commit chứa link liên hệ. Đây là quét theo mẫu, không chứng minh tuyệt đối. Quét lại nếu có thêm nhiều commit trước khi Public.

### Cài đặt GitHub

Repo `Nepply` tạo ngày 02/11/2026 không mang theo cài đặt của repo cũ. Các số PR, số lần chạy CI và *Release build* ghi trong kế hoạch trước ngày này thuộc `Nepply-archive`. Giá trị bên dưới được đối chiếu với repo cũ, nên làm đúng từng mục là đủ.

- [x] **[Bạn] Tên hiển thị**: GitHub → Settings → Public profile → Name: `Minh Quang`. Đã đổi; API công khai trả về đúng tên này.
- [x] **[Bạn] MFA tài khoản**: Settings (tài khoản) → Password and authentication → bật Two-factor authentication. Lưu recovery codes ngoài máy. Ngày 02/11/2026 trang này cho thấy Authenticator app và GitHub Mobile đã cấu hình, recovery codes đã được xem. Nơi lưu recovery codes do bạn tự kiểm tra.
- [x] **[Bạn] Bảo mật repo**: repo → Settings → *Advanced Security*: bật Dependency graph, Dependabot alerts, Dependabot security updates và Grouped security updates. Đã bật.
- [x] **[Bạn] Actions**: Settings → Actions → General:
  - Bật *Require actions to be pinned to a full-length commit SHA*. Đã bật.
  - Workflow permissions: *Read repository contents and packages permissions*. Đúng.
  - Bỏ chọn *Allow GitHub Actions to create and approve pull requests*. Đúng.
- [x] **[Bạn] Bảo vệ nhánh `main`**: [`rulesets/protect-main.json`](rulesets/protect-main.json) đã import, đang Active: chặn force push và xóa nhánh, yêu cầu status check `build`, Repository admin được bỏ qua.
- [x] **[Bạn] Bảo vệ tag**: [`rulesets/protect-release-tags.json`](rulesets/protect-release-tags.json) đã import, đang Active cho tag `v*`: chặn sửa, xóa và force push, Repository admin được bỏ qua.
- [x] **[Bạn] Môi trường release**: `release` có Required reviewers là chính bạn và tag rule `v*`, đã kiểm chứng ngày 02/11/2026.
- [x] **[Bạn]** Duyệt hoặc đóng các PR Dependabot đang mở (CI phải xanh trước khi merge). Ngày 01/11/2026 không có PR nào đang mở.
- [x] **[Cả hai] Chuyển Public**: Settings → General → Danger Zone → Change repository visibility → Public. Xong ngày 02/11/2026; truy cập ẩn danh thấy `Nepply` Public, `Nepply-archive` vẫn trả về 404, 11 link tới repo trong tài liệu đều mở được.
- [x] **[Bạn] Ngay sau khi Public**, làm các mục GitHub chỉ cho bật ở repo công khai (đã kiểm chứng cả ba):
  - Settings → *Advanced Security*: bật **Private vulnerability reporting**, Secret scanning và Push protection.
  - Settings → Actions → General → Fork pull request workflows: *Require approval for all external contributors*.
  - Settings → Environments → `release` → *Required reviewers*: chính bạn.
- [x] **[AI]** Sau khi bật Private vulnerability reporting, mở thử `…/security/advisories/new` và trang Issues. Ngày 02/11/2026 API trả về `enabled: true`, tài khoản chủ repo mở được form nháp (không gửi gì), trang Issues mở ẩn danh được. Chưa thử bằng một tài khoản bên ngoài.
- [x] **[AI]** Chạy CodeQL lần đầu sau khi Public: lần chạy #10 trên `a408a16` xanh ở cả hai job `csharp` và `actions`, 836 cảnh báo mở. Không có cảnh báo nào mang mức bảo mật critical, high, medium hay low, và không có cảnh báo nào về workflow. Tất cả là cảnh báo chất lượng code: 38 Error, 203 Warning, 595 Note, trong đó nhiều mục nằm ở test hoặc file `obj` sinh tự động.
- [x] **[AI]** Rà nhóm có thể là lỗi thật, không đổi code. Cả 38 Error là cảnh báo nhầm: 26 *Invalid string formatting* do `LocalizationService.Get` trả về chính khóa khi thiếu chuỗi, còn số tham số của 8 ngôn ngữ đã được `Test-LanguageResources.ps1` kiểm; 12 *Possible loss of precision* là phép chia nguyên có chủ đích khi tính hàng và tâm lề, hoặc phép nhân số nhỏ. 20 *Path.Combine* trong `src` chỉ ghép hằng, GUID hoặc tên trong danh sách cho phép. 4 *Constant condition* ở `UpdateWindow` kiểm tra `_closed` sau `await`, nơi giá trị có thể đổi.
- [ ] **[Bạn]** Thêm status check của CodeQL vào ruleset nếu muốn bắt buộc. Trang Code scanning chỉ người có quyền ghi xem được.

**Xong khi:** repo Public, báo lỗ hổng riêng hoạt động, CI và CodeQL xanh.

## Giai đoạn 3A. Sửa lỗi từ các lượt cài thử

Bạn cài Release build #1 ngày 02/11/2026 và thấy các vấn đề dưới đây, nên chưa tag. Mỗi nhóm một commit riêng. Con số thời gian là mục tiêu, phải đo thật rồi mới đánh dấu. Góp ý từ lượt cài thứ hai nằm ở mục riêng phía dưới.

### Kích hoạt panel

- [x] **[AI]** Sửa lỗi di vào góc mà panel không trượt ra. Vùng làm việc không tính thanh tác vụ, nên chuột vào góc dưới trái bị coi là ra khỏi màn hình. `PointerActivationGate` khi đó đòi chuột rời cạnh hơn 16 DIP rồi mới cho mở lại, nên đi tiếp lên dọc cạnh không mở được. Giờ góc thanh tác vụ của chính màn hình đó được tính là đã rời cạnh; chuột sang từ màn hình khác vẫn không mở panel.
- [x] **[AI]** Giảm độ trễ tới cạnh: trước đây chuột ở xa được đọc 250 ms một lần, cộng 80 ms và 120 ms chờ, nên chậm nhất khoảng 450 ms. Giờ đọc 125 ms ở xa và 40 ms gần cạnh, nên tính theo chu kỳ là 120 đến 160 ms khi đi bình thường, tối đa khoảng 245 ms khi lao rất nhanh. Timer cạnh chạy ở mức ưu tiên Input. Cảm nhận thật do bạn xác nhận ở bước nghiệm thu.
- [x] **[AI]** Đo khung hình lúc trượt bằng 3 lượt smoke test, mỗi lượt 3 lần mở: luồng giao diện chỉ bị chặn 3 ms, khung hình chậm nhất khoảng 20 ms ở cả hai bản, nên animation không phải nguyên nhân. ReadyToRun không cải thiện đáng kể mà làm `Nepply.exe` tăng từ 194 lên 256 MB, nên **không bật**. Smoke test giờ ghi các số này để phát hiện thoái lui. Lượt đo tắt cảm biến và panel mới ẩn 300 ms, nên chưa phủ trường hợp ẩn rất lâu.

### Monitor khi mở panel

Nguyên nhân: khi ẩn, app bỏ mốc đo CPU và mạng nên lần đọc đầu trống, xóa số cảm biến đã có, và tắt tiến trình cảm biến sau 60 giây nên lần mở sau phải khởi động lại.

- [x] **[AI]** Giữ tính năng ngủ khi ẩn, nhưng mở lên là có số ngay: giữ giá trị gần nhất cho tới khi có số mới, đo lại CPU và mạng sau 150 ms thay vì đợi hết chu kỳ. Số cảm biến cũ chỉ đứng tạm tối đa 15 giây, đúng hạn đọc của tiến trình cảm biến.
- [x] **[AI]** Giữ tiến trình cảm biến 10 phút khi ẩn thay vì 60 giây, không đọc số liệu trong lúc đó, và khởi động sớm khi chuột tiến gần cạnh. Tiến trình lỗi chỉ được thử lại khi panel mở thật. Ẩn hơn 10 phút vẫn tắt nó.
- [x] **[AI]** Đo trên cảm biến thật ngày 02/11/2026: khởi động lạnh 1,8 đến 3 giây, đọc khi đã chạy 7 đến 39 ms, lúc rảnh 0 CPU và 22 MB RAM riêng (71 MB working set, phần lớn dùng chung). Đây là lý do giữ tiến trình lâu hơn. Từ lúc mở panel tới khi có đủ CPU, RAM, mạng: 189 đến 215 ms qua 5 lần, đạt mục tiêu 300 ms. Lúc ẩn hơn 10 phút, số mới vẫn cần 2 đến 3 giây, số cũ hiện trong lúc chờ.

### Bộ cài

- [x] **[AI]** Luôn hỏi ngôn ngữ khi mở Setup (`ShowLanguageDialog=yes`), chọn sẵn theo Windows. Setup ghi lựa chọn vào `HKCU\Software\Nepply\Setup`, app đọc một lần ở lần chạy sau; đã chọn ngôn ngữ trong app thì cài lại không đè.
- [x] **[AI]** Làm bộ cài mang nhận diện Nepply: giao diện tối, ảnh từ biểu tượng app, trang chào, lời chào và trang kết thúc riêng ở 8 ngôn ngữ (AI tự dịch), tùy chọn khởi động cùng Windows. Đã xem thật các trang tới bước tác vụ bằng tiếng Việt; Setup vẫn 78,2 MB.
- [x] **[AI]** Khi gỡ, hỏi có xóa luôn cài đặt và nhật ký không; mặc định giữ lại, bản gỡ im lặng không xóa. Luôn dọn `%TEMP%\.net\Nepply`. Dấu khôi phục Desktop luôn được giữ. Chưa chạy thật toàn bộ luồng cài và gỡ, việc này nằm ở bước nghiệm thu.

### Thiết lập mặc định

- [x] **[AI]** Bật mặc định kiểm tra cập nhật mỗi ngày, thêm lựa chọn này vào màn hình chào. Người đã chủ động tắt vẫn giữ nguyên. Đã cập nhật chính sách riêng tư, README, hướng dẫn và CHANGELOG, vì app sẽ tự kết nối GitHub.
- [x] **[AI]** Rà lại toàn bộ mặc định trong `AppSettings` và màn hình chào. Độ trễ 120 ms, vùng cạnh 4 px, ẩn sau 600 ms, cập nhật số 1,5 giây vẫn hợp lý. Ghi nhận: *Tiết kiệm khi ẩn* không có tác dụng khi ngủ khi ẩn đang bật, là nợ nhỏ về giao diện cài đặt.
- [x] **[AI]** Báo rõ khi Windows đang chặn tự khởi động. Máy này có `StartupApproved` ở trạng thái tắt từ 15/10/2026, nên bật tự khởi động trong app thì Windows vẫn bỏ qua. App chỉ báo và chỉ chỗ bật lại, không tự đổi lựa chọn đó.

### Góp ý từ lượt cài thứ hai

Bạn góp ý ngày 02/11/2026. Lần rà mặc định trước được làm lại dưới góc nhìn người dùng.

- [x] **[AI]** Trang Information chỉ hiện ngôn ngữ đã chọn: mỗi ngôn ngữ có file riêng trong `packaging/inno/Notices` (AI tự dịch). Đã mở Setup thật cả 8 ngôn ngữ và xem ảnh chụp. `RELEASE_NOTICE.txt` song ngữ vẫn đi kèm bản portable và thư mục cài.
- [x] **[AI]** Tìm lý do tự khởi động bị tắt. Cờ tắt trong `StartupApproved\Run` được ghi lúc 13:04:34 ngày 15/10/2026, 18 ngày trước lượt cài này, và Windows lưu cờ theo tên mục `Nepply` chứ không theo đường dẫn, nên gỡ cài đặt không xóa cờ và mục mới bị tắt ngay. Windows không tự ghi cờ này: Task Manager, Cài đặt Windows hoặc một công cụ quản lý khởi động đã ghi. Máy có Advanced SystemCare đang chạy, nhưng nhật ký của nó không có dòng nào về Nepply lúc đó, nên chưa xác định được ai ghi. Trong repo chỉ có bộ gỡ cài đặt chạm vào khóa này, và chỉ để xóa.
- [x] **[AI]** Sửa cảnh báo không tự mất: cảnh báo chỉ được tính một lần lúc app khởi động rồi nằm trên panel, không có gì kiểm tra lại sau khi bật ở Task Manager. Giờ mở panel là đọc lại và tự bỏ cảnh báo. Khi app khởi động thường, panel không còn nhắc, vì tắt trong Task Manager cũng là lựa chọn của người dùng; Cài đặt báo dưới ô chọn và đọc lại mỗi khi quay về cửa sổ.
- [x] **[AI]** Khi tạo mục khởi động mới mà chưa có mục nào, app xóa cờ cũ còn sót, còn mục đang tồn tại thì vẫn tôn trọng công tắc trong Windows. Bộ gỡ luôn bỏ cờ khi không còn mục `Nepply`, không phụ thuộc lựa chọn xóa dữ liệu.
- [x] **[AI]** Phát hiện thêm một lỗi: `dontinheritcheck` không có tác dụng với tác vụ cấp cao nhất, nên bản cập nhật im lặng vẫn có thể bật lại tự khởi động mà người dùng đã tắt. Giờ tác vụ này chỉ xuất hiện ở lần cài đầu. Bỏ chọn ở Setup cũng thắng cài đặt còn giữ từ lần cài trước.
- [x] **[AI]** Đổi mặc định cho bản cài mới. Khởi động cùng Windows được chọn sẵn trong Setup, vì app này chỉ có ích khi luôn chạy và người dùng vẫn thấy ô để bỏ chọn; bản portable vẫn tắt. Giao diện theo Windows thay vì luôn tối. Phím mở panel đổi từ Ctrl + Space, vì phím toàn cục cũ chiếm gợi ý code của VS, VS Code và phím đổi bộ gõ tiếng Trung, Nhật. Người đã có cài đặt giữ nguyên.
- [x] **[AI]** Lượt thử thứ ba: lựa chọn đầu là Ctrl + Alt + Space không đăng ký được vì Claude Desktop đang giữ nó (Windows trả lỗi 1409 khi Nepply không chạy, và bấm phím này mở thanh Claude). Tạm đổi sang Alt + Shift + Space, rồi bạn quyết định bỏ hẳn phím đặt sẵn vì trùng quá nhiều: Alt + Space là phím của PowerToys Run và nhiều trợ lý AI, mọi tổ hợp Ctrl + Alt trùng AltGr trên nhiều bàn phím. Giờ phím mở panel mặc định **chưa đặt** như các phím toàn cục khác, xóa được, và panel mở bằng cạnh màn hình hoặc khay hệ thống. Người dùng chỉ có bàn phím mở qua khay (Win + B). Phím đã lưu từ bản trước được giữ nguyên.
- [x] **[AI]** Giữ nguyên, có lý do: ẩn icon Desktop vẫn do người dùng tự chọn vì nó thay đổi Desktop; ngủ khi ẩn vẫn bật vì lần sửa trước đã làm monitor mở nhanh; không tạo lối tắt Desktop vì app dùng để dọn Desktop; một lần nhấp để mở giữ như menu Start.

### Nghiệm thu

- [x] **[AI]** Dựng Setup mới sau khi bỏ phím đặt sẵn, core 1039 và UI 2151 test đạt, `Test-InstallerContract` 31 mục đạt, đã xem các trang tới bước tác vụ. Chưa chạy thật toàn bộ luồng cài và gỡ, chưa bấm thử công tắc thật trong Task Manager, và giao diện sáng mới được kiểm bằng test ở chế độ Light chọn tay. Bản thử nằm ở `artifacts/`, chưa qua `Release build` trên GitHub.
- [x] **[Bạn]** Cài lại và thử. Bạn báo đạt ngày 02/11/2026 trên bản `2fa1e78`, cài đè lên bản trước. Máy cho thấy lượt cài mới đã bật tự khởi động đúng và không còn cờ tắt cũ. Sau đó bạn gỡ: máy không còn thư mục cài, cài đặt, nhật ký, mục khởi động, cờ cũ hay thư mục giải nén, kể cả log do test của AI tạo trước đó, nên bộ gỡ đã chạy phần xóa dữ liệu; lịch sử IObit Uninstaller không có lượt gỡ mới.

**Xong khi:** các mục trên đạt và bạn đồng ý với bản cài mới.

## Giai đoạn 4. Phát hành `2.0.0-rc.1` chưa ký

- [x] **[AI]** Viết ghi chú phát hành RC song ngữ, ghi rõ bản chưa ký và cách xử lý cảnh báo Windows: [RELEASE_2.0.0-rc.1.md](RELEASE_2.0.0-rc.1.md).
- [x] **[Cả hai]** Kiểm tra dung lượng artifact: lần chạy thử ngày 01/11/2026 upload được 186 MB. `release.yml` cần upload bản build để tạo Release; nếu lần tag báo lỗi upload, xem Settings → Billing and licensing và xóa artifact cũ. Dung lượng được tính lại sau 6 đến 12 giờ.
- [x] **[Cả hai]** Chạy thử: *Release build* #3 trên `f030380` (trước khi viết lại lịch sử là `2241652`) xanh, gồm biên dịch bộ cài và artifact `nepply-release-unsigned`. Bước `draft-release` chỉ chạy khi có tag. Repo mới: *Release build* #1 trên `245af2f` cũng xanh ngày 02/11/2026.
- [x] **[AI]** Tạo tag `v2.0.0-rc.1` từ `2fa1e78` và push ngày 02/11/2026, sau khi bạn báo đạt, Verify #23 và CodeQL #24 trên `main` xanh, và API xác nhận `release` có Required reviewers. *Release build* #2 tự chạy.
- [x] **[Bạn]** Duyệt bước `release`. Đã duyệt ngày 02/11/2026; *Release build* #2 xanh, tạo Release nháp với Setup, portable và `SHA256.json`, cả ba đều có attestation công khai.
- [x] **[AI]** Điền ghi chú song ngữ và chọn *Pre-release* trong Release nháp rồi lưu nháp; chưa công khai.
- [x] **[Bạn]** Xem lại Release nháp rồi bấm Publish. Đã công khai ngày 02/11/2026 ở dạng pre-release: <https://github.com/minhquang0607/Nepply/releases/tag/v2.0.0-rc.1>.
- [x] **[AI]** Đối chiếu ẩn danh sau khi công khai: `SHA256.json` khớp mã GitHub ghi cho Setup và portable, cả hai tệp tải được, cả ba tệp có attestation.
- [x] **[AI]** Tải file từ trang Release về máy và cài thử. Ngày 02/11/2026 cả ba tệp khớp mã GitHub và `SHA256.json`, `Verify-Release.ps1 -ExpectedVersion 2.0.0-rc.1` đạt trên bản portable và Setup. Chạy ẩn bằng Setup công khai: cài lần đầu ghi `AutoStart=1` và ngôn ngữ, cài đè không ghi lại `AutoStart`, gỡ xong sạch. Đây là chạy ẩn và không mở app; lượt cài qua trình duyệt có SmartScreen thuộc giai đoạn 8.
- [x] **[Cả hai]** Nhận phản hồi trong lúc chờ SignPath, nên từ 2 đến 4 tuần. Lỗi nặng được sửa ở `2.0.0-rc.2`, tăng `FileVersion` thành `2.0.0.2`. Không còn chờ riêng SignPath: SignPath từ chối ngày 02/11/2026 ở giai đoạn 5, `2.0.0-rc.2` đã phát hành ngày 10/11/2026, và vòng nhận phản hồi tiếp tục ở giai đoạn 6A.

### Bản `2.0.0-rc.2`

Đưa tới người dùng các sửa lỗi từ rc.1 và runtime .NET đã vá (`10.0.14`), trong lúc Partner Center còn chờ. Không cần Partner Center.

- [x] **[AI]** Ngày 10/11/2026: đổi mã nguồn sang `2.0.0-rc.2` / `2.0.0.2` (app và guardian), chuyển mục "Chưa phát hành" của CHANGELOG thành rc.2, viết [RELEASE_2.0.0-rc.2.md](RELEASE_2.0.0-rc.2.md), bỏ số phiên bản cố định khỏi bảng tải trong README và thêm hướng dẫn kiểm file tải về.
- [x] **[Bạn]** Trên đúng commit sẽ gắn tag: build Release, chạy `pwsh scripts/Test-DesktopRuntime.ps1 -Live -ReleaseTag v2.0.0-rc.2`, chỉ tiếp tục khi script báo `ACCEPTED`. Chủ dự án chạy ngày 10/11/2026 trên `5b2e723`, Windows 26300.9818: `ACCEPTED`, đạt cả sáu chặng, không chặng nào phải cứu icon. Dòng kết quả ở nhật ký cuối giai đoạn 9.
- [x] **[Bạn]** Đồng ý cho AI tạo và push tag `v2.0.0-rc.2`. *Release build* tự chạy, kể cả cổng runtime .NET. Tag có chú thích `v2.0.0-rc.2` trên `5b2e723` được push ngày 10/11/2026.
- [x] **[Bạn]** Duyệt bước `release` của *Release build*. *Release build* trên tag (run 42757823699) xanh cả hai job, gồm cổng runtime .NET; Release nháp có Setup, portable và `SHA256.json`.
- [x] **[AI]** Điền ghi chú song ngữ vào Release nháp, chọn *Pre-release*, lưu nháp.
- [x] **[Bạn]** Xem lại Release nháp rồi bấm Publish. Đã công khai ngày 10/11/2026 ở dạng pre-release: <https://github.com/minhquang0607/Nepply/releases/tag/v2.0.0-rc.2>.
- [x] **[AI]** Đối chiếu sau khi công khai: `SHA256.json`, mã GitHub, attestation, `Verify-Release.ps1 -ExpectedVersion 2.0.0-rc.2`; ghi ngày phát hành vào CHANGELOG. Ngày 10/11/2026, tải ẩn danh: cả ba tệp khớp mã GitHub, Setup và portable khớp `SHA256.json`, cả ba có attestation công khai. `Verify-Release.ps1 -ExpectedVersion 2.0.0-rc.2` đạt trên Setup và portable; `Nepply.exe` mang `2.0.0-rc.2+5b2e723`, guardian `2.0.0.2`.
- [x] **[Bạn]** Gỡ rc.1 theo ghi chú phát hành rồi cài rc.2 qua trình duyệt: ẩn icon, thoát, icon trở lại. Không còn cần cài riêng `rc.2`: đã gộp bước tự cài bản RC mới nhất (`2.0.0-rc.3`) qua trình duyệt vào mục `2.0.0-rc.3` và giai đoạn 6A bên dưới.

**Xong khi:** Release công khai tải được, cài được, không có lỗi chặn.

## Giai đoạn 5. Xin chữ ký số

- [x] **[AI]** Đối chiếu repo với điều kiện SignPath ngày 02/11/2026 và soạn sẵn câu trả lời: [SIGNPATH_APPLICATION.md](SIGNPATH_APPLICATION.md). Giấy phép dependency đều là giấy phép OSI; ghi chú rc.1 đã có link *Code signing policy*.
- [x] **[Bạn]** Kiểm tra trước khi nộp: repo Public, MFA đã bật, đã có Release công khai.
- [x] **[Bạn]** Tự nộp đơn tại <https://signpath.org/apply> theo [SIGNPATH_APPLICATION.md](SIGNPATH_APPLICATION.md). Bạn báo đã nộp ngày 02/11/2026; AI không có cách xác minh từ phía SignPath.
- [x] **[AI]** SignPath Foundation từ chối ngày 02/11/2026 vì dự án chưa đủ độ nhận biết công khai, mời nộp lại sau. Đã đối chiếu lại các hướng khác cùng ngày, xem bảng dưới.
- [x] **[Bạn]** Chọn hướng ký: Microsoft Store, ngày 02/11/2026. Azure Artifact Signing không dùng được vì cá nhân chỉ ở Mỹ/Canada.

| Hướng | Chi phí | Điều kiện đã biết | Chưa rõ |
| --- | --- | --- | --- |
| Microsoft Store (MSIX) | Tài khoản cá nhân miễn phí; Microsoft ký gói sau khi duyệt | Giấy tờ tùy thân và selfie; xem giai đoạn 6 | Việt Nam có được xác minh không, Store có duyệt không. Setup trên GitHub vẫn chưa ký |
| Certum Open Source | Từ $58 bản cloud, từ €69 bộ thẻ | Chỉ cho cá nhân; xác minh giấy tờ, hóa đơn tiện ích, dự án công khai; bị thu hồi nếu ký phần mềm thương mại | Có bán cho Việt Nam không, thời hạn, còn hàng không, có ký tự động trong CI không. SmartScreen vẫn cảnh báo tới khi đủ uy tín |
| Chứng thư OV thường | Khoảng $150–300/năm | Khóa trên HSM hoặc token | SmartScreen vẫn cảnh báo tới khi đủ uy tín |
| SignPath trả phí | Không công bố giá | Liên hệ SignPath | Có kèm chứng thư không |
| Nộp lại SignPath Foundation | Miễn phí | Cần sao, fork, người đóng góp, bài viết hoặc thảo luận độc lập | Mức bao nhiêu là đủ |

**Xong khi:** có chứng thư, dịch vụ ký hoặc kênh phát hành đã ký dùng được.

## Giai đoạn 6. Đưa Nepply lên Microsoft Store

> **Tạm gác từ 14/11/2026** theo quyết định của bạn. Các mục chưa đánh dấu bên dưới không làm cho tới khi bạn mở lại giai đoạn này. Ngày 14/11/2026 đã sửa ghi chú cho người duyệt trong `STORE_LISTING.md`: trước đây ghi icon hiện lại khi Explorer khởi động lại, trong khi `MainWindow` ẩn lại icon sau sự kiện `TaskbarCreated` nếu app đang chạy.

Microsoft ký gói MSIX sau khi duyệt, nên bản Store không cần chứng thư riêng. Tài khoản cá nhân miễn phí, xác minh bằng giấy tờ tùy thân và selfie. Trang của Microsoft không nêu giới hạn quốc gia, nhưng cũng không nhắc Việt Nam, nên phải thử mới biết.

- [x] **[AI]** Giữ tính năng ẩn icon Desktop trong bản Store, vì đây là mục đích chính của app. Lệnh `0x7402` của Explorer không được tài liệu hóa (chính sách 10.2.8) và đổi cài đặt lưu lâu dài, còn gói MSIX không có bước khôi phục khi gỡ (10.2.7). API công khai `SHGetSetSettings` đổi được cờ nhưng thử thật cho thấy Explorer không cập nhật ngay, nên không dùng. Bản Store dùng `ShowWindow` trên cửa sổ icon: thử thật ngày 02/11/2026, icon ẩn ngay, registry không đổi, refresh Desktop không làm hiện lại, bấm menu *Xem* hai lần là icon về. Setup và portable giữ cách cũ. Gói Store không có tiến trình bảo vệ nên nhẹ hơn khoảng 70 MB. Chưa thử trong gói thật.
- [x] **[AI]** Thêm `scripts/Build-Msix.ps1 -Store`: đọc `packaging/msix/identity.store.json`, từ chối identity sai, phiên bản lệch với mã nguồn, và mã nguồn còn prerelease. Dựng thử với identity giả: gói 80,8 MB, tên tệp hợp lệ, MakeAppx đạt.
- [x] **[AI]** Soạn nội dung 8 ngôn ngữ, giải trình `runFullTrust`, ghi chú cho người duyệt: [STORE_LISTING.md](STORE_LISTING.md). Tạo 3 ảnh trong `packaging/msix/store/screenshots` bằng `scripts/Build-StoreScreenshots.ps1`.
- [ ] **[Bạn]** Tạo tài khoản tại <https://storedeveloper.microsoft.com> (Individual developer), xác minh danh tính, giữ tên `Nepply` trong Partner Center.
- [ ] **[Bạn]** Mở *View app identity details*, gửi AI ba giá trị Package/Identity/Name, Package/Identity/Publisher và Package/Properties/PublisherDisplayName.
- [ ] **[AI]** Tạo `identity.store.json`, đổi mã nguồn sang `2.0.0` và `FileVersion` `2.0.0.100`, dựng gói `2.0.0.0`.
- [ ] **[Cả hai]** Chạy Windows App Certification Kit nếu máy cho phép. Công cụ cần quyền quản trị nên AI không tự chạy được.
- [ ] **[Bạn]** Tạo submission, chọn **Private audience**, dán nội dung từ `STORE_LISTING.md`, tải gói lên, gửi duyệt.
- [ ] **[Bạn]** Cài bản Store thật, thử theo giai đoạn 8, nhất là ẩn icon, khởi động lại Explorer và gỡ app khi icon đang ẩn, rồi chuyển sang công khai.

**Xong khi:** Nepply cài được từ Microsoft Store, gói do Microsoft ký.

Nếu sau này có chứng thư cho bản Setup: thêm bước ký vào `release.yml`, dựng lại Setup với `-SignedUninstallerDirectory`, đưa `Get-SignerPolicy.ps1` vào `UpdatePolicy.Signers`, mở public mode trong `Build-Distribution.ps1`, rồi chạy `Verify-Release.ps1 -RequireSigned`.

## Giai đoạn 6A. Cộng đồng dev dùng thử bản RC

Mục tiêu: có người ngoài thử bản Setup/portable chưa ký trên phần cứng khác máy bạn, gom lỗi trước `2.0.0`. Phản hồi công khai (sao, issue, thảo luận) cũng là điều kiện SignPath Foundation nêu khi từ chối, nên giai đoạn này giúp luôn việc nộp lại.

- [x] **[AI]** Viết [Điều khoản sử dụng](../legal/TERMS.md) song ngữ: tóm tắt MIT, không bảo hành, bản RC, bản chưa ký, thay đổi trên máy, dữ liệu, đóng góp. Link từ README và mục lục tài liệu. Đây không phải ý kiến pháp lý.
- [x] **[AI]** Viết hướng dẫn dùng thử song ngữ ([English](../TESTING.en.md), [Tiếng Việt](../TESTING.md)): 13 tình huống lấy từ giai đoạn 7–8, cách khôi phục icon, cách báo.
- [x] **[AI]** Thêm form `.github/ISSUE_TEMPLATE/test_report.yml` để người thử ghi cả kết quả đạt, gắn nhãn `test-report`.
- [x] **[AI]** Đổi banner README: bỏ câu "2.0.0 sẽ là bản ký đầu tiên" vì Store đã tạm gác, thay bằng lời mời dùng thử.
- [x] **[Bạn]** Tạo nhãn `test-report` ở *Issues → Labels*. Nếu chưa có nhãn, GitHub vẫn nhận báo cáo nhưng không gắn nhãn. (Đã tạo ngày 14/11/2026.)
- [ ] **[Bạn]** Bật *Settings → General → Features → Discussions* nếu muốn có chỗ hỏi đáp ngoài Issue. Báo AI để thêm link vào `config.yml` và README.
- [ ] **[Bạn]** Tự cài `2.0.0-rc.3` qua trình duyệt (gỡ `rc.1` trước nếu đang cài) và thử ẩn icon, thoát, icon trở lại trước khi mời người khác.
- [ ] **[Bạn]** Đăng lời mời dùng thử ở cộng đồng dev bạn chọn. AI soạn sẵn nội dung khi bạn yêu cầu; AI không tự đăng.
- [ ] **[Cả hai]** Nhận phản hồi 2 đến 4 tuần. AI phân loại issue; lỗi nặng sửa ở bản RC tiếp theo (ví dụ `2.0.0-rc.4` / `FileVersion` `2.0.0.4`).
- [ ] **[Bạn]** Sau đợt dùng thử, chốt hướng cho `2.0.0`: mở lại Store, nộp lại SignPath, mua chứng thư, hay ra `2.0.0` chưa ký trên GitHub.

### Bản `2.0.0-rc.3`

Gom các sửa lỗi/hoàn thiện sau `rc.2` (`Có gì mới` đa ngôn ngữ, A-01, A-02 phần nhỏ, A-04/A-04b, A-05, A-09) và runtime .NET `10.0.15` (vá bảo mật Microsoft 10/11/2026) để phát hành bản RC mời cộng đồng dùng thử.

Phạm vi đã mở rộng sau 15/11/2026: PR #38 (30/11) và PR #39 (01/12) đưa vào rc.3 các mục vốn nằm ở giai đoạn 10 và vài tính năng mới (bỏ LibreHardwareMonitor, icon độ phân giải cao, gõ để tìm, ghim mục, lọc nhóm, kéo tệp ra ngoài). Chúng đổi cả đường ẩn/hiện icon và guardian, nên lần `-Live` của rc.2 không còn giá trị cho mã hiện tại. Từ nay rc.3 đóng phạm vi: chỉ nhận sửa lỗi cho tới khi gắn tag.

- [x] **[AI]** Ngày 15/11/2026: đổi mã nguồn sang `2.0.0-rc.3` / `2.0.0.3` (app và guardian), nâng runtime .NET đóng kèm lên `10.0.15`, viết `packaging/release-notes/2.0.0-rc.3.json`, cập nhật CHANGELOG, form/tài liệu và viết [RELEASE_2.0.0-rc.3.md](RELEASE_2.0.0-rc.3.md).
- [x] **[AI]** Ngày 25/11/2026: đóng gói kèm `TERMS.md` vào Setup/portable/MSIX + thêm nút mở tài liệu pháp lý trên `WelcomeWindow`/`SettingsWindow` + khóa gate kiểm tra đủ 5 file pháp lý; khóa `BackgroundUpdateCheck` sau `HasCompletedOnboarding` và đổi mặc định `AutoCheckUpdates = false` (opt-in theo Luật BVDLCN `91/2025/QH15`).
- [x] **[AI]** Ngày 30/11/2026: biên dịch `Nepply.DesktopGuardian.exe` bằng `.NET 10 NativeAOT` (`1,91 MiB`, kéo bộ cài xuống `56,50 MiB`); tách `Program.Main` cho các chế độ worker trước khi nạp WPF; bật `EcoQoS` + ngủ đông timer cạnh khi khóa máy/tắt màn hình (`SessionActivityGate`) + đối chiếu `DesktopDirectoryFingerprint`; nâng cấp `ExplorerDesktopVisibility.Locate` 3 tầng cho Windows 11 `24H2–26H2` + `SHGetSettings` + trần đóng `1,5s`; bổ sung đóng gói ký số 2 pha (`Stage`/`Package`), hỗ trợ chứng thư IV trong `SignerRule` và bo góc DWM cho hộp thoại phụ.
- [x] **[AI]** Ngày 01/12/2026 (PR #39): bỏ `LibreHardwareMonitorLib`, đọc cảm biến bằng DXCore + PDH + PowerProf và `atiadlxx.dll`/`nvml.dll` trong `System32`; icon `SHIL_JUMBO` 88 px; gõ để tìm, Enter mở kết quả đầu; ghim mục; 4 nút lọc nhóm; kéo tệp ra ứng dụng khác (chỉ Copy/Link).
- [x] **[AI]** Ngày 01/12/2026, rà soát sau #38/#39: phím ghim mục thành phím tắt panel đổi được (`PinItem`, mặc định Ctrl + P, có kiểm trùng); truy vấn nhiệt độ/xung nhịp GPU qua DXCore truyền đúng tham số (trước đó Windows trả `E_POINTER` nên luôn rỗng; đo trên Radeon iGPU ra 51 °C, khớp ADL); bỏ mã GPU kiểu LibreHardwareMonitor đã lưu từ rc.2 để GPU không biến khỏi bảng theo dõi; viết lại ghi chú phát hành rc.3 bằng lời người dùng; mở lại F-05, F-08, A-08, F-22 vì còn thiếu số đo hoặc quyết định.
- [ ] **[Bạn]** Thử tay trước khi gắn tag, trên bản build từ commit sẽ gắn tag: ẩn icon → khóa máy → mở khóa → mở panel bằng cạnh màn hình; ẩn icon → thoát qua khay → icon trở lại; ẩn icon → kill `Nepply.exe` → guardian NativeAOT khôi phục icon; gõ tìm bằng bộ gõ tiếng Việt, Ctrl + P, kéo một tệp vào trình duyệt.
- [ ] **[Cả hai]** Nhờ ít nhất một người dùng card NVIDIA và một người dùng Intel (CPU hoặc GPU) gửi số liệu theo dõi: phần đọc NVML, DXCore và PDH mới chỉ thử trên Ryzen 5 4600G (AMD iGPU).
- [ ] **[Bạn]** Trên đúng commit trên `main` sẽ gắn tag: build Release, chạy `pwsh scripts/Test-DesktopRuntime.ps1 -Live -ReleaseTag v2.0.0-rc.3`, chỉ tiếp tục khi script báo `ACCEPTED`.
- [ ] **[Bạn]** Đồng ý cho AI (hoặc tự) tạo và push tag `v2.0.0-rc.3`. *Release build* tự chạy, kể cả cổng runtime .NET.
- [ ] **[Bạn]** Duyệt bước `release` của *Release build*, điền ghi chú song ngữ từ `RELEASE_2.0.0-rc.3.md`, chọn *Pre-release* rồi bấm Publish.
- [ ] **[AI]** Đối chiếu sau khi công khai: `SHA256.json`, `release-notes.json`, mã GitHub, attestation, `Verify-Release.ps1 -ExpectedVersion 2.0.0-rc.3`; ghi ngày phát hành vào CHANGELOG và `EXE_UPDATES.md`.

**Xong khi:** có báo cáo từ máy khác máy bạn, không còn lỗi nặng đang mở, và hướng phát hành `2.0.0` đã chốt.

## Giai đoạn 7. Hoàn thiện chất lượng

Không chặn việc xin chữ ký, có thể làm song song từ giai đoạn 4.

- [x] **[AI]** Mở mục Desktop không chặn luồng giao diện, để shortcut trỏ tới ổ mạng mất kết nối không làm panel đơ.
- [x] **[Cả hai]** Chạy bài đo dài 24 giờ (`pwsh scripts/Run-UiSoak.ps1`), máy phải bật suốt thời gian đo, rồi phân tích CPU, RAM, handle. Hoàn tất ngày 03/11/2026 (`86406,9` giây, `2867` mẫu, `28836` lượt đọc chỉ số Windows, `ExitCode=0`, `LoopsStopped=true`, máy không ngủ): không có dấu hiệu rò rỉ trong phạm vi bài đo — RAM riêng giữ trong dải `79,8–96,0` MB (trung bình giờ 1–6: `86,5` MB, giờ 18–24: `89,2` MB; working set giảm từ `74,5` xuống `55,8` MB), managed heap `4,1–10,2` MB, handle dao động `729–931` và vẫn lùi về đáy `775–778` ở giờ 20–23, GDI cố định `26`, USER `27–32`, số luồng `17–25` sau khởi động. CPU khi ẩn `0,054%` một nhân logic; khi mở khoảng `17%` một nhân logic lúc màn hình bật (chủ yếu ở luồng render hiệu ứng sweep/glow) và dưới `1%` lúc màn hình tắt. Phạm vi: panel WPF ở chế độ `preview` với 500 mục giả, có đọc chỉ số Windows thật, nhưng không có sensor phần cứng, watcher, tiến trình quét, guardian hay polling con trỏ. Đây không phải nghiệm thu toàn app.
- [x] **[AI]** Viết script đo toàn app: `scripts/Measure-AppSoak.ps1` theo dõi một Nepply đang chạy và chỉ đọc: không ẩn, không hiện icon, không mở hay đóng app. Mỗi 30 giây nó ghi RAM riêng, handle, GDI, USER, số luồng và CPU của app, guardian và tiến trình cảm biến. `scripts/Read-AppSoak.ps1` so sánh giờ đầu với giờ cuối sau khởi động, đọc được cả khi đang chạy. App ghi mỗi giờ một dòng đếm số lần quét Desktop đầy đủ, từng phần và lỗi, vì tiến trình quét sống quá ngắn để script bên ngoài đếm chính xác khi không có quyền quản trị. CI chạy `scripts/Test-AppSoakReader.ps1` trên dữ liệu giả.
- [ ] **[Cả hai]** Chạy bài đo 24 giờ trên app thật, có sensor, watcher và guardian, icon Desktop đang ẩn: handle, GDI và số tiến trình con không tăng dần. Cách chạy: dựng bộ cài từ commit cần đo bằng `scripts/Build-Distribution.ps1 -InternalOnly` rồi cài, vì bản build thường thiếu thư mục `guardian` cạnh `Nepply.exe`. Mở Nepply, ẩn icon Desktop, rồi chạy `pwsh scripts/Measure-AppSoak.ps1` trong một terminal để yên 24 giờ. Máy không được ngủ; nếu có, kết quả ghi số lần ngắt quãng.
- [x] **[AI]** Gắn các test trên Explorer thật vào quy trình bằng `scripts/Test-DesktopRuntime.ps1`, thêm test tương đương cho `WindowDesktopVisibility` của bản Store. CI chỉ chạy `scripts/Test-DesktopRuntimeContract.ps1`, không đụng Desktop. Đã qua kiểm tra quy tắc và chạy khô. Lần chạy thật đầu tiên ghi ở mục dưới.
- [x] **[Bạn]** Chạy thật lần đầu: chủ dự án đã chạy `pwsh scripts/Test-DesktopRuntime.ps1 -Live` ngày 05/11/2026 trên `b48a465`, Windows build 26300.9818. Đạt cả sáu chặng, không chặng nào phải cứu icon. Kết quả này không tính cho `a42b850` hay commit sau: nó chạy trước khi rebase, nên chưa gồm thay đổi guardian của PR #14 và thay đổi quét Desktop của PR #15. Đường khôi phục của script (`ShowThrough*`, mã thoát 3) chưa được thử thật, vì chưa chặng nào cần tới. Vẫn phải chạy lại trên commit sẽ gắn tag, theo mục ở Giai đoạn 9.
- [x] **[AI]** Rà trợ năng bằng test tự động trên cây giao diện thật: mọi nút, ô nhập, thanh trượt và danh sách trong Cài đặt, màn chào, panel và các hộp thoại đều có tên cho trình đọc màn hình và đi tới được bằng bàn phím. Đã sửa ô Hiệu ứng chuyển động thiếu tên. Giao diện High Contrast đã có test sẵn.
- [ ] **[Bạn]** Thử thật với Narrator và chế độ tương phản cao của Windows, vì test tự động không thay được việc nghe thử.
- [ ] **[Bạn]** Nhờ người bản ngữ duyệt bản dịch Nhật, Đức, Trung, Nga, Pháp, Thái, cả app lẫn bộ cài.
- [ ] **[Bạn]** Nhờ người đọc lại bản dịch tiếng Việt của bộ cài.
- [x] **[AI]** Tùy chọn tự kiểm tra cập nhật mỗi ngày, chỉ báo ở khay hệ thống. Mặc định đổi thành bật ở giai đoạn 3A. Đã cập nhật chính sách quyền riêng tư và hướng dẫn. Bản dịch hai chuỗi mới thuộc mục duyệt bản dịch bên dưới.
- [x] **[AI]** Chứng thực nguồn gốc build (`actions/attest-build-provenance`) trong bước `draft-release`, chỉ chạy khi repo Public. Đã chạy thật ở *Release build* #2; API công khai trả về attestation cho cả ba tệp của `2.0.0-rc.1`. Chưa chạy `gh attestation verify` vì máy chưa có `gh`.
- [ ] **[Cả hai]** Xử lý các lỗi nhận được từ bản RC.
- [x] **[AI]** Runtime .NET đóng kèm: ngày 10/11/2026 nâng từ `10.0.12` lên `10.0.14`, vì Microsoft đã ra hai bản vá bảo mật (13/10 và 25/10) mà người dùng chỉ nhận được khi app được build lại. Dependabot không theo dõi số ghim này, nên thêm `scripts/Verify-RuntimeCurrency.ps1`: chặn `release.yml` khi có bản vá bảo mật mới hơn, và chạy mỗi tuần bằng `runtime-currency.yml` để GitHub gửi mail khi số ghim bị tụt lại. CI chạy `scripts/Test-RuntimeCurrencyGate.ps1` trên dữ liệu giả. Ngày 15/11/2026 tiếp tục nâng lên `10.0.15` sau khi `runtime-currency.yml` báo bản vá bảo mật ngày 10/11/2026.

### Mục từ audit kỹ thuật ngày 05/11/2026

Audit trên `aa6cd17` chấm 6,9/10, không có lỗi P0, đánh mã F-01 đến F-23. Đã xong: F-16 (PR #12), lọc file sinh tự động khỏi CodeQL (PR #13), F-06 (PR #14), F-07 (PR #15), F-02 (PR #16). Bài đo 24 giờ trên app thật ở trên là F-01. Các mục dưới đây nhỏ và không đổi tính năng, nên làm trước `2.0.0`; mục lớn nằm ở giai đoạn 10.

- [x] **[AI]** F-15: sửa tài liệu lệch code. `STRUCTURE.md` từng ghi Updates "không polling nền" trong khi kiểm tra mỗi ngày bật mặc định; chú thích đầu `release.yml` còn nói chờ SignPath; số dòng `MainWindow` và `SettingsWindow` ở giai đoạn 10 đã cũ.
- [ ] **[AI]** F-08 (đã có code, còn thiếu số đo; mục này ghi rõ "có số đo rồi mới quyết định" nhưng code đã vào trước bài 24 giờ). Khi chạy bài 24 giờ, đối chiếu số lần sinh `--desktop-host` lúc rỗi với mục tiêu 0–2 lần mỗi 24 giờ; nếu thiếu quét thì xem lại chu kỳ dự phòng 60 phút. Code: thêm `DesktopDirectoryFingerprint` kiểm tra siêu nhẹ metadata thư mục Desktop trước chu kỳ đối chiếu 5 phút để bỏ qua việc sinh tiến trình `--desktop-host` khi thư mục không đổi (giữ chu kỳ dự phòng 60 phút cho biểu tượng ảo của Shell). Số lần quét đầy đủ/từng phần vẫn ghi vào log mỗi giờ cho `Read-AppSoak.ps1`.
- [x] **[AI]** F-18: trước đây kiểm tra cập nhật nền thất bại thì chờ 24 giờ, nên máy chưa có mạng trong phút đầu sau khi mở app bỏ lỡ cả ngày. Chủ dự án chốt ngày 06/11/2026:
  - Windows báo không có mạng: không gửi, không tính là thất bại, mỗi giờ xem lại.
  - Có mạng mà thất bại: thử lại sau 12 giờ.
  - Hai lần thất bại liên tiếp: báo một lần ở khay hệ thống, bấm vào mở Cài đặt cập nhật. Chỉ báo lại sau khi đã có một lần kiểm tra thành công.
  - Chính sách quyền riêng tư, README, hướng dẫn và `EXE_UPDATES.md` đã đổi lời hứa "tối đa một lần mỗi ngày" cho khớp.
  - Có 12 test cho lịch kiểm tra; chưa thử thật thông báo trên khay hệ thống.
- [x] **[AI]** F-20: test và chế độ preview không ghi vào thư mục log thật `%LOCALAPPDATA%\Nepply\Logs`. Test ghi vào `test-logs` cạnh `Nepply.Tests.exe`, nhờ một cấu hình chỉ dự án test đặt; preview và smoke test ghi vào `%TEMP%\Nepply-preview\Logs`, cùng chỗ với cài đặt tạm của chúng. Đã kiểm: chạy hết core test, file log thật không đổi một byte.
- [x] **[AI]** F-14: đã xác minh ngày 06/11/2026. Kết quả lớn hơn audit ghi, nên chuyển sang giai đoạn 10, làm cùng F-05; xem mục ở đó.
- [x] **[AI]** F-21: `LibreHardwareProvider` dùng `ToDictionary` ở dòng 27 và 38, sẽ ném lỗi nếu trùng ID, trong khi dòng 45 lại dùng `DistinctBy`. Đã thống nhất: cả ba chỗ giữ mục đầu tiên, mỗi ID chỉ đọc một lần, có test. Chưa xác minh thư viện cảm biến có bao giờ trả ID trùng không; nếu không thì hành vi không đổi.

### Mục từ audit cuối ngày 10/11/2026

Audit toàn diện trên `980d80f` (`main`, sau `v2.0.0-rc.2`) đánh mã `A-01` đến `A-16` (không có `A-13` vì trùng `F-05`). Không có lỗi P0/P1 mới. Các mục nhỏ, gọn làm ngay trước `2.0.0`; mục kiến trúc lớn nằm ở giai đoạn 10.

- [x] **[AI]** A-01: đưa tính năng "Ẩn icon Desktop" lên bảng tính năng ở `README.md`/`README.vi.md` và thêm một mục riêng trong `docs/USER_GUIDE.en.md`/`docs/USER_GUIDE.md` giải thích cách bật/tắt, cơ chế tự hiện lại khi thoát, dừng bất ngờ hoặc mở lại sau khi mất điện/khởi động lại, và cách bật lại bằng tay.
- [x] **[AI]** A-02 (phần nhỏ): bỏ `NotifyFilters.LastWrite` trong `DesktopWatcherService.cs` để việc sửa nội dung tệp trên Desktop không kích hoạt tiến trình quét lại mỗi 2 giây; giữ `FileName | DirectoryName | Attributes` và thêm kiểm thử trong `DesktopWatcherTests.cs`. Phần rẽ nhánh `--desktop-host` trước khi khởi tạo WPF và giữ tiến trình sống giữa các lần quét (`A-02` phần lớn) nằm ở giai đoạn 10.
- [x] **[AI]** A-04: hiển thị tên màn hình thân thiện từ cấu hình hiển thị Windows thay vì tên kỹ thuật `"DISPLAY1"`, `"DISPLAY2"` ở `ScreenManager.cs` và `SettingsWindow.BuildScreenChoices` (có gắn kèm mã màn hình khi hai màn hình trùng tên), đồng thời lọc bỏ các card mạng đang tắt, loopback và switch ảo nội bộ (`vEthernet`, Hyper-V, Wi-Fi Direct, VirtualBox host-only, VMware, Teredo/ISATAP/6to4) trong `SettingsWindow.BuildNetworkChoices` (`A-04b`).
- [x] **[AI]** A-05: truyền cửa sổ chủ (`this`), tiêu đề `"Nepply"` và biểu tượng cảnh báo cho `MessageBox.Show` khi lưu bố cục thất bại ở `MainWindow.xaml.cs`.
- [x] **[AI]** A-06: dịch 8 chú thích tiếng Việt còn sót trong `DesktopEntryReader.cs` sang tiếng Anh cho đồng nhất toàn bộ `src/`.
- [x] **[AI]** A-07: kiểm tra thẻ `<RuntimeFrameworkVersion></RuntimeFrameworkVersion>` rỗng trong `Nepply.csproj` và `Nepply.Tests.csproj`: đây là thiết kế có chủ đích để xóa giá trị kế thừa từ `Directory.Build.props` trên các dự án `net10.0-windows10.0.19041.0` (tránh ép `Microsoft.Windows.SDK.NET.Ref` nhận số phiên bản `10.0.14` gây lỗi `NETSDK1112`), trong khi `Directory.Build.targets` ghim riêng `.NET` và `WPF`. Đã ghi chú rõ trong `Directory.Build.props`.
- [ ] **[Cả hai]** A-08 (đã có code, chưa đo): đo CPU cùng bài 24 giờ, mục tiêu khi khóa máy gần 0 %, khi mở máy đứng yên dưới 1,5 %; thử cả độ trễ mở panel bằng cạnh khi EcoQoS đang bật. Code: thêm `SessionActivityGate` tạm dừng `_edgeTimer` và `_hideTimer` khi khóa phiên Windows hoặc màn hình tắt (`GUID_CONSOLE_DISPLAY_STATE`), kết hợp bật `EcoQoS` (`ProcessPowerThrottling`) khi panel đang ẩn ở xa cạnh để tiết kiệm pin laptop.
- [x] **[AI]** A-09: dùng lại một `StringBuilder(32768)` duy nhất trong `ShellDesktopReader.DestinationIdentity` thay vì cấp phát bốn bộ đệm 32 KB cho mỗi tệp `.lnk`.
- [x] **[AI]** A-11: bỏ thuật ngữ kỹ thuật nội bộ (`source 2fa1e78`, `UI fixture`, `production automatic installation`, `system icon`, `adapter`, `recovery marker`) trong `README*`, `USER_GUIDE*` và `TROUBLESHOOTING*`, thay bằng lời giải thích dễ hiểu cho người dùng cuối.
- [ ] **[Cả hai]** A-12: rà soát thống nhất cách gọi `"icon"` và `"biểu tượng"` trong tiếng Việt (như giữa màn chào, Cài đặt và hướng dẫn), làm cùng đợt duyệt bản dịch ở giai đoạn 7.
- [x] **[AI]** A-15: dùng `UpdatePolicy.Repository` thay cho chuỗi cứng trong `SettingsWindow.OpenSupport_Click`.

**Xong khi:** không còn lỗi nặng đang mở; bài đo 24 giờ trên app thật không có dấu hiệu rò rỉ.

## Giai đoạn 8. Nghiệm thu trên máy thật

Với bản Store: cài từ Store, thử mở panel, monitor, ẩn icon, tự khởi động, đổi ngôn ngữ, gỡ cài đặt. Các mục dưới về Setup, tiến trình bảo vệ và cập nhật trong app áp dụng cho bản Setup; làm khi có Setup đã ký. Dùng VM Windows 11 cài mới (Hyper-V hoặc VirtualBox), **bật Smart App Control** ngay khi cài Windows (chỉ bật được trên máy mới cài). Ghi hash Setup, ảnh chụp và kết quả từng mục:

- [ ] **[Bạn]** Tải từ GitHub Release qua trình duyệt (để có Mark of the Web), chạy Setup: SmartScreen/SAC hiện gì?
- [ ] **[Bạn]** Lần đầu chạy: chọn ẩn icon Desktop → thoát qua khay → icon trở lại.
- [ ] **[Bạn]** Kill tiến trình `Nepply.exe` trong Task Manager khi icon đang ẩn → guardian khôi phục icon.
- [ ] **[Bạn]** Gỡ cài đặt khi icon đang ẩn → icon trở lại, không còn file trong `%LOCALAPPDATA%\Programs\Nepply`.
- [ ] **[Bạn]** Cài bản cũ → cài bản mới đè lên (nâng cấp) → giữ Settings, tự khởi động. Bản cũ phải mới hơn `2.0.0-rc.1`.
- [ ] **[Bạn]** Có `2.0.0-rc.1`: thoát app, gỡ và chọn không xóa dữ liệu, cài bản mới → giữ Settings, ẩn và hiện icon bình thường.
- [ ] **[Bạn]** Cập nhật trong app từ bản A lên bản B (cả hai đã ký): tải đúng, từ chối sai chữ ký, tự mở lại.
- [ ] **[Bạn]** AppLocker với rule mặc định (Windows Pro/Enterprise) và tài khoản người dùng thường.
- [ ] **[Bạn]** Windows tiếng Anh và tiếng Việt: ngôn ngữ đầu tiên và bộ cài đúng.
- [ ] **[Bạn]** Windows 10 22H2.
- [ ] **[Bạn]** Máy thật khác: Intel, nhiều màn hình với DPI khác nhau, laptop chạy pin.
- [ ] **[Bạn]** Chạy cùng phần mềm chống gian lận (Riot Vanguard, FACEIT) và khi bật Memory Integrity (HVCI): Nepply không bị chặn, `--sensor-host` nạp `atiadlxx.dll`/`nvml.dll` không gây cảnh báo; kill `--sensor-host` thì panel vẫn chạy.
- [ ] **[Bạn]** Windows tiếng Đức hoặc Pháp: tải CPU/GPU khớp Task Manager (bộ đếm PDH dùng tên tiếng Anh nên phải chạy được trên mọi ngôn ngữ).
- [ ] **[Bạn]** Nếu Defender báo nhầm: gửi file tại <https://www.microsoft.com/wdsi/filesubmission> (chọn *Software developer*).

**Xong khi:** mọi mục đạt hoặc có ghi nhận giới hạn rõ ràng.

## Giai đoạn 9. Phát hành `2.0.0`

- [ ] **[AI]** Đổi `Version`/`InformationalVersion` thành `2.0.0` và `FileVersion` thành `2.0.0.100` trong `Nepply.csproj` và `Nepply.DesktopGuardian.csproj`.
- [ ] **[AI]** Viết `packaging/release-notes/2.0.0.json`: tóm tắt 8 ngôn ngữ cho mục Có gì mới của cửa sổ cập nhật. `release.yml` dừng nếu thiếu. Áp dụng cho mọi bản sau, kể cả bản RC.
- [ ] **[Bạn]** Trước mỗi tag, kể cả bản RC: build Release đúng commit sẽ gắn tag, chạy `pwsh scripts/Test-DesktopRuntime.ps1 -Live -ReleaseTag <tag>`, chỉ gắn tag khi script báo `ACCEPTED`. Nên chạy thêm trên bản Insider nếu có, vì script ghi lại số bản Windows.
- [ ] **[AI]** Bỏ trang thông báo khỏi bộ cài (`packaging/inno/Notices`, `InfoBeforeFile` trong `[Languages]`), bỏ `RELEASE_NOTICE.txt` khỏi `[Files]` và hai script đóng gói, bỏ banner RC trong README, hướng dẫn, ghi chú phát hành.
- [x] **[AI]** Tạo lại ảnh README theo `docs/images/README.md`. Đã làm ngày 02/11/2026 từ mã nguồn của `2fa1e78`; làm lại nếu giao diện đổi trước `2.0.0`.
- [ ] **[AI]** Hoàn thiện `RELEASE_2.0.0.md` và CHANGELOG; cập nhật mục giới hạn về tự cài cập nhật.
- [ ] **[Cả hai]** Chốt cách phát hành Setup và portable chưa ký cho `2.0.0` trên GitHub, tạo tag `v2.0.0`. README đưa người dùng tới bản Store trước.

**Xong khi:** `2.0.0` có trên Microsoft Store và trang Releases ghi rõ bản nào đã ký. (Điều kiện này viết khi Store là kênh có chữ ký; Store đang tạm gác nên sẽ viết lại theo hướng chốt ở cuối giai đoạn 6A.)

### Nhật ký test trên Explorer thật

Mỗi lần chạy cho một tag, chép vào đây dòng `scripts/Test-DesktopRuntime.ps1` in ra, trong commit sau tag. Giữ thư mục `artifacts/desktop-runtime/<tag>/`, vì `artifacts` không được commit. Dòng không có tag là lần chạy thử, không thay cho lần chạy trước tag.

| Tag | Ngày | Commit | Windows | Kết quả | SHA-256 của `summary.json` |
|---|---|---|---|---|---|
| - | 2026-11-05 | `b48a465` | 26300.9818 | PASS | `5C2EAA4D451567722A5B66AC45F04C9CDEFA8AF2CD34146B5E97BFF6ABD29EA7` |
| `v2.0.0-rc.2` | 2026-11-10 | `5b2e723` | 26300.9818 | PASS | `18967F94E06C687C3C99F45ACE8777934657E22DFBE40F892735595EA966E2F2` |

## Giai đoạn 10. Trả nợ kỹ thuật sau 2.0.0

Làm dần, mỗi mục một PR riêng. Không gộp với thay đổi tính năng, vì các mục này đụng nhiều file.

### Test

- [ ] **[AI]** Chuyển test sang xUnit hoặc MSTest theo từng nhóm, để chạy được bằng `dotnet test` và báo giá trị thực tế so với mong đợi.
- [ ] **[AI]** Tách `tests/Nepply.Tests/Program.cs` (hơn 1500 dòng) thành các file theo tính năng.
- [ ] **[AI]** Thay các test phụ thuộc thời gian bằng đồng hồ giả hoặc chờ theo điều kiện.
- [ ] **[AI]** Chạy coverage một lần trước khi chuyển framework, để biết vùng quan trọng nào chưa được test.

### Cấu trúc

- [ ] **[AI]** Sửa namespace cho khớp thư mục (`Nepply.Features.*`, `Nepply.Platform.*`), một PR cơ học riêng.
- [ ] **[AI]** Tách `MainWindow` (966 dòng ở `8f6da30`): vị trí cửa sổ, kích hoạt từ cạnh, xem trước Settings, bố cục.
- [ ] **[AI]** Tách `SettingsWindow` (753 dòng ở `8f6da30`) theo từng nhóm cài đặt.
- [ ] **[AI]** Tách `AppSettings` thành dữ liệu thuần; bỏ phụ thuộc vào giao diện và kho lưu file.
- [ ] **[AI]** Bỏ các lời gọi ngược lên `MainWindow` từ `IconPanel`, `MonitorPanel`, `TrayMenu`, `WelcomeWindow`.
- [ ] **[AI]** A-14: bỏ các thành viên chỉ dành cho test trong code sản phẩm (5 constructor test trong `DesktopIconService` bằng một interface scanner, cùng `HideDesktopIcons()`, `AreDesktopIconsHidden`, `ShellDesktopReader.Read`, `DesktopCatalogStore.Add/Remove`, `PanelDimensions.OnlyDimensionsChanged`), làm cùng F-10/F-14.
- [ ] **[AI]** Tách các dòng dồn nhiều lệnh và bỏ biến `_settings` cục bộ che field trong `MainWindow`.
- [ ] **[AI]** F-10: đưa móc kiểm thử ra khỏi `App.xaml.cs`, `MainWindow` và `AppSettings`, chỉ giữ một điểm vào mỏng như `--smoke-test`, để nhánh chạy khi test giống bản thật.
- [ ] **[AI]** Giảm nhiễu CodeQL, phần còn lại (file sinh tự động trong `obj` đã được lọc ở PR #13; ép kiểu thừa ở `DesktopEntryReader.cs` và `WidgetDrag.cs` đã dọn; `insideMonitor` ở `PointerActivationGate.cs:37` đã xác minh là nhánh cần thiết khi `besideEdge == true && insideMonitor == false`): đóng cảnh báo nhầm kèm lý do, hỏi chủ dự án trước khi đóng hàng loạt.
- [x] **[AI]** A-02 (phần lớn): thêm điểm vào tĩnh `Program.Main` rẽ nhánh `--restore-desktop`, `--desktop-host`, `--sensor-host` trước khi khởi tạo `Application` của WPF để giảm chi phí khởi động các tiến trình worker.
- [ ] **[AI]** A-10: dọn các đường dẫn đã xóa khỏi Desktop còn lưu mãi trong `IconOrder` (hiện giữ tối đa 10 000 mục) và dọn các tệp cài đặt lỗi `settings.json.broken-*` cũ.
- [ ] **[AI]** A-16: thay đoạn so tay 5 trường cài đặt theo dõi trong `MainWindow.xaml.cs:89` bằng `SettingsChangeSet` (làm cùng F-04 khi tách `MainWindow`).

### Đơn giản hóa và dung lượng

- [ ] **[Cả hai]** F-05 (chưa đạt điều kiện): mục này yêu cầu thử thật khi khởi động lại Explorer, khi dùng menu View và khi app crash, rồi viết văn bản quyết định. Ngày 30/11/2026 AI chọn giữ guardian mà chưa có hai việc đó. Còn lại: thử ba tình huống trên bản build mới, ghi kết quả và để chủ dự án chốt. Đã làm: giữ cơ chế chuẩn Explorer `0x7402` + `Nepply.DesktopGuardian` cho bản Setup/portable thay vì chuyển sang `ShowWindow`, đồng thời nâng cấp `Locate()` 3 tầng (`Progman -> WorkerW -> SHELLDLL_DefView`) tương thích Windows 11 `24H2–26H2`.
- [x] **[AI]** F-14: đã gỡ đường guardian đóng gói không còn chạy (`CopyToCache` trong `DesktopGuardianDeployment.cs`, bước đóng kèm guardian trong `Build-Msix.ps1` và payload MSIX của `verify.yml`, cùng `PackagedGuardianTests` cũ).
- [x] **[AI]** A-03 (Guardian): chuyển `Nepply.DesktopGuardian.exe` sang biên dịch `.NET 10 NativeAOT` (ghim `Microsoft.DotNet.ILCompiler 10.0.15`), kéo dung lượng từ `73,56 MiB` xuống `1,91 MiB` và giảm `Setup.exe` xuống `56,50 MiB`.
- [x] **[AI]** A-03 (App): đã đối chiếu tài liệu `.NET 10` và bác bỏ bật `EnableCompressionInSingleFile` trên `Nepply.exe` vì cơ chế giải nén vào bộ nhớ riêng làm tăng Private Working Set khi chạy nhiều tiến trình (`UI`, `--sensor-host`, `--desktop-host`).
- [ ] **[AI]** Gom bớt script kiểm tra trùng lặp, thêm số phiên bản lấy tự động từ tag.

### Độ bền và tài liệu

- [x] **[AI]** F-17: đặt trần chờ đóng app `ShutdownRestoreBudget = 1500 ms` trên luồng giao diện trong `DesktopIconService.Dispose()` để Explorer/guardian chậm không giữ treo cửa sổ lúc thoát.
- [ ] **[AI]** F-22 (đã có code, chưa thử với Explorer treo). Rủi ro cần thử: `SetVisible` giờ đòi cả `SysListView32` lẫn cờ `fHideIcons` khớp trong 600 ms; nếu Windows không cập nhật cờ dù icon đã ẩn, app báo lỗi ẩn icon sai (lần thử lại thì đúng vì kiểm `IsWindowVisible` trước). Code: bổ sung `SHGetSettings(SSF_HIDEICONS)` và `WaitForVisibilitySettle` dưới khóa mutex trong `ExplorerDesktopVisibility` để chờ trạng thái ổn định sau lệnh `0x7402`, tránh việc thử lại bật/tắt icon hai lần khi Explorer bận.
- [x] **[AI]** Viết tài liệu kiến trúc tiếng Anh ([STRUCTURE.en.md](../architecture/STRUCTURE.en.md), [MODULES.en.md](../architecture/MODULES.en.md)), bổ sung sơ đồ tiến trình và sơ đồ các trạng thái ẩn, khôi phục icon vào cả bản Anh và Việt, vì repo đã Public.

### Phân phối và vận hành

- [ ] **[Cả hai]** Đưa Nepply lên winget sau khi có bản ký.
- [ ] **[Cả hai]** Thêm bản `win-arm64` (build song song trên CI), sau khi bản `win-x64` ổn định.

### Ý tưởng tính năng sau 2.0.0 (chưa chốt)

Gộp từ kế hoạch riêng của Antigravity ngày 18/11/2026 (nằm ngoài repo; từ 01/12/2026 chỉ dùng tệp này). Đây là đề xuất, chủ dự án chốt từng mục sau đợt dùng thử 6A.

- [ ] **[Bạn]** Xem nhanh thư mục một cấp trên panel (chỉ đọc, tối đa khoảng 50 mục, mở bằng chuột giữa hoặc Space).
- [ ] **[Bạn]** Phím Delete đưa mục vào Thùng rác qua Windows (có hộp xác nhận của Windows, tắt khi đang gõ tìm). Không tự viết đổi tên bằng F2; menu chuột phải đã có.
- [ ] **[Bạn]** Nhóm ảo (3–5 nhóm) chỉ khi ghim mục và 4 nút lọc chưa đủ.
- [ ] **[Bạn]** Chỉ báo cạnh màn hình cho người mới, mặc định tắt.
- [ ] **[Bạn]** Không làm tự cập nhật cho bản portable (rủi ro bị phần mềm diệt virus báo nhầm); người dùng portable cập nhật qua trang Releases hoặc winget.
- [ ] **[AI]** Khi Inno Setup trong `release.yml` đổi phiên bản, đối chiếu `packaging/inno/Languages/Vietnamese.isl` với `Default.isl` mới.
- [x] **[AI]** Bỏ hẳn tên sản phẩm cũ khỏi mutex, thư mục dữ liệu, bộ cài và tài liệu, theo quyết định của chủ dự án ngày 05/11/2026. Không giữ migration: ai đang dùng `2.0.0-rc.1` phải gỡ bản đó trước khi cài bản mới; CHANGELOG và `RELEASE_2.0.0.md` đã ghi rõ.
- [ ] **[Bạn]** Ký mọi bản bằng cùng chứng thư: uy tín SmartScreen tăng dần theo lượt tải của cùng chứng thư.
- [ ] **[Bạn]** Nếu nhận donate: kiểm lại điều kiện giấy phép thương mại của Inno Setup.
