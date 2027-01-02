> 12/2026: bộ mèo Gen 1 (`PawAI_Gen1_PetKit.fbx`) đã bỏ khỏi game, mèo dùng model Hunyuan trong `Resources/Pets/Species`. Các script `export_kit.py` / `pawai_kit.py` bên dưới chỉ còn để tham khảo; file cũ vẫn còn trong lịch sử git.

# Tools/Blender — Bộ dựng thú PawAI · Gen 1

> **Gen 1** = bộ thú dựng hoàn toàn bằng script này (dùng để build gameplay). **Gen 2** = bộ model đẹp hơn làm sau bằng tool khác, thay vào mà không sửa gameplay.

Bộ script Python chạy trong **Blender** để dựng thú PawAI hoàn toàn bằng code, không cần artist:
thân từ metaball → base mesh + blendshape, tai / đuôi / sừng / mắt sinh theo tham số DNA, lông thật
(particle hair) để render ảnh demo, và xuất **FBX cho Unity**.

## Cần cài

- Blender 4.x (đã chạy với 4.0.2 trên Ubuntu, CPU, không cần GPU).
- Ubuntu: `apt-get install -y --no-install-recommends blender python3-numpy`
- Ghép chú thích ảnh cần `python3` + Pillow.

## Lệnh chạy (đứng ở gốc repo)

Render 1 cảnh (`hero`, `angles`, `variants`, `morph`, `gen1` = 5 dạng Adult của bộ Gen 1). Chất lượng `draft` mất khoảng 20 giây, `final` mất khoảng 10–20 phút trên CPU:

```bash
blender -b --factory-startup --python Tools/Blender/render_demo.py -- hero out/final_hero.png final
```

Gắn tiêu đề + chú thích tiếng Việt (đọc `final_*.png`, xuất `.jpg`):

```bash
python3 Tools/Blender/make_sheet.py out Docs/art
```

Xuất bộ model cho Unity (tạo `PawAI_Gen1_PetKit.fbx` + `PawAI_Gen1_Anchors.json`, khoảng 10 giây):

```bash
blender -b --factory-startup --python Tools/Blender/export_kit.py -- Assets/PawAI/Resources/Pets/Gen1
```

Chỉ xuất lại file mốc neo, giữ nguyên FBX (repo không nặng thêm):

```bash
blender -b --factory-startup --python Tools/Blender/export_kit.py -- Assets/PawAI/Resources/Pets/Gen1 --anchors-only
```

Kiểm tra file FBX vừa xuất: nạp lại, in khung bao từng bộ phận, kiểm tra đuôi gắn sau mông, render ảnh xem trước 5 con kiểu "trong game" (không lông) ra `out/check_kit.jpg`. Dòng `CHECK_RESULT PASS` là đạt:

```bash
blender -b --factory-startup --python Tools/Blender/check_kit.py
```

Render dãy tiến hóa (Baby → Child → Teen → 5 dạng Adult) ra `out/check_kit_forms.jpg`, để xem bộ phận có bám theo dáng thân không:

```bash
blender -b --factory-startup --python Tools/Blender/check_kit.py -- --forms
```

## Vườn 3D (Phase 21)

Chuẩn đầy đủ: `Docs/GARDEN_SPEC.md`. Đứng ở gốc repo.

Ảnh xem trước vườn từ đúng lưới game dựng (PLY + PNG do `Tools/GardenPreview` xuất):

```bash
dotnet run --project Tools/GardenPreview -c Release -- out/garden_preview
blender -b -P Tools/Blender/garden_render.py -- out/garden_preview all out/garden_png
```

34 khuôn FBX ô cảnh vật (`garden_templates/`, đã có sẵn trong repo) + ảnh tham chiếu `Docs/art/16_phase21_khuon_canh_vat.jpg`.
Dòng `TEMPLATES_OK 34 ô` là đạt (mỗi FBX được nạp lại và soát khung bao / tam giác / mốc / ảnh lá):

```bash
dotnet run --project Tools/GardenPreview -c Release -- --slots out/garden_slots
blender -b --factory-startup -P Tools/Blender/garden_slots.py -- templates out/garden_slots Tools/Blender/garden_templates out/garden_slots_png
python3 Tools/Blender/garden_sheet.py out/garden_slots out/garden_slots_png Docs/art/16_phase21_khuon_canh_vat.jpg
```

Đưa model của tool AI (GLB / FBX / OBJ) về đúng chuẩn 1 ô — co về cỡ, đặt gốc, xoay cửa nhà, giảm tam giác, đặt mốc, nhúng texture:

```bash
blender -b --factory-startup -P Tools/Blender/garden_slots.py -- fit cay_soi.glb Tree_Oak out/Tree_Oak.fbx Tools/Blender/garden_templates/slots.json
```

Model AI nhiều tam giác (Hunyuan3D / Meshy chưa Simplify, ~40.000) có ảnh màu: `fit` tự gộp đỉnh, giảm tam giác (lưới nhiều lỗ thì dựng lại
bề mặt bằng voxel trước), mở UV mới và chuyển màu ảnh gốc sang ảnh JPEG 1024 px (`--tex 2048` nếu cần nét hơn, `--no-bake` để giảm thẳng).
Cây có tán xòe rộng hơn 1,2 × tán cây code của ô thì co thêm cho khỏi chạm cây bên cạnh (in dòng "Cây: tán rộng ...").
File gốc của tool AI giữ ở `Art/Raw/` (ngoài Assets, Unity không nạp).

Xem model ngoài trong vườn như game (món có `<thư mục>/<Ô>.fbx` không dựng bằng code mà nạp FBX đặt đúng chỗ / xoay / tỉ lệ của món):

```bash
dotnet run --project Tools/GardenPreview -c Release -- out/garden_preview --models Assets/PawAI/Resources/Garden/Models
blender -b -P Tools/Blender/garden_render.py -- out/garden_preview game_terrace,overview out/garden_png
```

Tự kiểm lệnh `fit` bằng 4 model giả kiểu tool AI, gồm 1 cây dày kiểu Hunyuan (`FIT_TEST_OK` là đạt):

```bash
blender -b --factory-startup -P Tools/Blender/garden_fit_test.py -- Tools/Blender/garden_templates/slots.json out/garden_fit_test
```

## Các file

| File | Việc |
|---|---|
| `pawai_kit.py` | Bộ dựng: thân (metaball → mesh → blendshape), vùng màu, tai, đuôi, sừng, mắt, mũi, miệng, lông, vật liệu |
| `render_demo.py` | DNA mẫu (Kem Cam, Xám Sọc, Trắng Đốm, Đêm Tím, đích Adult Lửa) + dựng cảnh, đèn, camera |
| `export_kit.py` | Xuất FBX cho Unity: xương + thân LOD0 / LOD1 + mọi kiểu bộ phận + file mốc neo JSON |
| `check_kit.py` | Kiểm tra FBX đã xuất (khung bao, đuôi, ảnh xem trước) |
| `make_sheet.py` | Gắn chữ lên ảnh demo |
| `species_kit.py` | Phase 19–20: dựng thú từ bản vẽ kỹ thuật (JSON của `Tools/SpeciesPreview`), ảnh xem trước + FBX khuôn (`species_templates/`) |
| `garden_render.py` | Phase 21: ảnh xem trước vườn từ lưới game (địa hình, hồ, cảnh vật) |
| `yard_film.py` | Phim sân sau (cổng thi đấu, bé với hình nộm) làm nền cho `Tools/FxRender` mode `yard` |
| `towel_film.py` | Phim lau khăn sau tắm: mèo của `Tools/PetPreview` + khăn của `Tools/TowelPreview` |
| `cat_pick_render.py` | Dựng hình 4 bé cho màn chọn mèo (thay máy quay của `CatPickBooth` khi xem ngoài Unity) |
| `coat_bake.py` | Nướng gần đúng màu lông DNA + mắt của khung `Tools/PetPreview` ra ảnh cho Blender |
| `trim_whiskers.py` | 02/01/2027 (G119): cắt râu que của model mèo gen khỏi lưới + ảnh màu, vá mõm. `blender -b --factory-startup -P Tools/Blender/trim_whiskers.py -- Cat_Adult_Fire [--dry]` |
| `mend_mesh.py`, `mesh_sky.py` | G119: tách 2 lớp lưới dùng chung chỗ trên ảnh màu, lật mặt lộn, vá lỗ. `mesh_sky.py` = mặt nào nhìn thấy trời (dùng chung) |
| `close_pinholes.py`, `fbx_arrays.py` | bịt lỗ kim trên lưới; `fbx_arrays.py` = đọc / ghi thẳng mảng số trong FBX, không đụng xương và thiết lập khác |
| `coat_masks.py` | nướng `_Coat` / `_Mark` (vùng lông DNA). Adult / Ultimate phải có `PET_FIXED=<thư mục>` (chạy `Tools/PetPreview` cùng biến đó trước) để dùng xương đã sửa như trong game |
| `garden_slots.py` | Phase 21: khuôn FBX 34 ô cảnh vật (`templates`), đưa model ngoài về chuẩn ô (`fit`), xuất model tự dựng (`export`) |
| `monster_parts.py` | Phase 1: thêm xương phần cho model quái đã khớp cỡ (dơi `bat`: Wing0/1, người đá `golem`: Arm0/1 + tách tay khỏi hông, nấm `mushroom`: Cap), trọng số mượt quanh khớp, ảnh rest / pose / trọng số |
| `garden_sheet.py` | Phase 21: ghép ảnh 34 khuôn thành tấm tham chiếu có chú thích |
| `garden_fit_test.py` | Phase 21: tự kiểm lệnh `fit` (cây tán lệch ×37, nhà cửa nhìn ra trước, thanh rào theo cm sai trục, cây dày kiểu Hunyuan có ảnh) |
| `garden_templates/` | 34 FBX khuôn + `FoliageAtlas.png` (ảnh lá thu nhỏ, khuôn trỏ tới) + `slots.json` (bảng ô cho `fit` / `export`) |
| `model_kit.py`, `garden_build.py` | 23/12: dựng đồ vật vườn bằng code Blender (gỗ, đá, sắt, vải, dây leo) → FBX + ảnh màu nướng sẵn. `garden_build.py -- <thư mục Props> <Tên> --tex 1024 [--png <dir>]` |
| `season_build.py` | 02/01/2027: 16 vật phẩm theo mùa (G118), gọi qua `garden_build.py <Tên> --tex 512 [--png <thư mục>]`. Mùa của từng món ghi ở `SeasonAssets.cs`. |
| `garden_leaves.py` | 23/12: dựng lá / hoa 3D rồi chụp thành `FoliageAtlas.png` 16 ô |
| `walk_leaves.py` | 23/12: cây cỏ hoang của đường đi dạo (thông, phong, cỏ hồng, sao nhái, tử đằng…) → `FoliageWild.png` 16 ô |
| `leaf_tints.py` | 23/12: đo màu trung bình từng ô của 2 ảnh lá → `LeafTints.cs` (ảnh soi bóng quanh ao). Chạy lại sau khi nung lại ảnh lá |
| `garden_textures.py`, `koi_texture.py` | 22–23/12: ảnh vân đất / cỏ / sỏi / đá, vân gỗ đá chung; ảnh vảy cá koi |

Muốn thêm 1 con mới: copy 1 dict DNA trong `render_demo.py` rồi đổi gene (màu `fur`, `eye_shape`, `ear`, `tail`, `horns`…).

## Gene đang hỗ trợ

| Gene | Giá trị |
|---|---|
| Dạng mắt (6) | `tron`, `hanh_nhan`, `meo`, `lim_dim`, `cun`, `sac_hep` |
| Màu mắt | bất kỳ mã màu (game dùng bảng 12 màu) |
| Màu lông / da | `fur`, `belly` (vùng sáng), `points` (chân/lưng sẫm) |
| Họa tiết | `solid` (trơn), `stripes` (sọc), `spots` (đốm) |
| Dạng tai (4) | `nhon`, `tron`, `cup` (gập ra trước), `vay` |
| Sừng | 0–3 cái × `thang` / `dai` / `cong` |
| Dạng đuôi (5) | `cao`, `tua`, `bong`, `vay`, `xoan` |
| Tỉ lệ | `head_big`, `body_chubby`, `legs_long` (0..1 = giá trị blendshape) |

## Bên trong file FBX (`Assets/PawAI/Resources/Pets/Gen1/PawAI_Gen1_PetKit.fbx`, bản 2)

Trong Unity, mặt thú nhìn +Z, chân chạm y = 0, đơn vị mét. Hậu tố `_R` = phía +X của Blender = phía −X trong Unity.

| Object | Nội dung |
|---|---|
| `PF_Rig` | 10 xương: hips, spine, chest, neck, head, legFR/FL/BR/BL, tail |
| `PF_Body` | Thân Baby chi tiết (LOD0, 38k đỉnh) cho PC / Editor |
| `PF_Body_LOD1` | Thân Baby nhẹ (LOD1, 13,6k đỉnh) cho điện thoại |
| (cả 2 thân) | Blendshape `to_adult_fire / water / light / steel / shadow`, `head_big`, `body_chubby`, `legs_long`. Vertex color: R = vùng sáng, G = bàn chân, B = sọc, A = đốm. UV0 `FurMap` = (độ dài lông, mật độ lông), UV1 `Extra` = (vùng lưng, vết bẩn) |
| `PF_Eye_R/L`, `PF_Liner_R/L` | Mắt + viền mắt. Blendshape 5 dạng mắt (gốc = `tron`) + `closed_<dạng>` (nhắm: ngủ, chớp, mắt díp) |
| `PF_Nose`, `PF_Mouth` | Mũi, miệng |
| `PF_Ear_<kiểu>_R/L` | 4 kiểu tai `nhon / tron / cup / vay`. Unity giữ đúng 1 cặp theo DNA. Vertex color R = mặt trong, G = chóp tai |
| `PF_Horn_C/PR/PL/WR/WL` | 5 khe sừng (1 sừng: C · 2 sừng: PR + PL · 3 sừng: C + WR + WL). Blendshape `dai`, `cong` (gốc = `thang`) |
| `PF_Tail` | Đuôi, gốc nằm sau mông. Blendshape `tua`, `bong`, `vay`, `xoan` (gốc = `cao`). Bản game dày thêm cho giống có lông |

Bộ phận là khối cứng, pivot ở chân bộ phận. Lúc chạy, Unity (`Gen1PetAvatar`) gắn chúng vào xương `head` / `hips`.

`PawAI_Gen1_Anchors.json` lưu tâm đầu, gốc đuôi, vị trí miệng, và độ dời của chúng khi mỗi blendshape thân = 100%. Unity dùng file này để dời mắt / tai / sừng / đuôi theo khi đầu to ra hoặc chân dài ra.

## Lịch sử

- **Bản 2 (Phase 1.3):**
  - Sửa đuôi bị gắn sát đất. Lỗi do tâm hông tính bằng ngưỡng trọng số 0.85 mà không đỉnh nào đạt, nên tâm rơi về (0,0,0). Giờ tính theo trọng số mềm.
  - Bỏ các mẫu `Kit_*` nằm dưới đất.
  - Thêm LOD1, mắt nhắm, file mốc neo.
  - Vertex color xuất dạng LINEAR.

## Giới hạn hiện tại

- Lông thật chỉ có trong ảnh render (lông sợi của Blender). Trong game Phase 1.3 thân mượt kiểu thú bông, có viền sáng giả lông tơ. Lông shell làm ở Phase 6.
- (Đã xử lý ở Phase 2.2) File mốc neo có thêm độ dời đầu mỗi xương theo từng blendshape, nên Unity xoay đầu / chân quanh đúng khớp kể cả khi thú đã lớn.

## Model Meshy theo tiến hóa (Phase 22)

Chuẩn đặt tên và cách game nạp: `Docs/SPECIES_SPEC.md` mục 13. Nhận file GLB tải từ Meshy (bản có texture), giảm tam giác, tự dò khớp và gắn xương 4 chân đúng tên chuẩn, trọng số da theo vùng, rồi xuất FBX nhúng texture (khoảng 30 giây):

```bash
blender -b --factory-startup --python Tools/Blender/meshy_rig.py -- Cat_Teen.glb Assets/PawAI/Resources/Pets/Species/Cat_Teen.fbx --stage Teen --preview out/rig/cat_teen.png --json out/rig/cat_teen.json
```

- `--stage` đặt chiều cao chuẩn (0,90 m × 0,72 / 0,84 / 0,94 / 1 / 1,08), `--tris` số tam giác (mặc định 14000), `--facing` khi tự dò sai hướng đầu.
- `--preview` ra 4 ảnh: cạnh, trước, trên (khớp là chấm đỏ, nhìn xuyên) và 1 tư thế thử (bước chân, ngoái đầu, vẫy đuôi) để soát da có bị rách, kéo sai không.
- `RIG_WARN` báo chỗ dò không chắc (chân dính nhau, không thấy tai, đuôi dính thân): xem ảnh rồi chỉnh model hoặc tham số.
- Model Hunyuan 3D Global: tool tự bỏ mảnh rác nằm trong thân hoặc lơ lửng gần thân (log `CLEAN`), vá cạnh hở nếu được (log `FIX`). Texture chỉ giữ base color, thu về `--tex` px (mặc định 2048) vì shader game chỉ đọc base color.
- Lưới Hunyuan hở và gấp mép (lỗ đen ở cằm, ngực, chân): mặc định `meshy_rig.py` dựng lại bề mặt kín (voxel 300) rồi chuyển texture sang, log `REBUILD`. Đổi độ mịn bằng `--voxel N`, tắt bằng `--no-rebuild`. Trước khi dựng lại, vỏ được làm dày ra ngoài 1,5 voxel cho kín khối; sau đó bỏ hốc rỗng bên trong và mảnh vụn dưới 1% (log `REMESH mảnh N, bỏ M`). Nếu ảnh vẫn có rãnh đen trên thân (gặp ở Cat_Ultimate_Water, Cat_Ultimate_Shadow: lông xù tua rua), chạy lại với `--no-rebuild`. Còn chấm đen nhỏ quanh mép giáp (Cat_Ultimate_Steel) thì thử `--voxel 420`.
- Trọng số: cả mặt, má, cằm theo xương đầu (dò cằm làm đáy đầu), chuyển mượt qua cổ; mỗi chân chỉ ăn da trong cột quanh chân đó (không kéo sườn), trái/phải tách theo tâm thật của cặp chân chứ không theo x=0 (mèo đứng lệch không bị màng nối 2 chân); chân ngắn chỉ ăn phần dưới bụng, khớp vai và hông hạ thấp. Ngoái đầu không xệ má, vung chân không gập ngực.
- Cần: 4 chân tách rõ dưới bụng, đuôi không dính thân, đầu phía trước cao hơn lưng. Đã thử trên thân mèo tự dựng ở 3 hướng xoay.

## Mí mắt cho model Hunyuan (mèo chớp mắt)

Mắt model Hunyuan vẽ sẵn trong texture nên không tự nhắm được. `eye_lids.py` dò 2 mắt trên texture rồi nướng tấm mí lông cho từng mắt vào `Assets/PawAI/Resources/Pets/Lids/<model>.txt` (game đọc bằng `EyeLidData`, vẽ bằng shader `PawAI/ModelLid`). Chạy lại mỗi khi model mèo đổi / gen lại (sau `meshy_rig.py`):

```bash
blender -b --factory-startup --python Tools/Blender/eye_lids.py -- --all --preview out/lids
blender -b --factory-startup --python Tools/Blender/eye_lids.py -- Cat_Teen --preview out/lids
```

- `--preview` ra 3 ảnh mỗi model: mở, nhắm nửa, nhắm hẳn (`<tên>_0/1/2.png`). Xem mí có phủ kín mắt, đường mí ◡ có nằm ngang mắt không.
- `LIDS_WARN` báo chỗ nên xem ảnh (2 mắt dò ra lệch cỡ, vùng mắt không ăn xương đầu). Không thấy cặp mắt thì script in các cụm màu mắt tìm được; đặt `DEBUG = True` để in hết.
- Mắt phía đầu quay đi hay bị dò hụt mép ngoài: script tự nới cho bằng mắt kia. Model có pháp tuyến lật vào trong (Cat_Ultimate_Water) vẫn chạy.
- `BlinkTests.Lid_ShippedFiles_AllCatModelsHaveGoodLids` kiểm tra cả 12 file đi kèm.

## Ảnh vùng lông cho model Hunyuan (DNA hiện trên lông)

Model gen chỉ có 1 ảnh màu kem trơn. `coat_masks.py` nướng thêm 2 ảnh số liệu cùng UV, `Resources/ModelTextures/<model>_Coat.png` và `<model>_Mark.png`: đâu là lông được đổi màu, bụng, bàn chân, chóp tai, vằn, đốm, mặt nạ, vệt trắng (nghĩa từng kênh ghi ở đầu script). Chạy **sau** `eye_lids.py` vì cần khung mắt, và chạy lại mỗi khi model đổi:

```bash
blender -b --factory-startup --python Tools/Blender/coat_masks.py -- Cat_Teen
blender -b --factory-startup --python Tools/Blender/coat_masks.py -- --all
```

Thiếu 1 trong 2 ảnh hoặc thiếu file mí thì game tự quay về cách cũ: nhuộm 1 màu, không có hoa văn. Xem kết quả ngoài Unity bằng `Tools/PetPreview`.
