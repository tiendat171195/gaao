# PawAI — Tài liệu kỹ thuật model thú theo loài (Gen 1, Phase 19–20)

Tài liệu này dành cho bạn (hoặc người làm model) khi đem model đẹp làm bằng tool gen 3D vào game. Ý chính: **game đã có sẵn toàn bộ
"phần hồn" của từng loài** (cách đi, cách ăn, tập tính, đòn đánh có tay chân, giáp bám người, hiệu ứng). Model mới chỉ cần
**đúng tên xương chuẩn + đúng quy ước trục** là game tự chạy hết, không phải sửa code.

- 12 loài × 6 biến thể = 72 con, mỗi con còn khác nhau theo gene (mắt, tai, miệng, màu, hoa văn, cỡ người...).
- Hiện game dựng thú bằng khối từ **bản vẽ kỹ thuật** (`SpeciesBlueprint`, C# thuần) — đủ để chơi / test. Ảnh: `Docs/art/10_species_12_loai.jpg`, `Docs/art/11_species_5_bo_test.jpg`.
- **Phase 20:** 5 loài đã làm đẹp trọn (Mèo, Hổ, Chim, Rắn, Rồng) dùng **thân da liền bọc xương** (1 SkinnedMeshRenderer, mục 9) + **bộ chuyển động riêng
  từng loài** (mục 10) + **tập tính vườn** (mục 11). Hệ do tiến hóa quyết định: mỗi loài có 5 dạng Loài × Hệ (bảng cuối mục 8), mỗi dạng 1 tên, 1 dáng, 1 bộ chiêu riêng.
  Ảnh: `Docs/art/12_phase20_25_dang_loai_he.jpg`, `13_phase20_kieu_long_dong_mau.jpg`, `14_phase20_kiem_tra_da_boc_xuong.jpg`, `15_phase20_chuyen_dong_rieng_tung_loai.jpg`.
- 5 bộ thú test có FBX mẫu (đúng tên xương + bộ phận khối): `Tools/Blender/species_templates/` — Hổ Lửa (thú 4 chân), Tam Đầu Ưng (chim bay, 3 đầu),
  Mãng Xà Hai Đầu (rắn, 2 đầu), Gà Phượng (chim chạy), Rồng Nước (rồng, cánh màng).
- Mèo vẫn dùng model Gen 1 cũ (đẹp hơn, có shader lông); bảng DEV ▸ Loài thú ▸ "Mèo: dựng bản vẽ" để xem mèo theo bản vẽ.

## 1. Quy ước chung

| Mục | Quy ước |
|---|---|
| Đơn vị | mét. Cỡ chuẩn = **Adult, gene Size 0**. Game tự phóng: giai đoạn (Baby 0,72 · Child 0,84 · Teen 0,94 · Adult 1 · Ultimate 1,08) × gene Size (1 · 0,92 · 1,08 · 1,16) × cỡ loài |
| Trục (trong Unity) | **+Y lên, +Z hướng mặt thú nhìn, +X bên phải của thú**. Gốc `root` đặt trên mặt đất, dưới giữa thân |
| Xương lúc đứng yên | **góc xoay (0, 0, 0), scale 1** — chuyển động = xoay xương quanh trục của xương cha. Xương có góc xoay sẵn sẽ làm sai hướng chuyển động |
| Tên | đúng chính tả, chữ thường, như bảng dưới (`leg_fl`, không phải `Leg_FL`) |
| Bên trái / phải | theo thú: `_l` = bên trái của thú (−X), `_r` = bên phải (+X) |
| Tư thế nghỉ | thú 4 chân: đứng thẳng 4 chân, nhìn thẳng · chim: 2 cánh **khép dọc thân** (chóp cánh chĩa ra sau, −Z) · rồng: 2 cánh **giương nửa** (lên trên + ra ngoài + ra sau) · rắn: đuôi uốn chữ S trên đất, nửa thân trước ngẩng lên · rùa: đầu + 4 chân thò ra khỏi mai |

## 2. Xương chuẩn

| Xương | Ở đâu | Game dùng để |
|---|---|---|
| `root` | mặt đất, dưới giữa thân | gốc (game di chuyển / xoay cả con ở đây) |
| `body` | hông / giữa thân (rắn: khúc thân sát đất ngay sau phần ngẩng) | nhún, nghiêng, lắc lư khi đi; giáp lưng |
| `chest` | ngực / vai (rắn: nửa thân ngẩng) | vươn người, giáp vai, gắn cánh rồng |
| `neck` → `head` | cổ → tâm đầu | quay đầu nhìn, gật khi ăn / mổ, ngẩng khi kêu; cổ trượt tới / lui (gà gật cổ, rùa rụt cổ, rắn phóng mổ) |
| `jaw` | khớp hàm dưới (chim: mỏ dưới) | **há miệng** (xoay quanh X): ăn, kêu, ngáp, cắn, phun |
| `eye_l`, `eye_r` | tâm mỗi mắt | **chớp mắt / nhắm khi ngủ** (game co trục Y của xương mắt) → mỗi mắt phải là mesh riêng nằm dưới xương mắt |
| `ear_l`, `ear_r` | gốc tai (chim: mào lông; rồng: vây tai) | tai cụp khi buồn / ngủ, giật tai, thả lỏng khi được vuốt ve |
| `leg_fl`, `leg_fr`, `leg_bl`, `leg_br` (+ `_lower`, `_foot`) | vai / hông → khuỷu / gối → bàn chân (thú 4 chân, thỏ, rùa, rồng) | bước đi, nhảy, ngồi, nằm, **giơ chân cào**, vồ, đá hậu, dậm, giáp ống chân |
| `leg_l`, `leg_r` (+ `_lower`, `_foot`) | 2 chân chim | bước lạch bạch, co chân khi bay, **đưa móng ra trước** (bổ móng, đá cựa) |
| `wing_l`, `wing_r` (+ `_tip`) | vai cánh → cổ tay cánh | khép / xòe (chim xoay ngang ±85°), **vỗ cánh**, đập cánh tới trước, khép cánh che thân khi thủ |
| `tail_0` … `tail_3` | gốc đuôi → chóp | vẫy đuôi (vui / được vuốt ve), cụp khi buồn, **quất đuôi** (đòn) |
| `spine_1` … `spine_6` | đốt thân rắn sau `body`, về phía đuôi | **trườn uốn sóng**, cuộn mình khi nghỉ / ngủ / thủ / siết |
| `shell` | tâm mai rùa | mai sáng lên + mảnh mai giáp khi thủ |

**Điểm gắn (Transform rỗng):** `socket_mouth` (miệng — đồ ăn bay vào, chiêu phun ra), `socket_head_top` (đỉnh đầu — bong bóng nói, Zzz, sao choáng),
`socket_back` (lưng — khói bóng tối, giáp), `socket_chest` (ngực), `socket_belly` (bụng), `socket_tail_tip` (chóp đuôi — lửa đuôi).

**Nhiều đầu / nhiều đuôi:** đầu thứ 2, 3 thêm hậu tố: `neck_2`, `head_2`, `jaw_2`, `eye_l_2`, `eye_r_2`, `ear_l_2`... (đầu thứ nhất không có hậu tố).
Cửu Vĩ Hồ: `tail_0` là gốc chung, mỗi đuôi `t` (0..8) là chuỗi `tail_1_t` … `tail_4_t`.

**Xương bắt buộc theo dáng thân** (`SpeciesBones.Required`; thiếu thì chuyển động tương ứng không chạy; thiếu `head` thì game bỏ model ngoài, dùng model khối):

| Dáng thân | Loài | Bắt buộc |
|---|---|---|
| Quadruped / Hopper | mèo, chó, hổ, cáo, gấu / thỏ | root, body, chest, neck, head, jaw, ear_l/r, 4 chân (+ _lower, _foot), tail_0, socket_mouth, socket_head_top, socket_back, socket_chest, socket_tail_tip |
| GroundBird / Flyer | gà / chim sẻ, đại bàng | root, body, chest, neck, head, jaw, wing_l/r (+ _tip), leg_l/r (+ _lower, _foot), tail_0, socket_mouth, socket_head_top, socket_back, socket_chest |
| Serpent | rắn | root, body, spine_1 … spine_6, neck, head, jaw, socket_mouth, socket_head_top, socket_back, socket_tail_tip |
| Shelled | rùa | root, body, shell, chest, neck, head, jaw, 4 chân, tail_0, socket_mouth, socket_head_top, socket_back |
| Dragon | rồng | như Quadruped + wing_l/r (+ _tip) + tail_0 … tail_3 |

## 3. Đem model gen 3D vào game (từng bước)

1. **Lấy khuôn:** mở FBX mẫu trong `Tools/Blender/species_templates/` (hoặc tự xuất cho loài / biến thể khác — mục 12). Khuôn có đúng xương + bộ phận khối đúng tỉ lệ chibi của loài.
2. **Gen model** (Meshy, Tripo, Rodin...): phong cách chibi — đầu to, mắt to tròn, thân tròn, chân ngắn, dễ thương nhưng có nét ngầu theo biến thể
   (đuôi lửa, 3 đầu, vảy thép...). Tư thế đúng mục 1 (tư thế nghỉ). Nên tách hoặc ít nhất để rời được: **2 mắt, hàm dưới / mỏ dưới, tai, đuôi, cánh**.
   Số đỉnh gợi ý ≤ 15.000 / con (điện thoại), 1 vật liệu + 1 ảnh màu 1024–2048.
3. **Ráp vào khuôn** (Blender): phóng model cho khớp khuôn — đỉnh đầu ngang `socket_head_top`, hông ngang gốc chân; mặt nhìn đúng hướng mặt của khuôn.
4. **Gắn xương:** dùng luôn các Empty của khuôn (đúng tên + vị trí) hoặc tạo Armature cùng tên / vị trí, **góc xoay 0**. Bộ phận cứng (mắt, hàm, tai, sừng, móng, cánh, khúc đuôi):
   cho làm con của xương tương ứng. Thân mềm: skin vào xương (weight). Mỗi mắt nằm dưới `eye_l` / `eye_r`, tâm mắt trùng tâm xương (để co mắt khi chớp).
5. **Xuất FBX từ Blender:** Forward **−Z**, Up **Y**, Apply Scalings **FBX All**, **không** bật "Apply Transform" (tùy chọn thử nghiệm này làm lệch xương lồng nhau — đã kiểm, xem mục 12).
   Trong Blender thú nhìn về **−Y** (mặt trước), bên phải thú là −X — đúng như khuôn.
6. **Đặt vào Unity:** `Assets/PawAI/Resources/Pets/Species/<Loài>_<biến thể>.fbx` (vd `Tiger_1.fbx` = Hổ Lửa) hoặc `<Loài>.fbx` (dùng cho mọi biến thể của loài).
   Tên loài: Cat, Dog, Tiger, Fox, Rabbit, Bear, Chicken, Sparrow, Eagle, Snake, Turtle, Dragon. Thiết lập nhập: Scale Factor 1, **Bake Axis Conversion ✓**,
   Animation Type None (skinned thì Generic, không cần clip). Không cần file .meta trong git (Unity tự tạo).
7. **Thử:** bảng DEV ▸ Loài thú ▸ chọn loài / biến thể (hoặc 1 trong 5 bộ test) ▸ "Bật model ngoài" ▸ thử "Tập tính", "Đòn tay chân", "Thế thủ"; ra sân đấu xem đòn + giáp.
   Model ngoài dùng chung bản vẽ của loài để đặt giáp bám người, nên giữ tỉ lệ gần khuôn thì giáp ốp vừa thân.

## 4. Bộ phận khối + ô màu (model dựng từ bản vẽ)

Mỗi bộ phận gắn vào 1 xương, có vị trí / góc / cỡ local. Hình khối: **Sphere** (elip tâm ở giữa, Size = kích thước toàn phần), **Capsule** (dọc trục Y, dài Size.y),
**Cylinder** / **Disc** (trụ dọc Y, tâm ở giữa; Disc = trụ rất mỏng), **Cone** (đáy tâm ở vị trí, chóp ở +Y cao Size.y), **Box**. Góc Euler kiểu Unity (Z → X → Y).
Game gộp bộ phận thành ít mesh (mỗi xương × mỗi vật liệu 1 mesh) cho nhẹ máy.

Ô màu (`ColorSlot`): Main (lông chính), Second (bụng / mõm / má), Accent (nhấn), Dark (chóp tai, chân sẫm, mày), Pattern (vằn / đốm), Eye, Pupil, White (đốm sáng mắt, nanh),
Nose, Tongue, Beak, Claw, Horn (sừng / giáp thép), Comb (mào gà), Shell (mai), Membrane (màng cánh / vây), Glow (phát sáng theo hệ: lửa, sao, sét, khói), Inner (lòng tai).
Biến thể có màu riêng thì dùng màu đó; biến thể thường lấy theo bảng màu của loài × gene màu lông. Bộ phận đánh dấu **Fx** (lửa đuôi, sao, khói, hào quang)
là lớp hiệu ứng: model ngoài có thể bỏ, game vẫn tự vẽ hiệu ứng.

## 5. DNA v2

Mã chia sẻ **`PF-XXXX-XXXX-XXXX-XXXX`**: 75 bit gene → 15 ký tự Base32 (Crockford) + 1 ký tự kiểm tra. 55 bit đầu là gene Gen 1 cũ (GDD mục 3),
20 bit sau là gene loài. Mã cũ 3 nhóm vẫn đọc được (ra Mèo, biến thể 0). Máy chủ đọc loài từ mã DNA trong vé tìm trận; mã hỏng bị từ chối.

| Gene mới | Khoảng | Bit | Ý nghĩa (mỗi loài hiểu theo kiểu riêng) |
|---|---|---|---|
| Species | 0..31 (dùng 0..11) | 5 | loài |
| Variant | 0..7 (dùng 0..5) | 3 | biến thể (bảng mục 8) |
| Mouth | 0..3 | 2 | thú có lông: số / độ dài nanh, 3 = lè lưỡi (chó: từ 2); chim: mỏ ngắn / móc / dài / rộng; rắn: nanh, lưỡi chẻ thè ra từ 2 |
| Accent | 0..7 | 3 | màu nhấn (biến thể thường) |
| Face | 0..3 | 2 | 0 trơn · 1 quầng mắt · 2 sọc trán · 3 đốm má (hổ luôn có vằn trán chữ "vương" + vằn má) |
| Wing | 0..3 | 2 | sải cánh / số lông cánh (chim, rồng) |
| Size | 0..3 | 2 | cỡ người: 0 vừa · 1 nhỏ · 2 to · 3 rất to |

Gene cũ cũng được hiểu theo loài: gene **tai** = mào lông (chim), mào gà (số khía), mang bành hổ mang (rắn, tai nhọn), gai mai (rùa, tai nhọn); thỏ: tai cụp = tai rủ dài,
tai tròn = tai ngắn; chó: 3/4 là tai rủ. Gene **đuôi** chỉ áp cho mèo / chó (các loài khác có đuôi riêng). Gene **sừng** chỉ mèo (sừng nhỏ — dấu ấn Gen 1) và rồng (≥ 2 sừng).
Loài + biến thể của trứng: 50% giữ dòng của bố / mẹ (biến thể tung lại), 50% nở loài mới theo độ hiếm. Loài rút bằng RNG phụ nên không làm lệch các gene khác.

## 6. Chỉ số hiện lên dáng thú

Dáng thân (`BodyShapeRules`) tính từ chỉ số thật (chuẩn của giai đoạn × hệ số loài + thưởng dạng Adult), so với trung bình 4 chỉ số:
**Muscle** (công trội: vai ngực to, cổ dày, mày cau, nanh / móng dài, bờm hổ), **Bulk** (máu + thủ trội: mập mạp, chân to, mảng da dày / giáp vai), **Slim** (tốc độ trội:
thon gọn, chân dài, đuôi dài, tai cao). Ví dụ: gấu Bulk 0,5 (giáp vai), rùa Bulk 0,85, chim sẻ Slim 0,9, hổ lửa Muscle ~0,9 (cau mày, vằn than hồng).
Bé (Baby / Child) luôn dễ thương: đầu to hơn 30%, chân ngắn hơn, mắt to hơn, nét dữ (mày, nanh, móng, sừng) mờ đi — lớn lên mới rõ.

## 7. Trận đấu theo loài

- Hệ số chỉ số loài nhân **trong** mô phỏng trận (máy gửi chỉ số gốc; máy chủ và 2 máy cùng nhân nên luôn khớp). Tốc độ có giá trị thật: nhanh hơn đối thủ thì
  hồi chiêu / đỡ / nhảy / né lại nhanh hơn ((SPD mình / SPD đối thủ)^0,4, kẹp 0,85–1,18).
- Đòn cơ bản đổi tên + kiểu theo loài (bảng mục 8): đòn nhanh nhiều nhát (gà mổ 2 nhát, Tam Đầu Ưng 3 nhát), đòn mạnh / bổ xuống mạnh hơn theo loài,
  **độc / chảy máu / băng giá** (sát thương theo thời gian, không đỡ được; băng giá kèm làm chậm; bóng tối "ẩn mình" giải được), **choáng** (gấu đập, rắn siết, chó húc vai),
  **mai rùa** chặn thêm 40% + dội lại 25% đòn đã chặn, **chim bay vút né** 6–12% đòn nhanh, thỏ / chim nhảy lâu hơn, mèo / cáo né lại nhanh, rùa né lại chậm.
- Hình (Unity): mỗi đòn chạy **động tác tay chân** theo kiểu đòn (cào chéo, cào đôi, vồ 2 chân, húc vai, mổ phập, đập cánh, bổ móng, quất đuôi xoay người, đá hậu quay lưng,
  cuộn mình phóng mổ, siết, xoay mai, chồm đập người, phun, gầm, nhảy dậm) cùng lúc thân lao tới. Thủ: **giáp bám người** theo kiểu thủ của loài (lông giáp, da dày, khiên lông vũ,
  cánh che, mai, vảy) gắn thẳng vào xương, càng lớn càng nhiều mảnh, màu theo hệ thủ — thay vòng khiên tròn cũ. Dáng thủ theo loài (co mình, khép cánh trước ngực, rụt vào mai,
  cuộn mình). Trúng độc: bong bóng xanh sủi; chảy máu: giọt đỏ + vết cào; băng giá: tinh thể băng + vòng băng dưới chân; cháy: lửa liếm quanh người; choáng: sao quay trên đầu.
- Cân bằng: `Tools/BattleBalance` — `dotnet run -c Release -- 60 species` (12 loài đấu vòng tròn, 3 giai đoạn), `-- 40 tune 5` (tự dò hệ số máu + công).
  Kết quả hiện tại: 11 loài thường thắng trung bình 49–50,5%, Rồng (huyền thoại) ~53%.

## 8. Bảng số liệu

<!-- BẢNG LOÀI: tự sinh bằng `dotnet run --project Tools/SpeciesPreview -- --doc`, đừng sửa tay -->
### Bảng loài (tự sinh: `dotnet run --project Tools/SpeciesPreview -- --doc`)

| Loài | Dáng thân | Di chuyển | Độ hiếm (nở) | Hệ số Máu / Công / Thủ / Tốc | Đòn nhanh · mạnh · bổ xuống | Kiểu đòn (nhanh / mạnh / bổ / chiêu hệ / Tuyệt chiêu) | Thủ | Ăn | Tập tính |
|---|---|---|---|---|---|---|---|---|---|
| Mèo | Quadruped | Walk | Thường (13,59%) | 1 / 1,05 / 0,95 / 1,12 | Cào · Vồ · Vồ từ trên | ClawSwipe / Pounce / Pounce / TailWhip / DoubleClaw | FurPlates | Chew | Groom, Stretch, TailFlick, RollOver |
| Chó | Quadruped | Walk | Thường (13,59%) | 1,06 / 1,01 / 1 / 0,92 | Cắn · Húc vai · Vồ cắn | Bite / Tackle / Pounce / Roar / Bite | FurPlates | Chew | Sniff, Scratch, Dig, Howl |
| Hổ | Quadruped | Walk | Khá hiếm (6,8%) | 0,93 / 1,07 / 0,92 / 0,95 | Cào đôi · Vồ mồi · Vồ từ trên | DoubleClaw / Pounce / Pounce / Roar / TailWhip | FurPlates | Tear | Stretch, Pace, Groom, Sit |
| Cáo | Quadruped | Walk | Thường (10,68%) | 1 / 1,09 / 0,92 / 1,18 | Táp · Nhảy vồ · Đạp từ trên | Bite / Pounce / HopStomp / TailWhip / TailWhip | FurPlates | Nibble | Sniff, TailFlick, EarTwitch, Dig |
| Thỏ | Hopper | Hop | Thường (10,68%) | 1,05 / 1,01 / 0,95 / 1,2 | Đá hậu · Nhảy đạp · Đạp sao băng | Kick / HopStomp / HopStomp / Kick / HopStomp | FurPlates | Nibble | ThumpFoot, EarTwitch, Groom, Sit |
| Gấu | Quadruped | Lumber | Khá hiếm (5,83%) | 1,11 / 0,97 / 1,1 / 0,74 | Vả · Đập người · Đè xuống | ClawSwipe / BodySlam / BodySlam / Roar / BodySlam | HideArmor | Chew | Scratch, Sit, Sniff, RollOver |
| Gà | GroundBird | Waddle | Thường (11,65%) | 0,98 / 1,12 / 0,9 / 1,08 | Mổ liên hoàn · Đá cựa · Vỗ cánh đạp | Peck / Kick / TalonDive / WingBuffet / Peck | FeatherShield | Peck | PeckGround, Scratch, Preen, Crow |
| Chim | Flyer | Fly | Thường (10,68%) | 0,96 / 1,07 / 0,88 / 1,4 | Mổ · Đập cánh · Lao mổ | Peck / WingBuffet / TalonDive / WingBuffet / WingBuffet | FeatherShield | Peck | Preen, Sing, PeckGround, SpreadWings |
| Đại bàng | Flyer | Fly | Hiếm (3,88%) | 0,93 / 1,12 / 0,95 / 0,96 | Mổ móc · Bổ móng · Bổ nhào | Peck / TalonDive / TalonDive / WingBuffet / TalonDive | WingWrap | Tear | ScanAround, Preen, SpreadWings |
| Rắn | Serpent | Slither | Khá hiếm (5,83%) | 0,94 / 1,06 / 0,95 / 0,98 | Táp nanh · Siết · Phóng mổ | Bite / Constrict / CoilStrike / CoilStrike / Constrict | ScaleHarden | Gulp | TongueFlick, CoilRest, Sway |
| Rùa | Shelled | Crawl | Khá hiếm (5,83%) | 1,18 / 0,9 / 1,35 / 0,74 | Đớp · Xoay mai · Đè mai | Bite / ShellSpin / ShellSpin / Breath / ShellSpin | ShellGuard | Chew | Retract, Sunbathe, Stretch |
| Rồng | Dragon | Fly | Huyền thoại (0,97%) | 1,04 / 1,06 / 1,02 / 0,88 | Cắn · Quất đuôi · Bổ vuốt | Bite / TailWhip / TalonDive / Breath / Breath | HideArmor | Gulp | SmokePuff, SpreadWings, TailSweep, Stretch |

### Đặc trưng đánh theo loài (CombatTraits; biến thể có số riêng ghi ở bảng biến thể)

| Loài | Nhát / đòn nhanh (tổng sức) | Mạnh × / Bổ × | Sát thương theo thời gian | Choáng (đòn mạnh) | Thủ: nhận × / dội lại | Nhảy lâu × / Né lại × / Bay né |
|---|---|---|---|---|---|---|
| Mèo | 1 (1) | 1 / 1 | Bleed: nhanh 15%, mạnh 0% · 0,25×/giây · 2 giây | — | 1 / 0% | 1 / 0,9 / 0% |
| Chó | 1 (1) | 1,1 / 1 | — | 10% · 0,6 giây | 0,92 / 0% | 1 / 1 / 0% |
| Hổ | 2 (1,05) | 1,08 / 1 | Bleed: nhanh 20%, mạnh 0% · 0,25×/giây · 2 giây | — | 1 / 0% | 1 / 1 / 0% |
| Cáo | 1 (0,98) | 1 / 1 | — | — | 1 / 0% | 1 / 0,8 / 0% |
| Thỏ | 1 (1) | 1 / 1,18 | — | — | 1 / 0% | 1,2 / 0,9 / 0% |
| Gấu | 1 (1) | 1,15 / 1 | — | 15% · 0,6 giây | 0,9 / 0% | 1 / 1 / 0% |
| Gà | 2 (1) | 1 / 1,05 | — | — | 1 / 0% | 1,1 / 1 / 0% |
| Chim | 2 (0,95) | 1 / 1 | — | — | 1 / 0% | 1,25 / 1 / 12% |
| Đại bàng | 1 (1) | 1 / 1,25 | Bleed: nhanh 10%, mạnh 0% · 0,25×/giây · 2 giây | — | 1 / 0% | 1 / 1 / 6% |
| Rắn | 1 (1) | 1 / 1 | Poison: nhanh 35%, mạnh 0% · 0,22×/giây · 3 giây | 25% · 0,7 giây | 0,95 / 0% | 1 / 1 / 0% |
| Rùa | 1 (1) | 1,05 / 1 | — | — | 0,6 / 25% | 0,8 / 1,3 / 0% |
| Rồng | 1 (1) | 1,1 / 1,1 | — | — | 0,92 / 0% | 1,1 / 1 / 0% |

### Biến thể (gene Variant 3 bit)

| Loài | # | Kiểu lông / dòng | Dòng máu | Độ hiếm (trong loài) | Nét đặc biệt | Màu lúc bé chính / phụ / nhấn | Giới thiệu |
|---|---|---|---|---|---|---|---|
| Mèo | 0 | Mèo Mướp | — | Thường (45,45%) | None | bảng màu loài / — / — | Mèo mướp vằn quen thuộc; lớn lên thành dạng nào là do bạn chăm và tập. |
| Mèo | 1 | Mèo Tam Thể | — | Khá hiếm (15,91%) | Calico | #F6F1EA / #FFFFFF / #E8944A | Lông 3 màu trắng, cam, đen: mỗi bé 1 kiểu mảng không đụng hàng. |
| Mèo | 2 | Mèo Xiêm | — | Khá hiếm (15,91%) | Points | #F2E4CF / #FFF8EE / #5B4636 | Thân kem, mặt tai chân đuôi sẫm màu, mắt xanh biếc. |
| Mèo | 3 | Mèo Mun | — | Hiếm (9,09%) | None | #34303A / #4A4552 / #FFD15C | Đen tuyền bóng mượt, mắt vàng như 2 đồng xu. |
| Mèo | 4 | Mèo Tuyết | — | Hiếm (9,09%) | WhiteCoat | #F7F5F2 / #FFFFFF / #9ACBEB | Trắng như bông, có bé 2 mắt 2 màu. |
| Mèo | 5 | Linh Miêu | Linh Miêu | Sử thi (4,55%) | Mane | #C9A06E / #F2E2C8 / #3A2E26 | Mèo rừng quý hiếm: bờm má xù, chóp tai có túm lông. |
| Chó | 0 | Cún Vàng | — | Thường (45,45%) | None | bảng màu loài / — / — | Cún nhà trung thành; lớn lên thành dạng nào là do bạn chăm và tập. |
| Chó | 1 | Chó Đốm | — | Khá hiếm (15,91%) | None | #F4F1EC / #FFFFFF / #2E2A30 | Lông trắng lốm đốm đen, chạy nhanh như gió. |
| Chó | 2 | Husky | — | Khá hiếm (15,91%) | None | #8FA7BF / #F4F7FA / #7FD0F5 | Mắt xanh, mặt nạ trắng, thích hú. |
| Chó | 3 | Chó Mực | — | Hiếm (9,09%) | None | #2E2A30 / #4A4550 / #E8B07A | Đen bóng, khôn lanh, giữ nhà giỏi. |
| Chó | 4 | Chó Lông Xù | — | Hiếm (9,09%) | None | #EAD3A8 / #FFF6E6 / #B07A47 | Lông xù như cục bông biết chạy. |
| Chó | 5 | Sói Xám | Sói | Sử thi (4,55%) | Mane | #8C8A86 / #E4E1DC / #4A4744 | Dòng sói hoang: bờm cổ dày, mắt vàng sắc. |
| Hổ | 0 | Hổ Vằn | — | Khá hiếm (41,1%) | None | bảng màu loài / — / — | Chúa sơn lâm tí hon; lớn lên thành dạng nào là do bạn chăm và tập. |
| Hổ | 1 | Hổ Trắng | — | Hiếm (16,44%) | WhiteCoat | #F2F4F7 / #FFFFFF / #2F3440 | Lông trắng vằn đen, cực hiếm trong rừng. |
| Hổ | 2 | Hổ Vàng | — | Hiếm (16,44%) | None | #F2C25A / #FFF1CF / #A0702A | Lông vàng nhạt vằn nâu, hiền mà oai. |
| Hổ | 3 | Hổ Đen | — | Sử thi (8,22%) | None | #2E2A2E / #4A444A / #151215 | Vằn đen trên nền đen, chỉ thấy rõ khi có nắng. |
| Hổ | 4 | Hổ Tuyết | — | Hiếm (13,7%) | None | #D9D4CC / #F7F4EF / #5C5650 | Lông xám bạc đốm hoa, đuôi dài xù như báo tuyết. |
| Hổ | 5 | Hổ Răng Kiếm | Răng Kiếm | Huyền thoại (4,11%) | SaberTeeth | #D59A55 / #F6E3C4 / #5A3A22 | Dòng hổ cổ đại: 2 răng nanh dài như kiếm, cắn là rách da. **Đánh riêng:** 2 nhát (×1,05), bổ ×1, 28% Bleed |
| Cáo | 0 | Cáo Đỏ | — | Thường (47,06%) | None | bảng màu loài / — / — | Cáo lửa đỏ tinh ranh; lớn lên thành dạng nào là do bạn chăm và tập. |
| Cáo | 1 | Cáo Tuyết | — | Khá hiếm (16,47%) | WhiteCoat | #EEF3F8 / #FFFFFF / #8DC9EB | Trắng muốt, đuôi to như chiếc khăn quàng. |
| Cáo | 2 | Cáo Sa Mạc | — | Khá hiếm (16,47%) | None | #E8C79A / #FFF3DE / #B07A47 | Tai to như 2 chiếc lá, nghe được cả tiếng sâu bò. |
| Cáo | 3 | Cáo Bạc | — | Hiếm (9,41%) | None | #7C7F88 / #D9DCE2 / #2F3238 | Lông xám bạc ánh kim, chóp đuôi trắng. |
| Cáo | 4 | Cáo Đen | — | Hiếm (9,41%) | None | #2F2B30 / #4D4850 / #E8E2D8 | Đen tuyền, chóp đuôi trắng như ngọn nến. |
| Cáo | 5 | Cửu Vĩ Hồ | Cửu Vĩ | Huyền thoại (1,18%) | Halo, NineTails | #FFF4E8 / #FFFFFF / #FF6B4A | Hồ ly 9 đuôi trong truyền thuyết. |
| Thỏ | 0 | Thỏ Bông | — | Thường (45,45%) | None | bảng màu loài / — / — | Cục bông biết nhảy; lớn lên thành dạng nào là do bạn chăm và tập. |
| Thỏ | 1 | Thỏ Nâu | — | Khá hiếm (15,91%) | None | #B98A63 / #F2E2CF / #6E4A33 | Lông nâu như đất rừng, nhảy cực xa. |
| Thỏ | 2 | Thỏ Tai Cụp | — | Khá hiếm (15,91%) | None | #EEDCC0 / #FFFFFF / #B98A63 | 2 tai cụp xuống như chiếc mũ len. |
| Thỏ | 3 | Thỏ Đốm | — | Hiếm (9,09%) | None | #F6F2EE / #FFFFFF / #3A3438 | Trắng đốm đen như bò sữa tí hon. |
| Thỏ | 4 | Thỏ Xám | — | Hiếm (9,09%) | None | #A9A6AE / #E9E7EC / #5C5962 | Xám tro mềm mượt, mắt đen láy. |
| Thỏ | 5 | Thỏ Kỳ Lân | Kỳ Lân | Sử thi (4,55%) | UnicornHorn | #FFF7FB / #FFFFFF / #F7B6E0 | 1 sừng kỳ lân lấp lánh giữa trán. |
| Gấu | 0 | Gấu Nâu | — | Khá hiếm (40%) | None | bảng màu loài / — / — | Gấu con mũm mĩm; lớn lên thành dạng nào là do bạn chăm và tập. |
| Gấu | 1 | Gấu Trúc | Gấu Trúc | Hiếm (13,33%) | Panda | #F5F3EF / #FFFFFF / #262326 | Hiền khô, ăn tre cả ngày. |
| Gấu | 2 | Gấu Ngựa | — | Hiếm (13,33%) | None | #2B2628 / #F2E6C8 / #C9B48A | Lông đen, ngực có vầng trăng khuyết màu kem. |
| Gấu | 3 | Gấu Trắng | — | Hiếm (13,33%) | WhiteCoat | #F3F6F8 / #FFFFFF / #7CC6E8 | Trắng tinh như tuyết. |
| Gấu | 4 | Gấu Mật | — | Hiếm (13,33%) | None | #C98A3E / #F6DDB0 / #6E4A23 | Lông màu mật ong, mũi thính tìm tổ ong giỏi. |
| Gấu | 5 | Gấu Xám Khổng Lồ | — | Sử thi (6,67%) | None | #7A6A5E / #CDBFB2 / #3E342E | Gấu xám to gấp rưỡi bạn bè cùng tuổi. |
| Gà | 0 | Gà Ta | — | Thường (45,45%) | None | bảng màu loài / — / — | Gà vườn chăm chỉ; lớn lên thành dạng nào là do bạn chăm và tập. |
| Gà | 1 | Gà Chọi | — | Khá hiếm (15,91%) | None | #B5453A / #E9A65A / #2B2420 | Gà chọi dáng đứng thẳng, máu chiến. |
| Gà | 2 | Gà Phượng Hoàng | Phượng | Sử thi (4,55%) | Phoenix | #FFC94A / #FFF0C2 / #FF5A36 | Lông đuôi dài thướt tha như phượng hoàng. |
| Gà | 3 | Gà Ác | Gà Ác | Hiếm (9,09%) | Silkie | #2C2A30 / #4A4652 / #6FE3FF | Lông xù bông đen tuyền. |
| Gà | 4 | Gà Tre | — | Khá hiếm (15,91%) | None | #D98A3A / #F6D59A / #2E5A3A | Nhỏ xíu mà gáy to nhất xóm. |
| Gà | 5 | Gà Đông Tảo | — | Hiếm (9,09%) | None | #E9C88E / #FFF3D6 / #B5653A | Chân to như cột nhà, đá 1 phát rất đau. |
| Chim | 0 | Chim Sẻ | — | Thường (42,55%) | None | bảng màu loài / — / — | Chim nhỏ líu lo; lớn lên thành dạng nào là do bạn chăm và tập. |
| Chim | 1 | Chim Sâu | — | Khá hiếm (14,89%) | None | #9CC452 / #F4F0C8 / #3B3B3B | Xanh lá non, nhỏ nhất vườn mà bắt sâu giỏi nhất vườn. |
| Chim | 2 | Bói Cá | — | Khá hiếm (14,89%) | None | #2E9BD6 / #F59B4C / #FFFFFF | Xanh biếc ngực cam, lao xuống nước như tên bắn. |
| Chim | 3 | Vàng Anh | — | Khá hiếm (14,89%) | None | #F7C843 / #FFF1B8 / #2B2B2B | Vàng rực, hót hay nhất vườn. |
| Chim | 4 | Chim Ruồi | — | Hiếm (8,51%) | None | #3FBF9B / #E9F7F0 / #E0457B | Lông xanh ánh cầu vồng, vỗ cánh nhanh tới mức đứng yên giữa trời. |
| Chim | 5 | Chim Thiên Đường | Thiên Đường | Sử thi (4,26%) | Phoenix | #E8553F / #FFE3A8 / #3B5BDB | Lông đuôi dài rực rỡ, múa đẹp nhất rừng. |
| Đại bàng | 0 | Đại Bàng Nâu | — | Hiếm (41,67%) | None | bảng màu loài / #F4F1EC / #F2C94C | Đầu trắng mỏ vàng; lớn lên thành dạng nào là do bạn chăm và tập. |
| Đại bàng | 1 | Đại Bàng Đầu Trắng | — | Hiếm (16,67%) | None | #4A3424 / #FFFFFF / #F2C94C | Thân nâu sẫm, đầu trắng tinh. |
| Đại bàng | 2 | Đại Bàng Vàng | — | Hiếm (16,67%) | None | #A8763E / #F2DDB0 / #F2C94C | Lông vàng nâu óng ả dưới nắng. |
| Đại bàng | 3 | Đại Bàng Đen | — | Sử thi (8,33%) | None | #2F2A2C / #5A5254 / #F2C94C | Đen tuyền, sải cánh rộng nhất. |
| Đại bàng | 4 | Diều Hâu | — | Hiếm (13,89%) | None | #9C7A5A / #F2E6D6 / #E8B04A | Nhỏ hơn mà nhanh hơn, mắt tinh nhất trời. |
| Đại bàng | 5 | Tam Đầu Ưng | Tam Đầu | Huyền thoại (2,78%) | ThreeHeads | #5A4636 / #F2EEE8 / #F2C94C | Đại bàng 3 đầu huyền thoại: mỗi lần mổ là 3 nhát. **Đánh riêng:** 3 nhát (×1,08), bổ ×1,2, 10% Bleed |
| Rắn | 0 | Rắn Lục | — | Khá hiếm (40%) | None | bảng màu loài / — / — | Rắn nhỏ hiền lành; lớn lên thành dạng nào là do bạn chăm và tập. |
| Rắn | 1 | Rắn Cạp Nia | — | Hiếm (13,33%) | None | #2B2B30 / #F2F2F2 / #F2F2F2 | Khoang đen trắng xen kẽ, nọc cực mạnh: cắn là ngấm độc. **Đánh riêng:** 1 nhát (×1), bổ ×1, 55% Poison, 20% choáng |
| Rắn | 2 | Rắn Hổ Mang | Hổ Mang | Hiếm (13,33%) | CobraHood | #8A6A3E / #E8D7A8 / #2E2420 | Bành mang dựng đứng, phì 1 tiếng ai cũng sợ. |
| Rắn | 3 | Rắn Sọc Dưa | — | Khá hiếm (18,67%) | None | #7FAF4A / #E6E8A8 / #3E5A2A | Sọc dọc như vỏ dưa, trườn nhanh nhất họ. |
| Rắn | 4 | Rắn San Hô | — | Hiếm (10,67%) | None | #D9442B / #F2D04A / #1F1B1E | Khoang đỏ vàng đen rực rỡ như san hô. |
| Rắn | 5 | Mãng Xà Hai Đầu | Song Đầu | Sử thi (4%) | TwinHeads | #3F5A3A / #C8D6A8 / #E8E8E8 | 2 đầu cùng táp, không bao giờ ngủ cả 2 đầu 1 lúc. |
| Rùa | 0 | Rùa Xanh | — | Khá hiếm (38,96%) | None | bảng màu loài / — / — | Chậm mà chắc; lớn lên thành dạng nào là do bạn chăm và tập. |
| Rùa | 1 | Rùa Vàng | — | Hiếm (12,99%) | None | #C9A43E / #F6E7B0 / #6E5A23 | Mai vàng óng, nhìn là thấy may mắn. |
| Rùa | 2 | Rùa Biển | — | Khá hiếm (18,18%) | WaterFins | #3F8C8C / #CFEDE6 / #7FD6E6 | Chân như mái chèo, bơi giỏi hơn bò. |
| Rùa | 3 | Rùa Thần | Rùa Thần | Sử thi (6,49%) | Halo | #5E7A4A / #E8E2B8 / #E8C24A | Rùa già nghìn tuổi trong truyện cổ, mai có vân như chữ cổ. |
| Rùa | 4 | Rùa Gai | — | Hiếm (12,99%) | None | #6B5A42 / #D8C8A8 / #3E3426 | Mai đầy gai nhọn, ai cắn là đau răng. |
| Rùa | 5 | Rùa Đá | — | Hiếm (10,39%) | None | #7A7E80 / #C8CCCE / #4A4E50 | Mai xám như đá cuội, nằm im ai cũng tưởng hòn đá. |
| Rồng | 0 | Rồng Con | — | Huyền thoại (35,71%) | None | bảng màu loài / — / — | Rồng con mới nở; lớn lên thành dạng nào là do bạn chăm và tập. |
| Rồng | 1 | Long Phương Đông | Phương Đông | Huyền thoại (19,05%) | Whiskers | #3F9E7A / #E8F2C8 / #E8C24A | Thân dài, râu mềm như dải lụa, bay như lướt trên mây. |
| Rồng | 2 | Rồng Ngọc | — | Huyền thoại (14,29%) | None | #3FAE8E / #D6F2E6 / #F2E6A8 | Vảy xanh ngọc trong veo. |
| Rồng | 3 | Rồng Hồng Ngọc | — | Huyền thoại (14,29%) | None | #D9467A / #FFD6E6 / #FFE6A8 | Vảy đỏ hồng như ngọc ruby. |
| Rồng | 4 | Rồng Mây | — | Huyền thoại (11,9%) | None | #EEF1F6 / #FFFFFF / #A8C8E8 | Trắng như mây trời, bay lên là lẫn vào mây. |
| Rồng | 5 | Song Long | Song Long | Huyền thoại (4,76%) | TwinHeads | #3A6B4A / #E7D9A8 / #FF6B3D | Rồng 2 đầu: 1 đầu phun, 1 đầu cắn. |

### Dạng Loài × Hệ (Phase 20: hệ do tiến hóa quyết định; ★ = loài đã làm đẹp trọn: model da bọc xương + bộ chiêu riêng)

| Loài | Lửa | Nước | Ánh Sáng | Thép | Bóng Tối |
|---|---|---|---|---|---|
| Mèo ★ | Mèo Hỏa Ngục | Mèo Thủy Nguyệt | Mèo Thánh Quang | Mèo Thiết Trảo | Mèo Dạ Ảnh |
| Chó | Chó Hỏa Lang | Chó Băng Tuyết | Chó Thần Sấm | Chó Giáp Thép | Chó Sói Đêm |
| Hổ ★ | Hổ Viêm Vương | Hổ Băng Sơn | Hổ Kim Quang | Hổ Thiết Giáp | Hổ U Minh |
| Cáo | Cáo Hỏa Hồ | Cáo Băng Tuyết | Cáo Ánh Trăng | Cáo Thiết Vĩ | Cáo Ảo Ảnh |
| Thỏ | Thỏ Lửa Hồng | Thỏ Tuyết | Thỏ Ngọc | Thỏ Thép | Thỏ Bóng Trăng |
| Gấu | Gấu Núi Lửa | Gấu Bắc Cực | Gấu Mặt Trời | Gấu Giáp Thép | Gấu Hắc Ám |
| Gà | Gà Chọi Lửa | Gà Nước | Gà Phượng | Gà Cựa Thép | Gà Ác Hắc Vũ |
| Chim ★ | Chim Hỏa Vũ | Chim Băng Lam | Chim Thiên Quang | Chim Thiết Vũ | Chim Dạ Vũ |
| Đại bàng | Đại Bàng Lửa | Đại Bàng Tuyết | Đại Bàng Sấm | Đại Bàng Thép | Đại Bàng Đêm |
| Rắn ★ | Rắn Dung Nham | Rắn Băng Ngọc | Rắn Hoàng Kim | Rắn Thạch Nhãn | Rắn Độc Ảnh |
| Rùa | Rùa Núi Lửa | Rùa Biển | Rùa Pha Lê | Rùa Thép | Rùa Bóng |
| Rồng ★ | Rồng Hỏa Diệm | Rồng Thủy Thần | Rồng Thái Dương | Rồng Thiết Lân | Rồng Hư Không |
<!-- HẾT BẢNG LOÀI -->

## 9. Thân da liền bọc xương (Phase 20, `Pet/Sculpt/*` + `Pet/View/SculptModel.cs`)

- **Cách dựng** (C# thuần, chạy lúc mở game, ~50–150 ms / con trên PC, có bộ nhớ đệm 6 con): mỗi loài là 1 tập **khối SDF** (elip, nón tròn, nón dẹt cho tai / cánh /
  vây, khối trừ cho hốc tai / lỗ mũi) hòa trộn mượt (smooth-min) → lưới **Surface Nets** (bỏ qua ô rỗng) → chiếu đỉnh lên đúng mặt da, pháp tuyến từ gradient →
  **trọng số da** = 4 xương gần nhất theo khoảng cách mềm tới các khối của xương (tổng = 1) → **tô màu từng vùng** bằng hàm (vằn, đốm, tam thể, khoang, vảy, nứt
  nham thạch, đốm sao...) ra màu đỉnh + độ phát sáng + độ bóng / ánh kim / lông tơ.
- **Unity:** `SculptModel.Build` tạo Transform xương đúng tên chuẩn (không xoay lúc nghỉ, bindpose = dời ngược vị trí nghỉ), 1 SkinnedMeshRenderer shader
  `PawAI/CreatureSkin` (Resources/Shaders: màu đỉnh RGB = màu, A = phát sáng; uv0 = (bóng, ánh kim); uv1 = (lông tơ, nhiễu)), mắt là khối cầu cứng gắn xương mắt
  dưới xương đầu (shader `PawAI/Gen1Eye`, chớp mắt = co trục Y của xương mắt). `SculptProxy` dựng lại bản vẽ từ thân da liền để giáp / phụ kiện / hiệu ứng vẫn tìm
  đúng bộ phận theo tên.
- **Bộ xương riêng từng loài** (ngoài `root` và các `socket_*`):

| Loài | Xương |
|---|---|
| Mèo / Hổ | `body` (hông) → `waist` → `chest` → `neck` → `head` → `jaw`, `ear_l/ear_r` (+ `_tip`); chân trước `leg_f*` → `_lower` → `_foot`; chân sau `leg_b*` → `_lower` → `leg_b*_hock` → `_foot`; `tail_0..5` |
| Chim | `body` → `chest` → `neck` → `head` → `jaw` (mỏ dưới); `wing_l/wing_r` (+ `_tip`, 3 lông chính); `tail_0`; `leg_l/leg_r` → `_lower` → `_foot` (3 ngón trước + 1 sau) |
| Rắn | `body` (khúc thân trước) → `spine_1..9` (ra chóp đuôi); `neck` → `neck_up` → `head` → `jaw`; dòng Hai Đầu thêm `neck_2` / `neck_2_up` / `head_2` / `jaw_2` |
| Rồng | `body` → `waist` → `chest` → `neck` → `neck_mid` → `head` → `jaw`, `horn_l/horn_r`; 4 chân (`_lower`, `_foot`); `wing_l/wing_r` → `wing_*_fore` → `_tip`; `tail_0..5`; Song Long thêm bộ đầu `_2` |

- Model ngoài (đặt ở `Resources/Pets/Species/`) vẫn được ưu tiên hơn thân da liền; bảng DEV ▸ Loài thú ▸ **Thân da liền: BẬT / TẮT** để so với model ghép khối Phase 19.

## 10. Chuyển động riêng từng loài (Phase 20.4, `Pet/Motion/*`, C# thuần)

- `CreatureMotion` nhận lệnh giống `IPetAvatar` (đi / chạy theo tốc độ, ngủ, ăn, tắm, kêu, ngáp, tập, làm trò, tập tính, ra đòn, thủ, được vuốt ve, nhìn theo),
  tự đếm giờ từng việc, cộng thành `MotionPose` (kênh theo nghĩa: ngồi, nằm, rình, chồm, cong lưng, nhấc chân, xòe cánh, vỗ cánh, cuộn, vươn cổ, mắt lóe sáng...)
  rồi bộ dựng của họ loài đổi ra xoay xương. Tất định theo seed (test được). `SpeciesAvatar` chép kết quả ra Transform mỗi frame.
- `CreatureRig`: FK + **IK 2 đốt** — bàn chân đứng thì bám đất (không trôi), bước thì vẽ vòng cung, khuỷu chân trước gập ra sau, gối chân sau gập ra trước; nằm thì
  chân co dưới bụng, chồm thì 2 chân trước co trước ngực. Đầu giữ thăng bằng (thân nhún mà mắt vẫn nhìn thẳng).
- **Mèo / Hổ** (`FelineMotion`): đi chéo 4 nhịp → chạy nảy cong lưng; rình bò sát đất; lắc mông rồi vồ bổ nhào 4 chân duỗi; cào 1 / 2 tay; gầm; mắt thần; xoay đuôi;
  ngồi liếm chân rửa mặt; vươn vai cúi chào; lăn ra; ngủ kiểu ổ bánh mì đuôi quấn; cào cây. Hổ nặng hơn, đầu thấp, đuôi buông.
  - **Bản 24/12/2026 (GDD G68), chỉ thú 4 chân:**
    - `BodyTrack` nhận chỗ đứng thật mỗi khung (`CreatureMotion.Place`) → hướng thân có đà, vận tốc, gia tốc. Không gọi thì coi như chạy thẳng.
    - `PawSteps` giữ bàn chân đứng yên trong thế giới; `TailChain` là chuỗi đuôi có quán tính, va đất / tường / thân; `FleshSprings` là lò xo thịt mềm.
    - `BodyFit` đo da thật của model (điểm xa nhất mỗi xương) để hạ người vừa chạm đất và để biết đầu, mông thò ra bao xa.
    - `GroundSkin` giữ vài chục đỉnh da ngoài cùng của mỗi xương kèm đủ 4 trọng số, hỏi được chỗ thấp nhất lúc đang gập. Da pha giữa chân và thân (nách, háng) nằm ở nhóm `fold_*`, được bẹp nhiều hơn.
    - `QuadContact` (phần của `QuadMotion`) chạy sau `PoseEase`: nghiêng thân cho ngực và hông cùng chạm (`Level`), nhấc thân / đầu / chân / tai / đuôi đang chìm, trượt bả vai (`Shrug`). `LiftFlow` làm êm phần nâng.
    - `MotionSolids` giữ vật cứng của cảnh. Cảnh mới có vật cản thì gọi `MotionSolids.Set` lúc dựng và `Clear` lúc huỷ (mẫu: `ArenaSolids`).
    - `PoseEase` đỡ khớp nào đổi góc đột ngột lúc ngồi, nằm, lăn; bảng DEV đọc `PopsCaught`.
    - Kiểu nằm `FelineMotion.RestStyle`, kiểu nhảy `CreatureMotion.JumpKind`.
- **Chim** (`BirdMotion`): nhảy cóc 2 chân; đầu giật từng nhịp; vỗ cánh bay (đập xuống nhanh, nâng lên chậm, đầu cánh trễ nhịp); mổ; đập cánh; phóng lông; bão cánh;
  lao móng; hót; xòe cánh chắn; rỉa lông; ngủ xù lông.
- **Rắn** (`SnakeMotion`): trườn = sóng chạy dọc đốt sống (duỗi bớt chữ S lúc nghỉ); ngẩng hổ mang; rụt chữ S rồi phóng; siết; phun; nhìn hóa đá; cuộn tròn thủ / ngủ.
- **Rồng** (`DragonMotion`): đi nặng nề, chạy kiệu, cánh màng xếp / xòe / vỗ chậm mạnh; bay lượn; hít vào rồi phun; chồm gầm xòe cánh; đập cánh; quất đuôi;
  đứng dậy 2 chân rồi đập xuống; cánh ôm thủ; phơi nắng dang cánh.
- 7 loài chưa làm đẹp vẫn dùng hoạt cảnh Phase 19 (đã thêm dáng cho 6 kiểu tung chiêu mới: Gaze, FeatherVolley, Spit, WingStorm, Spin, Stalk).
- Hiệu ứng chiêu theo loài (`Battle/View/SkillFxSpecies.cs`): vết vuốt, vồ nổ + dấu chân, sóng gầm, phi lông vũ, nanh độc, vòng siết, ánh mắt, quét đuôi, hào quang;
  choáng theo kiểu: sao bay / hóa đá (thân xám, đứng im) / đóng băng (thân xanh băng, đứng im) / bị siết / chói mắt.

## 11. Tập tính vườn + bé tự khoe kỹ năng (Phase 20.5, `Garden/HabitService.cs` + `Garden/View/GardenHabits.cs`)

| Loài | Tập tính vườn |
|---|---|
| Mèo | đuổi bướm (khom người, lắc mông, vồ; đôi khi bướm đậu lên đầu), cào cây, đi khám phá |
| Hổ | rình mồi (bò sát đất tới chiếc lá rồi bật vồ), cào cây, đi khám phá |
| Chim | bay vòng quanh tán cây 2 vòng, bay lên đậu cành hót |
| Rắn | phơi nắng (duỗi mình chỗ xa gốc cây), cuộn tròn nghỉ dưới bóng cây |
| Rồng | bay một vòng thật cao trên vườn (phả khói), dang cánh phơi nắng, đi khám phá |
| 7 loài tạm | gần nhất: đại bàng bay vòng / đậu cành, gấu cào cây, rùa phơi nắng, chó / cáo đuổi bướm, còn lại đi khám phá |

- Chọn theo tính nết bộ não (ham chơi → đuổi bướm / bay vòng; lười → phơi nắng / cuộn nghỉ; gan dạ → rình mồi / bay cao; tò mò → khám phá), giờ (phơi nắng 8–16h30,
  bướm ban ngày), trời mưa (ít bay, không phơi nắng), sức khỏe (ngủ / ốm / mệt / đói thì thôi). Giãn cách 30 giây giữa 2 tập tính, 2 phút giữa 2 lần khoe kỹ năng.
- **Khoe kỹ năng:** bé (từ Child, đã có hệ) nói tên 1 chiêu đã mở của đúng bộ chiêu Loài × Hệ rồi tung đúng dáng chiêu: chiêu đánh gần nhắm vào chiếc lá trước mặt
  (cào lửa làm lá cháy sém...), chiêu tung xa phun / bắn lên trời; chiêu có choáng hóa đá / đóng băng chiếc lá. Lần đầu khoe ghi vào sổ kỷ niệm.
- Bạn chạm / gọi / cho ăn / dắt bé lúc đang làm thì bé thôi ngay. Bảng DEV ▸ Loài thú ▸ **Làm tập tính**, **Khoe kỹ năng**, **Tập tính ngay** (bỏ giãn cách).

## 13. Model 3D theo tiến hóa + dáng theo cách nuôi (Phase 22, `Species/ModelCatalog.cs`, `Evolution/Lifestyle.cs`, `View/ModelDress.cs`)

- Thân tự dựng (sculpt) đã tắt mặc định (`SpeciesAvatar.UseSculpt = false`). Thú dùng model 3D làm bằng Meshy, đặt ở `Resources/Pets/Species/`.
- Mỗi loài 12 model: `<Loài>_Baby`, `_Teen` (chưa có hệ, dùng chung cả loài; Child dùng model Baby, phóng to theo giai đoạn và tròn thân thêm 6%), `<Loài>_Adult_<Hệ>` × 5, `<Loài>_Ultimate_<Hệ>` × 5 (Fire, Water, Light, Steel, Shadow). Ví dụ `Cat_Adult_Fire`.
- Thiếu file thì lấy model gần nhất (`ModelCatalog.Candidates`): đúng tên → cùng hệ ở giai đoạn có hệ kia → giai đoạn chưa có hệ gần nhất (bằng nhau thì lấy giai đoạn lớn hơn) → hệ khác. Loài chưa có model nào thì mượn model Mèo (`ModelDress.BorrowCatWhenMissing`), cuối cùng mới dùng khối blueprint.
- DNA cố định áp lên mọi model: màu lông (shader `PawAI/ModelSkin` tô lại vùng lông ít bão hòa của texture, model có hệ chỉ pha 35%), cỡ đầu, độ dài chân (giữ chân chạm đất), độ tròn thân. Vùng sáng rực của texture (vệt lửa) tự phát sáng ở hệ Lửa, Ánh sáng. Màu mắt chưa đổi được: cần mắt là mesh riêng.
- **Bộ lông DNA (24/12/2026, GDD G67):** model có đủ `ModelTextures/<tên>_Coat.png`, `<tên>_Mark.png` (nướng bằng `Tools/Blender/coat_masks.py`) và `Pets/Lids/<tên>.txt` thì mặc đủ gene qua `CoatDress`: `CoatLook` ra màu + hoa văn + mắt, `MorphLook` + `ModelMorph` nắn tai, đuôi, má, mõm. Thiếu file thì về cách nhuộm 1 màu ở dòng trên.
- **Xương và da được sửa lúc nhập** (`PetModelPostprocessor`, 24/12/2026, không đụng file FBX): `LegRig` dời khớp chân về giữa ống chân, `SkinSmooth` làm mịn trọng số và trả da ức / háng về ngực / hông, `TailSkin.Fins` cho vây / lửa đuôi đi liền 1 mảnh, `SoftFlesh` thêm 5 xương thịt mềm `soft_*`. Đổi luật thì tăng `GetVersion` để Unity nhập lại.
- **Lông** (`FurCoat`, `FurShell`): chiều chải và độ dài sợi tính từ lưới, ghi vào bản sao lưới của từng bé; mắt, mũi, sừng, giáp không mọc lông.
- **2 hướng hình ảnh:** `PetStyle` (Dễ thương, Ngầu, mỗi thang 0..1) tính từ cách nuôi. Từ 0,5 thì thử file `<tên>_Cute` / `<tên>_Cool` trước file chung.
- Dáng theo cách nuôi (`LifestyleRules`): ăn = 1 điểm/bữa, vận động = 1/lượt chơi hoặc 100 m đi dạo, tập = 1/buổi tập hoặc săn. Mức gần đây giảm một nửa sau 3 ngày. Mập = ăn nhiều hơn vận động + tập; săn chắc = tập nhiều (ngực nở hơn); cỡ thân 0,9 → 1,15 theo tổng cả đời, không bao giờ nhỏ lại.
- Model ngoài cần xương tên chuẩn như mục 9 (body, waist, chest, neck, head, jaw, ear_l/r, leg_*, tail_n) + socket; gắn xương trong Blender vì auto-rig của Meshy chỉ cho người.

- **Màu theo hệ (Dec 11):** model gốc để lông nhạt (kem), chỉ sừng / vệt / chóp đuôi có màu hệ. Khi vẽ, lông = màu DNA ngả về màu hệ 30% (Adult) hoặc 40% (Ultimate); phần có màu sẵn không bị tô. DNA trượt theo hệ (`DnaDriftOn`) tắt mặc định: màu lông, màu mắt, xương trong DNA không đổi.

## 12. Công cụ

```bash
dotnet run --project Tools/SpeciesPreview -- out/species_json
```
Xuất bản vẽ JSON: 5 bộ test (Adult + Baby) + mỗi loài 1 con. Thêm `-- --doc Docs/x.md` để in lại bảng mục 8.

```bash
blender -b --factory-startup --python Tools/Blender/species_kit.py -- preview out/species_json/*.json out/species_png
```
Ảnh xem trước nhanh (Workbench). Thêm chữ `cycles` ở cuối để render đẹp (Cycles, ~8 giây / ảnh).

```bash
blender -b --factory-startup --python Tools/Blender/species_kit.py -- fbx out/species_json/tiger_fire.json out/species_fbx
```
FBX khuôn (xương = Empty đúng tên, bộ phận = mesh khối). Đã kiểm: nhập ngược FBX vào Blender, mọi xương đúng vị trí (sai số 0); bật "Apply Transform" thì lệch tới 1 m nên không dùng.
Máy Linux không có màn hình cần `libegl1 libgl1` cho Blender.

Bảng DEV ▸ **Loài thú**: đổi loài / biến thể của bé, 5 nút bộ test, thử tập tính / đòn tay chân / thế thủ, mèo dựng từ bản vẽ, bật / tắt model ngoài,
bật / tắt thân da liền, làm thử tập tính vườn / khoe kỹ năng.

**Phase 20 — thân da liền + chuyển động** (cùng code game, chỉ khác shader):

```bash
dotnet run --project Tools/SpeciesPreview -c Release -- --sculpt out/sculpt all
blender -b -P Tools/Blender/sculpt_render.py -- out/sculpt all out/sculpt_png 420 40
python3 Tools/Blender/sculpt_sheet.py out/sculpt out/sculpt_png out/bang.jpg "Tiêu đề" 5
```
`--sculpt` xuất PLY (màu đỉnh) + JSON (mắt, xương) cho 5 bộ test (Adult + Baby), 25 dạng Loài × Hệ và các kiểu lông / dòng máu lúc bé (`all`, `test`, hoặc tên 1 loài:
`cat`, `tiger`, `sparrow`, `snake`, `dragon`). Đặt `PAWAI_POSE=1` để xuất tư thế thử bọc da (soát trọng số da).

```bash
dotnet run --project Tools/SpeciesPreview -c Release -- --motion out/motion all
PAWAI_VIEW=side blender -b -P Tools/Blender/sculpt_render.py -- out/motion all out/motion_png 300 16
```
`--motion` chạy `CreatureMotion` theo kịch bản (~20 tư thế / loài: đi, chạy, rình, vồ, cào, gầm, bay, trườn, cuộn, ngủ, thủ...), bọc da bằng C# thuần như
SkinnedMeshRenderer. `PAWAI_VIEW` = `side` (nhìn ngang), `top` (từ trên — xem sóng trườn của rắn), `front` (chính diện — xem cánh chim), bỏ trống = 3/4.

Cân bằng 60 dạng: `cd Tools/BattleBalance && dotnet run -c Release -- 40 forms` (25 dạng đã làm đẹp), `forms-all` (cả 60), `forms-tune` (dò hệ số), `probe`.
Kết quả hiện tại: dạng thường thắng 48–52%, Rồng 53–57%.
