# PawAI — Cân bằng Coin: kiếm & tiêu (làm lại 18/12/2026, tính lại 22/12/2026)

Dat 18/12: "kiểm tra và làm lại về tỉ lệ kiếm được tiền để biết điều chỉnh lại tỉ lệ kiếm tiền và tiêu tiền. Tránh tình trạng
thiếu tiền trầm trọng, hoặc dư tiền quá nhiều." Đi cùng việc làm lại quầy hàng (GDD G62): **thức ăn phải mua**, thuốc / vitamin,
đồ chơi 1 lần (pháo hoa, đèn trời).

> **22/12 — quầy chỉ còn thức ăn, pháo hoa / đèn trời, thuốc, vitamin, nước tăng lực.** Phụ kiện, trang trí, đồ chơi vườn, hạt giống và
> quảng cáo không còn trong quầy (`Features.DurableGoods`, `SeedShop`, `ShopAds` đều tắt). Mất chỗ tiêu lớn nhất (≈ 2.410 Coin đồ lâu
> dài), nên số thu / chi phải tính lại: mục 2 và 3 dưới đây là số đang chạy.
>
> Lúc tính lại mới thấy bảng 18/12 **sai ở phần thu**: tính cả nhiệm vụ ngày (đang ẩn) và quảng cáo, nhưng **bỏ sót Coin của Leo tháp, sổ
> tay quái, thắng 1vs1 và quà sinh nhật**. Tính đủ các nguồn đó mà giữ nguyên mức thưởng thì ví ngày 30 là 2.600 / 6.050 / 13.551
> (chơi ít / thường / cày), tức dư quá nhiều. Vì vậy thưởng tháp, thám hiểm và sổ quái đã giảm.

## 1. Soát bản cũ (trước 18/12)

| | Bản cũ |
|---|---|
| Nguồn thu / ngày (người chơi thường, 3 lần vào game) | ≈ 250–300 Coin: quà chuỗi ngày 20–150, nhiệm vụ 45–55 + thưởng xong cả 3 là 40, kho báu 2 × 10–25, quà tình thân 8–16, quảng cáo 20 / lượt, thắng hình nộm 5–15, Thám hiểm lần đầu 10 + 4 × màn |
| Chỗ tiêu thường xuyên | **gần như không có**: đồ ăn ở khay miễn phí; thuốc chỉ khi ốm (hiếm); bánh / nước tăng lực mua lẻ không cần thiết |
| Chỗ tiêu 1 lần | phụ kiện 80–250, trang trí 120–300, đồ chơi vườn 60–140, hạt giống 15–40 (≈ 1.600 Coin tất cả) |
| Kết quả | người chơi thường **mua hết đồ lâu dài trong ~1 tuần**, sau đó Coin chỉ tăng (≈ +250 / ngày) → Coin mất ý nghĩa |

## 2. Thay đổi

**Chỗ tiêu mới (thường xuyên)** — quầy hàng, `Core/Economy/ShopGoods.cs` (`ShopCatalog`):

| Kệ | Món (gói · giá) | Ghi chú |
|---|---|---|
| Thức ăn | Hạt 5 bát · 40 · Táo 4 quả · 24 · Sữa 4 chén · 28 · Cá 3 con · 33 · Pate 3 hộp · 42 · Cháo 3 bát · 27 | 1 phần = 1 bữa ở khay chòi ăn (6–14 Coin / bữa). Khay lấy từ túi đồ |
| Đồ chơi 1 lần | Pháo hoa nhỏ (3 quả) · 40 · Pháo hoa lớn (8 quả) · 90 · Đèn trời · 30 | bé xem → vui (+22 ngắm / +10 núp nhìn / −4 trốn) |
| Thuốc & vitamin | Thuốc cảm · 50 (chữa Ốm) · Thuốc đặc trị · 120 (chữa cả Nguy kịch) · Vitamin 3 viên · 36 (+15 sức +10 vui, 1 viên / ngày) · Nước tăng lực · 25 (+35 sức) | cất trong túi, cần lúc nào dùng lúc đó |

**Nguồn thu** (`GameConfig`, `DailyService`, `Adventure`, `TowerBook`, `WishService`):

| Nguồn | Trước 18/12 | 18/12 | Nay (22/12) |
|---|---|---|---|
| Quà chuỗi ngày (ngày 1–7) | 20 / 25 / 30 / 35 / 40 / 50 / 150 | 10 / 15 / 15 / 20 / 20 / 25 / 60 | như 18/12 |
| Kho báu (mỗi ụ) | 10–25 (quà phụ 5) | 5–10 (quà phụ 3) | như 18/12 |
| Quà tình thân | 8–16 | 4–8 | như 18/12 |
| Điều ước | 5 | 4 | như 18/12 |
| Thắng hình nộm Dễ / Thường / Khó | 5 / 10 / 15 | 2 / 4 / 6 | **bỏ 25/12** (mode đã xóa hẳn; người chơi thường bớt ~8 Coin / ngày) |
| Thắng 1vs1 | 30 | 20 | như 18/12 |
| Thám hiểm thắng lần đầu | 10 + 4 × màn | 6 + 2 × màn | **4 + 1 × màn** (đánh lại ×0,15) |
| Leo tháp, tầng thường | — | 8 + 1,2 × tầng | **3 + 0,2 × tầng** (boss ×2,5) |
| Rương boss tháp thứ b | — | 40 + 20 × b | **15 + 5 × b** |
| Rương mốc sao tháp thứ b | — | 30 + 15 × b | **10 + 5 × b** |
| Sổ quái, quái thường 1 / 10 / 30 / 100 con | 5 / 20 / 40 / 100 | 5 / 20 / 40 / 100 | **3 / 8 / 15 / 40** |
| Sổ quái, trùm 1 / 3 / 10 / 25 con | 15 / 30 / 60 / 120 | 15 / 30 / 60 / 120 | **8 / 12 / 20 / 40** |
| Lên Ultimate | 200 + vương miện | 200 + vương miện | 200 + **120 Coin thay vương miện** |
| Nhiệm vụ ngày (mỗi việc / xong cả 3) | 10–25 / 40 | 6–12 / 15 | đang ẩn, không tính |
| Quảng cáo +Coin | 20 | 10 | đang ẩn, không tính |

**Đồ lâu dài (đang ẩn, giá giữ sẵn để bật lại)**: phụ kiện 120 / 180 / 150 / 380, trang trí 220 / 180 / 450 / 300, đồ chơi vườn
90 / 140 / 200, gói hạt 25 / 35 / 45 / 60. Hạt giống nay chỉ có từ túi mở đầu, săn quái, quà tình thân và quà lên Teen. Bé chưa có đồ
chơi vườn thì được tặng sẵn quả bóng.

**Lưới đỡ (không bao giờ để bé đói vì hết tiền):**

- Túi mở đầu: 6 bát hạt, 2 chén sữa, 2 quả táo, 1 viên vitamin (`EconomyConfig.WelcomeBag`).
- **Bát cứu đói**: túi hết món ăn được + ví không đủ mua gói rẻ nhất + bé đói (no < 35) → khay vẫn đưa 1 bát hạt (bé ốm: cháo),
  tối đa 2 bát / ngày (`RationBelow`, `RationsPerDay`).
- Lần ốm đầu tiên: thuốc chữa được bệnh lúc đó là quà (0 Coin).
- Thú mất: túi đồ, Coin vẫn còn (của người chơi).

## 3. Mô phỏng 30 ngày (`Economy/EconomyForecast.cs`)

Chạy lại: `dotnet run --project Tools/EconomyBalance -c Release` (in bảng từng ngày). Test `ShopTests.Forecast_EarnAndSpend_StayInBand`
giữ các số trong khoảng an toàn. Mô phỏng đọc `Features`: bật lại đồ lâu dài / hạt giống / quảng cáo / nhiệm vụ thì tự tính thêm.

Mô hình: tiền ăn tính theo đúng tốc độ hao no (kể cả lúc vắng), người chơi chọn món theo hồ sơ, quả vườn bù 1 phần; thuốc theo tần
suất ốm; ví càng dày thì mua thêm pháo hoa / đèn trời (mỗi ngày 10% phần ví trên 500 Coin).

| Hồ sơ | Thu đều / ngày | Thưởng 1 lần / ngày | Chi cần thiết / ngày (ăn · thuốc+vitamin · pháo) | Chi kể cả mua thêm | Ví thấp nhất | Ví ngày 30 | Ví ngày 30 nếu không mua thêm |
|---|---|---|---|---|---|---|---|
| Chơi ít (1 lần / ngày) | 38 | 38 | 15 (15 · 0 · 0) | 57 | 286 | 897 | 2.031 |
| Người chơi thường (3 lần / ngày) | 76 | 69 | 47 (9 · 14 · 24) | 115 | 271 | 1.266 | 3.131 |
| Cày (6 lần / ngày) | 135 | 118 | 117 (27 · 37 · 53) | 214 | 284 | 1.530 | 4.155 |

Bảng tính lại 25/12: bỏ mode hình nộm nên thu đều giảm, cây 1 / 3 / 5 / 7 ngày nên 3 luống chỉ gieo hết ~0,27 gói hạt mỗi ngày
(`EconomyForecast.PacksTheBedsTake`). Số quả mỗi vụ tăng theo để tiền ăn không đội lên.

"Thu đều" = quà ngày, kho báu, tình thân, điều ước, trận thắng lặp lại. "Thưởng 1 lần" = chỉ nhận 1 lần rồi hết. Tổng 30 ngày
(chơi ít / thường / cày): tháp 83 / 436 / 1.786, màn thám hiểm mới 138 / 540 / 540, sổ quái 164 / 384 / 504, lớn lên + tình thân + sinh
nhật 770 mỗi hồ sơ.

Đọc bảng:

- **Không thiếu tiền**: chơi ít vẫn thu gấp đôi tiền ăn; ví thấp nhất luôn > 270 Coin.
- **Hơi dư, và sẽ dư dần**: chỗ tiêu còn lại toàn là đồ dùng 1 lần. Người chơi thường không thích pháo hoa thì ngày 30 có ~3.100 Coin
  mà không có gì để mua. Cắt thưởng thêm nữa thì thắng trận gần như không có quà, nên dừng ở mức này.
- **Chỗ tiêu lớn (26/12)**: đá chọn hệ, 1.200 Coin (mục 5). Mỗi bé cần tối đa 1 viên nên đây là chỗ tiêu theo từng đời bé, chưa phải chỗ tiêu hằng ngày.

## 4. Chỉnh số ở đâu

| Muốn | Sửa |
|---|---|
| Giá / gói từng món quầy | `Core/Economy/ShopGoods.cs` (`ShopCatalog.Defs`) |
| Túi mở đầu, bát cứu đói, tác dụng vitamin / nước, vui khi xem pháo | `GameConfig.EconomyConfig` |
| Quà ngày, nhiệm vụ, kho báu | `GameConfig.DailyConfig`, `Garden/DailyService.cs` |
| Thưởng trận | `EconomyConfig.BotWinCoins / PvpWinCoins`, `AdventureConfig.CoinsBase / CoinsPerStage` |
| Thưởng Leo tháp | `TowerConfig.CoinsBase / CoinsPerFloor / BossCoins`, rương ở `TowerConfig.BossChest / StarChest` |
| Thưởng sổ quái | `AdventureConfig.BookCoins / BossBookCoins` |
| Món nào hiện trong quầy | `Economy/ShopMenu.cs` + `Features.DurableGoods / SeedShop / ShopAds` |
| Giá đồ lâu dài (đang ẩn) | `EconomyConfig.AccessoryPrices / DecorPrices / ToyPrices`, `FarmService` (gói hạt) |

Sửa xong chạy `Tools/EconomyBalance` + `dotnet test Tools/LogicTests` (test dự báo báo ngay nếu lệch khỏi khoảng an toàn).

## 5. Đá chọn hệ (26/12, GDD G89)

Giá 1.200 Coin, tính từ bảng mô phỏng ở mục 3 với người chơi dành dụm (không mua thêm pháo hoa):

- Lúc bé đầu tiên lên Adult (ngày 5–7) ví khoảng 780 Coin: **chưa đủ**, đúng ý "bán giá cao". Muốn ngay thì mua bằng tiền, hoặc đóng thẻ cho bé chờ.
- Để dành thì mua được trong khoảng 3 tuần. Người mua sắm bình thường có khoảng 1.266 Coin ở ngày 30, vừa đủ 1 viên.
- Test `StoneTests` giữ 2 mốc này: đổi giá món khác hay cắt thưởng làm lệch thì test báo.
- Mô phỏng 30 ngày ở mục 3 chưa trừ tiền mua đá.

Bằng tiền thật: 49.000 ₫ gợi ý, bán thẳng viên đá, không bán gói Coin (GDD G90). Giá thật sửa ở Play Console / App Store Connect, không sửa trong code.
