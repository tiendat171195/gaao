# PawAI

Game nuôi thú ảo 3D cho Android / iOS (Unity 6.3 LTS, URP, C#). Plan: `Docs/PLAN.md` · Thiết kế: `Docs/GDD.md` · Tiến độ: `Docs/PROGRESS.md` · **Cài môi trường + build Android trên Mac: `Docs/BUILD.md`** · **Máy chủ riêng (tài khoản, sao lưu, PvP): `Server/README.md`**.

## Mở project lần đầu

1. Cài **Unity 6.3 LTS** qua Unity Hub, chọn thêm module Android Build Support (và iOS nếu có Mac).
2. Unity Hub ▸ **Add project from disk** ▸ chọn thư mục gốc repo này. Nếu Hub hỏi bản Editor thì chọn bản 6.3 bạn đã cài.
3. Đợi Unity import xong. Nếu Package Manager báo lỗi phiên bản URP / Test Framework: **Window ▸ Package Manager**, chọn package đó rồi bấm cài bản được gợi ý.
4. Menu **PawAI ▸ Setup Project**. Bước này tự làm các việc sau:
   - Tạo + gán URP Asset.
   - Tạo material gốc `Resources/PawAI/LitBase`.
   - Đặt Active Input Handling = Input Manager (Old). Project không dùng package Input System. Cảnh báo vàng "Input Manager is a legacy feature" là bình thường.
   - Cho phép xoay dọc / ngang.
   - Tạo scene `Assets/PawAI/Scenes/Main.unity`.
   - Nếu Unity hiện hộp thoại "khởi động lại" thì tắt mở lại Unity.
   - Nếu bước tạo URP báo lỗi, làm tay: **Assets ▸ Create ▸ Rendering ▸ URP Asset (with Universal Renderer)**, rồi kéo asset vào **Project Settings ▸ Graphics ▸ Default Render Pipeline**.
5. Game view chọn độ phân giải **1080x1920 (dọc)**, mở scene `Main`, bấm **Play**.
6. Commit luôn các file `.meta` Unity vừa sinh để giữ GUID ổn định.

**Build Android:** menu **PawAI ▸ Build Android ▸ Dev (APK)** (có bảng DEV) / **Dev + chạy trên điện thoại (USB)** / **Release (APK)**. File ra ở `Builds/Android/`. **Build iOS:** **PawAI ▸ Build iOS ▸ Dev / Release (project Xcode)**, ra `Builds/iOS/`, mở bằng Xcode để ký + cài vào iPhone. Hướng dẫn từng bước (cài module, bật gỡ lỗi USB / Developer Mode, cài APK, ký bằng Apple ID, lỗi hay gặp): `Docs/BUILD.md`.

**Nếu thú trông không đúng:**
- Thú là các khối vuông tròn (thú tạm): chưa nạp được model Gen 1. Xem Console có dòng `[PawAI] Không nạp được model Gen 1`. Thử chuột phải thư mục `Assets/PawAI/Resources/Pets/Gen1` ▸ **Reimport**.
- Thú màu hồng tím: shader lỗi trên máy đó. Mở bảng **DEV** ▸ bấm **URP Lit** để chạy tạm, rồi gửi tôi lỗi đỏ trong Console.

## Điều khiển trong vườn (không có nút nào)

| Thao tác | Kết quả |
|---|---|
| Chạm xuống đất | Thú chạy tới đó (bé đang ngủ thì không dậy, chỉ hiện dòng nhắc cách gọi bé dậy) |
| Kéo trên mặt đất | Kéo camera. Thả tay khoảng 2,5 giây thì camera quay lại theo thú |
| 2 ngón chụm / mở · xoay 2 ngón · 2 ngón kéo lên xuống | Phóng to thu nhỏ · xoay vườn · đổi góc nhìn (máy tính: lăn chuột, giữ chuột phải kéo). Hòm thư có nút về góc mặc định |
| Chạm 2 lần vào **chòi ngủ** | Bé vào chòi ngủ, kể cả đang ngủ ngoài vườn hay chưa buồn ngủ. Không chạm thì bé tự ngủ ngoài vườn |
| Chạm vào thú | Thú quay lại nhìn, nhảy mừng, mắt híp, tim bay. Chạm 3 lần liền = cù (cười khúc khích). Đang ngủ: chạm 1 lần bé chỉ cựa mình, chạm thêm lần nữa ngay sau đó bé mới dậy |
| Xoa qua lại trên người thú | Vuốt ve: thú đứng yên lim dim, dụi đầu theo tay, vẫy đuôi, tim bay, gừ gừ (+ vui). Đang ngủ vẫn vuốt được |
| Kéo thú ra xa | Thú chạy theo ngón tay (dắt). Thả vào **hồ** thì tắm, thả vào **chòi ngủ** thì vào chòi ngủ, thả lên **ghế gỗ** thì ngồi nghỉ |
| Vuốt **quả bóng** (đồ chơi) | Ném bóng: thú chạy nhặt, ngậm mang về chỗ bạn ném. Chạm bóng = đá nhẹ |
| Giữ + kéo **cần lông vũ** | Chùm lông bay theo ngón tay, thú đuổi theo vồ |
| Chạm **máy bong bóng** / chạm bong bóng | Thổi 8 bong bóng, thú nhảy đớp / bong bóng vỡ |
| Chạm **ghế gỗ** · **đèn lồng** · **cối xay gió** · **vòm hoa** | Thú ra ghế ngồi · đèn lấp lánh, thú ngước nhìn · thú ra ăn túi bánh (mỗi ngày 1 túi) · bướm bay tới rủ thú đuổi |
| Kéo quả táo từ **khay ở chòi ăn** (bên trái) thả lên thú | Cho ăn. No rồi thì thú lắc đầu |
| Chạm **luống đất** ở vườn rau (trước chòi ăn) | Nhờ bé làm: trống thì chọn hạt để bé gieo · có sâu thì bé bắt · đất khô thì bé đi lấy nước tưới · có ánh lấp lánh thì bé hái tha ra giỏ · đất còn ẩm thì xem thẻ cây |
| Chạm **khay ăn** hoặc **giỏ quả** cạnh khay | Thẻ "Cho bé ăn": món trong túi + quả trong giỏ, chọn món nào cũng bày vào khay · **Nấu món** (2 quả → 1 món) · **Hộp món** (cho bé ăn món đã nấu) (Phase 13) |
| Chạm vào khay đồ ăn | Thú chạy tới chòi ăn |
| Chạm vào **quầy hàng** (góc trái phía trước vườn) | Mở quầy: thức ăn, pháo hoa / đèn trời, thuốc / vitamin / nước tăng lực, túi đồ |
| Chạm vào **hình nộm** ở sân sau | Bé ra cào móng; Adult trở lên hay khoe chiêu của mình. +6 Sức mạnh mỗi lần, tối đa 30 / ngày |
| Chạm vào **hòm thư** (cạnh cổng vườn) | Đọc thông báo của game (G93) |
| Chân mèo ▸ **Cài đặt** | bật / tắt âm thanh, bật / tắt thông báo nhắc chăm bé (trên điện thoại), tài khoản (biệt danh, mã chuyển máy) khi có máy chủ, xem lại hướng dẫn, copy mã DNA, phiên bản game |
| Chạm vào **cổng thi đấu** (huy hiệu 2 kiếm, thảm đỏ, 2 chậu lửa ở sân sau) | 2 ô chọn: **1vs1** (bậc, Elo, Tìm trận, Đấu tập) · **Leo tháp** |
| Chạm **cuốn sổ trên gốc cây** (bên trái ổ ngủ) | Sổ tay của bé: Tình thân / Sở thích / Trò / Kỷ niệm / Đi dạo / Nhật ký. Trái tim trên sổ đập là có quà / kỷ niệm / trang nhật ký mới (Phase 12–13) |
| Chạm **hộp quà** trên bãi cỏ | Mở quà bé tặng hôm nay (từ tình thân Thân thiết) |
| Chạm **biển gỗ** góc sau bên trái vườn | Chọn **Đi dạo cùng bé** (không có quái) hoặc **Săn quái** (Thám hiểm) |

Thú tự làm khi rảnh: đi lang thang; đói thì tới chòi ăn đứng chờ; buồn ngủ thì nằm ngủ ngay trong vườn: bãi cỏ, bóng cây, ghế gỗ, tùy bé thích (ban đêm buồn ngủ sớm hơn, ngủ một mạch tới sáng); hơi mệt thì ra ghế gỗ ngồi (nếu có); chán thì tự đẩy bóng chơi (nếu có bóng); bướm ở vòm hoa bay tới thì đuổi theo. Thân với bạn rồi thì mỗi ngày chạy ra chào bạn, tặng quà, và lúc vui tự làm trò cho bạn xem (Phase 12). Bé còn nói chuyện bằng bong bóng trên đầu, thỉnh thoảng nghĩ ra 1 điều muốn bạn làm, và phản ứng với mưa / cầu vồng (Phase 13).

**Mẹo hướng dẫn:**
- Khung "Mẹo" nền vàng hiện ở dưới màn hình đúng lúc cần. Mỗi mẹo hiện 1 lần, tự làm trước thì mẹo đó bỏ qua. Các mẹo cách nhau tối thiểu 25 giây.
  - Mở đầu: chạm đất → vuốt ve → dắt thú.
  - Khi đói / bẩn / buồn ngủ / ốm.
  - Sau một lúc chơi: camera → kho báu → vườn rau → sổ tay của bé → quầy hàng → đi dạo → hòm thư → hình nộm → Thám hiểm → cổng thi đấu. Trời tối lần đầu: mẹo ban đêm.
  - Lần đầu bé có mong muốn: mẹo bong bóng mong muốn. Giỏ quả lần đầu đủ quả để nấu: mẹo nấu món (Phase 13).
- Lúc bạn không mở game bé vẫn sống riêng: làm nốt việc bạn nhờ, rồi chơi, ngủ theo tính nết của chính bé. Mở lại thấy bé đang làm dở việc của mình, không có dòng tóm tắt (GDD G107)
- Hòm thư ▸ **Xem lại hướng dẫn** để hiện lại từ đầu.

## Thú "nói" bằng hình (không có thanh số)

| Trạng thái | Hình |
|---|---|
| Đói (no < 35) | Cứ khoảng 9 giây lại quay đầu nhìn chòi ăn, kêu "mi-meo", hiện bong bóng có quả táo |
| Bẩn (sạch < 40) | Lông xỉn + lấm lem, 2 con ruồi bay quanh (sạch < 15 thì 4 con) |
| Buồn ngủ (năng lượng < 30) | Mắt díp dần, tai + đuôi cụp, thỉnh thoảng ngáp |
| Đang ngủ | Nhắm mắt, nằm xuống, thở chậm, chữ Z bay lên |
| Bình thường | Chớp mắt, ngó nghiêng, vẫy đuôi, giật tai |

Số ngưỡng nằm ở `ExpressionConfig` (C# thuần), chỉnh được không cần sửa code.

## Bệnh, chết vĩnh viễn, trứng mới (Phase 2.1)

**Đồng hồ bỏ bê** chỉ về 0 khi **chăm đủ**, tức cả 4 nhu cầu ≥ 60 cùng lúc. Bỏ bê liên tục thì:

| Bỏ bê | Giai đoạn | Thú trông thế nào |
|---|---|---|
| 24 giờ | Mệt | Mắt hơi lờ đờ, đi chậm, lười đi lang thang. Chăm đủ là khỏi ngay |
| 72 giờ (3 ngày) | Ốm | Lông nhợt, run, túi chườm trên đầu. Đi chậm, không chạy, hay về ổ nằm. Không chịu xuống hồ |
| 120 giờ | Nguy kịch | Như Ốm nhưng nặng hơn: có đám mây mưa nhỏ trên đầu, nằm gần như cả ngày |
| 168 giờ (7 ngày) | Mất | Nằm xuống, hồn bay lên. Khu tưởng niệm có thêm bia mộ |

**Chữa Ốm / Nguy kịch:** chăm đủ không tự khỏi, phải chăm kỹ.
- **Bước 1 — 1 lượt chăm kỹ:** làm đủ 3 việc trong vòng 12 giờ:
  - **Cháo:** kéo đồ ăn từ khay, lúc thú ốm khay đưa ra bát cháo.
  - **Đắp chăn:** để thú ốm nằm nghỉ (bé tự nằm trong vườn), hoặc chạm 2 lần vào chòi ngủ cho bé vào chòi.
  - **Lau người:** chạm vào thú, khăn ấm sẽ lau qua. Thú đang ngủ cũng không bị đánh thức.
- **Bước 2 — giữ hồi phục:** xong lượt đầu thì thú bắt đầu hồi phục, có dấu + xanh bay lên. Mỗi lượt chỉ giữ hồi phục thêm 12 giờ, nên cứ 12 giờ làm thêm 1 lượt.
- **Khỏi:** Ốm khỏi sau 24 giờ hồi phục, Nguy kịch sau 48 giờ.
- **Tái phát:** đang hồi phục mà quá 24 giờ không chăm gì thì tái phát.
- **Thuốc:** mua ở **quầy hàng** (thuốc cảm 50 Coin chữa Ốm, thuốc đặc trị 120 Coin chữa cả Nguy kịch; lần ốm đầu được tặng). Uống xong là bắt đầu hồi phục. Sau đó chỉ cần chăm thường (cho ăn, lau, vuốt ve...) để giữ hồi phục, không cần đủ 3 việc chăm kỹ.

**Khi thú mất:**
- Bia mộ ở góc tưởng niệm ghi tên, số ngày đã sống, rank cao nhất (có từ Phase 4.3) và mã DNA. Chạm vào bia để đọc chữ to.
- Trong ổ có 1 quả trứng mang đúng 1 trait của thú cũ, ví dụ dạng đuôi, màu lông hoặc dạng tai.
- 24 giờ sau trứng lắc lư và lấp lánh. Chạm vào để trứng nở, rồi đặt tên cho thú mới.

## Tiến hóa, chỉ số, lực chiến (Phase 2.2)

**Giai đoạn theo tuổi:** Baby (ngày 0) → Child (ngày 3) → Teen (ngày 7) → Adult (ngày 14) → Ultimate (từ ngày 30, nếu đủ điều kiện). Dáng thân lớn dần, đổi mượt, không đổi đột ngột:
- Child: lớn đều.
- Teen: nghiêng dần về dạng sắp thành. Màu lông và tỉ lệ thân (DNA) cũng trượt dần, mỗi ngày 1 bước.
- Adult: thành hẳn 1 trong 5 dạng, có quầng sáng + tiếng chuông lúc tiến hóa.

**Điểm tập 4 hướng.** Mỗi hướng chủ động có giới hạn 30 điểm / ngày:

| Hướng | Có được khi |
|---|---|
| Sức mạnh | Săn quái; hoặc chạm **hình nộm** cho bé ra cào móng / khoe chiêu, tốn năng lượng + no bụng. Ốm hoặc quá mệt thì thú lắc đầu |
| Tốc độ | Dắt thú chạy theo ngón tay |
| Chăm sóc | Cho ăn, tắm, vuốt ve, lau người, ngủ đủ giấc (ở đâu cũng được) |
| Bóng tối | Tự tăng khi thú bị bỏ bê hoặc đang ốm |

**Dạng Adult** (chốt lúc lên Adult; tính cách ẩn + seed cộng nhiễu 10–20%):

| Điều kiện | Dạng |
|---|---|
| CareScore < 40 | Bóng Tối |
| Tập cân bằng (không hướng nào trội) | Thép |
| Sức mạnh trội | Lửa |
| Tốc độ trội | Nước |
| Chăm sóc trội + CareScore ≥ 70 | Ánh Sáng |
| Chăm sóc trội nhưng CareScore < 70 | Dạng của hướng mạnh thứ 2 |
| Bóng tối trội | Bóng Tối |

- **CareScore** = trung bình mức chăm (trung bình 4 nhu cầu) của 7 ngày gần nhất; giờ đang ốm chỉ tính nửa.
- **Ultimate** cần: CareScore ≥ 80, thuộc đủ 4 chiêu (Phase 3.2) **hoặc 4 trò** (Phase 12, không cần đánh nhau), 7 ngày không bệnh. Ultimate to hơn chút và có 3 đốm vàng bay quanh.
- **Chỉ số + lực chiến** theo GDD G8, giảm khi mệt / ốm. Vườn không hiện số; chỉ xem được trong bảng DEV. Khi đấu, thú dùng đúng chỉ số này.

## Sân sau: hình nộm và cổng thi đấu

- Mode đánh với hình nộm (Huấn luyện, Đấu thử, Sổ chiêu) **đã bỏ**. Đánh nhau giờ có Săn quái, 1vs1 và Leo tháp.
- **Hình nộm (1 con):** đồ chơi của bé. Chạm vào thì bé ra cào móng, Adult trở lên hay khoe chiêu. Bé rảnh cũng tự ra.
- **Cổng thi đấu:** chạm vào đâu trên cổng cũng mở 2 ô **1vs1** và **Leo tháp**. Cũng mở được từ nút chân mèo ▸ **Đấu trường**.

## Ngày / đêm (Phase 10.1)

- Vườn sáng / tối theo **giờ trên máy**: bình minh cam hồng, trưa sáng trắng ấm, chiều tà vàng cam, chạng vạng tím, đêm ánh trăng xanh. Trời đổi mượt.
- Đêm: đom đóm lập lòe (có con bay tới chỗ bé), sao + trăng lấp lánh trên mặt hồ, đèn nấm cạnh ổ + đèn lồng ở cửa chòi ăn tự sáng, tiếng dế thay tiếng chim, thỉnh thoảng có cú mèo.
- Từ 21:30 tới 6:00 bé buồn ngủ sớm hơn và ngủ một mạch tới sáng. Chạm bé là bé dậy chơi thêm 1 lúc.
- Màn đấu / săn quái luôn sáng như buổi trưa.
- Hòm thư ▸ **Ngày / đêm theo giờ máy** để tắt (vườn luôn sáng, bé không có giờ đi ngủ). Số liệu: GDD G23.

## Vườn rau (Phase 10.2)

- **3 luống đất** cạnh góc cát, cách nhau 1,25 m. Chạm luống là nhờ bé, **mọi việc bé làm**: gieo hạt, tưới bằng lá sen, bắt sâu, hái quả tha ra giỏ. Nhờ mấy luống liền thì bé làm lần lượt (luống chờ có dấu chân); bé ngủ hay ốm thì việc chờ tới khi bé dậy / khỏe. Số liệu: GDD G98.
- Cây lớn theo giờ thật, kể cả lúc tắt app, chừng **1 / 3 / 5 / 7 ngày** tùy cây. Mỗi lần tưới đất ẩm 8 giờ (sẫm màu); **đất khô thì cây gần như đứng lại** (chậm còn 1/4), lá rũ xuống và có giọt nước lơ lửng trên luống để nhắc. Tưới sáng, chiều, tối là đúng hẹn; mỗi ngày tưới 1 lần thì lâu gấp đôi. Cây không chết: chín rồi thì chờ bạn hái.
- Nhìn cây biết ngay tới đâu: hạt → mầm → cây con → cây lớn → ra hoa → quả non → chín. Chạm luống đang ẩm thì mở thẻ nhỏ: cây gì, đất còn ẩm bao lâu, tới mấy giờ.
- Chừng mỗi ngày có 1 con sâu, có sâu thì cây lớn chậm một nửa tới khi bé bắt.

  | Cây | Chín sau (tưới đều) | Số lần sâu tới | Quả | Bé ăn 1 quả |
  |---|---|---|---|---|
  | Dâu tây | 1 ngày | 1 | 4 | no + vui hẳn |
  | Cà rốt | 3 ngày | 3 | 8 | no + năng lượng |
  | Việt quất | 5 ngày | 5 | 10 | no + vui + tập Tốc độ |
  | Bí ngô | 7 ngày | 7 | 3 | rất no + **tăng hẳn 1% Máu và Công** (tối đa +10% mỗi bé) |

- Quả hái được vào **giỏ quả** ngay cạnh khay ăn trước nhà gỗ. Cả hai là **1 chỗ cho ăn**: chạm khay hay chạm giỏ đều mở thẻ "Cho bé ăn" có món trong túi và quả trong giỏ, chọn món nào cũng bày ra đĩa trong khay.
- Hạt giống: nhặt khi săn quái, quà tình thân, quà lên Teen (quầy không bán, 22/12). Lần đầu được tặng 3 hạt dâu tây, 2 cà rốt, 1 việt quất, 1 bí ngô.
- Bật thông báo thì có tin "Vườn rau có quả chín rồi!". Số liệu: GDD G24.

## Chăm bé không cần đánh nhau (Phase 12)

Cho người thích chăm sóc bé hơn đánh nhau. Số liệu đầy đủ: `Docs/GDD.md` mục G27–G31.

- **Tình thân** (sổ tay ▸ Tình thân): mỗi việc chăm cho điểm (cho ăn, tắm, chơi: 3 · vuốt ve, ru ngủ, ăn quả vườn, làm trò: 2 · đúng món khoái: 5 · đi dạo: 6 · thuộc trò mới: 8). Mỗi ngày tối đa 45 điểm, mỗi việc tối đa 15 — chăm đều mỗi ngày + làm đủ thứ việc mới nhanh thân. Vắng cả ngày thì mất ít điểm nhưng **không bao giờ tụt cấp**.

  | Cấp | Điểm | Mở thêm |
  |---|---|---|
  | Mới quen | 0 | Trò Ngồi, Xoay vòng · đi dạo Đồi Cỏ Gió |
  | Quen thuộc | 30 | Mỗi ngày bé chạy ra chào bạn · trò Nhảy cao · Rừng Nấm · +20 Coin |
  | Thân thiết | 90 | Mỗi ngày bé tặng quà (Coin, đôi khi hạt giống) · trò Lăn tròn · Hồ Sương · +30 Coin |
  | Gắn bó | 180 | Bé an tâm: đói / bẩn / mệt / buồn chậm hơn 5% · trò Cúi chào · Suối Nước Nóng · +40 Coin |
  | Thương lắm | 320 | Lúc vui bé tự làm trò · trò Nhảy múa · Hang Pha Lê · +60 Coin |
  | Tri kỷ | 500 | Nhu cầu chậm hơn 10% · quà gấp đôi · +100 Coin |

  Bé nuôi từ trước bản này được tặng sẵn tình thân theo số ngày đã nuôi (tối đa Gắn bó).
- **Món khoái** (sổ tay ▸ Sở thích): mỗi bé mê 1 loại quả + 1 đồ chơi theo tính cách. Chưa biết thì sổ tay chỉ có gợi ý — cho bé ăn / chơi thử từng món để khám phá. Đúng món: bé vui gấp bội + thêm tình thân.
- **Dạy trò** (sổ tay ▸ Trò ▸ **Dạy**): màn hiện chuỗi mũi tên (vd Ngồi ↓↓↓, Xoay vòng ←↑→). Vuốt đúng thứ tự ở đâu cũng được; đủ chuỗi thì bé thử làm theo — bé vui / no thì dễ làm được. Đúng 5 lần là thuộc. Mỗi ngày 12 lượt dạy. Trò đã thuộc: **Làm** để bảo bé làm bất cứ lúc nào. **Thuộc 4 trò = đủ điều kiện lên Ultimate thay cho 4 chiêu đấu.**
- **Sổ kỷ niệm** (sổ tay ▸ Kỷ niệm): tự ghi ngày bé chào đời, những lần đầu tiên, lên cấp tình thân, lớn lên, món khoái, trò mới, khỏi ốm, bạn mới, hoa mới... Sinh nhật tròn 1 tuần / 2 tuần / 1 tháng / 50 / 100 / 200 ngày / 1 năm có quà Coin. Bé mất thì sổ kỷ niệm theo bé lên bia mộ.
- **Đi dạo** (biển gỗ ▸ Đi dạo cùng bé, hoặc sổ tay ▸ Đi dạo): bé tự đi theo đường mòn qua đồi cỏ, rừng, suối; **không có quái**, không thua. Bạn chọn lối ở ngã rẽ, theo bé vào các chốn nhỏ.
- **Mùa và thời tiết** (GDD G112): mùa do máy chủ định, đổi cả vườn và đường dạo. Mùa xuân có hoa nở, cánh hoa bay, chim én. Ngày, đêm, mưa, tuyết mỗi lúc gặp thứ khác nhau khi đi dạo.
- **Vật phẩm theo mùa** (GDD G118): mỗi mùa 4 món 3D riêng bày trong vườn và dọc đường dạo. Cây nào, model nào thuộc mùa nào: `Docs/SEASON_ASSETS.md`.
  - **Nhịp đi theo ý bé:** hứng lên thì chạy, tò mò thì rảo bước, buồn ngủ hay mỏi chân thì đi chậm. Muốn nhanh hơn thì bấm **Giục bé** (bé mệt thì bé chịu).
  - **Góc máy:** kéo 1 ngón để xoay, chụm / xoè 2 ngón để xa gần, hoặc bấm **Góc máy** chọn 1 trong 6 góc sẵn.
  - **Mỗi chuyến một khác:** trên trời có lúc có khinh khí cầu, đèn trời, sứa ánh sáng..., chạm vào là có đáp lại. Dọc đường có **bạn tí hon** nấp sau gốc cây, thấy thò đầu ra thì chạm để bạn ấy đi cùng. Bấm **Ném que** cho bé chạy đi nhặt.
  - **3 điều muốn ngắm:** chạm 3 ngôi sao ở góc trên để xem. Làm đủ 3 thì được 1 con tem trong sổ, nhiều tem mở ra điều lạ hiếm.
  - **Chụp ảnh:** ảnh vào **Album** trong game, đồng thời lưu ra thư viện ảnh của máy (album **PawAI**). Không muốn lưu ra máy: nút chân mèo ▸ **Cài đặt** ▸ tắt **Lưu ảnh đi dạo ra máy**.
  - Về nhà có tấm ảnh chuyến đi: bấm **X**, vuốt sang bên hoặc chạm ra ngoài để đóng; chạm vào tấm để mở album.
- **Album ảnh** (nút chân mèo ▸ **Album**): chụp màn hình lúc đang chơi, bấm nút chụp lúc đi dạo, ảnh các mốc lớn lên và bưu thiếp đều nằm ở đây, kèm ngày giờ + tuổi bé. Chạm 1 tấm để xem to, thêm ghi chú hoặc xóa (có 10 giây để Hoàn tác). Android 13 trở xuống: game hiện dải nhỏ hỏi trước khi cất ảnh chụp màn hình. Bé mất thì album vẫn còn.

## Đời sống của bé (Phase 13)

Thêm lý do để ngắm bé mỗi ngày. Số liệu đầy đủ: `Docs/GDD.md` mục G32–G35.

- **Mong muốn của bé:** thỉnh thoảng (cách nhau 12–25 phút, mỗi ngày tối đa 8 lần) bé nghĩ ra 1 điều, hiện thành **bong bóng suy nghĩ** bên trái đầu bé: hình quả / đồ chơi / bọt xà phòng (muốn tắm) / trái tim (muốn được vuốt ve) / dấu chân (đi dạo) / ngôi sao (làm trò) / trăng khuyết (ngủ trưa) / rương (đào kho báu) / bát món nấu.
  - Làm đúng trong 20 phút ("hiểu ý bé"): bé vui hẳn + 5 Coin + tình thân. Quá hạn: bong bóng xẹp, bé buồn xíu.
  - Bong bóng nhấp nháy là sắp hết giờ. Không đoán ra thì xem **sổ tay ▸ Tình thân** (ghi điều bé mong + cách làm).
  - Mỗi tính cách hay đòi khác nhau: bé hiếu động đòi chơi, bé lười đòi ngủ / ăn, bé nhút nhát đòi được vuốt ve...
  - Nhiệm vụ ngày có thêm "Hiểu ý bé 2 lần".
- **Bé nói chuyện:** bong bóng trắng có chữ trên đầu bé — lúc rảnh, khi được chạm, cho ăn, tắm, chơi, nấu món, tặng quà, làm trò, mong muốn... Bé nói theo điều đang cần (đói, buồn ngủ, bẩn...), theo trời (thích hay ghét mưa), theo tính cách và theo tình thân. Bé ngủ thì im.
- **Nhật ký của bé:** bé tự ghi lại việc hai bạn làm trong ngày. Sang ngày mới, vào vườn (sau khi bé ra chào) sẽ mở **trang nhật ký** bé viết về hôm qua, giọng của bé. Vắng mấy ngày thì có trang "bé chờ bạn". Đọc lại ở **sổ tay ▸ Nhật ký** (giữ 30 trang).
- **Thời tiết theo ngày:** nắng đẹp / nhiều mây / mưa phùn / mưa rào, cố định theo ngày.
  - Mây kéo tới thì trời ngả xám, nắng yếu. Mưa có vệt mưa, nước bắn, tiếng mưa rào rào, vũng nước đọng (bé lội qua tóe nước).
  - **Mưa tự tưới vườn rau** (cả lúc bạn vắng).
  - Tạnh mưa ban ngày có **cầu vồng** 1 giờ: bé rũ lông rồi ngước nhìn, vui thêm.
  - Bé thích mưa (hiếu động, tò mò, điềm tĩnh) vui khi trời đổ mưa; bé ghét ướt (kiêu hãnh, nóng nảy, lười biếng) buồn xíu.
  - Dự báo hôm nay ở sổ tay ▸ Tình thân.
- **Nấu ăn** (chạm giỏ quả ▸ **Nấu món**): chọn 2 quả trong giỏ → 1 món. 4 loại quả ra **10 món** (cặp nào cũng ra món; món chưa nấu hiện "món mới ???").
  - Món cất trong **hộp món** (tối đa 5 phần mỗi món). Chạm giỏ ▸ **Hộp món** để cho bé ăn.
  - Món no + vui hơn quả, vài món tập Sức mạnh / Tốc độ (vd Bánh bí ngô: no căng + Sức mạnh; Sinh tố dâu: vui hẳn).
  - Mỗi bé có 1 **món khoái** riêng theo tính cách (sổ tay ▸ Sở thích có gợi ý + **sổ công thức** x/10).
  - Ăn đúng món khoái: bé vui gấp bội + "Phát hiện: bé mê món …!".

## Ra lệnh trò + ảnh của bé (Phase 15)

- **Ra lệnh trò ngay trong vườn:** chạm giữ bé nửa giây (bé đứng nhìn bạn, hiện dấu ?), rồi vuốt mũi tên của trò ở đâu cũng được (camera đứng yên). Đủ chuỗi thì bé làm trò; vuốt sai thì bé lắc đầu.
- **Ảnh của bé:** game tự chụp ảnh bé lúc chào đời, lên giai đoạn, sinh nhật, thân với bạn hơn. Bé mất: bia mộ có ảnh của bé, chạm bia mở album ảnh. Bé mất từ trước bản này: game tự dựng ảnh chân dung theo DNA của bé.
- **Trận đấu:** bỏ hàng ô hướng dẫn chiêu ở góc dưới.
- Bảng DEV ▸ Bộ não ▸ **Chụp ảnh bé** (chụp ngay khi bé thức + rảnh).

## Bộ não riêng của bé (Phase 14)

Mỗi bé có 1 bộ não riêng: tính nết, thói quen của bạn, kỷ niệm, cách đánh học từ bạn. Số liệu đầy đủ: `Docs/GDD.md` mục G36–G38.

- **Tính nết đổi theo cách bạn nuôi** (7 tính: ham chơi, dạn dĩ, bám bạn, ham ăn, hiếu thắng, tò mò, lười). Bé mới nở theo tính cách gene, rồi đổi chậm qua nhiều tuần: hay chơi thì ham chơi hơn, hay đi dạo thì tò mò hơn, thắng trận thì hiếu thắng hơn, bạn vắng lâu thì bé bám bạn hơn...
- **Bé nhớ thói quen của bạn:** giờ bạn hay ghé, giờ hay cho ăn, việc hay làm cùng bé. Vào vườn đúng giờ quen: bé chào "Đúng giờ bạn hay ghé!"; vắng lâu: "Bạn về rồi! ... nhớ bạn lắm luôn!".
- **Điều bé mong nhất hôm nay:** mỗi sáng bé tự chọn 1 việc (đi dạo, chơi bóng, ăn quả nào, được vuốt ve, ngủ trưa...) hợp tính nết, thói quen và trời hôm đó, rồi nói bằng bong bóng: "Hôm nay mình muốn đi dạo!" + vì sao. Có AI thì AI chọn trong danh sách và tự viết câu vì sao.
  - Bé đòi điều đó trước tiên và hay đòi hơn; mong chơi bóng thì bé hay tự đẩy bóng chơi.
  - Chiều bé (qua bong bóng mong muốn hoặc làm luôn): bé mừng, vui thêm, bám bạn hơn chút và nhớ ngày đó.
- **Sổ tay ▸ Bộ não** (thẻ thứ 7): điều bé mong nhất hôm nay, tính nết bằng lời, bé tự giới thiệu, thói quen của bạn bé nhận ra, điều bé nhớ, cách đánh bé học từ bạn + các trận gần đây.
- **Bộ não AI chạy ngay trên máy** (không bắt buộc): **hòm thư ▸ Bộ não AI của bé ▸ Tải model** (khoảng 550 MB, nên dùng Wi-Fi, máy từ 3,5 GB RAM).
  - Có model thì bé tự nghĩ bằng 1 LLM nhỏ chạy trên điện thoại (không cần mạng, không gửi gì đi): viết lại nhật ký bằng lời của mình, nghĩ sẵn câu nói cho từng lúc, nghĩ chiến thuật giữa trận tự đánh (nghĩ xong thì bé hô 1 câu + đổi cách đánh).
  - Tải dở thì lần sau tải tiếp. Bật / tắt / xóa / đổi model nhẹ hơn ở cùng chỗ. Chưa có model: bé vẫn có đủ tính nết, thói quen, kỷ niệm, tự đánh như trên.
  - Bản build cần cài plugin LLMUnity: `Docs/BUILD.md` mục 16.

## Thám hiểm = Săn quái rừng (Phase 7.2, kiểu đánh mới từ Phase 9.2)

- **Vào:** chạm **biển gỗ "THÁM HIỂM"** ở góc sau bên trái vườn (cạnh lối đá dẫn ra khe hở hàng rào) ▸ **Săn quái (Thám hiểm)**.
- **Bản đồ** (GDD G96): 10 map, mỗi map 10 màn, màn 10 là **trùm**: Đồi Cỏ Gió, Rừng Nấm, Hồ Sương, Núi Lửa, Hang Pha Lê, Đồng Hoàng Hôn, Rừng Đêm, Hồ Băng, Đỉnh Mây, Cổng Sao. Map 4 mở khi bé đã tiến hóa có hệ.
  - **Học chiêu:** bé mới nở biết chữ V; thắng màn đầu tiên có ấn mới thì học chiêu đó, tổng 20 chiêu. Săn quái dùng mọi chiêu đã học, 1vs1 và Leo tháp mang 6 chiêu.
  - Bé lớn lên mới đi xa được: quái mạnh ngang bé ở giai đoạn của map. Thẻ màn ghi mục tiêu, số quái, các ấn sẽ gặp, chiêu học được.
  - Màn sau mở khi thắng màn trước; hạ trùm thì mở map sau.
- **Cách đánh: "Vẽ đường săn"** (GDD G70–G76), màn dọc, bãi rừng nhìn từ trên xuống, quái kéo vào theo đợt.

  | Thao tác | Bé làm gì |
  |---|---|
  | Vẽ một đường xuyên đàn quái | Lao theo đúng đường đó, chém từng con (tốn mực, mực tự đầy lại) |
  | Vẽ hình của chiêu đã học (hoặc chạm lá bùa rồi tô theo nét sáng) | Tung chiêu; phá ấn cùng hình trên đầu quái |
  | Khoanh tròn quanh đàn | Vòng Gom: kéo cả đàn vào giữa |
  | Vuốt nhanh | Né khỏi vùng đỏ |
  | Chạm bãi / chạm quái | Chạy tới đó / chạy tới đánh con đó |
  | Nút **BÃO NÉT!** (đầy thanh) | Quẹt loạn xạ, mỗi vệt là một nhát cào |
  | Nút **Tự đánh** (sau 10 trận tự tay đánh) | Bé tự vẽ theo cách bạn dạy, giỏi ngang bạn; chạm bãi là lấy lại tay |

  - Quái: Chất Nhờn, Dơi Rừng, Nấm Độc, Heo Rừng, Đá Rêu. Trùm: Vua Chất Nhờn, Chúa Nấm, Người Đá Sương.
- **Sao:** thắng = ★, còn ≥ 40% máu = ★★, còn ≥ 70% máu = ★★★. Coin khi thắng lần đầu + mỗi sao mới, thắng lại được ít hơn. Hạ quái = điểm Sức mạnh, né sát vùng đỏ = điểm Tốc độ.
- Mỗi lần săn tốn năng lượng như đấu Bot. Bé mệt (năng lượng < 15), ốm hoặc đang ngủ thì không đi được.
- Hết trận: **Đánh tiếp** (màn sau), **Đánh lại**, **Về vườn**. Số liệu: GDD G21b.
- **Rơi hạt giống (Phase 10.3):** quái bị hạ đôi khi rơi hạt cho vườn rau (vùng xa hạt quý hơn), trùm dễ rơi hạt quý hơn. Thua vẫn giữ hạt đã nhặt.
- **Sổ tay quái rừng:** bản đồ Thám hiểm ▸ Sổ tay. Đếm số con đã hạ từng loài; đủ mốc (1 / 10 / 30 / 100 con, trùm 1 / 3 / 10 / 25) thì được Coin. Loài chưa gặp hiện "???". Số liệu: GDD G25.

## Việc mỗi ngày (Phase 7.3)

- **Điểm danh:** bảng 7 ngày tự mở lần vào game đầu tiên mỗi ngày (ngày mới bắt đầu lúc 6 giờ sáng GMT+7): 8 → 10 → 12 → 14 → 16 → 20 → **40 Coin**. Lỡ 1 ngày thì lùi 1 bậc.
- **Battle pass theo mùa, mỗi mùa 5 tuần** (chân mèo ▸ Battle pass, GDD G92): mỗi ngày 3 nhiệm vụ, mỗi tuần 5 nhiệm vụ, đủ 100 điểm lên 1 mốc, 30 mốc. Hàng thường miễn phí, hàng VIP 100 Ngọc cho 1 mùa, không tự gia hạn. Không thích đánh nhau: mỗi ngày đổi được 1 nhiệm vụ.
- **Kho báu:** mỗi ngày có 2 **ụ đất có dấu X lấp lánh** trong vườn. Chạm vào, bé chạy tới đào: được Coin, đôi khi bánh thưởng hoặc nước tăng lực.
- **Bạn bè** (chân mèo ▸ Bạn bè, GDD G103): kết bạn bằng mã, nhắn tin, khiêu chiến giao hữu, dẫn bé qua vườn nhà bạn cho 2 bé rượt đuổi, đánh nhau, liếm lông nhau, chơi cờ ca-rô vẽ trên đất (G113). Có thêm hàng xóm của game cho đông vui, ghi rõ ở nhóm riêng (GDD G114).
- **Cổng vườn** (góc phải phía trước, hoặc trong mục Bạn bè, GDD G116): mở thì bạn bè dắt bé qua lúc nào cũng được, tối đa 4 bé cùng lúc; đóng thì ai muốn qua phải gửi lời xin vào hòm thư, hiệu lực 15 phút. Cờ ca-rô, rượt đuổi, đánh nhau mỗi lúc chỉ 1 trận.
- **Công viên** (biển gỗ ▸ Ra ngoài ▸ Công viên, GDD G108): chỗ chung, gặp bé của người chơi khác đang online, 8 chỗ chơi, rủ nhau chơi, kết bạn tại chỗ. Vắng người thì hàng xóm của game dắt bé ra chơi.
- **Hòm thư** chứa thông báo của game (GDD G93) và lời xin qua chơi lúc cổng vườn đóng (G116). Cờ đỏ dựng lên (có dấu "!") là có thư chưa đọc. Gửi thư cho người chơi: `Server/README.md` mục 7.

## Coin, quầy hàng (làm lại 18/12, gọn lại 22/12, GDD G62, cân bằng ở `Docs/ECONOMY.md`)

- **Ví Coin:** khởi đầu 200 Coin. Ví là của người chơi nên thú mất vẫn còn. Không bán gói Coin.
- **Kiếm Coin:** quà mở game theo chuỗi ngày (8–40), kho báu (4–7), quà tình thân (3–6), điều ước (3), Săn quái (2–5 mỗi màn lần đầu, trùm gấp đôi), Leo tháp (2,5 + 0,12 × tầng, boss ×2,5, có rương), sổ tay quái, thắng 1vs1 (+20). Người chơi thường ≈ 85 Coin / ngày, thêm ≈ 70 / ngày thưởng 1 lần trong tháng đầu.
- **Quầy hàng** (chạm quầy ở góc trái phía trước vườn, hoặc chạm Coin trên HUD): mua theo gói, cất vào **túi đồ**. Món chưa mua được thì xám, lý do ghi trong ngoặc.

  | Kệ | Món (gói · giá) | Dùng |
  |---|---|---|
  | Thức ăn | Hạt 5 bát · 50 · Táo 4 quả · 32 · Sữa 4 chén · 34 · Cá 3 con · 40 · Pate 3 hộp · 45 · Cháo 3 bát · 27 | **Mọi món ở khay chòi ăn đều lấy từ túi**: thẻ chọn món ghi "còn 3" / "hết", hết thì nút "Ra quầy mua". Túi hết + không đủ tiền + bé đói: khay vẫn cho 1 **bát cứu đói** (2 bát / ngày). Bắt đầu chơi có sẵn 6 bát hạt, 2 chén sữa, 2 quả táo, 1 viên vitamin |
  | Đồ chơi 1 lần | Pháo hoa nhỏ (3 quả) · 45 · Pháo hoa lớn (8 quả) · 100 · Đèn trời · 35 | Máy quay ngước lên trời, mỗi quả một kiểu nổ, quả cuối là dấu chân mèo; đèn trời ghi được điều ước (tối đa 50 chữ) hiện trên mặt đèn. 21 kịch bản, mỗi món một bộ (GDD G115): bé gan thì nhảy múa, đuổi tàn lửa; bé nhát thì chui bụi, nấp sau ghế, trốn vào chòi. Cảnh tự chạy tới hết, **chạm để đổi góc nhìn**, kéo để nhìn quanh |
  | Thuốc & vitamin | Thuốc cảm · 50 · Thuốc đặc trị · 120 · Vitamin 3 viên · 42 · Nước tăng lực · 28 | Thuốc cảm chữa Ốm, thuốc đặc trị chữa cả Nguy kịch (lần ốm đầu được tặng 1 lọ). Vitamin +15 sức +10 vui (1 viên / ngày). Nước +35 sức |
  | Đá Lửa, Nước, Ánh sáng, Thép, Bóng tối | 1 viên · 1.500 Coin, hoặc 50 Ngọc | Dùng 1 lần lúc bé Teen sắp lên Adult: bé thành đúng hệ của viên đá. Giữ tối đa 3 viên mỗi hệ, bé mất vẫn còn (GDD G89). |
  | Ngọc Mắt Mèo | 50 · 110 · 240 Ngọc, giá do Google Play / App Store hiện | Tiền tệ mua bằng tiền thật, để đổi đá chọn hệ. Không kiếm được khi chơi, không đổi ra Coin, bé mất vẫn còn (GDD G90, cài đặt ở `Docs/BUILD.md` mục 24) |

  Mua thuốc / pháo xong hỏi "Dùng ngay?" hoặc cất vào túi. Quầy ▸ **Túi đồ**: chạm món để dùng. 
- **Không còn trong quầy (22/12):** hạt giống, đồ chơi vườn, phụ kiện, trang trí, quảng cáo. Món đã mua từ trước vẫn còn trong vườn / trên người bé. Bật lại: `Features.SeedShop`, `Features.DurableGoods`, `Features.ShopAds`.
- **Quảng cáo tự nguyện** *(đang ẩn, `Features.ShopAds`)*:
  - Chọn **+10 Coin** hoặc **+20 năng lượng** cho thú. Thú còn ≥ 90 năng lượng thì không mời xem loại năng lượng.
  - Tối đa **5 lượt / ngày**, tính chung cả 2 loại. Qua 0 giờ (giờ trên máy) là có lại 5 lượt. Chỉnh đồng hồ lùi không được thêm lượt.
  - Phải xem hết mới có thưởng. Bỏ qua giữa chừng thì không có thưởng nhưng cũng không mất lượt.
  - Bản dev là **quảng cáo giả lập 3 giây** (màn tối có đếm ngược + nút Bỏ qua). Phase 5.3 thay bằng quảng cáo thật.
- Số liệu: giá món quầy ở `ShopCatalog` (`Core/Economy/ShopGoods.cs`), còn lại ở `EconomyConfig` trong `GameConfig.cs`. Model còn thiếu: `Docs/MODELS_TODO.md`.

## Thông báo nhắc chăm bé (Phase 4.5, thông báo cục bộ)

- Tắt / ẩn game thì máy hẹn thông báo đúng lúc bé **đói, buồn ngủ, lấm lem, mệt, bị ốm, ốm nặng**, lúc "còn 1 ngày để cứu bé", hoặc lúc **trứng nở được**. Mở game lại thì xóa hết.
- Tính bằng đúng luật nhu cầu + sức khỏe của game. Đêm 22:00–08:00 không báo, chuyện gần nhau gộp 1 thông báo.
- Chơi khoảng 90 giây thì game hỏi có bật không, đồng ý mới hiện hộp thoại xin quyền của máy. Bật / tắt lại ở **hòm thư**.
- **Bạn xin qua chơi lúc cổng đóng** (GDD G117): loại này do máy chủ gửi, có công tắc riêng trong Cài đặt. Cần khóa của Apple / Google (`Server/README.md` mục 12), chưa cài thì công tắc ẩn đi. Android dùng thư viện `firebase-messaging` của Google, tự thêm lúc build.
- Bảng **DEV ▸ Thông báo**: xem lịch sẽ hẹn nếu ẩn app ngay bây giờ, nút **Thử sau 10 giây**.

## PvP + rank (Phase 4)

Có 2 chế độ, tự chọn theo file `Assets/PawAI/Resources/PawAIServer.txt` (bản Dev đổi được ở bảng DEV ▸ Máy chủ):

- **Chưa có địa chỉ máy chủ:** chơi offline. Đối thủ là người chơi ảo chạy trên máy, Elo tính trên máy.
- **Có máy chủ riêng** (`Server/README.md`):
  - Tài khoản khách tự tạo, giờ máy chủ, sao lưu, mã chuyển máy ở hòm thư.
  - Máy chủ kiểm dữ liệu chơi (Coin, Ngọc, đồ, giờ lớn, sao) mỗi lần có mạng; chơi không mạng vẫn được. Dùng Ngọc và 1vs1 cần mạng.
  - Máy chủ ghép **người thật** trước, chờ 6 giây chưa có ai mới thả người chơi ảo (chạy trên máy chủ).
  - Máy chủ chạy trận + tính Elo. Thoát app / mất mạng giữa trận = thua.


- **Tìm trận:**
  - Chạm cổng đấu trường ▸ **Tìm trận**. Màn tìm hiện số giây đã chờ và khoảng đang tìm.
  - Lúc đầu tìm đối thủ chênh Elo ±100, lực chiến ±10%. Chờ 30 giây thì nới ra ±200 / ±20%.
  - Chờ 60 giây thì có thêm nút **Đấu tập** (với bot), vẫn tìm tiếp. Bấm **Hủy tìm** để thôi.
- **Người chơi ảo** (chế độ offline, hoặc máy chủ vắng người), từ GDD G114 là xóm 1.200 người có giờ vào game, bé lớn dần, gặp được cả ở Bạn bè và công viên:
  - Mỗi người chơi ảo có biệt danh, có thú riêng (DNA, tên, cùng giai đoạn tiến hóa với thú bạn, dạng Adult, có người đeo phụ kiện).
  - Mỗi người có lối đánh riêng: Hăng / Thủ / Kỹ thuật / Cân bằng. Elo càng cao đánh càng giỏi.
  - Họ vuốt chiêu y như người chơi, không ăn gian.
  - Thường tìm thấy sau khoảng 5–20 giây, như đang có nhiều người chơi.
- **Trận:**
  - Có thẻ "Tìm thấy đối thủ!", rồi màn xoay ngang: thú bạn vs thú đối thủ, 90 giây.
  - Cảm giác đánh (mọi trận):
    - Khựng hình một nhịp khi trúng đòn.
    - Rung camera khi chí mạng / phản đòn / Ultimate.
    - Hạ gục thì chậm lại 1 giây.
  - Thẻ kết quả hiện Elo trước → sau, lên / xuống bậc, thắng +14 Coin. **Bỏ cuộc** tính là thua.
- Thú ốm / đang ngủ không đấu được. Bậc cao nhất của thú được ghi lên bia mộ khi thú mất.

## Đồ chơi (Phase 8.3)

*Quầy không bán các món này nữa (22/12, `Features.DurableGoods`): bé chưa có đồ chơi thì được tặng sẵn **bóng cao su**, 2 món kia chỉ người đã mua từ trước mới có.*

| Món | Giá | Chơi thế nào |
|---|---|---|
| Bóng cao su | 60 | Vuốt để ném (vuốt nhanh = ném xa), bóng nảy + lăn thật. Thú nhặt mang về. Thú chán thì tự đẩy bóng chơi |
| Cần lông vũ | 90 | Giữ cần rồi kéo đi khắp vườn, thú đuổi theo vồ |
| Máy thổi bong bóng | 140 | Chạm = thổi bong bóng, thú nhảy đớp |

- Mỗi lượt chơi: thú vui lên + thêm điểm Tốc độ, tốn chút năng lượng + no. Thú ngủ / ốm / quá mệt thì không chơi (có dòng nhắc lý do).
- Có đồ chơi thì có ngày ra nhiệm vụ "Chơi với bé 3 lần". Số liệu: GDD G19, `PlayConfig`.

## Phụ kiện + trang trí vườn (Phase 5.2, có tác dụng từ Phase 8.4)

*Đang ẩn khỏi quầy (22/12, `Features.DurableGoods`): món đã mua vẫn dùng được; lên Adult vẫn được tặng 1 món trang trí theo hệ, lên Ultimate tặng 80 Coin thay vương miện.* Mua 1 lần là có mãi. Đồ là của người chơi nên thú mất vẫn còn, thú mới nở vẫn đeo được. Không đổi chỉ số trận (đấu công bằng), nhưng mỗi món giúp chăm thú và thú dùng được (bảng dưới, chi tiết GDD G20):

| Món | Tác dụng | Thú dùng thế nào |
|---|---|---|
| Ghế gỗ | Năng lượng hao chậm 15% | Hơi mệt thì ra ghế nhảy lên ngồi nghỉ (+ năng lượng, + vui). Chạm ghế / dắt thú thả lên ghế cũng được |
| Dây đèn lồng | Ngủ hồi năng lượng nhanh hơn 25% | Tối (18:00–6:00) đèn sáng ấm. Chạm = đèn lấp lánh, thú ngước nhìn |
| Cối xay gió | Mỗi ngày 1 túi bánh (+20 no, +10 vui) | Chạm cối xay gió = thú chạy ra ăn |
| Vòm hoa | Vui hao chậm 15% | Bướm bay quanh vòm, thỉnh thoảng rủ thú đuổi. Chạm vòm = gọi bướm |
| Nơ · Mũ len · Khăn quàng (đang đeo) | Vui · năng lượng · no hao chậm 10% | |
| Vương miện (đang đeo) | Cả 4 nhu cầu hao chậm 5% | |

Tác dụng tính cả lúc tắt app. Quầy hàng ghi tác dụng ngay cạnh giá.

- **Phụ kiện** (nút **Phụ kiện cho bé...** trong quầy):

  | Món | Giá |
  |---|---|
  | Nơ hồng (cài lệch 1 bên đầu) | 80 |
  | Mũ len (có quả bông) | 120 |
  | Khăn quàng sọc | 100 |
  | Vương miện vàng | 250 |

  - Mua xong thú đeo luôn và nhảy lên khoe. Mỗi lúc đeo 1 món.
  - Chạm món đã có để đeo, chạm món đang đeo để tháo.
  - Ra sân tập thú vẫn đeo.
- **Trang trí vườn** (nút **Trang trí vườn...**). Mỗi món có chỗ riêng:

  | Món | Giá | Chỗ |
  |---|---|---|
  | Dây đèn lồng (3 lồng đung đưa) | 150 | Giữa hồ và sân tập |
  | Ghế gỗ | 120 | Trước hồ |
  | Cối xay gió (cánh quay) | 300 | Sau chòi ăn |
  | Vòm hoa | 200 | Đầu lối dạo ven hồ (vườn nào cũng có sẵn) |

  - Mua xong camera lia tới, món đó bật lên từ mặt đất, rồi camera quay về thú.
  - Thú đi vòng qua đồ trang trí, không đi xuyên.
- **Âm thanh (GDD G73, làm lại 25/12/2026):** tiếng mèo cắt từ bản thu mèo thật, tiếng chân theo 7 loại mặt đất, tiếng chạm / vuốt lông / gừ gừ, 6 bài nhạc nền tự soạn, tiếng nút + Coin + đòn đánh cùng một thang nốt. File ở `Assets/PawAI/Resources/Audio`, nguồn + giấy phép ở `Docs/AUDIO_CREDITS.md`, dựng lại bằng `Tools/AudioForge`. Hòm thư bật / tắt âm thanh và nhạc nền riêng. Quầy hàng và hình nộm nảy nhẹ khi chạm.
- Giá nằm ở `EconomyConfig.AccessoryPrices` / `DecorPrices`.

## Công cụ test (chỉ Editor / bản Development)

- Nút **DEV** góc trên trái màn hình (hoặc phím `F1`) mở bảng test. Từ 13/12/2026 bảng chỉ còn phần Phase 1, chia 5 tab:
  - Đầu bảng (mọi tab): nút **Lỗi** (mở ô báo lỗi), tua giờ **+1h** / **+6h** / **+24h**.
  - **Bé**: thú, DNA, việc đang làm, biểu cảm; 4 nhu cầu ±25; **Đói** / **Bẩn** / **Buồn ngủ** / **Khỏe hết** / **Cho ngủ** / **Lưu**; sức khỏe **Mệt** / **Ốm** / **Nguy kịch** / **Chết** / **Uống thuốc** / **Khỏi bệnh**; tình thân **+30 thân** / **Lên cấp thân** / **Ngày mới**; mong muốn + nhật ký **Bé muốn...** / **Bé nói** / **Viết nhật ký** / **Mở Nhật ký của bé**. Bé đã mất thì hiện trứng + **Trứng nở được ngay**.
  - **Lớn**: giai đoạn, giờ lớn, dạng, CareScore; **+1 ngày tuổi** / **+24 giờ lớn** / **Lên giai đoạn**; thang hệ (tổng / tập / tập tính / bé muốn), điểm tập, chỉ số, **+10** từng hướng tập; chiêu **Thuộc 1 chiêu** / **Đổi hệ chiêu** / **Sổ chiêu**; thử **Tập tính** / **Đòn** / **Thế thủ**, tập tính vườn **Làm tập tính** / **Khoe kỹ năng** / **Bỏ chờ**.
  - **Vườn**: ép giờ ngày / đêm, ép thời tiết, vườn rau **Chín hết** / **+5 hạt** / **+3 mỗi quả**, hồ tắm **Ra hồ tắm** / **Ướt sũng** / **Lau khô**, bộ não AI (tính nết, trạng thái AI trên máy, câu nghĩ, điều mong hôm nay) **Việc hôm nay** / **Ngẫm lại** / **Nghĩ câu nói** / **Tính nết mới** / **Bộ não AI**.
  - **Săn**: sao + màn kế, **Bản đồ** / **Mở hết (1 sao)** / **Xóa tiến độ**; Coin **+100** / **-100**; quà mỗi ngày + **Sang ngày mới**.
  - **Máy**: máy chủ (địa chỉ, trạng thái, nối lại), thông báo (lịch sẽ hẹn, **Thử sau 10 giây**), soát model 3D, fps, **Thú mới**.
- Nút của tính năng đang gác (đi dạo, PvP / đấu bot / đấu trường / rank, dạy trò, bếp, phụ kiện / trang trí / đồ chơi vườn, hạt giống trong quầy, quảng cáo, sổ tay đầy đủ / ảnh, nhiệm vụ ngày, đổi loài) tự hiện lại khi bật cờ ở `Core/Features.cs`. Công tắc cũ (vườn khối, thú tạm, thân da liền, tắt model ngoài, "tính năng gác lại") đã bỏ; giá trị cũ còn lưu trong máy bị xóa lúc mở app.
- **Ô báo lỗi** (`App/ErrorConsole.cs`, thay ô console nhỏ của Unity trên bản Development): có lỗi thì góc trên phải hiện nút đỏ **LỖI (n)**, lần lỗi đầu trên điện thoại tự mở. Bảng nền tối chữ to, dòng đầu ghi bản game / máy / giờ; lỗi giống nhau gom 1 dòng (×số lần), mới nhất ở trên, kèm 5 dòng stack đã rút gọn. Nút **Sao chép** (chép cả báo cáo dạng chữ, dán vào chat được), **Xóa**, **Cả cảnh báo**, **Đóng**.
- Đang chơi thì màn hình không tự tắt (`Screen.sleepTimeout`, mọi bản build); ẩn app thì trả lại cài đặt của máy.
- Phím tắt: `1` tua +1 giờ · `2` +6 giờ · `3` +24 giờ · `N` in 4 nhu cầu ra Console.
- Bản phát hành (Release) không có bảng này.

## Chạy test / kiểm tra code

- Trong Unity: **Window ▸ General ▸ Test Runner ▸ EditMode ▸ Run All**.
- Không cần Unity (máy có .NET 8 SDK). Lệnh đầu chạy unit test logic C# thuần:

```bash
dotnet test Tools/LogicTests
```

- Bấm thử giao diện (dựng đúng code UI rồi dò chạm như máy thật: menu → sảnh → 1vs1 / tháp, và mọi nút của các màn). Chạy mỗi khi sửa giao diện:

```bash
dotnet test Tools/UiTapTests
```

- Chạm thử vào vườn (dựng đúng vườn, máy quay, chỗ đọc ngón tay của game rồi gõ lên hình chòi, lên bé). Chạy mỗi khi thêm vật chạm được trong vườn:

```bash
dotnet test Tools/GardenTapTests
```

- Lệnh sau compile thử code Unity bằng stub API. Lệnh này chỉ bắt lỗi gõ sai / sai kiểu, không thay được việc mở project trong Unity:

```bash
dotnet build Tools/UnityCompileCheck
```

## Thư mục chính

| Thư mục | Nội dung |
|---|---|
| `Assets/PawAI/Scripts/Core` | Service nền, C# thuần: ServiceLocator, EventBus, thời gian, random có seed, lưu JSON, config |
| `Assets/PawAI/Scripts/Core/Audio` | `SoundBank` (C# thuần): danh sách mọi tiếng + nhạc, số bản, nhóm âm lượng, lúc nào nhạc nhường tiếng |
| `Assets/PawAI/Resources/Audio` | File âm thanh: `Sfx`, `Stinger`, `Loop`, `Music` (GDD G73) |
| `Tools/AudioForge` | Dựng nhạc + tiếng động, xuất vào game, đo kiểm từng file |
| `Assets/PawAI/Scripts/Core/Unity` | Tiện ích Unity dùng chung cho View: tạo vật liệu, khối cơ bản, đổi tọa độ, phát âm thanh `Sfx` |
| `Assets/PawAI/Scripts/Pet` | DNA, nhu cầu + tác dụng của đồ đã mua `CarePerks`, PetService, sức khỏe `Health/`, trứng + bia mộ `Lifecycle/`, tiến hóa + chỉ số `Evolution/` (C# thuần) · `View/`: `IPetAvatar`, thú Gen 1 `Gen1PetAvatar`, thú tạm `PlaceholderPetAvatar`, hiệu ứng `PetMoodFx`, phụ kiện `AccessoryView` |
| `Assets/PawAI/Scripts/Garden` | Bố cục vườn, bộ não thú `PetBrain`, biểu cảm `PetExpressionService`, luật chăm sóc, phân loại chạm/kéo, vuốt ve hay dắt `StrokeTracker`, trò chơi `PlayService`, việc mỗi ngày `DailyService`, góc camera `CameraOrbit`, ngày / đêm `DayCycle`, vườn rau `FarmService` (C# thuần) · `View/`: dựng vườn (có quầy hàng), đồ trang trí `DecorBuilder` + thú dùng đồ trang trí `DecorLife`, đồ chơi `ToyViews`, ngày / đêm `DayNightView`, vườn rau `FarmView`, camera, input, NavMesh, bia mộ, trứng, thẻ / bảng UI `GardenUi` |
| `Assets/PawAI/Scripts/Battle` | Đấu (C# thuần): nhận dạng vuốt, mô phỏng trận theo bước cố định có seed, Bot 3 mức, phiên Huấn luyện / Đấu Bot, Thám hiểm `AdventureService` (có sổ tay quái rừng), Săn quái `HuntSimulation` + `HuntSession` + `HuntGestures`, rơi hạt giống `HuntLoot` · `View/`: màn đấu ngang, hình nộm, HUD, bóng mờ nét vuốt, sân theo vùng `ArenaBuilder`, màn Săn quái `HuntScene` + quái rừng `MonsterView` |
| `Assets/PawAI/Scripts/Economy` | Kinh tế (C# thuần): ví Coin + quảng cáo `EconomyService`, quầy hàng `ShopService`, phụ kiện + trang trí `CosmeticsService`, cổng quảng cáo `IAdService` + bản giả lập `MockAdService` |
| `Assets/PawAI/Scripts/Online` | Phase 4 phần không cần tài khoản (C# thuần): rank Elo + bậc + mùa giải `RankService`, luật ghép trận + hàng chờ `Matchmaker`, người chơi ảo `BotPlayers`, cổng mạng `INetworkManager` + bản giả lập `LocalNetworkManager` |
| `Assets/PawAI/Scripts/App` | GameBootstrap (nối service, tự chạy khi Play), SceneFlow (chuyển màn, quầy hàng, quảng cáo, phụ kiện, trang trí), tiếng Coin `UiSounds`, Debug overlay |
| `Assets/PawAI/Resources/Pets/Gen1` | Model thú Gen 1 (FBX bản 2: thân LOD0 / LOD1 + blendshape + xương + mọi kiểu bộ phận) + file mốc neo JSON |
| `Assets/PawAI/Resources/Shaders` | Shader URP `PawAI/Gen1Fur` (lông theo vertex color, bẩn) + `PawAI/Gen1Eye` (mắt vẽ bằng toán) |
| `Assets/PawAI/Editor` | Menu Setup Project · tự đặt thông số import FBX Gen 1 |
| `Tools/Blender` | Bộ dựng thú Gen 1 bằng script + xuất / kiểm tra FBX |
| `Tools/LogicTests` · `Tools/UnityCompileCheck` | Test logic / compile thử code Unity bằng dotnet |
| `Tools/AsmdefCheck` | Compile từng asmdef riêng như Unity (bắt lỗi test dùng member `internal`, asmdef thiếu tham chiếu): `python3 Tools/AsmdefCheck/check.py` |
| `Tools/EconomyBalance` | Mô phỏng thu / chi Coin 30 ngày (`Docs/ECONOMY.md`) |
