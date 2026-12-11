# PawAI — Plan gen model 3D Phase 1 (chỉ loài Mèo)

Phase 1 chỉ có **loài Mèo**. Tài liệu liệt kê mọi model 3D cần gen cho bản demo chơi được, **xếp theo mức quan trọng giảm dần**:
thứ người chơi thấy trước, thấy nhiều, hoặc chặn bản demo thì làm trước. Mỗi model có: tên file game đọc, mức Meshy + credit, ngân sách tam giác,
phần prompt Gemini riêng. Cuối tài liệu là bảng credit theo tháng.

Nguồn: `Docs/GDD.md`, `Docs/SPECIES_SPEC.md` mục 13, `Docs/GARDEN_SPEC.md`, `Docs/MODEL_SPEC.md`, `Docs/AI_ART_GUIDE.md`, code `ModelCatalog`, `SceneryCatalog`, `GardenBuilder`.

---

## 0. Tóm tắt

| Mức | Nhóm | Số model | Credit gốc | Credit có dự phòng gen lại |
|---|---|---|---|---|
| **T1** | Mèo: Teen, Baby, Adult Lửa | 3 | 105 | 210 |
| **T2** | Mèo: 4 Adult còn lại | 4 | 140 | 280 |
| **T3** | Vườn lõi (thấy mỗi lần mở game) | 11 | 270 | 350 |
| **T4** | Đồ chăm bé tuần đầu: quả, món, đồ chơi, phụ kiện | 18 | 360 | 470 |
| **T5** | Mèo: 5 Ultimate | 5 | 175 | 350 |
| **T6** | Vườn phụ, sân tập, trang trí | 17 | 420 | 550 |
| **Tổng Phase 1** | | **58** | **1.470** | **≈ 2.210** |
| T7 | Ngoài Phase 1 (trứng, bia mộ, quái, bản đồ đi dạo) | ~56 | ~1.570 | — |

- Gói Meshy Pro ~1.000 credit / tháng, reset 00:00 UTC ngày 1, không cộng dồn. **Phase 1 cần 2 tháng** nếu ít phải gen lại, **3 tháng** nếu gen lại nhiều.
- Mua Pro giữa tháng thì credit tháng đó hết hạn ngày 1 tháng sau: dùng hết trước khi reset (xem mục 11).
- Dự phòng: thú ×2 (thường phải gen 2–3 lần mới đẹp), đồ vật ×1,3.

---

## 1. Game nhận model ở đâu (kiểm trong code)

| Nhóm | Game đã nạp model ngoài? | Chỗ đặt file |
|---|---|---|
| Thú (12 file / loài) | **Có** (`SpeciesModel.ExternalFolder`, `ModelCatalog`) | `Assets/PawAI/Resources/Pets/Species/Cat_<Giai đoạn>[_<Hệ>].fbx` |
| 26 ô cảnh vật vườn | **Có** (`SceneryUnity`, `SceneryCatalog`) | `Assets/PawAI/Resources/Garden/Models/<Tên ô>.fbx` |
| Khu chơi (ổ ngủ, quầy, hòm thư, cổng đấu, hình nộm, khay ăn…) | **Chưa**: đang dựng bằng khối trong `GardenBuilder` | đề xuất `Resources/Garden/Props/<Tên>.fbx` |
| Đồ ăn, đồ chơi, phụ kiện, trang trí, trứng, bia mộ | **Chưa**: dựng bằng code | như trên |
| Quái săn, điểm mốc đi dạo, bạn nhỏ | **Chưa** | — |

→ T1–T3 phần thú + cảnh vật thả vào là chạy. **Trước khi gen T3 phần khu chơi và T4**, cần 1 bước code nhỏ (không tốn credit): bộ nạp chung
`Garden/Props/<Tên>` (có file thì thay khối code, không có thì giữ bản code), như cách làm cảnh vật. Tên file ở cột "Tên file" là tên đề xuất cho bộ nạp đó
(lấy theo `MODEL_SPEC.md` mục 3 khi đã có).

**Giữ bằng code, không gen:** địa hình, mặt nước, hồ, suối, bầu trời, mây, nền sân tập, ụ kho báu, cây rau đang lớn trên luống, giáp thép mọc dần,
hiệu ứng chiêu. Thêm 8 ô cảnh vật có ngân sách quá nhỏ cho model AI (giảm xuống ≤ 150 tam giác thì thành cục, bản code đẹp hơn):
`FarTree_Broadleaf`, `FarTree_Pine`, `Rock_Small`, `Stone_Step`, `Flower_*` (5 ô), `Plant_LilyPad`, `Fence_Post`, `Fence_Rails`.

---

## 2. Cách làm 1 model (chung)

1. **Gemini (Nano Banana):** ghép **prompt khung** (mục 3) + phần riêng của model. Xin thêm ảnh **nhìn ngang** và **nhìn sau** cùng con / món đó
   (Meshy *Multi-Image to 3D* cùng giá, model đúng hơn). 0 credit.
2. **Meshy ▸ Image to 3D:**

   | Loại | Model Meshy | Texture | Credit | Ghi chú |
   |---|---|---|---|---|
   | Thú | Meshy 7.1 / 7.5 (Pro mặc định Ultra 2K) | bật, 2K | 25 + 10 = **35** | Topology Triangle, polycount ~30.000 (Blender giảm sau) |
   | Đồ lớn (cây, nhà, quầy, cổng, trang trí) | Meshy 6 | bật, 2K | 20 + 10 = **30** | |
   | Đồ nhỏ (bụi, đá, quả, đồ chơi, phụ kiện) | Meshy 6 Lite | bật | 10 + 10 = **20** | món nào Lite xấu quá thì lên Meshy 6 (+10) |

   **Không dùng** Remesh, Rig, Animation của Meshy (trang trợ giúp ghi 5 / 5 / 3 credit, auto-rig chỉ cho người). Giảm tam giác + gắn xương làm bằng Blender, 0 credit.
3. **Tải GLB** (kèm texture) ▸ gửi qua chat, đặt tên đúng cột "Tên file".
4. **Mình xử lý:** thú qua `Tools/Blender/meshy_rig.py --stage <Giai đoạn>` (14.000 tam giác, xương chuẩn, socket); cảnh vật qua
   `garden_slots.py fit`; đồ khác qua bộ nạp mới. Gửi ảnh trong game để duyệt.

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

**Đồ vật + cảnh vật** — thay `{MÓN}`:

```text
game-ready 3D asset for a cozy 3D mobile pet game, stylized realistic, natural soft colors, chunky clean readable silhouette
that reads well from a high camera, {MÓN}, single object, no ground plane, no base, no floating parts, centered,
front three-quarter view, plain white background, soft even lighting, no baked lighting, no shadows painted on, no text
```

- Món xoay ngẫu nhiên trong vườn (cây, bụi, đá): thêm `full and finished on all sides`.
- Nhà, quầy: thêm `seen from the front, door clearly visible` (lệnh `fit` cần mặt trước).
- Vật có phần chuyển động (cánh cối xay, đèn đung đưa): gen nguyên khối, mình tách phần động trong Blender.

---

## 4. T1 — Mèo nền tảng (chặn bản demo)

Bé mới nở là Baby (ngày 0–3), Child dùng chung model Baby (ngày 3–7), Teen (ngày 7–14), Adult từ ngày 14. Concept 12 giai đoạn Mèo Dat đã làm xong trên Gemini.

| # | Model | Tên file | Meshy | Credit | Tam giác | Vì sao trước |
|---|---|---|---|---|---|---|
| 1 | Mèo Teen | `Cat_Teen` | 7.x + texture | 35 (0 nếu tải bản đã dựng để thử) | ≤ 15.000 (rig ra 14.000) | Đã dựng trên web: dùng thử cả đường ống (rig, shader lông kem, glow) trước khi tốn credit khác |
| 2 | Mèo Baby (+ Child) | `Cat_Baby` | 7.x + texture | 35 | ≤ 15.000 | Người chơi nhìn 7 ngày đầu |
| 3 | Mèo Hỏa Ngục (Adult Lửa) | `Cat_Adult_Fire` | 7.x + texture | 35 | ≤ 15.000 | Adult mẫu, thử glow vệt lửa + sừng |

Phần riêng prompt:

- `Cat_Teen`: `teen stage, growing body, medium legs, small horn buds starting to show, slightly lankier than a kitten`
- `Cat_Baby`: `baby stage, very big round head, tiny round body, short stubby legs, no horns, extra fluffy, kitten`
- `Cat_Adult_Fire`: `FIRE element adult, balanced body, long legs, two curved black horns with glowing orange tips, glowing ember stripes along the back, ember-orange tail tip`

`Cat_Teen` dựng trên gói Free là CC BY 4.0 (dùng thương mại được, phải ghi công Meshy). Bản phát hành nên dựng lại trên Pro (35) để có giấy phép riêng.

## 5. T2 — Mèo Adult còn lại

Hệ do cách nuôi + tập quyết định lúc lên Adult, nên bản demo cần đủ 5 Adult trước khi người chơi tới ngày 14.

| # | Model | Tên file | Credit | Phần riêng prompt |
|---|---|---|---|---|
| 4 | Mèo Thủy Nguyệt | `Cat_Adult_Water` | 35 | `WATER element adult, low long otter-like body, fin-shaped ears, fin tail, short sleek glossy fur, glowing blue spots on the back` |
| 5 | Mèo Thánh Quang | `Cat_Adult_Light` | 35 | `LIGHT element adult, tall elegant slim legs, very fluffy fur, one golden glowing horn on the forehead, golden glowing fur tips on ears and tail` |
| 6 | Mèo Thiết Trảo | `Cat_Adult_Steel` | 35 | `STEEL element adult, stocky sturdy body, thick legs, silver armor plates fitted on the back and shoulders, two short metal horns, round ears` |
| 7 | Mèo Dạ Ảnh | `Cat_Adult_Shadow` | 35 | `SHADOW element adult, slender long body, glowing purple stripes on the back, three long dark horns, glowing red eyes` |

Tam giác ≤ 15.000. Meshy 7.x + texture.

## 6. T3 — Vườn lõi (thấy mỗi lần mở game)

Camera vườn nhìn quanh ổ ngủ, chòi ăn, hồ. Các món dưới đây ở ngay đó hoặc lặp nhiều nhất. **Khu chơi (★) cần bộ nạp `Garden/Props` trước** (mục 1).

| # | Model | Tên file / ô | Meshy | Credit | Tam giác | Phần riêng prompt |
|---|---|---|---|---|---|---|
| 8 | Nhà gỗ chòi ăn | `House_FoodHut` (ô) | 6 + tex | 30 | ≤ 6.000 | `a cozy small wooden cottage with a tiled roof, front door, small window, chimney, seen from the front, door clearly visible` |
| 9 | Ổ ngủ ★ | `Zone_Bed` | 6 + tex | 30 | ≤ 3.000 | `a big round soft pet bed cushion, about 2.5 meters wide, plush fabric with a thick rim` |
| 10 | Khay đồ ăn ★ | `FoodTray` | 6 Lite + tex | 20 | ≤ 1.500 | `a round wooden food tray about 1 meter wide with a few red apples on it` |
| 11 | Quả táo ★ | `Prop_Apple` | 6 Lite + tex | 20 | ≤ 800 | `a single shiny red apple with a small leaf on the stem` |
| 12 | Cây sồi (8 cây) | `Tree_Oak` (ô) | 6 + tex | 30 | ≤ 5.000 | `a single broad oak tree, thick gnarled trunk, wide rounded canopy of leaf clusters, full and finished on all sides` |
| 13 | Cây thông (9 cây) | `Tree_Pine` (ô) | 6 + tex | 30 | ≤ 4.000 | `a lush pine tree, layered conical branches, straight brown trunk, full and finished on all sides` |
| 14 | Bụi lá tròn (43 bụi) | `Bush_Round` (ô) | 6 Lite + tex | 20 | ≤ 400 | `a round leafy garden shrub, full and finished on all sides` |
| 15 | Đá lớn (35 hòn) | `Rock_Large` (ô) | 6 Lite + tex | 20 | ≤ 600 | `a natural mossy grey boulder, full and finished on all sides` |
| 16 | Đá vừa (35 hòn) | `Rock_Medium` (ô) | 6 Lite + tex | 20 | ≤ 400 | `a flat natural grey rock with a little moss, full and finished on all sides` |
| 17 | Quầy hàng ★ | `Zone_Shop` | 6 + tex | 30 | ≤ 6.000 | `a small wooden market stall with a striped cloth awning and a counter, seen from the front` |
| 18 | Hòm thư ★ | `Mailbox` | 6 Lite + tex | 20 | ≤ 1.500 | `a cute wooden mailbox on a post, about 1.2 meters tall, rounded red lid` |

Cỡ chuẩn, gốc, trục của ô cảnh vật: `GARDEN_SPEC.md` mục 2. Khu chơi: `MODEL_SPEC.md` mục 3.2.

## 7. T4 — Đồ chăm bé tuần đầu (★ cần bộ nạp)

Cho ăn, chơi, đeo phụ kiện là vòng chơi hằng ngày. Món nhỏ, Meshy 6 Lite + texture, 20 credit / món.

| # | Model | Tên file | Tam giác | Phần riêng prompt |
|---|---|---|---|---|
| 19 | Dâu tây | `Prop_Strawberry` | ≤ 800 | `a single plump red strawberry with green leaves` |
| 20 | Cà rốt | `Prop_Carrot` | ≤ 800 | `a single orange carrot with leafy green top` |
| 21 | Việt quất | `Prop_Blueberry` | ≤ 800 | `a small bunch of three blueberries on a twig with two leaves` |
| 22 | Bí ngô | `Prop_Pumpkin` | ≤ 1.000 | `a small round orange pumpkin with a curly stem` |
| 23 | Giỏ quả (cạnh khay) | `Prop_FruitBasket` | ≤ 1.500 | `a woven wicker basket, empty, with a handle` |
| 24 | Nồi nấu nhỏ | `Prop_CookPot` | ≤ 1.500 | `a small round clay cooking pot with a lid, on three little feet` |
| 25 | Bát món nấu (10 món dùng chung, code đổi màu phần trên) | `Prop_DishBowl` | ≤ 1.000 | `a wooden bowl filled with a colorful fruit stew, light steam not included` |
| 26 | Bát cháo (chữa ốm) | `Prop_Porridge` | ≤ 1.000 | `a ceramic bowl of white rice porridge with a wooden spoon` |
| 27 | Bánh thưởng | `Prop_Treat` | ≤ 800 | `a fish-shaped cookie pet treat` |
| 28 | Nước | `Prop_Drink` | ≤ 800 | `a small glass milk bottle with a blue cap` |
| 29 | Thuốc | `Prop_Medicine` | ≤ 800 | `a small round medicine bottle with a red cross label and a cork` |
| 30 | Bóng cao su | `Toy_Ball` | ≤ 600 | `a bouncy rubber ball with two-color stripes` |
| 31 | Cần lông vũ | `Toy_FeatherWand` | ≤ 1.000 | `a cat teaser wand: wooden stick with a short string and a bunch of colorful feathers, the string hangs and touches the feathers` |
| 32 | Máy thổi bong bóng | `Toy_BubbleMachine` | ≤ 1.500 | `a small toy bubble machine box with a round wand opening and a fan, pastel colors` |
| 33 | Nơ | `Acc_Bow` | ≤ 1.500 | `a pink satin hair bow` |
| 34 | Mũ len | `Acc_Beanie` | ≤ 1.500 | `a knitted beanie hat with a pompom on top, empty, no head inside` |
| 35 | Khăn quàng | `Acc_Scarf` | ≤ 2.000 | `a knitted scarf wrapped in a ring shape as if around a neck, empty, ends hanging down` |
| 36 | Vương miện | `Acc_Crown` | ≤ 1.500 | `a small golden crown with three gems` |

- Phụ kiện dựng cho đầu bán kính 1 m (game co theo đầu thật), gắn `socket_head_top` / cổ. Gen xong mình chỉnh tâm, cỡ trong Blender.
- `Prop_DishBowl`: 10 món nấu dùng chung 1 bát, code tô màu theo món. Muốn mỗi món 1 model thì thêm 9 × 20 = 180 credit (để sau Phase 1).

## 8. T5 — Mèo Ultimate (ngày 30+, có điều kiện)

Ít người chơi demo tới Ultimate, nên sau đồ chăm bé. Adult + nét "xịn" hơn, to hơn 8%. Meshy 7.x + texture, 35 credit, ≤ 15.000 tam giác.

| # | Model | Tên file | Phần riêng prompt |
|---|---|---|---|
| 37 | Hỏa Ngục tối thượng | `Cat_Ultimate_Fire` | `ultimate FIRE form, majestic and larger, long legs, a short flame-shaped mane attached around the neck, two large curved black horns with glowing tips, glowing ember stripes, flame-shaped tail tip attached to the tail` |
| 38 | Thủy Nguyệt tối thượng | `Cat_Ultimate_Water` | `ultimate WATER form, majestic, long otter-like body, large fin ears, flowing fin tail, a crescent-moon crest attached on the forehead, glowing blue spots` |
| 39 | Thánh Quang tối thượng | `Cat_Ultimate_Light` | `ultimate LIGHT form, tall and regal, very fluffy fur, one long golden glowing horn, small feathered golden wings folded against the back, golden fur tips` |
| 40 | Thiết Trảo tối thượng | `Cat_Ultimate_Steel` | `ultimate STEEL form, heavy and sturdy, full silver armor plates fitted on back, shoulders and legs, metal helmet plate on the forehead, two thick metal horns, round ears` |
| 41 | Dạ Ảnh tối thượng | `Cat_Ultimate_Shadow` | `ultimate SHADOW form, slender and elegant, three long dark horns with glowing purple tips, glowing purple stripes, wispy dark fur tufts on the shoulders attached to the body, glowing red eyes` |

## 9. T6 — Vườn phụ, sân tập, trang trí

Bản code của các món này đang dùng được; thay để vườn đẹp đều.

| # | Model | Tên file / ô | Meshy | Credit | Tam giác | Phần riêng prompt |
|---|---|---|---|---|---|---|
| 42 | Cây táo | `Tree_Apple` (ô) | 6 + tex | 30 | ≤ 6.500 | `a small apple tree with red apples clearly visible in the canopy, short trunk, full and finished on all sides` |
| 43 | Bạch dương | `Tree_Birch` (ô) | 6 + tex | 30 | ≤ 4.000 | `a slender white birch tree with black bark marks, light airy canopy, full and finished on all sides` |
| 44 | Anh đào | `Tree_Cherry` (ô) | 6 + tex | 30 | ≤ 5.000 | `a cherry blossom tree, pink blossoms, curved dark trunk, wide canopy, full and finished on all sides` |
| 45 | Liễu rủ | `Tree_Willow` (ô) | 6 + tex | 30 | ≤ 5.000 | `a weeping willow tree, long hanging leafy strands, full and finished on all sides` |
| 46 | Bụi cẩm tú cầu | `Bush_Flower` (ô) | 6 Lite + tex | 20 | ≤ 500 | `a hydrangea bush with big blue-pink flower clusters, full and finished on all sides` |
| 47 | Cột cổng đèn lồng | `Fence_GatePost` (ô) | 6 Lite + tex | 20 | ≤ 600 | `a wooden gate post about 1.9 meters tall with a lantern fixed on top` |
| 48 | Lau sậy | `Plant_Reeds` (ô) | 6 Lite + tex | 20 | ≤ 300 | `a clump of cattail reeds` |
| 49 | Cụm nấm | `Plant_Mushroom` (ô) | 6 Lite + tex | 20 | ≤ 150 | `a cluster of three small red-cap mushrooms` |
| 50 | Hình nộm (Dễ / Thường / Khó dùng chung, code đổi màu xanh / vàng / đỏ) ★ | `Dummy_0` (`_1`, `_2` cùng mesh) | 6 Lite + tex | 20 | ≤ 3.000 | `a straw training dummy on a wooden post, about 2 meters tall, cloth wrapped body, neutral beige` |
| 51 | Cổng đấu trường ★ | `ArenaGate` | 6 + tex | 30 | ≤ 3.000 | `a wooden arena gate with two pillars about 2.4 meters tall, a crossbeam with banners, seen from the front` |
| 52 | Biển Thám hiểm ★ | `AdventureSign` | 6 Lite + tex | 20 | ≤ 2.000 | `a wooden signpost with two blank arrow boards and a small backpack leaning on the post` |
| 53 | Gốc cây đặt sổ tay ★ | `NotebookStump` | 6 Lite + tex | 20 | ≤ 1.500 | `a short tree stump with a closed leather notebook lying on top` |
| 54 | Luống rau (3 luống dùng chung) ★ | `FarmBed` | 6 Lite + tex | 20 | ≤ 1.500 | `an empty rectangular raised garden bed with wooden edges and dark soil` |
| 55 | Dây đèn lồng | `Decor_Lanterns` | 6 + tex | 30 | ≤ 3.000 | `two wooden posts with a string of round paper lanterns hanging between them` |
| 56 | Ghế gỗ | `Decor_Bench` | 6 Lite + tex | 20 | ≤ 3.000 | `a rustic wooden garden bench` |
| 57 | Cối xay gió | `Decor_Windmill` | 6 + tex | 30 | ≤ 3.000 | `a small wooden garden windmill with four blades` (mình tách cánh trong Blender) |
| 58 | Vòm hoa | `Decor_FlowerArch` | 6 + tex | 30 | ≤ 3.000 | `a wooden garden arch covered with climbing pink roses, seen from the front` |

Cảnh vật lặp nhiều (bụi, đá, cây) muốn đỡ lặp thì gen thêm kiểu `_2`.. `_4` (cùng giá); để sau khi bộ chính đã đạt.

## 10. T7 — Ngoài Phase 1 (ghi để biết, chưa gen)

| Nhóm | Số model | Credit ước | Ghi chú |
|---|---|---|---|
| Trứng `Prop_Egg`, bia mộ `Gravestone` | 2 | 40 | Chỉ hiện khi bé mất (bỏ bê 7 ngày). Trứng tô màu theo DNA |
| Quái săn: Chất Nhờn, Dơi Rừng, Nấm Độc, Heo Rừng, Đá Rêu | 5 | 150 | Cần bộ nạp + xương riêng từng dạng (chất nhờn, cánh dơi, người đá). Heo dùng được `meshy_rig.py` |
| 5 trùm: Vua Chất Nhờn, Chúa Nấm, Người Đá Sương, Heo Lửa Đầu Đàn, Người Đá Pha Lê | 5 | 150 | Có thể dùng quái thường to hơn + đồ gắn thêm |
| Đi dạo vùng 1 Đồi Cỏ Gió: 6 điểm mốc + Thỏ Bông | 7 | 210 | Vùng mở đầu tiên. Làm khi muốn nâng cấp màn đi dạo |
| 4 vùng đi dạo còn lại: 24 điểm mốc + Sóc Nâu, Vịt Con, Khỉ Tuyết, Đom Đóm Pha Lê | 28 | 840 | |
| 10 món nấu riêng | 9 | 180 | Thay bát dùng chung |

Sang loài thứ 2: mỗi loài thêm 12 model thú × 35 = 420 credit (gen lại thì ~840).

---

## 11. Credit theo tháng (Pro ~1.000 / tháng)

| Tháng | Làm | Credit (có dự phòng) |
|---|---|---|
| Tháng 1 | T1 (210) + T2 (280) + T3 (350) + 6 món đầu T4: 4 quả, giỏ quả, nồi (~155) | ~1.000 |
| Tháng 2 | Phần còn lại T4 (~315) + T5 (350) + 10 món đầu T6: 4 cây, bụi hoa, cột cổng, lau, nấm, hình nộm, cổng đấu trường (~325) | ~990 |
| Tháng 3 | Phần còn lại T6 (~225) + dư cho gen lại / kiểu phụ / bắt đầu T7 | ~225+ |

- Ít phải gen lại (sát credit gốc 1.470) thì **2 tháng xong Phase 1**, còn ~530 credit cho T7 hoặc kiểu phụ.
- Credit reset ngày 1, không cộng dồn: cuối tháng còn dư thì làm trước món tháng sau, đừng để phí.
- Ảnh Gemini 0 credit: chuẩn bị sẵn concept cả tháng sau trong lúc chờ reset.

---

## 12. Checklist mỗi model trước khi gửi

- [ ] Ảnh Gemini: đứng thẳng (thú: 4 chân tách rõ, đuôi không chạm thân), nền trắng, không vật bay lơ lửng, không chữ.
- [ ] Meshy: soi 4 phía, không thủng, không dính chân, mặt rõ. Xấu thì gen lại trước khi bật texture nếu tool cho tách bước.
- [ ] Texture bật, tải **GLB** kèm texture, đặt tên đúng cột "Tên file".
- [ ] Gửi qua chat. Mình rig / fit, ghép game, gửi ảnh trong game để duyệt.
