# PawAI — Model còn dựng bằng code (chưa có GLB)

Soát ngày **22/12/2026** trên `claude/element-habits`: so từng ô trong code (`PropCatalog` 72 ô, `SceneryCatalog` 27 ô, `MonsterModelCatalog`)
với file thật trong `Assets/PawAI/Resources`, và so nhánh `raw-glb` (không còn GLB nào nằm chờ chưa gắn).

**Đây là danh sách duy nhất cần xem khi gen đợt sau.** Các file `GARDEN_MODELS_TODO`, `MEAL_MODELS_TODO`, `SHOP_MODELS_TODO`,
`WALK_MODELS_TODO`, `MODEL_GEN_PLAN` giữ lại để tra cỡ, prompt và cách gen của các đợt trước.

| Nhóm | Tổng ô | Đã có model | Còn dựng bằng code |
|---|---|---|---|
| Mèo (`Pets/Species`) | 12 | 12 | 0 |
| Đồ vật (`Garden/Props`) | 72 | 56 | 16 (4 nên gen, 3 không bắt buộc, 9 đang ẩn) |
| Cảnh vật (`Garden/Models`) | 27 | 13 | 14 (nên giữ bằng code, mục 4) |
| Quái (`Battle/Monsters`) | 10 | 7 | 3 (chỉ gặp ở Leo tháp; 22/12 đã dựng lại thành lưới da liền, không bắt buộc gen) |

## 1. Nên gen đợt này (người chơi đang thấy khối code)

| # | Món | Tên file | Thấy ở đâu | Cỡ (m, rộng × cao × sâu) | Tam giác | Phần cần tách | Phần riêng của prompt (`{MÓN}`) |
|---|---|---|---|---|---|---|---|
| 1 | Cối xay gió | `Decor_Windmill` | sân sau, quà khi mèo lên Adult hệ Nước | 1,6 × 3,6 × 1,2 | ≤ 3.000 | `Blades` (4 cánh, gốc ở trục) | `a small wooden garden windmill with four blades` |
| 2 | Rương kho báu | `Prop_TreasureChest` ⚠ | 2 ụ đào kho báu mỗi ngày | 0,4 × 0,3 × 0,28 | ≤ 2.000 | `Lid` (nắp, gốc ở bản lề sau) | `a small oak treasure chest with iron bands, lid closed, empty lock plate` |
| 3 | Bóng cao su | `Toy_Ball` | bóng tặng sẵn trong vườn | đường kính 0,16 | ≤ 600 | — | `a bouncy rubber ball with two-color stripes` |
| 4 | Bát cháo | `Prop_Porridge` ⚠ | bé ốm ăn cháo (tô đã có model, mặt cháo + hành lá còn là khối) | 0,34 × 0,16 × 0,34 | ≤ 1.000 | mặt cháo (mình tách) | `a ceramic bowl filled with white rice porridge, chopped green onions on top, no spoon` |
| 5 | Gốc cây có sổ | `NotebookStump` | cạnh chòi ngủ (đang mượn `Walk_MossStump`, cuốn sổ là khối code) | 0,65 × 0,52 × 0,65 | ≤ 1.500 | — | `a short tree stump with a closed leather notebook lying on top` |

⚠ = code **chưa có chỗ nạp** file này, nên thả file vào chưa hiện. Gửi GLB qua chat, mình nối code cùng lúc với tách phần:

- `Mon_Boar`, `Mon_BoarChief`, `Mon_CrystalGolem`, `Mon_LavaGolem` (mục 2): thêm tên vào `MonsterModelCatalog` và cho chân heo chạy theo phần tách (`MonsterView`).
- `Prop_TreasureChest`: thêm ô vào `PropCatalog`, nối vào `TreasureSpotView` (rương nay dựng ở `DigSpotGen.Chest / ChestLid`).
- `Prop_Porridge`: có ô trong `PropCatalog`, chưa nối vào `MealView`.

Món 1, 3, 5 thả FBX đúng tên vào `Assets/PawAI/Resources/Garden/Props/` là game tự dùng.

## 2. Có thì tốt, không bắt buộc

| Món | Tên file | Hiện nay | Prompt |
|---|---|---|---|
| Thủ Lĩnh Heo Rừng (trùm tầng 30, cao 1,45 m, dài ~2,7 m, ≤ 8.000 tam giác, tách 4 chân) | `Mon_BoarChief` ⚠ | lưới da liền dựng bằng code (`MonsterSculpt`), có xương: chân chạy, bờm lửa, chớp khi trúng đòn | `a big wild boar boss standing on four legs, dark brown fur, long curved tusks, a mane of flames along its back, angry eyes` |
| Heo Rừng (tầng 25, 28, 44, 62, 64, 65, 72, 78; cao 0,77 m, dài ~1,4 m, ≤ 2.500 tam giác, tách 4 chân) | `Mon_Boar` ⚠ | như trên, lông đổi màu theo vùng | `a cute chubby wild boar monster standing on four short legs, small white tusks, pink snout, angry eyes, body in plain light grey so it can be recolored` |
| Người Đá Pha Lê (trùm tầng 40, cao 2,34 m, ≤ 8.000 tam giác, tách `Arm0`, `Arm1`) | `Mon_CrystalGolem` ⚠ | lưới tinh thể cắt cạnh dựng bằng code (`MonsterCrystal`), tay vung, gai phát sáng | `a giant crystal golem boss, body made of cyan and lilac crystal blocks, big arms held apart from the body, crystal spikes on the shoulders, glowing white eyes` |
| Người Đá Dung Nham (trùm tầng 50) | `Mon_LavaGolem` ⚠ | dùng model `Mon_StoneGolem` với ảnh da tô lại (`Mon_LavaGolem_Albedo.jpg`): đá nứt dung nham, phần rực tự sáng | `a giant lava golem boss, dark basalt rock body with glowing orange lava cracks, big arms held apart from the body, small rock wings on its back` |
| Hình nộm Thường / Khó riêng | `Dummy_1`, `Dummy_2` | dùng chung `Dummy_0`, game tô màu khác | như `Dummy_0`, thêm giáp gỗ (`Dummy_1`) hoặc giáp sắt (`Dummy_2`) |
| Ghế gỗ của vườn | `Decor_Bench` | mượn `Walk_Bench` (đã là model thật); quà khi lên Adult hệ Thép | `a rustic wooden garden bench` |
| Cái cào + đá viền góc cát | chưa có ô | khối code nhỏ (`GardenToilet.BuildCorner`) | `a small wooden garden rake` |
| Công trình bãi săn chương 1–3 | chưa có ô | lưới code (`ArenaScenery.Structures`): cổng đá, cột gãy, nấm khổng lồ, khúc gỗ đổ, cầu ván | chờ bạn xem trong Unity rồi quyết: có món chặn đường nên cỡ phải khớp vật cản |
| Bãi Leo tháp (10 kiểu theo nhóm tầng) + tháp 3D ở bản đồ | không cần | lưới code làm lại 22/12 (`TowerSpire`, `TowerArenaScenery`, GDD G63): sân đá có ấn sáng, cảnh quanh sân, trời riêng | không cần gen |

## 3. Đang ẩn, chưa cần gen

Tính năng của các món này đang tắt, gen bây giờ cũng không ai thấy. Prompt có sẵn ở `Docs/MODEL_GEN_PLAN.md`.

| Tên file | Món | Ẩn vì |
|---|---|---|
| `Acc_Bow`, `Acc_Beanie`, `Acc_Scarf`, `Acc_Crown` | nơ, mũ len, khăn quàng, vương miện | quầy không bán phụ kiện (`Features.DurableGoods`) |
| `Toy_FeatherWand`, `Toy_BubbleMachine` | cần lông vũ, máy thổi bong bóng | quầy không bán đồ chơi vườn (`Features.DurableGoods`) |
| `Decor_FlowerArch` | cổng hoa | `Features.FlowerArch` |
| `Prop_CookPot`, `Prop_DishBowl` | nồi nấu, bát món nấu | bếp nhỏ (`Features.Kitchen`) |
| (chưa có ô) | bia đá khu tưởng niệm | `Features.Memorial` |
| 11 loài khác × 12 model | Chó, Thỏ, Cáo... | Phase 1 chỉ có Mèo (`Features.AllSpecies`); đối thủ trong tháp cũng dùng model Mèo |

Người chơi cũ đã mua phụ kiện / đồ chơi từ trước vẫn thấy bản khối code của món đó.

## 4. Giữ bằng code (không gen)

| Ô | Lý do |
|---|---|
| `Flower_Daisy / Poppy / Bluebell / Lavender / Buttercup` | gần 250 khóm, mỗi khóm ≤ 150 tam giác: model AI giảm tới mức đó sẽ vỡ hình |
| `FarTree_Broadleaf`, `FarTree_Pine` | ~260 cây rừng xa, 150–400 tam giác mỗi cây |
| `Fence_Post`, `Fence_Rails`, `Fence_GatePost` | phải thẳng hàng theo lối và dốc đất |
| `Plant_LilyPad`, `Plant_Lotus` | nằm trên mặt nước; sen nở / khép theo giờ chỉ chạy với bản code |
| `Rock_Small`, `Stone_Step` | cuội và phiến đá lối mòn ≤ 150 tam giác, rất nhiều hòn |
| Khăn lau, ụ đất + hố đào, cỏ, địa hình, nước, trời, bướm, chuồn chuồn, lá rơi | đổi hình theo thân bé / mặt đất / giờ giấc |

## 5. Cách gen (như các đợt trước)

Câu chung, thay `{MÓN}` bằng cột "Phần riêng":

```text
game-ready 3D asset for a cozy 3D mobile pet game, stylized realistic, natural soft colors, chunky clean readable silhouette
that reads well from a high camera, {MÓN}, single object, no ground plane, no base, no floating parts, centered,
front three-quarter view, plain white background, soft even lighting, no baked lighting, no shadows painted on, no text
```

- Hunyuan 3D: Image to 3D từ ảnh Gemini nền trắng, có texture, khoảng 50k mặt, xuất GLB. Mình giảm tam giác khi gắn.
- Quái (mục 2): đứng thẳng, chân / tay **tách rời khỏi thân** cho dễ cắt phần; để tĩnh, không cần rig.
- Xoay xem 4 phía trước khi tải: không thủng, không dính cục thừa, không có đế.
- Đặt tên GLB đúng cột "Tên file", đẩy lên `raw-glb` (`Art/RawGlb/`) hoặc gửi qua chat.
- Gắn đồ vật: `blender -b --factory-startup -P Tools/Blender/garden_slots.py -- fit <glb> <Tên> <ra.fbx> Tools/Blender/garden_templates/prop_slots.json`
  (tách phần thêm `--split`, ví dụ ở `Docs/RAW_GLB.md`).
