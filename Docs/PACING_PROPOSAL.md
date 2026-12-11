# PawAI — Đề xuất nhịp game mới (bản để Dat duyệt)

Trạng thái: **đề xuất, chưa sửa code gameplay.** Dat duyệt / chỉnh số xong mới làm.
Ngày viết: 11/12/2026. Nhánh: `claude/pacing-proposal` (từ `claude/prop-loaders`).

Quy ước ngày: **D0 = ngày cài game**, D1 = hôm sau, D7 = 7 ngày sau.
"Người chơi thường" = 3 lần vào game / ngày, mỗi lần 6–8 phút (top 25% game mobile theo GameAnalytics: ~5 phút / lần, 5–6 lần / ngày).

---

## 0. Tóm tắt

| Mốc | Hiện tại | Đề xuất (người chơi thường) |
|---|---|---|
| Nở trứng | Đã nở sẵn | **Phút thứ 1**: chạm / xoa trứng cho nở (khoảnh khắc đầu tiên) |
| Child | Ngày 3 | **Phút 8–12 của lần chơi đầu** (Child dùng lại model Baby, không tốn model) |
| Teen | Ngày 7 | **D1** (lần mở game đầu tiên của hôm sau) |
| Adult (chốt hệ) | Ngày 14 | **D3** |
| Ultimate | Ngày 30 + điều kiện | **D7** + điều kiện (chơi 1 lần / ngày: ~D14) |
| Sau Ultimate | — | Sao Ultimate ★1–★5 (~D30), rank, sưu tập (đi chậm có chủ đích) |

Ý chính:

1. **Lớn bằng "điểm lớn" + tuổi tối thiểu**, thay vì chỉ theo tuổi. Chăm và chơi nhiều thì lớn nhanh, nhưng có sàn thời gian thật nên không cày xong trong 1 buổi, và vẫn có lý do quay lại mỗi ngày.
2. **Mỗi ngày đầu có 1 mốc lớn để chờ**: D0 Child, D1 Teen, D3 Adult (lộ hệ), D7 Ultimate. Mốc nào cũng có lễ tiến hóa người chơi tự bấm xem.
3. **Hướng dẫn rút từ 15 bước còn 6** (dưới 3 phút), phần còn lại thành mẹo theo ngữ cảnh mở dần trong 3 ngày.
4. **Giữ chết vĩnh viễn**, nhưng thêm vài lưới đỡ cho người mới.
5. **Hợp với bản ra mắt ít model** (Mèo Baby, Teen, 5 Adult): Child không cần model mới. Ultimate tới D7 nên cần quyết cách hiện Ultimate ở bản ra mắt (mục 6).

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

- Game nuôi thú kinh điển cho lần lớn đầu tiên trong **khoảng 1 giờ**, lên dạng trưởng thành trong **3–4 ngày**. PawAI đang chậm hơn ~3–4 lần.
- Tiến hóa nên phụ thuộc cả thời gian **và** việc người chơi làm (như Digimon cần số trận), để chơi nhiều thấy được đền đáp.
- Mỗi ngày đầu cần 1 "cuộc hẹn" rõ ràng (cây chín, bé sắp lớn, quà ngày) thay vì 8 thông báo nhắc chăm.

Mục tiêu đề xuất (để đo sau khi ra mắt): **D1 ≥ 40%, D7 ≥ 12%, D30 ≥ 4%**, lần chơi đầu 10–15 phút, sau đó 5–8 phút / lần, 3–4 lần / ngày.

---

## 3. Cơ chế mới: điểm lớn + tuổi tối thiểu

Bé lên giai đoạn khi đủ **cả hai**: điểm lớn (tích từ việc làm cùng bé) và tuổi tối thiểu (giờ thật, theo giờ máy chủ).

| Giai đoạn | Điểm lớn | Tuổi tối thiểu | Điều kiện khác |
|---|---|---|---|
| Child | 40 | 0 | — |
| Teen | 160 | 18 giờ | — |
| Adult | 380 | 60 giờ (2,5 ngày) | — |
| Ultimate | 900 | 156 giờ (6,5 ngày) | 4 chiêu hoặc 4 trò · CareScore 72 giờ gần nhất ≥ 75 · 3 ngày không ốm |

**Nguồn điểm lớn** (con số đề xuất):

| Việc | Điểm | Giới hạn |
|---|---|---|
| Cho ăn | 2 | |
| Ăn quả vườn / món nấu | 3 / 4 | |
| Tắm | 4 | |
| Ngủ trong ổ (1 giấc) | 4 | |
| Vuốt ve (mỗi 15 giây xoa) | 1 | 10 / ngày |
| Chơi đồ chơi (mỗi lượt) | 1 | 10 / ngày |
| Hiểu ý bé (mong muốn) | 6 | |
| Đi dạo 1 lượt | 8 | |
| Thắng săn quái (lần đầu màn +4) | 8 | |
| Sân tập / đấu tập | 6 | |
| Thuộc chiêu / trò mới | 10 | |
| Xong 1 nhiệm vụ ngày | 5 | |
| Xong hướng dẫn | 20 | 1 lần |
| Thụ động: mỗi giờ bé khỏe + cả 4 nhu cầu ≥ 40 (kể cả lúc tắt app) | 1 | 20 / ngày |

- **Trần 150 điểm chủ động / ngày** (không tính thụ động). Đủ trần thì bé vẫn vui, vẫn tính tình thân, chỉ không lớn thêm hôm đó. Vòng điểm lớn có chữ "Hôm nay bé lớn đủ rồi, mai lớn tiếp!".
- Bé ốm: không được điểm lớn (thêm lý do chăm cho khỏe).
- Ghép vào sự kiện có sẵn (`CareDone`, `AdventureWon`, `BattleEnded`, đi dạo, thuộc trò, hiểu ý, nhiệm vụ), không sửa từng chỗ.

**Kiểm nhanh bằng tay** (cộng theo bảng, chưa chạy mô phỏng):

| Kiểu chơi | Điểm / ngày | Teen | Adult | Ultimate |
|---|---|---|---|---|
| Chơi nhiều (chạm trần) | 150 + 20 | D1 (chờ đủ 18h) | D2–D3 (chờ đủ 60h) | D6–D7 (chờ đủ 156h) |
| **Người chơi thường** (3 lần × 7 phút) | ~110 + 20 | **D1** | **D3** | **D7** |
| Chơi ít (1 lần × 7 phút) | ~45 + 20 | D2 | D5–D6 | D13–D14 |
| Bỏ không vào | chỉ thụ động, mà nhu cầu tụt dưới 40 thì hết | không lớn | | |

Ngày đầu người chơi thường được ~100 (lần đầu dài + 20 xong hướng dẫn), qua đêm +15 thụ động, nên đủ 160 ngay lần mở game sáng D1.

**Lễ tiến hóa:** đủ điều kiện lúc người chơi vắng thì bé **chờ**: vào vườn thấy bé phát sáng trong kén ánh sáng, chạm / xoa để bắt đầu lễ 8 giây (camera lia gần, nhạc riêng, model mới hiện ra, báo chiêu vừa mở). Người chơi luôn được tận mắt thấy bé lớn. Thông báo "Kem sắp lớn rồi!" khi đủ điều kiện.

**Thưởng mỗi lần lớn:** Child +30 Coin · Teen +60 Coin + 3 hạt việt quất · Adult +100 Coin + 1 đồ trang trí miễn phí theo hệ · Ultimate +200 Coin + Vương miện (đang bán 250).

---

## 4. Timeline từng mốc

### Phút 0–10 (lần chơi đầu, phần 1)

| Phút | Việc | Cảm giác muốn có |
|---|---|---|
| 0:00 | Màn vườn, quả trứng trong ổ. Chạm / xoa trứng 3 lần → trứng nứt → bé nở | "Bé là của mình" |
| 0:30 | Đặt tên (để trống = "Bé") | |
| 0:45–3:00 | **Hướng dẫn 6 bước, làm thật:** chạm đất cho bé chạy tới → vuốt ve → kéo táo cho ăn → kéo bé xuống hồ tắm → gieo hạt dâu ở vườn rau → xong (+60 Coin, +20 điểm lớn) | Thấy vòng điểm lớn trên chip tên đầy dần |
| ~3:00 | Bé có mong muốn đầu tiên (bong bóng). Làm đúng → +6 điểm, bé mừng | Bé "biết đòi" |
| 4–8 | Gợi ý 1 việc: **đi dạo Đồi Cỏ Gió** (75 giây, nhặt hoa, Coin, hạt, gặp Thỏ Bông) | Thế giới ngoài vườn |
| 8–12 | Đủ 40 điểm → bé phát sáng → **lễ lên Child** (dáng mập hơn chút, mở chiêu hệ cấp 1, trò mới) | Lần lớn đầu tiên ngay buổi đầu |
| sau lễ | Thẻ "Con đường lớn lên": Teen sau ~18 giờ + 120 điểm; dâu chín sau 45 phút; mai có quà ngày 2. **Lúc này mới hỏi bật thông báo** (đã thấy lý do) | Biết khi nào quay lại |

Phần còn lại của hướng dẫn cũ (quầy hàng, hòm thư, sổ tay, sân tập, thám hiểm, đấu trường, bếp, kho báu) thành **mẹo theo ngữ cảnh**, mỗi lần vào game mở 1–2 mẹo, trải trong D0–D2.

### Lần chơi đầu, phần 2 (phút 12–15, không bắt buộc)

- Sân tập: thử 1 buổi Huấn luyện (học Cắn), hoặc săn màn 1 vùng Đồi Cỏ Gió.
- Mục tiêu: rời game với bé Child, 1 luống dâu đang lớn, 1 việc đã thử ngoài vườn.

### D0 (cùng ngày, lần 2–3)

- Hái dâu (45 phút nếu tưới), cho bé ăn quả, nhiệm vụ ngày đầu tiên, đào 2 kho báu.
- Tình thân lên Quen thuộc (sáng mai bé chạy ra chào).
- Buổi tối: mẹo "Trời tối rồi", bé đi ngủ trong ổ → +4 điểm, sáng ra thụ động đã cộng.

### D1 — Teen

- Mở game: bé ra chào + trang nhật ký đầu tiên → **lễ lên Teen** (model Teen mới).
- **Đồng hồ nghiêng hệ** hiện ra: 5 bóng mờ Adult + thanh nghiêng theo cách tập ("Bé đang nghiêng về Lửa 41% · Nước 24% ..."). Dòng: "2 ngày nữa bé thành Adult. Tập kiểu nào thì thành hệ đó." Đây là móc chính của D1–D3: người chơi tự lái hệ.
- Mở thế thủ hệ, vùng săn 2–3 hợp sức. Tình thân Thân thiết → quà mỗi ngày từ bé.
- Quà chuỗi ngày 2.

### D2

- Tiếp tục tập để lái hệ; Hồ Sương (đi dạo) mở; bếp + món khoái.
- Cuối D2 / sáng D3: thông báo "Mai bé thành Adult rồi, hệ đang nghiêng về Lửa".

### D3 — Adult (lộ hệ)

- **Lễ lên Adult**: lộ hệ + model Adult theo hệ, mở chiêu V cấp 2 + Tuyệt chiêu, quà đồ trang trí theo hệ.
- Mở **Đấu trường PvP** (rank) từ Adult (đề xuất: trước Adult chỉ đấu hình nộm, để trận PvP đầu đã có Tuyệt chiêu).
- Thẻ "Con đường Ultimate": checklist 5 điều (900 điểm · ngày 7 · 4 chiêu hoặc 4 trò · chăm tốt 3 ngày · 3 ngày không ốm), mỗi điều có tick.

### D4–D6

- Học đủ chiêu / trò, săn vùng Núi Lửa, sao Thám hiểm. Tình thân Gắn bó (~D3–D4).
- Mỗi ngày checklist Ultimate thêm tick → lý do quay lại.

### D7 — Ultimate

- **Lễ Ultimate** (lớn nhất: màn tối, hạt hệ bùng lên, tên dạng Ultimate chữ to). Mở Tuyệt chiêu cấp 2 + vùng Hang Pha Lê.
- Trùng **quà chuỗi ngày 7** (đề xuất nâng lên 150 Coin + 1 phụ kiện chỉ có ở quà này).

### D8–D14 — sau Ultimate

- **Sao Ultimate ★1–★5** (mới): điểm lớn vẫn tích sau Ultimate, mỗi 600 điểm 1 sao (★5 ≈ D30 với người chơi thường). Mỗi sao: vầng sáng / hạt hệ đẹp hơn + Coin + ghi lên bia mộ. **Không tăng chỉ số trận** (PvP công bằng).
- Tình thân Thương lắm (~D7) → bé tự làm trò; Tri kỷ (~D11).
- Mùa rank, sổ quái 100 con, sổ hoa, công thức món, 75 sao bản đồ.
- D14: sinh nhật 2 tuần (đã có), mốc ★2.

---

## 5. Giữ chậm có chủ đích

| Thứ | Vì sao chậm |
|---|---|
| Rank / Elo, mùa 30 ngày | Mục tiêu dài cho người thích đánh |
| Tình thân Tri kỷ (~D11) | Giữ ý "thân thì phải nuôi lâu" |
| 75 sao Thám hiểm, trùm vùng 5 | Cần Ultimate + kỹ năng |
| Sao Ultimate ★5 (~D30) | Lý do giữ điểm lớn có ý nghĩa sau D7 |
| Mua hết đồ (~1.300 Coin, ~2 tuần) | Kinh tế giữ như cũ |
| Sổ quái / sổ hoa / công thức | Sưu tập lâu dài |
| Chết vĩnh viễn | Giữ nguyên: đó là bản sắc của game |

---

## 6. Hợp với bản ra mắt ít model

Bản ra mắt đang chốt: Mèo **Baby, Teen, 5 Adult** (7 model) + vườn 8 model; 5 Ultimate để đợt sau.

- Child ở phút ~10 **không cần model mới** (dùng model Baby, mập hơn) → mốc lớn đầu tiên miễn phí về model.
- Teen D1, Adult D3: đã có trong bản ra mắt.
- **Ultimate tới D7** nên người chơi đầu tiên chạm Ultimate 1 tuần sau ra mắt. 2 cách:
  - **A. Đưa 5 Ultimate vào bản ra mắt** (~175 credit nữa, theo plan gen model). Đẹp trọn vẹn ngay. **Tôi chọn cách này nếu credit tháng này còn đủ.**
  - **B. "Ultimate tạm"**: dùng model Adult + to hơn 8% (`UltimateScale` đã có) + vầng sáng / hạt hệ quanh người + mắt phát sáng, 0 credit. Bản cập nhật 2–3 tuần sau thay model thật; bé đã lên Ultimate tự đổi sang model mới.
- Hệ: nếu muốn bớt thêm model thì không nên cắt hệ, vì "lái hệ" là móc chính D1–D3.

---

## 7. Lưới đỡ cho người mới (giữ chết vĩnh viễn)

- **Nhu cầu hao chậm 25% trong 72 giờ đầu** (bé mới nở dễ nuôi), sau đó như cũ.
- **Lần đầu bé Ốm**: hòm thư tặng 1 thuốc miễn phí (1 lần / người chơi).
- Chết vẫn sau 168 giờ bỏ bê, nhưng: bé mất lúc bạn vắng thì **trứng có ngay khi quay lại** (thay vì chờ thêm 24 giờ), trứng vẫn thừa hưởng 1 gene. Người quay lại sau nhiều ngày gặp ngay 1 khởi đầu mới thay vì màn chờ.
- **Chuỗi quà ngày không về 0**: lỡ 1 ngày thì lùi 1 bậc (không mất hết). Quà ngày 7 tăng lên 150 Coin + phụ kiện riêng.

---

## 8. Thông báo

- Hỏi quyền **ngay sau lễ lên Child** (thay vì sau 90 giây): người chơi đã có lý do bật.
- D0–D7: **tối đa 2 thông báo / ngày**, ưu tiên: bé sắp lớn / đủ điều kiện tiến hóa > cây chín (chỉ lần đầu) > bé đói / buồn ngủ > ốm. Sau D7 giữ luật cũ (tối đa 8 hẹn trước, gộp trong 60 phút).
- Giữ giờ yên tĩnh 22:00–08:00.
- Thông báo mới: "Kem sắp lớn rồi!", "Mai Kem thành Adult, đang nghiêng về Lửa".

---

## 9. Rủi ro

| Rủi ro | Cách đỡ |
|---|---|
| **Hết nội dung sau D7** (1 loài, ít model) | Sao Ultimate ★1–★5, rank, sưu tập; tung loài mới theo plan. Đo D14 / D30 sau ra mắt rồi chỉnh |
| 1 người = 1 thú: muốn có loài mới phải đợi bé chết | **Cần Dat quyết sau**: có mở cách có trứng thứ 2 (vd sau Ultimate ★5 bé đẻ trứng, nuôi tiếp đời sau) hay không. Đề xuất này không đổi luật đó |
| Lái hệ chỉ còn 2–3 ngày, người chơi không hiểu | Đồng hồ nghiêng hệ từ Teen, thông báo trước Adult 1 ngày |
| Chết vĩnh viễn sau khi đã lên Ultimate nhanh làm người chơi bỏ hẳn | Lưới đỡ mục 7; bia mộ giữ ảnh, kỷ niệm, sao Ultimate |
| Cày điểm lớn | Trần 150 / ngày + tuổi tối thiểu theo giờ máy chủ (chỉnh đồng hồ máy không có tác dụng) |
| File lưu cũ: bé đã nhiều ngày tuổi | Lúc mở game cấp điểm lớn = theo tuổi (vd 130 / ngày), giữ giai đoạn hiện tại, không tụt |
| Cân bằng săn quái theo giai đoạn | Vùng săn vẫn bám giai đoạn; bé lớn nhanh thì đi vùng sau sớm hơn, không phải chỉnh quái |
| Số điểm lớn mới là ước lượng tay | Viết `Tools/PacingSim` mô phỏng 3 kiểu chơi trước khi chốt |

---

## 10. Sẽ sửa gì (sau khi Dat duyệt)

| Chỗ | Thay đổi |
|---|---|
| `EvolutionConfig` (`Core/Config/GameConfig.cs`) | `ChildAtDays` 3 → 0, `TeenAtDays` 7 → 0,75, `AdultAtDays` 14 → 2,5, `UltimateAtDays` 30 → 6,5 (thành tuổi tối thiểu); thêm `GrowthXpToStage` {40, 160, 380, 900}, `GrowthXpDailyCap` 150, `PassiveXpPerHour` 1 (trần 20); `UltimateMinCareScore` 80 → 75, thêm `UltimateCareWindowHours` 72, `UltimateHealthyDays` 7 → 3; thêm `UltimateStarXp` 600, `UltimateMaxStars` 5 |
| `EvolutionRules` (`Pet/Evolution/Evolution.cs`) | `StageByAge` → `StageBy(age, xp)`; `CanUltimate` theo số mới; trạng thái "chờ lễ tiến hóa" |
| `PetGrowth` + file lưu | Thêm `GrowthXp`, `XpToday`, `XpDay`, `UltimateStars`, `EvolutionPending`; tăng phiên bản file, cấp điểm theo tuổi cho file cũ |
| `GrowthXpService` (mới) | Nghe sự kiện có sẵn, cộng điểm theo bảng mục 3 |
| `TutorialService` | 15 → 6 bước + nở trứng ở đầu; các bước còn lại thành mẹo theo ngữ cảnh |
| Vườn / UI | Vòng điểm lớn trên chip tên, thẻ "Con đường lớn lên", đồng hồ nghiêng hệ, kén ánh sáng + lễ tiến hóa |
| `DailyConfig` | Chuỗi quà lùi 1 bậc thay vì về 0; ngày 7 = 150 Coin + phụ kiện |
| `NotificationConfig` | Tối đa 2 / ngày trong D0–D7; thông báo "sắp lớn"; hỏi quyền sau lễ Child |
| `NeedsConfig` / `HealthConfig` | Hao chậm 25% trong 72 giờ đầu; thuốc tặng lần ốm đầu; trứng có ngay khi quay lại |
| `EconomyConfig` | Thưởng mỗi lần lớn (30 / 60 / 100 / 200 Coin + quà) |
| Mở PvP | Từ Adult |
| `SceneFlowCare` (dòng điều kiện Ultimate), `DebugOverlay` | Đổi chữ + hiện điểm lớn |
| Test | Sửa test tiến hóa / tuổi; thêm test điểm lớn, trần ngày, file cũ; `Tools/PacingSim` |
| `Docs/GDD.md` G7, G16, G44 | Ghi số mới |
