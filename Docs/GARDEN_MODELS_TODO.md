# PawAI — Model vườn còn cần gen (vườn sống động, 11/12/2026)

> **22/12: danh sách model còn thiếu nay gộp ở `Docs/MODELS_TODO.md`.** File này giữ để tra cỡ, prompt, cách gen cây và cảnh vật (11 món ở đây đã có đủ).

> **23/12:** vườn làm lại, các cây / bụi / đá / lau sậy và luống rau dưới đây nay là bản dựng bằng code với ảnh lá thật; model gen cũ đã gỡ (`Docs/RAW_GLB.md`).

> **18/12:** đã có model luống `FarmBed`, cây `Crop_*`, hộp quà `GiftBox`, hòm thư, cổng sân tập, hình nộm, dây đèn lồng, rổ + 4 quả, bạch dương mới. Xem `Docs/RAW_GLB.md` mục 18/12 tối.


Từ bản này **mọi model AI có texture đều lay gió** (shader `PawAI/Model`): cây lay cả thân, tán + lá rung lăn tăn, bụi / hoa / lau sậy nghiêng theo gió,
gió mạnh lên khi trời mưa, có cơn gió chạy qua vườn, bé đi ngang thì cỏ hoa rẽ ra. Không cần làm gì thêm trong Blender hay Unity:
thả FBX vào `Assets/PawAI/Resources/Garden/Models/` là xong (Read/Write tự bật, game tự nướng trọng số gió: gốc đứng yên, ngọn lay).

Không gen món vườn rau (luống, dâu, cà rốt): tính năng đang ẩn ở Phase 1.

---

## 1. Câu prompt (chép nguyên, thay `{MÓN}` bằng cột "Phần riêng" ở bảng dưới)

Dùng cho ảnh Gemini (rồi Image to 3D) hoặc dán thẳng vào Text to 3D. Cùng câu với `Tree_Oak` đang có trong game nên cả vườn đồng bộ.

```text
game-ready 3D asset for a cozy 3D mobile pet game, stylized realistic, natural soft colors, chunky clean readable silhouette
that reads well from a high camera, {MÓN}, single object, no ground plane, no base, no floating parts, centered,
front three-quarter view, plain white background, soft even lighting, no baked lighting, no shadows painted on, no text
```

## 2. Thông số Hunyuan (hy3d.tencent.ai hoặc Hugging Face)

- **Kiểu:** Image to 3D (ảnh Gemini 1 món, nền trắng) — ra đẹp hơn Text to 3D. Bật **có texture** (Textured).
- **Độ chi tiết** (Octree Resolution, nếu trang có): 384 cho cây; 256 cho bụi, đá, lau sậy, nấm.
- **Số mặt** (Target Face Number / Face count): cột "Tam giác". Trang không cho giảm thì tải bản đầy đủ: lệnh `fit` tự giảm.
- **Xuất:** GLB kèm texture. Xoay xem 4 phía trước khi tải: không thủng, không dính cục thừa.
- Đặt tên đúng cột "Tên file" (vd `Tree_Pine.glb`) rồi gửi qua chat. Mình chạy
  `blender -b --factory-startup -P Tools/Blender/garden_slots.py -- fit Tree_Pine.glb Tree_Pine out/Tree_Pine.fbx Tools/Blender/garden_templates/slots.json`
  và đặt vào game.
- Tên nút ở hy3d.tencent.ai mình chưa xem được (trang cần đăng nhập); các bước ở Hugging Face có trong `Docs/MODEL_GEN_PLAN.md` mục 9.

## 3. Danh sách (làm theo thứ tự, ~11 lượt gen)

| # | Món | Tên file | Tam giác | Vì sao trước | Phần riêng (`{MÓN}`) |
|---|---|---|---|---|---|
| 1 | Cây thông | `Tree_Pine` | ≤ 4.000 | 9 cây trong vườn, đang mượn tạm | `a lush pine tree, layered conical branches, straight brown trunk, full and finished on all sides` |
| 2 | Bụi lá tròn | `Bush_Round` | ≤ 400 | 43 bụi khắp vườn, lay gió nhiều nhất | `a round leafy garden shrub, dense small leaves, full and finished on all sides` |
| 3 | Bụi hoa cẩm tú cầu | `Bush_Flower` | ≤ 500 | chỗ bướm đậu | `a hydrangea bush with big blue-pink flower clusters, full and finished on all sides` |
| 4 | Cây liễu rủ (bờ hồ) | `Tree_Willow` | ≤ 5.000 | rủ xuống mặt hồ, sợi lá lay đẹp nhất | `a weeping willow tree, long hanging leafy strands almost to the ground, curved trunk, full and finished on all sides` |
| 5 | Lau sậy bờ hồ | `Plant_Reeds` | ≤ 300 | quanh hồ tắm, nghiêng theo gió | `a clump of tall cattail reeds with brown seed heads and thin green leaves` |
| 6 | Cây táo (có quả) | `Tree_Apple` | ≤ 6.500 | cây ăn quả cạnh chòi ăn | `a small apple tree with red apples clearly visible in the canopy, short trunk, full and finished on all sides` |
| 7 | Đá lớn (bờ hồ) | `Rock_Large` | ≤ 600 | bờ đá phía sau hồ | `a natural mossy grey boulder, full and finished on all sides` |
| 8 | Đá vừa | `Rock_Medium` | ≤ 400 | 35 hòn quanh vườn | `a flat natural grey rock with a little moss, full and finished on all sides` |
| 9 | Cây anh đào | `Tree_Cherry` | ≤ 5.000 | điểm nhấn màu hồng | `a cherry blossom tree, pink blossoms, curved dark trunk, wide canopy, full and finished on all sides` |
| 10 | Cây bạch dương | `Tree_Birch` | ≤ 4.000 | lá nhẹ, rung nhiều | `a slender white birch tree with black bark marks, light airy canopy, full and finished on all sides` |
| 11 | Cụm nấm nhỏ | `Plant_Mushroom` | ≤ 150 | góc râm dưới cây | `a cluster of three small red-cap mushrooms with white spots, full and finished on all sides` |

- Đá: chỉ cần **Gen Shape** (không texture) cũng được, mình gán màu đá trong Blender.
- Cây gen 2–3 lần vẫn lẹm / thủng thì chuyển sang Meshy (30 credit / cây, Meshy 6 + texture). Không món nào trong bảng bắt buộc Meshy.
- Nhà chòi ăn, khay ăn, ổ rơm, nhà ngủ: đã có trong `Docs/MODEL_GEN_PLAN.md` mục 4–5, không lặp ở đây.

## 4. Giữ bằng code / shader (không gen)

| Thứ | Lý do |
|---|---|
| Cỏ, thảm cỏ, địa hình, lối mòn | gắn với độ cao, NavMesh; cỏ đã lay gió + rẽ ra khi bé đi qua |
| Mặt hồ, suối, thác, lá súng | shader nước: phản chiếu trời + mây, gợn mưa, vệt nước khi bé bơi; model không làm được |
| Hoa nhỏ (cúc, anh túc, chuông xanh, oải hương, mao lương) | gần 250 khóm, mỗi khóm 120 tam giác; model AI giảm xuống mức đó sẽ vỡ hình |
| Cây rừng xa ngoài rào | 260 cây, 150–400 tam giác; bản code nhẹ hơn |
| Rào, cột cổng | thẳng hàng theo lối, bản code đã đẹp |
| Trời, mây, mây trôi + bóng mây | bầu trời theo giờ; bóng mây là texture vẽ bằng code |
| Tia nắng, hạt bụi trong nắng, mưa, sương | hiệu ứng shader + hạt |
| Bướm, lá rơi | 4 loài bướm vẽ cánh bằng code, bay vỗ cánh, đậu hoa; lá rơi nổi trên mặt hồ, trôi theo suối |
| Hiệu ứng bé bơi | sóng mũi, vòng sóng quanh thân, giọt nước khi quạt chân, bọt khi nhảy xuống |
