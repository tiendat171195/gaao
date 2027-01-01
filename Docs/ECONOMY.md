# PawAI — Cân bằng Coin: kiếm & tiêu (làm lại 18/12/2026, tính lại 22/12 và 26/12/2026)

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

## 3. Tính lại 26/12 (số đang chạy; các bảng ở mục 2 là lịch sử)

Dat: "Giảm tỉ lệ rớt hạt giống đi. Cân bằng lại tiền coin rớt và giá vật phẩm trong cửa hàng".

**Đo trước khi sửa.** Mô phỏng cũ chỉ đoán số hạt gieo, không tính hạt rơi thật. Đo trên 12 màn săn thật: mỗi lần săn hạ trung bình 9,5 quái thường và ra
2,6 hạt, trong khi 3 luống chỉ gieo hết khoảng 0,75 hạt mỗi ngày. Hạt dư gấp hơn 10 lần nên vườn nuôi bé miễn phí, đồ ăn ở quầy gần như không ai cần mua.

| Người chơi thường (3 lần / ngày) | Trước | Nay |
|---|---|---|
| Hạt giống nhặt mỗi ngày | 11,6 | 0,7 |
| Phần no do quả vườn lo | 100% | 68% |
| Coin kiếm đều mỗi ngày | 76 | 55 |
| Tiền ăn mỗi ngày | 9 | 20 |
| Tiền ăn + thuốc bổ mỗi ngày | 22 | 35 |
| Ví ngày 30, chơi và mua sắm bình thường | 1.307 | 874 |
| Ví ngày 90, chơi và mua sắm bình thường | 1.034 | 609 |
| Ví ngày 90, chỉ mua đồ ăn + thuốc bổ | 9.516 | 5.303 |
| Để dành thì đủ 1 viên đá chọn hệ | ngày 8 | ngày 13 |

| Hồ sơ (số nay) | Thu đều / ngày | Ăn + thuốc bổ / ngày | Ví thấp nhất | Ví ngày 30 | Đủ mua đá |
|---|---|---|---|---|---|
| Chơi ít (1 lần / ngày) | 28 | 10 | 282 | 790 | ngày 26 |
| Người chơi thường (3 lần / ngày) | 55 | 35 | 246 | 874 | ngày 13 |
| Cày (6 lần / ngày) | 98 | 91 | 220 | 622 | ngày 11 |

**Hạt giống**

| Nguồn | Trước | Nay |
|---|---|---|
| Quái thường | 30% mỗi con, tối đa 4 hạt / lần săn | 1,2% mỗi con, tối đa 1 hạt / lần săn (khoảng 11% mỗi lần săn) |
| Trùm | lần nào cũng 2 hạt | 25%, 1 hạt |
| Quà của bé (tình thân) | 35% mỗi ngày | 15% mỗi ngày (Tri kỷ vẫn luôn kèm 2 hạt) |
| Lên Teen | 3 hạt việt quất | 2 hạt |
| Mở vườn lần đầu | 3 dâu tây, 2 cà rốt, 1 việt quất, 1 bí ngô | giữ nguyên |

**Quả vườn** (số quả mỗi hạt · no mỗi quả): dâu tây 4 · 15 → 4 · 10; cà rốt 8 · 25 → 6 · 15; việt quất 10 · 12 → 8 · 8; bí ngô 3 · 40 → 3 · 30. Vui, sức, điểm tập
và phần tăng 1% Máu, Công của bí ngô giữ nguyên.

**Coin kiếm được**

| Nguồn | Trước | Nay |
|---|---|---|
| Quà mở game ngày 1–7 | 10 / 15 / 15 / 20 / 20 / 25 / 60 | 8 / 10 / 12 / 14 / 16 / 20 / 40 |
| Kho báu (mỗi ụ) | 5–10 (kèm quà 3) | 4–7 (kèm quà 2) |
| Quà tình thân mỗi ngày · lên cấp | 4–8 · 20 / 30 / 40 / 60 / 100 | 3–6 · 10 / 20 / 30 / 40 / 60 |
| Điều ước | 4 | 3 |
| Thắng 1vs1 | 20 | 14 |
| Thám hiểm lần đầu · đánh lại | 4 + 1 × màn · 15% | 3 + 1 × màn · 12% |
| Leo tháp, tầng thường | 3 + 0,2 × tầng | 2,5 + 0,12 × tầng |
| Rương trùm · rương sao tháp thứ b | 15 + 5b · 10 + 5b | 10 + 4b · 8 + 3b |
| Sổ quái thường · trùm | 3 / 8 / 15 / 40 · 8 / 12 / 20 / 40 | 2 / 6 / 12 / 30 · 6 / 10 / 15 / 30 |
| Lên Child / Teen / Adult / Ultimate | 30 / 60 / 100 / 200 + 120 | 20 / 40 / 70 / 150 + 80 |
| Vốn khởi đầu, quà xong hướng dẫn | 200, 60 | giữ nguyên |

**Giá ở quầy**

| Món | Trước | Nay |
|---|---|---|
| Hạt 5 bát · Táo 4 quả · Sữa 4 chén | 40 · 24 · 28 | 50 · 32 · 34 |
| Cá 3 con · Pate 3 hộp | 33 · 42 | 40 · 45 |
| Cháo 3 bát, thuốc cảm, thuốc đặc trị | 27, 50, 120 | giữ nguyên: không phạt lúc bé ốm |
| Vitamin 3 viên · Nước tăng lực | 36 · 25 | 42 · 28 |
| Pháo hoa nhỏ · lớn · Đèn trời | 40 · 90 · 30 | 45 · 100 · 35 |
| Đá chọn hệ | 1.200 | 1.500 (hoặc 50 Ngọc) |

**Vì sao dừng ở đây**

- **Bé luôn đủ ăn mà không cần nạp tiền.** Chơi ít vẫn thu gần gấp 3 tiền ăn, ví thấp nhất luôn trên 200 Coin, và bát cứu đói 2 bát / ngày vẫn còn.
- **Coin không phình sau 1 tháng.** Người chơi bình thường giữ ví quanh 600–900 Coin suốt 90 ngày. Ai không mua gì ngoài đồ ăn thì vẫn dư, mỗi tháng chừng 1 viên đá.
- **Còn chỗ cho battle pass.** Người chơi thường còn dư khoảng 20 Coin mỗi ngày. Thưởng nhiệm vụ và đường miễn phí thêm quanh 15 Coin mỗi ngày thì vẫn trong khung.

Chạy lại: `dotnet run --project Tools/EconomyBalance -c Release -- 30` (số cuối = số ngày). Test `ShopTests.Forecast_EarnAndSpend_StayInBand` giữ các số trên trong khoảng an toàn.
Cách tính: tiền ăn theo đúng tốc độ hao no, hạt theo tỉ lệ rơi thật, luống theo số ngày lớn (vào game 1 lần / ngày thì đất chỉ ẩm nửa ngày); ví trên 500 Coin thì mỗi
ngày 10% phần dư đi vào pháo hoa, đèn trời.

### Chặn cày Coin (02/01/2027, GDD G102)

- **Leo tháp:** đánh lại không thêm sao thì không có Coin (trước: 1–9 Coin mỗi lần, 15 lần / ngày, không tốn sức).
- **Thắng 1vs1:** chỉ 5 trận thắng đầu mỗi ngày có Coin.
- Bảng dự báo không đổi: người chơi thường tính 1 trận thắng / ngày, cày tính 3, và bảng chưa từng tính Coin đánh lại tháp.

### Săn quái 100 màn (27/12, GDD G96)

Nhiều màn hơn nên mỗi màn ít Coin hơn: lần đầu = 2 + 0,03 × số thứ tự màn, trùm gấp đôi, đánh lại 12%. Trước là 18 màn dài.

| Người chơi thường, 30 ngày đầu | 18 màn cũ | 100 màn |
|---|---|---|
| Coin từ màn mới | 498 | 382 |
| Thu đều / ngày | 70 | 68 |
| Ví ngày 30 | 1.011 | 866 |
| Đủ mua đá chọn hệ | ngày 12 | ngày 12 |

- Qua hết 100 màn đủ 3 sao được khoảng 770 Coin, trải trên chừng 50 ngày.
- Chơi ít: ví ngày 30 từ 856 lên 878, đủ mua đá ngày 16 (trước 20). Cày: 729 lên 758, vẫn ngày 11.
- Mỗi lần săn nay khoảng 30 quái nên tỉ lệ rơi hạt đổi từ 1,2% xuống 0,4% mỗi con, vẫn khoảng 11% mỗi lần săn.

### Battle pass (26/12, GDD G92)

Quà quy ra Coin theo giá quầy ở trên. Đá chọn hệ (mốc 30 VIP) tính riêng.

| | Hàng thường | Hàng VIP |
|---|---|---|
| Số phần quà | 16 | 30 |
| Coin | 70 | 300 |
| Đồ, quy ra Coin | khoảng 370 | khoảng 1.000 + 1 đá chọn hệ |

| Hồ sơ, có hàng thường | Thu đều / ngày (chưa có pass → có pass) | Ví ngày 30 | Đủ mua đá |
|---|---|---|---|
| Chơi ít | 28 → 34 | 856 | ngày 20 |
| Người chơi thường | 55 → 70 | 1.011 | ngày 12 |
| Cày | 98 → 112 | 729 | ngày 11 |

- Mùa dài 5 tuần (35 ngày). Bảng trên tính 30 ngày đầu, nên cả mùa thì phần thu từ pass mỗi ngày thấp hơn một chút.
- Nhiệm vụ chỉ cho điểm, không cho Coin, nên không có nguồn Coin nào ngoài bảng quà.
- VIP 100 Ngọc: bán lẻ riêng viên đá đã là 50 Ngọc. Quà VIP chủ yếu là đồ dùng, không phải Coin, nên mua VIP 3 mùa liền ví vẫn dưới 1.800 Coin (test giữ).

## 4. Chỉnh số ở đâu

| Muốn | Sửa |
|---|---|
| Giá / gói từng món quầy | `Core/Economy/ShopGoods.cs` (`ShopCatalog.Defs`) |
| Túi mở đầu, bát cứu đói, tác dụng vitamin / nước, vui khi xem pháo | `GameConfig.EconomyConfig` |
| Điểm danh, kho báu | `DailyConfig` (`Garden/DailyService.cs`) |
| Battle pass: quà từng mốc, điểm, nhiệm vụ, giá VIP | `Economy/PassConfig.cs` |
| Thưởng trận | `EconomyConfig.BotWinCoins / PvpWinCoins`, `AdventureConfig.CoinsBase / CoinsPerStage` |
| Thưởng Leo tháp | `TowerConfig.CoinsBase / CoinsPerFloor / BossCoins`, rương ở `TowerConfig.BossChest / StarChest` |
| Thưởng sổ quái | `AdventureConfig.BookCoins / BossBookCoins` |
| Hạt giống rơi | `HuntLootConfig` (`Battle/HuntLoot.cs`), `BondConfig.GiftSeedChance`, `EconomyConfig.TeenBlueberrySeeds` |
| Số quả, độ no của quả | `FarmConfig.Crops` |
| Món nào hiện trong quầy | `Economy/ShopMenu.cs` + `Features.DurableGoods / SeedShop / ShopAds` |
| Giá đồ lâu dài (đang ẩn) | `EconomyConfig.AccessoryPrices / DecorPrices / ToyPrices`, `FarmService` (gói hạt) |

Sửa xong chạy `Tools/EconomyBalance` + `dotnet test Tools/LogicTests` (test dự báo báo ngay nếu lệch khỏi khoảng an toàn).

## 5. Đá chọn hệ và Ngọc Mắt Mèo (26/12, GDD G89, G90)

- **Đá 1.500 Coin hoặc 50 Ngọc, 5 hệ cùng giá** (Dat chốt giá 26/12). Lúc bé đầu tiên lên Adult (ngày 5–7) ví khoảng 680 Coin: chưa đủ, đúng ý "bán giá cao". Để dành thì có sau khoảng 2 tuần. Test `StoneTests` giữ 2 mốc này.
- **Ngọc chỉ mua bằng tiền thật**, giá gợi ý 50 Ngọc 49.000 ₫ · 110 Ngọc 99.000 ₫ · 240 Ngọc 199.000 ₫. Gói lẻ vừa đúng 1 viên đá nên không ai bị thừa Ngọc.
- **Dùng Ngọc cần có mạng** (GDD G105): máy chủ giữ số Ngọc đúng, sửa file lưu không thêm được Ngọc.
- **Không đổi Ngọc ra Coin.** Coin mua được thức ăn, thuốc nên bán Coin là phá cân bằng ở mục 3.
- Giá tiền thật sửa ở Play Console / App Store Connect. Số Ngọc mỗi gói ở `StoreProducts`, giá Ngọc của món ở `ShopCatalog` (`GemPrice`).
