# PawAI — Model còn dựng bằng code (chưa có GLB)

Soát ngày **23/12/2026** trên `claude/element-habits`, sau khi làm lại vườn và đường đi dạo: so từng ô trong code (`PropCatalog` 85 ô, `SceneryCatalog` 34 ô,
`MonsterModelCatalog`) với file thật trong `Assets/PawAI/Resources`. **Không còn món nào người chơi nhìn thấy là khối tạm trong vườn, đi dạo, bãi săn 1–3.**

**Đây là danh sách duy nhất cần xem khi gen đợt sau.** Các file `GARDEN_MODELS_TODO`, `MEAL_MODELS_TODO`, `SHOP_MODELS_TODO`,
`WALK_MODELS_TODO`, `MODEL_GEN_PLAN` giữ lại để tra cỡ, prompt và cách gen của các đợt trước.

| Nhóm | Tổng ô | Đã có model | Còn dựng bằng code |
|---|---|---|---|
| Mèo (`Pets/Species`) | 12 | 12 | 0. Có thể gen thêm bản riêng Dễ thương / Ngầu, không bắt buộc (mục 6) |
| Đồ vật (`Garden/Props`) | 85 | 66 | 19: 8 món vườn rau (bản code có lá thật, mục 4), 3 dùng chung model khác (mục 2), 8 đang ẩn (mục 3) |
| Cảnh vật (`Garden/Models`) | 34 | 2 (`House_FoodHut`, `Plant_Mushroom`) | 32: bản code làm lại 23/12, đẹp hơn model gen đợt trước (mục 4) |
| Quái (`Battle/Monsters`) | 10 | 7 | 3 (chỉ gặp ở Leo tháp; 22/12 đã dựng lại thành lưới da liền, không bắt buộc gen) |

## 1. Đã xong đợt 23/12 (không cần gen nữa)

20 món dựng bằng Blender theo đúng ánh sáng + bảng màu vườn (`Tools/Blender/model_kit.py`, `garden_build.py`), đều là FBX có ảnh màu trong `Garden/Props`:

| Món | Tên file | Phần tách |
|---|---|---|
| Cối xay gió | `Decor_Windmill` | `Blades` quay theo gió |
| Rương kho báu | `Prop_TreasureChest` | `Lid` bật nắp khi đào trúng |
| Bóng cao su | `Toy_Ball` | — |
| Tô cháo, đĩa pate | `Prop_Porridge`, `Prop_Pate` | mặt cháo / miếng pate vơi dần khi bé ăn |
| Gốc cây có sổ da | `NotebookStump` | — |
| Vòm hồng | `Decor_FlowerArch` | — (vườn nào cũng có, bắc qua đầu lối dạo ven hồ) |
| Dây lồng đèn lụa (thay bản 18/12) | `Decor_Lanterns` | 3 lồng đung đưa, sáng khi tối |
| Góc cát có cào + đá viền | `Garden_SandCorner` | — |
| Cầu gỗ, đèn đá, đèn bão, đèn hiên, thùng nước mưa, kệ củi, chậu hoa, nhà chim | `Garden_Bridge`, `Garden_StoneLantern`, `Garden_NightLamp`, `Garden_HutLamp`, `Garden_Barrel`, `Garden_WoodPile`, `Garden_Pots`, `Garden_BirdHouse` | đèn sáng khi tối |
| Miếu mèo đá, gốc cây rỗng, giàn hoa tím (chốn nhỏ trên đường đi dạo) | `Walk_CatShrine`, `Walk_HollowTree`, `Walk_Pergola` | đèn trong miếu, nấm sáng, chùm hoa do game vẽ thêm |

Dựng lại 1 món: `blender -b --factory-startup -P Tools/Blender/garden_build.py -- Assets/PawAI/Resources/Garden/Props <Tên> --tex 1024`.

## 2. Có thì tốt, không bắt buộc

⚠ = code **chưa có chỗ nạp** file này, thả file vào chưa hiện. Gửi GLB qua chat, mình nối code (`MonsterModelCatalog`, `MonsterView`) cùng lúc với tách phần.

| Món | Tên file | Hiện nay | Prompt |
|---|---|---|---|
| Thủ Lĩnh Heo Rừng (trùm tầng 30, cao 1,45 m, dài ~2,7 m, ≤ 8.000 tam giác, tách 4 chân) | `Mon_BoarChief` ⚠ | lưới da liền dựng bằng code (`MonsterSculpt`), có xương: chân chạy, bờm lửa, chớp khi trúng đòn | `a big wild boar boss standing on four legs, dark brown fur, long curved tusks, a mane of flames along its back, angry eyes` |
| Heo Rừng (tầng 25, 28, 44, 62, 64, 65, 72, 78; cao 0,77 m, dài ~1,4 m, ≤ 2.500 tam giác, tách 4 chân) | `Mon_Boar` ⚠ | như trên, lông đổi màu theo vùng | `a cute chubby wild boar monster standing on four short legs, small white tusks, pink snout, angry eyes, body in plain light grey so it can be recolored` |
| Người Đá Pha Lê (trùm tầng 40, cao 2,34 m, ≤ 8.000 tam giác, tách `Arm0`, `Arm1`) | `Mon_CrystalGolem` ⚠ | lưới tinh thể cắt cạnh dựng bằng code (`MonsterCrystal`), tay vung, gai phát sáng | `a giant crystal golem boss, body made of cyan and lilac crystal blocks, big arms held apart from the body, crystal spikes on the shoulders, glowing white eyes` |
| Người Đá Dung Nham (trùm tầng 50) | `Mon_LavaGolem` ⚠ | dùng model `Mon_StoneGolem` với ảnh da tô lại (`Mon_LavaGolem_Albedo.jpg`): đá nứt dung nham, phần rực tự sáng | `a giant lava golem boss, dark basalt rock body with glowing orange lava cracks, big arms held apart from the body, small rock wings on its back` |
| ~~Hình nộm Thường / Khó riêng~~ (không cần nữa: 26/12 vườn chỉ còn 1 hình nộm) | `Dummy_1`, `Dummy_2` | dùng chung `Dummy_0`, khác nhau ở màu khăn quàng | như `Dummy_0`, thêm giáp gỗ (`Dummy_1`) hoặc giáp sắt (`Dummy_2`) |
| Ghế gỗ của vườn | `Decor_Bench` | mượn `Walk_Bench` (đã là model thật); vườn nào cũng có sẵn | `a rustic wooden garden bench` |
| **Quái cho map 4–10 (G96, 27/12)**: Heo Rừng, Thủ Lĩnh Heo Rừng, Người Đá Pha Lê ở 3 dòng trên giờ gặp cả khi săn (map 4, 5, 8, 9, 10), nên ưu tiên gen trước. Muốn map 6–10 có quái riêng thì gen thêm: chất nhờn vàng, nấm đêm, người đá băng, heo sấm, người đá sao | tên đặt khi nối code | dùng lại model map 1–3 đổi màu | 1 model mỗi con, cùng dáng con gốc |
| Cảnh riêng cho map 4–10: **đã dựng bằng code** (27/12, `HuntLandsParts.cs`). Model gen thêm sẽ đẹp hơn: cổng sao, cối xay gió, bù nhìn, người tuyết, cuộn rơm, cụm pha lê lớn | chưa có ô | bản dựng bằng code, dùng được luôn | gen sau, không bắt buộc |
| ~~Bãi săn chương 4–5~~ (27/12: đã có, 3 bãi nền đổi màu) | chưa có ô | còn là sân khối đơn giản (`ArenaBuilder`), Phase 1 chỉ mở 3 chương nên chưa ai thấy; chương 1–3 đã làm lại 23/12 | mình dựng được bằng code + Blender như chương 1–3, chưa làm |
| Sân 1vs1 (sới hội làng, ngày / chiều / tối) | không cần | lưới code làm lại 23/12 (`DuelCourt`, `DuelCourtBuild`, GDD G65) | không cần gen |
| Bãi Leo tháp (10 kiểu theo nhóm tầng) + tháp 3D ở bản đồ | không cần | lưới code làm lại 22/12 (`TowerSpire`, `TowerArenaScenery`, GDD G63): sân đá có ấn sáng, cảnh quanh sân, trời riêng | không cần gen |

## 3. Đang ẩn, chưa cần gen

Tính năng của các món này đang tắt, gen bây giờ cũng không ai thấy. Prompt có sẵn ở `Docs/MODEL_GEN_PLAN.md`.

| Tên file | Món | Ẩn vì |
|---|---|---|
| `Acc_Bow`, `Acc_Beanie`, `Acc_Scarf`, `Acc_Crown` | nơ, mũ len, khăn quàng, vương miện | quầy không bán phụ kiện (`Features.DurableGoods`) |
| `Toy_FeatherWand` | cần lông vũ (máy thổi bong bóng đã dựng bằng code 24/12, `garden_build.py`) | quầy không bán đồ chơi vườn (`Features.DurableGoods`) |
| `Prop_CookPot`, `Prop_DishBowl` | nồi nấu, bát món nấu | bếp nhỏ (`Features.Kitchen`) |
| (chưa có ô) | bia đá khu tưởng niệm | `Features.Memorial` |
| 11 loài khác × 12 model | Chó, Thỏ, Cáo... | Phase 1 chỉ có Mèo (`Features.AllSpecies`); đối thủ trong tháp cũng dùng model Mèo |

Người chơi cũ đã mua phụ kiện / đồ chơi từ trước vẫn thấy bản khối code của món đó.

## 4. Giữ bằng code (không gen)

| Ô | Lý do |
|---|---|
| `Flower_Daisy / Poppy / Bluebell / Lavender / Buttercup` | gần 250 khóm, mỗi khóm ≤ 150 tam giác: model AI giảm tới mức đó sẽ vỡ hình |
| `Tree_*`, `Bush_*`, `Rock_*`, `Plant_Reeds`, `Clump_*` | 23/12 làm lại bằng ảnh lá thật (`FoliageAtlas.png`): từng lá rung theo gió, tán thưa ra khi che bé. Model gen đợt trước giảm còn vài nghìn tam giác thì lá dính thành cục, nên đã gỡ |
| `FarmBed`, `Crop_Seeds`, `Crop_Strawberry*`, `Crop_Carrot*`, `Crop_Blueberry*` | 23/12 làm lại bằng code (`CropGen`): đất ngấm nước theo từng luống, cây lớn dần tại chỗ, quả đếm được |
| `FarTree_Broadleaf`, `FarTree_Pine` | ~280 cây rừng xa, 200–240 tam giác mỗi cây |
| `Fence_Post`, `Fence_Rails`, `Fence_GatePost` | phải thẳng hàng theo lối và dốc đất |
| `Plant_LilyPad`, `Plant_Lotus` | nằm trên mặt nước; sen nở / khép theo giờ chỉ chạy với bản code |
| `Rock_Small`, `Stone_Step` | cuội và phiến đá lối mòn ≤ 350 tam giác, rất nhiều hòn |
| Khăn lau | 26/12 làm lại bằng vải mô phỏng (`TowelCloth`): khăn phải rủ, gấp, dồn nếp theo thân từng bé, model gen là khối cứng không uốn được |
| Ụ đất + hố đào, cỏ, địa hình, nước, trời, bướm, chuồn chuồn, lá rơi | đổi hình theo thân bé / mặt đất / giờ giấc |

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

## 6. Mèo bản riêng cho 2 hướng Dễ thương / Ngầu (24/12, không bắt buộc)

12 model đang có đã mặc được DNA và nắn được theo 2 hướng (GDD G67, ảnh `Docs/art/20_phong_cach_ngau_de_thuong.jpg`). Nắn lưới chỉ đổi được mắt, má, tai, ngực, chân;
muốn khác hẳn về dáng (mèo bông tròn xoe, mèo chiến binh cơ bắp) thì gen thêm bản riêng. **Code đã có chỗ nạp:** bé nghiêng về hướng nào từ 0,5 trở lên thì game tìm file có đuôi
`_Cute` / `_Cool` trước, chưa có thì dùng model chung. Gen được con nào thả con đó, không cần đủ bộ.

Thứ tự nên gen (làm 2 con đầu, xem trong game có đáng không rồi mới gen tiếp):

| # | Tên file | Phần riêng (`{PHẦN RIÊNG}`) |
|---|---|---|
| 1 | `Cat_Teen_Cute` | `teen kitten, chubby round cheeks, tiny short muzzle, short stubby legs with big round paws, fluffy round chest, thick fluffy tail, sweet gentle face` |
| 2 | `Cat_Teen_Cool` | `teen cat, lean athletic body, long strong legs, broad chest with a short pointed fur ruff, tall sharp ears, angular cheekbones, confident fierce look, sleek tail` |
| 3 | `Cat_Baby_Cute` | `baby kitten, extra big round head, tiny round body like a mochi, very short stubby legs, extra fluffy cheeks, small rounded ears` |
| 4 | `Cat_Adult_<Hệ>_Cute` | câu của hệ ở bảng dưới + `, round chubby body, short legs, big fluffy cheeks, small rounded element parts` |
| 5 | `Cat_Adult_<Hệ>_Cool` | câu của hệ ở bảng dưới + `, muscular athletic body, broad chest, long legs, sharp angular element parts, heroic battle-ready look` |
| 6 | `Cat_Ultimate_<Hệ>_Cute`, `Cat_Ultimate_<Hệ>_Cool` | câu Ultimate ở `Docs/MODEL_GEN_PLAN.md` mục 4 + đuôi như dòng 4 / 5 |

`<Hệ>` là `Fire`, `Water`, `Light`, `Steel`, `Shadow`. Bé Baby nào cũng dễ thương từ 0,6 nên `Cat_Baby_Cute` có mặt là thay luôn `Cat_Baby`
(Child dùng chung khi được chăm). Không cần `Cat_Baby_Cool`: bé Baby không bao giờ tới mức ngầu 0,5, Child thì phải tập chiến đấu rất nhiều.

| Hệ | Câu của hệ |
|---|---|
| Fire | `FIRE element adult cat, two curved black horns with glowing orange tips, flame-shaped tail tip attached to the tail` |
| Water | `WATER element adult cat, small fin behind each ear, fish-fin tail tip attached to the tail, a small crescent-moon gem on the forehead` |
| Light | `LIGHT element adult cat, a golden crest on the forehead, small feathered golden wings folded against the back` |
| Steel | `STEEL element adult cat, silver armor plates fitted tightly on the back, shoulders and forehead, metal rings around the tail` |
| Shadow | `SHADOW element adult cat, dark purple ear tips and tail tip, glowing purple crescent marks on the legs` |

Prompt khung (Gemini ra ảnh nền trắng trước, rồi Hunyuan 3D web Image to 3D như các đợt trước):

```text
Stylized chibi fantasy cat for a 3D mobile pet game, quadruped, {PHẦN RIÊNG},
smooth short plush fur, the whole coat is one plain pale cream color with no stripes, no spots, no darker paws, no darker ears,
only the element parts are colored, two large round open eyes looking straight at the viewer, small pink nose, closed mouth, no whiskers,
full body, single character, standing neutral pose on all four legs, legs clearly separated, head facing straight forward,
tail raised and not touching the body, front three-quarter view, plain white background, soft even lighting,
no shadow, 3D render style, no floating objects, no particles, no ground, no text
```

Khác prompt cũ ở 4 chỗ, đều rút ra từ lỗi của bộ hiện tại:

- **Lông kem trơn cả con**, kể cả chân và tai: hoa văn, chân sẫm, chóp tai do DNA tô. Vẽ sẵn thì bé nào cũng dính.
- **Mắt tròn, mở to, nhìn thẳng:** game vẽ lại mắt đè lên (màu, dáng, đồng tử, chớp mắt), nên cần đúng vị trí chứ không cần đẹp. Đừng gen mắt nheo hay mắt giận, bản Ngầu cũng vậy.
- **Đầu nhìn thẳng trước mặt:** các bản Teen trở lên đang quay đầu sẵn nên phải bù bằng code.
- **Không ria mép:** ria gen ra thành que dày, dính cả màu má hồng và vệt chiến binh.

Hunyuan: có texture, khoảng 50k mặt, xuất GLB, xoay xem 4 phía như mục 5. Đặt đúng tên file, đẩy lên `raw-glb` hoặc gửi qua chat. Phần còn lại mình làm:
`meshy_rig.py` (xương) → tách `_Albedo.jpg` → `eye_lids.py` (khung mắt) → `coat_masks.py` (vùng lông) → xem bằng `Tools/PetPreview`.
