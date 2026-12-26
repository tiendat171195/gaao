# PawAI — Model quầy hàng (quầy làm lại 18/12/2026, GDD G62)

> **22/12: danh sách model còn thiếu nay gộp ở `Docs/MODELS_TODO.md`.** File này giữ để tra cỡ và prompt hàng quầy (14 món đã có đủ; món 15 tới 20 `Shop_Stone…` thêm 26/12, chưa có model).

> **18/12:** đã có đủ `Zone_Shop` + 13 `Shop_*` trong `Resources/Garden/Props`. Xem `Docs/RAW_GLB.md` mục 18/12 tối.


Model đang gen riêng trên Hunyuan. Code đã chừa sẵn ô: **chưa có file thì game dựng bằng khối trong code** (quầy, hộp pháo hoa, đèn
trời); món ăn / thuốc chỉ bay từ quầy khi có model. Có file thì đặt đúng tên dưới đây vào `Assets/PawAI/Resources/Garden/Props/`,
game tự nạp + tự co về cỡ chuẩn + đặt gốc (`PropModels.Mount`, ô khai báo ở `Core/Props/PropCatalog.cs`, nhóm `PropGroup.Shop`).
Bảng DEV ▸ Đồ vật có dòng soát cỡ / tam giác từng ô.

## Tên file

| # | Tên file (không đuôi) | Món | Cỡ chuẩn (m, rộng × cao × sâu) | Gốc | Tam giác | Phần riêng (tên object, không bắt buộc) | Prompt `{MÓN}` |
|---|---|---|---|---|---|---|---|
| 1 | `Zone_Shop` | Quầy hàng (sạp + mái + hàng bày + biển) | 2,2 × 2,6 × 1,25 | đáy | ≤ 6.000 | — | `a small wooden market stall with a striped red and cream cloth awning, a counter with jars and boxes of pet food, medicine bottles and firework boxes, a hanging sign` |
| 2 | `Shop_Kibble` | Túi hạt (5 bát) | 0,22 × 0,3 × 0,12 | tâm | ≤ 1.200 | — | `a small paper bag of cat kibble with a paw print label, folded top` |
| 3 | `Shop_Fish` | Gói cá (3 con) | 0,3 × 0,08 × 0,14 | tâm | ≤ 1.200 | — | `three small fresh fish wrapped together in brown paper tied with string` |
| 4 | `Shop_Apple` | Túi táo (4 quả) | 0,22 × 0,24 × 0,18 | tâm | ≤ 1.200 | — | `a small mesh bag holding four red apples` |
| 5 | `Shop_Milk` | Hộp sữa (4 chén) | 0,1 × 0,22 × 0,1 | tâm | ≤ 1.000 | — | `a small milk carton with a cat face on the label` |
| 6 | `Shop_Pate` | Hộp pate (3 hộp) | 0,14 × 0,07 × 0,14 | tâm | ≤ 1.000 | — | `a short round tin can of cat pate with a ring pull lid and a fish label` |
| 7 | `Shop_Porridge` | Gói cháo (3 bát, bé ốm) | 0,16 × 0,22 × 0,08 | tâm | ≤ 1.000 | — | `a small pouch of instant rice porridge with a warm bowl drawing on the front` |
| 8 | `Shop_FireworksSmall` | Hộp pháo hoa nhỏ (3 quả) | 0,3 × 0,32 × 0,3 | **đáy** (đặt trên cỏ) | ≤ 2.000 | `Fuse` = đầu ngòi (chỗ tóe lửa, chỗ pháo bắn lên) | `a small square cardboard fireworks cake box, red and gold, with round tube holes on top and a short fuse` |
| 9 | `Shop_FireworksBig` | Hộp pháo hoa lớn (8 quả) | 0,5 × 0,45 × 0,4 | **đáy** | ≤ 2.500 | `Fuse` | `a large rectangular fireworks cake box, red with gold stars, many tube holes on top and a fuse` |
| 10 | `Shop_SkyLantern` | Đèn trời | 0,4 × 0,55 × 0,4 | tâm | ≤ 1.500 | `Flame` = ngọn lửa / bấc ở đáy đèn (chỗ phát sáng) | `a paper sky lantern, warm orange paper, bamboo ring at the bottom with a small candle` |
| 11 | `Shop_Medicine` | Lọ thuốc cảm | 0,1 × 0,18 × 0,1 | tâm | ≤ 800 | — | `a small round medicine bottle with a red cross label and a white cap` |
| 12 | `Shop_StrongMedicine` | Lọ thuốc đặc trị | 0,11 × 0,2 × 0,11 | tâm | ≤ 800 | — | `a small dark blue medicine bottle with a gold cap and a star label` |
| 13 | `Shop_Vitamin` | Lọ vitamin | 0,1 × 0,16 × 0,1 | tâm | ≤ 800 | — | `a small jar of colorful vitamin gummies shaped like paws` |
| 14 | `Shop_EnergyDrink` | Chai nước tăng lực | 0,1 × 0,24 × 0,1 | tâm | ≤ 800 | — | `a small bottle of energy drink with a lightning bolt label` |
| 15 | `Shop_StoneFire` | Đá Lửa | 0,2 × 0,22 × 0,2 | tâm | ≤ 800 | — | `a chunky faceted red orange crystal shaped like a flame` |
| 16 | `Shop_StoneWater` | Đá Nước | 0,2 × 0,22 × 0,2 | tâm | ≤ 800 | — | `a chunky faceted blue crystal shaped like a water drop` |
| 17 | `Shop_StoneLight` | Đá Ánh sáng | 0,2 × 0,22 × 0,2 | tâm | ≤ 800 | — | `a chunky faceted golden yellow crystal shaped like an eight-pointed star` |
| 18 | `Shop_StoneSteel` | Đá Thép | 0,2 × 0,22 × 0,2 | tâm | ≤ 800 | — | `a chunky faceted silver grey crystal shaped like a shield` |
| 19 | `Shop_StoneShadow` | Đá Bóng tối | 0,2 × 0,22 × 0,2 | tâm | ≤ 800 | — | `a chunky faceted purple crystal shaped like a crescent moon` |
| 20 | `Shop_StoneAny` | Đá tự chọn hệ (cụm 5 viên) | 0,2 × 0,22 × 0,2 | tâm | ≤ 1.200 | — | `a small cluster of five faceted crystals: red flame, blue drop, gold star, grey shield, purple crescent` |

- Mỗi ô có thể thêm kiểu phụ `<Tên>_2` … `<Tên>_4` (game bốc ngẫu nhiên).
- Thiếu phần `Fuse` / `Flame`: game tự đặt điểm đó ở đỉnh hộp / đáy đèn.
- Cách tên khớp code: `ShopCatalog` (`Core/Economy/ShopGoods.cs`, trường `Slot`) = tên ô `PropCatalog` = tên file.

## Thả GLB vào game

Unity không đọc GLB trực tiếp (project chưa cài glTFast), nên đổi GLB → FBX (co cỡ, đặt gốc, giảm tam giác, nhúng texture) bằng
Blender, mẫu ô có sẵn ở `Tools/Blender/garden_templates/shop_slots.json`:

```bash
# ví dụ: GLB tải từ Hunyuan đặt tên đúng ô
blender -b --factory-startup -P Tools/Blender/garden_slots.py -- fit Shop_FireworksBig.glb Shop_FireworksBig \
  Assets/PawAI/Resources/Garden/Props/Shop_FireworksBig.fbx Tools/Blender/garden_templates/shop_slots.json --bake
```

Hoặc gửi GLB qua chat / đẩy lên nhánh `raw-glb` (`Art/RawGlb/`), mình đổi + gắn. Hộp pháo hoa / đèn trời có phần riêng thì tách
trong Blender, đặt tên object `Fuse` / `Flame`.

## Câu prompt (giống `GARDEN_MODELS_TODO.md`, thay `{MÓN}`)

```text
game-ready 3D asset for a cozy 3D mobile pet game, stylized realistic, natural soft colors, chunky clean readable silhouette
that reads well from a high camera, {MÓN}, single object, no ground plane, no base, no floating parts, centered,
front three-quarter view, plain white background, soft even lighting, no baked lighting, no shadows painted on, no text
```

- Hunyuan: Image to 3D (ảnh nền trắng), có texture, số mặt theo cột "Tam giác", xuất GLB.
- Thứ tự nên làm: 1 (quầy) → 9, 8, 10 (pháo hoa, đèn trời: thấy to trong vườn) → 2, 5, 6 (món mua nhiều) → còn lại.
- Bỏ từ 18/12: `Prop_Treat`, `Prop_Drink`, `Prop_Medicine` (bánh thưởng / nước / thuốc của quầy cũ) — thay bằng các ô `Shop_*` ở trên.
