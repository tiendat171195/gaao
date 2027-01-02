# Cây nào, model nào dùng cho mùa nào

> File này in ra từ `Assets/PawAI/Scripts/Garden/Scenery/SeasonAssets.cs` (sửa ở đó, không sửa ở đây):
> `dotnet run --project Tools/GardenPreview -- --seasons`

**★** mùa chính của món · **có** có mặt · **–** không có mặt · *(chưa làm)* dáng dự định, hiện mùa đó vẫn trông như thường

## Đồ bày riêng từng mùa

Ảnh mẫu: `Docs/art/87_mau_vat_pham_4_mua.jpg`. Vườn có 4 chỗ bày, tới mùa nào thì bày món mùa đó; đường dạo bày xen kẽ cùng những món này.

| Chỗ | Mùa xuân | Mùa hè | Mùa thu | Mùa đông |
|---|---|---|---|---|
| 1 | Chậu quất Tết<br>`Spring_Kumquat` | Khóm hướng dương<br>`Summer_Sunflowers` | Đèn ông sao<br>`Autumn_StarLantern` | Cây thông đèn phủ tuyết<br>`Winter_Fir` |
| 2 | Tổ chim 3 trứng xanh<br>`Spring_Nest` | Thùng dưa hấu<br>`Summer_Melons` | 3 chậu cúc<br>`Autumn_Mums` | Chậu mai đỏ trong tuyết<br>`Winter_RedPlum` |
| 3 | Xe cút kít chở hoa<br>`Spring_Barrow` | Ô che nắng, tấm trải, giỏ mây<br>`Summer_Parasol` | Rơm, bí ngô, bắp<br>`Autumn_Harvest` | Người tuyết<br>`Winter_Snowman` |
| 4 | Chậu mai vàng<br>`Spring_Mai` | Bể phao, vịt cao su<br>`Summer_Pool` | Đống lá phong, cào tre<br>`Autumn_LeafPile` | Xe trượt tuyết chở quà<br>`Winter_Sled` |

## Cây

| Món | Tên trong game | Hình | Mùa xuân | Mùa hè | Mùa thu | Mùa đông |
|---|---|---|---|---|---|---|
| Cây anh đào | `Tree_Cherry` | dựng bằng code | ★ nở hồng kín cành, cánh bay | lá xanh *(chưa làm)* | lá đỏ cam *(chưa làm)* | cành trơ đọng tuyết *(chưa làm)* |
| Cây táo | `Tree_Apple` | dựng bằng code | ★ điểm hoa trắng hồng | quả xanh *(chưa làm)* | ★ quả chín đỏ *(chưa làm)* | cành trơ đọng tuyết *(chưa làm)* |
| Cây phong | `Tree_Maple` | dựng bằng code | lá non xanh tươi | lá xanh đậm *(chưa làm)* | ★ lá đỏ cam | cành trơ đọng tuyết *(chưa làm)* |
| Cây bạch dương | `Tree_Birch` | dựng bằng code | lá non | có | ★ lá vàng *(chưa làm)* | cành trơ đọng tuyết *(chưa làm)* |
| Cây sồi | `Tree_Oak` | dựng bằng code | lá non | tán xanh đậm *(chưa làm)* | lá vàng nâu *(chưa làm)* | cành trơ đọng tuyết *(chưa làm)* |
| Sồi già treo xích đu | `Tree_GreatOak` | dựng bằng code | lá non | tán xanh đậm *(chưa làm)* | lá vàng nâu *(chưa làm)* | cành trơ đọng tuyết *(chưa làm)* |
| Cây liễu rủ | `Tree_Willow` | dựng bằng code | lá non | ★ | lá vàng *(chưa làm)* | cành rủ đọng tuyết *(chưa làm)* |
| Cây thông | `Tree_Pine` | dựng bằng code | có | có | có | ★ tán đọng tuyết dày *(chưa làm)* |
| Thông cao | `Tree_TallPine` | dựng bằng code | có | có | có | ★ tán đọng tuyết dày *(chưa làm)* |
| Cây lá rộng ở xa | `FarTree_Broadleaf` | dựng bằng code | lá non | có | rừng vàng đỏ *(chưa làm)* | cành trơ đọng tuyết *(chưa làm)* |
| Thông ở xa | `FarTree_Pine` | dựng bằng code | có | có | có | tán đọng tuyết dày *(chưa làm)* |

## Bụi, hoa, cỏ, cây nước

| Món | Tên trong game | Hình | Mùa xuân | Mùa hè | Mùa thu | Mùa đông |
|---|---|---|---|---|---|---|
| Khóm uất kim hương | `Spring_Tulip` | dựng bằng code | ★ | – | – | – |
| Khóm thủy tiên | `Spring_Daffodil` | dựng bằng code | ★ | – | – | – |
| Khóm dạ lan hương | `Spring_Hyacinth` | dựng bằng code | ★ | – | – | – |
| Bụi lá tròn | `Bush_Round` | dựng bằng code | lá non | có | lá đỏ *(chưa làm)* | phủ tuyết *(chưa làm)* |
| Bụi cẩm tú cầu | `Bush_Flower` | dựng bằng code | có | ★ bông to, xanh tím *(chưa làm)* | bông khô *(chưa làm)* | phủ tuyết *(chưa làm)* |
| Hoa cúc trắng | `Flower_Daisy` | dựng bằng code | ★ | ★ | có | ẩn dưới tuyết *(chưa làm)* |
| Hoa anh túc | `Flower_Poppy` | dựng bằng code | ★ | có | có | ẩn dưới tuyết *(chưa làm)* |
| Hoa chuông xanh | `Flower_Bluebell` | dựng bằng code | ★ | có | có | ẩn dưới tuyết *(chưa làm)* |
| Hoa mao lương | `Flower_Buttercup` | dựng bằng code | ★ | có | có | ẩn dưới tuyết *(chưa làm)* |
| Oải hương | `Flower_Lavender` | dựng bằng code | có | ★ | có | ẩn dưới tuyết *(chưa làm)* |
| Khóm oải hương | `Clump_Lavender` | dựng bằng code | có | ★ | có | khô, phủ tuyết *(chưa làm)* |
| Khóm hoa đồng nội | `Clump_Meadow` | dựng bằng code | ★ | ★ | có | khô, phủ tuyết *(chưa làm)* |
| Khóm anh túc | `Clump_Poppy` | dựng bằng code | ★ | có | có | khô, phủ tuyết *(chưa làm)* |
| Khóm đậu cánh chim | `Clump_Lupine` | dựng bằng code | ★ | có | có | khô, phủ tuyết *(chưa làm)* |
| Khóm diên vĩ | `Clump_Iris` | dựng bằng code | ★ | có | có | khô, phủ tuyết *(chưa làm)* |
| Khóm bồ công anh | `Clump_Dandelion` | dựng bằng code | ★ | có | có | ẩn dưới tuyết *(chưa làm)* |
| Bồ công anh ven đường | `Walk_Dandelion` | file 3D | ★ | có | có | ẩn dưới tuyết *(chưa làm)* |
| Khóm hoa dại trộn | `Clump_Mix` | dựng bằng code | ★ | ★ | có | khô, phủ tuyết *(chưa làm)* |
| Khóm sao nhái | `Clump_Cosmos` | dựng bằng code | có | có | ★ | khô, phủ tuyết *(chưa làm)* |
| Khóm dã quỳ | `Clump_DaQuy` | dựng bằng code | có | có | ★ | khô, phủ tuyết *(chưa làm)* |
| Cỏ hồng | `Clump_Muhly` | dựng bằng code | có | có | ★ | khô, phủ tuyết *(chưa làm)* |
| Cỏ lau bạc | `Clump_Silver` | dựng bằng code | có | có | ★ | khô, phủ tuyết *(chưa làm)* |
| Bụi cỏ bông | `Clump_Wild` | dựng bằng code | có | có | ngả vàng *(chưa làm)* | khô, phủ tuyết *(chưa làm)* |
| Khóm dương xỉ | `Clump_Fern` | dựng bằng code | có | có | có | có |
| Dương xỉ rừng | `Clump_Bracken` | dựng bằng code | có | có | ngả nâu đồng *(chưa làm)* | có |
| Khóm ngọc trâm | `Clump_Hosta` | dựng bằng code | có | có | có | có |
| Lau sậy bờ hồ | `Plant_Reeds` | dựng bằng code | có | có | ngả vàng *(chưa làm)* | khô, phủ tuyết *(chưa làm)* |
| Lá súng | `Plant_LilyPad` | dựng bằng code | có | ★ | có | ẩn, mặt ao đóng băng *(chưa làm)* |
| Khóm sen | `Plant_Lotus` | dựng bằng code | lá non, chưa có bông *(chưa làm)* | ★ | có | ẩn, mặt ao đóng băng *(chưa làm)* |
| Sen trên đầm đường dạo | `Walk_Lotus` | file 3D | lá non, chưa có bông *(chưa làm)* | ★ | có | ẩn *(chưa làm)* |
| Cụm nấm | `Plant_Mushroom` | file 3D | có | có | ★ | ẩn dưới tuyết *(chưa làm)* |

## Thảm trên mặt đất

| Món | Tên trong game | Hình | Mùa xuân | Mùa hè | Mùa thu | Mùa đông |
|---|---|---|---|---|---|---|
| Thảm cánh anh đào rụng | `Clump_Petals` | dựng bằng code | ★ | ẩn *(chưa làm)* | ẩn *(chưa làm)* | ẩn *(chưa làm)* |
| Thảm cánh hoa tím | `Clump_VioletPetals` | dựng bằng code | ★ | có | ẩn *(chưa làm)* | ẩn *(chưa làm)* |
| Thảm lá rụng | `Clump_Leaves` | dựng bằng code | ẩn *(chưa làm)* | ẩn *(chưa làm)* | ★ | có |
| Thảm lá phong | `Clump_MapleLeaves` | dựng bằng code | ẩn *(chưa làm)* | ẩn *(chưa làm)* | ★ | có |
| Thảm lá thông | `Clump_Needles` | dựng bằng code | có | có | có | có |
| Thảm cỏ ba lá | `Clump_Clover` | dựng bằng code | ★ | có | có | có |
| Thảm rêu | `Clump_Moss` | dựng bằng code | có | có | có | có |
| Bèo tấm | `Clump_Duckweed` | dựng bằng code | có | ★ | có | ẩn *(chưa làm)* |

## Con vật

| Món | Tên trong game | Hình | Mùa xuân | Mùa hè | Mùa thu | Mùa đông |
|---|---|---|---|---|---|---|
| Chim én | `Spring_Swallow` | dựng bằng code | ★ | – | – | – |

## Điều kỳ diệu, bạn tí hon trên đường dạo

| Món | Tên trong game | Hình | Mùa xuân | Mùa hè | Mùa thu | Mùa đông |
|---|---|---|---|---|---|---|
| Lốc hoa đào | `Wonder_PetalDance` | dựng bằng code | ★ | – | – | – |
| Cờ cá chép | `Wonder_Carps` | dựng bằng code | ★ | – | – | – |
| Hoa đêm phát sáng | `Wonder_GlowBlooms` | dựng bằng code | ★ | – | – | – |
| Bạn nụ hoa | `Peek_Bud` | dựng bằng code | ★ | – | – | – |
| Bạn hoa quỳnh | `Peek_Moonflower` | dựng bằng code | ★ | – | – | – |

## Dùng quanh năm, mùa nào cũng như nhau

| Món | Tên trong game | Hình |
|---|---|---|
| Đá nhỏ (cuội) | `Rock_Small` | dựng bằng code |
| Đá vừa | `Rock_Medium` | dựng bằng code |
| Đá lớn (chìm 1 phần dưới đất) | `Rock_Large` | dựng bằng code |
| Phiến đá lát lối mòn | `Stone_Step` | dựng bằng code |
| Cột rào gỗ | `Fence_Post` | dựng bằng code |
| Cột cổng có đèn lồng (lối Thám hiểm) | `Fence_GatePost` | dựng bằng code |
| Đoạn thanh rào giữa 2 cột | `Fence_Rails` | dựng bằng code |
| Nhà gỗ (khu chòi ăn) | `House_FoodHut` | file 3D |
| Ổ ngủ | `Zone_Bed` | file 3D |
| Khay đồ ăn (rỗng, món chọn đặt vào lòng khay) | `FoodTray` | file 3D |
| Quầy hàng | `Zone_Shop` | file 3D |
| Hòm thư | `Mailbox` | file 3D |
| Hình nộm (Dễ; Thường / Khó dùng chung nếu thiếu Dummy_1 / Dummy_2) | `Dummy_0` | file 3D |
| Hình nộm Thường (riêng, không bắt buộc) | `Dummy_1` | dựng bằng code |
| Hình nộm Khó (riêng, không bắt buộc) | `Dummy_2` | dựng bằng code |
| Cổng đấu trường | `ArenaGate` | file 3D |
| Biển Thám hiểm | `AdventureSign` | file 3D |
| Gốc cây đặt sổ tay | `NotebookStump` | file 3D |
| Đá + cào tre của góc cát đi vệ sinh (cào tách Rake; mặt cát do SandBed dựng trong game) | `Garden_SandCorner` | file 3D |
| Rương kho báu (nắp tách Lid, gốc ở bản lề) | `Prop_TreasureChest` | file 3D |
| Luống rau (sống luống dài, 3 luống dùng chung; game giãn về đúng cỡ luống) | `FarmBed` | dựng bằng code |
| Hộp quà bạn bè (phần nắp + nơ tách tên Lid, bật lên khi mở) | `GiftBox` | file 3D |
| Giỏ quả | `Prop_FruitBasket` | file 3D |
| Nồi nấu nhỏ | `Prop_CookPot` | dựng bằng code |
| Quả trứng (cảnh nở bé lần đầu + trứng sau khi bé mất; vỏ trắng kem, đốm tô màu lông bằng code) | `Prop_Egg` | file 3D |
| Hốc vừa gieo hạt | `Crop_Seeds` | dựng bằng code |
| Mầm 2 lá | `Crop_Sprout` | file 3D |
| Cây dâu đang lớn (có hoa) | `Crop_Strawberry` | dựng bằng code |
| Cây dâu chín | `Crop_Strawberry_Ripe` | dựng bằng code |
| Cây cà rốt đang lớn | `Crop_Carrot` | dựng bằng code |
| Cây cà rốt chín (củ nhô khỏi đất) | `Crop_Carrot_Ripe` | dựng bằng code |
| Bụi việt quất đang lớn | `Crop_Blueberry` | dựng bằng code |
| Bụi việt quất chín | `Crop_Blueberry_Ripe` | dựng bằng code |
| Dây bí đang lớn (có hoa) | `Crop_Pumpkin` | file 3D |
| Dây bí chưa có hoa | `Crop_Pumpkin_Young` | file 3D |
| Dây bí có quả non còn xanh | `Crop_Pumpkin_Fruit` | file 3D |
| Dây bí có quả | `Crop_Pumpkin_Ripe` | file 3D |
| Ổ rơm đặt trứng (cảnh nở bé lần đầu + trứng sau khi bé mất) | `Prop_EggNest` | file 3D |
| Quả táo | `Prop_Apple` | file 3D |
| Dâu tây | `Prop_Strawberry` | file 3D |
| Cà rốt | `Prop_Carrot` | file 3D |
| Việt quất | `Prop_Blueberry` | file 3D |
| Bí ngô | `Prop_Pumpkin` | file 3D |
| Bát món nấu (10 món dùng chung) | `Prop_DishBowl` | dựng bằng code |
| Cháo trong tô (mặt cháo có hành + cà rốt, đặt vào lòng tô) | `Prop_Porridge` | file 3D |
| Pate trong tô | `Prop_Pate` | file 3D |
| Tô ăn (hạt, cháo, món nấu, pate) | `Prop_FoodBowl` | file 3D |
| Đĩa ăn (cá, táo, bánh) | `Prop_FoodPlate` | file 3D |
| Chén sữa (mặt sữa tách tên Milk) | `Prop_MilkSaucer` | file 3D |
| Đống hạt trong tô (Bite_0 đáy .. Bite_5 đỉnh) | `Prop_Kibble` | file 3D |
| Cá nướng trên đĩa (Bite_0 đuôi .. Bite_4 đầu) | `Prop_Fish` | file 3D |
| Táo cắt miếng trên đĩa (Bite_0..3 + lõi Core) | `Prop_AppleSlices` | file 3D |
| Bánh quy trên đĩa (cả đống nhỏ dần khi ăn) | `Prop_Cookies` | file 3D |
| Túi hạt (5 bát) | `Shop_Kibble` | file 3D |
| Gói cá (3 con) | `Shop_Fish` | file 3D |
| Túi táo (4 quả) | `Shop_Apple` | file 3D |
| Hộp sữa (4 chén) | `Shop_Milk` | file 3D |
| Hộp pate (3 hộp) | `Shop_Pate` | file 3D |
| Gói cháo (3 bát, cho bé ốm) | `Shop_Porridge` | file 3D |
| Hộp pháo hoa nhỏ (3 quả) | `Shop_FireworksSmall` | file 3D |
| Hộp pháo hoa lớn (8 quả) | `Shop_FireworksBig` | file 3D |
| Đèn trời | `Shop_SkyLantern` | file 3D |
| Lọ thuốc cảm | `Shop_Medicine` | file 3D |
| Lọ thuốc đặc trị | `Shop_StrongMedicine` | file 3D |
| Lọ vitamin | `Shop_Vitamin` | file 3D |
| Chai nước tăng lực | `Shop_EnergyDrink` | file 3D |
| Đá tự chọn hệ (cụm 5 viên) | `Shop_StoneAny` | dựng bằng code |
| Đá Lửa (ngọn lửa mài mặt) | `Shop_StoneFire` | dựng bằng code |
| Đá Nước (giọt nước mài mặt) | `Shop_StoneWater` | dựng bằng code |
| Đá Ánh sáng (sao 8 cánh) | `Shop_StoneLight` | dựng bằng code |
| Đá Thép (hình khiên) | `Shop_StoneSteel` | dựng bằng code |
| Đá Bóng tối (trăng khuyết) | `Shop_StoneShadow` | dựng bằng code |
| Bóng cao su | `Toy_Ball` | file 3D |
| Cần lông vũ | `Toy_FeatherWand` | dựng bằng code |
| Máy thổi bong bóng (thùng gỗ, loa kèn đồng; tay quay tách Crank) | `Toy_BubbleMachine` | file 3D |
| Nơ | `Acc_Bow` | dựng bằng code |
| Mũ len | `Acc_Beanie` | dựng bằng code |
| Khăn quàng | `Acc_Scarf` | dựng bằng code |
| Vương miện | `Acc_Crown` | dựng bằng code |
| Dây lồng đèn lụa (gốc phần = điểm treo trên dây) | `Decor_Lanterns` | file 3D |
| Ghế gỗ | `Decor_Bench` | dựng bằng code |
| Cối xay gió | `Decor_Windmill` | file 3D |
| Vòm hồng (khung gỗ cao 2,9 m + đá kê chôn 0,26 m, hồng leo mọc bằng code) | `Decor_FlowerArch` | file 3D |
| Cầu gỗ vồng qua suối | `Garden_Bridge` | file 3D |
| Đèn đá bên hồ | `Garden_StoneLantern` | file 3D |
| Đèn bão treo cành gỗ cạnh ổ ngủ | `Garden_NightLamp` | file 3D |
| Đèn bão treo cửa nhà (giá gỗ gắn tường phía -X) | `Garden_HutLamp` | file 3D |
| Thùng hứng nước mưa | `Garden_Barrel` | file 3D |
| Kệ củi có mái | `Garden_WoodPile` | file 3D |
| 3 chậu đất (cây trong chậu mọc bằng code) | `Garden_Pots` | file 3D |
| Nhà chim trên cột | `Garden_BirdHouse` | file 3D |
| Ghế gỗ ven đường | `Walk_Bench` | file 3D |
| Cột đèn lồng | `Walk_Lantern` | file 3D |
| Biển chỉ đường | `Walk_Signpost` | file 3D |
| Đoạn rào gỗ (2 m, game giãn theo đoạn) | `Walk_Fence` | file 3D |
| Gốc cây phủ rêu | `Walk_MossStump` | file 3D |
| Miếu mèo đá trong rừng thông | `Walk_CatShrine` | file 3D |
| Gốc cổ thụ rỗng ruột | `Walk_HollowTree` | file 3D |
| Giàn gỗ tử đằng | `Walk_Pergola` | file 3D |
