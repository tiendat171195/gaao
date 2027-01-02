# Máy chủ riêng của PawAI

Máy chủ viết bằng **.NET 8 (ASP.NET Core) + SQLite**. Nó dùng lại đúng code luật game trong `Assets/PawAI/Scripts` (Core / Pet / Battle / Garden / Economy / Online), nên máy chủ chạy trận và kiểm Coin bằng cùng luật, cùng bảng số với điện thoại. Firebase chỉ để dành cho thông báo đẩy (FCM) sau này.

## Máy chủ làm gì

| Việc | Cách làm |
|---|---|
| Tài khoản | **Tài khoản khách:** mở game là có, không cần email / mật khẩu. Máy chủ đặt sẵn biệt danh, người chơi đổi ở hòm thư. Máy chủ chỉ lưu bản băm SHA-256 của mã đăng nhập. |
| Chuyển máy | Máy cũ: **Hòm thư ▸ Mã chuyển máy** → được mã `XXXX-XXXX-XXXX` (dùng 1 lần, hạn 7 ngày). Máy mới: **Hòm thư ▸ Nhập mã chuyển máy** → nhận tài khoản + thú, đóng game rồi mở lại. Từ lúc đó máy cũ mất quyền dùng tài khoản này. |
| Giờ máy chủ | Chống chỉnh giờ điện thoại. Game đồng bộ giờ lúc mở game, lúc quay lại game và mỗi 10 phút. |
| Sao lưu | Game tải file lên máy chủ mỗi 2 phút (chỉ khi có thay đổi) và mỗi lần ẩn app. |
| Kiểm dữ liệu chơi | Mỗi lần nhận file game, máy chủ tính lại Coin, Ngọc, túi đồ, battle pass, giờ lớn, sao của bé. Chơi không mạng vẫn được, có mạng thì kiểm sau. Sai chỗ nào chỉ sửa chỗ đó (mục 8). |
| Rank | Elo / bậc / mùa do **máy chủ** tính, bằng đúng `RankRules` của game. |
| PvP | Máy chủ ghép **người thật với nhau trước**. Chờ 6 giây chưa có ai thì **người chơi ảo** bắt đầu tới, ghép theo đúng luật ±100 Elo / ±10% lực chiến, nới khoảng sau 30 giây. Người chơi ảo đánh ngay trên máy chủ, trên màn tìm thấy có ghi nhỏ "(hàng xóm)". **Máy chủ chạy trận và quyết định kết quả.** 2 điện thoại chỉ chạy lại các nét vuốt máy chủ đã chốt, nên hai bên khớp nhau tới từng bit. Thoát app / mất mạng giữa trận tính là bỏ cuộc (thua). |

## 1. Chạy thử trên máy Mac (không cần thuê gì)

```bash
brew install --cask dotnet-sdk
```

```bash
cd gaao/Server/PawAI.Server
```

```bash
dotnet run
```

Thấy dòng `Now listening on: http://0.0.0.0:5080` là chạy rồi. Dữ liệu nằm ở `Server/PawAI.Server/data/pawai.db`. Lần đầu chạy, macOS có thể hỏi có cho `dotnet` nhận kết nối không: bấm **Cho phép**.

Kiểm tra máy chủ:

```bash
curl http://localhost:5080/
```

Phải ra `PawAI server OK · proto 10` (số này là `NetProto.Version`; game và máy chủ phải cùng số).

**Nối điện thoại vào máy Mac** (cùng Wi-Fi, chỉ áp dụng cho bản **Dev**):

1. Xem IP của Mac (ví dụ ra `192.168.1.10`):

   ```bash
   ipconfig getifaddr en0
   ```

2. Chọn 1 trong 2 cách:
   - **Trên điện thoại:** mở game ▸ nút **DEV** ▸ mục **Máy chủ** ▸ gõ `192.168.1.10:5080` ▸ **Lưu**. Tắt hẳn game rồi mở lại.
   - **Trước khi build:** ghi `http://192.168.1.10:5080` vào `Assets/PawAI/Resources/PawAIServer.txt` (dòng không bắt đầu bằng `#`).
3. Mở **Đấu trường ▸ Tìm trận**. Mở game trên 2 máy thì 2 người tìm thấy nhau. Chỉ có 1 máy thì khoảng 6–15 giây sau sẽ gặp người chơi ảo.

Bản Dev được nối `http://`. Bản Release bắt buộc `https://`, vì Android / iOS chặn `http`. Menu build đã tự đặt việc này.

## 2. Test máy chủ (không cần Unity)

```bash
dotnet test Server/PawAI.Server.Tests
```

70 test, khoảng 40 giây. Test chạy máy chủ thật ở một cổng ngẫu nhiên, rồi dùng đúng code mạng của game để nối vào. Các tình huống được thử:

- tài khoản khách, lưu game, chuyển máy;
- 2 người đánh trọn 1 trận qua WebSocket;
- người chơi ảo trên máy chủ;
- kết bạn, nhắn tin, qua thăm, khiêu chiến, 2 người gặp nhau ở công viên;
- rớt mạng giữa trận = bỏ cuộc;
- chặn mã sai, bản game cũ, chỉ số gian;
- sửa file lưu, thêm Coin / Ngọc / đá / sao, vặn đồng hồ, gửi lại gói cũ, 2 máy (`CheatTests`, `CheatNetTests`);
- người chơi thật thà: chơi cả ngày 60 ngày liền, không mạng tới 200 ngày, đồng hồ lệch, bé mất lúc không mạng, file lưu cũ.

## 3. Đưa lên mạng thật (VPS + tên miền)

**Cần chuẩn bị:**

- **VPS Ubuntu 22.04 / 24.04**, gói nhỏ nhất (1 vCPU, 1–2 GB RAM) là đủ cho giai đoạn thử nghiệm. Nên chọn khu vực **Singapore** để độ trễ từ Việt Nam thấp.
- **1 tên miền**, ví dụ `pawai.ten-ban.com`, có bản ghi **A** trỏ về IP của VPS.

**Trên VPS:**

```bash
curl -fsSL https://get.docker.com | sh
```

```bash
git clone https://github.com/tiendat171195/gaao.git && cd gaao && git checkout claude/main
```

Repo đang để riêng tư thì VPS cần đăng nhập GitHub trước khi `git clone`: cài `gh` rồi chạy `gh auth login`, hoặc thêm deploy key cho repo.

```bash
cd Server && cp .env.example .env && nano .env
```

Trong `.env`, sửa `PAWAI_DOMAIN=` thành tên miền của bạn rồi lưu lại.

```bash
sudo ufw allow 80 && sudo ufw allow 443
```

```bash
docker compose up -d --build
```

Đợi khoảng 1 phút để Caddy tự xin chứng chỉ HTTPS (Let's Encrypt), rồi mở `https://tên-miền/` trên trình duyệt. Thấy `PawAI server OK` là xong.

Cuối cùng ghi `https://tên-miền` vào `Assets/PawAI/Resources/PawAIServer.txt` rồi build lại game (Release dùng được luôn).

**Cập nhật máy chủ** (dữ liệu nằm trong volume `pawai-data` nên không mất):

```bash
cd gaao && git pull && cd Server && docker compose up -d --build
```

**Xem log:**

```bash
docker compose logs -f pawai
```

**Sao lưu dữ liệu** (máy chủ dừng vài giây):

```bash
docker compose stop pawai && docker run --rm -v server_pawai-data:/data -v "$PWD":/backup alpine cp /data/pawai.db /backup/pawai-$(date +%F).db && docker compose start pawai
```

## 4. Cấu hình

Cấu hình đặt ở `appsettings.json`, mục `PawAI`, hoặc bằng biến môi trường `PawAI__Tên` (ví dụ `PawAI__BotDelaySeconds=10`).

| Tên | Mặc định | Ý nghĩa |
|---|---|---|
| `DbPath` | `data/pawai.db` | File SQLite. Docker: `/data/pawai.db`. |
| `BehindProxy` | `false` | `true` khi chạy sau Caddy, để biết IP thật của người chơi. |
| `BotDelaySeconds` | `6` | Chờ người thật bấy nhiêu giây rồi mới thả người chơi ảo. |
| `GuestPerHourPerIp` | `30` | Mỗi IP tạo tối đa bấy nhiêu tài khoản khách mỗi giờ. |
| `RedeemPerHourPerIp` | `30` | Mỗi IP nhập mã chuyển máy tối đa bấy nhiêu lần mỗi giờ. |
| `ReadyTimeoutSeconds` | `15` | Một bên chưa vào màn đấu sau bấy nhiêu giây thì trận vẫn bắt đầu. |
| `ParkNeighbours` | `6` | Giờ đông nhất, công viên vắng hơn bấy nhiêu bé thì hàng xóm của game dắt bé ra chơi cùng, có ghi rõ; khuya thì ít hơn, khoảng 2/3 (0 = tắt). Máy chủ đang đặt số riêng thì giữ số đó. |
| `FrameEveryTicks` | `1` | Cứ bấy nhiêu bước gửi nhịp trận 1 lần (1 = 30 tin / giây). |
| `Verify` | `Enforce` | Kiểm dữ liệu chơi: `Enforce`, `Observe` hoặc `Off` (mục 8). Trong `.env`: `PAWAI_VERIFY`. |
| `AllowDev` | `false` | Bản Dev giữ nguyên số chỉnh bằng bảng DEV. Chỉ bật ở máy chủ thử. `PAWAI_ALLOW_DEV`. |
| `AllowOldBuilds` | `true` | Còn nhận bản game chưa có phần kiểm. `PAWAI_ALLOW_OLD_BUILDS`. |
| `TransferCodeDays` | `7` | Số ngày mã chuyển máy còn hạn. |

Cổng mặc định là `5080`. Đổi bằng `--urls http://0.0.0.0:6000` hoặc biến `ASPNETCORE_URLS`.

## 5. API

| Đường dẫn | Việc |
|---|---|
| `GET /` | Kiểm tra máy chủ còn sống. |
| `GET /v1/time` | Giờ máy chủ. |
| `GET /v1/season` | Lịch mùa của game (không cần đăng nhập). |
| `GET /v1/notices` | Thư gửi mọi người chơi (không cần đăng nhập). |
| `POST /v1/auth/guest` | Tạo tài khoản khách. |
| `POST /v1/auth/redeem` | Nhập mã chuyển máy. |
| `GET /v1/me` | Hồ sơ + giờ + rank + bản lưu mới nhất. |
| `PUT /v1/me/name` | Đổi biệt danh. |
| `GET /v1/save` · `PUT /v1/save` | Tải về / tải lên file game. Trả lời kèm phần máy chủ đã chỉnh (`Fix`). 409 `conflict` = máy chủ có bản mới hơn do game cũ gửi; 409 `forked` = bản mới hơn của mạch chơi khác, máy phải tải về. 426 = bản game cũ, máy chủ không nhận nữa. |
| `POST /v1/transfer-code` | Xin mã chuyển máy. |
| `POST /v1/purchases` | Kiểm 1 biên lai nạp tiền: `valid`, `invalid` hoặc `unknown` (hỏi lại sau). |
| `GET /v1/purchases` | Đơn đã trả tiền của tài khoản (đơn nào đã hoàn tiền) + cửa hàng máy chủ kiểm được. |
| `POST /v1/apple/notifications` | Apple báo hoàn tiền (App Store Server Notifications V2, chỉ tin khi có chữ ký của Apple). |
| `GET /v1/friends` | Mã kết bạn của mình, danh sách bạn, lời mời đến / đi. Các lệnh đổi danh sách bên dưới cũng trả danh sách mới. |
| `POST /v1/friends/add` · `POST /v1/friends/{id}/accept` | Gửi lời mời bằng mã · nhận lời mời. |
| `DELETE /v1/friends/{id}` (`?block=1` = chặn) | Từ chối / hủy bạn / chặn. |
| `GET /v1/friends/{id}/chat` · `POST /v1/friends/{id}/chat` | Đọc (đánh dấu đã đọc) · gửi tin nhắn. |
| `POST /v1/friends/{id}/visit` | 2 bé vừa chơi với nhau: cộng điểm thân. |
| `PUT /v1/me/gate` | Đóng / mở cổng vườn (GDD G116). Đóng thì khách đang ở trong chơi nốt rồi về. |
| `POST /v1/friends/{id}/knock` · `DELETE ...` · `POST .../knock/answer` | Xin qua chơi lúc cổng đóng (hiệu lực 15 phút) · rút lời xin · chủ nhà trả lời. |
| `PUT /v1/me/pet` | Gửi bé của mình lên cho bạn bè qua thăm / đấu lúc mình vắng. |
| `GET /v1/pvp` | WebSocket tìm trận + PvP + khiêu chiến bạn + báo tin nhắn / lời mời mới + công viên chung và vườn có khách (tin `park.*`). |

Đường dẫn nào cần đăng nhập thì gửi header `Authorization: Bearer <mã đăng nhập>`. Tin nhắn có dạng như trong `Assets/PawAI/Scripts/Online/Protocol.cs`. Khi đổi luật trận hoặc tin nhắn thì tăng `NetProto.Version`: bản game cũ sẽ được báo "hãy cập nhật".

## 6. Nạp tiền (GDD G90)

Máy chủ kiểm mọi biên lai trước khi game cộng Ngọc. Chưa cài gì ở mục này thì phần còn lại của máy chủ vẫn chạy, chỉ là nút trả tiền trong game bị khóa.

| Tên | Mặc định | Ý nghĩa |
|---|---|---|
| `GoogleKeyFile` | trống | File khóa JSON của tài khoản dịch vụ Google, có quyền xem đơn hàng trong Play Console. |
| `GooglePackage` | `com.tiedee.pawai` | Tên gói Android. |
| `AppleRootCert` | trống | File `AppleRootCA-G3.cer`, tải ở trang chứng thư của Apple. Đây là chứng thư công khai, không phải khóa. |
| `AppleBundle` | `com.tiedee.pawai` | Bundle ID iOS. |
| `AllowSandbox` | `false` | `true` = nhận cả đơn thử (người thử trên Play, Sandbox, TestFlight). |

**Cài trên VPS:** chép 2 file vào `Server/secrets/` (thư mục này không lên git), mở dòng tương ứng trong `.env`, rồi `docker compose up -d --build`. Nhật ký lúc mở phải có dòng `Nạp tiền: Google Play bật, App Store bật`.

**Lúc Apple duyệt app:** người duyệt mua bằng tài khoản Sandbox, nên phải để `PAWAI_ALLOW_SANDBOX=true` trong thời gian đó. Bán thật rồi thì đổi về `false`.

**Khóa lộ thì sao:** vào Google Cloud xóa khóa cũ, tạo khóa mới, chép đè. Đừng gửi file khóa qua chat hay đưa lên git.

- Google: hỏi `purchases.productsv2` của Play Developer API. Đơn chờ duyệt, Google lỗi hay thiếu quyền trả `unknown`: game giữ đơn và hỏi lại.
- Apple: tự kiểm chữ ký JWS và chuỗi chứng thư tới đúng chứng thư gốc trên, không gọi ra ngoài.
- Hoàn tiền: mỗi giờ hỏi Google danh sách đơn bị hoàn (`purchases.voidedpurchases`, tài khoản dịch vụ cần quyền xem dữ liệu tài chính); Apple tự gọi vào `/v1/apple/notifications`. Bảng `refunds` nhớ các đơn này, máy người chơi thu lại phần Ngọc chưa tiêu ở lần nối sau.
- Bảng `purchases` nhớ băm của mã giao dịch và tài khoản đã nhận. Biên lai đã dùng ở tài khoản khác thì từ chối.

## 7. Gửi thư vào hòm thư của người chơi (GDD G93)

Chạy trên VPS, trong thư mục `Server`. Mọi người chơi thấy thư ở lần mở app sau, hoặc trong 10 phút nếu đang chơi. Không phải khởi động lại máy chủ.

```bash
docker compose exec pawai dotnet PawAI.Server.dll notice "Bảo trì tối nay" "Máy chủ nghỉ từ 23:00 tới 23:30.\nTiến độ của bạn không bị ảnh hưởng."
```

```bash
docker compose exec pawai dotnet PawAI.Server.dll notice list
```

```bash
docker compose exec pawai dotnet PawAI.Server.dll notice remove 12345
```

- Xuống dòng bằng `\n`. Tiêu đề tối đa 60 ký tự, nội dung 1.000 ký tự, chữ thuần (không link bấm được).
- `remove` dùng mã in ra ở `list`. Máy người chơi gỡ thư đó ở lần nối sau.
- Thư tự hết hạn sau 60 ngày. Thư nằm ở `/data/notices.json`, cùng volume với dữ liệu nên cập nhật máy chủ không mất.
- Chạy thử trên Mac: `cd Server/PawAI.Server && dotnet run -- notice "Tiêu đề" "Nội dung"`.

## 8. Kiểm dữ liệu chơi (GDD G105)

Game ghi một **sổ thu chi** ngay trong file lưu (`GameSave.Book`): Coin vào từ đâu, ra bao nhiêu, món nào vào / ra túi, Ngọc tiêu vào gì. Sổ chỉ cộng dồn. Có mạng thì cả file lên máy chủ như trước, máy chủ so với **sổ cái** của nó (bảng `ledgers`) rồi tính lại bằng luật của game và **ngày thật của máy chủ**. Code ở `Server/PawAI.Server/Audit/`.

| Thứ | Ai quyết định | Sai thì sao |
|---|---|---|
| Ngọc, VIP, đồ mua bằng Ngọc | Máy chủ: đơn đã trả tiền trừ món đã đổi | Về đúng số máy chủ tính, cả khi máy bị thiếu |
| Coin | Máy chủ: số lần trước + phần thu hợp lệ - phần chi. Nguồn hằng ngày có trần theo ngày thật, thưởng 1 lần tính từ sao / mốc | Bớt phần thừa |
| Túi đồ | Máy chủ: số lần trước + mua / quà - đã dùng | Bớt món thừa. Món đã dùng hết thì thôi, không ghi nợ |
| Giờ lớn, giai đoạn, sao | Máy tính, máy chủ chặn số không thể có | Kéo về mức nhiều nhất có thể. Không bao giờ xóa bé |
| 1vs1 | Máy chủ chạy trận; bé phải đúng giai đoạn đã kiểm, chỉ số kẹp về mức bé đó có thể có | Báo thử lại sau vài giây |
| Vườn rau, phụ kiện, tình thân, nhật ký, não của bé | Máy. Không đổi ra lợi thế với người khác | Không kiểm |

### Đưa bản này lên

Máy chủ lên **trước** hoặc cùng lúc với game. Bản game cũ vẫn lưu được lên máy chủ mới, bản game mới vẫn chạy với máy chủ cũ (chỉ là chưa được kiểm). Phần này không đổi `NetProto.Version`.

1. Sao lưu `pawai.db` (lệnh ở mục 3). Máy chủ tự thêm bảng và 1 cột mới vào file dữ liệu cũ.
2. Trong `.env` thêm `PAWAI_VERIFY=Observe`, rồi `git fetch && git checkout claude/main && git pull`, `cd Server && docker compose up -d --build`.
3. Phát hành bản game mới. Vài ngày sau chạy `docker compose exec pawai dotnet PawAI.Server.dll audit`. Người chơi bình thường mà bị ghi lỗi thì báo lại để nới trần, đừng bật sửa vội.
4. Danh sách sạch thì đổi `PAWAI_VERIFY=Enforce`, `docker compose up -d`. Lúc đó mọi người giữ nguyên số đang có, máy chủ không phạt chuyện cũ.
5. Khi mọi người đã cập nhật: `PAWAI_ALLOW_OLD_BUILDS=false`. Trước bước này, app sửa lại có thể giả làm bản cũ để không bị kiểm.

**Lùi lại:** đổi `PAWAI_VERIFY=Observe` (hoặc `Off`) rồi `docker compose up -d`. Không mất dữ liệu, game không phải build lại. Muốn về hẳn bản máy chủ cũ cũng được: bảng và cột mới nằm yên, bản cũ không đọc tới.

**Mất file dữ liệu, hoặc khôi phục `pawai.db` từ bản sao lưu cũ:** đặt `PAWAI_VERIFY=Observe` **trước khi** mở lại máy chủ. Các đơn Ngọc sau bản sao lưu không còn trong bảng `purchases`, để `Enforce` là người đã trả tiền bị trừ Ngọc.

### Xem và xử lý

```bash
docker compose exec pawai dotnet PawAI.Server.dll audit
```

```bash
docker compose exec pawai dotnet PawAI.Server.dll audit p0123456789ab
```

```bash
docker compose exec pawai dotnet PawAI.Server.dll audit trust p0123456789ab
```

- `audit` = 20 lần chỉnh gần nhất. Thêm mã người chơi = của riêng người đó + số đang được công nhận.
- `trust` = lần gửi sau của người đó, máy chủ nhận nguyên số trên máy họ (1 lần). Dùng khi họ bị chỉnh oan và đã được bù.
- 3 bản gần nhất mà máy gửi lên lúc bị chỉnh được giữ ở bảng `spare_saves` trong 30 ngày, để còn lấy lại.
- Thấy dòng `Coin` với nguồn lạ: game mới hơn máy chủ, cập nhật máy chủ.

### Còn làm được gì

- Khai đã nhận quà ngày, đào kho báu, mong muốn... mà không chơi: được, nhưng không quá mức 1 ngày của người chăm nhất.
- Khai qua màn săn / tầng tháp vừa tầm của bé: được. Máy chủ không xem lại từng trận săn.
- Xóa app, tạo tài khoản mới với file lưu "cũ" giả: nhận được tối đa bằng số Coin của người chơi chăm 90 ngày. Ngọc thì không.
- Không bao giờ nối mạng: trên máy họ hiện gì cũng được, nhưng không dùng Ngọc, không đấu 1vs1 với ai.

## 9. Bạn bè và công viên (GDD G103, G108)

Cần cả 2 thứ: **máy chủ bản này** và địa chỉ máy chủ trong `Assets/PawAI/Resources/PawAIServer.txt`. Thiếu 1 trong 2 thì game vẫn chạy, nhưng bạn bè là "hàng xóm" của game và công viên chỉ có bé hàng xóm.

**Đưa lên:** làm đúng các bước ở mục 8, không có bước riêng. Máy chủ tự thêm bảng bạn bè (`friend_codes`, `friend_requests`, `friends`, `friend_blocks`, `messages`, `pet_cards`) và cột `matches.friendly` vào file dữ liệu cũ. Công viên không lưu gì.

**Thử trên máy Mac:** chạy máy chủ như mục 1, nối 2 điện thoại bản Dev vào cùng địa chỉ, rồi làm theo `Docs/BUILD.md` mục 39 và 40.

**Máy chủ cũ với game mới:** mục Bạn bè báo máy chủ cần cập nhật, công viên chuyển sang chơi với bé hàng xóm sau vài giây. **Máy chủ mới với game cũ:** chạy như trước.

**Nét riêng của bé (GDD G111):** máy chủ cần bản từ 02/01/2027 mới chuyển nét riêng cho máy khác. Bản cũ hơn vẫn chạy, chỉ là bé người khác đi dáng chung. Không có bước riêng, không đổi dữ liệu.

**Cờ ca-rô (GDD G113):** cũng cần bản mới thì bé của bạn mới chơi đúng sức của nó và trò này mới được tính điểm thân. Không có bước riêng, không đổi dữ liệu.

**Xóm người chơi ảo (GDD G114):** máy chủ cần bản mới thì công viên mới đông hơn, biết tên từng hàng xóm để kết bạn tại chỗ, và 1vs1 mới ghi "(hàng xóm)". Bản cũ vẫn chạy như trước. Không có bước riêng, không đổi dữ liệu, không tốn thêm chỗ lưu.

**Cổng vườn, nhiều khách (GDD G116):** cần bản mới thì đóng cổng mới chặn được bạn thật, lời xin qua chơi mới tới hòm thư, và nhiều người mới gặp nhau trong 1 vườn. Máy chủ tự thêm bảng `gates` và `visit_asks`, không có bước riêng. Ai chưa đụng tới cổng thì coi như đang mở. Bản cũ: game mới vẫn qua nhà bạn được như trước (2 bé), thẻ cổng báo rõ là chưa chặn được bạn thật. Máy bạn bè còn dùng game cũ thì vẫn mở được cảnh thăm dựng trong máy họ, nhưng không vào vườn thật của bạn và không được điểm thân khi cổng đóng.

**Lùi về máy chủ cũ:** bảng và cột mới nằm yên, lên lại bản mới thì bạn bè và tin nhắn còn nguyên.

## 10. Đổi mùa trong game (GDD G112)

Mùa áp cho mọi người chơi, cả vườn lẫn đi dạo. Máy người chơi nhận ở lần mở app sau, hoặc trong 10 phút nếu đang chơi. Không phải khởi động lại máy chủ.

```bash
docker compose exec pawai dotnet PawAI.Server.dll season spring
```

```bash
docker compose exec pawai dotnet PawAI.Server.dll season summer 2027-05-01
```

```bash
docker compose exec pawai dotnet PawAI.Server.dll season list
```

```bash
docker compose exec pawai dotnet PawAI.Server.dll season remove 2027-05-01
```

- 4 mùa: `spring`, `summer`, `autumn`, `winter`. Không ghi ngày là đổi ngay; có ngày thì đổi lúc 0 giờ sáng giờ Việt Nam ngày đó.
- Hiện chỉ **mùa xuân** có cảnh riêng. Mùa khác chỉ đổi tỉ lệ nắng mưa tuyết (mùa đông nhiều tuyết).
- Chưa đặt lần nào thì game là mùa xuân. Lịch nằm ở `/data/seasons.json`.

## 11. Giới hạn của giai đoạn thử nghiệm

- **File sao lưu có cả chữ.** File game tải lên gồm tên chủ, nhật ký, sổ kỷ niệm và 12 câu chat gần nhất với bé (đã vậy từ khi có sao lưu, để chuyển máy không mất trí nhớ của bé). Tin nhắn bạn bè nằm ở bảng `messages` (200 tin gần nhất mỗi cặp, hủy bạn là xóa). Phần kiểm chỉ đọc số, bảng `audits` và `ledgers` không có chữ nào của người chơi.
- **Tài khoản khách mất nếu xóa app mà chưa lấy mã chuyển máy.** Đăng nhập Google / Apple làm sau. Trên iOS, có đăng nhập Google thì bắt buộc có thêm "Sign in with Apple".
- **1 máy chủ, 1 file SQLite.** Đủ cho vài nghìn người. Khi đông hơn:
  - chuyển sang PostgreSQL;
  - tách phần PvP ra nhiều máy hoặc sang Photon. Giao diện `INetworkManager` giữ nguyên, nên không phải sửa màn tìm trận / màn đấu.
- **Giờ máy chủ chỉ có tác dụng khi có mạng.** Chỉnh giờ lúc tắt app thì lần mở đầu tiên vẫn lợi được vài giây cho tới khi đồng bộ xong. Giờ bị chỉnh lùi về thì không bị trừ ngược.
