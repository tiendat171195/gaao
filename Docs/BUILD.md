# Build Android (và iOS) trên Mac (Phase 5.3)

Làm lần lượt từ trên xuống. Lần đầu mất khoảng 1–2 giờ, chủ yếu là chờ tải Unity và chờ build. Những lần sau chỉ còn bước 9 (lấy code mới) và bước 6 (build).

## 0. Cần chuẩn bị

- Mac chạy macOS 12 trở lên (chip Apple M hoặc Intel đều được), ổ đĩa trống khoảng 25 GB, mạng ổn định.
- Điện thoại Android 64-bit (hầu hết máy từ 2017 trở lại đây) + cáp USB cắm được vào Mac.
- Tài khoản Unity (miễn phí) và tài khoản GitHub có quyền đọc repo `tiendat171195/gaao`.

## 1. Cài Git

Mở **Terminal** (Spotlight `⌘ Space`, gõ "Terminal"), chạy:

```bash
git --version
```

- Nếu ra số phiên bản (ví dụ `git version 2.39...`) là có rồi.
- Nếu macOS hỏi cài **Command Line Developer Tools**, bấm **Install**, đợi xong rồi chạy lại lệnh trên. Build Android không cần cài cả Xcode.

## 2. Lấy code về máy

Nên để project ở thư mục **không đồng bộ iCloud**, ví dụ `~/UnityProjects`. Desktop / Documents đang bật iCloud Drive sẽ làm Unity chạy chậm và hay lỗi file.

**Cách A — GitHub Desktop (dễ nhất, nhất là khi repo để private):**

1. Tải tại desktop.github.com, mở lên và đăng nhập GitHub.
2. **File ▸ Clone Repository** ▸ tab **GitHub.com** ▸ chọn `tiendat171195/gaao`.
3. **Local Path** chọn `~/UnityProjects/gaao` ▸ **Clone**.
4. Bấm ô **Current Branch** ở trên ▸ chọn `claude/main` (nằm trong mục *Other branches* / *origin*).

**Cách B — Terminal:**

```bash
mkdir -p ~/UnityProjects && cd ~/UnityProjects
```

```bash
git clone -b claude/main https://github.com/tiendat171195/gaao.git
```

- Nếu Terminal hỏi Username / Password: Username là tên GitHub. Password **không phải** mật khẩu GitHub mà là *Personal Access Token*: GitHub ▸ Settings ▸ Developer settings ▸ Personal access tokens, tạo token có quyền đọc repo `gaao`.
- Thấy rắc rối thì dùng Cách A.

## 3. Cài Unity Hub + Unity 6.3 + module Android

1. Tải **Unity Hub** tại unity.com/download, cài, mở lên, đăng nhập. Chọn giấy phép **Personal** (miễn phí) khi được hỏi.
2. Tab **Installs** ▸ **Install Editor** ▸ chọn bản **Unity 6.3 (LTS)**, tức `6000.3.x`. Project ghi `6000.3.0f1`, nhưng bản `6000.3` nào mới nhất cũng được.
3. Ở bước chọn module, tick:
   - **Android Build Support**, mở ra tick cả **OpenJDK** và **Android SDK & NDK Tools**.
   - (iOS Build Support để sau, khi build iOS.)
4. Tick đồng ý giấy phép Android SDK ▸ **Install**. Bước này tải khoảng 6–8 GB.

Lỡ cài Unity rồi mà chưa có Android: **Installs** ▸ bấm ⚙ ở bản 6.3 ▸ **Add modules** ▸ tick như bước 3.

## 4. Mở project lần đầu

1. Unity Hub ▸ tab **Projects** ▸ **Add** ▸ **Add project from disk** ▸ chọn thư mục `~/UnityProjects/gaao`.
2. Nếu dòng project có cảnh báo phiên bản: bấm vào số phiên bản ▸ chọn bản 6.3 vừa cài ▸ **Continue / Change version**.
3. Mở project. Lần đầu Unity import và tải package (URP, Test Framework, Newtonsoft), mất khoảng **5–15 phút**.
4. Nếu Unity hỏi **Enter Safe Mode?**, nghĩa là code có lỗi compile.
   - Chọn **Enter Safe Mode**.
   - Mở **Window ▸ General ▸ Console**, chụp hoặc copy các dòng đỏ gửi tôi. Tôi chưa chạy được Unity thật nên có thể lỗi ở chỗ này.
5. Nếu Package Manager báo lỗi phiên bản: **Window ▸ Package Manager**, chọn package đó ▸ cài bản được gợi ý.
6. Menu trên cùng ▸ **PawAI ▸ Setup Project**. Nếu hiện hộp thoại bảo khởi động lại Unity thì tắt Unity rồi mở lại project.
   - Setup đặt **Active Input Handling = Input Manager (Old)**: game dùng Input cũ, không cài package Input System.
   - Trong Player Settings sẽ có cảnh báo vàng "The Input Manager is a legacy feature..." — bình thường, bỏ qua.

## 5. Chạy thử trong Unity (nên làm trước khi build)

1. Mở scene `Assets/PawAI/Scenes/Main.unity` (cửa sổ Project, nháy đúp).
2. Cửa sổ **Game** ▸ ô độ phân giải ▸ chọn hoặc thêm **1080x1920 (Portrait)**.
3. Bấm **Play** ▶. Thấy vườn + thú là được. Nút **DEV** ở góc trên trái mở bảng test.
4. Console có lỗi đỏ thì gửi tôi trước rồi mới build.

## 6. Build file APK

Menu **PawAI ▸ Build Android ▸ ...**:

| Lệnh | Dùng khi |
|---|---|
| **Dev (APK)** | Test trên điện thoại: có bảng DEV + quảng cáo giả lập. **Build cái này trước.** |
| **Dev + chạy trên điện thoại (USB)** | Như trên, build xong tự cài + mở game trên điện thoại đang cắm USB (xem bước 7) |
| **Release (APK)** | Bản như phát hành: không có bảng DEV, không có quảng cáo |

- Lệnh tự chuyển project sang Android. Lần đầu Unity import lại toàn bộ cho Android mất khoảng 5–10 phút.
- Lệnh tự đặt:
  - Tên gói `com.tiedee.pawai`, phiên bản `0.6.0`.
  - IL2CPP + ARM64, vì máy Android mới chỉ chạy app 64-bit.
  - Icon app `Assets/PawAI/Art/Icon/PawAI_Icon.png` (thú Gen 1 đeo nơ, render bằng Blender). Muốn đổi icon thì thay file này, giữ nguyên tên, cỡ 1024x1024.
- Lần build đầu mất khoảng **10–20 phút**: IL2CPP dịch code và Gradle tải thư viện. Các lần sau nhanh hơn nhiều.
- Xong thì Finder tự mở `~/UnityProjects/gaao/Builds/Android/PawAI-dev.apk`. Thư mục `Builds/` không bị đưa lên git.
- APK ký bằng khóa debug của Unity: cài thẳng vào máy được, nhưng chưa đưa lên Google Play được.

Muốn làm bằng tay (không dùng menu): **File ▸ Build Profiles** ▸ chọn **Android** ▸ **Switch Platform** ▸ tick **Development Build** ▸ **Build**. Với cách này phải tự đặt **Player Settings ▸ Other Settings**: Scripting Backend = **IL2CPP**, Target Architectures = chỉ **ARM64**.

## 7. Cài vào điện thoại

**Bật chế độ nhà phát triển trên điện thoại (làm 1 lần):**

1. **Cài đặt ▸ Thông tin điện thoại**. Samsung: thêm bước **Thông tin phần mềm**. Chạm **Số hiệu bản tạo / Build number** 7 lần liên tiếp.
   - Xiaomi: chạm **Phiên bản MIUI / HyperOS** 7 lần.
2. **Cài đặt ▸ Tùy chọn nhà phát triển** ▸ bật **Gỡ lỗi USB / USB debugging**.
   - Xiaomi: bật thêm **Cài đặt qua USB**.
3. Cắm cáp vào Mac. Điện thoại hỏi "Cho phép gỡ lỗi USB?" ▸ tick "Luôn cho phép" ▸ **Cho phép**.

**Rồi chọn 1 trong 3 cách:**

- **Cách 1 (dễ nhất):** menu **PawAI ▸ Build Android ▸ Dev + chạy trên điện thoại (USB)**. Unity tự cài và mở game.
- **Cách 2:** gửi file `PawAI-dev.apk` sang điện thoại (Google Drive, Telegram, Zalo...), mở file trên điện thoại ▸ cho phép **cài ứng dụng không rõ nguồn gốc** ▸ **Cài đặt**.
- **Cách 3 (Terminal):** dùng `adb` có sẵn trong Unity.

  ```bash
  ADB="$(ls -d /Applications/Unity/Hub/Editor/6000.3*/PlaybackEngines/AndroidPlayer/SDK/platform-tools | tail -1)/adb"
  ```

  ```bash
  "$ADB" devices
  ```

  ```bash
  "$ADB" install -r ~/UnityProjects/gaao/Builds/Android/PawAI-dev.apk
  ```

  Lệnh `devices` phải ra 1 dòng có chữ `device`. Nếu ra `unauthorized` thì xem lại điện thoại và bấm **Cho phép**.

## 8. Thử gì trên điện thoại

- [ ] Mở game: vườn màn dọc, thấy thú Gen 1, không phải khối vuông tạm. Thú hồng tím = lỗi shader: bấm **DEV** ▸ **URP Lit**, báo tôi.
- [ ] Chạm đất thú chạy tới; kéo đất để kéo camera; kéo thú để dắt; kéo táo từ khay ở chòi ăn để cho ăn.
- [ ] Nút **DEV** bấm được. Dòng "Hình: ... fps" ở mục cuối bảng DEV: ghi lại số fps gửi tôi (mục tiêu 60, thấp hơn 30 là phải tối ưu).
- [ ] Quầy hàng: mua bánh, xem quảng cáo giả 3 giây, mua phụ kiện / trang trí. Có tiếng "ting".
- [ ] Nút chân mèo ▸ **Đấu trường**: sảnh có 2 thẻ 1vs1 và Leo tháp, bấm thẻ nào vào đúng thẻ đó.
- [ ] Vuốt tắt hẳn app (đóng khỏi đa nhiệm) rồi mở lại: thú, Coin, đồ đã mua vẫn còn.

## 9. Lần sau lấy code mới

- GitHub Desktop: **Fetch origin** ▸ **Pull origin**.
- Terminal:

  ```bash
  cd ~/UnityProjects/gaao && git pull
  ```

Rồi quay lại Unity, đợi nó tự compile và build lại (bước 6).

**Font + icon của game:** icon màu nằm ở `Assets/PawAI/Resources/UI/Icons/*.png` (dựng bằng `Tools/Icons`), Unity tự nhập lúc mở project. 2 file `Assets/PawAI/Resources/Fonts/PawAI-Body.ttf` + `PawAI-Title.ttf` đi kèm code (không cần cài gì). Muốn đổi / dựng lại font (thêm ký tự): xem `Tools/Fonts/build_fonts.py` (cần Python + `fonttools`), giấy phép ở `Docs/FONT_LICENSES.md`. Nếu Console báo "Chưa có font Fonts/PawAI-Body" thì kiểm 2 file đó có trong Unity chưa (Assets ▸ Reimport).

Nên commit + push các file Unity tự sinh sau lần mở đầu (các file `.meta`, `ProjectSettings/`, `Assets/PawAI/Settings/`, scene `Main.unity`, `LitBase.mat`). Lần sau mở nhanh hơn, và tôi xem được cài đặt project của bạn. GitHub Desktop: gõ tóm tắt ▸ **Commit to claude/main** ▸ **Push origin**.

## 10. Lỗi hay gặp

| Hiện tượng | Cách xử lý |
|---|---|
| Hộp thoại "Unity này chưa cài Android Build Support" | Làm bước 3 phần "Add modules" |
| Hộp thoại "Chưa chạy menu PawAI ▸ Setup Project" | Chạy **PawAI ▸ Setup Project** (bước 4.6) rồi build lại |
| Lỗi đỏ có chữ JDK / SDK / NDK / Gradle not found | **Unity ▸ Settings ▸ External Tools**: tick hết các ô "... installed with Unity (recommended)" |
| Build lỗi Gradle (Could not resolve / timeout) | Kiểm tra mạng (lần đầu Gradle phải tải thư viện) rồi build lại. Vẫn lỗi thì gửi tôi |
| Điện thoại báo "Không cài được ứng dụng" | Gỡ bản PawAI cũ trên máy rồi cài lại. Máy quá cũ (32-bit) thì không chạy được bản ARM64 |
| Game mở rồi tắt ngay | Cắm USB, chạy `"$ADB" logcat -s Unity` (xem bước 7, cách 3), mở game lại, copy các dòng in ra gửi tôi |
| Console đỏ "You are trying to read Input using the UnityEngine.Input class..." hoặc Player Settings đỏ "Active Input Handling is invalid" | Chạy **PawAI ▸ Setup Project** rồi khởi động lại Unity (Setup đặt lại Input Manager (Old)) |
| Thú là khối vuông tròn | Model Gen 1 chưa nạp được: trong Unity chuột phải `Assets/PawAI/Resources/Pets/Gen1` ▸ **Reimport**, build lại |
| Console đỏ `'Texture2D' does not contain a definition for 'LoadImage'` / `'EncodeToPNG'` (`PetPhotos.cs`) | Thiếu module có sẵn **Image Conversion**. Bản code mới đã thêm `com.unity.modules.imageconversion` vào `Packages/manifest.json`: pull code, quay lại Unity chờ nạp gói xong là hết. Tự bật cũng được: **Window ▸ Package Manager ▸ Built-in ▸ Image Conversion ▸ Enable** |

## 11. Gửi lỗi cho tôi thế nào

- Lỗi trong Unity: cửa sổ **Console** ▸ bấm dòng đỏ ▸ copy cả đoạn chữ bên dưới (stack trace).
- Lỗi trên điện thoại: chụp màn hình + log `adb logcat -s Unity` (xem bảng ở bước 10).
- Ghi kèm: tên máy Android, phiên bản Android, bản Unity (`6000.3.x`), Mac chip M hay Intel.

## 12. Build iOS (làm sau khi Android đã chạy)

**Cần thêm (làm 1 lần):**

- **Xcode:** cài từ App Store, miễn phí, khoảng 10 GB.
  - Mở Xcode 1 lần cho nó cài nốt thành phần.
  - **Xcode ▸ Settings ▸ Accounts ▸ +** ▸ đăng nhập Apple ID. Apple ID thường cũng được.
- **Module iOS Build Support** trong Unity Hub: Installs ▸ ⚙ ở bản 6.3 ▸ Add modules.
- **iPhone + cáp:**
  - Cắm iPhone vào Mac, bấm **Tin cậy** trên iPhone.
  - iOS 16 trở lên: bật **Cài đặt ▸ Quyền riêng tư & Bảo mật ▸ Chế độ nhà phát triển**, rồi khởi động lại iPhone. Mục này chỉ hiện sau khi đã cắm vào Mac có Xcode.

**Các bước:**

1. Unity: menu **PawAI ▸ Build iOS ▸ Dev (project Xcode)**. Lần đầu chuyển nền tảng + build mất khoảng 5–20 phút. Xong thì Finder mở thư mục `Builds/iOS/PawAI-dev`.
2. Nháy đúp file `Unity-iPhone.xcodeproj` trong thư mục đó để mở bằng Xcode.
3. Cột trái chọn **Unity-iPhone** (trên cùng) ▸ target **Unity-iPhone** ▸ tab **Signing & Capabilities**:
   - Tick **Automatically manage signing**.
   - **Team**: chọn Apple ID của bạn (*Personal Team*).
4. Ô thiết bị trên cùng chọn iPhone của bạn ▸ bấm **▶ (Run)**.
5. Lần đầu iPhone báo *Untrusted Developer*:
   - **Cài đặt ▸ Cài đặt chung ▸ VPN & Quản lý thiết bị** ▸ chọn Apple ID của bạn ▸ **Tin cậy**.
   - Mở lại app.

**Lưu ý Apple ID miễn phí:**

- App tự hết hạn sau 7 ngày. Bấm Run lại là cài lại được.
- Tối đa 3 app cùng lúc.
- Muốn TestFlight / App Store thì cần Apple Developer Program (99 USD/năm).

| Lỗi trong Xcode | Cách xử lý |
|---|---|
| *Signing for "Unity-iPhone" requires a development team* | Làm bước 3 (chọn Team) |
| *Failed to register bundle identifier* / *com.tiedee.pawai is not available* | Bundle ID đã có người dùng. Tạm đổi **Bundle Identifier** ở tab Signing (đổi trong Xcode sẽ mất ở lần build sau). Muốn đổi hẳn thì báo tôi sửa `PackageName` trong `PawAIBuild.cs` |
| *Developer Mode disabled* | Bật Chế độ nhà phát triển trên iPhone (phần "Cần thêm" ở trên) |
| *Could not launch* / *device is locked* | Mở khóa iPhone rồi bấm Run lại |

## 13. Thông báo nhắc chăm bé (thử trên điện thoại)

Lần đầu pull bản có thông báo, Unity tự tải package **Mobile Notifications 2.5.0** (khai báo trong `Packages/manifest.json`). Sau đó chạy lại **PawAI ▸ Setup Project** một lần để đăng ký icon dấu chân cho thông báo Android. Menu build cũng tự làm bước này.

**Cách thử:**

1. Build bản **Dev**, mở game, chơi khoảng 90 giây trong vườn. Thẻ **"Bật thông báo?"** hiện ra ▸ **Bật thông báo**.
2. Android 13 trở lên / iPhone: máy hỏi quyền gửi thông báo ▸ **Cho phép**.
3. Nút **DEV** ▸ mục **Thông báo** ▸ **Thử sau 10 giây**, rồi về màn hình chính ngay. 10 giây sau phải có thông báo "Kem đói rồi!".
4. Cũng ở mục đó, có danh sách lịch sẽ hẹn nếu ẩn app bây giờ (đói, buồn ngủ, bẩn, mệt, ốm...). Muốn xem nhanh: tua giờ ở bảng DEV rồi ẩn app.

| Thấy gì | Cách xử lý |
|---|---|
| Không thấy thẻ "Bật thông báo?" | Thẻ chỉ hiện 1 lần và chỉ trên điện thoại. Bảng DEV ▸ **Hỏi lại từ đầu**, hoặc nút chân mèo ▸ **Cài đặt** ▸ **Nhắc chăm bé** |
| Bấm bật mà máy báo đang chặn | Nút chân mèo ▸ **Cài đặt** ▸ bật lại **Nhắc chăm bé** ▸ **Mở Cài đặt** ▸ cho PawAI gửi thông báo |
| Android hiện ô vuông trắng thay vì dấu chân | Chưa chạy **PawAI ▸ Setup Project** sau khi pull: chạy lại rồi build lại |
| Thông báo đến trễ vài phút | Bình thường: Android gộp báo thức để tiết kiệm pin |

## 14. Máy chủ riêng (không bắt buộc)

Game chưa có địa chỉ máy chủ thì chơi **offline như trước**: PvP với người chơi ảo ngay trên máy, Elo tính trên máy. Muốn có tài khoản + sao lưu + mã chuyển máy + PvP với người thật thì chạy máy chủ riêng. Hướng dẫn đầy đủ: `Server/README.md`.

**Thử nhanh với máy Mac trong nhà** (chỉ bản Dev, điện thoại cùng Wi-Fi với Mac):

1. Cài .NET 8:

   ```bash
   brew install --cask dotnet-sdk
   ```

2. Chạy máy chủ:

   ```bash
   cd gaao/Server/PawAI.Server
   ```

   ```bash
   dotnet run
   ```

3. Xem IP của Mac (ví dụ `192.168.1.10`):

   ```bash
   ipconfig getifaddr en0
   ```

4. Trên điện thoại (bản Dev): nút **DEV** ▸ mục **Máy chủ** ▸ gõ `192.168.1.10:5080` ▸ **Lưu**. Tắt hẳn game rồi mở lại.
5. Nút chân mèo ▸ **Cài đặt**: cuối thẻ thấy dòng "Tài khoản: ... · đã nối máy chủ" là được. **Đấu trường ▸ Tìm trận**: 2 máy sẽ tìm thấy nhau; chỉ có 1 máy thì sau vài giây gặp người chơi ảo (chạy trên máy chủ).

**Máy chủ thật** (VPS + tên miền + HTTPS): làm theo `Server/README.md` mục 3. Xong thì ghi `https://tên-miền` vào `Assets/PawAI/Resources/PawAIServer.txt` rồi build lại. Bản Release chỉ nối được `https://`.

| Thấy gì | Cách xử lý |
|---|---|
| Cài đặt: "chưa nối được" | Mac và điện thoại phải cùng Wi-Fi, máy chủ phải đang chạy. Thử mở `http://192.168.1.10:5080/` bằng trình duyệt trên điện thoại. Bảng DEV ▸ **Nối lại máy chủ** |
| macOS hỏi có cho `dotnet` nhận kết nối không | Bấm **Cho phép**. Lỡ từ chối: **Cài đặt hệ thống ▸ Mạng ▸ Tường lửa ▸ Tùy chọn** ▸ cho `dotnet` |
| "Bản game cũ, hãy cập nhật để đấu PvP" | Máy chủ và game khác phiên bản giao thức: pull code mới cho cả hai, build lại |

## 15. Đưa lên Google Play (bản thử nội bộ)

Làm khi bản APK đã chạy ổn trên điện thoại. Google Play không nhận APK ký bằng debug keystore. Phải build **AAB** ký bằng **khóa tải lên (upload key)** của bạn.

**Trước lần tải lên đầu tiên:**

- **Tên gói** đã chốt là `com.tiedee.pawai` (hằng `PackageName` trong `Assets/PawAI/Editor/PawAIBuild.cs`).
  - Tên gói cố định vĩnh viễn sau lần tải lên đầu.
  - Google Play báo tên đã có người dùng thì báo tôi đổi.
- **Tài khoản nhà phát triển Google Play:** phí 25 USD một lần, phải xác minh danh tính.
  - Bản thử nội bộ (tối đa 100 người, qua email) dùng được ngay.
  - Tài khoản cá nhân mới: muốn phát hành công khai, Google thường yêu cầu thử kín với ít nhất 12 người trong 14 ngày. Play Console sẽ báo đúng yêu cầu hiện hành.

**1. Tạo khóa tải lên (1 lần duy nhất):**

1. Unity: **Edit ▸ Project Settings ▸ Player** ▸ tab Android (hình robot) ▸ **Publishing Settings** ▸ **Keystore Manager...**
2. **Keystore... ▸ Create New ▸ Anywhere...** ▸ lưu **ngoài** thư mục repo, ví dụ `~/PawAIKeys/pawai-upload.keystore`. Đặt mật khẩu.
3. Mục **New Key Values:**
   - Alias `pawai`, đặt mật khẩu (có thể trùng mật khẩu ở bước 2).
   - Validity 50 năm. First and Last Name: tên bạn. Country Code: `VN`.
   - Bấm **Add Key**. Unity hỏi có dùng làm khóa của project không: **Yes**.
4. **Sao lưu file `.keystore` + 2 mật khẩu** vào chỗ an toàn (trình quản lý mật khẩu, ổ đĩa riêng). Repo đã chặn file `.keystore` / `.jks` khỏi git.
   - Lỡ mất khóa thì xin Google Play đặt lại khóa tải lên được, nhưng mất vài ngày.

**2. Mỗi lần mở Unity để build bản lên Play:** Publishing Settings ▸ **Custom Keystore**:

- **Password**: mật khẩu khóa.
- **Project Key ▸ Alias**: chọn `pawai`, rồi nhập **Password** của alias.

Unity không lưu 2 mật khẩu này, tắt Unity là phải nhập lại.

**3. Build:** menu **PawAI ▸ Build Android ▸ Release (AAB, Google Play)**.

- Ra file `Builds/Android/PawAI-0.6.0-<số build>.aab`.
- Số build tự tăng theo thời gian, nên mỗi lần tải lên luôn lớn hơn lần trước.
- Thiếu khóa hoặc mật khẩu thì menu báo lỗi và mở sẵn Publishing Settings.

**4. Tải lên Play Console:**

1. [play.google.com/console](https://play.google.com/console) ▸ **Create app**: tên PawAI, ngôn ngữ Tiếng Việt, Game, Free.
2. **Test and release ▸ Testing ▸ Internal testing** ▸ tab **Testers**: tạo danh sách email người thử.
3. **Create new release:**
   - Play App Signing: để Google tạo và giữ khóa ký app, đây là mặc định. Bạn chỉ giữ khóa tải lên.
   - Kéo file `.aab` vào ▸ **Next** ▸ **Save and publish**.
4. Gửi **link tham gia** (tab Testers) cho người thử. Họ mở link trên điện thoại ▸ chấp nhận ▸ cài từ Play Store.
5. Play Console sẽ đòi khai một số mục (chính sách quyền riêng tư, an toàn dữ liệu, độ tuổi, quảng cáo). Với game hiện tại:
   - **Không có quảng cáo thật:** bản Release chưa có SDK quảng cáo.
   - **Không thu thông tin cá nhân.**
   - **Có máy chủ riêng thì khai thêm:** mã người chơi ngẫu nhiên + dữ liệu game sao lưu.

| Lỗi | Cách xử lý |
|---|---|
| *Package name already exists* | Tên gói đã có người dùng: đổi `PackageName` (xem phần đầu mục này) rồi build lại |
| *You uploaded an APK or Android App Bundle that is signed in debug mode* | Build bằng menu **Release (AAB, Google Play)**, không dùng Release (APK) |
| *Version code has already been used* | Build lại (số build tự tăng theo phút) |
| *Target API level too low* | Unity Hub ▸ Installs ▸ bản 6.3 ▸ Add modules: cập nhật Android SDK. Player ▸ Other Settings ▸ **Target API Level**: Automatic (highest installed) |
| Mất mật khẩu khóa | Không lấy lại được. Play Console ▸ App integrity ▸ Upload key ▸ **Request upload key reset** |

## 16. Bộ não AI trên máy (plugin LLMUnity)

Plugin để bé **tự nghĩ bằng 1 LLM nhỏ chạy ngay trên điện thoại** (viết nhật ký bằng lời của mình, nghĩ câu nói, nghĩ chiến thuật). Model chạy trên máy, không gửi gì lên mạng. Thiếu plugin thì game vẫn chạy (bé có đủ tính nết, thói quen, kỷ niệm, tự đánh), chỉ không tự nghĩ được.

**1. Plugin đã ghi sẵn trong `Packages/manifest.json` (từ 12/12/2026):**

1. Dòng `"ai.undream.llm": "https://github.com/undreamai/LLMUnity.git#v3.0.3"` (khóa đúng bản v3.0.3 mà code viết theo). Pull về, mở Unity là Unity tự tải gói (cần mạng, cần có `git` trên máy).
2. Trước đây đã cài tay qua Package Manager: lúc pull, Git có thể báo xung đột ở `Packages/manifest.json`. Cách tránh: trước khi pull, bỏ thay đổi trên máy bằng `git checkout -- Packages/manifest.json`, rồi pull và mở Unity. Lỡ xung đột giữa lúc merge thì lấy bản trên nhánh: `git checkout --theirs Packages/manifest.json`, `git add Packages/manifest.json`, rồi hoàn tất merge. Xóa `Packages/packages-lock.json` nếu Unity báo lỗi gói.
   - Plugin có thể tải thêm thư viện chạy model (llama.cpp) lúc mở lần đầu: chờ Unity báo xong.
   - Cài tay (máy khác / nhánh cũ): Window ▸ Package Manager ▸ **+** ▸ Install package from git URL ▸ dán link trên.
3. Unity tự bật define `PAWAI_LLM` cho assembly `PawAI.Mind.Llama` (khi gói `ai.undream.llm` từ bản 3.0.0).
   - Bấm Play, Console phải ghi `[PawAI] Bộ não AI của bé: chưa tải model`.
   - Nếu ghi `bản game này chưa gắn bộ chạy AI` là plugin chưa vào: kiểm Package Manager có **LLM for Unity**, rồi **Assets ▸ Reimport All**.
4. Android: menu PawAI ▸ Build đã đặt sẵn **IL2CPP + ARM64** (plugin cần). iOS: build như mục 12 (chưa thử trên iPhone).

**Lỗi đỏ "Unable to load DLL 'libllamalib_android'" / "LLM failed to start" trên điện thoại:**

- Nghĩa là bản build **thiếu thư viện chạy AI**. LLMUnity tải thư viện này (LlamaLib) **lúc mở Unity**, vào `Assets/StreamingAssets/LlamaLib-...`. Lúc build nó chỉ chuyển file đã có vào bản build; chưa tải xong thì bỏ qua, không báo gì.
- Cách sửa:
  1. Đóng Unity, mở lại project, chờ vài phút cho LLMUnity tải xong (cần mạng, vài trăm MB).
  2. Menu **PawAI ▸ Bộ não AI ▸ Kiểm tra thư viện AI**: phải báo "Đã có thư viện chạy AI cho Android".
  3. Build lại. Từ bản này, menu build tự kiểm: thiếu thư viện thì hỏi trước khi build; build xong mở APK / AAB xem có `libllamalib_android.so` không (Console ghi "Bản build có thư viện AI ✓").
- Trên máy, model lỗi thì bé tự dùng bộ não thường, game vẫn chạy. Build lại xong: Cài đặt ▸ Bộ não AI của bé ▸ **Thử nạp lại model** (không cần tải lại model).

**2. Model tự tải trong game (Phase 18, không cần bấm):**

- Mở game có **Wi-Fi** là bé tự tải model (khoảng 550 MB; máy cần từ 3,5 GB RAM). Dưới tên bé hiện chip "Đang tải bộ não AI X%". Tải xong game báo "Tải xong bộ não AI!" và bé tự nghĩ bằng AI luôn.
- Rời Wi-Fi giữa chừng: tạm dừng, có Wi-Fi lại tự tải tiếp từ chỗ dừng (tắt app cũng vậy). Lỗi mạng: tự thử lại sau 20 giây, 1, 3, 10 phút.
- Muốn tải bằng 4G / 5G: Cài đặt ▸ **Bộ não AI của bé** ▸ **Tải bằng 4G / 5G** (mặc định tắt). Không muốn tải: tắt bộ não AI ở đó.
- File nằm ở `<persistentDataPath>/models/` (Console in `persistentDataPath` lúc mở game, dòng "file lưu: .../save").
- Thử nhanh trong Editor không cần tải lại: chép file `.gguf` (đúng tên trong danh mục `LocalModels.Catalog`, vd `Qwen3.5-0.8B-Q4_K_M.gguf`) vào thư mục `models` đó rồi bấm Play.

**3. Thử:**

- Bảng DEV ▸ Đời sống ▸ **Viết nhật ký**, rồi DEV ▸ Bộ não ▸ **Ngẫm lại**. Chờ (lần đầu nạp model mất vài giây, ngẫm lại 1–3 phút trên máy tầm trung) → sổ tay ▸ Nhật ký có trang viết lại.
- DEV ▸ **Nghĩ câu nói** rồi chạm bé vài lần: câu bé nói là câu AI nghĩ sẵn.
- Log cần gửi tôi: các dòng `[PawAI] Bộ não`, `Bé ngẫm lại`, `Tải model`, `Bộ não AI trên máy lỗi`.

**4. Trước khi phát hành (bắt buộc):**

- **Giấy phép:** đọc giấy phép từng model ở trang model trên Hugging Face (đường link `License` trong `LocalModels.Catalog`). Ghi công LLMUnity (Apache-2.0) + llama.cpp (MIT) ở phần giấy phép của game.
- **Đường link model:** link Qwen 2.5 0.5B chưa kiểm (sandbox không vào được Hugging Face). Bản phát hành nên đặt file model trên máy chủ / CDN của bạn (link Hugging Face có thể đổi), sửa `Url` trong `LocalModels.Catalog`.
- **Google Play — nội dung do AI tạo:** game có câu / nhật ký do AI viết thì Google Play yêu cầu có cách để người chơi **báo nội dung không phù hợp**. Chưa có nút này: làm trước khi đưa bản có AI lên Play.
- **An toàn dữ liệu:** AI chạy trên máy, không thu thập gì. Lúc tải model, máy chủ chứa file (Hugging Face hoặc CDN của bạn) thấy địa chỉ IP như mọi lần tải file.
- Thử trên máy yếu nhất bạn định hỗ trợ: tốc độ, nóng máy, RAM (Android hay tắt app nền giữ nhiều RAM).

## 17. Thú theo loài + model đẹp (Phase 19)

- Không cần cài gì thêm: thú các loài dựng bằng code từ bản vẽ kỹ thuật. Thử bằng bảng DEV ▸ Loài thú (xem `Docs/PROGRESS.md` mục "Thử Phase 19").
- Đem model gen 3D vào: làm theo `Docs/SPECIES_SPEC.md` mục 3 — FBX đặt ở `Assets/PawAI/Resources/Pets/Species/<Loài>_<biến thể>.fbx`, thiết lập nhập **Scale Factor 1 + Bake Axis Conversion**.
- Tự xuất lại FBX khuôn / ảnh xem trước cần Blender 4.x + .NET 8 (lệnh ở `Docs/SPECIES_SPEC.md` mục 12). Trên Linux không màn hình: `sudo apt-get install -y libegl1 libgl1`.

## 18. Thân da liền + chuyển động riêng + tập tính vườn (Phase 20)

- Không cần cài gì thêm: 5 loài Mèo, Hổ, Chim, Rắn, Rồng tự dựng thân da liền bằng code lúc mở game (shader `PawAI/CreatureSkin` nằm trong `Resources/Shaders`
  nên tự vào bản build). Assembly `PawAI.Garden` / `PawAI.Garden.View` nay tham chiếu `PawAI.Battle` (đọc bộ chiêu để bé khoe kỹ năng trong vườn) — Unity tự nhận.
- Thú hồng tím / không thấy thân: bảng DEV ▸ Loài thú ▸ **Thân da liền: TẮT** để về model ghép khối Phase 19, rồi gửi tôi Console (dòng lỗi shader `CreatureSkin`).
- Thử trên máy yếu: thân da liền mỗi con ~5.000–13.000 đỉnh, dựng 1 lần rồi giữ trong bộ nhớ đệm; nếu mở vườn / vào trận bị khựng lâu, gửi tôi số fps + máy.
- Xem trước bằng ảnh (không cần Unity): lệnh ở `Docs/SPECIES_SPEC.md` mục 12 (`--sculpt`, `--motion`, Blender).

## 19. Vườn 3D + hồ sâu + tắm thật (Phase 21)

- Không cần cài gì thêm: vườn (địa hình, hồ, suối, cây, cỏ, nhà...) dựng bằng code lúc vào game. 6 shader `PawAI/Terrain`, `Scenery`, `Foliage`, `Grass`, `Water`, `Sky`
  nằm trong `Resources/Shaders` nên tự vào bản build. Lần đầu mở project, Unity biên dịch shader mới hơi lâu.
- Vườn dựng 1 lần lúc vào game. Phần dựng lưới bằng C# mất ~1,8 giây trong container của tôi (trong game chia ra nhiều luồng). Cả vườn ~230.000 tam giác
  (mặt đất 31.000, gỗ / đá / mái 113.000, cỏ + hoa 74.000, lá 10.000). Console ghi `[PawAI] Cảnh vườn 3D dựng xong trong … ms`: máy giật hoặc mở vườn lâu thì gửi tôi
  dòng này + số fps + tên máy.
- Vườn hồng tím / đen / không thấy cảnh: bảng DEV ▸ **Vườn 3D + tắm hồ** ▸ **Vườn khối cũ: BẬT**, đóng hẳn app rồi mở lại (vườn phẳng như cũ), gửi tôi Console
  (dòng lỗi shader). Thiếu shader hoặc dựng lỗi thì game cũng tự về vườn khối cũ.
- Model cảnh vật đẹp (tool AI): làm theo `Docs/GARDEN_SPEC.md`. FBX đúng tên ô đặt vào `Assets/PawAI/Resources/Garden/Models/` (tự tạo thư mục), Inspector ▸ tab Model:
  Scale Factor `1`, Convert Units ✓, **Bake Axis Conversion ✓**, **Read/Write ✓** ▸ Apply. Lệnh đưa model về chuẩn cần Blender 4.x; trên Mac gọi
  `/Applications/Blender.app/Contents/MacOS/Blender` thay cho `blender`. FBX khuôn ở `Tools/Blender/garden_templates/` không vào bản build.
- **Khăn lau sau tắm (26/12), cần xem trên máy thật:** bảng DEV ▸ tắm ▸ cho bé ướt rồi xoa lên lưng.
  1. Console không có dòng `Thiếu shader PawAI/Towel`. Có dòng đó thì khăn vẫn hiện nhưng trắng trơn: gửi tôi lỗi shader.
  2. Khăn ôm lưng, không có lông hay da đâm qua mặt khăn (thử cả Baby và Adult), khăn không lọt vào đầu.
     Từ 02/01/2027 khăn to hơn: phải choàng từ mông tới vai, phủ 2 bên hông, không tụt về phía đuôi khi bé ngồi. Bé lông kem / cam dùng khăn xanh, bé lông xanh / tím dùng khăn vàng.
  3. Mép khăn tơi bông mềm, không thấy từng lớp tách rời khi phóng gần.
  4. fps lúc đang xoa: vải chỉ tính lúc khăn đang hiện. Tụt rõ thì gửi tôi tên máy, tôi giảm số hạt vải.
  5. Khăn ấm (27/12): cho bé ốm rồi chạm vào bé, cả lúc đứng lẫn lúc ngủ đắp chăn. Khăn cam đào ôm lưng (hoặc nằm trên mặt chăn), chà rồi tự cất, có hơi ấm mỏng, ban đêm hơi không sáng chói.
  6. Chăn (27/12): cho bé ốm rồi cho ngủ (bảng DEV ▸ Ngủ ở: Cỏ, Cây, Ghế, Chòi). Khoảng 2 giây sau khi nằm, chăn rơi xuống phủ thân, chừa đầu, không có lông đâm qua. Chờ bé trở mình (24–45 giây): chăn rủ lại theo dáng mới. Trong chòi và trên ghế: mép chăn không đâm qua vách, lưng tựa. fps lúc chăn đang rủ (vài giây đầu) và lúc đã yên.

## 20. Album ảnh + quyền chụp / lưu ảnh (GDD G84)

Không cần cài gì thêm. Bước build tự thêm quyền (`Editor/GalleryManifest.cs`, `Editor/GalleryPlist.cs`):

| Quyền | Máy | Hỏi người chơi? | Để làm gì |
|---|---|---|---|
| `DETECT_SCREEN_CAPTURE` | Android 14 trở lên | Không, tự có lúc cài | Biết vừa chụp màn hình |
| `WRITE_EXTERNAL_STORAGE` (`maxSdkVersion=28`) | Android 9 trở xuống | Hỏi 1 lần khi lưu tấm đầu | Lưu ảnh đi dạo ra máy |
| `NSPhotoLibraryAddUsageDescription` | iOS | Hỏi 1 lần, chỉ quyền thêm ảnh | Lưu ảnh đi dạo ra máy |

Game không xin quyền đọc thư viện ảnh trên cả 2 hệ máy. Từ chối quyền thì album trong game vẫn chạy.

**Thử trong Editor:** F12 = vừa chụp màn hình; Shift + F12 = giả lập Android 13 trở xuống (hiện dải hỏi).

**Thử trên điện thoại Android:**

- [ ] `"$ADB" shell dumpsys package com.tiedee.pawai | grep DETECT_SCREEN_CAPTURE` ra dòng có `granted=true` (Android 14 trở lên).
- [ ] Android 14 trở lên: chụp bằng nút nguồn + giảm âm → có dòng "Đã cất ảnh vào album". Thử cả vuốt 3 ngón / vuốt cạnh tay của hãng: tài liệu Android chỉ bảo đảm tổ hợp phím cứng.
- [ ] Android 13 trở xuống: chụp màn hình → hiện dải hỏi. Tấm trong album là khung hình lúc máy báo, có thể trễ 1–2 giây.
- [ ] Đi dạo ▸ Chụp ảnh khi **Lưu ảnh đi dạo ra máy** bật rồi tắt: bật thì có trong thư viện (album PawAI), tắt thì chỉ có trong album game.
- [ ] Ghi chú tiếng Việt có dấu: bàn phím không che thẻ, lưu xong mở lại game vẫn còn.
- [ ] Xóa ảnh ▸ Hoàn tác, và xóa rồi đợi quá 10 giây.
- [ ] Chụp màn hình lúc đang đánh: xem có khựng khung hình không.

## 21. Bé ngủ ngoài vườn (GDD G85)

Bảng DEV có 4 nút cho bé ngủ ngay ở **Cỏ / Cây / Ghế / Chòi**.

- [ ] Trên cỏ: bé xoay một vòng rồi nằm, thân sát đất, không lún, không hở, không nằm đè lên hoa hay đá.
- [ ] Trên ghế gỗ: nhảy lên, nằm gọn trên mặt ghế, dậy thì nhảy xuống đất, không kẹt.
- [ ] Chạm 2 lần vào mái / vách chòi lúc bé đang ngủ ngoài vườn: bé dậy, vào chòi ngủ tiếp. Xoay máy vài hướng rồi thử lại.
- [ ] Trong chòi: thấy trọn thân bé nằm trên nệm, không lún, không lơ lửng; lúc nhảy vào đầu không xuyên xà cửa.
- [ ] Chạm 1 lần vào chòi lúc bé ngủ: bé vẫn ngủ. Chạm vào bé 2 lượt: bé dậy.
- [ ] Trời mưa lúc bé ngủ trên cỏ: bé dậy sang gốc cây hoặc trước cửa chòi.
- [ ] Tắt game lúc bé ngủ ngoài vườn, mở lại: bé vẫn nằm đúng chỗ đó.

## 22. Cổng thi đấu và hình nộm (GDD G87)

- [ ] Chạm vào cột, xà, huy hiệu 2 kiếm, lòng cổng, chậu lửa: đều mở 2 ô 1vs1 và Leo tháp. Bấm từng ô vào được, đóng bản đồ tháp thì về lại 2 ô.
- [ ] Lửa và màn sáng của cổng không quá chói khi có Bloom, buổi tối cũng vậy.
- [ ] Chạm hình nộm: bé chạy ra, đứng yên rồi mới chồm lên cào, móng chạm vào hình nộm. Không mở đấu trường.
- [ ] Bé Adult: chạm vài lần phải thấy bé khoe chiêu của hệ mình vào hình nộm.

## 23. Màn chọn 4 mẫu mèo (GDD G88)

Xem nhanh: bảng DEV ▸ **Màn chọn 4 mèo (thay bé này)**. Bé đang nuôi bị thay, nên thử trên máy test. Xem đúng luồng người mới: bảng DEV ▸ tab **Máy** ▸ **Xóa hết, chơi lại từ đầu**.

**Nút xóa hết** (chỉ Editor / bản Dev): xóa bé, Coin, Ngọc, đá, túi đồ, vườn, tiến độ, album trong game, cài đặt, tài khoản khách trên máy. Giữ lại bộ não AI đã tải, ảnh trong thư viện máy, địa chỉ máy chủ gõ tay. Tài khoản cũ trên máy chủ vẫn còn, máy chủ tạo tài khoản khách mới.

- [ ] Android: bấm **Xóa hết** thì app tự tắt rồi tự mở lại, vào thẳng màn chọn mèo, Coin về như mới. Nếu app không tự mở lại thì mở tay, dữ liệu vẫn được xóa. Trong Editor: tự dừng rồi tự Play lại. iPhone: app tắt, mở lại bằng tay.
- [ ] Sau khi xóa: bộ não AI không phải tải lại (bảng DEV ▸ Vườn ▸ bộ não AI). Lỗi thì xem dòng "Xóa hết: còn sót" ở nút Lỗi.

- [ ] Mở game lần đầu: màn chọn hiện ngay, 4 ô đều có hình bé, không ô nào trống hay đen. Lông không bị trong suốt nhìn thấy giấy phía sau.
- [ ] Chạm từng ô: bé lên khung to, nhún 1 cái. Kéo ngang: bé xoay theo ngón tay, quay ngang vẫn lọt khung.
- [ ] 4 bé đầu tiên có 4 dáng tai khác nhau. Bé tai cụp: chỗ gập tròn, mép tai không răng cưa, cả ngoài vườn lúc nhỏ và lúc lớn.
- [ ] Chọn bé này: vườn hiện lại đúng giờ trong ngày, trứng có đốm màu lông của bé, nở ra đúng bé đã chọn.
- [ ] Tắt hẳn app ở màn chọn, mở lại: vẫn 4 bé cũ.
- [ ] Buổi tối vào màn chọn: bé vẫn sáng rõ như ban ngày.
- [ ] Bảng DEV cho bé mất ▸ Trứng nở được ngay ▸ chạm trứng: màn chọn hiện, chọn xong trứng đổi màu đốm, nở, hỏi tên.

## 24. Đá chọn hệ, Ngọc Mắt Mèo và nạp tiền (GDD G89, G90)

### Thử ngay, không cần tài khoản cửa hàng

1. Kéo code về, mở Unity. Package Manager tự tải **In-App Purchasing 5.6.2**. Nếu báo không tìm thấy bản này: chọn bản Unity gợi ý (từ 5.0 trở lên đều dùng được).
2. Chạy trong Editor hoặc bản có tick **Development Build**. Mở **DEV ▸ Lớn ▸ Tới lúc chọn hệ (Teen chờ chạm)**.
3. Chạm bé: thẻ hỏi hiện lên. Thử cả 3 đường: để bé tự chọn, mua đá bằng Coin, mua đá bằng Ngọc (thiếu Ngọc thì sang thẻ mua Ngọc).
4. Mua Ngọc ở bản này dùng **cửa hàng giả**, không trừ tiền. Bảng DEV chọn được kết quả: thành công, hủy, bị từ chối, chờ duyệt.

- [ ] Vòng sáng dưới chân bé Teen chờ lớn màu hồng dù bé nghiêng về hệ nào; thẻ hỏi không có giá, không nói hệ.
- [ ] Đóng thẻ hỏi: bé vẫn là Teen, vòng phép còn, chạm lại hỏi lại.
- [ ] Chọn hệ rồi tắt app ngay đầu lễ: mở lại đá vẫn còn trong túi.
- [ ] Trả tiền (giả) xong tắt app ngay: mở lại Ngọc tự vào ví, đúng số của gói, không nhân đôi.
- [ ] Bản **không** tick Development: không có cửa hàng giả, chưa có máy chủ thì không bán Ngọc hoặc các gói xám.

- [ ] Mở thẻ chọn đá: 5 viên xoay mượt, lóe sáng khi mặt cắt bắt đèn, không viên nào răng cưa hay tràn sáng ra ngoài viền vàng. Để thẻ mở 1 phút trên máy yếu: fps không tụt so với lúc đóng thẻ.
- [ ] Battle pass: 5 viên đá chạy vòng trong nguyệt quế, cuộn danh sách quà không giật.
- [ ] Quầy hàng, kệ thức ăn, túi, khay đồ ăn: món nghiêng qua lại mượt, không nhòe 2 hình, mép không có viền tối. Mở lần đầu không khựng (lúc nạp ảnh xoay).

### Thử với cửa hàng thật

Làm xong mục "Việc phải tự làm" bên dưới, đặt `PAWAI_ALLOW_SANDBOX=true` ở máy chủ, đổi bảng DEV sang **Dùng cửa hàng thật, đơn thử** (chỉ bản Development mới cần), rồi cài bản tải từ **thử nghiệm nội bộ** (Android) hoặc **TestFlight** (iOS). Cài thẳng APK thì Google có thể không trả giá.

- [ ] 3 gói Ngọc hiện giá do cửa hàng trả về.
- [ ] Mua xong Ngọc vào ví. Mua lại cùng gói lần nữa được.
- [ ] Hoàn tiền 1 đơn thử trong Play Console: trong vòng 1 giờ, mở lại game thì phần Ngọc chưa tiêu bị thu.
- [ ] Bật chế độ máy bay ngay sau khi trả tiền: game báo đã nhận thanh toán, có mạng lại thì Ngọc tự vào.

### Việc phải tự làm (tài khoản của bạn, không ai làm thay được)

**Google Play**
1. Play Console ▸ Cài đặt ▸ Hồ sơ thanh toán: mở tài khoản người bán.
2. Đưa 1 bản build có tính năng này lên thử nghiệm nội bộ.
3. Kiếm tiền ▸ Sản phẩm ▸ Sản phẩm mua 1 lần: tạo 3 mã, bật hoạt động: `com.tiedee.pawai.gems50` 49.000 ₫ · `com.tiedee.pawai.gems110` 99.000 ₫ · `com.tiedee.pawai.gems240` 199.000 ₫.
4. Google Cloud: bật Google Play Android Developer API, tạo tài khoản dịch vụ, tải khóa JSON. Mời email của tài khoản đó vào Play Console với quyền xem đơn hàng và dữ liệu tài chính.
5. Cài đặt ▸ Kiểm tra giấy phép: thêm Gmail của người thử, họ mua mà không bị trừ tiền.

**App Store**
1. App Store Connect ▸ Business: ký Paid Apps Agreement, điền thuế và ngân hàng.
2. App ▸ In-App Purchases: tạo 3 sản phẩm loại **Consumable**, cùng 3 mã trên, giá gần nhất, kèm ảnh chụp thẻ mua Ngọc để duyệt.
3. Users and Access ▸ Sandbox: tạo tài khoản thử.
4. Xcode: thêm capability **In-App Purchase**.
5. App ▸ App Information ▸ App Store Server Notifications: điền `https://<tên miền máy chủ>/v1/apple/notifications` cho cả Production và Sandbox, chọn Version 2. Apple dùng địa chỉ này để báo hoàn tiền.

**Máy chủ**
1. Chép khóa Google và chứng thư gốc của Apple vào `Server/secrets/`, sửa `.env`, build lại (Server/README.md mục 6).
2. Điền địa chỉ máy chủ vào game (mục 14).

**Pháp lý ở Việt Nam** (đọc ngày 26/12/2026, không thay cho tư vấn luật)
- Nghị định 147/2024/NĐ-CP: người phát hành game trên mạng phải là **doanh nghiệp** Việt Nam. Game có người chơi đấu với nhau qua máy chủ (loại G1) cần giấy phép cung cấp dịch vụ và quyết định phát hành từng game. Game không có phần đó (G2, G3, G4) cần giấy chứng nhận và xác nhận thông báo phát hành (Điều 37).
- PawAI có 1vs1 qua máy chủ riêng nên **nhiều khả năng là G1**. Đây là suy luận từ định nghĩa, chưa có cơ quan nào xác nhận.
- Đồ trong game không được đổi lại thành tiền hay mua bán giữa người chơi (Điều 57). Đơn vị thanh toán không được phục vụ game chưa có phép (Điều 60).
- Apple (4/2/2025) và Google Play đều ghi game ở Việt Nam phải có giấy phép.
- Không thấy loại giấy phép riêng chỉ cho việc bán vật phẩm.
- **Chưa xác nhận được:** nghị định này được sửa năm 2026 bởi 116/2026/NĐ-CP và 237/2026/NĐ-CP, chưa đọc được phần nào về game bị đổi. Hỏi Cục Phát thanh, Truyền hình và Thông tin điện tử (abei.gov.vn) hoặc luật sư trước khi mở bán ở Việt Nam.

### Gỡ phần nạp tiền

Xóa dòng `com.unity.purchasing` trong `Packages/manifest.json` là game vẫn biên dịch và chạy, chỉ mất cửa hàng thật. Hoặc đặt `Features.RealMoney = false`.

## 25. Battle pass, điểm danh, hòm thư (GDD G92, G93)

Không cần cài thêm gì. Muốn gửi thư cho người chơi thì cập nhật máy chủ (mục 14) rồi làm theo `Server/README.md` mục 7.

Thử trên điện thoại:

1. Mở game lần đầu trong ngày: sau khoảng 2 giây bảng **Điểm danh** tự mở. Nhận xong, tắt hẳn rồi mở lại: không tự mở nữa.
2. Chân mèo ▸ **Battle pass**: 3 thẻ Phần quà, Nhiệm vụ, Điểm danh. Vuốt ve, cho ăn, đi dạo rồi xem điểm tự cộng.
3. Bản Dev, nút **DEV** ▸ mục Coin: `+100 điểm`, `Xong 1 nhiệm vụ`, `Sang mùa mới` (quà chưa nhận tự vào túi, có thư), `Thư thử`, `Điểm danh lại (ngày mới)`.
4. Mua VIP: lúc chưa có Ngọc bấm **Mở VIP** (hoặc chạm 1 quà VIP đang mờ) thì sang thẻ nạp, ghi còn thiếu bao nhiêu. Nạp bằng cửa hàng giả (mục 24), tự quay lại hỏi mua, Ngọc bị trừ đúng 100, quà VIP các mốc cũ nhận được ngay. Thử cả bấm X và thôi trả tiền: phải về lại battle pass.
5. Bấm `Sang mùa mới` vài lần để xem 4 màu của 4 chủ đề.
6. Tua giờ bằng DEV rồi mở lại app mà ngày bị lệch: bấm `Lấy hôm nay làm mốc`.

**Trước khi phát hành:** đặt `PassConfig.SeasonOne` (`Economy/PassConfig.cs`) thành thứ Hai của tuần phát hành, để người chơi đầu tiên vào đúng Mùa 1. Có người chơi rồi thì không đổi nữa.

## 26. Bảng kết quả sau trận (GDD G94)

1. Leo tháp thắng 1 tầng: bảng không che bé, chữ đọc được khi cầm máy bình thường. Chạm **Về vườn**: về thẳng vườn, Coin đã cộng; mở lại tháp thấy tầng kế đã mở.
2. Leo tháp thua: có **Đánh lại**, **Về vườn**, **Bản đồ tháp**, cả 3 đều ăn.
3. 1vs1 thắng, thua: Elo, Coin, bảng Bé | Đối thủ không bị cắt chữ.

## 27. Săn quái 10 map, 20 chiêu, chọn 6 chiêu (GDD G96)

**Máy chủ:** đưa bản máy chủ mới lên cùng lúc với bản game này (bản mạng 10 từ 30/12). Máy chủ cũ sẽ báo bản game không hợp.

1. File lưu đang chơi: mở **Săn quái**, sao cũ còn nguyên (chương 1 → map 1, chương 2 → map 2 và 3, chương 3 → map 4). Bé đã có hệ vẫn còn Khiên hệ, Chiêu hệ, Tuyệt chiêu.
2. Bảng DEV ▸ xóa hết, chơi bé mới: màn 1-1 có 9 quái, chỉ 1 lá bùa chữ V. Sang 1-2 có thêm lá "MỚI" chữ Z; thắng xong thẻ kết quả ghi học được Tia Sét.
3. Vẽ từng hình bằng ngón tay thật ở 1-5 (Λ), 1-8 (vòng tròn), 2-8 (trái tim), 3-8 (hình vuông): hình nào hay bị đọc nhầm thì chụp lại. Hình vuông vẽ bo góc dễ bị đọc thành vòng tròn.
4. Bé Teen mở map 4: mây phủ, "Chờ bé tiến hóa", không vào được. Bé có hệ: mây tan.
5. Map 8 trở lên với đủ 20 lá bùa: 3 hàng lá bùa có che mất quái phía dưới không, chạm và kéo từng lá có trúng không, fps lúc đông quái.
6. **Cảnh trận map 4 tới 10** (dựng mới, so với `Docs/art/65_canh_tran_map_4_10.jpg`): bảng DEV mở map rồi vào mỗi map 1 màn.
   - Dung nham (map 4), biển mây (9), cổng xoáy (10) có chảy và sáng không; mất hẳn phần đó là shader `PawAI/ArenaFlow` chưa vào bản build.
   - Quái, vệt đỏ báo đòn và nét vẽ có chìm vào nền ở map 5, 7, 10 không. Quá chói hay quá tối thì chụp lại, ghi tên map.
   - fps lúc đông quái ở map 7, 9, 10. Thắng trận máy quay hạ thấp: chân trời có liền với cảnh không. Về vườn: trời và sương vườn phải như cũ.
   Màn **bản đồ** (tranh mới): lật đủ 10 map, tranh nét, nút nằm đúng trên đường mòn, số và sao đọc rõ, đổi map không khựng; bảng DEV mở được map nào thì bấm thử nút 1 và nút 10 ở map đó.
7. Sảnh 1vs1 ▸ **Đổi chiêu**, bản đồ tháp ▸ **6 chiêu**: đổi 1 chiêu, đánh 1 trận, đúng 6 lá đó hiện ra. Vồ giờ vẽ chữ V.
8. **Nhịp quái lúc vẽ** (bảng DEV mở map): vào 1-3 rồi 2-3, giữ ngón tay vẽ thật chậm. Map 1 quái chậm lại; từ map 2 quái đi, lấy đà, bắn vẫn đúng nhịp. Chạm lá bùa lần theo nét sáng và bật **Tự đánh** ở 2-3, 4-3 cũng vậy, bé phải có lúc trúng đòn.
   - Ghi lại từ map mấy bạn bắt đầu thua, và map 2 có thấy khó đột ngột sau map 1 không (bảng đo ở GDD G96).
   - **Theo lực chiến:** bảng DEV đổi tuổi bé rồi đánh cùng một màn: 3-1 bằng Child rồi Teen, 6-1 bằng Adult rồi Ultimate. Bé lớn hơn phải thấy dễ hơn hẳn. Ultimate vào 1-1: quét rất nhanh là đúng.
   - **Theo điểm tập (G100):** bảng DEV ▸ Lớn, bấm "+10 Sức" nhiều lần: dòng điểm tập ghi "chỉ số +x%", tăng chậm dần rồi dừng ở +20%. Mở sảnh 1vs1 và bản đồ tháp: số lực chiến tăng theo. Đánh lại 6-1 và một tầng tháp đang khó: phải thấy dễ hơn.
9. 1vs1 giữa 2 máy: mỗi bên mang bộ khác nhau, đặt bẫy, hồi máu; 2 máy thấy cùng máu, cùng kết quả.

## 28. Hướng dẫn đầu game (GDD G97)

Bảng DEV ▸ xóa hết, chơi lại từ đầu, rồi đi hết hướng dẫn một lượt thong thả:

1. Chọn bé xong: camera lướt tới quả trứng rồi thẻ mới hiện. Bé nở, đọc kịp câu chào rồi mới hỏi tên.
2. **Cho ăn:** chọn món, thẻ thu nhỏ "đang ăn", camera theo bé. Bé ăn hết tô mới có dấu tích, rồi mới nhắc tắm.
3. **Tắm:** chờ bé lên bờ. Bé ngồi chờ khăn thì bàn tay chỉ vào bé, xoa để lau. Nhấc tay xong mới sang gieo hạt.
4. **Vuốt ve:** chạm 1 cái thì chưa qua bước, xoa qua lại mới qua.
5. Chạy lại, giữa bữa ăn chạm chỗ khác cho bé đi: bé tự quay lại ăn nốt, không quay lại thì có nút **Tiếp**.
6. Tắt hẳn game lúc bé đang ăn, mở lại: vào thẳng bước Tắm.
7. Xong hết: quà chào mừng hiện trước, rồi tới điểm battle pass, sau cùng là bảng điểm danh. Khoảng 20 giây sau mới hỏi bật thông báo.
8. Thấy bước nào vẫn nhanh hoặc chờ lâu quá thì ghi lại tên bước.

## 29. Cầu vồng và đàn vịt

1. Bảng DEV ▸ **Cầu vồng**, đưa bé ra ao sen: cầu vồng bắc ngang ao. Chụm / mở 2 ngón, xoay, kéo: nó đứng yên như cây với hồ.
2. Vòm hồng, đèn lồng, bé đứng trước thì che cầu vồng. Zoom sát vào: chỗ sát ống kính mờ bớt, không phủ kín màn hình.
3. Nhìn đàn vịt đang bơi, cả lúc bé lại gần làm vịt chạy: chỉ có gợn nhẹ sát thân, không còn đường kẻ dài sau đuôi.
4. Cho bé bơi: bọt mềm quanh ngực, không còn vệt kẻ.

## 30. Bé làm vườn rau, sâu mới, bong bóng suy nghĩ (GDD G98)

1. **Bong bóng suy nghĩ:** bảng DEV cho bé mong 1 điều: đám mây màu giấy bám theo đầu bé, trên cỏ không có vệt tối. Kéo, chụm camera, đi dạo: vẫn bám đúng đầu. Vào săn quái / đấu trường thì biến mất. Chạm xuyên qua bong bóng được.
2. **Gieo:** chạm luống trống, chọn hạt: hạt chưa trừ, luống chưa có cây tới khi bé cào 3 hố xong; rồi bé ra ao ngậm lá sen về tưới. Chân bé chạm mép luống, không lơ lửng, không lún sâu.
3. **Tưới 3 luống liền:** chạm 3 luống khô liên tiếp: cả 3 hiện dấu chân, bé làm lần lượt, luống chỉ sẫm lúc bé đổ nước. Gọi bé đi chỗ khác giữa chừng: đứng yên 1,5 giây bé quay lại làm tiếp.
4. **Bé ngủ / ăn / ốm:** chạm luống có câu báo vì sao bé chưa ra; gọi bé dậy là bé ra làm.
5. **Bắt sâu:** DEV ▸ Thả sâu. Sâu bò cong lưng rồi duỗi, có mặt; bé rình cách 1 đoạn rồi nhào tới vồ, sâu văng ra cỏ.
6. **Hái:** DEV ▸ Chín hết, chạm luống: cây biến mất từng cụm, quả nằm trên lá sen, bé tha ra giỏ đổ vào thì giỏ mới đầy lên.
7. **Thẻ cây:** chạm luống còn ẩm: chỉ có tên cây, đất còn ẩm bao lâu, tới mấy giờ.
8. **Thoát game ngay sau khi chạm:** việc chạy theo giờ thật, xem mục 38.
9. **Người chơi mới:** bước Trồng cây chờ bé gieo và tưới xong mới sang bước cuối.

## 31. Mở hộp quà mỗi ngày (GDD G99)

Bé cần tình thân từ cấp Thân thiết và đang thức. Bảng DEV ▸ **Ngày mới** (nhóm tình thân) là có hộp quà lại để thử nhiều lần.

1. Chạm hộp: hộp nhún, nắp bật thẳng lên rồi lộn sang phải, rơi xuống cỏ, nằm yên với cái nơ ở trên. Vành nắp đi theo nắp, không còn dính lại trên hộp.
2. Lúc mở, nhìn từ trên và xoay camera một vòng: hộp có 4 thành và đáy vàng, không nhìn xuyên ra cỏ. Mặt dưới nắp lúc lộn cũng kín.
3. Khoảng 2 giây sau, hộp, nắp và xu cùng thu nhỏ tại chỗ rồi mất. Số Coin ghi trên dòng chữ báo quà, xu văng ra chỉ để đẹp.
4. Chạm lúc hộp đang lắc, và chạm ngay lúc hộp vừa phồng lên: không giật, không teo nhỏ.
5. Thấy lạ thì quay màn hình đoạn mở nắp.

## 32. Khói mùi lúc bé dơ

Bảng DEV ▸ **Bẩn** là bé bốc mùi ngay.

1. Bé đứng yên: 2, 3 làn khói xanh mềm lượn lên từ lưng rồi tan, không còn vạch xanh rời.
2. Đổi giờ sang đêm: khói vẫn thấy nhưng không phát sáng.
3. Chụm / mở zoom hết cỡ 2 đầu: gần thì mềm, xa vẫn nhận ra.
4. Bé đi, chạy: khói ngả ra sau lưng, không kéo thành vệt dài.
5. Tắm xong: khói tan dần trong khoảng 2 giây.
6. Bé đói sôi bụng: nét sóng vàng cạnh bụng là 1 nét liền.

## 33. Tắm, ngủ chỉ cộng giờ lớn khi đã lâu (GDD G101)

Bảng DEV ▸ tab **Lớn** có 2 dòng "Tắm: …" và "Ngủ: …" ghi còn bao nhiêu giờ nữa mới lại được cộng giờ lớn.

1. Tắm lần 1: chữ "+15 phút lớn" bay lên, dòng DEV ghi còn 20 giờ.
2. Tắm lại ngay 2, 3 lần: bé vẫn tắm, vẫn sạch, không có chữ bay lên, số giờ lớn không nhảy thêm 15 phút. Riêng lần tắm vừa khớp điều ước hoặc nhiệm vụ ngày thì vẫn có chữ thưởng của việc đó.
3. Tắt hẳn game, mở lại, tắm: vẫn không cộng.
4. DEV ▸ **+24h** rồi tắm: lại có "+15 phút lớn".
5. DEV ▸ **Buồn ngủ**, chạm 2 lần vào chòi cho bé ngủ: có "+15 phút lớn", dòng DEV ghi còn 6 giờ. Gọi dậy rồi cho ngủ lại 2, 3 lần: bé vẫn ngủ, không có chữ bay lên.
6. DEV ▸ **+6h** 1 lần rồi cho ngủ lại lúc bé buồn ngủ: lại có "+15 phút lớn".

## 34. Chặn làm đi làm lại để lấy thưởng (GDD G102)

1. Leo tháp, vào một tầng rồi bỏ cuộc: không có chữ "phút lớn".
2. Thắng một tầng mới được 1 sao: thẻ kết quả ghi "1 sao mới: +10 phút lớn". Thẻ tầng trên bản đồ: ô "Giờ lớn" còn "+20 phút".
3. Đánh lại tầng đó được 3 sao: "2 sao mới: +20 phút lớn". Đánh lại nữa: "Tầng này nhận hết thưởng rồi, đánh lại cho vui", không có Coin. Xem chữ trên thẻ có tràn không.
4. Săn một màn mới: dòng thưởng ghi cả Coin và phút lớn. Săn lại màn đã 3 sao: chỉ còn 1 chút Coin.
5. Đấu tập với bot rồi bỏ cuộc hoặc thua: không có chữ "phút lớn". Thắng thì có +20.
6. Thắng 1vs1 trận thứ 6 trong ngày: thẻ ghi "Hôm nay đã nhận đủ Coin từ 1vs1, mai có tiếp", Elo vẫn lên.
7. Tắt mở game rồi đánh lại tầng cũ: vẫn không có thưởng.
8. Chỉ thử được ở bản phát hành (bản DEV luôn coi giờ máy là đúng): tắt mạng, chỉnh máy tới 2 ngày liền và nhận quà, chỉnh về, bật mạng: quà ngày phải chờ mấy ngày thật mới mở lại.

## 35. Mây suy nghĩ của bé (GDD G104)

Bảng DEV ▸ tab **Vườn**, kéo xuống mục **Bộ não AI**: dòng "Mây suy nghĩ" + các nút bên dưới.

1. Chưa có model AI: bấm **Nghĩ ngay**. Mây chỉ có hình, không chữ, không 3 chấm, không dấu lấp lánh. Chạm mây: thêm hình vì sao.
2. Có model AI: vào vườn, chờ khoảng 1 phút. Bé nói câu đầu tiên (mây viền vàng), có dòng báo, câu đó nằm ở đầu trang Nhật ký. Muốn xem lại: **Nói câu đầu**.
3. **Nuôi thử: Quấn chủ, mê nước** → **Nghĩ ngay**, rồi tắm cho bé. Sau đó **Nuôi thử: Cú đêm, sợ nước** → làm lại y như vậy. Hình và câu chữ 2 lần phải khác nhau. Lưu ý: 2 nút này thay hẳn não của bé đang nuôi.
4. **Phân vân ngay** (bé từ Child, trời không mưa): 2–3 hình nhún lần lượt + 3 chấm màu mắt bé, AI chọn xong thì 1 hình to lên kèm chữ, bé đi làm đúng việc đó.
5. Chạm mây có chữ: bé nghĩ tiếp. Chạm lần nữa: mở ô trò chuyện.
6. Chat với bé: mây 3 chấm hiện trong lúc chờ, tan khi bé nói.
7. Xem chữ có dễ đọc lúc zoom gần / xa, mây có che bé hay lọt mép màn hình không, bé đứng sát mép.
8. Tab DEV ghi "Tốc độ nghĩ": dòng **Think** và **Decide** mất mấy giây trên máy thật. Trên 8 giây thì báo lại để giảm.
9. Để bé 30 phút trong vườn: mây có dày quá không, máy có nóng không.

## 36. Máy chủ kiểm dữ liệu chơi (GDD G105)

Cần máy chủ đã lên bản mới (`Server/README.md` mục 8). Thử trên Mac cũng được: `cd Server/PawAI.Server && dotnet run`.

1. Mở game có mạng, vào **Cài đặt**: chân thẻ ghi "Máy chủ kiểm dữ liệu gần nhất lúc...". Chơi bình thường 1 buổi: không có thư nào báo chỉnh.
2. Tắt mạng, chơi (săn, leo tháp, mua đồ ăn), bật mạng, ẩn app rồi mở lại: Coin và đồ còn nguyên, không có thư báo chỉnh.
3. Tắt mạng, mua đá bằng Ngọc hoặc mở VIP: báo "cần có mạng để dùng Ngọc, bạn chưa bị trừ gì".
4. Bản Dev, máy chủ **không** bật `AllowDev`: bảng DEV cộng Coin, ẩn app rồi mở lại. Coin về số cũ, hòm thư có thư "Máy chủ chỉnh lại vài con số". Xem thư có tràn chữ không.
5. Bật `PawAI__AllowDev=true` ở máy chủ thử rồi làm lại bước 4: Coin giữ nguyên.
6. Vừa chăm bé xong bấm **Tìm trận**: có thể thấy "ĐANG GỬI DỮ LIỆU BÉ" 1 thoáng rồi tìm trận như thường.
7. Lấy mã chuyển máy sang máy thứ 2: bé, Coin, Ngọc sang đủ, không có thư báo chỉnh.

## 37. Bé xưng con, xưng em (GDD G106)

1. Mở game với bé đang nuôi: sau điểm danh có thẻ "… gọi bạn là gì?" hiện đúng 1 lần. Đóng lại thì không hỏi nữa, bé gọi "ba mẹ".
2. Cài đặt ▸ **Bé gọi bạn là**: chọn Mẹ, rồi DEV ▸ Vườn ▸ **Nghĩ ngay** và chat vài câu. Bé phải xưng con, gọi mẹ. Đổi sang Anh: bé xưng em.
3. Chat "gọi ba đi": từ câu trả lời đó bé gọi ba.
4. Đọc chừng 20 câu AI viết: còn câu nào xưng "mình", gọi "bạn" hay nghe ngang tai không.

## 38. Bé sống riêng lúc không mở game (GDD G107)

Thử nhanh: bảng DEV ▸ tab Bé ▸ **Lúc bạn vắng**: 30 giây, 2 phút, 10 phút, 2 giờ, Tới 7h sáng, 3 ngày. Mỗi nút giống thoát game rồi mở lại sau chừng đó; dòng chữ dưới nút kể bé đã làm gì. Bản Dev tua giờ rồi tắt hẳn app thì giờ về như thật.

1. **Đúng việc Dat báo:** chạm 3 luống khô, bấm Home ngay, mở lại sau 5 giây: 3 luống vẫn khô, bé đi tiếp từ chỗ đang đi. Làm lại, chờ 1 phút 30 giây: ít nhất 1 luống ướt, luống còn lại bé làm tiếp.
2. **Tắt hẳn app** (vuốt khỏi danh sách) lúc bé đang tưới, 5 phút sau mở: 3 luống ướt, nhiệm vụ tưới nước tính đủ.
3. **10 phút:** bé đứng ở chỗ khác, đang chơi hoặc nghỉ. Không có dòng "Bạn vắng..." nào, mây suy nghĩ và lời đón không kể lại.
4. **Mỗi bé 1 nếp:** bấm **2 giờ** liên tục chừng 12 lần, đọc dòng chữ dưới nút: lúc thức lúc ngủ, không theo khung giờ. Làm với 2 bé khác tính (1 bé lười, 1 bé cú đêm) thì giờ ngủ khác nhau.
5. **Đang chợp mắt:** mở game thấy bé nằm ngủ chừng 5 giây rồi tự dậy, không dỗi. Đang giữa giấc dài thì ngủ tiếp, chạm 2 lần mới dậy.
6. **Rời đi lúc đang tắm / ăn / chờ lau khăn**, vắng 10 phút: quay lại không còn khăn, tô dở hay bé kẹt dưới nước; lông khô.
7. **Đang đi săn, leo tháp** thì bấm Home: quay lại trận như cũ. Về vườn: việc đã nhờ còn đó, bé làm tiếp.
8. **Có bộ não AI:** vắng 2 giờ rồi chat "lúc vắng con làm gì": bé kể đúng việc trong sổ.
9. Bật thông báo, gieo hạt rồi thoát ngay: thông báo quả chín đúng ngày.

## 39. Bạn bè (GDD G103)

Chưa có máy chủ thì thử được bước 1 và 2 với "hàng xóm" của game. Từ bước 3 cần 2 điện thoại và máy chủ bản mới (`Server/README.md` mục 9).

1. Chân mèo ▸ **Bạn bè**: danh sách, 1 người bạn, khung nhắn tin không bị cắt chữ, bàn phím không che ô gõ.
2. **Qua nhà chơi**: 2 bé chạm mũi chào rồi tự chơi, bấm đủ 7 nút (cờ ca-rô: mục 43). **Về nhà**: vườn, rau, đồ trang trí, bé của mình trở lại y như cũ.
3. 2 máy: máy A chép mã, máy B dán vào **Thêm bạn**, máy A nhận. Nhắn qua lại: tin tới ngay, có chấm đỏ khi chưa đọc.
4. **Khiêu chiến** (bé 2 bên từ Teen): máy kia hiện thẻ mời, nhận lời thì vào trận, hết trận ghi "không tính Elo", Coin không đổi. Vừa chăm bé xong mời ngay có thể thấy "Đang gửi dữ liệu bé" 1 thoáng.
5. Tắt app máy B rồi khiêu chiến từ máy A: game hỏi có đấu với bé do máy điều khiển không.
6. Đi thăm, giao hữu vài lần rồi ẩn app, mở lại: Coin, giờ lớn giữ nguyên, hòm thư không có thư "Máy chủ chỉnh lại vài con số".
7. Đang ở nhà bạn thì bấm Home vài phút rồi mở lại: vẫn ở nhà bạn. Về vườn: việc vườn đã nhờ còn đó, bé làm tiếp.

## 40. Công viên (GDD G108)

1. Biển gỗ ▸ Ra ngoài: có 3 ô, ô Công viên không bị cắt ở màn nhỏ.
2. Chưa nối máy chủ: vào công viên, góc trên ghi "Chơi một mình" kèm số bé hàng xóm, vài bé đang chơi sẵn (mục 44).
3. Chạm bãi cỏ, chạm từng chỗ chơi: bé đi vòng qua vật cản, chân không lún, nhảy / trượt khớp với bạt và cầu trượt.
4. Rủ 1 bé chơi đủ 6 trò. Bấm **Nghỉ chơi**, rồi **Về nhà**: về vườn có dòng báo vui lên. Vào ra nhiều lần trong ngày thì hết được cộng vui.
5. Có máy chủ (đã cập nhật), 2 điện thoại cùng vào: thấy nhau, rủ chơi, bên kia đồng ý, 2 máy diễn giống nhau. Bấm Kết bạn. Tắt mạng 1 máy: bé đó biến mất ở máy kia.
6. Đang ở công viên thì bấm Home vài phút rồi mở lại: vẫn ở công viên, góc trên ghi đang nối lại rồi thấy mọi người. Về vườn: việc vườn đã nhờ còn đó, bé làm tiếp.
7. Đủ 8 bé cùng lúc: xem fps và máy nóng.

## 41. Dáng điệu và nết riêng theo não (GDD G109)

Thử nhanh: bảng DEV ▸ tab Vườn ▸ **Bộ não AI**. Bấm **Nuôi thử: Quấn chủ, mê nước**, đọc dòng "Dáng điệu", đóng bảng rồi chạm, vuốt, để bé tự đi 1 phút. Sau đó bấm **Nuôi thử: Cú đêm, sợ nước** và làm lại y vậy. Nút này thay hẳn não của bé đang nuôi.

1. **Chạm 1 cái, 5 lần cách nhau vài giây:** bé quấn chủ phần lớn nhảy mừng / dụi; bé cú đêm phần lớn lùi ra rồi ngồi ngoái nhìn. Lùi ra có đâm vào hàng rào, hồ, chòi không.
2. **Vuốt rồi thả:** bé quấn chủ khều tay đòi nữa, bé cú đêm liếm lông hoặc bỏ đi. Lúc lăn ngửa chạm tiếp có bị giật dáng không.
3. **Tốc độ:** hai bé đi loanh quanh nhanh chậm khác nhau, chân có trượt trên cỏ không.
4. **Đứng rảnh:** bé quấn chủ hay quay hẳn ra nhìn, không xoay giật; bé kia ít nhìn.
5. **Buồn / mệt** (hạ nhu cầu ở bảng DEV): dáng ủ rũ vẫn rõ ở cả 2 bé.
6. **Nết riêng:** bấm **Thêm nết riêng**. Có AI: mây "đang nghĩ" vài giây, chọn 1, hiện câu nói, bé làm thử. Chưa có AI: bé làm thử luôn. Bấm **Làm thử: ...** để xem lại. Rồi làm đúng lúc đó thật (ví dụ cho ăn): ăn xong bé có tự làm không.
7. **Chat** "con có nết gì hay vậy": bé nhắc đúng nết của mình không (model nhỏ có thể lạc đề).
8. Xem chạm khi bé đang đứng cạnh hồ, dưới mưa, lúc trên ghế: không kẹt.

## 42. Nét riêng ở công viên và nhà bạn (GDD G111)

Thử nhanh, không cần máy chủ: bảng DEV ▸ tab Vườn ▸ **Bộ não AI** ▸ **Gặp bé trái tính**. Một bé cùng dáng nhưng trái hẳn tính tới chơi ngay trong vườn. Bấm **Về nhà** khi xong.

1. Xem chào nhau: bé nào đi tới, bé nào lùi. Bấm lần lượt 6 trò: thắng, thua, được liếm, 2 bé làm khác nhau. Không bé nào kẹt dáng nằm / ngồi khi sang trò khác.
2. Chạm từng bé lúc đang đứng: 2 kiểu đáp khác nhau, quay lưng rồi quay lại không giật.
3. Bấm **Thêm nết riêng** 1, 2 lần rồi vào lại, chọn **Nhảy nhót**: bé làm nết riêng, bé kia bắt chước.
4. Công viên không mạng: các bé hàng xóm đi nhanh chậm, chào nhau mỗi bé một kiểu. Dắt bé lại gần 1 bé đang đứng.
5. Cần **máy chủ bản mới** + 2 điện thoại: nuôi 2 bé bằng 2 nút **Nuôi thử** khác nhau rồi cùng vào công viên. Máy này thấy bé máy kia đúng nét, 2 máy diễn giống nhau.
6. Qua thăm bạn: bé của bạn cư xử đúng như lúc ở nhà bạn. Thẻ bé gửi lên trong vòng 20 giây sau khi đổi tính nết.
7. Đủ 8 bé ở công viên: fps không tụt so với mục 40.

## 43. Cờ ca-rô trên đất vườn (GDD G113)

Thử nhanh, không cần máy chủ: bảng DEV ▸ tab Vườn ▸ **Bộ não AI** ▸ **Gặp bé trái tính** ▸ **Cờ ca-rô**. Bé của bạn khôn thì gặp bé khờ, và ngược lại. Dòng **Cờ ca-rô** ở tab đó cho biết bé đang khôn cỡ nào, đã biết gì, thắng thua bao nhiêu.

1. Cỏ tróc ra từng mảng, mép đất lẫn vào cỏ, không có viền thẳng, không nhấp nháy. Không còn cọng cỏ, bông hoa nào đâm xuyên lên trong bàn cờ. Lòng rãnh màu đất, không lòi màu cỏ.
2. Chân bé kéo tới đâu nét hiện tới đó, đất văng ngay chân trước. Bé đứng trên mặt đất, không chìm chân.
3. Mây trên đầu mỗi bé: ô sáng trong bàn cờ nhỏ khớp với ô bé vạch sau đó. Mây không che nút, không ra ngoài màn hình.
4. Có bộ não AI: mây có 3 chấm rồi hiện câu bé nghĩ, bé vạch đúng ô sáng. Xem câu có hợp nước cờ không, chờ có lâu quá không (tối đa 7 giây).
5. Xem 4, 5 ván: bé khờ có lúc quên chặn, mơ tới chuyện khác; bé khôn chặn và giăng bẫy. Thua vì quên chặn thì ván sau có lúc "nhớ ván trước".
6. Đang chơi dở bấm trò khác: cỏ mọc lại nhanh, 2 bé sang trò mới, không kẹt. Bấm lại **Cờ ca-rô** lúc đất chưa liền cỏ: lùa đất xóa dấu, chơi tiếp.
7. Ban đêm, trời mưa, bóng cây: bàn cờ vẫn đọc được. fps lúc 2 bé đang cào đất không tụt.
8. Về nhà: bãi cỏ vườn mình nguyên vẹn. Hỏi bé trong chat "hôm nay chơi gì với bạn".
9. Cần **máy chủ bản mới** + 2 điện thoại: qua thăm bạn thấy bé bạn chơi đúng sức của nó; bên bạn có dòng "chơi cờ ca-rô".

## 44. Xóm người chơi ảo (GDD G114)

Thử nhanh, không cần máy chủ: bảng DEV ▸ mục **Hàng xóm** ghi bao nhiêu người đang chơi lúc này, có 3 nút **Thêm lời mời**, **Nhắn trước**, **Rủ đấu**.

1. Chân mèo ▸ **Bạn bè**: có nhóm "Muốn kết bạn với bạn", "Hàng xóm của game", "Hàng xóm đang chơi quanh đây". Chấm xanh khớp với dòng "đang ở vườn", "đang săn quái"... Kéo danh sách mượt, chữ không bị cắt.
2. Chạm 1 người quanh đây ▸ **Kết bạn**: trong 1 phút họ trả lời và nhắn câu chào.
3. Nhắn cho người có chấm xanh: vài giây sau có trả lời. Nhắn cho người đang vắng, tắt game, lát sau mở lại: tin trả lời đã có, giờ gửi hợp lý. Thử gõ không dấu, thử hỏi "bạn là người thật hả": phải nói là hàng xóm của game.
4. **Khiêu chiến** người có chấm xanh: thẻ chờ vài giây rồi vào trận, hoặc báo đang bận. Hết trận: Elo, Coin không đổi, khung nhắn tin có dòng kết quả và 1 câu của họ.
5. Công viên buổi tối: vào là có bé đang chơi sẵn, tổng khoảng 6 bé. Nói "Chào bạn", rủ 1 bé chơi, bấm **Kết bạn** trên thẻ. Đứng 5 phút: có bé về, có bé tới. **Xem fps và máy nóng so với mục 40**, vì nay đông hơn (trước 4 bé).
6. 1vs1 ▸ Tìm trận: màn tìm thấy ghi "(hàng xóm)" sau tên người chơi ảo.
7. Cần **máy chủ bản mới** cho bước 5 và 6 lúc có mạng. Mục Bạn bè thì không cần: bạn thật ở trên, hàng xóm ở dưới. Tắt mạng rồi mở Bạn bè: bạn thật còn trong danh sách, hàng xóm vẫn nhắn được.

## 45. Kịch bản pháo hoa, đèn trời (GDD G115)

Thử nhanh: bảng DEV ▸ mục Coin có dòng **Kịch bản i/21**, bấm **Kế** để chọn, **Diễn** để xem ngay, không tốn pháo.

1. Xem lần lượt vài kịch bản mỗi món: bé có chạy tới đúng chỗ nấp không, có kẹt vào vòm hoa, ghế, bụi không, động tác có khớp tiếng nổ không.
2. Chạm liên tục trong lúc cảnh chạy: mỗi lần đổi 1 góc và hiện dòng "Góc nhìn: ...", cảnh không tắt, bé không bỏ đi. Chạm trúng bé cũng vậy.
3. Kéo ngang dọc: máy xoay nhìn quanh rồi tự trả về. Chụm 2 ngón: không có gì xảy ra.
4. Để yên tới hết: máy tự về góc quen, lúc đó chạm vườn lại như cũ.
5. Máy quay có chui vào cây, nhà, hay bị che mất bé không. Thử cả bé Baby lẫn bé Ultimate.
6. **fps ở góc Từ trên cao** lúc quả chốt của pháo lớn nổ: góc này hạt sáng bay sát ống kính nên nặng nhất.
7. Mua pháo thật vài lần liền: không lần nào trùng kịch bản lần trước.

## 46. Cổng vườn, nhiều khách (GDD G116)

Thử nhanh, không cần máy chủ: bảng DEV có 3 nút **Ghé chơi** (1 hàng xóm là bạn dắt bé qua ngay), **Xin qua** (1 hàng xóm gửi lời xin, cổng phải đang đóng), **Lời xin +14 phút** (mọi lời xin già đi, chờ 1 phút là hết hạn).

1. Chạm cổng ở góc phải phía trước: thẻ hiện ra, bấm **Đóng cổng**. 2 cánh khép lại, có tiếng kẽo kẹt, then cài xuống. Mở lại thì nhấc then trước rồi cánh mới dang. Chạm biển gỗ và hòm thư gần đó vẫn mở đúng thẻ của chúng.
2. Cổng mở, bấm **Ghé chơi** 2 lần: 2 bé đi qua cổng vào vườn, có bảng tên. Bé nhà mình ra chào. Chạm 1 bé khách ▸ chọn **Cờ ca-rô**: 2 bé ra bãi chơi. Trong lúc đó chạm bé khách kia rủ **Đánh nhau**: phải báo chờ trận kia xong. Gọi bé nhà mình đi ăn giữa ván: bé bỏ ván đi ăn, không bị kẹt dáng.
3. Đóng cổng lúc đang có khách: các bé chơi nốt rồi đi ra cổng, cổng hé ra cho bé qua rồi tự khép.
4. Cổng đóng, bấm **Xin qua**: cờ hòm thư dựng lên, trong hòm thư có lời xin với "còn 15 phút". **Mời qua chơi** thì lát sau bé tới. Xin lần nữa, bấm **Lời xin +14 phút**, để hòm thư mở: hết giờ thì hàng đó tự biến mất.
5. **fps và máy nóng khi có 5 bé trong vườn**, nhất là lúc có bàn cờ. Nặng quá thì giảm `YardPlan.Guests`.
6. Cần **máy chủ bản mới và 3 máy**: A đóng cổng, B và C xin qua, A nhận cả 2. B, C vào vườn A, cả 3 máy phải thấy cùng ván cờ, cùng nước đi. Quá 15 phút từ lúc xin mà B chưa vào: thẻ của A trên máy B trở lại nút **Xin qua chơi**. A tắt game: B, C vẫn chơi tiếp với bé nhà A.
7. Máy chủ bản cũ: thẻ cổng ghi rõ đóng cổng mới chặn được hàng xóm của game. Qua nhà bạn sau khoảng 7 giây thì vào được, chỉ có 2 bé như trước.

## 47. Mùa xuân, tuyết, đi dạo theo ngày đêm (GDD G112)

Thử nhanh, không cần máy chủ: bảng DEV ▸ Thời tiết có nút **Tuyết**, dưới đó là **Mùa thật / Xuân / Hạ / Thu / Đông**.

1. Vườn ngày xuân: có khóm hoa ven lối, cánh hoa bay, én lượn. Hoa không mọc đè lên lối đi, đồ chơi, luống rau.
2. Bấm **Tuyết**: đất trắng dần, bé đi in dấu chân. Bấm trời khác: tuyết tan dần. Vào săn quái hoặc leo tháp lúc đang tuyết: cảnh đấu không dính tuyết.
3. Đi dạo 4 lần: ngày xuân, đêm, mưa, tuyết. Mỗi lần câu tả trời lúc ra cổng, điều lạ, bạn tí hon phải khác. Trời tuyết: chạm đất tung bột tuyết, nút ném ra cầu tuyết và vỡ khi rơi.
4. Đêm: chạm cỏ thì đom đóm bay lên.
5. **fps lúc tuyết rơi** ở cả vườn lẫn đường dạo, trên máy yếu nhất bạn có.
6. Máy chủ bản mới: chạy lệnh `season winter` (Server/README mục 10), mở lại app: sổ thời tiết ghi "Mùa đông". Nhớ đặt lại `season spring`.

## 48. Báo về điện thoại khi có bạn xin qua chơi (GDD G117)

Chưa cài gì thì game build và chạy như trước, chỉ là không có loại thông báo này và Cài đặt không có hàng **Bạn xin qua chơi**.

**iPhone:**

1. Làm 3 bước iPhone ở `Server/README.md` mục 12 (khóa `.p8`, Key ID, Team ID), đưa máy chủ bản mới lên.
2. Unity ▸ menu **PawAI ▸ Thông báo đẩy iPhone**: bấm cho có dấu tick. Lựa chọn này nhớ trên máy bạn, không lên git.
3. Build iOS lại, mở Xcode, chọn Team là tài khoản trả phí. Tab **Signing & Capabilities** phải có mục **Push Notifications**.
4. Mở game, cho phép thông báo, đợi vài giây. Bảng DEV ▸ **Thông báo** phải ghi "Bạn xin qua chơi (máy chủ gửi): đã đăng ký".
5. Máy A đóng cổng rồi thoát hẳn game. Máy B bấm **Xin qua chơi**. Khoảng 10 giây sau máy A phải có thông báo, giờ ghi trong đó là 15 phút sau lúc xin. Chạm vào thì vào game, cờ hòm thư đang dựng.
6. Máy A mở game sẵn, B xin qua: không được có thông báo của máy, chỉ có câu trong game.
7. B rút rồi xin lại vài lần: máy A chỉ kêu 1 lần trong 1 giờ. Muốn thử lại ngay: trên máy chủ xóa bảng `push_log`.

| Thấy gì | Cách xử lý |
|---|---|
| Xcode: *Personal development teams do not support the Push Notifications capability* | Apple ID miễn phí không dùng được. Bỏ tick menu ở bước 2 rồi build lại |
| Bảng DEV ghi "máy chủ chưa cài cho máy này" | Nhật ký máy chủ có dòng `Thông báo đẩy: ... iPhone tắt`: thiếu khóa hoặc thiếu 1 trong 2 mã |
| Ghi "chưa xin được địa chỉ" | Máy đang chặn thông báo, hoặc bản build chưa bật menu ở bước 2 |
| Đã đăng ký mà không tới | Xem nhật ký máy chủ, dòng `Apple từ chối thông báo`. Đang từ 22:00 tới 08:00 thì game cố ý im |

**Android:**

Lúc build, `Editor/PushGradle.cs` tự thêm thư viện `com.google.firebase:firebase-messaging` 26.0.3, phần code nhận (`Editor/Android~/PawPush.java`) và khai báo trong manifest. Không phải cài gì trong Unity. **Lần build đầu cần mạng để Gradle tải thư viện của Google.**

1. Làm 3 bước Android ở `Server/README.md` mục 12 (dự án Firebase, 2 file), đưa máy chủ bản mới lên.
2. Build Android như thường, bản Dev hay Release đều được. Không cần chép `google-services.json` vào project Unity.
3. Mở game, cho phép thông báo, đợi vài giây. Bảng DEV ▸ **Thông báo** phải ghi "Bạn xin qua chơi (máy chủ gửi): đã đăng ký".
4. Máy A đóng cổng rồi vuốt tắt hẳn game. Máy B bấm **Xin qua chơi**. Khoảng 10 giây sau máy A có thông báo hình dấu chân. Chạm vào thì vào game, cờ hòm thư đang dựng.
5. Để yên thông báo, không chạm: tới giờ ghi trong đó thì nó tự biến mất.
6. Máy A mở game sẵn, B xin qua: không được có thông báo của máy.
7. Cài đặt của máy ▸ Ứng dụng ▸ PawAI ▸ Thông báo: có kênh **Bạn bè** riêng với **Nhắc chăm thú**.
8. Thử cả **Buộc dừng** (Force stop): máy sẽ không nhận gì cho tới lần mở game sau, đó là luật của Android. Máy Xiaomi, Oppo, Vivo có thể cần bật "Tự khởi chạy" cho PawAI.

| Thấy gì | Cách xử lý |
|---|---|
| Gradle: *Could not resolve com.google.firebase:firebase-messaging* | Máy build không tới được kho của Google. Đổi mạng, hoặc bỏ tick menu **PawAI ▸ Thông báo đẩy Android** rồi build: game chạy đủ, chỉ thiếu loại thông báo này |
| Gradle: *minSdkVersion ... cannot be smaller than version 24* | Player ▸ Other Settings ▸ **Minimum API Level** đang đặt thấp, để từ 25 trở lên (mức thấp nhất của Unity 6.3) |
| Bảng DEV ghi "máy chủ chưa cài cho máy này" | Nhật ký máy chủ có `Android tắt`: thiếu 1 trong 2 file, hoặc 2 file khác dự án. Cũng hiện khi máy không có Google Play, hoặc bản build đã bỏ tick menu |
| Ghi "chưa xin được địa chỉ" | Máy không tới được Google (Trung Quốc chặn), hoặc API key trong dự án Firebase bị giới hạn sai tên gói |
| Đã đăng ký mà không tới | Xem nhật ký máy chủ, dòng `Firebase từ chối thông báo`. Đang từ 22:00 tới 08:00 thì game cố ý im |

Kiểm phần code nhận không cần điện thoại: `sh Tools/JavaCheck/check.sh` (chạy đúng `PawPush.java` trên 1 điện thoại giả).

**Khai với cửa hàng:** bật loại thông báo này thì phần quyền riêng tư của Play Console và App Store phải khai thêm "mã thiết bị" (địa chỉ nhận thông báo; trên Android có thêm mã cài đặt của Firebase), dùng cho chức năng của app, không dùng để quảng cáo.

## 49. Vật phẩm theo mùa (GDD G118)

1. Bảng DEV ▸ Thời tiết: bấm lần lượt **Xuân / Hạ / Thu / Đông**. 4 chỗ trong vườn đổi món ngay: cạnh luống rau, bãi cỏ trước chòi ngủ, bờ hồ phía trước, sân sau giữa cối xay và sân tập. Bé đi vòng qua, không xuyên.
2. Đi dạo ở mỗi mùa: cứ chừng 35 đến 40 m gặp 1 món cạnh lối, không chắn đường, không bị bụi hoa che.
3. Mở Console: không có dòng báo thiếu model `Spring_`, `Summer_`, `Autumn_`, `Winter_`.

Sửa bảng mùa (`SeasonAssets.cs`) xong thì in lại tài liệu: `dotnet run --project Tools/GardenPreview -- --seasons`.

## 50. Râu mèo, khớp đầu, cử động (G119, 02/01/2027)

Lần mở Unity đầu tiên sau khi pull, Unity tự nhập lại 12 model mèo, chờ chạy xong rồi mới build.

1. Bảng DEV: đổi bé qua Baby, Teen, 5 dạng Adult, 5 dạng Ultimate. Râu là sợi mảnh, không còn chùm trắng dày hai bên mõm. Hoa văn lông của bé vẫn như trước.
2. Bé quay đầu, chạy rồi dừng: râu đưa theo đà rồi đứng yên. Bé đi đều: râu không rung.
3. Ultimate cúi ăn, ngủ, nhìn theo ngón tay: cổ gập tự nhiên, bờm và giáp ngực không xoay theo đầu. Mèo có sừng cụp tai: sừng đứng yên.
4. Vào trận: bé cào thì tay gập khuỷu, không thành dải dẹt. Nhảy xuống từ chỗ cao: chân sau không giật.
5. **fps** khi có 5 bé trong vườn (mỗi bé thêm 1 lượt vẽ râu).
