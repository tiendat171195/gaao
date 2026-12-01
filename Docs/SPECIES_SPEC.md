# PawFit — Tài liệu kỹ thuật model thú theo loài (Gen 1, Phase 19)

Tài liệu này dành cho bạn (hoặc người làm model) khi đem model đẹp làm bằng tool gen 3D vào game. Ý chính: **game đã có sẵn toàn bộ
"phần hồn" của từng loài** (cách đi, cách ăn, tập tính, đòn đánh có tay chân, giáp bám người, hiệu ứng). Model mới chỉ cần
**đúng tên xương chuẩn + đúng quy ước trục** là game tự chạy hết, không phải sửa code.

- 12 loài × 6 biến thể = 72 con, mỗi con còn khác nhau theo gene (mắt, tai, miệng, màu, hoa văn, cỡ người...).
- Hiện game dựng thú bằng khối từ **bản vẽ kỹ thuật** (`SpeciesBlueprint`, C# thuần) — đủ để chơi / test. Ảnh: `Docs/art/10_species_12_loai.jpg`, `Docs/art/11_species_5_bo_test.jpg`.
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

1. **Lấy khuôn:** mở FBX mẫu trong `Tools/Blender/species_templates/` (hoặc tự xuất cho loài / biến thể khác — mục 9). Khuôn có đúng xương + bộ phận khối đúng tỉ lệ chibi của loài.
2. **Gen model** (Meshy, Tripo, Rodin...): phong cách chibi — đầu to, mắt to tròn, thân tròn, chân ngắn, dễ thương nhưng có nét ngầu theo biến thể
   (đuôi lửa, 3 đầu, vảy thép...). Tư thế đúng mục 1 (tư thế nghỉ). Nên tách hoặc ít nhất để rời được: **2 mắt, hàm dưới / mỏ dưới, tai, đuôi, cánh**.
   Số đỉnh gợi ý ≤ 15.000 / con (điện thoại), 1 vật liệu + 1 ảnh màu 1024–2048.
3. **Ráp vào khuôn** (Blender): phóng model cho khớp khuôn — đỉnh đầu ngang `socket_head_top`, hông ngang gốc chân; mặt nhìn đúng hướng mặt của khuôn.
4. **Gắn xương:** dùng luôn các Empty của khuôn (đúng tên + vị trí) hoặc tạo Armature cùng tên / vị trí, **góc xoay 0**. Bộ phận cứng (mắt, hàm, tai, sừng, móng, cánh, khúc đuôi):
   cho làm con của xương tương ứng. Thân mềm: skin vào xương (weight). Mỗi mắt nằm dưới `eye_l` / `eye_r`, tâm mắt trùng tâm xương (để co mắt khi chớp).
5. **Xuất FBX từ Blender:** Forward **−Z**, Up **Y**, Apply Scalings **FBX All**, **không** bật "Apply Transform" (tùy chọn thử nghiệm này làm lệch xương lồng nhau — đã kiểm, xem mục 9).
   Trong Blender thú nhìn về **−Y** (mặt trước), bên phải thú là −X — đúng như khuôn.
6. **Đặt vào Unity:** `Assets/PawFit/Resources/Pets/Species/<Loài>_<biến thể>.fbx` (vd `Tiger_1.fbx` = Hổ Lửa) hoặc `<Loài>.fbx` (dùng cho mọi biến thể của loài).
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

| Loài | # | Biến thể | Hệ cố định | Độ hiếm (trong loài) | Nét đặc biệt | Màu chính / phụ / nhấn | Giới thiệu |
|---|---|---|---|---|---|---|---|
| Mèo | 0 | Mèo Nhà | theo cách tập | Thường (43,48%) | None | bảng màu loài / — / — | Mèo nhà quen thuộc, lớn lên theo cách bạn tập. |
| Mèo | 1 | Mèo Đuôi Lửa | Fire | Khá hiếm (15,22%) | FireTail, EmberMarks | #F47B3B / #FFD8A8 / #FFCF4A | Chóp đuôi luôn bập bùng 1 đốm lửa. |
| Mèo | 2 | Mèo Băng | Water | Khá hiếm (15,22%) | FrostCoat | #A9D8F0 / #F1FAFF / #6FC3E8 | Lông lấp lánh sương giá, đi tới đâu mát tới đó. |
| Mèo | 3 | Mèo Sao | Light | Hiếm (8,7%) | StarGlow | #FFF1C9 / #FFFFFF / #FFD15C | Đốm lông sáng như sao, ban đêm phát sáng nhè nhẹ. |
| Mèo | 4 | Mèo Thép | Steel | Hiếm (8,7%) | MetalPlates, MetalClaws | #9DA9B5 / #D8DEE4 / #5F6B78 | Móng thép, vai có tấm giáp nhỏ. |
| Mèo | 5 | Mèo Mun | Shadow | Hiếm (8,7%) | ShadowWisps, GlowEyes | #2E2A38 / #4A4458 / #B486FF | Đen tuyền, mắt tím sáng, khói bóng tối bay quanh. |
| Chó | 0 | Cún Nhà | theo cách tập | Thường (43,48%) | None | bảng màu loài / — / — | Cún nhà trung thành, lớn lên theo cách bạn tập. |
| Chó | 1 | Sói Lửa | Fire | Khá hiếm (15,22%) | FireTail, FlameMane | #C4532F / #F3C08A / #FFB23E | Bờm và đuôi rực lửa. |
| Chó | 2 | Husky Tuyết | Water | Khá hiếm (15,22%) | FrostCoat | #8FA7BF / #F4F7FA / #7FD0F5 | Mắt xanh băng, lông phủ tuyết. |
| Chó | 3 | Chó Thần Sấm | Light | Hiếm (8,7%) | LightningMarks | #F3D36B / #FFF6D6 / #FFFFFF | Vằn tia sét chạy dọc lưng. |
| Chó | 4 | Chó Giáp Thép | Steel | Hiếm (8,7%) | MetalPlates | #7F8B96 / #C7CED4 / #4C5662 | Lưng có giáp thép, rất lì đòn. |
| Chó | 5 | Sói Bóng Đêm | Shadow | Hiếm (8,7%) | ShadowWisps, GlowEyes | #2B2733 / #5A5368 / #7D5CFF | Sói đen, mắt tím, hú gọi bóng tối. |
| Hổ | 0 | Hổ Vằn | theo cách tập | Khá hiếm (39,47%) | None | bảng màu loài / — / — | Chúa sơn lâm tí hon, lớn lên theo cách bạn tập. |
| Hổ | 1 | Hổ Lửa | Fire | Hiếm (15,79%) | FireTail, EmberMarks | #F06A28 / #FFE1B8 / #2B1B12 | Vằn như than hồng, đuôi bốc lửa. |
| Hổ | 2 | Hổ Trắng | Water | Hiếm (15,79%) | FrostCoat, WhiteCoat | #F2F4F7 / #FFFFFF / #2F3440 | Lông trắng tuyết, vằn đen, hơi thở lạnh. |
| Hổ | 3 | Hổ Vàng Kim | Light | Sử thi (7,89%) | StarGlow, Halo | #F6C85A / #FFF3CF / #9C6A1A | Lông vàng óng, có vòng sáng sau đầu. |
| Hổ | 4 | Hổ Thép | Steel | Hiếm (13,16%) | MetalPlates, MetalClaws | #A57C52 / #E6D6C2 / #59626E | Vằn là những tấm thép mảnh. |
| Hổ | 5 | Hổ Đen | Shadow | Sử thi (7,89%) | ShadowWisps, GlowEyes | #2A2630 / #565063 / #FF5A5A | Hổ đen mắt đỏ, đi không một tiếng động. |
| Cáo | 0 | Cáo Đỏ | theo cách tập | Thường (47,06%) | None | bảng màu loài / — / — | Cáo lửa đỏ tinh ranh, lớn lên theo cách bạn tập. |
| Cáo | 1 | Cáo Lửa | Fire | Khá hiếm (16,47%) | FireTail | #F2582C / #FFE0C2 / #FFC247 | Đuôi xù cháy rực như ngọn đuốc. |
| Cáo | 2 | Cáo Tuyết | Water | Khá hiếm (16,47%) | FrostCoat, WhiteCoat | #EEF3F8 / #FFFFFF / #8DC9EB | Trắng muốt như tuyết đầu mùa. |
| Cáo | 3 | Cáo Ánh Trăng | Light | Hiếm (9,41%) | StarGlow | #F1E6C8 / #FFFDF3 / #BBA4FF | Lông ánh bạc như trăng rằm. |
| Cáo | 4 | Cáo Bóng | Shadow | Hiếm (9,41%) | ShadowWisps, GlowEyes | #35304A / #5E5675 / #A88BFF | Lẩn vào bóng tối như làn khói. |
| Cáo | 5 | Cửu Vĩ Hồ | Fire | Huyền thoại (1,18%) | FireTail, Halo, NineTails | #FFF4E8 / #FFFFFF / #FF6B4A | Hồ ly 9 đuôi trong truyền thuyết. |
| Thỏ | 0 | Thỏ Bông | theo cách tập | Thường (45,45%) | None | bảng màu loài / — / — | Cục bông biết nhảy, lớn lên theo cách bạn tập. |
| Thỏ | 1 | Thỏ Lửa | Fire | Khá hiếm (15,91%) | EmberMarks | #F49A6A / #FFE6D3 / #FF7043 | Chóp tai như than hồng. |
| Thỏ | 2 | Thỏ Tuyết | Water | Khá hiếm (15,91%) | FrostCoat | #E6F2FA / #FFFFFF / #7EC8E3 | Lông mịn như tuyết, mắt xanh nước. |
| Thỏ | 3 | Thỏ Kỳ Lân | Light | Sử thi (4,55%) | StarGlow, UnicornHorn | #FFF7FB / #FFFFFF / #F7B6E0 | 1 sừng kỳ lân lấp lánh giữa trán. |
| Thỏ | 4 | Thỏ Trăng | Shadow | Hiếm (9,09%) | StarGlow, GlowEyes | #3B3A56 / #6C6A8E / #FFE38A | Thỏ ngọc cung trăng, lông màu đêm. |
| Thỏ | 5 | Thỏ Thép | Steel | Hiếm (9,09%) | MetalPlates | #A7AFB8 / #DDE2E7 / #5C6672 | Tai thép, đá hậu như búa. |
| Gấu | 0 | Gấu Nâu | theo cách tập | Khá hiếm (40%) | None | bảng màu loài / — / — | Gấu con mũm mĩm, lớn lên theo cách bạn tập. |
| Gấu | 1 | Gấu Trúc | Light | Hiếm (13,33%) | Panda | #F5F3EF / #FFFFFF / #262326 | Hiền khô, ăn tre cả ngày. |
| Gấu | 2 | Gấu Lửa | Fire | Hiếm (13,33%) | FlameMane, EmberMarks | #9B3E22 / #F2B47A / #FF8A3D | Bờm lửa trên vai. |
| Gấu | 3 | Gấu Bắc Cực | Water | Hiếm (13,33%) | FrostCoat, WhiteCoat | #F3F6F8 / #FFFFFF / #7CC6E8 | Trắng tinh, bơi giỏi. |
| Gấu | 4 | Gấu Giáp Thép | Steel | Hiếm (13,33%) | MetalPlates, MetalClaws | #6E6258 / #B8ADA2 / #56606B | Giáp thép dày cộp trên lưng. |
| Gấu | 5 | Gấu Bóng Đêm | Shadow | Sử thi (6,67%) | ShadowWisps, GlowEyes | #232026 / #4B4552 / #C77DFF | Gấu đen khổng lồ trong đêm. |
| Gà | 0 | Gà Ta | theo cách tập | Thường (45,45%) | None | bảng màu loài / — / — | Gà vườn chăm chỉ, lớn lên theo cách bạn tập. |
| Gà | 1 | Gà Chọi Lửa | Fire | Khá hiếm (15,91%) | FireTail, FlameMane | #D2452B / #F3A65A / #FFD24A | Mào và đuôi bốc lửa, máu chiến. |
| Gà | 2 | Gà Phượng | Light | Sử thi (4,55%) | Halo, Phoenix | #FFC94A / #FFF0C2 / #FF5A36 | Lông đuôi dài như phượng hoàng. |
| Gà | 3 | Gà Ác | Shadow | Hiếm (9,09%) | GlowEyes, Silkie | #2C2A30 / #4A4652 / #6FE3FF | Lông xù bông đen tuyền. |
| Gà | 4 | Gà Cựa Thép | Steel | Hiếm (9,09%) | MetalClaws | #C7CCD1 / #EEF1F4 / #59626E | Cựa thép sáng loáng. |
| Gà | 5 | Gà Nước | Water | Khá hiếm (15,91%) | WaterFins | #6BB8E8 / #E6F6FF / #2F7FB8 | Mào như vây cá, thích tắm. |
| Chim | 0 | Chim Sẻ | theo cách tập | Thường (40,82%) | None | bảng màu loài / — / — | Chim nhỏ líu lo, lớn lên theo cách bạn tập. |
| Chim | 1 | Chim Lửa | Fire | Khá hiếm (14,29%) | FlameWings | #F2643A / #FFD2A8 / #FFC247 | Đầu cánh như tàn lửa. |
| Chim | 2 | Bói Cá | Water | Khá hiếm (14,29%) | WaterFins | #2E9BD6 / #F59B4C / #FFFFFF | Xanh biếc, lao xuống nước như tên bắn. |
| Chim | 3 | Vàng Anh | Light | Khá hiếm (14,29%) | StarGlow | #F7C843 / #FFF1B8 / #2B2B2B | Vàng rực, hót hay nhất vườn. |
| Chim | 4 | Chim Thép | Steel | Hiếm (8,16%) | MetalPlates | #93A0AD / #D5DCE2 / #4B5562 | Lông cánh như lá thép mỏng. |
| Chim | 5 | Chim Đêm | Shadow | Hiếm (8,16%) | ShadowWisps, GlowEyes | #2E2C44 / #55507A / #9AE6FF | Bay trong đêm không tiếng động. |
| Đại bàng | 0 | Đại Bàng Nâu | theo cách tập | Hiếm (41,67%) | None | bảng màu loài / #F4F1EC / #F2C94C | Đầu trắng mỏ vàng, lớn lên theo cách bạn tập. |
| Đại bàng | 1 | Đại Bàng Lửa | Fire | Hiếm (16,67%) | FlameWings | #B8442A / #FFD9B0 / #FFB238 | Cánh rực lửa như phượng. |
| Đại bàng | 2 | Đại Bàng Tuyết | Water | Hiếm (16,67%) | FrostCoat, WhiteCoat | #E9EEF3 / #FFFFFF / #78B9E3 | Trắng như núi tuyết. |
| Đại bàng | 3 | Đại Bàng Sấm | Light | Sử thi (8,33%) | LightningMarks, GlowEyes | #3B4A6B / #E9F0FF / #FFE45C | Vỗ cánh là sấm chớp. |
| Đại bàng | 4 | Đại Bàng Thép | Steel | Hiếm (13,89%) | MetalPlates, MetalClaws | #6F7882 / #D3D9DF / #F2C94C | Lông cánh như lưỡi dao thép. |
| Đại bàng | 5 | Tam Đầu Ưng | Shadow | Huyền thoại (2,78%) | ShadowWisps, GlowEyes, ThreeHeads | #2F2838 / #E8E2F0 / #FF4D6D | Đại bàng 3 đầu huyền thoại: mỗi lần mổ là 3 nhát. **Đánh riêng:** 3 nhát (×1,08), bổ ×1,2, 10% Bleed |
| Rắn | 0 | Rắn Lục | theo cách tập | Khá hiếm (38,96%) | None | bảng màu loài / — / — | Rắn nhỏ hiền lành, lớn lên theo cách bạn tập. |
| Rắn | 1 | Hổ Mang Lửa | Fire | Hiếm (12,99%) | EmberMarks, CobraHood | #C9472B / #F6C38A / #FFD24A | Bành mang rực lửa. |
| Rắn | 2 | Rắn Nước | Water | Khá hiếm (18,18%) | WaterFins | #2F8FB8 / #BDE7F5 / #E8FBFF | Bơi lặn như cá. |
| Rắn | 3 | Rắn Vàng | Light | Hiếm (12,99%) | StarGlow | #E8B93E / #FFF0B8 / #FFFFFF | Vảy vàng như kim loại quý. |
| Rắn | 4 | Rắn Độc Tím | Shadow | Hiếm (12,99%) | ShadowWisps, GlowEyes | #5B3A7A / #C49BE8 / #7CFF6B | Nọc độc cực mạnh: cắn là ngấm độc. **Đánh riêng:** 1 nhát (×1), bổ ×1, 55% Poison, 20% choáng |
| Rắn | 5 | Mãng Xà Hai Đầu | Steel | Sử thi (3,9%) | MetalPlates, TwinHeads | #3F5A3A / #C8D6A8 / #E8E8E8 | 2 đầu cùng táp, vảy cứng như thép. |
| Rùa | 0 | Rùa Xanh | theo cách tập | Khá hiếm (38,96%) | None | bảng màu loài / — / — | Chậm mà chắc, lớn lên theo cách bạn tập. |
| Rùa | 1 | Rùa Núi Lửa | Fire | Hiếm (12,99%) | LavaShell | #5A4A42 / #F2A65A / #FF5A1F | Mai nham thạch nứt đỏ. |
| Rùa | 2 | Rùa Biển | Water | Khá hiếm (18,18%) | WaterFins | #3F8C8C / #CFEDE6 / #7FD6E6 | Chân như mái chèo. |
| Rùa | 3 | Rùa Pha Lê | Light | Sử thi (6,49%) | StarGlow, CrystalShell | #BFE6E2 / #F4FFFD / #9BE7FF | Mai pha lê trong veo phát sáng. |
| Rùa | 4 | Rùa Thép | Steel | Hiếm (12,99%) | MetalPlates | #6B747D / #C6CCD2 / #3F4852 | Mai thép đinh tán. |
| Rùa | 5 | Rùa Bóng | Shadow | Hiếm (10,39%) | ShadowWisps | #2F3A36 / #5E6E66 / #8AFFC1 | Mai đen có rêu phát sáng. |
| Rồng | 0 | Rồng Lửa | Fire | Huyền thoại (22,73%) | FireTail, FlameWings | #D2402C / #FFC98A / #FFD24A | Phun lửa thiêu rụi mọi thứ. |
| Rồng | 1 | Rồng Nước | Water | Huyền thoại (22,73%) | WaterFins, Whiskers | #2F86C8 / #BFE9FF / #E8FBFF | Rồng phương Đông, gọi mưa. |
| Rồng | 2 | Rồng Vàng | Light | Huyền thoại (13,64%) | StarGlow, Halo, Whiskers | #F3C13A / #FFF3C2 / #C0392B | Rồng vàng hoàng gia, vảy sáng như nắng. |
| Rồng | 3 | Rồng Thép | Steel | Huyền thoại (18,18%) | MetalPlates, MetalClaws | #7B8794 / #D7DDE3 / #3E4955 | Vảy thép đen bóng, vuốt sắc lẹm. |
| Rồng | 4 | Rồng Bóng Đêm | Shadow | Huyền thoại (18,18%) | ShadowWisps, GlowEyes | #2A2336 / #57476E / #B266FF | Cánh như màn đêm, mắt tím rực. |
| Rồng | 5 | Song Long | Light | Huyền thoại (4,55%) | Halo, TwinHeads | #3A6B4A / #E7D9A8 / #FF6B3D | Rồng 2 đầu: 1 đầu phun, 1 đầu cắn. |
<!-- HẾT BẢNG LOÀI -->

## 9. Công cụ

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

Bảng DEV ▸ **Loài thú**: đổi loài / biến thể của bé, 5 nút bộ test, thử tập tính / đòn tay chân / thế thủ, mèo dựng từ bản vẽ, bật / tắt model ngoài.
