# PawAI — Chuẩn model cảnh vật vườn (Phase 21, vườn làm lại 23/12/2026)

Vườn Phase 21 do code dựng hết: địa hình cao thấp, hồ sâu, suối, cây, bụi, đá, hoa, rào, nhà. Mỗi món cảnh vật thuộc **1 trong 34 ô** (bảng §2).
Bạn làm model đẹp hơn cho ô nào (tool AI gen 3D hoặc tự dựng) thì **thả 1 file FBX đúng tên ô** vào `Assets/PawAI/Resources/Garden/Models/`.
Game tự dùng model đó **ở mọi chỗ ô đó xuất hiện** (ví dụ 154 cây thông xa), tự đặt lên mặt đất, xoay, co giãn, gộp lô vẽ. Không phải sửa code,
không phải đặt tay trong cảnh. Ô nào chưa có file thì game dùng bản dựng bằng code như hiện giờ.

**23/12/2026:** bản code của cây, bụi, đá, hoa, lau sậy đã làm lại (ảnh lá thật, thân cong tự nhiên) và đẹp hơn các model gen đợt trước, nên các model cũ của
những ô đó đã gỡ. Hiện chỉ còn `House_FoodHut` và `Plant_Mushroom` có file. Danh sách món đã gỡ: cuối `Docs/PROGRESS.md`.

Ảnh tham chiếu 34 khuôn (cỡ chuẩn, gốc, trục, mốc): [`Docs/art/16_phase21_khuon_canh_vat.jpg`](art/16_phase21_khuon_canh_vat.jpg).
Vườn Phase 21 lúc đầu (để so): [`Docs/art/17_phase21_vuon_3d.jpg`](art/17_phase21_vuon_3d.jpg). Xem vườn hiện giờ không cần Unity: `Tools/GardenShot` (§8).
File khuôn FBX (đúng lưới bản code, mở bằng Blender hoặc kéo vào tool để so cỡ): `Tools/Blender/garden_templates/<Tên ô>.fbx`.

---

## 0. Làm nhanh 5 bước

1. **Chọn ô** trong bảng §2, ví dụ `Tree_Oak`. Xem khuôn trong ảnh tham chiếu và file `Tools/Blender/garden_templates/Tree_Oak.fbx`.
2. **Gen model** bằng tool AI (câu lệnh mẫu §6) hoặc tự dựng. Xuất **GLB** (kèm texture) hoặc FBX / OBJ.
3. **Đưa về chuẩn** bằng 1 lệnh Blender (tự dựng đứng, co về cỡ chuẩn, đặt gốc, giảm tam giác, đặt mốc, nhúng texture):

   ```bash
   blender -b --factory-startup -P Tools/Blender/garden_slots.py -- fit cay_soi.glb Tree_Oak out/Tree_Oak.fbx Tools/Blender/garden_templates/slots.json
   ```

4. **Chép** `out/Tree_Oak.fbx` vào `Assets/PawAI/Resources/Garden/Models/`. Trong Unity chọn file ▸ Inspector ▸ tab **Model**:
   Scale Factor `1`, Convert Units ✓, **Bake Axis Conversion ✓**, **Read/Write ✓** ▸ Apply (§4). Muốn nhiều kiểu: thêm `Tree_Oak_2.fbx` … `Tree_Oak_4.fbx`.
5. **Chạy game** ▸ DEV ▸ mục **"Vườn 3D + tắm hồ"**: dòng `Model ngoài: 1 file · đều đạt`, mỗi file 1 dòng ✓ / ! kèm lời khuyên.
   Console có `[PawAI] Cảnh vật dùng model ngoài Garden/Models/Tree_Oak`.

---

## 1. Quy ước chung (bắt buộc)

| Mục | Quy ước |
|---|---|
| Đơn vị | **mét** (1 unit = 1 m). Lệnh `fit` tự co về cỡ chuẩn nên file gốc sai đơn vị (cm, inch) cũng được |
| Trục | Unity: **+Y lên**. Gốc (0, 0, 0) của file = **điểm chạm đất** của món: chân thân cây / chân cột / gốc khóm hoa / tâm đáy hòn đá |
| 1 file = 1 món | Không kèm mặt đất, đế, bóng đổ vẽ sẵn, đèn, camera, xương. Nhiều lưới trong 1 file thì được (game gộp) |
| Collider | **Không cần.** Game xóa collider có sẵn và tự đặt vật cản theo cỡ chuẩn (để NavMesh, đường đi của bé không đổi) |
| Xoay | Game **xoay ngẫu nhiên quanh trục đứng** mọi món (trừ nhà, cột rào, thanh rào) → mọi phía phải đẹp, không có "mặt sau" bị lẹm |
| Co giãn | Làm **đúng cỡ chuẩn** ở cột "Cỡ chuẩn" (lúc Scale = 1). Game co giãn đều 3 trục theo cột "Game co giãn theo" (§2) |
| Tam giác | ≤ cột "Ngân sách". Game vẫn nhận tới **1,5 lần** nhưng báo `!`. Có LOD (lưới tên `_LOD0`, `_LOD1`…) thì chỉ LOD0 bị tính |
| Vật liệu | Model AI / tự làm: vật liệu thường (Unity URP tự đổi sang URP Lit khi nhập). Màu albedo **không vẽ sẵn bóng / ánh nắng** (game chiếu sáng theo giờ ngày / đêm) |
| Texture | ≤ 1024² cho cây, nhà; ≤ 512² cho bụi, đá, cột; ≤ 256² cho hoa, nấm, lá súng. Gộp chung 1 ảnh (atlas) cho cả món càng tốt |
| Kiểu phụ | `<Tên ô>_2`, `_3`, `_4` (tối đa 4 kiểu / ô). Phải có file chính `<Tên ô>` thì kiểu phụ mới được đọc. Game chọn kiểu theo hạt giống từng món (cố định, không đổi mỗi lần mở) |
| Bóng | Món nhỏ sát đất (hoa, nấm, lau, lá súng, đá lát) game tự **tắt đổ bóng** cho nhẹ máy |

**Game tự sửa giúp** (nhưng vẫn ghi trong bảng DEV để bạn biết):

- **Gốc lệch**: đáy không chạm đất (tool hay xuất gốc ở giữa khối), file xuất lệch hẳn sang 1 bên → game dời cho khớp món chuẩn.
  Cây / bụi / hoa / cột: gốc phải nằm trong khối model (chân thân). Tán vươn lệch hẳn sang 1 bên là bình thường, game **không** kéo thân đi.
- **Cỡ lệch** trong khoảng 0,5–2 lần (bề cao 0,4–2,5 lần): dùng luôn, ghi "to / nhỏ hơn chuẩn". Lệch hơn (thường do sai đơn vị ×100, ×0,01)
  → vẫn đặt nhưng báo `!` đỏ + lời khuyên "kiểm tra đơn vị mét / Scale Factor".
- **Thanh rào** dài / ngắn: game giãn trục X cho vừa đúng khoảng 2 cột. Thanh rào chạy dọc Z (xoay sai 90°) → báo `!` (lệnh `fit` tự xoay).
- Đá đặt đáy ở y = 0 (chưa chìm): game tự dìm xuống như đá chuẩn (~40% bề cao dưới đất).

### 1.1. Bảng trục

| | Lên | Mặt trước nhà / hướng thanh rào chạy | Sang ngang còn lại |
|---|---|---|---|
| Unity (game) | +Y | **+X** | +Z |
| Blender | +Z | **−X** | −Y |
| glTF / tool AI (Front view) | +Y | (mặt trước file = +Z) → lệnh `fit` tự xoay cho nhà | +X |

Unity → Blender: (x, y, z) → (−x, −z, y), giống các script Phase 19–21. Trong ảnh tham chiếu: mũi tên **đỏ = +X Unity**, xanh lá = lên, xanh dương = +Z Unity,
chấm trắng = gốc file, chấm vàng = chỗ chim đậu, chấm hồng = mốc nhà.

---

## 2. 34 ô cảnh vật

Cỡ chuẩn = khung bao của khuôn lúc Scale = 1 (rộng X × cao Y × sâu Z). "Trong vườn" = số món của ô trong bố trí mặc định.

| Ô (tên file) | Món | Trong vườn | Cỡ chuẩn R × C × S (m) | Đáy (y) | Game co giãn theo | Tam giác bản code | Ngân sách |
|---|---|---|---|---|---|---|---|
| `Tree_Oak` | Cây sồi | 8 | 4,16 × 4,65 × 3,90 | −0,07 | hệ số cỡ cây (0,72–1,25 lần) | 2.221 | ≤ 5.000 |
| `Tree_Apple` | Cây táo (có quả) | 2 | 3,11 × 3,03 × 3,24 | −0,06 | hệ số cỡ cây (0,90–0,95 lần) | 6.089 | ≤ 6.500 |
| `Tree_Birch` | Cây bạch dương | 8 | 2,41 × 5,12 × 2,17 | −0,05 | hệ số cỡ cây (0,85–1,20 lần) | 2.476 | ≤ 4.000 |
| `Tree_Pine` | Cây thông | 6 | 3,20 × 4,32 × 3,21 | −0,10 | hệ số cỡ cây (0,75–1,20 lần) | 1.170 | ≤ 4.000 |
| `Tree_Cherry` | Cây anh đào | 2 | 3,61 × 3,27 × 4,02 | −0,09 | hệ số cỡ cây (1,10–1,12 lần) | 2.177 | ≤ 5.000 |
| `Tree_Willow` | Cây liễu rủ | 1 | 3,77 × 3,64 × 4,06 | −0,08 | hệ số cỡ cây | 2.281 | ≤ 5.000 |
| `FarTree_Broadleaf` | Cây xa lá rộng (rừng ngoài rào) | 125 | 3,88 × 5,28 × 3,90 | −0,08 | hệ số cỡ cây (1,01–1,87 lần) | 208 | ≤ 400 |
| `FarTree_Pine` | Thông xa (rừng ngoài rào) | 154 | 3,33 × 6,02 × 3,65 | −0,08 | hệ số cỡ cây (1,04–1,89 lần) | 230 | ≤ 240 |
| `Bush_Round` | Bụi lá tròn | 62 | 1,14 × 0,83 × 1,00 | −0,15 | bán kính bụi (0,76–1,97 lần) | 256 | ≤ 400 |
| `Bush_Flower` | Bụi hoa cẩm tú cầu | 17 | 1,09 × 0,90 × 1,13 | −0,19 | bán kính bụi (0,81–1,21 lần) | 458 | ≤ 500 |
| `Rock_Small` | Đá nhỏ (cuội) | 58 | 0,30 × 0,19 × 0,24 | 0,00 | cỡ hòn đá (0,53–1,13 lần) | 318 | ≤ 350 |
| `Rock_Medium` | Đá vừa | 48 | 0,60 × 0,44 × 0,53 | 0,00 | cỡ hòn đá (0,59–1,20 lần) | 500 | ≤ 550 |
| `Rock_Large` | Đá lớn (chìm 1 phần dưới đất) | 29 | 1,00 × 0,63 × 0,97 | 0,00 | cỡ hòn đá (0,75–1,79 lần) | 720 | ≤ 800 |
| `Stone_Step` | Phiến đá lát lối mòn | 192 | 0,34 × 0,07 × 0,30 | −0,03 | cỡ phiến đá (0,56–1,94 lần) | 168 | ≤ 240 |
| `Flower_Daisy` | Hoa cúc trắng | 66 | 0,13 × 0,20 × 0,12 | −0,00 | hệ số cỡ khóm (0,81–1,34 lần) | 13 | ≤ 120 |
| `Flower_Poppy` | Hoa anh túc đỏ | 45 | 0,15 × 0,38 × 0,15 | −0,00 | hệ số cỡ khóm (0,89–1,35 lần) | 13 | ≤ 120 |
| `Flower_Bluebell` | Hoa chuông xanh | 43 | 0,15 × 0,26 × 0,14 | −0,00 | hệ số cỡ khóm (0,81–1,34 lần) | 21 | ≤ 150 |
| `Flower_Lavender` | Oải hương | 12 | 0,08 × 0,31 × 0,09 | 0,00 | hệ số cỡ khóm (0,86–1,20 lần) | 18 | ≤ 120 |
| `Flower_Buttercup` | Hoa mao lương vàng | 38 | 0,09 × 0,20 × 0,09 | −0,00 | hệ số cỡ khóm (0,82–1,34 lần) | 13 | ≤ 120 |
| `Plant_Reeds` | Khóm lau sậy bờ hồ | 7 | 0,85 × 0,96 × 0,93 | −0,00 | hệ số cỡ khóm (0,81–1,07 lần) | 86 | ≤ 300 |
| `Plant_LilyPad` | Lá súng (nổi trên mặt nước) | 18 | 0,40 × 0,07 × 0,40 | 0,01 | cỡ lá (0,61–1,27 lần) | 136 | ≤ 160 |
| `Plant_Lotus` | Khóm sen (lá tròn nổi + lá vươn cao + bông sen hồng) | 4 | 0,93 × 0,54 × 0,83 | −0,00 | hệ số cỡ khóm (0,91–1,07 lần) | 546 | ≤ 1.500 |
| `Plant_Mushroom` | Cụm nấm nhỏ | 19 | 0,10 × 0,09 × 0,09 | 0,00 | hệ số cỡ cụm (0,84–1,18 lần) | 108 | ≤ 150 |
| `Clump_Lavender` | Khóm oải hương | 176 | 0,68 × 0,44 × 0,64 | 0,00 | hệ số cỡ khóm (0,58–1,49 lần) | 20 | ≤ 200 |
| `Clump_Meadow` | Khóm hoa đồng nội | 217 | 0,50 × 0,39 × 0,51 | −0,00 | hệ số cỡ khóm (0,63–1,49 lần) | 60 | ≤ 200 |
| `Clump_Fern` | Khóm dương xỉ | 53 | 0,72 × 0,15 × 0,79 | 0,01 | hệ số cỡ khóm (0,66–1,45 lần) | 112 | ≤ 250 |
| `Clump_Hosta` | Khóm ngọc trâm lá to | 16 | 0,58 × 0,13 × 0,61 | 0,00 | hệ số cỡ khóm (0,74–1,12 lần) | 144 | ≤ 250 |
| `Clump_Wild` | Bụi cỏ bông | 269 | 0,65 × 0,58 × 0,68 | 0,00 | hệ số cỡ khóm (0,73–1,62 lần) | 16 | ≤ 200 |
| `Clump_Petals` | Thảm cánh anh đào rụng | 4 | 1,10 × 0,01 × 1,42 | 0,03 | hệ số cỡ khóm (0,85–1,07 lần) | 6 | ≤ 20 |
| `Clump_Leaves` | Thảm lá rụng | 23 | 1,23 × 0,01 × 1,22 | 0,03 | hệ số cỡ khóm (0,86–1,19 lần) | 6 | ≤ 20 |
| `Fence_Post` | Cột rào gỗ | 47 | 0,12 × 1,04 × 0,12 | −0,12 | không co giãn | 28 | ≤ 60 |
| `Fence_GatePost` | Cột cổng có đèn lồng (lối Thám hiểm) | 2 | 0,28 × 1,93 × 0,28 | −0,08 | không co giãn | 240 | ≤ 600 |
| `Fence_Rails` | Đoạn thanh rào giữa 2 cột | 48 | 2,06 × 0,42 × 0,03 | 0,27 | giãn dọc X cho vừa 2 cột, nghiêng theo dốc | 24 | ≤ 60 |
| `House_FoodHut` | Nhà gỗ (khu chòi ăn) | 1 | 3,11 × 3,33 × 2,73 | −0,12 | không co giãn | 2.512 | ≤ 6.000 |

Bảng này in lại được (khi đổi bố trí vườn): `dotnet run --project Tools/GardenPreview -c Release -- --slots out/garden_slots` → `out/garden_slots/slots.md`.

### 2.1. Luật riêng từng nhóm

**Cây trong vườn (`Tree_*`)**
- Gốc = **chân thân** ở (0, 0, 0). Tán có thể lệch như cây thật (khuôn sồi, anh đào đều lệch).
- **Chỗ chim đậu**: Empty tên `Perch_1`, `Perch_2`… (con của lưới) trên mặt ngoài tán, cao khoảng **1–3,6 m**. Có thì game dùng cho bé loài chim
  đậu cành; không có thì lệnh `fit` tự đặt 3 chỗ, file không qua `fit` thì game giữ chỗ đậu của cây bản code.
- Mèo / hổ cào gốc, rắn nằm bóng mát ăn theo **gốc + cao + tán** đo từ model → thân cây nên rõ ràng ở 0,5 m dưới cùng.
- Cây táo nên có quả (đỏ) nhìn rõ từ camera vườn (nhìn chéo xuống ~50°, cách 12,5 m).

**Rừng xa (`FarTree_*`)**: chỉ thấy từ xa sau sương → **càng ít tam giác càng tốt** (≤ 400 / ≤ 240), không cần lá thủng (alpha), 1 vật liệu, texture ≤ 256².

**Bụi (`Bush_*`)**: khối tròn đầy, đáy hơi chìm (−0,08 / −0,10 m) cho khỏi hở chân. Bụi hoa: hoa to rõ, game tô thêm màu cẩm tú cầu theo từng bụi chỉ với bản code.

**Đá (`Rock_*`, `Stone_Step`)**: gốc = tâm đáy, đáy ở y = 0; game tự lún 20–40% bề cao xuống đất theo chỗ đặt.
Phiến đá lát: dẹt, mặt trên phẳng (bé đi qua), cao ≤ 5 cm trên đất.

**Hoa (`Flower_*`)**: 1 khóm nhỏ (1–3 bông + lá), gốc ở chân. Rất nhiều bông trên màn hình → giữ đúng ngân sách.

**Khóm cây thấp (`Clump_*`, 22/12)**: đứng thành luống dọc rào, lối đi, quanh gốc cây, khe đá; không chặn lối (bé đi xuyên qua). Gốc ở chân khóm, rất nhiều
khóm trên màn hình nên giữ ≤ 200–250 tam giác. `Clump_Petals` / `Clump_Leaves` là thảm mỏng nằm trên ngọn cỏ (cao 3–4 cm).

**Bờ hồ, mặt hồ**: lau sậy (`Plant_Reeds`) đứng mép nước, gốc ở chân khóm. Lá súng (`Plant_LilyPad`) **phẳng** (cao ~0), gốc ở tâm lá,
game đặt đúng mặt nước (−0,22 m so với cỏ) — đừng làm thân chìm dưới nước. Khóm sen (`Plant_Lotus`, 16/12) gốc ở mặt nước (y = 0):
vài lá tròn nổi sát mặt nước + 2–3 lá vươn cao trên cọng + 1–2 bông sen hồng, cao ~0,5 m, không có phần nào dưới y = 0.
Lưu ý: sen dựng bằng code có bông nở sáng / khép chiều tối theo giờ (`GardenLotusBloom`); thay bằng model `Plant_Lotus` thì bông đứng yên như model.

**Nấm (`Plant_Mushroom`)**: cụm 1–3 cây nấm ~10 cm, mọc dưới gốc cây.

**Rào + cổng**
- `Fence_Post`: cột đứng, **chôn 12 cm** (đáy −0,12), đỉnh 0,92 m. Đặt mỗi 2 m quanh vườn, không xoay.
- `Fence_GatePost`: cột cổng cao ~1,85 m, đèn lồng trên đỉnh. Phần đèn dùng vật liệu **phát sáng** (emission) — bản code sáng lên ban đêm.
- `Fence_Rails`: **2 thanh ngang** chạy dọc **+X Unity (−X Blender)** từ x = −0,03 tới x = 2,03 (lấn vào 2 cột), thanh dưới cách đất 0,27 m,
  thanh trên tới 0,69 m, dày ~3 cm theo Z. Game giãn X cho vừa khoảng 2 cột thật và nghiêng theo dốc đất.

**Nhà (`House_FoodHut`)**
- **Cửa nhìn +X Unity (−X Blender)** (phía khay đồ ăn / giữa vườn). Không xoay, không co giãn → làm đúng cỡ.
- Vật cản của nhà (bé không đi xuyên) là khối **2,5 × 2 × 2,3 m** quanh gốc → thân nhà nên nằm gọn trong khối đó (mái, hiên được chìa ra).
- Mốc (Empty con của lưới): `Anchor_Lamp` = chỗ treo **đèn lồng ban đêm** (khuôn: (1,31; 1,52; −1,0) — sát tường trước, cao 1,5 m),
  `Anchor_Door` = bậc cửa, `Anchor_Chimney` = đỉnh ống khói (khói bếp bay lên từ đây lúc sáng sớm, trưa, chiều). Thiếu mốc → `fit` tự đặt; file không qua `fit` thì game dùng mốc khuôn.

---

## 3. Không thay bằng model (code dựng, vì gắn với lối chơi)

Địa hình (cỏ giữa vườn ~0 m, sân sau cao **0,7 m** hình chữ U, đồi nhỏ góc tưởng niệm +0,4 m, đồi núi ngoài rào tới ~18 m), **hồ tắm sâu 1,3 m**
(tâm (6,55; 0,6), bán kính ~2,55 m, mặt nước thấp hơn cỏ 22 cm, bãi cát thoai thoải phía giữa vườn để bé lội xuống, bờ đá dốc phía sau),
suối nhỏ đổ thác ~0,7 m xuống hồ, lối mòn, thảm cỏ, mặt nước, bầu trời / mây. NavMesh, chỗ tắm, chỗ đặt đồ đều tính từ các thứ này.

Thêm từ 23/12 (cũng do code dựng, không có ô):
- **Ngoài hàng rào**: đồng cỏ, 10 lùm cây, 2 đường mòn dẫn vào rừng, núi xa 4 lớp. Phía trước vườn (z < −9 m, giữa) để trống cho camera.
- **Luống rau + cây trồng** (`CropGen`): luống đất tơi, ụ gieo hạt, dâu, cà rốt, việt quất. Mầm dùng model `Crop_Sprout`, bí ngô dùng `Crop_Pumpkin*`; 2 dáng `Crop_Pumpkin_Young` (cây con) và `Crop_Pumpkin_Fruit` (quả non xanh) cắt ra từ model cũ bằng `Tools/Blender/pumpkin_stages.py` (25/12).
- **Món nhỏ** (`TrinketGen`): dép, gậy, chậu cỏ mèo, tranh khung gỗ, chăn, chuông gió, lá sen tưới rau, cát văng, vũng nước mưa.
- **Thú hoang**: cá koi, vịt, thỏ, nai, chim sẻ / oanh / bạc má, bướm, chuồn chuồn, đom đóm. Vịt, thỏ, nai lấy model `Critter_*`.

Muốn đổi **vẻ ngoài** của chúng: thay ảnh (§5).

---

## 4. Nhập vào Unity

1. Chép FBX (và texture nếu không nhúng) vào `Assets/PawAI/Resources/Garden/Models/`.
2. Inspector ▸ **Model**: Scale Factor `1` · Convert Units ✓ · **Bake Axis Conversion ✓** · **Read/Write ✓** (để game gộp lô vẽ + đọc kênh phụ của khuôn) ·
   Import Cameras / Lights ✗ · Mesh Compression Off · Normals: Import.
3. **Rig**: Animation Type `None`. **Animation**: Import Animation ✗.
4. **Materials**: giữ mặc định (URP đổi sang URP Lit). Lá có lỗ (alpha): Extract Materials ▸ vật liệu lá: Alpha Clipping ✓ (0,5), Render Face `Both`.
5. GLB thì đưa qua lệnh `fit` (§7) để ra FBX — Unity không đọc GLB nếu chưa cài package glTFast.

**Vật liệu đặc biệt của khuôn**: vật liệu tên `PawAI_Solid`, `PawAI_Foliage`, `PawAI_Grass`, `PawAI_Glow` được game **đổi sang vật liệu của vườn**
(màu đỉnh, lá cắt alpha, lay theo gió, vân chi tiết, đèn sáng ban đêm). Dùng khi bạn sửa thẳng từ file khuôn (giữ màu đỉnh + UV): ví dụ đổi dáng cây
khuôn nhưng vẫn lay gió. Model AI có texture riêng (tên vật liệu không bắt đầu bằng `PawAI_`) được đổi sang shader `PawAI/Model`: giữ texture,
lay gió theo loại ô (cây lay thân + lá rung, bụi / hoa / lau sậy nghiêng, đá / nấm / rào / nhà đứng yên), bóng mây + ướt mưa như phần còn lại của vườn.
Read/Write bật (tự bật bởi `GardenModelPostprocessor`) thì game nướng trọng số gió vào UV3 (gốc đứng yên, ngọn lay mượt hơn). Danh sách model còn cần gen:
`Docs/GARDEN_MODELS_TODO.md`.

Thả nguyên file khuôn `Tools/Blender/garden_templates/Tree_Oak.fbx` vào thư mục Models là cách thử nhanh đường ống: cây trông y như bản code.

---

## 5. Ảnh thay được (không cần model)

Đặt PNG vào `Assets/PawAI/Resources/Garden/Textures/` (Texture Type `Default`, sRGB ✓, Generate Mip Maps ✓):

| Tên file | Cỡ | Dùng cho | Kênh |
|---|---|---|---|
| `FoliageAtlas.png` | 2048², 4 × 4 ô (ô góc trên phải chia 4 ô nhỏ) | mọi lá cây, hoa, khóm cây thấp, lá sen, cánh hoa rụng | RGB = màu thật của lá, A = hình lá (cắt ở 0,45). Màu đỉnh là hệ số nhuộm: 0,5 = giữ nguyên màu ảnh |
| `FoliageWild.png` | 2048², 4 × 4 ô (ô cuối chia 4) | cây cỏ hoang trên đường đi dạo: thông, phong, cỏ hồng, cỏ lau, sao nhái, tử đằng… | như `FoliageAtlas.png`. Đổi 1 trong 2 ảnh lá thì chạy lại `python3 Tools/Blender/leaf_tints.py` để bóng cây in xuống nước đúng màu |
| `Ground_Grass.png`, `Ground_Dirt.png`, `Ground_Pebble.png`, `Ground_Rock.png` | 1024² lặp liền | 4 lớp mặt đất, lối mòn, bãi sỏi, vách đá | RGB = màu, A = độ cao (lớp nào nhô cao thì trùm lên lớp kia ở chỗ giáp nhau) |
| `SurfaceDetail.png` | 1024² lặp liền | gỗ, vỏ cây, đá, vải | R = vân mịn, G = thớ dọc, B = lốm đốm, A = vân gỗ |
| `Caustics.png` | 512² lặp liền | vân nắng dưới đáy hồ, suối | RGB (xám) |
| `Koi.png` | 1024 × 512 | vảy + màu 5 con cá koi | RGB |
| `Cloud.png`, `WaterNoise.png` (tùy chọn) | 128² / 256² | mây, gợn nước. Không có file thì game tự tạo | A / RGBA |

Kiểu nhập (nén ASTC, lặp hay cắt mép, mip) do `Editor/GardenTexturePostprocessor.cs` tự đặt, không cần chỉnh trong Inspector.
Dựng lại: `Tools/Blender/garden_leaves.py` (ảnh lá, render từ lá 3D), `garden_textures.py` (mặt đất + vân bề mặt), `koi_texture.py` (cá koi).
Muốn vẽ đè ảnh lá: giữ đúng vị trí 16 ô (thứ tự ô ở `LeafCell`, đầu file `Scripts/Garden/Scenery/Foliage.cs`).

---

## 6. Gen bằng tool AI

Tool gen 3D (Meshy, Tripo, Rodin, Hunyuan3D…): chọn **Text / Image to 3D**, xuất **GLB kèm texture** (1024² là đủ), bật chế độ giảm lưới / low poly nếu có.
Cùng 1 câu phong cách cho mọi món để cả vườn đồng bộ:

```text
game-ready 3D asset, stylized realistic, natural soft colors, clean readable silhouette, PBR textures,
no baked lighting, no shadows painted on, single object, no ground plane, centered, white background
```

Thêm phần mô tả món (tiếng Anh cho tool hiểu tốt nhất):

| Ô | Gợi ý mô tả |
|---|---|
| `Tree_Oak` | `a single broad oak tree, thick gnarled trunk, wide rounded canopy of leaf clusters, full on all sides` |
| `Tree_Apple` | `a small apple tree with red apples visible in the canopy, short trunk` |
| `Tree_Birch` | `a slender white birch tree with black bark marks, light airy canopy` |
| `Tree_Pine` | `a lush pine tree, layered conical branches, straight brown trunk` |
| `Tree_Cherry` | `a cherry blossom tree, pink blossoms, curved dark trunk, wide canopy` |
| `Tree_Willow` | `a weeping willow tree, long hanging leafy strands down to the ground` |
| `FarTree_*` | `very low poly distant tree, simple shape, single material` (+ `broadleaf` / `pine`) |
| `Bush_Round` / `Bush_Flower` | `a round leafy garden shrub` / `a hydrangea bush with big blue-pink flower clusters` |
| `Rock_*`, `Stone_Step` | `a natural mossy grey boulder` / `a smooth flat stepping stone slab` |
| `Flower_*` | `a small clump of white daisies` (đổi: red poppies, bluebells, lavender, yellow buttercups) |
| `Plant_Reeds` / `Plant_LilyPad` / `Plant_Mushroom` | `a clump of cattail reeds` / `a single flat lily pad leaf with a notch` / `a cluster of three small red-cap mushrooms` |
| `Plant_Lotus` | `a lotus clump: round floating leaves, two tall cupped leaves on stems, one open pink lotus flower and a bud` |
| `Fence_*` | `a rustic wooden fence post` / `a wooden gate post with a hanging lantern on top` / `two horizontal wooden fence rails, 2 meters long` |
| `House_FoodHut` | `a cozy small wooden cottage with a tiled roof, front door, small window, chimney` |

Mẹo: món nhiều mặt (cây, bụi, đá) xoay đủ 4 phía trong tool trước khi tải, chỗ lẹm / thủng thì gen lại; nhà nên gen từ ảnh chính diện thấy rõ cửa.

---

## 7. Lệnh Blender (Tools/Blender/garden_slots.py)

Cần Blender 4.x (đã chạy 4.0.2). Đứng ở gốc repo.

**Đưa model về chuẩn ô** (GLB / glTF / FBX / OBJ):

```bash
blender -b --factory-startup -P Tools/Blender/garden_slots.py -- fit nha_ai.glb House_FoodHut out/House_FoodHut.fbx Tools/Blender/garden_templates/slots.json
```

Lệnh làm: bỏ xương / đèn / camera, gộp lưới, (tùy chọn) dựng đứng, xoay, co theo bề cao chuẩn (lá súng: theo bề ngang), đặt gốc
(cây / bụi / hoa / cột: chân thân; thanh rào: đầu trái ở x = −0,03; còn lại: giữa khối), đặt đáy đúng đáy chuẩn (đá chìm, cột chôn), giảm tam giác
xuống 95% ngân sách, tự đặt mốc thiếu (nhà: `Anchor_Lamp` / `Anchor_Door` / `Anchor_Chimney`; cây: `Perch_1..3`), xuất FBX **nhúng texture**.
Mốc `Anchor_*` / `Perch*` có sẵn trong file được giữ nguyên.

| Tùy chọn | Khi nào |
|---|---|
| `--front front\|back\|left\|right` | Mặt trước (cửa) của nhà khi xem file ở góc **Front** của tool. Nhà mặc định `front` (đa số tool AI) → tự xoay cho cửa nhìn +X |
| `--turn <độ>` | Xoay thêm quanh trục đứng |
| `--up z` | File dựng trục Z lên, nạp vào bị nằm (lệnh báo `CẢNH BÁO: … đang nằm`) |
| `--no-decimate` | Không giảm tam giác |
| `--keep-size` | Giữ nguyên cỡ file (đã làm đúng mét) |

**Xuất model tự dựng trong Blender** (đặt theo bảng trục §1.1, chọn object cần xuất hoặc để trống = cả cảnh):

```bash
blender -b nha_go.blend -P Tools/Blender/garden_slots.py -- export House_FoodHut out/House_FoodHut.fbx Tools/Blender/garden_templates/slots.json
```

Thiết lập FBX script dùng (nếu bạn xuất tay từ menu File ▸ Export ▸ FBX): Forward **−Z**, Up **Y**, Apply Scalings **FBX All**, Apply Unit ✓,
Apply Transform ✗, Object Types: Mesh + Empty, Vertex Colors **Linear**, Add Leaf Bones ✗, Bake Animation ✗, Path Mode **Copy** + Embed Textures ✓.

**Dựng lại khuôn + ảnh tham chiếu** (sau khi đổi code cảnh vật):

```bash
dotnet run --project Tools/GardenPreview -c Release -- --slots out/garden_slots
```

```bash
blender -b --factory-startup -P Tools/Blender/garden_slots.py -- templates out/garden_slots Tools/Blender/garden_templates out/garden_slots_png
```

```bash
python3 Tools/Blender/garden_sheet.py out/garden_slots out/garden_slots_png Docs/art/16_phase21_khuon_canh_vat.jpg
```

Lệnh `templates` nạp lại từng FBX vừa xuất (như Unity đọc) và soát khung bao / tam giác / mốc / ảnh lá: dòng `TEMPLATES_OK 34 ô` là đạt.
Tự kiểm lệnh `fit` bằng 3 model giả kiểu tool AI (cây ×37 tán lệch, nhà cửa nhìn ra trước, thanh rào theo cm sai trục) — `FIT_TEST_OK` là đạt:

```bash
blender -b --factory-startup -P Tools/Blender/garden_fit_test.py -- Tools/Blender/garden_templates/slots.json out/garden_fit_test
```

---

## 8. Kiểm tra

**Không cần Unity** (vẽ bằng đúng lưới + shader của game qua WebGL, ra ảnh PNG): `Tools/GardenShot` xuất cảnh vườn (`-walk`: đi dạo, `-arena`: bãi săn),
`Tools/TowerPreview/engine.js` vẽ. Tên góc nhìn (`spawn`, `pond`, `house`, `rows`, `overview`…) và tùy chọn giờ / mưa ghi ở đầu `Tools/GardenShot/Program.cs`.
Đi dạo: `-walk w0_40@15 -view=behind|side|front|high|low|close` (6 góc máy), `-tall=0.64` (bé nhỏ), `-camera` (đo máy quay cả vòng đường), `-swing` (đo mọi cú đổi góc: bé có tràn mép màn không), `-film=side:1:3,front:2.25:3` (góc : nhịp : giây).

**Trong game:**


- **DEV ▸ "Vườn 3D + tắm hồ"**: `Model ngoài cảnh: BẬT/TẮT` (so với bản code), `Vườn khối cũ: BẬT/TẮT`. Đổi xong game lưu lại — **đóng hẳn app
  (hoặc dừng Play) rồi mở lại** để dựng lại vườn.
- Dòng báo từng file: `✓ Tree_Oak: 3.49 × 4.63 × 3.88 m, 2,785 tam giác — đạt` hoặc `! …` kèm lý do + cách sửa
  (lệch cỡ / sai đơn vị, nằm ngang, quá ngân sách, thanh rào sai trục, game đã tự chỉnh gốc, nên bật Read/Write).
- Console: `[PawAI] Cảnh vật dùng model ngoài …`, `[PawAI] Dùng ảnh ngoài Garden/Textures/…`, và dòng tổng số ô model ngoài + số lưới gộp lô.
- Logic không cần Unity: `dotnet test Tools/LogicTests --filter "FullyQualifiedName~SceneryTests"` (bố trí tất định, món nằm trên mặt đất,
  vật cản không chắn lối / khu, cỡ khuôn khớp bảng ô, soát cỡ / gốc / thanh rào).

---

## 9. Tự kiểm trước khi thả file

- [ ] Tên file đúng tên ô (phân biệt hoa thường), kiểu phụ `_2.._4` có file chính đi kèm.
- [ ] Gốc ở chân món, +Y lên, đúng mét; nhà cửa nhìn +X; thanh rào chạy dọc X.
- [ ] Không có mặt đất / đế / collider / đèn / camera trong file.
- [ ] Tam giác ≤ ngân sách, texture đúng cỡ §1, albedo không vẽ sẵn bóng.
- [ ] Cây có `Perch_*` (hoặc qua `fit`), nhà có `Anchor_Lamp` (hoặc qua `fit`).
- [ ] Unity: Bake Axis Conversion ✓, Read/Write ✓, bảng DEV báo ✓.
