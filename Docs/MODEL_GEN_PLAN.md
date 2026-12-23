# PawAI — Plan model 3D cho Phase 1 (bản release đầu)

> **22/12: danh sách model còn thiếu nay gộp ở `Docs/MODELS_TODO.md`.** File này giữ để tra prompt và cách gen.
> 23/12: vườn làm lại, cây / bụi / đá / lau sậy / cây trồng nay là bản code, model gen cũ của các ô đó đã gỡ (`Docs/RAW_GLB.md`).

Phase 1 = bản release đầu, làm nét những phần chính (Dat chốt 11/12/2026):

- **Thú:** chỉ loài Mèo.
- **Vườn cơ bản:** nhà để ngủ, ao để tắm, nơi ăn, vườn rau, cây, trời mây, nhìn ra một khu vườn.
- **Săn quái:** 3 chapter × 6 màn, có quái nhỏ và trùm.
- **Nhịp game:** Child trong 3 ngày đầu, Teen từ D3, Adult từ D7, Ultimate từ D15; chăm tốt thì nhanh hơn.

- **Cảnh đầu tiên:** người chơi mới vào game thấy quả trứng trong ổ rơm, chạm cho trứng nở ra Mèo Baby (Dat chốt 11/12/2026).

**Đổi công cụ (Dat chốt 11/12/2026, tối):** làm **cả 17 model "cần đẹp" (12 dạng Mèo, trứng, nhà ngủ, 3 trùm) bằng Hunyuan 3D Global**
(https://hy3d.tencent.ai) thay vì mua Meshy Pro. Dat thử `Cat_Teen` thấy ổn. Meshy chỉ còn là dự phòng (cột credit giữ nguyên để tham khảo).
Cách làm trên trang Global ở mục 9.1.

Chia công cụ: **Hunyuan 3D Global** cho thứ cần đẹp, chi tiết, ở gần camera (mèo, trứng, trùm, nhà ngủ); **Hunyuan3D 2.1** (Global hoặc Hugging Face) cho món đơn giản
(cây, bụi, đá, quả, quái nhỏ); còn lại giữ **bản dựng bằng code**. Món làm 2–3 lần vẫn xấu thì chuyển sang Meshy (credit ghi sẵn trong bảng).

Nguồn: `Docs/GDD.md` (G15, G21b), `Docs/SPECIES_SPEC.md` mục 13, `Docs/GARDEN_SPEC.md`, `Docs/MODEL_SPEC.md`, code `ModelCatalog`, `SceneryCatalog`,
`PropCatalog`, `GardenBuilder`, `ArenaBuilder`, `MonsterView`, `Hunt`, `FormSkills`, `SkillFx`, `SpeciesArmor`.

---

## Trạng thái 12/12/2026 (nhánh `claude/hunyuan-models`)

- **Đã vào game (Hunyuan 3D Global):** 12 dạng mèo (Baby, Teen, 5 Adult, 5 Ultimate, rig bằng `meshy_rig.py`); vườn: Tree_Oak, Tree_Pine,
  Tree_Apple, Tree_Cherry, Tree_Willow, Bush_Round, Bush_Flower, Rock_Large, Rock_Medium, Plant_Reeds, Plant_Mushroom, House_FoodHut;
  đồ vật: Zone_Bed, FoodTray, Prop_Apple, Prop_Egg, Prop_EggNest; bãi săn: Arena_DarkTree; quái: Mon_Slime, Mon_Bat, Mon_Mushroom,
  Mon_Golem, Mon_KingSlime, Mon_MushroomKing, Mon_StoneGolem.
- **Bộ nạp mới:** quái `Resources/Battle/Monsters/Mon_<Loại>` (`MonsterModelCatalog` + `MonsterView`: xoay mặt về +X, co về bề cao bản code,
  quái thường tô màu vùng, trùm giữ màu); ổ rơm `Prop_EggNest` (ô đồ vật mới, `EggView`); cây `Arena_DarkTree` (`ArenaBuilder`, rừng nấm, tô tối).
  Cử động từng phần: `Tools/Blender/monster_parts.py` thêm xương Wing0/1 (dơi), Arm0/1 (Golem, StoneGolem: tay tách khỏi hông, khe tách vá kín, mảnh lưới lẻ ở nách đã xóa), Cap (2 nấm);
  `MonsterView` vỗ cánh, giơ tay ra trước (tối đa 120°) rồi đập + vung tay khi đi, mũ phồng dẹt + lắc trễ nhịp. Slime / KingSlime nhún co giãn cả thân. Số tam giác giữ nguyên.
- **17/12/2026:** thêm `Tree_Birch` (vườn + đường dạo), `AdventureSign` (biển Thám hiểm), `Rock_Grey_Large` / `Rock_Grey_Medium` (đá xám bãi săn chương 1 và 3; đã gỡ 23/12). Vườn rau để sau Phase 1.

## Thay đổi so với bản plan trước (cho người viết bộ nạp)

- **Không đổi tên file cũ nào.** "Launch / Đợt 1–3" thay bằng Phase 1 (release đầu) / Phase 2 (skill) / Phase 3 (thêm kiểu).
- **Tên mới:** quái `Mon_Slime`, `Mon_Bat`, `Mon_Mushroom`, `Mon_Golem`, trùm `Mon_KingSlime`, `Mon_MushroomKing`, `Mon_StoneGolem`
  (đuôi = tên trong `MonsterKind`, thư mục đề xuất `Resources/Battle/Monsters/`); cảnh bãi săn `Arena_DarkTree`; trứng `Prop_Egg` và ổ rơm `Prop_EggNest` (`Garden/Props`).
- **`Zone_Bed` đổi hình:** từ đệm tròn thành **nhà ngủ hở mặt trước, có đệm bên trong** (Dat muốn "nhà dùng để ngủ"). Cùng tên, cùng chỗ;
  cần soát chỗ bé nằm (đệm thấp, mái không che bé).
- **Vào Phase 1:** `Tree_Apple`, `Rock_Medium`, `Plant_Reeds`, `Plant_Mushroom`, `Prop_Egg`, `Prop_EggNest`, 5 Ultimate. (`FarmBed`, `Prop_Strawberry`, `Prop_Carrot` thuộc vườn rau: Dat ẩn ở Phase 1, gen sau.)
- **`Prop_Egg` chuyển từ Hunyuan sang Meshy:** trứng nở là cảnh mở đầu game, nhìn gần, nên cần đẹp như mèo. Chỗ của nó bên Hunyuan thay bằng ổ rơm `Prop_EggNest`.
- **Ra khỏi Phase 1 (giữ bản code):** `Mailbox`, `Dummy_0`, `ArenaGate`, `Prop_DishBowl`, `Acc_Bow`, `Acc_Beanie`, `Toy_Ball`. 18/12: quầy hàng bật lại, `Zone_Shop` + hàng quầy `Shop_*` đang gen (`Docs/SHOP_MODELS_TODO.md`).
- Việc code cần làm (0 credit) ở mục 6.

---

## 0. Tóm tắt Phase 1

| Nhóm | Công cụ | Số model | Credit gốc | Có dự phòng gen lại |
|---|---|---|---|---|
| Mèo Baby, Teen, 5 Adult | Hunyuan Global (Meshy dự phòng) | 7 | 245 | ~490 |
| Trứng (cảnh mở đầu game) | Hunyuan Global (Meshy dự phòng) | 1 | 30 | ~60 |
| Nhà ngủ | Hunyuan Global (Meshy dự phòng) | 1 | 30 | ~40 |
| 3 trùm (1 / chapter) | Hunyuan Global (Meshy dự phòng) | 3 | 105 | ~210 |
| 5 Ultimate (cần trước D15 của người chơi đầu) | Hunyuan Global (Meshy dự phòng) | 5 | 175 | ~350 |
| **Cộng nhóm cần đẹp** (credit = nếu làm bằng Meshy) | | **17** | **585** | **~1.150** |
| Vườn: nơi ăn, cây, bụi, đá, ao, vườn rau, ổ rơm đặt trứng | Hunyuan3D 2.1 | 14 | 0 | 0 |
| Săn quái: 4 quái nhỏ + 2 món cảnh bãi săn | Hunyuan3D 2.1 | 6 | 0 | 0 |
| **Cộng Hunyuan** | | **20** | **0** | 0 (chỉ tốn lượt GPU miễn phí) |

- Meshy Pro ~1.000 credit / tháng (reset 00:00 UTC ngày 1, không cộng dồn): **tháng 1** làm mèo tới Adult + trứng + nhà ngủ + 3 trùm (410 gốc, ~800 có dự phòng),
  **đầu tháng 2** làm 5 Ultimate. Ít phải gen lại thì 1 tháng là đủ cả 17.
- Hunyuan miễn phí nhưng tài khoản Hugging Face free chỉ có 5 phút GPU / ngày: khoảng 1–2 món có texture mỗi ngày, 20 món mất ~2 tuần (mục 9).
- Dự phòng: thú, trùm, trứng ×2; đồ vật ×1,3.

---

## 1. Game nhận model ở đâu (kiểm trong code)

| Nhóm | Game đã nạp model ngoài? | Chỗ đặt file |
|---|---|---|
| Thú (12 file / loài) | **Có** (`SpeciesModel.ExternalFolder`, `ModelCatalog`) | `Assets/PawAI/Resources/Pets/Species/Cat_<Giai đoạn>[_<Hệ>].fbx` |
| 34 ô cảnh vật vườn | **Có** (`SceneryUnity`, `SceneryCatalog`) | `Assets/PawAI/Resources/Garden/Models/<Tên ô>.fbx` |
| 34 ô đồ vật: khu chơi, đồ ăn, đồ chơi, phụ kiện, trang trí | **Có** (`PropCatalog`, `PropModels`) | `Assets/PawAI/Resources/Garden/Props/<Tên ô>.fbx` |
| Trứng + ổ rơm (Phase 1), bia mộ (sau) | **Chưa**: dựng bằng khối trong code (`LifecycleViews.EggView`) | đề xuất `Resources/Garden/Props/Prop_Egg.fbx`, `Prop_EggNest.fbx` |
| Model skill, mảnh giáp | **Chưa**: khối hộp + hạt sáng trong `SkillFx`, `HuntFx`, `SpeciesArmor` | đề xuất `Resources/Battle/Fx/<Tên>.fbx` |
| Quái săn + trùm (Phase 1) | **Chưa**: khối cơ bản + hoạt cảnh code trong `MonsterView` | đề xuất `Resources/Battle/Monsters/Mon_<Loại>.fbx` |
| Cảnh quanh bãi săn (Phase 1) | **Chưa**: khối cơ bản trong `ArenaBuilder.BuildClearing` | dùng lại ô cảnh vật `Garden/Models/` + `Arena_DarkTree` |
| Điểm mốc đi dạo, bạn nhỏ | **Chưa** | — |

Món thuộc nhóm "Chưa" cần bộ nạp (không tốn credit): có file thì thay khối code, không có thì giữ bản code, như cách làm cảnh vật.

### 1.1. Bộ nạp đồ vật (`Garden/Props`)

- **Tên file** = tên ô trong bảng các phase (`Zone_Bed.fbx`, `Prop_Apple.fbx`…). Thêm kiểu khác cho cùng ô: `<Tên>_2` … `<Tên>_4`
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

**Trộn model AI với bản code:** cả hai được đổi sang cùng vật liệu, shader của game nên ánh sáng, gió lay giống nhau. Chỗ dễ lệch nhất là
cây AI đứng cạnh cây code: vì vậy các ô cây chưa có file mượn `Tree_Oak` / `Tree_Pine` (mục 6, việc code số 3).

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
   **Món đơn giản (cây, bụi, đá, quả, quái nhỏ…) dùng Hunyuan3D 2.1, 0 credit**: cùng ảnh Gemini, cách làm ở mục 9.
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

**Quái săn + trùm** — thay `{PHẦN RIÊNG}`:

```text
cute but slightly menacing forest monster for a cozy 3D mobile pet game, stylized chunky shapes, big readable silhouette,
{PHẦN RIÊNG},
full body, single character, standing neutral pose, limbs and wings clearly separated from the body, front three-quarter view,
plain white background, soft even lighting, no shadow, 3D render style, no floating objects, no particles, no ground, no text
```

- Quái nhỏ: thêm `body in plain light grey so it can be recolored` (game tô màu theo chapter, 1 model dùng cho cả 3 chapter).
- Cánh, tay, mũ nấm phải tách rõ khỏi thân: mình cắt thành phần riêng trong Blender để code cho vỗ cánh, giơ tay, phồng mũ.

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

## 4. Phase 1 — danh sách cần đẹp (17 model): Hunyuan 3D Global, Meshy dự phòng (585 credit)

Làm theo thứ tự bảng: `Cat_Teen` trước để thử cả đường ống (rig, shader lông kem, glow), rồi trứng và Baby (đủ cảnh mở đầu game), 5 Adult, nhà ngủ,
3 trùm, cuối cùng 5 Ultimate. Thú: prompt khung "Thú (Mèo)"; trùm: prompt khung "Quái săn + trùm"; trứng, nhà ngủ: prompt khung "Đồ vật".

| # | Model | Tên file | Công cụ | Credit | Tam giác | Phần riêng prompt |
|---|---|---|---|---|---|---|
| 1 | Mèo Teen | `Cat_Teen` | Hunyuan Global | 35 | ≤ 15.000 | `teen stage, growing body, medium legs, small horn buds starting to show, slightly lankier than a kitten` |
| 2 | Trứng mèo (cảnh mở đầu game) | `Prop_Egg` | Hunyuan Global | 30 | ≤ 3.000 | `a large cute pet egg, smooth glossy pale cream shell, soft round light-grey speckles, slightly pointed top, standing upright, no cracks, no stand` |
| 3 | Mèo Baby (+ Child) | `Cat_Baby` | Hunyuan Global | 35 | ≤ 15.000 | `baby stage, very big round head, tiny round body, short stubby legs, no horns, extra fluffy, kitten` |
| 4 | Mèo Hỏa Ngục (Adult Lửa) | `Cat_Adult_Fire` | Hunyuan Global | 35 | ≤ 15.000 | `FIRE element adult, balanced body, long legs, two curved black horns with glowing orange tips, glowing ember stripes along the back, ember-orange tail tip` |
| 5 | Mèo Thủy Nguyệt | `Cat_Adult_Water` | Hunyuan Global | 35 | ≤ 15.000 | `WATER element adult, low long otter-like body, fin-shaped ears, fin tail, short sleek glossy fur, glowing blue spots on the back` |
| 6 | Mèo Thánh Quang | `Cat_Adult_Light` | Hunyuan Global | 35 | ≤ 15.000 | `LIGHT element adult, tall elegant slim legs, very fluffy fur, one golden glowing horn on the forehead, golden glowing fur tips on ears and tail` |
| 7 | Mèo Thiết Trảo | `Cat_Adult_Steel` | Hunyuan Global | 35 | ≤ 15.000 | `STEEL element adult, stocky sturdy body, thick legs, silver armor plates fitted on the back and shoulders, two short metal horns, round ears` |
| 8 | Mèo Dạ Ảnh | `Cat_Adult_Shadow` | Hunyuan Global | 35 | ≤ 15.000 | `SHADOW element adult, slender long body, glowing purple stripes on the back, three long dark horns, glowing red eyes` |
| 9 | Nhà ngủ của bé (ô ổ ngủ) | `Zone_Bed` | Hunyuan Global | 30 | ≤ 4.000 | `a cozy wooden pet house for a cat, open front with a wide round doorway, a big soft round cushion inside clearly visible and low to the ground, small tiled roof, about 2.5 meters wide, seen from the front` |
| 10 | Trùm chapter 1: Vua Chất Nhờn | `Mon_KingSlime` | Hunyuan Global | 35 | ≤ 8.000 | `a big king slime boss wearing a small golden crown, glossy round jelly body, big eyes, wide grin` |
| 11 | Trùm chapter 2: Chúa Nấm | `Mon_MushroomKing` | Hunyuan Global | 35 | ≤ 8.000 | `a giant mushroom king boss, huge purple cap with glowing spots, thick stem body with two short arms, a ring of tiny mushrooms like a crown, angry eyes` |
| 12 | Trùm chapter 3: Người Đá Sương | `Mon_StoneGolem` | Hunyuan Global | 35 | ≤ 8.000 | `a giant misty pale stone golem boss, massive arms held apart from the body, moss and small crystals on the shoulders, glowing teal eyes and runes` |
| 13 | Mèo Hỏa Ngục tối thượng | `Cat_Ultimate_Fire` | Hunyuan Global | 35 | ≤ 15.000 | `ultimate FIRE form, majestic and larger, long legs, a short flame-shaped mane attached around the neck, two large curved black horns with glowing tips, glowing ember stripes, flame-shaped tail tip attached to the tail` |
| 14 | Mèo Thủy Nguyệt tối thượng | `Cat_Ultimate_Water` | Hunyuan Global | 35 | ≤ 15.000 | `ultimate WATER form, majestic, long otter-like body, large fin ears, flowing fin tail, a crescent-moon crest attached on the forehead, glowing blue spots` |
| 15 | Mèo Thánh Quang tối thượng | `Cat_Ultimate_Light` | Hunyuan Global | 35 | ≤ 15.000 | `ultimate LIGHT form, tall and regal, very fluffy fur, one long golden glowing horn, small feathered golden wings folded against the back, golden fur tips` |
| 16 | Mèo Thiết Trảo tối thượng | `Cat_Ultimate_Steel` | Hunyuan Global | 35 | ≤ 15.000 | `ultimate STEEL form, heavy and sturdy, full silver armor plates fitted on back, shoulders and legs, metal helmet plate on the forehead, two thick metal horns, round ears` |
| 17 | Mèo Dạ Ảnh tối thượng | `Cat_Ultimate_Shadow` | Hunyuan Global | 35 | ≤ 15.000 | `ultimate SHADOW form, slender and elegant, three long dark horns with glowing purple tips, glowing purple stripes, wispy dark fur tufts on the shoulders attached to the body, glowing red eyes` |

- `Cat_Teen` đã dựng trên web ở gói Free nên là CC BY 4.0 (dùng thương mại được, phải ghi công Meshy): dùng để thử, bản phát hành dựng lại trên Pro (35).
- Trùm giữ màu riêng, không bị tô theo chapter. Tay, mũ nấm mình tách phần trong Blender để code cho đập đất, phồng mũ (mục 6).
- Thiếu file Ultimate thì game dùng tạm model Adult cùng hệ (`ModelCatalog.Candidates`), không lỗi.
- **Trứng:** đốm để xám nhạt để game tô theo màu lông trong DNA của bé sắp nở (code hiện tại cũng tô đốm theo màu lông), vỏ ngả 25% về màu đó.
  Không cần gen trứng nứt: mình cắt trứng trong Blender theo đường răng cưa ở ~60% chiều cao thành 2 phần tên `ShellTop`, `ShellBottom`;
  vết nứt lan dần trước khi vỡ vẽ bằng code (đường sáng trên vỏ). 1 model trứng dùng cho mọi lần nở, cả trứng sau khi thú mất.

---

## 5. Phase 1 — danh sách Hunyuan3D 2.1 (20 model, 0 credit)

Ảnh Gemini dùng prompt khung "Đồ vật" (vườn) hoặc "Quái săn + trùm" (quái nhỏ), rồi làm theo mục 9. Cột "Tam giác" là số nhập vào ô **Target Face Number**.

| # | Model | Tên file | Nếu phải chuyển sang Meshy (credit) | Tam giác (Target Face Number) | Phần riêng prompt |
|---|---|---|---|---|---|
| 1 | Nơi ăn: nhà gỗ chòi ăn | `House_FoodHut` | 30 | ≤ 6.000 | `a cozy small wooden cottage with a tiled roof, front door, small window, chimney, seen from the front, door clearly visible` |
| 2 | Nơi ăn: khay đồ ăn | `FoodTray` | 20 | ≤ 1.500 | `a round wooden food tray about 1 meter wide with a few red apples on it` |
| 3 | Nơi ăn: quả táo | `Prop_Apple` | 20 | ≤ 800 | `a single shiny red apple with a small leaf on the stem` |
| 4 | Cây sồi (mọi cây lá rộng mượn) ✅ **xong 11/12** (`Art/Raw/Tree_Oak.glb` → FBX 4.750 tam giác, cao 3,8 m) | `Tree_Oak` | 30 | ≤ 5.000 | `a single broad oak tree, thick gnarled trunk, wide rounded canopy of leaf clusters, full and finished on all sides` |
| 5 | Cây thông | `Tree_Pine` | 30 | ≤ 4.000 | `a lush pine tree, layered conical branches, straight brown trunk, full and finished on all sides` |
| 6 | Cây táo (có quả) | `Tree_Apple` | 30 | ≤ 6.500 | `a small apple tree with red apples clearly visible in the canopy, short trunk, full and finished on all sides` |
| 7 | Bụi lá tròn | `Bush_Round` | 20 | ≤ 400 | `a round leafy garden shrub, full and finished on all sides` |
| 8 | Đá lớn (cả bờ ao) | `Rock_Large` | 20 | ≤ 600 | `a natural mossy grey boulder, full and finished on all sides` |
| 9 | Đá vừa | `Rock_Medium` | 20 | ≤ 400 | `a flat natural grey rock with a little moss, full and finished on all sides` |
| 10 | Ao: lau sậy | `Plant_Reeds` | 20 | ≤ 300 | `a clump of cattail reeds` |
| 11 | Vườn rau: luống | `FarmBed` | 20 | ≤ 1.500 | `an empty rectangular raised garden bed with wooden edges and dark soil` (để sau: vườn rau ẩn ở Phase 1) |
| 12 | Vườn rau: dâu tây | `Prop_Strawberry` | 20 | ≤ 800 | `a single plump red strawberry with green leaves` (để sau: vườn rau ẩn ở Phase 1) |
| 13 | Vườn rau: cà rốt | `Prop_Carrot` | 20 | ≤ 800 | `a single orange carrot with leafy green top` (để sau: vườn rau ẩn ở Phase 1) |
| 14 | Ổ rơm đặt trứng (cảnh mở đầu) | `Prop_EggNest` | 20 | ≤ 1.500 | `a round cozy straw nest with soft fluffy cream lining inside, low and wide, empty` |
| 15 | Quái nhỏ: Chất Nhờn | `Mon_Slime` | 20 | ≤ 1.500 | `a cute round jelly slime monster, big eyes and a small mouth, glossy body, body in plain light grey so it can be recolored` |
| 16 | Quái nhỏ: Dơi Rừng | `Mon_Bat` | 20 | ≤ 1.500 | `a cute chubby forest bat monster, big ears, small fangs, two wide wings spread out to the sides, body in plain light grey so it can be recolored` |
| 17 | Quái nhỏ: Nấm Độc | `Mon_Mushroom` | 20 | ≤ 1.500 | `a cute walking mushroom monster, big round cap with white spots, angry eyes on the stem, short stubby legs, body in plain light grey so it can be recolored` |
| 18 | Quái nhỏ: Đá Rêu | `Mon_Golem` | 20 | ≤ 2.500 | `a chunky mossy stone golem monster, small head, big round arms hanging apart from the body, short legs, body in plain light grey so it can be recolored` |
| 19 | Bãi săn chapter 2: cây rừng tối | `Arena_DarkTree` | 30 | ≤ 3.000 | `a dark twisted forest tree, thick trunk, mossy roots, a few dark leaf clumps, full and finished on all sides` |
| 20 | Bãi săn chapter 2: cụm nấm | `Plant_Mushroom` | 20 | ≤ 800 | `a cluster of three red-cap mushrooms with white spots, full and finished on all sides` |

- Đá có thể chỉ bấm **Gen Shape** (không texture, tốn ít GPU hơn): mình gán màu đá trong Blender.
- Quái nhỏ thân xám nhạt để game tô màu theo chapter: 1 model dùng cho cả 3 chapter.
- Cây khác (bạch dương, anh đào, liễu), bụi hoa mượn `Tree_Oak` / `Bush_Round` đổi cỡ, xoay, màu (việc code số 3).

---

## 6. Phase 1 — giữ bằng code + việc code cần làm

**Giữ bằng code (không gen):** địa hình, cỏ; **mặt nước ao** + lá sen (shader nước của game đẹp hơn model); **trời, mây** (bầu trời theo giờ, mây khối
mềm: đã khớp ngày / đêm, model AI không làm tốt hơn); cây rau đang lớn trên luống; hoa, rào, cây xa; nền bãi săn, vùng đỏ báo đòn; mọi hiệu ứng chiêu;
quầy hàng, hòm thư, bù nhìn, cổng đấu trường, đồ chơi, phụ kiện, bia mộ (Phase 1 giữ bản code).

**Việc code cần làm (0 credit, chưa làm):**

1. **Bộ nạp quái** `Resources/Battle/Monsters/Mon_<Loại>`: thay khối trong `MonsterView`; co theo `Size` của loại quái; cho chạy các phần có tên
   `WingL` / `WingR` (dơi), `Cap` (nấm, Chúa Nấm), `ArmL` / `ArmR` (Đá Rêu, Người Đá Sương); không có phần thì cả thân nảy / nghiêng.
   Quái nhỏ tô theo màu chapter (bảng màu đã có trong `MonsterView.BodyColor`), trùm giữ màu.
2. **Cảnh bãi săn theo chapter** (`ArenaBuilder.BuildClearing`): vòng cảnh quanh bãi lấy model từ ô cảnh vật đã có. Chapter 1: `Bush_Round`, `Rock_Large`
   + hoa code; chapter 2: `Arena_DarkTree`, `Plant_Mushroom`; chapter 3: `Plant_Reeds`, `Rock_Medium` tô ướt + sương code. Nền bãi, trời giữ code.
3. **Mượn model cùng nhóm**: ô cảnh vật chưa có file thì mượn model cùng nhóm (cây lá rộng → `Tree_Oak`, bụi hoa → `Bush_Round`), đổi cỡ, xoay, màu
   theo hạt giống. `SceneryModels` hiện chỉ đọc đúng tên ô và `_2`..`_4`.
4. **Trứng** `Prop_Egg` + ổ `Prop_EggNest` cho cảnh nở (`LifecycleViews.EggView`): thêm 2 ô vào `PropCatalog`; nạp model thay khối cầu, tô đốm theo
   màu lông DNA; khi nở cho `ShellTop` bật lên, `ShellBottom` ở lại, bé Baby trèo ra; thiếu file thì giữ trứng khối như cũ. Đặt ổ trứng trước cửa
   nhà ngủ `Zone_Bed` (hiện trứng nằm giữa ô ổ ngủ, nhà có mái sẽ che). Dòng cảnh mở đầu game (chạm, nứt, nở, đặt tên) đang làm ở việc nhịp game.
5. **Nhà ngủ** `Zone_Bed`: soát chỗ bé nằm khi model là nhà có mái.
6. **Săn quái 3 chapter × 6 màn** (hiện 5 vùng × 5 màn): xem mục 7.

---

## 7. Phase 1 — săn quái 3 chapter × 6 màn

Bãi săn là bãi rừng tròn bán kính 6 m nhìn chéo từ trên xuống (G21b), không cần cả bản đồ 3D. Mỗi chapter chỉ cần đổi **màu nền + vòng cảnh quanh bãi**
(việc code số 2). Màn chọn chapter / màn là màn hình 2D: ảnh nền vẽ bằng Gemini (0 credit) + nút màn bằng code.

| Chapter | Vùng (cảnh) | Bé tương ứng (nhịp mới) | Quái nhỏ | Trùm (màn 6) | Model cảnh mới |
|---|---|---|---|---|---|
| 1 | Đồi Cỏ Gió | Baby / Child (D0–3) | Chất Nhờn, Dơi Rừng | Vua Chất Nhờn | không (dùng lại bụi, đá vườn) |
| 2 | Rừng Nấm | Teen (D3–7) | Nấm Độc, Chất Nhờn, Dơi Rừng | Chúa Nấm | `Arena_DarkTree`, `Plant_Mushroom` |
| 3 | Hồ Sương | Adult (D7+) | Đá Rêu, Chất Nhờn, Dơi Rừng, Nấm Độc | Người Đá Sương | không (dùng lại lau sậy, đá vừa) |

- **Cần gen: 4 quái nhỏ (Hunyuan) + 3 trùm (Meshy) = 7 model quái.** Đúng bộ quái code đang dùng cho 3 vùng đầu; mỗi chapter tô màu khác nên đỡ lặp.
  Heo Rừng, Người Đá Pha Lê, Heo Lửa Đầu Đàn để chapter 4–5 sau Phase 1.
- Code: đổi 5 vùng × 5 màn thành 3 chapter × 6 màn (màn 1–5 quái nhỏ đông dần, màn 6 trùm), cân lại bằng bot `Tools/HuntBalance` theo nhịp mới.
- Muốn thêm đa dạng không tốn model: biến thể quái theo chapter bằng màu + cỡ + gắn đồ nhỏ (sừng, lá) bằng code.

---

## 8. Phase 1 còn thiếu gì (ngoài model)

- **Cảnh trứng nở mở đầu game:** model `Prop_Egg` (Meshy) + `Prop_EggNest` (Hunyuan) ở mục 4, 5; vết nứt, mảnh vỏ, hạt sáng bằng code.
  Dòng cảnh (người chơi mới vào thấy trứng, chạm cho nở, đặt tên) làm cùng việc nhịp game và hướng dẫn người mới.
- **Icon giao diện** (đồ ăn, nút chiêu, màn chọn chapter, tiền): ảnh 2D vẽ bằng Gemini, 0 credit, cần đồng bộ phong cách với model.
- **Âm thanh:** tiếng mèo, tiếng đánh, nhạc vườn / nhạc săn; chưa có trong plan model.
- **Hoạt cảnh mèo:** rig bằng `meshy_rig.py`, chuyển động do code; soát lại với model thật ở bước `Cat_Teen`.
- Model skill (Phase 2) không bắt buộc: chiêu hiện là hạt sáng bằng code, đã chơi được.

---

## 9. Hướng dẫn Hunyuan3D 2.1 trên Hugging Face

Trang chính thức của Tencent: https://huggingface.co/spaces/tencent/Hunyuan3D-2.1 (các tên nút dưới đây lấy từ mã nguồn trang, đọc ngày 7/12/2026).

1. **Đăng nhập Hugging Face** (tạo tài khoản free nếu chưa có). Free được 5 phút GPU mỗi ngày, chưa đăng nhập chỉ 2 phút; hết thì chờ 24 giờ kể từ lần
   dùng đầu tiên trong ngày.
2. **Ảnh vào:** ảnh Gemini 1 món, nền trắng, nhìn chéo 3/4 (prompt khung mục 3). Kéo vào ô **Image**. Để bật **Remove Background**.
3. **Advanced Options:**
   - **Inference Steps** 30 (mặc định), **Guidance Scale** 5.0, **Number of Chunks** 8000: để nguyên.
   - **Octree Resolution** 256 cho món nhỏ (quả, đá, bụi, quái nhỏ); 384 cho nhà, cây, luống (chi tiết hơn).
   - **Seed:** để **Randomize seed** bật khi thử; ra kết quả ưng thì ghi lại số Seed (tắt Randomize để làm lại y hệt).
4. Bấm **Gen Textured Shape** (có texture, tốn nhiều GPU nhất, mỗi lần tới 3 phút) hoặc **Gen Shape** (chỉ hình, tới 1 phút; dùng cho đá).
   Xoay model trong ô xem: không thủng, không dính cục thừa, mặt trước đúng.
5. **Export:** **File Type** = glb; bật **Simplify Mesh**; **Target Face Number** = cột "Tam giác" ở mục 5; bật **Include Texture**
   (chỉ hiện sau khi gen có texture); bấm **Transform** rồi **Download**.
   **Không tick được Simplify Mesh** (bản có texture hay bị khóa ô này) cũng không sao: tải bản đầy đủ (~40.000 tam giác, ~5 MB), công cụ
   `garden_slots.py fit` tự giảm tam giác và chuyển texture sang lưới mới (làm vậy với `Tree_Oak`, 11/12/2026).
6. **Đặt tên** đúng cột "Tên file" (vd `Tree_Oak.glb`) và gửi qua chat (hoặc đẩy vào `Art/Raw/`). Mình đổi sang FBX, chỉnh trục, đặt vào:
   `Assets/PawAI/Resources/Garden/Models/` (ô cảnh vật), `.../Garden/Props/` (đồ vật, trứng), `.../Battle/Monsters/` (quái), rồi gửi ảnh trong game.
7. **Hàng chờ đầy hoặc hết lượt:** thử lại giờ khác hoặc hôm sau; dùng **Gen Shape** cho món không cần texture; hoặc web chính thức
   https://3d.hunyuan.tencent.com (mình chưa kiểm điều khoản và lượt miễn phí của trang này); hoặc gói PRO của Hugging Face (40 phút GPU / ngày).

### 9.1. Hunyuan 3D Global (hy3d.tencent.ai) — đường chính từ 11/12/2026

Cài đặt Dat dùng khi thử `Cat_Teen` (11/12/2026):

1. Image to 3D với ảnh Gemini (prompt khung mục 3), hình học **1M**.
2. **Retopology: Medium, Quads** (lưới sạch; công cụ Blender tự chia tam giác).
3. **Texture Painting** (texture vẽ lên lưới đã retopo), tải **GLB**, đặt tên đúng cột "Tên file", gửi qua chat hoặc đẩy vào `Art/Raw/`.
4. Mèo: mình chạy `Tools/Blender/meshy_rig.py --stage <Giai đoạn>` (giảm còn ~14.000 tam giác, gắn xương 4 chân, socket) — công cụ đọc GLB bất kỳ,
   không riêng Meshy. Trứng, nhà ngủ: bộ nạp `Garden/Props`. Trùm: chờ bộ nạp quái `Battle/Monsters` (mục 6, việc code số 1; chưa có trong code ngày 11/12).
5. Trang không có ô nào ở mục 9 (Octree, Target Face Number…) thì để mặc định: công cụ Blender tự giảm.

**Watermark:** điều khoản trang Global ghi Tencent có thể gắn dấu AI vào nội dung tạo ra, có thể nhìn thấy được. Mỗi GLB đầu tiên của một loại
(cảnh vật, mèo) được soi texture + lưới trước khi nhập tiếp; thấy dấu thì ghi ở đây và tính cách xoá / làm lại.

**Giấy phép (Tencent Hunyuan 3D 2.1 Community License):** không áp dụng ở **EU, Anh, Hàn Quốc**; sản phẩm có **trên 1 triệu người dùng / tháng**
phải xin giấy phép riêng của Tencent; Tencent không đòi quyền với model bạn tạo ra. **Dat chốt (11/12/2026): không phát hành ở EU, Anh,
Hàn Quốc**, nên dùng Hunyuan được. Nếu sau này mở thêm các nước đó thì làm lại các món Hunyuan bằng Meshy (bảng mục 5 có sẵn credit).

Nguồn: mã nguồn trang `gradio_app.py` (https://huggingface.co/spaces/tencent/Hunyuan3D-2.1/blob/main/gradio_app.py), giấy phép
(https://huggingface.co/tencent/Hunyuan3D-2.1/blob/main/LICENSE), hạn mức GPU (https://huggingface.co/docs/hub/spaces-zerogpu).

---

## 10. Phase 2 — Model cho skill của Mèo (6 model; Hunyuan 0 credit hoặc Meshy 120)

### 10.1. Skill Mèo đang vẽ thế nào (soát `FormSkills`, `SkillFx`, `HuntFx`, `SpeciesArmor`)

| Hệ | Chiêu (kiểu hình) | Đang vẽ bằng | Làm model? |
|---|---|---|---|
| Lửa | Vuốt Lửa (ClawSlash), Đuôi Hỏa Luân (FireTornado), Vồ Hỏa Ngục (PounceImpact), Cửu Mạng Hỏa Miêu / Hỏa Ngục Cửu Trùng (Clones) | hạt sáng, vệt vuốt; phân thân = chính model mèo | Không: lửa, lốc hợp hạt sáng hơn |
| Nước | Vuốt Bọt Nước, Trăng Nước Xoáy (WaterVortex), Mèo Lướt Sóng (WaterJet), Thủy Nguyệt Triều / Hải Nguyệt Đại Triều (Tsunami) | hạt sáng, sóng | Không |
| Ánh Sáng | Vuốt Sao Băng, **Mắt Mèo Thần (Prism)**, Thánh Quang Trảo (Pillar), Thiên Miêu Giáng Thế (Judgement), Thánh Miêu Thiên Quang (Heaven) | hạt sáng; lăng kính là 1 ngôi sao sáng | **Có: khối lăng kính** |
| Thép | Trảo Thép, **Lưỡi Thép Xoay (SpinShield)**, Vồ Thiết Trảo, **Thiết Miêu Bất Hoại (Fortress)**, **Kim Cương Bất Hoại (Citadel)** | lưỡi xoay = 4 ngôi sao sáng; gai thép mọc từ đất = **khối hộp** | **Có: lưỡi thép, gai thép** |
| Bóng Tối | Vuốt Bóng Đêm, Bóng Mèo Lượn (ShadowTornado), Cửu Ảnh Miêu (Clones), Đêm Không Trăng (BlackHole), Vĩnh Dạ (Abyss) | hạt sáng; hố đen = khối cầu + vòng sáng | Không: cầu tối + vòng sáng đã đúng ý |
| Mọi hệ | Thế thủ: Lông Lửa Dựng, Bọt Nước Ôm, Hào Quang Mèo, **Giáp Lông Thép**, Ẩn Vào Bóng; giáp bám người mọc dần theo giai đoạn | giáp = **khối hộp** gắn xương lưng, vai, đầu, chân (`SpeciesArmor`), tô màu theo hệ | **Có: 3 mảnh giáp** |

Lửa, nước, ánh sáng, bóng tối là ánh sáng và chuyển động: model cứng trông kém hơn hạt sáng. Chỉ làm model cho vật rắn: kim loại, pha lê.

### 10.2. Danh sách (món đơn giản: thử Hunyuan trước; Meshy 6 Lite + texture 20 credit / món)

| # | Model | Tên file | Tam giác | Thay cho | Phần riêng prompt |
|---|---|---|---|---|---|
| P2-1 | Gai thép mọc từ đất | `Fx_SteelSpike` | ≤ 300 | khối hộp `SteelSpike` (Pháo đài, Thành trì thép; cả màn săn) | `a single sharp steel spike shard, tall pyramid shape with faceted edges, plain neutral grey metal, no glow` |
| P2-2 | Lưỡi thép xoay | `Fx_SteelBlade` | ≤ 400 | 4 ngôi sao quanh thân (Lưỡi Thép Xoay) | `a curved steel claw blade shaped like a crescent, flat and sharp, plain neutral grey metal, no glow` |
| P2-3 | Lăng kính | `Fx_Prism` | ≤ 300 | ngôi sao sáng trước mặt (Mắt Mèo Thần) | `a floating clear faceted crystal prism, elongated octahedron, transparent glass look` |
| P2-4 | Giáp lưng | `Armor_Plate_Back` | ≤ 600 | khối hộp giáp lưng | `a curved armor plate for an animal back, segmented overlapping scales, rim edge, plain neutral grey metal, no glow` |
| P2-5 | Giáp nhỏ (vai, ống chân) | `Armor_Plate_Small` | ≤ 300 | khối hộp giáp vai, chân | `a small rounded shoulder armor plate with a rim edge and one rivet, plain neutral grey metal, no glow` |
| P2-6 | Mũ giáp đầu | `Armor_Helmet` | ≤ 400 | khối hộp giáp đầu | `a small armored head cap for a cat, plate covering forehead with two ear holes, plain neutral grey metal, no glow` |

- Giáp vẫn mọc dần theo giai đoạn + tô màu hệ bằng code (Lửa đỏ cam, Nước xanh trong, Ánh Sáng vàng kim, Thép bạc, Bóng Tối tím than). Model chỉ thay **hình** mảnh giáp.
- Cần bộ nạp `Resources/Battle/Fx/` cho `SkillFx`, `HuntFx`, `SpeciesArmor` (không tốn credit).
- Dự phòng gen lại ×1,3 ≈ 160 credit.

### 10.3. Model skill cho loài sau (ghi để biết)

Chiêu theo hệ dùng chung (`ElementSkills`, loài chưa có bộ chiêu riêng): Búa thép (khối trụ + hộp), Đinh thép (vệt sáng), Thiên thạch (vệt sáng).
Khi có loài dùng tới: `Fx_SteelHammer` (30), `Fx_SteelDart` (20), `Fx_Meteor` (20) = 70 credit.

---

## 11. Phase 3 — Thêm đồ và kiểu cho vườn (31 model)

Thay dần bản code bằng model. Phần lớn là đồ đơn giản: **thử Hunyuan trước (0 credit)**; cột credit là giá nếu làm bằng Meshy.
Thêm `Tree_Birch`, `Tree_Cherry`, `Tree_Willow`, `Bush_Flower` riêng thì bỏ được bước mượn model.


| Nhóm | Model (tên file) | Credit |
|---|---|---|
| Cây | `Tree_Birch`, `Tree_Cherry`, `Tree_Willow` | 3 × 30 = 90 |
| Bụi, rào | `Bush_Flower`, `Fence_GatePost` | 2 × 20 = 40 |
| Trái cây | `Prop_Blueberry`, `Prop_Pumpkin` | 40 |
| Đồ bếp, thức ăn | `Prop_DishBowl`, `Prop_FruitBasket`, `Prop_CookPot`, `Prop_Porridge` (18/12: hàng quầy `Shop_*` ở `Docs/SHOP_MODELS_TODO.md`) | 80 |
| Đồ chơi | `Toy_Ball`, `Toy_FeatherWand`, `Toy_BubbleMachine` | 60 |
| Phụ kiện | `Acc_Bow`, `Acc_Beanie`, `Acc_Scarf`, `Acc_Crown` | 80 |
| Khu chơi | `Zone_Shop` (30), `Mailbox`, `Dummy_0`, `ArenaGate` (30), `AdventureSign`, `NotebookStump` | 140 |
| Trang trí | `Decor_Lanterns` (30), `Decor_Bench` (20), `Decor_Windmill` (30), `Decor_FlowerArch` (30) | 110 |

Prompt phần riêng:

- `Zone_Shop`: `a small wooden market stall with a striped cloth awning and a counter, seen from the front`
- `Mailbox`: `a cute wooden mailbox on a post, about 1.2 meters tall, rounded red lid`
- `Dummy_0`: `a straw training dummy on a wooden post, about 2 meters tall, cloth wrapped body, neutral beige`
- `ArenaGate`: `a wooden arena gate with two pillars about 2.4 meters tall, a crossbeam with banners, seen from the front`
- `Prop_DishBowl`: `a wooden bowl filled with a smooth colorful stew, no steam`
- `Acc_Bow`: `a pink satin hair bow`
- `Acc_Beanie`: `a knitted beanie hat with a pompom on top, empty, no head inside`
- `Toy_Ball`: `a bouncy rubber ball with two-color stripes`

- `Tree_Birch`: `a slender white birch tree with black bark marks, light airy canopy, full and finished on all sides`
- `Tree_Cherry`: `a cherry blossom tree, pink blossoms, curved dark trunk, wide canopy, full and finished on all sides`
- `Tree_Willow`: `a weeping willow tree, long hanging leafy strands, full and finished on all sides`
- `Bush_Flower`: `a hydrangea bush with big blue-pink flower clusters, full and finished on all sides`
- `Fence_GatePost`: `a wooden gate post about 1.9 meters tall with a lantern fixed on top`
- `Prop_Blueberry`: `a small bunch of three blueberries on a twig with two leaves`
- `Prop_Pumpkin`: `a small round orange pumpkin with a curly stem`
- `Prop_FruitBasket`: `a woven wicker basket, empty, with a handle`
- `Prop_CookPot`: `a small round clay cooking pot with a lid, on three little feet`
- `Prop_Porridge`: `a ceramic bowl of white rice porridge with a wooden spoon`
- `Toy_FeatherWand`: `a cat teaser wand: wooden stick with a short string and a bunch of colorful feathers, the string hangs and touches the feathers`
- `Toy_BubbleMachine`: `a small toy bubble machine box with a round wand opening and a fan, pastel colors`
- `Acc_Scarf`: `a knitted scarf wrapped in a ring shape as if around a neck, empty, ends hanging down`
- `Acc_Crown`: `a small golden crown with three gems`
- `AdventureSign`: `a wooden signpost with two blank arrow boards and a small backpack leaning on the post`
- `NotebookStump`: `a short tree stump with a closed leather notebook lying on top`
- `Decor_Lanterns`: `two wooden posts with a string of round paper lanterns hanging between them`
- `Decor_Bench`: `a rustic wooden garden bench`
- `Decor_Windmill`: `a small wooden garden windmill with four blades` (mình tách cánh trong Blender)
- `Decor_FlowerArch`: `a wooden garden arch covered with climbing pink roses, seen from the front`

Thêm kiểu `_2`.. `_4` cho cây, bụi, đá (cùng giá mỗi kiểu) khi muốn đỡ lặp. 10 món nấu riêng thay bát chung: 9 × 20 = 180.

---

## 12. Về sau (ghi ngắn)

| Phần | Nội dung | Số model | Credit gốc |
|---|---|---|---|
| Loài mới | Mỗi loài mới: 12 model thú (Baby, Teen, 5 Adult, 5 Ultimate) + model skill riêng nếu có. Thứ tự gợi ý theo 4 loài đã làm đẹp trọn: Hổ, Chim, Rắn, Rồng | 12–15 / loài | 420–480 / loài |
| Bia mộ | `Gravestone` (chỉ hiện khi bé mất) | 1 | 20 |
| Chapter 4–5 | Heo Rừng + Heo Lửa Đầu Đàn, Người Đá Pha Lê, cảnh núi lửa, hang pha lê | ~5 | ~130 |
| Đi dạo 1 | Đi dạo vùng 1 Đồi Cỏ Gió: 6 điểm mốc + Thỏ Bông | 7 | 210 |
| Đi dạo 2–5 | 4 vùng đi dạo còn lại: 24 điểm mốc + Sóc Nâu, Vịt Con, Khỉ Tuyết, Đom Đóm Pha Lê | 28 | 840 |

---

## 13. Credit Meshy theo tháng (Pro ~1.000 / tháng)

| Tháng | Làm | Credit |
|---|---|---|
| Tháng 1 | Mèo Baby, Teen, trứng, 5 Adult + nhà ngủ + 3 trùm (410 gốc, ~800 có dự phòng) + bắt đầu Ultimate | ~1.000 |
| Tháng 2 | Phần còn lại 5 Ultimate; dư thì model skill (nếu Hunyuan không đạt) hoặc chuyển món Hunyuan xấu sang Meshy | ~350+ |

Song song (0 credit): 20 món Hunyuan, ~1–2 món / ngày với tài khoản free. Ảnh Gemini chuẩn bị trước trong lúc chờ.

---

## 14. Checklist mỗi model trước khi gửi

- [ ] Ảnh Gemini: đứng thẳng (thú: 4 chân tách rõ, đuôi không chạm thân), nền trắng, không vật bay lơ lửng, không chữ.
- [ ] Meshy / Hunyuan: soi 4 phía, không thủng, không dính chân, mặt rõ.
- [ ] Texture bật, tải **GLB** kèm texture, đặt tên đúng cột "Tên file".
- [ ] Gửi qua chat. Mình rig / fit, ghép game, gửi ảnh trong game để duyệt.
