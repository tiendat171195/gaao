# PawAI — GDD ngắn

Thiết kế gốc do bạn chốt + các con số / giả định tôi điền thêm (G1–G25). Mọi số nằm trong config, chỉnh được.

## 1. Lõi

- **1 người = 1 thú, chết vĩnh viễn.** Bỏ bê 3 ngày thì bệnh, 7 ngày không chữa thì chết. Khi thú chết có Khu tưởng niệm; 24 giờ sau nhận trứng mới, trứng thừa hưởng 1 trait của thú cũ.
- **Vườn (màn dọc):** 1 vườn cố định nhưng rộng, không có nút, không có thanh chỉ số.
  - Trạng thái hiện bằng hình ảnh.
  - Bố trí: chòi ăn bên trái, hồ tắm bên phải, sân tập phía sau, ổ ngủ ở giữa, tưởng niệm ở góc.
  - Điều khiển: chạm đất thì thú chạy tới; kéo thú để dắt; xoa qua lại trên người thú = vuốt ve (G18); chạm thú thì thú phản ứng; kéo đồ ăn thả cho thú để cho ăn; kéo thú ra hồ để tắm.
  - Đồ chơi để chơi với bé (G19); đồ trang trí + phụ kiện có tác dụng, bé dùng được (G20).
  - Camera vườn: 2 ngón chụm / xoay / kéo dọc = zoom / xoay / đổi góc (G22).
  - Ngày / đêm theo giờ máy (G23): đêm có đom đóm, sao trên hồ, đèn tự sáng, dế kêu; bé buồn ngủ sớm hơn.
  - Vườn rau 3 luống cạnh chòi ăn (G24): gieo, tưới, hái, cho bé ăn quả (mỗi loại quả 1 tác dụng).
- **Thám hiểm = Săn quái rừng** (G15, G75): vẽ một đường xuyên qua đàn để bé lao theo chém, vẽ 5 hình để ra 5 đòn, chạm để chạy; khác hẳn trận 1-1 PvP. Quái rơi hạt giống, có sổ tay quái rừng (G25).
- **Thú:** 1 base mesh + DNA, sinh lúc chạy bằng blendshape + material (+ shader lông ở Gen 2). Style ngầu + cute, không cartoon phẳng.
- **Tiến hóa:** Baby (ngày 0) → Child (3) → Teen (7) → Adult (14) → Ultimate (30, nếu đủ điều kiện).
  - Đầu vào: CareScore 7 ngày + TrainingVector (Sức mạnh / Tốc độ / Chăm sóc / Bóng tối) + seed và tính cách ẩn (10–20%).
  - MVP: 5 dạng Adult — Lửa, Nước, Ánh Sáng, Thép, Bóng Tối.
- **Chỉ số:** HP, ATK, DEF, SPD, Crit. Lực chiến = tổng có trọng số. SPD quyết định ai đánh trước.
- **Chiến đấu:** chỉ vuốt, real-time, không nút.
  - Vuốt ngang = đánh nhanh; vuốt lên = đánh mạnh / hất tung; vuốt xuống = đỡ / phản đòn; vuốt V = chiêu riêng; vuốt Z = Tuyệt chiêu (Ultimate, cần đầy Nộ).
  - Hồi chiêu 0,6 giây, vuốt sớm thì được giữ lại và ra đòn ngay khi rảnh; vuốt sai bị hở 0,5 giây; trúng liên tiếp thành combo (Phase 7.1, G9d).
  - Mode Huấn luyện có bóng mờ gesture, slow-mo, cho vuốt lại, vuốt đúng 10 lần thì thuộc chiêu.
  - PvP 90 giây, màn hình chỉ có 2 thú + vạch HP mờ.
- **Ranking:** ghép đối thủ theo Elo ±100 và Lực chiến ±10%. Bậc Bronze → Silver → Gold → Diamond → Master. Mùa giải 30 ngày.
- **Kinh tế:** Coin; không bán gói Coin (từ 26/12 có Ngọc Mắt Mèo mua bằng tiền thật, G90). Quảng cáo tự nguyện, tối đa 5 lần/ngày (`IAdService` + `MockAdService`).

## 2. Số liệu & giả định (G1–G119)

- **G1 · Nhu cầu ẩn:** No bụng, Sạch, Năng lượng, Vui (0–100). Đang cài đặt ở `NeedsConfig`: no −4/h, sạch −3/h, năng lượng −4/h khi thức và +15/h khi ngủ, vui −3.5/h, lúc nở = 80.
- **G1b · Biểu cảm (Phase 1.3, `ExpressionConfig`):**
  - Đói khi no < 35: cứ khoảng 9 giây (±30%) nhìn chòi ăn 2,2 giây, kêu ở giây 0,8.
  - Bẩn khi sạch < 40: 2 ruồi, sạch < 15 thì 4 ruồi. Lông lấm lem từ 30% đến 100%.
  - Buồn ngủ khi năng lượng < 30: mắt mở 72% → 42%, ngáp khoảng 11 giây một lần.
  - Đang ngủ: mắt nhắm hẳn.
- **G2 · Bỏ bê:** đồng hồ bỏ bê chỉ reset khi **chăm đủ**, tức cả 4 nhu cầu ≥ 60 cùng lúc.
- **G3 · Bệnh:**
  - Khỏe: 0–24h.
  - Mệt: 24–72h, −30% chỉ số.
  - Ốm: 72–120h, −40%, cấm Rank và tập luyện, chỉ chăm nhẹ.
  - Nguy kịch: 120–168h, −60%.
  - Chết: 168h.
- **G4 · Chữa** (đã cài ở Phase 2.1, `HealthRules` + `HealthConfig`):
  - Mệt: chăm đủ là hết.
  - Ốm / Nguy kịch: dùng thuốc (60 / 150 Coin), hoặc chăm kỹ (cháo + chăn + lau người, ít nhất 1 lượt mỗi 12h). Cả 2 cách khỏi sau 24h / 48h.
  - Đang hồi phục mà quá 24h không chăm thì tái phát. Thú ốm không chịu xuống hồ tắm.
- **G4b · Cách cài cụ thể (Phase 2.1):**
  - 1 lượt chăm kỹ = cháo (cho ăn lúc ốm) + chăn (nằm nghỉ lúc ốm, ở đâu trong vườn cũng tính, G85) + lau người (chạm vào thú lúc ốm), cả 3 trong vòng 12h.
  - Lượt đầu (hoặc thuốc) bắt đầu hồi phục. Mỗi lượt sau giữ hồi phục thêm 12h. Đã uống thuốc thì chăm thường (cho ăn, lau...) cũng giữ được 12h.
  - Hồi phục chỉ tiến triển trong khoảng còn được giữ. Đang hồi phục thì bệnh không nặng thêm.
  - Ốm mà chưa chữa thì chăm đủ chỉ làm bệnh dừng nặng thêm, không tự khỏi.
  - Khỏi bệnh: đồng hồ bỏ bê về 0.
  - Thú ốm đi chậm (mệt ×0.85, ốm ×0.65, nguy kịch ×0.45), không chạy, mệt chút là nằm nghỉ (trong vườn, G85).
- **G5 · Chết & trứng:** bia mộ ghi tên, tuổi, rank cao nhất, mã DNA. Sau 24h có trứng thừa hưởng 1 gene hình dạng; chạm trứng để chọn 1 trong 4 mẫu mèo (G88), nở và đặt tên.
  - **Bé mất thì chơi lại từ đầu** (Dat, 13/12: "Bé chết thì reset toàn bộ (kể cả rank), reset brain cho bé mới. Chỉ giữ lại coin và thức ăn hoặc vật phẩm đã mua"; `PetService.ResetProgressOnDeath`):
    - Về 0: bản đồ săn quái (sao, mở màn, số trận) + sổ tay quái (lại có Coin mốc), rank (Elo khởi đầu, 0 trận, cả trên máy chủ: `POST /v1/me/rank/reset`, bé mất lúc offline thì báo ở lần nối sau), chuỗi quà ngày (mai bắt đầu lại ngày 1), vườn rau (luống trống, số lần thu hoạch, sổ công thức), đi dạo (sổ hoa, sương mù, mốc). Bộ não, tình thân, kỷ niệm, trí nhớ trận đấu theo từng bé nên bé mới có bộ mới.
    - Giữ: Coin, đồ đã mua (phụ kiện, trang trí, đồ chơi), thức ăn (quả trong giỏ, món đã nấu), hạt giống, bia mộ, trứng thừa hưởng 1 nét. Quà / nhiệm vụ đã nhận hôm nay vẫn tính đã nhận; thuốc tặng lần ốm đầu vẫn chỉ 1 lần / người chơi.
  - Đã cài: trứng chọn ngẫu nhiên 1 trong 8 nhóm trait: dạng mắt, màu mắt, màu lông, họa tiết, tai, sừng, đuôi, tỉ lệ thân. Các gene còn lại ngẫu nhiên. Giữ nguyên `Gen`.
  - Tên tối đa 16 ký tự; để trống thì là "Bé".
- **G6 · Mã DNA:** `PF-XXXX-XXXX-XXXX` = 55 bit gene → 11 ký tự Base32 + 1 ký tự kiểm tra (đã cài: `DnaCodec`). Chỉ chứa gene hình dạng và trường `Gen`; seed + tính cách ẩn không có trong mã.
- **G7 · Tiến hóa:**
  - **Phase 26 (Dat, 12/12/2026): thang đo nhiều yếu tố thay cây luật bên dưới** (`ElementScale`, `EvolutionConfig` mục Phase 26): điểm mỗi hệ = 50% cách tập + 25% tập tính + 25% bé muốn, hệ cao nhất thắng (hòa thì theo điều bé muốn).
    - Cách tập: Sức mạnh → Lửa, Tốc độ → Nước, Chăm sóc → Ánh Sáng (CareScore ≤ 40 không tính, ≥ 70 tính đủ), Bóng tối → Bóng Tối, Thép = hướng yếu nhất trong 3 hướng chủ động × 1,4 (tập đều tay). CareScore < 40 cộng thêm vào Bóng Tối (không ép).
    - Tập tính: nét bẩm sinh từ DNA (hiếu động → Lửa, mê nước → Nước, dậy sớm + thích gần bạn → Ánh Sáng, thích nếp quen → Thép, cú đêm + dè dặt → Bóng Tối) + điểm đã sống (thức đêm → Bóng Tối, thức ban ngày → Ánh Sáng, thích tắm / mê mưa → Nước, được vuốt mà thích → Ánh Sáng, chơi / thắng trận → Lửa, tự làm việc theo hệ), trần 12 / hệ / ngày tuổi; nếp quen đã thành → Thép.
    - Bé muốn (bộ não): gieo từ tính cách + nét bẩm sinh, mỗi ngày trôi 15% về điều bé thích (cảm giác đã học, tính nết, giờ của nếp quen); LLM chọn giấc mơ khi ngẫm lại ngày (+6%). Bé muốn hệ nào thì hay tự làm việc đó: rình đêm, phơi nắng, cào cọc ở sân tập, đi một vòng canh vườn, ra hồ.
    - Không giải thích vì sao: người chơi chỉ thấy tập tính + nhật ký ("Đêm qua mình mơ thấy màn đêm tĩnh lặng"); lên Child không nhắc hệ, lên Adult báo tên dạng + đặc điểm hệ.
  - Luật cũ (trước Phase 26):
  - Lửa: Sức mạnh trội.
  - Nước: Tốc độ trội.
  - Ánh Sáng: Chăm sóc trội và CareScore ≥ 70.
  - Bóng Tối: Bóng tối trội, hoặc CareScore < 40.
  - Thép: tập cân bằng.
  - Cộng nhiễu 10–20%. Từ Teen, DNA trượt dần về dạng đang nghiêng. Ultimate cần CareScore ≥ 80 + thuộc đủ 4 chiêu (hoặc 4 trò, Phase 12 — G28) + 7 ngày không bệnh.
  - Đã cài ở Phase 2.2 (`EvolutionRules`, `EvolutionConfig`):
    - CareScore = trung bình (4 nhu cầu / 4) từng giờ của 168 giờ gần nhất; giờ đang ốm ×0.5.
    - Nguồn điểm: Chăm sóc (cho ăn 2, tắm 3, vuốt ve 0.5, lau 1, ngủ đủ giấc 1, ở đâu cũng vậy); Sức mạnh (sân tập 6 / buổi); Tốc độ (0.08 / mét dắt chạy); Bóng tối (0.4 / giờ bị bỏ bê, +1 / giờ đang ốm). Mỗi hướng chủ động tối đa 30 / ngày tuổi.
    - Nhiễu: seed ×(1 ± 0.1) mỗi hướng; tính cách hợp hướng +15% (Fiery → Sức mạnh, Playful → Tốc độ, Calm → Chăm sóc, Moody → Bóng tối, các tính cách khác chia đôi).
    - Cân bằng = hướng cao nhất ≤ 32% tổng. Chăm sóc trội mà CareScore < 70 thì theo hướng mạnh thứ 2.
    - DNA trượt (từ Teen, mỗi ngày): màu lông +3 nấc về màu của dạng, độ đậm / sáng / bụng / chân ±1, luân phiên 1 trong 3 gene tỉ lệ ±1. Không đổi kiểu tai / đuôi / sừng.
  - **Phase 23 (G48):** giai đoạn không còn tính theo ngày tuổi mà theo **giờ lớn** (Child 24 · Teen 72 · Adult 168 · Ultimate 360 giờ lớn). Điều kiện Ultimate ở trên giữ nguyên.
- **G8 · Chỉ số:**
  - Baby: HP 100 / ATK 10 / DEF 10 / SPD 10 / Crit 5%.
  - Hệ số theo giai đoạn: ×1 / 1.5 / 2.2 / 3.2 / 4.2.
  - Theo dạng: Lửa +25% ATK, Nước +25% SPD, Ánh Sáng +25% HP, Thép +25% DEF, Bóng Tối +10 điểm Crit.
  - Lực chiến = 0.25·HP + 2·ATK + 1.5·DEF + 1.5·SPD + 10·Crit%.
- **G9 · Chiến đấu:**
  - Ngang = chiêu hệ 1 · Lên = chiêu hệ 2 · V = chiêu riêng · Z = Tuyệt chiêu (cần đầy Nộ) · Xuống = đỡ (≤ 0.2s trước đòn = phản đòn).
  - Damage = ATK × hệ số chiêu × hệ số vuốt (0.7–1.3) × hệ số combo (1–1,4) × 100/(100+DEF); crit ×1.5.
  - Máu trong trận = HP × 2,65 (chỉ trong trận; Phase 16.4 nâng từ ×2,5 vì đòn có tên làm trận nhanh hơn). Hết 90 giây: bên còn nhiều %HP hơn thắng.
- **G9b · Cách cài cụ thể (Phase 3.1, `BattleConfig` / `SwipeConfig` / `BotConfig`):**
  - **Nhận dạng vuốt** (nới ở Phase 7.1 cho hợp ngón tay thật):
    - Nét dài ≥ 45 px (ở 160 dpi, ~7 mm), trong ≤ 1,5 giây. Ngắn / chậm hơn thì chỉ nhắc, **không phạt**.
    - Thẳng (độ thẳng ≥ 0,78, tức cả cung cong ~130° của ngón cái) thì xét hướng trội: ngang / lên / xuống.
    - Móc nhỏ lúc chạm xuống / nhấc tay (≤ 25% quãng đường) bị bỏ, rồi xét phần chính.
    - V = xuống tới điểm thấp nhất rồi lên: mỗi cạnh ≥ 20% quãng đường, 2 đầu cao hơn đáy ≥ 30% cỡ nét. Đáy tròn hay lệch (kiểu dấu ✓) vẫn được; V nông quá tính là vuốt ngang.
    - Z = ngang → chéo ngược xuống → ngang, vẽ được cả 2 chiều. Thử 3 mức làm gọn nét nên góc bo tròn vẫn nhận.
    - Chỉ nét nguệch ngoạc / vòng tròn mới là "vuốt sai" (bị hở).
    - Hệ số vuốt 0,7–1,3 = 60% tốc độ + 40% độ đúng hình.
  - **4 chiêu (hệ số damage / thời gian vung đòn):**

    | Chiêu | Vuốt | Hệ số | Vung đòn |
    |---|---|---|---|
    | Nhanh | Ngang | ×1 | 0,15 s |
    | Mạnh | Lên | ×1,6 | 0,35 s |
    | Riêng | V | ×2,2 | 0,45 s |
    | Tuyệt chiêu | Z | ×3,2 | 0,7 s, cần đầy Nộ |

  - Chiêu chưa thuộc (Mode Huấn luyện) vẫn dùng được nhưng ×0,8.
  - **Đánh:**
    - Hồi chiêu 0,6 s tính từ lúc ra đòn.
    - **Bộ đệm vuốt:** vuốt lúc còn bận (hồi chiêu / đang vung đòn / đang hở) mà chỉ còn ≤ 0,35 s là rảnh thì nét được giữ lại, rảnh ra là ra đòn ngay. Nét sau thay nét trước. Vuốt sai lúc bận (kể cả lúc hồi chiêu) thì bỏ qua, không phạt.
    - Vuốt sai lúc rảnh thì hở 0,5 s: không đánh, không đỡ được.
    - Đòn Mạnh / Riêng trúng thì cắt đòn đang vung của đối thủ (hất tung). Đòn Nhanh không cắt. **Tuyệt chiêu không bị cắt** (vẫn bị đỡ / phản đòn).
  - **Combo:** đòn trúng cách đòn trúng trước ≤ 1,2 s thì nối combo, mỗi bậc +10% damage, tối đa +40% (từ đòn thứ 5). Bị trúng đòn / bị đỡ / bị phản đòn / để quá giờ thì mất combo. Phản đòn tính là 1 đòn trúng.
  - **Nộ (0–100):** đánh trúng +12, bị trúng / bị phản đòn +8, đỡ được +8, phản đòn +25. Đầy thì vuốt Z ra Tuyệt chiêu, dùng hết Nộ. Vuốt Z lúc chưa đầy: không ra đòn, không phạt, vạch Nộ chớp đỏ.
  - **Đỡ:**
    - Thế đỡ kéo dài 0,45 s, chỉ chịu 20% damage. Đang hồi chiêu đánh vẫn đỡ được, nhưng giữa 2 lần đỡ phải chờ 0,6 s.
    - Đỡ ≤ 0,2 s trước khi đòn trúng thì phản đòn: bên tấn công ăn ATK × 0,8 của bên đỡ và bị hở 1 s.
  - **SPD:** bên chậm hơn phải chờ 0,3 s mới ra được đòn đầu. 2 đòn trúng cùng lúc thì bên nhanh tính trước.
  - **Bot 3 mức (3 hình nộm)** khác nhau ở:
    - Tốc độ phản ứng: 0,45 / 0,3 / 0,16 s.
    - Xác suất đỡ: 15 / 40 / 70%. Mức Khó canh đỡ sát đòn để phản đòn.
    - Nhịp đánh (nghỉ 1–2 / 0,6–1,2 / 0,3–0,7 s), độ đẹp nét vuốt, tỉ lệ vuốt sai, chiêu hay dùng.
    - Đầy Nộ thì xả Tuyệt chiêu với xác suất 0 / 40 / 80% mỗi lần ra đòn (hình nộm Dễ không biết dùng).
  - Mô phỏng chạy theo bước cố định 1/30 s, random có seed, nên cùng đầu vào thì cùng kết quả (dùng lại được cho PvP).
- **G9d · Phase 7.1 — cảm giác đánh (bạn góp ý: "vuốt đúng nhưng thú cứ đứng yên, không ra chiêu ngay nên thấy không đã, gameplay hơi chậm"):**
  - Nguyên nhân tìm được:
    1. **Lỗi màn đấu:** sự kiện của chính nét vừa vuốt (ra đòn / đỡ / vuốt sai) bị xóa trước khi vẽ. Thú không lấy đà, không hiện khiên, không báo vuốt sai; chỉ giật lúc đòn trúng (0,25–0,9 s sau). Đã sửa.
    2. Vuốt trong lúc hồi chiêu bị bỏ qua mà không báo gì → thêm bộ đệm 0,35 s.
    3. Bộ nhận dạng quá khắt khe với nét cong / có móc → nét đúng thành "vuốt sai" + bị hở 1 s → đã nới (G9b).
    4. Nhịp chậm: vung đòn 0,25–0,9 s, hồi chiêu 0,8 s → còn 0,15–0,7 s và 0,6 s.
  - Hình: vuốt xong là thú chuyển động ngay và tới sát đối thủ đúng lúc đòn trúng:
    - Nhanh: phóng thẳng. Mạnh: nhún rồi bật nhảy. Riêng: xoay 1 vòng. Tuyệt chiêu: bay lên tụ lực rồi bổ xuống, chữ "TUYỆT CHIÊU!" + chậm lại 0,3 s.
    - Vệt chém theo màu chiêu, chữ "x3 COMBO", vạch Nộ 2 bên (đầy thì nhấp nháy + vầng cam dưới chân thú), vạch hồi chiêu dưới vạch của mình.
    - Vết ngón tay đổi màu lúc nhấc tay: vàng = nhận chiêu, đỏ = vuốt sai, xám = không tính / đang bận.
  - Trận dài vừa đủ: máu trong trận ×2,5. Đo bot đấu bot (400 trận mỗi cặp, chỉ số ngang nhau):

    | Luật | Thường vs Thường | Dễ vs Khó | Adult Thường vs Khó |
    |---|---|---|---|
    | Cũ | 12,5 s · 17 đòn trúng | 8,5 s | 16,8 s |
    | Mới, máu ×1 | 9,9 s · 14 đòn · 1,9 Tuyệt chiêu | 5,2 s | 12,3 s |
    | **Mới, máu ×2,5 (chọn)** | **24,6 s · 35 đòn · ~5 Tuyệt chiêu** | **11,6 s** | **29,6 s** |

    Trận cũ hết trong 8–17 giây: chưa kịp nối combo, chưa kịp dùng Tuyệt chiêu. Với máu ×2,5, trận ngang sức ~25–30 giây, mỗi bên dùng được 2–3 Tuyệt chiêu, vẫn còn xa mốc 90 giây.
    Đo lại sau mỗi lần chỉnh số: `cd Tools/BattleBalance && dotnet run -c Release`.
  - Luật trận đổi nên tăng `NetProto.Version` lên 2: bản game cũ được báo "hãy cập nhật".
- **G9c · Sân tập (Phase 3.2, `BattleSessionConfig`):**
  - Huấn luyện:
    - Bài học = chiêu chưa thuộc đầu tiên, theo thứ tự ngang → lên → V → Z.
    - Mỗi lần thú thật sự ra chiêu đang học thì +1 (kể cả nét lấy từ bộ đệm); đủ 10 thì thuộc.
    - Vuốt sai không bị hở. Tuyệt chiêu không cần Nộ (để học vuốt Z), thanh Nộ không hiện.
    - Tốc độ trận ×0,75; hình nộm đang vung đòn thì ×0,3 (slow-mo).
    - Hình nộm đánh nhẹ (×0,5), 2 bên nhiều máu (không ai gục), tối đa 10 phút.
  - Đấu Bot: hình nộm Dễ / Thường / Khó = chỉ số thú ×0,7 / ×1 / ×1,25, Bot mức tương ứng, 90 giây.
  - Điểm tập mỗi đòn trúng:

    | Đòn | Điểm |
    |---|---|
    | Ngang | Tốc độ +1 |
    | Lên | Sức mạnh +1,5 |
    | V | Sức mạnh +1, Tốc độ +1 |
    | Z | Sức mạnh +2, Tốc độ +1,5 |
    | Phản đòn | Tốc độ +1,5 |

  - Thắng Dễ / Thường / Khó: Sức mạnh +3 / +5 / +8, Tốc độ +2 / +3 / +5. Vẫn theo giới hạn 30 điểm / hướng / ngày.
  - Tốn sức: Huấn luyện năng lượng −6, no −4; Đấu năng lượng −10, no −6.
  - Ốm / đang ngủ: không vào được.
- **G10 · Rank:** Elo khởi đầu 1000, K = 32. Bronze < 1100 ≤ Silver < 1300 ≤ Gold < 1500 ≤ Diamond < 1700 ≤ Master. Hết mùa reset mềm về 1000 + (Elo − 1000)/2. Tìm 30 giây chưa có trận thì nới khoảng; 60 giây thì gợi ý đấu Bot.
- **G10b · Cách cài cụ thể (logic Phase 4, chạy offline, `RankService` + `Matchmaker` + `LocalNetworkManager`):**
  - Elo làm tròn tới số nguyên. Thắng / thua người ngang cơ: ±16.
  - Bậc cao nhất từng đạt của từng con thú ghi lên bia mộ. Elo là của người chơi, thú mới giữ nguyên Elo.
  - Thắng PvP +30 Coin. Ốm / đang ngủ không đấu được.
  - Mùa 1 bắt đầu 01/01/2026 (UTC), mỗi mùa 30 ngày.
    - Sang mùa được tính khi mở game: vắng nhiều mùa thì reset mềm nhiều lần.
    - Đồng hồ chỉnh lùi không đổi gì.
  - Ghép trận:
    - Lúc đầu Elo ±100 + lực chiến ±10% (so với bên mạnh hơn), tính theo người chờ lâu hơn.
    - Chờ 30 giây: nới ra ±200 / ±20%. Hai số này tôi tự đặt, GDD chỉ ghi "nới khoảng".
    - Chờ 60 giây: gợi ý đấu Bot nhưng vẫn tìm tiếp.
    - Người chờ lâu nhất được ghép trước, với người gần Elo nhất.
  - Mạng giả lập:
    - "Người chơi giả" vào hàng chờ cách nhau 2–9 giây, Elo ±250, lực chiến ±30% quanh mình.
    - Ghép trúng người giả thì máy tự điều khiển đối thủ bằng Bot.
- **G10c · Người chơi ảo cho PvP (bạn chốt: "tạo nhiều bot như người chơi thật" để không thiếu người tìm trận):**
  - 600 người chơi ảo cố định theo số hiệu (từ G114: 1.200, có giờ giấc và bé lớn dần). Mỗi người luôn có cùng biệt danh, cùng thú (DNA + tên), cùng lối đánh, 35% có đeo phụ kiện.
  - Khi ghép trận:
    - Elo của họ đặt quanh Elo của bạn (±180), lực chiến ±20%.
    - Thú cùng giai đoạn tiến hóa với thú bạn. Dạng Adult hợp lối đánh: Hăng → Lửa / Bóng Tối, Thủ → Thép, Kỹ thuật → Nước, Cân bằng → Ánh Sáng.
    - Chỉ số tính đúng công thức G8 rồi chỉnh cho khớp lực chiến.
    - Số chiêu đã thuộc theo giai đoạn: Ultimate thuộc đủ 4.
  - Cách đánh: `BotConfig.Persona(tay nghề, lối đánh)`.
    - Tay nghề = (Elo − 850) / 900, ±0,08 tùy người. 0 ≈ hình nộm Dễ, 0,5 ≈ Thường, 1 ≈ Khó.
    - Hăng: đánh dồn, ít đỡ. Thủ: đánh thưa, hay đỡ, sớm biết canh phản đòn. Kỹ thuật: hay ra chiêu riêng / Ultimate.
  - Mật độ: cứ 1,5–6 giây có 1 người chơi ảo vào hàng chờ, không gặp lại 12 người gần nhất.
    - Đo 30 lần tìm: ngắn nhất 1,8 giây, ở giữa 10,5 giây, lâu nhất 30 giây.
  - Khi có máy chủ riêng: tìm người thật trước, chờ 6 giây chưa có ai mới thả người chơi ảo vào (G10d). Elo / Coin tính như trận thật.
  - Lưu ý phát hành: nhiều game có làm vậy. Nên ghi trong điều khoản / mô tả app rằng khi ít người, trận có thể gặp đối thủ do máy điều khiển.
- **G10d · Máy chủ riêng (bạn chốt: tự host thay Firebase + Photon, Firebase chỉ dùng FCM; `Server/README.md`):**
  - Tài khoản khách:
    - Mở game là có, không cần email / mật khẩu.
    - Máy chủ đặt sẵn biệt danh cùng kiểu với người chơi ảo, đổi ở Cài đặt (2–16 ký tự).
    - Đăng nhập Google / Apple: làm sau.
  - Mã chuyển máy:
    - Dạng `XXXX-XXXX-XXXX`, bỏ chữ dễ nhầm I / O / 0 / 1. Dùng 1 lần, hạn 7 ngày.
    - Máy mới nhập mã thì nhận tài khoản + thú: dữ liệu tải về, đóng game mở lại mới thay.
    - Máy cũ mất quyền dùng tài khoản, lần nối sau tự thành tài khoản mới.
  - Giờ máy chủ:
    - Đồng bộ lúc mở game, lúc quay lại game và mỗi 10 phút.
    - Lệch dưới 1 giây bỏ qua. Mất mạng thì dùng giờ máy + độ lệch lần trước.
  - Sao lưu: tải file game lên mỗi 2 phút nếu có đổi + khi ẩn app. Máy đang giữ tài khoản luôn là bản đúng.
  - Ghép trận:
    - Người thật được ghép với nhau trước, đúng luật G10b.
    - Chờ 6 giây chưa có ai thì người chơi ảo (G10c) bắt đầu tới hàng của người đó. Người chơi ảo đánh ngay trên máy chủ.
    - Máy người chơi không phân biệt được đối thủ ảo: mã người chơi cùng dạng, không có cờ "ảo".
  - Trận PvP:
    - Máy chủ chạy trận (30 bước / giây) và quyết định kết quả.
    - Nét vuốt gửi lên máy chủ. Máy chủ chốt bước nào thì cả 2 máy áp ở đúng bước đó.
    - Cùng seed + cùng chỉ số tới từng bit nên 2 máy ra y hệt máy chủ (test kiểm cả lúc 2 bên SPD bằng nhau).
    - Máy chạy chậm hơn máy chủ 2 bước làm đệm, mạng nghẽn thì chạy dồn cho kịp.
    - Trễ khoảng 0,1–0,2 giây. Đòn Mạnh / Riêng / Tuyệt chiêu vung 0,35–0,7 giây nên vẫn kịp đỡ; đòn Nhanh (0,15 giây) gần như không đỡ kịp: đòn Nhanh để rỉa máu + nối combo.
    - Vuốt xong thú trên máy mình nhún lấy đà ngay, trong lúc chờ máy chủ chốt nét (che cảm giác trễ mạng).
    - Thoát app / mất mạng giữa trận, hoặc rời trận lúc đang hiện thẻ đối thủ = bỏ cuộc = thua (vẫn trừ Elo).
  - Chống gian lận (giai đoạn thử nghiệm):
    - Máy chủ tính Elo + Coin thắng PvP, chặn chỉ số thú vượt trần của giai đoạn, tự tính lực chiến.
    - Coin / đồ / thú: máy tính để chơi được không mạng, máy chủ kiểm lại khi có mạng (**G105**).
  - Không cấu hình máy chủ (file `Resources/PawAIServer.txt` trống): chơi offline như trước (mạng giả lập, Elo tính trên máy).
- **G11 · Kinh tế:** *(18/12/2026 làm lại: thức ăn phải mua, số thu / chi mới ở **G62** + `Docs/ECONOMY.md`; dưới đây là bản gốc)*
  - Thức ăn cơ bản miễn phí, khởi đầu 200 Coin, thắng PvP +30, quảng cáo +20 Coin / +20 năng lượng.
  - Không có HUD: shop = quầy hàng trên map; đấu Bot = 3 hình nộm; PvP = cổng đấu trường; cài đặt = mục Cài đặt trong menu chân mèo (G77; trước 25/12 nằm ở hòm thư).
- **G11b · Cách cài cụ thể (Phase 5.1, `EconomyConfig` + `EconomyService` + `ShopService`):** *(bảng món + giá dưới đây là quầy cũ, 18/12 thay bằng G62)*
  - Ví nằm trong file lưu (bản 3) và là của người chơi: thú mất vẫn còn. File cũ chưa có ví thì được cấp 200 Coin. Ví tối đa 999.999 Coin.
  - Quầy hàng là khu `Shop` (18/12: góc trái phía trước vườn), có lối đá dẫn tới. Mua xong thú dùng ngay, không có túi đồ:

    | Món | Giá | Tác dụng | Không bán khi |
    |---|---|---|---|
    | Thuốc | 60 (Ốm) / 150 (Nguy kịch) | Bắt đầu hồi phục theo G4 | Thú khỏe hoặc chỉ Mệt · đã uống trong đợt hồi phục này |
    | Bánh thưởng | 25 | No +15, vui +25 | Đang ngủ · no ≥ 92 |
    | Nước tăng lực | 30 | Năng lượng +30 | Đang ngủ · năng lượng ≥ 92 |

  - Quảng cáo: +20 Coin, hoặc +20 năng lượng (không mời khi năng lượng ≥ 90).
    - 5 lượt / ngày tính chung 2 loại, reset lúc 0 giờ theo giờ trên máy. Chỉnh đồng hồ lùi không được thêm lượt. Phase 4.1 chuyển sang giờ server.
    - Chỉ xem hết mới có thưởng và mới tính lượt.
    - Bản dev dùng `MockAdService` (3 giây). Phase 5.3 thay bằng SDK thật qua `IAdService`.
  - Thắng hình nộm Dễ / Thường / Khó: +5 / +10 / +15 Coin. Bỏ cuộc và Huấn luyện không có Coin.
  - Số tôi điền thêm: thưởng Coin khi thắng Bot (để có nguồn Coin trước khi có PvP), giá + tác dụng của bánh và nước.
- **G12 · Phụ kiện + trang trí (Phase 5.2, `CosmeticsService`, giá ở `EconomyConfig`):** phần này tôi tự thiết kế vì GDD gốc chưa có, bạn sửa thoải mái.
  - Không đổi chỉ số trận (PvP công bằng). Lúc đầu chỉ để đẹp; từ Phase 8.4 mỗi món giúp việc chăm bé + bé dùng được (G20).
  - Mua 1 lần là có mãi. Đồ là của người chơi: thú mất vẫn còn, thú mới nở vẫn đeo. File lưu bản 4 (`GameSave.Cosmetics`).
  - Phụ kiện gắn vào tâm đầu (`IPetAvatar.HeadAnchor`), cỡ theo bán kính đầu, nên vừa cả Baby lẫn Adult. Gen 2 chỉ cần cài lại `HeadAnchor`.

    | Phụ kiện | Giá |
    |---|---|
    | Nơ | 80 |
    | Mũ len | 120 |
    | Khăn quàng | 100 |
    | Vương miện | 250 |

    - Mỗi lúc đeo 1 món. Mua xong tự đeo; chạm món đã có để đeo / tháo.
  - Trang trí có chỗ cố định trong vườn và là vật cản (NavMesh nướng lại khi mua):

    | Trang trí | Giá | Chỗ |
    |---|---|---|
    | Dây đèn lồng | 150 | Giữa hồ và sân tập |
    | Ghế gỗ | 120 | Trước hồ |
    | Cối xay gió | 300 | Sau chòi ăn |
    | Vòm hoa | 200 | 23/12: đầu lối dạo ven hồ, vườn nào cũng có sẵn (trước: phía trước bên trái) |

  - Mua hết khoảng 1.320 Coin, tức khoảng 2 tuần xem quảng cáo + thắng Bot.
- **G13 · (cài đặt đã tách ra mục riêng, xem G77) Hòm thư = cài đặt:** hòm thư đứng cạnh cổng đấu trường. Chạm vào để bật / tắt âm thanh, xem + copy mã DNA, xem phiên bản game.
  - Có máy chủ riêng: thêm biệt danh, mã chuyển máy (máy cũ), nhập mã chuyển máy (máy mới).
  - Trên điện thoại: thêm bật / tắt thông báo nhắc chăm bé (G14).
- **G14 · Thông báo nhắc chăm thú (thông báo cục bộ, không cần máy chủ; tôi tự đặt số, bạn sửa ở `NotificationConfig`):**
  - Ẩn / tắt app thì hẹn lịch, mở lại app thì xóa hết (đang ở trong game rồi).
  - Cách tính: mô phỏng tới trước 8 ngày bằng đúng luật nhu cầu + sức khỏe + nếp sống lúc vắng của game (bản sao dữ liệu, G107). Bé tự ngủ được nên không báo buồn ngủ; quả chín tính cả việc gieo, tưới bé còn phải làm.
  - Lấy lần đầu mỗi chuyện xảy ra:
    - Đói / buồn ngủ / lấm lem: đúng ngưỡng biểu cảm ở vườn (no < 35, năng lượng < 30 khi thức, sạch < 40).
    - Mệt (bỏ bê 24 giờ), ốm (72 giờ), ốm lại, ốm nặng (120 giờ), "còn 1 ngày để cứu bé" (24 giờ trước lúc mất), trứng nở được.
    - Chuyện đã có sẵn lúc rời game thì không báo lại. Thú đang ngủ thì không báo buồn ngủ.
  - Giờ yên tĩnh 22:00–08:00 (giờ trên máy): dời tới 8:00.
  - Chuyện cách nhau dưới 60 phút thì gộp 1 thông báo, ví dụ "Kem cần bạn! Bé đang đói, buồn ngủ và lấm lem".
  - Không báo trong 15 phút đầu sau khi tắt app. Tối đa 8 thông báo.
  - Hỏi quyền:
    - Chơi 90 giây trong vườn thì hiện thẻ giải thích "Bật thông báo?" (1 lần).
    - Đồng ý mới hiện hộp thoại xin quyền của máy (Android 13+ / iOS).
    - "Để sau" = tắt, bật lại ở Cài đặt. Máy đã chặn thì mở thẳng Cài đặt của máy.
  - Android: kênh "Nhắc chăm thú", icon dấu chân trắng, khởi động lại điện thoại vẫn giữ lịch.
  - Cài đặt lưu file riêng của máy (`settings`), không nằm trong file game, không đồng bộ cloud.
  - Sau này thư thông báo (thưởng mùa giải...) cũng gửi về hòm thư này.
- **G15 · Thám hiểm (Phase 7.2, `AdventureService` + `AdventureConfig`; bạn góp ý "ít chỗ để khám phá giữ người dùng", tôi tự thiết kế):**
  - Lối vào: biển gỗ "THÁM HIỂM" ở góc sau bên trái vườn, lối đá dẫn ra khe hở hàng rào, đường đất đi xa ra ngoài vườn. Chạm biển = bản đồ.
  - Bản đồ 5 vùng × 5 màn, màn 5 là trùm. Từ Phase 9.2 mỗi màn = 1 lần **Săn quái rừng** (G21); trước đó là trận 1-1 với sinh vật hoang. Cảnh theo vùng:

    | Vùng | Quái ngang bé giai đoạn | Cảnh |
    |---|---|---|
    | 1 · Đồi Cỏ Gió | Baby | đồi xanh, bụi cây, hoa |
    | 2 · Rừng Nấm | Child | thân cây tối, nấm đỏ / tím |
    | 3 · Hồ Sương | Teen | mặt hồ, cỏ lau, sương |
    | 4 · Núi Lửa | Adult | núi lửa, vũng dung nham |
    | 5 · Hang Pha Lê | Ultimate | tinh thể xanh / tím, nhũ đá |

  - Quái: chỉ số chuẩn = công thức G8 của giai đoạn vùng × 0,7 / 0,8 / 0,9 / 0,98 / 1,05 (màn 1 → trùm), mỗi loại quái nhân thêm hệ số riêng (G21). Mỗi vùng có bảng màu quái riêng.
  - Ý đồ: độ khó bám theo tiến hóa → **bé lớn lên mới đi xa được**, có lý do quay lại mỗi ngày. Số đo bằng bot: xem G21. Lớn thêm 1 giai đoạn thì vùng cũ dễ hẳn (để gom đủ 3 sao).
  - Sao: thắng = 1 sao; thắng còn ≥ 40% máu = 2 sao; ≥ 70% = 3 sao. Giữ số sao tốt nhất. Tổng 75 sao.
  - Mở khóa: màn sau mở khi màn trước có sao; thắng trùm thì mở vùng sau.
  - Coin (số đầu tiên; đang chạy 4 + số thứ tự màn, `Docs/ECONOMY.md`): thắng lần đầu 10 + 4 × số thứ tự màn (trùm ×2: 52 → 212 Coin); mỗi sao mới sau đó +50%; thắng lại không thêm sao +20%. Cả bản đồ 3 sao ≈ 3.500 Coin (giá đồ ở quầy 80–300).
  - Mỗi trận tốn năng lượng + no như đấu Bot (10 / 6). Năng lượng dưới 15 thì không đi được ("bé mệt rồi"). Thú ốm / đang ngủ không đi được.
  - Bản đồ (thẻ trong vườn): tổng sao, nút "Đánh tiếp" màn kế, sao từng vùng; trong vùng: sao + độ khó so với bé (Dễ / Vừa / Khó / Rất khó, so lực chiến); màn: thưởng + các loại quái sẽ gặp + số đợt + cách đánh.
  - Hết trận: thẻ kết quả có sao + Coin + "Mở màn / vùng mới", nút **Đánh lại** và **Đánh tiếp** (màn sau) bên cạnh Về vườn.
  - Lưu ở file game (`GameSave.Adventure`, bản lưu 6). Bé mất thì bản đồ + sổ tay quái về lại từ đầu (Dat, 13/12), xem **Bé mất thì chơi lại từ đầu** ở G5.
  - Mẹo hướng dẫn: chơi 6,5 phút (sau mẹo sân tập) thì chỉ đường tới biển Thám hiểm.
- **G16 · Việc mỗi ngày (Phase 7.3, `DailyService` + `DailyConfig`; tôi tự thiết kế để có lý do quay lại mỗi ngày):**
  - "Ngày" theo giờ trên máy (như lượt quảng cáo). Lưu ở `GameSave.Daily` (bản lưu 7). Bé mất thì chuỗi ngày bắt đầu lại từ ngày 1 (quà / nhiệm vụ đã nhận hôm nay vẫn tính đã nhận).
  - **Quà mở game theo chuỗi ngày** (nhận ở hòm thư): ngày 1–7 = 20 / 25 / 30 / 35 / 40 / 50 / 80 Coin. Sang ngày 8 quay lại ngày 1. Bỏ 1 ngày không mở game thì chuỗi về ngày 1. Mở game mà còn quà chưa nhận thì có dòng nhắc.
  - **3 nhiệm vụ mỗi ngày** (nhận Coin ở hòm thư), cố định theo ngày + người chơi (mở lại game không đổi được):
    - 1 việc chăm: cho ăn 3 lần / tắm 1 lần / vuốt ve 5 lần (2 lần vuốt cách nhau ≥ 4 giây) / tập ở sân tập 1 lần (10–15 Coin);
    - 1 việc đấu: thắng 2 trận Thám hiểm / kiếm 1 sao mới (không ra khi đã đủ 75 sao) / thắng 2 trận bất kỳ / đấu 1 trận PvP (20–25 Coin);
    - 60% là đào 2 kho báu, còn lại là 1 việc chăm khác (15 Coin).
    - Xong cả 3: thêm 40 Coin. Đếm qua sự kiện của game (`CareDone`, `AdventureWon`, `BattleEnded`), không phải sửa từng chỗ.
    - Xong 1 nhiệm vụ: hiện dòng báo ở vườn; xong trong trận thì báo lúc về vườn.
  - **Kho báu trong vườn:** mỗi ngày 2 ụ đất có dấu X lấp lánh, chọn từ 12 chỗ cỏ trống cố định (`GardenLayout.DigSpots`). Chạm ụ đất = bé chạy tới, tới nơi tự đào (bé phải đứng cách ≤ 1,6 m, đang thức).
    - Đào được: 70% là 10–25 Coin; 15% bánh thưởng (+15 no, +15 vui) + 5 Coin; 15% nước tăng lực (+15 năng lượng) + 5 Coin.
    - Phần thưởng cố định theo ngày + điểm + người chơi: mở lại game không đổi được.
  - **Cờ đỏ hòm thư** dựng lên + dấu "!" nhấp nhô khi có quà / thưởng chờ nhận; nhận hết thì hạ cờ.
  - Cộng lại 1 ngày chơi đủ ≈ 20–80 (quà) + 45–55 (nhiệm vụ) + 40 (thưởng thêm) + 20–50 (kho báu) ≈ 125–225 Coin, đủ mua 1 món ở quầy sau 1–2 ngày.
  - Mẹo hướng dẫn: kho báu (sau 100 giây chơi), hòm thư có nhiệm vụ (sau 220 giây).
- **G17 · Âm thanh (Phase 8.1; bạn góp ý "chưa nghe âm thanh, lâu lâu mới nghe 1 lần"):** đã làm lại từ đầu ở **G73**. Phần còn giữ: gió + lá lặp liên tục, chim hót ngẫu nhiên, tiếng hồ to dần khi bé tới gần, đổi màn thì nhạc hòa dần sang bài kia, hòm thư bật / tắt **âm thanh** và **nhạc nền** riêng.
- **G18 · Vuốt ve + chạm vào bé (Phase 8.2; bạn góp ý "vuốt giống di chuyển hơn, bấm vào pet không giống đang chăm sóc"; `StrokeTracker`):**
  - Kéo bắt đầu trên người bé được phân loại theo bán kính bé trên màn hình (r):
    - xoa qua lại (đổi hướng ≥ 1 lần, đi ≥ 0,5 r) hoặc xoa vòng (≥ 1,6 r) = **vuốt ve**;
    - kéo ra khỏi người bé (1,15 r) khi chưa rõ ý = **dắt đi**; đang vuốt mà kéo xa quá 2,4 r = chuyển sang dắt.
  - Mỗi 0,8 r đường xoa = 1 lượt: +1,5 vui (2 lượt cách nhau ≥ 0,6 giây) + nửa điểm Chăm sóc của 1 lần chạm.
  - Được vuốt: bé đứng yên lim dim, nghiêng đầu dụi theo tay, vẫy đuôi nhanh, tai thả lỏng, tim bay đều, gừ gừ. Đang ngủ vẫn vuốt được (không đánh thức).
  - Chạm 1 lần: bé quay lại nhìn, nhảy mừng, mắt híp, tim + kêu vui. Chạm 3 lần liền = cù: cười khúc khích, lắc mình. Bé ốm: chạm = lau người.
- **G19 · Đồ chơi + trò chơi trong vườn (Phase 8.3, `PlayService` + `PlayConfig`; bạn góp ý "làm vài trò chơi với pet, ví dụ ném banh"):**
  - Mua ở quầy ▸ **Đồ chơi cho bé...**, mua 1 lần là có mãi (`CosmeticsData.Toys`, thú mất vẫn còn):

    | Đồ chơi | Giá | Chỗ | Chơi thế nào |
    |---|---|---|---|
    | Bóng cao su | 60 | gần ổ ngủ, bên phải | Vuốt quả bóng để ném (hướng + lực theo ngón tay, vật lý thật: nảy, lăn, đụng rào bật lại). Bé chạy nhặt, ngậm mang về chỗ bạn ném. Chạm bóng = đá nhẹ ra xa, bé cũng chạy nhặt |
    | Cần lông vũ | 90 | gần ổ ngủ, bên trái | Giữ cần rồi kéo đi khắp vườn: chùm lông bay theo ngón tay, bé đuổi theo vồ |
    | Máy thổi bong bóng | 140 | giữa ổ ngủ và sân tập | Chạm máy = thổi 8 bong bóng (chờ 4 giây). Bong bóng vọt lên rồi chìm dần, bé nhảy đớp quả thấp (≤ 1,7 m). Bạn chạm bong bóng cũng vỡ |

  - Mỗi lượt chơi (bé phải thức, khỏe, năng lượng ≥ 10):

    | Trò | Vui | Điểm Tốc độ | Năng lượng | No | 2 lượt cách nhau |
    |---|---|---|---|---|---|
    | Nhặt bóng mang về (ném dưới 2 m không tính) | +6 | +1,5 | −1,5 | −0,6 | 1 giây |
    | Vồ lông vũ | +4 | +1 | −1 | −0,4 | 1,2 giây |
    | Đớp bong bóng | +2,5 | +0,5 | −0,5 | −0,2 | 0,5 giây |
    | Bé tự đẩy bóng chơi | +3 | +0,3 | −0,5 | −0,2 | 8 giây |
    | Đuổi bướm ở vòm hoa (G20) | +4 | +0,6 | −0,8 | −0,3 | 5 giây |

  - Bé tự chơi: có bóng mà bé rảnh + chán (vui < 75, năng lượng > 25) thì mỗi lần tự quyết có 20% tới hất bóng 3 lần.
  - Nhiệm vụ ngày mới (chỉ ra khi đã có đồ chơi): "Chơi với bé 3 lần" (15 Coin).
- **G20 · Đồ mua có tác dụng (Phase 8.4, `CarePerks` + `PerksConfig`; bạn góp ý "mua trang trí không có ý nghĩa, ít ra thú phải tương tác được"):**
  - Không đổi chỉ số trận (PvP công bằng), chỉ giúp việc chăm bé. Tác dụng tính cả lúc tắt app (tính bù khi mở lại) và lúc hẹn thông báo, nên giờ báo vẫn khớp.

    | Đồ trang trí | Tác dụng | Bé dùng thế nào |
    |---|---|---|
    | Ghế gỗ | Năng lượng (lúc thức) hao chậm 15% | Bé năng lượng < 65 thì có lúc (35% mỗi lần tự quyết) ra ghế, nhảy lên ngồi nghỉ 9 giây: +4 năng lượng, +2 vui (10 phút tối đa 1 lần). Chạm ghế, hoặc dắt bé thả lên ghế = bé ra ngồi. Vuốt ve bé trên ghế được |
    | Dây đèn lồng | Ngủ hồi năng lượng nhanh hơn 25% | 18:00–6:00 (giờ trên máy) đèn sáng ấm. Chạm = từng lồng lóe sáng + chuông, bé ngước nhìn, nhảy lên |
    | Cối xay gió | Mỗi ngày 1 túi bánh: +20 no, +10 vui | Túi bánh + sao lấp lánh ở chân cối. Chạm cối = bé chạy tới ăn. Bé no > 90 thì để dành. Vào vườn còn bánh thì có dòng nhắc |
    | Vòm hoa | Vui hao chậm 15% | 3 con bướm bay quanh vòm. 30–60 giây 1 lần (bé rảnh, cách vòm < 16 m) 1 con bay tới rủ bé đuổi: vồ trúng 2 lần = 1 lượt chơi. Chạm vòm = gọi bướm ngay. 23/12: vòm đứng sẵn trong mọi vườn nên ai cũng có bướm rủ chơi; "vui hao chậm" vẫn chỉ cho vườn đã sở hữu vòm |

    | Phụ kiện (chỉ món đang đeo) | Tác dụng |
    |---|---|
    | Nơ | Vui hao chậm 10% |
    | Mũ len | Năng lượng hao chậm 10% |
    | Khăn quàng | No hao chậm 10% |
    | Vương miện | Cả 4 nhu cầu hao chậm 5% |

  - Nhiều món cộng dồn, mỗi nhu cầu cắt tối đa 40%. Ví dụ ghế + mũ len: năng lượng hao 4 → 3/giờ.
  - Quầy hàng ghi tác dụng từng món. Vừa mua có dòng chỉ cách dùng. Bảng DEV có dòng "Đồ đã mua: hao chậm ...".
  - Túi bánh lưu ngày đã ăn ở `GameSave.Daily.WindmillDay` (trường mới có mặc định, file cũ vẫn đọc được).
- **G21 · (cách chơi đã bỏ, xem G75) Săn quái — Thám hiểm kiểu mới (Phase 9.2–9.3, `HuntSimulation` + `HuntSession` + `HuntConfig` + `MonsterBook`; bạn góp ý "thám hiểm nên đánh kiểu khác PvP, không đánh với pet, có thể là quái rừng"):**
  - Khác hẳn trận 1-1: màn ngang, bé đứng giữa 1 dải đường của vùng, **quái rừng** (không phải thú) kéo tới từ 2 bên theo từng đợt.
  - Điều khiển (nhận ngay khi ngón tay vuốt đủ dài, không đợi nhấc tay):

    | Thao tác | Bé làm gì |
    |---|---|
    | Chạm | Lao tới đánh con được chạm (chạm chỗ trống = con gần nhất). Trúng liên tục (cách nhau ≤ 1,6 giây) thành combo +6% mỗi bậc, tối đa 8 bậc. 2 đòn cách nhau 0,32 giây (SPD cao hơn quái thì nhanh hơn chút) |
    | Vuốt lên | Đập đất: trúng mọi quái trong 2,4 m (×1,4), đẩy lùi + choáng 0,7 giây. Hồi 5 giây |
    | Vuốt xuống | Đỡ 0,45 giây: chỉ mất 25% máu. Đỡ trong 0,22 giây trước khi trúng = **phản đòn**: không mất máu, quái choáng 1 giây + bị đánh lại, +20 Nộ |
    | Vuốt ngang | Lướt 3,2 m trong 0,22 giây: không bị trúng đòn lúc lướt, lướt xuyên quái thì gây sát thương. Hồi 1,1 giây |
    | Nút TUYỆT CHIÊU (khi đầy Nộ) | Trúng mọi quái ×3 + choáng 1,5 giây. Nộ lên khi đánh trúng (+5), hạ quái (+6), bị đánh (+10), phản đòn (+20) |

  - Quái thường:

    | Quái | Cách đánh |
    |---|---|
    | Chất Nhờn | Nhảy tới cắn |
    | Dơi Rừng | Bay nhanh, ít máu, bổ nhào cắn |
    | Nấm Độc | Đứng xa phun bào tử (bé áp sát thì cắn): phải lao tới đánh |
    | Heo Rừng | Cào đất rồi lao húc rất đau. Lướt xuyên qua lúc heo tới sát hoặc đỡ đúng lúc. Húc hụt thì choáng 1,1 giây |
    | Đá Rêu | Lì đòn, giơ 2 tay đập đất trúng cả vùng quanh nó |

  - Mọi đòn đều báo trước: quái lấy đà thì hiện dấu ! đỏ; đập đất có vòng đỏ trên đất (vùng trúng); heo có vạch đỏ chỉ hướng lao. Đánh quái nhỏ lúc nó mới lấy đà (nửa đầu) thì cắt được đòn; sát lúc ra đòn thì phải đỡ / lướt.
  - Trùm (màn 5 mỗi vùng), còn nửa máu thì **nổi giận**: lấy đà nhanh hơn 20%, nghỉ ít hơn 25%, đi nhanh hơn 20%:

    | Vùng | Trùm | Đặc biệt |
    |---|---|---|
    | 1 | Vua Chất Nhờn | Đập đất rộng, 10 giây gọi 2 chất nhờn |
    | 2 | Chúa Nấm | Bắn loạt 3 bào tử, áp sát thì đập đất, gọi thêm nấm |
    | 3 | Người Đá Sương | Đập đất rất rộng, đứng xa thì phóng sóng đất |
    | 4 | Heo Lửa Đầu Đàn | Lao húc liên tục, áp sát thì đập đất, gọi heo |
    | 5 | Người Đá Pha Lê | Đập đất + bắn mảnh pha lê, gọi dơi |

  - Mỗi màn: màn 1–4 có 3 đợt (3–7 con, đông dần, từ đợt 2 có quái cả 2 bên); màn 5 có 1 đợt 4 quái + đợt trùm (kèm 2 quái). Cùng màn thì cùng đợt quái. Quái gọi thêm cũng phải hạ hết mới qua.
  - Chỉ số: quái = chỉ số chuẩn của màn (G15) × hệ số từng loại. Máu bé khi săn = HP × 1,4. Sát thương = sức đòn × ATK² / (ATK + DEF): bé lớn hơn 1 giai đoạn thì dễ hẳn.
  - Thưởng: sao + Coin như G15. Điểm tập: mỗi quái hạ được +0,4 Sức mạnh (tối đa 6 mỗi lần), mỗi lần phản đòn / lướt né +0,5 Tốc độ (tối đa 4). Mỗi lần săn tốn 10 năng lượng + 6 no.
  - Đo bằng bot (`Tools/HuntBalance`, 30 lần mỗi màn, tay nghề 0,3 / 0,5 / 0,8), bé đúng giai đoạn của vùng:
    - màn 1–3: thắng 100%, còn 70–98% máu;
    - màn 4: thắng 93–100%, còn 30–86% máu;
    - trùm: thắng 60–90% (vụng) / 86–100% (khá), còn 25–60% máu.
    - Bé nhỏ hơn 1 giai đoạn: thắng trùm 0–15%. Bé lớn hơn 1 giai đoạn: gần như chắc thắng, còn ≥ 65% máu (để gom 3 sao).
  - Thẻ kết quả: sao + Coin + mở màn / vùng + điểm tập + số quái đã hạ. Các nút: **Về vườn** / **Đánh lại** / **Đánh tiếp** (khi thắng + màn sau đã mở + bé đủ sức; bé mệt thì thẻ ghi lý do).
- **G21b · (điều khiển, nút chiêu, Vồ, máy chơi đã bỏ ở G75; bãi, quái, chiêu hệ vẫn dùng) Săn quái làm lại (Phase 11.3–11.4, `HuntSimulation` + `HuntSkills` + `HuntBot` + `HuntStick`, hình ở `HuntScene` / `HuntFx`).** Bạn góp ý: "cách đấu quái không hay, làm lại đi". Mục G21 bên trên là kiểu cũ (Phase 9), giữ lại để so.
  - Màn dọc như vườn. Bãi rừng tròn bán kính 6 m nhìn chéo từ trên xuống, quái đi vào từ mép bãi theo đợt (kịch bản đợt, quái, trùm giữ như cũ).
  - Điều khiển:
    - **kéo ngón tay bất kỳ đâu** = cần điều khiển nổi (gốc ở chỗ chạm, kéo xa thì gốc trượt theo), bé chạy 3,4 m/s;
    - **thả tay** = bé đứng yên tự đánh quái gần nhất. Đánh thường LUÔN cận chiến ở mọi tiến hóa (Dat 13/12: mèo không bắn xa khi đánh thường, chỉ chiêu mới được đánh xa): tự lao tới rồi cào;
    - có hệ thì cào mang hiệu ứng + cách áp sát theo hệ: Lửa "Cào Lửa" (đốt, lửa cháy theo bước chân), Nước "Cào Sóng" (làm chậm, tóe sang quái sát bên 20%, lướt nước), Ánh Sáng "Cào Chớp" (thêm 1 nhát, lao vụt từ xa hơn 3,8 m), Thép "Cào Thép" (nặng hơn, chậm hơn, xuyên giáp 40%, 12% làm choáng, húc tóe lửa), Bóng Tối "Cào Bóng" (dễ chí mạng, hút máu 4%, nhập bóng hiện ra sau lưng quái).
  - 3 nút chiêu theo hệ, mở dần theo tiến hóa (cùng tên chiêu PvP ở G26):

    | Hệ | Chiêu hệ (Child → Adult) | Thủ hệ (Teen) | Tuyệt chiêu (Adult → Ultimate, cần đầy Nộ) |
    |---|---|---|---|
    | Lửa | Cầu lửa nổ vùng → Phun lửa hình quạt 5 nhịp | Vòng lửa 3 giây: đốt quái quanh mình, nhận đòn 60% | 4 → 8 thiên thạch rơi vào quái |
    | Nước | Bóng nước nổ vùng, làm chậm → Vòi rồng: vệt dài, đẩy lùi | Màn nước 4 giây: khiên = 25% máu + hồi 8% (khi săn: 18% + 3%, HuntConfig, 12/2026) | Sóng thần quanh mình: đẩy lùi, hồi máu (khi săn: bán kính ~4,2 m, hồi ~7%) |
    | Ánh Sáng | Tia sáng xuyên thẳng → Cột sáng vào 3 con, choáng | Lá chắn sáng 2,5 giây: chặn đạn, dội 60% đòn cận chiến | Phán quyết: cột sáng vào mọi quái, choáng |
    | Thép | 3 đinh thép tỏa, xuyên → Búa thép bổ xuống, choáng | Giáp thép 3,5 giây: nhận 1/5 đòn | Pháo đài thép: cọc thép quanh mình + giáp 5–6 giây |
    | Bóng Tối | Vuốt bóng: lướt chém xuyên đường (không bị trúng) → Phân thân chém 3 con | Ẩn mình 1,6 giây: quái mất dấu, chạy nhanh hơn, đòn kế chí mạng | Hố đen hút quái vào giữa rồi nổ, hút máu |

    Bấm nút chưa mở: báo "mở khi bé lên …". Nộ chỉ tích khi đã có Tuyệt chiêu: đánh trúng, bị trúng, né sát, hạ quái.
  - Quái báo đòn bằng vùng đỏ dưới đất. Vùng đỏ chốt tại chỗ lúc quái lấy đà, đậm dần tới lúc ra đòn; hết lúc lấy đà mà bé còn trong vùng thì trúng:
    - cắn: vòng nhỏ trước mặt quái;
    - đập đất: vòng to quanh thân;
    - bắn: vệt về phía bé, đạn bay dọc vệt, bước ngang là né;
    - lao húc: vệt rộng bằng thân, húc hụt thì heo choáng.
  - Né sát (đòn trượt khi bé cách vùng đỏ ≤ 1,2 m) = điểm Tốc độ + Nộ. Bị trúng đòn thì không bị trúng thêm trong 0,55 giây.
  - Trùm gọi thêm quái, còn nửa máu thì nổi giận như cũ. Máu trùm giảm còn khoảng 2/3, Vua Chất Nhờn (trùm đầu tiên) đập vòng nhỏ hơn + chậm hơn.
  - Cân bằng đo bằng bot đi săn 2 chiều (`Tools/HuntBalance`, 20 lần mỗi màn, tay nghề vụng 0,3 / khá 0,5 / giỏi 0,8):
    - đúng giai đoạn: 3 màn đầu mỗi vùng thắng 100%; màn 4 thắng 95–100% với người chơi khá; trùm thắng 55–95% với người chơi khá (trùm vùng 1 với bé Baby: 10 / 55 / 100%);
    - nhỏ hơn 1 giai đoạn: trùm gần như không qua;
    - lớn hơn 1 giai đoạn: mọi màn thắng gần 100%.
    - Mỗi lần săn khoảng 25–100 giây.
- **G21c · (kịch bản đợt + nút đã thay ở G75; mục tiêu màn, thưởng, đòn theo loài vẫn dùng) Săn quái vui hơn (Phase 24, `HuntSpecies` + `HuntSimulation` + `HuntBot`, hình ở `HuntScene` / `HuntFx` + `HuntFxMoves` / `HuntHud`).** Bạn góp ý: "Phần pve làm gameplay thú vị lên, hiệu ứng skill theo từng loại và hệ luôn". Bản phát hành đầu chỉ có Mèo nhưng mọi đòn đọc từ dữ liệu loài, loài khác tự có đòn riêng.
  - **(Bản đồ và bảng mục tiêu này đã thay ở G96: 10 map × 10 màn, không còn màn hái quả sáng.)** Bản đồ 3 chương × 6 màn (chương 1 bé Baby → Child, chương 2 Teen, chương 3 Adult). Mỗi màn 1 mục tiêu để không lặp lại:

    | Màn | Mục tiêu | Thua khi |
    |---|---|---|
    | 1, 2 | Hạ hết quái | bé hết máu |
    | 3 | Hái quả sáng (quả mọc dần trên bãi, quái vẫn đánh) | bé hết máu |
    | 4 | Hạ quái đầu đàn (to hơn, máu dày, có thế đứng) | bé hết máu |
    | 5 | Giữ tổ chim giữa bãi (quái đỏ đi phá tổ) | tổ vỡ hoặc bé hết máu |
    | 6 | Hạ trùm chương | bé hết máu |

    Save cũ 5 vùng × 5 màn: sao chuyển sang bản đồ mới theo chương, không tăng phiên bản save (`AdventureData.Layout`).
  - **Đòn theo loài:** đòn cận chiến lấy tên + dáng đòn nhanh của loài (Mèo: Cào, 3 vệt móng), nút **Vồ** lấy đòn mạnh của loài (Mèo: Vồ, nhảy đè ghim quái 0,7 giây). Vồ mở từ Baby, tầm 3,6 m, bay qua không bị trúng đòn, quái đang hở ăn ×1,8. Dáng Vồ các loài: cào mạnh (chảy máu), vồ đè (choáng), húc văng cả đám, quét đuôi tròn, giậm đất (choáng nửa giây), bổ móng từ trên (tầm +1 m, dễ chí mạng), đập cánh (đẩy lùi), quấn siết (choáng + độc).
  - **Khắc hệ:** đòn hệ trúng quái sợ hệ ×1,35, quái kháng hệ ×0,7 (cắn / vồ không theo hệ). Chữ bay "Khắc hệ!" / "Kháng".

    | Quái | Sợ | Kháng |
    |---|---|---|
    | Chất Nhờn, Vua Chất Nhờn | Lửa | Nước |
    | Dơi Rừng | Ánh Sáng | Bóng Tối |
    | Nấm Độc, Chúa Nấm, Người Đá Pha Lê | Bóng Tối | Ánh Sáng |
    | Heo Rừng, Đá Rêu, Heo Lửa Đầu Đàn | Nước | Lửa |
    | Người Đá Sương | Thép | Nước |

  - **Chuỗi đòn:** trúng liên tục thì +1% sát thương mỗi nhát (tối đa +25%), bị trúng là mất chuỗi. HUD hiện "xN" từ 3 nhát, 10 nhát có vòng lửa màu hệ dưới chân, 20 nhát màu nộ. Chuỗi dài nhất ≥ 20 thì thêm điểm Sức mạnh khi lớn.
  - **Né đẹp → Phản đòn:** né sát vùng đỏ thì chậm cảnh một nhịp, trong 1,6 giây đòn kế chắc chí mạng ×1,3 ("PHẢN ĐÒN!"), có vầng xanh quanh bé.
  - **Trùm 2 giai đoạn:** còn 66% máu thì gầm (không bị đánh một lúc), gọi quái và mở đòn riêng: Vua Chất Nhờn nhảy đè (bóng đổ to dần), Chúa Nấm / Người Đá Sương mưa đòn (4–6 vòng đỏ rơi). Còn 33% thì nổi giận như cũ. Xong đòn riêng thì trùm đánh tiếp đòn thường ngay theo nhịp của nó (22/12/2026; trước đó nó lấy luôn 5–7,5 giây hồi của đòn riêng nên đứng im chờ). Trùm và quái đầu đàn có **thế đứng** (thanh vàng dưới máu): đầy thì bị phá thế 3 giây, ăn ×1,5. Khắc hệ, phản đòn, vồ làm đầy nhanh hơn.
  - **Hiệu ứng theo loài và hệ** (`HuntFxMoves`, tất cả vẽ bằng 1 lưới GlowFx, không tạo vật thể mỗi đòn): mỗi dáng đòn 1 kiểu vệt (3 vệt móng, chữ X, sóng húc, vệt cung đuôi, đá văng, tia bổ từ trên, lông vũ, vòng xoắn), nhuộm màu hệ của bé (Baby chưa có hệ: trắng kem) + hạt riêng của hệ: Lửa tàn bay lên, Nước giọt rơi, Ánh Sáng sao, Thép tia lửa kim loại, Bóng Tối khói tím. Độc bọt xanh, chảy máu nhỏ giọt đỏ, băng bông tuyết. Vồ có vệt bay + vòng đáp xuống + rung màn hình nhẹ + khựng hình. Dấu vàng xoay dưới quái đang hở khi nút Vồ sẵn sàng, mũi đỏ trên quái đi phá tổ.
  - HUD: 4 nút (Chiêu, Thủ, Tuyệt chiêu, Vồ to nhất cạnh ngón cái, sáng lên khi có quái hở trong tầm), viên mục tiêu góc trên ("Hái quả 3/8", thanh máu tổ), thanh máu + thế đứng trùm. Hướng dẫn săn thêm 4 dòng (Vồ, né sát, 3 nút chiêu, mục tiêu màn).
  - Cân bằng đo bằng bot (`Tools/HuntBalance -- 30 0`, Mèo hệ Lửa, tay nghề vụng / khá / giỏi): màn 1–5 chương 1 thắng gần 100%; trùm chương 1 thắng 46 / 93 / 96%, chương 2 60 / 96 / 96%, chương 3 73 / 90 / 100%. Bé nhỏ hơn 1 giai đoạn: trùm không qua. Hệ Nước gặp Vua Chất Nhờn (kháng Nước) khó hơn: 30 / 60 / 85%.
- **G22 · Camera vườn (Phase 9.1, `CameraOrbit` + `CameraOrbitConfig`; bạn góp ý "cho điều chỉnh camera, zoom, xoay đổi góc"):**
  - 2 ngón chụm / mở = zoom (gần 6,5 m → xa 20 m). Xoay 2 ngón = xoay vườn 360°. 2 ngón cùng kéo lên / xuống = đổi góc nghiêng (30° → 75°).
  - Có ngưỡng chống rung tay: khoảng cách 2 ngón đổi 6%, xoay 10°, kéo 3,5% chiều cao màn hình mới tính. Kéo dọc thì chỉ đổi góc, không zoom / xoay nhầm.
  - Máy tính: lăn chuột = zoom; giữ chuột phải kéo = xoay + nghiêng.
  - Đang dắt bé / cầm đồ ăn / cầm đồ chơi thì ngón thứ 2 không tính. Kéo 1 ngón trên đất vẫn là kéo camera như cũ.
  - Góc đã chỉnh được lưu ở cài đặt của máy. Cài đặt có dòng "Góc camera: đã chỉnh (chạm để về mặc định)".
  - Mẹo hướng dẫn hiện sau 70 giây chơi (sau 3 mẹo mở đầu). Nền cỏ ngoài vườn rộng 240 m để nhìn thấp không lộ mép.
- **G23 · Ngày / đêm theo giờ máy (Phase 10.1, `DayCycle` + `DayCycleConfig`, hình ở `DayNightView`):**
  - Giờ = giờ của game (giờ máy chủ + tua giờ ở bảng DEV) đổi ra giờ trên máy. Bảng mốc ánh sáng, giữa 2 mốc trộn mượt:

    | Giờ | Trời | Có gì |
    |---|---|---|
    | 0:00–4:30 | Đêm trăng: ánh trăng xanh (0,42), nền xanh đậm | Đom đóm, sao trên mặt hồ, dế kêu, cú mèo |
    | 6:00 | Bình minh cam hồng, nắng xiên từ bên trái | Chim hót nhiều nhất |
    | 8:00 | Sáng | |
    | 12:00 | Trưa = đúng ánh sáng vườn trước Phase 10.1 | |
    | 15:30 | Chiều | |
    | 17:45 | Chiều tà vàng cam, bóng đổ dài | |
    | 19:00 | Chạng vạng tím hồng | Đom đóm bắt đầu ra, đèn bật |
    | 20:30 → 24:00 | Đêm | |

  - Nắng / trăng luôn chiếu từ sau lưng camera để mặt bé không bị tối. Đêm bớt rực màu (độ bão hòa 8 → −4).
  - Buổi: sáng sớm 4:30–7:30, ngày 7:30–17:00, chiều tối 17:00–20:00, đêm 20:00–4:30.
  - **Giờ đi ngủ 21:30–6:00:** năng lượng dưới 55 là bé tự tìm chỗ ngủ trong vườn (ban ngày dưới 20; chỗ nào xem G85). Đã ngủ thì ngủ một mạch tới 6:00, không tự dậy khi đủ năng lượng. Bạn đánh thức (chạm 2 lần / kéo bé) thì bé thức thêm 3 phút rồi mới buồn ngủ lại.
  - **Giữ giấc ngủ của bé** (cả ngày lẫn đêm, sửa lỗi bạn báo "cho bé ngủ, tắt game, mở lại thấy bé không ngủ"):
    - Chạm đất / khay đồ ăn / ghế / cối xay gió lúc bé ngủ không gọi bé dậy, chỉ hiện dòng nhắc.
    - Chạm vào bé 1 lần: bé chỉ cựa mình. Chạm thêm trong 3 giây mới dậy. Kéo bé đi thì bé dậy luôn.
    - Trạng thái ngủ được lưu ngay lúc bé ngủ / dậy (app bị tắt đột ngột vẫn giữ).
    - Mở lại game mà bé đã ngủ đủ giấc: bé ngủ thêm 5 giây cho bạn thấy, rồi vươn vai, ngáp, báo "ngủ đủ giấc, dậy rồi". Dòng chào khi quay lại ghi "vẫn đang ngủ say trên bãi cỏ / dưới bóng cây / trên ghế gỗ / trong chòi" theo đúng chỗ bé nằm.
  - Đêm trong vườn:
    - 16 con đom đóm lập lòe quanh hồ / gốc cây / ổ ngủ. Cứ 20–40 giây 1 con bay tới lượn quanh đầu bé ~8 giây; bé rảnh thì nửa số lần ngước nhìn.
    - 14 ngôi sao + bóng trăng lấp lánh trên mặt hồ.
    - Đèn nấm cạnh ổ + đèn lồng nhỏ ở cửa chòi ăn tự sáng (soi khay táo). Dây đèn lồng trang trí sáng từ lúc chạng vạng. Bướm đậu nghỉ trong vòm hoa.
  - Âm thanh: đêm có dế kêu (to 0,16), gió nhỏ đi 45%, chim thưa dần lúc chiều tối và im hẳn ban đêm, đêm khuya 35–80 giây có tiếng cú mèo rất nhỏ.
  - Vào màn đấu / săn quái thì luôn sáng như buổi trưa cho dễ nhìn.
  - Cài đặt ▸ "Ngày đêm theo giờ máy": tắt = vườn luôn sáng như trưa, bé không có giờ đi ngủ. Bảng DEV ép giờ 6h / 12h / 17:45 / 19h / 22h.
  - Mẹo "Trời tối rồi!" hiện 1 lần vào ban đêm.
- **G24 · Vườn rau (Phase 10.2, `FarmService` + `FarmConfig`, hình ở `FarmView`):**
  - 3 luống đất trước chòi ăn (góc trái phía trước). Chạm luống = nhờ bé làm (từ 28/12, xem G98): trống = chọn hạt rồi bé ra gieo; có sâu = bé bắt; đang lớn mà đất khô = bé tưới; chín (có ánh lấp lánh) = bé hái. Luống cách nhau 1,25 m, chạm lấy luống gần điểm chạm nhất (`GardenLayout.FarmRowAt`, 24/12).
  - **Số mới từ 25/12** (Dat: "trồng cây lâu hơn, tùy cây, từ 1 3 5 7 ngày, cây 7 ngày cho tác dụng về chỉ số… cho thấy rõ quá trình lớn lên… phải chăm tưới nước hơn"). Cây lớn theo giờ thật, cả lúc tắt app. Đất ẩm = lớn đúng tốc độ, đất khô = 1/4 tốc độ (`DrySpeed`), nên không cây nào chín sớm hơn số ngày của nó. Mỗi lần tưới ẩm 8 giờ, vơi quá nửa là tưới thêm được; gieo xong bé đi múc nước tưới luôn; mưa thì ẩm tới 8 giờ sau khi tạnh. Bí ngô: tưới 3 lần mỗi ngày ~7–8 ngày, 1 lần mỗi ngày ~14 ngày. Khô thì lá rũ dần trong 6 giờ + giọt nước lơ lửng trên luống, không chết. Giờ máy lùi thì cây đứng yên, không tụt.
  - **7 dáng** (`CropStages`, mốc 0 / 8 / 22 / 40 / 58 / 78 / 100%): hạt, mầm, cây con, cây lớn, ra hoa, quả non, chín; trong mỗi dáng cây vẫn to dần. Chạm luống đang ẩm = thẻ nhỏ (`GardenUi.ShowCrop`): tên cây, đất còn ẩm bao lâu, tới mấy giờ.
  - Sâu bò tới theo mốc định sẵn của từng vụ (rải từ 20% tới 88% đời cây, tính cả lúc tắt app), chừng mỗi ngày 1 con; có sâu thì lớn chậm một nửa.
  - Luống đang lớn trong file cũ giữ nguyên phần trăm đã lớn, được tưới sẵn 1 lượt (`FarmData.GrowRules` = 2).

    | Cây | Chín sau (tưới đều) | Số lần sâu | Quả mỗi hạt | Gói hạt (đang ẩn) | Bé ăn 1 quả |
    |---|---|---|---|---|---|
    | Dâu tây | 1 ngày | 1 | 4 | 3 hạt · 30 Coin | +15 no, +12 vui |
    | Cà rốt | 3 ngày | 3 | 8 | 3 hạt · 60 Coin | +25 no, +12 năng lượng, +3 vui |
    | Việt quất | 5 ngày | 5 | 10 | 3 hạt · 75 Coin | +12 no, +6 vui, +2 điểm Tốc độ |
    | Bí ngô | 7 ngày | 7 | 3 | 2 hạt · 85 Coin | +40 no, +5 vui, +3 điểm Sức mạnh, **+1% Máu và Công vĩnh viễn** |

  - **Bí ngô tăng chỉ số** (`PetGrowth.Tonic`, `StatsConfig.TonicStep / TonicMax`): mỗi quả +1% Máu và Công ở mọi trận, tối đa 10 quả (+10%) mỗi bé, bé mới tính lại từ đầu. Không dùng điểm Sức mạnh vì điểm tập chỉ đổi hệ và dáng, không vào chỉ số đấu.
  - Mở vườn rau lần đầu được tặng 3 hạt dâu tây, 2 cà rốt, 1 việt quất, 1 bí ngô; vườn cũ hết hạt việt quất / bí ngô được tặng mỗi loại 1.
  - Quả hái vào giỏ (tối đa 30 quả mỗi loại; giỏ đầy thì quả chờ ở luống). **1 chỗ cho ăn (25/12):** giỏ đứng ngay cạnh khay trước nhà gỗ, chạm khay hay giỏ đều mở thẻ "Cho bé ăn" (món trong túi ở trên, quả trong giỏ ở dưới, mọi ô cùng màu, món nên cho chỉ có nhãn nhỏ), chọn gì cũng bày vào khay.
  - Ăn quả = 1 lần cho ăn (nhiệm vụ ngày, điểm Chăm sóc). Bé ốm ăn quả tính là ăn uống cẩn thận (như bát cháo) nhưng không được điểm tập. No (≥ 92) hoặc đang ngủ thì bé không ăn, quả vẫn còn.
  - Hạt mua ở quầy hàng ▸ Hạt giống, hoặc nhặt khi săn quái (G25).
  - Thông báo "Vườn rau có quả chín rồi!" lúc luống chín sớm nhất (loại ít gấp nhất, gộp được với thông báo khác).
  - Mẹo giới thiệu vườn rau sau 125 giây chơi (sau mẹo kho báu).
  - Lưu trong file game (phiên bản 8). File cũ: có vườn rau mới + gói hạt tặng.
- **G25 · Săn quái rơi hạt + sổ tay quái rừng + nhiệm vụ mới (Phase 10.3, `HuntLoot`, `AdventureService`):**
  - Mỗi quái thường bị hạ có 1,2% rơi 1 hạt, mỗi lần săn tối đa 1 hạt; trùm 25% rơi 1 hạt quý (26/12 giảm, trước là 30%, tối đa 4, trùm luôn 2 hạt; `Docs/ECONOMY.md` mục 3). Thua / bỏ cuộc vẫn giữ hạt đã nhặt. Quay số riêng, không làm đổi diễn biến trận.

    | Vùng | Quái thường rơi | Trùm rơi |
    |---|---|---|
    | Đồi Cỏ Gió | Dâu tây, Cà rốt | 2 hạt Việt quất |
    | Rừng Nấm | Cà rốt, Việt quất | 2 hạt Việt quất |
    | Hồ Sương | Việt quất, Dâu tây | 2 hạt Bí ngô |
    | Núi Lửa | Bí ngô, Cà rốt | 2 hạt Bí ngô |
    | Hang Pha Lê | Bí ngô, Việt quất | 2 hạt Bí ngô |

  - **Sổ tay quái rừng** (bản đồ Thám hiểm ▸ Sổ tay): đếm số con đã hạ từng loài. Mỗi mốc thưởng 1 lần:
    - quái thường: 1 / 10 / 30 / 100 con = +3 / +8 / +15 / +40 Coin;
    - trùm: 1 / 3 / 10 / 25 con = +6 / +10 / +15 / +30 Coin (22/12, 26/12 giảm, trước là 5–100 và 15–120).
    - Loài chưa gặp hiện "???" + vùng có nó.
  - Nhiệm vụ ngày mới: "Hạ 8 quái rừng khi đi Thám hiểm" (nhóm đấu, 20 Coin; thua vẫn tính số con đã hạ), "Thu hoạch 1 luống ở vườn rau" (nhóm chăm, 15 Coin).
  - Thẻ màn ghi quái hay rơi hạt gì. Thẻ kết quả ghi hạt đã nhặt + thưởng sổ tay. Lúc quái ngã, túi hạt bật lên rồi bay vào bé.
- **G26 · Chiêu theo hệ, mở dần theo tiến hóa (Phase 11.1, `ElementSkills` + `BattleKit`).** Bạn góp ý: "mỗi thú 1 skill riêng tùy hệ, ví dụ phun lửa, phòng thủ bằng giáp trên thân; tiến hóa mới mở skill, chứ không phải lúc nhỏ đã mở toàn bộ cách đánh".
  - Hệ của bé:
    - Adult trở lên: hệ = dạng Adult (Lửa / Nước / Ánh Sáng / Thép / Bóng Tối).
    - Trước Adult: hệ = dạng bé **đang nghiêng về** theo cách tập (`EvolutionService.LeaningForm`), nên tập kiểu khác thì hệ có thể đổi.
  - Mở theo giai đoạn:

    | Giai đoạn | Mở thêm |
    |---|---|
    | Baby | Cắn (vuốt ngang), Húc (vuốt lên), Đỡ (vuốt xuống) |
    | Child | Chiêu hệ cấp 1 (vuốt V) |
    | Teen | Thế thủ hệ (đỡ có tác dụng riêng) |
    | Adult | Chiêu riêng cấp 2 (vuốt V) + Tuyệt chiêu (vuốt Z khi đầy Nộ) |
    | Ultimate | Tuyệt chiêu cấp 2 |

    Vuốt chiêu chưa mở: không ra đòn, **không bị phạt**, có dòng nhắc "mở khi bé lên Child / Adult". Lên giai đoạn mới thì vườn báo chiêu vừa mở. "Thuộc chiêu" (tập 10 lần ở Mode Huấn luyện) giữ nguyên: chiêu chưa thuộc chỉ đánh 80%.
  - Bảng chiêu (số trong ngoặc là sát thương so với đòn Cắn):

    | Hệ | V cấp 1 (Child) | V cấp 2 (Adult) | Thế thủ (Teen) | Z cấp 1 (Adult) | Z cấp 2 (Ultimate) |
    |---|---|---|---|---|---|
    | Lửa | Cầu lửa (1,8) + đốt 2,5 giây | Phun lửa: 5 luồng liền + đốt | Vòng lửa: kẻ đánh vào bị đốt | Thiên thạch (3,0) + đốt | Mưa thiên thạch: 3 quả |
    | Nước | Bóng nước (2,05) + làm chậm 3 giây | Vòi rồng nước (2,7): hất văng + chậm | Màn nước: đỡ đòn được hồi máu | Sóng thần (2,9) + hồi 12% máu | Đại hồng thủy (3,5) + hồi 18% |
    | Ánh Sáng | Tia sáng (1,7): không phản đòn được | Cột sáng (2,4) + choáng 0,6 giây | Lá chắn sáng: dội lại 35% đòn | Phán quyết ánh sáng (2,9) + choáng 1 giây | Thiên quang (3,3) + choáng + hồi máu |
    | Thép | Đinh thép (2,05): xuyên giáp | Búa thép (3,1): không bị cắt ngang | Giáp thép: đỡ gần hết đòn + giáp trên thân 2,5 giây | Pháo đài thép (2,8) + giáp 5 giây (giảm 50% đòn) | Thành trì thép (3,3) + giáp 6 giây (60%) |
    | Bóng Tối | Vuốt bóng (1,95): dễ chí mạng | Phân thân: 3 bóng chém liền | Ẩn mình: phản đòn = né hẳn + đánh lại chí mạng + dập lửa | Hố đen (3,5): hút sạch Nộ + hút máu | Vực thẳm (4,1) |

  - Cân bằng (`Tools/BattleBalance … elements`, 400 trận mỗi cặp hệ, đổi bên): mỗi hệ thắng trung bình 46–56% ở mọi giai đoạn; cặp chênh nhất 66/32 (Lửa với Bóng Tối ở Adult). Test giữ: không hệ nào thắng quá 62%.
  - PvP qua máy chủ: máy chủ dựng bộ chiêu 2 bên từ giai đoạn + hệ gửi lên (`BattleKit.For`), máy người chơi dựng y hệt. Trận vẫn khớp từng bit ở cả 2 máy (đã test, cả lúc 2 bé cùng cháy hết máu trong cùng 1 nhịp). Giao thức lên phiên bản 3.
- **G26b · Hiệu ứng chiêu (Phase 11.2, `GlowFx` + `SkillFx`).** Bạn góp ý: "kĩ năng đánh nhau PvP nhìn hiệu ứng không đẹp".
  - Hạt sáng (`GlowFx`, shader `PawAI/GlowAdd`):
    - mọi hạt gom vào 1 mesh, cả màn chỉ 1 lần vẽ;
    - màu HDR + Bloom (lúc đấu Bloom 0,6, ở vườn 0,35);
    - hạt có độ đục: thân lửa cam, nước xanh, khói tím vẫn rõ màu trên nền trời ban ngày; lõi + tia lửa cộng sáng.
  - Mỗi chiêu một kiểu, thân bé ra đòn theo kiểu chiêu:
    - **Lửa:** cầu lửa tụ ở miệng rồi bay vòng cung, đuôi lửa như sao chổi, nổ tung. Phun lửa là dòng lửa nở to dần. Thiên thạch rơi chéo từ trời xuống; mưa thiên thạch là 3 quả.
    - **Nước:** bóng nước trong suốt bay lắc lư rồi vỡ thành giọt. Vòi rồng là cột nước có bọt chạy dọc và nước bắn tung tóe. Sóng thần là con sóng cuộn dọc mặt đất; đại hồng thủy thêm mưa xối xả.
    - **Ánh Sáng:** tia sáng bắn thẳng. Cột sáng có vòng vàng báo trước dưới chân rồi giáng xuống. Phán quyết có hào quang trên đầu, mưa giáo ánh sáng rồi cột sáng khổng lồ.
    - **Thép:** 3 mũi đinh thép lần lượt phóng tới, tóe lửa kim loại. Búa thép khổng lồ hiện trên đầu đối thủ, giơ cao rồi giáng xuống. Pháo đài thép bổ xuống làm cọc thép trồi lên khỏi đất.
    - **Bóng Tối:** 3 vệt móng tím. Phân thân là 3 bóng tím có mắt sáng hiện quanh đối thủ chém xuyên qua. Hố đen là quả cầu đen trên đầu đối thủ, xoáy tím hút sáng rồi sụp nổ.
  - Dáng thân bé theo kiểu chiêu:
    - chiêu từ xa: bé ngả người lấy đà rồi hất tới đúng lúc phóng;
    - Tuyệt chiêu từ xa: bé bay lên tụ lực;
    - Phân thân: bé lướt như bóng;
    - chiêu cận chiến: bé lao vào người như cũ.
  - Thế thủ hệ khi đỡ:
    - bong bóng xanh (thường);
    - vòng lửa;
    - màn nước;
    - lá chắn sáng có sao quay;
    - **giáp thép:** các tấm thép bóng mọc lần lượt trên thân, bám theo bé, còn nguyên khi có giáp sau đỡ, khi bổ búa, khi tụ Tuyệt chiêu;
    - khói tím ẩn mình.
    Khiên sáng hơn trong khung phản đòn.
  - Trạng thái trên người:
    - đang cháy: lửa liếm quanh thân;
    - bị chậm: vòng nước dưới chân + giọt nước nhỏ xuống;
    - choáng: 3 ngôi sao quay trên đầu;
    - đầy Nộ (đã mở Tuyệt chiêu): vầng sáng dưới chân theo màu hệ;
    - bé Adult trở lên: vài hạt của hệ lơ lửng quanh người.
  - Tuyệt chiêu: tên chiêu chữ to, màn tối mờ, ống kính khép lại trong lúc tụ, rung khi nổ.
  - Âm thanh tạo bằng code: lửa phừng phừng, nổ lớn, tia sáng vút, búa thép "coong", bóng tối lướt "vù" (chồng lên tiếng đòn trúng cũ).
  - HUD: 5 ô chiêu ở góc dưới (ký hiệu nét vuốt + tên chiêu theo hệ). Chiêu chưa mở thì mờ + "mở khi lên …". Ô vừa dùng sáng lên, ô Z nhấp nháy khi dùng được.

- **G27 · Tình thân + món khoái (Phase 12.1, `BondService` + `BondRules`).** Bạn góp ý: "làm tăng trải nghiệm nuôi thú, dành cho người chơi thích chăm sóc thú chứ không thích đánh nhau".
  - Mỗi việc chăm cho điểm tình thân:

    | Việc | Điểm | Ghi chú |
    |---|---|---|
    | Cho ăn, tắm, chơi đồ chơi cùng bé | 3 | chơi liên tục: 8 giây mới tính 1 lần |
    | Vuốt ve | 2 | xoa liên tục: 15 giây mới tính 1 lần |
    | Ru ngủ, ăn quả vườn, làm trò | 2 | |
    | Lau người lúc bé ốm | 3 | |
    | Đúng món khoái (quả / đồ chơi) | 5 | thêm vui |
    | Đi dạo | 6 | |
    | Bé ra chào bạn | 5 | ngoài trần ngày |
    | Thuộc trò mới | 8 | ngoài trần ngày |
    | Ngồi ghế nghỉ, sân tập | 1 | |

  - Trần mỗi ngày 45 điểm, mỗi loại việc tối đa 15 điểm: chăm đều mỗi ngày + làm đủ thứ việc mới nhanh thân.
  - Bỏ cả ngày không chăm: mất 4 điểm / ngày (tính tối đa 3 ngày) — nhưng **không bao giờ tụt cấp**.
  - 6 cấp, mỗi cấp được Coin + mở điều mới:

    | Cấp | Điểm | Coin | Mở |
    |---|---|---|---|
    | Mới quen | 0 | | Trò Ngồi, Xoay vòng · đi dạo Đồi Cỏ Gió |
    | Quen thuộc | 30 | 20 | Mỗi ngày bé chạy ra chào bạn · trò Nhảy cao · Rừng Nấm |
    | Thân thiết | 90 | 30 | Mỗi ngày bé tặng quà (8–16 Coin, 35% kèm 1 hạt) · trò Lăn tròn · Hồ Sương |
    | Gắn bó | 180 | 40 | Bé an tâm: cả 4 nhu cầu hao chậm 5% · trò Cúi chào · Suối Nước Nóng |
    | Thương lắm | 320 | 60 | Lúc vui bé tự làm trò cho bạn xem · trò Nhảy múa · Hang Pha Lê |
    | Tri kỷ | 500 | 100 | Nhu cầu hao chậm 10% · quà gấp đôi (luôn kèm 2 hạt) |

  - Chăm đủ mỗi ngày: Quen thuộc ngay ngày đầu, Thân thiết ngày 2, Gắn bó ~ngày 4, Thương lắm ~ngày 8, Tri kỷ ~ngày 12.
  - Bé nuôi từ trước Phase 12: được tặng sẵn điểm = số ngày đã nuôi × 15 × CareScore / 100, tối đa tới Gắn bó (không trả Coin cho cấp tặng sẵn).
  - Quà mỗi ngày cố định theo (ngày, bé): mở lại game không đổi được. Không có vườn rau thì hạt đổi ra Coin.
  - Tình thân không đổi chỉ số trận (PvP công bằng). "Bé an tâm" cộng chung với tác dụng đồ trang trí / phụ kiện, mỗi nhu cầu cắt tối đa 40%.
  - **Món khoái** theo tính cách (1 loại quả + 1 đồ chơi, seed của bé chọn 1 trong 2 món hợp tính; tính Thất thường thì món nào cũng có thể). Phải tự khám phá: cho bé ăn / chơi đúng món thì bé vui gấp bội (+10 vui với quả, +3 với đồ chơi), lần đầu thì "Phát hiện: bé mê …!". Sổ tay có gợi ý trước khi phát hiện.
- **G28 · Dạy bé làm trò (Phase 12.2, `TrickService`).**
  - 6 trò, mỗi trò 1 chuỗi vuốt; trò khó hơn cần thân hơn mới chịu học:

    | Trò | Chuỗi vuốt | Cần thân |
    |---|---|---|
    | Ngồi | ↓ ↓ ↓ | Mới quen |
    | Xoay vòng | ← ↑ → | Mới quen |
    | Nhảy cao | ↓ ↑ ↑ | Quen thuộc |
    | Lăn tròn | → ↓ ← | Thân thiết |
    | Cúi chào | ↑ ↓ ↓ | Gắn bó |
    | Nhảy múa | ← → ← → | Thương lắm |

  - Dạy: sổ tay ▸ Trò ▸ Dạy. Vuốt đúng chuỗi (ở đâu trên màn hình cũng được; vuốt sai = làm lại chuỗi). Đủ chuỗi thì bé thử làm theo: tỉ lệ làm được = 55% + 40% × vui / 100, đói (no < 20) thì −20% (luôn trong 25–95%). Làm được: +1 lần đúng, bé được bánh khen (+2 vui) + 2 điểm tình thân. Đúng 5 lần = thuộc (+8 điểm).
  - Mỗi ngày 12 lượt dạy, mỗi lượt tốn 1 năng lượng. Bé ngủ / ốm / quá mệt thì không học.
  - Trò đã thuộc: bảo bé làm lúc nào cũng được (+4 vui + 2 điểm, cộng nhiều nhất mỗi 20 giây). Từ Thương lắm, lúc vui (≥ 70) bé tự làm trò cho bạn xem.
  - **Thuộc 4 trò = đủ điều kiện lên Ultimate thay cho 4 chiêu đấu** (vẫn cần tròn 30 ngày tuổi, CareScore ≥ 80, 7 ngày không ốm). Người chỉ thích chăm bé không cần vào sân tập.
- **G29 · Sổ kỷ niệm + sinh nhật (Phase 12.3, `MemoryService`).**
  - Tự ghi: ngày bé chào đời; lần đầu cho ăn / tắm / vuốt ve / ru ngủ / chơi đồ chơi / ăn quả vườn; mỗi lần lên cấp tình thân; mỗi lần lớn lên (kèm hệ khi lên Adult); phát hiện món khoái; thuộc trò mới; khỏi ốm; thắng trận đầu; đi dạo lần đầu, tới nơi mới, kết bạn mới, ép loài hoa mới.
  - Sổ xếp theo thời gian, giữ 80 dòng (đầy thì bỏ dòng cũ nhất, giữ dòng "chào đời"). Bé mất thì sổ kỷ niệm + tình thân theo bé lên bia mộ.
  - Sinh nhật: tròn 1 tuần / 2 tuần / 1 tháng / 50 / 100 / 200 ngày / 1 năm → quà 20 / 30 / 50 / 50 / 100 / 150 / 300 Coin + bé vui. Tắt app lâu qua nhiều mốc: chỉ mừng mốc gần nhất, các mốc cũ vẫn ghi đúng ngày vào sổ.
- **G30 · Đi dạo cùng bé (Phase 12.4, `WalkSimulation` + `WalkService`).** *(Đã xoá 15/12/2026, thay bằng G51.)* Chơi thư giãn: không có quái, không có máu. *(Phase 17 thay bãi cỏ tròn nhìn từ trên bằng bản đồ khám phá nhìn bằng mắt bé — số liệu mới ở G43; đồ nhặt, bạn nhỏ, sổ hoa, phần thưởng về nhà vẫn như dưới đây.)*
  - Lối vào: biển gỗ góc sau bên trái vườn ▸ "Đi dạo cùng bé" (hoặc "Săn quái" như cũ).
  - Bãi cỏ tròn nhìn chéo từ trên (cùng cỡ bãi săn quái), kéo bất kỳ đâu = cần điều khiển, 75 giây 1 lượt (về sớm được).
  - Trên bãi: hoa (38%), Coin (20%, 1–3 + số thứ tự nơi), quả mọng (16%, bé ăn luôn), hạt giống (9%: gần nhà chỉ dâu tây / cà rốt, càng xa càng có hạt quý), ụ đất lấp lánh (17%: đứng yên cạnh đó 1,2 giây thì bé đánh hơi rồi đào lên hạt hoặc 3–6 Coin). 2 chú bướm bay lượn: chạm = bé vờn bướm (+vui). 65% lượt có bạn nhỏ ghé (12–35 giây sau khi vào): dắt bé lại gần để chào, bạn tặng 3 Coin.
  - 5 nơi mở theo tình thân, mỗi nơi 1 bạn nhỏ + 2 loài hoa:

    | Nơi | Cần thân | Bạn nhỏ | Hoa |
    |---|---|---|---|
    | Đồi Cỏ Gió | Mới quen | Thỏ Bông | Bồ công anh, Cỏ ba lá |
    | Rừng Nấm | Quen thuộc | Sóc Nâu | Chuông xanh, Hoa dại tím |
    | Hồ Sương | Thân thiết | Vịt Con | Sen hồng, Lục bình |
    | Suối Nước Nóng | Gắn bó | Khỉ Tuyết | Đỗ quyên, Hoa trà |
    | Hang Pha Lê | Thương lắm | Đom Đóm Pha Lê | Hoa pha lê, Lan ánh trăng |

  - Về nhà: Coin vào ví, hạt vào vườn rau, hoa ép vào sổ hoa (loài mới +5 Coin), bạn nhỏ vào danh bạ của bé, bé +12 vui (về sớm hơn 30 giây thì ít hơn) + quả mọng / bướm, −6 năng lượng −4 no, +0,04 điểm Tốc độ mỗi mét (vẫn theo trần điểm tập mỗi ngày), +6 tình thân.
  - Mỗi ngày 3 lượt; cần năng lượng ≥ 15, bé thức và khỏe.
  - Cân bằng (bot, 40 lượt ở Đồi Cỏ Gió): trung bình 22 món, 17 Coin, 8 hoa, 4 hạt, gặp bạn nhỏ 3/4 số lượt. Ít hơn hẳn Coin thắng màn Thám hiểm lần đầu nhưng đều đặn, đủ cho người không đánh nhau vẫn mua được đồ.
  - Sổ hoa ép + số lần đi ở từng nơi thuộc về người chơi (bé mất vẫn giữ); bạn nhỏ là của riêng từng bé.
- **G31 · Nhiệm vụ ngày cho người thích chăm bé (Phase 12).**
  - Nhóm việc chăm có thêm "Dạy hoặc bảo bé làm trò 3 lần" (+15 Coin) và "Dẫn bé đi dạo 1 lần" (+20 Coin).
  - Mỗi ngày đổi được 1 nhiệm vụ chưa xong (hòm thư gợi ý đổi nhiệm vụ đấu) sang 1 việc chăm chưa có trong danh sách: người không thích đánh nhau vẫn xong đủ 3 nhiệm vụ.
- **Hình (Phase 12.5).**
  - Vườn: sổ tay của bé đặt trên gốc cây bên trái ổ ngủ, trái tim trên sổ đập rộn ràng khi có quà / kỷ niệm mới. Sổ tay cuộn được, 5 thẻ: Tình thân / Sở thích / Trò / Kỷ niệm / Đi dạo.
  - Hộp quà xanh nơ vàng trên bãi cỏ (lắc lư gọi bạn), chạm = mở quà (cảnh mở nắp: G99).
  - Lần đầu vào vườn mỗi ngày (từ Quen thuộc) bé chạy về phía bạn, nhảy cẫng lên + tim bay ("Bé nhớ bạn lắm" nếu bạn vắng mấy ngày).
  - Lên cấp tình thân / sinh nhật: thẻ chúc mừng + bé mừng rỡ. Món khoái, kỷ niệm "lần đầu": dòng báo nhanh lần lượt.
  - Dạy trò: dải trên ghi trò + cách dạy, dải dưới hiện chuỗi mũi tên to (vuốt đúng sáng xanh, sai lắc đỏ), giữa màn để thấy bé làm trò.
  - 6 hoạt cảnh trò cho cả model Gen 1 lẫn thú tạm: ngồi (hạ mông, ngẩng đầu), xoay vòng, nhảy cao (khom lấy đà, há miệng), lăn tròn quanh thân, cúi chào (khuỵu chân trước), nhảy múa (lắc lư, nhún nhảy).
  - Màn đi dạo: cảnh theo nơi (suối nước nóng có vũng nước ấm bốc hơi, hang pha lê có bụi sáng), 10 loài hoa khác màu (2 loài trong hang tự sáng), Coin xoay, chùm quả mọng, túi hạt nảy mầm, ụ đất lấp lánh, bướm vỗ cánh, 5 bạn nhỏ (thỏ tai dài, sóc đuôi xù, vịt con, khỉ tuyết mặt đỏ, đom đóm pha lê tự sáng). Nhặt được thì món đồ bay vào bé + chữ nổi.
  - Mẹo cho người mới: sổ tay (sau mẹo vườn rau), đi dạo (sau mẹo quầy hàng) — trước mọi mẹo đánh nhau.

- **G32 · Bếp nhỏ + món khoái (Phase 13.4, `KitchenService` + `DishBook`).** Bạn góp ý: "làm thêm để nâng cao trải nghiệm nuôi pet".
  - Nồi nhỏ cạnh giỏ quả (chòi ăn): chạm giỏ ▸ Nấu món ▸ chọn 2 quả trong giỏ. 4 loại quả = 10 cặp = 10 món (cặp nào cũng ra món, không có món hỏng). Món chưa nấu bao giờ thì giấu tên ("món mới ???"), nấu rồi mới vào sổ công thức.
  - Món cất trong hộp món, tối đa 5 phần mỗi món. Chạm giỏ ▸ Hộp món ▸ chọn món: bé chạy ra giỏ ăn. Ăn món = 1 lần cho ăn (nhiệm vụ cho ăn, điểm chăm sóc), +4 điểm tình thân (nguồn "Món nấu", trần mỗi ngày như các việc khác).
  - Món mạnh hơn cộng 2 quả ăn riêng khoảng 1,2–1,4 lần, nhiều vui hơn: nấu là đáng công.

    | Món | Công thức | No | Vui | Năng lượng | Điểm tập |
    |---|---|---|---|---|---|
    | Sinh tố dâu | Dâu tây + Dâu tây | 22 | 30 | | |
    | Cà rốt hầm | Cà rốt + Cà rốt | 45 | 6 | 22 | |
    | Mứt việt quất | Việt quất + Việt quất | 18 | 22 | | Tốc độ 4 |
    | Bánh bí ngô | Bí ngô + Bí ngô | 70 | 12 | | Sức mạnh 6 |
    | Salad dâu cà rốt | Dâu tây + Cà rốt | 36 | 20 | 12 | |
    | Bánh tart dâu việt quất | Dâu tây + Việt quất | 24 | 30 | | Tốc độ 2 |
    | Chè bí dâu | Dâu tây + Bí ngô | 52 | 24 | | Sức mạnh 2 |
    | Nước ép cà rốt việt quất | Cà rốt + Việt quất | 26 | 12 | 25 | Tốc độ 2 |
    | Súp bí ngô cà rốt | Cà rốt + Bí ngô | 62 | 8 | 16 | Sức mạnh 3 |
    | Bánh bí việt quất | Việt quất + Bí ngô | 52 | 22 | | Sức mạnh 2, Tốc độ 2 |

  - **Món khoái** theo tính cách (seed của bé chọn 1 trong 2 món; Thất thường thì món nào cũng có thể): Điềm tĩnh mứt việt quất / nước ép; Nóng nảy súp bí / tart dâu; Hiếu động sinh tố / tart dâu; Nhút nhát salad / mứt; Kiêu hãnh bánh bí việt quất / bánh bí ngô; Lười biếng bánh bí ngô / cà rốt hầm; Tò mò chè bí dâu / nước ép.
  - Ăn đúng món khoái: +10 vui + điểm "Món khoái" (5). Lần đầu: "Phát hiện: bé mê món …!" + sổ kỷ niệm. Sổ tay có gợi ý ("bé thèm món có … nấu cùng 1 thứ quả nữa").
  - Hộp món + sổ công thức thuộc về người chơi (bé mất vẫn giữ, như vườn rau). Sổ kỷ niệm: lần đầu ăn món bạn nấu, phát hiện món khoái.
- **G33 · Mong muốn của bé (Phase 13.1, `WishService`).** Lý do để ngắm bé và đoán ý.
  - Vào vườn 3 phút thì bé nghĩ ra điều đầu tiên; sau mỗi điều (làm xong hay hết hạn) nghỉ 12–25 phút. Mỗi điều chờ 20 phút, mỗi ngày tối đa 8 điều. Chỉ nghĩ khi bạn đang mở game; bé ngủ / ốm thì không đòi.
  - 9 loại, chỉ ra điều làm được ngay: ăn 1 loại quả (có trong giỏ; hay đòi quả khoái), chơi 1 đồ chơi (đã mua), được tắm (sạch dưới 85), được vuốt ve (6 lượt), đi dạo (còn lượt), làm 1 trò (đã thuộc), ngủ trưa (năng lượng dưới 60), đào kho báu (hôm nay còn), ăn món nấu (có món / nấu được). Cơ hội ra: 3 / 3 / 2 / 3 / 2 / 2 / 1,5 / 1,5 / 2.
  - Hợp tính cách: Hiếu động đòi chơi ×2, đi dạo ×1,5; Lười biếng đòi ngủ ×2,5, ăn ×1,5, đi dạo ×0,6; Tò mò đi dạo / kho báu ×2; Nhút nhát vuốt ve ×2,2; Kiêu hãnh làm trò ×2,2, tắm ×1,4; Nóng nảy chơi / đi dạo ×1,5; Điềm tĩnh tắm / vuốt ve ×1,5.
  - Làm đúng trong hạn ("hiểu ý bé"): +10 vui + 5 Coin + 4 điểm tình thân. Quá hạn: bé buồn xíu (−3 vui). Sổ kỷ niệm ghi lần đầu, lần thứ 10, 30, 100.
  - Nhiệm vụ ngày (nhóm chăm bé): "Hiểu ý bé 2 lần" (+20 Coin).
  - Bé ra mong muốn → bong bóng trên đầu + bé nói; sổ tay ▸ Tình thân ghi điều đang mong + cách làm + còn mấy phút.
- **G34 · Bé nói chuyện + nhật ký (Phase 13.2, `ChatterService` + `DiaryService`).**
  - Bé nói 1 câu ngắn (dưới 40 ký tự, gọi tên mình) trong bong bóng: rảnh rỗi mỗi 50–90 giây, chạm bé (35%, cù thì luôn nói), cho ăn, tắm, chơi, nấu món, tặng quà, làm trò, ra chào, sinh nhật, mong muốn mới / hiểu ý / hết hạn. 2 câu cách nhau ít nhất 7 giây (trừ câu quan trọng), không lặp câu vừa nói, bé ngủ thì im.
  - Chọn câu: điều bé cần nhất trước (ốm, đói, buồn ngủ, bẩn, buồn), rồi điều đang mong (60%), trời mưa (thích / ghét theo tính cách), cầu vồng, buổi tối / sáng sớm, câu theo tính cách, câu theo tình thân (Mới quen / Thân thiết / Thương lắm trở lên).
  - Nhật ký: bé tự đếm việc trong ngày (bữa ăn, tắm, vuốt ve, ngủ, chơi, quả vườn, món nấu, đi dạo + nơi + bạn mới, trò mới, hiểu ý, quà, kho báu, trận thắng, lên cấp tình thân, sinh nhật, mưa, cầu vồng). Sang ngày mới thì viết 1 trang giọng của bé, mở đầu bằng thời tiết hôm đó, kết theo tính cách. Không làm gì cùng nhau: trang "bé chờ bạn". Vắng từ 2 ngày: thêm 1 trang "bé đợi bạn mấy ngày".
  - Vào vườn có trang mới: bé ra chào trước, rồi mở trang nhật ký cho bạn đọc. Sổ tay ▸ Nhật ký giữ 30 trang gần nhất. Nhật ký là của riêng từng bé.
- **G35 · Thời tiết theo ngày (Phase 13.3, `WeatherService`).**
  - Mỗi ngày 1 kiểu trời, cố định theo (ngày, người chơi): nắng đẹp 45%, nhiều mây 25%, mưa phùn 18%, mưa rào 12%. Mở lại game không đổi được.
  - Mưa phùn kéo dài 2–5 giờ (nhẹ hạt), mưa rào 1–3 giờ (nặng hạt), bắt đầu trong 7–19 giờ. Mây kéo tới 1 giờ trước cơn mưa, tan dần 30 phút sau khi tạnh.
  - Tạnh mưa ban ngày (6 giờ 30 – 18 giờ): cầu vồng 1 giờ, bé +5 vui.
  - Trời đổ mưa: bé thích mưa (Hiếu động, Tò mò, Điềm tĩnh) +6 vui; bé ghét ướt (Kiêu hãnh, Nóng nảy, Lười biếng) −3 vui; Nhút nhát / Thất thường không sao.
  - **Mưa tưới vườn rau:** đang mưa thì mọi luống ẩm tới 2 giờ sau; mưa lúc bạn vắng thì vào game đất vẫn ẩm tới 2 giờ sau giờ tạnh.
  - Ánh sáng: mây che bớt nắng (nắng −55%, bóng nhạt −75% khi mây kín), màu trời / sương ngả xám (giữ gần đủ ánh sáng môi trường để mặt bé vẫn rõ), mưa thì hơi xanh lạnh và chim im.
  - Sổ kỷ niệm: cơn mưa đầu tiên, cầu vồng đầu tiên. Sổ tay ghi dự báo hôm nay ("Mưa phùn từ 14 giờ tới 17 giờ").
- **Hình (Phase 13.5).**
  - Bong bóng nói: viên thuốc trắng không nhận ánh sáng (tối / mưa vẫn đọc rõ), chữ đậm tiếng Việt có dấu, tự xuống dòng mỗi 20 ký tự, nảy ra rồi tự tắt (câu dài đứng lâu hơn). Camera ra xa thì bong bóng to theo cho chữ vẫn đọc được.
  - Bong bóng mong muốn: đám mây suy nghĩ bên trái đầu bé, trong có hình điều bé mong (dâu / cà rốt / việt quất / bí ngô, bóng / cần lông vũ / bong bóng, bọt xà phòng, trái tim, dấu chân, ngôi sao, trăng khuyết + chữ z, rương kho báu, bát món nấu có khói), hình lắc lư nhẹ. Còn dưới 2 phút thì nhấp nháy. Bé đang nói thì thu lại. Làm đúng: phồng lên rồi vỡ, bé mừng rỡ (chờ bé ăn / tắm xong). Quá hạn: xẹp xuống.
  - Mưa: vệt mưa xiên khắp khung hình (mưa rào dày tới 420 vệt / giây, mưa phùn thưa và nhẹ hạt), vòng nước bắn trên đất / mặt hồ, tiếng mưa rào rào tạo bằng code (giọt lộp độp trên lá). Vũng nước loang dần trên bãi cỏ / lối đi (6 chỗ), tạnh thì khô dần trong 2 giờ. Bé lội qua vũng thì tóe nước + tiếng lép nhép.
  - Cầu vồng đứng 1 chỗ, 1 cỡ trong vườn (27/12, Dat: "sửa lại cố định theo vườn"; trước đây treo trước camera nên to nhỏ theo zoom): bắc ngang ao sen, chân trái ở bờ cạnh vòm hồng, chân phải phía cây liễu, cao khoảng 2,8 m. 2 chân tan vào sương, vài đốm lấp lánh, vật đứng trước thì che nó. Hiện dần trong 4 giây. Số đo ở `Scenery/RainbowArc.cs`.
  - Bé phản ứng: trời đổ mưa thì bé thích mưa tim bay, bé ghét ướt lắc đầu; tạnh mưa bé rũ lông; có cầu vồng bé rũ lông rồi ngước nhìn.
  - Nồi gang nhỏ cạnh giỏ quả; nấu xong khói thơm bốc lên.
  - Trang nhật ký: giấy vở có gạch lề đỏ, chữ canh trái, trang dài thì chữ tự nhỏ lại cho vừa.
  - Sổ tay thêm thẻ Nhật ký (6 thẻ). Sở thích: món khoái + sổ công thức (món chưa nấu hiện "??? = công thức"). Tình thân: điều bé đang mong, số lần hiểu ý, thời tiết hôm nay.
  - Mẹo cho người mới: bong bóng mong muốn (lần đầu bé có mong muốn), nấu món (giỏ đủ quả, sau mẹo vườn rau). Tự làm trước thì mẹo bỏ qua.

- **G36 · Bộ não riêng của bé (Phase 14.1, `BrainRules` + `BrainService`).** Bạn góp ý: "mỗi bé có 1 bộ não riêng, nhớ thói quen + tính cách như thú thật". Mọi thứ dưới đây chạy được không cần AI, không cần mạng.
  - **7 tính nết** (0..1): ham chơi, dạn dĩ, bám bạn, ham ăn, hiếu thắng, tò mò, lười. Bé mới nở: lấy theo tính cách gene (bảng gốc) ± 0,1 ngẫu nhiên theo hạt giống của bé (Thất thường thì rút ngẫu nhiên hẳn) → 2 bé cùng tính cách vẫn mỗi bé một khác.
  - **Đổi dần theo cách bạn nuôi:** chơi đồ chơi +0,006 ham chơi; đi dạo +0,01 tò mò, +0,004 dạn dĩ, −0,004 lười; vuốt ve +0,004 bám bạn (tối đa 1 lần / 20 giây); cho ăn +0,002 ham ăn; ăn quả +0,002, ăn món +0,003 ham ăn và +0,002 bám bạn; ngủ +0,002 lười; tập +0,002 hiếu thắng, −0,004 lười; làm trò thành công +0,002 hiếu thắng / ham chơi; săn quái +0,004 dạn dĩ; thắng trận +0,006 hiếu thắng, +0,005 dạn dĩ; thua −0,003 dạn dĩ, +0,002 hiếu thắng; hiểu ý bé +0,004 bám bạn; **vắng từ 30 giờ** +0,008 bám bạn, −0,004 dạn dĩ (+ bé nhớ "Bạn đi vắng N ngày"). Huấn luyện với hình nộm không tính là đấu trận.
  - Mỗi tính nết đổi tối đa **0,04 / ngày**, càng gần 2 đầu càng đổi chậm, kẹp trong 0,03..0,97 → tính nết đổi trong nhiều tuần, không lật ngay trong 1 buổi.
  - **Thói quen của bạn:** đếm giờ bạn ghé vườn (lần ghé cách nhau dưới 90 phút tính là 1), giờ cho ăn, việc hay làm cùng bé (10 loại). Bé "nhận ra" giờ quen khi đã ghé ít nhất 5 lần và từ 35% số lần ghé rơi vào ±1 giờ quanh giờ đó. Vào vườn đúng giờ quen (cách lần trước từ 1 giờ) → bé chào "Đúng giờ bạn hay ghé!"; vắng từ 30 giờ → "Bạn về rồi! ... nhớ bạn lắm luôn!" (bong bóng nói, chỉ trong 2 phút đầu).
  - **Điều bé nhớ:** tối đa 16 điều (trùng thì gộp, đầy thì quên điều nhẹ nhất), mỗi điều tối đa 120 ký tự. Bé tự giới thiệu (tối đa 400 ký tự): luật viết từ tính nết + thói quen; có AI thì bé tự viết lại sau mỗi ngày.
  - Sổ tay thêm thẻ **Bộ não** (7 thẻ): tính nết bằng lời (không có số), bé tự giới thiệu, thói quen của bạn bé nhận ra, điều bé nhớ, cách đánh học từ bạn + 6 trận gần đây, AI có đang bật không.
  - Lưu trong file game (`PetData.Brain`, file lưu phiên bản 11). File cũ: bé có bộ não mới lúc mở game.
- **G37 · Bé học cách bạn đánh + Bé tự đánh (Phase 14.2, `CombatLearning` + `BattleSession`).**
  - Mọi trận (trừ Huấn luyện) bé xem bạn vuốt: chia 6 tình huống (bình thường, đối thủ đang lấy đà, mình ít máu, đối thủ ít máu, Nộ đầy, vừa đỡ xong) × 8 việc (chờ, cắn, húc, chiêu hệ, tuyệt chiêu, đỡ, né, nhảy — 2 việc cuối thêm ở Phase 16.4; file cũ 6 việc tự chuyển đúng ô). Đếm theo kiểu trung bình trượt: mỗi trận mới, số cũ còn 90%. Bé học thêm phản xạ (chậm nhất 0,45 giây, nhanh nhất 0,2), độ vuốt chuẩn, bạn hay đỡ sát (phản đòn) không, rảnh tay thì chờ bao lâu mới ra đòn.
  - **Nút "Bé tự đánh"** chỉ có ở trận đấu hình nộm (không có ở PvP: công bằng với người thật; không có ở Huấn luyện: bạn phải tự vuốt để học chiêu). Bật / tắt giữa trận được; bạn vuốt bất kỳ là giành lại quyền điều khiển.
  - Bé tự đánh bằng đúng cổng vuốt như bạn (không ăn gian): chọn việc theo những gì đã học × chiến thuật × tính nết. Bé mới (chưa xem bạn đánh trận nào) phản xạ 0,3 giây; xem đủ 10 trận thì phản xạ gần bằng bạn nhưng không nhanh hơn (×1,05), độ vuốt ×0,97 (0,85..1,1), 3% vuốt hỏng → bạn tự đánh vẫn giỏi hơn.
  - **Thắng trận bé tự đánh (quá nửa trận) chỉ được một nửa Coin** (làm tròn lên). Thẻ kết quả ghi rõ; trận bạn tự đánh ghi "bé học thêm N nước đi".
  - Chiến thuật luật tính (không cần AI): đánh dồn / đỡ rồi phản công / canh đỡ sát rồi phản đòn / giữ tuyệt chiêu cho đòn kết liễu / đánh chắc, theo tính nết + điều đã học + đối thủ mạnh hay yếu (hình nộm Dễ / Thường / Khó = yếu hơn / ngang / mạnh hơn; trận có đối thủ thật thì so máu × lực đánh: dưới 0,85 lần là yếu hơn, trên 1,15 lần là mạnh hơn). Bé hô 1 câu theo tính nết nổi nhất.
- **G38 · Bộ não AI chạy ngay trên máy (Phase 14.3, `LocalMindLink` + `MindHost` + `PawAI.Mind.Llama`).** Bạn chốt: "gắn on-device model, nhỏ gọn, không cần Claude API".
  - **Không fine-tune từng bé** (điện thoại không đủ sức + mỗi bé 1 model thì nặng hàng GB). Thay vào đó mọi bé dùng chung 1 LLM nhỏ; "bộ não riêng" là hồ sơ của từng bé (tính nết, thói quen, kỷ niệm, cách đánh) gửi kèm mỗi lần nhờ → mỗi bé nói / viết theo kiểu của mình.
  - Model mặc định **Qwen 3.5 0.8B (GGUF Q4_K_M, khoảng 550 MB, cần máy từ 3,5 GB RAM)**, lấy từ danh sách model nhỏ của LLMUnity v3.0.3. Model nhẹ hơn để chọn: Qwen 2.5 0.5B (khoảng 400 MB, từ 3 GB RAM; **đường link chưa kiểm**). Cỡ file chỉ là ước lượng (sandbox không vào được Hugging Face để đo). **Kiểm giấy phép từng model trước khi phát hành.**
  - **Tải ở Cài đặt ▸ Bộ não AI của bé:** ghi thẳng ra file `.part` (không giữ trong RAM), tải dở thì lần sau tải tiếp (Range), mạng đứng 60 giây thì dừng (giữ phần đã tải), xong kiểm 4 byte đầu "GGUF" rồi mới dùng. Đang dùng 4G / 5G thì hỏi lại. iOS: file model không sao lưu lên iCloud. Bật / tắt / xóa ở cùng chỗ; model do game tự chọn theo RAM máy (3,5 GB trở lên Qwen 3.5, 3 đến 3,5 GB Qwen 2.5), người chơi không đổi. Không gửi gì lên mạng ngoài lúc tải file model.
  - **Bé nhờ AI 3 việc** (mỗi việc chia nhỏ, ép khuôn bằng ngữ pháp GBNF, lọc kỹ: bỏ câu tiếng Anh / chữ Hán / câu lộ "AI" / câu quá dài; câu hỏng thì dùng câu mẫu):
    1. *Ngẫm lại* (sang ngày mới, sau khi luật viết trang nhật ký): viết lại trang nhật ký bằng lời của bé (tối đa 6 câu), tự giới thiệu lại + nhớ thêm 2 điều, rồi nghĩ câu nói.
    2. *Nghĩ câu nói*: 15 lúc (rảnh rỗi, được chạm, vừa ăn, vừa tắm, đang chơi, chạy ra chào, trời mưa, tối, sáng sớm, vừa nấu món, tặng quà, làm trò, thắng, thua...), mỗi lượt 8 câu, mỗi lần nhờ tối đa 2 lượt; xếp xen kẽ để lúc nào cũng có câu. Còn dưới 6 câu hoặc quá 6 giờ thì nghĩ lại. Bé nói câu tự nghĩ 60% số lần (lúc rảnh rỗi / được chạm mà bé đang ốm, đói, buồn ngủ, bẩn hay buồn thì nói chuyện cần chăm trước; mong muốn / sinh nhật giữ câu mẫu).
    3. *Nghĩ chiến thuật* lúc bé tự đánh: trận bắt đầu ngay với chiến thuật luật tính; AI nghĩ xong giữa trận thì bé hô câu mới + đổi cách đánh (chọn 1 trong 4 kiểu A–D, 60% theo kiểu đã chọn + 40% theo điều đã học). Hết trận mà chưa nghĩ xong thì dừng.
  - Giới hạn: **14 lần nhờ / ngày, chiến thuật 8 lần / ngày**; lỗi thì 10 phút sau mới nhờ lại; chờ tối đa 5 phút (nạp model tối đa 90 giây). Chỉ nghĩ khi đang ở vườn (trận đấu thì chỉ nghĩ chiến thuật).
  - Tiết kiệm máy: model chỉ nạp khi bé có việc; 3 phút không nhờ gì hoặc ẩn app thì giải phóng; ngữ cảnh 2048 token; điện thoại chỉ dùng 2 luồng CPU (chừa lõi cho game mượt), không dùng GPU.
  - Bản build chưa cài plugin LLMUnity (hoặc chưa tải model / tắt / máy ít RAM / model lỗi): bé dùng bộ não cục bộ ở G36 + G37, game chơi như thường.
- **G39 · Điều bé mong nhất hôm nay (Phase 14.5, `DayIntents` + `BrainService` + `WishService.Leaning`).** Bạn đồng ý: cho AI quyết định thêm việc chậm, chỉ chọn trong danh sách có sẵn, luật thực hiện.
  - **Mỗi sáng** (lần đầu vào vườn trong ngày) bé chọn 1 điều mong nhất trong những việc làm được hôm nay: ăn 1 loại quả đang có trong giỏ (tối đa 2 loại, quả khoái trước), chơi 1 đồ chơi đã có (tối đa 2 món), được vuốt ve, được tắm, ngủ trưa, đi dạo (còn lượt), làm trò (đã thuộc trò), đào kho báu (còn ụ đất), ăn món nấu (có món).
  - **Luật chấm điểm:** khẩu vị theo tính cách gene × tính nết (ham ăn → quả / món; ham chơi → đồ chơi; tò mò + dạn dĩ → đi dạo; bám bạn → vuốt ve; lười → ngủ trưa; hiếu thắng → làm trò; tắm ×0,6) × 1,3 nếu là việc hai bạn hay làm nhất × 1,4 nếu là đồ / quả / món bé khoái (bé tự biết, dù bạn chưa phát hiện) × trời (mưa: đi dạo / kho báu ×0,5, vuốt ve / ngủ / món ×1,3; nắng: đi dạo ×1,15) × 0,6 nếu hôm qua đã mong điều đó, rồi × 0,85..1,15 theo bé + ngày (mở lại game không đổi).
  - **Không có AI:** lấy việc điểm cao nhất, bé nói câu mẫu theo việc + trời. **Có AI:** đưa AI 5 việc điểm cao nhất (kèm chuyện hôm qua: bé mong gì, có được chiều không), AI chọn 1 số (ngữ pháp chỉ cho số trong danh sách) + viết 1 câu bé nói vì sao (dưới 15 chữ). AI chọn sai / lỗi / quá giờ thì luật chọn. Tính 1 trong 14 lần nhờ AI mỗi ngày.
  - **Bé báo:** bong bóng "Hôm nay mình muốn đi dạo!" rồi câu vì sao (chờ bé thức + bạn đóng thẻ, tối đa 30 phút). Sổ tay ▸ Bộ não + Tình thân ghi điều bé mong nhất + cách làm.
  - **Luật thực hiện:** mong muốn đầu tiên trong ngày là điều đó (nếu làm được ngay), sau đó điều đó nặng gấp 4 lần khi bé nghĩ ra mong muốn mới. Mong chơi bóng cao su: lúc rảnh bé tự đẩy bóng chơi cả khi đang vui (dưới 95 vui thay vì dưới 75), hay chơi gấp đôi.
  - **Được chiều** (qua bong bóng mong muốn hoặc bạn tự làm luôn: dắt đi dạo, chơi đúng đồ chơi, cho ăn đúng quả / món, tắm, cho ngủ, vuốt ve 6 lượt, làm trò, đào kho báu): bé nói "Đúng điều mình mong cả ngày luôn!", +6 vui, +0,004 bám bạn, nhớ "Hôm mình mong ..., bạn chiều mình liền" (điều nhớ này vào hồ sơ bé, lần sau AI đọc). Tính 1 lần mỗi ngày; sau đó bé thôi nghiêng mong muốn.
- **G40 · Ra lệnh trò ngay trong vườn (Phase 15.2, `TrickCommand` + `GardenInputRouter`).** Bạn góp ý: tắt màn dạy thì không vuốt bảo bé làm trò được vì vuốt là kéo camera.
  - Chạm giữ bé 0,45 giây (không kéo, bé thức, không ốm, đã thuộc ít nhất 1 trò) → bé đứng lại nhìn bạn, hiện "?" trên đầu: bé chờ lệnh. Lúc này camera đứng yên, vuốt 1 ngón ở đâu cũng là 1 mũi tên (giữ rồi vuốt luôn không nhấc tay cũng được).
  - Mũi tên giống lúc dạy (dài từ 45 điểm ảnh, không chéo quá). Bong bóng trên đầu bé hiện mũi tên bạn vừa vuốt. Đủ chuỗi 1 trò đã thuộc → bé làm trò (như bấm Làm trong sổ tay). Chuỗi không trò nào bắt đầu như vậy → bé lắc đầu. Đúng chuỗi của trò chưa thuộc → "Mình chưa thuộc trò ...". 3,5 giây không vuốt / chạm 2 ngón → thôi chờ.
  - Không trò nào là đầu chuỗi của trò khác (có test) nên khớp đủ chuỗi là làm ngay.
- **G41 · Ảnh của bé + bia mộ có ảnh (Phase 15.4, `PhotoMoments` + `PetPhotoBooth` + `PhotoStore`).** Bạn góp ý: mộ nên có avatar, vài hình ảnh của thú cũ.
  - Game tự chụp ảnh bé (320 × 320, lưu file trên máy: persistentDataPath/photos/<mã bé>/) lúc: ngày chào đời, lên giai đoạn, sinh nhật, thân hơn 1 cấp; bé có từ trước bản này thì chụp 1 ảnh đầu tiên. Chụp khi bé thức + rảnh + bạn đang ở vườn: bé đứng lại nhìn bạn, 1 camera phụ chụp (không đụng màn hình). Hàng chờ tối đa 3 ảnh; ~~mỗi bé giữ tối đa 12 ảnh~~ từ G84 giữ hết, ảnh 640 × 640 và vào album chung.
  - Bia mộ: ảnh mới nhất của bé trong khung gỗ ở phần trên mặt bia, chữ khắc xuống dưới. Bé mất từ trước (chưa có ảnh): game dựng hình bé theo DNA + dáng lúc mất ở chỗ khuất rồi chụp 1 ảnh chân dung.
  - Chạm bia: thẻ album tối đa 4 ảnh (ảnh đầu tiên + 3 ảnh gần nhất) kèm chú thích ("Ngày chào đời", "Lên Adult", "Sinh nhật 30 ngày"...), rồi chữ khắc như cũ.
- **Trận đấu (Phase 15.3):** bỏ hàng ô chiêu (Cắn / Húc / V / Z / Đỡ) ở góc dưới — bạn thấy không cần. Tên chiêu vẫn hiện trên đầu bé khi ra chiêu, Nộ đầy thì bé rực sáng + nhắc vuốt Z. Màn đấu PvP mới (màn dọc) làm ở Phase 16.
- **G42 · Luật đấu mới: nhảy, né, bổ xuống, đòn có tên, 3 chiêu hệ vẽ hình (Phase 16.1, `BattleSimulation` + `BattleGestures` + `BattleBot`).** Bạn góp ý: vuốt lên nhảy (vừa tránh đòn) rồi vuốt xuống đánh từ trên, vuốt ngang né, vẽ xoắn ốc ra lốc xoáy theo hệ, combo nhiều hơn, chiêu khác nhau theo dòng thú, khó hơn để phải nhớ. Bạn chốt: chạm = đòn nhanh, giữ rồi thả = đòn mạnh; "dòng thú" = 5 hệ.
  - **Thao tác** (màn dọc ở 16.2): chạm = cắn (lấy đà 0,15 giây). Giữ rồi thả = húc: giữ từ 0,28 giây, gồng càng lâu càng mạnh (×0,85 → ×1,3 lúc giữ 0,9 giây). Vuốt lên = nhảy. Vuốt xuống = đỡ (đỡ sát đòn = phản đòn); đang nhảy thì là bổ xuống. Vuốt ngang = né sang bên. Vẽ hình = chiêu hệ.
  - **Nhảy:** ở trên không 0,6 giây, chờ 1 giây mới nhảy lại, chạm đất khựng 0,08 giây. Cắn + chiêu dưới đất trượt qua chân. Vẫn trúng người đang nhảy: húc, Tuyệt chiêu, bổ xuống, chiêu "bắt được trên không" (Tia sáng, Cột sáng, Vòi rồng nước, 4 chiêu lốc xoáy). Húc trúng người đang nhảy: ×1,25 + kéo xuống đất (khựng 0,3 giây).
  - **Bổ xuống** (đang nhảy thì chạm / giữ / vuốt xuống): lấy đà 0,12 giây, ×1,5, phá thế đỡ (không đỡ, không phản đòn được), nhưng né được. Vẽ hình lúc đang nhảy: chạm đất mới ra chiêu (sắp chạm đất thì giữ trong bộ đệm).
  - **Né sang bên:** 0,32 giây né mọi đòn trừ Tuyệt chiêu + Xoáy nước; chờ 0,9 giây mới né lại; né / nhảy được cả lúc đang hồi chiêu đánh. **Né đẹp** (đòn tới trong 0,18 giây đầu của cú né): kẻ đánh hụt bị hở 0,35 giây, mình đánh trả ngay được.
  - **Đòn có tên** (chữ to trên màn): *Phản công* = né đẹp rồi đánh trả trong 1 giây: ×1,5 + chắc chắn chí mạng. *Sao băng* = bổ xuống trúng rồi cắn / húc trong 0,8 giây: ×1,6 + hất văng. *Liên hoàn trảo* = cắn trúng 3 lần liền: lần thứ 3 ×1,3 + hất văng (chen 1 đòn khác / bị đỡ / bị trúng thì đếm lại). *Bổ núi* = húc gồng đủ lực (hệ số ≥ 1,25, giữ khoảng 0,85 giây): phá thế đỡ, trúng đủ. Đòn bắt đầu kịp lúc là được tính, kể cả đòn lấy đà lâu.
  - **Khắc chế:** nhảy thắng cắn / chiêu dưới đất · húc thắng nhảy · né thắng húc, bổ xuống, hầu hết chiêu · đỡ thắng cắn, húc thường, chiêu · bổ xuống + Bổ núi thắng đỡ · Tuyệt chiêu + Xoáy nước không né được, chỉ đỡ.
  - **3 chiêu hệ + Tuyệt chiêu theo hệ, mỗi chiêu 1 hình vẽ riêng** (chỉ so với 4 hình của hệ bé nên ít nhầm; bé chưa có hệ vẽ V / Z như cũ). Chiêu 1 giữ nguyên khi bé lớn; chiêu cấp 2 cũ thành chiêu 3:

    | Hệ | Child | Teen (chiêu mới) | Adult | Tuyệt chiêu (Adult) |
    |---|---|---|---|---|
    | Lửa | Cầu lửa · dấu mũ ∧ | Lốc lửa · xoắn ốc (4 đòn, đốt) | Phun lửa · W | Thiên thạch · ngôi sao |
    | Nước | Bóng nước · U | Xoáy nước · vòng tròn (làm chậm, không né được) | Vòi rồng nước · sóng ~ | Sóng thần · số 8 nằm ∞ |
    | Ánh Sáng | Tia sáng · dấu tích ✓ | Lăng kính · tam giác (3 đòn, dễ chí mạng) | Cột sáng · Z | Phán quyết · ngôi sao |
    | Thép | Đinh thép · V | Khiên xoay · hình vuông (hất văng + giáp 3 giây) | Búa thép · Z | Pháo đài · M |
    | Bóng Tối | Vuốt bóng · V | Lốc bóng tối · xoắn ốc (4 đòn, hút máu) | Phân thân · W | Hố đen · vòng tròn |

  - **Nhận hình vẽ** (kiểu "$1 recognizer"): chia nét thành 48 điểm, thu về khung vuông, so với mẫu (không xoay nên V khác ∧). Hình kín (tròn, tam giác, vuông, sao, ∞) bắt đầu ở đâu cũng được; xoắn ốc / ∞ xuôi hay ngược kim đồng hồ đều được; vẽ ngược chiều được; nghiêng ±10°, run tay vẫn nhận (có test từng hình của từng hệ). Giống mẫu từ 0,76 mới nhận; nguệch ngoạc = vuốt sai. Vẽ quá 2 giây = chậm quá.
  - **Sân tập dạy theo thứ tự:** cắn → húc → bổ xuống → chiêu hệ 1 → 2 → 3 → Tuyệt chiêu (mỗi chiêu 10 lần, chiêu phải mở rồi mới dạy). Lên Ultimate vẫn cần thuộc cắn, húc, chiêu hệ 1, Tuyệt chiêu.
  - **Bot / người chơi ảo:** thấy đòn tới thì đỡ / né / nhảy tùy đòn (không đỡ đòn phá thế đỡ, không né Tuyệt chiêu, không nhảy tránh đòn bắt được trên không); giỏi thì canh né đẹp; húc đón đối thủ đang nhảy; thỉnh thoảng nhảy vào bổ xuống; nối Phản công / Sao băng; dùng đủ chiêu hệ đã mở. Hình nộm Dễ ở sân tập không né / nhảy. Lối Hăng hay nhảy vào + Bổ núi, Thủ hay né + đánh trả, Kỹ thuật hay vẽ chiêu + né đẹp. Người chơi ảo thuộc chiêu theo thứ tự dạy (Baby 0–2 bài, Child 2–4, Teen 3–5, Adult 4–6, Ultimate thuộc hết).
  - **Máy chủ** chạy đúng luật này. Thao tác gửi lên: loại + hệ số + hướng (vẽ hình: ô chiêu 0..3); loại lạ = vuốt sai. Mặt nạ chiêu đã thuộc 7 bit.
  - **Màn đấu dọc 3D (16.2, `BattleScene` + `BattleHud` + `FighterRig` + `SkillFx`):** mọi trận (sân tập, hình nộm, PvP, Thám hiểm) màn dọc như vườn. Camera đứng sau lưng bé nhìn về đối thủ (bé gần, hơi lệch phải; đối thủ giữa màn), nâng theo khi bé nhảy, lướt nhẹ theo khi bé né, rung khi trúng đòn mạnh, giật vào 1 nhịp khi ra đòn có tên. Thân thú: nhảy vòng cung (ngả ra sau lúc lên, chúi tới lúc xuống), bổ xuống chéo từ trên cao, né lướt sang bên + nghiêng người, bị húc thì rơi xuống, gồng lực thì thu mình (gần đủ thì rung).
  - HUD dọc: trên cùng tên + máu + Nộ đối thủ, đồng hồ số (10 giây cuối đỏ), nút Bỏ cuộc; dưới cùng tên + máu + Nộ + vạch hồi chiêu của bé, nút Bé tự đánh; giữa: chữ to, băng chữ đòn có tên, gợi ý. Giữ ngón tay: vòng 24 chấm quanh ngón tay sáng dần, đủ lực Bổ núi thì đổi cam + nhịp + tiếng chuông. Vết ngón tay khi vuốt / vẽ (vàng = nhận, đỏ = sai, xám = không tính). Đầu trận hiện 1 dòng nhắc cách thao tác (không có nút hướng dẫn).
  - Hiệu ứng mới: 5 chiêu hệ 2 (lốc lửa / xoáy nước / lốc bóng tối = phễu xoáy chạy dọc sân cuốn đối thủ; lăng kính = tam giác sáng bắn 3 tia màu; khiên xoay = 4 tấm thép quay quanh người), bổ xuống (vệt sáng + nổ + sóng đất), bụi khi nhảy / đáp, bóng mờ khi né, lóe vàng + chậm lại khi né đẹp, khiên vỡ khi bị phá thế đỡ. Vòng tròn / vệt chém / chữ nổi đều quay về camera nên nhìn từ sau lưng vẫn tròn, đọc được.
  - Sân tập (bản đầu, 16.3 làm kỹ): bài đang học ghi rõ cách làm + bóng mờ: chạm (vòng nháy), giữ (vòng sáng dần), nhảy rồi bổ xuống (2 nét lên / xuống), vẽ hình (đúng mẫu hình của hệ bé, chấm sáng chạy theo nét). Hình nộm vung đòn: bóng mờ vuốt xuống màu xanh.
  - **Sổ chiêu + luyện vẽ + độ thuần thục (16.3, `SkillBook` + `GesturePractice` + `MasteryRules`):** chạm hình nộm ở sân tập ▸ **Sổ chiêu** (hoặc bảng DEV). 3 thẻ: *Chiêu của bé* (7 đòn theo thứ tự dạy: cách ra đòn, hình vẽ theo hệ, tác dụng, mở khi lên giai đoạn nào, đang học x/10 hay đã thuộc, sao thuần thục; chiêu chưa mở vẫn ghi trước tên), *Đòn có tên* (Sao băng, Phản công, Liên hoàn trảo, Bổ núi: cách nối + được gì), *Cách thủ* (đỡ / nhảy / né + bảng khắc chế). Số liệu lấy thẳng từ luật trận nên chỉnh luật là sổ tự đổi.
    - Chiêu vẽ hình có nút **Luyện vẽ**: mẫu hình to giữa màn (chấm xanh lá = chỗ bắt đầu, chấm vàng chạy theo chiều vẽ), vẽ ở đâu cũng được; chấm bằng đúng bộ nhận hình của trận ("nhận ra" ở đây = trận thật nhận ra) → ★☆☆–★★★ theo độ giống, sai thì nói vì sao (nét thẳng quá thành vuốt, chỉ chạm chưa vẽ, vẽ chậm quá 2 giây, vẽ nhỏ quá, giống hình khác của hệ). Nút **Ẩn mẫu**: tự vẽ theo trí nhớ. Đếm "Đúng x/y · liền n lần". Luyện được cả chiêu chưa mở (để nhớ trước). Luyện vẽ không tính vào học chiêu.
    - Sân tập: mỗi lần vẽ bài chiêu hệ / Tuyệt chiêu được chấm sao + lời khuyên như trên. Trận thật: vẽ sát mẫu (3 sao) hiện "Vẽ đẹp! ★★★" trên đầu bé.
    - **Độ thuần thục** (chỉ đòn vẽ hình, lưu theo bé): mỗi lần bạn tự vẽ ra chiêu trong trận (mọi kiểu trận, bé tự đánh không tính), độ thuần thục nhích 15% về phía độ đẹp nét vẽ (hệ số 0,85 → 0, 1,3 → 1). Sao: đã thuộc = 1 sao, từ 0,4 = 2 sao, từ 0,7 = 3 sao (khoảng 10 lần vẽ đẹp liền). Chỉ để bạn thấy mình dạy bé tới đâu — không đổi luật trận (mạnh yếu vẫn theo từng nét vẽ).
  - **Bé tự đánh học đòn mới (16.4, `CombatLearning` + `Brain`):** bé ghi riêng lúc bạn né / nhảy (trước chỉ có đỡ), bạn có hay né sát đòn (né đẹp) không, nhảy xong có hay bổ xuống không (bị húc kéo xuống thì không tính). Bé tự đánh: thấy đòn tới thì thủ theo tỉ lệ bạn hay đỡ / né / nhảy (mới chưa học: đỡ 36%, né 7%, nhảy 2% — cộng lại như trước), canh né đẹp nếu bạn hay vậy; xem bạn đánh từ 5 trận ("thành thạo" từ 10) thì biết không né Tuyệt chiêu / Xoáy nước, không nhảy tránh đòn bắt được trên không (húc...), không đỡ đòn phá thế đỡ — bé mới thì cứ làm như bạn. Nhảy xong bổ xuống theo thói quen của bạn; lúc rảnh thỉnh thoảng nhảy vào tấn công (bạn hay làm thì bé hay làm, hăng thì hay hơn); né đẹp / bổ xuống trúng thì đánh tiếp ngay (Phản công / Sao băng; bé xem càng nhiều càng hay nhớ, 30% → 90%). Sổ tay ▸ Bộ não ghi thêm "né X%, nhảy Y%", trận bé nhớ ghi thêm số lần né, né đẹp, đòn có tên.
  - **Cân bằng (16.4):** máu trong trận ×2,65 (từ ×2,5). Tuyệt chiêu cấp 2: Đại hồng thủy hồi 14% máu (từ 18%), sức 3,4 (từ 3,5); Mưa thiên thạch mỗi đòn 1,45 (từ 1,3), đốt 0,25 (từ 0,2). Giao thức mạng lên 4 (bản game cũ được báo cập nhật).
  - Nhịp trận đo bằng bot (`Tools/BattleBalance`, 200 trận / cặp): Child Thường vs Thường 24,9 giây, Adult Thường vs Khó 28,5 giây (mục tiêu 25–30). 5 hệ đấu vòng tròn (240–300 trận mỗi ô): trung bình mỗi hệ Child 44,8–51,5%, Teen 48–55%, Adult 47,6–52,4%, Ultimate 46,8–53,5% (trước khi chỉnh Tuyệt chiêu cấp 2: Nước 55,9%, Lửa 44,6%).
- **G43 · *(Đã xoá 15/12/2026, thay bằng G51.)* Đi dạo khám phá bằng mắt bé (Phase 17, `WalkMap` + `WalkSimulation` + `WalkService`, màn `WalkScene` / `WalkWorld` / `WalkHud`).** Bạn góp ý: "màn hình đi dạo làm dạng bản đồ góc nhìn thứ nhất đi khám phá nhiều hơn".
  - **Bản đồ:** mỗi nơi 1 khu đất 64 × 64 m, CỐ ĐỊNH theo nơi (lần sau tới vẫn đúng chỗ cũ), rừng / vách đá dày quanh mép che chân trời. Có nước theo kiểu nơi (ao; Hồ Sương: hồ lớn giữa bản đồ + cầu gỗ bắc ngang hướng Nam–Bắc + bến thuyền chìa ra hồ; Suối Nước Nóng: suối nóng bốc hơi; Hang Pha Lê: hồ ngầm phát sáng). Đường mòn nối chỗ xuất phát với 6 điểm mốc (cây khung ngắn nhất + 1 đường vòng), cây không mọc trên đường mòn nên điểm mốc nào cũng đi tới được (có test). Cây / đá / bụi / nấm / trúc / lau / pha lê / măng đá rải theo kiểu từng nơi, mọc thành cụm.
  - **6 điểm mốc mỗi nơi** (1 cái là nhà bạn nhỏ): Đồi Cỏ Gió — Cối xay gió, Cây sồi già, Hang Thỏ Bông, Tảng đá hình mèo, Đồi bồ công anh, Xích đu gỗ · Rừng Nấm — Nấm khổng lồ, Vòng nấm tiên, Hốc cây của Sóc Nâu, Thân cây phủ rêu, Giếng đá cổ, Đèn đá rêu phong · Hồ Sương — Cầu gỗ qua hồ, Bến thuyền gỗ, Tổ của Vịt Con, Đầm sen, Cây liễu rủ, Guồng nước · Suối Nước Nóng — Suối lớn bốc hơi, Mạch nước phun, Bồn tắm của Khỉ Tuyết, Cổng gỗ đỏ, Tháp đá xếp, Rừng trúc · Hang Pha Lê — Pha lê khổng lồ, Hồ ngầm phát sáng, Tổ Đom Đóm Pha Lê, Cột đá nhũ, Vòm pha lê, Vách đá có tranh. Tới cách mép điểm mốc 2,5 m là tìm thấy: +6 + 2 × số thứ tự nơi Coin (1 lần), 1 dòng kỷ niệm, nhật ký hôm đó kể lại.
  - **Sương mù khám phá:** ô 2 m, bé đi tới đâu tan quanh đó 5 m, lưu lại (bé mất thì về 0). % khám phá = ô đã tan / ô khám phá được (ô trong tầm của chỗ bé đi tới được, nên 100% luôn đạt được). Mốc 25% / 50% / 75% / hết: +10 / 15 / 20 / 40 Coin (mỗi mốc 1 lần), hết 1 nơi có kỷ niệm "khám phá hết ...".
  - **Điều khiển:** kéo lên = đi (3 m/giây), kéo ngang = xoay (tối đa 120°/giây, êm ở giữa, gắt dần ra mép), kéo xuống = lùi (45% tốc độ). Chạm 1 món đồ / bướm / bạn nhỏ / chỗ trên đất = bé tự tìm đường (A* trên lưới 0,5 m, kéo thẳng đường, vòng qua cây, qua cầu) rồi đi tới, có chấm chỉ đường; chạm xuống nước thì đi tới bờ gần nhất; kéo cần điều khiển là thôi tự đi. Đi đụng cây / mép: camera rung + tiếng "bịch". Bản đồ nhỏ (chạm = bản đồ to, tạm dừng giờ, chọn điểm mốc đã biết để bé tự đi tới). La bàn trên cùng: B / Đ / N / T, "?" = điểm mốc chưa biết trong 16 m, ★ = điểm mốc đã biết gần đây, ♥ = bạn nhỏ. Gợi ý "Bên trái có gì đó lạ lạ... (12 m)".
  - **Mắt bé:** camera ở tầm mắt bé (theo chiều cao đầu bé từng giai đoạn, 0,4–1,25 m), nhún + lắc nhẹ theo bước, cúi xuống khi đánh hơi, 2 chân trước của bé (màu lông + màu bàn chân theo DNA) bước so le / bới đất / giơ lên khi vui; nhặt đồ thì đồ bay vào miệng; tim bay trước mặt. Nút **Nhìn bé** lùi camera ra sau lưng để ngắm bé đi (về nhà tự lùi ra). Tiếng bước chân theo nhịp (trên cầu gỗ cao hơn).
  - **Đồ + bạn nhỏ:** đồ mọc quanh bé 4–18 m (65% ở phía trước mặt cho nhìn thấy), tối đa 12 món, 4,5 giây mọc 1 món, xa bé hơn 30 m thì tan. Coin rơi 1–3 + (0 / 1 / 1 / 2 / 2 theo nơi), chỗ đánh hơi 2–5 + như vậy. 3 chú bướm bay quanh bé. Bạn nhỏ: 75% lượt đang ở nhà (lang thang quanh điểm mốc nhà mình 3,5 m), thấy từ 12 m, tới 1,4 m là chào (+3 Coin), chào xong đi cùng bé 25 giây (chếch phía trước bên phải để nhìn bằng mắt bé vẫn thấy) rồi về nhà.
  - 1 lượt 150 giây (bé thấm mệt), −7 năng lượng −5 no, +0,03 Tốc độ mỗi mét, vui +12 (về sớm hơn 40 giây thì ít hơn). Mỗi ngày vẫn 3 lượt.
  - **Ánh sáng theo nơi:** Rừng Nấm tối dịu, sương xanh gần; Hồ Sương sương mờ; Suối Nước Nóng hơi nước; Hang Pha Lê gần như tối hẳn — pha lê / nấm / hồ ngầm tự sáng + đèn nhỏ đi theo bé. Về vườn trả lại đúng ánh sáng / sương / camera của vườn.
  - **Cân bằng (bot khám phá, Phase 17):** lượt đầu ở 5 nơi trung bình 32 món (gồm điểm mốc), 28 Coin không tính khám phá, 5,8 / 6 điểm mốc, khám phá 58%, đi 400 m, gặp bạn 17 / 24 lượt. Riêng Đồi Cỏ Gió: 26 món, 18 Coin, 10 hoa, 5 hạt (Coin mỗi phút ít hơn bãi cỏ cũ, bù bằng thưởng điểm mốc + mốc khám phá 1 lần). Người chơi thật la cà hơn bot nên thường cần 2–4 lượt mới khám phá hết 1 nơi.
  - **Máy:** cảnh dựng bằng code, gộp thành ít mesh theo ô 16 m + theo màu (`MeshBatch`, ≤ 60.000 đỉnh / mesh), hình cầu / trụ / nón ít đỉnh, cây ở viền xa ít đỉnh hơn + không đổ bóng, sương che xa, camera nhìn xa 60 m; mesh xóa khi về vườn.

- **G44 · Giao diện đẹp hẳn + hướng dẫn người mới + AI tự tải (Phase 18).** Bạn góp ý: "làm lại UI, các HUD đẹp hơn, hiện tại nhìn trông giống demo... AI model tự động tải luôn... làm kịch bản hướng dẫn người dùng mới, step by step... làm đẹp hơn giao diện đánh PvP / tập".
  - **Bộ giao diện chung (màu, font, icon nay theo G77)** (`Core/Unity/UiKit.cs`, `UiSprites.cs`, `UiIcons.cs`): 2 font tròn đủ dấu tiếng Việt (Nunito cho chữ, Baloo 2 cho tiêu đề, giấy phép OFL — `Docs/FONT_LICENSES.md`), thẻ giấy bo góc có bóng đổ + nảy khi hiện, nút kẹo (mặt bên đậm, lún khi bấm, tiếng "tách"), chip, thanh có vệt hụt chạy chậm, 39 icon vẽ bằng hàm khoảng cách (không cần file ảnh), vùng an toàn (tai thỏ / thanh vuốt), khung 1080 × 1920 giữ đủ chiều ngang trên điện thoại dài. Màu: giấy kem `#FFF7EA`, chữ mận `#3B2F3A`, 8 màu kẹo (san hô, trời, bạc hà, nắng, nho, ngọc, hồng, đá). Mọi thẻ / HUD dựng bằng code từ bộ này: đổi màu / font 1 chỗ là đổi cả game, sau này chỉ cần thay model thú.
  - **Vườn:** thanh nhỏ trên cùng — chip tên bé + giai đoạn + tình thân (chạm = sổ tay), Coin đếm chạy (chạm = quầy hàng), hòm thư có chấm đỏ khi có quà / nhiệm vụ xong, chip tiến độ tải bộ não AI. Không có thanh chỉ số: bé tự cho biết bằng hình (giữ nguyên ý tưởng gốc).
  - **Màn đấu (PvP / sân tập / đấu tập / thám hiểm):** thẻ kính trên (đối thủ) / dưới (bé) có huy hiệu hệ — Lửa = ngọn lửa cam, Nước = giọt xanh, Ánh Sáng = mặt trời vàng, Thép = khiên ngọc, Bóng Tối = trăng tím, không hệ = dấu chân xanh lá; máu có vệt hụt; Nộ + chữ "NỘ ĐẦY"; đồng hồ tròn (đỏ + nảy dưới 10 giây); vạch hồi chiêu. Vào trận: màn VS 2,3 giây (2 thẻ trượt vào + chữ VS vàng). Vòng gồng lực liền quanh ngón tay. Thẻ kết quả: dải màu + huy chương (thắng = xanh lá + cúp vàng, thua = hồng + tim, hòa = xanh trời, buổi tập = tím + sao), tới 3 nút. Tìm thấy đối thủ PvP: thẻ 1,4 giây (bậc, Elo, lực chiến) rồi vào màn VS.
  - **Săn quái** (từ G75; lá bùa từ G78): 5 lá bùa ở đáy (số giây hồi, số ấn đang chờ), thanh Mực, thanh Bão nét + nút BÃO NÉT!, nút Tự đánh nhỏ dưới nút Bỏ cuộc. **Đi dạo:** la bàn kính, chip đồ nhặt + chip khám phá, bản đồ nhỏ bo góc (chạm = bản đồ to), thanh sức bé.
  - **Hướng dẫn người mới** (`TutorialService`, 15 bước, lần đầu vào vườn): Chào → Đặt tên bé → Chạm đất cho bé chạy tới → Vuốt ve → Cho ăn (kéo táo ở khay thả lên bé) → Tắm (kéo bé thả xuống hồ) → Ổ ngủ → Coin → Quầy hàng → Hòm thư → Sổ tay → Vườn rau → Sân tập → Ra ngoài (đi dạo / săn quái / đấu trường) → Quà.
    - Bước giới thiệu: tối màn + lỗ sáng tròn ở chỗ đang nói + nút Tiếp. Bước làm thử: màn chỉ hơi tối, không chặn chạm, bàn tay diễn cử chỉ (chạm / xoa qua lại / kéo thả), bạn làm thật thì tự qua; 25 giây chưa làm được thì hiện nút Tiếp (không kẹt, vd bé ốm không chịu tắm). Camera lia tới chỗ đang nói. Việc của bước sau làm trước rồi thì tới bước đó tự qua.
    - Lưu bước đang làm (tắt game mở lại làm tiếp). Bỏ qua được (hỏi lại 1 lần). Cài đặt ▸ Xem lại hướng dẫn = học lại từ đầu. Quà đi hết: **+60 Coin, 1 lần**. Người chơi cũ (đã từng thấy mẹo lẻ) không bị hướng dẫn. Trong lúc hướng dẫn, mẹo lẻ tạm nghỉ; xong thì mẹo cùng nội dung (đi lại, vuốt ve, dắt, ăn, tắm, ngủ, quầy hàng, hòm thư, sổ tay, vườn rau, sân tập, thám hiểm, đi dạo, đấu trường) coi như đã xem.
  - **Thẻ cách chơi** (lần đầu vào mỗi màn, 1 lần): sân tập (bóng mờ, 10 chấm, đỡ đòn hình nộm, nút Xong), đấu tập / thám hiểm (chạm, giữ rồi thả, vuốt lên, vuốt xuống, vuốt ngang, vẽ hình), săn quái (kéo, thả tay, 3 nút chiêu, hạ hết đợt), đi dạo (kéo lên / xuống, kéo ngang, chạm, la bàn, bản đồ). Màn chờ tới khi bấm "Vào thôi!". PvP không có thẻ này (trận chạy theo máy chủ, không dừng được).
  - **AI tự tải** (`ModelAutoFetch`, không cần bấm): vào game 6 giây + có Wi-Fi + bản build có bộ chạy AI + máy đủ RAM + chưa tắt bộ não AI → tự tải model (tải tiếp từ chỗ dừng). Rời Wi-Fi giữa chừng: tạm dừng, có Wi-Fi lại tải tiếp. 4G / 5G: mặc định không tải, cho phép ở hòm thư. Lỗi: tự thử lại sau 20 giây, 1 phút, 3 phút, 10 phút, rồi 10 phút 1 lần (tự tải lỗi thì không báo; chính bạn bấm tải mà lỗi thì báo). Tải xong: tự bật + báo 1 dòng. Hòm thư ▸ Bộ não AI chỉ còn: trạng thái, bật / tắt, tải bằng 4G / 5G, thử tải lại ngay, xóa phần tải dở / xóa model (không có đổi model).

- **G45 · Hệ loài thú Gen 1 (Phase 19, `Pet/Species/*`, `Battle/SpeciesSkills`, `Pet/View/SpeciesModel` + `SpeciesAvatar`, `Battle/View/SpeciesArmor`; tài liệu model: `Docs/SPECIES_SPEC.md`).** Bạn góp ý: "chuẩn bị 1 loạt model thú cho gen 1... mỗi loài nhiều DNA, biến thể... mỗi thú có cách đánh, hành vi đánh, skill khác nhau... chỉ số thể hiện lên giao diện thú... phòng thủ hiện giáp bám người... di chuyển, cách ăn, tập tính riêng... gen sẵn 5 bộ model để test".
  - **12 loài × 6 biến thể:** Mèo, Chó, Hổ, Cáo, Thỏ, Gấu, Gà, Chim sẻ, Đại bàng, Rắn, Rùa, Rồng (huyền thoại, ~1% trứng nở). Biến thể: thường (lớn lên theo cách tập) + 4–5 biến thể có hệ cố định (Mèo Đuôi Lửa, Husky Tuyết, Hổ Trắng, Thỏ Kỳ Lân, Gà Phượng, Tam Đầu Ưng, Rắn Độc Tím, Mãng Xà Hai Đầu, Rùa Pha Lê, Rồng Nước, Song Long...). Đủ bảng ở `Docs/SPECIES_SPEC.md` mục 8.
  - **DNA v2** `PF-XXXX-XXXX-XXXX-XXXX` (mã cũ đọc thành Mèo): thêm gene Loài, Biến thể, Miệng, Màu nhấn, Mặt, Cánh, Cỡ người; gene cũ được mỗi loài hiểu theo kiểu riêng (tai → mào chim / mang rắn / gai mai). Trứng: 50% giữ dòng bố mẹ.
  - **Bản vẽ kỹ thuật** (`SpeciesBlueprint`): xương chuẩn + bộ phận khối + bảng màu + dáng theo chỉ số (Muscle / Bulk / Slim) + giai đoạn (bé đầu to, nét dữ mờ). Cùng 1 bản vẽ: dựng thú trong game, ảnh xem trước, FBX khuôn cho model đẹp sau này (đúng tên xương là chạy).
  - **Hành vi theo loài:** đi 4 chân / lắc lư (gấu) / nhảy cóc (thỏ) / lạch bạch gật cổ (gà) / bay lượn, đứng lâu thì đáp (chim, đại bàng, rồng) / trườn uốn sóng (rắn) / bò thò đầu (rùa); ăn theo kiểu (nhai, liếm, gặm, mổ, nuốt chửng, xé); ngủ theo dáng (nằm co, rúc đầu, cuộn tròn, rụt mai); 25 tập tính rảnh (liếm lông, vươn vai, đào đất, hú, mổ đất, rỉa lông, gáy, hót, xòe cánh, thè lưỡi, cuộn mình, rụt cổ, phơi nắng, phả khói...).
  - **Trận theo loài:** hệ số chỉ số loài nhân trong trận; tốc độ có giá trị (hồi chiêu theo SPD); đòn cơ bản đổi tên + kiểu (Cào đôi, Mổ liên hoàn, Đá hậu, Siết, Xoay mai...), nhiều nhát, độc / chảy máu / băng giá, choáng, mai rùa chặn + dội đòn, chim bay né. Hình: động tác tay chân theo kiểu đòn, giáp bám người theo kiểu thủ + giai đoạn + hệ (thay vòng khiên tròn), hiệu ứng trạng thái trên đối thủ. Cân bằng: 11 loài thường 49–50,5%, Rồng ~53% (`Tools/BattleBalance` species / tune).
- **G46 · Loài × Hệ: 60 dạng, bộ chiêu riêng, model da bọc xương, chuyển động + tập tính riêng (Phase 20, `Pet/Species/SpeciesForms`, `Battle/FormSkills`, `Pet/Sculpt/*`, `Pet/Motion/*`, `Garden/HabitService`; tài liệu: `Docs/SPECIES_SPEC.md` mục 8–12).** Bạn góp ý: "mỗi thú có bộ xương chuyển động, tập tính riêng, cách đánh riêng... tùy quá trình tiến hóa sẽ thành nhiều hệ riêng => kĩ năng phụ thuộc vào hệ... Mèo + Lửa thì là bộ kĩ năng của mèo và lửa... lúc ở vườn thì tùy tập tính từng loài mà làm nhiều tương tác hơn... thỉnh thoảng dùng kĩ năng của mình". Bạn chốt: "12 loài, đẹp 5 trước".
  - **Hệ do tiến hóa quyết định** (cách tập + gene ẩn + điểm chăm sóc), không còn do biến thể. Biến thể = kiểu lông / dòng máu lúc bé (Mèo Mướp, Tam Thể, Xiêm, Mun, Tuyết, Linh Miêu; Hổ Răng Kiếm; Rắn Cạp Nia; Song Long...). 12 loài × 5 hệ = **60 dạng**, mỗi dạng 1 tên (Mèo Hỏa Ngục, Hổ Băng Sơn, Chim Thiên Quang, Rắn Thạch Nhãn, Rồng Hư Không...), 1 bảng màu + nét riêng hiện dần từ Teen, đủ từ Adult.
  - **Bộ chiêu riêng từng dạng:** 25 bộ thiết kế tay cho 5 loài đã làm đẹp (3 chiêu hệ mở lúc Child / Teen / Adult + Tuyệt chiêu 2 cấp + thế thủ hệ), mỗi chiêu có kiểu hình, dáng tung chiêu, hiệu ứng (bỏng, chậm, choáng kiểu hóa đá / đóng băng / bị siết / chói mắt, độc, chảy máu, giáp, hút máu...). Mèo Lửa chỉ dùng bộ của Mèo Lửa. 7 loài còn lại tạm dùng bộ chung của hệ. Cân bằng (`Tools/BattleBalance` forms / forms-tune): dạng thường thắng 48–52%, Rồng 53–57%.
  - **Model da bọc xương** cho Mèo, Hổ, Chim, Rắn, Rồng: thân liền 1 lưới (khối SDF hòa trộn → Surface Nets), bộ xương riêng từng loài, tô màu theo vùng (vằn, đốm, khoang, vảy, nham thạch, giáp thép, vân phát sáng), mắt to long lanh. Bé (Baby / Child) đầu to, chân ngắn; lớn lên theo dạng hệ.
  - **Chuyển động riêng** (C# thuần, IK bàn chân bám đất): mèo đi 4 nhịp / chạy nảy / rình / lắc mông vồ / cào / ngồi liếm chân; hổ nặng, rình bò sát đất; chim nhảy cóc, đầu giật, vỗ cánh bay; rắn trườn sóng, ngẩng hổ mang, rụt chữ S phóng, cuộn tròn; rồng đi nặng, bay vỗ cánh màng, hít vào rồi phun, đứng dậy đập xuống. Hiệu ứng chiêu theo loài + choáng theo kiểu.
  - **Tập tính vườn + khoe kỹ năng:** bé rảnh thì thỉnh thoảng làm tập tính của loài (mèo đuổi bướm, hổ rình chiếc lá, cào cây, chim bay quanh cây / đậu cành hót, rắn phơi nắng / cuộn dưới bóng cây, rồng bay vòng trên vườn, mèo / chó / cáo / hổ / gấu ra bờ suối hoặc bờ ao sen khều vọc nước) hoặc khoe 1 chiêu đã mở của dạng mình (cào lửa vào chiếc lá, phun lửa lên trời, nhìn hóa đá chiếc lá). Chọn theo tính nết bộ não (ham chơi, tò mò, gan dạ, hiếu thắng, lười), giờ, trời mưa, sức khỏe; giãn cách 30 giây / 2 phút. Lần đầu khoe kỹ năng ghi sổ kỷ niệm.
- **G47 · Vườn 3D thật: địa hình cao thấp, hồ sâu, cảnh vật dựng bằng code, ô model ngoài, tắm thật (Phase 21, `Garden/Terrain/*`, `Garden/Scenery/*`, `Garden/BathRules`, `Garden/View/GardenScenery` + `SceneryUnity` + `PondBathView`; tài liệu model: `Docs/GARDEN_SPEC.md`).** Bạn góp ý: "làm lại cảnh vật khu vườn đẹp hơn. Mọi model về nền, cỏ, cây, nhà, cảnh này nọ trong 3D hơn. Đẹp hơn, thật hơn, sau này tôi cũng dùng tool gen ra model cho các cảnh vật này. Vườn cũng phải có độ cao độ sâu rõ ràng, ví dụ hồ nước phải sâu. Thú xuống tắm thật hơn".
  - **Địa hình** (C# thuần, tất định; NavMesh, chạm đất, camera, mọi đồ trong vườn đều đọc cùng 1 địa hình): sân sau cao **0,7 m** hình chữ U có dốc thoải lên, đồi tưởng niệm cao thêm 0,4 m, lối mòn, chỗ san phẳng dưới từng món đồ, đồi núi ngoài rào (cao ~18 m, xa tới 115 m). Mặt đất trộn cỏ / lối mòn / đất / cát / đá / bùn, cỏ xanh mướt gần nước, khô nhạt chỗ cao.
  - **Hồ sâu:** bờ uốn lượn, giữa hồ sâu **1,3 m** (mặt nước thấp hơn mặt vườn 0,22 m); bãi cát thoai thoải ở phía giữa vườn (chỗ bé lội xuống), bờ đá dốc phía sau; suối nhỏ chảy ra từ sườn đồi tưởng niệm, đổ thác qua mép sân sau (vách đá ~0,7 m) xuống hồ. Nước trong: nông xanh ngọc, sâu xanh thẫm, thấy đáy (vân nắng gợn dưới nước) + thân bé chìm dưới nước, phản chiếu màu trời, lấp lánh nắng, bọt sát bờ / chân thác, gợn sóng tròn quanh bé. Lòng hồ nằm ngoài NavMesh: bé chỉ xuống hồ lúc tắm.
  - **Cảnh vật dựng bằng code** (SceneryKit, bố trí tất định, máy nào cũng như nhau): 6 loại cây trong vườn (sồi, táo, bạch dương, thông, anh đào, liễu) + rừng xa 2 loại, bụi tròn / bụi hoa, đá 3 cỡ + đá lát, 5 loại hoa, lau sậy, lá súng, nấm, rào gỗ + cổng, nhà gỗ quầy bánh, núi + mây, thảm cỏ. 6 shader URP: mặt đất, gỗ / đá / mái, lá (nắng xuyên lá), cỏ + hoa (lay theo gió, dạt ra quanh bé), nước, trời + mây theo giờ. Cửa sổ + đèn lồng sáng dần khi tối, chim đậu đúng cành; quả bóng rơi xuống hồ thì nổi, tõm nước rồi trôi dần vào bãi tắm cho bé ra nhặt.
  - *(23/12/2026: phần nhìn của vườn làm lại, xem **G64**.)*
  - **Ô model ngoài cho tool AI:** cảnh vật chia **34 ô**. Thả 1 FBX đúng tên ô vào `Resources/Garden/Models/` là game dùng ở mọi chỗ ô đó xuất hiện (thêm tới 4 kiểu `_2.._4`), tự đặt lên mặt đất, xoay, co giãn, gộp lô vẽ; tự soát cỡ / gốc / số tam giác (nhận tới 1,5 lần ngân sách, báo ở bảng DEV + Console), tự sửa gốc lệch (cây nghiêng không bị kéo lệch thân), đổi vật liệu `PawAI_Solid / Foliage / Grass / Glow` sang vật liệu game. Có FBX khuôn đúng lưới bản code + ảnh tham chiếu + lệnh Blender `fit` đưa model tool AI về chuẩn (dựng đứng, co cỡ, đặt gốc, xoay cửa nhà, giảm tam giác, đặt mốc chim đậu / đèn lồng, nhúng texture). Địa hình + mặt nước vẫn do code dựng (không thay bằng file).
  - **Tắm thật theo loài** (`BathRules`, C# thuần): bé lội xuống theo bãi cát, thân chìm theo độ sâu thật của hồ, rồi tắm theo kiểu loài — mèo / cáo / thỏ nhúng chân rụt rè rồi lên ("Ư... nước lạnh quá, chỉ nhúng chân thôi!"); gà / chim sẻ / đại bàng đứng chỗ nông xòe cánh té nước; chó / gấu lội ngập bụng nhảy té nước; hổ / rắn / rùa bơi 1 vòng chỗ sâu, chỉ ló đầu, chân quạt nước, đuôi duỗi làm bánh lái; rồng lội sâu ngâm mình rồi phun nước lên trời. Sau đó lội lên, lắc mình văng nước, đứng chải lông trên bờ. 1 lần tắm **9 giây** (trước 2,6 giây).
  - **Lông ướt:** ướt tới đúng mực nước (lội tới bụng thì chỉ ướt chân + bụng), sẫm màu, bóng nước, lông xẹp, nhỏ giọt; lắc mình bớt 40%, tự khô trong ~70 giây. Bị gọi giữa chừng (chạm bé, bảo bé đi chỗ khác) thì lội nhanh lên bờ. Luật tắm (bé sạch + vui lên bao nhiêu) không đổi; câu "thơm tho" để tới lúc bé lên bờ lắc mình xong.
  - **Đường lui:** thiếu shader vườn hoặc bảng DEV bật "Vườn khối cũ" → vườn phẳng kiểu cũ + tắm tại chỗ như trước.

- **G48 · Nhịp lớn mấy ngày đầu (Phase 23, `Docs/PACING_PROPOSAL.md` mục 10, `EvolutionService` + `Garden/GrowthService` + `EvolutionConfig`).** Bạn chốt: "Child: trong 3 ngày / Teen: từ D3 / Adult: từ D7 / Ultimate: từ D15 ... có thể tăng tốc dựa vào việc chăm sóc, cho ăn, đi đánh quái", rồi "Giữ 1/3, sửa code".
  - **Giờ lớn:** mỗi giờ thật cộng giờ lớn theo sức khỏe (khỏe ×1, mệt ×0,5, ốm / nguy kịch ×0). Ngưỡng: Child 24 · Teen 72 · Adult 168 · Ultimate 360 giờ lớn (D1 / D3 / D7 / D15 nếu bé khỏe).
  - **Tăng tốc:** cho ăn, trái cây, món nấu, tắm, ngủ ổ, vuốt ve (cách nhau), đồ chơi, điều ước, đi dạo, thắng săn quái (lần đầu thêm), tập, học chiêu, nhiệm vụ ngày, xong hướng dẫn: mỗi việc cộng vài phút (tắm và ngủ có khoảng chờ, xem G101). Tối đa **8 giờ lớn thưởng / ngày** (= nhanh nhất 1/3): Child sớm nhất ~18 giờ, Teen ~2,3 ngày, Adult ~5,3 ngày, Ultimate ~11,3 ngày. Ốm không được thưởng. PvP không cộng.
  - **Lễ tiến hóa:** đủ giờ lớn thì vòng phép sáng nhẹ hiện dưới chân bé (từ 26/12 không còn kén / quả cầu, xem G86), báo "Kem đủ lớn rồi! Chạm vào bé…"; chạm bé mới lớn (`EvolveOnTap`). Ultimate: 1 sao mỗi 96 giờ lớn, tối đa 5 (chỉ là hình).
  - **Quà mỗi giai đoạn** (Coin tính lại 26/12)**:** Child 20 Coin · Teen 40 Coin + 2 hạt việt quất · Adult 70 Coin + 1 đồ trang trí theo hệ (Nước, Thép cối xay gió, còn lại dây đèn lồng; ghế gỗ và vòm hồng vườn nào cũng có sẵn nên không tặng) · Ultimate 200 Coin + vương miện (đã có thì đổi ra Coin; 22/12 phụ kiện đang ẩn: +120 Coin thay vương miện). Thẻ mừng báo giai đoạn sau còn bao lâu.
  - **Lưới an toàn người mới:** 72 giờ đầu nhu cầu hao ×0,75; thuốc đầu tiên miễn phí; bé mất khi vắng nhà thì trứng nở ngay khi quay lại; chuỗi điểm danh lỡ ngày chỉ lùi 1 bậc mỗi ngày (không về 0); ngày 7 chuỗi = 150 Coin.
  - **Mở đầu bằng trứng nở:** người chơi mới chọn 1 trong 4 mẫu mèo (từ 26/12, G88) rồi thấy quả trứng trên ổ, chạm 3 lần cho trứng nở (ô model `Prop_Egg`, chưa có thì trứng dựng bằng code). Hướng dẫn còn 8 bước: Nở trứng → Chào → Đặt tên → Đi lại → Vuốt ve → Cho ăn → Tắm → Trồng cây → Xong (+Coin và 1 giờ lớn). Nhịp chờ giữa các bước: xem G97.
  - **HUD:** chip tên bé ghi "Teen · lớn sau ~2 ngày" (hoặc "chạm bé để lớn!") và thanh vòng lớn mảnh; chữ "+5 phút lớn" bay lên trên đầu bé; chạm trần thưởng thì báo 1 lần / ngày.
  - **Thông báo tuần đầu:** tối đa 2 / ngày trong 7 ngày đầu, ưu tiên "Kem sắp lớn rồi!" (khi đủ giờ lớn mà chưa chạm kén). Hỏi quyền thông báo 20 giây sau khi xong hướng dẫn (trước 90 giây).
  - **PvP mở từ Teen** (`RankConfig.PvpMinStage`); trước đó chỉ đấu hình nộm.
  - **Chưa làm:** phụ kiện riêng ngày 7 điểm danh (cần model).
  - File lưu phiên bản 12: save cũ đổi tuổi ra giờ lớn, không tặng thuốc miễn phí.
- **G49 · Bộ não 2 lớp giống thú thật: phản xạ + trí nhớ tạm thời, cảm giác thích / ghét, thói quen riêng, LLM chọn tâm trạng, nhật ký kể cảm xúc (Phase 24, `Pet/Brain/Recall.cs` + `Garden/InstinctService.cs` + `PetBrain.Instinct`).** Bạn góp ý: "Bé có bộ não suy nghĩ LLM và bộ phản ứng bằng trí nhớ tạm thời... Làm như thú thật. Ghi nhớ và có thói quen riêng"; "giữ phần nhật ký suy nghĩ hàng ngày của bé... dễ thương hơn, do LLM ghi tùy vào tính cách của bé... hiểu được bé cảm nhận thế nào". Nền là G36–G39 (giữ nguyên).
  - **Nét riêng mỗi bé** (gieo 1 lần từ DNA + tính cách, máy nào cũng ra như nhau): giờ sinh học (cú đêm / dậy sớm), thích gần người, dè dặt, hay liếm lông, thích nếp quen, hiếu động, thích nước, mê ngủ, chỗ ngủ ưa (bãi cỏ hoặc ghế gỗ, G85). Bé nhút nhát dè dặt hơn, bé nóng tính / ham chơi hiếu động hơn. Khẩu vị từng món cũng theo DNA: có bé mê cà rốt, có bé chê.
  - **Trí nhớ tạm thời** (tối đa 24 việc, giữ 6 giờ): mỗi việc phai theo chu kỳ bán rã riêng: bị gọi / chạm lúc ngủ 2 phút, vuốt ve / bế 4 phút, chơi / bạn tới 8 phút, bị đánh thức / bị bỏ mặc 10 phút, mưa 12 phút, ăn / tắm 15 phút, thắng thua 20 phút. Vuốt dồn trong 20 giây gộp làm 1. Gộp lại thành "bé đang vui / khó chịu cỡ nào".
  - **Phản xạ (không bao giờ chờ LLM)**, theo thứ tự: vừa bị đánh thức (90 giây) → dỗi, bỏ ra xa liếm lông, "Đang ngủ ngon mà..."; vuốt quá tay (bé ít bám người chịu ~4 lượt, bé bám người chịu ~12) → bỏ đi; trời mưa mà bé ghét nước → chạy về trú gần ổ; **bạn vừa vào vườn (90 giây)** → bé tin bạn thì chạy ra đón trước mặt bạn rồi đứng nhìn, bé dè dặt thì đứng xa nhìn; bạn bỏ mặc 5 phút → lại gần ngồi nhìn (bé thích gần người).
  - **Rảnh thì tự chọn việc** theo điểm: ngủ (mệt), ra chòi ăn ngóng (đói), ra hồ (thích nước, trời không mưa), ra vườn rau, liếm lông, ngồi nhìn bạn, dỗi; × tâm trạng hiện tại × thói quen. Mỗi việc có hồi chiêu nên bé không lặp mãi 1 việc. Không chọn gì thì về luật cũ G36–G39 (đói về chòi ăn, mệt về ổ, thói quen bạn, lang thang).
  - **Cảm giác thích / ghét (trí nhớ dài hạn):** mỗi lần gặp lại cùng 1 thứ (bạn, tắm, bị đánh thức, vuốt ve, từng món ăn, hồ, chòi ăn, mưa) bé học thêm 1 chút, càng gặp nhiều càng khó đổi (1 lần dễ chịu không xóa được 10 lần sợ). Mỗi ngày phai dần, cảm giác đã chắc phai chậm; nhạt dưới 0,05 thì quên hẳn (trừ cảm giác về bạn). Cảm giác đã chắc (gặp ≥ 4 lần, mạnh ≥ 0,35) thành 1 dòng ký ức cho LLM đọc ("Mình sợ tắm lắm", "Mình mê cà rốt") và vào nhật ký hôm đó.
  - **Thói quen riêng của bé** (khác "thói quen của bạn" ở G36): lúc nào (sáng sớm / trưa / chiều / tối / đêm, ăn xong, tắm xong, chơi xong, bạn ở đây, trời mưa) → làm gì. Lặp lại cách nhau từ 10 phút mới tính; bé thích nếp quen thành nếp nhanh hơn + nhớ nếp lâu hơn; bỏ không làm thì mỗi ngày nhạt dần. Ví dụ: bạn cho ăn lúc 6 giờ tối vài ngày → "Cứ buổi tối là mình ra chòi ăn ngóng bạn", tới giờ bé tự ra chòi ăn ngồi nhìn bạn. Bé hay được cho ngủ sau ăn → "Mình quen ngủ một giấc lúc ăn xong". Nếp đã chắc (≥ 0,45) vào ký ức + hồ sơ bé gửi LLM (tối đa 3 nếp).
  - **Tâm trạng 20–40 phút** (ấm áp, muốn được cưng, tò mò, buồn ngủ, ham chơi, cảnh giác, cáu, đói bụng): nghiêng việc bé muốn làm. **LLM chọn** (tối đa 4 lần / ngày, cách nhau ≥ 45 phút, chừa 5 lượt nhờ cho việc khác, chung ngữ pháp "Chọn: số / Vì: câu" của G39): đưa LLM hồ sơ bé + chuyện vừa xảy ra + 2–4 tâm trạng hợp nhất, LLM chọn 1 + viết 1 câu bé nói vì sao. LLM lỗi / không có / quá giờ / ẩn app → luật chọn ngay, bé không đứng chờ.
  - **Nhật ký dễ thương hơn:** trong ngày bé tự ghi tối đa 6 cảm xúc (xưng "mình": được đón, bị đánh thức, sợ nước, mê món mới, được vuốt...). Trang nhật ký luật viết thêm tối đa 4 câu cảm xúc đó; khi LLM viết lại, lời nhắc yêu cầu xưng "mình", gọi "bạn", giọng theo tính cách (nóng tính hăng hái, ham chơi nghịch ngợm "hihi", nhút nhát rụt rè, kiêu kiêu, lười "oáp", tò mò "tại sao ta", thất thường, hiền hậu) và kể bé thấy thế nào với từng việc.
  - File lưu: thêm `Brain.Recall` (save cũ tự có trí nhớ trống + nét riêng gieo từ DNA), không đổi phiên bản.

- **G50 · Hiệu ứng đòn: vết cào thật, khiên theo loài × hệ, mèo 5 hệ × 3 chiêu, dùng chung PvE / PvP (Phase 25, `Battle/MoveStyle.cs`, `Battle/View/MoveFx*.cs`, `Core/Fx/FxTextureMath.cs`).** Bạn chốt: "mỗi loài mỗi hệ có 3 kĩ năng hiệu ứng riêng luôn (2 skill hiệu ứng và 1 ultimate theo hệ). Ultimate trông phải cực ngầu và đẹp và mạnh"; "đòn đánh, thủ, skill hiệu ứng khi pve sẽ dùng cho pvp luôn. góc nhìn thể hiện khác thôi chứ kĩ năng là giống nhau".
  - **Đánh thường:** bé vung chân cào; 3 vệt cong nhọn 2 đầu, so le, lõi trắng sáng, viền màu hệ, để lại vết rách 3 móng mờ dần ~0,3 giây.
  - **Khiên:** mỗi loài 1 dáng khiên, mỗi hệ 1 màu + chất liệu (lửa bốc, nước gợn, sáng tỏa, thép giáp, bóng sương).
  - **Mèo, 3 chiêu theo giai đoạn:** kỹ năng 1 từ Teen, kỹ năng 2 từ Adult, tuyệt kỹ ở Ultimate (màn tối + vòng phép + đòn lớn).
    | Hệ | Kỹ năng 1 | Kỹ năng 2 | Tuyệt kỹ |
    |---|---|---|---|
    | Lửa | Vuốt Lửa | Vồ Hỏa Ngục | Hỏa Ngục Cửu Trùng |
    | Nước | Vuốt Bọt Nước | Mèo Lướt Sóng | Hải Nguyệt Đại Triều |
    | Ánh Sáng | Vuốt Sao Băng | Thánh Quang Trảo | Thánh Miêu Thiên Quang |
    | Thép | Trảo Thép | Vồ Thiết Trảo | Kim Cương Bất Hoại |
    | Bóng Tối | Vuốt Bóng Đêm | Cửu Ảnh Miêu | Vĩnh Dạ |
  - **4 loài kia:** khung `MoveStyle` có sẵn, chiêu riêng làm sau khi duyệt bản mèo (tạm dùng hiệu ứng chung theo dáng đòn).

- **G51 · Dạo cùng bé, làm lại từ đầu (15/12/2026, `Garden/Walk/`, `Core/Walk/WalkData.cs`; thay G30 + G43).** *(23/12/2026: cảnh làm lại, thêm chốn nhỏ để khám phá, xem **G66**. 25/12: nhịp đi, máy quay, ảnh, xem **G79**.)* Dat: "làm tính năng này chill và chữa lành nhất có thể... không quá nặng nề như là game... core feature cho người không thích đánh nhau"; "làm mới hoàn toàn, xoá phần code đi dạo đã có"; chốt cả 4 đề xuất: camera sau lưng bé, bé tự đi (bạn chạm để xem + chọn ngã rẽ), không Coin, 1 tuyến "Đồi Cỏ và Suối" trước. Plan đầy đủ: Claude Doc "PawAI · Plan Đi dạo chill".
  - Mỗi chuyến 4–8 phút, bé dẫn đường, không thua, không đếm giờ, không bản đồ nhỏ / %; cuối chuyến bé gửi 1 bưu thiếp (ảnh khoảnh khắc đẹp nhất + câu LLM + kỷ vật).
  - 17 khoảnh khắc (3 hiếm: sao băng, cầu vồng, nai), 8 bạn thú (bé nhớ từng con), 12 kỷ vật chỉ để ngắm. Album giữ 60 bưu thiếp.
  - Không giới hạn số chuyến. Chuyến đầu mỗi ngày đi từ 2 phút: bé vui +25, tình thân, giờ lớn, nhiệm vụ ngày "Dẫn bé đi dạo". Chuyến sau +8 vui. Thêm +2 vui mỗi khoảnh khắc (tối đa +8). Không Coin, không đồ bán. Tốn ít sức (1,2 năng lượng / phút, tối đa 10).
  - Kỷ niệm: lần đầu đi dạo, lần đầu gặp từng bạn thú, lần đầu thấy khoảnh khắc hiếm. Nhật ký ghi tuyến, khoảnh khắc hiếm, kỷ vật.
  - File lưu bản 14: sổ đi dạo cũ (hoa ép, sương mù, điểm mốc) bỏ đi, sổ mới từ 0. Bé mất thì về 0.
  - Các mốc: 1 xoá cũ + dữ liệu mới (xong 15/12), 2 tuyến + bé tự đi + camera + chạm, 3 khoảnh khắc + bạn thú + kỷ vật, 4 giờ + trời + âm thanh + nhạc, 5 Brain, 6 ngồi nghỉ + ảnh + bưu thiếp, 7 model + hiệu năng. Mốc 2 xong 15/12: `Features.Walks` bật mặc định. Mốc 3 xong 15/12: khoảnh khắc theo giờ / trời / tính nết, bạn thú khối tạm, kỷ vật ngậm về. Mốc 4 xong 15/12: trời đúng giờ + thời tiết của vườn (sương sớm, bụi nắng, trăng sao, đèn lồng, đom đóm, mưa), nhạc đi dạo riêng 72 nhịp, tiếng suối, bước chân.
  - **Brain trên đường (mốc 5):** bé chọn góc nhỏ để dừng + lối ở ngã rẽ theo tính nết, chỗ thích, trời; có chỗ thích nhất (nán lâu hơn); bạn thú gặp 3 lần thành bạn quen (gặp lại chạy tới chào); bé nhút nhát giật mình vì ếch / vịt / quả thông rơi rồi dạn dần; tối đa 3 câu LLM / chuyến (không LLM thì kêu); học giờ bạn hay dẫn đi dạo: nhắc trước, ra cổng chờ, chạm bé là đi; bạn bận thì bé không giận.
  - **Ngồi nghỉ, ảnh, bưu thiếp (mốc 6):** chỉ 3 nút trên đường (Về nhà, Chụp ảnh, Ngồi nghỉ khi gần ghế). Ngồi nghỉ: mọi nút mờ đi, nhạc nhỏ lại, chạm màn hình là đi tiếp; bé có thể hỏi thăm bạn 1 câu, trả lời hay không tùy bạn (đang trò chuyện thì bé ngồi thêm). Ảnh: bạn tự chụp hoặc game tự chụp lúc đẹp nhất, mỗi chuyến 1 ảnh. Về nhà bé gửi 1 bưu thiếp ở góc màn vườn (ảnh + 1 câu bé viết, không có bộ não AI thì dấu chân, kỷ vật, ngày, tuyến, trời), không chặn gì, chạm mở album (60 tấm). Sổ tay có trang Đi dạo: kỷ vật đã tìm (??? cho món chưa tìm), bưu thiếp.
  - **Model (mốc 7):** ghế, đèn lồng, biển chỉ đường, rào, sen, gốc rêu, hoa dại, bồ công anh và thú trên đường có file thì dùng model, thiếu thì dựng bằng code. Cầu và đá bước luôn dựng bằng code. Máy yếu: cỏ hoa tắt gần hơn, mưa thưa hơn.
- **G52 · Đấu 1vs1 (gộp từ nhánh `phase-1v1` ngày 15/12, `Battle/Duel/`, `Battle/View/Duel*.cs`, `Online/DuelMatch.cs`).** Bạn chốt: "chỉ một mode, đối thủ có thể là người chơi khác (PvP) hoặc bot. Logic trận dùng chung, chỉ khác nguồn điều khiển đối thủ"; "tái dùng đòn PvE, chỉ đổi camera"; "dùng gesture … làm lại cho hay và đẹp hơn"; camera "nghiêng nghiêng 45 độ: bé của mình góc trái dưới, đối thủ góc phải trên". *(23/12/2026: sân đấu, HUD và màn ra trận / hết trận làm lại, xem **G65**.)* *(24/12/2026: cách điều khiển và nhịp trận làm lại, xem **G69**; giao thức mạng v8.)*
  - **Thay PvP cũ (G42):** đường ranked vuốt / nhảy / né (`ServerMatch`, `RankedMatchView`, `BattleScene.EnterRanked`, tin `swipe`) đã xóa. `BattleSimulation` còn dùng cho sân tập hình nộm + bé tự đánh. Giao thức mạng v7 (v6 = đổi sang luật này, v7 = cân lại 5 hệ 22/12/2026; bản cũ được báo cập nhật, game và máy chủ phải lên cùng lúc).
  - **Luật trận = luật Săn quái (G21b, G50):** 2 bé trên bãi tròn bán kính 5,2 m, đòn thường tự áp sát cào khi đứng yên, Vồ theo loài, chiêu hệ cấp 1 / 2 + khiên hệ + Tuyệt chiêu mở theo tiến hóa y PvE, Nộ, đốt / chậm / choáng, khắc hệ Nước › Lửa › Thép › Sáng › Bóng › Nước (×1,08 / ×0,93: lợi thế, không thắng chắc). Máu ×4 so với chỉ số, 90 giây, hết giờ so % máu (riêng Leo tháp: hết giờ là thua). Trúng đòn nặng (vồ, chiêu, Tuyệt chiêu) thì bé khựng 0,32 s rồi được miễn 0,35 s để không bị khóa liên hoàn; nhát tự cào luôn là đòn nhẹ dù mạnh tới đâu. Số ở `DuelConfig`.
  - **Điều khiển bằng cử chỉ (`DuelGestures`), không nút:** giữ + kéo = chạy (cần điều khiển hiện ngay dưới ngón); thả tay = đứng tự cào; **chạm** = Vồ; **vuốt nhanh về phía đối thủ** = chiêu hệ; **vuốt nhanh lùi** = khiên hệ; **vẽ 1 vòng** = Tuyệt chiêu (chưa đủ Nộ thì báo). Hướng vuốt tính theo trục bé → đối thủ trên màn nên camera xoay cũng không sai. Ấn trước 0,25 s vẫn nhận (bộ đệm như G9d). Hình: vệt sáng màu hệ theo ngón, vòng tiến độ khi vẽ, chữ chiêu nổi lên khi nhận, 4 chip chiêu cạnh dưới có vòng hồi + khóa.
  - **Camera:** nhìn xuống 40°, xoay 38° quanh trục bé → đối thủ: bé góc trái dưới, đối thủ góc phải trên, tự kéo xa / gần theo khoảng cách 2 bé, rung khi trúng đòn nặng.
  - **Đối thủ:** `IDuelController` — `LocalController` (cử chỉ của bạn), `BotController` (theo hệ: Lửa dồn ép, Nước giữ khoảng + khiên hồi máu, Sáng canh phản đòn, Thép đứng đỡ, Bóng ẩn đánh lén; theo chỉ số: nhanh thì hay áp sát, máu thấp thì lùi + khiên; tay nghề quyết định né vùng đỏ / đạn), `RemoteController` (lệnh máy chủ đã chốt).
  - **Mạng:** máy chủ chạy trận thật (`DuelMatch`), gửi lệnh 2 bên theo bước + máu để 2 máy chạy lại khớp từng bit (chậm 2 bước, tụt thì đuổi 6 bước / khung). Ghép theo rank giữ nguyên: Elo ±100 / lực chiến ±10%, 30 s nới; 6 s chưa có người thì người chơi ảo ẩn danh (máy chủ chạy `BotController`), Elo / Coin như trận thật.
  - **Sảnh đấu trường (`Battle/View/ArenaLobby.cs`, Dat 15/12: "làm UI đẹp hơn"):** huy hiệu bậc có tia sáng xoay (Đồng / Bạc / Vàng / Kim Cương / Cao Thủ), Elo đếm chạy + thanh tới bậc kế, thắng / thua, thẻ bé (hệ, loài, lực chiến), nút lớn "Tìm trận" + "Đấu tập với bot". Đang tìm: sóng radar quanh huy hiệu bé, thẻ "?" đổi màu 5 hệ liên tục, đồng hồ + khoảng tìm. Tìm thấy: lóe sáng, thẻ đối thủ + dòng khắc hệ, 1,6 giây rồi vào trận.
  - **Đấu tập với bot:** cùng trận 1vs1, đối thủ ngẫu nhiên mọi loài / hệ quanh lực chiến mình, không tính Elo / Coin, vẫn tốn sức. Thay mọi chỗ gợi ý "đấu hình nộm" ở đấu trường.
  - **Người chơi ảo mọi hệ:** hệ ngẫu nhiên đều 5 hệ (Dat 15/12: "random người chơi thì random với thú tuỳ hệ luôn"), không còn dính lối đánh; Baby vẫn chưa có hệ.
  - **Trong trận:** màn VS chéo theo camera (đối thủ trượt vào từ phải trên, bé mình từ trái dưới, dải sáng chéo, dòng khắc hệ, rồi "ĐÁNH!"), số máu trên thanh, thẻ "Bạn khắc hệ / Bị khắc hệ", viền đỏ đập khi máu dưới 30%, đồng hồ đập 10 giây cuối, "NỘ ĐẦY — VẼ VÒNG!", Bỏ cuộc phải bấm 2 lần. Thẻ kết quả: Elo đếm chạy + số tăng / giảm, lên bậc, Coin, bảng Bạn | Đối thủ (sát thương, đòn trúng, né, máu còn), nút "Đấu trận nữa".
  - **Bật / tắt:** `Features.Pvp`. Dat 16/12: "bật lên trong giao diện game luôn" → mặc định **bật**, không còn là tính năng gác lại. Lối vào: cổng đấu trường ở sân sau, cạnh hòm thư (dựng cả khi sân tập đang gác) ▸ sảnh ▸ Tìm trận (từ Teen) / Đấu tập với bot (mọi giai đoạn). Chưa có máy chủ (`Resources/PawAIServer.txt` trống) thì đấu người chơi ảo ngay trên máy. Không đụng tập tính, hồ sen, ổ ngủ.
  - **Cân bằng 5 hệ (cân lại 22/12/2026, Dat: "làm cả 4 việc đó luôn nhé"; `Tools/DuelBalance -- 150`).** Bé người chơi chỉ có hệ từ Adult (G58) nên cân ở Adult + Ultimate, đo bằng **chỉ số thật** (có bonus theo dạng) và bằng **người chơi giả luôn dí sát** (`PressingPlayer`), không chỉ bot. Số cũ "mỗi hệ 45–55%" đo lúc cho 5 hệ chỉ số y nhau nên không giống trận thật: thực ra Nước thắng 73–93%, Bóng Tối 8–17%.

    Tỉ lệ thắng mỗi hệ khi hai bên chơi cùng kiểu (trước → sau, 100 → 150 trận mỗi cặp):

    | Kiểu chơi | Lửa | Nước | Sáng | Thép | Bóng Tối |
    |---|---|---|---|---|---|
    | Adult, dí sát, né 30% | 55 → 50 | 74 → 47 | 57 → 49 | 54 → 53 | 9 → 50 |
    | Adult, dí sát, né 60% | 45 → 46 | 88 → 55 | 47 → 45 | 55 → 53 | 15 → 50 |
    | Adult, dí sát, né 90% | 45 → 49 | 93 → 62 | 46 → 47 | 50 → 44 | 17 → 48 |
    | Ultimate, dí sát, né 30% | 41 → 49 | 73 → 46 | 66 → 52 | 61 → 57 | 8 → 47 |
    | Ultimate, dí sát, né 60% | 33 → 45 | 88 → 57 | 55 → 46 | 62 → 56 | 12 → 46 |
    | Ultimate, dí sát, né 90% | 36 → 48 | 92 → 63 | 51 → 46 | 58 → 49 | 13 → 44 |
    | Adult, bot tay nghề 0,8 | 53 → 46 | 75 → 59 | 55 → 52 | 37 → 38 | 30 → 55 |
    | Adult, không bao giờ lướt | 75 → 74 | 48 → 20 | 83 → 68 | 41 → 52 | 4 → 36 |

    - Hai người cùng dí sát thì hệ khắc thắng 72–76% (trước 60–70%, có cặp ngược: Bóng khắc Nước mà chỉ thắng 7–10%). Trận người dí sát dài ~26 giây.
    - Còn lệch: người không bao giờ lướt mà nuôi hệ Nước thì thua nhiều (~20%), vì chiêu diện rộng của Lửa / Sáng phải lướt mới tránh hết. Bot hệ Thép yếu hơn các bot khác (32–38%).
    - Hệ số ở `DuelConfig`, chỉ áp cho 1vs1 + Leo tháp, Săn quái không đổi: tự cào (`AdultMeleeMul`, `UltimateStageMeleeMul`), chiêu hệ cấp 2 (`BigSkillMul`), Tuyệt chiêu (`UltimateMul`), choáng (`StunMul`: Sáng còn 35% thời gian choáng), hồi khiên (`AdultGuardCooldownMul`), hồi máu của chiêu (`SkillHealMul`). Bộ số Child / Teen (`MeleeMul`, `SkillMul`, `GuardCooldownMul`) giờ chỉ còn bé nhiễm bóng tầng 6–45 dùng.

- **G53 · Leo tháp — Tháp Bóng Đêm (nhánh `phase-1v1`, `Battle/Tower/`, `Battle/Duel/DuelSimulation.{Monster,Boss,Hazards}.cs`, `Battle/View/{TowerMap,DuelFxTower,DuelSceneTower,VillainLook}.cs`).** Bạn chốt (16/12): "chỉ đánh với Bot nhưng leo lên từng mức từ dễ đến khó, cũng đánh như mode 1v1 … 100 tầng … đánh với các model quái hoặc model thú dữ tợn hơn cho giống phản diện … cứ 10 trận gặp Boss … mỗi 10 tầng 1 chủ đề riêng"; duyệt kế hoạch "làm hết như kế hoạch đi". *(24/12/2026: điều khiển, độ khó từng tầng và mốc giờ sao dò lại theo **G69**.)*
  - **Cùng trận 1vs1 (G52):** cùng luật đòn, cử chỉ, camera 45°, HUD. Đối thủ luôn là bot: **bé nhiễm bóng** (`BotController` theo tầng: tay nghề + lối đánh, có tầng chọn hệ khắc bé mình) hoặc **quái rừng** (dùng lại quái Săn quái: lấy đà có vùng đỏ, nện đất, húc, phun; bé cào thường cắt được đòn quái nhỏ, đầu đàn / trùm có thế đứng, phá thế thì khựng). Bé nhiễm bóng: màu tối ánh tím, hàng gai bóng mọc dọc sống lưng (22/12 thay 4 khối hộp cũ), mắt đỏ, khói tím dưới chân; trùm to ×1,25 + vòng đỏ.
  - **100 tầng = 10 khối × 10 tầng, mỗi khối 1 chủ đề + 1 luật bãi:** 1 Rừng Nấm (nấm độc nổ bào tử: chậm + độc) · 2 Hồ Sương Mù (đối thủ ở xa bị sương che) · 3 Đồi Cỏ Gió (gió lốc báo trước bằng mũi tên, đẩy lệch) · 4 Hang Pha Lê (4 cột chặn đường, đạn chạm cột bật lại) · 5 Núi Lửa (dung nham báo trước rồi thành vũng đốt) · 6 Đầm Lầy Độc (3 vũng lầy cố định, lội chậm) · 7 Đồng Tuyết (mặt băng trơn, chạy có đà) · 8 Sa Mạc Cát (hố cát lún hút vào giữa) · 9 Thành Cổ Bóng Tối (2 ngọn đèn: đứng trong ánh đèn đánh mạnh ×1,15) · 10 Đỉnh Tháp Sấm (sét đánh chỗ đang đứng, báo trước, trúng thì choáng ngắn). Luật bãi đánh cả 2 bên, bot biết né vùng hại. Số ở `DuelHazardConfig`.
  - **Tầng:** thường / tinh anh (to, trâu hơn) / thử thách (thắng trong 40 giây, còn ≥ 60% máu, hoặc không dùng khiên hệ (chỉ hỏi từ Adult, lúc bé đã có khiên; tầng 27 đổi thành thắng nhanh) — đạt được Coin thêm) / **trùm ở tầng 10, 20 … 100**: Chúa Nấm Bóng Đêm, Vua Nhờn Sương, Thủ Lĩnh Heo Rừng, Người Đá Pha Lê, Người Đá Dung Nham (quái); Rắn Độc Nhiễm Bóng, Gấu Băng Nhiễm Bóng, Đại Bàng Bão Cát, Hiệp Sĩ Bóng, **Chúa Tể Bóng Đêm** (bé nhiễm bóng). Trùm 2 giai đoạn: còn ≤ 66% máu thì gầm (đứng yên, không bị đánh 1,1 s) rồi mạnh hơn; ≤ 33% nổi giận (nhanh hơn, hồi chiêu nhanh). Trùm quái gọi tối đa 2 quái con. Chúa Tể Bóng Đêm đổi hệ theo máu (Bóng → Lửa → Nước → Sáng → Thép). Bản chỉ có Mèo: bé nhiễm bóng hiện là Mèo (tên đổi theo cho khớp).
  - **Đối thủ luôn đánh trả (22/12, Dat: "thỉnh thoảng boss cứ chạy mà k đánh trả ... nhất là khi tôi dí boss tới gần viền"; `VillainBot.cs`, `DuelSimulation.{Corner,Monster}.cs`, số ở `DuelConfig`).** Lỗi cũ: bé nhiễm bóng yếu máu thì chạy trốn tới hết trận, chạm viền vẫn chạy tại chỗ (đang chạy thì không cắn được); trùm quái đứng không giữa 2 đòn, gầm sang giai đoạn 2 xong nghỉ luôn 5–7 giây; nấm đứng ngay ngoài tầm cắn của mình.
    - *Bé nhiễm bóng:* luôn theo 1 trong 4 ý định: áp sát cào, đi vòng gườm, lùi 1 nhịp lấy đà rồi vào lại (yếu máu cũng vậy), bị dồn viền thì lướt vòng ra phía trống rồi phản công. Không bao giờ chạy tại chỗ ở viền.
    - *Phá vây (trùm, tinh anh, đầu đàn):* bị ép sát viền quá 1,6 giây thì gồng 0,8 giây (vòng đỏ, lóe vàng) rồi nổ sóng đẩy bé ra 2,4 m, 7 giây 1 lần. Lướt ra hoặc đỡ đúng lúc thì không sao, làm choáng giữa lúc gồng thì mất đòn.
    - *Quái:* con nhỏ bị dồn góc thì lách men viền ra chỗ trống; trùm bị ôm sát thì tát trả giữa 2 đòn lớn (≥ 1,5 giây 1 cái); quái chỉ đánh gần mà bé đứng xa quá 2 giây thì chồm tới (vòng đỏ báo trước); quái bắn / lao húc bị ôm sát thì có lúc nhảy lùi lấy đà.
    - *Trùm quái + đầu đàn đang lấy đà thì gồng cứng:* Vồ / chiêu không cắt ngang được, phải đỡ lúc lóe vàng, né, hoặc phá thế. Choáng xong 2,6 giây sau mới choáng tiếp. Với mọi quái, bấm đỡ liên tục không ăn nữa.
    - Chỉ áp dụng trong tháp: 1vs1 và Săn quái không đổi (1vs1 so từng trận với bản cũ, ra đúng kết quả cũ).
  - **Độ khó cố định theo tầng (không bám lực chiến bé):** đối thủ dùng thú chuẩn của giai đoạn tầng (Baby 1–5, Child 6–20, Teen 21–45, Adult 46–80, Ultimate 81–100) × hệ số tầng; tay nghề bot tăng dần trong mỗi giai đoạn.
    - *Hết 90 giây là thua* (22/12, Dat chốt; `TowerConfig.TimeLimit`, `DuelConfig.TimeoutLoser`): dù bé còn nhiều máu hơn. Trước đó so % máu nên chạy vòng câu giờ với Nhờn / Dơi vẫn qua tầng (người chơi giả kiểu thả diều trước thắng 35%, một nửa là nhờ hết giờ; giờ 14%, không trận nào thắng nhờ hết giờ). 1vs1 vẫn so % máu. Lúc hết giờ mọi đòn đang dở dừng lại: cú vồ đáp xuống, khiên tắt, đạn + vùng đỏ tan, ai đang tàng hình thì hiện ra.
    - *Tỉ lệ thắng đo được* (bot tay nghề 0,6, bé khỏe cùng giai đoạn, 600 trận mỗi tầng, `Tools/TowerBalance rates`, cân lại lần 2 ngày 22/12): trung bình 10 khối 89 / 68 / 77 / 63 / 82 / 71 / 68 / 66 / 77 / 67%; 10 trùm 69 / 53 / 55 / 42 / 75 / 49 / 42 / 30 / 40 / 25%. Trong cùng giai đoạn, trùm sau luôn khó hơn trùm trước; trùm tầng 100 khó nhất tháp. Tầng thường khó nhất là 39, 79, 19, 15, 99 (36–42%). Người chơi giả luôn dí sát (né 60%) thắng nhiều hơn: tầng 6–20 93%, 21–45 90%, 46–80 90%, 81–100 86%, trùm cuối 57%.
    - *Bé chuẩn để đo phải giống bé thật* (`TowerReference`, dùng chung cho test + tool): Baby / Child / Teen chưa có hệ (G58), từ Adult xoay 5 hệ. Lần cân đầu lỡ cho bé Child / Teen có hệ nên ghi tầng 6–45 thắng 77%, đo đúng thì chỉ 43% và tầng 27, 35–37, 39 là bức tường (2–6%); cân lại rồi giờ là 72%.
    - *Đòn của bé nhiễm bóng* nặng nhẹ theo chỗ đứng trong giai đoạn (`TowerConfig.VillainAtkLow → VillainAtkHigh`): Child ×0,92 → 0,8, Teen ×0,8 → 0,7 (đối thủ có đòn hệ mà bé mình chưa có nên phải nhẹ tay), Adult / Ultimate ×1,05 → 0,95; tầng khắc hệ ×0,95 (từ Adult), tinh anh ×0,92, trùm có số riêng. Nhờn thường ×1,35–1,4; Dơi chỉ ×1–1,1 vì cắn rất dày (gần 2 giây một phát), nặng hơn thì người chơi dí sát thua mà bot biết giữ cách vẫn thắng dễ.
    - *Trùm tầng 50, Người Đá Dung Nham, sợ Nước và kháng Lửa* (22/12, Dat chốt; `TowerBossDef.Weak / Resist`). Trước đó nó lấy số của Người Đá Sương (sợ Thép, kháng Nước). Sách quái và Săn quái không đổi. Trận gặp quái giờ cũng hiện nhãn "Bạn khắc hệ" / "Quái kháng hệ".
    - Luật giữ khi chỉnh số: đầu giai đoạn 80–90%, cuối khó dần, tầng khắc hệ / tinh anh / trùm là bậc nhảy, không tầng nào thành bức tường (test `NoFloorIsAWall_ForTheReferencePet`).
    - **Nhãn trên thẻ tầng (`TowerOdds`)** theo cửa thắng đo được, không chỉ so lực chiến: từ 80% *Dễ*, từ 60% *Vừa sức*, từ 40% *Khó*, dưới nữa *Rất khó*. **Lực chiến đề nghị** = mức vừa đủ để tầng thành "Vừa sức", nên 2 thanh "Bé / Đề nghị" và nhãn luôn nói cùng 1 ý. Bé hơn 1 giai đoạn thì mọi tầng đều Dễ, kém 1 giai đoạn hoặc đang ốm thì Rất khó. Đổi số của tháp / luật trận thì chạy `Tools/TowerBalance rates` rồi dán bảng mới (test `TowerOddsTests` báo khi lệch).
  - **Thưởng:** thua không mất gì, đánh lại miễn phí, **không tốn năng lượng**. 1–3 sao: thắng / còn ≥ 50% máu / thắng trong thời gian của tầng. Coin chủ yếu ở lần đầu qua tầng + sao mới + thử thách; hạ trùm lần đầu = rương trùm + danh hiệu "Kẻ chinh phục …" + mở chủ đề kế; đủ 24 sao trong khối = rương sao. Đánh lại mà không thêm sao: không có thưởng (02/01/2027, **G102**; trước đó ít Coin, tối đa 15 lần / ngày). 22/12 giảm Coin tháp: tầng 3 + 0,2 × tầng (boss ×2,5), rương boss 15 + 5 × khối, rương sao 10 + 5 × khối.
  - **Màn:** *(22/12/2026 làm lại toàn bộ hình: tháp 3D, sân đấu theo nhóm tầng, cảnh ra trận / thắng / lên tầng, xem **G63**.)* Trong trận: nhãn "TẦNG 10 · TRÙM", mẹo luật bãi lần đầu, chữ GIAI ĐOẠN 2 / NỔI GIẬN / ĐỔI HỆ / PHÁ THẾ. Thẻ kết quả: 3 sao (sao mới nảy lên), Coin, từng khoản; nút "Tầng N" (thắng) / "Đánh lại" (thua), "Về vườn", "Bản đồ tháp" (bố cục mới: **G94**).
  - **Bật / tắt:** `Features.Tower` (Dat 16/12: mặc định **bật** cùng đấu trường). Bật PvP thì sảnh đấu trường có nút "Leo tháp"; chỉ bật tháp thì cổng đấu trường mở thẳng bản đồ tháp. Bảng DEV ▸ Săn ▸ Leo tháp mở được cả khi cờ tắt (để test). Vườn chỉ đổi đúng điều kiện dựng cổng (`Pvp || Tower`), không đụng cảnh / tập tính / hồ sen / ổ ngủ.

- **G54 · Vườn làm lại: bố trí, gió, bụi cỏ, luống rau, bé đi vệ sinh (16/12/2026, `Garden/GardenSpots.cs`, `Garden/View/GardenBushes.cs`, `Garden/GardenChores.cs`, `Garden/View/FarmView.cs`, `Garden/ToiletService.cs`, `Garden/View/GardenToilet.cs`).** Dat chốt sơ đồ: nhà ăn + chòi ngủ ghép bên trái, ao sen giữa bên phải với ghế quay ra ao, cổng Đi dạo / Săn quái góc phải dưới, sân tập + đấu trường gộp phía trên (sảnh Tập luyện, 1vs1, Leo tháp; `Features.TrainingGround` bật), vườn rau phía trước bên trái, góc cát góc trái phía sau. "Tưới nước bằng lá sen", đi vệ sinh theo đề xuất.
  - **Gió:** cơn gió (`WindGusts`) làm cây cong + lá xào xạc (tiếng `LoopId.Leaves` to theo gió, lá bay khi gió mạnh). Shader `PawAIBend` / `PawAIBushShake`.
  - **Bụi cỏ:** 6 bụi, bé tự chui vào trốn (tập tính `HideBush`), bụi rung + lá bay khi bé chui qua; bạn chạm bụi đang có bé thì bé nhảy ra (việc "tìm thấy").
  - **Vườn rau:** 3 luống đất cong (không còn 3 ô vuông), 6 cây mỗi luống (bí 3), cây đung đưa theo gió và nghiêng khi bé đi qua, hiệu ứng gieo hạt + mầm nhú. Sâu: 1–7 lần mỗi vụ tùy cây (bảng G24), có sâu thì cây lớn chậm một nửa. Bạn chạm luống có sâu thì bé chạy ra rình rồi vồ (40% vồ hụt lần đầu, sâu búng mình chạy, bé rình lại), còn sâu ở luống khác thì bé bắt luôn; để lâu bé cũng tự để ý. Bé đang bận thì xong việc sẽ ra, đang ngủ thì dậy mới bắt, bé ốm / chưa có bé thì bạn tự nhặt.
  - **Tưới bằng lá sen:** luống khô quá 150 giây thì bé chạy ra ao, ngậm lá sen múc nước, chạy về nghiêng lá tưới từng luống khô; chạm luống khô là nhờ bé tưới (G98). Mưa thì không tưới. Bé càng quen việc vườn thì càng sớm làm (`GardenChores`).
  - **Đi vệ sinh (`ToiletService`):** mức buồn tăng theo giờ thức (~5 giờ một lần, ngủ chậm hơn). Bé báo bằng cách hít đất + đi vòng. Lúc đầu bé đi trên cỏ; bạn chạm góc cát lúc bé đang báo thì bé ra góc cát. Sau 7 ngày có đi góc cát, bé tự ra góc cát. Mèo / hổ / cáo đào 1 cái hố, ngồi, rồi quay lại cào cát lấp thành ụ. Mặt cát là lưới sống (`SandBed`, 24/12): lõm theo từng nhát cào, in dấu chân, tự phẳng dần. Góc cát sạch thì chạm = bé ra cào chơi rồi lấp lại (`SandPlay`). Góc cát bẩn dần, 5 lần không cào thì bé chê, đi ra cỏ. Bãi trên cỏ để lâu có ruồi, giảm sạch sẽ + vui, không xuống dưới 35, **không bao giờ ốm**. Chạm bãi để dọn, chạm góc cát để cào.
  - **Não bé:** trốn bụi, được tìm thấy, tưới rau, bắt sâu, đi cỏ, đi góc cát đều thành việc bé làm (`PetDeed`) → nhớ theo giờ / thời tiết, ghi nhật ký, góp vào hệ (bóng tối, nước, lửa, thép).
  - **DEV:** Trốn bụi, Tưới rau, Thả sâu, Buồn đi ngay, Đã quen góc cát, Chưa quen.
- **G55 · Mèo chớp mắt (16/12/2026, `Pet/Motion/BlinkRhythm.cs`, `Pet/Motion/EyeLidData.cs`, `Pet/View/ModelLids.cs`, shader `PawAI/ModelLid`, `Tools/Blender/eye_lids.py`).** Dat: "làm cho mèo nháy, chớp mắt được ko".
  - **Mí lông:** model Hunyuan vẽ mắt trong texture, nên mỗi mắt có 1 tấm mí mỏng màu lông nướng sẵn; khép theo độ mở mắt (mí trên hạ, mí dưới nhích lên, gặp nhau thành đường cong ◡ có viền mi tối). Mở mắt thì không vẽ gì.
  - **Nhịp chớp:** chớp nhanh mỗi vài giây, thỉnh thoảng chớp đôi; buồn ngủ chớp dày và chậm; vui / được vuốt chớp thưa, chớp chậm thư thái; nhìn bạn (ngoái nhìn camera, được vuốt) một lúc thì chớp chậm "yêu" như mèo thật nói "tớ tin cậu" (tối đa 1 lần mỗi 9–14 giây); ngủ nhắm mắt; lim dim khi buồn ngủ / ốm / được vuốt.
- **G56 · Bữa ăn từ từ + menu + khát nước (16/12/2026, `Garden/Meals.cs`, `Garden/MealService.cs`, `Garden/View/MealView.cs`, `Garden/View/PetController.Meal.cs`, `Garden/View/GardenHabits.Drink.cs`).** Dat: "kéo thả trái táo hoặc chọn từ giỏ đồ cho bé ăn nhanh quá và ko có trải nghiệm, tôi cần bé ăn từ từ, và menu đa dạng hơn, thể hiện luôn được quá trình bé ăn cũng như cách ăn... ăn vung vãi hoặc ăn từ tốn tuỳ tính cách háu ăn, tốc độ ăn cũng khác. Cho uống sữa cũng vậy, bé khát nước thì đến bờ hồ uống nước".
  - **Khay chòi ăn:** chạm khay = bong bóng chọn món (không chặn màn), kéo khay = cầm tô ra thả xuống đất cạnh bé (trong 3 m). Bé ốm: khay chỉ có cháo. Đang ăn dở thì không nhận món mới.

    | Món | Đựng | Miếng × giây (vừa) | No | Vui | Khác | Khát |
    |---|---|---|---|---|---|---|
    | Hạt | tô | 8 × 1,35 | +35 | +4 | bữa chuẩn (như cho ăn cũ) | +0,30 |
    | Cá | đĩa | 6 × 1,9 | +30 | +9 | gặm từ đuôi, còn xương | +0,22 |
    | Táo | đĩa | 4 × 1,6 | +20 | +5 | +4 năng lượng, còn lõi | −0,12 |
    | Sữa | chén | 10 × 0,85 | +14 | +7 | liếm, mặt sữa hạ dần | −0,65 |
    | Cháo (ốm) | tô | 6 × 1,4 | như cũ | | 1 việc chăm kỹ | −0,15 |

    Quả vườn (giỏ quả) bày miếng ra đĩa, món nấu (hộp món) múc ra tô, túi bánh cối xay bày 3 cái bánh ra đĩa: no / vui như cũ, chỉ cách ăn mới. Mọi bữa vẫn là 1 lần cho ăn (nhiệm vụ, điểm chăm sóc, tình thân, não).
  - **Cách ăn theo tính háu ăn:** điểm = tính Háu ăn của não + tính cách (Nóng nảy +0,15, Ham chơi +0,1, Thất thường +0,04, Điềm tĩnh −0,1, Nhút nhát −0,15, Kiêu kỳ −0,12, Lười −0,06) + đói (no < 20: +0,15, < 35: +0,07). ≥ 0,62 = **ăn vội**: mỗi miếng ×0,58 thời gian, bớt 1 miếng, rúc mặt lắc đầu ngoạm, 2–4 vụn / giọt văng ra cỏ mỗi miếng (nằm lại ~15 giây), cuối bữa liếm sạch đẩy tô xê dịch, mép dính ria sữa / vụn 7 giây, −2 sạch sẽ. ≤ 0,4 = **từ tốn**: ×1,45 thời gian, không rơi vãi, cứ 2 miếng ngẩng lên nhai nhìn quanh, xong ngồi liếm chân rửa mặt. Giữa = vừa: nghỉ 1 lần giữa bữa liếm mép, thỉnh thoảng rơi 1 vụn. Bữa vừa ~8–13 giây, từ tốn ~13–24 giây, ăn vội ~4–8 giây (tuỳ món).
  - **Mỗi món 1 dáng ăn** (cử chỉ mới cho thú 4 chân, `QuadMotion`): hạt `Crunch` (cúi ngoạm, ngẩng nhai rộp rộp), cá `Gnaw` (nghiêng đầu gặm, tì chân giữ cá, giật đầu xé), quả / món nấu `Nibble` (cắn miếng nhỏ, ngẩng nhai), sữa / nước / cháo `Lap` (khom thấp liếm chụt chụt), ăn vội `Gobble`, rửa mặt `WashFace`. Tiếng mới `Crunch`, `Lap`.
  - **Bị gọi đi giữa bữa:** phần thừa nằm trong tô 60 giây; bé rảnh thì tự quay lại ăn nốt (tối đa 2 lần), không ngồi no nê giữa chừng.
  - **Khát nước:** 0..1, tăng 1 sau 5 giờ thức (ngủ ×0,3, nắng gắt tới ×1,6, tắt app không dồn quá 12 giờ). Khát ≥ 0,75 thì việc gấp (sau đi vệ sinh) là ra bờ hồ / bờ suối gần nhất uống: khom nhìn nước, liếm 4–9 ngụm theo độ khát (gợn vòng mỗi ngụm), giữa chừng ngẩng liếm mép, uống xong ngồi thở phào, +3 vui. Khát cháy họng lâu thì −2 vui / giờ nhưng không dưới 40, không gây ốm. Gọi đi giữa chừng thì 45 giây sau đi lại.
  - Lưu `PetData.Meals` (file bản 15): khát, số bữa từng món, món gần nhất, số lần ra hồ uống. Bé mất thì mất theo.
  - **DEV (tab Vườn, dưới Vệ sinh):** Khát ngay, Hết khát, Đói (no 20), ép cách ăn Theo tính / Háu ăn / Vừa / Từ tốn; dòng chữ xem cách ăn, điểm háu ăn, khát, bữa đang ăn (món · kiểu · giai đoạn · còn %).
  - Model thật (tô, đĩa, cá, táo cắt, chén sữa, bánh): đã gắn 18/12; bát cháo, đĩa pate gắn 23/12.
- **G57 · (màu + cột nút đã thay ở G77) HUD kiểu B: kính tối, 1 màu nhấn, chạm bé để chọn việc (16/12/2026, `Core/Unity/UiKit.cs`, `Garden/View/GardenHud.cs`, `Garden/View/PetRing.cs`, `Garden/View/GardenUi.cs`).** Dat: "style nhiều màu xấu quá, và cách chọn cũng khó", chọn phương án B ("phương án A bị che màn hình nhiều quá, mất trải nghiệm"). Tham khảo Cats & Soup, My Talking Tom Friends 2, Finch.
  - **Màu:** nền kính tối (#2A2233), chữ trắng, đúng 1 màu nhấn vàng (#FFC857) cho việc chính / Coin / tiến độ. Bỏ 6 màu xoay vòng trên nút. Bong bóng chọn: lựa chọn đầu vàng, các lựa chọn giữa kính tối, "Thôi" mờ. Thẻ, mẹo, thẻ hướng dẫn, ô nhập chữ theo nền tối.
  - **HUD:** trên trái chip tên bé + thanh lớn vàng (chạm = sổ tay / nhật ký), trên phải chip Coin. Bỏ nút hòm thư + trò chuyện ở góc trên.
  - **Nút chân mèo góc dưới phải** (Dat đổi ý cùng ngày: "chạm vào bé thì mất tương tác touch bé", "Nút chân mèo nhưng làm góc bên phải dưới"): bung cột nút tròn phía trên, chữ bên trái: Cho ăn (sáng vàng khi bé đói, mở khay đồ ăn G56), Chơi bóng (có bóng), Trò chuyện, Ra ngoài, Tập & đấu (khi cổng sân sau bật), Sổ tay / Nhật ký, Hòm thư trên cùng (quà, nhiệm vụ, cài đặt; chấm đỏ cả trên nút chân mèo khi có quà). Còn trứng thì chỉ có Hòm thư. Bấm nút, chạm lại chân mèo hoặc chạm chỗ khác thì đóng. 3 lần đầu có gợi ý "Chạm để chọn việc ›" cạnh nút.
  - **Chạm bé** vẫn là vuốt ve / chọc bé như cũ. Các vật trong vườn (khay, biển, cổng, hòm thư) vẫn chạm được như cũ.

- **G58 · Chưa tiến hóa vào hệ thì chưa có chiêu hệ (16/12/2026, `Battle/ElementSkills.cs` `BattleKit.For`, `Battle/BattleSession.cs` `KitOf`).** Dat: "Bé đang baby nhưng lại có skill hệ rồi... Dù bé đang nghiêng hướng tiến hóa đó cũng k nên cho skill hệ trước khi tiến hóa".
  - Baby / Child / Teen của người chơi (và đối thủ 1vs1 dựng từ Stage + Form, cả máy chủ) không có hệ: đòn cào thường, Chiêu riêng không hệ (nút V / vẽ V) từ Child, chưa có khiên / thủ hệ. Dạng đang nghiêng vẫn gửi lên để dựng dáng, chỉ không thành chiêu.
  - Lên Adult (tiến hóa vào hệ, chốt dạng): mở cùng lúc 3 chiêu hệ + khiên / thủ hệ + Tuyệt chiêu hệ. Ultimate: Tuyệt chiêu cấp 2.
  - Đối thủ Tháp + boss dựng thẳng bộ chiêu có hệ nên vẫn theo luật cũ (Child chiêu hệ 1, Teen chiêu hệ 2 + thủ hệ).
- **G59 · Đếm ngược 3 · 2 · 1 · "ĐÁNH!" đầu trận (16/12/2026, `Battle/FightCountdown.cs`, `Battle/View/DuelScene.cs`, `Battle/View/HuntScene.cs`).** Dat: "leo tháp trước khi bắt đầu nên đếm ngược 3 2 1. Hiện tại chưa xong giới thiệu đã lao vào đánh". Giới thiệu (VS / tên ải) chạy hết → 3 · 2 · 1 → "ĐÁNH!"; trước đó trận đứng yên, không nhận lệnh. Áp cho Leo tháp, 1vs1, ải săn quái.
- **G60 · (1vs1 + tháp: thay bằng G69; Săn quái: thay bằng G75; không còn đỡ đòn, kéo để chạy) Đánh theo tay: lướt né, né chuẩn, đỡ đòn, vẽ ấn (17/12/2026, `Battle/HandPlay.cs`, `Battle/Duel/DuelGestures.cs`, `Battle/RunePath.cs`, `Battle/RuneCoach.cs`, `Battle/View/GestureLayer.cs`, `Battle/View/RuneGlyph.cs`).** Dat: "phụ thuộc vào thao tác tay ... lực chiến thấp vẫn có thể thắng lực chiến cao nếu thao tác tốt", hệ skill giữ nguyên, cách ra chiêu khác theo mode, tham khảo Genshin / Final Fantasy / Assassin's Creed; "Giữ tự cào". 1 ngón làm hết: *(24/12/2026: từ G69 mấy thao tác này chỉ còn dùng ở Săn quái; 1vs1 / Leo tháp chỉ vuốt né + vẽ hình.)*
  - **Kéo** = chạy; **thả** = bé tự áp sát + cào (giữ như cũ).
  - **Vuốt nhanh** 1 hướng = **lướt né** (0,26 s, không bị trúng đòn, 2 lượt, mỗi lượt hồi 1,5 s). Đòn tới trong 0,2 s đầu cú lướt = **NÉ CHUẨN**: Săn quái thì quái chậm ×0,3 trong 1,6 s (Witch Time); 1vs1 / Leo tháp thì đối thủ hở. Đòn kế là phản đòn ×1,6, +10 Nộ.
  - **Chạm** = Vồ; chạm lúc vùng đỏ **lóe vàng** (0,32 s cuối trước khi đòn ra, quái trong tầm 1,3 m) = **ĐỠ**: hủy đòn, quái choáng 1,2 s (trùm / đầu đàn nửa), đòn kế ×2, +12 Nộ. Chạm sớm lúc có quái lấy đà = khóa đỡ 0,5 s (không spam được). 1vs1: đỡ cú Vồ của đối thủ.
  - **Giữ yên** 0,42 s = khiên hệ.
  - **Vẽ ấn** của hệ (`SkillGestures.Drawn`) = chiêu hệ; ấn Tuyệt chiêu = Tuyệt chiêu (cần đầy Nộ). Giống mẫu ≥ 0,9 "Hoàn hảo" ×1,25 · ≥ 0,82 thường · thấp hơn "Tạm" ×0,85. Vẽ gần giống thì nhắc lại ấn.
  - **Khác theo mode**: Săn quái vẽ ấn ở đâu thì chiêu nhắm quái gần chỗ đó, nút chiêu cũ vẫn bấm được (thay cho vẽ); 1vs1 / Leo tháp không có nút chiêu, 5 ô ở đáy chỉ để xem (hồi chiêu, ấn cần vẽ, lượt lướt).
  - **Hướng dẫn vẽ mới**: bảng ấn giữa màn khi chiêu vừa sẵn sàng mà trận chưa vẽ trúng (tối đa 3 lần / ấn): nét sáng màu hệ, chấm xanh bắt đầu, mũi tên cuối, chấm góc, sao chổi chạy theo nét; vệt tay vàng lấp lánh lúc vẽ; vẽ trúng thì ấn mẫu lóe đúng chỗ vẽ kèm hạng nét.
  - Lệnh mạng 1vs1 thêm Dodge + hạng nét vẽ (`DuelCommand.Pack` bit 24–30): server cần deploy lại.
- **G61 · Mở game nhìn toàn vườn + tắm theo bộ não, lau khăn (17/12/2026, `Garden/CameraIntro.cs`, `Garden/BathMood.cs`, `Garden/BathRules.cs`, `Garden/View/PondBathView.cs`, `Garden/View/PetController.Towel.cs`, `Garden/View/GardenHabits.cs` BushDry, `Garden/Scenery/DigSpotGen.cs`).** Dat: "Intro khi vừa mở game: hiện tổng quan khu vườn với layout và bé đúng thực tế, sau đó zoom từ từ về bé", "thêm việc lau cho bé sau tắm nữa (hoặc bé tự lắc người như hiện tại, sau đó chui vào 1 bụi cây sạch nào đó để lau người trong đó, thỉnh thoảng thôi)", "thỉnh thoảng cho bé bơi ra xa tắm full người luôn (việc này tuỳ vào brain bé muốn như nào lúc đó)".
  - **Mở game**: toàn cảnh vườn thật (bố cục + bé đúng chỗ), giữ 1,4 s rồi lượn 5,2 s về góc camera quen; chạm bất kỳ thì tua nhanh.
  - **Tắm do bộ não chọn**, mỗi lần 3 thứ: kiểu tắm (kiểu quen của loài, lội, bơi, **bơi xa ngụp cả người**), cảm giác lúc chạm nước (lạnh / tò mò / thích / vui), cách làm khô (tự chải / **chờ bạn lau khăn** / **chui bụi cọ người** / phơi nắng). Theo loài, tâm trạng, thích nước, tính cách, giờ, mưa nắng, độ bẩn, sức và lần tắm trước (ít lặp kiểu vừa tắm; vừa kêu lạnh thì lần sau ít kêu nữa).
  - **Lau khăn** chỉ khi bạn bảo bé đi tắm (bạn đang ở đó); xoa lên lưng bé tới khi khô = 1 việc chăm sóc (+vui, +tình thân, tập Chăm sóc); rắn / rùa không chờ lau. Chui bụi chỉ khi vườn có bụi và trời không mưa; loài vảy / chim / rồng không chui bụi.
    - **Khăn bông thật (26/12, `Garden/Scenery/{TowelGen,TowelCloth,TowelMotion,BodyShell}.cs`, shader `PawAI/Towel`):** khăn gấp tư nằm trên cỏ cạnh bé; chạm bé thì khăn bung ra vắt qua lưng, chà theo tay, dồn nếp, buông 2 bên hông; lông khô là khăn tự cất. Khăn to nhỏ theo thân bé, không che đầu, không xuyên vào thân. Giữ bằng code, không gen model: vải phải uốn theo từng bé.
      - **Trùm kín, dễ thấy (02/01/2027, Dat: "Khăn lau hiện tại hơi khó xem. Làm khăn trùm lên bé nhiều hơn"):** khăn to gấp đôi (62 × 44 cm), choàng từ mông tới vai, phủ 2 bên hông, 2 góc trước ôm qua vai nên nhìn từ phía mặt bé vẫn thấy. Màu xanh dương viền kem; bé lông xanh hoặc tím thì khăn vàng nắng (`TowelGen.BathFor`). Cách lau giữ nguyên. Ảnh `Docs/art/78_khan_tam_trum.jpg`.
    - **Khăn ấm lúc bé ốm (27/12, Dat: "Đổi luôn khăn ấm"):** cùng vải thật, nhìn là biết khăn khác: khăn mặt nhỏ, cam đào, viền kem, thêu dấu chân mèo, hơi ấm bay lên. Mỗi lần chạm bé ốm, khăn tự hạ xuống lưng, chà vài nhát rồi cất (1,5 giây), chạm tiếp thì lau thêm. Bé đang ngủ đắp chăn thì khăn lau trên mặt chăn. Tính lượt chăm vẫn ngay lúc chạm như cũ.
    - **Chăn lúc bé ốm ngủ (27/12, Dat: "Đổi luôn cái chăn"; `Garden/Scenery/{BlanketMotion,LieShell}.cs`, `Garden/View/{BlanketView,PetController.Blanket}.cs`):** chăn chần bông cam, đầu chăn viền kem, thêu dấu chân. Bé ốm nằm hẳn xuống thì chăn rơi nhẹ, phủ theo dáng đang nằm (cuộn tròn, nghiêng, ngửa, loaf), chừa đầu; chăn phập phồng theo nhịp thở, bé trở mình thì chăn rủ lại, dậy thì chăn cất. Ngủ trên cỏ dốc, đệm chòi hay ghế đều đắp đúng chỗ. Lượt chăm "đắp chăn" tính như cũ.
  - **Chỗ đào kho báu**: ụ đất mới xới + góc rương chôn ló lên thay dấu X; đào thì rương trồi lên mở nắp.
- **G62 · Quầy hàng làm lại + cân bằng Coin (18/12/2026, `Core/Economy/ShopGoods.cs`, `Economy/ShopService.cs`, `Economy/ToyShow.cs`, `Economy/EconomyForecast.cs`, `App/SceneFlowShop.cs`, `Garden/View/ToyShowView.cs`, `Garden/View/GardenHabits.Show.cs`, `Docs/ECONOMY.md`, `Docs/SHOP_MODELS_TODO.md`).** Dat: "Làm lại phần cửa hàng (không giữ các phần trước đó): Thức ăn (hạt, sữa, pate...) đều phải dùng tiền để mua; Mua thêm đồ chơi 1 lần cho bé: Pháo hoa (kèm hiệu ứng bắn pháo hoa) và bé chiêm ngưỡng pháo hoa hoặc sợ núp sau cây hoặc chui vào góc, bụi cây; Thuốc, Vitamin...: các vật phẩm cộng chỉ số năng lượng, chữa bệnh... kiểm tra và làm lại về tỉ lệ kiếm được tiền ... Tránh tình trạng thiếu tiền trầm trọng, hoặc dư tiền quá nhiều."
  - **Quầy bật mặc định** (`Features.Shop`, không còn là tính năng gác lại) vì thức ăn phải mua. Thẻ chính chỉ có 4 mục: Thức ăn · Đồ chơi 1 lần · Thuốc & vitamin (kèm nước tăng lực) · Túi đồ (`Economy/ShopMenu.cs`).
  - **22/12, bỏ các mục của quầy cũ** (Dat: "không giữ các phần trước đó"): phụ kiện, trang trí, đồ chơi vườn (`Features.DurableGoods`), hạt giống (`Features.SeedShop`), quảng cáo (`Features.ShopAds`) đều tắt. Món đã mua vẫn còn. Bé chưa có đồ chơi được tặng quả bóng; lên Adult vẫn tặng 1 món trang trí theo hệ; lên Ultimate tặng 120 Coin thay vương miện.
  - **Túi đồ** (`GameSave.Bag`, file lưu bản 16, của người chơi: bé mất vẫn còn). Mua theo gói, mỗi món có trần trong túi (chặn mua dồn). Mua thuốc / pháo xong hỏi "Dùng ngay / Cất vào túi".
  - **Thức ăn** (1 phần = 1 bữa ở khay): Hạt 5 bát / 40 · Táo 4 / 24 · Sữa 4 / 28 · Cá 3 / 33 · **Pate** 3 hộp / 42 (món mới: no 40, vui 14, chén nông, bé liếm) · Cháo 3 / 27 (bé ốm chỉ ăn cháo). Khay chòi ăn lấy từ túi, thẻ chọn món ghi "còn N" / "hết"; hết thì "Ra quầy mua".
  - **Lưới đỡ**: túi mở đầu 6 hạt + 2 sữa + 2 táo + 1 vitamin; **bát cứu đói** khi túi hết món ăn được + ví không đủ mua gói rẻ nhất + bé đói (no < 35), tối đa 2 bát / ngày; lần ốm đầu thuốc là quà.
  - **Thuốc & vitamin**: Thuốc cảm 50 (chữa Ốm, không chữa Nguy kịch), Thuốc đặc trị 120 (chữa cả Nguy kịch), Vitamin 3 viên / 36 (+15 năng lượng +10 vui, 1 viên / ngày có tác dụng), Nước tăng lực 25 (+35 năng lượng). Không cho dùng khi không cần (đang khỏe, đầy sức ≥ 92, đã uống thuốc đợt này).
  - **Đồ chơi 1 lần**: Pháo hoa nhỏ 40 (3 quả), Pháo hoa lớn 90 (8 quả), Đèn trời 30. Màn bắn pháo và thả đèn làm lại ngày 26/12: xem G83; bé diễn theo 21 kịch bản: xem G115.
  - **Bé phản ứng theo tính cách** (`ShowRules.Fear` = nhát (1 − gan dạ) + tính cách (Nhút nhát, Thất thường sợ hơn; Tò mò, Nóng nảy, Kiêu hãnh ít sợ) + pháo lớn ồn hơn − quen dần sau mỗi lần xem + chút ngẫu nhiên): sợ < 0,4 **ngồi ngắm** (mỗi tiếng nổ nhún lên reo, +22 vui); < 0,62 **núp sau gốc cây** ló đầu nhìn, nổ to thì rụt lại (+10 vui); cao hơn: **chui bụi** nằm im, bụi run theo tiếng nổ, hoặc (≥ 0,82 / không có bụi gần) **trốn vào góc ổ ngủ** quay lưng co rúm (−4 vui). Hết pháo thì chui ra liếm lông / vẫy đuôi. Đèn trời: luôn ngồi ngắm. Bé ngủ / ốm thì không đốt được.
  - **Thu nhập giảm, đồ lâu dài ×1,5** (bảng đủ ở `Docs/ECONOMY.md`): quà chuỗi ngày 10…60, nhiệm vụ 6–12 + xong cả 3 là 15, kho báu 5–10, quà tình thân 4–8, điều ước 4, quảng cáo 10, hình nộm 2 / 4 / 6, PvP 20, Thám hiểm 6 + 2 × màn (22/12: 4 + màn); phụ kiện 120–380, trang trí 180–450, đồ chơi vườn 90–200, gói hạt 25–60.
  - **Mô phỏng 30 ngày, tính lại 22/12** (`EconomyForecast`, `Tools/EconomyBalance`): bản 18/12 bỏ sót Coin của Leo tháp, sổ quái, 1vs1 và sinh nhật. Tính đủ, quầy không còn đồ lâu dài, thưởng tháp / thám hiểm / sổ quái đã giảm: ví ngày 30 là 897 (chơi ít) / 1.335 (thường) / 1.761 (cày), ví thấp nhất > 270. Coin sẽ dư dần sau tháng đầu nếu không có chỗ tiêu lâu dài mới. Bảng đủ ở `Docs/ECONOMY.md`.
  - **Model**: 14 ô (`Zone_Shop` + 13 `Shop_*`) chừa sẵn, thả file vào `Resources/Garden/Props/` là dùng; chưa có file thì quầy / hộp pháo / đèn trời dựng bằng khối. Bỏ ô cũ `Prop_Treat`, `Prop_Drink`, `Prop_Medicine`. (18/12 tối: đã có đủ 14 model.)

- **G63 · Leo tháp làm lại phần nhìn: tháp 3D, 10 sân đấu, hiệu ứng, HUD kính tối (22/12/2026, `Garden/Scenery/Tower*.cs`, `Battle/Tower/{TowerMapModel,TowerDuelCam}.cs`, `Battle/View/{TowerMap*,TowerArt,TowerStage,TowerArena*,TowerGhosts,DuelSceneArena,DuelFxArena,DuelHudTower,DuelNumbers}.cs`, shader `PawAIArena*`, `PawAIGhost`).** Dat: "làm UI phần leo tháp đi, tôi cần UI menu chọn tầng tháp đẹp hơn. Cảnh trong trận leo tháp cũng phải đẹp và hiệu ứng nhiều"; góp ý "làm kiểu 3D hơn nhé", "làm thêm hiệu ứng nữa nhé". Mục này chỉ là phần nhìn: đếm 3 · 2 · 1, điều khiển tay, hệ của quái (tầng 6–45 vẫn giữ hệ) và luật trận 1vs1 đều như cũ; cách đánh của đối thủ đổi 22/12 ghi ở **G53**.
  - **Bản đồ tháp = tháp 3D thật:** 100 bệ đá xoắn quanh thân tháp, 10 khối mỗi khối 1 kiểu kiến trúc + trời + ánh sáng riêng, vuốt thì máy quay chạy vòng lên. Tầng đã qua: bệ sáng + sao; tầng đang tới: cột sáng, bé đứng đó; tầng khóa: tối + ổ khóa; tầng trùm: ban công lớn, cờ đỏ, trùm đứng thật (chưa mở thì là bóng đen); tinh anh / thử thách có dấu riêng. Cột phải = 10 nhóm tầng, chạm để nhảy tới.
  - **Thẻ tầng (kính tối, nằm dưới, không chặn màn):** đối thủ, hệ + khắc hệ, luật bãi, 3 điều kiện sao, thưởng lần đầu / đủ sao / rương / danh hiệu, lực chiến bé so với gợi ý, nút "Vào trận". Vườn tạm dừng + ẩn HUD khi mở bản đồ.
  - **10 sân đấu theo nhóm tầng:** sân đá tròn có ấn phát sáng riêng, cổng lên tầng, cảnh quanh sân + trời + sương + hạt bay riêng (rừng nấm, hồ sương, đồi gió, hang pha lê, hồ dung nham, đầm lầy, đồng tuyết, sa mạc, thành cổ, đỉnh sấm). Tầng trùm thêm cờ, chậu lửa, ánh đỏ. Đồ của luật bãi (cột pha lê, vũng lầy, đèn) đứng đúng chỗ luật tính. Bố cục đổi theo số tầng.
  - **Diễn trận:** ra trận: bé rơi xuống, đối thủ hiện từ khói bóng, ấn giữa sân sáng, máy từ cổng lùi ra rồi cất lên góc đánh trước "ĐÁNH!". Thắng: đối thủ tan thành bụi sáng, bé nhảy về trước cổng, cổng mở, pháo hoa. Thua: máy lại gần bé, sân nguội màu, đối thủ bước tới đứng cạnh bé (`TowerDuelCam.LoseTurn` chọn góc máy + chỗ đứng để màn dọc nào cũng thấy trọn cả hai). Bấm "Tầng N": bé chạy vào cổng, chớp vàng sang tầng sau.
  - **Hiệu ứng khi đánh:** sóng sáng chạy trên mặt sân + ấn bừng màu hệ khi ra chiêu, bóng mờ khi lướt, cột sáng 8 nút khi Tuyệt chiêu, khựng hình + tia khi chí mạng / đỡ / phản đòn, sân tối + đỏ khi trùm nổi giận. Số sát thương vẽ trên HUD, đòn nhiều nhịp cộng dồn; hút máu gom tới 3% mới hiện số. Quầng sáng chồng nhau thì tự dịu, không che 2 bé.
  - **Đọc trận trên HUD:** thanh THẾ của trùm / đầu đàn (đầy = phá thế, vồ ngay), vạch chia giai đoạn trên thanh máu, nhãn trạng thái (CHOÁNG — VỒ ĐI!, GIAI ĐOẠN 2, NỔI GIẬN), bảng mục tiêu sao còn đạt được hay không, vòng canh đỡ thu dần tới lúc lóe vàng. Chữ nổi tự xếp hàng, không chui sau đồng hồ, không đè chữ lớn giữa màn, dấu ! và bong bóng.
  - **Trùm biết nói** (`VillainTalk`, `DuelBubble`): 10 trùm × 5 câu (ra trận, sang giai đoạn 2, nổi giận, thắng bé, gục). Bong bóng kính tối trên đầu trùm, tự tan, không nhận chạm; chữ lớn đang hiện thì bong bóng chờ. Tầng trùm: trùm nói câu cuối, bé về tới cổng rồi mới hiện "THẮNG!".
  - **10 giây cuối:** chữ "CÒN 10 GIÂY!", tiếng tích tắc, mẹo "Hết giờ thì so máu" kèm bé đang hơn hay kém.
  - **Thẻ kết quả nằm dưới** (không che cảnh): sao, 3 mục tiêu sao ghi rõ đạt / chưa đạt, Coin, từng khoản thưởng, 4 số đo, 2 nút ("Tầng N · TRÙM" khi tầng kế là trùm). Thua tầng trùm cao thì máy quay hạ thấp cho thấy cả trùm đứng sau bé.
  - **Hình đối thủ:** gai bóng cắt lưới model để mọc đúng đường sống lưng, bám xương, dựng đứng khi gồng (`SpineThorns`). Heo Rừng, Thủ Lĩnh Heo Rừng, Người Đá Pha Lê là 1 lưới da liền bám xương thay khối ghép (`MonsterSculpt`, `MonsterCrystal`). Người Đá Dung Nham tầng 50 mặc đá nứt dung nham, rực lên lúc lấy đà (`Mon_LavaGolem_Albedo`, tô lại từ ảnh Người Đá).
  - **Không cháy trắng:** `GlowFx.Protect` đo tổng sáng phủ lên thân 2 bé, vượt mức của sân thì riêng lớp phủ thân dịu bớt. Sân sáng (sa mạc, tuyết) chịu ít hơn sân tối.
  - **Nhẹ cho máy tầm trung:** không thêm đèn thật (ánh sáng là số trong shader), mỗi sân ≤ 50.000 đỉnh, bản đồ ≤ 100.000 đỉnh trong khung, lưới dựng ở luồng nền từ lúc bấm nút, mọi hạt sáng 1 lần vẽ. Máy yếu (< 2,5 GB RAM hoặc mức hình thấp nhất) bớt hạt + bỏ bóng đổ. Thiếu shader hoặc lỗi thì tự về cảnh cũ.

- **G64 · Vườn làm lại phần nhìn: thật hơn, yên bình hơn (23/12/2026, `Garden/Scenery/{Foliage,TreeGen,Rocks,CropGen,TrinketGen,BirdGen,BirdLife,WildLife,DuckLife,KoiLife,Atmosphere}.cs`, `Garden/View/Garden{Dressing,Birds,Ducks,Wildlife,Koi,Mist,Atmosphere,Puddles}.cs`, shader `PawAI{Terrain,Scenery,Water,Sky}`).** Dat: "làm lại cảnh quan vườn cho đẹp và hay hơn… vườn cần đẹp hơn và yên bình hơn. Giống thật hơn".
  - **Không đổi lối chơi:** địa hình, hồ, chỗ đặt đồ, 6 bụi cho bé trốn, 3 luống rau, chỗ đào kho báu, chỗ chim đậu giữ nguyên vị trí và luật. Bé qua được cầu gỗ mới bắc qua suối.
  - **Vòm hồng** (Dat 23/12: "vòm hồng tìm chỗ nào đặt cho hợp lý hơn nhé"; `GardenSpots.Decor`, `Features.FlowerArch`): bắc ngang đầu lối dạo ven hồ, đi từ sân đá giữa vườn ra ghế ngắm hồ là chui qua vòm, rồi tới dây đèn lồng và cầu gỗ. Vườn nào cũng có sẵn như cái ghế. Khung gỗ trắng, hồng leo mọc theo đất thật, chân kê đá. Chỉ 2 chân cản đường; vùng chạm là 2 chân + phần vòm trên cao, chạm vào khoảng trống giữa vòm vẫn trúng đất, ụ đào hay ghế phía sau. Nhường chỗ cho vòm: 1 trong 12 chỗ đào kho báu dời từ (1,8; 1,8) sang (3,9; −3,3), quả bóng dời về (1,2; 0,75).
  - **Thú hoang** (chỉ để ngắm, không chạm được): 5 cá koi lại gần khi bé ngồi yên bên bờ; vịt mẹ + 3 con bơi, ngủ, tránh khi bé tới (nước chỉ gợn mềm sát thân, không có vệt dài sau đuôi); chim sẻ, oanh, bạc má đậu rào, nhảy mổ, bay khi bé lại gần ~2 m; thỏ ra ăn cỏ ban ngày, nai chỉ ra bìa rừng lúc sớm và xế chiều (khoảng 5–9h và 16–19h); đêm hoặc mưa thì về. Bé chặn mất đường chạy thì thỏ, nai lách sang bên chứ không lao xuyên qua bé.
  - **Theo giờ:** sương trên hồ 4–9h, khói bếp sáng / trưa / chiều, đom đóm + đèn bão + đèn đá + cửa sổ nhà sáng khi tối và in bóng xuống hồ. Mưa: đất và đồ gỗ sẫm ướt, vũng nước đọng rồi cạn dần.
  - **Luống rau:** đất ngấm nước sẫm dần khi tưới, từng cây lớn tại chỗ của nó; 4 loại cây và 5 giai đoạn như cũ.
  - **Máy yếu** (`Core/Settings/FrameGovernor.cs`, `FrameGuard`): dưới 42 hình/giây suốt 8 giây thì hạ độ nét cảnh 3D 1 nấc (tối đa 2 nấc) và thu gần vùng cỏ dày, chữ và nút vẫn nét. Hạ rồi mà không nhanh hơn thì trả lại. Dùng chung cho vườn, đi dạo, săn quái, tháp, 1vs1.
- **G65 · Sân 1vs1 mới: sới hội làng (23/12/2026, `Garden/Scenery/DuelCourt*.cs`, `Battle/View/TowerArenaCourt.cs`, `DuelSceneArena.cs`, `DuelHudTower.cs`).** Dat duyệt "làm lại sân 1vs1 theo kiểu mới". Chỉ đổi phần nhìn: luật trận, điều khiển tay, cân bằng 5 hệ, giao thức mạng giữ nguyên (G52).
  - **Cảnh:** sới đất nện tròn viền rơm bện, cổng làng mái ngói, 2 trống hội, cờ hội 2 bên mang màu hệ của từng bé, dây đèn lồng, cây đào, mấy con thú nhỏ ngồi xem và nhìn theo trận, làng trên đồi. Dựng bằng đất, cỏ, cây, đá của vườn mới.
  - **Theo giờ trong vườn lúc vào trận:** ban ngày nắng, chiều nắng thấp bóng dài, tối có trăng + đèn lồng + đom đóm.
  - **Ra trận:** thẻ "SỚI HỘI LÀNG · ĐẤU HẠNG / ĐẤU TẬP", 2 bé lần lượt nhảy vào sới, trống hội đánh theo 3 · 2 · 1 (`SoundId.Drum`), rồi "ĐÁNH!".
  - **Hết trận:** thắng thì bé nhảy về trước cổng làng, trống dồn, pháo hoa, khán giả reo; hòa thì 2 bé đứng cạnh nhau trước cổng; thua thì đối thủ bước tới đứng cạnh, không giẫm lên bé.
  - **HUD** kính tối dùng chung với tháp (thanh máu 2 bên, đồng hồ, nhãn khắc hệ, 5 ô thao tác, cảnh báo 10 giây cuối). Thẻ kết quả nằm dưới, không che cảnh: Elo đếm chạy, bậc, Coin, bảng số đo 2 bên, nút đấu tiếp.
  - **Nhẹ máy:** khoảng 71.000 đỉnh cả sân, không thêm đèn thật; lưới dựng ở luồng nền từ lúc mở sảnh hoặc ghép được đối thủ. Thiếu shader hoặc lỗi thì tự về sân cũ.
- **G66 · Đi dạo làm lại: cảnh thật hơn, có chốn nhỏ để khám phá, việc nhỏ chữa lành (23/12/2026, `Garden/Walk/`, `Garden/Scenery/{Walk*,WaterMirror,TrinketGen}.cs`, `Walk/View/`, shader `PawAI{Sky,Water,Grass,Foliage,Mist,SunShaft}`).** Dat: "làm nét đến phần đi dạo đi, tôi cần việc đi dạo thú vị hơn, cảnh đẹp hơn. Thật hơn, mang tính khám phá chữa lành".
  - **Giữ nguyên luật G51:** bé dẫn đường, 1 tuyến "Đồi Cỏ và Suối", chuyến 4–8 phút, không thua, không đếm giờ, không bản đồ nhỏ / %, không Coin, 3 nút trên đường (Về nhà, Chụp ảnh, nút thứ ba đổi theo chỗ), cuối chuyến 1 bưu thiếp, tối đa 3 câu LLM.
  - **Cảnh:** camera hạ ngang tầm bé, đường mòn hẹp, cỏ hoa mọc sát đường. Mỗi khúc đường một cảnh: hầm anh đào, đồng hoa sao nhái, khúc dương xỉ, suối + thác, rừng bạch dương, đồi cỏ hồng, lối phong, rừng thông, dốc oải hương, đồi dã quỳ, lối cẩm tú cầu, ao sen. Có vệt nắng xuyên tán, sương sớm trên nước, hơi nước ở thác, khói bếp.
  - **8 chốn nhỏ** nằm khuất cách đường mòn 6–15 m, lối vào là vệt cỏ rạp (`WalkMap.Nooks`, `NookBook`):

    | Chốn | Việc nhỏ ở đó |
    |---|---|
    | Xích đu gốc sồi | chạm để đẩy bé đu, đẩy đúng lúc xích đu quay về thì cao hơn |
    | Thác thì thầm | thở chậm cùng bé theo đóa sáng nở khép (hít 4 s, giữ 1,5 s, thở ra 5,5 s), vài nhịp thì có cầu vồng |
    | Cây cô đơn | 7 ống chuông gió, chạm hay vuốt ngang đều thành nhạc |
    | Miếu mèo đá | mỗi lần ghé thắp thêm 1 ngọn đèn, tối đa 7, đèn cũ vẫn cháy |
    | Gốc cây rỗng | 11 cây nấm sáng, mỗi cây 1 nốt; để yên thì bé cuộn tròn, đom đóm bay ra |
    | Mỏm đá mây | mỗi lần ghé xếp thêm 1 viên đá (tối đa 7), ngắm hồ và ruộng bậc thang, chạm bé thì bé gọi, thung lũng vọng lại |
    | Cầu ao sen | thả thuyền lá, chạm nước đẩy thuyền, thuyền tới đâu sen nở tới đó |
    | Giàn hoa tím | kéo tay thì cánh hoa cuộn theo |

  - **Cách tìm ra:** đi ngang lối vào, bé dừng lại đánh hơi, nhìn vào trong rồi ngoái nhìn bạn, chờ 9 giây. Bấm "Theo …" thì cùng rẽ vào, không trả lời thì bé đi tiếp. Khi chưa tìm ra chốn nào thì bé tự dẫn vào; về sau bé tò mò mới tự rẽ (nửa mức tò mò). Mỗi chuyến bé rủ tối đa 3 lần, dẫn vào tối đa 2 chốn; chốn đã biết thì đi ngang chạm lối vào là ghé lại được. Biển ngã rẽ báo phía nào còn chốn chưa ghé. Bot cần 4–7 chuyến để tìm đủ 8 chốn.
  - **Ở chốn nhỏ:** nút lui đi, nhạc nhỏ lại, tên chốn hiện rồi tan. Không điểm, không làm sai được. Ở lại ít nhất 14 giây, ngừng chạm 24 giây thì bé tự đứng dậy, bấm Đi tiếp lúc nào cũng được.
  - **Sổ:** trang Đi dạo ghi chốn đã tìm + số lần ghé, chốn chưa tìm là ??? kèm 1 câu gợi ý. Tìm ra lần đầu thành kỷ niệm, bưu thiếp ghi tên chốn.
  - **Chạm cảnh dọc đường** (`WalkTouch`): nước gợn vòng, cây rụng lá đúng loại (đôi khi có chim vụt ra), hoa bay cánh, cỏ dậy gió, đêm chạm sao nối thành chòm sao. Chỉ đáp lại, không thưởng.
  - **Sự sống + tiếng theo chỗ:** chim nhỏ mổ hạt giữa đường (bé tới gần thì bay), bướm quanh hoa, cá koi + nhà vịt + chuồn chuồn ở ao, cò trắng trên hồ thung lũng. Tiếng suối, thác, lá, gió, chim to nhỏ theo chỗ đứng; cu gáy, gõ kiến vọng từ xa, tối và mưa có ếch.
  - **Đêm:** sao, ngân hà, trăng; đèn đường rọi sáng thật; xóm nhà dưới thung lũng lên đèn, in vệt vàng xuống hồ. **Mưa:** mây xám kéo kín, đường và gỗ ướt, bé ngậm 1 lá sen che đầu, giọt mưa nảy trên lá.
  - **Mặt nước soi cảnh thật** (`WaterMirror`): ghi 1 ảnh vòng bờ lúc dựng cảnh rồi shader dò tia phản chiếu trong ảnh đó, không cần camera phụ. Dùng cho ao sen và hồ thung lũng.
  - **Nhẹ máy:** cỏ dựng dần quanh bé ở luồng nền, đi qua thì huỷ (`WalkGrassView`); rời chuyến đi hay trận đấu thì trả bộ nhớ (`MemorySweep`). Đếm ngoài Unity: khúc nặng nhất (hầm anh đào) ~314.000 tam giác / 171 lượt vẽ, đa số khúc khác dưới 250.000 / 140. Máy yếu: 1 đèn đường thay vì 2, cỏ hoa tắt gần hơn, mưa thưa hơn, độ nét cảnh tự hạ (G64).
- **G67 · DNA hiện rõ trên model mèo + 2 hướng Dễ thương / Ngầu (24/12/2026, `Pet/Look/`, `Pet/View/CoatDress.cs`, shader `PawAI/ModelSkin`, `Tools/Blender/coat_masks.py`).** Dat: "Hiện tôi chỉ thấy mỗi thú trắng, chưa thấy dna… Có 2 hướng xây dựng hình ảnh là hướng ngầu (theo hướng chiến đấu) và dễ thương (theo hướng chăm sóc). Tất nhiên vẫn có thể có cả 2."
  - **Mỗi gene đều thấy được** trên cả 12 model (bảng gene ở mục 3): màu lông 3 gene, vằn / đốm, bụng sáng, chân và tai sẫm, mặt nạ / vệt trắng / má đốm, màu và dáng mắt, kiểu tai, kiểu đuôi, cỡ đầu, dài chân, độ mập, màu mũi. DNA không đổi, mã cũ vẫn đọc được. Gene sừng và cánh chưa hiện trên model mèo: sừng, cánh là của hệ.
  - **6 giống mèo khác hẳn nhau:** Mướp (đủ dải màu), Tam Thể (mảng cam + đen, mỗi bé 1 kiểu mảng), Xiêm (chóp sẫm, mắt lam), Mun (đen nhung, mắt vàng, có bé "tuxedo"), Tuyết (trắng có ánh màu, có bé 2 mắt 2 màu), Linh Miêu (lốm đốm, bờm má, túm lông tai).
  - **Phong cách theo cách nuôi** (`PetStyleRules`), 2 thang 0..1 độc lập, chỉ đổi hình, không đổi chỉ số:
    - Dễ thương = điểm Chăm sóc × mức chăm 7 ngày. Bé con sẵn 0,6, lớn dần còn 0,45 / 0,25 / 0,1. Mắt to, đồng tử + đốm sáng to, má hồng phúng phính, mõm ngắn, đầu to, chân ngắn, lông tơ.
    - Ngầu = điểm Sức mạnh + Tốc độ. Bé con tối đa 0,35, Child 0,6, Teen 0,85, Adult 1. Mày cau, đồng tử khe, kẻ mắt, vệt chiến binh màu hệ, ngực nở, chân dài, tai cao, hoa văn đậm.
    - Tập khoảng 80 điểm 1 hướng (chừng 3 ngày) là đi được 63% quãng đường. Nuôi cả 2 thì có cả 2: mắt to nhưng mày sắc, má tròn có vệt chiến binh.
    - Đối thủ trong đấu trường: hơi ngả về ngầu.
  - **Mắt và mũi vẽ bằng shader** đè lên mắt vẽ sẵn: đổi được màu, dáng, chớp mắt; đồng tử to nhỏ theo tâm trạng.
  - **Mắt thật hơn (24/12, Dat: "Mắt hơi to, nhìn hơi giả"):** khe mắt nhỏ lại, dáng hạnh nhân có khóe trong và khóe ngoài; mống mắt có thớ tỏa từ con ngươi, viền ngoài sẫm; con ngươi hình thoi như mèo thật; mí trên đổ bóng xuống lòng mắt; giác mạc ướt phản chiếu trời. Cỡ mắt nay đều nhau ở 12 model (ảnh `Docs/art/32`).
  - **Model riêng cho từng hướng** (`Cat_Teen_Cute`, `Cat_Adult_Fire_Cool`…) không bắt buộc: có file thì game tự dùng khi bé nghiêng từ 0,5. Prompt ở `Docs/MODELS_TODO.md` mục 6.
- **G68 · Mèo cử động có trọng lượng, lông bay, không xuyên vật (24/12/2026, `Pet/Motion/`, `Pet/View/FurShell.cs`, shader `PawAI/ModelFur`).** Dat: "làm nét model và xương, cách di chuyển, cử động, lông da bay trong gió không lỗi. Không đi xuyên vật thể cứng. Khi nằm xuống cũng khác, lúc đi rung rinh da, nhảy lên cũng khác. Cào tấn công cũng khác, xoay người cũng rõ".
  - **Xoay người:** thân xoay có đà, đầu và ngực ngoái vào trước, hông theo sau, đuôi quét ngược. Đứng tại chỗ mà xoay thì bước từng cặp chân chéo nhau. Bàn chân đã đặt xuống thì đứng yên trên đất.
  - **5 kiểu nằm:** nhân sư, ổ bánh mì, cuộn tròn, nằm nghiêng, phơi bụng. Bé dễ thương hay phơi bụng, bé ngầu hay nằm nhân sư. Trên ổ / ghế chỉ nằm gọn. Lưng có gai, vây, cánh (mọi Ultimate, Adult hệ Nước) thì không nằm ngửa. Ngủ lâu thì trở mình. Bụng và ngực tựa sát mặt đất, chỗ nào chìm thì chỉ nâng chỗ đó.
  - **6 kiểu nhảy:** bật 4 chân, xoáy người, nhún 2 nhịp, phóng lên chỗ cao, nhảy xuống, vọt qua (trong trận). Đều có lấy đà, co chân, vươn chân trước đón đất, nhún. Chạm đất thì bàn chân đứng yên, thân rơi tiếp rồi mới hãm lại.
  - **3 đường cào** đổi nhau: móc ngang, bổ dọc, móc ngược, luân phiên 2 chân. Thời điểm chạm của đòn không đổi nên cân bằng trận giữ nguyên.
  - **Thịt rung:** bụng, ngực, mông, 2 má. Mập rung nhiều, săn chắc rung ít.
  - **Lông:** 5 / 8 / 12 lớp theo cỡ bé trên màn hình, xa thì tắt; máy yếu tối đa 5 lớp. Lông ngả theo gió của vườn, bạt ra sau lúc chạy, bết khi ướt. Dài ngắn theo giống: Xiêm sát da, Tuyết và Linh Miêu dài nhất.
  - **Vật cứng:** đầu, ngực, mông, đuôi, bàn chân đều tránh tường, cây, đá, cột. Thân tự lùi tối đa 45 cm. Riêng lúc ăn, tắm, đậu trên ghế thì không tránh.
- **G69 · Trận 1vs1 + Leo tháp: chỉ vuốt để né, vẽ hình để ra đòn (24/12/2026, `Battle/Duel/DuelSimulation.Auto.cs`, `Battle/View/{DuelFxCombat,DuelHudMoves}.cs`, `DuelGestures.ForDuel`).** Dat: "ko làm phần di chuyển nữa. Chỉ giữ cách vuốt để né thôi. Và vẽ hình để ra đòn. Chạm cũng ko cần vì mode đang tự động đánh rồi… nhịp độ phải nhanh và cuốn. Hiệu ứng đánh nhau nhiều và đẹp". Săn quái giữ nguyên cách chơi G60.
  - **Bé tự lo phần chạy và cào:** lao vào, cào chuỗi 3 nhịp (nhát 3 là nhát kết: đau hơn, mang hiệu ứng hệ, đẩy lùi), rồi lượn sang bên hoặc bật lùi và lao vào lại. Tự vòng qua cột, tự bước ra khỏi vũng hại; **không** tự né vùng đỏ, đó là việc của người chơi.
  - **Vuốt = lướt né** theo đúng hướng vuốt (2,5 m trong 0,28 s, 2 lượt). Chữ **VUỐT!** và vòng vàng hiện đúng lúc vuốt là né chuẩn (0,24 s cuối). Vuốt đúng lúc mà lướt hẳn ra khỏi vùng đỏ vẫn tính né chuẩn. Kéo, chạm, giữ yên: không ra gì.
  - **Vẽ hình = ra đòn, 4 hình:** Vồ (chữ Z), chiêu hệ, khiên hệ, Tuyệt chiêu; hình theo hệ, in trên 4 thẻ dưới màn kèm thời gian hồi. Vẽ lúc còn thiếu chút hồi chiêu thì đòn chờ rồi tự ra. Vẽ đẹp mạnh hơn.
  - **Liên chiêu:** vẽ tiếp 1 hình KHÁC trong 2,2 giây thì đòn sau mạnh thêm 12% mỗi bậc, tối đa x5.
  - **Chiêu nhiều nhát trúng dồn** (mưa sao băng, phun lửa…): đứng yên ăn cả loạt, trước đây trúng 1 viên là miễn thương nên phần còn lại thành pháo hoa.
  - **Quái thường** bị cắt đòn / choáng 1 lần thì 2,4 giây sau không bị nữa: vẽ chiêu dồn dập không khóa cứng được quái.
  - **Hiệu ứng:** vệt cào riêng từng nhịp + dấu X ở nhát kết, vòng ấn lúc gồng, vệt chân lúc lướt, quầng + cột sáng theo bậc liên chiêu, vòng né dưới chân bé, khung cắt cảnh + vệt tốc độ lúc tung Tuyệt chiêu.
  - **Nhịp trận** (`Tools/DuelBalance -- nhip`, bot đánh như người chơi):

    | | Trước | G69 |
    |---|---|---|
    | 1vs1 dài | 36–39 s | 28–33 s |
    | Đòn trúng mỗi giây | 1,6–2,1 | 2,9–3,7 |
    | Chiêu mỗi 10 giây | 1,9–4,9 | 3,7–7,2 |
    | Phần trận im hơn 1 giây | 8–18% | 0% |
    | Leo tháp dài | 31–50 s | 21–37 s |
  - **Cân bằng** (`-- 60 matrix`, 1200 trận mỗi kiểu chơi): Adult / Ultimate mỗi hệ thắng 41–58%, hệ khắc thắng 53–66%; người quên hình khiên 35–59%. Hai bot né giỏi đánh nhau thì Nước còn ~31–33%.
  - **Leo tháp:** sức đánh từng tầng dò lại (`Tools/TowerBalance chinh`), cửa thắng của bé đúng chuẩn giảm dần từ ~96% (tầng 1) xuống ~29% (tầng 100). Mốc sao "trong … giây": thường 38, tinh anh 46, trùm 55.
  - **Mạng v8:** luật đổi nên game và máy chủ phải lên cùng lúc; bản cũ được báo cập nhật.
- **G70 · (thành cách chơi duy nhất của Săn quái từ G75) Săn quái "Vẽ đường săn" — bản thử, chỉ chương 1 (24/12/2026, `Battle/{HuntStroke,HuntPathConfig,HuntPathBot,HuntSimulation.Path}.cs`, `Battle/View/{HuntScene.Path,HuntHudPath,HuntFxPath}.cs`).** Dat hỏi "có nên đổi luôn Săn quái theo cách đánh mới ko? Hay tạo 1 mode riêng cho mới lạ" → chốt "làm thử Vẽ đường săn cho chương 1 đi". Ý: PvP + tháp là đấu tay đôi canh nhịp, còn Săn quái là quét cả đàn bằng một nét vẽ. Kiểu cũ (G60) **giữ nguyên**: chạm màn 1-1…1-6 thì chọn "Vẽ đường săn (thử)" hoặc "Săn kiểu cũ". Trong code, `HuntConfig.Path == null` là kiểu cũ.
  - **Vẽ một đường:** nhấc tay là bé lao theo đúng đường (17 m/s, không trúng đòn), chém từng con trên đường; chạy xong thì nhát kết nổ cùng lúc trên mọi con vừa chém (từ 2 con). Càng nhiều con trong một nét thì nhát kết càng mạnh (+18% mỗi con, tối đa 2,2 lần).
  - **Vuốt nhanh** (dưới 0,26 giây, gần thẳng, không trúng con nào) = lướt né theo hướng vuốt, tính từ chỗ bé đứng. Vẽ ra khỏi vùng đỏ cũng là né; ra lúc đòn còn dưới 0,55 giây là né chuẩn.
  - **Khoanh tròn quanh đàn:** gom cả đàn vào giữa rồi Baby xoáy cào, Child trở lên tung chiêu, đủ Nộ thì Tuyệt chiêu. Khoanh vào chỗ trống không mất chiêu.
  - **Vẽ xuyên qua quả:** hái cả dãy, đầy lại mực (màn 1-3).
  - **Mực:** đầy 12, mỗi giây hồi 5,5. 4 m đầu tốn 1 mực mỗi mét, phần sau nửa giá, một nét dài nhất 14 m. Đang vẽ dở một vòng tròn thì được vẽ nốt dù hết mực.
  - **Lúc đang vẽ** quái chậm còn 25% trong 1,1 giây đầu rồi nhanh dần lại, nên giữ ngón tay mãi không ngưng giờ được (từ 29/12 chỉ còn ở map 1, xem G96). Không vẽ thì bé tự cào con gần nhất trong 4,5 m, nhưng chỉ vậy thì không qua được màn nào.
  - **Quái:** cùng mục tiêu, cùng loài với màn cũ, thêm quái phụ (`Extra`) cho đông. Quái phụ không tính nhiệm vụ, không cho thêm quà, nên phần thưởng bằng kiểu cũ; chỉ hơn ở chỗ mỗi nét quét từ 4 con cho thêm 0,3 Sức mạnh. Chơi kiểu này chưa dạy bé tự đánh (`HuntMemory` học cách kéo để chạy).
  - **Đo bằng người chơi máy** (bé đúng tuổi của màn, 24 trận mỗi mức, `Tools/HuntBalance -- ve`):

    | Màn | Tay mới | Tay vừa | Tay giỏi | Dài |
    |---|---|---|---|---|
    | 1-1, 1-2, 1-3 | 100% | 100% | 100% | 22–34 s |
    | 1-4, 1-5 | 100% (còn 65–79% máu) | 100% | 100% | 24–39 s |
    | 1-6 trùm | 62% | 95% | 100% | 51–62 s |

  - **Chưa biết:** vẽ có sướng tay không, ngón tay có che mất đàn quái không. Phải thử trên điện thoại. Thích thì làm tiếp chương 2, 3 rồi mới bỏ kiểu cũ.
- **G71 · "Vẽ đường săn" dồn dập hơn (24/12/2026, `Battle/{HuntSimulation.Shapes,HuntPathConfig}.cs`, `Battle/View/{HuntScene.Shapes,HuntFxShapes,HuntHudSeals,ShapeLook}.cs`).** Dat chơi thử: "Kiểu pve vẽ cũng hay. Nhưng… hơi dễ do giết quái quá nhanh, làm nhiều quái hơn đánh cho sướng, vẽ hình nhiều hơn, thao tác vẽ cần làm nhiều hơn nữa". Số liệu ở G70 mà khác dưới đây thì theo dưới đây.
  - **Đông gấp đôi:** 68–87 quái mỗi màn (trước 25–36), ập ra liên tục, trên bãi tối đa 14 con. Quái trâu hơn, nên một nét không quét sạch nữa.
  - **Ấn trên đầu quái:** nhiều tốp 3–6 con, đầu đàn và trùm đeo 1–4 hình trên đầu. Còn ấn thì đòn thường chỉ ăn 12%; vẽ đúng hình lên nó là vỡ một lớp, vỡ lớp cuối thì nổ lây cả đám và choáng. Trùm bật ấn ở 80%, 52%, 25% máu, phá hết thì sụp 3 giây.
  - **5 hình, hình nào cũng là đòn** (vẽ lúc nào cũng được, không cần có ấn): **V** nện xuống nứt đất; **∧** hất cả đám lên; **Z** sét nhảy qua 6 con; **vòng tròn** gom đàn rồi tung chiêu; **xoắn ốc** gọi lốc hút quái 2,8 giây.
  - **Vẽ nối:** bé đang chạy vẫn vẽ tiếp được, tối đa 3 nét chờ. Mực hồi 6,5 mỗi giây, đang chạy vẫn hồi 60%. Điểm Sức mạnh thêm của nét quét: từ 5 con, 0,2 mỗi nét.
  - **Nhịp:** vẽ liền tay (dưới 2,2 giây một nét) thì mỗi nét mạnh thêm 4,5%, tối đa 12 bậc; trúng đòn tụt 4 bậc.
  - **Bão nét:** hạ quái, phá ấn thì đầy thanh Bão nét. Đầy rồi chạm màn: 4,5 giây quái gần như đứng yên, quẹt loạn xạ khắp đàn, nhát nào cũng trúng, cuối cùng nổ một phát.
  - **Đo bằng người chơi máy** (24 trận mỗi mức; khoảng thấp – cao là theo hệ của bé):

    | Màn | Tay mới | Tay vừa, tay giỏi | Dài |
    |---|---|---|---|
    | 1-1 | 58–79% | 100% | 35–65 s |
    | 1-2 | 62–79% | 100% | |
    | 1-3 | 83–95% | 100% | |
    | 1-4 | 75–100% | 100% | |
    | 1-5 | 62–100% | 100% | |
    | 1-6 trùm | 50–100% | 100% | |

    Không vẽ gì thì thua cả 6 màn. Tay mới thua nhiều hơn G70 là cố ý (màn 1-1…1-5 trước đây ai cũng thắng).
  - Bé lớn quay lại chương 1 cũng gặp quái mạnh lên theo bé, không còn quét một nét là sạch (bỏ từ 29/12, xem G96).
- **G72 · Hoạt cảnh cận mặt ở Săn quái (24/12/2026, `Battle/HuntCine.cs`, `Battle/View/{HuntCineStage,HuntCineLook,HuntScene.Cine,HuntFxUlt}.cs`, shader `PawAI/Cine`).** Dat: "Làm thêm các hoạt cảnh zoom cận mặt khi ra skill ultimate ở săn quái nhé. Làm cho nó điện ảnh lên, xem cho thích mắt. Hiệu ứng đẹp nhiều vào". Có ở cả kiểu săn cũ lẫn "Vẽ đường săn".
  - **Khi nào:** tung Tuyệt chiêu (Adult trở lên, đủ Nộ) và mở Bão nét (mọi tuổi). Trận **đứng yên** trong lúc xem, mọi sát thương của khung hình đó được giữ lại và nổ đúng lúc về bãi, nên luật và cân bằng không đổi.
  - **Tuyệt chiêu, 2,1 giây:** (1) máy vào sát mặt, bé nhìn thẳng vào ống kính, mắt lóe sáng; (2) cắt sang góc thấp, bé bung chiêu, tên chiêu đập vào màn; (3) máy lao vào mắt bé, chớp trắng, về bãi. **Bão nét, 1 giây:** mắt lóe rồi 3 vết cào xé ngang màn.
  - **Mỗi hệ 1 phông + 1 dáng:** Lửa (màn lửa, chồm lên vung 2 chân), Nước (xoáy nước, ngửa cổ rồi thổi), Ánh Sáng (hào quang vàng trên nền chàm, bật vút lên), Thép (tổ ong thép, nhảy lên giậm xuống), Bóng Tối (nhật thực tím, rạp mình rồi phóng).
  - **Lúc về bãi:** trận chậm lại 0,6 giây, sóng của hệ lan khắp bãi kèm trụ lửa / cột nước / tia nắng / gai thép / khói tím, rồi hạt hệ rơi thêm 1,5 giây.
  - **Trong lúc Bão nét:** cả bãi tối hẳn, vòng phép hai lớp quay dưới chân bé, sao bốn màu (hồng, tím, lam, vàng) cuộn quanh, mỗi nhát quẹt ra 1 vệt cào sáng đổi màu; hết giờ thì 4 vòng sáng nối nhau lan ra và cả bãi vỡ thành sao.
  - **Không ngắt nhịp:** mỗi trận chỉ lần đầu quay trọn, từ lần sau quay bản ngắn (1,1 giây; Bão nét 0,6 giây). Gõ nhẹ 1 cái là bỏ qua; tay đang vẽ dở thì không bị tính là bỏ qua.
  - **Đẩy máy** ngắn cho đòn đẹp (quét từ 5 con, vỡ ấn trùm, hạ đầu đàn / trùm), và máy tiến lại gần bé lúc thắng.
  - **Xem thử:** bảng DEV ▸ Săn, đang trong trận thì có hàng "Xem hoạt cảnh cận mặt" với 5 hệ + Bão nét. Chương 1 bé còn nhỏ nên tự nhiên chỉ gặp cảnh Bão nét.

- **G73 · Làm lại toàn bộ âm thanh (25/12/2026, `Core/Audio/SoundBank.cs`, `Core/Unity/Sfx.cs`, `Pet/View/{PetBodyAudio,PetVoicePlayer}.cs`, `Pet/Motion/BodyTouch.cs`, `Garden/Terrain/StepGrounds.cs`, file ở `Resources/Audio`, công cụ `Tools/AudioForge`, nguồn ở `Docs/AUDIO_CREDITS.md`).** Dat: "làm lại phần âm thanh. Tiếng kêu của bé, tiếng lúc chạm vào, tiếng di chuyển… Bé mèo thì âm thanh về mèo. Nhạc nền cũng cần làm lại. Các tiếng phản hồi cũng nên làm lại cho hay".
  - **Bỏ hẳn tiếng tạo bằng code.** Giờ là file thu / dựng sẵn: mỗi tiếng hay gặp có 3–8 bản, phát luân phiên, không lặp lại bản vừa phát, lệch cao độ nhẹ.
  - **Tiếng mèo thật**, cắt từ bản thu mèo thật, 13 kiểu theo tâm trạng: meo vui, gù "prrr" lúc mừng, chíp nhỏ lúc thương, meo hỏi, meo buồn, ngáp, ừ hử, mew ngắn, gầm gừ, từ chối, gắt + phì khi đánh, đau, gào trước Tuyệt chiêu. Baby kêu cao hơn 12%, Ultimate trầm hơn 10%. Gừ gừ là vòng lặp từ bản thu thật.
  - **Chạm:** vỗ nhẹ 1 cái = "bụp" mềm; chạm liền tay = chạm mũi + xù lông; vuốt = tiếng tay lướt trên lông theo đúng quãng tay đi, gừ gừ to dần khi vuốt lâu và nhỏ dần khi buông.
  - **Di chuyển:** tiếng chân phát đúng lúc **bàn chân chạm đất** (đọc từ bộ xương), 7 loại mặt đất: cỏ, đất, đá, gỗ, cát, lá, nước; trời mưa thì có thêm tiếng lép nhép. Đi rón rén gần như không nghe, chạy thì rõ. Có thêm tiếng bật nhảy, tiếp đất nhẹ / nặng, nằm xuống, lắc lông.
  - **Nhạc nền 6 bài** tự soạn, chơi bằng nhạc cụ thu mẫu, nối vòng liền mạch: Vườn ban ngày (2 phút 40), Vườn đêm (tự đổi khi vườn tối), Đi dạo, Trận đấu, Săn quái, Trùm (săn quái có trùm + tầng trùm ở tháp). Thêm đoạn ngắn riêng cho vào trận, trùm xuất hiện, tiến hóa, thắng, thua.
  - **Phản hồi:** nút, Coin, thưởng, liên chiêu, vẽ đúng hình đều lên cùng một thang nốt (Rê–Mi–Sol–La) hợp với mọi bài nhạc, nên bấm nhanh vẫn êm tai. Liên chiêu càng dài nốt càng cao.
  - **Trộn:** khoảnh khắc lớn (thắng, tiến hóa, hạ gục, trùm) thì nhạc tự nhỏ lại rồi to dần lên. Đối thủ trong trận nghe nhỏ hơn và lệch sang bên của nó.
  - **Dung lượng:** khoảng 16 MB. Tiếng ngắn nạp sẵn, nhạc đọc dần từ máy nên không tốn bộ nhớ.
  - **Giấy phép:** chỉ dùng mẫu CC0, phạm vi công cộng và MIT; bán game được, không phải ghi công trong game.
  - **Thêm loài sau này:** chó, thỏ… chưa có bộ tiếng riêng thì tạm dùng bộ tiếng gần nhất; muốn thêm thì thu / tìm bản thu rồi viết một công thức như `Tools/AudioForge/sfx/r_cat.py`.
- **G74 · "Vẽ đường săn": chạm để chạy, nhận hình chuẩn hơn, hoạt cảnh nhanh hơn, hồi chiêu chậm lại (25/12/2026, `Battle/{HuntSimulation.Walk,HuntGlyph,PathTouch}.cs`, số liệu ở `HuntPathConfig` và `HuntCine`).** Dat: "Mà mode pve đang k di chuyển được cũng hơi dở. Tap vào để di chuyển thì sao. Với lại cách vuốt ra đòn kĩ năng của pve thỉnh thoảng cũng đang detect sai. Hoạt ảnh khi dùng ultimate đang hơi lâu, làm nhanh hơn. Kĩ năng đang hồi skill nhanh quá". Chỉ đổi kiểu săn vẽ đường; PvP, Leo tháp và kiểu săn cũ giữ luật cũ (riêng hoạt cảnh ngắn thì kiểu săn cũ cũng hưởng).
  - **Chạm bãi:** bé chạy tới đó 6,8 m/s, không tốn mực, vẫn có thể trúng đòn. Dấu bàn chân mèo hiện ở chỗ chạm. Tới nơi giữ chỗ 1,6 giây: chỉ cào con sát trong 0,9 m, không tự lao đi. Vẽ là ngắt cú chạy ngay.
  - **Chạm quái:** chạy tới đánh đúng con đó tới khi nó gục (dấu vòng dưới chân nó).
  - **Phân biệt chạm với nét:** ngón nhích dưới 1,5% bề cao màn hình là chạm (dưới 0,16 giây thì cho trượt tới 2,6%). Bão nét giờ mở bằng **nút BÃO NÉT!** riêng, để chạm bãi không mở nhầm.
  - **Nhận hình (`HuntGlyph`):** đọc hình trên màn hình (cái ngón tay thật sự vẽ), không đọc trên mặt bãi đã bị nghiêng theo máy quay. Hình không đứt khi cạn mực: vẽ ra hình thì tốn đúng 1,4 mực, vẽ to nhỏ gì cũng vậy. Có ấn đang chờ thì hình của ấn đó được đoán rộng tay hơn.
  - **Đo bằng nét tay giả nguệch ngoạc** (run, méo, nghiêng, móc đuôi; 1200 nét mỗi hình, không có ấn chờ → có ấn chờ): V 99,8 → 100%, ∧ 99,4 → 99,9%, Z 95,7 → 98,3%, tròn 99,3 → 99,8%, xoắn 98,9 → 99,9%. Bộ nhận cũ với cùng loại nét này chỉ 7–70%. Nét chém thẳng, cong hay nối nhiều con bị nhận nhầm thành hình dưới 1%. Nét lượn vòng vèo qua đàn thì khoảng 1/4 thành V hoặc ∧, nhưng vẫn chém cả đường.
  - **Hồi chiêu:** nện 4 s, hất 6 s, sét 6 s, gom 4,5 s, lốc 11 s (trước không có hồi); chiêu hệ 10–13 s (gấp đôi). Thẻ hiện số giây còn lại. **Đang hồi vẫn vẽ để phá ấn được**, chỉ là không ra đòn của hình.
  - **Tuyệt chiêu, Bão nét là để dành:** Nộ đầy chậm còn 28%, Bão nét đầy chậm lại: khoảng 1 lần mỗi trận (trước 2–3); Tuyệt chiêu 1–2 lần mỗi trận với bé Adult trở lên.
  - **Mực** hồi 2,7 mỗi giây (trước 6,5), quái gục trả 0,35, phá ấn trả 0,8. Dãy quả màn 1-3 chỉ mọc tiếp sau khi hạ thêm 5 con, nên không chạm-chạy nhặt hết được.
  - **Hoạt cảnh:** Tuyệt chiêu lần đầu 1,1 giây (trước 2,1), các lần sau 0,55 (trước 1,1); Bão nét 0,62 / 0,36 giây (trước 1 / 0,6). Tên chiêu còn nằm lại lúc đã về bãi nên vẫn đọc kịp.
  - **Đo bằng người chơi máy** (40 trận hệ Lửa, Bóng Tối; 10 trận mỗi hệ còn lại): tay vừa thắng 100% cả 6 màn, trận 28–86 giây. Chỉ chạm mà không vẽ, hoặc không làm gì: thua cả 6 màn.

    | Màn | Tay mới thắng |
    |---|---|
    | 1-1 | 65% |
    | 1-2 | 57% |
    | 1-3 | 82% |
    | 1-4 | 55–90% theo hệ |
    | 1-5 | 47–80% theo hệ |
    | 1-6 trùm | 65–87% theo hệ |

    Bóng Tối là hệ khó nhất với tay mới. Số đo ở G71, G72 về mực, Bão nét và độ dài cảnh đã được thay bằng số ở đây.
- **G75 · (bản đồ 18 màn và số đo đã thay ở G96, cách đánh vẫn dùng) Săn quái chỉ còn "Vẽ đường săn", đủ 3 chương; bỏ kiểu cũ (25/12/2026, `Battle/{HuntScripts,HuntPathConfig,HuntSimulation*,HuntLearning,HuntPathBot,HuntTutorial}.cs`, `Battle/View/{HuntScene*,HuntHud*,HuntFx*}.cs`).** Dat: "Convert pve sang mode mới hết đi. Bỏ mode cũ". PvP + Leo tháp là đấu tay đôi (G69), không đổi.
  - **Đã bỏ hẳn:** kéo để chạy, nút Vồ / chiêu / Tuyệt chiêu, chạm để đỡ, giữ để bật khiên, bảng chọn kiểu săn. Chạm một màn trên bản đồ là vào thẳng.
  - **18 màn đều soạn đợt riêng** (`HuntScripts`). Mục tiêu, sao, quà, hạt rơi của từng màn giữ như cũ.

    | | Chương 1 | Chương 2 | Chương 3 |
    |---|---|---|---|
    | Bé | Baby → Child | Teen | Adult |
    | Quái đi đầu | Chất nhờn, Dơi | thêm Nấm đứng xa bắn | thêm Đá Rêu rất trâu, cuộn tròn lăn vào bé |
    | Ấn trên đầu quái | 1–2 lớp | 1–2 lớp, đủ 5 hình | 1–2 lớp, dày hơn |
    | Đầu đàn (màn 4) | 3 lớp ấn | 4 lớp | 5 lớp |
    | Trùm (màn 6) | Vua Chất Nhờn | Chúa Nấm | Người Đá Sương |

  - **Trùm tự bật ấn hộ thể** khi máu xuống từng mốc; mỗi trùm một bộ hình (`BossSealsOf`). Vẽ hết ấn thì trùm choáng, chém thỏa thích.
  - **Chiêu hệ + Tuyệt chiêu** ra khi khoanh tròn quanh đàn. **Khiên hệ** tự bật khi sắp dính đòn nặng.
  - **Bé học cách bạn vẽ** (`HuntRecorder` ghi, `HuntPilot` đánh lại): tỉ lệ từng kiểu nét (chém, V, ∧, Z, tròn, xoắn, vuốt né, chạm chạy), hay phá ấn không, hay né vùng đỏ không, nối mấy con mỗi nét, nghỉ tay bao lâu, hay nhắm con yếu hay con mạnh trước. Dạy đủ số trận như cũ thì mở nút **Tự đánh**; đang tự đánh mà chạm bãi hoặc vẽ là lấy lại tay. Số trận đã dạy giữ nguyên, riêng thói quen vẽ học lại từ đầu vì kiểu cũ không có nét nào.
  - **Mẹo lần đầu chơi** (`HuntTutorial`) còn 5 bước: chạm để chạy, vẽ xuyên đàn, vẽ hình phá ấn, vuốt né, khoanh tròn.
  - **Đo bằng người chơi máy** (bé đúng tuổi của màn, 5 hệ, 24 trận mỗi ô):

    | | Tay mới | Tay vừa | Tay giỏi | Dài (vừa / giỏi) |
    |---|---|---|---|---|
    | Chương 1 | 41–100% | 100% | 100% | 40–67 s / 27–55 s |
    | Chương 2 | 29–100% | 95–100% | 100% | 48–80 s / 34–58 s |
    | Chương 3 | 29–100% | 100% | 100% | 52–79 s / 42–61 s |

    Khó nhất với tay mới: 2-2 và 2-6 hệ Bóng Tối, 3-5 hệ Lửa (cùng 29%).

    Không vẽ gì, hoặc chỉ chạm: thua cả 18 màn. Bé nhỏ hơn màn 1 giai đoạn: tay mới gần như thua hết từ 1-4, tay vừa 20–100%, tay giỏi 60–100%. Bé lớn hơn 1 giai đoạn: dễ hẳn.
  - **Bé tự đánh:** lúc mới làm thắng 95–100% cả 18 màn dù chủ dạy dở; đã hạ xuống ngang người dạy ở G76.
  - **Hình:** dơi và chất nhờn chương 2 đổi sang màu sáng (tím, xanh chanh) vì màu cũ chìm vào nền rừng; mỗi cú né chỉ hiện 1 chữ.
  - **Sửa lỗi:** quái bị đẩy lọt vào đá trong lúc bé đang lao theo nét.
- **G76 — Bé tự đánh chỉ giỏi ngang người dạy** (Dat 25/12: "Giảm tự đánh xuống ngang người dạy đi"):
  - **Bé nhìn thêm 3 thứ:** chủ vẽ nhanh cỡ nào (mét bãi mỗi giây), lúc có ấn thì mấy phần số nét là vẽ ấn, và phong độ các trận gần đây (thắng, còn nhiều máu hay ít; trận cũ phai dần).
  - **Tay nghề của bé** = tốc độ tay của chủ, nhưng không vượt phong độ gần đây (`HuntPilot.SkillOf`): vẽ nhanh mà hay thua thì bé cũng hay thua. Chủ lên tay thì bé lên theo sau vài trận.
  - **Đo bằng người chơi máy** (dạy 12 trận mỗi chương rồi đánh 156 trận mỗi ô, 5 hệ; chủ thắng → bé tự thắng):

    | Người dạy | Chương 1 | Chương 2 | Chương 3 |
    |---|---|---|---|
    | Rất vụng | 58 → 33% | 57 → 40% | 57 → 54% |
    | Mới chơi | 65 → 62% | 78 → 65% | 65 → 78% |
    | Quen tay dần | 89 → 95% | 84 → 87% | 83 → 82% |
    | Chơi được | 98 → 98% | 97 → 97% | 96 → 96% |
    | Mới chơi, ẩu (kệ ấn, ít né) | 20 → 8% | 25 → 24% | 33 → 15% |
    | Chơi được, ẩu | 66 → 66% | 70 → 62% | 69 → 65% |

    Máu còn lại và thời gian mỗi trận cũng sát người dạy. Tay vừa và tay giỏi thắng gần hết thì bé cũng vậy.
  - **Bản lưu cũ** chưa có số đo tốc độ tay: bé đánh như người mới quen tay (tay nghề tối đa 0,25) cho tới khi chủ tự đánh thêm 1 trận. Nút Tự đánh đã mở thì vẫn mở.
- **G77 — Giao diện giấy + gỗ, menu vòng tròn, icon màu, mục Cài đặt riêng** (25/12/2026; Dat: "Làm lại toàn bộ giao diện menu, ô, chữ của game. Hiện tại đang không match style game lắm"; chọn sau 2 vòng demo: "vòng tròn quanh chân mèo ok, icon vẽ nhỏ lại… Thêm phần setting… Icon dùng loại icon mới… Style gỗ giấy ok… Chiêu dùng dạng lá bùa"; thay phần màu + menu của G57 và phần HUD kính tối của G63, G65). Ảnh trước / sau: `Docs/art/37_giao_dien_moi.jpg`.
  - **Chất liệu (`UiTheme`, `UiSprites`, `Ui` trong `Core/Unity`):** thẻ = giấy kem trong khung gỗ, tiêu đề = tấm biển gỗ có cành lá; thứ nằm trên cảnh 3D (tên bé, Coin, thanh máu, đầu bản đồ tháp) = ván gỗ; dòng nhắc = gỗ sẫm hơi trong. Nút chính màu lá, việc cần chú ý + vào trận màu mật ong, nút phụ gỗ nhạt, đóng / hủy giấy trắng. Đỏ gạch chỉ cho cảnh báo.
  - **Chữ:** Grandstander 600 / 800 (OFL, `Docs/FONT_LICENSES.md`), đủ dấu tiếng Việt, khung dòng 1,34 em. Chữ trên giấy màu mực nâu, chữ trên gỗ màu kem.
  - **Icon màu (`UiArt`, `Resources/UI/Icons/*.png`):** phần lớn chụp từ chính model trong vườn (tô hạt, hòm thư, biển chỉ đường, hình nộm…), còn lại thổi phồng từ icon nét. `Ui.Disc` / `Ui.Art` tự dùng hình màu nếu có, không có thì về icon nét. Dựng lại: `Tools/Icons`.
  - **Menu chân mèo (`ActionMenu`):** các nút tròn bung thành 2 vòng cung quanh nút góc phải dưới, vòng trong là việc hay dùng: Cho ăn, Trò chuyện, Ra ngoài; vòng ngoài: Đấu trường, Nhật ký / Sổ tay, Hòm thư, Cài đặt. Bỏ "Chơi bóng" (Dat: "Bỏ đi"): quả bóng trong vườn vẫn chạm để đá, vuốt để ném.
  - **Cài đặt** tách khỏi hòm thư (`SceneFlow.OpenSettings`): bật / tắt âm thanh, nhạc nền, ngày đêm theo giờ máy, nhắc chăm bé (máy có thông báo); đưa camera về mặc định, bộ não AI, biệt danh, mã chuyển máy (có máy chủ), xem lại hướng dẫn, chép mã DNA; dòng tài khoản + phiên bản. **Hòm thư** (`OpenMail`) chỉ còn quà ngày + nhiệm vụ.
- **G78 — Ra chiêu bằng lá bùa** (25/12/2026, `Battle/{CardTouch,RuneTrace}.cs`, `Battle/View/{SkillFace,CardMotion,GestureLayer,RuneGlyph}.cs`; Dat: "Nếu bấm vào lá bùa hoặc kéo thả lá bùa lên trên thì hiện nét vẽ ánh sáng hướng dẫn vẽ theo để tung chiêu đó. Còn nếu tự vẽ khớp với chiêu nào thì animation phóng to lá bùa đó"). Dùng chung cho săn quái, 1vs1, tháp; sát thương, hồi chiêu, mực, Nộ giữ nguyên.
  - **Chọn chiêu:** chạm lá bùa, hoặc kéo nó lên rồi thả. Nét sáng bay từ lá bùa ra: săn quái thì nằm ngay trên đám quái đáng đánh nhất (ưu tiên con đang đội hình đó), 1vs1 / tháp thì nằm dưới giữa màn. Có chấm xanh chỗ bắt đầu, mũi tên chỗ kết thúc; ngón tay lần tới đâu nét hóa vàng tới đó.
  - **Lần theo gần trọn nét (88%) là ra chiêu**, dù tay run, vẽ chậm hay vẽ ngược từ cuối. Nhấc tay sớm: "Chưa hết nét, vẽ lại nhé", không tốn mực. Vẽ rõ ra hình khác thì ra chiêu của hình khác.
  - **Tắt nét sáng:** ra được chiêu, chạm lại lá đang chọn, chọn lá khác, hoặc 6 giây không đụng tới. 1vs1 vẫn vuốt né bình thường lúc nét đang mở.
  - **Lá đang hồi:** còn tối đa 1,2 giây thì vẫn mở (vẽ xong là vừa kịp); lâu hơn thì lá bùa lắc và ghi còn mấy giây; chưa mở / chưa đủ Nộ thì nói rõ.
  - **Phân biệt kéo bùa với vẽ, vuốt né** (ngón tay đặt đúng trên lá bùa): đi lên gần thẳng = kéo; đi ngang, đi xuống hoặc bẻ hướng = vẽ / vuốt như mọi chỗ khác, tính từ chỗ đặt tay. Kéo lên rồi đưa về chỗ cũ = thôi. Ảnh: `Docs/art/38_ra_chieu_la_bua.jpg`.
  - **Vẽ tự do** như cũ. Đúng chiêu nào thì lá bùa đó phóng to 1,7 lần lên trước cả hàng, vòng sáng lan ra, 0,85 giây rồi về chỗ.
- **G79 — Dạo cùng bé: nhịp theo ý bé, máy quay tự chỉnh, ảnh vào thư viện máy** (Dat 25/12: "Tùy vào brain bé đang muốn gì mà có thể đi nhanh hơn, phần lông của bé cũng đang rung rung khá nhiều… Thêm nhiều cách chỉnh góc camera… hiện hình chụp nhưng không dismiss được. Nút chụp ảnh lưu thẳng về gallery máy đi"; bổ sung G51, G66):
  - **Nhịp đi** (`WalkPace`): thong thả ×0,78 · thường ×1 · lon ton ×1,5 · chạy ×2,25. Tốc độ thường theo tuổi: Baby 0,95 · Child 1,05 · Teen 1,2 · Adult 1,28 · Ultimate 1,35 m/s. Đổi nhịp có đà (+1,9 / −2,4 m/s²), trên cầu và đá bước thì tự đi cẩn thận.
  - **Vì sao nhanh:** ham chơi, hiếu thắng, vui; tò mò góc nhỏ phía trước; sắp tới chỗ thích nhất; thấy bạn thú quen; đánh hơi chốn lạ; mưa; đói mà gần nhà; thấy cổng vườn. **Vì sao chậm:** buồn ngủ, mỏi chân, buồn, lười, quấn bạn. Mỗi lý do có điểm theo tính nết + nhu cầu, chọn có chút ngẫu nhiên. Có 1 câu nhỏ nói bé đang muốn gì (cách nhau ít nhất 14 giây).
  - **Nút "Giục bé":** còn sức thì bé chạy hoặc lon ton 10–14 giây, mệt thì bé chịu, có câu báo.
  - **Hết rung:** bước càng dày thì thân nhấp nhô càng ít; mèo giữ đầu trôi thẳng, cổ co duỗi bù; chân ngắn chuyển sang chạy nảy sớm hơn thay vì guồng chân; lông không ăn theo nhún của từng bước; cảnh đi dạo dời từ 3000 m về 720 m so với gốc toạ độ (số thực 32 bit ở 3000 m chỉ mịn 0,24 mm trong khi các lớp lông cách nhau ~0,8 mm).
  - **Máy quay** (`WalkOrbit` + `WalkCamera`): kéo 1 ngón để xoay quanh bé, chụm / xoè 2 ngón để xa gần (0,8–6,5 m), nút "Góc máy" có 6 góc sẵn: Sau lưng, Bên hông, Trước mặt, Trên cao, Sát đất, Cận mặt. Góc bạn chọn được giữ, lần sau vào vẫn nhớ. Bé nhỏ thì máy tự lại gần; đổi góc mà phải vòng qua hông bé thì máy lùi ra cho thấy trọn thân rồi mới lại gần. Máy tự né thân cây, đá và rẽ cỏ cao chắn trước ống kính. Ngã rẽ, lối nhỏ, chốn nhỏ thì máy tạm quay theo cảnh rồi trả lại góc của bạn.
  - **Tấm ảnh lúc về:** đóng bằng nút X, vuốt sang bên, chạm ra ngoài hoặc nút Back; không làm gì thì khoảng 7 giây tự trượt đi (đang chờ câu bé viết thì thêm vài giây). Đóng sớm thì câu bé viết vẫn vào album.
  - **Nút Chụp ảnh:** ảnh nét (cạnh ngắn 1440 px, không dính nút bấm) lưu vào thư viện ảnh, album **PawAI**. Android 10 trở lên không hỏi quyền; Android 9 trở xuống hỏi 1 lần. iOS xin quyền chỉ thêm ảnh (G84). Tắt được trong Cài đặt.
- **G80 — Ánh sáng khi ra chiêu** (25/12/2026, `Battle/View/{LightCanvas,RuneGlyph,FingerLight,Sparks,GestureLayer}.cs`, `GlowFx.DrawBand`; Dat: "Làm đẹp phần hiệu ứng hướng dẫn ra chiêu và phần ánh sáng vuốt ra chiêu"). Chung cho Săn quái, 1vs1, tháp; chỉ là hình, luật nhận nét và thời gian giữ nguyên.
  - **Nét hướng dẫn:** nét cọ màu của chiêu có lõi sáng + viền mực, tự viết ra trong 0,32 giây; chỗ bắt đầu là đồng giấy in dấu chân mèo, cuối nét hất thành mũi tên, đốm sao chạy đúng chiều vẽ, vòng phép mờ xoay sau nét. Ngón tay lần tới đâu nét hóa vàng tới đó.
  - **Ngón tay:** 1 dải sáng liền màu chiêu, lõi trắng, sao ở đầu ngón tay, tàn sao rơi dọc đường; nhấc tay thì cháy dần từ đuôi. Săn quái chỉ kéo đuôi ngắn vì nét chính nằm trên đất (nét trên đất cũng thành dải liền). Đọc ra hình nào thì đuôi ngả màu hình đó.
  - **Vẽ trúng:** ấn mẫu bừng vàng, vòng phép bung, sao văng. **Vuốt né:** 3 làn gió cong.
  - **Chi phí:** mỗi lớp 1 lưới + 1 tấm ảnh 512 × 256 vẽ bằng code, vật liệu UI sẵn có (không shader mới). Ảnh: `Docs/art/39_net_sang_ra_chieu.jpg`.
- **G81 — Bỏ mode đánh với hình nộm** (25/12/2026; Dat: "Phần tập luyện cũng bị outdate rồi, hiện ko còn mode đánh đó nữa"; thay G9c và phần sân tập của G26, G42, G53).
  - Bỏ thẻ Tập luyện (Huấn luyện, Đấu thử, Sổ chiêu) khỏi sảnh, menu, mẹo, hướng dẫn, bảng DEV. Sảnh **Đấu trường** còn 1vs1 và Leo tháp; chạm hình nộm hoặc cổng đều mở sảnh này (26/12: chỉ còn cổng, xem G87).
  - **Sức mạnh** vẫn có từ săn quái (tối đa 6 mỗi lần) và lúc bé tự đấm hình nộm (6 mỗi buổi, chạm 2 lần vào sân). Trần 30 điểm / ngày giữ nguyên.
  - **Thuộc chiêu:** chỉ mode cũ mới tính "chưa thuộc thì yếu 80%"; săn quái, 1vs1, tháp không dùng, lên Ultimate cũng không đòi. Mất theo: +45 phút lớn mỗi chiêu thuộc lần đầu (tối đa 7 chiêu) và Coin thắng hình nộm (2 / 4 / 6).
  - Code màn đấu cũ đã xóa ở G87.
- **G82 — Lựa chọn ngang hàng thì cùng màu; Ra ngoài và quầy hàng thành ô vuông** (25/12/2026, `GardenUiTiles.cs`; Dat: "Phần menu có vài chỗ tô màu khác options còn lại gây khó hiểu… Nên làm lại UI chỗ này thành 2 ô vuông to. Cửa hàng cũng có vài chỗ bị vậy").
  - **Luật màu cho mọi thẻ chọn:** các lựa chọn ngang hàng cùng 1 màu giấy. Màu khác chỉ dùng cho trạng thái (mật ong = đang chọn / đang bật, xám = khóa) hoặc cho nút đồng ý duy nhất (lá xanh; vào trận = mật ong). Cần nhắc gì thì gắn nhãn nhỏ lên ô ("Đang đói"), không tô cả ô.
  - **Ra ngoài chơi:** 2 ô vuông có hình, Đi dạo và Săn quái. Hình ở `Resources/UI/Tiles` (đi dạo cắt từ ảnh `Docs/art/41`, săn quái dựng bằng `Tools/Icons/render_tiles.py`).
  - **Quầy hàng:** 4 ô vuông Thức ăn · Pháo hoa, đèn trời · Thuốc, vitamin · Túi đồ. Kệ hàng: mỗi món 1 ô có icon, gói, tác dụng, viên giá; thiếu Coin / túi đầy thì viên giá xám ghi lý do, chạm vào vẫn báo. Túi đồ cũng là ô vuông.
  - **Sửa kèm:** menu chân mèo bỏ nút Cho ăn xanh; danh sách ít dòng bỏ dòng đầu xanh; trang 1vs1 hai nút vào trận cùng màu, bỏ nút Leo tháp lặp lại; nút X của tấm ảnh đi dạo về cùng màu các nút X khác.
- **G83 — Pháo hoa làm lại, đèn trời ghi điều ước** (26/12/2026, `Garden/{FireworkShow,SkyStage,WishRules}.cs`, `Garden/View/ToyShowView*.cs`, `GardenCamera.PlayShot`, `DayNightView.Dusk`; Dat: "làm lại hiệu ứng pháo hoa luôn nhé. Thả đèn trời thì cho ghi điều ước"). Ảnh `Docs/art/42_phao_hoa_den_troi.jpg`.
  - **Vì sao pháo cũ dở:** máy quay của vườn cúi 50 độ nên không bao giờ thấy trời. Pháo nổ ở độ cao ~6,5 m, lọt ra ngoài mép trên màn hình, chỉ còn vài tia rơi trên nền cỏ.
  - **Sân khấu:** hộp pháo / đèn luôn đặt ở vòng lát đá giữa vườn. Máy hạ xuống sau lưng bé rồi ngước lên trời, hết màn thì tự về góc cũ. *(Từ 02/01/2027: có 21 kịch bản với nhiều góc máy, chạm là đổi góc, kéo không tắt cảnh nữa, xem G115.)* Ban ngày trời tạm sẩm như 20:30 rồi sáng lại, giờ trong vườn không đổi.
  - **8 kiểu quả:** mẫu đơn, hoa cúc, liễu, cọ, sao Thổ, lách tách, trái tim, dấu chân mèo. Hộp nhỏ 3 quả (~9 giây), hộp lớn 8 quả (~14 giây); quả chốt luôn là dấu chân mèo. Tia có đuôi, đổi màu, rơi theo trọng lực, để lại khói; mỗi quả nổ hắt màu lên vườn.
  - **Đèn trời:** chạm Ghi điều ước → thẻ ở nửa trên màn hình (bàn phím che nửa dưới), tối đa **50 chữ**, để trống vẫn thả được, đóng thẻ thì đèn còn trong túi. Chữ viết bằng Grandstander lên mặt đèn, tự chia tối đa 5 dòng, luôn quay về người xem. Đèn lơ lửng ~3 giây cho đọc rồi bay lên, sau 17 giây hóa thành ngôi sao.
  - **Điều ước không lưu, không gửi máy chủ, không đưa cho LLM.** Emoji bị bỏ vì font không có.
  - **Chi phí:** 1 lưới hạt chung (`GlowFx`, đông nhất ~3.000 đỉnh ở màn lớn), 1 đèn điểm, không shader mới. Máy dưới 3,5 GB RAM bắn nửa số tia.
- **G84 — Album ảnh nuôi bé** (26/12/2026, `Garden/Album/{AlbumService,PixelShrink}.cs`, `Garden/View/{AlbumCamera,GardenUiAlbum}.cs`, `Core/Unity/{ScreenshotSignal,PhotoGallery}.cs`; Dat: "Bắt thao tác chụp màn hình trong app, và cả bấm nút chụp hình khi đi dạo. Lưu thành album trong quá trình nuôi bé"). Ảnh `Docs/art/43_album_anh.jpg`.
  - **1 album duy nhất**, gom 3 chỗ ảnh trước đây rời nhau: ảnh bấm nút lúc đi dạo, bưu thiếp cuối chuyến, ảnh các mốc lớn lên (G41). Lần đầu mở bản này, bưu thiếp và ảnh mốc cũ được ghi vào album, file giữ nguyên chỗ. Màn album bưu thiếp cũ (`GardenUiPostcards`) bỏ. Bia mộ vẫn như G41.
  - **Nguồn ảnh mới:** chụp màn hình (tấm có cả giao diện đang hiện) và nút Chụp ảnh lúc đi dạo (không dính nút bấm). Chuyến đi có bấm nút thì kỷ vật + câu bé viết gắn vào tấm chụp cuối, không sinh tấm thứ 2.
  - **Bắt chụp màn hình:** hệ máy chỉ báo, không đưa tấm ảnh, nên game tự chụp khung hình ngay sau đó.

    | Máy | Cách biết | Kết quả |
    |---|---|---|
    | Android 14 trở lên | `Activity.ScreenCaptureCallback`, quyền `DETECT_SCREEN_CAPTURE` (tự có lúc cài, không hỏi) | Tự vào album. Tài liệu Android: chỉ báo khi chụp bằng tổ hợp phím cứng; máy tự hiện dòng báo app đã phát hiện ảnh chụp màn hình |
    | Android 7.1 đến 13 | Không có API. Nghe MediaStore có ảnh mới, không xin quyền đọc ảnh nên không biết chắc đó là ảnh gì | Hiện dải nhỏ "Vừa chụp màn hình?" + nút Cất vào album trong 7 giây, không bấm thì bỏ |
    | iOS 15 trở lên | `userDidTakeScreenshotNotification`, không cần quyền | Tự vào album |

    Đang đánh nhau trên Android 13 trở xuống thì giữ lại, hết trận mới hỏi (tối đa 5 tấm).
  - **Màn album:** trang giấy đóng gáy, 4 tấm / trang, mỗi tấm ghi ngày giờ + tuổi bé. Mở từ nút **Album** trong menu chân mèo (mục thứ 8), hoặc từ trang Đi dạo trong sổ tay. Có từ 2 bé trở lên thì hiện hàng lọc theo bé.
  - **Ghi chú** tối đa 160 chữ, chỉ lưu trên máy, không gửi máy chủ, không đưa cho LLM.
  - **Xóa ảnh** không có hộp thoại: bấm Xóa ảnh → 2 nút Xóa thật / Giữ lại hiện tại chỗ (Giữ lại nằm đúng chỗ vừa bấm nên lỡ chạm 2 lần vẫn giữ ảnh) → còn 10 giây Hoàn tác, sau đó file mới bị xóa. Không xóa bản đã lưu ra thư viện máy.
  - **Lưu ra máy:** Cài đặt ▸ **Lưu ảnh đi dạo ra máy**, mặc định **bật** để giữ hành vi của G79. Tắt, hoặc người chơi từ chối quyền, thì ảnh vẫn vào album. Chỉ áp dụng cho nút chụp; ảnh chụp màn hình vốn đã có trong thư viện.
  - **Dung lượng:** JPG cạnh ngắn tối đa 1080 px, khoảng 0,3–0,8 MB / tấm, kèm ảnh nhỏ cho trang album. Không giới hạn số tấm và **không bao giờ tự xóa**; chân album ghi số tấm + số MB. Mức 12 ảnh / bé của G41 đã bỏ.
  - **Bé mất, nuôi bé mới:** album giữ nguyên (ngoại lệ của luật chết là xóa hết).
  - **Giới hạn:** ảnh nằm trên máy, mã chuyển máy không mang theo, gỡ game là mất.
- **G85 — Bé tự ngủ ở đâu cũng được trong vườn** (25/12/2026, `Garden/SleepSpots.cs`, `PetBrain`, `InstinctService`; Dat: "bé có thể tự ngủ bất kì đâu ngoài vườn, trên bãi cỏ, trên ghế gỗ. Chứ ko cần phải vào chòi ngủ. Nếu người chơi gõ 2 lần vào chòi ngủ thì mới ép vào chòi ngủ"; thay luật "chòi là chỗ ngủ duy nhất").
  - **Bé tự chọn:** bãi cỏ, dưới bóng cây hoặc ghế gỗ. Bé không bao giờ tự vào chòi. Bộ não chấm điểm từng chỗ rồi bốc theo điểm: nét riêng (mê ghế / mê cỏ), chỗ yêu thích, nắng gắt thì tìm bóng râm, mưa thì tìm tán cây hoặc nép trước cửa chòi, và chỗ từng ngủ ngon. Khoẻ thì đi xa nhất chừng 7 m, mệt lả hay ốm thì nằm trong vòng 2 m. Đo ngoài Unity lúc trời đẹp: bé mê cỏ nằm cỏ 58%, cây 23%, ghế 18%; bé mê ghế 45 / 21 / 33%.
  - **Thói quen:** ngủ đủ giấc ở đâu thì thích chỗ đó thêm (+0,5 trí nhớ), bị mưa ướt thì ngại chỗ đó hơn (−0,4). Điểm chỗ quen tăng tối đa 3,2 lần.
  - **Chỗ nằm được:** cả thân trên cỏ, khô, mặt đất dưới thân lệch không quá 3,5 cm (`MaxBump`), không đè lối đi, luống rau, đồ chơi, gốc cây, hoa. Trên cỏ bé xoay một vòng 2,4 giây rồi mới nằm, 5 kiểu nằm; trên ghế và trong chòi thì nằm gọn. Đang ngồi ghế mà buồn ngủ thì ngủ luôn tại đó.
  - **Mưa giữa giấc:** ướt lông thì bé dậy, sang chỗ khô ngủ tiếp giấc đó (mỗi 5 phút tối đa 1 lần, không tính điểm 2 lần).
  - **Chạm 2 lần vào chòi:** bé vào chòi ngủ, kể cả đang ngủ ngoài vườn (ngủ tiếp giấc đó) hay đang tỉnh (năng lượng ≥ 95: nằm 60 giây rồi tự dậy, không có điểm). Vùng chạm phủ cả chòi, chòi đứng trước bé thì tính chòi. Chạm 1 lần: bé thức thì ra trước chòi, bé ngủ thì để yên. Chạm vào bé để đánh thức giữ như cũ.
  - **Nằm trên nệm chòi (26/12):** kê bé ở 0,54 m, ngang vành nệm. Trước đó theo đáy chỗ trũng (0,43 m) nên thân lún 13–18 cm, chỉ còn thấy đầu. Đo 12 model × 3 kiểu nằm: còn ấn nhẹ 2–7 cm. Đầu hướng ra cửa, chếch với camera cho thấy trọn thân (`GardenSpots.BedLieYaw`). Còn lại: sừng của Ultimate Lửa và Ánh Sáng chạm xà cửa tới 5 cm, chóp đuôi Ultimate Nước chạm vách.
  - **Cân bằng giữ nguyên:** hồi năng lượng +15/h, 1 điểm Chăm sóc mỗi giấc, giờ đi ngủ, giờ dậy như nhau ở mọi chỗ. Bé ốm nằm ngoài vườn vẫn tính "đắp chăn".
  - **Lưu:** `PetData.SleepPlace / SleepX / SleepZ`, mở lại game bé nằm đúng chỗ cũ; bản lưu cũ đang ngủ thì coi là trong chòi. Phim xem thử `Docs/art/44_ngu_ngoai_vuon.mp4`.
- **G86 — Mắt có hồn, bước chân theo tuổi, lễ tiến hóa đóa sen** (26/12/2026; `Docs/art/45`, `46`; Dat: "phần mắt vẫn còn hơi vô hồn… di chuyển chân hơi nhanh, nhất là khi bé còn nhỏ… tiến hóa làm đẹp hơn. K hiện 1 cục bong bóng nữa. Hiệu ứng thì tương tự"):
  - **Mắt** (`Pet/Motion/EyeGaze.cs`, `ModelLids.Look`, `ModelSkin.shader` ▸ `PaintEye`): mắt liếc trước rồi đầu mới xoay theo, lâu lâu nhìn thẳng vào bạn, giật nhẹ như mắt thật chứ không đứng im; mí khép hờ khi buồn ngủ, cong lên khi vui; con ngươi nở lúc tối hoặc hào hứng, khép thành khe ngoài nắng. Mống mắt có chiều sâu, có bóng hốc mắt và một đốm sáng rõ. Cỡ mắt gần như giữ nguyên (Baby mở cao hơn 10%).
  - **Bước chân:** vừa đi chậm lại vừa bước dài hơn. Ngoài vườn mọi tốc độ nhân `GardenConfig.AgeSpeed` = 0,45 / 0,6 / 0,76 / 0,84 / 0,92 (Baby → Ultimate). Vừa nhỏ vừa ốm cũng không chậm hơn 0,58 m/giây (`SlowestSpeed`). Đi dạo: 0,72 / 0,92 / 1,1 / 1,2 / 1,28 m mỗi giây (`WalkPace`).

    | Số bước mỗi giây | Trước | Giờ |
    |---|---|---|
    | Baby đi dạo | 3,7 | 2,4 |
    | Baby chạy trong vườn | 7,8 | 3,0 |
    | Teen đi dạo | 2,1 | 1,5 |
    | Adult đi dạo | 2,2 | 1,7 |
    | Ultimate đi dạo | 2,9 | 2,3 |

  - **Lễ tiến hóa** (`Garden/EvolutionBloom.cs`, `Garden/View/{EvolutionCeremonyFx,EvolutionReadyFx}.cs`): vẫn 10 giây, bé đổi hình ở giây 8, xong mới báo. Không còn quả cầu, đĩa phẳng hay kén. Vòng phép dấu chân mèo tự vẽ ra và ôm theo mặt đất · 5 dải lụa sáng từ xa lượn về cuốn quanh bé · rèm sáng dâng lên · đóa sen 2 tầng cánh mọc rồi dựng quanh bé, **không bao giờ khép kín trên đầu** · hoa nở bung, tia nắng, cánh hoa rơi. Màu nhấn theo hệ của dáng mới (Baby, Child, Teen màu hồng). Bé sáng dần từ viền lông, vẫn thấy mặt mũi và hoa văn; nhịp thở sáng nhiều nhất 2,4 lần mỗi giây (trước tới 16, dễ chói).
  - **Lúc chờ chạm:** vòng phép nhỏ ôm mặt đất + vài đốm sáng. Trong lễ, bong bóng suy nghĩ của bé ẩn đi, máy quay tự lại gần và hạ thấp.
- **G87 — 1 hình nộm cho bé chơi, cổng thi đấu nổi bật** (26/12/2026, `GardenHabits.Dummy.cs`, `HabitService.DummyPlay`, `GateGen.cs`, `ArenaGateFx.cs`; Dat: "Bỏ mode đấu hình nộm luôn đi. Xem hình nộm là vật trang trí vườn cho bé tương tác. Bé ra đó thể hiện skill hoặc cào móng. Giữ lại 1 hình nộm thôi. Cổng thi đấu thể hiện rõ ra để dễ click vào chọn leo tháp hoặc 1v1 hơn"; thay phần hình nộm của G81).
  - **Hình nộm:** còn 1 con, lệch trái phía trước cổng. Chạm vào (hoặc chạm 2 lần trong 1,1 m quanh nó) thì bé ra chơi; bé rảnh cũng tự ra. Không còn mở sảnh.
  - **Bé làm gì:** Baby / Child / Teen chồm lên cào móng khoảng 4 giây. Adult / Ultimate 65% là khoe 1 chiêu của mình (chiêu gần thì đứng sát, chiêu xa thì lùi lại), còn lại vẫn cào. Hình nộm nghiêng rồi bật lại theo từng nhát, văng rơm.
  - **Điểm:** bạn gọi bé ra thì +6 Sức mạnh, trần 30 / ngày, tốn sức như cũ. Đủ trần bé vẫn chơi, chỉ thôi cộng điểm và thôi tốn sức. Bé tự ra thì không có điểm. Ốm / quá mệt vẫn từ chối.
  - **Cổng thi đấu:** to hơn 1,3 lần, thêm huy hiệu 2 kiếm trên nóc, thảm đỏ dẫn vào, 2 chậu lửa, màn sáng vàng trong lòng cổng và vòng sáng trên đất. Không có bảng chữ. Cả khung cổng, màn sáng và chậu lửa đều nhận chạm; nền sân trước cổng vẫn là đi tới đó.
  - **2 ô chọn:** cổng và mục Đấu trường trong menu mở 2 ô vuông có hình, 1vs1 (bậc, Elo) và Leo tháp (tầng, sao), cùng kiểu với Ra ngoài. Đóng bản đồ tháp hoặc bấm mũi tên ở sảnh 1vs1 thì về lại 2 ô này.
  - **Code xóa:** `BattleScene`, `BattleHud`, `BattleFighters`, `SkillFx*`, `SkillBook`, `SceneFlowSkills`, bảng luyện vẽ. Giữ `BattleSimulation` / `BattleSession` (chỉ còn luật tính, dùng cho test, cân bằng và vài hàm chung).
- **G88 — Chọn 1 trong 4 mẫu mèo lúc đầu game** (26/12/2026, `Pet/Dna/CatLitter.cs`, `PetService.OfferLitter / ChooseFromLitter`, `Garden/View/{CatPickBooth,GardenUiCatPick}.cs`, ảnh `Docs/art/48_chon_meo.jpg`; Dat: "Lúc đầu game tôi nghĩ nên cho người chơi 4 option dna để chọn. Xem họ thích mẫu dna mèo nào. Cho họ lựa chọn để phù hợp với thị hiếu của người chơi. Sau đó họ sẽ nuôi bình thường").
  - **Lúc nào:** người mới vào game, trước cả quả trứng. Chọn xong thì trứng lốm đốm màu lông của đúng bé đó, chạm 3 lần là nở (G48), rồi hướng dẫn như cũ. Bắt buộc chọn, không có nút X.
  - **4 DNA ngẫu nhiên, chỉ xem lúc vừa nở** (Dat 26/12: "Random 4 dna thôi là được, cho coi lúc baby vừa nở thôi. Ko cần cho xem lúc lớn"). Không có nút đổi 4 bé khác, không có hình lúc lớn.
  - **2 luật cho dễ chọn:** 4 giống khác nhau (trong 6 giống mèo của G67) và 4 dáng tai khác nhau (nhọn, tròn, cụp, xòe; Linh Miêu luôn có túm lông tai nên không nhận tai cụp). Bé nào bốc ra na ná bé đã có thì bốc lại, đo trên màu thân, mặt, bụng, hoa văn, mắt thật sự hiện ra (`CatLitter.Difference` dưới 0,55). Còn lại để ngẫu nhiên, mọi màu lông đều có thể ra.
  - **Tai cụp trên model** (`ModelMorph.Fold` + `SmoothFold`): phần trên tai cuộn quanh một ống tròn về phía mặt, lòng tai được nén để không chui qua trục cuộn, rồi vuốt phẳng lưới. Mèo Lửa, Nước, Thép trưởng thành và mọi mèo tối thượng giữ tai đứng, vì sừng / vây / giáp ăn theo xương tai.
  - **Độ hiếm không áp dụng ở đây:** 6 giống ra đều nhau, vì chọn theo gu và giống mèo không đổi chỉ số.
  - **Màn chọn:** 1 khung to quay bé thật ở dáng Baby (kéo ngang để xoay), tên giống + màu lông, mắt, tai; 4 ô cùng màu giấy, ô đang chọn màu mật ong. Màu lông còn ngả thêm về màu hệ từ Adult (30%) như luật cũ.
  - **Bé mất:** trứng mới tới lúc nở thì chạm vào cũng được chọn 1 trong 4, cả 4 bé đều mang nét thừa hưởng của bé cũ (G5; thừa hưởng đôi tai thì cả 4 cùng dáng tai), chọn xong mới nở và đặt tên. Gene sừng chưa hiện trên model nên màn chọn không nhắc.
  - **Chưa chọn thì giờ đứng yên:** thoát game ở màn chọn, mở lại vẫn đúng 4 bé đó; bé tạm không đói, không ốm, không có thông báo nhắc. Bé chào đời lúc bấm chọn.
  - **Người đang nuôi bé** (file cũ) không bị hỏi. Bảng DEV ▸ "Màn chọn 4 mèo (thay bé này)" để xem lại.
  - **Lưu:** `GameSave.Litter` (4 DNA), `EggData.Chosen`; không đổi phiên bản file.
- **G89 — Đá chọn hệ** (26/12/2026, `Core/Economy/ShopGoods.cs`, `EvolutionService.ChooseElement`, `StoneCards.cs`, `SceneFlowStone.cs`; Dat: "Đến lúc thú trưởng thành chọn hệ thì sẽ hỏi họ có muốn mua đá để tiến hóa theo hệ mong muốn không, nếu không sẽ tiến hóa theo rule hiện tại. Đá chọn hệ bán giá cao, hoặc phải nạp tiền").
  - **Lúc hỏi:** bé Teen đủ giờ lớn, vòng phép hiện dưới chân, người chơi chạm bé. Thẻ hiện 2 ô ngang hàng: **Để bé tự chọn** (theo đúng luật cũ: 50% tập, 25% thói quen, 25% bé muốn) và **Dùng đá chọn hệ** (kể tên 5 hệ). Dat 26/12: "Chọn hệ không cần chú thích hệ theo cách nuôi là gì. Giấu đi... Chưa cần ghi giá ở đây. Bấm vô mua mới hiện giá". Vì vậy thẻ không nói bé đang nghiêng về hệ nào, vòng sáng chờ dưới chân bé Teen cũng để màu trung tính, và giá chỉ hiện ở thẻ mua từng viên.
  - **Chưa quyết:** thẻ là bong bóng đóng được. Đóng, tắt app hay để đó thì bé cứ chờ ở Teen, vẫn chơi và vẫn tích giờ lớn. Không tự tiến hóa thay người chơi, không trừ gì.
  - **5 viên đá, mỗi viên 1 hệ, dùng 1 lần** (Dat 26/12: "Đá chọn hệ phải chia ra theo hệ, dùng được 1 lần thôi"): Đá Lửa, Đá Nước, Đá Ánh sáng, Đá Thép, Đá Bóng tối. Viên hệ này không dùng thay hệ khác. Mỗi viên 1 hình và 1 màu riêng (`Tools/Icons/paint_gems.py`). Chỉ dùng lúc Teen lên Adult: đó là lúc duy nhất bé nhận hệ, lên Ultimate giữ hệ cũ.
  - **Dùng đá:** chọn 1 trong 5 ô cùng màu (ghi rõ đang có mấy viên, chưa có thì mua đúng viên đó), xác nhận 1 lần, rồi vào lễ tiến hóa như thường. Đá chỉ bị trừ ở giây bé đổi hình, cùng 1 lần lưu: thoát giữa lễ thì đá còn nguyên.
  - **Đá chỉ đổi hệ.** Điểm tập, chỉ số, thói quen, chiêu đã học giữ nguyên. Lên Ultimate theo hệ đang có như cũ.
  - **Giá:** 1.500 Coin hoặc 50 Ngọc (G90) / viên, 5 hệ cùng giá, giữ tối đa 3 viên mỗi hệ. Bé đầu tiên lên Adult (ngày 5–7) thì ví khoảng 680 Coin nên chưa đủ; để dành thì có sau khoảng 2 tuần (`Docs/ECONOMY.md` mục 5).
  - **Bé mất:** đá nằm trong túi của người chơi nên vẫn còn, dùng cho bé sau.
  - **Đá tự chọn hệ** (`ShopGood.StoneAny`): quà mốc 30 VIP của battle pass (G92), không bán. Nhận xong hiện thẻ chọn 1 trong 5 viên; đóng thẻ hoặc hết mùa thì viên đá nằm trong túi, chạm để chọn sau. Đá chung của bản sáng 26/12 còn trong file cũ cũng thành loại này.
  - **Đá xoay và lấp lánh** (02/01/2027, `Garden/Gems/GemCut.cs`, `View/GemSpin.cs`, `View/GardenUiGems.cs`, test `GemCutTests`, ảnh `Docs/art/82_da_xoay_lap_lanh.jpg`; Dat: "Làm hiệu ứng đá xoay vòng và lấp lánh. Tạo cảm giác luxury và premium"). Mỗi viên là khối đá mài 2 mặt thật, xoay 7,5 giây 1 vòng, nán lại lúc quay mặt, lướt nhanh lúc quay cạnh. Từng mặt cắt soi bóng 4 ngọn đèn phòng chụp; mặt nào hắt thẳng vào mắt thì trắng lên và nở tia 4 cánh, quanh đá có bụi sáng. Thẻ vừa mở thì đá quay tít rồi chậm dần.
  - **Bày ở đâu:** thẻ chọn, kệ đá, đá quà: 5 tủ nhung viền vàng cùng màu. Thẻ mua và thẻ xác nhận: 1 viên lớn trên sân khấu có tia vàng. Chỗ nói chung "đá chọn hệ" (thẻ hỏi, quầy hàng, quà mốc 30 và thẻ mua VIP): 5 viên chạy vòng quanh nhau. Icon nhỏ ở biển gỗ, đồng Coin và Ngọc cạnh giá tiền vẫn đứng yên để mắt dồn vào đá. Món đang khóa thì mờ, xoay nhưng không lóe.
  - **Cách vẽ:** lưới UI dựng lại mỗi khung hình bằng C#, không shader riêng, không ảnh động; mỗi viên 1 lượt vẽ, cuộn khuất thì nghỉ.
  - **Vật phẩm khác cùng kiểu, kém đá 1 bậc** (02/01/2027, `View/ItemSpin.cs`, `GardenUiGems.cs`, `Tools/Icons/item_sheets.py`, ảnh `Docs/art/84_vat_pham_xoay.jpg`; Dat: "Làm tương tự nhưng ko cần premium giống đá. Vì đá là vật phẩm premium nên cần nhìn xịn hơn. Chỉ cần làm các vật khác giống style tí thôi"). Nhìn là biết 3 bậc:
    - **Đá chọn hệ:** tủ nhung viền vàng, xoay trọn vòng, quầng sáng, tia lóe và bụi lấp lánh.
    - **Ngọc Mắt Mèo:** khối ngọc mài mặt, nghiêng qua lại, con ngươi luôn nhìn ra, ít tia, không quầng, không nhung.
    - **Vật phẩm thường** (13 món ở quầy, tô hạt, 4 loại quả, giỏ, rương, hộp quà, Coin): chính model của món nghiêng qua lại 30° mỗi bên, vệt đèn trượt trên mặt, khoảng 4 giây lóe 1 tia nhỏ. Bày trên kệ giấy mật ong, mọi ô cùng màu.
    - **Ở đâu:** quầy hàng, các kệ, túi đồ, khay đồ ăn, thẻ mua đá và mua Ngọc, battle pass, điểm danh. Danh sách dài thì chỉ món nhận được mới động; món khóa hoặc đã nhận thì mờ và đứng yên. Đồng Coin và Ngọc cạnh giá tiền, icon ở biển gỗ, lời báo và mây suy nghĩ giữ hình dán đứng yên.
    - **Cách vẽ:** mỗi món 1 ảnh 880 × 880 gồm 23 góc chụp, trộn 2 góc kề nhau cho mượt; mỗi món 1 lượt vẽ, 5 tấm vuông. Ảnh nén ASTC khoảng 0,35 MB mỗi món, chỉ nạp món đang hiện.
    - Pháo hoa nhỏ và thuốc đặc trị có hình riêng, trước dùng chung hình với pháo hoa lớn và thuốc cảm.
  - Tắt cả tính năng: `Features.ElementStone = false`, game về đúng luật cũ, không hỏi.
- **G90 — Ngọc Mắt Mèo, tiền tệ mua bằng tiền thật** (26/12/2026, `Core/Economy/{Gems,Purchases}.cs`, `Economy/{GemWallet,PaymentService}.cs`, `Store/UnityStore.cs`, `Server/PawAI.Server/Purchases.cs`; Dat: "Làm thêm tính năng nạp tiền được không", rồi "Nạp tiền cho nạp thành dạng tiền tệ khác rồi dùng đó, đừng cho thẳng vnđ").
  - **Tiền thật chỉ hiện ở 1 chỗ:** thẻ mua Ngọc. Món trong game có giá bằng Ngọc. Ngọc không kiếm được khi chơi, không đổi ra Coin, không chuyển cho người khác.
  - **3 gói** (loại dùng 1 lần): `com.tiedee.pawai.gems50` 50 Ngọc 49.000 ₫ · `gems110` 110 Ngọc 99.000 ₫ · `gems240` 240 Ngọc 199.000 ₫. Đây là giá gợi ý, game luôn hiện giá do cửa hàng trả về.
  - **Dùng vào đâu:** đá chọn hệ 50 Ngọc. Tính năng khác (thẻ VIP) dùng chung ví qua `IGemWallet`: trừ Ngọc và giao hàng trong cùng 1 lần lưu, có hàm trả lại. Thiếu Ngọc thì mở `SceneFlow.OpenGems`, mua xong quay lại đúng thẻ vừa rồi.
  - **Đường đi:** Google Play Billing / App Store qua gói chính thức Unity In-App Purchasing. Trả tiền → máy chủ kiểm biên lai → Ngọc vào ví và ghi mã giao dịch cùng 1 lần lưu → mới báo cửa hàng là đã giao.
  - **Mất mạng, văng app:** cửa hàng giữ đơn chưa giao và báo lại ở lần mở sau, game hỏi lại máy chủ (3 giây, gấp đôi dần tới 5 phút). Mã giao dịch đã có trong sổ thì không giao lần 2. 1 biên lai chỉ thuộc 1 tài khoản.
  - **Hoàn tiền:** máy chủ hỏi Google mỗi giờ và nghe Apple báo. Lần nối máy chủ sau, game thu lại phần Ngọc **chưa tiêu** của đơn đó. Ví không âm, món đã đổi và bé đã tiến hóa giữ nguyên. Cửa hàng hủy việc hoàn tiền thì trả lại đúng phần đã thu.
  - **Bé mất:** Ngọc của người chơi nên còn nguyên. **Xóa app:** Ngọc nằm trong file lưu và bản sao trên máy chủ, lấy lại bằng mã chuyển máy; thẻ mua Ngọc nhắc việc này. Chưa lấy mã mà xóa app thì mất, giống mọi món khác, cho tới khi có đăng nhập.
  - **Khi nào mua được:** có mạng, cửa hàng sẵn sàng và máy chủ kiểm được cửa hàng đó. Thiếu 1 trong 3 thì các gói xám kèm lý do. Không nhận tiền khi biết là chưa giao được hàng.
  - **Bản thử:** cửa hàng giả chỉ được biên dịch trong Editor và bản Development, ghi rõ "BẢN THỬ". Máy chủ từ chối đơn của cửa hàng giả, và từ chối đơn Sandbox trừ khi bật `AllowSandbox`.
  - Tắt bán Ngọc: `Features.RealMoney = false`, Ngọc đã có vẫn tiêu được.
- **G91 — Xích đu, ghế gỗ vừa khổ người bé; mũi, vương miện đúng chỗ; dáng ngủ hết vặn** (26/12/2026, `Pet/Motion/{SeatFit,HeadWear}.cs`, `Garden/Walk/WalkBench.cs`, `Garden/Scenery/KeepsakeGen.cs`, ảnh `Docs/art/50_xich_du_ghe_go.jpg`; Dat: "Bé ngồi xích đu ko vừa, đi xuyên qua ghế và ngồi xuyên qua ghế, mũi bé lỗi khi đi dạo, hình dạng biến đổi khi ngủ. Sửa lại hết").
  - **Đo khổ người:** mỗi bé (12 model × DNA × mập ốm) được dựng ngồi 1 lần rồi đo da thật (`SitBox`): vai, hông, chiều dài, đuôi. Mọi chỗ ngồi xếp theo số đo này, không theo số chung.
  - **Ghế gỗ** (đi dạo và trong vườn): mặt ghế sâu 48 cm, bé nào cũng dài hơn nên ngồi dọc theo ghế, mặt ngoái ra cảnh. Ngủ trên ghế thì cuộn mặt ra trước, không úp vào lưng tựa. Ghế là vật cứng: bé đi vòng qua, dừng trước ghế 1,25 m (vườn: 1,1 m), quay lại rồi nhảy lên; xong thì đứng dậy mới nhảy xuống. Đo 12 model từ lúc nhảy lên tới lúc xuống: chỗ lấn sâu nhất vào ghế đi dạo là 12 mm (ghế vườn 12 mm, riêng bờm `Cat_Ultimate_Water` 28 mm thoáng qua lúc đáp).
  - **Xích đu:** ván và khoảng cách dây nới theo khổ người, 4 chân đặt trọn trên ván, đuôi vắt qua mép ván. Bé ngồi yên 1,7 giây rồi mới bắt đầu đu.
  - **Cục nâu ở mũi** là quả thông bé nhặt được, bị gắn xuyên vào mõm. 12 kỷ vật được vẽ lại, bé ngậm ngang miệng, luôn thấp hơn chóp mũi.
  - **Vương miện, nơ, mũ len, khăn:** đặt theo da đầu đo được và theo hướng mặt thật, không lún; có sừng thì vòng qua gốc sừng.
  - **Dáng ngủ:** đầu, cổ, sống lưng chia nhau góc gập (trước đây dồn hết vào cổ nên cổ bị xoắn, thân bị bóp). Gáy mèo lông tối hết mảng xám lúc cúi đầu (`FaceView` trong `PawAIModelCoat.hlsl`).
  - Bé rủ vào góc chơi chờ 8 giây (trước 9) để cả vòng đi dạo vẫn trong 8 phút.
- **G92 — Battle pass free + VIP, điểm danh tự mở, ngày game 6 giờ sáng** (26/12/2026, `Core/Time/GameDay.cs`, `Pet/GameCalendar.cs`, `Economy/{PassConfig,PassService}.cs`, `Garden/View/GardenUiPass.cs`, `App/SceneFlowPass.cs`, ảnh `Docs/art/51_battle_pass.jpg`; Dat: "Làm phần battle pass (có free và vip) thay cho hộp thư điểm danh... Battle pass có nhiệm vụ kiếm điểm. Phần điểm danh tự động hiện lúc vào game lần đầu tiên trong ngày. 1 ngày reset lúc 6h am gmt+7").
  - **Mùa** (Dat 26/12, 14:08: "Battle pass theo season, đừng tính theo tháng"): Mùa 1, 2, 3..., mỗi mùa **5 tuần**, đổi lúc 6 giờ sáng thứ Hai (GMT+7), mùa sau nối ngay mùa trước. Mùa 1 mở 21/12/2026 (`PassConfig.SeasonOne`, đổi trước khi phát hành). Mỗi mùa có tên + màu nhung, xoay vòng 4 chủ đề: Vương miện vàng (tím), Đêm đầy sao (xanh đêm), Vườn ngọc (lục), Hoa anh đào (đỏ rượu). File lưu còn mùa theo tháng thì chuyển sang mùa hiện tại, giữ điểm, VIP, quà đã nhận.
  - **Giao diện** (Dat: "làm giao diện luxury hơn"): khung gỗ nạm vàng, nhung chần, biển sơn mài, quà lớn của mùa trong vòng nguyệt quế ở trên cùng, huy chương mốc. Hàng VIP nằm trên dải riêng viền vàng; chưa mua thì cả hàng mờ + ổ khóa. Vật liệu: `Garden/View/GardenUiLuxe.cs`, hình: `Tools/Icons/pass_art.py`.
  - **Mốc:** 30 mốc, mỗi mốc 100 điểm. Mở từ menu chân mèo ▸ Battle pass, chấm đỏ khi có quà chờ nhận.
  - **Điểm chỉ từ nhiệm vụ, xong là tự cộng.** Mỗi ngày 3 nhiệm vụ (1 chăm bé, 1 vận động, 1 trong vườn hoặc ra ngoài) × 20 điểm, xong cả 3 thêm 10. Mỗi tuần 5 nhiệm vụ × 80 điểm, đổi 6 giờ sáng thứ Hai. Mỗi ngày đổi được 1 nhiệm vụ sang việc không phải đánh nhau. Nhiệm vụ tuần có nhiều nhất 1 việc đánh nhau.
  - **Nhịp:** người chơi thường xong mốc 30 khoảng ngày 27, chơi ít tới khoảng mốc 19 (mùa dài 35 ngày).
  - **Hàng thường:** 16 phần quà (Coin, đồ ăn, vitamin, pháo hoa, đèn trời). **Hàng VIP:** 30 phần, mốc 30 là 1 đá tự chọn hệ (chọn 1 trong 5 viên lúc nhận, G89). Mọi quà biết trước, không bốc thăm, không tăng sức mạnh khi đấu, không có hạt giống.
  - **VIP 100 Ngọc / mùa**, không tự gia hạn. Mua muộn vẫn nhận được quà VIP của các mốc đã qua. Thẻ mua ghi quà, ngày hết hạn, số ngày còn lại; còn 10 ngày trở xuống thì nhắc là mùa sắp hết. Lối mua: nút vàng ở chân thẻ, hoặc chạm bất kỳ quà VIP đang mờ. Đủ Ngọc thì hỏi lại 1 lần rồi trừ; thiếu thì sang thẳng thẻ nạp, ghi còn thiếu bao nhiêu và gói nào đủ, nạp xong quay lại hỏi mua, đóng thẻ hoặc thôi trả tiền thì về battle pass (`VipFlow`). Số Ngọc ở góc phải cũng là lối vào thẻ nạp.
  - **Hết mùa:** quà đã đạt mà chưa nhận tự vào túi, hòm thư có thư kể rõ. Điểm về 0.
  - **Bé mất:** điểm, VIP, quà đã nhận còn nguyên (của người chơi).
  - **Điểm danh:** giữ chuỗi 7 ngày cũ. Bảng không ghi luật; ngày đã nhận sáng + dấu tích, hôm nay viền vàng, ngày chưa tới mờ đi (Dat 26/12). Bảng tự mở 1 lần mỗi ngày game, lúc đang ở vườn và không vướng thẻ khác, hướng dẫn, chọn mèo, lễ tiến hóa. Đóng mà chưa nhận thì còn ở Battle pass ▸ Điểm danh. Đang chơi mà qua 6 giờ sáng cũng tự mở.
  - **Ngày game** dùng chung cho mọi giới hạn thưởng mỗi ngày: điểm danh, nhiệm vụ, kho báu, vitamin, bát cứu đói, quà tình thân, điều ước, thưởng tháp, giờ lớn thưởng, chuyến dạo tính thưởng. Múi giờ của máy không ảnh hưởng. Nhật ký, trời sáng tối, thói quen của bé vẫn theo giờ máy.
  - **Chỉnh giờ:** có mạng thì theo giờ máy chủ. Không mạng: chỉnh tới rồi chỉnh về thì ngày game đứng yên tới khi đồng hồ đuổi kịp, không nhận 2 lần. Máy từng sai từ 2 ngày trở lên thì lấy ngày đúng làm mốc lại (không mạng tối đa 3 lần), quà hôm đó tính là đã nhận; điểm và VIP của mùa đúng không mất.
  - Tắt: `Features.BattlePass = false` (menu còn mục Điểm danh). Thay hẳn 3 nhiệm vụ ngày trả Coin của Phase 7.3.
- **G93 — Hòm thư chứa thông báo thật** (26/12/2026, `Pet/NoticeService.cs`, `Garden/View/GardenUiMail.cs`, `Server/PawAI.Server/NoticeBoard.cs`; Dat: "hộp thư giờ sẽ chứa thông báo thật").
  - **Nguồn thư:** thư Dat gửi mọi người chơi bằng 1 lệnh trên máy chủ (`Server/README.md` mục 7), và thư của game khi có việc thật: mùa battle pass khép / mở, đã mở VIP, mùa 1vs1 mới.
  - Game tải thư lúc nối được máy chủ, lúc quay lại app và mỗi 10 phút. Không có máy chủ thì chỉ có thư của game. Gỡ thư trên máy chủ thì máy người chơi gỡ theo.
  - Chưa đọc: chấm đỏ ở menu, cờ hòm thư ngoài vườn dựng lên. Đọc, xóa từng thư, xóa hết thư đã đọc. Giữ 50 thư, 60 ngày. Chữ thuần, không link, không định dạng.
  - Thư chỉ để đọc, chưa gửi kèm quà.
- **G94 — Bảng kết quả sau trận to, dễ đọc; tháp có nút Về vườn** (26/12/2026, `Battle/View/DuelHudTower.cs` `ShowSheet`, `DuelScene.ShowResult`, ảnh `Docs/art/52_ket_qua_tran.jpg`; Dat: "Làm bảng thông tin sau trận đấu to hơn, dễ nhìn hơn. Leo tháp cũng có nút về vườn").
  - Một bảng chung cho 1vs1 và Leo tháp, thắng / thua / hòa. Chữ thường cỡ 36, số 48 (trước 23–28), chữ nâu đậm thay nâu nhạt.
  - **Số liệu thành bảng 2 cột:** Bé bên trái, Đối thủ bên phải, tên mục ở giữa. Mục tiêu sao mỗi mục 1 hàng. Phần thưởng mỗi khoản 1 dòng (rương trùm và danh hiệu tách 2 dòng).
  - **Cỡ bảng** tự co giãn 0,78–1,15 lần theo chỗ trống ở nửa dưới màn, để không che bé.
  - **Nút:** nút vàng là đi tiếp. Tháp có 3 nút: "Tầng N" / "Đánh lại" cả hàng trên, "Về vườn" và "Bản đồ tháp" cùng màu chia đôi hàng dưới. "Về vườn" đi thẳng về vườn; sao và Coin đã ghi vào file lưu từ lúc bảng hiện ra.
  - Săn quái dùng thẻ riêng (`BattleUi.ResultCard`), không đổi.
- **G95 — Child tới Ultimate đi đứng dẻo, nằm lăn và đuổi đuôi liền mạch, 1 lúc 1 việc** (26/12/2026, `Pet/Motion/{LoungeMove,TailChase,PawSteps,QuadMotion}.cs`, `Garden/GardenPace.cs`, ảnh `Docs/art/53_deo_nam_lan_duoi_duoi.jpg`; Dat: "Bé baby thì di chuyển mượt rồi... child và teen hiện tại còn hơi cứng. Động tác nằm xoay chân lên trời cũng chưa mượt, lâu lâu bị vừa nằm vừa làm hành động khác. Động tác dí đuôi xoay vòng cũng chưa mượt", "Giai đoạn cao hơn cũng đang hơi cứng").
  - **Baby giữ nguyên** dáng đi, tốc độ, cách cất bước (`Supple` = 0). Mọi tuổi khác = 1.
  - **Đi:** hông và vai xoay theo chân, sống lưng lượn chữ S, đầu gật nhẹ, gối luôn còn hơi chùng. Đi thong thả thì 4 chân lần lượt chạm đất, nhanh hẳn mới 2 chân chéo cùng nhịp. **Chạy:** cuộn lưng gom chân rồi duỗi dài. **Đứng:** dồn trọng tâm từ chân này sang chân kia.
  - **Tốc độ trong vườn** (nhân với tốc độ gốc): Baby 0,45, Child 0,53, Teen 0,66, Adult 0,84, Ultimate 0,92. Từ Child trở lên cất bước nhanh dần, tới nơi thả chậm dần; bạn dắt hoặc đang chơi bóng thì vẫn bám sát ngay.
  - **Nằm lăn:** hạ người, lăn ngửa, khua chân, lăn sấp lại, đứng dậy, cả lượt 5,4 giây. Chưa nằm thì chưa lăn, chưa lăn lại thì chưa đứng.
  - **1 lúc 1 việc:** đang nằm mà có việc khác thì bé đứng dậy xong mới làm (hẹn sau đè hẹn trước, quá 3 giây thì bỏ). Muốn đi cũng phải đứng dậy đã, không trượt đi trong lúc nằm. Ra đòn thì bật dậy ngay nên nhịp trận không đổi.
  - **Đuổi đuôi:** 11,5 giây: ngoái nhìn, xoay nhanh dần, chậm lại khều hụt, quay sang chiều kia, lơi dần, lảo đảo. Nhanh nhất 165°/giây (Baby) tới 240°/giây (Adult, Ultimate). Bàn chân bước thật theo vòng, đuôi hạ ngang tầm mắt.
- **G96 — Săn quái 10 map × 10 màn, 20 chiêu học dần, chọn 6 chiêu đi đấu** (27/12/2026, `Battle/{SkillBook,HuntMaps,HuntScripts,RuneReader,HuntSimulation.Skills}.cs`, `Battle/Duel/{DuelMoves,DuelSimulation.Moves}.cs`, `Battle/View/{HuntMapView,SkillPickView}.cs`, ảnh `Docs/art/58`–`61`; thay bản đồ 3 chương × 6 màn ở G21c, G75 và bộ 4 ấn ở G69; Dat: "hơi khó cho bé ở những level đầu… Làm 10 map pve, mỗi map có 10 cảnh. Bỏ màn nhặt hạt sáng đi… khoảng 20 skill tăng độ khó dần… Đánh pve thì dùng được mọi skill đã unlock… pvp hoặc leo tháp chỉ được chọn 6 skill", "teen chỉ được đi hết chương 3 và 3 chương đầu chỉ unlock chiêu không theo hệ. Sau khi tiến hóa lên hệ mới mở chương 4 và unlock chiêu hệ").
  - **Học chiêu:** bé mới nở chỉ biết chữ V. Màn nào có ấn hình mới thì thắng màn đó là học được chiêu của hình đó. Trong màn đó lá bùa mới đã hiện sẵn (chữ "MỚI") để vẽ phá ấn, chỉ phá ấn chứ chưa ra đòn. Ấn trên đầu quái chỉ lấy từ hình đã học + hình đang dạy.
  - **Cổng map 4:** cần bé đã có hệ. Chưa có thì tranh bản đồ bị mây phủ, "Chờ bé tiến hóa", không nói sắp ra hệ nào.
  - **Tranh bản đồ** (Dat: "Giữ dạng bản đồ vậy nhưng làm đồ họa đẹp hơn", ảnh `Docs/art/63_tranh_10_map.jpg`, `64_ban_do_truoc_sau.jpg`): mỗi map một sa bàn 3D chụp chéo từ trên xuống, có nét mực và hạt giấy, đường mòn vẽ liền trong tranh đi đúng qua 10 nút.
    - 1 cối xay gió, ao sen · 2 nấm đỏ khổng lồ · 3 đảo nối cầu ván · 4 núi lửa, sông dung nham · 5 hang tinh thể · 6 ruộng lúa, đụn rơm, cây lá đỏ · 7 rừng nấm phát sáng, đèn lồng · 8 hồ băng, thông tuyết · 9 đảo bay trên mây, cầu treo · 10 cổng sao, chòm sao.
    - Nút màn là khoanh gỗ (mở = vàng, chưa mở = xám), màn tới lượt có quầng sáng; đoạn đã qua in dấu chân mèo, chưa tới là chấm sáng; sao nằm trên bảng gỗ nhỏ.
    - File `Resources/UI/Maps/map1..10.jpg` + `mist.png` (tổng 2,9 MB), dựng bằng `Tools/Icons/hunt_maps.py` rồi `hunt_maps_ink.py`. Đổi chỗ nút (`HuntMapView.Spots`) thì phải đổi `SPOTS` và dựng lại tranh; `HuntMapTapTests` báo nếu lệch.
    - Máy ngắn hoặc máy tính bảng: tranh thu nhỏ giữa khung chứ không bị ép bẹp (`HuntMapFit`, lệch tối đa khoảng 15%).

    | Chiêu | Chữ trên lá bùa | Loại | Tác dụng | Hồi khi săn | Hồi khi đấu (hệ Lửa) | Học ở màn | Nhóm |
    |---|---|---|---|---|---|---|---|
    | Vồ Nện | NỆN | Tấn công | nhảy tới nện cả đám ở mũi nhọn | 3.5 giây | 2.4 giây | biết sẵn | chung |
    | Tia Sét | SÉT | Tấn công | sét nhảy từ con này sang con kia | 6 giây | 6 giây | 1-2 | chung |
    | Hất Tung | HẤT | Khống chế | hất tung cả đám, choáng một lúc | 7 giây | 8 giây | 1-5 | chung |
    | Vòng Gom | GOM | Khống chế | gom cả đàn vào giữa rồi xoáy cào | 5 giây | 8 giây | 1-8 | chung |
    | Khiên Lá | KHIÊN | Phòng thủ | lá che quanh mình, đỡ hơn nửa đòn | 13 giây | 12 giây | 2-2 | chung |
    | Cào Liên Hoàn | CÀO | Tấn công | cào liền 4 nhát quanh nét vẽ | 8 giây | 7 giây | 2-5 | chung |
    | Hồi Sức | HỒI | Hồi máu | liếm vết thương, hồi máu ngay | 20 giây | 16 giây | 2-8 | chung |
    | Bẫy Gai | GAI | Bẫy | đặt 3 bẫy gai, quái giẫm vào là nổ | 11 giây | 9 giây | 3-2 | chung |
    | Tiếng Gầm | GẦM | Tấn công | gầm một tiếng, cả đám quanh mình bật ra | 10 giây | 7 giây | 3-5 | chung |
    | Bẫy Lưới | LƯỚI | Bẫy | giăng lưới to, quái dính vào là bị trói | 14 giây | 13 giây | 3-8 | chung |
    | Lốc | LỐC | Tấn công | gọi lốc xoáy hệ cuốn cả đàn | 12 giây | 10 giây | 4-1 | hệ |
    | Khiên Hệ | KHIÊN HỆ | Phòng thủ | bật thế thủ riêng của hệ | 15 giây | 18.9 giây | 4-4 | hệ |
    | Chiêu Hệ | CHIÊU HỆ | Tấn công | tung chiêu lớn của hệ | 12 giây | 4.3 giây | 4-8 | hệ |
    | Bẫy | BẪY HỆ | Bẫy | chôn 1 quả bẫy hệ, nổ rất to | 14 giây | 11 giây | 5-3 | hệ |
    | Tuyệt Chiêu | TUYỆT CHIÊU | Tấn công | đầy Nộ thì tung được Tuyệt chiêu | đầy Nộ | đầy Nộ | 6-1 | hệ |
    | Suối Hồi | SUỐI | Hồi máu | mở vòng suối, đứng trong đó hồi máu dần | 24 giây | 20 giây | 6-6 | hệ |
    | Mưa | MƯA | Tấn công | mưa 7 phát xuống đầu quái | 17 giây | 13 giây | 7-5 | hệ |
    | Bốn Lá | MẠNH | Tăng sức | mọi đòn mạnh hơn hẳn trong 8 giây | 24 giây | 18 giây | 8-4 | hệ |
    | Ngưng Đọng | NGƯNG | Khống chế | cả bãi đứng im 3 giây | 28 giây | 20 giây | 9-3 | hệ |
    | Linh Miêu | LINH MIÊU | Tấn công | gọi mèo thần chạy quanh cào giúp 6 giây | 30 giây | 20 giây | 10-1 | hệ |

    Hình vẽ theo thứ tự: V, Z, Λ, vòng tròn, U, W, trái tim, tam giác, M, hình vuông, xoắn ốc, vô cực, con cá, đồng hồ cát, ngôi sao, lò xo, vương miện, cỏ bốn lá, viên ngọc, đầu mèo.
  - **10 map** (mỗi map: màn 4 và 9 có đầu đàn, màn 7 giữ tổ, màn 10 trùm, còn lại hạ hết quái; không còn màn nhặt quả sáng):

    | Map | Tuổi hợp | Số quái mỗi màn | Trùm | Chiêu dạy |
    |---|---|---|---|---|
    | 1. Đồi Cỏ Gió | Baby | 9 đến 19 | Vua Chất Nhờn | Tia Sét (1-2), Hất Tung (1-5), Vòng Gom (1-8) |
    | 2. Rừng Nấm | Child | 22 đến 30 | Chúa Nấm | Khiên Lá (2-2), Cào Liên Hoàn (2-5), Hồi Sức (2-8) |
    | 3. Hồ Sương | Teen | 29 đến 35 | Người Đá Sương | Bẫy Gai (3-2), Tiếng Gầm (3-5), Bẫy Lưới (3-8) |
    | 4. Núi Lửa | Adult | 34 đến 40 | Heo Lửa Đầu Đàn | Lốc (4-1), Khiên Hệ (4-4), Chiêu Hệ (4-8) |
    | 5. Hang Pha Lê | Adult | 38 đến 44 | Người Đá Pha Lê | Bẫy (5-3) |
    | 6. Đồng Hoàng Hôn | Adult | 46 đến 53 | Vua Nhờn Hoàng Kim | Tuyệt Chiêu (6-1), Suối Hồi (6-6) |
    | 7. Rừng Đêm | Ultimate | 50 đến 58 | Chúa Nấm Đêm | Mưa (7-5) |
    | 8. Hồ Băng | Ultimate | 55 đến 64 | Người Đá Băng | Bốn Lá (8-4) |
    | 9. Đỉnh Mây | Ultimate | 59 đến 68 | Heo Sấm Đầu Đàn | Ngưng Đọng (9-3) |
    | 10. Cổng Sao | Ultimate | 63 đến 75 | Người Đá Sao | Linh Miêu (10-1) |

    Map 1–3 giữ cảnh gốc (đồng cỏ có cổng đá, rừng nấm, hồ). **Map 4–10 có cảnh trận riêng theo tranh bản đồ** (Dat 27/12: "Dựng cảnh riêng"; `Garden/Scenery/{HuntLands,HuntLandsParts}.cs`, `HuntMap.Land`, ảnh `Docs/art/65_canh_tran_map_4_10.jpg`): Núi Lửa phun 3 dòng, sông và hồ dung nham; hang tím với cụm pha lê lớn, ao xanh; đồng lúa, cuộn rơm, bù nhìn, phong đỏ; nấm khổng lồ phát sáng, ao soi trăng, đèn lồng; hồ băng nứt, thông tuyết, người tuyết; đảo bay trên biển mây, cầu ván, cối xay gió quay; cổng tròn xoáy sáng giữa trời sao. Hình bãi, vật cản và chỗ chạy nhanh vẫn của `HuntArena` nên độ khó không đổi; Hồ Băng: 3 ụ tuyết là chỗ chạy nhanh, đi trên băng chậm như lội nước. Giữa bãi luôn nền êm, sáng vừa để quái, vệt đỏ, nét vẽ nổi. Mỗi cảnh 26–50 nghìn tam giác (cảnh gốc 98–133 nghìn), không đèn điểm. Quái và trùm map 6–10 dùng lại model cũ, màu và tên khác.
  - **Độ khó lúc mới làm, khi cả 10 map còn chậm quái lúc vẽ** (số hiện nay ở mục "Độ khó theo lực chiến"; `Tools/HuntBalance`, 24 trận mỗi ô, hệ Ánh Sáng, bé đúng tuổi, % thắng). Tay mới = máy chơi tay nghề 0,1, vừa = 0,5, giỏi = 0,9:

    | Màn | Trước (18 màn cũ): số quái · mới / vừa / giỏi | Nay: số quái · mới / vừa / giỏi |
    |---|---|---|
    | 1-1 | 86 · 50 / 100 / 100 | 9 · 100 / 100 / 100 (35 giây) |
    | 1-2 | 87 · 50 / 100 / 100 | 13 · 100 / 100 / 100 |
    | 1-10 trùm (trước 1-6) | 81 | 17 · 100 / 100 / 100 |
    | 2-10 trùm (trước 2-6) | 28 / 98 / 100 | 24 · 100 / 100 / 100 |
    | 3-1 | 53 / 100 / 100 | 29 · 95 / 100 / 100 |
    | 4-1 | | 37 · 58 / 100 / 100 |
    | 5-5 | | 40 · 75 / 100 / 100 |
    | 6-1 | | 48 · 29 / 100 / 100 |
    | 7-10 trùm | | 50 · 58 / 100 / 100 |
    | 8-5 | | 60 · 4 / 100 / 100 |
    | 9-1 | | 64 · 8 / 91 / 100 |
    | 10-1 | | 73 · 4 / 100 / 100 |
    | 10-10 trùm | | 63 · 8 / 95 / 100 |

    Tổ ở màn giữ tổ cứng thêm 14% mỗi map (`HuntConfig.WardHpPerMap`) vì map sau đông quái hơn. Nước bớt khiên và hồi máu, Lửa chém mạnh hơn.
  - **Chậm quái lúc vẽ chỉ còn ở map 1** (29/12/2026, `HuntPathConfig.SlowDrawMaps`, `HuntSimulation.SlowsWhileDrawing`; Dat: "Làm lại chỉ cho chương 1 là slow motion lúc vẽ thôi. Các chương còn lại giữ nhịp độ bình thường"). Từ map 2, quái, đạn, vùng đỏ và hồi chiêu chạy cùng một nhịp dù bạn đang vẽ, đang lần theo nét sáng của lá bùa, hay bé đang tự đánh.
    - Vẫn làm chậm quái, vì là phần thưởng hoặc tác dụng của chiêu: né chuẩn, Bão nét, Ngưng Đọng, đòn hệ Nước. Leo tháp và 1vs1 từ trước tới giờ không chậm lúc vẽ.
    - Bé học né theo chủ: số mốc đo lại (`HuntPilot.HandOf`), vì quái chạy đúng nhịp thì ai cũng thoát vùng đỏ ít hơn; để số cũ thì bé tưởng chủ không bao giờ né.
    - Bảng đo trước / sau của riêng việc này nằm trong lịch sử file (`40a872c`); số hiện nay ở mục dưới.
  - **Độ khó theo lực chiến của bé** (29/12/2026; Dat: "còn tùy vào lực chiến của bé nữa chứ, bé mạnh lên thì qua màn sau dễ hơn. Còn bé child thì tới chương 3 là khó là đúng").
    - **Lực chiến gồm gì:** tuổi (×1 / 1,5 / 2,2 / 3,2 / 4,2), hệ (+25% một chỉ số, Bóng Tối +10 chí mạng), bí ngô (+1% Máu và Công mỗi quả, tối đa 10), đang Mệt −30%. Từ 30/12 điểm tập cũng cộng, tối đa 20% chỉ số (**G100**); thói quen, độ no không cộng. Bảng dưới đo lúc chưa có điểm tập.
    - **Lỗi luật cũ:** quái mạnh lên theo bé (G71 `MatchHp` 0,8, `MatchAtk` 0,7), nên bé hơn 1 tuổi cũng không thắng nhiều hơn. **Bỏ hẳn**: quái mỗi màn cố định. Bé lớn quay lại map đầu giờ quét rất nhanh.
    - **Sức cắn map sau** (`AdventureConfig.MapAtk`, đầu map 1…10 + cuối map 10): cũ 0,35 0,6 0,7 0,73 0,78 0,84 0,92 1 1,06 1,12 1,25 → nay giữ 0,73 từ map 4. Quái vẫn mạnh lên theo `MapLevels` và đông dần. Lý do: Ultimate không còn tuổi nào để lớn thêm, mà tay thường thắng 0% ở map 9, 10. Map 1–3 không đổi.
    - Leo tháp, 1vs1 không dùng các số này, không đổi.
    - **% thắng trước → nay** (`Tools/HuntBalance -- lực 24`, 24 trận mỗi màn, cả 10 màn mỗi map, hệ Ánh Sáng). Các số đo trước đây đều là bé đúng tuổi, khỏe, chưa ăn bí ngô:

    Tay thường:

    | Map | Đúng tuổi là | Kém 1 tuổi | Mệt (−30%) | Đúng tuổi | + đủ bí ngô (+10%) | Hơn 1 tuổi |
    |---|---|---|---|---|---|---|
    | 1 | Baby rồi Child | 100 → 100 | 100 → 100 | 100 → 100 | 100 → 100 | 100 → 100 |
    | 2 | Child | 24 → 24 | 35 → 35 | 99 → 99 | 97 → 99 | 99 → 100 |
    | 3 | Teen | 24 → 24 | 21 → 21 | 82 → 95 | 83 → 100 | 82 → 100 |
    | 4 | Adult | – | 42 → 58 | 53 → 97 | 56 → 99 | 44 → 100 |
    | 5 | Adult | – | 4 → 9 | 33 → 82 | 32 → 93 | 43 → 100 |
    | 6 | Adult | – | 1 → 7 | 7 → 41 | 11 → 64 | 15 → 99 |
    | 7 | Ultimate | 7 → 60 | 10 → 57 | 18 → 99 | 21 → 100 | – |
    | 8 | Ultimate | 0 → 14 | 0 → 10 | 1 → 85 | 3 → 93 | – |
    | 9 | Ultimate | 0 → 1 | 0 → 0 | 0 → 53 | 0 → 73 | – |
    | 10 | Ultimate | 0 → 7 | 0 → 8 | 0 → 38 | 0 → 56 | – |

    Bé tự đánh (tay thường dạy):

    | Map | Đúng tuổi là | Kém 1 tuổi | Mệt (−30%) | Đúng tuổi | + đủ bí ngô (+10%) | Hơn 1 tuổi |
    |---|---|---|---|---|---|---|
    | 1 | Baby rồi Child | 100 → 100 | 100 → 100 | 100 → 100 | 100 → 100 | 100 → 100 |
    | 2 | Child | 13 → 13 | 18 → 18 | 85 → 88 | 93 → 98 | 93 → 100 |
    | 3 | Teen | 11 → 11 | 10 → 10 | 48 → 96 | 71 → 94 | 81 → 100 |
    | 4 | Adult | – | 15 → 34 | 30 → 91 | 30 → 95 | 19 → 100 |
    | 5 | Adult | – | 0 → 0 | 8 → 80 | 15 → 69 | 19 → 96 |
    | 6 | Adult | – | 0 → 3 | 3 → 13 | 3 → 13 | 9 → 90 |
    | 7 | Ultimate | 0 → 19 | 0 → 9 | 2 → 78 | 4 → 88 | – |
    | 8 | Ultimate | 0 → 1 | 0 → 0 | 0 → 25 | 0 → 45 | – |
    | 9 | Ultimate | 0 → 0 | 0 → 0 | 0 → 2 | 0 → 23 | – |
    | 10 | Ultimate | 0 → 0 | 0 → 1 | 0 → 10 | 0 → 10 | – |

    - Tay giỏi thắng 99–100% ở mọi map với bé đúng tuổi. Người mới vẽ rất chậm (chữ V 2 giây): hơn 1 tuổi thì map 2, 3 từ 11%, 8% lên 85%, 91%, map 4 60%; từ map 5 vẫn gần như không qua được, phải vẽ nhanh tay hơn.
    - Hệ Lửa khó nhất ở cuối game: Ultimate, tay thường, map 8 / 9 / 10 thắng 29 / 1 / 13% (Ánh Sáng 85 / 53 / 38%, Thép 70 / 26 / 23%, Bóng Tối 69 / 28 / 29%, Nước 75 / 35 / 24%).
    - **Nhịp nuôi:** mỗi tuổi có một map chặn (Child ở map 3, Adult ở map 6), lên tuổi là qua 99–100%. Trong lúc chờ: hết Mệt, ăn bí ngô. Bí ngô: hướng dẫn tặng 1 hạt (3 quả sau 7 ngày), trùm map 3 và quái từ map 4 mới rơi thêm hạt, quầy không bán hạt, nên đủ 10 quả thường là lúc đã Ultimate.
    - **Chưa có:** thẻ màn chưa báo bé yếu hay khỏe so với màn (`AdventureService.DifficultyOf` có sẵn mà chưa chỗ nào ở Săn quái hiện ra).
    - Màn 1-1 rất hiền: không vẽ gì bé tự cào cũng thắng, mất gần 2 phút (từ 27/12, không đổi lần này).
  - **Mang 6 chiêu đi 1vs1 và Leo tháp:** chọn ở sảnh 1vs1 (nút "Đổi chiêu") hoặc bản đồ tháp (nút "6 chiêu"). Ô trống tự lấy chiêu nên mang. Hình vẽ giống hệt lúc săn, nên Vồ giờ là chữ V (trước là Z). Mỗi chiêu hồi riêng theo bảng trên. Có bên mang chiêu thêm thì máu cả 2 bên × 1,12 để trận vẫn 27–44 giây. 5 hệ thắng nhau 38–64% (`Tools/DuelBalance -- bo`).
  - **Đối thủ:** người chơi ảo và bé nhiễm bóng chỉ biết chiêu tới cỡ tuổi của mình.
  - **Leo tháp dễ lại ở 30 tầng đầu** (`TowerConfig`, `TowerOdds`; % thắng của tay mới, trước → nay): tầng 1: 93 → 100, 2: 55 → 95, 4: 28 → 90, 5: 5 → 75, 8: 28 → 58, 10: 3 → 25, 12: 0 → 48, 14: 0 → 58, 20: 0 → 13. Tay vừa phải (0,3): tầng 5: 28 → 100, 10: 5 → 88, 20: 5 → 65.
  - **Máy đọc nét** (`RuneReader`): vẽ cẩn thận đúng 97–100% mỗi hình (trung bình 99,8%), vẽ rất ẩu trung bình 94,6%, tệ nhất là hình vuông 62% (bị đọc thành vòng tròn). Chỉ đọc ra hình bé đã học hoặc đang được dạy.
  - **File lưu cũ:** chương 1 → map 1, chương 2 → map 2 và 3, chương 3 → map 4; giữ sao, không trả Coin lần nữa. Bé Adult trở lên giữ Khiên hệ, Chiêu hệ, Tuyệt chiêu đang có (`AdventureData.KeptSkills`). Bé mất thì bé mới học lại từ chữ V.
  - **Bản mạng 9** (`NetProto.Version`, từ G100 là 10): lệnh có thêm mã chiêu, gói bé có thêm bộ chiêu. Game và máy chủ phải lên cùng lúc; bản lệch bị từ chối.
- **G97 — Hướng dẫn đầu game chờ bé làm xong hẳn** (27/12/2026, `Garden/TutorialService.cs`, `Garden/View/TutorialView.cs`, `PetBrain.Doing`, `PetController.Doing`, `Core/ReadTime.cs`; Dat: "phần hướng dẫn đầu game đang bị gấp quá, ví dụ cho ăn thì phải chờ ăn xong")
  - **3 nhịp mỗi bước:** nhắc bạn làm → bạn làm rồi thì chờ bé (thẻ thu nhỏ, cất bàn tay, camera theo bé) → bé xong 0,8 giây thì hiện dấu tích + 1 câu, đọc xong mới sang bước sau.
  - **Lúc nào sang bước:**

    | Bước | Trước | Giờ |
    |---|---|---|
    | Nở trứng | bé vừa nhảy ra là bật ô đặt tên | đọc xong câu "Bé nở rồi" mới hỏi tên |
    | Đặt tên | bấm Xong là sang bước ngay | hiện tên mới một nhịp |
    | Đi lại | vừa chạm đất, bé chưa đi | bé tới nơi, đứng lại |
    | Vuốt ve | chạm 1 cái, hoặc ngay lượt xoa đầu | phải xoa thật; nhấc tay và bé mừng xong |
    | Cho ăn | vừa chọn món, bé chưa ra khay | bé ăn hết tô (20 đến 50 giây) |
    | Tắm | bé vừa chạm nước | lên bờ, lau hoặc tự làm khô xong; bé ngồi chờ khăn thì thẻ chỉ cách lau |
    | Gieo hạt | vừa chọn hạt | bé gieo xong 3 hố, đi múc nước tưới xong (28/12); bé ngủ thì thẻ chỉ cách gọi dậy |

  - **Chữ đứng đủ lâu:** `ReadTime` = 0,8 giây + 22 ký tự mỗi giây, ít nhất 1,8 giây. Mỗi thẻ nhắc chỉ còn 1 việc, điều đáng nhớ nói lúc chờ bé.
  - **Không bị kẹt:** bé bỏ dở bữa thì chờ bé quay lại ăn nốt, quá 12 giây có nút Tiếp, tô bị dọn thì tự đi tiếp. Bé no hoặc ốm lắc đầu thì nói lý do rồi sang bước. Bé ngủ thì thẻ chỉ cách gọi dậy. Bé làm mãi không xong 60 giây thì có nút Tiếp. Tắt game lúc bé đang làm: mở lại vào bước sau.
  - **Không chồng lên nhau:** thẻ chờ camera lướt xong cảnh mở đầu, ẩn khi mở menu chân mèo, bản đồ săn, sảnh đấu. Điểm battle pass và tin tình thân gom lại, học xong mới báo; điểm danh mở sau cùng. Hỏi bật thông báo đếm 20 giây từ lúc học xong (trước đếm cả lúc học nên hỏi ngay).
  - Mẹo lần đầu săn quái: mỗi câu đứng ít nhất 3,2 giây (trước 1,6).
- **G98 — Bé làm hết việc vườn rau, bong bóng suy nghĩ không đổ bóng** (28/12/2026, ảnh `Docs/art/68_be_lam_vuon.jpg`, `69_sau_moi.jpg`, `FarmService.Orders`, `Garden/View/GardenHabits.Farm.cs`, `Garden/View/PetTalkView.cs`, `Garden/Scenery/CaterpillarGen.cs`; Dat: "Tưới nước có cây thì bé đi lấy lá tưới, có cây lại k cần là sao. Mọi thao tác nên để bé làm: từ gieo hạt, bắt sâu, tưới nước, thu hoạch")
  - **Vì sao trước đây lúc có lúc không:** bé chỉ đi múc nước khi đang rảnh; đang ngủ, ăn, chơi hay tưới dở luống khác thì game tự làm ướt luống ngay.
  - **Giờ:** chạm luống = thêm 1 việc vào hàng chờ, vườn chỉ đổi đúng lúc bé làm tới. Mỗi lần chạm lấy việc gấp nhất chưa nhờ: bắt sâu → hái → tưới. Nhờ nhiều luống thì bé làm lần lượt. Luống đang chờ có dấu chân bé thay giọt nước.

    | Bé đang | Khi bạn nhờ |
    |---|---|
    | rảnh, đi dạo, đuổi bướm, phơi nắng, cào cát | bỏ đó ra làm ngay |
    | ăn, tắm, uống nước, đi vệ sinh, làm việc vườn khác | xong việc đó rồi làm |
    | ngủ | việc chờ, bé dậy là làm (chạm 2 lần để gọi dậy) |
    | ốm | việc chờ tới khi khỏe |
    | bị bạn gọi đi giữa chừng | 1,5 giây sau khi rảnh thì quay lại làm tiếp |

  - **Gieo:** cào 3 hố dọc luống, thả hạt, lấp, rồi tự đi múc nước tưới. **Hái:** hái 3 cụm bỏ lên lá sen, tha ra giỏ cạnh khay ăn. **Tưới, bắt sâu:** như cũ (G54), giờ luống nào cũng vậy.
  - Việc chưa làm xong lưu trong file game (`FarmData.Orders`). Thoát game thì bé làm tiếp theo giờ thật (**G107**, 02/01; trước đó coi như làm nốt ngay). Đi săn, đi dạo, đấu thì việc chờ tới khi về vườn. Bé mất thì bỏ.
  - Nhiệm vụ battle pass "tưới nước" tính lần bạn nhờ; lần bé tự ý đi tưới và lần tưới ngay sau khi gieo không tính.
  - **Con sâu mới:** 1 thân liền 8 đốt, đầu tròn có mắt, má hồng, 2 râu, chân; bò kiểu cong lưng rồi duỗi, thỉnh thoảng dừng gặm. Bị vồ thì văng ra bãi cỏ.
  - **Bong bóng suy nghĩ / câu nói:** vẽ trên lớp giao diện (dưới HUD) thay cho khối cầu 3D, nên không đổ bóng xuống cỏ, không bị hậu kỳ kéo trắng thành xám. Giọt nước và dấu chân trên luống cũng không đổ bóng.
- **G99 — Mở hộp quà bé tặng** (29/12/2026, `Garden/Scenery/GiftBoxMotion.cs`, `Garden/View/BondViews.cs`, `Tools/Blender/gift_box_open.py`, ảnh `Docs/art/70_mo_hop_qua.jpg`; Dat: "Hộp quà mở mỗi ngày vẫn hơi lỗi", "Lúc mở nắp")
  - Hộp nhún, nắp bật lên khỏi cổ hộp, lộn 1 vòng sang phải, rơi xuống cỏ, nằm ngửa mặt nơ lên. 5 xu và sao văng ra, hộp mở 1 lúc rồi cùng thu nhỏ. Cả cảnh 2,65 giây.
  - Model: nắp gồm cả vành; hộp có cổ, 4 thành trong, đáy giấy vàng cao hơn ngọn cỏ.
  - Luật quà, số Coin, hạt giống giữ nguyên. Quà theo ngày game 6 giờ sáng GMT+7, múi giờ của máy không ảnh hưởng.
- **G100 — Điểm tập cộng vào mọi lực chiến, có trần** (30/12/2026, `StatsConfig.TrainingMax / TrainingFull / TrainingNormal`, `StatsRules.{TrainingBoost,Normal,Ceiling}`, `TrainingVector.Trained`; Dat: "Có cộng chỉ số phụ này vào mọi lực chiến. Tuy nhiên có giới hạn trần, ko phải càng tập càng mạnh. Chỉ chiếm tối đa khoảng 20% thôi")
  - **Luật:** Sức mạnh + Tốc độ + Chăm sóc cộng lại, nhân vào Máu, Công, Thủ, Tốc độ của bé. Không cộng chí mạng, nên lực chiến hiện trên thẻ tăng tối đa 14–17% từ Child trở lên, Baby 12%, hệ Bóng Tối 12–14%. Điểm Bóng tối là do bé bị bỏ bê nên không tính.
  - **Càng về sau càng chậm:** `20% × √(điểm / 600)`, từ 600 điểm trở lên là đầy.

    | Điểm tập | 25 | 50 | 100 | 200 | 300 | 400 | 600 trở lên |
    |---|---|---|---|---|---|---|---|
    | Cộng | 4% | 6% | 8% | 12% | 14% | 16% | 20% |

  - **Nhịp:** mỗi hướng vẫn tối đa 30 điểm một ngày tuổi (`DailyTrainingCap`), nên cày cả ngày cũng không đầy được trước Adult. Ước lượng (chưa có số liệu người chơi thật): nuôi kỹ khoảng 50 điểm một ngày thì đầy quanh ngày 12, nuôi vừa phải khoảng 20–27 điểm một ngày thì tới Ultimate còn 16%.
  - **File lưu cũ:** dùng luôn điểm tập bé đã tích từ trước. Bé mất thì bé mới tính lại từ đầu. Điểm tập vẫn dùng để chọn hệ như cũ.
  - **Leo tháp cân lại:** đối thủ mạnh thêm đúng bằng một bé nuôi vừa phải ở giai đoạn đó (`TrainingNormal` 10 / 40 / 100 / 220 / 400 điểm, tức 3 / 5 / 8 / 12 / 16%). Bé nuôi vừa phải thắng y như trước nên bảng `TowerOdds` không đổi; lực chiến đề nghị nhích lên theo. % thắng tay nghề 0,6 (`Tools/TowerBalance -- tap 20`):

    | Tầng | Chưa tập điểm nào | Vừa phải (như trước) | Tập đầy | Đầy + 10 bí ngô |
    |---|---|---|---|---|
    | 1–10 | 92 | 99 | 100 | 100 |
    | 11–20 | 81 | 92 | 100 | 100 |
    | 21–30 | 54 | 89 | 99 | 100 |
    | 31–40 | 34 | 68 | 97 | 100 |
    | 41–50 | 47 | 77 | 90 | 94 |
    | 51–60 | 43 | 76 | 92 | 95 |
    | 61–70 | 37 | 67 | 85 | 97 |
    | 71–80 | 27 | 67 | 86 | 96 |
    | 81–90 | 39 | 81 | 86 | 97 |
    | 91–100 | 18 | 56 | 67 | 82 |

  - **1vs1:** không phải chỉnh số nào. Ghép trận theo lực chiến (±10%) nên bé tập nhiều gặp đối thủ mạnh tương đương, người chơi ảo cũng theo lực chiến của bé. Hai bên cùng tập đầy thì độ dài trận và tỉ lệ thắng 5 hệ lệch không quá 2 điểm so với cùng chưa tập (`DUEL_TRAIN=600 Tools/DuelBalance`).
  - **Săn quái:** quái không đổi, nên bé được nuôi kỹ săn dễ hơn thật. % thắng của tay thường, hệ Ánh Sáng, 12 trận mỗi màn (`Tools/HuntBalance -- lực 12`). Mức "vừa phải" theo tuổi của bé:

    | Map | Kém 1 tuổi, vừa phải | Đúng tuổi, chưa tập | Vừa phải | Tập đầy | Đầy + 10 bí ngô | Hơn 1 tuổi, vừa phải |
    |---|---|---|---|---|---|---|
    | 2 (Child) | 31 | 100 | 98 | 100 | 100 | 100 |
    | 3 (Teen; kém 1 tuổi là Child) | 31 | 94 | 97 | 99 | 100 | 100 |
    | 5 (Adult) | – | 83 | 98 | 99 | 100 | 100 |
    | 6 (Adult) | – | 41 | 71 | 90 | 98 | 100 |
    | 8 (Ultimate) | 36 | 83 | 100 | 99 | 100 | – |
    | 9 (Ultimate) | 8 | 54 | 83 | 86 | 93 | – |
    | 10 (Ultimate) | 12 | 38 | 80 | 80 | 93 | – |

    Hệ Lửa vẫn yếu nhất cuối game nhưng hết bị tường chặn: map 9 từ 2% lên 22% (vừa phải), 32% (đầy), 55% (đầy + bí ngô); đo 6 trận mỗi màn.
  - **Máy chủ:** trần chỉ số trong vé tính thêm điểm tập và bí ngô (`StatsRules.Ceiling`). Trước đó quên bí ngô: bé Ánh Sáng hoặc Lửa ăn trên 5 quả bị báo "Chỉ số thú không hợp lệ". **Bản mạng 10**, game và máy chủ phải lên cùng lúc.
  - Bảng DEV ▸ Lớn ghi thêm "chỉ số +x%" cạnh điểm tập. Màn chơi thường chưa có chỗ nào ghi phần cộng này, chỉ thấy qua số lực chiến ở sảnh 1vs1 và bản đồ tháp.
- **G101 — Tắm hay ngủ liên tục không cộng giờ lớn** (31/12/2026 tắm, 02/01/2027 ngủ, `EvolutionConfig.{GrowBathGapHours,GrowSleepGapHours}`, `PetGrowth.{LastBathGrowthUtc,LastSleepGrowthUtc}`, `EvolutionService.{BathGrowthHoursLeft,SleepGrowthHoursLeft}`; Dat: "Chặn việc cho tắm liên tục thì +15 phút lớn. Chỉ cộng khi lâu không tắm thôi. Đang cộng liên tục, người chơi có thể spam")
  - **Luật:** tắm cộng 15 phút lớn khi lần tắm được cộng trước đã cách ít nhất **20 giờ**. Trước đây lần nào cũng cộng, tắm 32 lần là đầy trần 8 giờ của ngày.
  - **Vì sao 20 giờ:** bé sạch 100 hao 3 mỗi giờ nên khoảng 20 giờ thì xuống dưới 40, lúc nhìn thấy bẩn. Bảng nhịp lớn cũng tính mỗi ngày tắm 1 lần, nên tắm mỗi ngày với giờ giấc xê dịch vẫn đủ thưởng.
  - **Đếm từ lần được cộng**, không phải lần tắm gần nhất: điều ước đòi tắm ngay khi sạch dưới 85 (khoảng 5 giờ), chiều bé mà mất thưởng hôm sau thì oan.
  - **Lần tắm không được cộng:** bé vẫn sạch, vui, tình thân, nhiệm vụ như cũ; không hiện chữ "+15 phút lớn", không báo gì.
  - **Lưu cùng bé:** tắt mở game không tắm lại lấy thưởng được. Bé mới và file lưu cũ thì lần tắm đầu được cộng. Chỉnh giờ máy lùi lại thì chờ nhiều nhất 20 giờ.
  - Điểm tập Chăm sóc của tắm (3 điểm / lần, chung trần 30 / ngày tuổi) giữ nguyên.
  - **Ngủ** (Dat 02/01: "Chặn luôn"): giấc ngủ cộng 15 phút lớn khi giấc được cộng trước đã cách ít nhất **6 giờ**, đếm và lưu như tắm, riêng với tắm. Trước đây cho ngủ rồi gọi dậy ngay lần nào cũng cộng (năng lượng dưới 95), 32 lần là đầy trần. Ngủ trưa và ngủ đêm vẫn đủ thưởng. Giấc không được cộng vẫn hồi sức như cũ.
  - Chỗ hở còn lại lúc đó (vào Leo tháp rồi bỏ cuộc vẫn cộng) đã chặn ở **G102**.
- **G102 — Chặn mọi chỗ làm đi làm lại để lấy thưởng** (02/01/2027, `EvolutionService.AddStarGrowth`, `GameCalendar`, `RankService.PayWin`, test `SpamTests`; Dat: "Kiểm tra mọi thứ có thể spam rồi chặn giúp tôi nhé: vd như tháp thì chỉ cộng lần đầu, theo số sao đạt được của màn… vd màn 1 được 1 sao, được cộng 10p, đánh lại được 3 sao thì được cộng thêm 20p")
  - **Leo tháp:** mỗi sao của mỗi tầng cho **10 phút lớn, 1 lần cho mỗi bé** (`GrowTowerStarMinutes`). Thua, bỏ cuộc, đánh lại không thêm sao: không có gì, cả Coin. Trước đây vào rồi thoát cũng +20 phút mà không tốn sức. Thẻ tầng có ô "Giờ lớn" ghi số phút còn lấy được.
  - **Săn quái:** cũng theo sao, **15 / 10 / 10 phút** (`GrowHuntStarMinutes`), đủ 3 sao = 35 phút, bằng thắng lần đầu trước đây. Thắng lại màn cũ không cộng giờ lớn nữa, vẫn có 1 chút Coin (12%).
  - **Sao đã trả** ghi ở `PetGrowth.{TowerStarsPaid,HuntStarsPaid}`. Hôm đó đã đủ trần 8 giờ thì sao để dành, hôm khác thắng lại sẽ nhận. File cũ: sao đang có coi như đã trả. Bé mới: tính lại từ đầu.
  - **Hình nộm + đấu tập với bot:** cộng lại tối đa 60 phút lớn mỗi ngày, đấu tập phải thắng mới có.
  - **Thắng 1vs1:** 5 trận thắng đầu mỗi ngày có Coin (`PvpPaidWinsPerDay`), sau đó vẫn tính Elo. Trước đây 1 chai nước tăng lực 28 Coin đánh được khoảng 3,5 trận, thắng hết lãi 21 Coin, lặp mãi. Máy tự giới hạn, máy chủ không đổi.
  - **Nhiệm vụ "đấu N trận":** tự bỏ cuộc không tính, thua vẫn tính.
  - **Ghế gỗ hồi sức:** 10 phút chờ lưu cùng bé, tắt mở game không hồi lại ngay.
  - **Chỉnh giờ máy:** tắt mạng, chỉnh tới từng ngày lấy quà rồi bật mạng lại thì trước đây về ngay ngày đúng và làm lại được mãi. Giờ mở lố bao nhiêu ngày thì ngày game đứng yên chờ bấy nhiêu ngày thật. Máy lỡ sai ngày xa 1 lần chỉ chờ 2 ngày. Lần đầu có giờ máy chủ thì bỏ qua chuyện cũ. Máy không bao giờ bật mạng thì không phát hiện được.
  - **Cố ý để nguyên** (đã có giới hạn): cho ăn (no thì từ chối, tốn thức ăn), vuốt ve và đồ chơi (20 phút / ngày), điều ước (8 / ngày), đi dạo (chuyến đầu), tình thân (45 / ngày), điểm tập (30 mỗi hướng / ngày, trần 20%), nhiệm vụ và quà ngày, sổ tay quái và rương (1 lần), hạt rơi khi săn và 1 Coin thắng lại màn cũ (tốn 10 năng lượng).
  - **Nhịp lớn người chơi thường:** giờ thưởng khoảng 6,1 còn 5,3 giờ / ngày. Adult 5,6 thành 5,7 ngày, Ultimate 12,0 thành 12,3 ngày (tính tay theo bảng PACING mục 3, 2 màn săn mới và 1,2 tầng tháp mỗi ngày, trung bình 2 sao).
- **G103 — Bạn bè: kết bạn, nhắn tin, khiêu chiến, qua thăm nhà** (02/01/2027, `Online/Friends.cs`, `SocialService`, `LocalFriends`, `Garden/PlayDate.cs`, `VisitView` (từ G116 là `YardVisit`), `SceneFlowFriends`; người dùng: "làm thêm phần kết bạn, nhắn tin cho bạn, khiêu chiến với bạn, qua thăm nhà bạn, 2 bé gặp nhau ở vườn nhà bạn, có thể tương tác với nhau như rượt đuổi, đánh nhau, liếm nhau...")
  - **Lối vào:** chân mèo ▸ Bạn bè. Chấm đỏ khi có lời mời hoặc tin chưa đọc.
  - **Kết bạn:** mỗi người có mã 8 ký tự; nhập mã là gửi lời mời, bên kia nhận mới thành bạn. Tối đa 50 bạn, 20 lời mời chờ. Hủy bạn được, chặn được.
  - **Nhắn tin:** tối đa 160 chữ, 20 tin / phút, giữ 200 tin gần nhất mỗi cặp. Kết quả trận khiêu chiến và chuyến thăm cũng ghi vào khung chat.
  - **Khiêu chiến:** bạn đang chơi thì nhận lời trong 30 giây rồi 2 người đấu thật. Bạn vắng thì đấu với bé của bạn do máy điều khiển, hỏi trước khi vào. Không tính Elo, không có Coin; giờ lớn và nhiệm vụ tính như đấu tập (G102). Vẫn cần bé từ Teen như PvP.
  - **Qua nhà chơi:** 2 bé chạm mũi chào nhau rồi tự rủ nhau chơi; bấm nút để chọn Rượt đuổi, Đánh nhau, Liếm lông, Nằm cạnh, Nhảy nhót, Hát đối (thêm Cờ ca-rô: G113). Mới quen thì bé còn ngại, né ra khi bị liếm / nằm sát; chơi với nhau một lúc mới chịu. Chơi nhiều thì mệt, tự nằm nghỉ. Chạm bé thì bé nhảy lên mừng. Đánh nhau chỉ là đùa, không mất máu.
  - **Bé của bạn là bản lưu** máy bạn gửi lên lần cuối, do game điều khiển (từ G116: bạn đang ngắm vườn thì gặp đúng bé thật, và nhiều người qua cùng lúc được); bạn không nhìn thấy buổi thăm đang diễn ra, chỉ thấy dòng ghi trong khung chat. Vườn nào cũng chung khung cảnh, khác ở đồ trang trí.
  - **Điểm thân của 2 bé:** mỗi trò 2 điểm, tối đa 20 / ngày / cặp. Mới quen 0, Quen thân 10, Bạn thân 60, Tri kỷ 160. Về nhà bé vui thêm theo điểm thân vừa nhận (tối đa 24, hết điểm trong ngày thì thôi), chạy nhảy thì tốn sức (tối đa 12). Ốm, ngủ, kiệt sức thì không đi được.
  - **Chạy chung với phần kiểm của máy chủ (G105):** mời và nhận lời khiêu chiến thì game gửi bé lúc này lên trước, máy chủ chỉ nhận bé đúng giai đoạn đã kiểm và kẹp chỉ số như đấu hạng. Trận thắng giao hữu không được tính là trận thắng 1vs1 khi kiểm Coin. Đi thăm và giao hữu không đụng tới số nào máy chủ sửa.
  - **Ẩn app lúc đang ở nhà bạn:** bé đi cùng bạn nên việc vườn chờ, như lúc đi săn, đi dạo (G107).
  - **Chưa có máy chủ:** bạn là "hàng xóm" của game, giao diện ghi rõ. Từ 02/01/2027 họ có đời sống riêng, và có máy chủ thì vẫn còn: xem G114.
- **G104 — Mây suy nghĩ: thấy bé đang nghĩ gì, vì sao** (02/01/2027, `ThoughtMind.cs`, `ThoughtService`, `ThoughtCloud`, test `ThoughtTests`, `ThoughtTapTests`, ảnh `Docs/art/72_may_suy_nghi.jpg`; Dat: "làm nét lại Brain của bé, tôi cần thể hiện việc bé suy nghĩ trong game hay hơn, cá nhân hóa hơn trong suốt quá trình nuôi và phát triển của bé. Cần thể hiện được Model AI là key feature của game")
  - **Vì sao cần:** não đã học thật (nếp quen, thích / ghét, giờ của chủ, chỗ ruột) nhưng ngoài vườn bé tự đi làm việc mà không cho thấy lý do, AI chạy cũng không có dấu hiệu gì, và Baby nói câu dài như Ultimate.
  - **Mây hình "vì sao → muốn gì":** bé tự chọn việc thì mây hiện chuỗi hình lấy thẳng từ não của chính bé (`ThoughtRules.Explain`): nếp quen, giờ chờ chủ, đói / mệt, cảm giác đã học, chỗ ruột, trời, nét bẩm sinh. Cùng 1 việc, 2 bé nuôi khác nhau thì lý do khác nhau. Không nhắc tới hệ (thẻ chọn hệ vẫn giấu bé nghiêng hệ nào).
  - **Bạn vừa làm gì cho bé:** tắm, cho ăn, vuốt, gọi dậy... mây hiện bé thấy thế nào (tim / tim nứt), có so với những lần trước.
  - **AI phân vân:** lúc rảnh, 2–3 việc não đang muốn hiện cạnh nhau, AI trên máy chọn 1 số kèm lý do, rồi bé **đi làm đúng việc đó**. AI hỏng hoặc bị ngắt thì bé theo việc não muốn nhất. Bé không bao giờ đứng chờ AI.
  - **AI nói thành lời:** chữ hiện dần trong mây. Mây có chữ hoặc đang chờ AI thì có dấu lấp lánh. 3 chấm "đang nghĩ" mang màu mắt của bé và **chỉ hiện khi AI đang chạy thật** (cả lúc bé nghĩ câu trả lời chat).
  - **Chạm mây:** nghe bé nghĩ tiếp, từ Teen trở lên nối với một chuyện cũ bé còn nhớ; chạm lần nữa là mở ô trò chuyện để trả lời bé. Chưa có AI thì chạm chỉ thêm hình vì sao.
  - **Lớn dần theo giai đoạn:**

    | | Baby | Child | Teen | Adult | Ultimate |
    |---|---|---|---|---|---|
    | Câu dài tối đa (chữ) | 4 | 7 | 12 | 16 | 20 |
    | Hình trong mây | 1 | 2 | 3 | 3 | 3 |
    | Phân vân mấy việc | chưa biết | 2 | 3 | 3 | 3 |

    Giới hạn chữ áp cho mọi câu AI viết cho bé (chat, chào, mong muốn...). Câu quá dài thì cắt ở chỗ ngắt câu, không có chỗ ngắt thì bỏ.
  - **Câu nói đầu tiên:** lần đầu có bộ não AI và mỗi lần lên giai đoạn, bé nói 1 câu (mây viền vàng), giữ ở đầu trang Nhật ký. Không tốn lượt.
  - **Nhịp riêng:** 8 tính cách có 8 nhịp mây (nhanh chậm, nhún, cỡ).
  - **Chưa có AI:** chỉ có hình. Không có câu viết sẵn nào.
  - **Lượt mỗi ngày (pin):** 10 lần nghĩ thành lời, 8 lần phân vân, cách nhau ít nhất 5 và 9 phút; chạm mây tính vào 40 lượt chat. Mây cách nhau ít nhất 35 giây, cùng 1 điều cách 6 phút.
  - **Chưa đo được:** model thật (Qwen 0,8B / 0,5B) viết hay tới đâu, mất mấy giây, tốn pin bao nhiêu. Lời nhắc đã tính vừa bộ nhớ của model (`MindBudgetTests`).
- **G105 — Máy chủ kiểm dữ liệu chơi, vẫn chơi được không mạng** (02/01/2027, `TradeBook`, `PetMarks`, `SaveCheck.cs`, `OnlineService`, `Server/PawAI.Server/Audit/`, test `TradeBookTests`, `CheatTests`, `CheatNetTests`; Dat: "Làm vụ chống cheat ở local được ko? Data phải qua server để verify, vẫn có mode offline nhưng sẽ gửi lên server để verify data sau"):
  - **Cách làm:** máy ghi sổ thu chi cộng dồn trong file lưu, gửi kèm file như trước. Máy chủ giữ sổ cái riêng, so 2 lần gửi rồi tính lại bằng đúng luật và bảng số của game. Cộng dồn nên mất gói, gửi lại, gửi muộn đều ra cùng kết quả. Không gửi từng việc một: mất 1 việc ở giữa là lệch cả chuỗi, người chơi thật bị oan.
  - **Ngày tính theo máy chủ.** Nguồn hằng ngày (điểm danh, đào, mong muốn, quà của bé, 1vs1, bot, săn lại, nhiệm vụ) có trần = mức 1 ngày của người chăm nhất × số ngày thật, được ứng trước 1 ngày vì đồng hồ 2 bên lệch nhau. Thưởng 1 lần (sao, rương, tình thân, lên giai đoạn, sinh nhật) tính từ mốc.
  - **Máy chủ quyết định:** Ngọc, VIP, Coin, túi đồ, điểm và quà battle pass. **Máy chủ chỉ chặn số vô lý:** giờ lớn, giai đoạn, sao săn, sao tháp. **Không kiểm:** vườn rau, phụ kiện, tình thân, nhật ký, não của bé.
  - **Chưa kiểm xong thì người chơi thấy gì:** mọi thứ dùng được ngay như thường. Cài đặt có 1 dòng "Máy chủ kiểm dữ liệu gần nhất lúc...".
  - **Không khớp:** chỉ kéo phần sai về, có 1 thư trong hòm thư kể rõ từng món. Không khóa tài khoản, không xóa bé, đồ đã dùng hết thì không ghi nợ. Bản gốc giữ 30 ngày trên máy chủ.
  - **Cần mạng:** dùng Ngọc (bản có máy chủ) và 1vs1 với người khác. Trước khi tìm trận, game gửi dữ liệu bé lên trước.
  - **Khôi phục bản sao lưu cũ của điện thoại, 2 máy:** bản mới hơn trên máy chủ thắng, game tải về và nhắc mở lại. Trước đây bản cũ ghi đè bản mới.
  - **File lưu có từ trước, máy cũ sau khi chuyển máy:** nhận số đang có làm mốc, chỉ bớt phần vượt mức 90 ngày chơi chăm. Ngọc phải có đơn trên máy chủ.
  - **Bản Dev** nối máy chủ thật cũng bị chỉnh lại khi dùng bảng DEV, trừ khi máy chủ bật `AllowDev`.
  - **Thêm chỗ cho Coin mới** thì thêm nguồn ở `CoinReasons` và trần ở `CoinLimits.cs` (`TradeBookTests` quét mã nguồn, quên là báo lỗi). Thêm món mới vào túi thì đi qua `ShopService` để sổ tự ghi.
  - **Còn làm được:** khai khống trong mức 1 ngày, khai qua màn vừa tầm bé, tạo tài khoản mới với file cũ giả (`Server/README.md` mục 8).
- **G106 — Bé xưng hô như người nhà** (02/01/2027, `Kinship.cs`, `BrainService.SetOwnerCall`, test `KinshipTests`, ảnh `Docs/art/73_be_xung_ho.jpg`; Dat: "Bé xưng như nào cho thân thương hơn. Bạn tôi nghe chán")
  - **Cách gọi:** người chơi chọn bé gọi mình là ba, bố, mẹ (bé xưng **con**) hoặc anh, chị (bé xưng **em**). Chưa chọn thì bé xưng con, gọi "ba mẹ", không đoán người chơi là nam hay nữ.
  - **Chọn ở đâu:** thẻ hỏi 1 lần trong vườn, sau hướng dẫn và điểm danh, đóng lại cũng được; Cài đặt ▸ "Bé gọi bạn là"; hoặc dặn lúc trò chuyện ("gọi mẹ đi", "gọi mình là ba nhé", nhận thêm má, cô, chú, dì, cậu, ông, bà). Người chơi tự xưng ("mẹ về rồi nè") thì bé bắt chước, nếu chưa chọn.
  - **Áp cho mọi câu AI viết:** mây suy nghĩ, chat, chào, mong muốn, câu nghĩ sẵn, nhật ký. Lời nhắc dặn cách xưng hô, rồi câu AI viết ra còn được sửa lại nếu model lỡ nói "mình", "bạn". "Một mình", "giật mình", "bạn thỏ", "kết bạn", "bạn Bông" giữ nguyên.
  - **Lưu cùng bé:** bé mới thì hỏi lại. Đổi cách gọi thì bỏ các câu nghĩ sẵn theo cách cũ. Trang nhật ký đã viết giữ nguyên.
  - Chữ của game nói với người chơi (nút, mẹo, báo) vẫn gọi "bạn".
- **G107 — Bé sống riêng lúc bạn không mở game** (02/01/2027, `AwayLife.cs`, `AwayStory.cs`, `Pet/Away/AwayLife.cs`, `PetService.TickAway`, test `AwayLifeTests`; Dat: "Lúc giao cho bé tưới nước mà tôi home app thì bé làm xong ngay lập tức. Sửa lại time lúc tôi k vào app. Bé tự hoạt động riêng trong lúc người chơi k vào app (làm việc đã được giao trước đó, tự chơi, tự ngủ...)")
  - **Trước đó:** ẩn app là mọi việc vườn đã nhờ được đánh dấu xong ngay; khoảng vắng chỉ là "ngủ" trên con số, mở lại thấy cảnh đứng hình.
  - **Cách làm:** mở lại game thì khoảng vắng được chạy lại theo đúng giờ thật, từng việc một. Cùng 1 bé, cùng lúc rời đi thì luôn ra cùng 1 nếp, nên thông báo hẹn trước khớp với lúc mở game.
  - **Thứ tự việc:**

    | Lúc nào | Bé làm gì |
    |---|---|
    | có việc vườn đã nhờ, bé thức và khỏe | làm lần lượt, mỗi việc lâu như trên màn hình (1 lượt tưới chừng 12 tới 30 giây, bé nhỏ đi chậm hơn); đang làm dở thì làm nốt phần còn lại |
    | đang ngủ / ốm | việc chờ bé dậy / khỏi |
    | buồn vệ sinh, khát, đói | ra góc cát; ra hồ uống; ngồi chờ ở khay ăn (không tự ăn) |
    | buồn ngủ | ngủ; vơi buồn ngủ thì dậy. Bao giờ ngủ, ngủ bao lâu là do từng bé (bên dưới) |
    | còn lại | chơi trò của loài theo tính nết, giờ, trời mưa, nếp quen; hoặc nằm nghỉ |
    | gần giờ bạn hay ghé | có lúc ngồi ngóng bạn |

  - **Không có giờ giấc đặt sẵn** (Dat 02/01: "phần tự sống lúc offline thì tùy bé đi, ko cần cứng nhắc đâu"). Bé so độ buồn ngủ của chính mình (`AwayLife.Sleepiness`) mỗi khi hết 1 việc hoặc trở mình:
    - mệt dồn lên lúc thức (chạy nhảy mau mệt hơn nằm chơi), vơi đi lúc ngủ; bé lười, mê ngủ dồn nhanh vơi chậm, bé ham chơi, tò mò, hiếu động thì ngược lại; năng lượng cạn thì buồn ngủ hơn;
    - đồng hồ riêng theo nét bẩm sinh: bé dậy sớm ngủ say quanh nửa đêm, bé cú đêm thức khuya, ngủ tới giữa buổi sáng;
    - nếp quen: quen ngủ giờ này thì dễ ngủ, quen làm việc khác giờ này thì tỉnh;
    - giờ bạn hay ghé: bé bám bạn cố thức đợi;
    - mỗi đợt thức, mỗi giấc 1 hứng khác nhau.

    Tỉ lệ đang ngủ, đo bằng test với 12 bé mỗi kiểu (chưa có nếp quen nào):

    | Kiểu bé | 0–3h | 6–9h | 12–15h | 18–21h | 21–24h |
    |---|---|---|---|---|---|
    | lười, dậy sớm | 93% | 65% | 83% | 93% | 100% |
    | trung bình | 100% | 58% | 58% | 67% | 75% |
    | ham chơi, cú đêm | 47% | 99% | 28% | 29% | 36% |
  - **Không được thêm gì:** không Coin, giờ lớn, tình thân, điểm chăm, điểm hệ, nếp quen, độ vui. Đói, bẩn, buồn, mốc ốm / mất giữ như trước. Bé không tự ý tưới rau, bắt sâu thay bạn lúc vắng. Việc bạn nhờ thì tính nhiệm vụ như khi bé làm trước mặt bạn. Góc cát không bẩn tới mức bé chê, mỗi lần vắng nhiều nhất 1 bãi trên cỏ.
  - **Mở lại thấy gì:** vắng dưới 1 phút: cảnh y như lúc rời đi. Từ 1 phút: bé ở đúng chỗ của việc đang làm. Đang chợp mắt mà còn sức thì vài giây sau tự dậy, không tính là bị đánh thức; đang giữa "đêm" của riêng bé thì ngủ tiếp, trừ khi đó đúng là giờ bạn hay ghé. Vắng từ 8 giờ: ra đón bạn như cũ.
  - **Không tóm tắt lúc mở game** (Dat 02/01: "cũng k cần tóm tắt"): không dòng "Bạn vắng...", mây suy nghĩ và lời đón của AI không kể lại. Trang nhật ký vẫn ghi 1 ý, và bạn hỏi "lúc vắng con làm gì" trong 3 giờ đầu thì bé (AI) trả lời đúng theo sổ.
  - **Đi săn, đi dạo, đấu, leo tháp:** bé đi cùng bạn nên việc vườn chờ, về vườn làm tiếp.
  - **Chỉnh lùi giờ máy:** không có gì xảy ra. Mở ra tắt vào liên tục: việc đang chờ không nhanh hơn.
  - **Mọi con số** ở `AwayConfig`.
- **G108 — Công viên: chỗ chung, gặp người chơi khác đang online** (02/01/2027, `ParkPlan`, `ParkHall`, `ParkSession`, `ParkMap` / `ParkSpots` / `ParkBody`, `ParkStage`, `ParkHud`, `SceneFlowPark`, ảnh `Docs/art/74_cong_vien.jpg`; người dùng: "công viên. Đây là nơi chung, người chơi có thể dắt bé đến đây chơi, SẼ GẶP NGƯỜI CHƠI KHÁC cũng đang online dắt bé tới đây. Tất nhiên bé cũng có vài chỗ có thể tương tác ở công viên này.")
  - **Lối vào:** biển gỗ ▸ Ra ngoài ▸ Công viên. Bé ngủ, ốm hoặc kiệt sức thì chưa đi được.
  - **Gặp nhau:** mỗi công viên tối đa 8 bé, đông hơn thì mở thêm công viên. Ưu tiên xếp vào chỗ có bạn mình, rồi tới chỗ đông nhất. Trên đầu mỗi bé có tên bé và tên chủ, bạn bè có tim.
  - **Đi lại:** chạm bãi cỏ là bé đi tới đó, kéo để xoay, chụm 2 ngón để phóng. Máy khác thấy bé đi cùng lúc.
  - **8 chỗ chơi:** đài phun nước, hố cát, bạt nhún, cầu trượt, ao vịt, trụ cào móng, thảm nắng, máy bong bóng. Mỗi chỗ 2–4 bé chơi cùng lúc. Chạm thẳng vào chỗ đó, hoặc nút Chỗ chơi.
  - **Chơi với bé khác:** chạm bé đó, chọn 1 trong 6 trò như lúc qua nhà bạn (G103). Chủ bên kia phải đồng ý trong 12 giây; chơi với nhau rồi thì lần sau khỏi hỏi. Từ chối 2 lần thì thôi hẳn. Cả 2 máy thấy cùng một diễn biến.
  - **Kết bạn:** nút ngay trên thẻ của bé kia, gửi lời mời như nhập mã.
  - **Không có chữ tự gõ:** chỉ 8 câu có sẵn, vì ở đây toàn người lạ.
  - **Thưởng:** mỗi lượt chơi vui +5, mỗi chỗ khác nhau +3, cả ngày tối đa 24. Mất 2 / 1 năng lượng, tối đa 14 mỗi buổi. Không có Coin, không có giờ lớn.
  - **Vắng người:** hàng xóm của game dắt bé ra cho đủ 4 tới 6 bé (G114), thẻ của bé ghi rõ "hàng xóm", nhường chỗ khi có người thật. Đang chơi với nhau mà bạn rủ thì bỏ ra chơi với bạn.
  - **Chạy chung với G105, G107:** vui và năng lượng không thuộc phần máy chủ kiểm nên không bị kéo về. Ẩn app lúc ở công viên thì việc vườn chờ bé về. Giai đoạn và dáng bé người khác thấy là do máy họ khai, chỉ để nhìn, không có lợi gì.
  - **Chưa có máy chủ hoặc mất mạng:** chỉ gặp bé hàng xóm, màn hình ghi "Chơi một mình".
- **G109 — Não quyết cả dáng điệu, không chỉ việc bé làm** (02/01/2027, `Manner.cs`, `Ritual.cs`, `RitualService`, `PetController.Manner.cs`, test `MannerTests`, ảnh `Docs/art/75_hai_be_dang_dieu.jpg`; Dat: "Brain hiện đang ảnh hưởng những phần nào? Tôi cần ảnh hưởng nhiều lên bé hơn để tăng tính cá nhân hóa theo từng bé")
  - **Trước đó** não chọn bé làm GÌ (đi đâu, ngủ đâu, mưa nắng, tắm, ăn, xin gì, nói gì, nhịp đi dạo, tự đánh, hệ lúc Adult). Còn đi kiểu gì, chạm vào thì sao, lúc rảnh làm dáng gì thì mọi bé như nhau.
  - **Dáng điệu** (`MannerRules.Of`, tính lại mỗi 2 giây từ tính nết + nét bẩm sinh + bé có quý bạn không, không lưu gì thêm):

    | Phần | Khác nhau tới đâu |
    |---|---|
    | Tốc độ tự đi | 0,76 → 1,26 lần; đuôi dựng bước nảy, hoặc đi thấp người rón rén |
    | Đứng rảnh | quay ra nhìn bạn 5% → 70% thời gian; nghỉ giữa 2 việc 0,65 → 1,7 lần; đi loanh quanh gần hay xa, chạy hay đi |
    | Dáng lúc rảnh (mèo) | liếm lông, vươn vai, vẫy đuôi, lăn ngửa, ngửi, ngó quanh, ngồi: bé nào hay làm dáng nào |
    | Chạm vào bé | nhảy mừng · dụi đầu · lăn ngửa · lùi ra rồi ngoái nhìn · khều tay · quay lưng liếm lông · ngửi tay |
    | Thôi vuốt | nhảy vui · đòi vuốt tiếp · liếm lại lông · bỏ đi · ngáp lim dim |
    | Tiếng kêu | nhiều hay ít (cả câu nói lúc rảnh), giọng lệch tối đa ±3% |

    Mỗi bé có 1 kiểu trội, thỉnh thoảng đổi kiểu khác. Càng lớn nét riêng càng rõ. Buồn, mệt, ốm thì dáng nhu cầu thắng để bạn vẫn đọc được. Chạm 3 lần liền vẫn là cù. Bạn gọi, dắt, cho chơi thì bé theo bạn như cũ.
  - **Tuổi nhỏ dễ thành nết:** mỗi lần chăm / mắng / chơi đổi tính nết gấp 2,6 (Baby), 2,4 (Child), 2 (Teen), 1,3 (Adult), 1 (Ultimate) lần mức cũ, trần mỗi ngày nhân theo (`BrainRules.PliantOf`). Test: cùng 1 bé lúc nở, 7 ngày nuôi 2 kiểu ra 2 bé khác hẳn.
  - **Nết riêng, AI chọn:** mỗi giai đoạn bé có thêm tối đa 1 nết ("ăn xong là xoay một vòng"), giữ suốt đời bé. Luật đưa 3 nết hợp những lúc bé hay trải qua + tính nết, model AI chọn 1 và nói vì sao (mây suy nghĩ), bé làm thử ngay, từ đó tới lúc là làm (cách nhau ít nhất 8 phút). 8 lúc × 12 cử chỉ: 400 bé giả lập có 380 bộ 3 nết khác nhau.
    - Cần sống đủ 6 lúc đáng nhớ từ nết trước, mỗi ngày nhiều nhất 1 nết. Bé lớn sẵn (file cũ) có thêm dần mỗi ngày 1 nết cho tới đủ.
    - AI bị ngắt / viết hỏng: không chọn bừa, 2 phút sau hỏi lại. Máy chưa có AI: chờ sống đủ 12 lúc rồi luật tự chọn, không có câu nói.
    - Không có màn liệt kê nết (giữ quyết định "không có màn đã học"): bạn tự nhận ra, hoặc hỏi lúc trò chuyện vì hồ sơ gửi AI có 2 nết mới nhất.
  - **Không cộng** sức đánh, Coin, giờ lớn. Tính nết đổi nhanh hơn lúc nhỏ nên phần "ý muốn" trong thang hệ (25%) và cách bé tự đánh cũng nghiêng theo nhanh hơn. Bộ kiểm của máy chủ (G105) không đổi.
- **G110 — Đi dạo để ngắm cảnh, mỗi chuyến 1 khác** (02/01/2027, `WalkScenic`, `WalkWonders` (luật), `WalkWonderGen` (hình), `WalkWonderView`, `WalkPeekView`, `WalkStage.Extras`, `WalkHud`, test `WalkExtrasTests`, ảnh `Docs/art/76_di_dao_moi_chuyen.jpg`; Dat: "làm lại góc camera nữa, điều chỉnh các nút xuống góc dưới nhiều hơn để người dùng ngắm cảnh... nhiều tương tác hơn... tránh đi 1 lần là chán"):
  - **Góc máy:** lùi xa, hạ thấp, bé ở 1/3 dưới màn, 2/3 trên là cây, đồi, trời. Để góc mặc định thì máy tự nghiêng chậm về phía có cảnh đẹp; kéo tay hay chọn góc khác thì máy nghe theo bạn. 6 góc sẵn đều chỉnh lại. Góc nhớ từ bản cũ bỏ 1 lần cho ai cũng thấy góc mới.
  - **Nút:** 5 nút tròn nhỏ sát đáy: trái là Về nhà, Giục bé, Ném que; phải là Góc máy, Chụp ảnh. Không chạm 6 giây thì cả hàng mờ đi, chạm bất kỳ đâu là rõ lại. Tên cảnh chỉ hiện vài giây lúc tới vùng mới.
  - **Điều lạ trên trời** (10 loại, mỗi chuyến tối đa 2, tránh loại vừa gặp): khinh khí cầu, diều, bong bóng, đèn trời, hạt bồ công anh, máy bay giấy, mưa sao băng, ô bay lúc mưa, sứa ánh sáng (từ 1 tem), cá voi mây (từ 3 tem). Chọn theo giờ và trời. Chạm vào thì mỗi loại đáp 1 kiểu.
  - **Bạn tí hon** (12 bạn): nấp sau gốc cây, tảng đá, mỗi chuyến chỗ khác, thò ra thụt vào. Chạm trúng thì nhảy ra rồi nối đuôi theo bé tới hết chuyến (nhiều nhất 5). Chọn theo vùng, giờ, trời; 2 bạn hiếm cần 2 và 4 tem. Máy tự nghiêng về phía bạn đang nấp.
  - **Ném que:** que bay ra chỗ trống phía trước, bé phóng ra nhặt, ngậm về. Có lúc làm đàn chim giật mình bay lên.
  - **3 điều muốn ngắm:** mỗi chuyến 3 việc nhẹ nhàng trong 9 loại, 2 chuyến liền không trùng (trừ việc đầu). Đủ 3 thì được 1 con tem. Không đủ thì thôi, không mất gì, không đếm giờ, không Coin.
  - **Sổ tay ▸ Đi dạo:** số tem, bạn tí hon (chưa gặp thì có gợi ý), điều lạ đã thấy.
  - **Lưu:** thêm vào `WalkData`, file cũ vẫn đọc được.
  - **Chỗ chưa có:** đi dạo dùng nhịp riêng đã có (G51), loài khác mèo giữ bộ dáng lúc rảnh của loài. Công viên và thăm nhà: xem G111.
- **G111 — Bé mang nét riêng ra công viên và nhà bạn** (02/01/2027, `PetWays.cs`, `PlayDate`, `PlayActor`, `ParkStage`, `VisitView`, test `PetWaysTests`, ảnh `Docs/art/77_gap_nhau_khac_tinh.jpg`; Dat chọn "Làm tiếp" khi được hỏi có làm nét riêng ở công viên và nhà bạn bè không)
  - **Người chơi khác cũng thấy đúng nét của bé:** thẻ bé gửi lên máy chủ có thêm 1 mã ngắn (tối đa 20 ký tự): 9 mức tính nết + các nết riêng (lúc nào, cử chỉ gì). Không có lời bé nói, ký ức, câu chuyện hay giờ giấc của chủ. Máy chủ chỉ cho qua mã đúng khuôn. Vé tìm trận 1vs1 không kèm mã này.
  - **Dáng:** đi nhanh chậm, bước nảy hay thấp người, dáng lúc rảnh, lâu hay mau ngồi, kêu to nhỏ, giọng. Lúc chạy chỉ chênh một nửa để chơi đuổi vẫn bắt được nhau.
  - **Chạm bé** ở công viên / nhà bạn: đáp theo nết của bé đó, cùng bộ 7 kiểu với vườn (G109).
  - **Ở công viên, có bé lại gần** (2,1 m, mỗi cặp 30 giây một lần): mỗi bé đáp một kiểu. Bé quấn chủ thỉnh thoảng ngoái nhìn bạn.
  - **2 bé chơi với nhau** (`PlayDate`, dùng cho cả 2 nơi):

    | Lúc | Theo tính nết |
    |---|---|
    | Mới gặp | bé dạn đi tới tới 85% quãng đường và hít mũi trước; bé nhát đi thấp người, lùi lại |
    | Tự chọn trò (nhà bạn) | hiếu động: rượt đuổi, đánh đùa; kỹ tính: liếm lông; lười: nằm cạnh; hay kêu: hát đối. Đo 10 buổi: cặp hiếu động rượt + đánh 90 lần, cặp điềm đạm 37 |
    | Rượt đuổi, đánh đùa | ai đuổi trước, chạy được bao lâu, ra đòn liên tiếp hay né nhiều |
    | Thắng | nết riêng "vừa thắng trận", không có thì: kiêu ngồi quay đi, hiếu động xoay vòng, tình cảm liếm an ủi |
    | Thua | nhát lùi ra nhìn chừng, kiêu / hiếu thắng quay lưng dỗi, hiếu động đòi chơi nữa |
    | Liếm lông | bé kỹ tính liếm lâu, bé khác liếm qua loa; bé kiêu rũ lông: vậy đủ rồi |
    | Nhảy nhót | bé khoe nết riêng của mình, bé kia bắt chước đúng cử chỉ đó |

  - **Nết riêng** làm đúng lúc: mới tới / chào xong, chơi xong, thắng, được liếm xong, ngủ dậy.
  - **2 máy thấy như nhau:** số được làm tròn trước khi gửi và máy mình cũng dùng bản làm tròn; ở công viên trò chơi chạy theo thẻ máy chủ gửi.
  - **Bé hàng xóm** của game: nét cố định theo mã DNA, máy tự tính nên không cần máy chủ mới. Tự rủ trò mình thích, bé lười đứng nghỉ lâu.
  - **Bản cũ:** máy chủ cũ bỏ qua mã, game cũ không gửi mã: bé đó đi dáng chung như trước, không lỗi. Bản mạng giữ 10.
  - Không đổi điểm thân, vui, năng lượng, Coin, sức đánh.
- **G112 — Mùa do máy chủ định, nắng mưa tuyết, ngày đêm đổi cả vườn và đường dạo; mùa xuân trước** (02/01/2027, `SeasonData`, `SeasonBoard` (máy chủ), `WeatherService`, `Atmosphere`, `SpringGen`, `SeasonView`, `WalkWonders`, test `SeasonTests`, `WalkExtrasTests`, ảnh `Docs/art/86_mua_xuan.jpg`; Dat: "Làm phần đi dạo có thay đổi tùy theo ngày nữa, ban ngày ban đêm khác nhau, nắng mưa tuyết khác nhau. Mùa trong game do server quy định, ảnh hưởng cả vườn và đi dạo. Làm phần mùa xuân trước"):
  - **Mùa:** máy chủ giữ lịch mùa (đổi ngay hoặc hẹn ngày bằng lệnh `season`), game tải về và nhớ, mất mạng vẫn đổi đúng ngày. Chưa nối được máy chủ lần nào, hoặc máy chủ chưa đặt lịch: mùa xuân. Hạ, thu, đông hiện chỉ đổi tỉ lệ nắng mưa tuyết, **chưa có cảnh riêng**.
  - **Mùa xuân (vườn + đường dạo):** cỏ non lấm tấm hoa, cây lá tròn trổ hoa, phong ra lá non; khóm uất kim hương, thủy tiên, dạ lan hương ven lối; cánh hoa bay ngang; chim én lượn ban ngày lúc không mưa tuyết; bướm đông gấp rưỡi. Màn đấu và leo tháp không theo mùa.
  - **Tuyết:** kiểu trời thứ 5. Xuân 8%, đông 34% số ngày. Hạt tuyết bay, mặt đất trắng dần, cây cỏ đọng tuyết, bé in dấu chân. Tuyết ngừng thì tan dần. Không tính là mưa (không tưới vườn, không cần lá che).
  - **Đi dạo theo lúc:**

    | Lúc | Điều lạ trên trời | Bạn tí hon | Chạm / việc muốn làm |
    |---|---|---|---|
    | Ngày xuân | Lốc hoa đào, Cờ cá chép | Nụ Đào | chạm lốc cho hoa tung |
    | Đêm xuân | Hoa đêm phát sáng | Hoa Quỳnh | chạm cỏ: đom đóm bay lên; nối 3 ngôi sao (đêm quang) |
    | Mưa | Giọt mưa biết hát | Ếch Lá (cả lúc vừa tạnh) | chạm đất cho nước bắn |
    | Có tuyết | Bông tuyết khổng lồ | Tuyết Tròn | tung bột tuyết, rũ tuyết khỏi cây, ném cầu tuyết thay que |

  - Thứ chỉ có đúng mùa thì dễ gặp hơn. Trời tuyết không có diều, bong bóng, máy bay giấy, khinh khí cầu (lúc đang rơi). Câu tả trời lúc ra cổng ghép theo giờ, mùa, thời tiết.
  - Tổng cộng nay có 15 điều lạ, 16 bạn tí hon, 12 kiểu việc muốn làm. Luật đi dạo giữ nguyên: không thua, không giờ, không Coin.
- **G113 — Cờ ca-rô vẽ trên đất vườn** (02/01/2027, `BoardMind.cs`, `PlayDate.Board.cs`, `BoardBed.cs`, `BoardView`, test `BoardPlayTests`, ảnh `Docs/art/81_co_ca_ro.jpg`; Dat: "Làm thêm trò tic tac toe khi bé qua vườn nhau, vẽ ô trên đất của vườn. Bé chơi bằng brain ai của mình, tùy bé thông minh hay ko"; số G112 để cho phần mùa và thời tiết)
  - **Ở đâu:** nút thứ 7 **Cờ ca-rô** lúc thăm vườn nhà bạn; 2 bé tò mò cũng tự rủ nhau chơi. Công viên chưa có.
  - **Diễn biến:** 2 bé cào cỏ ra một khoảng đất trên bãi cỏ trước sân đá, mỗi bé kẻ 2 đường, rồi thay nhau đi tới ô mình chọn vạch X (bé nhà mình) / O (bé bạn), quay về chỗ cho bạn kia nghĩ. Đủ 3 nét thì bé thắng chạy gạch ngang cả hàng. Bé hiếu thắng / hiếu động mà thua thì đòi gỡ, tối đa 3 ván. Một ván khoảng 30 tới 40 giây. Chơi xong cỏ mọc trùm lại; đổi trò giữa chừng thì cỏ mọc nhanh.
  - **Nét vẽ là đất thật:** cỏ tróc từng mảng, nét là rãnh móng lõm có gờ đất 2 bên, chân kéo tới đâu nét hiện tới đó, đất vụn văng theo nhát cào. Ăn nắng, mưa, bóng như mặt vườn.
  - **Khôn hay khờ lấy từ bộ não của chính bé** (0..100):

    | Phần | Lấy từ đâu |
    |---|---|
    | 34% bẩm sinh | gene ẩn, cả đời không đổi |
    | 32% được dạy | số lần chơi cùng, đi dạo, làm trò, chiều ý bé, tập, trò chuyện |
    | 22% tò mò | tính nết |
    | 12% biết tập trung | bớt lười, bớt nhấp nhổm |
    | nhân theo tuổi | Baby 50%, Child 68%, Teen 84%, Adult 95%, Ultimate 100% |

  - **5 điều bé biết hay chưa:** nhìn ra nước thắng, chặn bạn, chọn ô tốt, giăng bẫy 2 hướng, tính trước để né bẫy. Mỗi nước bé có thể nhìn ra hoặc sót, tùy mức khôn. Khờ, mệt thì lơ đãng nghĩ tới quả bóng, giấc ngủ rồi vạch đại.
  - **Cùng mức khôn vẫn chơi khác nhau:** hiếu thắng lo ăn nên hay quên chặn; nhát lo thủ nên hay bỏ lỡ nước thắng; kỹ tính nghĩ lâu, ít sót; lười vạch ô gần nhất; mỗi bé có 1 ô thích riêng.
  - **Đo 4.000 ván:** khôn 85 gặp khờ 10 thắng 84%, hòa 12%, thua 4%. 2 bé cùng rất khôn hòa 82% trở lên. Cùng mức 50, bé hiếu thắng quên chặn nhiều gấp 1,7 lần bé nhát.
  - **Học từ ván thua:** quên chặn mà thua thì lần sau dễ nhớ chặn hơn, bị bẫy thì biết né và bắt chước chiêu đó. Có trần mỗi ngày và trần theo mức khôn, nên chơi liền chục ván không thành cao thủ.
  - **Bộ não AI trên máy:** khi bé thấy 2, 3 ô hay như nhau thì AI chọn 1 ô và nói vì sao, bé vạch đúng ô đó. Hết ván AI nói 1 câu. Tối đa 14 nước mỗi ngày, chờ tối đa 7 giây, không kịp thì bé tự quyết. AI không được chọn ô mà bé không nghĩ ra, nên khôn khờ vẫn do bé. Chưa có AI thì mây chỉ có hình, không có câu viết sẵn trong miệng bé.
  - **Thấy bé đang nghĩ:** mây có bàn cờ nhỏ, ô sáng chạy theo mắt bé, dấu mờ hiện thử rồi rõ lên khi quyết. Lơ đãng thì mây là chuyện đang mơ. 3 chấm và dấu lấp lánh chỉ hiện khi AI chạy thật.
  - **Bé của bạn** chơi theo mức khôn của chính bé đó: thẻ bé gửi kèm mã 8 ký tự (mức khôn, 5 điều đã biết, ô thích; không có lời nói hay ký ức). **Cần máy chủ bản mới.** Máy chủ cũ: đoán theo tính nết và tuổi. Hàng xóm của game: cố định theo mã DNA, có bé khờ có bé sáng dạ.
  - **Thưởng:** chỉ tính điểm thân như mọi trò khác (2 điểm, 20 điểm mỗi ngày). Không Coin, không cộng giờ lớn.

- **G114 · Xóm người chơi ảo: nhiều người hơn, sống như người chơi** (Dat 02/01/2027: "Làm thêm nhiều người chơi ảo như người thật để game có nhiều người chơi"; ảnh `Docs/art/79_hang_xom.jpg`, `80_hang_xom_trong_game.jpg`)
  - **1.200 người cùng lúc** (`Town`), trước là 600 cái tên không có đời sống. Mọi thứ tính ra từ số hiệu + giờ thật, không lưu gì, nên bạn bè, công viên, 1vs1 và máy chủ đều thấy đúng cùng 1 người đang làm đúng việc đó.

    | Mỗi người có | Chi tiết |
    |---|---|
    | Bé riêng | DNA, tên, phụ kiện, hệ, nét riêng (G111). Bé lớn theo ngày thật: khoảng Baby 4%, Child 9%, Teen 17%, Adult 30%, Ultimate 40% |
    | Giờ giấc | 5 nếp: dậy sớm, văn phòng, đi học, cú đêm, bận con nhỏ. Có ngày bận, giờ ngủ, cuối tuần chơi nhiều hơn. 21 giờ đông nhất (khoảng 10% cả xóm), 3 tới 5 giờ sáng gần như không ai |
    | Việc đang làm | ở vườn, công viên, đi dạo, săn quái, 1vs1, leo tháp; vài phút đổi 1 việc. Bé chưa Teen thì không đấu, không leo tháp |
    | Sức đấu | Elo, lực chiến theo tuổi bé, độ chăm, tay nghề; lên xuống từng ngày |
    | Giọng nhắn tin | ấm áp, sôi nổi, nhắn cụt, hay đùa, dịu dàng |

  - Người cũ nghỉ chơi, người mới vào: 40% ở 1 tới 4 tuần, còn lại 1 tới 5 tháng. Nhờ vậy lúc nào cũng có bé còn nhỏ.
  - **Gặp họ ở đâu**

    | Chỗ | Chưa có máy chủ | Có máy chủ |
    |---|---|---|
    | Bạn bè | tối đa 20 hàng xóm; ngày đầu 3 nhà sang làm quen, sau đó 1 hoặc 2 nhà mỗi ngày | bạn thật đứng trước, hàng xóm ở nhóm riêng, tối đa 10 và bớt dần theo số bạn thật |
    | Quanh đây | mục mới: 3 người đang chơi lúc này, chạm để kết bạn. 5 phút đổi lượt | như bên |
    | Nhắn tin | đang chơi thì trả lời sau vài giây, vắng thì vài phút, đang ngủ thì sáng dậy | như bên |
    | Khiêu chiến | đang chơi thì nhận lời hoặc bận; vắng thì hỏi có đấu với bé do máy điều khiển không | như bên |
    | Công viên | 4 bé lúc khuya tới 6 bé lúc đông, kể cả bé bạn; vào là có người sẵn, hết giờ chơi thì chào rồi về, người khác tới | như bên, người thật vào thì họ nhường chỗ |
    | 1vs1 | ưu tiên người cùng giai đoạn, gần Elo, đang chơi; dùng đúng Elo và lực chiến của họ nếu vừa tầm | như bên |

  - **Nhắn tin:** bắt ý câu bạn gõ (có dấu hay không dấu) rồi trả lời theo việc họ đang làm, tuổi bé, giờ trong ngày, không lặp câu vừa nói. Họ tự nhắn trước tối đa 4 lần / ngày cho cả xóm, cách nhau ít nhất 9 phút: bé lên giai đoạn, rủ ra công viên, kể chuyện, lâu không gặp. Rủ đấu tối đa 1 lần / ngày. Câu do mình soạn sẵn, **không dùng model AI**: model nhỏ dễ nói mình là người thật, và sức máy để dành cho não của bé. Đây là lời chủ nhà, không phải lời bé, nên không phạm luật "bé chỉ nói bằng AI".
  - **Ở công viên** họ xử sự như người chơi: chào lại khi được chào, ra chỗ bạn rủ, nhận lời hay bận tùy người, chơi xong thì cười, không rủ dồn.
  - **Thật thà với người chơi** (game có bán Ngọc và VIP):
    - hồ sơ, khung nhắn tin, thẻ ở công viên, màn tìm thấy đối thủ đều ghi nhỏ "hàng xóm"; hỏi có phải người thật không thì họ nói không;
    - không câu nào nhắc nạp, mua, VIP; không xin và không cho số điện thoại, địa chỉ; không tán tỉnh;
    - số người thật ở công viên đếm riêng, không cộng hàng xóm;
    - ai nhắn chuyện tự làm đau mình thì họ chỉ tới người giúp được (115, 111).
  - **Không mở đường cày:** không Coin, giờ lớn, Elo. Điểm thân với cả xóm cộng lại tối đa 60 / ngày (mỗi nhà 20).
  - **Bản cũ:** hàng xóm đã kết bạn giữ nguyên tên và bé. Máy chủ cũ với game mới: công viên vẫn chỉ 3 bé không tên chủ, 1vs1 không có chữ "hàng xóm". Bản mạng giữ 10.

- **G115 — 21 kịch bản xem pháo hoa, thả đèn; chạm là đổi góc nhìn** (02/01/2027, `Garden/{ShowScripts,ShowRunner,ShowPlaces,ShowDirector}.cs`, `Garden/View/GardenHabits.Show.cs`, `GardenCamera.PlayShot(held)`, `GardenInputRouter.ShowTouch`, test `ShowScriptsTests` + `GardenTapTests/ShowTapTests`; Dat: "Mấy phần bé sợ này nọ rồi, giờ chỉ còn 1 kịch bản chung. Làm nhiều kịch bản khác nhau và tap ko dismiss mà chỉ thay đổi góc nhìn. Auto chạy cảnh theo kịch bản từng món"). Ảnh `Docs/art/83_kich_ban_phao_hoa.jpg`.
  - **Vì sao chỉ còn 1 kịch bản:** từ G83 máy quay đứng yên nhìn lên trời nên bé sợ chạy đi là ra khỏi hình; bé lại quen tiếng nổ quá nhanh, xem vài lần là bé nào cũng chỉ ngồi ngắm; chạm đất hay kéo màn hình thì cảnh tắt.
  - **Mỗi món một bộ riêng:**

    | Món | Kịch bản |
    |---|---|
    | Pháo nhỏ (7) | **thích:** Đuổi tàn lửa, Ngồi ngắm, Giật mình rồi mê · **hơi sợ:** Núp sau vòm hoa, Bạo dần · **sợ:** Chui bụi · **rất sợ:** Nép vào bạn |
    | Pháo lớn (9) | **thích:** Nhảy múa dưới pháo, Ngắm từ thềm nhà, Chạy vòng quanh pháo · **hơi sợ:** Từ vòm hoa ra ghế gỗ, Núp sau gốc cây, Lấy hết can đảm · **sợ:** Trong bụi thò đầu · **rất sợ:** Chạy loạn rồi trốn chòi, Nấp sau quầy hàng |
    | Đèn trời (5) | **thích:** Tiễn đèn, Chạy theo đèn, Nằm ngửa ngắm sao, Sợ đèn rồi quen, Vẫy chào |

  - **Chọn kịch bản nào:** nỗi sợ hôm đó (`ShowRules`) chọn nhóm, tính cách hợp thì dễ gặp gấp 3, 9 kịch bản vừa xem nhường lượt nên không lặp lại ngay. Xem nhiều thì bớt sợ tối đa 0,1 (trước 0,35), tâm trạng mỗi hôm lệch ±0,25 (trước ±0,08): bé nhát vẫn có lúc sợ, bé gan vẫn có lúc giật mình.
  - **Tự chạy từ đầu tới cuối:** hộp pháo chờ bé vào chỗ rồi mới châm ngòi (tối đa 7 giây). Từng nhịp bám theo tiếng nổ thật. Cả cảnh dài khoảng 15 đến 23 giây, có đoạn kết rồi tự về góc quen, không có nút bỏ qua. Bé bị gọi đi giữa chừng thì cảnh vẫn chạy tới hết.
  - **Chạm = đổi góc:** Mặt bé → Sau lưng bé → Bầu trời → Từ trên cao → Tự động (kịch bản tự cắt góc). Góc trùng với hình đang xem, hoặc từ sau lưng bé không thấy trời, thì bỏ qua. Kéo = xoay nhìn quanh, thả 1,6 giây thì máy tự trả về. Trong lúc đó không lệnh nào tới bé.
  - **Máy quay tự né** cây, bụi, nhà, chòi, quầy, ghế, chân vòm hoa; bé chạy làm vật che mất thì cắt sang chỗ khác, không sớm hơn 1,3 giây một lần. Tim và dấu chân mèo luôn quay mặt về máy.
  - **Không câu thoại nào của bé viết sẵn:** dòng báo mở màn là lời của game.

- **G116 — Cổng vườn đóng mở, nhiều bạn qua cùng lúc, mỗi lúc 1 trận** (02/01/2027, `Core/Park/MeetPlace.cs` (`YardPlan`, `VisitRules`), `Online/{Park.Yard,LocalYard,LocalFriends.Gate,YardUrge}.cs`, `Garden/Park/{YardMap,YardCast}.cs`, `GardenGateView`, `Walk/View/{YardCrew,YardVisit,YardHost}.cs`, `SceneFlowYard`, máy chủ `GameStore.Gate.cs`; test `YardTests`, `SocialTests`, `GateServerTests`; Dat: "Làm thêm phần đóng cổng để ko ai qua vườn. Mở cổng thì bạn bè qua dc. Cho nhiều người qua cùng lúc dc. Nhưng các phần game như tic tac toe thì chỉ 1 trận cùng thời điểm thôi", "Nếu đóng cổng thì ai muốn qua chơi phải request vào hộp thư", "Mỗi lần request hiệu lực 15p, nếu dc approve mà vào sau thời gian đó thì invite mất hiệu lực"). Ảnh `Docs/art/85_cong_vuon.jpg`.
  - **Cổng:** 2 cánh gỗ ở góc phải phía trước. Chạm cổng, hoặc hàng "Cổng vườn đang mở / đóng" ở thẻ Bạn bè, để đổi. Người chơi mới và người chơi cũ đều bắt đầu với cổng mở, như trước nay.
  - **Cổng mở:** bạn bè qua lúc nào cũng được, tối đa 4 bé khách cùng bé chủ nhà.
  - **Cổng đóng:** ai muốn qua thì bấm **Xin qua chơi** ở thẻ của bạn. Lời xin nằm trên cùng trong hòm thư của chủ nhà, cờ hòm thư dựng lên, có đồng hồ đếm ngược và 2 nút ngang hàng **Mời qua chơi** / **Để hôm khác**.
  - **Hiệu lực 15 phút, tính từ lúc gửi.** Được mời ở phút thứ 10 thì còn 5 phút để vào. Hết giờ thì lời xin tự biến khỏi hòm thư, lời mời cũng mất. Đã vào rồi thì chơi tiếp bình thường. Giờ do máy chủ tính, chỉnh giờ điện thoại không kéo dài được. Đổi số phút hoặc mốc tính: chỉ sửa `VisitRules.Minutes`, `VisitRules.EndsMs`.
  - **Không dồn thư:** mỗi người chỉ có 1 lời xin ở mỗi nhà, chờ nhiều nhất 5 nhà; 1 nhà nhận nhiều nhất 20 lời xin đang chờ. Bị từ chối thì 5 phút sau mới xin lại được. Mở cổng ra thì mọi lời xin được gỡ, người đang chờ được báo qua luôn.
  - **Đóng cổng lúc đang có khách:** các bé chơi nốt trò đang dở (nhiều nhất 30 giây) rồi về.
  - **Mỗi lúc 1 trận:** cờ ca-rô, rượt đuổi, đánh nhau dùng chung bãi lớn trước nhà nên phải chờ lượt ("Bơ và Kem đang chơi dở, xong trận đó rồi tới lượt mình nhé"). Trò hiền (liếm lông, nằm cạnh, nhảy nhót, hát đối) ra 2 bãi nhỏ, chơi được cùng lúc với trận. Bé rảnh đứng trên bãi thì tự lùi ra mép ngồi xem. 2 bé do máy điều khiển đang đánh trận mà có người thật muốn chơi thì nhường sân.
  - **Chủ nhà đang ngắm vườn:** khách hiện ngay trong vườn, chơi với đúng bé thật. Chạm 1 bé khách để rủ chơi. Bé đang ngủ hoặc đang bận thì từ chối và nói lý do. **Chủ nhà vắng:** bé ở nhà là bản gửi lên lần cuối, tự tiếp khách (như G103).
  - **Mọi máy thấy cùng 1 cảnh:** cùng hạt ngẫu nhiên thì diễn ra y như nhau (như công viên, G108), nước cờ gửi qua máy chủ. Vào xem giữa ván cũng thấy đúng bàn cờ.
  - **Hàng xóm của game** cũng theo cổng: có nhà đóng cổng vài giờ, trả lời lời xin trong vài giây nếu đang chơi. Cổng mình mở: họ tự ghé, nhiều nhất 2 bé cùng lúc và 8 lượt mỗi ngày, mỗi lượt 2,5 đến 5 phút, nhường chỗ khi bạn thật qua. Cổng đóng: cả ngày chỉ xin 2 lần.
  - **Không mở thêm đường cày:** tiếp khách không có Coin, giờ lớn, Elo. Bé vui lên chung trần mỗi ngày với công viên và tốn sức như thường. Điểm thân giữ trần mỗi ngày của G103.
- **G117 — Báo về điện thoại khi có bạn xin qua chơi** (02/01/2027, `Online/{Push,VisitPush}.cs`, `App/MobilePushTokens.cs`, `Editor/PushGradle.cs`, `Editor/Android~/PawPush.java`, máy chủ `Push.cs`, `GameStore.Push.cs`, `GoogleAccount.cs`; test `VisitPushTests`, `PushTests`; Dat: "Làm thông báo", trả lời câu hỏi làm thêm thông báo trên điện thoại vì không mở game thì lời xin dễ hết hạn)
  - **Khi nào báo:** cổng đóng, bạn thật gửi lời xin, chủ vườn không ở trong game. Máy chủ đợi 10 giây rồi mới gửi, để người đang chơi không bị báo thừa và người xin đổi ý thì thôi. Hàng xóm của game không bao giờ báo về máy.
  - **Chữ:** tiêu đề luôn là "Có bạn xin qua chơi". Nội dung: "“Na” và 1 bạn nữa xin dắt bé qua vườn. Trả lời trước 14:35 nhé." Giờ theo máy của chủ vườn. Chạm vào thì mở game, cờ hòm thư đang dựng sẵn.
  - **Không báo muộn:** thông báo mang đúng hạn 15 phút của lời xin. Máy tắt nguồn hay mất mạng quá giờ thì Google, Apple bỏ luôn. Lời xin còn dưới 1 phút cũng không gửi. Mở game là mọi thông báo đang hiện tự xóa.
  - **Không làm phiền:** cùng 1 bạn nhiều nhất 1 lần mỗi giờ dù xin bao nhiêu lần; cả vườn 4 lần mỗi giờ, 10 lần mỗi ngày; lời xin sau thay thông báo trước; đêm 22:00 tới 08:00 im (như G14). Lời xin vẫn vào hòm thư như thường.
  - **Quyền và công tắc:** dùng chung lần xin quyền của G14, không hỏi thêm. Cài đặt có hàng riêng **Bạn xin qua chơi**, ban đầu theo công tắc **Nhắc chăm bé**; tắt cái này không ảnh hưởng cái kia. Máy chủ chưa gửi được tới máy này thì hàng đó ẩn đi.
  - **Tên do người khác đặt** được lọc còn chữ, số, hình cảm xúc, luôn nằm trong ngoặc kép, để không giả làm lời của game hay chèn địa chỉ web.
  - **Cần cài thêm:** khóa của Apple (iPhone) và Firebase (Android), xem `Server/README.md` mục 12. Android dùng thư viện `firebase-messaging` của Google (Dat 2/1: "Thêm thư viện").
  - **Android tự dựng thông báo** (máy chủ chỉ gửi dữ liệu): hết hạn lời xin thì thông báo tự biến mất, tới trễ thì không hiện, đang mở game thì im. Kênh riêng tên "Bạn bè", tắt được trong Cài đặt của máy mà không tắt phần nhắc chăm bé. iPhone do Apple hiện nên thông báo đã hiện thì nằm đó tới khi mở game, trong chữ có ghi giờ hết hạn. Máy không có Google Play thì không có loại thông báo này.

## 3. Bảng gene DNA (đã cài trong `PetDna`)

Cột "Trên model mèo" là thứ người chơi thấy từ 24/12/2026 (G67).

| Gene | Khoảng | Bit | Ghi chú | Trên model mèo |
|---|---|---|---|---|
| Gen | 1..15 | 4 | 1 = Gen 1, 2 = Gen 2 | — |
| EyeShape | 0..5 | 3 | Round, Almond, Cat, Sleepy, Puppy, Sharp | 6 dáng mắt: độ mở, độ xếch, đồng tử |
| EyeColor | 0..11 | 4 | bảng 12 màu | 12 màu mống mắt (Xiêm: 4 sắc lam, Mun: 4 sắc vàng) |
| FurHue / FurSat / FurVal | 0..63 / 0..7 / 0..7 | 6+3+3 | màu lông HSV | 12 màu mốc pha mượt thành vòng · nhạt → rực · than → sáng |
| BellyTone | 0..3 | 2 | vùng bụng / mõm sáng | 0 không có → 3 cằm, ngực, bụng, tất chân trắng |
| Pattern + PatternHue | 0..2 / 0..7 | 2+3 | Solid, Stripes, Spots | vằn mờ / vằn rõ / đốm · hoa văn ngả ấm → lạnh |
| Ear | 0..3 | 2 | Pointed, Round, Folded, Fin | nhọn dài · tròn · cụp · loe có túm lông |
| HornCount + Horn | 0..3 / 0..2 | 2+2 | Straight, Long, Curved | chưa hiện (sừng theo hệ) |
| Tail | 0..4 | 3 | Fox, Tuft, Puff, Fin, Curl | cáo · chùm ở chóp · xù · thon nhọn · đều |
| HeadSize / Chubby / LegLength | 0..15 | 4+4+4 | → blendshape head_big / body_chubby / legs_long | đầu ±11% · thân −8…+9% + má · chân ±14% |
| PawsDark / EarTipDark | 0..3 | 2+2 | chân / chóp tai sẫm | tất chân sẫm · chóp tai + chóp đuôi sẫm |
| Species / Variant | 0..31 / 0..7 | 5+3 | Phase 19: loài (12 loài) + biến thể (6 / loài) | 6 giống mèo (G67) |
| Mouth / Accent / Face | 0..3 / 0..7 / 0..3 | 2+3+2 | Phase 19: nanh / lưỡi / kiểu mỏ · màu nhấn · hoa văn mặt | màu mũi + độ dài mõm · màu vệt chiến binh khi chưa có hệ · mặt nạ / vệt trắng / má đốm |
| Wing / Size | 0..3 / 0..3 | 2+2 | Phase 19: sải cánh · cỡ người (mã DNA 4 nhóm, xem `Docs/SPECIES_SPEC.md`) | cánh chưa hiện · cỡ người |

## 4. Bộ thú Gen 1 — 5 dạng Adult

| Dạng | Dáng | Màu / điểm nhận diện |
|---|---|---|
| Lửa | cân đối, chân dài | đỏ cam, chân + lưng sẫm, sọc than hồng phát sáng, 2 sừng cong đen chóp sáng |
| Nước | thấp, thân dài (rái cá) | xanh biển, đốm phát sáng xanh, tai vây, đuôi vây, lông ngắn bóng |
| Ánh Sáng | cao thanh, chân mảnh | kem trắng xù, 1 sừng vàng phát sáng, chóp lông vàng |
| Thép | chắc nịch, chân to | xám bạc sọc như giáp, 2 sừng kim loại, tai tròn |
| Bóng Tối | thon dài | tím đen, sọc tím phát sáng, 3 sừng dài, mắt đỏ |

- **G118 — Bảng mùa: cây nào, model nào dùng cho mùa nào** (Dat 02/01/2027: "Đánh dấu rõ cây nào, vật model 3d nào dùng cho mùa nào"; `Garden/Scenery/SeasonAssets.cs`, bảng đọc: `Docs/SEASON_ASSETS.md`)
  - **Một nơi duy nhất:** mỗi cây, hoa, model ghi mùa có mặt, mùa chính và dáng từng mùa. Món không ghi là dùng quanh năm. Game đọc thẳng bảng này; dáng chưa làm thì bảng ghi rõ "chưa làm".
  - **16 vật phẩm 3D mới** (ảnh `Docs/art/87_mau_vat_pham_4_mua.jpg`, trong vườn `88_...`), mỗi mùa 4 món:

    | Xuân | Hè | Thu | Đông |
    |---|---|---|---|
    | chậu quất, tổ chim, xe chở hoa, chậu mai vàng | hướng dương, dưa hấu, ô che nắng, bể phao | đèn ông sao, chậu cúc, rơm và bí ngô, đống lá phong | cây thông đèn, mai đỏ, người tuyết, xe trượt |

  - **Bày ở đâu:** vườn 4 chỗ cố định; đường dạo 12 chỗ cạnh lối, bụi hoa chừa khoảng quang để thấy từ xa. Chỉ để ngắm, không Coin, không mua bán.
  - **Mới làm đủ cảnh cho mùa xuân.** Hè, thu, đông mới có 4 món riêng; cây lá các mùa đó chưa đổi màu.
  - **Thêm mùa sau này:** thêm tên mùa ở `SeasonData.cs`, rồi thêm 4 dòng trong bảng. Vườn, đường dạo, tài liệu tự theo.
- **G119 — Râu mèo thật, khớp đầu đúng chỗ, hết giật khi nhảy và trở mình** (02/01/2027; `Pet/Look/Whiskers.cs`, `Pet/Motion/{WhiskerSway,HeadRig,QuadMotion,QuadContact}.cs`, `Pet/View/WhiskerView.cs`, shader `ModelWhisker`, `Tools/Blender/{trim_whiskers,mend_mesh}.py`; Dat: "model mèo đang lỗi phần râu thì phải. Scan lại toàn bộ model mèo hiện có và phần cử động xương"; ảnh `Docs/art/89_rau_meo_truoc_sau.jpg`, `90_xuong_meo_truoc_sau.jpg`)
  - **Vì sao râu hỏng:** model gen đắp râu thành que lưới dày 6–10 mm dính vào mõm, lông bay mọc trùm lên nên thành chùm trắng rách. Đã cắt khỏi lưới và ảnh màu.
  - **Râu giờ:** sợi mảnh mọc từ da mõm và trên mắt, dài dần theo tuổi, chạm giáp thì nép ra trước. Đưa theo đà khi bé quay đầu / dừng lại và theo gió; đi đều thì nằm yên. Mèo đội mũ giáp không có râu mày.
  - **Soát 12 model, lỗi tìm thấy và đã sửa:**

    | Lỗi | Model | Đã sửa |
    |---|---|---|
    | Râu que | 5 Adult, Ultimate Lửa, Bóng Tối | cắt, mọc râu sợi |
    | Mặt lưới lộn trong ra ngoài, 2 lớp dùng chung chỗ trên ảnh màu | Ultimate Nước, Thép, Bóng Tối | tách lớp, lật lại, vá lỗ |
    | Khớp đầu nằm trong ngực (bờm, giáp, cánh bị tính là đầu) | 5 Ultimate, Adult Ánh Sáng | đặt lại vào sọ: cúi, quay, ngủ đúng cổ |
    | Há miệng kéo cả mõm và mũi | 12 | hàm chỉ ăn dưới đường miệng, trong miệng có màu |
    | Cụp tai thì sừng cụp theo | mèo có sừng | sừng theo đầu, tai thật theo xương tai |
    | Giơ tay cào: tay thẳng đứng, cẳng tay xoắn dẹt | 12 | gập khuỷu, chia cú vặn cho cả cánh tay; nhịp đòn không đổi |
    | Nhảy xuống gối lật 1 khung; lăn người thân bị đội giật | nhiều model | giật từ 25–38 mm còn dưới 17 mm |

  - **Hoa văn của bé giữ nguyên:** mảng tam thể tính theo khung của model; cắt râu làm khung ngắn đi nên 5 model ghi lại khung cũ (`CoatProps.RestFrame.Kept`). Ngực 5 Ultimate thì sáng màu đúng theo DNA (trước bị tính là đầu).
  - **Dáng đi Baby không đổi** (đo lại: đúng từng số).
  - **Còn biết:** vài khung bàn chân chạm đất lún khoảng 2 cm lúc lăn ngửa; nách Ultimate Lửa / Ánh Sáng / Bóng Tối còn giãn nhẹ khi giơ tay cao.
