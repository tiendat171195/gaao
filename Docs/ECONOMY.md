# PawAI — Cân bằng Coin: kiếm & tiêu (làm lại 18/12/2026)

Dat 18/12: "kiểm tra và làm lại về tỉ lệ kiếm được tiền để biết điều chỉnh lại tỉ lệ kiếm tiền và tiêu tiền. Tránh tình trạng
thiếu tiền trầm trọng, hoặc dư tiền quá nhiều." Đi cùng việc làm lại quầy hàng (GDD G62): **thức ăn phải mua**, thuốc / vitamin,
đồ chơi 1 lần (pháo hoa, đèn trời).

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

**Nguồn thu giảm** (`GameConfig`, `DailyService`, `Adventure`, `WishService`):

| Nguồn | Cũ | Mới |
|---|---|---|
| Quà chuỗi ngày (ngày 1–7) | 20 / 25 / 30 / 35 / 40 / 50 / 150 | 10 / 15 / 15 / 20 / 20 / 25 / 60 |
| Nhiệm vụ ngày (mỗi việc) | 10–25 | 6–12 (đào kho báu 8) |
| Xong cả 3 nhiệm vụ | 40 | 15 |
| Kho báu (mỗi ụ) | 10–25 (quà phụ 5) | 5–10 (quà phụ 3) |
| Quà tình thân | 8–16 | 4–8 |
| Điều ước | 5 | 4 |
| Quảng cáo +Coin | 20 | 10 |
| Thắng hình nộm Dễ / Thường / Khó | 5 / 10 / 15 | 2 / 4 / 6 |
| Thắng PvP | 30 | 20 |
| Thám hiểm thắng lần đầu | 10 + 4 × màn (đánh lại ×0,2) | 6 + 2 × màn (đánh lại ×0,15) |

**Đồ lâu dài đắt hơn ×1,5**: phụ kiện 120 / 180 / 150 / 380, trang trí 220 / 180 / 450 / 300, đồ chơi vườn 90 / 140 / 200,
gói hạt 25 / 35 / 45 / 60 (quả vườn không rẻ hơn hẳn hạt mua: no / Coin của quả < hạt × 1,3). Tổng đồ lâu dài ≈ 2.410 Coin.

**Lưới đỡ (không bao giờ để bé đói vì hết tiền):**

- Túi mở đầu: 6 bát hạt, 2 chén sữa, 2 quả táo, 1 viên vitamin (`EconomyConfig.WelcomeBag`).
- **Bát cứu đói**: túi hết món ăn được + ví không đủ mua gói rẻ nhất + bé đói (no < 35) → khay vẫn đưa 1 bát hạt (bé ốm: cháo),
  tối đa 2 bát / ngày (`RationBelow`, `RationsPerDay`).
- Lần ốm đầu tiên: thuốc chữa được bệnh lúc đó là quà (0 Coin).
- Thú mất: túi đồ, Coin vẫn còn (của người chơi).

## 3. Mô phỏng 30 ngày (`Economy/EconomyForecast.cs`)

Chạy lại: `dotnet run --project Tools/EconomyBalance` (in bảng từng ngày). Test `ShopTests.Forecast_EarnAndSpend_StayInBand` giữ
các số trong khoảng an toàn: ví không bao giờ ≤ 0, dư mỗi ngày (thu đều − chi thường) 15–110 Coin, người chơi thường sắm đủ đồ
lâu dài trong tuần 3–4 (không phải tuần đầu), cuối 30 ngày ví < 2.000.

Mô hình: tiền ăn tính theo đúng tốc độ hao no (kể cả lúc vắng), người chơi chọn món theo hồ sơ, quả vườn bù 1 phần; thuốc theo tần
suất ốm; đồ chơi 1 lần chỉ mua khi ví còn đủ "để dành"; đồ lâu dài mua ngay khi đủ tiền (rẻ trước).

| Hồ sơ | Thu đều / ngày | Chi thường / ngày (ăn · thuốc+vitamin · pháo · hạt) | Ví thấp nhất | Sắm đủ 2.410 Coin đồ lâu dài | Ví ngày 30 |
|---|---|---|---|---|---|
| Chơi ít (1 lần / ngày) | 54 | 15 (15 · 0 · 0 · 0) | 82 | chưa đủ trong 30 ngày (đã có 10 / 11 món) | 224 |
| Người chơi thường (3 lần / ngày) | 123 | 66 (9 · 14 · 24 · 21) | 82 | ngày 20 | 1.064 |
| Cày (6 lần / ngày, xem đủ quảng cáo) | 205 | 146 (20 · 37 · 53 · 41) | 155 | ngày 14 | 1.087 |

"Thu đều" = không tính thưởng 1 lần (hướng dẫn, lên giai đoạn, lần đầu thắng màn). Người chơi thường tiền ăn thấp vì có quả vườn.

Đọc bảng:

- **Không thiếu tiền trầm trọng**: chơi ít vẫn dư ~40 Coin / ngày sau tiền ăn; ví thấp nhất luôn > 80 (đủ 2 gói hạt).
- **Không dư quá nhiều**: người chơi thường tiêu ~55% thu nhập cho việc thường ngày, phần dư để sắm đồ lâu dài trong 3 tuần; sau
  khi sắm đủ mới dư dần (~60 / ngày) — chỗ cho nội dung mới về sau (đồ mới, sự kiện).
- Cày nhiều thì tiêu nhiều (pháo hoa, thuốc bổ), không bỏ xa người chơi thường quá 2 lần.

## 4. Chỉnh số ở đâu

| Muốn | Sửa |
|---|---|
| Giá / gói từng món quầy | `Core/Economy/ShopGoods.cs` (`ShopCatalog.Defs`) |
| Túi mở đầu, bát cứu đói, tác dụng vitamin / nước, vui khi xem pháo | `GameConfig.EconomyConfig` |
| Quà ngày, nhiệm vụ, kho báu | `GameConfig.DailyConfig`, `Garden/DailyService.cs` |
| Thưởng trận | `EconomyConfig.BotWinCoins / PvpWinCoins`, `AdventureConfig.CoinsBase / CoinsPerStage` |
| Giá đồ lâu dài | `EconomyConfig.AccessoryPrices / DecorPrices / ToyPrices`, `FarmService` (gói hạt) |

Sửa xong chạy `Tools/EconomyBalance` + `dotnet test Tools/LogicTests` (test dự báo báo ngay nếu lệch khỏi khoảng an toàn).
