# PawAI — Plan gen model 3D: bản Launch gọn, rồi roll out dần

Dat chốt (11/12/2026): **giảm số model để ra app hoàn chỉnh, đẹp sớm**, sau đó roll out dần các model khác. Kết hợp model Meshy với bản dựng bằng code.

- **Launch (15 model):** Mèo từ lúc nở tới Adult (7 model) + 8 món vườn mà người chơi thấy ngay buổi đầu và bản code trông lệch nhất khi đứng cạnh mèo Meshy.
  Mọi thứ khác vẫn dùng bản code; code nhân 1 model thành nhiều biến thể (cỡ, xoay, màu) nên rừng cây, bụi, đá không cần thêm model.
- **Đợt 1:** 5 Ultimate (thiếu thì game dùng tạm model Adult cùng hệ) + 10 món vườn còn lại để đủ mỗi nhóm 1 kiểu.
- **Đợt 2:** model cho skill (chỉ phần cứng: gai thép, lưỡi xoay, lăng kính, giáp).
- **Đợt 3 trở đi:** thêm kiểu cho vườn, loài khác, quái săn, bản đồ đi dạo.

Mỗi model có: tên file game đọc, mức Meshy + credit, ngân sách tam giác, phần prompt Gemini riêng.
Nguồn: `Docs/GDD.md`, `Docs/SPECIES_SPEC.md` mục 13, `Docs/GARDEN_SPEC.md`, `Docs/MODEL_SPEC.md`, code `ModelCatalog`, `SceneryCatalog`,
`PropCatalog`, `GardenBuilder`, `FormSkills`, `SkillFx`, `HuntFx`, `SpeciesArmor`.

---

## Thay đổi so với bản plan trước (cho người viết bộ nạp)

- **Không đổi tên file nào.** Chỉ đổi đợt gen: "Phase 1" cũ tách thành **Launch** + **Đợt 1** + một phần **Đợt 3**; "Phase 2" cũ là **Đợt 2**; "Phase 3" cũ gộp vào **Đợt 3**.
- Chuyển từ Phase 1 cũ sang Đợt 3: `Tree_Apple`, `Rock_Medium`, `Plant_Reeds`, `Toy_Ball` (bản code của chúng đứng cạnh model Meshy vẫn ổn, hoặc mượn được model khác).
- **Cần thêm code (0 credit) cho bản Launch:** ô cảnh vật chưa có file thì **mượn model cùng nhóm** đã có, đổi cỡ / xoay / màu theo hạt giống của món:
  `Tree_Apple`, `Tree_Birch`, `Tree_Cherry`, `Tree_Willow` → `Tree_Oak` (cây táo gắn thêm quả bằng code, anh đào ngả hồng, bạch dương thân sáng);
  `Rock_Medium` → `Rock_Large` thu nhỏ, dẹt; `Bush_Flower` → `Bush_Round` gắn hoa bằng code. Có file riêng của ô thì dùng file riêng.
  Hiện `SceneryModels` chỉ đọc đúng tên ô và `_2`..`_4`, chưa có bước mượn này.
- `Prop_Porridge` thiếu → dùng `Prop_DishBowl` tô trắng (bộ nạp đã làm, mục 1.1).
- Tên model skill (Đợt 2, đề xuất thư mục `Resources/Battle/Fx/`): `Fx_SteelSpike`, `Fx_SteelBlade`, `Fx_Prism`,
  `Armor_Plate_Back`, `Armor_Plate_Small`, `Armor_Helmet`. Sau này: `Fx_Meteor`, `Fx_SteelHammer`, `Fx_SteelDart`.

---

## 0. Tóm tắt

| Đợt | Nội dung | Số model | Credit gốc | Có dự phòng gen lại | Tháng Pro |
|---|---|---|---|---|---|
| **Launch** | Mèo Baby, Teen, 5 Adult + 8 món vườn lõi | **15** | **445** | **~750** | **vừa tháng 1** (dư ~250 làm trước Đợt 1) |
| Đợt 1 | 5 Ultimate + 10 món vườn (quầy, hòm thư, bù nhìn, cổng, dâu, cà rốt, bát, bánh, nơ, mũ len) | 15 | 395 | ~640 | tháng 2 |
| Đợt 2 | Model skill của Mèo | 6 | 120 | ~160 | tháng 2 |
| Đợt 3 | Thêm kiểu cho vườn | 28 | 630 | ~820 | tháng 3 |
| Về sau | Mỗi loài mới (12–15 model) | 12–15 / loài | ~420–480 / loài | ~850–900 / loài | ~1 tháng / loài |
| Về sau | Trứng, bia mộ, quái săn, trùm, bản đồ đi dạo | ~47 | ~1.390 | — | khi cần |

- Gói Meshy Pro ~1.000 credit / tháng, reset 00:00 UTC ngày 1, không cộng dồn. **Launch gọn trong 1 tháng kể cả khi phải gen lại**;
  Launch + Đợt 1 + Đợt 2 xong trong 2 tháng.
- Ultimate để Đợt 1 vì lý do hình và credit: thiếu file thì game tự dùng model Adult cùng hệ, tô đậm màu hệ hơn (`ModelCatalog.Candidates`),
  không lỗi, chỉ chưa có dáng mới; để vào Launch thì Launch lên 620 credit gốc, ~1.100 có dự phòng, vượt 1 tháng Pro.
- **Nhịp game mới (Dat chốt 11/12):** Child trong 3 ngày đầu, Teen từ D3, Adult từ D7, Ultimate từ D15; chăm sóc, cho ăn, đánh quái tốt thì nhanh hơn.
  Vì vậy **Đợt 1 phải ra trong ~2 tuần sau Launch, 5 Ultimate làm đầu tiên** (dùng phần credit dư tháng 1). Nếu người chơi hay lên Ultimate trước D10
  thì đưa 5 Ultimate vào Launch (chấp nhận tràn sang tháng 2).
- Mua Pro giữa tháng thì credit tháng đó hết hạn ngày 1 tháng sau: dùng hết trước khi reset.
- Dự phòng: thú ×2 (thường phải gen 2–3 lần mới đẹp), đồ vật ×1,3.

---

## 1. Game nhận model ở đâu (kiểm trong code)

| Nhóm | Game đã nạp model ngoài? | Chỗ đặt file |
|---|---|---|
| Thú (12 file / loài) | **Có** (`SpeciesModel.ExternalFolder`, `ModelCatalog`) | `Assets/PawAI/Resources/Pets/Species/Cat_<Giai đoạn>[_<Hệ>].fbx` |
| 26 ô cảnh vật vườn | **Có** (`SceneryUnity`, `SceneryCatalog`) | `Assets/PawAI/Resources/Garden/Models/<Tên ô>.fbx` |
| 34 ô đồ vật: khu chơi, đồ ăn, đồ chơi, phụ kiện, trang trí | **Có** (`PropCatalog`, `PropModels`) | `Assets/PawAI/Resources/Garden/Props/<Tên ô>.fbx` |
| Trứng, bia mộ | **Chưa**: dựng bằng khối trong code (đợt về sau) | — |
| Model skill, mảnh giáp | **Chưa**: khối hộp + hạt sáng trong `SkillFx`, `HuntFx`, `SpeciesArmor` | đề xuất `Resources/Battle/Fx/<Tên>.fbx` |
| Quái săn, điểm mốc đi dạo, bạn nhỏ | **Chưa** | — |

Món thuộc nhóm "Chưa" cần bộ nạp (không tốn credit): có file thì thay khối code, không có thì giữ bản code, như cách làm cảnh vật.

### 1.1. Bộ nạp đồ vật (`Garden/Props`)

- **Tên file** = tên ô trong bảng các đợt (`Zone_Bed.fbx`, `Prop_Apple.fbx`…). Thêm kiểu khác cho cùng ô: `<Tên>_2` … `<Tên>_4`
  (luống, khay quả, đồ ăn bay ra chọn kiểu theo vị trí). Không có file → giữ bản code, nhìn như cũ.
- **Trục:** Y lên, mặt trước của món hướng +Z trong Unity (đúng như GLB của Meshy; trong Blender là −Y). Không cần chỉnh cỡ, gốc hay hướng:
  game co đều theo số đo của ô, đặt đáy chạm đất (quả, đồ ăn, nơ, khăn, bóng đặt gốc ở tâm), quay đồ trong vườn 180° cho mặt trước nhìn camera,
  xoay thêm 90° nếu món dài nằm sai trục (quầy, cổng, ghế, đèn lồng, cổng hoa dài theo X; luống dài theo Z). Phụ kiện giữ +Z = hướng mặt bé.
- **Collider bỏ hết khỏi file**, game tự đặt hộp va chạm theo khung model (để NavMesh vẫn đúng).
- **Phần chuyển động** (tên object trong file, đuôi `.001` của Blender vẫn nhận): `Flag` ở `Mailbox` (gốc ở bản lề; thiếu thì game gắn cờ code),
  `Blades` ở `Decor_Windmill` (gốc ở trục), `Lantern0..2` ở `Decor_Lanterns` (con `Bulb` để sáng ban đêm), `Lure` ở `Toy_FeatherWand`,
  `Crank` ở `Toy_BubbleMachine` (gốc ở trục quay).
- **Phần tô màu:** object hoặc material có chữ `Tint` được game tô (áo `Dummy_0` theo màu từng bù nhìn, phần trên `Prop_DishBowl` theo món,
  đất `FarmBed` khi tưới). Không có `Tint` thì game tô nhẹ cả model.
- `Dummy_1`, `Dummy_2` có file riêng thì dùng; thiếu một trong hai thì cả 3 bù nhìn dùng `Dummy_0` tô 3 màu. `Prop_Porridge` thiếu → dùng
  `Prop_DishBowl` tô trắng. Quầy hàng, biển phiêu lưu có model thì chữ trên biển lấy từ model.
- **Bảng DEV ▸ Vườn 3D** liệt kê từng file đã nạp: số tam giác, cỡ đo, lời nhận xét (lệch đơn vị, nằm sai trục, quá ngân sách 1,5 lần,
  thiếu phần chuyển động). Nút "Model ngoài cảnh" tắt / bật cả cảnh vật lẫn đồ vật để so bản code.

**Giữ bằng code, không gen:** địa hình, mặt nước, hồ, suối, bầu trời, mây, nền sân tập, ụ kho báu, cây rau đang lớn trên luống, hiệu ứng lửa / nước /
ánh sáng / bóng tối. Thêm 8 ô cảnh vật có ngân sách quá nhỏ cho model AI (giảm xuống ≤ 150 tam giác thì thành cục, bản code đẹp hơn):
`FarTree_Broadleaf`, `FarTree_Pine`, `Rock_Small`, `Stone_Step`, `Flower_*` (5 ô), `Plant_LilyPad`, `Fence_Post`, `Fence_Rails`.

**Trộn model Meshy với bản code:** cả hai được đổi sang cùng vật liệu, shader của game nên ánh sáng, gió lay giống nhau. Chỗ dễ lệch nhất là
cây Meshy đứng cạnh cây code: vì vậy ở bản Launch các ô cây chưa có file mượn `Tree_Oak` / `Tree_Pine` (xem "Cần thêm code" ở đầu tài liệu).

---

## 2. Cách làm 1 model (chung)

1. **Gemini (Nano Banana):** ghép **prompt khung** (mục 3) + phần riêng của model. Xin thêm ảnh **nhìn ngang** và **nhìn sau** cùng con / món đó
   (Meshy *Multi-Image to 3D* cùng giá, model đúng hơn). 0 credit.
2. **Meshy ▸ Image to 3D:**

   | Loại | Model Meshy | Texture | Credit | Ghi chú |
   |---|---|---|---|---|
   | Thú | Meshy 7.1 / 7.5 (Pro mặc định Ultra 2K) | bật, 2K | 25 + 10 = **35** | Topology Triangle, polycount ~30.000 (Blender giảm sau) |
   | Đồ lớn (cây, nhà, quầy, cổng, trang trí) | Meshy 6 | bật, 2K | 20 + 10 = **30** | |
   | Đồ nhỏ (bụi, đá, quả, đồ chơi, phụ kiện, model skill) | Meshy 6 Lite | bật | 10 + 10 = **20** | món nào Lite xấu quá thì lên Meshy 6 (+10) |

   **Không dùng** Remesh, Rig, Animation của Meshy (trang trợ giúp ghi 5 / 5 / 3 credit, auto-rig chỉ cho người). Giảm tam giác + gắn xương làm bằng Blender, 0 credit.
3. **Tải GLB** (kèm texture) ▸ gửi qua chat, đặt tên đúng cột "Tên file".
4. **Mình xử lý:** thú qua `Tools/Blender/meshy_rig.py --stage <Giai đoạn>` (14.000 tam giác, xương chuẩn, socket); cảnh vật qua
   `garden_slots.py fit`; đồ vật chỉ cần đổi GLB sang FBX, bộ nạp `Garden/Props` tự khớp (mục 1.1). Gửi ảnh trong game để duyệt.

Giá theo trang credit của Meshy (cập nhật 9/12/2026); Meshy ghi "chỉ để tham khảo", xem số credit hiện trên web trước khi bấm.

---

## 3. Prompt khung Gemini (dùng chung, giữ nguyên chữ để cả bộ đồng bộ)

**Thú (Mèo)** — thay `{PHẦN RIÊNG}`:

```text
Cute but cool chibi fantasy cat for a 3D mobile pet game, quadruped, big round head, large expressive eyes,
soft plush-toy fur, plain pale cream fur with no stripes and no spots, only the element features are colored,
{PHẦN RIÊNG},
full body, single character, standing neutral pose on all four legs, legs clearly separated, head looking forward,
tail slightly raised and not touching the body, front three-quarter view, plain white background, soft even lighting,
no shadow, 3D render style, no floating objects, no particles, no effects detached from the body, no ground, no text
```

- Mọi chi tiết hệ (lửa, vây, hào quang, giáp, sương) phải **dính vào thân**: Meshy dựng vật bay lơ lửng thành cục rời, gắn xương hỏng.
- Lông để kem trơn: game tô màu DNA + ngả về màu hệ 30% (Adult) / 40% (Ultimate). Sừng, vệt sáng, giáp giữ màu hệ.

**Đồ vật + cảnh vật + model skill** — thay `{MÓN}`:

```text
game-ready 3D asset for a cozy 3D mobile pet game, stylized realistic, natural soft colors, chunky clean readable silhouette
that reads well from a high camera, {MÓN}, single object, no ground plane, no base, no floating parts, centered,
front three-quarter view, plain white background, soft even lighting, no baked lighting, no shadows painted on, no text
```

- Món xoay ngẫu nhiên trong vườn (cây, bụi, đá): thêm `full and finished on all sides`.
- Nhà, quầy, cổng: thêm `seen from the front, door clearly visible` (lệnh `fit` cần mặt trước).
- Model skill + giáp: thêm `plain neutral grey metal, no glow` (game tô màu hệ + phát sáng bằng shader).

---

## 4. Bản Launch (15 model, 445 credit gốc, ~750 có dự phòng)

Chọn theo 2 câu hỏi: **người chơi thấy nó ngay buổi đầu không**, và **bản code của nó đứng cạnh mèo Meshy có trông lệch không**.
Món to, ở gần mèo, hay lặp nhiều thì làm model; món nhỏ, ở xa, hình đơn giản (quả bóng, quả dâu, đá nhỏ) thì bản code vẫn ổn.

### 4.1. Mèo (7 model, 245 credit)

Bé mới nở là Baby, Child dùng chung model Baby, rồi Teen, Adult (nhịp mới: Child trong 3 ngày đầu, Teen từ D3, Adult từ D7, Ultimate từ D15, nhanh hơn khi chăm tốt).
Hệ do cách nuôi + tập quyết định lúc lên Adult nên cần đủ 5 Adult ngay từ Launch. Concept 12 giai đoạn Mèo Dat đã làm xong trên Gemini.
Làm theo thứ tự bảng: `Cat_Teen` trước để thử cả đường ống (rig, shader lông kem, glow).

| # | Model | Tên file / ô | Meshy | Credit | Tam giác | Phần riêng prompt |
|---|---|---|---|---|---|---|
| 1 | Mèo Teen | `Cat_Teen` | 7.x + tex | 35 (0 nếu tải bản đã dựng để thử) | ≤ 15.000 | `teen stage, growing body, medium legs, small horn buds starting to show, slightly lankier than a kitten` |
| 2 | Mèo Baby (+ Child) | `Cat_Baby` | 7.x + tex | 35 | ≤ 15.000 | `baby stage, very big round head, tiny round body, short stubby legs, no horns, extra fluffy, kitten` |
| 3 | Mèo Hỏa Ngục (Adult Lửa) | `Cat_Adult_Fire` | 7.x + tex | 35 | ≤ 15.000 | `FIRE element adult, balanced body, long legs, two curved black horns with glowing orange tips, glowing ember stripes along the back, ember-orange tail tip` |
| 4 | Mèo Thủy Nguyệt | `Cat_Adult_Water` | 7.x + tex | 35 | ≤ 15.000 | `WATER element adult, low long otter-like body, fin-shaped ears, fin tail, short sleek glossy fur, glowing blue spots on the back` |
| 5 | Mèo Thánh Quang | `Cat_Adult_Light` | 7.x + tex | 35 | ≤ 15.000 | `LIGHT element adult, tall elegant slim legs, very fluffy fur, one golden glowing horn on the forehead, golden glowing fur tips on ears and tail` |
| 6 | Mèo Thiết Trảo | `Cat_Adult_Steel` | 7.x + tex | 35 | ≤ 15.000 | `STEEL element adult, stocky sturdy body, thick legs, silver armor plates fitted on the back and shoulders, two short metal horns, round ears` |
| 7 | Mèo Dạ Ảnh | `Cat_Adult_Shadow` | 7.x + tex | 35 | ≤ 15.000 | `SHADOW element adult, slender long body, glowing purple stripes on the back, three long dark horns, glowing red eyes` |

`Cat_Teen` đã dựng trên web ở gói Free nên là CC BY 4.0 (dùng thương mại được, phải ghi công Meshy): dùng để thử, bản phát hành dựng lại trên Pro (35).

### 4.2. Vườn lõi (8 model, 200 credit)

Thứ camera vườn thấy mỗi lần mở game và mèo chạm vào trong buổi đầu: chòi ăn, ổ ngủ, khay táo, quả táo khi cho ăn; cây, bụi, đá lặp nhiều nhất.
Chỉ 1 cây lá rộng + 1 cây thông, 1 bụi, 1 đá: code nhân ra cả vườn (xem "Cần thêm code" ở đầu tài liệu).

| # | Model | Tên file / ô | Meshy | Credit | Tam giác | Phần riêng prompt |
|---|---|---|---|---|---|---|
| 8 | Nhà gỗ chòi ăn | `House_FoodHut` (ô) | 6 + tex | 30 | ≤ 6.000 | `a cozy small wooden cottage with a tiled roof, front door, small window, chimney, seen from the front, door clearly visible` |
| 9 | Ổ ngủ ★ | `Zone_Bed` | 6 + tex | 30 | ≤ 3.000 | `a big round soft pet bed cushion, about 2.5 meters wide, plush fabric with a thick rim` |
| 10 | Khay đồ ăn ★ | `FoodTray` | 6 Lite + tex | 20 | ≤ 1.500 | `a round wooden food tray about 1 meter wide with a few red apples on it` |
| 11 | Quả táo ★ | `Prop_Apple` | 6 Lite + tex | 20 | ≤ 800 | `a single shiny red apple with a small leaf on the stem` |
| 12 | Cây sồi (8 cây) | `Tree_Oak` (ô) | 6 + tex | 30 | ≤ 5.000 | `a single broad oak tree, thick gnarled trunk, wide rounded canopy of leaf clusters, full and finished on all sides` |
| 13 | Cây thông (9 cây) | `Tree_Pine` (ô) | 6 + tex | 30 | ≤ 4.000 | `a lush pine tree, layered conical branches, straight brown trunk, full and finished on all sides` |
| 14 | Bụi lá tròn (43 bụi) | `Bush_Round` (ô) | 6 Lite + tex | 20 | ≤ 400 | `a round leafy garden shrub, full and finished on all sides` |
| 15 | Đá lớn (35 hòn, cả bờ hồ) | `Rock_Large` (ô) | 6 Lite + tex | 20 | ≤ 600 | `a natural mossy grey boulder, full and finished on all sides` |

### 4.3. Ở bản Launch vẫn dùng bản code

Trứng (hình bầu dục đơn giản), quầy hàng, hòm thư, bù nhìn, cổng đấu trường, lau sậy, trái cây trên luống, bát món nấu, bánh, phụ kiện, đồ chơi,
trang trí, cùng mọi thứ ở mục "Giữ bằng code" (địa hình, hồ, trời, hiệu ứng chiêu). Các cây, bụi, đá khác mượn model Launch như trên.
Bật / tắt nút "Model ngoài cảnh" ở bảng DEV ▸ Vườn 3D để so: món nào trông lệch quá thì đưa lên đầu Đợt 1.

Cỡ chuẩn, gốc, trục của ô cảnh vật: `GARDEN_SPEC.md` mục 2. Đồ vật: mục 1.1.

---

## 5. Đợt 1 — Ultimate + đủ mỗi nhóm vườn 1 kiểu (15 model, 395 credit)

Ultimate = Adult + nét "xịn" hơn, to hơn 8%. Ultimate từ D15 (sớm hơn nếu chăm tốt), nên Đợt 1 ra trong ~2 tuần sau Launch và làm 5 Ultimate trước.

| # | Model | Tên file / ô | Meshy | Credit | Tam giác | Phần riêng prompt |
|---|---|---|---|---|---|---|
| 16 | Hỏa Ngục tối thượng | `Cat_Ultimate_Fire` | 7.x + tex | 35 | ≤ 15.000 | `ultimate FIRE form, majestic and larger, long legs, a short flame-shaped mane attached around the neck, two large curved black horns with glowing tips, glowing ember stripes, flame-shaped tail tip attached to the tail` |
| 17 | Thủy Nguyệt tối thượng | `Cat_Ultimate_Water` | 7.x + tex | 35 | ≤ 15.000 | `ultimate WATER form, majestic, long otter-like body, large fin ears, flowing fin tail, a crescent-moon crest attached on the forehead, glowing blue spots` |
| 18 | Thánh Quang tối thượng | `Cat_Ultimate_Light` | 7.x + tex | 35 | ≤ 15.000 | `ultimate LIGHT form, tall and regal, very fluffy fur, one long golden glowing horn, small feathered golden wings folded against the back, golden fur tips` |
| 19 | Thiết Trảo tối thượng | `Cat_Ultimate_Steel` | 7.x + tex | 35 | ≤ 15.000 | `ultimate STEEL form, heavy and sturdy, full silver armor plates fitted on back, shoulders and legs, metal helmet plate on the forehead, two thick metal horns, round ears` |
| 20 | Dạ Ảnh tối thượng | `Cat_Ultimate_Shadow` | 7.x + tex | 35 | ≤ 15.000 | `ultimate SHADOW form, slender and elegant, three long dark horns with glowing purple tips, glowing purple stripes, wispy dark fur tufts on the shoulders attached to the body, glowing red eyes` |

| # | Model | Tên file / ô | Meshy | Credit | Tam giác | Phần riêng prompt |
|---|---|---|---|---|---|---|
| 21 | Quầy hàng ★ | `Zone_Shop` | 6 + tex | 30 | ≤ 6.000 | `a small wooden market stall with a striped cloth awning and a counter, seen from the front` |
| 22 | Hòm thư ★ | `Mailbox` | 6 Lite + tex | 20 | ≤ 1.500 | `a cute wooden mailbox on a post, about 1.2 meters tall, rounded red lid` |
| 23 | Hình nộm ★ (Dễ / Thường / Khó dùng chung, code đổi màu xanh / vàng / đỏ) | `Dummy_0` (`_1`, `_2` cùng mesh) | 6 Lite + tex | 20 | ≤ 3.000 | `a straw training dummy on a wooden post, about 2 meters tall, cloth wrapped body, neutral beige` |
| 24 | Cổng đấu trường ★ | `ArenaGate` | 6 + tex | 30 | ≤ 3.000 | `a wooden arena gate with two pillars about 2.4 meters tall, a crossbeam with banners, seen from the front` |
| 25 | Dâu tây ★ | `Prop_Strawberry` | 6 Lite + tex | 20 | ≤ 800 | `a single plump red strawberry with green leaves` |
| 26 | Cà rốt ★ | `Prop_Carrot` | 6 Lite + tex | 20 | ≤ 800 | `a single orange carrot with leafy green top` |
| 27 | Bát món nấu ★ (10 món + cháo dùng chung, code tô màu phần trên) | `Prop_DishBowl` | 6 Lite + tex | 20 | ≤ 1.000 | `a wooden bowl filled with a smooth colorful stew, no steam` |
| 28 | Bánh thưởng ★ | `Prop_Treat` | 6 Lite + tex | 20 | ≤ 800 | `a fish-shaped cookie pet treat` |
| 29 | Nơ ★ | `Acc_Bow` | 6 Lite + tex | 20 | ≤ 1.500 | `a pink satin hair bow` |
| 30 | Mũ len ★ | `Acc_Beanie` | 6 Lite + tex | 20 | ≤ 1.500 | `a knitted beanie hat with a pompom on top, empty, no head inside` |

- Dâu tây + cà rốt là 2 hạt tặng khi mở vườn rau; nơ (80 Coin), mũ len (120) mua được sớm nhất. Phụ kiện dựng cho đầu bán kính 1 m, gắn `socket_head_top`.
- Bù nhìn: 1 model `Dummy_0`, code tô 3 màu Dễ / Thường / Khó. Bát `Prop_DishBowl`: 10 món + cháo dùng chung, code tô phần `Tint` theo món.

---

## 6. Đợt 2 — Model cho skill của Mèo (6 model, 120 credit)

### 6.1. Skill Mèo đang vẽ thế nào (soát `FormSkills`, `SkillFx`, `HuntFx`, `SpeciesArmor`)

| Hệ | Chiêu (kiểu hình) | Đang vẽ bằng | Làm model? |
|---|---|---|---|
| Lửa | Vuốt Lửa (ClawSlash), Đuôi Hỏa Luân (FireTornado), Vồ Hỏa Ngục (PounceImpact), Cửu Mạng Hỏa Miêu / Hỏa Ngục Cửu Trùng (Clones) | hạt sáng, vệt vuốt; phân thân = chính model mèo | Không: lửa, lốc hợp hạt sáng hơn |
| Nước | Vuốt Bọt Nước, Trăng Nước Xoáy (WaterVortex), Mèo Lướt Sóng (WaterJet), Thủy Nguyệt Triều / Hải Nguyệt Đại Triều (Tsunami) | hạt sáng, sóng | Không |
| Ánh Sáng | Vuốt Sao Băng, **Mắt Mèo Thần (Prism)**, Thánh Quang Trảo (Pillar), Thiên Miêu Giáng Thế (Judgement), Thánh Miêu Thiên Quang (Heaven) | hạt sáng; lăng kính là 1 ngôi sao sáng | **Có: khối lăng kính** |
| Thép | Trảo Thép, **Lưỡi Thép Xoay (SpinShield)**, Vồ Thiết Trảo, **Thiết Miêu Bất Hoại (Fortress)**, **Kim Cương Bất Hoại (Citadel)** | lưỡi xoay = 4 ngôi sao sáng; gai thép mọc từ đất = **khối hộp** | **Có: lưỡi thép, gai thép** |
| Bóng Tối | Vuốt Bóng Đêm, Bóng Mèo Lượn (ShadowTornado), Cửu Ảnh Miêu (Clones), Đêm Không Trăng (BlackHole), Vĩnh Dạ (Abyss) | hạt sáng; hố đen = khối cầu + vòng sáng | Không: cầu tối + vòng sáng đã đúng ý |
| Mọi hệ | Thế thủ: Lông Lửa Dựng, Bọt Nước Ôm, Hào Quang Mèo, **Giáp Lông Thép**, Ẩn Vào Bóng; giáp bám người mọc dần theo giai đoạn | giáp = **khối hộp** gắn xương lưng, vai, đầu, chân (`SpeciesArmor`), tô màu theo hệ | **Có: 3 mảnh giáp** |

Lửa, nước, ánh sáng, bóng tối là ánh sáng và chuyển động: model cứng trông kém hơn hạt sáng. Chỉ làm model cho vật rắn: kim loại, pha lê.

### 6.2. Danh sách (Meshy 6 Lite + texture, 20 credit / món)

| # | Model | Tên file | Tam giác | Thay cho | Phần riêng prompt |
|---|---|---|---|---|---|
| 31 | Gai thép mọc từ đất | `Fx_SteelSpike` | ≤ 300 | khối hộp `SteelSpike` (Pháo đài, Thành trì thép; cả màn săn) | `a single sharp steel spike shard, tall pyramid shape with faceted edges, plain neutral grey metal, no glow` |
| 32 | Lưỡi thép xoay | `Fx_SteelBlade` | ≤ 400 | 4 ngôi sao quanh thân (Lưỡi Thép Xoay) | `a curved steel claw blade shaped like a crescent, flat and sharp, plain neutral grey metal, no glow` |
| 33 | Lăng kính | `Fx_Prism` | ≤ 300 | ngôi sao sáng trước mặt (Mắt Mèo Thần) | `a floating clear faceted crystal prism, elongated octahedron, transparent glass look` |
| 34 | Giáp lưng | `Armor_Plate_Back` | ≤ 600 | khối hộp giáp lưng | `a curved armor plate for an animal back, segmented overlapping scales, rim edge, plain neutral grey metal, no glow` |
| 35 | Giáp nhỏ (vai, ống chân) | `Armor_Plate_Small` | ≤ 300 | khối hộp giáp vai, chân | `a small rounded shoulder armor plate with a rim edge and one rivet, plain neutral grey metal, no glow` |
| 36 | Mũ giáp đầu | `Armor_Helmet` | ≤ 400 | khối hộp giáp đầu | `a small armored head cap for a cat, plate covering forehead with two ear holes, plain neutral grey metal, no glow` |

- Giáp vẫn mọc dần theo giai đoạn + tô màu hệ bằng code (Lửa đỏ cam, Nước xanh trong, Ánh Sáng vàng kim, Thép bạc, Bóng Tối tím than). Model chỉ thay **hình** mảnh giáp.
- Cần bộ nạp `Resources/Battle/Fx/` cho `SkillFx`, `HuntFx`, `SpeciesArmor` (không tốn credit).
- Dự phòng gen lại ×1,3 ≈ 160 credit.

### 6.3. Model skill cho loài sau (ghi để biết)

Chiêu theo hệ dùng chung (`ElementSkills`, loài chưa có bộ chiêu riêng): Búa thép (khối trụ + hộp), Đinh thép (vệt sáng), Thiên thạch (vệt sáng).
Khi có loài dùng tới: `Fx_SteelHammer` (30), `Fx_SteelDart` (20), `Fx_Meteor` (20) = 70 credit.

---

## 7. Đợt 3 — Thêm kiểu cho vườn (28 model, 630 credit)

Thay dần bản code / bản mượn bằng model riêng. Làm món nào trông lệch nhất trong game trước.

| # | Model | Tên file / ô | Meshy | Credit | Tam giác | Phần riêng prompt |
|---|---|---|---|---|---|---|
| 37 | Cây táo (có quả) | `Tree_Apple` (ô) | 6 + tex | 30 | ≤ 6.500 | `a small apple tree with red apples clearly visible in the canopy, short trunk, full and finished on all sides` |
| 38 | Đá vừa (35 hòn) | `Rock_Medium` (ô) | 6 Lite + tex | 20 | ≤ 400 | `a flat natural grey rock with a little moss, full and finished on all sides` |
| 39 | Lau sậy | `Plant_Reeds` (ô) | 6 Lite + tex | 20 | ≤ 300 | `a clump of cattail reeds` |
| 40 | Bóng cao su ★ | `Toy_Ball` | 6 Lite + tex | 20 | ≤ 600 | `a bouncy rubber ball with two-color stripes` |

Các món còn lại:

| Nhóm | Model (tên file) | Credit |
|---|---|---|
| Cây | `Tree_Birch`, `Tree_Cherry`, `Tree_Willow` | 3 × 30 = 90 |
| Bụi, bờ hồ, rào | `Bush_Flower`, `Plant_Mushroom`, `Fence_GatePost` | 3 × 20 = 60 |
| Trái cây | `Prop_Blueberry`, `Prop_Pumpkin` | 40 |
| Đồ bếp, thức ăn | `Prop_FruitBasket`, `Prop_CookPot`, `Prop_Porridge`, `Prop_Drink`, `Prop_Medicine` | 100 |
| Đồ chơi | `Toy_FeatherWand`, `Toy_BubbleMachine` | 40 |
| Phụ kiện | `Acc_Scarf`, `Acc_Crown` | 40 |
| Khu chơi phụ | `AdventureSign`, `NotebookStump`, `FarmBed` | 60 |
| Trang trí | `Decor_Lanterns` (30), `Decor_Bench` (20), `Decor_Windmill` (30), `Decor_FlowerArch` (30) | 110 |

Prompt phần riêng:

- `Tree_Birch`: `a slender white birch tree with black bark marks, light airy canopy, full and finished on all sides`
- `Tree_Cherry`: `a cherry blossom tree, pink blossoms, curved dark trunk, wide canopy, full and finished on all sides`
- `Tree_Willow`: `a weeping willow tree, long hanging leafy strands, full and finished on all sides`
- `Bush_Flower`: `a hydrangea bush with big blue-pink flower clusters, full and finished on all sides`
- `Plant_Mushroom`: `a cluster of three small red-cap mushrooms`
- `Fence_GatePost`: `a wooden gate post about 1.9 meters tall with a lantern fixed on top`
- `Prop_Blueberry`: `a small bunch of three blueberries on a twig with two leaves`
- `Prop_Pumpkin`: `a small round orange pumpkin with a curly stem`
- `Prop_FruitBasket`: `a woven wicker basket, empty, with a handle`
- `Prop_CookPot`: `a small round clay cooking pot with a lid, on three little feet`
- `Prop_Porridge`: `a ceramic bowl of white rice porridge with a wooden spoon`
- `Prop_Drink`: `a small glass milk bottle with a blue cap`
- `Prop_Medicine`: `a small round medicine bottle with a red cross label and a cork`
- `Toy_FeatherWand`: `a cat teaser wand: wooden stick with a short string and a bunch of colorful feathers, the string hangs and touches the feathers`
- `Toy_BubbleMachine`: `a small toy bubble machine box with a round wand opening and a fan, pastel colors`
- `Acc_Scarf`: `a knitted scarf wrapped in a ring shape as if around a neck, empty, ends hanging down`
- `Acc_Crown`: `a small golden crown with three gems`
- `AdventureSign`: `a wooden signpost with two blank arrow boards and a small backpack leaning on the post`
- `NotebookStump`: `a short tree stump with a closed leather notebook lying on top`
- `FarmBed`: `an empty rectangular raised garden bed with wooden edges and dark soil`
- `Decor_Lanterns`: `two wooden posts with a string of round paper lanterns hanging between them`
- `Decor_Bench`: `a rustic wooden garden bench`
- `Decor_Windmill`: `a small wooden garden windmill with four blades` (mình tách cánh trong Blender)
- `Decor_FlowerArch`: `a wooden garden arch covered with climbing pink roses, seen from the front`

Thêm kiểu `_2`.. `_4` cho cây, bụi, đá (cùng giá mỗi kiểu) khi muốn đỡ lặp. 10 món nấu riêng thay bát chung: 9 × 20 = 180.

---

## 8. Về sau (ghi ngắn)

| Đợt | Nội dung | Số model | Credit gốc |
|---|---|---|---|
| Loài mới | Mỗi loài mới: 12 model thú (Baby, Teen, 5 Adult, 5 Ultimate) + model skill riêng nếu có. Thứ tự gợi ý theo 4 loài đã làm đẹp trọn: Hổ, Chim, Rắn, Rồng | 12–15 / loài | 420–480 / loài |
| Trứng, bia mộ | Trứng `Prop_Egg`, bia mộ `Gravestone` (chỉ hiện khi bé mất) | 2 | 40 |
| Quái săn | Quái săn: Chất Nhờn, Dơi Rừng, Nấm Độc, Heo Rừng, Đá Rêu (cần bộ nạp + xương riêng từng dạng) | 5 | 150 |
| Trùm | 5 trùm (có thể dùng quái thường to hơn + đồ gắn thêm) | 5 | 150 |
| Đi dạo 1 | Đi dạo vùng 1 Đồi Cỏ Gió: 6 điểm mốc + Thỏ Bông | 7 | 210 |
| Đi dạo 2–5 | 4 vùng đi dạo còn lại: 24 điểm mốc + Sóc Nâu, Vịt Con, Khỉ Tuyết, Đom Đóm Pha Lê | 28 | 840 |

---

## 9. Credit theo tháng (Pro ~1.000 / tháng)

| Tháng | Làm | Credit |
|---|---|---|
| Tháng 1 | **Launch** 15 model (gốc 445, ~750 nếu phải gen lại) + phần dư làm Ultimate (cần ~2 tuần sau Launch) | ~1.000 |
| Tháng 2 | Phần còn lại Đợt 1 + Đợt 2 (~800) + đầu Đợt 3 | ~1.000 |
| Tháng 3 | Phần còn lại Đợt 3 + bắt đầu loài mới hoặc quái săn | ~1.000 |

- Credit reset ngày 1, không cộng dồn: cuối tháng còn dư thì làm trước món đợt sau, đừng để phí.
- Ảnh Gemini 0 credit: chuẩn bị sẵn concept cả đợt sau trong lúc chờ reset.

---

## 10. Checklist mỗi model trước khi gửi

- [ ] Ảnh Gemini: đứng thẳng (thú: 4 chân tách rõ, đuôi không chạm thân), nền trắng, không vật bay lơ lửng, không chữ.
- [ ] Meshy: soi 4 phía, không thủng, không dính chân, mặt rõ.
- [ ] Texture bật, tải **GLB** kèm texture, đặt tên đúng cột "Tên file".
- [ ] Gửi qua chat. Mình rig / fit, ghép game, gửi ảnh trong game để duyệt.
