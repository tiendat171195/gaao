# PawAI — Plan tổng thể

Game nuôi thú ảo 3D (cảm hứng Tamagotchi): 1 người = 1 thú, chết vĩnh viễn, tiến hóa theo chăm sóc + huấn luyện, đánh nhau bằng vuốt tay, PvP real-time có Ranking.

## Tech stack (đã chốt)

- **Unity 6.3 LTS** (thay 2022.3 vì bản này hết hỗ trợ), URP, C#.
- Android + iOS. Màn vườn để dọc, màn đấu để ngang.
- **Máy chủ riêng** (bạn chốt, thay Firebase + Photon): .NET 8 (ASP.NET Core) + SQLite, ở `Server/`. Máy chủ dùng lại đúng code luật C# thuần của game.
  - Tài khoản khách + mã chuyển máy, giờ máy chủ, sao lưu file game, rank: qua REST.
  - Tìm trận + PvP real-time: qua WebSocket. Máy chủ chạy trận và tính Elo.
  - Docker + Caddy (HTTPS tự động) để đưa lên VPS.
- Firebase **chỉ dùng FCM** (thông báo đẩy từ máy chủ), làm sau. Nhắc kiểu "bé đói" dùng thông báo cục bộ trên máy, không cần máy chủ.
- Photon: để dành khi đông người. `INetworkManager` là interface nên thay được mà không sửa màn tìm trận / màn đấu.
- **Toàn bộ logic game là C# thuần dạng Service.** Không viết luật game trong MonoBehaviour / UI.

## Chiến lược model thú: Gen 1 → Gen 2

- **Gen 1** = bộ thú do Claude dựng bằng script Blender (`Tools/Blender/`): base mesh + blendshape + xương, 5 dạng Adult. Dùng để build toàn bộ gameplay.
- **Gen 2** = bộ model đẹp hơn, bạn làm sau khi xong gameplay, bằng tool khác.
- Gameplay chỉ biết DNA + interface hiển thị (`IPetAvatar`). Gen 1 = `Gen1PetAvatar` (Phase 1.3). Đổi model chỉ cần thay FBX + lớp mapping DNA → hình, không sửa gameplay.
- Mã DNA có trường `Gen` (1..15). Thú Gen 1 / Gen 2 phân biệt ngay trong mã.

## Các Phase

| Phase | Nội dung | Trạng thái |
|---|---|---|
| 0 | Plan + kiến trúc + GDD ngắn | ✅ |
| 0.5 | POC hình ảnh thú bằng Blender | ✅ |
| Gen 1 | 5 dạng Adult (Lửa, Nước, Ánh Sáng, Thép, Bóng Tối) + FBX | ✅ (song song 1.1) |
| 1.1 | Nền móng Unity 6.3 + Core + Pet DNA (logic + test) | ✅ |
| 1.2 | Vườn dựng bằng code + camera + điều khiển thú (chạm / kéo) | ✅ |
| 1.3 | Thú Gen 1 trong Unity qua `IPetAvatar` + trạng thái bằng hình + animation code + Debug overlay | ✅ |
| 2.1 | Bệnh / chết vĩnh viễn / tưởng niệm / trứng mới (thừa hưởng 1 trait) | ✅ |
| 2.2 | Tiến hóa (CareScore, TrainingVector, seed + tính cách) + chỉ số + lực chiến | ✅ |
| 3.1 | SwipeRecognizer + BattleSimulation + Bot (logic thuần) | ✅ |
| 3.2 | Màn đấu ngang + Mode Huấn luyện (bóng mờ, slow-mo, 10 lần = thuộc chiêu) | ✅ |
| 4.1 | Máy chủ riêng: tài khoản khách + mã chuyển máy + sao lưu + giờ máy chủ | ✅ Chạy + test được ở container; chờ bạn thử trên điện thoại |
| 4.2 | PvP real-time qua máy chủ riêng (WebSocket) + tìm đối thủ (Elo ±100, lực chiến ±10%): người thật trước, vắng người thì người chơi ảo chạy trên máy chủ | ✅ Như trên |
| 4.3 | Ranking Elo + bậc + mùa giải 30 ngày (máy chủ quyết định) | ✅ Như trên |
| 4.4 | Đưa máy chủ lên VPS (Docker + HTTPS) | ⏳ Cần VPS + tên miền của bạn (`Server/README.md`) |
| 4.5 | Thông báo: cục bộ (bé đói / buồn ngủ / bẩn / ốm, trứng nở) + FCM (từ máy chủ) | 🔄 Cục bộ xong (package Mobile Notifications 2.5.0), chờ bạn thử trên điện thoại; FCM sau |
| 5.1 | Kinh tế + shop vườn + quảng cáo mock (tối đa 5 lần/ngày) | ✅ |
| 5.2 | Trang trí + phụ kiện + polish | ✅ |
| 5.3 | Build Android / iOS | 🔄 Có menu build Android (APK + AAB cho Google Play, kiểm khóa ký, số build tự tăng) + iOS; chờ bạn build thử (`Docs/BUILD.md`) |
| 6 | Model thật (Gen 2) + vườn đẹp + shader lông + LOD mobile | ⏳ (sau gameplay). Yêu cầu kỹ thuật: `Docs/MODEL_SPEC.md`; làm bằng tool AI: `Docs/AI_ART_GUIDE.md` |
| 7.1 | Cảm giác đánh (bạn góp ý sau lần build đầu): sửa lỗi thú đứng yên, bộ đệm vuốt, nhịp nhanh hơn, combo, thanh Nộ cho Tuyệt chiêu, nhận dạng vuốt dễ hơn, hình ra đòn thấy ngay (GDD G9d) | ✅ Chờ bạn đánh thử trên điện thoại |
| 7.2 | Thám hiểm (PvE): 5 vùng × 5 màn đấu sinh vật hoang (trùm cuối vùng), 1–3 sao, Coin, độ khó bám theo tiến hóa, tốn năng lượng; biển chỉ đường trong vườn (GDD G15) | ✅ Chờ bạn thử trên điện thoại |
| 7.3 | Giữ chân người chơi: quà mở game theo chuỗi 7 ngày + 3 nhiệm vụ mỗi ngày (nhận ở hòm thư, cờ đỏ báo có quà) + 2 kho báu mỗi ngày trong vườn (GDD G16) | ✅ Chờ bạn thử trên điện thoại |
| 8.1 | Âm thanh (bạn góp ý "lâu lâu mới nghe 1 lần"): nhạc nền vườn / trận, gió + lá + chim, bước chân, nước hồ, tắm, ăn, ngủ, vuốt ve, trận đấu, bật / tắt nhạc riêng (GDD G17) | ✅ Chờ bạn nghe thử trên điện thoại |
| 8.2 | Vuốt ve rõ ràng (xoa qua lại = vuốt, kéo đi = dắt) + chạm vào bé ra dáng chăm sóc (tim, mắt híp, cù 3 lần) (GDD G18) | ✅ Như trên |
| 8.3 | Trò chơi trong vườn: bóng (vuốt để ném, bé nhặt mang về), cần lông vũ (bé đuổi vồ), máy bong bóng (bé nhảy đớp), bé tự chơi bóng; nhiệm vụ ngày "chơi với bé" (GDD G19) | ✅ Như trên |
| 8.4 | Đồ mua có tác dụng: trang trí + phụ kiện làm nhu cầu hao chậm / ngủ ngon hơn; bé ngồi ghế, ăn túi bánh cối xay gió, ngắm đèn lồng, đuổi bướm ở vòm hoa (GDD G20) | ✅ Như trên |
| 9.1 | Bước chân nhẹ + tự nhiên hơn; camera vườn chụm / xoay / kéo 2 ngón = zoom / xoay / đổi góc, lưu góc ở cài đặt (GDD G17, G22) | ✅ Chờ bạn thử trên điện thoại |
| 9.2–9.3 | Thám hiểm thành **Săn quái rừng** (khác PvP): đánh theo đợt, chạm đánh + vuốt đập đất / đỡ / lướt, 5 loại quái + 5 trùm, thẻ kết quả có Đánh tiếp (GDD G21) | ✅ Như trên |
| 10.1 | Ngày / đêm theo giờ máy: nắng đổi theo giờ; đêm có đom đóm, sao trên hồ, đèn tự sáng, dế kêu; bé đi ngủ sớm, ngủ một mạch tới sáng (GDD G23) | ✅ Chờ bạn thử trên điện thoại |
| 10.2 | Vườn rau: 3 luống gieo / tưới / hái theo giờ thật, 4 loại quả mỗi loại 1 tác dụng, giỏ quả cho bé ăn, quầy hạt giống, thông báo quả chín (GDD G24) | ✅ Như trên |
| 10.3 | Săn quái rơi hạt giống, sổ tay quái rừng (thưởng Coin theo mốc), nhiệm vụ ngày "hạ 8 quái" + "thu hoạch rau" (GDD G25) | ✅ Như trên |
| 11.1 | Chiêu theo hệ (5 hệ × V cấp 1/2, thế thủ, Z cấp 1/2), mở dần theo tiến hóa; máy chủ dựng cùng bộ chiêu, trận khớp từng bit (GDD G26) | ✅ |
| 11.2 | Hiệu ứng chiêu PvP: hạt sáng + Bloom (1 lần vẽ), mỗi chiêu 1 kiểu riêng, giáp thép trên thân, khiên theo hệ, trạng thái cháy / chậm / choáng, ô chiêu trên HUD, âm thanh theo hệ (GDD G26b) | ✅ Chờ bạn xem trên điện thoại |
| 11.3–11.4 | Săn quái làm lại: màn dọc, bãi rừng nhìn từ trên, kéo để chạy né vùng đỏ, thả tay bé tự đánh, 3 nút chiêu theo hệ mở dần theo tiến hóa (GDD G21b) | ✅ Chờ bạn thử trên điện thoại |
| 12 | Chăm bé không cần đánh nhau: tình thân 6 cấp (chào đón, quà, bé an tâm, bé tự làm trò), món khoái, dạy 6 trò bằng vuốt (4 trò = lên Ultimate), sổ kỷ niệm + sinh nhật, đi dạo 5 nơi (hoa, hạt, bạn nhỏ), nhiệm vụ chăm + đổi nhiệm vụ (GDD G27–G31) | ✅ Chờ bạn thử trên điện thoại |
| 13 | Đời sống của bé: mong muốn (bong bóng suy nghĩ, hiểu ý bé được Coin), bé nói chuyện, nhật ký của bé mỗi ngày, thời tiết theo ngày (mưa tưới vườn rau, vũng nước, cầu vồng, trời xám theo mây, tiếng mưa), bếp nhỏ 10 món + món khoái (GDD G32–G35) | ✅ Chờ bạn thử trên điện thoại |
| 14 | Bộ não riêng của bé: 7 tính nết đổi dần theo cách nuôi, nhớ thói quen của bạn + kỷ niệm, học cách bạn đánh + nút "Bé tự đánh" (đấu hình nộm, Coin một nửa), LLM nhỏ chạy ngay trên máy (tải ở hòm thư, plugin LLMUnity): viết lại nhật ký, nghĩ câu nói, nghĩ chiến thuật giữa trận; mỗi sáng bé tự chọn điều mong nhất hôm nay (AI chọn trong danh sách, luật thực hiện) (GDD G36–G39) | ✅ Logic + test; cần cài plugin + thử trên điện thoại |
| 15 | Sửa lỗi AI trên Android, ra lệnh trò bằng vuốt trong vườn, bỏ hàng nút hướng dẫn chiêu, mộ có ảnh của bé cũ (GDD G40–G41) | ✅ |
| 16 | PvP màn dọc 3D: nhảy / né / bổ xuống / vẽ hình ra chiêu hệ, 7 đòn có tên, combo, sổ chiêu + luyện vẽ, bé tự đánh học đòn mới (GDD G42) | ✅ Chờ bạn thử trên điện thoại |
| 17 | Đi dạo bằng mắt bé: bản đồ khám phá 5 nơi, sương mù, 30 điểm mốc (GDD G43) | ✅ Như trên |
| 18 | Giao diện đẹp hẳn (UiKit, font Việt), hướng dẫn người mới 15 bước, AI tự tải (GDD G44) | ✅ Như trên |
| 19 | 12 loài × 6 biến thể, DNA v2, bản vẽ kỹ thuật model, đánh / thủ / di chuyển / ăn / tập tính theo loài, giáp bám người, 5 bộ test (GDD G45, `Docs/SPECIES_SPEC.md`) | ✅ Như trên |
| 20 | Loài × Hệ: 60 dạng (hệ do tiến hóa), 25 bộ chiêu riêng, model da bọc xương + chuyển động riêng cho Mèo / Hổ / Chim / Rắn / Rồng, tập tính vườn + bé tự khoe kỹ năng (GDD G46) | ✅ Chờ bạn thử trên điện thoại; 7 loài còn lại làm đẹp sau |
| 21 | Vườn 3D thật: địa hình cao thấp (sân sau cao 0,7 m, đồi, núi xa), hồ sâu 1,3 m + suối + thác, cảnh vật dựng bằng code + 6 shader cảnh / nước / trời, 26 ô model ngoài cho tool AI (FBX khuôn, lệnh Blender đưa model về chuẩn, game tự soát cỡ / tam giác), tắm thật ở hồ theo loài + lông ướt (GDD G47, `Docs/GARDEN_SPEC.md`) | ✅ Chờ bạn thử trong Unity / điện thoại; model đẹp do bạn gen theo `Docs/GARDEN_SPEC.md` |
| 1vs1 | Đấu 1vs1 thay PvP cũ: 1 mode, đối thủ người thật hoặc bot, luật đòn PvE, cử chỉ chạm / vuốt / vẽ vòng, camera nghiêng 45°, máy chủ lockstep `DuelMatch` (GDD G52) | ✅ Logic + test; chờ bạn thử trong Unity (bật `Features.Pvp`) |
| Tháp | Leo tháp: 100 tầng đấu 1vs1 với bot (bé nhiễm bóng + quái rừng), 10 chủ đề × luật bãi riêng, trùm mỗi 10 tầng (2 giai đoạn, trùm cuối đổi hệ), sao / thử thách / rương / danh hiệu, bản đồ tháp (GDD G53) | ✅ Logic + test + đo độ khó; chờ bạn thử trong Unity (bật `Features.Tower` hoặc DEV ▸ Săn ▸ Bản đồ tháp) |
| Trận nhanh | 1vs1 + Leo tháp chỉ còn vuốt né + vẽ 4 hình; bé tự chạy, tự cào chuỗi 3 nhịp; liên chiêu; hiệu ứng mới; cân lại 5 hệ + 100 tầng (GDD G69) | ✅ Logic + test + phim vẽ thử; chờ bạn thử trong Unity + đo fps |
| Vẽ đường săn | Cách chơi duy nhất của Săn quái, 10 map × 10 màn, 20 chiêu học dần (GDD G96): vẽ đường = lao chém cả đàn, 5 hình = 5 đòn, phá ấn trên đầu quái, Bão nét, chạm để chạy, hoạt cảnh cận mặt; bé học cách bạn vẽ rồi tự đánh; kiểu cũ đã bỏ (GDD G70–G72, G74, G75) | 🔶 đã làm xong, chờ Dat chơi thử chương 2, 3 trên máy |
| Âm thanh mới | Làm lại toàn bộ: tiếng mèo thật, chạm / vuốt, bước chân theo mặt đất, 6 bài nhạc nền, tiếng phản hồi + trận (GDD G73, thay phần 8.1) | 🔶 Chờ Dat nghe thử trên điện thoại |

## Kiến trúc thư mục

```
gaao/                            ← gốc repo = gốc project Unity
├── Assets/PawAI/
│   ├── Scripts/
│   │   ├── Core/   [PawAI.Core, C# thuần]   ServiceLocator, EventBus, Time, Random, Save, Config
│   │   ├── Pet/    [PawAI.Pet,  C# thuần]   Dna/, Needs/, Health/, Lifecycle/, Evolution/, PetService
│   │   │   └── View/ [Unity]                 IPetAvatar, Gen1PetAvatar, PlaceholderPetAvatar (thú tạm), PetMoodFx, DnaVisuals,
│   │   │                                     AccessoryView (phụ kiện)
│   │   ├── Core/Audio/ [C# thuần]            SoundBank (danh sách tiếng + nhạc; file ở Resources/Audio)
│   │   ├── Core/Unity/ [Unity]               MaterialFactory, Prim, VecExt, Sfx (phát âm thanh) — dùng chung cho View
│   │   ├── Garden/ [PawAI.Garden, C# thuần] GardenLayout, PetBrain, PetExpressionService, CareActionService, PointerGestures,
│   │   │                                     StrokeTracker (vuốt ve hay dắt), PlayService (trò chơi), DailyService (việc mỗi ngày),
│   │   │                                     CameraOrbit (zoom / xoay / đổi góc camera),
│   │   │                                     TipService (mẹo), NotificationPlanner + NotificationService (thông báo nhắc chăm thú),
│   │   │                                     BathRules (tắm hồ theo loài + lông ướt)
│   │   │   ├── Terrain/ [C# thuần]           GardenTerrain (địa hình, hồ sâu, suối), GardenSpots (chỗ đặt đồ), TerrainMath
│   │   │   ├── Scenery/ [C# thuần]           SceneryKit: cây / bụi / đá / hoa / rào / nhà / núi / mây dựng bằng code,
│   │   │   │                                 SceneryPlan (bố trí tất định), SceneryCatalog (34 ô model ngoài + tự soát cỡ)
│   │   │   └── View/ [Unity]                 GardenScene, GardenBuilder, GardenCamera, GardenInputRouter, PetController,
│   │   │                                     MemorialView, EggView, PetDeathFx, GardenUi (bảng đặt tên / thẻ / toast),
│   │   │                                     ShopStallView (quầy hàng), DecorBuilder (đồ trang trí), DecorLife (bé dùng đồ trang trí),
│   │   │                                     ToyViews (bóng, cần lông vũ, máy bong bóng + ToyPlayground),
│   │   │                                     GardenScenery + SceneryUnity (dựng cảnh vật, nạp model ngoài), GardenGround, PondBathView
│   │   ├── Battle/ [PawAI.Battle, C# thuần] SwipeRecognizer, BattleSimulation, BattleBot, BattleSession, AdventureService,
│   │   │                                     Săn quái: Hunt (quái), SkillBook (20 chiêu), HuntMaps + HuntScripts (100 màn), HuntSimulation, HuntSession, HuntLearning, HuntPathBot
│   │   │   └── View/ [Unity]                 BattleScene (màn ngang), BattleHud, FighterRig, DummyBuilder, ArenaBuilder (sân theo vùng),
│   │   │                                     HuntScene, HuntHud, HunterView, MonsterView (màn Săn quái)
│   │   ├── Economy/ [PawAI.Economy, C# thuần] EconomyService (ví Coin + quảng cáo 5 lần/ngày), ShopService,
│   │   │                                     CosmeticsService (phụ kiện + trang trí), IAdService + MockAdService
│   │   ├── Online/ [PawAI.Online, C# thuần] RankService (Elo + bậc + mùa), Matchmaker, GhostSearch (người chơi ảo),
│   │   │                                     INetworkManager: LocalNetworkManager (giả lập) / ServerNetworkManager (máy chủ),
│   │   │                                     Protocol (tin nhắn), ServerApi + OnlineService (tài khoản, sao lưu, chuyển máy),
│   │   │                                     ServerMatch (trận chạy ở máy chủ) — máy chủ biên dịch chung các file này
│   │   └── App/    [PawAI.App, Unity]       GameBootstrap (composition root)
│   ├── Resources/Pets/Gen1/                   PawAI_Gen1_PetKit.fbx + PawAI_Gen1_Anchors.json
│   ├── Resources/Shaders/                     PawAI/Gen1Fur, PawAI/Gen1Eye, PawAI/CreatureSkin, PawAI/Terrain, Scenery, Foliage,
│   │                                         Grass, Water, Sky (URP)
│   ├── Resources/Garden/Models/               (bạn tạo khi có model) ô model cảnh vật ngoài — FBX đúng tên ô, xem Docs/GARDEN_SPEC.md
│   ├── Editor/     [PawAI.Editor]           menu PawAI ▸ Setup Project, tự đặt thông số import FBX Gen 1
│   └── Tests/EditMode/ [NUnit]               chạy được cả Unity Test Runner lẫn dotnet
├── Server/                                    máy chủ riêng: PawAI.Server (ASP.NET Core + SQLite), PawAI.Server.Tests,
│                                              Dockerfile + docker-compose + Caddyfile, README (chạy trên Mac / VPS)
├── Tools/LogicTests/                          dotnet test (ngoài Unity)
├── Tools/BattleBalance/ · Tools/HuntBalance/   bot đo nhịp trận 1-1 / đo cân bằng Săn quái
├── Tools/NetStandardCheck/                    biên dịch code logic theo .NET Standard 2.1 (bộ thư viện Unity dùng)
├── Tools/UnityCompileCheck/                   compile thử code Unity bằng stub (ngoài Unity)
├── Tools/GardenPreview/                       xuất lưới vườn / 34 ô cảnh vật ra JSON cho Blender (ảnh xem trước, FBX khuôn)
├── Tools/GardenShot/ · Tools/TowerPreview/     vẽ thử vườn, đi dạo, bãi săn, tháp bằng đúng lưới + shader của game (không cần Unity)
├── Tools/Blender/                             bộ dựng thú Gen 1, ảnh xem trước + FBX khuôn (loài thú, cảnh vật vườn)
├── Docs/                                      PLAN, GDD, PROGRESS, art/
├── Packages/manifest.json
└── ProjectSettings/ProjectVersion.txt
```

**Luật:** asmdef logic bật `noEngineReferences` nên compiler cấm `using UnityEngine` trong logic. View chỉ hiển thị và đổi input thành lệnh gọi Service. Service đổi state rồi bắn event qua EventBus. App là nơi duy nhất chọn implementation cụ thể (Mock / mạng giả lập / máy chủ riêng).

## Quy trình mỗi Phase

1. Bạn gõ `Làm Phase X`, tôi chỉ làm đúng Phase đó.
2. Logic C# có unit test, tôi chạy `dotnet test` trong container trước khi giao (máy chủ: `dotnet test Server/PawAI.Server.Tests`).
3. Commit + push lên nhánh `claude/main`, cập nhật `Docs/PROGRESS.md`.
4. Bạn pull, mở Unity, test theo checklist, gửi lại lỗi Console / ảnh chụp.
