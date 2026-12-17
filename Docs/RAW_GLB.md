# Raw GLB trên nhánh `raw-glb` (`Art/RawGlb/`) ↔ model trong game

> 17/12/2026 (Dat: "Mở 35 GLB trên raw-glb kiểm tra từng file luôn"). Mở từng file bằng Blender: đếm lưới / tam giác / ảnh, render 2 góc,
> đặt cạnh FBX trong `Assets/PawAI/Resources/` (ảnh: `Docs/art/18_raw_glb_35_doi_chieu.jpg`, trái GLB, phải model trong game).
> Kiểm thêm bằng số: màu ảnh baseColor của từng GLB giống ảnh màu FBX ghép cặp nhất trong 56 model (cả 35 cặp đứng hạng 1),
> tỉ lệ khung bao (3 cạnh chia cạnh dài nhất) lệch ≤ 0,04.

## Kết quả

- **35 file tên giờ tạo (12/12): cả 35 đã gắn vào game, mỗi file đúng 1 model, không file thừa / trùng.** 11 mèo + 7 quái + 12 cảnh vật + 5 đồ vật.
- 20 file đặt tên theo nội dung (`AdventureSign`, `Cat_Baby`, `Critter_*` ×7, `Rock_Grey` → `Rock_Grey_Large` + `Rock_Grey_Medium`,
  `Tree_Birch`, `Tree_Oak`, `Walk_*` ×8) trùng tên FBX trong game.
- Mọi GLB có 3 ảnh (màu, kim loại / nhám, pháp tuyến), 4096² (riêng `Bush_Round` 2048²). Game chỉ dùng ảnh màu, nướng lại 1024² theo UV mới
  khi giảm lưới (`Tools/Blender/garden_slots.py fit ... --bake`), nên ảnh GLB không dùng thẳng lên FBX được.
- Màu xám / trắng kem trong GLB là cố ý: mèo được tô màu lông theo DNA, quái thường (Slime, Bat, Mushroom, Golem) được nhân màu theo vùng
  (`MonsterModelCatalog.Tinted`); trùm giữ màu ảnh.
- `FoodTray.fbx` (khay có táo) vẫn nằm trong `Resources/Garden/Props` nhưng game không dùng từ 17/12 (khay dựng bằng code, `GardenBuilder.BuildTray`).
- Cảnh vật nhỏ ít tam giác theo ngân sách ô (`SceneryCatalog`): bụi tròn 375 / 400, bụi hoa 500 / 500, nấm 225 / 150 (cho phép ×1,5), đá vừa 380 / 400,
  đá lớn 570 / 600 — nhìn gần thấy góc cạnh hơn bản GLB (40–50 nghìn tam giác). Muốn mịn hơn thì nâng ngân sách ô rồi fit lại.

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
| 35 | `20261212104751_219d4391.glb` | 500.000 | 4096 | `Garden/Props/FoodTray.fbx` | 1.423 | **không dùng từ 17/12** (khay dựng bằng code) |
