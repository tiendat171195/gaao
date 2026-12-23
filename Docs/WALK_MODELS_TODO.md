# PawAI — Model cho "Dạo cùng bé" (15/12/2026)

> **22/12: danh sách model còn thiếu nay gộp ở `Docs/MODELS_TODO.md`.** File này giữ để tra cỡ và prompt đồ đi dạo (15 món đã có đủ).

> **17/12/2026: đã đủ 15 model.** Raw GLB trên nhánh `raw-glb` (`Art/RawGlb/`), FBX đã fit trong `Resources/Garden/Props` (Walk_*) và `Resources/Garden/Models` (Critter_*). Fit lại: `blender -b -P Tools/Blender/garden_slots.py -- fit <glb> <Tên> <out.fbx> Tools/Blender/garden_templates/walk_slots.json --bake` (cá thêm `--turn 90`).

> **23/12:** cây, bụi, đá, lau sậy trên đường dùng bản code mới của vườn; `Walk_Wildflowers` đã bỏ (thay bằng khóm hoa `Clump_Meadow`).

> **23/12 (tiếp):** đi dạo làm lại (GDD G66) thêm 3 model dựng bằng Blender, không cần gen: `Walk_CatShrine` (miếu mèo đá), `Walk_HollowTree` (gốc cây rỗng), `Walk_Pergola` (giàn hoa tím). Xích đu, chuông gió, chồng đá, thuyền lá, đèn đất, nấm sáng dựng bằng code (`WalkNookProps`).

Tuyến đầu "Đồi Cỏ và Suối" (GDD G51). Cây, bụi, đá, nấm, lau sậy dùng lại model vườn (`Tree_*`, `Bush_*`, `Rock_*`,
`Plant_Mushroom`, `Plant_Reeds`). Chưa có model nào dưới đây thì game dùng khối tạm dễ thương, nên gen song song lúc code được.

## Cách gen (như props vườn, Dat chốt 12/12)

- Hunyuan 3D Global (hy3d.tencent.ai). Đồ vật + bạn thú: khoảng **50k mặt**, có texture, xuất GLB.
- Bạn thú để **tĩnh** (không rig): game tự làm nhún, nhảy, bơi, vẫy đuôi.
- Xoay xem 4 phía trước khi tải: không thủng, không dính cục thừa, không có đế.
- Đặt tên đúng cột "Tên file" rồi gửi trong thread "Làm lại đi dạo chill" (file trên 25 MB thì chia nhỏ).
- Chỗ đặt file (mốc 7 đã nối sẵn, thả file vào là game dùng, thiếu file nào thì món đó vẫn dựng bằng code):
  `Walk_*` → `Assets/PawAI/Resources/Garden/Props/`, `Critter_*` → `Assets/PawAI/Resources/Garden/Models/`.
  Game tự co cỡ, đặt chân xuống đất, quay mặt trước ra đường (ghế nhìn ra cảnh, biển nhìn về ngã rẽ, đèn nhìn ra lối đi),
  đoạn rào tự giãn cho khít từng khúc. Món thấp sát đất (sen, gốc rêu, hoa dại, bồ công anh) không đổ bóng cho nhẹ máy.
- Cầu gỗ và đá bước **không cần gen**: bé đi trên đúng mặt cầu cong và từng viên đá do code dựng, model ngoài sẽ lệch chân.

Câu chung (thay `{MÓN}` bằng cột "Phần riêng"), cùng giọng với props vườn để cả game đồng bộ:

```text
game-ready 3D asset for a cozy 3D mobile pet game, stylized realistic, natural soft colors, chunky clean readable silhouette
that reads well from a camera behind the pet, {MÓN}, single object, no ground plane, no base, no floating parts, centered,
front three-quarter view, plain white background, soft even lighting, no baked lighting, no shadows painted on, no text
```

## Ưu tiên 1 (mốc 2–3 dùng ngay)

| # | Món | Tên file | Phần riêng (`{MÓN}`) |
|---|---|---|---|
| 1 | Ghế gỗ | `Walk_Bench` | `a small rustic wooden park bench with a backrest, weathered warm brown planks, simple log legs, full and finished on all sides` |
| 4 | Đèn lồng | `Walk_Lantern` | `a small wooden lantern post for a forest path, square paper lantern with a warm glowing panel on top of a thin wooden pole, full and finished on all sides` |
| 5 | Biển chỉ đường | `Walk_Signpost` | `a wooden signpost with two blank arrow-shaped boards pointing left and right, rustic post, no text on the boards, full and finished on all sides` |
| 6 | Hàng rào | `Walk_Fence` | `a short section of low rustic wooden fence, three posts and two horizontal rails, about two meters long, full and finished on all sides` |
| 7 | Vịt mẹ | `Critter_Duck` | `a cute round mother mallard duck standing, soft brown speckled feathers, orange beak and feet, gentle face, full and finished on all sides` |
| 8 | Vịt con | `Critter_Duckling` | `a tiny fluffy yellow duckling standing, very round body, small orange beak, cute big eyes, full and finished on all sides` |
| 9 | Thỏ | `Critter_Rabbit` | `a cute wild rabbit sitting upright, long ears standing up, soft light brown fur, white fluffy tail, gentle face, full and finished on all sides` |

## Ưu tiên 2 (mốc 3–7)

| # | Món | Tên file | Phần riêng (`{MÓN}`) |
|---|---|---|---|
| 10 | Sóc | `Critter_Squirrel` | `a cute red squirrel sitting and holding a pinecone, big fluffy curled tail, tufted ears, full and finished on all sides` |
| 11 | Ếch | `Critter_Frog` | `a cute small green frog sitting, round body, big friendly eyes, full and finished on all sides` |
| 12 | Cá nhỏ | `Critter_Fish` | `a small cute stream fish, silver-orange body, soft rounded fins, side swimming pose, full and finished on all sides` |
| 13 | Nai | `Critter_Deer` | `a gentle young deer standing calmly, light brown fur with soft white spots, slim legs, small ears, full and finished on all sides` |
| 14 | Lá sen + hoa sen | `Walk_Lotus` | `a cluster of three round floating lotus leaves with one pink lotus flower, flat leaves, full and finished on all sides` |
| 15 | Gốc cây phủ rêu | `Walk_MossStump` | `an old cut tree stump covered in soft green moss, visible rings on top, small roots, full and finished on all sides` |
| 16 | Cụm hoa dại | — (bỏ ô 23/12) | hoa dại giờ mọc thành dải bằng code (`WalkScenery.Drift`, cùng khóm lá có ảnh với vườn), không cần model |
| 17 | Bồ công anh | `Walk_Dandelion` | `a small clump of dandelions, two fluffy white seed heads and one yellow flower on thin stems with jagged leaves, full and finished on all sides` |

Ghi chú: hoa / bồ công anh ra thưa thì dùng ảnh cụm dày (như kinh nghiệm tán cây 12/12). Bướm, đom đóm, lá rơi, sao băng
dựng bằng code, không cần gen.
