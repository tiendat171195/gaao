# PawAI — Model bữa ăn cần gen (bữa ăn từ từ, 16/12/2026)

> **22/12: danh sách model còn thiếu nay gộp ở `Docs/MODELS_TODO.md`.** File này giữ để tra tên phần tách và prompt của món ăn (món 1–7 đã có; `Prop_FoodTrayMenu` không cần nữa, menu nay là thẻ).

> **23/12:** thêm tô cháo `Prop_Porridge` và đĩa pate `Prop_Pate` (dựng bằng Blender, vơi dần khi bé ăn). Món ăn của bé nay đều là model thật.

> **18/12:** đã có model cho tô, đĩa, chén sữa, hạt, cá, táo cắt lát, bánh quy (ô khai báo trong `PropCatalog`, `MealView` gắn sẵn). Xem `Docs/RAW_GLB.md` mục 18/12 tối.


Bữa ăn từ từ (GDD G56) đang dựng tạm tô / đĩa / chén / món bằng khối trong code (`Garden/View/MealView.cs`).
Model thật làm trên Hunyuan 3D. **Chưa khai báo ô nào trong `PropCatalog`** (phiên khác đang sửa model slots): khi có file, thêm ô vào
`Core/Props/PropCatalog.cs` nhóm `PropGroup.Food` rồi cho `MealView.Build` gọi `PropModels.Mount` theo tên dưới đây (khối code giữ làm dự phòng).

Món ăn trên màn hình **vơi dần từng miếng**, nên model phải tách phần theo tên object (game ẩn dần từng phần):

| # | Món | Tên file | Cỡ chuẩn (m, rộng × cao × sâu) | Tam giác | Phần riêng (tên object trong FBX) | Phần riêng cho prompt (`{MÓN}`) |
|---|---|---|---|---|---|---|
| 1 | Tô ăn của mèo | `Prop_FoodBowl` | 0,42 × 0,11 × 0,42 | ≤ 900 | `Tint` = thân tô (game tô màu: xanh cho hạt, nâu cho cháo, trắng cho món nấu) | `a small ceramic pet food bowl, wide and shallow, thick rounded rim, empty` |
| 2 | Hạt trong tô | `Prop_Kibble` | 0,3 × 0,06 × 0,3 | ≤ 600 | `Bite_0` … `Bite_5` = 6 lớp hạt từ đáy lên đỉnh (lớp trên mất trước) | `a small heap of brown pet kibble pieces, round and cross shaped bits` |
| 3 | Đĩa | `Prop_FoodPlate` | 0,5 × 0,03 × 0,5 | ≤ 500 | — | `a flat round ceramic plate with a warm orange rim, empty` |
| 4 | Cá nướng | `Prop_Fish` | 0,42 × 0,08 × 0,14 | ≤ 1.200 | `Bite_0` (đuôi) … `Bite_4` (đầu) = 5 khúc từ đuôi tới đầu; `Bones` = bộ xương cá nằm dưới thịt | `a whole grilled fish lying flat, golden brown skin with grill marks, cute stylized` |
| 5 | Táo cắt miếng | `Prop_AppleSlices` | 0,3 × 0,07 × 0,3 | ≤ 800 | `Bite_0` … `Bite_3` = 4 miếng táo múi cau xếp vòng; `Core` = lõi táo có cuống | `four red apple wedges arranged in a circle around an apple core` |
| 6 | Chén sữa | `Prop_MilkSaucer` | 0,4 × 0,05 × 0,4 | ≤ 500 | `Milk` = mặt sữa (game hạ dần + co lại) | `a small shallow ceramic saucer with a blue rim, filled with white milk` |
| 7 | Đĩa bánh | `Prop_Cookies` | 0,3 × 0,05 × 0,3 | ≤ 500 | `Bite_0` … `Bite_2` = 3 cái bánh quy | `three round golden cookies stacked loosely` |
| 8 | Khay chọn món ở chòi ăn | `Prop_FoodTrayMenu` | 0,9 × 0,25 × 0,5 | ≤ 1.500 | — | `a small wooden tray holding a bag of kibble, a fish, a red apple and a milk bottle` |

Quả vườn trên đĩa: dùng lại `Prop_AppleSlices` tô màu theo quả (cần thêm `Tint` cho vỏ). Món nấu: `Prop_FoodBowl` + `Prop_DishBowl` có sẵn (phần `Tint` = món).

## Câu prompt (giống `GARDEN_MODELS_TODO.md`, thay `{MÓN}`)

```text
game-ready 3D asset for a cozy 3D mobile pet game, stylized realistic, natural soft colors, chunky clean readable silhouette
that reads well from a high camera, {MÓN}, single object, no ground plane, no base, no floating parts, centered,
front three-quarter view, plain white background, soft even lighting, no baked lighting, no shadows painted on, no text
```

- Hunyuan: Image to 3D (ảnh Gemini nền trắng), có texture, Octree 256, số mặt theo cột "Tam giác", xuất GLB.
- Món có cột "Phần riêng": sau khi gen cần tách phần trong Blender (cắt theo khúc / lớp, đặt tên object đúng bảng). Gửi GLB qua chat là mình tách + xuất FBX.
- Thứ tự nên làm: 1 → 4 → 6 → 2 → 5 → 3 → 7 → 8 (tô + cá + sữa thấy nhiều nhất).
