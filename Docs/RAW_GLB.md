# Raw GLB trên nhánh `raw-glb` (`Art/RawGlb/`) ↔ model trong game

> 17/12/2026 (Dat: "Mở 35 GLB trên raw-glb kiểm tra từng file luôn"). Mở từng file bằng Blender: đếm lưới / tam giác / ảnh, render 2 góc,
> đặt cạnh FBX trong `Assets/PawAI/Resources/` (ảnh: `Docs/art/18_raw_glb_35_doi_chieu.jpg`, trái GLB, phải model trong game).
> Kiểm thêm bằng số: màu ảnh baseColor của từng GLB giống ảnh màu FBX ghép cặp nhất trong 56 model (cả 35 cặp đứng hạng 1),
> tỉ lệ khung bao (3 cạnh chia cạnh dài nhất) lệch ≤ 0,04.

## Kết quả

- **35 file tên giờ tạo (12/12): cả 35 đã gắn vào game, mỗi file đúng 1 model, không file thừa / trùng.** 11 mèo + 7 quái + 12 cảnh vật + 5 đồ vật.
- 20 file đặt tên theo nội dung (`AdventureSign`, `Cat_Baby`, `Critter_*` ×7, `Rock_Grey` → `Rock_Grey_Large` + `Rock_Grey_Medium` (đã gỡ 23/12),
  `Tree_Birch`, `Tree_Oak`, `Walk_*` ×8) trùng tên FBX trong game.
- Mọi GLB có 3 ảnh (màu, kim loại / nhám, pháp tuyến), 4096² (riêng `Bush_Round` 2048²). Game chỉ dùng ảnh màu, nướng lại 1024² theo UV mới
  khi giảm lưới (`Tools/Blender/garden_slots.py fit ... --bake`), nên ảnh GLB không dùng thẳng lên FBX được.
- Màu xám / trắng kem trong GLB là cố ý: mèo được tô màu lông theo DNA, quái thường (Slime, Bat, Mushroom, Golem) được nhân màu theo vùng
  (`MonsterModelCatalog.Tinted`); trùm giữ màu ảnh.
- `FoodTray.fbx`: 18/12 bỏ đống táo trong Blender (lưới liền nên xóa mặt trong lòng khay, lấp đáy mới, UV đáy chiếu lên mặt gỗ sạch của ảnh), giữ nguyên ảnh màu → khay rỗng thật, game gắn lại trước nhà gỗ (món chọn đặt vào lòng khay). Thiếu file thì về khay khối `GardenBuilder.BuildTray`.
- Cảnh vật nhỏ ít tam giác theo ngân sách ô (`SceneryCatalog`): bụi tròn 375 / 400, bụi hoa 500 / 500, nấm 225 / 150 (cho phép ×1,5), đá vừa 380 / 400,
  đá lớn 570 / 600 — nhìn gần thấy góc cạnh hơn bản GLB (40–50 nghìn tam giác). Muốn mịn hơn thì nâng ngân sách ô rồi fit lại.

## 23/12: model đã gỡ khỏi game (vườn làm lại)

Bản dựng bằng code của các ô này nay đẹp hơn model đã giảm tam giác, nên FBX + ảnh màu đã xóa khỏi `Resources`. **GLB gốc vẫn còn trên `raw-glb`**, FBX còn trong
lịch sử git (trước commit `7322796`). Muốn dùng lại: thả FBX đúng tên ô vào thư mục cũ là game tự nhận.

- Cảnh vật (`Garden/Models`): `Tree_Oak`, `Tree_Apple`, `Tree_Birch`, `Tree_Pine`, `Tree_Cherry`, `Tree_Willow`, `Bush_Round`, `Bush_Flower`, `Plant_Reeds`, `Rock_Large`, `Rock_Medium`.
- Vườn rau (`Garden/Props`): `FarmBed`, `Crop_Seeds`, `Crop_Strawberry`, `Crop_Strawberry_Ripe`, `Crop_Carrot`, `Crop_Carrot_Ripe`, `Crop_Blueberry`, `Crop_Blueberry_Ripe`.
- Đi dạo (`Garden/Props`): `Walk_Wildflowers` (ô này đã bỏ, hoa dại ven đường nay là khóm `Clump_Meadow`).
- `Decor_Lanterns` thay bằng model dựng trong Blender (giữ 3 phần `Lantern0..2`).
- `Rock_Grey_Large`, `Rock_Grey_Medium` (đá xám bãi săn chương 1 và 3): bãi săn làm lại không còn dùng, Dat duyệt xóa 23/12. FBX còn trong lịch sử git (commit `b0c14d9`), GLB gốc `Rock_Grey` còn trên `raw-glb`.

## Bảng 35 file tên giờ tạo

| # | File GLB | Tam giác GLB | Ảnh | FBX trong game (`Resources/...`) | Tam giác FBX | Dùng ở |
|---|---|---|---|---|---|---|
| 1 | `20261212012727_0ce89f06.glb` | 50.000 | 4096 | `Garden/Models/Rock_Large.fbx` | 570 | cảnh vật vườn + bãi săn |
| 2 | `20261212013412_a5217af6.glb` | 500.012 | 4096 | `Garden/Models/Tree_Pine.fbx` | 3.726 | cảnh vật vườn |
| 3 | `20261212013425_9559d074.glb` | 463.908 | 4096 | `Garden/Models/Tree_Apple.fbx` | 5.902 | cảnh vật vườn |
| 4 | `20261212013511_a6c95407.glb` | 500.000 | 4096 | `Garden/Props/Prop_Egg.fbx` | 1.900 | trứng (nở bé) |
| 5 | `20261212015441_cebff86e.glb` | 50.000 | 4096 | `Garden/Props/Prop_Apple.fbx` | 760 | quả táo |
| 6 | `20261212015548_90be51c0.glb` | 492.060 | 4096 | `Garden/Models/House_FoodHut.fbx` | 5.700 | nhà gỗ |
| 7 | `20261212015810_cd5b5105.glb` | 499.096 | 4096 | `Garden/Models/Tree_Willow.fbx` | 4.990 | cảnh vật vườn |
| 8 | `20261212060150_4b0ad2bb.glb` | 31.040 | 4096 | `Pets/Species/Cat_Ultimate_Fire.fbx` | 14.000 + xương | mèo (tô màu lông theo DNA) |
| 9 | `20261212060334_f01d6bf3.glb` | 8.552 | 4096 | `Pets/Species/Cat_Teen.fbx` | 14.000 + xương | mèo (tô màu lông theo DNA) |
| 10 | `20261212060536_f6316ac0.glb` | 50.108 | 4096 | `Garden/Models/Plant_Mushroom.fbx` | 225 | cảnh vật vườn |
| 11 | `20261212060547_d051e5af.glb` | 50.000 | 4096 | `Garden/Models/Rock_Medium.fbx` | 380 | cảnh vật vườn + bãi săn |
| 12 | `20261212060638_716fdf62.glb` | 57.856 | 4096 | `Garden/Models/Plant_Reeds.fbx` | 2.569 | bờ hồ |
| 13 | `20261212060704_0904d81a.glb` | 499.228 | 4096 | `Garden/Props/Prop_EggNest.fbx` | 2.759 | ổ rơm đặt trứng |
| 14 | `20261212062213_96101b3b.glb` | 495.334 | 4096 | `Garden/Models/Tree_Cherry.fbx` | 4.952 | cảnh vật vườn |
| 15 | `20261212085538_93d38996.glb` | 14.542 | 4096 | `Pets/Species/Cat_Adult_Light.fbx` | 14.000 + xương | mèo (tô màu lông theo DNA) |
| 16 | `20261212085624_8e41989c.glb` | 10.906 | 4096 | `Pets/Species/Cat_Adult_Steel.fbx` | 14.000 + xương | mèo (tô màu lông theo DNA) |
| 17 | `20261212085633_922b5ec1.glb` | 13.283 | 4096 | `Pets/Species/Cat_Adult_Fire.fbx` | 14.000 + xương | mèo (tô màu lông theo DNA) |
| 18 | `20261212085836_7503bb44.glb` | 8.952 | 4096 | `Pets/Species/Cat_Adult_Shadow.fbx` | 14.000 + xương | mèo (tô màu lông theo DNA) |
| 19 | `20261212090144_535a2917.glb` | 26.423 | 4096 | `Pets/Species/Cat_Ultimate_Light.fbx` | 14.000 + xương | mèo (tô màu lông theo DNA) |
| 20 | `20261212090215_669e9f67.glb` | 26.132 | 4096 | `Pets/Species/Cat_Ultimate_Water.fbx` | 13.999 + xương | mèo (tô màu lông theo DNA) |
| 21 | `20261212090427_c545d1a8.glb` | 23.103 | 4096 | `Pets/Species/Cat_Ultimate_Shadow.fbx` | 13.999 + xương | mèo (tô màu lông theo DNA) |
| 22 | `20261212091332_d70ea54f.glb` | 13.177 | 4096 | `Pets/Species/Cat_Adult_Water.fbx` | 14.000 + xương | mèo (tô màu lông theo DNA) |
| 23 | `20261212094957_c20b0b03.glb` | 50.000 | 4096 | `Garden/Models/Bush_Flower.fbx` | 500 | cảnh vật vườn |
| 24 | `20261212095006_45b3336e.glb` | 50.000 | 2048 | `Garden/Models/Bush_Round.fbx` | 375 | cảnh vật vườn |
| 25 | `20261212100033_68e00160.glb` | 499.276 | 4096 | `Garden/Models/Arena_DarkTree.fbx` | 2.823 | bãi săn (rừng tối) |
| 26 | `20261212102107_21ef783d.glb` | 499.998 | 4096 | `Garden/Props/Zone_Bed.fbx` | 2.850 | chòi ngủ |
| 27 | `20261212102333_43bd08f4.glb` | 20.643 | 4096 | `Battle/Monsters/Mon_MushroomKing.fbx` | 7.599 + xương | trùm săn (giữ màu ảnh) |
| 28 | `20261212102337_c6c080bd.glb` | 13.969 | 4096 | `Battle/Monsters/Mon_StoneGolem.fbx` | 7.710 + xương | trùm săn (giữ màu ảnh) |
| 29 | `20261212102540_aee9bf27.glb` | 20.304 | 4096 | `Battle/Monsters/Mon_Mushroom.fbx` | 1.425 + xương | quái săn (game nhân màu theo vùng) |
| 30 | `20261212102542_5abe3046.glb` | 10.554 | 4096 | `Battle/Monsters/Mon_Bat.fbx` | 1.425 + xương | quái săn (game nhân màu theo vùng) |
| 31 | `20261212102636_62da9bc0.glb` | 12.474 | 4096 | `Battle/Monsters/Mon_KingSlime.fbx` | 7.600 | trùm săn (giữ màu ảnh) |
| 32 | `20261212102640_58c8e5b2.glb` | 9.206 | 4096 | `Battle/Monsters/Mon_Golem.fbx` | 2.428 + xương | quái săn (game nhân màu theo vùng) |
| 33 | `20261212103946_f291d179.glb` | 10.134 | 4096 | `Battle/Monsters/Mon_Slime.fbx` | 1.424 | quái săn (game nhân màu theo vùng) |
| 34 | `20261212104003_25463182.glb` | 20.877 | 4096 | `Pets/Species/Cat_Ultimate_Steel.fbx` | 14.000 + xương | mèo (tô màu lông theo DNA) |
| 35 | `20261212104751_219d4391.glb` | 500.000 | 4096 | `Garden/Props/FoodTray.fbx` | 524 (bỏ táo 18/12) | khay đồ ăn trước nhà gỗ (rỗng) |

## 18/12: model vườn còn khối trơn (Dat, ảnh chụp bản Android 18/12)

Đã soát mọi chỗ dựng vườn / đi dạo gọi `PropModels.Mount` / `SceneryModels`: ô nào không có file trong `Resources` thì game dựng khối code
(trụ, cầu, hộp màu trơn). 55 GLB trên `raw-glb` (35 tên giờ + 20 tên nội dung) đều đã có FBX + ảnh màu; các vật dưới đây **không có GLB nào**,
nên đã dùng lại model thật cùng kiểu khi có, phần còn lại cần gen thêm.

| Vật trong vườn | Ô model | Trước | Nay (18/12) |
|---|---|---|---|
| Khay thức ăn trước nhà | `FoodTray` | khay khối (14 thanh hộp) | **model thật**: GLB #35 bỏ táo, ảnh màu gỗ |
| Ghế băng dưới đèn lồng | `Decor_Bench` | hộp gỗ trơn | **model thật**: mượn `Walk_Bench` (mặt ngồi 0,47 m đúng chỗ bé ngồi) |
| Dây đèn lồng | `Decor_Lanterns` | 2 trụ + dây + 3 cầu màu | 2 cột = **model thật** `Walk_Lantern`; dây + 3 lồng treo vẫn code (cần gen) |
| Gốc cây có sổ nhật ký | `NotebookStump` | trụ nâu + hộp | gốc = **model thật** mượn `Walk_MossStump`; sổ mở vẫn code đặt lên mặt gốc |
| Biển "Sân tập & Đấu trường" | (không có ô riêng) | 2 trụ + tấm hộp | **đã bỏ** 24/12 (`Walk_Signpost` chỉ còn dùng ở đường dạo) |
| Cổng sân tập (khung xám + băng rôn đỏ) | `ArenaGate` | khối code | **chưa có GLB — cần gen** |
| 3 hình nộm tập | `Dummy_0` (+ `Dummy_1/2` tùy) | trụ + nhộng màu + cầu trắng | **chưa có GLB — cần gen** (1 model, game tô 3 màu qua phần `Tint`) |
| Luống rau | `FarmBed` | sống luống lưới code, màu đất trơn | **chưa có GLB** (luống cong theo `FarmView.RowLocal`; ô `FarmBed` chưa nối, gen xong cần nối) |
| Rổ trái cây | `Prop_FruitBasket` | khối code | **chưa có GLB — cần gen** |
| Hòm thư | `Mailbox` | khối code | **chưa có GLB — cần gen** (phần cờ tách tên `Flag`) |
| Bé mèo Teen | `Pets/Species/Cat_Teen` | trắng trơn trên máy | có GLB #9 + ảnh màu; game nay luôn gắn ảnh lông riêng cho da mèo (xem PROGRESS 18/12) |

Đi dạo: đủ model (`Walk_*` ×8, `Critter_*` ×7, cây, đá, nấm, lau sậy); còn dựng bằng code: `Rock_Small`, `Stone_Step`, `Flower_*`, `Plant_LilyPad`,
`Fence_*` (lưới code có màu đỉnh, không phải khối trơn). Ô mượn model: `PropCatalog.StandIn` (có file riêng thì luôn dùng file riêng).


## 18/12 (tối): 44 GLB gen lại / gen mới trên Hunyuan (Dat: "kiểm tra và gắn model hết nhé")

Dat đẩy 44 GLB lên `raw-glb`, đổi tên theo ô model (commit c06f85f), fit + bake bằng `Tools/Blender/garden_slots.py fit ... --bake`
(đồ vật dùng `garden_templates/prop_slots.json`, sinh từ `PropCatalog.cs` bằng `Tools/Blender/prop_slots_json.py`; cây bạch dương dùng `walk_slots.json`).
Cột cuối là tham số `--split` mới: tách phần theo độ cao / trục / quạt / màu / mép trong / phần trên để game điều khiển riêng từng phần.

| # | File trên raw-glb | Tên gốc Hunyuan | FBX trong `Resources` | Tách phần |
|---|---|---|---|---|
| 1 | `Art/RawGlb/Prop_FoodPlate.glb` | `20261218155213_5611f47f.glb` | `Garden/Props/Prop_FoodPlate.fbx` |  |
| 2 | `Art/RawGlb/Prop_Kibble.glb` | `20261218155717_e2ed6999.glb` | `Garden/Props/Prop_Kibble.fbx` | `height:Bite:6` (6 lớp hạt, ăn từ trên xuống) |
| 3 | `Art/RawGlb/Prop_FoodBowl.glb` | `20261218160033_588665d2.glb` | `Garden/Props/Prop_FoodBowl.fbx` |  |
| 4 | `Art/RawGlb/FoodTray.glb` | `20261218160137_ab698367.glb` | `Garden/Props/FoodTray.fbx` |  |
| 5 | `Art/RawGlb/Prop_Fish.glb` | `20261218160214_ede0bb9e.glb` | `Garden/Props/Prop_Fish.fbx` | `axis:Bite:5` (Bite_0 = đuôi) |
| 6 | `Art/RawGlb/Prop_AppleSlices.glb` | `20261218160352_ff9ca29d.glb` | `Garden/Props/Prop_AppleSlices.fbx` | `sector:Bite:4:Core:0.25` (4 miếng + lõi) |
| 7 | `Art/RawGlb/Crop_Blueberry.glb` | `20261218163132_eb58ddfb.glb` | `Garden/Props/Crop_Blueberry.fbx` |  |
| 8 | `Art/RawGlb/Crop_Carrot_Ripe.glb` | `20261218163250_d623d5cf.glb` | `Garden/Props/Crop_Carrot_Ripe.fbx` |  |
| 9 | `Art/RawGlb/Crop_Pumpkin_Ripe.glb` | `20261218163353_2f9db58b.glb` | `Garden/Props/Crop_Pumpkin_Ripe.fbx` |  |
| 10 | `Art/RawGlb/Crop_Pumpkin.glb` | `20261218163456_8b150bb8.glb` | `Garden/Props/Crop_Pumpkin.fbx` |  |
| 11 | `Art/RawGlb/Crop_Blueberry_Ripe.glb` | `20261218163633_24f137d7.glb` | `Garden/Props/Crop_Blueberry_Ripe.fbx` |  |
| 12 | `Art/RawGlb/Crop_Carrot.glb` | `20261218171333_4d714e8a.glb` | `Garden/Props/Crop_Carrot.fbx` |  |
| 13 | `Art/RawGlb/Crop_Strawberry_Ripe.glb` | `20261218171548_bded4d05.glb` | `Garden/Props/Crop_Strawberry_Ripe.fbx` |  |
| 14 | `Art/RawGlb/Crop_Strawberry.glb` | `20261218171729_6c6d0f2a.glb` | `Garden/Props/Crop_Strawberry.fbx` |  |
| 15 | `Art/RawGlb/Crop_Sprout.glb` | `20261218171956_054d1565.glb` | `Garden/Props/Crop_Sprout.fbx` |  |
| 16 | `Art/RawGlb/Crop_Seeds.glb` | `20261218172110_8235a71a.glb` | `Garden/Props/Crop_Seeds.fbx` |  |
| 17 | `Art/RawGlb/GiftBox.glb` | `20261218175846_a61f85c6.glb` | `Garden/Props/GiftBox.fbx` | `top:Lid:0.72`, rồi chạy `gift_box_open.py` (29/12: vành nắp, lòng hộp) |
| 18 | `Art/RawGlb/Prop_Cookies.glb` | `20261218175950_15ff8b1e.glb` | `Garden/Props/Prop_Cookies.fbx` |  |
| 19 | `Art/RawGlb/Prop_MilkSaucer.glb` | `20261218180842_25fe8d61.glb` | `Garden/Props/Prop_MilkSaucer.fbx` | `inner:Milk:0.75:0.3` (mặt sữa) |
| 20 | `Art/RawGlb/FarmBed.glb` | `20261218181048_042972cb.glb` | `Garden/Props/FarmBed.fbx` |  |
| 21 | `Art/RawGlb/Zone_Shop.glb` | `20261218184900_910eaa88.glb` | `Garden/Props/Zone_Shop.fbx` |  |
| 22 | `Art/RawGlb/Tree_Birch.glb` | `20261218184939_10d99ac6.glb` | `Garden/Models/Tree_Birch.fbx` |  |
| 23 | `Art/RawGlb/Shop_FireworksBig.glb` | `20261218185622_4d24b14f.glb` | `Garden/Props/Shop_FireworksBig.fbx` |  |
| 24 | `Art/RawGlb/Shop_FireworksSmall.glb` | `20261218190010_fa250466.glb` | `Garden/Props/Shop_FireworksSmall.fbx` |  |
| 25 | `Art/RawGlb/Shop_SkyLantern.glb` | `20261218190215_a8dde99b.glb` | `Garden/Props/Shop_SkyLantern.fbx` |  |
| 26 | `Art/RawGlb/Shop_Kibble.glb` | `20261218190313_b13d6795.glb` | `Garden/Props/Shop_Kibble.fbx` |  |
| 27 | `Art/RawGlb/Shop_Milk.glb` | `20261218190416_d7f4c2b4.glb` | `Garden/Props/Shop_Milk.fbx` |  |
| 28 | `Art/RawGlb/Shop_Pate.glb` | `20261218190722_228ea633.glb` | `Garden/Props/Shop_Pate.fbx` |  |
| 29 | `Art/RawGlb/Decor_Lanterns.glb` | `20261218211822_fb3b5f07.glb` | `Garden/Props/Decor_Lanterns.fbx` | `color:Lantern#:s>0.3:3` (3 lồng đèn đung đưa) |
| 30 | `Art/RawGlb/Mailbox.glb` | `20261218211938_bf5ab5e5.glb` | `Garden/Props/Mailbox.fbx` | `color:Flag:r>0.45,g<0.3,b<0.3` (cờ đỏ) |
| 31 | `Art/RawGlb/ArenaGate.glb` | `20261218211951_98afa3fd.glb` | `Garden/Props/ArenaGate.fbx` |  |
| 32 | `Art/RawGlb/Dummy_0.glb` | `20261218212109_8a8a85a9.glb` | `Garden/Props/Dummy_0.fbx` |  |
| 33 | `Art/RawGlb/Prop_FruitBasket.glb` | `20261218214354_0040fe8a.glb` | `Garden/Props/Prop_FruitBasket.fbx` |  |
| 34 | `Art/RawGlb/Shop_Apple.glb` | `20261218214408_65776c15.glb` | `Garden/Props/Shop_Apple.fbx` |  |
| 35 | `Art/RawGlb/Shop_EnergyDrink.glb` | `20261218214738_d8a067eb.glb` | `Garden/Props/Shop_EnergyDrink.fbx` |  |
| 36 | `Art/RawGlb/Shop_Vitamin.glb` | `20261218214833_1901cae7.glb` | `Garden/Props/Shop_Vitamin.fbx` |  |
| 37 | `Art/RawGlb/Shop_StrongMedicine.glb` | `20261218214856_81a273c1.glb` | `Garden/Props/Shop_StrongMedicine.fbx` |  |
| 38 | `Art/RawGlb/Shop_Medicine.glb` | `20261218221445_70bf064f.glb` | `Garden/Props/Shop_Medicine.fbx` |  |
| 39 | `Art/RawGlb/Shop_Porridge.glb` | `20261218221533_ac625713.glb` | `Garden/Props/Shop_Porridge.fbx` |  |
| 40 | `Art/RawGlb/Shop_Fish.glb` | `20261218221607_80fb7662.glb` | `Garden/Props/Shop_Fish.fbx` |  |
| 41 | `Art/RawGlb/Prop_Pumpkin.glb` | `20261218222041_862095ae.glb` | `Garden/Props/Prop_Pumpkin.fbx` |  |
| 42 | `Art/RawGlb/Prop_Blueberry.glb` | `20261218222139_b9117c33.glb` | `Garden/Props/Prop_Blueberry.fbx` |  |
| 43 | `Art/RawGlb/Prop_Carrot.glb` | `20261218224302_6109ff23.glb` | `Garden/Props/Prop_Carrot.fbx` |  |
| 44 | `Art/RawGlb/Prop_Strawberry.glb` | `20261218224408_31958742.glb` | `Garden/Props/Prop_Strawberry.fbx` |  |

Ghi chú: `Prop_Cookies` không tách được 3 bánh (model dính liền) nên cả đĩa bánh nhỏ dần khi bé ăn. Mặt sàn đo bằng tia trong Blender:
`FoodTray` 0,37, `Prop_FoodBowl` 0,18, `Prop_FoodPlate` 0,34 chiều cao model; mặt đất luống `FarmBed` 0,655 ở giữa, 0,61 ở 2 đầu.
