# PawAI — Đề xuất nhịp game mới (bản 2, theo mốc Dat chọn)

Trạng thái: **đề xuất, chưa sửa code gameplay.** Dat duyệt xong mới làm.
Ngày viết: 11/12/2026. Nhánh: `claude/pacing-proposal` (từ `claude/prop-loaders`).

Bản 2 (11/12, Dat chốt): "Child: trong 3 ngày, Teen: từ D3, Adult: từ D7, Ultimate: từ D15. Pacing theo ngày như vậy, nhưng có thể tăng tốc dựa vào việc chăm sóc, cho ăn, đi đánh quái...". Bản 1 (Teen D1 / Adult D3 / Ultimate D7) đã bỏ.

Quy ước ngày: **D0 = ngày cài game**, D1 = hôm sau, D7 = 7 ngày sau.
"Người chơi thường" = 3 lần vào game / ngày, mỗi lần 6–8 phút (top 25% game mobile theo GameAnalytics: ~5 phút / lần, 5–6 lần / ngày).

---

## 0. Tóm tắt

| Mốc | Hiện tại | Mốc gốc (chỉ giữ bé khỏe) | Người chơi thường | Chăm hết sức (nhanh nhất) |
|---|---|---|---|---|
| Child | Ngày 3 | D1 (24 giờ) | ~19 giờ: **sáng D1** | 18 giờ |
| Teen | Ngày 7 | **D3** | **chiều D2** | D2 |
| Adult (chốt hệ) | Ngày 14 | **D7** | **D5–D6** | D5 |
| Ultimate | Ngày 30 + điều kiện | **D15** + điều kiện | **D12** | D11 |
| Sau Ultimate | — | Sao Ultimate ★1–★5 (~D30) | | |

Ý chính:

1. **Lớn theo giờ thật + giờ thưởng.** Mỗi giờ bé khỏe = 1 giờ lớn. Chăm, cho ăn, đi dạo, đánh quái... cộng thêm giờ lớn (tối đa 8 giờ / ngày). Không làm gì mà bé vẫn khỏe thì đúng mốc gốc D1 / D3 / D7 / D15; chăm tốt thì sớm hơn tới ~1/3.
2. **Bé ốm thì không lớn.** Bỏ bê không bao giờ nhanh hơn chăm.
3. Mỗi lần lớn có **lễ tiến hóa** người chơi tự bấm xem, không lớn lén lúc tắt app.
4. Hướng dẫn rút từ 15 bước còn 6, giữ chết vĩnh viễn nhưng thêm lưới đỡ người mới.
5. Ultimate sớm nhất ~D11 nên bản ra mắt **không cần model Ultimate**, miễn ra 5 model Ultimate trong ~10 ngày sau ra mắt (mục 6).

---

## 1. Nhịp hiện tại (đọc từ GDD + code)

- Tiến hóa chỉ theo tuổi: `EvolutionConfig` Child 3 / Teen 7 / Adult 14 / Ultimate 30 ngày (`EvolutionRules.StageByAge`).
- Ultimate cần thêm: CareScore 7 ngày ≥ 80, thuộc 4 chiêu hoặc 4 trò, 7 ngày không ốm (`CanUltimate`).
- Hệ chốt lúc lên Adult, theo điểm tập 14 ngày, trần 30 điểm / hướng / ngày.
- Mở theo giai đoạn: chiêu V (Child), thế thủ (Teen), V2 + Tuyệt chiêu (Adult), Z2 (Ultimate); vùng săn 2 / 3 / 4 / 5 hợp với Child / Teen / Adult / Ultimate.
- Mở theo tình thân: Quen thuộc D0, Thân thiết D1, Gắn bó ~D3, Thương lắm ~D7, Tri kỷ ~D11 (chăm đủ mỗi ngày).
- Hướng dẫn 15 bước (chào → ... → ra ngoài → quà 60 Coin).
- Quà chuỗi ngày 20 / 25 / 30 / 35 / 40 / 50 / 80 Coin, bỏ 1 ngày là về ngày 1.
- Hỏi quyền thông báo sau 90 giây chơi; tối đa 8 thông báo hẹn trước.
- Bỏ bê 24h mệt, 72h ốm, 168h chết.

**Vấn đề:**

- 3 ngày đầu bé không đổi gì về hình dáng. Mốc đầu tiên (Child) tới sau D1 và D3, đúng lúc người chơi bỏ game nhiều nhất.
- Các mốc lớn (lộ hệ ngày 14, Ultimate ngày 30) nằm sau lúc hầu hết người chơi đã bỏ (D7 trung vị ngành dưới 4%).
- Hướng dẫn 15 bước dồn hết hệ thống vào lần chơi đầu: dài, nhiều chữ, quá tải.
- Bỏ 1 ngày là mất chuỗi quà: phạt đúng nhóm người đang lưỡng lự.

---

## 2. Tham khảo

| Nguồn | Điều rút ra |
|---|---|
| Tamagotchi V1 Connection ([Tamatalk](https://www.tamatalk.com/threads/how-long-does-it-take-for-a-child-become-a-teen.8972/)) | Baby 1 giờ → Child 24 giờ → Teen 72 giờ → Adult. **Lên Adult sau ~4 ngày.** |
| Digimon V-Pet bản 1 ([With the Will](https://lcd.withthewill.net/VpetEvo1)) | Baby I → Baby II sau ~60 phút. Lên dạng Perfect cần ≥ 15 trận, không chỉ chờ giờ. Dạng tiến hóa theo lỗi chăm + số lần tập. |
| GameAnalytics benchmark 2026 ([tóm tắt](https://gamedevreports.substack.com/p/gameanalytics-mobile-and-pc-game)) | D1: top 25% ~30%, top 10% ~40%. D7: trung vị < 4%, top 25% 6–7%, top 10% 11–12%. D30 top 25% ~1,7%. Top 25%: ~5,2 phút / lần, 5,3–5,7 lần / ngày. |
| GameAnalytics FTUE ([bài](https://gameanalytics.com/blog/tips-for-a-great-first-time-user-experience-ftue-in-f2p-games)) | Người chơi phải thấy giá trị trong **2–3 phút** đầu; cho thắng sớm; ít lựa chọn lúc đầu; đo phễu từng bước hướng dẫn. |
| Google Play về thông báo ([bài](https://medium.com/googleplaydev/optimizing-notifications-in-games-5efd6ba89701)) | Nhiều thông báo / ngày đi cùng tỉ lệ tắt thông báo cao hơn và **D1 thấp hơn**; chỉ giữ thông báo người chơi thực sự mở. |
| Pokémon Sleep ([Critical Play](https://mechanicsofmagic.com/2026/05/22/critical-play-pokemon-sleep/)) | 1 mốc chính mỗi sáng + tích lũy theo tuần; tiến độ không mất khi lỡ 1 ngày. |

**Suy ra (tôi tự rút, chưa đo trên PawAI):**

- Game nuôi thú kinh điển cho lần lớn đầu tiên trong **khoảng 1 giờ**, lên dạng trưởng thành trong **3–4 ngày**. PawAI bản cũ chậm hơn ~3–4 lần; bản này (Dat chốt mốc ngày) vẫn chậm hơn Tamagotchi nhưng nhanh gấp đôi bản cũ.
- Tiến hóa nên phụ thuộc cả thời gian **và** việc người chơi làm (như Digimon cần số trận), để chơi nhiều thấy được đền đáp.
- Mỗi ngày đầu cần 1 "cuộc hẹn" rõ ràng (cây chín, bé sắp lớn, quà ngày) thay vì 8 thông báo nhắc chăm.

Mục tiêu đề xuất (để đo sau khi ra mắt): **D1 ≥ 40%, D7 ≥ 12%, D30 ≥ 4%**, lần chơi đầu 10–15 phút, sau đó 5–8 phút / lần, 3–4 lần / ngày.

---

## 3. Cơ chế: giờ lớn

**Giờ lớn** = giờ thật + giờ thưởng. Bé lên giai đoạn khi đủ giờ lớn:

| Giai đoạn | Giờ lớn cần | = mốc gốc | Điều kiện khác |
|---|---|---|---|
| Child | 24 | D1 | — |
| Teen | 72 | D3 | — |
| Adult | 168 | D7 | — |
| Ultimate | 360 | D15 | Như cũ: 4 chiêu hoặc 4 trò · CareScore 7 ngày ≥ 80 · 7 ngày không ốm |

**Giờ thật** (tính cả lúc tắt app, theo giờ máy chủ): Khỏe ×1 · Mệt ×0,5 · Ốm / Nguy kịch ×0.

**Giờ thưởng** (đề xuất, chỉnh được):

| Việc | Thưởng | Giới hạn |
|---|---|---|
| Cho ăn | +5 phút | |
| Ăn quả vườn / món nấu | +10 / +15 phút | |
| Tắm | +15 phút | cách lần được cộng trước ≥ 20 giờ (31/12) |
| Ngủ trong ổ (1 giấc) | +15 phút | cách giấc được cộng trước ≥ 6 giờ (02/01) |
| Vuốt ve (mỗi 15 giây xoa) | +3 phút | 20 phút / ngày |
| Chơi đồ chơi (mỗi lượt) | +3 phút | 20 phút / ngày |
| Hiểu ý bé (mong muốn) | +20 phút | |
| Đi dạo 1 lượt | +25 phút | |
| Săn quái: sao 1 / 2 / 3 của mỗi màn | +15 / +10 / +10 phút | mỗi sao 1 lần (02/01, G102; trước: thắng +25, lần đầu +10) |
| Leo tháp: mỗi sao của mỗi tầng | +10 phút | mỗi sao 1 lần (02/01, G102) |
| Hình nộm / thắng đấu tập | +20 phút | 60 phút / ngày (02/01) |
| Thuộc chiêu / trò mới | +45 phút | |
| Xong 1 nhiệm vụ ngày | +15 phút | |
| Xong hướng dẫn | +1 giờ | 1 lần |

- **Trần 8 giờ thưởng / ngày** (bé nhanh nhất gấp 1,33 lần mốc gốc). Đủ trần thì có chữ "Hôm nay bé lớn đủ rồi, mai lớn tiếp!"; việc chăm vẫn tính tình thân, Coin, nhiệm vụ.
- Bé ốm: không được giờ thưởng.
- Mỗi việc có thưởng hiện chữ nổi nhỏ "+15 phút lớn" và vòng lớn trên chip tên đầy thêm: người chơi thấy rõ chăm thì bé lớn nhanh.
- Ghép vào sự kiện có sẵn (`CareDone`, `AdventureWon`, `BattleEnded`, đi dạo, thuộc trò, hiểu ý, nhiệm vụ), không sửa từng chỗ.

**Kiểm nhanh bằng tay** (cộng theo bảng, bé khỏe suốt, chưa chạy mô phỏng):

| Kiểu chơi | Giờ thưởng / ngày | Child | Teen | Adult | Ultimate |
|---|---|---|---|---|---|
| Không làm gì, bé vẫn khỏe | 0 | D1 | D3 | D7 | D15 |
| Chơi ít (1 lần × 7 phút) | ~2 giờ | D1 | D2–D3 | D6 | D14 |
| **Người chơi thường** (3 lần × 7 phút) | ~6 giờ | **sáng D1** | **chiều D2** | **D5–D6** | **D12** |
| Chăm hết sức (chạm trần) | 8 giờ | D0 tối / D1 | D2 | D5 | D11 |

Người chơi thường: cho ăn 4 lần, 2 quả, tắm, ngủ ổ, vuốt ve + chơi (40'), 2 mong muốn, 2 lần đi dạo, 3 trận săn, 1 buổi tập, 3 nhiệm vụ, 1 món ≈ 5 giờ 50 phút. Từ 02/01 (G102) săn chỉ tính sao mới: 2 màn mới + 1,2 tầng tháp mỗi ngày, trung bình 2 sao ≈ 5 giờ 20 phút, Adult và Ultimate muộn hơn khoảng 2–3% (Ultimate 12,0 thành 12,3 ngày).

**Lễ tiến hóa:** đủ giờ lúc người chơi vắng thì bé **chờ**: vào vườn thấy bé phát sáng trong kén ánh sáng, chạm / xoa để bắt đầu lễ 8 giây (camera lia gần, nhạc riêng, model mới hiện ra, báo chiêu vừa mở). Thông báo "Kem sắp lớn rồi!" khi đủ.

**Thưởng mỗi lần lớn:** Child +30 Coin · Teen +60 Coin + 3 hạt việt quất · Adult +100 Coin + 1 đồ trang trí miễn phí theo hệ · Ultimate +200 Coin + Vương miện (đang bán 250).

---

## 4. Timeline (người chơi thường)

### Phút 0–10 (lần chơi đầu)

| Phút | Việc | Cảm giác muốn có |
|---|---|---|
| 0:00 | Màn vườn, quả trứng trong ổ. Chạm / xoa trứng 3 lần → trứng nứt → bé nở | "Bé là của mình" |
| 0:30 | Đặt tên (để trống = "Bé") | |
| 0:45–3:00 | **Hướng dẫn 6 bước, làm thật:** chạm đất cho bé chạy tới → vuốt ve → kéo táo cho ăn → kéo bé xuống hồ tắm → gieo hạt dâu → xong (+60 Coin, +1 giờ lớn) | Thấy vòng lớn trên chip tên + chữ "+15 phút lớn" |
| ~3:00 | Bé có mong muốn đầu tiên. Làm đúng → +20 phút lớn | Bé "biết đòi" |
| 4–8 | Gợi ý **đi dạo Đồi Cỏ Gió** (75 giây, hoa, Coin, hạt, gặp Thỏ Bông) | Thế giới ngoài vườn |
| 8–12 | Thẻ "Con đường lớn lên": "Bé lên Child sau ~18 giờ nữa. Chăm bé thì nhanh hơn". Dâu chín sau 45 phút. Mai có quà ngày 2. **Hỏi bật thông báo ở đây** (đã có lý do) | Biết khi nào quay lại |

Phần còn lại của hướng dẫn cũ (quầy hàng, hòm thư, sổ tay, sân tập, thám hiểm, đấu trường, bếp, kho báu) thành **mẹo theo ngữ cảnh**, mỗi lần vào game mở 1–2 mẹo, trải trong D0–D2.

Lưu ý: theo mốc Dat chốt, **lần chơi đầu không có lần lớn**. Thay bằng: nở trứng + vòng lớn đầy dần trước mắt + đồng hồ "còn ~18 giờ" ngắn lại mỗi lần chăm.

### D0 (cùng ngày, lần 2–3)

- Hái dâu, cho bé ăn quả, nhiệm vụ ngày đầu, đào 2 kho báu, thử sân tập / săn màn 1.
- Tình thân lên Quen thuộc. Tối: bé đi ngủ trong ổ. Thông báo sáng mai: "Kem sắp lớn rồi!".

### D1 — Child

- Mở game: bé trong kén sáng → **lễ lên Child** (dáng mập hơn, mở chiêu hệ cấp 1, trò mới). Không cần model mới.
- Bé ra chào + trang nhật ký đầu. Tình thân Thân thiết → quà mỗi ngày từ bé. Quà chuỗi ngày 2.

### D2 — Teen

- Chiều / tối D2: **lễ lên Teen** (model Teen mới), mở thế thủ hệ, vùng săn 3.
- **Đồng hồ nghiêng hệ** hiện ra: 5 bóng mờ Adult + thanh nghiêng ("Bé đang nghiêng về Lửa 41% · Nước 24% ..."). "Khoảng 3 ngày nữa bé thành Adult. Tập kiểu nào thì thành hệ đó." Móc chính D2–D5: người chơi tự lái hệ.
- Mở **Đấu trường PvP** từ Teen (đề xuất; trước đó chỉ đấu hình nộm).

### D3 – D4

- Lái hệ, đi dạo Hồ Sương, bếp + món khoái, sao Thám hiểm vùng 2–3. Tình thân Gắn bó (~D3).
- Không có mốc tiến hóa: giữ bằng quà ngày, mong muốn, cây, nhiệm vụ, đồng hồ "Adult sau ~2 ngày".

### D5 – D6 — Adult (lộ hệ)

- Thông báo trước 1 lần: "Mai Kem thành Adult, đang nghiêng về Lửa".
- **Lễ lên Adult**: lộ hệ + model Adult theo hệ, mở V cấp 2 + Tuyệt chiêu, quà trang trí theo hệ, vùng Núi Lửa.
- Thẻ "Con đường Ultimate": checklist (đủ giờ lớn · 4 chiêu hoặc 4 trò · chăm tốt 7 ngày · 7 ngày không ốm).

### D7

- Quà chuỗi ngày 7 (đề xuất 150 Coin + 1 phụ kiện chỉ có ở quà này). Tình thân Thương lắm → bé tự làm trò.

### D8 – D11

- Học đủ chiêu / trò, sao vùng 4, mùa rank. Mỗi ngày checklist Ultimate thêm tick. Tình thân Tri kỷ (~D11).

### D12 — Ultimate (người chơi thường; mốc gốc D15)

- **Lễ Ultimate** lớn nhất: màn tối, hạt hệ bùng lên, tên dạng Ultimate chữ to. Mở Tuyệt chiêu cấp 2 + Hang Pha Lê.

### D14 trở đi

- **Sao Ultimate ★1–★5** (mới): giờ lớn vẫn tích sau Ultimate, mỗi 96 giờ lớn 1 sao (★5 ≈ D30). Mỗi sao: vầng sáng / hạt hệ đẹp hơn + Coin + ghi lên bia mộ. **Không tăng chỉ số trận.**
- D14: sinh nhật 2 tuần (đã có). Rank, sổ quái, sổ hoa, công thức, 75 sao bản đồ.

---

## 5. Giữ chậm có chủ đích

| Thứ | Vì sao chậm |
|---|---|
| Mốc gốc D3 / D7 / D15, tăng tốc tối đa 1/3 | Dat chốt: bé lớn theo ngày thật, chăm chỉ giúp nhanh hơn chứ không bỏ qua |
| Rank / Elo, mùa 30 ngày | Mục tiêu dài cho người thích đánh |
| Tình thân Tri kỷ (~D11) | "Thân thì phải nuôi lâu" |
| 75 sao Thám hiểm, trùm vùng 5 | Cần Ultimate + kỹ năng |
| Sao Ultimate ★5 (~D30) | Giờ lớn còn ý nghĩa sau Ultimate |
| Mua hết đồ (~1.300 Coin, ~2 tuần) | Kinh tế giữ như cũ |
| Chết vĩnh viễn | Bản sắc của game |

---

## 6. Hợp với bản ra mắt ít model

Bản ra mắt: Mèo **Baby, Teen, 5 Adult** (7 model) + vườn 8 model; 5 Ultimate để đợt sau.

- Child (D1) dùng model Baby: miễn phí.
- Teen (D2), Adult (D5–D7): có trong bản ra mắt.
- **Ultimate sớm nhất ~D11** sau khi người chơi cài game. Ra **5 model Ultimate trong ~10 ngày sau ra mắt** là kịp.
- Dự phòng nếu trễ: "Ultimate tạm" = model Adult + to hơn 8% (`UltimateScale` đã có) + vầng sáng / hạt hệ + mắt phát sáng; bản cập nhật tự đổi sang model thật.
- Không nên cắt hệ, vì lái hệ là móc chính D2–D5.

---

## 7. Lưới đỡ cho người mới (giữ chết vĩnh viễn)

- **Nhu cầu hao chậm 25% trong 72 giờ đầu**, sau đó như cũ.
- **Lần đầu bé Ốm**: hòm thư tặng 1 thuốc miễn phí (1 lần / người chơi).
- Chết vẫn sau 168 giờ bỏ bê, nhưng bé mất lúc bạn vắng thì **trứng có ngay khi quay lại** (thay vì chờ thêm 24 giờ), vẫn thừa hưởng 1 gene.
- **Chuỗi quà ngày không về 0**: lỡ 1 ngày thì lùi 1 bậc. Ngày 7 = 150 Coin + phụ kiện riêng.

---

## 8. Thông báo

- Hỏi quyền sau hướng dẫn, lúc thẻ "Con đường lớn lên" hiện (thay vì sau 90 giây).
- D0–D7: **tối đa 2 thông báo / ngày**, ưu tiên: bé sắp lớn > cây chín (chỉ lần đầu) > đói / buồn ngủ > ốm. Sau D7 giữ luật cũ (tối đa 8 hẹn trước, gộp trong 60 phút). Giữ giờ yên tĩnh 22:00–08:00.
- Thông báo mới: "Kem sắp lớn rồi!", "Mai Kem thành Adult, đang nghiêng về Lửa".

---

## 9. Rủi ro

| Rủi ro | Cách đỡ |
|---|---|
| Lần chơi đầu + D0 không có lần lớn (theo mốc Dat chốt) | Nở trứng, vòng lớn đầy dần, đồng hồ ngắn lại mỗi lần chăm, lễ Child sáng D1 làm móc quay lại |
| D3–D4 không có mốc | Quà ngày, mong muốn, cây, nhiệm vụ, đồng hồ nghiêng hệ |
| Hết nội dung sau Ultimate (1 loài, ít model) | Sao Ultimate, rank, sưu tập; tung loài mới theo plan. Đo D14 / D30 rồi chỉnh |
| 1 người = 1 thú: muốn có loài mới phải đợi bé chết | **Dat quyết sau**: có mở trứng thứ 2 / đời sau không. Đề xuất này không đổi luật đó |
| Cày giờ thưởng | Trần 8 giờ / ngày, tính theo giờ máy chủ |
| File lưu cũ: bé đã nhiều ngày tuổi | Giờ lớn = số giờ tuổi lúc mở game (cũ chỉ theo tuổi nên khớp mốc gốc), giữ giai đoạn hiện tại, không tụt |
| Số giờ thưởng là ước lượng tay | Viết `Tools/PacingSim` mô phỏng 4 kiểu chơi trước khi chốt |

---

## 10. Sẽ sửa gì (sau khi Dat duyệt)

| Chỗ | Thay đổi |
|---|---|
| `EvolutionConfig` (`Core/Config/GameConfig.cs`) | `ChildAtDays` 3 → 1, `TeenAtDays` 7 → 3, `AdultAtDays` 14 → 7, `UltimateAtDays` 30 → 15, tính theo **giờ lớn** thay vì tuổi; thêm `TiredGrowthFactor` 0,5, `BonusGrowthCapHours` 8, bảng giờ thưởng, `UltimateStarHours` 96, `UltimateMaxStars` 5. Điều kiện Ultimate khác giữ nguyên |
| `EvolutionRules` (`Pet/Evolution/Evolution.cs`) | `StageByAge` → `StageByGrowth`; `CanUltimate` dùng giờ lớn; trạng thái "chờ lễ tiến hóa" |
| `PetGrowth` + file lưu | Thêm `GrowthHours`, `BonusToday`, `BonusDay`, `UltimateStars`, `EvolutionPending`; tăng phiên bản file; file cũ: giờ lớn = giờ tuổi |
| Mô phỏng giờ (chỗ tính bù lúc tắt app) | Cộng giờ thật theo sức khỏe từng bước |
| `GrowthService` (mới) | Nghe sự kiện có sẵn, cộng giờ thưởng theo bảng mục 3 |
| `TutorialService` | 15 → 6 bước + nở trứng ở đầu; các bước còn lại thành mẹo theo ngữ cảnh |
| Vườn / UI | Vòng lớn trên chip tên, chữ "+15 phút lớn", thẻ "Con đường lớn lên", đồng hồ nghiêng hệ, kén ánh sáng + lễ tiến hóa |
| `DailyConfig` | Chuỗi quà lùi 1 bậc thay vì về 0; ngày 7 = 150 Coin + phụ kiện |
| `NotificationConfig` | Tối đa 2 / ngày trong D0–D7; thông báo "sắp lớn"; hỏi quyền sau hướng dẫn |
| `NeedsConfig` / `HealthConfig` | Hao chậm 25% trong 72 giờ đầu; thuốc tặng lần ốm đầu; trứng có ngay khi quay lại |
| `EconomyConfig` | Thưởng mỗi lần lớn (30 / 60 / 100 / 200 Coin + quà) |
| Mở PvP | Từ Teen |
| `SceneFlowCare` (dòng điều kiện Ultimate), `DebugOverlay` | Đổi chữ + hiện giờ lớn |
| Test | Sửa test tiến hóa; thêm test giờ thưởng, trần ngày, ốm không lớn, file cũ; `Tools/PacingSim` |
| `Docs/GDD.md` G7, G16, G44 | Ghi số mới |
