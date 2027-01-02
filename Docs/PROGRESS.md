# PawAI — Tiến độ

> File này cập nhật cuối mỗi Phase để session sau đọc là làm tiếp được ngay.

## Đã xong

- **Phase 0** — Plan + kiến trúc + GDD: `Docs/PLAN.md`, `Docs/GDD.md`.
- **Phase 0.5** — POC hình ảnh thú: ảnh `Docs/art/01..04`, bộ dựng `Tools/Blender/`.
- **Gen 1** — 5 dạng Adult (Lửa, Nước, Ánh Sáng, Thép, Bóng Tối):
  - Ảnh: `Docs/art/05_gen1_5_dang_adult.jpg`
  - Model: `Assets/PawAI/Art/Pets/Gen1/PawAI_Gen1_PetKit.fbx`
  - Blendshape thân: `to_adult_fire / water / light / steel / shadow`, `head_big`, `body_chubby`, `legs_long`
- **Phase 1.1** — Nền móng project Unity 6.3 + Core + Pet DNA:
  - Project: `Packages/manifest.json`, `ProjectSettings/ProjectVersion.txt`, `.gitignore`, `Assets/PawAI/link.xml`
  - Core (C# thuần): `ServiceLocator`, `EventBus`, `ILog`, `ITimeProvider` (+ `DebugTimeProvider` tua giờ), `SeededRandom` (PCG32), `ISaveService` (+ `JsonFileSaveService` ghi an toàn có .bak), `GameConfig`
  - Pet (C# thuần): `PetDna` (18 gene, có trường `Gen`), `DnaCodec` (mã `PF-XXXX-XXXX-XXXX` có ký tự kiểm tra), `DnaGenerator`, `PetNeeds` + `NeedsSimulator`, `PetService` (tạo / nạp / lưu, tính bù offline, chăm sóc, ngủ)
  - App: `GameBootstrap` (tự chạy khi Play, in DNA + nhu cầu ra Console)
  - Editor: menu **PawAI ▸ Setup Project** (URP + scene Main)
  - Test: 33 unit test, chạy cả Unity Test Runner và `dotnet test Tools/LogicTests`

- **Phase 1.2** — Vườn + camera + điều khiển thú:
  - Logic (C# thuần, có test): `GardenLayout` (5 khu: chòi ăn trái, hồ phải, sân tập sau, ổ giữa, tưởng niệm góc), `PointerGestureClassifier` (chạm / kéo / giữ lâu), `CareActionService` (cho ăn, tắm, vuốt ve, ngủ / dậy, từ chối khi no / chưa buồn ngủ), `PetBrain` (lệnh người chơi + tự lang thang, đói tới chòi ăn, buồn ngủ về ổ)
  - View (Unity): `GardenScene` (màn dọc, ánh sáng mềm, hậu kỳ URP, NavMesh nướng lúc chạy), `GardenBuilder` (dựng vườn bằng code), `GardenCamera` (theo thú + kéo), `GardenInputRouter` (chạm / kéo), `PetController` (NavMeshAgent), `PlaceholderPetAvatar` (thú tạm bằng khối, màu + tai / sừng / đuôi theo DNA) qua `IPetAvatar`
  - App: `SceneFlow` (vào vườn), `DevHotkeys` (phím 1/2/3 tua giờ, N in nhu cầu — chỉ Editor)
  - Editor Setup thêm: material gốc `Resources/PawAI/LitBase`, bật Input cũ, cho xoay dọc / ngang, gán dữ liệu hậu kỳ
  - Test: 50/50 pass. Thêm `Tools/UnityCompileCheck` compile thử code Unity bằng stub: pass

- **Phase 1.3** — Thú Gen 1 trong Unity + biểu cảm bằng hình + animation code + Debug overlay:
  - Model: FBX bản 2 `Assets/PawAI/Resources/Pets/Gen1/PawAI_Gen1_PetKit.fbx` + `PawAI_Gen1_Anchors.json`. Ảnh kiểm tra: `Docs/art/06_gen1_fbx_v2_kiem_tra.jpg`
    - **Sửa lỗi đuôi rơi xuống đất** (tâm hông tính sai), bỏ các mẫu `Kit_*` nằm dưới đất
    - Thân LOD0 38k đỉnh (PC) + **LOD1 13,6k đỉnh (điện thoại)**
    - Đủ 6 dạng mắt + mắt nhắm, 4 kiểu tai, 5 khe sừng × 3 dạng, 5 kiểu đuôi
  - Blender: `export_kit.py` viết lại, thêm `check_kit.py` (tự kiểm tra + ảnh xem trước), `pawai_kit.py` tách hàm đặt mắt / tai / sừng / đuôi
  - Logic (C# thuần, có test): `PetExpressionService`
    - Đói: nhìn chòi ăn + kêu theo nhịp
    - Bẩn: lông lấm lem + 2 / 4 ruồi
    - Buồn ngủ: mắt díp + ngáp
    - Ngủ: nhắm mắt
    - Thêm `PetService.SetNeedForDebug` cho công cụ test
  - View (Unity):
    - `Gen1PetAvatar`: DNA → blendshape / màu / bộ phận, bộ phận gắn xương. Chuyển động bằng code: bước chân, thở, vẫy đuôi, quay đầu nhìn, chớp mắt, ăn, kêu, ngáp, nằm ngủ
    - `PetMoodFx`: ruồi, bong bóng quả táo, chữ Z, tiếng kêu / ngáp tạo bằng code
    - `IPetAvatar` thêm `SetLook / LookAt / PlayCry / PlayYawn / HeadTop`
    - `PetController` tự chọn Gen 1 hoặc thú tạm, dựng lại khi có thú mới
  - Shader URP: `PawAI/Gen1Fur` (màu theo vertex color, viền giả lông tơ, độ bẩn), `PawAI/Gen1Eye` (mống mắt + đồng tử + đốm sáng)
  - Editor: `Gen1ModelPostprocessor` tự đặt thông số import FBX
  - App: `DebugOverlay` (nút DEV, chỉ Editor / bản dev) thay `DevHotkeys`
  - Test: 58/58 pass · compile check: pass

- **Phase 2.1** — Bệnh / chết vĩnh viễn / tưởng niệm / trứng mới:
  - Logic (C# thuần, có test):
    - `HealthRules` + `HealthService`: đồng hồ bỏ bê (G2); Mệt 24h → Ốm 72h → Nguy kịch 120h → Mất 168h (G3).
    - Chữa (G4): chăm kỹ (cháo + chăn + lau trong 12h) hoặc thuốc → hồi phục 24h / 48h; quá 24h không chăm thì tái phát.
    - Hệ số chỉ số −30 / −40 / −60% và cờ cấm tập / Rank (dùng ở Phase 2.2 / 3 / 4).
  - Logic: `PetService` tính bù offline theo bước 15 phút, nên biết đúng giờ thú mất. Mất → bia mộ (`MemorialEntry`) + trứng (`EggFactory`, thừa hưởng 1 trong 8 nhóm trait) → 24h sau `HatchEgg(tên)`. Tên chuẩn hóa ở `PetNames`.
  - Logic: file lưu bản 2 (trứng + bia mộ + sức khỏe), đọc được file bản 1.
  - Vườn khi ốm:
    - Cho ăn = cháo, ngủ ổ = đắp chăn, chạm = lau người (không đánh thức thú).
    - Không chịu xuống hồ.
    - Đi chậm, không chạy, hay về ổ nằm.
    - Biểu cảm thêm Mệt / Ốm / Nguy kịch / Đang hồi phục.
  - View (Unity):
    - Thú ốm: lông nhợt (`_Pale` trong shader), run lẩy bẩy, túi chườm, mây mưa khi nguy kịch, chăn, khăn lau, bát cháo, dấu + khi đang hồi phục.
    - `PetDeathFx`: cảnh chia tay.
    - `MemorialView`: bia mộ có chữ, chạm để xem thẻ.
    - `EggView`: trứng trong ổ, lắc lư khi sẵn sàng, nứt + vỡ khi nở.
    - `GardenUi`: bảng đặt tên + thẻ chữ, uGUI dựng bằng code.
    - Camera đổi theo thú / bia / trứng.
  - Bảng DEV: nút Mệt / Ốm / Nguy kịch / Chết / Uống thuốc / Khỏi bệnh / Trứng nở được ngay
  - Test: 81/81 pass · compile check: pass

- **Phase 2.2** — Tiến hóa + chỉ số + lực chiến:
  - Logic (C# thuần, có test):
    - `EvolutionRules` + `EvolutionService`: giai đoạn theo tuổi (3 / 7 / 14 / 30 ngày), CareScore 7 ngày.
    - Điểm tập 4 hướng, có giới hạn mỗi ngày; nhiễu theo tính cách + seed.
    - Chọn 1 trong 5 dạng Adult theo G7; DNA trượt dần từ Teen; điều kiện Ultimate.
    - `StatsRules`: chỉ số + lực chiến (G8), nhân hệ số bệnh.
    - `PetService` thêm bước tính `IPetStepper`, `Spend` (tập tốn nhu cầu), `AgeForDebug`.
    - Bia mộ lưu thêm giai đoạn + dạng.
  - Vườn:
    - Chăm sóc → điểm Chăm sóc.
    - Thả thú vào sân tập → đấm hình nộm (Sức mạnh, ốm / quá mệt thì từ chối).
    - Dắt chạy → Tốc độ; bỏ bê / ốm → Bóng tối.
  - Model: file mốc neo có thêm độ dời đầu mỗi xương theo từng blendshape (xuất lại chỉ JSON, FBX giữ nguyên). Ảnh kiểm tra dãy tiến hóa: `Docs/art/07_gen1_tien_hoa_kiem_tra.jpg`.
  - View:
    - `Gen1PetAvatar` đổi dáng mượt theo giai đoạn / dạng, xoay khớp quanh đúng tâm đã dời; động tác đấm hình nộm; Ultimate to hơn.
    - `PetMoodFx`: quầng sáng + tia lấp lánh + tiếng chuông khi tiến hóa, hào quang Ultimate.
    - DNA trượt thì dựng lại hình.
  - Bảng DEV: xem giai đoạn / dạng / CareScore / điểm tập / chỉ số / lực chiến; nút +1 ngày tuổi, Lên giai đoạn, Thuộc 1 chiêu, +10 từng hướng.
  - Test: 100/100 pass · compile check: pass

- **Phase 3.1** — Logic đấu (C# thuần, assembly `PawAI.Battle`, chưa có màn hình):
  - `SwipeRecognizer`: ngang / lên / xuống / V / Z, vuốt sai (ngắn, chậm, không rõ hình), hệ số vuốt 0,7–1,3, ngưỡng theo DPI.
  - `BattleSimulation`:
    - Damage theo G9; chí mạng ×1,5; hồi chiêu 0,8 s; vuốt sai hở 1 s.
    - Đỡ (giảm 80%) và phản đòn (đỡ ≤ 0,2 s trước đòn); đòn mạnh cắt đòn đang vung.
    - SPD cao ra đòn trước; hết 90 s so %HP; bước cố định 1/30 s có seed nên chạy lại ra đúng kết quả.
  - `BattleBot`: 3 mức Dễ / Thường / Khó, dùng đúng cổng vuốt như người chơi. Mức Khó biết canh phản đòn.
  - Test: 120/120 pass, gồm "Bot Khó thắng Bot Dễ ≥ 75% trận" · compile check: pass

- **Phase 3.2** — Màn đấu ngang + Mode Huấn luyện + đấu Bot:
  - Logic (C# thuần, có test):
    - `BattleSession`: Huấn luyện học chiêu (vuốt đúng 10 lần = thuộc chiêu, vuốt sai không phạt, slow-mo khi hình nộm vung đòn, gợi ý đỡ).
    - `BattleSession`: Đấu Bot 90 giây. Chỉ số từ `EvolutionService.Stats`, chiêu chưa thuộc yếu hơn, điểm tập theo đòn trúng + thưởng thắng, tốn năng lượng, ốm / ngủ không vào được.
    - `EvolutionService` lưu tiến độ từng chiêu (`SkillProgress`).
  - View (assembly `PawAI.Battle.View`):
    - `BattleScene`: màn ngang, đấu trường, thú Gen 1 vs hình nộm 3 màu, camera riêng, đọc nét vuốt.
    - `FighterRig`: vung đòn, lao tới, giật lùi, khiên, choáng, ngã.
    - `FxBurst`: tia văng, vòng sáng, chữ nổi.
    - `BattleHud`: 2 vạch HP mờ, vạch thời gian, vết ngón tay, bóng mờ nét vuốt + chấm chạy theo, 10 chấm tiến độ, thẻ kết quả.
  - Vườn: chạm hình nộm ở sân tập → thẻ chọn Huấn luyện / Đấu / Thôi (`GardenUi.ShowChoice`). Vườn tạm dừng khi đấu (`GardenScene.SetPaused`).
  - App: `SceneFlow.EnterBattle` chuyển vườn ⇄ màn đấu. Bảng DEV có nút vào sân tập nhanh.
  - Test: 128/128 pass · compile check: pass

- **Phase 5.1** — Kinh tế + quầy hàng trong vườn + quảng cáo giả lập (làm trước Phase 4 theo lựa chọn của bạn):
  - Core: `WalletData`, `ICoinWallet`, sự kiện `CoinsChanged`, `EconomyConfig` (G11 / G11b).
  - File lưu bản 3: `GameSave.Wallet`. Ví là của người chơi, thú mất vẫn còn. File bản 1 / 2 được cấp 200 Coin.
  - Logic (C# thuần, assembly mới `PawAI.Economy`, có test):
    - `EconomyService`: ví Coin (cộng / trừ, có trần, lưu ngay khi đổi) + quảng cáo tự nguyện.
      - Tối đa 5 lượt / ngày theo giờ trên máy; chỉnh đồng hồ lùi không được thêm lượt.
      - Xem hết mới có thưởng (+20 Coin hoặc +20 năng lượng); bỏ qua thì không mất lượt.
    - `IAdService` + `MockAdService`: quảng cáo giả 3 giây, có Bỏ qua và giả lập hết quảng cáo.
    - `ShopService`: thuốc 60 / 150 (đi qua `HealthService.GiveMedicine`), bánh thưởng 25, nước tăng lực 30. Không bán khi không cần, không đủ tiền thì không trừ gì.
    - `BattleSession` nhận `ICoinWallet`: thắng hình nộm Dễ / Thường / Khó +5 / +10 / +15 Coin, hiện trên thẻ kết quả.
  - View:
    - Khu `Shop` + `ShopStallView`: quầy gỗ mái bạt sọc, biển "QUẦY HÀNG" + đồng Coin, 3 món bày trên quầy, lối đá dẫn tới. Ảnh kiểm tra (dựng lại đúng các khối bằng Blender): `Docs/art/08_quay_hang_kiem_tra.jpg`.
    - Chạm quầy → `GardenScene.ShopTapped`.
    - `GardenUi.ShowChoice` có nút xám (không bấm được) và tự giãn theo số nút. Thêm `ShowLive` (thẻ chữ tự cập nhật, dùng cho quảng cáo giả đếm ngược) và `Toast` (dòng báo nhanh, không chặn chạm).
  - App:
    - `SceneFlow.OpenShop`: thẻ quầy hàng (Coin, lượt quảng cáo, 3 món, 2 kiểu quảng cáo). Mua xong thú ăn ngay + toast. Xem quảng cáo xong mở lại quầy.
    - `GameBootstrap` tạo `MockAdService` / `EconomyService` / `ShopService` và cho quảng cáo giả chạy theo giờ thật.
    - Bảng DEV có mục Kinh tế.
  - Test: 149/149 pass · compile check: pass

- **Phase 5.2** — Phụ kiện + trang trí vườn + polish:
  - Core: `AccessoryKind` (Nơ, Mũ len, Khăn quàng, Vương miện), `DecorKind` (Dây đèn lồng, Ghế gỗ, Cối xay gió, Vòm hoa), `CosmeticsData`, sự kiện `AccessoryChanged` / `DecorAdded`, giá ở `EconomyConfig` (G12).
  - File lưu bản 4: `GameSave.Cosmetics`. Đồ là của người chơi, thú mất vẫn còn. File bản 3 đọc ra là chưa có đồ.
  - Logic (C# thuần, có test): `CosmeticsService`.
    - Mua bằng Coin, mua 1 lần là có mãi.
    - Phụ kiện mua xong tự đeo, mỗi lúc 1 món, chạm để đeo / tháo.
    - Trang trí mua xong báo vườn dựng thêm.
    - Công cụ test "có hết đồ".
  - View:
    - `IPetAvatar` thêm `HeadAnchor` + `HeadRadius` (Gen 1 = tâm đầu con của xương head; thú tạm = khối đầu).
    - `AccessoryView` dựng 4 phụ kiện bằng khối, cỡ theo bán kính đầu, đeo cả ở vườn lẫn màn đấu.
    - `DecorBuilder` dựng 4 món trang trí ở chỗ cố định, có vật cản. Cối xay quay, đèn lồng đung đưa (`DecorMotion`), mua xong bật lên (`PopIn`).
    - `GardenScene` dựng sẵn đồ đã mua trước khi nướng NavMesh. Mua món mới thì camera lia tới rồi nướng lại NavMesh tại chỗ (`NavMeshBuilder.UpdateNavMeshData`).
    - Ảnh kiểm tra: `Docs/art/09_phu_kien_trang_tri_kiem_tra.jpg`. Phụ kiện đeo trên FBX Gen 1 thật trong Blender; đồ trang trí dựng lại đúng các khối trên bản đồ vườn.
  - Polish:
    - `SynthAudio` (Core.Unity) dùng chung việc tạo âm thanh bằng code. `UiSounds` kêu "ting-ting" khi nhận Coin, "cạch-ting" khi tiêu.
    - `TapBounce`: quầy hàng + hình nộm nảy nhẹ khi chạm.
    - Thú nhảy lên khoe khi đeo phụ kiện mới.
  - App: quầy hàng có thêm thẻ **Phụ kiện cho bé...** / **Trang trí vườn...**. Bảng DEV có **Có hết đồ (test)**, **Đổi phụ kiện**.
  - Test: 157/157 pass · compile check: pass

- **Phase 5.3 (đang làm)** — Build Android:
  - `Editor/PawAIBuild.cs`: menu **PawAI ▸ Build Android ▸ Dev (APK)** / **Dev + chạy trên điện thoại (USB)** / **Release (APK)**.
    - Tự đặt tên gói `com.pawfit.game`, bản `0.5.3` (mã 53), IL2CPP + ARM64, APK (không AAB), scene Main.
    - Báo rõ nếu chưa cài module Android hoặc chưa chạy Setup Project.
  - Bản Release dùng `NoAdService`: không có bảng DEV, không có quảng cáo giả. `Application.targetFrameRate = 60` (điện thoại mặc định chỉ 30 fps).
  - Sửa input: không tắt "chuột giả từ chạm" nữa (để bảng DEV IMGUI bấm được trên điện thoại); trên điện thoại chỉ đọc cảm ứng.
  - Hướng dẫn cài môi trường Mac + build + cài APK: `Docs/BUILD.md`.
  - Icon app `Assets/PawAI/Art/Icon/PawAI_Icon.png`:
    - Thú Gen 1 thật đeo nơ, render bằng Blender, đã kiểm tra khung vuông bo góc + khung tròn của Android.
    - Menu build tự đặt làm icon mặc định (`PlayerSettings.SetIcons`).
    - Script render: Blender + `check_kit.spawn`, camera 85 mm nhìn đầu + ngực, nền gradient xanh vườn.
  - Test: 158/158 pass · compile check: pass (cả chế độ Editor lẫn chế độ bản phát hành không có `UNITY_EDITOR`)
  - **Soát API với mã nguồn Unity thật** (UnityCsReference, tag `6000.3.29f1`, bạn cho phép đọc). Script: `Tools/ApiAudit/api_audit.py`.
    - 462 thành viên engine + editor mà code dùng: đều có, đúng namespace. Chữ ký các hàm có tham số đã soát tay, gồm `AudioClip.Create` (bản 5 tham số), `Physics.Raycast(Ray, out hit, float)`, `NavMeshBuilder.CollectSources / BuildNavMeshData / UpdateNavMeshData`, `BuildPipeline.BuildPlayer(BuildPlayerOptions)`, `PlayerSettings.SetIcons / SetApplicationIdentifier / SetScriptingBackend(NamedBuildTarget, ...)`.
    - `NavMeshBuildMarkup.applyToChildren` mặc định = true, nên đánh dấu vật cản áp dụng cho cả object con.
    - **Sửa lỗi:** Setup đặt Active Input Handling = Both, nhưng Unity 6.3 coi giá trị này là "invalid" khi không cài package Input System (và build coi như bật Input System mới). Giờ Setup đặt Input Manager (Old) = 0, giá trị hợp lệ duy nhất cho project này.
    - Stub `Scene` chuyển về đúng `UnityEngine.SceneManagement` (code không gõ tên kiểu này nên trước đó cũng không lỗi).
  - **Build iOS:** menu **PawAI ▸ Build iOS ▸ Dev / Release (project Xcode)**.
    - Tên gói `com.pawfit.game`, build number 53, ký tự động.
    - Ra `Builds/iOS/`. Hướng dẫn Xcode + Apple ID miễn phí: `Docs/BUILD.md` mục 12.
    - API `PlayerSettings.iOS.buildNumber / appleEnableAutomaticSigning` đã soát với mã nguồn Unity.
  - **Hòm thư cài đặt** (G13):
    - `SettingsService` (Core, C# thuần, có test) lưu file riêng `settings`. Âm thanh bật / tắt = `AudioListener.volume`.
    - `MailboxView` cạnh cổng đấu trường (`PointerTarget.Mailbox`, nảy khi chạm).
    - `SceneFlow.OpenSettings`: âm thanh, copy mã DNA (`GUIUtility.systemCopyBuffer`), phiên bản (`Application.version`). 3 API này đã soát với mã nguồn Unity.
  - Test: 160/160 pass · compile check: pass
    - Chưa soát được (cần repo `Unity-Technologies/Graphics`, chưa được phép đọc): API URP + SRP Core (URP Asset, Volume / Bloom / Tonemapping...) và shader HLSL. Đây là API ổn định từ URP 10+, rủi ro thấp.

- **Phase 4 phần không cần tài khoản** (làm trước khi có Firebase / Photon):
  - Core:
    - `RankTier`, `RankData`, sự kiện `RankChanged`, `RankConfig` + `MatchmakingConfig` (G10 / G10b).
    - File lưu bản 5: `GameSave.Rank` (của người chơi), `PetData.BestTier` → bia mộ `BestRank`.
  - Logic (C# thuần, assembly mới `PawAI.Online`, có test):
    - `RankRules` + `RankService`: Elo K = 32, 5 bậc, mùa 30 ngày + reset mềm, thắng PvP +30 Coin, ốm cấm Rank.
    - `MatchmakingRules` + `Matchmaker`: ±100 / ±10%, nới ±200 / ±20% sau 30 giây, gợi ý Bot sau 60 giây.
    - `INetworkManager` + `LocalNetworkManager`: mạng giả lập ghép với người chơi giả theo đúng luật.
  - View / App:
    - Chạm cổng đấu trường → thẻ rank.
    - Bảng DEV: Thắng / Thua PvP giả.
    - `RankService` đăng ký trong `GameBootstrap`.
  - **Màn tìm trận + PvP với người chơi ảo (G10c)**, chạy được khi chưa có máy chủ:
    - `BotPlayers`: 600 người chơi ảo cố định theo số hiệu, thú cùng giai đoạn với mình, chỉ số khớp lực chiến.
    - `BotConfig.Persona`: tay nghề theo Elo + 4 lối đánh. `AimParry` cho phép người giỏi canh phản đòn.
    - `BattleMode.Ranked` + `RankedOpponent`: đấu 90 giây với đối thủ cho trước. Bỏ cuộc = thua.
    - `LocalNetworkManager` dùng người chơi ảo, dày hơn: chờ ở giữa 10,5 giây.
    - Vườn:
      - Cổng đấu trường ▸ Tìm trận → màn đếm giây (nới khoảng 30 giây, nút Đấu hình nộm 60 giây, Hủy tìm) → "Tìm thấy đối thủ!" 2,4 giây.
      - `GardenUi.ShowLive` hiện được nhiều nút.
    - Màn đấu:
      - `BattleScene.EnterRanked` dựng thú đối thủ thật bên phải (DNA + dáng tiến hóa + phụ kiện), giới thiệu "Kem VS Mun".
      - Thẻ kết quả có Elo trước → sau / lên-xuống bậc / +30 Coin (`RankService.ApplyMatch`).
    - Test: người chơi ảo (cố định theo số hiệu, khớp lực chiến, tay nghề theo Elo), Persona, trận Ranked, test xuyên suốt tìm trận → đấu → rank.
  - Test: 179/179 pass · compile check: pass (Editor + Release) · soát API: 467 thành viên khớp

- **Mẹo hướng dẫn + cảm giác đánh** (làm trong lúc chờ bạn build):
  - `TipService` (Garden, C# thuần, có test): 10 mẹo theo tình huống, mỗi mẹo 1 lần (lưu `settings`), cách nhau ≥ 25 giây.
    - Mở đầu theo thứ tự chạm đất → vuốt ve → dắt, chờ người chơi làm theo (hoặc 40 giây).
    - Ốm được ưu tiên. Người chơi tự làm trước thì bỏ qua mẹo đó.
    - `WelcomeBack`: "Bạn vắng X giờ. Bé đang đói, bẩn..." lúc vào game (`PetService.LastAwayHours`).
  - `GardenUi.Tip` (khung vàng dưới màn hình, không chặn chạm). Router báo chạm đất / dắt. SceneFlow báo mở quầy / sân tập / đấu trường. Hòm thư ▸ Xem lại hướng dẫn.
  - Màn đấu:
    - Khựng hình 0,035–0,15 giây khi trúng đòn (theo độ mạnh / chí mạng / phản đòn / hạ gục).
    - Rung camera, hạ gục chậm 1 giây (`Time.timeScale`, tính theo giờ thật).
    - Rời màn đấu luôn trả `timeScale = 1`.
  - Test: 185/185 pass · compile check: pass (Editor + Release) · soát API: 468 thành viên khớp

- **Phase 4.1 – 4.3 · Máy chủ riêng** (bạn chọn phương án 1: tự host cho tất cả, Firebase chỉ dùng FCM, Photon để dành khi đông người; G10d):
  - Logic dùng chung (C# thuần, Unity và máy chủ biên dịch cùng 1 code):
    - `RankRules.RollSeason / Apply / Copy`: luật mùa + Elo tách khỏi `RankService`, máy chủ dùng y hệt.
    - `RankService.Adopt` (lúc đăng nhập) + `ApplyServerMatch` (sau trận): chép rank của máy chủ về máy.
    - `GhostSearch`: hàng người chơi ảo tách từ mạng giả lập (kết quả giả lập không đổi). Máy chủ dùng khi vắng người.
    - `BattleSimulation(tieFirst)`: 2 bên SPD bằng nhau thì máy của bên 1 tính đúng thứ tự như máy chủ.
    - `IMatchFeed` + chế độ trận theo nhịp máy chủ trong `BattleSession`:
      - Nét vuốt của mình gửi lên máy chủ, máy chủ chốt bước nào thì áp ở bước đó.
      - Máy chạy chậm 2 bước làm đệm, tụt xa thì chạy dồn.
      - Kết quả theo máy chủ. Mất kết nối = thua.
    - `ServerMatch`: trận chạy ở máy chủ (nhận vuốt, người chơi ảo nghĩ, chạy bước, ghi nét đã chốt, bỏ cuộc).
  - Client (C# thuần, Online):
    - `Protocol`: tin nhắn JSON. Số thực gửi dạng bit nên 3 nơi chạy trận giống hệt.
    - `ServerApi` + `IHttpTransport` (`DotNetHttpTransport` để test), `ClientWebSocketTransport`, `ServerClock` (Core).
    - `OnlineService`: tài khoản khách, giờ + rank, sao lưu 2 phút / khi ẩn app, biệt danh, mã chuyển máy (đặt chờ ở khóa `restore`, mở lại game mới thay).
    - `ServerNetworkManager` + `NetMatchFeed`. `INetworkManager` gọn lại: bỏ `SendSwipe / OpponentSwipe / OpponentLeft`, thêm `Update()` + trạng thái `Connecting`.
  - Máy chủ `Server/PawAI.Server` (ASP.NET Core .NET 8 + SQLite):
    - REST: giờ, tài khoản khách (giới hạn theo IP), `/v1/me`, biệt danh, lưu game (409 khi lệch bản), mã chuyển máy (thu hồi máy cũ).
    - WebSocket `/v1/pvp`: chào bằng mã đăng nhập, mỗi tài khoản 1 kết nối, giới hạn 40 tin / giây.
    - `MatchService` (1 luồng):
      - Ghép người thật trước. Chờ 6 giây thì thả người chơi ảo (mã người chơi giả như người thật).
      - Chạy trận 30 bước / giây, hết trận tính Elo + Coin, ghi lịch sử trận.
    - Kiểm vé tìm trận: chặn chỉ số vượt trần của giai đoạn, máy chủ tự tính lực chiến.
    - `Dockerfile` + `docker-compose.yml` + `Caddyfile` (HTTPS tự động), `Server/README.md` (chạy trên Mac / VPS, sao lưu, cấu hình, API, giới hạn).
  - Unity:
    - `UnityHttpTransport` (UnityWebRequest). `ServerUrl` đọc `Resources/PawAIServer.txt`; bản Dev ghi đè được ở bảng DEV.
    - `GameBootstrap`: `ServerClock` + có địa chỉ thì `OnlineService` + `ServerNetworkManager`, không có thì mạng giả lập như cũ. Ẩn app = tải lên, quay lại = đồng bộ giờ.
    - `SceneFlow`:
      - Tìm trận chờ nối máy chủ (12 giây; lỗi thì gợi ý đấu hình nộm), rớt mạng lúc tìm thì báo.
      - Vé gửi kèm dạng thú + phụ kiện. Thẻ kết quả theo Elo máy chủ.
      - Hòm thư: biệt danh / mã chuyển máy / nhập mã (xong thì đóng game).
    - `BattleScene`: trận qua máy chủ dùng `IMatchFeed`, hiện "Chờ đối thủ vào trận...".
    - Bảng DEV: mục Máy chủ (trạng thái, ping, lệch giờ, ô địa chỉ, Nối lại).
    - Build: `PlayerSettings.insecureHttpOption = DevelopmentOnly` (bản Dev nối được http:// máy Mac, Release bắt buộc https). `link.xml` giữ thêm `PawAI.Battle` + `PawAI.Online` (Newtonsoft đọc tin nhắn khi build IL2CPP).
  - Test:
    - 197/197 logic, gồm 2 máy chạy lại khớp máy chủ từng bit, có cả lúc SPD bằng nhau, người chơi ảo trên máy chủ, bỏ cuộc, đệm / chạy dồn.
    - 8/8 end-to-end máy chủ thật (`dotnet test Server/PawAI.Server.Tests`, khoảng 10 giây).
  - Kiểm tra: compile check pass (Editor + Release) · `Tools/NetStandardCheck` (biên dịch theo .NET Standard 2.1 như Unity) pass · soát API: 498 thành viên khớp Unity 6000.3.29f1 (UnityWebRequest, InsecureHttpOption, EditorApplication.isPlaying...) · `dotnet publish` + bố cục Docker publish được.
  - Chưa chạy được ở container:
    - Docker image (container không có Docker daemon; `docker compose config` hợp lệ).
    - Unity thật: UnityWebRequest / ClientWebSocket trên điện thoại, bàn phím ô nhập mã.

- **Phase 4.5 · Thông báo cục bộ** (bạn chọn làm tiếp, G14; FCM từ máy chủ để sau):
  - Logic (Garden, C# thuần, có test):
    - `NotificationPlanner`: mô phỏng tới trước 8 ngày bằng đúng `NeedsSimulator` + `HealthRules` trên bản sao dữ liệu (`PetHealth.Clone`), lấy lần đầu mỗi chuyện xảy ra.
      - Các chuyện: đói / buồn ngủ / lấm lem / mệt / ốm / ốm lại / ốm nặng / còn 1 ngày để cứu bé / trứng nở.
      - Giờ yên tĩnh 22:00–08:00, gộp trong 60 phút, không báo 15 phút đầu, tối đa 8.
    - `NotificationService`:
      - Hỏi 1 lần sau 90 giây chơi, ẩn app = hẹn lịch, mở app = xóa, bật / tắt (lưu `settings.NotificationsOn`).
      - Bảng DEV: xem trước lịch, gửi thử.
    - `INotificationScheduler` (cổng hệ điều hành) + `NoNotificationScheduler`.
  - Unity:
    - Package **com.unity.mobile.notifications 2.5.0**. Chọn 2.5.0 vì có `AndroidSmallIcon` trong API chung. Mã nguồn tải từ packages.unity.com, đã soát API.
    - `MobileNotificationScheduler` (API chung `Unity.Notifications.NotificationCenter`):
      - Kênh "Nhắc chăm thú", hẹn theo khoảng chờ (không lệch múi giờ / giờ máy), xin quyền.
      - Chỉ chạy trên điện thoại (asmdef `versionDefines` → `PAWAI_NOTIFICATIONS`). Thiếu package thì game vẫn chạy, chỉ không có thông báo.
    - `GameBootstrap`: ẩn / tắt app → `OnBackground`, quay lại → `OnForeground`, hỏi bật khi chơi đủ lâu.
    - `SceneFlow`: thẻ "Bật thông báo?", mục bật / tắt ở hòm thư, máy chặn thì mở Cài đặt của máy.
    - Bảng DEV: mục Thông báo.
    - Editor `NotificationSetup` (Setup Project + mỗi lần build):
      - Icon nhỏ Android `pawai_small`: dấu chân trắng 96×96, tạo bằng `Tools/Icons/make_notify_icon.py`.
      - Khởi động lại máy vẫn giữ lịch. iOS không tự xin quyền lúc mở app.
  - Test: 205/205 logic (thêm 8 test thông báo) · 8/8 máy chủ.
  - Kiểm tra:
    - Compile check 3 chế độ: Editor, Release, điện thoại (`UNITY_ANDROID` + package; đã kiểm là nhánh điện thoại có được biên dịch).
    - NetStandardCheck pass.
    - Soát API: 511 thành viên khớp Unity 6000.3.29f1 + 33/33 thành viên khớp mã nguồn package 2.5.0.
  - Chưa chạy được ở container: thông báo thật trên Android / iOS (cần build + điện thoại).

- **Phase 5.3d · Bản phát hành Google Play** (trong lúc chờ bạn build):
  - `PawAIBuild`:
    - Menu **Build Android ▸ Release (AAB, Google Play)**: kiểm khóa ký riêng (file, alias, 2 mật khẩu nhập ở Publishing Settings). Thiếu thì báo + mở Project Settings ▸ Player.
    - Số build = số phút từ 01/01/2026 (luôn tăng: Google Play / TestFlight bắt buộc).
    - Phiên bản `0.6.0`.
  - `.gitignore` chặn `*.keystore` / `*.jks`.
  - `Docs/BUILD.md` mục 15: tạo khóa tải lên bằng Keystore Manager, build AAB, bản thử nội bộ trên Play Console, các lỗi hay gặp.
  - API khóa ký (`PlayerSettings.Android.useCustomKeystore / keystoreName / keystorePass / keyaliasName / keyaliasPass`, `SettingsService.OpenProjectSettings`) đã soát: 517 thành viên khớp Unity 6000.3.29f1.
    - Không tự bật debug symbols: `EditorUserBuildSettings.androidCreateSymbols` đã cũ ở Unity 6.3. Cần thì bật tay ở Build Profiles.
  - Tên gói / Bundle ID đổi thành **`com.tiedee.pawfit`** (bạn chốt, trước lần cài đầu tiên).

- **Yêu cầu kỹ thuật model Gen 2 + vườn** (`Docs/MODEL_SPEC.md`, chuẩn bị Phase 6; bạn sẽ làm model bằng tool khác):
  - Quy ước FBX (mét, Y lên, mặt +Z, pivot giữa 4 chân, cách xuất từ Blender).
  - Kích thước đo từ Gen 1: Baby ~0,95 m, Adult 1,0–1,3 m theo dạng.
  - 2 cách dựng: mỗi giai đoạn 1 model chung bộ xương (khuyên dùng), hoặc 1 thân + blendshape như Gen 1.
  - Thú:
    - Bộ xương đúng tên + clip hoạt cảnh nên có.
    - Bộ phận theo DNA: tai / sừng / đuôi / mắt.
    - Tô màu theo DNA bằng albedo xám + mask RGBA (bụng / chân sẫm / sọc / đốm, giống 4 kênh màu đỉnh của Gen 1).
    - Biểu cảm, điểm gắn `Anchor_*`, ngân sách điện thoại (LOD0 ≤ 15k, LOD1 ≤ 6k tam giác), phụ kiện.
  - Vườn: đúng tọa độ và tên từng khu theo `GardenLayout`, chỗ đặt đồ trang trí, ngân sách ≤ 120k tam giác / 80 draw call, màn đấu.
  - Đợt giao đầu nên là 1 model Adult để ghép thử trước.

- **Phase 7.1 · Cảm giác đánh** (bạn góp ý: "vuốt đúng nhưng thú cứ đứng yên, không ra chiêu ngay, gameplay hơi chậm"; chi tiết + lý do ở GDD G9d):
  - **Sửa lỗi màn đấu:** sự kiện của chính nét vừa vuốt bị xóa trước khi vẽ, nên thú của bạn không lấy đà, không hiện khiên khi đỡ, không báo vuốt sai. Đây là lý do chính khiến thú "đứng yên".
  - **Luật trận** (`BattleSimulation`, máy chủ dùng chung):
    - bộ đệm vuốt 0,35 s;
    - hồi chiêu 0,8 → 0,6 s; vung đòn 0,25–0,9 → 0,15–0,7 s; vuốt sai hở 1 → 0,5 s; SPD chậm chờ 0,5 → 0,3 s;
    - combo +10% / bậc (tối đa +40%);
    - thanh Nộ: đầy mới ra Tuyệt chiêu (Z), Tuyệt chiêu không bị cắt ngang;
    - máu trong trận ×2,5 để trận ngang sức ~25 giây thay vì ~10 giây.
  - **Bot:** đầy Nộ thì xả Tuyệt chiêu (Dễ 0% / Thường 40% / Khó 80%), nhịp đánh nhanh hơn chút. Huấn luyện: Z không cần Nộ.
  - **Nhận dạng vuốt** (`SwipeRecognizer`):
    - nét cong theo ngón cái, móc lúc nhấc tay, V đáy tròn / lệch, Z bo góc đều nhận;
    - nét quá ngắn / quá chậm chỉ nhắc, không bị phạt. Chỉ nét nguệch ngoạc mới là vuốt sai.
  - **Hình:**
    - ra đòn thấy ngay (Nhanh phóng, Mạnh bật nhảy, Riêng xoay, Tuyệt chiêu bay lên bổ xuống), tới sát đối thủ đúng lúc đòn trúng;
    - vệt chém, chữ combo, vạch Nộ 2 bên + vầng cam dưới chân khi đầy, vạch hồi chiêu;
    - vết vuốt đổi màu (vàng nhận / đỏ sai / xám không tính);
    - PvP: thú nhún ngay lúc vuốt trong khi chờ máy chủ.
  - `NetProto.Version` = 2 (máy chủ từ chối bản game cũ, báo cập nhật).
  - Công cụ đo nhịp trận: `Tools/BattleBalance` (bot đấu bot 400 trận / cặp).
  - Test: 218 test logic (thêm 15: bộ đệm, combo, Nộ, giáp Tuyệt chiêu, 6 kiểu vuốt "thật tay") + 8 test máy chủ, đều qua. Compile check 3 chế độ qua, soát API 519 thành viên khớp Unity.

- **Phase 7.2 · Thám hiểm** (GDD G15):
  - Logic `Battle/Adventure.cs` (`AdventureService`, C# thuần):
    - 5 vùng × 5 màn, trùm cuối vùng; sinh vật theo giai đoạn tiến hóa của vùng (Baby → Ultimate);
    - bot có tay nghề + lối đánh riêng; 1–3 sao theo %máu còn lại; Coin lần đầu / sao mới / thắng lại;
    - mở khóa tuần tự; cần đủ năng lượng; sự kiện `AdventureWon` (cho nhiệm vụ ngày).
  - `BattleMode.Adventure`, `BattleResult.HpLeft`. Lưu ở `GameSave.Adventure` (bản lưu 6, file cũ vẫn đọc được).
  - Vườn: khu `Adventure` (góc sau bên trái), biển gỗ "THÁM HIỂM" + ba lô + cuộn bản đồ, lối đá ra khe hở hàng rào có 2 cột đèn, đường đất đi xa ngoài vườn. Mẹo hướng dẫn mới.
  - Bản đồ trong vườn (thẻ): tổng sao, "Đánh tiếp", vùng → màn (sao, độ khó so với bé), thưởng, lối đánh.
  - Trận: 5 sân đấu theo vùng (đồi cỏ, rừng nấm, hồ sương, núi lửa, hang pha lê), sinh vật dựng từ DNA theo vùng, trùm to ×1,25. Thẻ kết quả: sao + Coin + mở màn / vùng, nút **Đánh lại**.
  - Bảng DEV: xem tổng sao, mở bản đồ, mở hết (1 sao), xóa tiến độ.
  - Cân bằng: đo bằng bot đánh lần lượt 25 màn ở từng giai đoạn tiến hóa; đã nới 2 lần cho trùm vùng 4–5 bớt dốc.
  - Test: 227 test logic (thêm 9) + 8 test máy chủ, đều qua. Compile check 3 chế độ qua, soát API 519 thành viên khớp Unity.

- **Phase 7.3 · Việc mỗi ngày** (GDD G16):
  - Logic `Garden/DailyService.cs` (C# thuần): quà mở game theo chuỗi 7 ngày, 3 nhiệm vụ / ngày (1 chăm + 1 đấu + đào kho báu hoặc 1 việc chăm), thưởng thêm khi xong cả 3, 2 điểm đào / ngày. Đếm qua sự kiện; phần thưởng có seed theo ngày + người chơi.
  - Sự kiện mới ở Core: `BattleEnded` (BattleSession phát khi hết trận, View gắn `EventBus`), `AdventureWon` chuyển về Core + thêm `NewStars`. Dữ liệu `DailyData` trong `GameSave` (bản lưu 7).
  - Vườn: ụ đất kho báu (dấu X đỏ + đốm sáng xoay), chạm = bé chạy tới đào; cờ hòm thư dựng / hạ theo quà chờ nhận + dấu "!". 2 mẹo mới.
  - Hòm thư: dòng nhận quà ngày N/7, dòng "Nhiệm vụ hôm nay" mở thẻ nhiệm vụ (nhận Coin từng nhiệm vụ + thưởng xong cả 3). Báo "Xong nhiệm vụ" ở vườn / lúc rời trận.
  - Bảng DEV: xem ngày / chuỗi / nhiệm vụ / kho báu; nút **Sang ngày mới**, **Xong hết nhiệm vụ**.
  - Test: 235 test logic (thêm 8) + 8 test máy chủ, đều qua. Compile check 3 chế độ qua, soát API 520 thành viên khớp Unity (thêm `Collider.enabled`).

- **Phase 8.1 · Âm thanh** (bạn góp ý: "chưa nghe âm thanh, lâu lâu mới nghe 1 lần; cần nhạc nền, di chuyển, gió, lá cỏ, tắm, ăn, ngủ"; GDD G17):
  - `Core/Audio/SoundSynth.cs` (C# thuần): tạo bằng code mọi tiếng (bước chân, nước, nhai, ngáp, gừ gừ, chim, tiếng trận...), 5 vòng lặp (gió, hồ, tắm, ngủ, gừ gừ) và 2 bài nhạc (vườn 90 nhịp, trận 128 nhịp). Vòng lặp + nhạc nối liền mạch.
  - `Core/Unity/Sfx.cs` thay `SynthAudio`: tạo sẵn ở luồng nền lúc mở game, 12 nguồn phát 1 lần + 2 nguồn nhạc hòa chéo + vòng lặp có fade; gió + chim ngẫu nhiên khi ở vườn.
  - Gắn tiếng: vườn (nhạc, gió, chim, nước hồ to dần khi tới gần), bé (bước chân theo tốc độ, tắm, ăn, ngủ, ngáp, kêu, vuốt ve), trận (nhạc, gong, vung đòn, trúng, đỡ, combo, Nộ, hạ gục, thắng / thua), giao diện (mở thẻ, bấm nút, Coin).
  - Hòm thư có thêm bật / tắt **Nhạc nền** (`SettingsService.MusicOn`).
  - Kiểm chứng không cần nghe: xuất WAV + ảnh phổ từng tiếng; tạo tiếng vườn ~85 ms, trận ~38 ms trên máy bàn.
  - Test: 239 test logic (thêm 4) + 8 test máy chủ, đều qua. Compile check 3 chế độ qua, soát API 527 thành viên khớp Unity.

- **Phase 8.2 · Vuốt ve rõ ràng** (bạn góp ý: "vuốt giống di chuyển hơn, bấm vào pet không giống đang chăm sóc"; GDD G18):
  - `Garden/StrokeTracker.cs` (C# thuần): phân biệt xoa trên người bé (vuốt ve) với kéo bé đi (dắt) theo bán kính bé trên màn hình.
  - `CareActionService.Stroke`: mỗi lượt xoa +1,5 vui (cách nhau ≥ 0,6 giây) + điểm Chăm sóc. `PetBrain` có trạng thái `Petted` (đứng yên tận hưởng).
  - Hình: `IPetAvatar.SetPetted` — lim dim, nghiêng đầu dụi tay, vẫy đuôi nhanh, tai thả lỏng; tim bay đều + gừ gừ. Chạm 1 lần: nhảy mừng + mắt híp + tim; 3 lần = cù.
  - Test: 245 test logic (thêm 6) + 8 test máy chủ, đều qua. Soát API 529 thành viên khớp Unity.

- **Phase 8.3 · Trò chơi trong vườn** (bạn góp ý: "làm vài trò chơi với pet, ví dụ ném banh"; GDD G19):
  - Logic `Garden/PlayService.cs` (C# thuần): mỗi lượt chơi cộng vui + điểm Tốc độ, trừ chút sức; có thời gian chờ theo trò; bé ngủ / ốm / mệt không chơi; bé chán thì tự chơi bóng. Sự kiện `PlayDone` (nhiệm vụ ngày "Chơi với bé").
  - Quầy hàng ▸ **Đồ chơi cho bé...**: bóng 60, cần lông vũ 90, máy bong bóng 140 Coin (`CosmeticsData.Toys`).
  - `Garden/View/ToyViews.cs`: bóng có vật lý thật (vuốt để ném, nảy, lăn, bé nhặt mang về), cần lông vũ (kéo đi, bé vồ), máy bong bóng (chạm thổi, bé nhảy đớp). Vừa mua: camera lia tới + chỉ cách chơi.
  - Đã xử lý trước các lỗi sẽ gặp khi chạy thật: thân bé không va vật lý với bóng (nếu không bé chạy tới là đẩy bóng văng), bong bóng là trigger (bóng bay xuyên), chậu lông vũ + máy bong bóng khoét NavMesh (bé đi vòng).
  - Stub mới (đều soát với mã nguồn Unity): `Rigidbody`, `PhysicsMaterial`, `Collision`, `Physics.IgnoreCollision`, `NavMeshObstacle`, `Transform.Rotate(Vector3, Space)`...
  - Test: 252 test logic (thêm 7) + 8 test máy chủ, đều qua. Compile check 3 chế độ qua.

- **Phase 8.4 · Đồ mua có tác dụng + bé dùng được** (bạn góp ý: "mua trang trí không có ý nghĩa, ít ra thú phải tương tác được"; GDD G20):
  - Logic `Pet/Needs/CarePerks.cs` (C# thuần): đồ trang trí trong vườn + phụ kiện đang đeo làm nhu cầu hao chậm hơn / ngủ hồi nhanh hơn. Dùng chung cho `PetService` (trong game + tính bù lúc vắng) và `NotificationPlanner` (giờ báo khớp).
  - Cối xay gió: mỗi ngày 1 túi bánh (`DailyService.TakeWindmillTreat`, lưu `DailyData.WindmillDay`).
  - Ghế gỗ: `PetBrain` có trạng thái `Resting` — bé hơi mệt tự ra ghế ngồi; chạm ghế / thả bé lên ghế cũng được (`CareActionService.RestOnBench`, 10 phút cộng 1 lần).
  - `Garden/View/DecorLife.cs`: bé nhảy lên mặt ghế ngồi (`IPetAvatar.SetPerch`, vẫn vuốt ve được), đèn lồng sáng về đêm + lấp lánh khi chạm, túi bánh ở chân cối xay gió, 3 con bướm ở vòm hoa rủ bé đuổi (`PlayKind.Butterfly`). Vùng chạm đồ trang trí là trigger ngoài nhóm vật cản (không đổi NavMesh).
  - Quầy hàng ghi tác dụng từng món; vừa mua có dòng chỉ cách dùng. Bảng DEV có dòng tác dụng đang có.
  - Sửa công cụ soát API: trước đây báo nhầm giá trị enum cuối cùng (không có dấu phẩy) là "không thấy".
  - Test: 262 test logic (thêm 10) + 8 test máy chủ, đều qua. Compile check 3 chế độ qua, soát API 580 thành viên khớp Unity.

- **Sửa lỗi Unity vào Safe Mode** (bạn gặp khi mở project): test `DailyTests` dùng `Is.AnyOf`, bản NUnit 3.5 của Unity Test Framework 1.5 không có. Đổi sang `CollectionAssert.Contains`. Từ giờ `Tools/NetStandardCheck` biên dịch luôn test với đúng NUnit 3.5.0 nên lỗi kiểu này bị bắt trước. Unity chỉ báo 2 lỗi đó, nghĩa là toàn bộ code game Phase 7–8 đã biên dịch được trong Unity thật.

- **Phase 9.1 · Bước chân nhẹ + camera vườn** (bạn góp ý: "âm thanh di chuyển hơi ồn", "cho điều chỉnh camera, zoom, xoay đổi góc"; GDD G17, G22):
  - Bước chân: tiếng "bộp" mềm (dải trầm, không có tiếng "tách"), nhỏ hơn hẳn (0,05–0,11), thưa hơn, mỗi bước hơi khác nhau; đi lững thững / ngồi ghế thì không nghe.
  - `Garden/CameraOrbit.cs` (C# thuần): xoay / nghiêng / khoảng cách có giới hạn; nhận 2 ngón (chụm / mở, xoay, kéo dọc) có ngưỡng chống rung tay; lăn chuột + chuột phải trên máy tính.
  - `GardenCamera` dùng góc này (đổi mượt); router nhận 2 ngón mà không làm hỏng chạm / kéo 1 ngón; góc lưu ở cài đặt của máy; hòm thư có nút về góc mặc định; mẹo hướng dẫn mới. Nền cỏ ngoài vườn nới 240 m.
  - Test: 268 test logic (thêm 6) + 8 test máy chủ, đều qua. Soát API 582 thành viên khớp Unity.

- **Phase 9.2–9.3 · Thám hiểm thành Săn quái rừng** (bạn góp ý: "thám hiểm nên đánh kiểu khác, khác PvP, không đánh với pet, có thể là quái rừng"; "đánh xong mở nút đánh tiếp"; GDD G21):
  - Logic C# thuần ở `Battle/`:
    - `Hunt.cs`: 5 loại quái + 5 trùm (`MonsterBook`), số liệu `HuntConfig`, kịch bản màn `HuntPlan` (3 đợt / màn, màn trùm có đợt trùm).
    - `HuntSimulation.cs`: bước cố định + seed — chạm đánh, combo, Nộ, đập đất, đỡ / phản đòn, lướt né, tuyệt chiêu; quái lấy đà báo trước, đạn, lao húc, đập đất; trùm gọi quái + nổi giận.
    - `HuntSession.cs`: điểm tập, tốn sức, sao + Coin, `BattleEnded` cho nhiệm vụ ngày. `HuntBot` để test + đo cân bằng. `HuntGestures.cs`: chạm + vuốt 4 hướng nhận ngay khi đủ dài.
  - `AdventureService`: thêm `PlanFor` / `StartHunt` / `NextAfter`; bỏ phần đấu 1-1 với sinh vật hoang. Sao, mở khóa, Coin, file lưu giữ nguyên: tiến độ cũ vẫn còn.
  - Cân bằng đo bằng bot (`Tools/HuntBalance`). Đã sửa 2 lỗi bot tìm ra trước khi giao:
    - quái đứng ngoài tầm với của bé làm trận kẹt tới hết giờ;
    - heo húc xong đứng chồng lên bé.
  - Màn Săn quái trong Unity (`Battle/View/`):
    - `HuntScene`: sân theo vùng dùng chung `ArenaBuilder` (dải đường dài), camera ngang đi theo bé, chậm lại khi phản đòn;
    - `MonsterView`: quái dựng bằng khối + hoạt cảnh code, dấu ! / vòng đỏ / vạch đỏ báo đòn;
    - `HunterView`: khiên khi đỡ, hào quang khi đầy Nộ;
    - `HuntHud`: thẻ kết quả có **Đánh tiếp / Đánh lại / Về vườn**.
  - `SceneFlow`: thẻ màn ghi quái sẽ gặp + cách đánh; `InFight` tính cả màn Săn quái.
  - Test: 284 test logic (thêm 16) + 8 test máy chủ, đều qua. Compile check 3 chế độ qua, soát API 583 thành viên khớp Unity.

- **Phase 10.1 · Ngày / đêm theo giờ máy** (GDD G23):
  - `Garden/DayCycle.cs` (C# thuần): bảng mốc ánh sáng theo giờ (bình minh, trưa = ánh sáng cũ, chiều tà, chạng vạng, đêm trăng), trộn mượt qua nửa đêm, buổi trong ngày, giờ đi ngủ 21:30–6:00, ép giờ (DEV), tắt được (hòm thư).
  - `PetBrain.Bedtime`: đêm bé tự về ổ khi năng lượng < 55, ngủ một mạch tới sáng; bị đánh thức thì thức thêm 3 phút.
  - `Garden/View/DayNightView.cs`: nắng / ánh sáng môi trường / sương / nền đổi mượt; đêm có 16 đom đóm (có con bay tới chỗ bé), sao + trăng trên mặt hồ, đèn nấm cạnh ổ + đèn lồng chòi ăn tự sáng; màn đấu luôn sáng như trưa. Đèn lồng trang trí + bướm theo ngày / đêm của vườn.
  - Âm thanh: tiếng dế (lặp liền mạch 6 giây), cú mèo, gió nhỏ lại, chim thưa dần.
  - Vật liệu tự sáng `MaterialFactory.Glow` dùng `Resources/PawAI/GlowBase` (URP Unlit). Menu Setup + menu Build tự tạo file này.
  - Mẹo "Trời tối rồi!", hòm thư bật / tắt ngày đêm, bảng DEV ép giờ.
- **Phase 10.2 · Vườn rau** (GDD G24):
  - `Core/Farm/FarmData.cs` + `Garden/FarmService.cs` (C# thuần): 3 luống, cây lớn theo giờ thật (tắt app vẫn lớn), đất ẩm lớn nhanh gấp đôi 2 giờ, hái vào giỏ (tối đa 20 / loại), gói hạt mua bằng Coin, gói hạt tặng lần đầu. File game lên phiên bản 8.
  - Quả: dâu tây (vui), cà rốt (năng lượng), việt quất (tập Tốc độ), bí ngô (no lâu + tập Sức mạnh). Ăn quả = 1 lần cho ăn (`CareActionService.FeedFruit`).
  - `Garden/View/FarmView.cs`: luống có viền gỗ trước chòi ăn (ụ hạt → mầm → cây → quả + ngôi sao), đất ướt sẫm màu, giỏ quả cạnh khay táo, bé chạy ra chăm cây / ăn quả. Luống + giỏ là vật cản NavMesh.
  - Quầy hàng ▸ Hạt giống, mẹo vườn rau, thông báo "quả chín rồi", bảng DEV (xem luống, Chín hết, +5 hạt). Dời 2 điểm đào kho báu cho khỏi đè lên vườn rau.
- **Phase 10.3 · Săn quái rơi hạt + sổ tay quái rừng** (GDD G25):
  - `Battle/HuntLoot.cs`: quái thường 30% rơi 1 hạt của vùng (tối đa 4), trùm luôn rơi 2 hạt quý. Hạt vào vườn rau qua `ISeedBag` (Core), thua vẫn giữ.
  - `AdventureService`: sổ tay (số con hạ từng loài, lưu file), thưởng Coin theo mốc, mỗi mốc 1 lần. Bản đồ có thẻ Sổ tay; thẻ màn ghi hạt hay rơi; thẻ kết quả ghi hạt đã nhặt + thưởng sổ tay. Trận săn có túi hạt bật lên rồi bay vào bé.
  - Nhiệm vụ ngày mới: "Hạ 8 quái rừng" (`MonstersHunted`), "Thu hoạch 1 luống" (`CropHarvested`).
  - Test: 315 test logic (thêm 31 trong Phase 10) + 8 test máy chủ, đều qua. Compile check 3 chế độ + NetStandard (NUnit 3.5) qua, soát API 585 thành viên khớp Unity.

- **Sửa lỗi "cho bé ngủ, tắt game, mở lại thấy bé không ngủ"** (bạn báo; GDD G23):
  - Giả lập lại bằng chính code logic: file lưu vẫn giữ bé đang ngủ, mở lại sau 30 phút – 5 giờ bé vẫn ngủ. Nguyên nhân nằm ở lúc mở game:
    - camera canh giữa bé nên chạm tắt dòng chữ / chạm đất là trúng bé, hoặc bé nhận lệnh "chạy tới đây" → bé dậy ngay mà còn buồn ngủ;
    - bé đã ngủ đủ giấc thì dậy ngay khung hình đầu, nên trông như chưa từng ngủ.
  - Sửa: chạm đất / khay đồ ăn / ghế / cối xay gió lúc bé ngủ không gọi bé dậy (`PetBrain.CommandMoveTo` / `CommandUseZone` trả false, hiện dòng nhắc). Chạm vào bé 1 lần chỉ cựa mình, chạm thêm trong 3 giây mới dậy (`PetTapResult`). Kéo bé thì dậy luôn.
  - Bé đã ngủ đủ giấc lúc mở game: ngủ thêm 5 giây rồi vươn vai + ngáp + báo "ngủ đủ giấc, dậy rồi" (`WakeGraceSeconds`, `WakeReason`).
  - `PetService.SetSleeping` lưu file ngay. Dòng chào khi quay lại ghi bé "vẫn đang ngủ say trong ổ".
  - Test: 318 test logic (thêm 3, có test đúng tình huống: cho ngủ → tắt game → mở lại sau 30 phút / 8 giờ) + 8 test máy chủ, đều qua.

- **Phase 11.1 · Chiêu theo hệ, mở dần theo tiến hóa** (bạn góp ý; GDD G26):
  - `Battle/ElementSkills.cs`: `BattleKit` (hệ + giai đoạn) quyết định chiêu nào mở. Mỗi hệ có V cấp 1 / 2, thế thủ hệ, Z cấp 1 / 2, kèm mô tả tác dụng + câu báo khi mở chiêu (`UnlockText`).
  - `BattleSimulation` thêm các tác dụng: đốt theo thời gian (cháy hết máu thì bên đốt thắng), làm chậm, choáng, hồi máu, hút máu, giáp, không bị cắt ngang, hất văng, hút Nộ, chiêu nhiều đòn, không phản đòn được, dội sát thương, né hẳn khi phản đòn. Vuốt chiêu chưa mở: báo `Locked`, không phạt. Bộ chiêu mặc định (`Classic`) đánh y như trước.
  - Máy chủ + người chơi ảo + bot dựng bộ chiêu từ giai đoạn + hệ (giao thức v3). Đã sửa 1 chỗ có thể lệch giữa 2 máy: lửa đốt tính cùng thứ tự với đòn trúng.
  - Cân bằng bằng `Tools/BattleBalance <số trận> elements`.
- **Phase 11.2 · Hiệu ứng chiêu PvP đẹp** (bạn góp ý; GDD G26b):
  - Hạt sáng:
    - `Core/Unity/GlowFx.cs` + `Resources/Shaders/GlowAdd.shader`: hạt sáng gom 1 mesh, 1 lần vẽ, texture chấm / vòng / vệt / sao tạo bằng code, có độ đục (premultiplied);
    - đã xem thử bằng ảnh dựng giả lập: lần đầu cộng màu thuần bị cháy trắng trên nền trời → đổi sang có độ đục + hạ độ sáng.
  - `Battle/View/SkillFx.cs`:
    - 24 kiểu hiệu ứng chiêu (5 hệ × cấp + đòn thường);
    - khiên theo hệ, giáp thép trên thân (`ArmorPlates`), trạng thái trên người, búa thép / cọc thép / hố đen dựng bằng khối;
    - âm thanh theo hệ.
  - `FighterRig`: thêm dáng ra đòn từ xa / bay lên tụ lực / lướt bóng, giữ dáng khi phun nhiều luồng. Bỏ khiên + vầng Nộ bằng khối cầu cũ.
  - `BattleHud`: 5 ô chiêu (chiêu chưa mở thì mờ + "mở khi lên …"), tối màn khi tung Tuyệt chiêu. `BattleScene`: ống kính khép lại khi tụ Tuyệt chiêu.
  - Vườn: lên giai đoạn thì báo chiêu vừa mở. Bảng DEV: dòng bộ chiêu hiện tại + nút **Đổi hệ chiêu** (thử nhanh hiệu ứng 5 hệ, chỉ trận chơi trên máy).
  - Âm thanh mới: `FireRoar`, `Boom`, `Zap`, `Anvil`, `DarkWhoosh`.
  - Test: 334 test logic (thêm 16 trong Phase 11.1–11.2) + 8 test máy chủ, đều qua. Compile check 3 chế độ + NetStandard qua, soát API 614 thành viên khớp Unity.

- **Phase 11.3–11.4 · Săn quái làm lại** (bạn góp ý "cách đấu quái không hay"; GDD G21b):
  - Logic (C# thuần):
    - `HuntSimulation` viết lại 2 chiều: bãi tròn, cần điều khiển, tự cắn / tự lao tới / tự bắn đạn hệ khi đứng yên;
    - quái lấy đà thì chốt vùng đỏ (vòng / vệt): cắn, đập đất, bắn dọc vệt, lao húc theo vệt; né sát vùng đỏ được tính;
    - đốt / chậm / choáng / đẩy lùi / hố đen hút trên quái;
    - lệnh bấm nút giữa 2 bước được giữ lại để màn hình không lỡ sự kiện.
  - `HuntSkills`: bộ chiêu săn theo hệ + giai đoạn. `HuntBot` mới (chạy ra khỏi vùng đỏ, né đạn, giữ khoảng cách, dùng chiêu) để test + đo cân bằng. `HuntStick`: cần điều khiển nổi. Bỏ `HuntGestures` (vuốt kiểu cũ).
  - Cân bằng lại bằng bot: đòn tự động mạnh + nhanh hơn, máu trùm còn khoảng 2/3, trùm đầu tiên dễ hơn.
  - Unity:
    - `HuntScene` màn dọc, camera chéo từ trên đi theo bé;
    - `ArenaBuilder.BuildClearing`: bãi rừng tròn 5 vùng;
    - `HuntFx`: vùng đỏ trên đất, vùng báo chiêu theo hệ, thiên thạch rơi, cột sáng, búa thép, hố đen, cọc thép, đạn phát sáng, thế thủ quanh bé, trạng thái trên quái;
    - `HuntHud`: cần điều khiển hiện chỗ chạm, 3 nút chiêu có hồi chiêu + khóa + vạch Nộ;
    - `MonsterView` / `HunterView` đi lại 2 chiều.
  - Đã xem thử bằng ảnh dựng từ 1 khoảnh khắc mô phỏng thật: vệt đỏ của nấm bắn từ ngoài khung vẫn thấy rõ.
  - Test: 348 test logic (viết lại test săn quái: 30 test mới) + 8 test máy chủ, đều qua. Compile check 3 chế độ + NetStandard qua, soát API 614 thành viên khớp Unity.

- **Phase 12 · Chăm bé không cần đánh nhau** (bạn góp ý "tăng trải nghiệm nuôi thú, dành cho người chơi thích chăm sóc thú chứ không thích đánh nhau"; GDD G27–G31):
  - Logic (C# thuần, có test):
    - `Pet/Bond/Bond.cs`: dữ liệu tình thân trong `PetData.Bond` (file lưu bản 9), luật cấp, món khoái theo tính cách, danh sách trò (`TrickBook`), nơi đi dạo (`WalkPlaces`), sổ kỷ niệm (`MemoryLog`). Bé nuôi từ trước được tặng sẵn tình thân theo số ngày đã nuôi.
    - `Garden/BondService.cs`: cộng điểm theo việc chăm (trần ngày + trần từng việc), bỏ bê mất điểm nhưng không tụt cấp, lên cấp được Coin, bé ra chào, quà mỗi ngày, phát hiện món khoái. `CarePerks` thêm "bé an tâm" (Gắn bó 5%, Tri kỷ 10%).
    - `Garden/TrickService.cs`: dạy trò bằng chuỗi vuốt (`TrickLesson`, `TrickGestures`), tỉ lệ làm được theo vui / no, 12 lượt mỗi ngày, bảo bé làm trò, bé tự làm trò. `EvolutionRules.CanUltimate`: thuộc 4 trò = thay 4 chiêu.
    - `Garden/MemoryService.cs`: tự ghi kỷ niệm + sinh nhật có quà; bia mộ giữ sổ kỷ niệm.
    - `Battle/Walk.cs`: `WalkSimulation` (bãi cỏ, nhặt đồ, đánh hơi, bướm, bạn nhỏ), `WalkBot`, `WalkService` + `WalkSession` (cộng thưởng khi về nhà, sổ hoa ép trong `Core/Walk/WalkData.cs`).
    - `DailyService`: nhiệm vụ "làm trò", "đi dạo" + đổi 1 nhiệm vụ mỗi ngày. `FarmService` báo `FruitEaten`.
  - Unity:
    - Vườn: sổ tay trên gốc cây cạnh ổ ngủ (`BondViews.cs`), sổ tay cuộn được 5 thẻ (`GardenUiBook.cs`), hộp quà mỗi ngày, bé chạy ra chào, bé tự làm trò, bé mừng rỡ khi lên cấp / món khoái / sinh nhật. Chạm đồ vật mới qua `TapHandle`.
    - Dạy trò: lớp phủ mũi tên + vuốt ở đâu cũng được. 6 hoạt cảnh trò (`TrickMotion`) cho cả Gen 1 và thú tạm.
    - Màn đi dạo `WalkScene` + `WalkHud` + `WalkViews` (cảnh 5 nơi, hoa 10 loài, bạn nhỏ 5 loài), dùng lại camera / cần điều khiển / bé của màn săn quái.
    - Biển gỗ hỏi "Đi dạo cùng bé" hay "Săn quái". Hòm thư ▸ Nhiệm vụ có nút đổi nhiệm vụ đấu. Mẹo mới cho sổ tay + đi dạo. Bảng DEV có mục Tình thân.
  - Cân bằng đi dạo (bot, 40 lượt): trung bình 22 món, 17 Coin, 4 hạt, 3/4 số lượt gặp bạn nhỏ.
  - Test: 411 test logic (thêm 63: tình thân, trò, kỷ niệm, đi dạo, nhiệm vụ) + 8 test máy chủ, đều qua. Compile check 3 chế độ + NetStandard qua, soát API 618 thành viên khớp Unity (thêm `Mathf.Ceil`, `Mathf.Abs(int)`, `Mathf.Max(int, int)`, `Random.insideUnitCircle`; `ScrollRect` / `RectMask2D` là gói uGUI).

- **Phase 13 · Đời sống của bé** (bạn góp ý "làm thêm để nâng cao trải nghiệm nuôi pet"; GDD G32–G35):
  - Logic (C# thuần, có test):
    - `Garden/WishService.cs`: bé nghĩ ra mong muốn (9 loại, chỉ điều làm được ngay, hợp tính cách), hiểu ý bé = vui + 5 Coin + tình thân, quá hạn bé buồn xíu, mốc sổ kỷ niệm. Nhiệm vụ ngày "Hiểu ý bé 2 lần".
    - `Garden/ChatterService.cs`: chọn câu nói theo nhu cầu / mong muốn / trời / giờ / tính cách / tình thân, không lặp, bé ngủ thì im.
    - `Garden/DiaryService.cs`: bé đếm việc trong ngày (`DiaryDay` trong `BondData`, file lưu bản 10), sang ngày viết 1 trang giọng của bé, trang "bé chờ bạn" khi vắng, giữ 30 trang.
    - `Garden/WeatherService.cs`: trời cố định theo (ngày, người chơi), giờ mưa, cầu vồng, mưa tưới vườn rau (`FarmService.WaterAllUntil`, cả lúc vắng), bé thích / ghét mưa, `Shade` đổi ánh sáng theo mây / mưa, `Wetness` cho vũng nước.
    - `Garden/KitchenService.cs` + `DishBook`: 2 quả → 1 món (10 món), hộp món, sổ công thức, món khoái theo tính cách (`BondRules.FavoriteDish`).
    - `TipService`: mẹo bong bóng mong muốn + mẹo nấu món (theo tình huống).
  - Unity:
    - `GardenLife`: nối mong muốn / bé nói / thời tiết vào vườn, bé phản ứng (mừng khi hiểu ý — chờ bé ăn / tắm xong, thích / ghét mưa, rũ lông khi tạnh, ngước nhìn cầu vồng), lội vũng nước. `PetController.Tapped` để bé nói khi được chạm.
    - `PetTalkView`: bong bóng nói (viên thuốc trắng, chữ tiếng Việt, tự xuống dòng, to theo khoảng cách camera) + bong bóng mong muốn (đám mây, 9 kiểu hình dựng bằng khối, nhấp nháy khi sắp hết giờ, vỡ / xẹp).
    - `WeatherView`: vệt mưa + nước bắn (GlowFx, 1 lần vẽ), 6 vũng nước loang / khô dần, cầu vồng 7 dải trước camera. `DayNightView.Weather` phủ mây / mưa lên ánh sáng theo giờ. `LoopId.Rain`: tiếng mưa tạo bằng code.
    - Bếp ở giỏ quả (`FarmView`): Nấu món (quả 1 → quả 2, món mới giấu tên), Hộp món (♥ món khoái), bé chạy ra giỏ ăn, nồi gang + khói thơm.
    - Sổ tay: thẻ Nhật ký (6 thẻ); Sở thích thêm món khoái + sổ công thức; Tình thân thêm điều bé đang mong + thời tiết hôm nay. Trang nhật ký mới tự mở khi vào vườn (`GardenUi.ShowPage`).
    - Bảng DEV có mục Đời sống của bé (ép mong muốn, bé nói, viết nhật ký, ép trời, +món, +quả).
  - Test: 452 test logic (thêm 41: mong muốn, bếp, thời tiết + ánh sáng + độ ướt, nói chuyện, nhật ký, mẹo) + 8 test máy chủ, đều qua. Compile check 3 chế độ + NetStandard qua, soát API 619 thành viên khớp Unity (thêm `Mathf.Tan`; `Text.lineSpacing` / `resizeTextForBestFit` là gói uGUI).
- **Phase 14 · Bộ não riêng của bé** (bạn muốn "mỗi bé có LLM như bộ não thật, nhớ thói quen + tính cách, nhớ cách đánh để tự đánh"; sau đó chốt "gắn on-device model, nhỏ gọn, không cần Claude API" + chọn LLM nhỏ có sẵn; GDD G36–G38):
  - Logic (C# thuần, có test):
    - `Pet/Brain/Brain.cs`: `BrainData` lưu trong `PetData.Brain` (file lưu bản 11) — 7 tính nết, giờ ghé / giờ cho ăn / việc hay làm, điều bé nhớ, câu nghĩ sẵn, `CombatMemory` (6 tình huống × 6 việc, phản xạ, độ vuốt, đỡ sát), `BattlePlan`. `BrainRules`: bộ não mới theo gene, đổi tính nết có trần ngày, giờ quen, nhớ / quên, bé tự giới thiệu, chiến thuật luật tính.
    - `Garden/BrainService.cs`: học từ sự kiện chăm / chơi / đi dạo / trận..., đếm lần ghé + chào khi đúng giờ quen / vắng lâu, nhờ AI ngẫm lại (viết lại nhật ký qua `DiaryService.Rewrite`) + nghĩ câu nói (`ChatterService.BrainLine`), giới hạn lượt / ngày, lỗi thì chờ, `IPlanSource` (chiến thuật dùng ngay + bản AI giữa trận), `Interrupt` khi ẩn app.
    - `Battle/CombatLearning.cs`: `CombatRecorder` (học từ nét vuốt của bạn), `FightTally`, `AutoPilot` (tự đánh qua đúng cổng vuốt, đổi chiến thuật giữa trận). `BattleSession.AttachBrain` / `AutoOn` / `UsePlan`, thắng trận tự đánh Coin ×0,5.
    - `Pet/Brain/Mind.cs` + `LocalMind.cs`: `IMindLink`, `MindRules` (kiểm + làm sạch), `ILocalLlm` + `LocalLlmRegistry`, danh mục model, `MindPrompts` (lời nhắc tiếng Việt + ngữ pháp GBNF + bộ lọc câu), `LocalMindLink` (chuỗi việc nhỏ, nạp model khi cần, tối đa 2 lượt câu nói / lần, hủy được).
  - Unity:
    - `Mind/Llama/LlamaUnityLlm.cs` (asmdef `PawAI.Mind.Llama`, chỉ biên dịch khi cài plugin LLMUnity v3 → define `PAWAI_LLM`): 1 GameObject giữ `LLM` + `LLMAgent`, ngữ cảnh 2048, điện thoại 2 luồng CPU, tự đăng ký lúc mở game. `link.xml` giữ assembly này khi build IL2CPP.
    - `App/MindHost.cs`: `ModelDownloader` (UnityWebRequest → file `.part`, tải tiếp bằng Range, mạng đứng 60 giây thì dừng, kiểm "GGUF", iOS không sao lưu) + giữ model (kiểm RAM, nạp khi cần, 3 phút không dùng / ẩn app thì giải phóng).
    - Hòm thư ▸ **Bộ não AI của bé**: tải (hỏi lại khi dùng 4G / 5G), tải tiếp, dừng, bật / tắt, thử nạp lại, xóa, đổi model; báo khi tải xong. Cài đặt `MindOn` / `MindModel`.
    - Màn đấu hình nộm: nút **Bé tự đánh**, dòng "Bé tính: ...", bé hô câu (bong chữ trên đầu) khi bật / khi AI nghĩ xong chiến thuật, thẻ kết quả ghi Coin một nửa / số nước bé học. Mọi trận (trừ Huấn luyện) bé học cách bạn đánh.
    - Sổ tay thêm thẻ **Bộ não** (7 thẻ, chữ thẻ nhỏ lại cho vừa). Vườn: bé chào khi bạn tới đúng giờ quen / sau khi vắng lâu. Bảng DEV có mục Bộ não.
  - Test: 486 test logic (thêm 34: bộ não, học đánh + tự đánh, lời nhắc / bộ lọc / chuỗi việc của LLM trên máy, chiến thuật giữa trận, ẩn app) + 8 test máy chủ, đều qua. Compile check 5 chế độ (thêm Android + iOS có plugin LLM, stub LLMUnity ở `Tools/UnityCompileCheck/LlmUnityStubs.cs`) + NetStandard qua, soát API 633 thành viên khớp Unity.
  - **Chưa kiểm được trong sandbox** (không vào được Hugging Face, không có Unity / điện thoại): cỡ thật của file model, đường link Qwen 2.5 0.5B, giấy phép model, LLMUnity chạy thật trên điện thoại (tốc độ, nóng máy, RAM).
- **Phase 14.5 · Điều bé mong nhất hôm nay** (bạn đồng ý cho AI quyết định thêm việc chậm, chỉ chọn trong danh sách có sẵn; GDD G39):
  - Logic (C# thuần, có test): `Garden/DayIntents.cs` (chấm điểm + xếp hạng việc theo tính cách / tính nết / thói quen / trời / đồ khoái / hôm qua, câu mẫu), `DayIntent` trong `BrainData`, `BrainService` (mỗi sáng chọn bằng luật hoặc nhờ AI chọn, AI lỗi thì luật chọn, nhận biết bạn đã chiều bé qua mong muốn hoặc làm luôn → kỷ niệm + vui + tính nết, hàng câu nói `TakeLine`), `WishService.DayOptions` + `Leaning` (mong muốn đầu ngày = điều mong nhất, nặng ×4), `PlayService.Eager` (mong chơi bóng: hay tự đẩy bóng chơi), `MindKind.Intent` + `MindPrompts.Intent` (ngữ pháp chỉ cho số trong danh sách) + `LocalMindLink`.
  - Unity: `GameBootstrap` nối hook; `GardenLife` nói lần lượt các câu của bé (cách nhau ít nhất 4 giây); sổ tay ▸ Bộ não + Tình thân ghi điều bé mong nhất; bảng DEV ▸ Bộ não ▸ **Việc hôm nay**.
  - Test: 493 test logic (thêm 7) + 8 test máy chủ, đều qua. Compile check 5 chế độ + NetStandard qua, soát API 633 thành viên khớp Unity.

- **Phase 15.1 · Sửa lỗi AI trên Android** (bạn gửi ảnh Console đỏ: "Unable to load DLL 'libllamalib_android'"):
  - Nguyên nhân: bản build thiếu thư viện chạy AI. LLMUnity tải LlamaLib lúc mở Unity, lúc build chỉ chuyển file đã có, thiếu thì bỏ qua không báo. Phần tải model của game đã chạy đúng.
  - `Editor/LlmLibraryCheck.cs`: menu PawAI ▸ Bộ não AI ▸ Kiểm tra thư viện AI; build Android tự kiểm trước (thiếu thì hỏi) và sau (đọc APK / AAB tìm `arm64-v8a/libllamalib_android.so`). `PawAI.Editor.asmdef` thêm define `PAWAI_LLM`.
  - `LlamaUnityLlm`: tự đợi `started` / `failed` (không kẹt "đang nạp" mãi), lỗi thì dọn component (plugin không ghi lỗi mãi) + báo lỗi rõ ở hòm thư.

- **Phase 15.2–15.4 · Góp ý sau khi chơi thử** (GDD G40–G41):
  - 15.2 Ra lệnh trò trong vườn: `Garden/TrickCommand.cs` (khớp chuỗi mũi tên với trò đã thuộc, có test), `GardenInputRouter` chế độ chờ lệnh (chạm giữ bé → camera đứng yên, vuốt ở đâu cũng là mũi tên), `PetController.Attend`, sổ tay ▸ Trò có dòng hướng dẫn.
  - 15.3 Bỏ hàng ô chiêu trong trận thật (`BattleScene`).
  - 15.4 Ảnh của bé: `Garden/PhotoMoments.cs` (lúc đáng chụp, có test), `Garden/View/PetPhotos.cs` (`PhotoStore` lưu / đọc ảnh, `PetPhotoBooth` chụp bằng camera phụ + chân dung theo DNA cho bia cũ), bia mộ có ảnh trong khung gỗ, chạm bia mở album (`GardenUi.ShowAlbum`). `EvolutionRules.LookOf` dùng chung cho đối thủ PvP + chân dung.
  - Test: 498 test logic (thêm 5) + 8 test máy chủ, đều qua. Compile check 5 chế độ + NetStandard qua, soát API 648 thành viên khớp Unity (thêm RenderTexture, ReadPixels, EncodeToPNG / LoadImage, Camera.targetTexture, WaitForEndOfFrame, Bounds, Renderer.bounds).
  - Chưa làm (lớn, theo thứ tự): **Phase 16** PvP mới (màn dọc, 3D, nhảy / né / đánh từ trên / lốc xoáy, combo, chiêu riêng theo dòng thú do bạn dạy), **Phase 17** đi dạo góc nhìn thứ nhất, **Phase 6** lông thú.

- **Phase 16.1 · Luật đấu mới dùng chung máy chủ** (GDD G42; bạn chốt: chạm = đòn nhanh, giữ rồi thả = đòn mạnh, "dòng thú" = 5 hệ, làm PvP trước → đi dạo → lông):
  - `BattleSimulation`: thêm nhảy (né đòn dưới đất), bổ xuống (phá thế đỡ), né sang bên + né đẹp, húc đón trên không, 4 đòn có tên (Sao băng, Phản công, Liên hoàn trảo, Bổ núi), 3 đòn mới trong `MoveKind` (Dive, Special2, Special3 — số cũ giữ nguyên), sự kiện mới (Jumped, Landed, Dodged, Missed, PerfectDodge, GuardBroken, Named).
  - `SwipeKind` thêm Tap / Hold / Jump / Dodge / Skill (kiểu vuốt cũ vẫn chạy: bot, test, màn ngang cũ).
  - `ElementSkills`: chiêu hệ thứ 2 cho 5 hệ (Lốc lửa, Xoáy nước, Lăng kính, Khiên xoay, Lốc bóng tối), cờ HitsAir / Undodgeable / GuardBreak, lời báo mở chiêu có tên hình cần vẽ.
  - `BattleGestures.cs` (mới): 14 hình vẽ + bảng hình theo hệ + `GestureMatcher` (kiểu $1) + `TouchRecognizer` (chạm / giữ / vuốt / vẽ → thao tác).
  - `BattleBot` viết lại: đỡ / né / nhảy tùy đòn, né đẹp, húc đón, nhảy vào bổ xuống, nối đòn có tên, dùng đủ chiêu hệ (`BotConfig` thêm 7 ô số + `Persona` theo lối đánh). `AutoPilot` (bé tự đánh) ra thao tác mới + chọn trong 3 chiêu hệ; né / nhảy của bạn tạm tính là "thủ" (16.4 học riêng).
  - Học chiêu 7 ô (`EvolutionService.AllSkillCount`, file lưu cũ tự nới), thứ tự dạy mới (`BattleSession.LessonOrder`), mặt nạ 7 bit qua mạng (`FeedSides.LearnedBits`), người chơi ảo thuộc chiêu theo thứ tự dạy.
  - Màn đấu ngang cũ: hiện chữ "Nhảy! / Né! / Trượt! / Né đẹp! / Phá thế đỡ!" + tên đòn có tên khi đối thủ dùng đòn mới (màn dọc 3D thay ở 16.2).
  - Test: 520 test logic (thêm 22: nhảy, húc đón, bổ xuống, Sao băng, né đẹp + Phản công, né sớm / muộn, không né được Tuyệt chiêu / Xoáy nước, Bổ núi, Liên hoàn trảo, vẽ chiêu lúc nhảy, chiêu bắt trên không, mở chiêu theo giai đoạn, bot dùng đòn mới + đấu lại ra đúng, hình nộm không né, mặt nạ 7 bit, nhận chạm / giữ / vuốt / 20 hình × nhiều kiểu vẽ / nguệch ngoạc) + 8 test máy chủ, đều qua. Compile check 6 chế độ + NetStandard qua, soát API 648 thành viên khớp Unity (không thêm API mới).

- **Phase 16.2 · Màn đấu dọc 3D** (GDD G42):
  - `BattleScene` viết lại: màn dọc (không xoay ngang nữa), sân xoay 90° để phông nền sau lưng đối thủ, camera sau lưng bé (nâng theo khi nhảy, lướt theo khi né, góc nhìn theo tỉ lệ màn), nhập bằng `TouchRecognizer` (chạm / giữ gồng lực / vuốt / vẽ theo hệ của bé), nối đủ sự kiện mới (nhảy, đáp, né, trượt, né đẹp, phá thế đỡ, đòn có tên), bài tập đủ 7 chiêu (sửa lỗi bài "Bổ xuống" làm HUD cũ báo lỗi vì bảng tên chỉ có 4 ô).
  - `BattleHud` viết lại cho màn dọc (1080 × 1920): máu / Nộ đối thủ trên, của bé dưới, đồng hồ số, băng chữ đòn có tên, vòng gồng lực quanh ngón tay, chấm tròn mềm (sprite dựng bằng code), bóng mờ hướng dẫn (chạm, giữ, nhảy rồi bổ xuống, vẽ hình, đỡ). Bỏ hàng ô chiêu cũ.
  - `FighterRig`: nhảy vòng cung, rơi xuống, bổ xuống từ độ cao đang có, né lướt + nghiêng, gồng lực; `AirHeight` / `DodgeOffset` cho camera. `FxBurst`: chữ nổi / vòng / vệt chém quay về camera (màn săn quái cũng đẹp hơn).
  - `SkillFx`: 6 kiểu hình mới (lốc lửa, xoáy nước, lăng kính, khiên xoay, lốc bóng tối, bổ xuống) + hiệu ứng nhảy / đáp / né / né đẹp / phá thế đỡ / đòn có tên; vòng tròn + vệt chém vẽ theo trục camera.
  - Test: 520 test logic + 8 test máy chủ, đều qua. Compile check 6 chế độ + NetStandard qua, soát API 652 thành viên khớp Unity (thêm `Vector3.Cross`, `Sprite.Create`, `Mathf.FloorToInt`, `Mathf.Approximately`).
  - Chưa làm: 16.3 sân tập dạy chiêu kỹ hơn + sổ chiêu / combo; 16.4 bé tự đánh học né / nhảy, cân bằng, máy chủ.

- **Phase 16.4 · Bé tự đánh học né / nhảy + cân bằng** (GDD G37, G42):
  - `CombatAction` thêm Né / Nhảy (8 việc), `CombatMemory.DodgeAim / JumpDive`, `BrainRules.Relayout` chuyển file cũ 6 việc sang 8 việc đúng ô; `StyleLine` / `FightLine` / chiến thuật luật tính biết né.
  - `CombatRecorder` ghi né / nhảy riêng, né sát đòn, nhảy xong có bổ không (bị kéo xuống không tính). `FightTally` đếm né, né đẹp, đòn có tên.
  - `AutoPilot` viết lại phần thủ: đỡ / né / nhảy theo tỉ lệ của bạn, biết đòn nào không né / nhảy / đỡ được khi đã xem đủ nhiều trận, canh né đẹp, bổ xuống sau khi nhảy, nhảy vào tấn công, nối Phản công / Sao băng.
  - Cân bằng: máu ×2,65, chỉnh Tuyệt chiêu cấp 2 của Nước / Lửa. `NetProto.Version` = 4. Người chơi ảo trên máy chủ dùng chung `BattleBot` mới (đã có từ 16.1), mặt nạ chiêu 7 bit.
  - Test: 530 test logic (thêm 3: chuyển file cũ, ghi né sát + nhảy rồi bổ, bé tự đánh thủ theo thói quen + biết đòn húc bắt được trên không) + 8 test máy chủ, đều qua. Compile check + NetStandard qua.
  - **Phase 16 xong** (16.1–16.4): luật đấu mới dùng chung máy chủ, màn dọc 3D, sổ chiêu + luyện vẽ, bé tự đánh học đòn mới.

- **Phase 16.3 · Sổ chiêu + luyện vẽ + độ thuần thục** (GDD G42):
  - `Battle/SkillBook.cs` (mới): `SkillBook` (đòn theo thứ tự dạy + cách ra đòn + tác dụng + mở lúc nào + đã thuộc / sao, 4 đòn có tên, cách thủ, khắc chế — số lấy từ `BattleConfig` / `ElementSkills`), `GesturePractice` (chấm 1 lần vẽ bằng `TouchRecognizer` của trận: nhận ra chưa, sao, lời khuyên). `SkillGestures.Drawn` / `ShapeOf`, `TouchRecognizer.DpiScale`.
  - `Pet/Evolution/MasteryRules.cs` (mới) + `PetGrowth.SkillMastery` (file cũ tự nới) + `EvolutionService.Mastery / MasteryStars / TrainMastery`; `BattleSession` tích độ thuần thục khi bạn tự vẽ ra chiêu (cả trận qua máy chủ; bé tự đánh không tính).
  - Unity: `GardenUi.ShowDrawPad` (bảng luyện vẽ, ẩn / hiện mẫu, vết vẽ đổi màu, tiếng đúng / sai), `App/SceneFlowSkills.cs` (sổ chiêu 3 thẻ + nút Luyện vẽ, Chiêu khác), hình nộm ▸ **Sổ chiêu**, bảng DEV ▸ Sổ chiêu, sân tập chấm sao từng lần vẽ, trận thật hiện "Vẽ đẹp! ★★★". `Core/Unity/UiSprites.cs` (chấm tròn mềm dùng chung), bóng mờ ở sân tập có chấm xanh lá chỗ bắt đầu.
  - Test: 527 test logic (thêm 7: sổ chiêu theo hệ / giai đoạn, số liệu theo luật, luyện vẽ đủ 20 hình × 5 hệ, lời khuyên khi vẽ sai, độ thuần thục + file cũ, trận tích độ thuần thục) + 8 test máy chủ, đều qua. Compile check 6 chế độ + NetStandard qua, soát API không có vấn đề mới.

- **Sửa lỗi mở Unity** (bạn gửi ảnh Console: `PetPhotos.cs` báo `Texture2D` không có `LoadImage` / `EncodeToPNG`):
  - Nguyên nhân: 2 hàm này là hàm mở rộng trong module có sẵn **Image Conversion**, mà `Packages/manifest.json` của dự án chưa bật module đó (từ Phase 15.4 mới dùng). Đã thêm `com.unity.modules.imageconversion`.
  - Vì sao trước đó không bắt được: công cụ soát API chỉ kiểm hàm có trong mã nguồn Unity, không kiểm module chứa hàm có bật trong dự án không. `Tools/ApiAudit/api_audit.py` giờ kiểm thêm: API nằm trong `Modules/<Tên>` bật / tắt được thì gói `com.unity.modules.<tên>` phải có trong manifest (thử lại với manifest cũ: báo đúng lỗi này). Hiện code dùng 9 module (ai, animation, audio, imageconversion, imgui, jsonserialize, physics, ui, unitywebrequest), đều đã bật.

- **Phase 17 · Đi dạo khám phá bằng mắt bé** (GDD G43; bạn góp ý: "màn hình đi dạo làm dạng bản đồ góc nhìn thứ nhất đi khám phá nhiều hơn"):
  - `Battle/WalkMap.cs` (mới): bản đồ cố định theo nơi (64 × 64 m: nước / hồ lớn + cầu gỗ + bến thuyền / suối nóng / hồ ngầm, 6 điểm mốc, đường mòn nối điểm mốc, cây đá rải theo kiểu từng nơi), lưới 0,5 m + tìm đường A* (kéo thẳng đường, không lách góc), va chạm (không lội nước, đứng trên cầu bước ra mép thì bị giữ lại), `WalkFog` (sương mù ô 2 m, lưu base64), `WalkLandmarks` (30 điểm mốc có tên + mô tả).
  - `WalkSimulation` viết lại trên bản đồ: kéo = đi / lùi / xoay, chạm = tự tìm đường tới chỗ / món đồ (đuổi theo bướm, bạn nhỏ), đụng cây có sự kiện Bump, tìm thấy điểm mốc (+Coin), mốc 25 / 50 / 75 / 100% (+Coin), đồ mọc quanh bé (phần lớn phía trước mặt), bạn nhỏ ở nhà mình + đi cùng bé 1 đoạn. `WalkBot` đi khám phá (đồ gần → điểm mốc chưa biết → chỗ sương chưa tan). `WalkService` lưu sương mù / điểm mốc / mốc đã thưởng (`WalkData.Explored / Landmarks / Milestones`, file cũ tự nới), kỷ niệm mới `NewLandmark` / `Explored`, `WalkDone` đếm điểm mốc, nhật ký kể điểm mốc tìm thấy.
  - Unity: `WalkWorld` (dựng cảnh 5 nơi + 30 điểm mốc bằng hình khối, phần động: cánh cối xay, guồng nước, xích đu, mạch nước phun), `Core/Unity/MeshBatch.cs` (hình mẫu ít đỉnh + gộp mesh theo ô / màu), `WalkEyes` (2 chân trước của bé dưới màn), `WalkScene` viết lại (camera mắt bé nhún theo bước + nút Nhìn bé, chạm để đi + chấm chỉ đường, ánh sáng / sương theo nơi, hang tối có đèn theo bé, tiếng bước chân, gợi ý hướng), `WalkHud` viết lại (la bàn, bản đồ nhỏ phủ sương, bản đồ to chọn điểm mốc để đi tới, dòng % khám phá). Chọn nơi đi dạo + sổ tay ▸ Đi dạo hiện % khám phá + điểm mốc (đã tìm / ???). Bảng DEV ▸ Đi dạo mở màn chọn nơi.
  - Test: 541 test logic (thêm 12: bản đồ cố định + điểm mốc nào cũng tới được + đường mòn không bị chắn, cầu qua hồ + không rơi khỏi cầu + chạm mặt hồ dừng trên bờ, kéo đi / xoay / lùi / đụng mép, chạm để đi vòng qua cây, sương mù lưu + không mất, điểm mốc thưởng 1 lần + kỷ niệm, mốc khám phá thưởng 1 lần, gợi ý hướng, file cũ, nhật ký, cân bằng bot; sửa 6 test đi dạo cũ theo luật mới) + 8 test máy chủ, đều qua. Compile check 6 chế độ + NetStandard qua; soát API không có vấn đề mới (thêm stub đã kiểm trong UnityCsReference: `Mesh.SetNormals / indexFormat / RecalculateBounds`, `IndexFormat`, `Renderer.enabled`, `GetComponentsInChildren(bool)`, `Mathf.DeltaAngle`, `Color.black`).
  - Chưa xem được trong Unity thật: cảnh dựng bằng code nhiều khối — cần bạn thử trên điện thoại xem có giật không (xem mục Tiếp theo).

- **Phase 18 · Giao diện đẹp hẳn + hướng dẫn người mới + AI tự tải** (GDD G44; bạn góp ý: "làm lại UI, các HUD đẹp hơn... AI model tự động tải... kịch bản hướng dẫn người dùng mới... làm đẹp hơn giao diện đánh PvP / tập"):
  - Bộ giao diện chung `Core/Unity/UiKit.cs` (màu, font, nút kẹo, thẻ, chip, thanh, nảy / mờ / lún, vùng an toàn), `UiSprites.cs` (khung bo góc 9 mảnh, bóng đổ mềm, vòng tròn, quầng sáng, lỗ sáng), `UiIcons.cs` (39 icon vẽ bằng hàm khoảng cách). Font `Assets/PawAI/Resources/Fonts/PawAI-Body.ttf` (Nunito) + `PawAI-Title.ttf` (Baloo 2) đã cắt gọn còn chữ Việt + ký hiệu (▸★☆♥▲◯●←→↑↓✓♪ lấy từ DejaVu), dựng lại bằng `Tools/Fonts/build_fonts.py`; giấy phép ở `Docs/FONT_LICENSES.md`. Chữ 3D (bia mộ, bong bóng nói, chữ nổi trận) cũng dùng font mới.
  - Vườn: `GardenHud` (tên bé / Coin / hòm thư / tải AI), mọi thẻ trong `GardenUi`, `GardenUiBook`, `GardenUiDraw` làm lại. Màn đấu: `BattleHud` viết lại (thẻ kính, huy hiệu hệ, đồng hồ tròn, vòng gồng lực, màn VS, thẻ kết quả); `BattleUi` dùng chung cho đấu / săn quái / đi dạo (thẻ kính, huy hiệu, cần điều khiển, thẻ kết quả, thẻ cách chơi); `HuntHud`, `WalkHud` viết lại. Icon Lửa vẽ lại 3 lưỡi lửa (trước trông giống giọt nước), Nước thêm vệt sáng.
  - Hướng dẫn người mới: `Garden/TutorialService.cs` (C# thuần, 15 bước) + `Garden/View/TutorialView.cs` (lỗ sáng, bàn tay động, thẻ Bước n/N) + `App/SceneFlowTutorial.cs`; `GardenScene.AnchorOf` / `FocusOn` cho chỗ cần chỉ; `PetService.Rename`; `TipService.Acted`; cài đặt mới `TutorialStep / TutorialDone / TutorialRewarded / SeenHowTo / MindOnCellular`. Thẻ cách chơi lần đầu ở sân tập, đấu tập / thám hiểm, săn quái, đi dạo.
  - AI tự tải: `Pet/Brain/ModelAutoFetch.cs` (C# thuần) + `MindHost` tự tải / tạm dừng / thử lại; hòm thư ▸ Bộ não AI gọn lại.
  - Sửa lỗi: chạm lên nút / chip trên HUD / thẻ hướng dẫn không còn lọt xuống vườn (trước đó bé chạy tới chỗ ngón tay bấm nút) — `Ui.OverUi` + `GardenInputRouter`.
  - Test: 557 test logic (thêm 16: hướng dẫn đúng thứ tự, bước làm thử chờ việc thật, làm trước thì tự qua, lưu / làm tiếp, bỏ qua không quà, học lại không thêm quà, người chơi cũ không bị hướng dẫn, đổi tên bé; tự tải chỉ Wi-Fi, tạm dừng khi rời Wi-Fi, thử lại thưa dần, không tải khi không cần), 8 test máy chủ, biên dịch 6 cấu hình (Editor / Android / iOS, có / không plugin AI, Release), NetStandard, soát API (Sprite.Create có viền 9 mảnh, Screen.safeArea, RectTransform.rect, RectTransformUtility.WorldToScreenPoint, Mathf.Round... đều có trong Unity 6.3).
  - Chưa xem được trong Unity thật: cách giao diện hiện trên điện thoại (tôi dựng ảnh mô phỏng cùng màu / cỡ để soát bố cục) — cần bạn chụp màn hình gửi tôi (xem mục Tiếp theo).
- **Phase 19 · Hệ loài thú Gen 1** (GDD G45, `Docs/SPECIES_SPEC.md`; bạn góp ý: "chuẩn bị 1 loạt model thú cho gen 1... mỗi loài nhiều DNA, biến thể... cách đánh, hành vi đánh, skill khác nhau... chỉ số thể hiện lên giao diện... phòng thủ hiện giáp bám người... gen sẵn 5 bộ model để test"):
  - Danh mục `Pet/Species/Species.cs` + `SpeciesCatalog.cs` (12 loài × 6 biến thể, hệ số chỉ số, đặc trưng đánh, kiểu đòn / thủ / ăn / tiếng kêu / tập tính), DNA v2 (`PetDna` + `DnaCodec` 4 nhóm, `DnaGenerator` rút loài bằng RNG phụ, trứng 50% giữ dòng), `Evolution.FormFor` (biến thể có hệ lớn lên đúng hệ đó).
  - Bản vẽ kỹ thuật `SpeciesBlueprint` + `BlueprintBuilder` (+ `BlueprintBuilderAvian`): xương chuẩn, bộ phận khối, ô màu, hoa văn bám mặt da (vằn quấn thân, vằn trán hổ, quầng mắt), đầu phụ tỏa ra + ngoảnh ra ngoài, cánh rồng có ngón + màng, rắn chữ S ngẩng đầu, lông đuôi phẳng, dáng theo chỉ số + giai đoạn. 5 bộ test `SpeciesTestSets` (Hổ Lửa, Tam Đầu Ưng, Mãng Xà Hai Đầu, Gà Phượng, Rồng Nước).
  - Trận: `BattleKit` có loài + biến thể (đọc từ DNA ở máy, `NetMatchFeed`, máy chủ `MatchService`, người chơi ảo); `BattleSimulation` nhân hệ số loài, đòn nhiều nhát, độc / chảy máu / băng giá (sự kiện `Afflicted` / `Dot`), choáng, mai rùa, chim bay né (`Missed` Index 2), tốc độ có giá trị (`SpeedPower`); `SpeciesSkills` (chữ mô tả); sổ chiêu + sân tập + màn VS hiện tên đòn / loài. Máy chủ từ chối mã DNA hỏng.
  - Unity: `Pet/View/SpeciesModel` (gộp mesh theo xương × vật liệu, ô model ngoài `Resources/Pets/Species/<Loài>[_<biến thể>]`), `SpeciesAvatar` (di chuyển / ăn / ngủ / tập tính / chớp mắt / tai / đuôi / cánh / thân rắn theo loài, động tác đòn tay chân, dáng thủ), `PetAvatarFactory` chọn theo loài (mèo vẫn Gen 1). `Battle/View/SpeciesArmor` (giáp bám xương thay vòng khiên), `SkillFx` (hạt hệ toả từ giáp, độc / chảy máu / băng giá), `FighterRig` gọi động tác đòn. Bảng DEV ▸ Loài thú.
  - Công cụ: `Tools/SpeciesPreview` (bản vẽ JSON + bảng tài liệu `--doc`), `Tools/Blender/species_kit.py` (ảnh xem trước Workbench / Cycles, FBX khuôn), `Tools/BattleBalance` (species / tune). FBX khuôn 5 bộ test: `Tools/Blender/species_templates/`. Ảnh: `Docs/art/10_species_12_loai.jpg`, `Docs/art/11_species_5_bo_test.jpg`.
  - Test: 586 test logic (thêm: danh mục, mã DNA mới / cũ, nở theo độ hiếm, bản vẽ đủ xương bắt buộc / bộ phận đúng xương / số đầu / đầu không chồng nhau / dáng theo chỉ số / bé dễ thương hơn / dựng lại y hệt, trận theo loài: hệ số trong trận, tên đòn, 3 nhát, độc không đỡ được, choáng, mai rùa, chim bay né, thỏ nhảy lâu, đấu lại y hệt, mạng + người chơi ảo đọc loài), 9 test máy chủ (thêm: vé có mã DNA hỏng bị từ chối).
  - Chưa xem được trong Unity thật: model khối theo loài + chuyển động + giáp trong game (tôi đã soát hình bằng ảnh Blender dựng từ cùng bản vẽ, code biên dịch qua stub).

- **Phase 20 · Loài × Hệ (60 dạng) + bộ chiêu riêng + model da bọc xương + chuyển động / tập tính riêng** (GDD G46, `Docs/SPECIES_SPEC.md` mục 8–12; bạn góp ý: "Model vẽ xấu quá và không đúng nhu cầu của tôi: mỗi thú có bộ xương chuyển động, tập tính riêng, cách đánh riêng... tùy quá trình tiến hóa sẽ thành nhiều hệ riêng => kĩ năng phụ thuộc vào hệ... lúc ở vườn thì tùy tập tính của từng loài mà làm nhiều tương tác hơn... thỉnh thoảng dùng kĩ năng của mình"; bạn chốt "12 loài, đẹp 5 trước"):
  - **20.1 Dạng Loài × Hệ:** `Pet/Species/SpeciesForms.cs` (60 dạng: tên, bảng màu, nét riêng, giới thiệu); hệ do tiến hóa quyết định (`EvolutionRules.DecideForm`), biến thể thành kiểu lông / dòng máu lúc bé; tên hiện theo dạng từ Adult (`SpeciesForms.DisplayName`), kỷ niệm ghi tên dạng.
  - **20.2 Bộ chiêu riêng:** `Battle/FormSkills.cs` (25 bộ cho Mèo / Hổ / Chim / Rắn / Rồng × 5 hệ + bộ chung tạm cho 7 loài còn lại), `Battle/SkillLook.cs` (kiểu hình chiêu + kiểu choáng), `SkillSpec` thêm kiểu hình / dáng tung chiêu / hiệu ứng / kiểu choáng; trận + máy chủ + người chơi ảo dùng chung; cân bằng bằng `Tools/BattleBalance` (forms / forms-all / forms-tune / probe): dạng thường 48–52%, Rồng 53–57%. Sửa lỗi hồi máu bị tính mỗi nhát của chiêu nhiều nhát.
  - **20.3 Model da bọc xương:** `Pet/Sculpt/*` (Sculptor SDF + Surface Nets + trọng số da + tô màu vùng; bộ dựng Mèo / Hổ, Chim, Rắn, Rồng; SculptProxy), `Pet/View/SculptModel.cs` (SkinnedMeshRenderer + mắt Gen1Eye + bộ nhớ đệm), shader `Resources/Shaders/CreatureSkin.shader`, `SpeciesAvatar.UseSculpt`. Ảnh: `Docs/art/12_phase20_25_dang_loai_he.jpg`, `13_phase20_kieu_long_dong_mau.jpg`, `14_phase20_kiem_tra_da_boc_xuong.jpg`.
  - **20.4 Chuyển động riêng:** `Pet/Motion/*` (CreatureMotion + CreatureRig FK / IK 2 đốt + MotionPose; FelineMotion, BirdMotion, SnakeMotion, DragonMotion; MotionSkin bọc da C# thuần), `SpeciesAvatar` dùng bộ chuyển động mới cho thân da liền (model ghép khối có thêm dáng cho 6 kiểu tung chiêu mới), `Battle/View/SkillFxSpecies.cs` (9 hiệu ứng chiêu theo loài + choáng theo kiểu: hóa đá / đóng băng thân đổi màu + đứng im, bị siết, chói mắt; chữ nổi theo kiểu). Công cụ `SpeciesPreview --motion` + `PAWAI_VIEW` cho Blender. Ảnh: `Docs/art/15_phase20_chuyen_dong_rieng_tung_loai.jpg`.
  - **20.5 Tập tính vườn + khoe kỹ năng:** `Garden/HabitService.cs` (C# thuần), `PetBrain` hoạt động `Habit`, `Garden/View/GardenHabits.cs` (bướm, lá, cây, chỗ nắng, vòng bay; điều khiển thân; hiệu ứng khoe kỹ năng theo kiểu chiêu + màu hệ; câu nói; kỷ niệm `FirstSkillShow`), `PetController` (đi theo mục tiêu, đứng lại, quay mặt, đậu cành), `CreatureMotion` (đi rình, độ cao bay, cào cây). `PawAI.Garden(.View)` tham chiếu `PawAI.Battle`.
  - **20.6:** bảng DEV ▸ Loài thú (thân da liền bật / tắt, làm thử tập tính, khoe kỹ năng, bỏ giãn cách); `NetProto.Version` = 5 (luật trận đổi từ Phase 19–20: bản game cũ được báo cập nhật); tài liệu.
  - Test: 623 test logic (thêm: dạng Loài × Hệ, 10 bài bộ chiêu riêng, 7 bài thân da liền, 11 bài chuyển động — không NaN ở mọi đòn / tập tính / trò, bàn chân bám đất khi đứng, đi thì nhấc chân, tất định, mỗi kiểu đòn đổi dáng, ngồi / nằm / chồm, chim / rồng cất cánh, rắn cuộn; 7 bài tập tính vườn) + 9 test máy chủ, đều qua. Compile check Unity + NetStandard + máy chủ qua; soát API không có vấn đề mới (thêm stub đã kiểm trong UnityCsReference: `Mesh.boneWeights / bindposes`, `BoneWeight`, `SkinnedMeshRenderer.bones / rootBone / updateWhenOffscreen`, `Matrix4x4.Translate`, `Material.SetVector`, `Vector3.Dot`, `Quaternion(x, y, z, w)`).
  - Chưa xem được trong Unity thật: thân da liền + chuyển động + tập tính vườn trong game (tôi soát bằng ảnh Blender dựng từ đúng lưới + đúng chuyển động của code, code biên dịch qua stub).

- **Phase 21 · Vườn 3D thật — địa hình cao thấp, hồ sâu, cảnh vật dựng bằng code, ô model ngoài cho tool AI, tắm thật** (GDD G47, `Docs/GARDEN_SPEC.md`; bạn góp ý: "làm lại cảnh vật khu vườn đẹp hơn. Mọi model về nền, cỏ, cây, nhà, cảnh này nọ trong 3D hơn. Đẹp hơn, thật hơn, sau này tôi cũng dùng tool gen ra model cho các cảnh vật này. Vườn cũng phải có độ cao độ sâu rõ ràng, ví dụ hồ nước phải sâu. Thú xuống tắm thật hơn"):
  - **21.1 Địa hình + mặt nước** (C# thuần, `Garden/Terrain/*`): `GardenTerrain` (sân sau cao 0,7 m hình chữ U có dốc thoải, đồi tưởng niệm +0,4 m, hồ sâu 1,3 m có bãi cát thoai thoải + bờ đá, suối từ sườn đồi đổ thác qua mép sân sau xuống hồ, đồi núi ngoài rào, lối mòn, chỗ san phẳng dưới từng món đồ, trộn cỏ / lối mòn / đất / cát / đá / bùn), `GardenSpots` (chỗ đặt đồ), `TerrainMath`.
  - **21.2 Bộ dựng cảnh vật** (C# thuần, `Garden/Scenery/*`): `MeshData`, `Shapes` (khối bo cạnh, ống, khối xoay, cầu nhiễu), `TextureGen` (ảnh lá, vân đất, vân bề mặt, mây), `TreeGen` (6 loại cây + rừng xa), `Flora` (bụi, hoa, lau sậy, lá súng, nấm, cỏ), `StructureGen` (rào, cổng, nhà gỗ, núi, mây), `TerrainMesher` (lưới mặt đất, hồ, suối, thác), `SceneryPlan` (bố trí tất định), `SceneryMeshes`. Xem trước không cần Unity: `Tools/GardenPreview` + `Tools/Blender/garden_render.py`.
  - **21.3 Unity:** 6 shader URP trong `Resources/Shaders` (`PawAI/Terrain`, `Scenery`, `Foliage`, `Grass`, `Water`, `Sky`); `GardenScenery` (dựng song song nhiều luồng rồi gộp lô vẽ), `SceneryUnity`, `GardenGround` (độ cao + mặt nước cho mọi View); NavMesh theo địa hình có khối chặn lòng hồ; chạm đất / camera theo địa hình. Thiếu shader hoặc dựng lỗi → tự về vườn khối cũ.
  - **21.4 Mọi thứ đặt theo độ cao:** đồ trang trí, đồ chơi (bóng rơi xuống hồ thì nổi, trôi vào bãi tắm), vườn rau, hộp quà, bia mộ, trứng, vũng nước mưa, tập tính vườn, chim đậu đúng cành.
  - **21.5 Tắm thật:** `Garden/BathRules.cs` (C# thuần: 5 kiểu tắm theo loài — nhúng chân / té nước / lội / bơi / ngâm; kịch bản lội xuống → ngâm / bơi → lội lên → lắc mình theo độ sâu thật của hồ; `PetWetness` ướt / khô), `Garden/View/PondBathView.cs` (cầm thân bé thay NavMeshAgent, chìm theo độ sâu, gợn sóng tròn, nước té, giọt nước từ lông, rồng phun nước, bị gọi giữa chừng thì lội nhanh lên). Dáng bơi trên cả 3 loại thân bé (Gen 1, model ghép khối theo loài, thân da liền: ngẩng đầu, chân quạt nước, đuôi duỗi, tai cụp, không cất cánh khỏi mặt nước). Lông ướt tới mực nước (shader `Gen1Fur` + `CreatureSkin` thêm `_Wet` / `_WetLine`; vật liệu khác sẫm màu đều). 1 lần tắm 9 giây (trước 2,6).
  - **21.6 Ô model ngoài + DEV + tài liệu:** `Garden/Scenery/SceneryCatalog.cs` (26 ô: tên file, cỡ chuẩn, gốc, ngân sách tam giác, cách co giãn; soát + tự sửa gốc lệch, món mọc từ đất chỉ dời khi gốc nằm ngoài chân), `SceneryUnity` nạp model ngoài chắc hơn (biến thể `_2.._4`, chỉ tính LOD0, đổi vật liệu `PawAI_Solid / Foliage / Grass / Glow`, xóa collider có sẵn, gộp lô tĩnh, báo cáo từng file). `GardenDevPrefs` + bảng DEV ▸ **Vườn 3D + tắm hồ** (Model ngoài cảnh bật / tắt, Vườn khối cũ, soát model ngoài, Ra hồ tắm, Loài tiếp + tắm, Ướt sũng, Lau khô). Tài liệu `Docs/GARDEN_SPEC.md` (làm nhanh 5 bước, quy ước, bảng 26 ô, nhập vào Unity, texture, câu lệnh cho tool AI, lệnh Blender, checklist); cập nhật `MODEL_SPEC.md`, `AI_ART_GUIDE.md`, `Tools/Blender/README.md`. Công cụ `Tools/Blender/garden_slots.py` (templates / fit / export), `garden_sheet.py`, `garden_fit_test.py`; FBX khuôn `Tools/Blender/garden_templates/` (26 FBX + `LeafAtlas.png` + `slots.json`, ~1,9 MB); ảnh `Docs/art/16_phase21_khuon_canh_vat.jpg` (26 khuôn) + `Docs/art/17_phase21_vuon_3d.jpg` (vườn dựng từ đúng lưới game: toàn cảnh, thác, bãi tắm, hồ sâu, đồi tưởng niệm, lối mòn, nhà gỗ).
  - Test: 659 test logic (thêm 36: 12 bài địa hình, 9 bài tắm, 14 bài ô cảnh vật, 1 bài bơi không cất cánh) + 9 test máy chủ, đều qua. Biên dịch Unity 4 cấu hình (Editor; Android + thông báo + AI; iOS + thông báo + AI; bản phát hành) + NetStandard 2.1 (NUnit 3.5) qua, 0 cảnh báo. Soát API 734 mục, không có vấn đề mới (thêm stub đã kiểm trong UnityCsReference: `LODGroup.GetLODs` + `LOD`, `StaticBatchingUtility.Combine`, `PlayerPrefs.GetInt / SetInt / Save`, `NavMeshAgent.nextPosition / updatePosition / updateRotation / Warp`, `Mesh.isReadable / GetUVs / GetIndexCount`, `Vector3.Min / Max`; phần URP Volume vẫn chưa soát được như trước). Lệnh `fit` tự kiểm bằng `garden_fit_test.py` (cây GLB ×37 tán lệch, nhà cửa nhìn sai hướng, thanh rào theo cm sai trục) → `FIT_TEST_OK`; 26 FBX khuôn nạp lại đạt (`TEMPLATES_OK 26 ô`).
  - Chưa xem được trong Unity thật: 6 shader vườn, vườn mới, tắm hồ trong game (tôi soát bằng ảnh Blender dựng từ đúng lưới của code, code biên dịch qua stub).

- **Đổi tên PawFit → PawAI** (Dec 11, 2026; bạn chốt "đổi toàn bộ"): tên hiển thị, namespace / asmdef `PawAI.*`, thư mục `Assets/PawAI` + `Resources/PawAI`, shader `PawAI/*`, menu **PawAI ▸ …**, `PawAIBuild` / `PawAISetup`, `Server/PawAI.Server(.Tests)`, define `PAWAI_*`, biến môi trường Blender `PAWAI_*`, kênh / icon thông báo `pawai_pet` / `pawai_small`, file dữ liệu máy chủ `data/pawai.db`, volume Docker `pawai-data`, tên gói **`com.tiedee.pawai`** (máy test phải cài lại, mất save cũ). Vật liệu khuôn cảnh vật đổi thành `PawAI_Solid / Foliage / Grass / Glow` (dựng lại 26 FBX khuôn, `TEMPLATES_OK 26 ô`, `FIT_TEST_OK`). Giữ nguyên: tên repo `gaao`, tiền tố mã DNA `PF-`, các dòng lịch sử tên gói cũ ở trên. Test: 659 test logic + 9 test máy chủ qua; compile check thường / RELEASE_CHECK / Android / iOS + NetStandard qua.

### Phase 22 — Model 3D theo tiến hóa (đang làm, nhánh claude/cat-fire-meshy)
- Tắt thân tự dựng; nạp model Meshy theo giai đoạn + hệ (12 model mỗi loài, Child dùng model Baby), DNA tô màu lông, cỡ đầu, dài chân, độ tròn; dáng mập / săn chắc / cỡ theo cách nuôi. Chi tiết: `Docs/SPECIES_SPEC.md` mục 13.
- Chờ Dat làm model Mèo trên meshy.ai (Teen, Baby, Adult Fire trước; bỏ model Child), rồi gắn xương trong Blender. Chưa chạy thử trong Unity.

### Phase 23 — Nhịp lớn mấy ngày đầu (nhánh claude/pacing-proposal)
- Giờ lớn thay ngày tuổi (Child D1 · Teen D3 · Adult D7 · Ultimate D15 khi bé khỏe), chăm tốt nhanh tối đa 1/3 (trần 8 giờ lớn thưởng / ngày), lễ chạm kén, quà mỗi giai đoạn, lưới an toàn người mới, mở đầu bằng trứng nở + hướng dẫn 8 bước, thông báo tuần đầu tối đa 2 / ngày, PvP từ Teen, HUD vòng lớn + chữ "+N phút lớn". Chi tiết: GDD G48, `Docs/PACING_PROPOSAL.md` mục 10.
- Code: `Pet/Evolution/Evolution.cs` + `EvolutionService.cs` (giờ lớn, thưởng, kén), `Garden/GrowthService.cs` (nối sự kiện → phút lớn + quà), `Garden/TutorialService.cs` (bước Nở trứng, Trồng cây), `Garden/Notifications.cs` (GrowUp, giới hạn tuần đầu), `Garden/View/GrowthViews.cs`, `Pet/View/PetMoodFx.cs` (kén), `Garden/View/LifecycleViews.cs` + `GardenScene.cs` (trứng mở đầu, ô `Prop_Egg`), `Online/Ranking.cs` (PvP từ Teen). Save v12.
- Test: 698 test logic + 9 test máy chủ qua; compile check Editor / Android + thông báo / Android + AI / iOS + AI / bản phát hành + NetStandard qua, 0 cảnh báo.
- Chưa chạy thử trong Unity: cảnh trứng nở, kén, thanh vòng lớn, chữ bay. Chưa có model `Prop_Egg` (`Resources/Garden/Props/Prop_Egg`). Chưa làm phụ kiện ngày 7.

### Phase 1 phát hành — gác 5 tính năng (nhánh claude/phase1-hide-features, off claude/pacing-proposal)
- Dat (11/12/2026): "Đi dạo và pvp để sau vì phải làm model và map đi dạo, dạy trò, bếp cũng để sau. Shop đồ và phụ kiện để sau luôn" · "Ẩn 5 phần trong code".
- Công tắc chung `Core/Config/Features.cs` (C# thuần): `Walks`, `Pvp`, `Tricks`, `Kitchen`, `Shop`, `SeedShop` (mua hạt ngay ở vườn rau; Dat: "Ẩn hạt giống vườn trồng rau luôn"), `Book` (sổ tay đầy đủ), `Tips` (mẹo lẻ) mặc định **tắt**. Dat: "Ẩn sổ tay luôn, mẹo ẩn luôn. Mong muốn tình thân thì giữ lại... giữ phần nhật ký suy nghĩ hàng ngày của bé" → gốc cây + nút tên bé mở **Nhật ký của bé** chỉ có thẻ Tình thân (mong muốn của bé, cấp tình thân) + Nhật ký; mẹo lẻ tắt hết, hướng dẫn 8 bước lúc đầu vẫn chạy. Code + service + file save giữ nguyên, chỉ ẩn lối vào. Bật lại: sửa `Features.Reset()`, hoặc bảng DEV ▸ Vườn 3D ▸ **Tính năng gác lại** (lưu PlayerPrefs, áp dụng lần mở app sau; bản phát hành không đọc). Các nút DEV mở thẳng quầy hàng / đấu trường / đi dạo vẫn chạy để test.
- Đã ẩn: quầy hàng trong vườn + chạm Coin trên HUD (giờ mở mua hạt, hoặc báo số Coin), cổng đấu trường (hòm thư vẫn ở sân tập), biển gỗ đi thẳng vào Săn quái, thẻ **Trò** + **Đi dạo** trong sổ tay, mục đồ chơi khoái (khi chưa có đồ chơi), món khoái + sổ công thức, nồi nấu cạnh giỏ quả, bé tự làm trò + lệnh vuốt làm trò, mẹo Quầy hàng / Đi dạo / Đấu trường, nhiệm vụ ngày PvP / làm trò / đi dạo, mong muốn đi dạo / làm trò / ăn món nấu, chữ nhắc tới các tính năng này (mẹo, sổ tay, hướng dẫn, quà tình thân).
- Ảnh hưởng lên vòng chơi Phase 1: đồ chơi chỉ bán ở quầy nên chưa có đồ chơi (việc chơi, mong muốn đồ chơi không xuất hiện); thuốc chỉ bán ở quầy, bé ốm vẫn khỏi nhờ chăm kỹ (cháo, đắp chăn, lau người); quà Vương miện lúc lên Ultimate đổi thành Coin bằng giá. Đồ chơi chỉ bán ở quầy nên `CosmeticsService.GrantStarterToy()` tặng sẵn trái bóng (Dat chọn), bóng thu nhỏ còn bán kính 0,08 m cho vừa mèo (ô model `Toy_Ball` 0,16 m). Không mua được hạt: vườn rau vẫn gieo / tưới / hái, hạt từ gói khởi đầu, săn quái, quà tình thân, quà lên Teen; chạm Coin trên HUD chỉ báo số Coin, Coin chưa có chỗ tiêu. Dat chốt giữ Coin trên màn hình, là phần thưởng điểm danh hằng ngày (hòm thư, chuỗi 7 ngày 20 → 150 Coin) và vượt màn PvE (thắng màn lần đầu + sao mới + sổ quái rừng); các nguồn này có sẵn, không đổi code. Đấu hình nộm, Thám hiểm, vườn rau, chăm hằng ngày không đổi.
- Test: 708 test logic (thêm 10: bóng tặng sẵn ×2, không mẹo lẻ, `FeaturesTests` ×2, nhiệm vụ ngày, mong muốn làm trò, quà tình thân, quà Ultimate, mẹo Phase 1; 3 test cũ bật lại đủ tính năng) + 9 test máy chủ qua; compile check thường / RELEASE_CHECK / Android / iOS + NetStandard qua.
- Chưa chạy thử trong Unity thật.

### Phase 24.1 — Bé tự "nói" nhu cầu, dáng đi, màn ăn, vờn bóng (nhánh claude/pet-feel-needs)
- Vườn không có thanh số, nên bé báo nhu cầu bằng dáng người: đói (bụng sôi, liếm mép, nhìn chòi ăn, bong bóng táo), buồn (thở dài, ngồi bệt cúi gằm, bong bóng tim vỡ, nặng thì rơi nước mắt), mệt (gà gật, nằm phịch, bong bóng trăng, đi chậm lảo đảo), dơ (gãi ngứa, lắc rũ bụi, bong bóng giọt nước, mùi hôi xanh, nặng thì in dấu chân bùn). Càng thiếu càng hay báo; thiếu nặng: bong bóng to nhấp nháy + dấu "!" đỏ. Đủ hết + vui: đi tung tăng, nốt nhạc.
- Dáng đi theo tâm trạng (ủ rũ / tung tăng / lảo đảo, nghiêng khi rẽ), bụi chân khi phi và phanh gấp. Màn ăn dài hơn (`EatSeconds` 2,6 giây): bé nhìn theo đồ ăn đang kéo, nhai 2 miếng, vụn bay, ăn xong còn đói thì liếm mép, no thì ngồi híp mắt + tim.
- Bóng: bé không ngậm bóng nữa mà lấy chân trước khều cho bóng lăn về chỗ bạn ném; tự chơi thì rình lắc mông rồi vồ, khều 3 nhịp. Trò tự chơi lúc vui (mèo, chó, cáo): phi vòng vòng, lăn cỏ, đuổi đuôi rồi chóng mặt, vồ lá (mèo). Buồn / mệt thì không nghịch (`HabitConfig.PlayMinMood / PlayMinEnergy`).
- Code: `Pet/Motion/PetEmote.cs` (cử chỉ + `BodyMood`), `CreatureMotion` / `QuadMotion` (diễn cử chỉ), `Pet/View/EmoteMotion.cs` + `Gen1PetAvatar` (model Gen 1), `Garden/PetNeedSignals.cs` (luật báo nhu cầu, C# thuần), `Pet/View/PetNeedFx.cs` (bong bóng, nước mắt, mùi, dấu chân, vụn), `Garden/View/PetController.Needs.cs`, `ToyViews.cs` (vờn bóng), `HabitService` + `GardenHabits` (4 trò mới), `SoundSynth` (Rumble, Sigh, Scratch). Ảnh xem trước: `--motion <thư mục> needs`.
- Test: 722 test logic qua; compile check Editor / Android + thông báo / Android + AI / iOS + AI / bản phát hành + NetStandard qua.
- Chưa chạy thử trong Unity thật: nhịp khều bóng (khoảng cách 0,42 m sau bóng, lực 1,2–2,3 m/s) và độ to bong bóng cần chỉnh khi thấy trên điện thoại.

### Phase 24.2 — Vườn sống động (nhánh claude/garden-living)
- Gió theo thời tiết (nắng nhẹ, mưa mạnh, đêm lặng) + cơn gió chạy qua vườn; lá rung lăn tăn; **model AI có texture cũng lay gió** (shader `PawAI/Model`, trọng số gió nướng vào UV3, `GardenModelPostprocessor` bật Read/Write).
- Mây trôi + bóng mây chạy trên mặt đất; tia nắng xuyên tán cây lúc sáng sớm / chiều + hạt bụi trong nắng; mưa làm đất / đá / gỗ ướt bóng, sương dày hơn, mặt hồ gợn giọt mưa, mặt hồ phản chiếu mây.
- 4 loài bướm (cánh vẽ bằng code) bay vỗ cánh, đậu hoa, bé tới gần thì bay đi, mưa / đêm thì bay mất; lá rơi từ tán, nổi trên hồ, trôi theo suối.
- Bé bơi: sóng mũi chữ V, vệt sóng sau lưng trên mặt nước (3 vòng), vòng sóng quanh thân, giọt nước khi quạt chân, bọt khi nhảy xuống.
- Code: `Garden/Scenery/Wind.cs`, `Atmosphere.cs`, `AtmosphereTextures.cs` (C# thuần, 19 test); `Garden/View/GardenAtmosphere.cs`, `GardenButterflies.cs`, `GardenLeaves.cs`, `GardenSwimFx.cs`, `SceneryModelWind.cs`; shader `PawAIModel`, `PawAISunShaft`, sửa `PawAIScenery.hlsl` / `PawAIFoliage` / `PawAIWater`. Máy yếu (quality 0 hoặc RAM < 2,5 GB): bớt bướm, lá, tia nắng.
- Danh sách 11 model vườn còn cần gen + prompt + thông số Hunyuan: `Docs/GARDEN_MODELS_TODO.md`. Ảnh: `preview_butterflies_clouds.png` (gửi qua chat).
- Test: 717 test logic qua; compile check Editor / Android + thông báo / Android + AI / iOS + AI / bản phát hành + NetStandard qua, 0 cảnh báo. Soát API 770 mục, không có vấn đề mới (chỉ phần URP Volume như trước).
- Chưa chạy thử trong Unity thật: mọi shader + hiệu ứng ở trên.

### Phase 24.3 — Bộ não 2 lớp giống thú thật (nhánh claude/pet-brain)
- Lớp phản xạ + trí nhớ tạm thời không chờ LLM, cảm giác thích / ghét phai dần, thói quen riêng từ lặp lại, nét riêng theo DNA, LLM chọn tâm trạng 20–40 phút (tối đa 4 lần / ngày), nhật ký kể cảm xúc + giọng theo tính cách. Chi tiết: GDD G49.
- Code: `Pet/Brain/Recall.cs` (dữ liệu + luật thuần), `Garden/InstinctService.cs` (nghe sự kiện, phản xạ, chọn việc, hỏi LLM tâm trạng), `Garden/PetBrain.cs` (móc `Instinct` / `Sense`, đứng lại nhìn bạn), `Garden/BrainService.cs` (`MindKind.Ponder`, `Voice`, hồ sơ có nếp của bé), `Pet/Brain/LocalMind.cs` (lời nhắc Ponder, giọng nhật ký `MindPrompts.Voice`), `Garden/DiaryService.cs` (câu cảm xúc), `Garden/View/GardenInstinct.cs` (dáng lúc đứng lại), `App/GameBootstrap.cs` (nối).
- Test: `InstinctTests` (16 test: nét riêng, khẩu vị, trí nhớ tạm thời phai, ra đón, bị đánh thức thì dỗi, vuốt quá tay, thói quen giờ ăn, thói quen nhạt dần, cảm giác học / phai, ký ức + nhật ký, không có LLM / LLM lỗi / LLM chọn, lưu + file cũ, lời nhắc). 714 test logic qua; compile check Editor / bản phát hành / Android + AI / iOS + AI + NetStandard qua.
- Chưa chạy thử trong Unity. Nhánh song song (ẩn tính năng, cảm giác thú, vườn, PvE) có thể cũng thêm Phase 24 / G49: lúc gộp thì đánh số lại.

### Phase 24.4 — Săn quái vui hơn + hiệu ứng đòn theo loài và hệ (nhánh claude/pve-fun)
- 3 chương × 6 màn, mỗi màn 1 mục tiêu (hạ hết, hái quả, quái đầu đàn, giữ tổ, trùm); đòn cận chiến + nút Vồ theo loài; khắc hệ; chuỗi đòn; né đẹp → phản đòn; trùm 2 giai đoạn + thế đứng / phá thế; hiệu ứng đòn theo dáng đòn loài × màu hệ. Chi tiết + số cân bằng: GDD G21c.
- Code: `Battle/HuntSpecies.cs` (mới), `Hunt.cs`, `HuntSkills.cs`, `HuntSimulation.cs`, `Adventure.cs` + `AdventureData.cs` (bản đồ mới, chuyển sao save cũ), `HuntSession.cs`, `HuntBot.cs`, `Tools/HuntBalance`; hình: `HuntScene.cs`, `HuntFx.cs` + `HuntFxMoves.cs` (mới), `HuntHud.cs`, `HunterView.cs`, `MonsterView.cs`, `BattleUi.cs`.
- Test: 713 test logic (thêm 15: `HuntFunTests` + chuyển save) + 9 test máy chủ qua; compile check Editor / RELEASE_CHECK / Android + thông báo + AI / iOS + thông báo + AI + NetStandard qua, 0 lỗi.
- Chưa chạy thử trong Unity thật: hiệu ứng đòn, tổ chim, cảm giác Vồ / khựng hình. Chưa có model quái (đang dùng khối tạm), hiệu ứng không phụ thuộc model.

### Phase 1 gộp — 5 nhánh vào 1 (nhánh claude/phase1-merged, Dec 11, 2026)
- Dat: "Gộp hết vào 1 branch đi". `claude/phase1-merged` tách từ `claude/pacing-proposal`, gộp lần lượt `claude/phase1-hide-features` (gồm commit giữ Coin), `claude/pet-feel-needs`, `claude/garden-living`, `claude/pet-brain`, `claude/pve-fun`. 5 nhánh gốc không đổi. Các nhánh cũ (`cat-fire-meshy`, `model-gen-plan`, `prop-loaders`, `rename-pawai`, `hopeful-shannon-3602l1`) đã nằm sẵn trong lịch sử. 4 mục "Phase 24" song song ở trên đánh số lại 24.1–24.4.
- Xung đột chữ chỉ ở file này (giữ cả 5 mục). Code tự gộp, sửa thêm 3 chỗ sau khi gộp:
  - `UnityStubs.cs`: `Mathf.Repeat` bị 2 nhánh cùng thêm → bỏ 1 bản (lỗi CS0111).
  - Não quyết, cảm giác diễn: `GardenInstinct` chờ bé diễn xong cử chỉ nhu cầu (bụng sôi, thở dài, gãi...) rồi mới làm dáng lớp phản ứng chọn (`SpeciesAvatar.EmotePlaying`), hai lớp không giành nhau 1 dáng.
  - Vờn bóng: bé đứng sau bóng 0,34 m (trước 0,42 m), giữ khoảng hở 0,26 m tới mặt bóng như lúc bóng còn bán kính 0,16 m (bóng nay 0,08 m).
- Tính năng gác lại vẫn tắt (`Features.Reset()`): code mới của 4 nhánh kia không mở lối vào đi dạo / PvP / dạy trò / bếp / quầy hàng / mua hạt / sổ tay / mẹo lẻ. Lớp phản ứng chỉ đưa bé tới chòi ăn, ổ ngủ, ghế, hồ, vườn rau; câu nhật ký về món nấu / đi dạo / làm trò chỉ ra khi có việc đó (Phase 1 không có). Coin giữ trên HUD: thưởng điểm danh + vượt màn PvE (`Adventure` 18 màn mới vẫn trả Coin lần đầu + sao mới + sổ quái).
- Test: 782 test logic + 9 test máy chủ qua; compile check Editor / RELEASE_CHECK / Android + thông báo / Android + thông báo + AI / iOS + thông báo + AI + NetStandard (NUnit 3.5) qua, 0 lỗi, 0 cảnh báo.
- Chưa chạy thử trong Unity thật. Chưa có model Meshy / Hunyuan nào trong repo (mèo, trứng, nhà ngủ, trùm, cây, quái nhỏ vẫn là bản dựng bằng code / khối tạm); danh sách ở `Docs/MODEL_GEN_PLAN.md`, `Docs/GARDEN_MODELS_TODO.md`.

### Phase 25 — Hiệu ứng đòn đẹp: vết cào thật, khiên riêng, mèo 5 hệ × 3 chiêu (nhánh claude/skill-vfx, Dec 11, 2026)
- Dat: "Đánh thường: bé vung tay cào thật, hiệu ứng vết cào đẹp. Đánh kĩ năng có hiệu ứng rõ nét"; "nhìn như 3 đường thẳng, ko giống vết cào"; "mỗi thú có kĩ năng khiên đỡ riêng... tuỳ loài và hệ"; "mỗi loài mỗi hệ có 3 kĩ năng hiệu ứng riêng (2 skill + 1 ultimate theo hệ). Ultimate trông phải cực ngầu"; "đòn đánh, thủ, skill khi pve sẽ dùng cho pvp luôn. góc nhìn thể hiện khác thôi". Chi tiết: GDD G50.
- Code: `Battle/MoveStyle.cs` (15 kiểu chiêu mèo, không phụ thuộc Unity, máy chủ có luôn), `Core/Fx/FxTextureMath.cs` (texture vết cào / vệt lửa / sóng... tính bằng toán, có test), `Battle/View/MoveFx.cs` + `MoveFxCat.cs` + `MoveFxGuard.cs` (bộ hiệu ứng chung PvE / PvP), `ElementPalette.cs` (tách khỏi `SkillFx.cs`), `GlowFx.cs` (16 hình, dải cong ArcGlow, màn tối Veil), shader `GlowAdd` thêm `_Hot` (lõi trắng sáng), vung chân cào ở `SpeciesAvatar` / `QuadMotion` / `PetEmote`.
- Tool xem trước không cần Unity: `Tools/FxRender` chạy đúng code `GlowFx` + `MoveFx` qua lớp giả Unity, raster + bloom + tonemap Neutral như URP của game; `dotnet run -c Release -- <thư mục> claw|guard|skills|all`, ghép bảng `python3 Tools/FxRender/compose.py <thư mục ảnh> <thư mục bảng>`. Mèo / quái là khối giả.
- Test: 788 test logic (thêm 6: `SkillVfxTests`) + 9 test máy chủ qua; compile check Editor / RELEASE_CHECK / Android + thông báo + AI / iOS + thông báo + AI + NetStandard qua.
- PvP đang ẩn ở Phase 1 nên mới nối PvE; PvP gọi cùng `MoveFx` khi mở lại. 4 loài kia (Hổ, Chim sẻ, Rắn, Rồng) đã có khiên riêng theo loài × hệ, còn 3 chiêu riêng thì chờ Dat duyệt bản mèo.
- Chưa chạy thử trong Unity thật. Chỗ còn yếu (theo ảnh dựng): sóng xung kích tuyệt kỹ Thép hơi mờ trắng, Vuốt Bóng / Cửu Ảnh hơi nhạt, phần mở màn tuyệt kỹ chồng lên đòn vì trận không dừng lúc tung chiêu.

### Soát gameplay Phase 1 (nhánh claude/phase1-audit-fixes, off claude/phase1-merged, Dec 12, 2026)
- Đọc lại vòng chăm, tiến hóa, săn quái, não bé + nhật ký trước khi Dat chạy Unity. Sửa:
  - Thú mới + trứng sau khi bé mất luôn là Mèo (`Features.AllSpecies` = false; trước đây ~86% nở loài khác, mượn model Mèo nhưng tên / chiêu loài khác).
  - `GameBootstrap`: tạo `HealthService` + `EvolutionService` trước `LoadOrCreate`, nên khoảng tắt hẳn app cũng cộng giờ lớn / điểm chăm (trước đây chỉ tính lúc app mở hoặc chạy nền). `GardenDevPrefs.Load()` chuyển lên đầu.
  - Lông Adult / Ultimate lấy màu DNA rồi mới ngả 30% / 40% về màu hệ (`ModelDress`), trước đây 88% màu dạng nên mọi bé cùng hệ trùng màu.
  - `GrowthLook.StageHint`: chạm kén Child / Teen là đổi hình ngay (trước đây trễ vài giờ).
  - Chip tên + thẻ lên Adult nói điều kiện Ultimate còn thiếu (`EvolutionRules.UltimateNeeds`), vì sổ tay ẩn.
  - Baby đánh không màu hệ; chữ "nước tăng lực" (quầy ẩn), "thú không có thú", số quái ở màn hái quả, vài chữ hướng dẫn sai.
  - Nhật ký: chờ AI viết lại trang (tối đa ~2,5 phút) rồi mới mở; app bị tắt giữa lúc AI viết thì lần sau thử lại (tối đa 2 lần / trang, `BrainData.ReflectTries`); không xin câu cho nấu món / làm trò / thắng / thua; chờ nạp model 130 giây, không giải phóng model đang nạp, kiểm tra lại file model mỗi lần nạp.
  - Lưu sau lần chăm (tối đa 1 lần / 30 giây); thẻ Tình thân không còn dòng trống; tim gốc cây không báo kỷ niệm (thẻ ẩn).
- Test: 794 test logic (thêm 4); compile check Editor / bản phát hành / Android + thông báo / NetStandard qua.
- Còn chờ Dat quyết: xem báo cáo trong task "Soát lỗi và chỗ thiếu trong gameplay Phase 1".

**Vòng 2 theo trả lời của Dat (12/12):**
- Chỉ nở ra Mèo: đã khóa từ vòng 1 (`Features.AllSpecies` mặc định tắt).
- Tắt app bé ngủ phần lớn (Dat: "đa số là ngủ để khi người dùng mở app lại thì bé khỏe khoắn"): lúc vắng (`PetService.TickAway`, cả lúc mở lại từ nền) nhu cầu hao ×0,5 (`Needs.AwayDecayFactor`), năng lượng hồi như đang ngủ (`Needs.AwaySleeps`), giờ bỏ bê đếm ×0,5 (`Health.AwayNeglectFactor`): ốm sau ~6,5 ngày vắng (trước ~3,5), nguy kịch / mất ~14 ngày. Thông báo đẩy dự đoán theo cùng luật. Câu chào khi quay lại: "vừa ngủ một giấc dài nên khỏe khoắn". Trạng thái ngủ / thức thật không đổi.
- Mẹo bong bóng bật lại ở Phase 1 (bỏ cờ `Features.Tips`): chỉ bỏ mẹo của tính năng đang gác. Bé ốm: bong bóng chữa bệnh hiện ngay (không chờ), 12 giây, ghi việc còn thiếu (cháo / đắp chăn / lau người, "xong 1/3"), nhắc lại mỗi 150 giây tới khi bé bắt đầu khỏi, đang khỏi dần thì 10 phút. Mẹo sổ / hòm thư / mong muốn đổi lời cho Phase 1. Hướng dẫn đầy đủ: Hòm thư ▸ Xem lại hướng dẫn.
- Nhiệm vụ ngày ẩn (`Features.Quests`, mặc định tắt): hòm thư bỏ dòng nhiệm vụ, không báo xong, cờ hòm thư chỉ dựng cho quà mở game. Dữ liệu nhiệm vụ vẫn đếm ngầm để phase sau bật lại.
- Coin để nguyên. LLMUnity: code + asmdef có sẵn nhưng trước đây chưa nhánh nào ghi gói vào manifest. Dat chọn ghi vào: `Packages/manifest.json` có `ai.undream.llm` (git, khóa tag v3.0.3), BUILD.md §16 ghi cách tránh xung đột khi pull.
- 797 test qua; 4 bản dịch thử (Editor, RELEASE_CHECK, Android + thông báo, NetStandard) qua. Chưa chạy trong Unity.

### Soát 1vs1 + Leo tháp sau khi gộp (nhánh claude/duel-tower-fixes, off claude/element-habits, Dec 16, 2026)
- **Người chơi ảo đúng loài**: `BotPlayers` trước tạo DNA ngẫu nhiên 12 loài dù bản Phase 1 chỉ có Mèo → chỉ ~15% đối thủ là Mèo; còn lại đánh bằng chiêu Rắn/Rồng… mượn mô hình mèo, sảnh ghi "Rắn · Lửa". Nay ép `Species.Cat` khi `!Features.AllSpecies` (tham số loài không ăn rng chính → tên, lông, lối đánh giữ nguyên).
- **Kết nối treo**: `SceneFlow.ConnectThenSearch` chờ vô hạn nếu máy chủ nhận socket mà không chào → nay quá 25 s ngắt và báo lỗi bằng bubble.
- **"Tìm trận" bấm không ăn**: trạng thái cũ (InMatch/Searching sót lại sau khi thoát giữa chừng) làm FindMatch bỏ qua/ném lỗi → `StartSearch` dọn trạng thái trước.
- **Hướng dẫn 1vs1 lần đầu** không còn bảng chặn màn hình: các mẹo hiện lần lượt bằng bubble trong trận.
- Test `DuelTowerAuditTests`: người chơi ảo là Mèo / đủ loài khi bật; luồng không máy chủ ghép → đánh → về Online 6 vòng (có máy giật); 100 tầng tháp chạy tới cuối, khung hình thất thường, không NaN/kẹt.
- Chưa chạy trong Unity: luồng thật trên Android, bubble mẹo 1vs1.

### Phase 26 — Tập tính theo DNA + não, thang đo hệ nhiều yếu tố (nhánh claude/element-habits, off claude/phase1-v2, Dec 12, 2026)
- Dat: "tùy tập tính nữa, sống về đêm thì cộng điểm ra bóng tối, ánh sáng ngược lại, thích tắm thì cộng thêm hệ nước... làm thang đo nhiều yếu tố hơn, tiến hóa không cần giải thích, chỉ nêu đặc điểm của hệ đó".
- `Pet/Evolution/ElementScale.cs`: `ElementScale` (50% cách tập + 25% tập tính + 25% bé muốn), `ElementLedger` (`PetGrowth.Lived`, điểm đã sống, trần 12 / hệ / ngày tuổi, thôi ghi từ Adult), `ElementDesire` (`RecallData.Desire`, 5 số tổng 1). `EvolutionRules.FormFor` dùng thang đo; `DecideForm` = chỉ phần cách tập. Mặc định đã chọn: bỏ bê chỉ cộng thêm Bóng Tối (không ép), Thép có nguồn riêng (tập đều tay × 1,4 + sống nề nếp) thay mốc 32%, phần não cố định 25%, điều bé muốn chỉ lộ qua tập tính + nhật ký.
- Nguồn điểm tập tính: `EvolutionService` (thức 21h–5h → Bóng Tối 1,5 / giờ, 7h–17h → Ánh Sáng 0,6 / giờ, chỉ lúc app mở); `InstinctService.Lived` (tắm mà thích, mưa mà thích, vuốt mà thích, chơi, thắng trận, tự làm việc theo hệ).
- 4 việc tự làm mới (`PetDrive` 10–13): Prowl (đêm rình), Sunbathe (phơi nắng), Spar (cào cọc ở sân tập, không cộng điểm tập Sức mạnh), Patrol (đi một vòng canh vườn); ra hồ cũng theo điều bé muốn hệ Nước. Có câu nói, câu nhật ký, câu thói quen.
- LLM: lời hỏi "tự giới thiệu" thêm "Mơ thấy: 1–5" khi bé chưa Adult (`MindReply.Dream`), BrainService đẩy điều bé muốn + ghi "Đêm qua mình mơ thấy ..." vào nhật ký. Không có LLM: luật tự ghi giấc mơ khi điều bé muốn nổi trội (≥ 26%).
- `FormSkills.UnlockText`: lên Child bỏ câu "đang nghiêng về hệ ..."; lên Adult thêm đặc điểm hệ (`ElementScale.Traits`). Bảng DEV có dòng "Thang hệ".
- 848 test qua (thêm 13); compile check Editor / Android / iOS / RELEASE_CHECK / NetStandard + máy chủ qua. Chưa chạy trong Unity.

### Bảng DEV gọn về Phase 1 + ô báo lỗi + màn hình luôn sáng (nhánh claude/element-habits, Dec 13, 2026)

- Dat: "Làm lại giao diện dev chỉ giữ phase 1 thôi cho dễ dùng... phần ô console hiện lỗi cũng làm dễ nhìn hơn" + "giữ màn hình sáng khi đang chơi".
- `DebugOverlay`: 5 tab (Bé / Lớn / Vườn / Săn / Máy), nền tối đặc, tránh tai thỏ. Mục của tính năng gác chỉ hiện khi cờ `Features` tương ứng bật (Phase 2-3 tự có lại). Bỏ công tắc vườn khối / thú tạm / thân da liền / model ngoài / "tính năng gác lại"; `GardenDevPrefs.Load` luôn về Phase 1 và xóa giá trị cũ.
- `ErrorConsole` mới (chỉ bản dev): bắt lỗi từ lúc mở app, tắt ô console mặc định của Unity, nút đỏ LỖI (n), bảng chữ to, gom lỗi trùng, nút Sao chép báo cáo.
- `GameBootstrap`: `Screen.sleepTimeout = NeverSleep` lúc chơi, `SystemSetting` khi ẩn app.
- Chưa chạy thử trong Unity thật (container không có Unity): compile check 3 chế độ (Editor, Dev Android, Release) đạt, LogicTests 862/862.

### Lông bẩn / lông ướt + bé phản ứng mưa, nắng (nhánh claude/element-habits, Dec 13, 2026)
- Dat: "dơ thì thấy rõ lông bị dơ, mưa thì thấy lông ướt, mới tắm xong cũng ướt. Mưa thì tìm chỗ trú hoặc chơi dưới mưa tùy vào brain... Nắng thì cũng vậy, tìm chỗ râm nằm hoặc chơi ngoài nắng tùy vào brain".
- Shader `ModelSkin` (model Hunyuan): `_Dirt` (bùn bám từ bàn chân + bụng leo dần lên theo độ bẩn, vệt bùn bắn, lông xỉn bụi, chỗ bùn lì), `_RainWet` (ướt từ trên xuống, lông bết túm, giọt nước lấp lánh); lông ướt tắm / mưa đều sẫm + bết + bóng. Vết cố định trên thân nhờ "tọa độ nghỉ" UV3 do `Editor/PetModelPostprocessor` nướng lúc import model trong `Resources/Pets/Species/` (model cũ chưa nướng: dùng vị trí đỉnh). `CreatureSkin` thêm `_RainWet`. `SpeciesAvatar` đặt `_Dirt` / `_RainWet` (vật liệu khác vẫn pha màu đều như cũ). Ảnh xem trước (dựng lại phép tính shader bằng Blender + numpy): `/mnt/project-files/pawai/previews/long_ban_uot.jpg`.
- `PetWetness` thêm kênh mưa (`InRain`, `Rain`, `Any`, `DryRate`): ngoài mưa ướt sũng sau ~25 giây mưa rào, dưới tán cây chậm, trong nhà ngủ không ướt; khô hẳn ~150 giây (nắng gắt ~1 phút, râm / trời mưa chậm). `PondBathView.Weather` (GardenScene nối `WeatherService` + `WeatherComfort.Cover`): nhỏ giọt, trú xong / tạnh mưa thì chốc chốc lắc mình rũ nước.
- Bộ não (`WeatherComfort`, C# thuần): mưa thì tính xác suất ra chơi theo mê nước, ham chơi, hiếu động, tò mò, tính cách, đã quen mê mưa, nghiêng hệ Nước, tâm trạng; trừ khi lười, ưa sạch, mệt, ốm, mưa rào to, đã ướt sũng. Trú: nhà ngủ (sợ ướt / nhà gần) hoặc gốc cây gần. Nắng gắt (`WeatherService.SunHeat`, giữa trưa trời quang ≥ 0,55): tìm bóng cây (nghiêng Bóng tối, cú đêm, mệt), nằm phơi (nghiêng Ánh sáng, dậy sớm, đang ướt hong lông) hoặc chạy nhảy (hiếu động, còn sức). Giữ lựa chọn 6 / 10 phút. `PetDrive` mới: RainPlay (Nước), Shade (Bóng tối), SunPlay (Ánh sáng); điểm tập tính thời tiết tối đa 1 lần / 30 phút / việc. `GardenInstinct` đổi dáng khi đứng lâu (`InstinctChoice.Poses`).
- 874 test qua (thêm 13 trong `WeatherReactionTests`); compile check Unity qua. Chưa chạy trong Unity: cần reimport model mèo để nướng UV3.

### Soát bộ chiêu Mèo 5 hệ (nhánh claude/cat-skills-audit, Dec 16, 2026)
- Soát Săn quái + 1vs1 (cùng `HuntSkills`): cả 5 hệ Lửa / Nước / Sáng / Thép / Bóng tối của Mèo đã đủ khiên hệ (Teen), 2 chiêu hệ khác tên khác hình (Child / Adult), Tuyệt chiêu 2 cấp (Adult / Ultimate); 15 hình riêng của Mèo (`MoveStyle`, `MoveFxCat`) đều được nối ở cả săn (`HuntFx`) và 1vs1 (`DuelFx`), khiên theo loài × hệ (`MoveFxGuard`). Đòn tự đánh luôn cận chiến (chỉ lao tới rồi cào, không còn đạn tự bắn); chỉ chiêu mới đánh xa.
- Chỗ chưa đạt "mạnh": Mèo Sáng khi săn yếu hẳn ở trùm 1-6 / 2-6 (tay vụng thắng 27% / 40%, tay khá 60% / 62%; hệ khác 75–100%), Tuyệt chiêu Thép sức mỗi đòn chỉ bằng chiêu Vồ Thiết Trảo.
- Chỉnh: tia Vuốt Sao Băng (chiêu Sáng cấp 1) khi săn 2,3 → 3,2; Cào Chớp ×1,25 → ×1,4; Thiết Miêu Bất Hoại 3,4 → 3,8 (Kim Cương Bất Hoại 3,8 → 4,25). `DuelConfig` chia ngược đúng tỉ lệ (MeleeMul / SkillMul Sáng, UltimateMul Thép) nên 1vs1 + Leo tháp y hệt (Tools/DuelBalance ra đúng số cũ). Sau chỉnh Mèo Sáng: trùm 1-6 thắng 50 / 82 / 100%, 2-6 thắng 70 / 90 / 97%.
- Test: thêm 5 `CatKitTests` (đủ khiên / 2 chiêu / Tuyệt chiêu, 15 hình không trùng, đòn thường không với tới quái ở xa, Mèo Sáng thắng trùm sớm, tăng Sáng bị triệt tiêu ở 1vs1). Chưa xem trong Unity.

### Phase 27 — Brain riêng cho từng bé, mốc 1: nền não v2 (nhánh claude/element-habits, Dec 15, 2026)
- Dat (15/12): Brain là tính năng chính của PawAI. Bé sơ sinh theo loài, học từ cách chủ chăm (việc gì, giờ nào), cách chủ đánh, môi trường; dùng để nói chuyện (chỉ qua Brain, bỏ câu mẫu), mong muốn, nhật ký, tự đánh. Mỗi bé 1 não, bé mất thì bé mới có não sơ sinh. Plan 7 mốc: claude.ai/artifact/EfaDWPj94yQHGPtVdP1v3m. 6 điểm Dat chốt: chỉ LLM nói (không LLM thì kêu tiếng mèo dễ thương), có chat chủ ↔ bé, nút Auto mờ + tiến trình, thói quen phai 3-5 ngày, lưu trên máy (sao lưu não lên mây để sau), không có màn "bé học được gì" mà bé tự nói từ thói quen.
- Mốc 1 (`Pet/Brain/OwnerModel.cs` mới + `Brain.cs`): `BrainData` thêm `Version` (2), `Species`, `Owner` (lịch của chủ: 8 việc × 48 ô nửa giờ, phai nửa đời 60 giờ, chủ đổi giờ thì 3-5 ngày bé đổi theo, 3 ngày liền đúng giờ là "chắc"), `Days` (nhật ký 7 ngày: việc chủ làm, mưa / nắng / đêm, trận săn, bỏ bê), `Hunt` (chỗ giữ cách chủ dạy đánh khi săn, mốc 3 ghi), `Trust`, `SelfReliance`. `SpeciesMind` = não sơ sinh theo loài (Mèo: tò mò + lười + ham ăn hơn, ít bám, tin chủ 0,3, cần 10 trận để học đánh, giọng "cat"); loài khác dùng bộ chung.
- Não cũ tự nâng cấp: giữ tính nết + ký ức, giờ ghé / giờ cho ăn trong bảng 24 giờ cũ chuyển sang lịch mới, độ tin theo số ngày đã gặp chủ. Trần 64 KB / não (`BrainRules.Trim`, `PetService.Save` đo 10 phút / lần): não đầy đủ ~ dưới trần, file sửa tay thì cắt câu nghĩ sẵn trước, ký ức sau cùng. Save v13. Lưu trên máy như cũ; bản sao cả file game lên máy chủ (`PUT /v1/save`) giữ nguyên, không làm sao lưu não riêng.
- Test: 891 test logic (thêm 8 `BrainV2Tests`) + 10 test máy chủ qua; compile check Editor / RELEASE_CHECK / Android + AI / iOS + AI + NetStandard qua. Mốc này chỉ thêm dữ liệu + luật, chưa đổi gì người chơi thấy.
- Mốc 2 · bé học lịch của chủ + tự nhắc: `BrainService.Owner` ghi mỗi việc chủ làm (cho ăn, tắm, vuốt, chơi, cho ngủ, ghé vườn, thắng màn săn) vào lịch + nhật ký 7 ngày; mỗi giờ ghi mưa / nắng gắt / đêm. Chủ làm đúng giờ bé chờ (±45 phút) thì bé tin thêm; quá giờ quen 90 phút mà chủ không làm thì bé tính chờ hụt (bớt tin, nhớ "chờ mãi không thấy bạn", 1 lần / ngày). Vắng mỗi ngày bé tự lập thêm 0,06 (tối đa 4 ngày / lần), ngày chủ mở app mà không chăm gì +0,03, mỗi lần được chăm −0,012; tự lập ≥ 0,6 hoặc tin < 0,2 thì bé thôi trông chờ.
- Bé tự nhắc: 30 phút trước giờ quen đã chắc (cho ăn / tắm / chơi / cho ngủ), mỗi việc 1 lần / ngày, bé nói câu bộ não LLM nghĩ sẵn (lúc nói mới `RemindFeed` / `RemindBath` / `RemindPlay` / `RemindBed`, chỉ xin LLM viết khi thói quen đã chắc) + báo `PetExpects`; không có câu thì không nói chữ (mốc 4 cho bé kêu). `InstinctService.Expecting`: bé ra chòi ăn / ra hồ / ra trước mặt bạn ngồi chờ từ trước. LLM được biết "Bạn hay cho bé ăn lúc 7:00" + bé tin / tự lập thế nào.
- Test: 899 test logic (thêm 8 `OwnerScheduleTests`) + 10 test máy chủ qua; compile check 4 chế độ + NetStandard qua. Chưa chạy trong Unity.
- Mốc 3 · bé học cách chủ săn + nút Tự đánh (`Battle/HuntLearning.cs` mới, `Pet/Brain/HuntLearn.cs` mới): `HuntRecorder` xem chủ đánh, mỗi 0,25 giây ghi tình huống (yên / quái gần / vùng đỏ dưới chân / đạn bay tới / máu thấp / đông quái hoặc trùm) × việc chủ làm (đứng cho bé tự cào / xông / lùi / chạy ngang) + nút chủ bấm so với lúc nút sẵn sàng, quái chủ nhắm (gần nhất / yếu máu / mạnh nhất), khoảng cách chủ hay đứng, vùng đỏ chủ có né kịp không. Mỗi trận chủ tự đánh số cũ phai 0,85 (đổi cách đánh vài trận bé đổi theo).
- `HuntPilot` = bé tự đánh theo đúng `HuntStyle`, không phải AI game: chủ xông thì bé xông, chủ lùi thì bé lùi, chủ né vùng đỏ bao nhiêu phần thì bé né bấy nhiêu (không dạy né thì bé đứng chịu), bấm chiêu đúng tỉ lệ chủ hay bấm, phản xạ nhanh dần theo số trận dạy (0,45 → 0,15 giây); hiểu mục tiêu màn (hái quả, chặn quái phá tổ); không hủy nhát cào đang dở. Đo: chủ giỏi dạy 10 trận → bé thắng 5/8 màn thường, 6/8 màn hái quả; chủ yếu dạy → 1/8; bé chưa dạy → 0/8.
- Nút "Tự đánh" góc trái dưới màn săn: chưa đủ thì xám + ổ khóa + "Tự đánh 3/10" + thanh tiến độ, bấm thì nhắc "tự đánh thêm N trận nữa"; đủ 10 trận (mèo) thì bật / tắt được; đang tự đánh mà chủ kéo cần hoặc bấm chiêu = lấy lại tay. Trận tính là dạy khi chủ tự đánh ≥ 15 giây (hoặc thắng) và lâu hơn bé tự đánh; thẻ kết quả ghi "Bé học thêm 1 trận (x/10)" / "đã học đủ". Sự kiện mới `HuntFinished` (thắng / thua, tự đánh, dạy, vừa mở khóa): bộ não ghi nhật ký ngày (trận, thắng, trận tự đánh), nhớ ngày học xong + lần đầu tự săn thắng; LLM được biết "Bé đang học bạn đi săn (4/10 trận): bạn hay xông sát vào quái, né vùng đỏ khoảng 70%".
- Test: 915 test logic (thêm 16 `HuntLearnTests`) + 10 test máy chủ qua; compile check 4 chế độ + NetStandard qua. Chưa chạy trong Unity.
- Mốc 4 · bỏ hết câu mẫu, chưa có LLM thì bé chỉ kêu (`Pet/Brain/PetVoice.cs` mới, `Pet/View/PetVoicePlayer.cs` mới): mọi lời bé đi qua một kênh `PetLine` (chữ + cảm xúc). Chữ chỉ đến từ câu bộ não LLM viết sẵn; không có thì bé kêu tiếng loài theo 9 cảm xúc (nói, chào, vui, hỏi, buồn, buồn ngủ, dễ chịu, ngạc nhiên, càu nhàu) và hiện bong bóng ký hiệu ngắn (♪ ♥ ? … z z ~ !). Bỏ câu mẫu ở `ChatterService` (viết lại), chào khi quay lại, lời nhắc giờ quen, mong muốn đầu ngày, phản ứng bản năng, tâm trạng, tập tính, tắm, lệnh chưa thuộc. Cue mới `Missed` cho LLM viết câu chào sau mấy ngày vắng.
- Tiếng mèo làm lại bằng mô phỏng thanh quản (nguồn hài âm + 3 formant + mũi, mở miệng "m-i-a-o", rung giọng, hơi thở): meo, trill, chirp, meo? (lên giọng), meo buồn (xuống giọng), ngáp, mrr, mew nhỏ, càu nhàu, và tiếng gừ gừ hít-thở nối vòng. Bé con kêu cao hơn bé lớn. Mọi chỗ trước dùng tiếng Happy / Giggle / Cry / Yawn cho bé giờ đi qua `PetVoicePlayer`.
- Test: 921 test logic (thêm `PetVoiceTests`, viết lại `ChatterTests`) + 10 test máy chủ qua; compile check 4 chế độ + NetStandard qua. Chưa nghe thử trong Unity.
- Mốc 5 · chủ chat với bé (`Pet/Brain/OwnerChat.cs` mới): nút Chat ở vườn mở ô chat (bong bóng, không chặn bé), chủ gõ tự do. Luật `ChatRules` đọc ý chính (chào, khen, thương, mắng, hỏi, tạm biệt, giới thiệu tên, lệnh lại đây / ăn / ngủ / chơi / tắm; có dấu hay không dấu đều hiểu) và đếm bé đã nghe bao nhiêu lần: bé sơ sinh nghe ngơ ngác, nghe đủ (mèo 3 lần, giọng khen / mắng 2 lần) thì hiểu tên mình, lệnh; chủ tự giới thiệu thì bé nhớ tên chủ ngay. Bé kêu phản ứng ngay; có LLM thì vài giây sau bé nói câu trả lời do LLM viết từ hồ sơ não (tính nết, ký ức, thói quen, tên chủ) + 8 câu chat gần nhất + ý bé hiểu (`MindKind.Chat`, lượt riêng 40 câu / ngày, nhường việc nghĩ ngầm). Khen / thương / mắng đổi lòng tin + tính bám chủ chút ít (chỉ 6 câu đầu mỗi ngày). Bé đã hiểu "lại đây" (hoặc nhận ra tên khi được gọi) thì chạy lại chỗ chủ. Câu chủ nói trong ngày vào lần ngẫm lại ban đêm thành ký ức. LLM không fine-tune theo bé: não + đoạn chat được đưa vào lời nhắc mỗi lần.
- Test: 937 test logic (thêm `OwnerChatTests` 16 test) + 10 test máy chủ qua; compile check 4 chế độ + NetStandard qua. Chưa thử ô chat trong Unity.
- Mốc 6 · mong muốn + nhật ký từ não (`Pet/Brain/WishMind.cs` mới): bé mong gì do não quyết = tính nết hiện tại × thói quen của chủ quanh giờ này (chủ hay chơi lúc 20:00 thì 20:00 bé hay đòi chơi, tối đa ×2) × điều bé đã học (chủ hay chiều thì đòi tiếp, hay để chờ hụt thì bớt đòi, quen tự lo; chuyện cũ phai dần) × trời (mưa muốn rúc vào lòng / ngủ, ngại ra ngoài; nắng muốn ra ngoài). Có LLM thì lúc nảy ra mong muốn bé tự xin bằng lời của mình kèm lý do não thấy (`MindKind.Wish`, chung lượt chat, chừa 10 câu cho chủ chat); mong muốn đã qua thì không xin nữa. Không có LLM thì chỉ kêu + mây mong muốn. Nhật ký: bỏ hết câu mẫu; chữ chỉ do LLM viết lúc ngẫm ban đêm (từ danh sách việc trong ngày + câu chủ nói). Chưa có LLM thì trang là tranh: các con dấu việc trong ngày (ăn, tắm, chơi, mưa, đi săn, chat...) + chữ ký dấu chân theo tâm trạng; vắng nhà thì trang "bé ngồi chờ".
- Test: 948 test logic (thêm `WishMindTests` 11 test, sửa test nhật ký theo con dấu) + 10 test máy chủ qua; compile check 4 chế độ + NetStandard qua. Chưa thử trong Unity.
- Mốc 7 · đo + chỉnh cho máy thật: thêm `MindBudget` (ngữ cảnh 2048 token, LlamaUnityLlm dùng chung hằng số) + test lời nhắc xấu nhất (bé già, nhớ đầy, chat dài nhất) của cả 8 loại việc phải vừa 85% ngữ cảnh. Đo ra chat cũ tới ~2200 token (tràn ngữ cảnh, và trên điện thoại đọc lời nhắc dài là bé trả lời chậm): chat + xin mong muốn giờ dùng hồ sơ gọn (tự giới thiệu 160 ký tự, 3 thói quen, 3 ký ức gần nhất, 6 dòng chat gần nhất mỗi dòng 100 ký tự, ý bé hiểu 200 ký tự) → chat ~1140, xin mong muốn ~840 token; danh sách việc trong ngày 1400 → 1000 ký tự (nhật ký ~1680). Bảng DEV có dòng "Tốc độ nghĩ": mỗi loại việc nghĩ bao nhiêu lần, trung bình / lâu nhất bao nhiêu giây, hỏng mấy lần (đo thật trên máy, trong phiên chơi). Test chơi 1 tháng (ngày nào cũng chat hết lượt): không vượt 40 lượt chat / ngày, não còn ~14 KB (trần 64 KB).
- Test: 957 test logic (thêm `MindBudgetTests` 9 test) + 10 test máy chủ qua; compile check 4 chế độ + NetStandard qua. Số đo tốc độ trên điện thoại thật cần chạy bản build.
- Mốc 8 · soát lại: bỏ 7 câu hô trận viết sẵn (chiến thuật luật tính giờ không có câu hô; bé chỉ hô câu LLM viết, đúng ý "không câu mẫu"); thẻ não trong sổ tay ẩn hẳn kể cả khi mở lại sổ tay đầy đủ (không có màn "bé học được gì"). Soát lại: không còn câu bé nói viết sẵn trong code (cảm xúc bé ghi trong ngày chỉ là dữ liệu đưa cho LLM viết nhật ký, không hiện thành lời).
- Test: 957 test logic + 10 test máy chủ qua; compile check 4 chế độ + NetStandard qua. Cần thử trên máy: nhập lại model + build Android, xem bảng DEV "Tốc độ nghĩ".

- **Brain thêm 1 — bé đón bạn quay lại theo độ tin** (Dec 15): vắng từ 8 giờ (tính từ lúc bạn rời app) thì bé đón theo độ tin + tính nết: tin bạn thì mừng quýnh chạy ào ra lăn lộn vẫy đuôi; bé bám bạn mà bị bỏ lâu (≥1 ngày) thì dỗi, quay lưng liếm lông, gọi không thèm lại cho tới khi bạn vuốt / cho ăn / khen (hoặc dỗi chán vài phút tự lại gần); chưa tin / đang giận / bé dè dặt thì rụt rè đứng xa nhìn rồi nhích lại từng chút. Lời đón do LLM viết qua kênh mới `MindKind.Say` (chuyện lúc này → 1 câu ngắn, ~300 token, chung hạn chat 40 câu/ngày); không có LLM thì bé chỉ kêu đúng tâm trạng. Bé nhớ lần đón vào ký ức. Test: `WelcomeTests`.

- **Brain thêm 2 — bé tự kể chuyện cũ + kể giấc mơ** (Dec 15): lúc bạn ở vườn, thỉnh thoảng (cách nhau ≥50 phút, ≤3 chuyện/ngày, bé thức) bé chợt nhớ 1 ký ức từ hôm qua trở về trước và kể; ký ức hợp lúc này được ưu tiên (đang mưa thì nhớ chuyện mưa, tối thì chuyện đêm), chuyện đã kể thì 4 hôm sau mới kể lại. Sáng ra (5–12 giờ) bé kể giấc mơ đêm qua (giấc mơ LLM chọn lúc ngẫm lại ngày, chỉ tả hình ảnh, không nêu hệ). Lời do LLM viết qua `MindKind.Say` (~850 token); không có LLM thì bé không kể. Test: `ReminisceTests`.

- **Brain thêm 3 — chỗ + trò yêu thích bé tự chọn** (Dec 15): mỗi lần bé vui (được vuốt ve, chơi với bạn, tự chơi, được ăn món khoái, được khen) não ghi chỗ bé đang đứng; vui vài lần ở cùng 1 chỗ thì bé chọn đó làm chỗ yêu thích (gọi theo khu gần: bờ hồ, chòi ăn, ổ ngủ, gốc cây, bãi cỏ), lâu không vui ở đó thì nhạt dần. Rảnh là bé hay tự ra chỗ đó nằm lăn, mỗi ngày 1 lần nói vì sao thích (LLM viết). Trò chơi bé vui nhiều lần nhất thành trò mê nhất: mê bóng thì hay tự lăn bóng chơi / lao theo bóng, mê đuổi bướm thì bướm hay bay xuống trêu bé; lúc nhận ra bé nói ra 1 lần (LLM) + nhớ vào ký ức. Chỗ + trò yêu thích vào phần "bé thích" của mọi lời nhắc LLM. Test: `FavoriteTests`.

- **Brain thêm 4 — tính nết lớn theo cách bạn đối xử** (Dec 15): khen (bé đã hiểu lời khen) thì bé dạn dĩ hơn; mắng thì bé rụt rè hơn và bớt ham chơi; chơi với bé (không tính bé tự chơi) thì bé ham chơi hơn, bớt lười. Đổi chậm, có trần mỗi ngày (khen / mắng cả ngày cũng chỉ đổi chút). Bé bạo dạn: gọi là chạy ào tới sát bạn, kêu vui; bé nhút nhát: lại gần dè dặt, ngồi cách xa, và bạn đi vắng về thì rụt rè (trừ khi rất tin bạn). Lúc 1 tính đổi hẳn sang mức mới ("rụt rè" → "hơi dạn dĩ"...) bé nhớ vào ký ức và lúc rảnh nói với bạn mình đã đổi khác vì sao (LLM viết). Test: `TreatmentTests`.

- Brain thêm 5 (15/12): ô chat có hàng gợi ý cuộn ngang: gọi tên bé ("Mi ơi", tên dài gọi chữ đầu), "Lại đây", "Ngồi xuống", tiếng kêu của loài ("Meo meo"), "Ngoan quá", "Chơi nhé". Chạm là gửi như gõ, bé học y như vậy. Lệnh mới "ngồi xuống" (bé hiểu rồi thì ngồi ngay tại chỗ nhìn bạn); chủ kêu giống tiếng bé thì bé kêu đáp lại, quen nhanh như giọng điệu. Test: ChatSuggestionTests. Ô chat giữ 120 ký tự, có dòng đếm "Còn N ký tự" (còn ≤20 thì đổi màu hồng).
- Model AI do game tự chọn theo RAM máy (15/12, Dat): từ 3,5 GB dùng Qwen 3.5 0.8B (~550 MB), 3 đến 3,5 GB dùng Qwen 2.5 0.5B (~400 MB), dưới 3 GB không tải (bé chỉ kêu). Bỏ nút "Đổi sang..." ở hòm thư; mở game thì xóa file model khác nếu còn (máy chỉ giữ 1 model).

- **16/12/2026 — Vườn làm lại (GDD G54)** (Dat: "Làm lại vườn, Bố trí và cách sắp xếp…", chốt sơ đồ + "tưới nước bằng lá sen"):
  - Bố trí mới: chòi ngủ cạnh nhà gỗ, ghế quay ra ao sen, cổng Đi dạo / Săn quái góc phải dưới, sân tập + đấu trường phía trên (sảnh Tập luyện, 1vs1, Leo tháp), vườn rau trước bên trái, góc cát sau bên trái.
  - Cây cong theo cơn gió + lá xào xạc, 6 bụi cỏ bé trốn được, 3 luống đất cong, gieo hạt + mầm nhú, sâu, bé tưới bằng lá sen múc ở ao, bé bắt sâu, bé đi vệ sinh (học góc cát ~1 tuần, mèo cào cát lấp, bạn dọn / cào).
  - Các việc mới vào não bé (`PetDeed` → `InstinctService.OnDeed`).
  - Test: `GardenLifeTests`. Chưa thử trong Unity: dáng cây cong, tiếng lá, bé chui bụi, lá sen trên miệng bé, đường bé đi từ ao tới luống, va chạm chạm bụi / góc cát với chạm mặt đất. Thử nhanh: DEV ▸ tập tính: Trốn bụi, Tưới rau, Thả sâu, Buồn đi ngay, Đã quen góc cát.

### Cân bằng săn quái hệ Nước + hướng dẫn lần đầu vào săn (nhánh claude/hunt-balance-water, Dec 16, 2026)
- Đo `Tools/HuntBalance` (bé Mèo, 40 lần / màn, 3 mức tay nghề): Nước thắng Elite 3-4 còn 94–99% máu, trùm 3-6 còn 85–95%, trùm 2-6 còn 53–74%; hệ khác 50–80%. Nguyên nhân: Màn nước (khiên 25% + hồi 8%) và Sóng thần (hồi 15–20%, bán kính 5,5 m gần phủ bãi 6 m).
- Chỉnh bằng hệ số theo hệ chỉ cho chế độ săn (`HuntConfig.GuardShieldMul` ... áp trong `HuntSimulation.TuneForHunt`; bộ chiêu gốc `HuntSkills` dùng chung với 1vs1 / Leo tháp nên không sửa, PvP không đổi): Màn nước khiên 18% + hồi 3%; Sóng thần bán kính ~4,2 m, hồi ~7% (cấp 2: 9%); Vòi nước sức ×0,93; chiêu hệ Nước làm chậm 2 giây (từ 3). Sau chỉnh: 2-6 còn 45–75%, 3-4 còn 86–96% (Đá Rêu sợ Nước, giữ khắc hệ), 3-6 còn 68–86%, ngang Thép / Bóng tối.
- Hướng dẫn lần đầu vào săn (`Battle/HuntTutorial.cs` mới): thay thẻ cách chơi chặn màn bằng bong bóng vàng "Mẹo" (HuntHud.Tip), trận vẫn chạy: kéo để chạy → thả tay bé tự đánh → vùng đỏ thì chạy ra → nút Vồ sáng vàng → nút chiêu hệ (Baby bỏ bước này). Mỗi bước xong khi bạn làm đúng việc đó (hiện ít nhất 1,6 giây), không làm thì 9 giây tự qua. Xong hết mới đánh dấu đã xem; bỏ giữa trận thì lần sau hiện lại.
- Test: thêm 4 `HuntTutorialTests` (có test Nước không vượt hệ mạnh nhất còn lại quá 0,05 máu ở 2-6 / 3-4 / 3-6; bản cũ 0,82 so với 0,74 thì trượt). Chưa chạy trong Unity (bong bóng Mẹo chưa xem tận mắt).


### Bữa ăn từ từ + menu + khát nước (nhánh claude/feeding-experience, off claude/element-habits, Dec 16, 2026)
- Dat: "kéo thả trái táo hoặc chọn từ giỏ đồ cho bé ăn nhanh quá và ko có trải nghiệm, tôi cần bé ăn từ từ, và menu đa dạng hơn... ăn vung vãi hoặc ăn từ tốn tuỳ tính cách háu ăn... bé khát nước thì đến bờ hồ uống nước". Chi tiết số: GDD G56.
- **Khay chòi ăn có menu:** chạm khay = bong bóng chọn Hạt / Cá / Táo / Sữa (kèm câu tả cách ăn của bé + bé có khát không); kéo khay = cầm tô ra thả xuống đất cạnh bé. Bé ốm chỉ có cháo. Không còn "táo bay vào miệng": mọi bữa (khay, giỏ quả, hộp món, túi bánh cối xay) đặt tô / đĩa / chén xuống đất, bé chạy tới đứng trước và ăn từng miếng, món vơi dần (hạt vơi từng lớp, cá gặm từ đuôi còn xương, táo cắt 4 miếng còn lõi, sữa hạ dần + gợn vòng mỗi lần liếm).
- **Cách ăn theo tính:** háu ăn (não + tính cách DNA + đói) → ăn vội: nhanh, rúc mặt lắc đầu, vụn / giọt văng ra cỏ, liếm sạch đẩy tô, mép dính ria sữa; từ tốn: chậm, ngẩng nhai nhìn quanh, xong rửa mặt bằng chân; vừa ở giữa. 6 cử chỉ mới cho thú 4 chân (`PetEmote.Crunch / Gnaw / Nibble / Lap / Gobble / WashFace` trong `QuadMotion`), 2 tiếng mới (`SoundId.Crunch`, `SoundId.Lap`).
- **Khát nước:** tăng theo giờ (nắng nhanh, ngủ chậm), hạt / cá làm khát, sữa / táo đỡ khát. Khát thì bé tự ra bờ hồ / suối gần nhất liếm nước (tập tính `HabitKind.Drink`, việc gấp sau đi vệ sinh trong `GardenChores`).
- Bị gọi đi giữa bữa: phần thừa nằm lại 60 giây, bé rảnh tự quay lại ăn nốt.
- Code: `Core/MealData.cs`, `Garden/Meals.cs` (món, kế hoạch bữa), `Garden/MealService.cs` (cách ăn, khát, cho ăn theo món), `CareActionService.FeedMenu`, `PetBrain.OnFed(seconds)`, `Garden/View/MealView.cs` (tô / đĩa / chén + món dựng tạm bằng khối, vụn rơi), `Garden/View/PetController.Meal.cs` (bé tới tô, ăn từng nhịp, phần thừa, ria sữa), `Garden/View/GardenHabits.Drink.cs`, `GardenInputRouter` (khay: menu + kéo tô), `FarmView` (giỏ quả / hộp món), bảng DEV (Khát ngay, Hết khát, Đói, ép cách ăn).
- **File lưu bản 15** (`PetData.Meals`; file bản 14 đọc ra chưa khát).
- Model cần gen trên Hunyuan (tô, hạt, đĩa, cá, táo cắt, chén sữa, bánh, khay menu): `Docs/MEAL_MODELS_TODO.md`. Chưa khai báo ô trong `PropCatalog` để tránh đụng phiên đang sửa model slots.
- Không đụng: code / shader mắt, `WalkCritters`, `PropCatalog`.
- Test: 1199 test logic (thêm `MealTests` 10 bài) + 10 test máy chủ qua; compile check Editor / bản phát hành / Android + thông báo + AI / iOS + thông báo + AI + NetStandard 2.1 qua.
- Chưa thử trong Unity: dáng 6 cử chỉ ăn trên mèo thật (độ cúi đầu có chạm tới tô không — chỉnh khoảng đứng ở `PetController.Approach`), cỡ tô / đĩa so với mèo, vụn rơi, ria sữa bám đúng mép, bé đứng bờ hồ liếm nước có chạm mặt nước không.

## Quyết định đã chốt

- Engine: **Unity 6.3 LTS**, URP, C#. Logic là C# thuần (asmdef `noEngineReferences`).
- Model thú: **Gen 1** (dựng bằng script, dùng để build gameplay). **Gen 2** làm sau bằng tool đẹp hơn, thay qua `IPetAvatar` mà không sửa gameplay.
- Input: dùng Input Manager cũ (touch + chuột), bọc interface ở Phase 1.2.
- Thú trong game Phase 1.3: thân mượt kiểu thú bông (vertex color + viền sáng), chưa có lông. Lông shell làm ở Phase 6.
- Điện thoại dùng LOD1, PC / Editor dùng LOD0 (đổi được trong bảng DEV).
- Ốm mà chăm đủ thì bệnh dừng nặng thêm nhưng không tự khỏi; phải chăm kỹ hoặc uống thuốc (G4). Thuốc mua ở quầy hàng bằng Coin (Phase 5.1).
- Phụ kiện + trang trí không đổi chỉ số trận (PvP công bằng). Từ Phase 8.4 chúng giúp việc chăm bé (hao chậm 5–15%, túi bánh mỗi ngày) và bé dùng được (G20). Đồ trang trí có chỗ cố định, không cho tự kéo thả.
- Phase 5.1 làm trước Phase 4 (bạn chọn). Quầy hàng bán đồ dùng ngay, không có túi đồ. Ví nằm chung file lưu game (Phase 4.1 đồng bộ cùng hồ sơ người chơi).
- Quảng cáo đếm "ngày" theo `ITimeProvider`. Có máy chủ thì đó là giờ máy chủ (`ServerClock`), offline thì là giờ máy.
- Máy chủ riêng thay Firebase + Photon (bạn chốt). Firebase chỉ dùng FCM. Photon để dành khi đông người.
- PvP qua máy chủ: máy chủ chạy trận + quyết định kết quả; 2 máy chạy lại nét vuốt đã chốt. Thoát / mất mạng giữa trận = thua.
- Giai đoạn thử nghiệm: Coin / đồ / thú do máy tính (máy chủ chỉ sao lưu). Elo, kết quả PvP, Coin thắng PvP do máy chủ quyết định.
- Thú mất thì xóa khỏi file lưu (chỉ còn bia mộ + trứng). Công cụ test "Thú mới" vẫn giữ bia mộ cũ.
- Tiến hóa Gen 1 chỉ đổi dáng thân + màu lông / tỉ lệ (DNA trượt); không tự đổi kiểu tai / đuôi / sừng để tránh đổi model đột ngột.
- Trước Phase 3.2, điểm Sức mạnh chỉ có từ sân tập trong vườn. Phase 3.2 thêm điểm từ Mode Huấn luyện.
- Giả định GDD G1–G11: tạm dùng, bạn sửa khi cần.
- Bộ não AI (Phase 14): **LLM nhỏ chạy ngay trên máy** (bạn chốt, không dùng Claude API / máy chủ). Không fine-tune từng bé: mọi bé dùng chung 1 model, "bộ não riêng" là hồ sơ của từng bé gửi kèm mỗi lần nhờ. LLM không điều khiển trận theo thời gian thực: `AutoPilot` (luật + điều đã học) đánh, LLM chỉ nghĩ chiến thuật. Bé tự đánh chỉ ở đấu hình nộm (không PvP, không Huấn luyện), thắng được một nửa Coin.
- Vườn 3D (Phase 21): địa hình + mặt nước (hồ, suối, thác) luôn do code dựng (NavMesh, chỗ bé tắm, chỗ đặt đồ đều tính từ đó). Bạn thay đẹp bằng model ngoài cho **34 ô cảnh vật** (cây, bụi, đá, hoa, khóm cây thấp, rào, nhà) + ảnh vân trong `Resources/Garden/Textures`; không đặt tay món nào trong cảnh. Game xoay ngẫu nhiên mọi món (trừ nhà, rào) nên model phải đẹp mọi phía.

## Tiếp theo

- **Dat thử mèo cử động mới trong Unity (24/12, nhánh claude/main):**
  1. Pull, mở Unity: 12 model mèo nhập lại 1 lần (xương chân, trọng số da được sửa lúc nhập).
  2. **Ghi fps trước tiên** trên điện thoại tầm trung: vườn, trận tháp (2 mèo), săn. Tụt nhiều thì DEV ▸ **Lớp lông ▶** thử 5 hoặc 0 rồi báo lại số nào mượt.
  3. Cho bé đi vòng quanh cây, đá, ổ, sát tường: đầu, mông, đuôi có xuyên vào không. Chỗ nào xuyên thì chụp lại kèm tên khu.
  4. DEV ▸ **Kiểu nằm ▶** xem đủ 5 kiểu, **Kiểu nhảy ▶** đủ 5 kiểu, **Cào** bấm 3 lần xem 3 đường khác nhau.
  5. Vuốt cho bé quay qua lại liên tục, chạy rồi dừng gấp: chân có trượt, thân có giật không.
  6. Xem lông lúc gió mạnh, lúc tắm xong, và khi camera lại gần / ra xa (số lớp đổi có lộ không).
- **Dat thử mèo có DNA trong Unity (24/12, nhánh claude/main):**
  1. Pull, mở Unity: lần đầu nhập lại 12 model mèo + 24 ảnh vùng lông + biên dịch shader `ModelSkin`, hơi lâu. Mèo hồng tím thì gửi dòng lỗi shader trong Console.
  2. **Bé đang nuôi sẽ đổi màu** vì DNA giờ mới hiện ra (mã DNA và chỉ số không đổi).
  3. DEV ▸ **DNA ngẫu nhiên** bấm 10–20 lần, **Giống ▶** xem đủ 6 giống, **Trả DNA thật** để về bé cũ. Bé nào nhìn vẫn trắng trơn hoặc loang lổ thì chụp kèm mã DNA.
  4. DEV ▸ Phong cách: Dễ thương / Ngầu / Cả 2 / Theo cách nuôi. Xem ở Baby, Teen và 1–2 hệ Adult.
  5. Xem mắt lúc chớp, ngủ, vui, sợ: mắt vẽ đè có khớp chỗ, có hở viền mắt cũ không. Xem tai cụp và đuôi xù lúc bé chạy, nằm.
  6. Ghi fps ở vườn và trong trận tháp (2 mèo) trên máy tầm trung.
- **Dat thử Đi dạo mới trong Unity (23/12, nhánh claude/element-habits):**
  1. Pull, mở Unity, chạy **PawAI ▸ Setup Project** nếu chưa chạy từ lần làm vườn. Lần đầu nhập thêm ảnh lá `FoliageWild` + 3 model mới + 11 tiếng nên hơi lâu. Cảnh hồng tím thì gửi dòng lỗi shader trong Console.
  2. **Đi hết 1 chuyến ban ngày:** biển gỗ ▸ Đi dạo. Xem camera sau lưng bé, cỏ có hiện ra trễ hay nhấp nháy không, 2 nút ngã rẽ có tên lối.
  3. **Chốn nhỏ:** bé dừng lại đánh hơi thì bấm "Theo …". Chuyến đầu tiên không bấm gì bé cũng tự dẫn vào. Thử việc ở từng chốn, xem có khó hiểu hay chán không. Chạm bé ở mỏm đá để nghe thung lũng vọng lại.
  4. **Chạm cảnh trên đường:** nước, cây, bụi hoa, cỏ; tối thì chạm vài ngôi sao cho nối thành chòm.
  5. **Buổi tối (20–21h, DEV ▸ Vườn ▸ Giờ vườn):** sao, trăng, đèn đường, xóm nhà lên đèn nhìn từ mỏm đá. Chỗ nào tối quá không thấy bé thì chụp lại.
  6. **Trời mưa (DEV ▸ Mưa rào rồi vào đi dạo):** bé ngậm lá sen che đầu. Xem lá có che mắt, đâm vào mặt bé không, thử ở bé Baby và bé lớn vì đầu to nhỏ khác nhau.
  7. **Ghi fps trên máy tầm trung** ở hầm anh đào (ngay đầu đường, nặng nhất), khúc suối và ao sen. Đi 3–4 chuyến liền xen vài trận đánh, xem máy có chậm dần hay văng game không.
  8. Nhật ký của bé ▸ thẻ **Đi dạo**: chốn đã tìm, chốn ??? kèm gợi ý. Về nhà bưu thiếp có ghi tên chốn.
- **Dat thử sân 1vs1 mới + vòm hồng trong Unity (23/12, nhánh claude/element-habits):**
  1. **Vào sân 1vs1 lần đầu:** cổng đấu trường ▸ Đấu tập với bot. Xem có khựng lúc vào trận không; sân hồng tím thì gửi dòng lỗi shader trong Console.
  2. **Ba buổi:** DEV ▸ Vườn ▸ Giờ vườn đặt 9h, 17h, 20h rồi vào trận. Sới, 2 bé và số máu phải nhìn rõ ở cả ba, chỗ nào chói hay tối thì chụp lại kèm giờ.
  3. **Trống đếm 3 · 2 · 1:** tiếng trống có khớp số không, to hay nhỏ quá.
  4. **Kết trận:** thắng (bé nhảy về trước cổng, pháo hoa), thua (đối thủ đứng cạnh, không giẫm lên bé), hòa nếu gặp. Thẻ kết quả có che mất bé không.
  5. **Vòm hồng:** chạm ghế ven hồ, bé phải chui qua vòm mà không kẹt chân vòm. Chạm phần hoa thì bướm bay ra; chạm khoảng trống giữa vòm phải trúng ghế / ụ đào / đất phía sau.
  6. Ghi fps trong trận 1vs1 và ở chỗ vòm hồng trên máy tầm trung.
- **Dat thử vườn mới trong Unity (23/12, nhánh claude/element-habits):**
  1. Pull, mở Unity, chạy menu **PawAI ▸ Setup Project** (bật màu Linear, khử răng cưa 4×, bóng mềm). Lần đầu nhập lại ảnh + biên dịch shader mới nên lâu. Vườn hồng tím hoặc thành khối cũ thì gửi dòng lỗi shader trong Console.
  2. **Nhìn chung:** DEV ▸ Vườn ▸ Giờ vườn, xem 6h, 9h, 17h, 20h. Kéo ra xa nhất rồi lại gần nhất. Chỗ nào chói, tối, lệch màu thì chụp lại kèm giờ.
  3. **Đường đi của bé:** chạm bên kia suối cho bé qua cầu gỗ; chạm quanh hồ, ghế, đèn đá, đèn bão, kệ củi, chậu hoa. Bé không đi xuyên đồ, không kẹt, chân bám ván cầu.
  4. **Tán cây:** cho bé chạy ra sau cây, lá trước mặt bé phải thưa ra để thấy bé.
  5. **Thú hoang:** cá koi lại gần khi bé ngồi yên bên bờ; vịt mẹ dắt con; chim đậu rào (bé tới gần thì bay); thỏ, nai ra ăn khoảng 6–9h và 16–18h30.
  6. **Đêm + sáng sớm:** 20h cửa sổ nhà, đèn bão, đèn đá sáng và in bóng xuống hồ, đom đóm; 6h sương trôi trên hồ, khói bếp.
  7. **Mưa:** DEV ▸ Mưa rào, đất và đồ gỗ sẫm ướt, vũng nước soi trời.
  8. **Luống rau:** gieo cả 4 loại, tưới (đất sẫm dần), Chín hết. Cây có xuyên đất không, luống khô / ướt phân biệt được từ xa không.
  9. **Đồ vật mới:** góc cát, gốc cây có sổ, ụ đào kho báu (rương bật nắp), quả bóng, tô cháo khi bé ốm, đĩa pate, hình nộm có khăn quàng. Cối xay và lồng đèn chỉ hiện khi đã có; ghế và vòm hồng vườn nào cũng có.
  10. **Đi dạo và Săn quái chương 1–3:** cảnh đổi theo vườn mới, đi hết 1 vòng xem có chỗ nào đất hở, cây lơ lửng.
  11. **Máy tầm trung:** ghi fps ở góc mặc định và góc xa nhất, cộng dòng Console "Cảnh vườn 3D dựng xong trong … ms". DEV ▸ Máy ▸ Độ nét cảnh: thử Nét / Vừa / Nhẹ, để lại Tự.
- **Dat thử Leo tháp mới trong Unity (22/12, nhánh claude/element-habits):**
  1. Pull, mở Unity: lần đầu nhập lại model thú (bật Read/Write) + biên dịch shader mới, hơi lâu. Console không có lỗi hồng tím.
  2. Vườn ▸ cổng Leo tháp: vuốt lên xuống tháp 3D, chạm vài tầng, chạm cột 10 nhóm tầng bên phải. Xem có giật khi vuốt nhanh không, chữ thẻ tầng có bị cắt không.
  3. Đánh tầng 1 (rừng nấm) rồi 1 tầng trùm: màn ra trận, trùm nói, sân, hiệu ứng chiêu, số sát thương, lúc thắng bé nhảy về cổng, thẻ kết quả ở dưới ghi rõ từng sao, bấm "Tầng N" để leo tiếp.
  4. **Dí trùm vào sát viền ở vài tầng (10, 30, 60, 80):** trùm phải gồng (vòng đỏ, lóe vàng) rồi nổ sóng đẩy bé ra, không chạy tại chỗ. Thử đỡ lúc lóe vàng và lướt ra.
  5. **Độ khó mới:** đối thủ đánh trả suốt trận, trùm quái (tầng 10–50) khó hơn trước rõ nhất; tầng 6–45 vừa cân lại lần 2 vì lần đầu đo nhầm (bé dưới Adult chưa có hệ). Tầng nào thấy quá khó / quá dễ, hoặc nhãn Dễ / Vừa sức / Khó trên thẻ tầng không giống cảm giác lúc đánh, thì ghi số tầng + giai đoạn của bé.
  6. Mèo trùm (tầng 60–100): hàng gai trên lưng thay 4 khối cũ, xem gai có lệch khỏi lưng khi chạy / vồ không. Trùm tầng 30, 40, 50 là hình mới.
  7. Ghi fps trên máy tầm trung ở bản đồ tháp + trong trận (bảng DEV), nhất là sân dung nham và sân pha lê.
  8. **Hết giờ là thua:** vào 1 tầng rồi cứ chạy vòng tới hết 90 giây. Phải có nhắc "Hết giờ là thua" lúc còn 10 giây, rồi bé nằm xuống, đối thủ bước tới đứng cạnh, thẻ ghi "Hết giờ mà chưa hạ được …". Xem đối thủ có đi xuyên bé / xuyên cột không.
  9. **1vs1 với 5 hệ (bé từ Adult):** đánh vài trận đấu tập, để ý hệ Nước (hết quá mạnh chưa) và Bóng Tối (đã đánh được chưa). Khi chạy máy chủ: game và máy chủ phải lên cùng bản (giao thức 7), khác bản thì game báo cần cập nhật.
  10. **Săn quái, trùm từng chương:** gầm xong sang giai đoạn 2, dùng đòn riêng xong phải đánh tiếp ngay, không đứng im.
- **Dat thử trong Unity (22/12, nhánh claude/element-habits):**
  1. Pull, mở Unity: Console không lỗi đỏ, **Window ▸ General ▸ Test Runner ▸ EditMode** chạy được (lỗi CS0117 `DuelConfig.At` hết).
  2. Trong cửa sổ Project mở `Resources/Pets/Species/Cat_Ultimate_Steel` (hoặc kéo vào Scene), xoay quanh nhìn ngực, cổ, bụng: hết chấm đen. Bảng DEV chưa có nút ép dáng hệ Thép, nên xem trong game cần bé lên Ultimate hệ Thép.
  3. Quầy hàng (góc trái phía trước): thẻ chỉ có Thức ăn · Đồ chơi 1 lần · Thuốc & vitamin · Túi đồ. File lưu mới: có sẵn quả bóng trong vườn.
  4. Trên điện thoại, chạm đúp vào bãi cỏ, hồ, ổ ngủ, mái nhà gỗ, ghế: bé chạy tới đúng chỗ chạm đầu tiên.
  5. Bản đồ săn chỉ có 3 chương; thắng trùm chương 3 không báo "mở chương sau".
  6. Trứng nằm giữa vườn trên cỏ (không trong nhà); mèo chạy mặt hướng về phía trước ở vườn, đi dạo, săn, 1vs1.
  7. Chơi vài ngày xem Coin: thưởng tháp / thám hiểm / sổ quái đã giảm (`Docs/ECONOMY.md`), thấy ít quá hay nhiều quá thì báo.
- **Dat cần quyết:** quầy có bán lại hạt giống không (đang ẩn cùng đồ cũ); chỗ tiêu Coin lâu dài mới sau tháng đầu.
- **Gen model đợt sau:** không còn món nào gấp (5 món đồ vườn đã dựng xong 23/12). Món có thì tốt: `Docs/MODELS_TODO.md` mục 2.

- **Thử quầy hàng làm lại (18/12):** file lưu cũ lên bản 16 được túi mở đầu (6 hạt, 2 sữa, 2 táo, 1 vitamin). Chạm khay chòi ăn xem "còn N"; bảng DEV ▸ Coin ▸ **Hết đồ ăn** rồi cho ăn để thấy nút "Ra quầy mua"; −100 Coin vài lần + để bé đói xem bát cứu đói. Quầy ▸ Đồ chơi 1 lần ▸ Pháo hoa lớn ▸ Đốt ngay (DEV ▸ **Đổi phản ứng** để xem lần lượt ngắm / núp cây / chui bụi / trốn góc). Gửi ảnh / video thẻ quầy.
- **Thử pháo hoa mới + đèn trời có điều ước (26/12):** Quầy ▸ Pháo hoa, đèn trời. (1) Pháo hoa lớn ban đêm rồi giữa trưa: Bloom có chói quá không, trời sẩm rồi sáng lại có mượt không. (2) Chạm đổi góc, kéo nhìn quanh: cảnh không được tắt (kịch bản mới 02/01, các bước ở `Docs/BUILD.md` mục 45). (3) Đèn trời: gõ tiếng Việt có dấu bằng bàn phím máy, thẻ có bị bàn phím che không, chữ trên đèn đủ dấu không. (4) Khung hình / giây trên máy yếu lúc quả chốt nổ.

- **Thử Phase 1 gộp (nhánh claude/phase1-merged):** pull nhánh, mở Unity, **PawAI ▸ Setup Project**, build Dev, cài lại app (gói `com.tiedee.pawai`). Chơi bằng file lưu mới: trứng nở → hướng dẫn 8 bước; bỏ đói / không chơi / không tắm để xem bé tự báo nhu cầu; ném bóng tặng sẵn xem bé khều; ngồi xem vườn (gió, mây, bướm, mưa ở DEV ▸ thời tiết), thả bé xuống hồ xem sóng bơi; mấy ngày liền giờ ăn xem bé tự ra chòi đợi; biển gỗ ▸ Săn quái chương 1 (mục tiêu, nút Vồ, trùm 2 giai đoạn). Gửi tôi lỗi Console + ảnh / video.

- **Thử Phase 23 (nhịp lớn, nhánh claude/pacing-proposal):** chơi bằng file lưu mới (hoặc "Thú mới" trong DEV): chạm trứng 3 lần cho nở, làm hết 8 bước hướng dẫn. Chăm bé thì thấy chữ "+N phút lớn" bay lên; chip tên ghi lúc lớn tiếp. DEV ▸ Tiến hóa ▸ **+24 giờ lớn** cho tới khi bé vào kén sáng, chạm bé để xem lễ tiến hóa và thẻ quà. Đấu trường báo "thú phải lên Teen" khi bé còn Baby / Child.

- **Thử Phase 21 (vườn 3D + hồ sâu + tắm thật)** — pull code, mở Unity (lần đầu Unity biên dịch 6 shader vườn mới, hơi lâu), build Dev:
  - Vào vườn: sân sau cao hẳn lên (có dốc), hồ sâu nước trong thấy đáy, suối đổ thác xuống hồ, cây / bụi / hoa / cỏ lay theo gió, đồi núi xa + mây. Xoay / zoom camera xem độ cao. Chạm đất cho bé chạy lên / xuống dốc: chân bé phải bám mặt đất, không lơ lửng, không chìm.
  - Tắm: kéo bé thả xuống hồ (hoặc bảng DEV ▸ **Vườn 3D + tắm hồ** ▸ **Ra hồ tắm**). Bé lội xuống theo bãi cát, thân chìm dần. **Loài tiếp + tắm** để xem lần lượt 12 loài (mèo nhúng chân, chim té nước, chó lội, hổ / rắn / rùa bơi, rồng ngâm + phun nước); lên bờ lắc mình, lông sẫm tới mực nước rồi khô dần. **Ướt sũng** / **Lau khô** để soát lông ướt.
  - Đêm: bảng DEV ▸ dòng **Giờ vườn** ▸ nút **19h** / **22h**: cửa sổ nhà + đèn lồng sáng, trời + mây đổi màu.
  - Model ngoài: làm thử 1 ô theo `Docs/GARDEN_SPEC.md` mục 0 (ví dụ `Tree_Oak`), xem dòng soát ở bảng DEV.
  - Vườn hồng tím / đen / không thấy cảnh: bảng DEV ▸ **Vườn khối cũ: BẬT**, đóng hẳn app rồi mở lại để chơi tiếp, gửi tôi Console (dòng lỗi shader `PawAI/Terrain`, `PawAI/Water`...).
  - Gửi tôi ảnh / video: toàn vườn ban ngày + ban đêm, cận hồ (có thấy đáy + thân bé dưới nước không), 1 lần tắm của 2–3 loài, số fps trong vườn + tên máy, dòng Console `Cảnh vườn 3D dựng xong trong … ms`.

- **Thử Phase 20 (dạng Loài × Hệ + model da bọc xương + chuyển động / tập tính riêng)** — pull code, mở Unity, build Dev:
  - Bảng DEV ▸ **Loài thú** ▸ chọn Mèo / Hổ / Chim / Rắn / Rồng (◀ Loài ▶) hoặc bộ test; DEV ▸ Tiến hóa ▸ lên Adult + đổi hệ để xem 5 dạng (Mèo Hỏa Ngục, Mèo Thủy Nguyệt...). Bé phải là thân liền mềm (không còn khối ghép), mắt to long lanh; nút **Thân da liền: TẮT** để so với model cũ.
  - Vườn: chạm đất cho bé đi / chạy (mèo chạy nảy, chim nhảy cóc rồi bay khi chạy xa, rắn trườn sóng, rồng đi nặng nề / bay); để bé rảnh xem tập tính (mèo đuổi bướm, hổ rình chiếc lá, chim bay quanh cây, rắn phơi nắng, rồng bay vòng trên vườn); nút **Làm tập tính** / **Khoe kỹ năng** / **Tập tính ngay** để thử nhanh.
  - Đấu tập / PvP: xem dáng tung chiêu riêng (mèo vồ, hổ rình rồi bật, chim phóng lông, rắn rụt chữ S rồi phóng / nhìn hóa đá, rồng hít vào rồi phun) + hiệu ứng mới (vết vuốt, sóng gầm, nanh độc, vòng siết, ánh mắt), bị hóa đá / đóng băng thì thân đổi màu + đứng im.
  - Gửi tôi ảnh / video: 5 loài trong vườn (đứng, đi, ngủ), 1 tập tính vườn, 1 lần khoe kỹ năng, 1 đòn trong trận, máy có giật lúc mở vườn / vào trận không; lỗi hồng tím (shader) thì gửi Console.

- **Thử Phase 19 (12 loài thú + 5 bộ test)** — pull code, mở Unity, build Dev:
  - Bảng DEV ▸ **Loài thú** ▸ bấm 1 trong 5 bộ test (Hổ Lửa, Tam Đầu Ưng, Mãng Xà Hai Đầu, Gà Phượng, Rồng Nước) hoặc ◀ Loài ▶ / ◀ Biến thể ▶. Xem bé đi (thỏ nhảy, gà lạch bạch, chim bay lượn, rắn trườn, rùa bò), đứng yên 6–13 giây xem tập tính, cho ăn xem kiểu ăn, cho ngủ xem dáng ngủ. Nút "Tập tính", "Đòn tay chân", "Thế thủ" để thử nhanh.
  - Đấu tập / PvP: xem đòn có tay chân (cào, mổ, đá hậu...), tên đòn mạnh hiện trên đầu, vuốt xuống đỡ → giáp hiện bám quanh người (không còn vòng tròn), rắn cắn → bong bóng độc xanh, mèo / hổ cào → giọt máu, gấu đập → sao choáng. Màn VS ghi loài 2 bên.
  - Model đẹp: làm theo `Docs/SPECIES_SPEC.md` mục 3 (FBX khuôn ở `Tools/Blender/species_templates/`), đặt vào `Assets/PawAI/Resources/Pets/Species/`, DEV ▸ "Bật model ngoài".
  - Gửi tôi ảnh chụp: 5 bộ test trong vườn, 1 lúc đang ra đòn, 1 lúc đang đỡ (giáp), 1 lúc trúng độc / chảy máu.

- **Thử Phase 18 (giao diện mới + hướng dẫn người mới + AI tự tải)** — pull code, mở Unity (font mới ở `Assets/PawAI/Resources/Fonts` tự nhập), build Dev:
  - Hướng dẫn: cài mới (gỡ app rồi cài lại) hoặc hòm thư ▸ **Xem lại hướng dẫn**. Đi hết 15 bước: đặt tên, chạm đất, vuốt ve, kéo táo thả lên bé, kéo bé xuống hồ... xem bàn tay chỉ có đúng chỗ không, thẻ lời dẫn có che chỗ cần chạm không.
  - Vườn: thanh trên cùng (tên bé, Coin, hòm thư) có bị tai thỏ che không; mở quầy hàng, sổ tay, hòm thư xem thẻ mới.
  - Đấu: sân tập lần đầu có thẻ cách chơi; đấu hình nộm xem màn VS, đồng hồ tròn, vòng gồng lực, thẻ kết quả. Săn quái + đi dạo lần đầu cũng có thẻ cách chơi.
  - AI (đã cài plugin LLMUnity): mở game có Wi-Fi → dưới tên bé hiện chip "Đang tải bộ não AI X%", không cần bấm gì; tải xong có dòng báo. Thử tắt Wi-Fi giữa chừng (tạm dừng) rồi bật lại (tải tiếp).
  - Gửi tôi ảnh chụp màn hình: vườn, 1 thẻ lựa chọn, sổ tay, hướng dẫn (bước có bàn tay), màn VS, giữa trận, thẻ kết quả, săn quái, đi dạo — chữ có vỡ dấu / tràn khung không, màu có hợp không.

- **Thử Phase 17 (đi dạo khám phá bằng mắt bé)** — pull code, build Dev (không cần Setup lại):
  - Biển gỗ góc sau bên trái vườn ▸ Đi dạo cùng bé (hoặc bảng DEV ▸ Đi dạo) ▸ chọn nơi. Kéo lên để đi, kéo ngang để xoay; chạm 1 bông hoa / đồng Coin / chỗ trên đất xem bé tự đi tới (có chấm chỉ đường). Theo dấu "?" trên la bàn để tìm điểm mốc. Chạm bản đồ nhỏ góc phải ▸ chọn điểm mốc đã biết để bé tự đi tới. Nút **Nhìn bé** để xem bé từ sau lưng.
  - Muốn thử nơi khác: bảng DEV ▸ Tình thân ▸ **Lên cấp thân** vài lần để mở Rừng Nấm / Hồ Sương (đi qua cầu gỗ) / Suối Nước Nóng / Hang Pha Lê (tối, có đèn theo bé).
  - Gửi tôi (ảnh / video càng tốt — tôi chưa xem được màn này trong Unity thật): máy có giật không (nhất là Rừng Nấm nhiều cây), camera tầm mắt bé có thấp / cao quá không, 2 chân bé ở dưới màn trông có ổn không, kéo xoay có nhanh / chậm quá không, chạm để đi có hay chạm nhầm không, bản đồ nhỏ / la bàn có bị tai thỏ che không, điểm mốc nào trông chưa ra hình.

- **Thử Phase 16 (đấu màn dọc 3D)** — pull code, build Dev (không cần Setup lại):
  - Sân tập ▸ Huấn luyện: làm theo bóng mờ từng bài (cắn → húc → bổ xuống → chiêu hệ...). Bảng DEV ▸ Tiến hóa ▸ Lên giai đoạn để mở chiêu hệ 2 / 3; Đổi hệ chiêu để thử 5 hệ.
  - Đấu hình nộm Thường / Khó: thử nhảy qua đòn cắn, né sát đòn húc (Né đẹp → đánh trả = Phản công), nhảy rồi vuốt xuống phá thế đỡ (rồi cắn ngay = Sao băng), cắn 3 lần liền (Liên hoàn trảo), giữ đủ lâu rồi thả (Bổ núi).
  - Sổ chiêu: chạm hình nộm ▸ **Sổ chiêu** (hoặc bảng DEV ▸ Sổ chiêu). Bấm **Luyện vẽ** ở 1 chiêu hệ, vẽ vài lần, thử **Ẩn mẫu** để vẽ theo trí nhớ.
  - Gửi tôi (ảnh / video càng tốt — tôi chưa xem được màn này trong Unity thật): camera có thấy rõ cả 2 bé không (bé có che đối thủ không), chữ / vạch có bị tai thỏ / mép màn che không, vẽ hình nào hay bị nhận sai, giữ ngón tay có bị nhầm thành vuốt không, nhảy / né nhìn có tự nhiên không, có giật máy không.

- **Thử Phase 14 (bộ não riêng của bé)** — pull code:
  - Không cần plugin: build Dev như thường. Sổ tay ▸ **Bộ não**; sân tập ▸ Đấu hình nộm ▸ nút **Bé tự đánh** (đánh vài trận tự vuốt trước để bé học); bảng DEV ▸ mục Bộ não.
  - Có AI trên máy: cài plugin LLMUnity theo `Docs/BUILD.md` mục 16, build Dev, hòm thư ▸ Bộ não AI của bé ▸ Tải model (Wi-Fi). Rồi DEV ▸ **Viết nhật ký** → **Ngẫm lại**, **Nghĩ câu nói**, đấu hình nộm có bật Bé tự đánh.
  - Điều bé mong nhất hôm nay: vào vườn xem bong bóng "Hôm nay mình muốn ...!"; bảng DEV ▸ Bộ não ▸ **Việc hôm nay** để bé chọn lại; chiều bé đúng điều đó xem bé mừng + sổ tay ▸ Bộ não.
  - Gửi tôi: máy gì / bao nhiêu RAM, tải mất bao lâu, nghĩ 1 lần mất bao lâu (log `[PawAI] Bé ngẫm lại...`), máy có nóng / giật không, câu bé nói / nhật ký AI viết có đúng tiếng Việt, có "lạc đề" không (chụp vài câu), bé có hay chọn cùng 1 việc không.
- **Thử Phase 13 (đời sống của bé) trên điện thoại** — pull code, build Dev:
  - Mong muốn: bảng DEV ▸ **Bé muốn...** → bong bóng suy nghĩ bên trái đầu bé; làm đúng (vd cho ăn đúng quả, vuốt ve 6 lượt) xem bé mừng + Coin.
  - Bé nói: DEV ▸ **Bé nói**, hoặc chạm bé, cho ăn, tắm. Xem chữ có đọc rõ không.
  - Thời tiết: DEV ▸ **Mưa rào** / **Mưa phùn** → mưa + tiếng mưa + vũng nước loang dần (chờ khoảng 20 giây); dắt bé lội vũng; **Cầu vồng** → bé ngước nhìn; **Trời thật** để về như cũ.
  - Nấu ăn: DEV ▸ **+3 mỗi quả**, chạm giỏ quả ▸ Nấu món, rồi Hộp món ▸ cho bé ăn. Tìm món khoái (sổ tay ▸ Sở thích có gợi ý).
  - Nhật ký: DEV ▸ **Viết nhật ký** → trang nhật ký mở sau vài giây; sổ tay ▸ Nhật ký.
  - Gửi tôi (ảnh / video càng tốt — tôi chưa xem được các phần này trong Unity thật):
    - bong bóng chữ có to / nhỏ quá, có che mặt bé không, chữ có vừa khung không;
    - mưa có dày / chói quá không, giật máy không; cầu vồng nằm chỗ có đẹp không (treo trước camera vì camera vườn không thấy trời);
    - vũng nước có lơ lửng / chìm đất không; thực đơn nấu món có dễ hiểu không.
- **Thử Phase 12 (chăm bé không cần đánh nhau) trên điện thoại** — pull code, build Dev:
  - Sổ tay: chạm cuốn sổ trên gốc cây bên trái ổ ngủ, xem 5 thẻ. Bảng DEV ▸ Tình thân ▸ **Lên cấp thân** vài lần để thấy thẻ chúc mừng + điều mới mở.
  - Chào đón + quà: bảng DEV ▸ **Ngày mới (thân)** → bé chạy ra chào; từ Thân thiết có hộp quà trước ổ ngủ.
  - Dạy trò: sổ tay ▸ Trò ▸ Dạy, vuốt theo mũi tên; trò đã thuộc bấm Làm. Thử cả 6 trò (DEV ▸ Lên cấp thân, Thuộc hết trò).
  - Đi dạo: biển gỗ ▸ Đi dạo cùng bé (hoặc DEV ▸ Đi dạo). Kéo để dắt bé, đứng yên cạnh ụ đất lấp lánh, tới gần bạn nhỏ.
  - Gửi tôi (ảnh / video càng tốt — tôi chưa chạy được các màn này trong Unity thật):
    - sổ tay có dễ đọc / dễ cuộn không, chữ có tràn ô không;
    - hoạt cảnh trò (nhất là lăn tròn, ngồi) có lệch người / chìm đất không;
    - đi dạo: đồ có dễ thấy không, nhặt có "đã" không, 75 giây dài hay ngắn.
- **Thử săn quái kiểu mới (Phase 11.3–11.4) trên điện thoại** — biển Thám hiểm ▸ 1-1:
  - kéo để chạy, thả tay xem bé tự đánh; thấy vùng đỏ thì chạy ra;
  - bảng DEV ▸ Lên giai đoạn rồi đi săn lại để thấy nút chiêu mở dần; Đổi hệ chiêu để thử 5 hệ;
  - gửi tôi: chạy có mượt không, vùng đỏ có dễ thấy không, nút có vướng ngón tay không, màn nào khó / dễ quá.
- **Thử Phase 11.1–11.2 trên điện thoại** — pull code, build Dev (shader `GlowAdd` nằm trong Resources, không cần chạy lại Setup):
  - Bảng DEV ▸ Tiến hóa ▸ **Lên giai đoạn** để thấy chiêu mở dần (Baby → Child → Teen → Adult → Ultimate); vườn báo chiêu vừa mở.
  - Bảng DEV ▸ **Đổi hệ chiêu** rồi vào sân tập ▸ Đấu: thử V / Z / đỡ của cả 5 hệ.
  - Gửi tôi (ảnh / quay màn hình càng tốt):
    - hiệu ứng có đẹp không, có chỗ nào chói / tối quá, giật máy không;
    - giáp thép trên thân có ôm đúng người bé không.
- **Thử Phase 10 trên điện thoại** — pull code, build Dev (menu Build tự tạo vật liệu `GlowBase`; chạy trong Editor thì chạy lại PawAI ▸ Setup Project 1 lần):
  - Ngày / đêm: bảng DEV ▸ Giờ vườn ▸ 6h / 12h / 17,75h / 19h / 22h. Xem trời đổi màu, đom đóm, sao trên hồ, đèn nấm cạnh ổ, nghe tiếng dế. Gửi tôi: đêm có quá tối không, đom đóm / sao có đẹp không (ảnh màn hình càng tốt).
  - Vườn rau: luống đất trước chòi ăn. Gieo dâu tây, bảng DEV ▸ Chín hết (hoặc tua +1 giờ), hái, chạm giỏ cạnh khay táo cho bé ăn. Quầy ▸ Hạt giống.
  - Săn quái: đánh 1-1, 1-2 xem túi hạt rơi ra, thẻ kết quả, bản đồ ▸ Sổ tay quái rừng.

- **Thử Phase 9 trên điện thoại** — pull code, build Dev:
  - Bước chân: đi / chạy quanh vườn, nghe đã đủ nhẹ chưa.
  - Camera: chụm / mở 2 ngón, xoay 2 ngón, 2 ngón kéo lên / xuống. Hòm thư ▸ Góc camera về mặc định.
  - Săn quái: biển Thám hiểm ▸ 1-1. Chạm để đánh, vuốt lên / xuống / ngang. Gửi tôi:
    - vuốt có nhận đúng không, đánh có "đã" không, quái nào khó / dễ quá;
    - ảnh màn hình nếu quái trông lạ (tôi chưa chạy được màn này trong Unity thật).

- **Thử Phase 8 trên điện thoại** — pull code, build Dev:
  - Nghe: nhạc nền vườn / trận, gió + chim, bước chân, tắm, ăn, ngủ. Hòm thư bật / tắt nhạc riêng. Gửi tôi: tiếng nào to / nhỏ / chói quá.
  - Vuốt ve: xoa qua lại trên người bé (bé lim dim, tim bay, gừ gừ) và kéo bé ra xa (dắt đi). Gửi tôi: có còn bị nhầm 2 kiểu không.
  - Đồ chơi: bảng DEV ▸ +100 Coin, quầy ▸ Đồ chơi cho bé. Vuốt bóng để ném, kéo cần lông vũ, chạm máy bong bóng.
  - Đồ trang trí: mua ghế / đèn lồng / cối xay gió / vòm hoa, chạm vào từng món. Chỉnh giờ máy sang tối để xem đèn lồng sáng.
  - Đây là phần tôi chưa chạy được trong Unity thật (vật lý bóng, bé ngồi ghế, bướm bay): gửi tôi ảnh / video nếu trông lạ.

- **Đánh thử Phase 7.1 trên điện thoại** — pull code, build Dev, vào sân tập ▸ Đấu hình nộm + Đấu trường. Gửi tôi cảm nhận: ra đòn đã đủ nhanh chưa, vuốt có còn hay bị "sai" không, trận dài / ngắn thế nào. Số chỉnh ở `BattleConfig` / `SwipeConfig`.
- **Thử Thám hiểm** — chạm biển gỗ góc sau bên trái vườn. Bảng DEV ▸ Lên giai đoạn để thử vùng sau nhanh. Gửi tôi: màn nào quá dễ / quá khó, chữ ★ có hiện đúng không.
- **Thử việc mỗi ngày** — hòm thư (quà + nhiệm vụ), ụ đất kho báu trong vườn. Bảng DEV ▸ **Sang ngày mới** để thử ngày kế tiếp ngay.
- **Thử máy chủ** — chạy `dotnet run` trên Mac, điện thoại (bản Dev) gõ địa chỉ ở bảng DEV ▸ Máy chủ (`Docs/BUILD.md` mục 14). Gửi tôi:
  - Console / log nếu không nối được;
  - cảm giác độ trễ khi đánh PvP.
- **Phase 4.4** — Đưa máy chủ lên VPS (`Server/README.md` mục 3). **Cần bạn:** thuê VPS (Ubuntu, nên chọn Singapore) + 1 tên miền trỏ về VPS.
- **Thử thông báo** — build Dev, bật thông báo, bảng DEV ▸ Thông báo ▸ Thử sau 10 giây (`Docs/BUILD.md` mục 13). Gửi tôi ảnh thông báo trên máy.
- **Phase 4.5 phần FCM** — thông báo từ máy chủ (thưởng mùa, thách đấu...). Cần project Firebase + file cấu hình. Làm khi máy chủ đã lên VPS.
- **Phase 5.3** — Bạn build Android theo `Docs/BUILD.md`, gửi lỗi Console / log điện thoại + số fps. Tôi sửa theo kết quả, rồi làm tiếp:
  - đưa bản thử nội bộ lên Google Play (menu AAB + hướng dẫn đã có ở `Docs/BUILD.md` mục 15; cần tài khoản Play Console của bạn)
  - build iOS (cần Xcode)

## Ghi chú cho session sau

- Container cloud mới phải cài lại công cụ:
  `apt-get install -y --no-install-recommends blender python3-numpy dotnet-sdk-8.0`
- Chạy test logic: `dotnet test Tools/LogicTests` (khoảng 30 giây, gồm cả restore NuGet lần đầu).
- Test máy chủ: `dotnet test Server/PawAI.Server.Tests` (khoảng 10 giây, chạy máy chủ thật ở cổng ngẫu nhiên). Chạy thử máy chủ: `cd Server/PawAI.Server && dotnet run` (cổng 5080).
- Kiểm tra code logic theo bộ thư viện của Unity: `dotnet build Tools/NetStandardCheck` (.NET Standard 2.1). Code logic dùng API mới của .NET 8 thì bước này báo lỗi.
  - Bước này biên dịch luôn test EditMode với **NUnit 3.5.0** (bản Unity Test Framework 1.5 dùng). LogicTests chạy NUnit 3.14 nên không thấy lỗi kiểu `Is.AnyOf` (Unity báo lỗi + vào Safe Mode, đã gặp 1 lần).
- **Compile từng asmdef riêng như Unity:** `python3 Tools/AsmdefCheck/check.py` (thêm `--no-packages` = máy chưa cài package tùy chọn, `--player` = bản build không có Editor / test). LogicTests và UnityCompileCheck gộp mọi file vào 1 assembly nên **không thấy** lỗi test dùng member `internal` hay asmdef thiếu tham chiếu (CS0117 `DuelConfig.At` ngày 16/12). Chạy trước mỗi lần push có đổi test hoặc asmdef.
- Compile check nhánh chạy trên điện thoại (thông báo): `dotnet build Tools/UnityCompileCheck "-p:DefineConstants=UNITY_ANDROID%3BPAWAI_NOTIFICATIONS" -o <thư mục tạm>`. Sau đó build lại thường bằng `--no-incremental`.
  - Phase 14: chạy thêm `UNITY_ANDROID%3BPAWAI_NOTIFICATIONS%3BPAWAI_LLM` và `UNITY_IOS%3BPAWAI_NOTIFICATIONS%3BPAWAI_LLM` (nhánh có plugin LLMUnity). Chế độ thường đã có `PAWAI_LLM`. Stub LLMUnity (`LlmUnityStubs.cs`) không phải API Unity nên công cụ soát API không soát; nâng cấp plugin thì soát tay theo mã nguồn LLMUnity.
- Soát API (`python3 Tools/ApiAudit/api_audit.py Tools/UnityCompileCheck/UnityStubs.cs <UnityCsReference>`, chạy trong thư mục tạm vì script ghi `api_report.txt` ra thư mục đang đứng): mục "VẤN ĐỀ" có dòng `MODULE CHƯA BẬT` = phải thêm gói `com.unity.modules.<tên>` vào `Packages/manifest.json`.
- Soát API package thông báo:
  - Tải tarball `com.unity.mobile.notifications-2.5.0.tgz` từ download.packages.unity.com (môi trường `gaao` đã mở packages.unity.com + cdn.packages.unity.com), giải nén vào thư mục tạm.
  - Chạy `python3 Tools/ApiAudit/api_audit.py Tools/UnityCompileCheck/UnityStubs.cs <thư mục>/package Unity.Notifications`.
- Đổi luật trận / tin nhắn mạng thì tăng `NetProto.Version` (`Online/Protocol.cs`): bản game cũ sẽ được báo "hãy cập nhật". Đang là 5 (Phase 19–20: đánh theo loài + bộ chiêu riêng từng dạng Loài × Hệ).
- Đo nhịp trận sau khi chỉnh số: `cd Tools/BattleBalance && dotnet run -c Release` (trận ngang sức nên ~25–30 giây).
- Đo cân bằng Săn quái sau khi chỉnh `HuntConfig` / `MonsterBook`: `cd Tools/HuntBalance && dotnet run -c Release -- 30 0` (tham số 2: `-1` / `1` = bé nhỏ / lớn hơn giai đoạn vùng). Kết quả hiện tại ở GDD G21.
- Máy chủ biên dịch chung `Core / Pet / Battle / Online`: thêm file logic mới vào 4 thư mục này là máy chủ có luôn; dùng `using` tới Garden / Economy trong Online sẽ làm hỏng build máy chủ.
- Compile thử code Unity: `dotnet build Tools/UnityCompileCheck` (stub ở `UnityStubs.cs`; dùng API Unity mới thì thêm stub).
- Vật liệu tự sáng (đom đóm, đèn đêm) cần `Assets/PawAI/Resources/PawAI/GlowBase.mat` (URP Unlit). Menu Build tự tạo nếu thiếu; trong Editor thiếu file thì dùng tạm shader tìm trực tiếp.
- File game đang là phiên bản 16 (18/12: túi đồ). Thêm dữ liệu mới vào `GameSave` thì tăng `GameSave.CurrentVersion` + để getter ở `PetService` tự tạo khi file cũ chưa có.
- Môi trường cloud riêng `gaao` có setup script cài sẵn Blender + .NET + restore NuGet (chưa kiểm chứng ở session mới).
- `ProjectVersion.txt` đặt `6000.3.0f1`. Mở bằng bản 6.3 khác thì Unity tự cập nhật file này.
- Bản Blender của Ubuntu không có OpenImageDenoise, nên script đã tắt denoise.
- Xuất lại FBX: `blender -b --factory-startup --python Tools/Blender/export_kit.py -- Assets/PawAI/Resources/Pets/Gen1`, rồi kiểm tra bằng `blender -b --factory-startup --python Tools/Blender/check_kit.py` (phải ra `CHECK_RESULT PASS`). Mỗi lần xuất, repo nặng thêm khoảng 9 MB, nên chỉ xuất khi đổi model.
- Shader `Gen1Fur` / `Gen1Eye` viết tay cho URP 17 (Unity 6.3) và chưa chạy thử trong Unity thật (container không có Unity). Lỗi thì bảng DEV có nút chuyển sang URP Lit.
- Đổi số tiến hóa / chỉ số: `EvolutionConfig`, `StatsConfig` trong `GameConfig.cs`. Kinh tế: `EconomyConfig` (giá thuốc ở `HealthConfig`).
- Thêm assembly logic mới thì nhớ thêm vào `Tools/LogicTests/LogicTests.csproj` và asmdef của Tests / App (như `PawAI.Economy`).
- Quảng cáo: Editor / bản Dev dùng `MockAdService`, bản Release dùng `NoAdService` (không có quảng cáo). Gắn SDK thật = viết 1 lớp `IAdService` mới thay `NoAdService` trong `GameBootstrap`.
- Compile thử chế độ bản phát hành (không có `UNITY_EDITOR`): `dotnet build Tools/UnityCompileCheck -p:DefineConstants=RELEASE_CHECK -o <thư mục tạm>`.
- Lỗi nhỏ đã biết (ảnh render): da dưới lông đậm hơn lông nên quanh mắt hơi cam. Trong Unity đã dùng shader riêng nên không bị.
- Phase 20 — xem trước thân da liền / chuyển động bằng ảnh (lệnh đủ ở `Docs/SPECIES_SPEC.md` mục 12): `dotnet run --project Tools/SpeciesPreview -c Release -- --sculpt <thư mục> all` hoặc `--motion <thư mục> all`, rồi `blender -b -P Tools/Blender/sculpt_render.py -- <thư mục> all <ảnh> 300 16` (`PAWAI_VIEW=side|top|front`), ghép bảng `python3 Tools/Blender/sculpt_sheet.py`. Xuất `--sculpt <tên loài>` ghi đè `index.json` chỉ còn loài đó (bảng ảnh hiện tên file) — xuất lại `all` trước khi ghép bảng.
- Thêm loài vào thân da liền: bộ dựng mới trong `Pet/Sculpt/` (theo `FelineSculpt` / `BirdSculpt`...), khai báo ở `SpeciesSculpt.Has / For`, bộ chuyển động ở `CreatureMotion.Create` (lớp con của `QuadMotion` cho thú 4 chân), tập tính vườn ở `HabitService.HabitsOf`, bộ chiêu ở `FormSkills` (bỏ `Temporary`), rồi chạy `Tools/BattleBalance -- 40 forms-tune`.
- Phase 21 — xem trước vườn bằng ảnh (không cần Unity): `dotnet run --project Tools/GardenPreview -c Release -- <thư mục>` rồi `blender -b -P Tools/Blender/garden_render.py -- <thư mục> all <thư mục ảnh> 48` (9 góc: 7 góc camera game + toàn cảnh + thác, ~1 phút / ảnh). Khuôn 26 ô + ảnh tham chiếu + tự kiểm lệnh `fit`: lệnh ở `Docs/GARDEN_SPEC.md` mục 7 (`TEMPLATES_OK 26 ô`, `FIT_TEST_OK`, `SHEET_OK`). Đổi bố trí vườn / bộ dựng cây, đá… thì dựng lại khuôn + bảng §2 (`--slots` in sẵn `slots.md`).
- Bãi săn chương 1–3 (`Garden/Scenery/ArenaScenery.cs` + `Battle/View/ArenaScenic.cs`): dùng chung cây / bụi / đá / nấm / lau / hoa của vườn (model Hunyuan nếu có, không thì dựng bằng code), đất nhấp nhô + đồi sau, hồ ở Hồ Sương, sương theo vùng; phía trước bãi (phía camera) chỉ món thấp. Camera đi săn nghiêng 31°, cách 19 m (`HuntScene.CamPitch/CamDistance/CamFov`). Chương 4–5 vẫn bãi khối cũ. Xem trước: `dotnet run --project Tools/GardenPreview -c Release -- --arena <0..2> <thư mục> --models Assets/PawAI/Resources [--old]` rồi `blender -b -P Tools/Blender/garden_render.py -- <thư mục> hunt <thư mục ảnh> 40`.
- Bãi săn có chủ đề ngay dưới chân (mỗi chương 1 bố cục, mép cảnh không tròn): chương 1 đỉnh đồi hoa dại, lối mòn đá kê băng ngang, sau lưng vực xuống thung lũng, cổng đá + cột gãy + cột đổ, rào gỗ cũ; chương 2 hõm đất dưới nấm khổng lồ (mũ vươn trên bãi), rễ xoắn bò trên nền, cụm nấm nhỏ giữa bãi, khúc gỗ đổ khổng lồ phía sau; chương 3 đánh giữa hồ trên bãi cát ngập nước cạn (nước 0,19 m ngập chân), doi cát nối ra cồn liễu, cầu ván + bến đổ, lá súng + đá kê trong bãi, `Battle/View/ArenaWaterFx.cs` gợn nước / giọt bắn khi lội, ùm khi đáp, bắn nước khi trúng đòn. Công trình dựng bằng code ở `ArenaScene.Structures`.
- Vùng chơi theo hình bãi (`Battle/HuntArena.cs`, dùng chung cho trận + cảnh, tất định): chương 1 dẹt theo lối mòn, chương 2 phình 2 lối quái vào, chương 3 loang 3 thùy, rộng hơn bãi tròn cũ 5%; chương 4–5 vẫn tròn trơn. Mỗi chương 3 vật cản (ch1 tảng đá + đống đá + 2 khúc cột đổ; ch2 2 cụm nấm + gốc cây cụt; ch3 3 đá nhô): bé + quái đi đất không đi xuyên (trượt theo vành, quái tự đi vòng `HuntArena.Avoid`), quái bay / bé vồ bay qua, lao húc dừng ở đá (vạch đỏ ngắn lại) và choáng lâu hơn 0,7 s, đạn quái đập vào vật cản thì mất (nấp được), quái bắn không bắn khi đá chắn mà đi vòng tìm chỗ. Hồ Sương: lội nước cạn đi bộ còn 82% tốc độ (bé + quái đi đất), 3 doi cát khô không chậm (mặt cát ngang chân, nước rút quanh, không gợn sóng). Cảnh đặt món chắn đúng chỗ vật cản (`ArenaScenery.Builder.Obstacles`). Đo: `Tools/HuntBalance -- 80`, trận trùm ngang bãi tròn cũ; test `HuntArenaTests`.
- Thêm ô cảnh vật: khai báo `SlotInfo` trong `Garden/Scenery/SceneryCatalog.cs` (tên file, loại, cỡ chuẩn = khung bao lưới code, ngân sách tam giác, cách co giãn), cho `SceneryPlan` gắn ô đó vào món tương ứng, rồi dựng lại khuôn. Loại món mọc từ đất (cây, bụi, hoa, cột rào…) khai ở `SceneryCatalog.IsRooted` (chỉ dời gốc khi gốc nằm ngoài chân món).
- Blender: bộ xuất FBX luôn ghi đường dẫn tuyệt đối của ảnh → `garden_slots.py` vá `_gen_vid_path` để FBX chỉ ghi tên file (không lộ thư mục máy). Bộ xuất chỉ lấy ảnh nối thẳng vào Base Color / Alpha của Principled BSDF, nên vật liệu khuôn giữ đơn giản; vật liệu xem trước (nhân màu đỉnh, xuyên sáng) chỉ dùng để dựng ảnh. Nhúng ảnh vào FBX cần `path_mode='COPY'` + `embed_textures=True`.
- Vườn 3D dựng 1 lần lúc vào game: công tắc DEV ▸ Vườn 3D (model ngoài, vườn khối cũ) lưu ở `PlayerPrefs` (`GardenDevPrefs`), có tác dụng ở lần mở app sau. Bản phát hành không đọc công tắc này.
- Garden (logic) tham chiếu Battle từ Phase 20.5 (đọc bộ chiêu để khoe kỹ năng). Battle / Online không được tham chiếu Garden (máy chủ không biên dịch Garden).
- Bong bóng thay dialog (Dec 13, Dat: "Đừng làm dạng dialog nữa"): `GardenUi` không còn lớp tối chặn màn. Bong bóng CHỜ (ShowChoice, ShowLive, AskName, ShowBook) neo dưới màn (đặt tên neo trên vì bàn phím), giữ tới khi bấm; mở cái khác thì cái cũ đóng, trừ cái bắt buộc (đặt tên bé, thẻ 1 nút có việc, ShowLive không nút). Bong bóng BÁO (ShowCard, ShowAlbum, ShowPage, ShowChoice 1 nút không việc) neo trên, tự tắt theo độ dài chữ (4–14 s, nhật ký tới 22 s), chạm để tắt sớm, xếp hàng tối đa 4. Vườn chỉ bỏ chạm khi `GardenUi.CapturesInput` (bảng luyện vẽ, dạy trò); chạm lên bong bóng thì `Ui.OverUi` lọc. Vào trận gọi `GardenUi.ClearNotices()`.

- **13/12/2026 — Mèo đánh thường cận chiến + chiêu đẹp hơn** (Dat: "đánh thường thì mèo nên cận chiến... làm đẹp skills... PvP tạm ẩn"):
  - Bỏ đạn tự bắn (`HuntSkills.Bolt`, `HuntConfig.BoltRange/BoltCooldown`): mọi tiến hóa đều tự lao tới cào. `HuntMeleeDef` thêm hiệu ứng + kiểu áp sát theo hệ (`HuntDash`: Ember / Glide / Streak / Charge / Blink); `HuntSimulation.MeleeHit` lo đốt / chậm / tóe / xuyên giáp / choáng / hút máu.
  - Hình: `MoveFxMelee.cs` (vết cào đậm màu hệ + hạt riêng của hệ, vệt áp sát); chiêu mèo đậm màu hệ hơn, vuốt bay / lưỡi cưa to hơn.
  - **Sửa lỗi lớn**: `FxTextureMath.RibbonWidth` ra NaN ở cuối vệt (sin(PI) kiểu float hơi âm) nên MỌI vệt chém hình cung (`GlowFx.Arc/DrawArc`) bị bỏ, kể cả trong game. Nay vệt cào, vuốt bay, lưỡi thép... hiện đủ.
  - Hướng dẫn "Ra ngoài chơi" chỉ nhắc cổng đấu trường khi `Features.Pvp` bật.
  - Xem trước: `Tools/FxRender` (`claw` có thêm tấm áp sát `ap_sat.png`).

- **15/12/2026 — Dạo cùng bé, mốc 1: xoá đi dạo cũ, dữ liệu mới** (Dat: "làm mới hoàn toàn... xoá phần code đi dạo đã có"; GDD G51):
  - Xoá `Battle/Walk.cs`, `Battle/WalkMap.cs`, `Battle/View/Walk*.cs` (5 file), `WalkTests`, `WalkMapTests`; bỏ 5 nơi đi dạo + sổ hoa + bạn nhỏ theo nơi trong `Bond.cs`.
  - Mới: `Core/Walk/WalkData.cs` (chuyến, khoảnh khắc, bạn thú, kỷ vật, bưu thiếp, góc bé thích; sự kiện `WalkDone` mới), `Garden/Walk/WalkCatalog.cs` (tuyến, 17 khoảnh khắc, 8 bạn thú, 12 kỷ vật, khung giờ), `Garden/Walk/WalkService.cs` (đi được không, về nhà cộng gì). Kỷ niệm mới `MemoryKind.WalkMoment`.
  - Nối lại: lớn lên + nhiệm vụ ngày chỉ tính chuyến đầu trong ngày (từ 2 phút), mong muốn đi dạo (chuyến từ 1 phút), nhật ký (tuyến, khoảnh khắc hiếm, kỷ vật), Brain học như cũ. File lưu bản 14.
  - `Features.Walks` vẫn tắt; `SceneFlow.EnterWalk()` chỉ báo "đang làm" cho tới mốc 2. Test mới `WalkTests` (15 test).

- **15/12/2026 — Dạo cùng bé, mốc 2: tuyến Đồi Cỏ và Suối chơi được** (GDD G51):
  - Luật (C# thuần): `Garden/Walk/WalkRoute.cs` + `WalkMap.cs` (tuyến 4 đoạn, 2 ngã rẽ, 19 góc nhỏ, độ cao đồi, suối, ao), `WalkRunner.cs` (bé tự đi, dừng ngắm, ghé chỗ bạn chạm, chạm đúp ra cỏ, chờ ở ngã rẽ rồi tự chọn nếu bạn không chọn, bế vuốt ve, mỏi thì ngáp, về nhà lúc nào cũng được). Mỗi chuyến 6–7,5 phút, 5–9 lần dừng.
  - Cảnh: `Garden/Scenery/WalkScenery.cs` dựng mặt đất, suối, ao, cầu, đá bước, ghế, biển chỉ đường, đèn, cây cỏ (dùng lại model vườn), vật cản cho bé.
  - Màn chơi: `Walk/View/` (asmdef mới `PawAI.Walk.View`): `WalkStage` (vào sau màn mờ, dựng cảnh ở luồng phụ, chạm / giữ / chạm đúp / kéo xoay camera), `WalkWorld` (cảnh + bầu trời + LOD theo khoảng cách), `WalkPetView`, `WalkCamera` (sau lưng bé, góc riêng lúc ghé ngó / ngã rẽ / ngồi nghỉ), `WalkHud` (tên tuyến, Về nhà, gợi ý nhỏ, 2 nút chọn lối, màn mờ).
  - Nối vào vườn: biển gỗ ▸ Đi dạo → `SceneFlow.EnterWalk()`; về nhà thì `WalkService.Finish` + dòng báo nhỏ. `Features.Walks` bật mặc định, không còn tính là tính năng gác lại. Bỏ phần đi dạo cũ còn sót ở `HunterView`, `BattleUi.WalkRows`.
  - Test: `WalkRouteTests` (7), `WalkRunnerTests` (13), `WalkSceneryTests` (5). Chưa chạy thử trong Unity.

- **15/12/2026 — Dạo cùng bé, mốc 3: khoảnh khắc, bạn thú, kỷ vật** (GDD G51):
  - Luật (C# thuần): `Garden/Walk/WalkMoments.cs` lên kế hoạch 1–4 khoảnh khắc mỗi chuyến (tb 2,65) theo giờ trên máy, trời trong vườn (nắng, gió, mưa, trời quang, sau mưa có cầu vồng), tính nết của bé (bé ham chơi gặp đuổi bướm / vồ lá nhiều hơn, bé hiếu kỳ ngắm cá / ngửi hoa...), không lặp khoảnh khắc chuyến trước; khoảnh khắc hiếm khoảng 1/8 chuyến. `WalkRunner` dừng ở góc nhỏ hợp khoảnh khắc, ở ngã rẽ tự chọn nghiêng về lối có khoảnh khắc đang chờ, bạn chạm góc nhỏ có thể gặp thêm 1 khoảnh khắc; bé nán lại 8–16 giây. Mỗi chuyến tối đa 1 kỷ vật (khoảng 7/10 chuyến), khoảnh khắc hiếm luôn có kỷ vật.
  - Màn chơi: `Walk/View/WalkMomentView.cs` diễn 17 khoảnh khắc (bướm bay quanh, bồ công anh tung theo gió, cá lượn và nhảy khỏi nước, uống nước gợn sóng, lăn cỏ, mài vuốt, vịt mẹ dẫn 3 vịt con qua đường, thỏ ló ra chào rồi nhảy đi, sóc thả quả thông, ếch nhảy tõm, lá rơi để vồ, đom đóm, trú mưa, sao băng, cầu vồng, nai ở bìa rừng); bé vỗ, vồ, nhảy, ngồi ngắm, đầu nhìn theo bạn thú (`WalkPetView.LookOverride`); hết khoảnh khắc thì bạn thú tự rời đi. Kỷ vật: bé cúi nhặt rồi ngậm ở miệng tới lúc về.
  - `Walk/View/WalkCritters.cs`: bạn thú khối tròn tạm (thỏ, vịt mẹ, vịt con, sóc, ếch, cá, nai) + 12 kỷ vật nhỏ; có model `Critter_*` (Docs/WALK_MODELS_TODO.md) thì tự dùng model, co đúng cỡ.
  - `GameBootstrap`: `WalkService` đọc trời trong vườn + hạt giống ngày. Test mới `WalkMomentTests` (10). Đom đóm / sao băng hiện cả ban ngày cho tới mốc 4 (ánh sáng theo giờ). Chưa chạy thử trong Unity.
- **15/12/2026 — Dạo cùng bé, mốc 4: giờ, thời tiết, âm thanh, nhạc** (GDD G51):
  - `Walk/View/WalkSkyView.cs` mới: trời của chuyến đi theo đúng giờ của vườn (`DayCycle.Hour`, nên bảng DEV ép giờ / tắt ngày đêm cũng theo) + đúng thời tiết (`WeatherService.Shade`, `Atmosphere.Compute`): nắng, ánh sáng môi trường, màu sương, màu trời, mây chuyển mượt. Sáng sớm có sương mù trắng sữa phủ xa, trưa có bụi nắng lơ lửng quanh bé, đêm có trăng + 90 ngôi sao lấp lánh, đèn lồng dọc đường toả quầng ấm và vũng sáng dưới chân cột, 18 con đom đóm quanh chỗ bé đi, ngoài đồng đêm sáng hơn vườn một chút cho dễ nhìn. Mưa: hạt mưa quanh camera theo gió, vòng nước loang trên đất / mặt suối, đất cỏ ướt sẫm, gió giật mạnh hơn, sương dày hơn. Về vườn thì trả đèn + ánh sáng như cũ.
  - Tiếng: nhạc đi dạo riêng `MusicId.Walk` (72 nhịp / phút, Fmaj7 – Em7 – Dm7 – Cmaj7, đệm vào chậm ra chậm, giai điệu ngũ cung thưa, tạo sẵn ở luồng nền); chim ban ngày, dế + cú ban đêm, chim im khi mưa; tiếng mưa; suối róc rách to dần khi bé tới gần nước; bước chân nhẹ trên cỏ, rõ hơn khi qua cầu / đá bước.
  - `WalkService.Hour` (bootstrap nối `DayCycle.Hour`): khoảnh khắc + bưu thiếp dùng cùng giờ với ánh sáng, đom đóm / sao băng chỉ còn ban đêm. `WalkScene.Lamps`: vị trí đèn lồng. Ra cổng 6,5 giây có 1 dòng nhỏ tả trời (mưa, đêm, sương sớm, nắng chiều).
  - Test: thêm `Conditions_FollowTheGardenClock_WhenHooked`, `LanternsLineThePathAndGlowAboveTheGround`, nhạc đi dạo vòng liền mạch + chậm hơn nhạc vườn. Chưa chạy thử trong Unity.

- **15/12/2026 — Dạo cùng bé, mốc 5: Brain** (GDD G51):
  - `Garden/Walk/WalkMind.cs` mới (C# thuần): bé muốn dừng ở góc nhỏ nào theo tính nết (ham chơi mê bướm, lười thích ghế, tò mò thích suối / nấm, dạn dĩ thích tảng đá), chỗ đã thích lần trước, chỗ chưa tới (bé tò mò), trời mưa thì ngại chỗ trống, thích gốc liễu / gốc thông. Bé tự chọn lối ở ngã rẽ: lối có góc bé thích + chỗ thích nhất + chuyện hay đang chờ, bé tò mò thử lối ít đi, bé ít tò mò quen lối cũ, bé lười / mỏi chân chọn lối ngắn.
  - Học sau mỗi chuyến (`WalkData.SpotLikes / ForkPicks / Courage / Hours / BravedOnce`): góc nhỏ thích dần lên (phai nhẹ nếu lâu không ghé), thành "chỗ thích nhất" thì bé nán lâu gấp 1,6 và tim bay khi tới. Gặp 1 bạn thú lần thứ 3 thành bạn quen: gặp lại bé chạy tới chào. Tiếng ếch / vịt / quả thông rơi: bé nhút nhát hay giật mình, gặp nhiều lần thì quen dần, lần đầu đứng nhìn được thì khoe.
  - Câu nói: chỉ LLM viết (`BrainService.AskSay`), tối đa 3 câu / chuyến (`WalkVoice`), mỗi chuyện 1 lần, lượt cuối dành cho chuyện quan trọng; khoảnh khắc hiếm / lần đầu thì nhờ nghĩ trước lúc bé còn đang đi tới. Không có LLM: bé kêu + dấu nhỏ trên đầu. Bong bóng nói dùng lại `PetTalkView` (`BindAvatar` cho bé ở màn đi dạo).
  - Giờ quen đi dạo: `OwnerAct.Walk` + `MindCue.RemindWalk`; bé tự nhắc trước giờ bạn hay dẫn đi dạo, rồi ra cổng ngồi chờ (`PetDrive.WaitWalk`), bạn chạm bé lúc đó là đi luôn (`GardenLife.TapToWalk`). Bạn bận không dẫn đi thì bé không giận (không tính chờ hụt).
  - Kỷ niệm trong Brain: thành bạn quen với từng bạn thú, có chỗ thích nhất, lần đầu không giật mình. Nhật ký kể khoảnh khắc trên đường + "không còn giật mình". `WalkDone` thêm danh sách khoảnh khắc / bạn thú, số lần giật mình / dạn, đã ghé chỗ thích nhất.
  - Test mới `WalkMindTests` (11) + `WalkMindServiceTests` (7): 1076 / 1076 qua. Chưa chạy thử trong Unity.

- **15/12/2026 — Dạo cùng bé, mốc 6: ngồi nghỉ, chụp ảnh, bưu thiếp** (GDD G51):
  - Ngồi nghỉ: gần ghế / chỗ ngắm cảnh thì hiện nút "Ngồi nghỉ" (lần đầu có gợi ý). Bé ngồi xuống thì mọi nút mờ đi, nhạc nhỏ còn tiếng đệm, chỉ còn cảnh + bé + nhạc; chạm màn hình là đi tiếp (tối đa 90 giây). Lúc ngồi bé có thể hỏi thăm bạn 1 câu (LLM); câu đó vào đoạn chat (`BrainService.NoteSaid`) và hiện nút "Trả lời bé" mở khung chat có sẵn; đang chat thì bé ngồi thêm (`WalkRunner.Stay`). Không trả lời cũng được.
  - Chụp ảnh: nút máy ảnh tròn (icon mới `UiIcon.Camera`, tiếng tách `SoundId.Shutter`), chớp trắng + ảnh nhỏ hiện ở góc. Không bấm thì game tự chụp lúc đẹp nhất (`WalkMind.PhotoScore`: hiếm › lớn lần đầu › lớn › nhỏ; chỗ thích nhất, lúc ngồi ngắm cảnh), ảnh bạn tự chụp luôn thắng. Mỗi chuyến giữ 1 ảnh 640 × 480 JPG (`Walk/View/WalkPhoto.cs`: camera phụ vẽ ra ảnh, không đụng màn hình), lưu ở `persistentDataPath/walks/<bé>/`; ảnh không còn bưu thiếp nào dùng thì dọn khi về nhà.
  - Bưu thiếp khi về: tấm nhỏ trượt vào mép phải màn vườn (`WalkPostcardView`, không chặn gì): ảnh + câu bé viết (LLM, `BrainService.AskWrite` + `WalkMind.PostcardFacts`, ≤ 110 chữ, viết 1 lần) hoặc dấu chân nếu chưa có bộ não AI, kỷ vật, tem ngày / giờ / tuyến / trời. Chạm thì mở album, không chạm thì tự trượt đi (vẫn nằm trong album, tối đa 60 tấm).
  - Album bưu thiếp (`GardenUi.ShowPostcards`): 1 tấm to mỗi lần, lật trước / sau, ảnh nạp khi lật tới. Sổ tay Phase 1 thêm trang "Đi dạo" (cạnh Nhật ký): số chuyến, bạn thú, nút xem bưu thiếp, danh sách kỷ vật (chưa tìm thấy thì ??? mờ).
  - Test mới `WalkPostcardRulesTests` (5) + `WalkPostcardServiceTests` (5): 1086 / 1086 qua. Chưa chạy thử trong Unity: vị trí nút, ảnh chụp ra đúng cảnh (URP + camera phụ), tấm thiếp ở vườn.

- **15/12/2026 — Dạo cùng bé, mốc 7: ráp model, hiệu năng** (GDD G51):
  - 8 ô model mới nhóm `PropGroup.Walk` trong `PropCatalog`: `Walk_Bench`, `Walk_Lantern`, `Walk_Signpost`, `Walk_Fence`, `Walk_Lotus`, `Walk_MossStump`, `Walk_Wildflowers` (bỏ 23/12, hoa mọc thành dải bằng code), `Walk_Dandelion` (file vào `Resources/Garden/Props`). Thú trên đường (`Critter_*`) đã nối từ mốc 3 (`Resources/Garden/Models`).
  - `WalkScenery.Build(map, models)`: ô nào có file thì cảnh chỉ ghi chỗ đặt (`WalkScene.Placements`: vị trí, hướng, chiều dài đoạn rào) và bỏ bản code; chỗ ngồi, biển ngã rẽ, đèn sáng ban đêm, vật cản giữ nguyên nên bé vẫn ngồi / ngó / tránh như cũ. Ghế nhìn ra cảnh, biển nhìn về ngã rẽ, đèn nhìn ra lối, đoạn rào giãn khít từng khúc, sen nổi trên ao, gốc rêu ở góc nấm, cụm hoa model xen hoa code.
  - `WalkWorld` gắn model qua `PropModels.Mount` (tự co cỡ, đặt gốc, quay mặt) rồi gộp lô chung với cây / đá. Món thấp sát đất không đổ bóng.
  - Cầu gỗ và đá bước giữ bản code (chân bé bám đúng mặt cầu cong và từng viên đá), bỏ khỏi danh sách cần gen.
  - Máy yếu (chất lượng thấp nhất hoặc RAM dưới 2,5 GB, cùng mốc với vườn): cỏ gần tắt ở 14 m / cỏ xa 30 m (thường 20 / 40), hoa nấm đá nhỏ tắt ở 38 m (thường 52), mưa còn nửa số hạt.
  - Test mới `ModelSlotsReplaceCodeBuiltProps`, `YawHelpersMatchUnityConvention`: 1088 / 1088 qua. Chưa thử trong Unity với file model thật.

- **15/12/2026 — Đấu 1vs1 (gộp từ nhánh `phase-1v1`, GDD G52)** (Dat: "chỉ một mode, đối thủ là người chơi khác hoặc bot … tái dùng đòn PvE, chỉ đổi camera"):
  - Logic chung `Battle/Duel/`: `DuelSimulation` (2 `Hunter` trên bãi tròn, luật đòn PvE, tất định), `DuelCommand` (gói 3 byte gửi mạng), `IDuelController` + `LocalController` / `BotController` / `RemoteController`, `DuelSession` (trận trên máy hoặc chạy lại theo máy chủ), `DuelGestures` (chạm / vuốt tới / vuốt lùi / vẽ vòng / kéo chạy). Hàm dùng chung tách ra `HuntMath`.
  - Mạng: `Online/DuelMatch.cs` thay `ServerMatch`; giao thức v6 (`cmd` thay `swipe`), `IDuelFeed` thay `IMatchFeed`. Máy chủ `MatchService` dùng `DuelMatch`, người chơi ảo sau 6 s chạy `BotController`.
  - Màn: `Battle/View/DuelScene.cs` (camera nghiêng 45°, đọc cử chỉ), `DuelHud.cs` (thẻ 2 bé, đồng hồ, chip chiêu, vệt ngón, vòng vẽ, kết quả), `DuelFx.cs` (dùng lại `MoveFx` theo loài × hệ). `SceneFlow.EnterRanked` mở `DuelScene`.
  - Xóa PvP cũ: `ServerMatch`, `RankedMatchView`, `RankedOpponent`, `BattleScene.EnterRanked`, `BotPlayers.ToRanked/BotFor`, tin `swipe`.
  - Test: `DuelSimulationTests`, `DuelBotTests`, `DuelGestureTests`, `DuelNetTests` (lockstep 2 máy khớp bit), test máy chủ đánh qua `DuelSession`; `FeaturesTests` giữ PvP mặc định tắt. Đo: `cd Tools/DuelBalance && dotnet run -c Release -- 24`.
  - Sảnh đấu trường mới `ArenaLobby` (thay thẻ chữ cũ), đấu tập với bot (`SceneFlow.EnterDuelPractice`, nút DEV "Đấu tập 1vs1"), người chơi ảo mọi hệ, HUD + thẻ kết quả đẹp hơn (GDD G52).
  - Chưa thử trong Unity (container không có Unity): camera 45°, cảm giác cử chỉ, `DuelFx`, bố cục sảnh / HUD / thẻ kết quả. Bật `Features.Pvp` ở bảng DEV rồi vào cổng đấu trường. Ngưỡng cử chỉ ở `DuelGestureConfig`, góc camera ở `DuelScene.CamPitch/CamTurn/CamFov`.
  - Cân lại 1vs1 (15/12): mỗi hệ 45–55% ở mọi giai đoạn, khắc hệ ×1,08 / ×0,93 (cặp khắc ~62–77%), tách hệ số chiêu cấp 2 (`BigSkillMul`) + hồi khiên từ Adult (`AdultGuardCooldownMul`). `Tools/DuelBalance` đọc số thử qua biến môi trường (`DUEL_SKILL`, `DUEL_SKILL2`, `DUEL_ULT`, `DUEL_MELEE`, `DUEL_SHIELD`, `DUEL_GUARDCD`, `DUEL_GUARDCD2`, `DUEL_GUARDCUT`, `DUEL_WEAK`, `DUEL_RESIST`, `DUEL_STAGES`). Test `ElementRoundRobin_EveryStage_Balanced_CountersNotDecisive` giữ mỗi hệ 38–62% và không cặp nào quá 85%. *(22/12/2026: số này đo lúc cho 5 hệ chỉ số y nhau nên không giống trận thật; đã cân lại bằng chỉ số thật và thay test, xem mục 22/12 cuối file.)*

- **16/12/2026 — Leo tháp "Tháp Bóng Đêm" (nhánh `phase-1v1`, GDD G53)** (Dat: "làm thêm 1 mode tương tự 1v1 … chế độ leo tháp … 100 tầng … quái hoặc thú dữ tợn như phản diện … Boss mỗi 10 tầng … mỗi 10 tầng 1 chủ đề"; duyệt kế hoạch "làm hết như kế hoạch đi"):
  - Dữ liệu + tiến độ (`Battle/Tower/`): `TowerBook` (10 chủ đề, 100 tầng, hệ số độ khó ở `TowerConfig`), `TowerService` (sao, thử thách, rương, danh hiệu, Coin, giới hạn đánh lại / ngày; lưu trong file lưu của bé), `TowerFights.Build` (dựng trận theo tầng: quái hay bé nhiễm bóng, chọn hệ khắc, trùm, luật bãi).
  - Trận (`DuelSimulation` partial): `.Monster.cs` (1 bên là quái Săn quái: lấy đà vùng đỏ chỉ-báo, cắt đòn bằng cào thường — có `Braced` để không khóa quái mãi, thế đứng + phá thế, quái con của trùm), `.Boss.cs` (2 giai đoạn, nổi giận, Chúa Tể Bóng Đêm đổi hệ), `.Hazards.cs` (10 luật bãi, rng riêng nên trận vẫn tất định). Bot tránh vùng hại, mù trong sương.
  - Màn: `TowerMap` (bản đồ cuộn dọc + thẻ tầng + giới thiệu trùm), `DuelScene` nhận `DuelOptions.Tower` (bãi tròn theo chủ đề, sương theo chủ đề, quái / bé nhiễm bóng, quái con, đồ cố định: cột pha lê, vũng lầy, cột đèn), `DuelFxTower` (hiệu ứng luật bãi + đòn quái + trùm), `VillainLook`, thẻ kết quả có 3 sao. `SceneFlow.OpenTower` / `EnterTowerFloor`, nút "Leo tháp" ở sảnh đấu trường, mục Leo tháp ở bảng DEV ▸ Săn. 5 bãi mới dựng bằng code trong `ArenaBuilder` (style 5–9).
  - Test: `DuelMonsterTests`, `DuelBossTests`, `DuelHazardTests`, `TowerFightTests`, `TowerCurveTests`, `TowerBookTests`, `TowerServiceTests`.
  - Đo độ khó: `cd Tools/TowerBalance && dotnet run -c Release -- 40 0.6` (40 trận mỗi tầng, bot người chơi tay nghề 0,6 cùng giai đoạn; thêm `from to` để đo 1 đoạn tầng; `grid 20` thử bảng hệ số quái; biến môi trường `TOWER_MONHP`, `TOWER_MONATK`, `TOWER_NOHAZ=1`). Kết quả lúc chốt: khối 94 / 82 / 90 / 80 / 90 / 88 / 71 / 65 / 81 / 68%, trùm 60 / 60 / 45 / 38 / 85 / 68 / 35 / 25 / 45 / 30%.
  - Chưa thử trong Unity (container không có Unity): bố cục bản đồ tháp, hình quái trong màn đấu 1vs1, bé nhiễm bóng, 5 bãi mới, hiệu ứng luật bãi, sương / tối theo chủ đề. Thử nhanh: bảng DEV ▸ Săn ▸ **Bản đồ tháp** (chạy cả khi cờ tắt), **Qua 9 tầng** rồi đánh tầng 10 để xem trùm, **Mở hết (1 sao)** để xem các chủ đề sau.

- **16/12/2026 — Hồ sen + suối chảy thật, chuồn chuồn, sen nở theo giờ, bé vọc nước** (Dat: "hồ sen vẫn thế, tôi cần suối chạy thật (có dòng chảy)", rồi "làm dòng nước nhìn thật hơn, ao nước cũng vậy. có chuồn chuồn bay trên mặt hồ. + sen nở theo ngày. Bé có thể vọc nước ở cả dòng suối lẫn ao sen"):
  - Lý do lần sửa 13/12 không thấy: chỉ đổi phép tính trong shader nước, hình hồ + cây không đổi, bóng mây chỉ nhạt bớt. Giờ: 4 khóm sen (`PropKind.Lotus`, ô `Plant_Lotus`), bỏ hẳn bóng mây trên mặt nước + đáy hồ, màu xanh ngọc.
  - Suối chảy: 2 lớp gợn trôi xuôi dòng theo hướng chảy (UV1), gờ nước sáng, bọt li ti trôi, thác vệt trắng, vũng chân thác (`GardenTerrain.PoolAt`) gợn tròn + bọt, cửa suối loang ra hồ, tiếng suối theo khoảng cách (`LoopId.Stream`), bụi nước / bọt / hơi nước ở thác (`GardenWaterfallFx`).
  - Nước thật hơn (`PawAIWater.shader`): Fresnel, mép xa soi hàng cây, vân nắng dưới đáy chỗ nông (caustics), thêm lớp gợn mịn mặt ao, ánh nắng loang, nước nông trong hơn, gợn vòng khi nước bắn (`_PawAISplash0..2`, `GardenScenery.Splash`).
  - Sen nở theo giờ (`LotusBloom`, `GardenLotusBloom`): hé lúc tờ mờ sáng, nở xòe buổi sáng, khép dần từ đầu giờ chiều, chiều tối thành nụ, mưa khép bớt; 6 mức lưới dựng sẵn. Chỉ với sen dựng bằng code (có model `Plant_Lotus` thì không).
  - Chuồn chuồn (`DragonflyFlight`, `GardenDragonflies`, ảnh `AtmosphereTextures.DragonflyAtlas`): 3 con ban ngày không mưa (máy yếu 2), đứng khựng, vụt đi, chấm đuôi xuống nước (gợn vòng), đậu lên bông sen / ngọn cỏ nến, bé tới gần thì bay.
  - Bé vọc nước (`HabitKind.PawWater`, `WaterPlay`): mèo / chó / cáo / hổ / gấu ra bờ suối hoặc bờ ao sen (chỗ đứng tính sẵn: bờ khô, không dốc, chân với tới mặt nước), khom nhìn, khều nước 4 lần (giọt bắn, vòng bọt, gợn vòng, tiếng tõm), ngồi nghỉ. Là trò chơi: bé buồn / mệt thì thôi; mưa gần như không.
  - Test: `PondLifeTests`, `TerrainTests`, `SceneryTests`. Chưa thử trong Unity: shader nước chưa được Unity dịch (container không có trình dịch HLSL), cảm giác dòng chảy, cỡ chuồn chuồn, bông sen, dáng bé khều nước, FPS máy Android tầm trung. Thử nhanh: bảng DEV ▸ "Làm tập tính" tới "PawWater"; đổi giờ trong DEV để xem sen nở / khép.

- **16/12/2026 — Bật đấu 1vs1 + Leo tháp trong game** (Dat: "bật lên trong giao diện game luôn"):
  - `Features.Pvp` + `Features.Tower` mặc định bật, không còn tính là gác lại (`IsPhase1` / `DeferredOn` chỉ đếm 8 tính năng còn gác). Các tính năng gác khác giữ nguyên.
  - Sửa: cổng đấu trường trước chỉ dựng khi có sân tập; sân tập đang gác nên cổng không bao giờ hiện. Giờ `GardenBuilder.BuildArenaGate` dựng cổng ở sân sau, cạnh hòm thư, cả khi sân tập ẩn.
  - Hiện thêm theo PvP: mẹo bong bóng "Cổng đấu trường ở sân sau…" (không còn chờ mẹo sân tập), câu hướng dẫn bước "Ra ngoài chơi", mẹo hòm thư nói "cạnh cổng đấu trường", dòng rank / học đánh trong bảng DEV. Nhiệm vụ đấu PvP vẫn ẩn vì nhiệm vụ ngày còn gác.
  - Test: `FeaturesTests`, `TipTests.Discovery_Phase1_NoShop_WalkAndArenaBack`, `DailyTests.Phase1_NoPvpOrTrickQuests` (tắt riêng PvP). Chưa thử trong Unity.

- **16/12/2026 — Mèo chớp mắt** (Dat: "làm cho mèo nháy, chớp mắt được ko"; GDD G55):
  - Mắt mèo Hunyuan vẽ sẵn trong texture nên không tự nhắm được. Thêm **tấm mí lông** cho từng mắt: `Tools/Blender/eye_lids.py` tự dò 2 mắt trên texture (màu mống mắt + đồng tử tối, mặt trước đầu, bỏ trăng trán / vây / mũ), dựng lưới mí ôm sát mặt đầu, màu lấy từ lông ngay trên / dưới mắt, ghi `Resources/Pets/Lids/<model>.txt` cho cả 12 model mèo (ảnh kiểm tra: `--preview`). Model đổi / gen lại thì chạy lại script (`-- --all`).
  - Game: `EyeLidData` (đọc file, kiểm tra, công thức khép mí, ghép toạ độ bằng 3 xương mốc đầu / chóp đầu / mõm nên Unity nhập FBX xoay trục / đổi đơn vị vẫn đúng chỗ), `ModelLids` (dựng lưới, gắn xương đầu lúc còn dáng gốc trước khi DNA co giãn), shader `PawAI/ModelLid` (chỉ vẽ phần đã khép: mí trên hạ, mí dưới nhích lên, gặp nhau thành đường ◡ + viền mi tối; màu lông DNA y như ModelSkin, nhợt / bẩn / ướt / lóe sáng tiến hóa theo thân). Mở mắt thì tắt hẳn renderer.
  - Nhịp chớp `BlinkRhythm` (dùng cho cả thân da liền lẫn mắt khối): chớp nhanh mỗi 2,5–6 giây, thỉnh thoảng chớp đôi; buồn ngủ chớp dày + chớp chậm; vui / được vuốt chớp thưa, hay chớp chậm; nhìn chủ (ngoái nhìn camera, được vuốt) hơn 1,2 giây thì **chớp chậm "yêu"** (nheo nửa mắt, nhắm hẳn ~1 giây, mở chậm), không quá 1 lần mỗi 9–14 giây; ngủ nhắm suốt. Lim dim khi buồn ngủ / ốm / được vuốt vẫn theo độ mở mắt cũ, giờ hiện thật trên model.
  - Test: `BlinkTests` (nhịp chớp, chớp yêu, ngủ, công thức mí, ghép toạ độ, đọc file hỏng, kiểm 12 file mí đi kèm). Chưa thử trong Unity: shader mí chưa được Unity dịch, mí có thể hở / lệch nhẹ ở mắt phía đầu quay đi (Teen, Adult Lửa), mí Ultimate Thép sát mũ sắt.

- **16/12/2026 — HUD kiểu B: gọn, 1 màu nhấn, menu chân mèo góc dưới phải** (Dat: "style nhiều màu xấu quá, và cách chọn cũng khó", chọn B; rồi đổi: "chạm vào bé thì mất tương tác touch bé", "Nút chân mèo nhưng làm góc bên phải dưới"; GDD G57):
  - `UiTheme` (UiKit): nền kính tối, chữ trắng, 1 màu nhấn vàng (`Accent`); nút / chip / ruy băng theo `UiTheme.Face` (vàng cho Mint / Sun / Gold, kính tối cho các kiểu còn lại). `UiTheme.Main` giữ màu cũ cho thanh máu, hệ.
  - Bong bóng chọn (`GardenUi.ShowChoice` / `ShowLive`, gồm khay đồ ăn G56): lựa chọn đầu vàng, giữa kính tối, "Thôi" mờ. Mẹo, thông báo, toast, huy hiệu thẻ, ô nhập chữ, sổ tay, thẻ hướng dẫn, mẹo săn quái, nút tầng tháp đổi theo nền tối.
  - `GardenHud`: chip tên + Coin kính tối; nút chân mèo màu nhấn góc dưới phải (`MailButton`, chấm đỏ khi hòm thư có quà); gợi ý "Chạm để chọn việc ›" 3 lần đầu (`PlayerPrefs PawAI.MenuHintLeft`). Bỏ nút trò chuyện + hòm thư trên cùng. Bước hướng dẫn "Hòm thư" chỉ vào nút chân mèo.
  - `ActionMenu` (mới): nút chân mèo → `SceneFlow.OpenActionMenu` bung cột nút phía trên, chữ bên trái; nút gọi lối vào cũ (`GardenScene.OpenFoodMenu`, `PlayBall`, `OpenChat`, `OpenAdventure`, cổng sân sau, `OpenPetBook`, `OpenSettings`). Chạm bé giữ nguyên (mừng / vuốt ve). Không đổi luật cho ăn / chơi.
  - Test: 1211 logic + 10 máy chủ qua, compile check qua (HUD là code giao diện, không có test logic riêng). Chưa thử trong Unity: cột nút có chạm mép trên khi đủ 7 mục ở máy màn thấp, độ tương phản chữ trắng trên nền kính tối ở cảnh trời sáng, thẻ cũ còn chỗ nền trắng chữ trắng (nếu thấy chữ "biến mất" thì chụp màn gửi).

- **16/12/2026 — Chưa tiến hóa vào hệ thì chưa có chiêu hệ** (Dat: "Bé đang baby nhưng lại có skill hệ rồi. Vòng pve trước đang hệ ánh sáng, qua bên vòng tiếp lại hiện steel"; GDD G58):
  - Nguyên nhân: `BattleSession.KitOf` lấy hệ theo dạng đang nghiêng từ Child, nên bé Child / Teen đổi chiêu hệ mỗi khi độ nghiêng đổi. Giờ trước Adult hệ = None; `BattleKit.For` cũng bỏ dạng khi chưa tới Adult nên máy chủ + đối thủ 1vs1 theo cùng luật.
  - Child / Teen: Chiêu riêng không hệ (sóng chấn quanh mình khi săn / 1vs1, "Chiêu riêng" ở sân tập), chưa có khiên hệ. Chữ khóa trên nút / gợi ý đổi thành "mở khi lên Adult"; sổ chiêu hiện Chiêu riêng đã mở ở Child.
  - Test: `BattleSessionTests.SkillsUnlockWithEvolution_BabyOnlyBasic_ElementOnlyAfterEvolvingIntoIt`, `ElementSkillTests.Kit_UnlocksByStage`. 1211 logic + 10 máy chủ qua, compile check qua. Chưa thử trong Unity. Máy chủ cần deploy lại để trận 1vs1 online theo luật mới.
- **16/12/2026 — Ăn chậm + tiếng ăn theo món, nhà quay ra vườn, ổ ngủ cạnh nhà, bé lội suối** (Dat: "Tốc độ ăn nhanh quá. Và âm thanh đang ăn cũng đang nghe ko ăn nhập gì. Layout vườn cũng đang k hợp lý. Ổ ngủ phải cạnh nhà chứ sao lại trước nhà. Và bé ngủ cũng chưa đúng ô. Suối thì bé chưa đi lên chơi dc và chưa có hiệu ứng dòng nước"):
  - Bữa ăn (G56): `FoodBook` chậm hơn (bữa từ tốn ~18–35 s, ăn vội ≥12 s, mỗi miếng ≥1.4 s, có nghỉ); `MealCues` phát tiếng theo nhịp miếng và theo món (hạt giòn, táo/quả giòn, cá xé mềm, cháo/sữa liếm, tiếng nuốt); âm thanh tổng hợp mới trong `SoundSynth`. Uống nước ở hồ chậm hơn (lần liếm từng tiếng).
  - Vườn: nhà quay cửa ra vườn (`GardenSpots.HouseYaw = 90`), chòi ngủ đứng cạnh nhà, sửa toạ độ ổ trong chòi (`NestInBox` sai dấu); khi tải game mà bé đang ngủ thì đặt bé lên đệm.
  - Suối: `WaterPlay.WadePath` chọn đoạn lội; bé bước xuống suối, lội theo dòng, rình và vồ nước, lên bờ rũ lông (`GardenHabits` pha 10–15). `PetBrain` tính giờ thói quen theo `plan.Seconds` (trước bị cắt ở 16 s). Shader nước suối thêm vệt dòng chảy sáng cả ban đêm; luôn có vài lá trôi trên suối (`GardenLeaves`).
  - Test: 1214 logic + 10 máy chủ qua, compile check qua. Chưa thử trong Unity (shader suối chưa được Unity dịch).

- **16/12/2026 — Đếm ngược 3 · 2 · 1 · "ĐÁNH!" đầu trận** (Dat: "leo tháp trước khi bắt đầu nên đếm ngược 3 2 1. Hiện tại chưa xong giới thiệu đã lao vào đánh"; GDD G59):
  - `FightCountdown` (C# thuần): chờ phần giới thiệu xong rồi 3 · 2 · 1 (0,75 giây mỗi số) · "ĐÁNH!". Trước "ĐÁNH!" trận chưa chạy, chạm / nút chưa nhận, 2 bên thở tại chỗ.
  - `DuelScene` (Leo tháp + 1vs1 + đấu tập): màn VS chạy hết (`DuelHud.VsSeconds` 2,2 giây) rồi mới đếm; VS không tự hiện "ĐÁNH!" nữa. Trận qua máy chủ: chỉ báo sẵn sàng sau "ĐÁNH!", máy chủ chờ cả 2 bên (đối thủ chậm hơn thì hiện "Chờ đối thủ vào trận...").
  - `HuntScene` (ải săn quái): tên ải 1,6 giây rồi đếm; Mẹo lần đầu, nhắc nút, nút chiêu / Tự đánh chờ tới "ĐÁNH!".
  - `DuelHud.Count` / `HuntHud.Count`: số lớn giữa màn nảy to rồi co, tiếng chuông (số 1 cao hơn), "ĐÁNH!" kèm tiếng vào trận.
  - Test: `FightCountdownTests`. 1221 logic + 10 máy chủ qua, compile check qua. Chưa thử trong Unity.

- **17/12/2026 — Đánh theo tay: lướt né, né chuẩn, đỡ đòn, vẽ ấn** (Dat: "phụ thuộc vào thao tác tay ... lực chiến thấp vẫn có thể thắng lực chiến cao nếu thao tác tốt", "Giữ tự cào"; GDD G60):
  - Logic: `HandPlay` (lướt 2 lượt, né chuẩn, phản đòn mạnh, lóe vàng, hạng nét vẽ), `HuntSimulation.Roll / Tap / Parryable / WitchLeft`, chiêu nhắm theo chỗ vẽ (`Skill(rune, aimX, aimY)`), `DuelSimulation` lướt / đỡ / đối thủ hở, `DuelCommand` thêm Dodge + hạng nét (server cần deploy lại), bot biết lướt và đỡ.
  - Thao tác: `DuelGestures` viết lại (chạm, vuốt, giữ yên, vẽ ấn, kéo), dùng chung Săn quái / 1vs1 / Leo tháp; `RunePath`, `RuneCoach`.
  - View: `GestureLayer` (vệt tay, vòng giữ, bảng ấn hướng dẫn có sao chổi chạy theo nét, ấn lóe khi vẽ trúng, gió khi vuốt), `RuneGlyph`; vùng đỏ lóe vàng (`HuntFx`, Leo tháp); lăn khi lướt (`HunterView`); HUD 1vs1 5 ô chỉ xem, HUD săn quái thêm ấn trên nút + vạch lướt + nút Vồ sáng vàng lúc đỡ được.
  - Test: `DuelGestureTests` viết lại, `HandPlayTests` mới. 1229 logic + 10 server test qua, Unity compile ok. Chưa thử trên máy thật.

- **17/12/2026 — Gắn 18 model Hunyuan mới** (Dat: "tôi đã push lên rồi, bạn kiểm tra và đặt tên lại, sau đó gắn vào repo và game cho tôi nhé"):
  - Raw GLB: nhánh `raw-glb`, `Art/RawGlb/` đổi tên theo nội dung (kiểm từng file bằng ảnh render).
  - Đi dạo: 8 đồ `Walk_*` → `Resources/Garden/Props/`, 7 bạn thú `Critter_*` → `Resources/Garden/Models/` (cá xoay 90° cho đầu ra +Z). Slot đã nối sẵn từ trước nên không đổi code.
  - Vườn: `Tree_Birch` (thay cây bạch dương code), `AdventureSign` (biển Thám hiểm, `GardenBuilder` tự dùng model).
  - Bãi săn: `Rock_Grey_Large` / `Rock_Grey_Medium` (fit sẵn cỡ đá Rock_Large / Rock_Medium). `ArenaScene.ModelSwap` thay đá ở chương 1 và 3 (chương 3 tô xám xanh `#7E8C90`); vườn và đường dạo giữ đá cũ.
  - Catalog fit: `Tools/Blender/garden_templates/walk_slots.json`.
  - Test: 1221 logic qua, compile check qua (cả RELEASE_CHECK). Chưa thử trong Unity: cỡ bạn thú, hướng mặt ghế / biển / đèn, màu đá xám dưới tô chương.

- **17/12/2026 — Vườn rau, góc cát, sắp lại vườn, khay ăn, menu chọn** (Dat: "Vườn cây hơi xấu, khó click... Bãi cát xấu... nhà gỗ như cũ... khay thức ăn bấm vào chọn fill món gì... Menu chân mèo cũng đang bị lỗi và hơi xấu. Làm lại HUD style của các menu chọn"; góp ý layout 11:35 và 11:49):
  - Sắp lại vườn (`GardenSpots`, `GardenModel.CreateDefault`): nhà gỗ quay lại 0° sát rào trái (cửa +X); chòi ngủ sát hông nhà phía camera, xoay `BedYaw -90` cho cửa chòi cùng hướng cửa nhà; khay ăn trước cửa nhà; ổ trứng giữa vườn (0,9; −0,9); ghế đá dưới dãy 3 lồng đèn giữa sân tập và hồ (tự quay ra ao); vườn rau sau nhà gỗ sát góc cát; cối xay gió lên sân sau góc trái; góc trước bên trái để trống (sân chơi sau này). `GardenTerrain.TerraceZ` thêm `FarmBay` (chân dốc bên trái lùi ra sau) cho đất vườn rau bằng phẳng.
  - Cổng vườn bướm tạm tắt: `Features.FlowerArch = false` (Ánh sáng ra lồng đèn, cửa hàng ẩn cổng hoa); bướm giữ nguyên.
  - Khay ăn: khay gỗ tròn trống dựng bằng code (bỏ model FoodTray có táo), chạm để chọn món (bỏ kéo thả); món chọn hiện ngay trong lòng khay (`GardenBuilder.TrayFloor`, tô lệch về phía bé). Vùng chạm khay ở lớp `TapOnlyLayer` 30 để NavMesh bỏ qua.
  - Vườn rau: luống đất là lưới cong có rãnh + cục đất, cây theo từng loại đẹp hơn, chạm cả luống / cả vùng đất quanh luống đều trúng (`FarmView.PlotAt`). Góc cát: cát tô trên mặt đất có viền lượn, đá nửa chìm + sỏi + cào.
  - Bé ngủ / chạm: chạm trúng bé được ưu tiên trước chòi (`GardenInputRouter.PetUnderFinger`), bé ngủ trong chòi chạm gần hình bé cũng tính.
  - Menu: menu chân mèo viết lại (bảng kính tối bám theo nút, không tràn màn), `GardenUi.ShowChoice` / `ShowTiles` (thẻ 2 cột có icon) cùng một style; icon mới trong `UiIcons`.
  - Test: 1237 logic + 10 server qua (sau khi gộp nhánh cổ / đuôi / tiếng ăn), compile check qua. Chưa thử trong Unity: hình menu, bé nằm trên đệm chòi đã xoay, ưu tiên chạm bé, luống rau / cây, đá góc cát, ghế dưới lồng đèn, khay trống + món trong khay, NavMesh quanh khay.

- **17/12/2026 — Mở game nhìn toàn vườn, tắm đa dạng + lau khăn, chỗ đào kho báu, âm thanh ăn / chạm, ăn chậm, đuôi + cổ** (Dat: "Intro khi vừa mở game: hiện tổng quan khu vườn với layout và bé đúng thực tế, sau đó zoom từ từ về bé", "Thay đổi các âm thanh đang dùng khi bé ăn hoặc touch vào bé, nghe ko tự nhiên", "Giảm tốc độ ăn của bé lại (hình ảnh) chứ k phải tăng số giây duration", "Làm đẹp hơn chỗ đào kho báu mỗi ngày", "thêm việc lau cho bé sau tắm ... chui vào 1 bụi cây sạch nào đó để lau người ... thỉnh thoảng thôi", "thỉnh thoảng cho bé bơi ra xa tắm full người luôn (việc này tuỳ vào brain bé muốn như nào lúc đó)", "Model phần đuôi và mông ... ko liền mạch", "từ teen trở lên ... cứng phần cổ ngước cố định qua trái"; GDD G61):
  - Mở game (`CameraIntro`, `GardenCamera.PlayIntro`, `GardenScene.PlayOpeningView`): camera bắt đầu trên cao giữa vườn thật (khung vừa cả 4 góc vườn theo màn hình, màn dọc cắt bớt 2 mép), giữ 1,4 s và xoay nhẹ, rồi lượn 5,2 s về bé: khoảng cách co đều theo log, tâm nhìn về bé sớm, dừng đúng góc camera đã lưu. Chạm / kéo / cuộn = tua nốt trong 0,9 s. Sương mù lùi theo camera (`GardenAtmosphere.FogPush`) để toàn cảnh không mờ.
  - Âm thanh (`SoundSynth.Mouth`, `Sfx`): mỗi tiếng ăn + tiếng mèo có nhiều bản, chọn không lặp liền; nhai dựng lại (hạt vỡ + tiếng hàm qua miệng khép), tiếng ướt, liếm có bọt; tiếng mèo theo cỡ mèo (formant, rung nhẹ, hơi thở theo nhịp); grừ grừ hơi thở khác nhau; chạm bé không còn đáp đúng 1 tiếng.
  - Ăn chậm (`PetController.Meal`, `Meals`): mỗi miếng kéo 1 nhịp động tác từ tốn (thời lượng bữa giữ nguyên), nhịp hàm thưa hơn, tiếng nhai khớp lại lúc hàm khép.
  - Đuôi + cổ (`TailSkin`, `HeadAim`, `PetModelPostprocessor` v2, `CreatureMotion`, `QuadMotion`): đuôi chia độ uốn gốc vào khúc 1 (0,3), sửa trọng số da đuôi lan vào mông lúc import (model sẽ import lại); Teen / Adult / Ultimate đo góc đầu bị nướng sẵn trong mesh (từ dữ liệu mí mắt) rồi xoay bù qua cổ + đầu, mặt nhìn theo chỗ bé nhìn thay vì ngước trái cố định.
  - Chỗ đào kho báu (`DigSpotGen`, `DailyViews.TreasureSpotView`, `GardenScene` DigScene): thay ụ cầu + dấu X đỏ + bi vàng xoay bằng ụ đất mới xới ôm dốc vườn (giữa ẩm, mép khô nứt, vụn đất, sỏi, rễ cây), góc nắp rương gỗ sồi chôn nghiêng ló lên thỉnh thoảng lóe sáng. Đào: bé cào luân phiên 2 chân trước, văng đất + bụi, ụ lún thành hố, rương trồi lên, nắp mở ra vàng + đá quý, xu nảy ra, bé ghé nhìn; thông báo quà hiện đúng lúc mở; rương chìm, hố lấp sau.
  - Tắm (`BathMood`, `BathRules`, `PondBathView`, `PetBrain`, `InstinctService.BathMindNow`): mỗi lần tắm bộ não chọn kiểu tắm + cảm giác lúc chạm nước + cách làm khô, theo loài, tâm trạng, độ thích nước, tính cách (ưa chải chuốt, gan dạ, ham chơi, lười, bám chủ...), giờ trong ngày (sáng sớm / đêm lạnh hơn), mưa, nắng, độ bẩn, sức, và lần tắm trước (kiểu vừa tắm, vừa kêu lạnh thì lần sau ít lặp).
    - Kiểu mới **Bơi xa** (`BathStyle.SwimFar`): bơi vòng dài ra phía xa hồ, ngụp cả người ở đầu xa, trồi lên lắc đầu văng nước, ướt sũng (+7 s).
    - Cảm giác: Lạnh (run, càu nhàu, như cũ nhưng ít hơn nhiều), Tò mò (vỗ mặt nước), Thích (liếm nước uống, ngáp), Vui (nhảy tung tóe).
    - Làm khô: tự chải lông tại chỗ (thường gặp nhất); nếu bạn bảo bé đi tắm thì đôi khi bé lên bờ ngồi ướt run chờ bạn lau: khăn gấp đặt cạnh bé, xoa tay lên lưng bé thì khăn chạy theo tay, lông khô dần, khô hẳn thì bé vui (`CareKind.Towel`: +vui, +tình thân "lau khô sau tắm", tập Chăm sóc, bộ não nhớ thích hồ hơn); thỉnh thoảng bé tự chui vào bụi cây gần nhất cọ người cho khô (`HabitKind.BushDry`, lá rung, giọt nước, ra ngoài xù lông); trời nắng / loài vảy thì ra nằm phơi nắng.
    - Khăn: `TowelGen` (khăn kem sọc xanh, mép viền, rủ theo lưng), `TowelView`, `PetController.Towel` (đo lưng bé từ mesh thật để khăn nằm trên lông).
    - DEV overlay: bảng tắm hiện kiểu / cảm giác / cách khô lần này + đang chờ lau.
  - Test: `CameraIntroTests`, `DigSpotTests`, `BathMoodTests`, thêm trong `AudioTests`, `MealTests`, `ModelShapeTests`. 1257 logic qua, compile check qua. Chưa thử trong Unity: nhịp camera mở game trên máy thật, tiếng mới, đuôi / cổ sau khi import lại model, cỡ khăn trên từng loài, bé chui bụi.

- **17/12/2026 — Model mới hiện xám trơn trên Android + chòi ngủ quay ngược** (Dat: "Build Android tối 17/12 cho thấy chưa gắn model vào hết: vài model trong vườn hiện màu xám xanh trơn, không có texture", "Chòi ngủ cũng bị ngược"):
  - Nguyên nhân xám: Unity không phải lúc nào cũng gắn ảnh nhúng trong FBX vào vật liệu, nên game gắn ảnh riêng `Resources/ModelTextures/<Tên>_Albedo` (`ModelTextures.Fill`, mọi chỗ nạp model đều gọi). 19 model gắn ở commit b0c14d9 có ảnh nhúng nhưng thiếu ảnh riêng này. Đã thêm (chép đúng từng byte ảnh nhúng, đã render Blender kiểm UV từng model): `Tree_Birch`, `AdventureSign`, `Rock_Grey_Large`, `Rock_Grey_Medium`, `Critter_Deer / Duck / Duckling / Fish / Frog / Rabbit / Squirrel`, `Walk_Bench / Dandelion / Fence / Lantern / Lotus / MossStump / Signpost / Wildflowers`. Ảnh GLB gốc (nhánh `raw-glb`, 4096²) theo UV khác (bộ fit giảm lưới rồi nướng lại ảnh 1024²), nên không dùng thẳng được.
  - Vật liệu: cảnh vật đổi sang shader `PawAI/Model` (lấy ảnh từ vật liệu), đồ vật giữ URP Lit; cả 2 qua `ModelTextures.Fill` trước nên có ảnh là đủ màu.
  - Chặn tái phát: `garden_slots.py fit / export` tự chép ảnh nhúng ra `Resources/ModelTextures` khi FBX ra trong `Resources/` (`--tex-dir` cho chỗ khác); `ModelTextureCheck` (menu **PawAI ▸ Kiểm model ngoài**, và tự chạy trước Build Android / iOS): tự chép ảnh nhúng còn thiếu, báo vật liệu không phải shader URP / PawAI; `ModelTextureTests`: mọi FBX trong `Garden/Models`, `Garden/Props`, `Battle/Monsters`, `Pets/Species` phải có ảnh riêng, ảnh nhúng JPEG phải trùng ảnh riêng.
  - Chòi ngủ: file `Zone_Bed.fbx` có mặt mở ở -Z, bộ khớp đồ vật (`PropCatalog.Fit`, FaceCamera) xoay thêm 180°, nên `BedYaw -90` đưa cửa chòi quay vào hàng rào trái. Nay `BedYaw = 90`: cửa nhìn +X ra giữa vườn như cửa nhà gỗ; chỗ bé đứng trước cửa chỉnh thẳng đệm. Test `SleepHut_DoorFacesGardenLikeHouseDoor_AfterPropFitTurn` dùng khung bao thật của model.
  - Ô model còn dựng bằng code (chưa có file, nhánh `raw-glb` cũng chưa có GLB): đồ vật `Zone_Shop`, `Mailbox`, `Dummy_0` (`Dummy_1/2` không bắt buộc), `ArenaGate`, `NotebookStump`, `FarmBed`, `Prop_FruitBasket`, `Prop_CookPot`, `Prop_Strawberry`, `Prop_Carrot`, `Prop_Blueberry`, `Prop_Pumpkin`, `Prop_DishBowl`, `Prop_Porridge`, `Prop_Treat`, `Prop_Drink`, `Prop_Medicine`, `Toy_Ball`, `Toy_FeatherWand`, `Toy_BubbleMachine`, `Acc_Bow / Beanie / Scarf / Crown`, `Decor_Lanterns / Bench / Windmill / FlowerArch`; cảnh vật `FarTree_Broadleaf`, `FarTree_Pine`, `Rock_Small`, `Stone_Step`, `Flower_Daisy / Poppy / Bluebell / Lavender / Buttercup`, `Plant_LilyPad`, `Plant_Lotus`, `Fence_Post`, `Fence_GatePost`, `Fence_Rails`.
  - Test: 1261 logic qua, compile check qua. Chưa thử trong Unity / trên máy: màu 19 model, hướng chòi, menu kiểm model.

- **17/12/2026 — Soát 35 GLB tên giờ tạo trên nhánh `raw-glb`** (Dat: "Mở 35 GLB trên raw-glb kiểm tra từng file luôn"): mở từng file bằng Blender, render, so màu ảnh + tỉ lệ khung bao với 56 FBX trong game. Cả 35 đã gắn, mỗi file đúng 1 model (11 mèo, 7 quái, 12 cảnh vật, 5 đồ vật), không file thừa. Bảng ánh xạ + ghi chú: `Docs/RAW_GLB.md`, ảnh đối chiếu `Docs/art/18_raw_glb_35_doi_chieu.jpg`. `FoodTray.fbx` còn trong Resources nhưng không dùng từ 17/12; bụi / nấm / đá ít tam giác theo ngân sách ô.

- **18/12/2026 — Vườn còn khối trơn trên bản Android 18/12 + bé Teen trắng trơn** (Dat: cổng sân tập, hình nộm, ghế + dây đèn lồng, gốc cây sổ, khay ăn, luống rau + rổ quả, biển Sân tập, mèo Teen):
  - Đối chiếu 55 GLB `raw-glb` với mọi ô model vườn / đi dạo: cả 55 đã có FBX + ảnh màu; các vật trên không có GLB nên game dựng khối code. Bảng chi tiết: `Docs/RAW_GLB.md` mục 18/12.
  - Khay ăn: `FoodTray.fbx` (GLB #35) bỏ đống táo bằng Blender (xóa mặt lòng khay, lấp đáy mới, UV đáy chiếu lên mặt gỗ sạch của ảnh màu cũ, ảnh nhúng không đổi) → khay rỗng thật, gắn lại trước nhà gỗ, `TrayFloor` theo bề cao model. Ô `FoodTray` 0,95 × 0,15 m.
  - Ô mượn model thật khi chưa có file riêng (`PropCatalog.StandIn`, `PropMount.StandIn`): `Decor_Bench` ← `Walk_Bench`, `NotebookStump` ← `Walk_MossStump` (sổ code đặt lên mặt gốc). Dây đèn lồng: 2 cột là `Walk_Lantern`, dây hạ xuống dưới mái đèn. Biển Sân tập: `Walk_Signpost` + chữ trên tấm biển.
  - Mèo Teen trắng trơn: shader da `PawAI/ModelSkin` chỉ tô màu DNA lên vùng lông kem của ảnh; vật liệu FBX không có ảnh (hoặc ảnh trắng mặc định) → không có vùng lông → trắng trơn. `ModelDress.Paint` nay luôn dùng ảnh lông riêng `ModelTextures/<file>_Albedo` (đúng từng byte ảnh nhúng), báo Console nếu thiếu; `ModelTextures` coi ảnh ≤ 8 px là không có ảnh. Lễ tiến hóa tắt độ trắng (`_Flash`) cả trên phần đang ẩn. Lưu ý: DNA lông trắng (#F4F1EC trong bảng màu Mèo) vẫn ra bé trắng, có sáng tối của ảnh.
  - Còn cần gen (không có GLB): `ArenaGate`, `Dummy_0`, `Prop_FruitBasket`, `FarmBed` (+ nối vào `FarmView`), `Mailbox`, `Decor_Lanterns` (dây + lồng treo), `NotebookStump` riêng (gốc + sổ), cùng các ô đồ ăn / đồ chơi / phụ kiện / trang trí đã liệt kê 17/12.
  - Test: `ModelTextureTests.StandIns_PointAtShippedModels_WithAlbedo`, `FoodTray_IsTheEmptiedModel`. 1263 logic qua, compile check qua. Chưa thử trong Unity / trên máy: cỡ ghế, cột đèn, gốc cây, chữ trên biển, khay mới, màu bé Teen.
- **18/12/2026 — Quầy hàng làm lại + cân bằng Coin** (Dat: "Làm lại phần cửa hàng (không giữ các phần trước đó): Thức ăn (hạt, sữa, pate...) đều phải dùng tiền để mua; Mua thêm đồ chơi 1 lần cho bé: Pháo hoa (kèm hiệu ứng bắn pháo hoa) và bé chiêm ngưỡng pháo hoa hoặc sợ núp sau cây hoặc chui vào góc, bụi cây; Thuốc, Vitamin...; kiểm tra và làm lại về tỉ lệ kiếm được tiền ... Tránh tình trạng thiếu tiền trầm trọng, hoặc dư tiền quá nhiều"; model quầy gen riêng trên Hunyuan, việc này chỉ code; GDD G62):
  - Logic: `ShopCatalog` (13 món, 3 kệ: Thức ăn / Đồ chơi 1 lần / Thuốc & vitamin), `ShopService` viết lại (túi đồ `GameSave.Bag`, file lưu bản 16; mua theo gói, dùng thuốc / vitamin / nước / pháo; bát cứu đói; thuốc tặng lần ốm đầu), `ShowRules` (nỗi sợ theo gan dạ + tính cách + lần đã xem → ngắm / núp cây / chui bụi / trốn góc), `MealService.Pantry` (khay chòi ăn lấy món từ túi), món mới Pate. Quầy bật mặc định (`Features.Shop`).
  - Kinh tế: soát bản cũ (đồ ăn miễn phí, người chơi thường dư ≈ +250 Coin / ngày, hết đồ để mua sau ~1 tuần) → giảm các nguồn thu, đồ lâu dài ×1,5, gói hạt đắt hơn. `EconomyForecast` mô phỏng 30 ngày 3 kiểu người chơi, `Tools/EconomyBalance` in bảng; test giữ trong khoảng an toàn. Chi tiết + bảng trước / sau: `Docs/ECONOMY.md`.
  - View: `App/SceneFlowShop.cs` (thẻ quầy, kệ, túi đồ, "Dùng ngay / Cất vào túi", báo phản ứng của bé), khay chòi ăn ghi "còn N / hết" + nút "Ra quầy mua" + báo bát cứu đói, `ToyShowView` (hộp pháo trên cỏ, ngòi tóe lửa, từng quả vút lên nổ bung nhiều màu, tàn lửa rơi, tiếng nổ; đèn trời phồng lên bay lắc lư), `GardenHabits.Show.cs` (4 tập tính mới `ShowWatch / ShowPeekTree / ShowHideBush / ShowHideCorner`, chỉ quầy gọi). Bảng DEV ▸ Coin: túi đồ, +đồ ăn, +thuốc/pháo, Hết đồ ăn, đổi phản ứng pháo, Bắn pháo lớn.
  - Model: 14 ô chừa sẵn (`Zone_Shop` + 13 `Shop_*`), tên file + prompt + lệnh đổi GLB → FBX ở `Docs/SHOP_MODELS_TODO.md` (mẫu ô Blender `Tools/Blender/garden_templates/shop_slots.json`). Chưa có file: quầy / hộp pháo / đèn trời dựng bằng khối code. Bỏ ô `Prop_Treat`, `Prop_Drink`, `Prop_Medicine`.
  - Test: `ShopTests` (danh mục, túi mở đầu, mua / túi đầy / thiếu tiền, khay lấy từ túi, pate, bé ốm ăn cháo, bát cứu đói, thuốc cảm / đặc trị / tặng, vitamin 1 lần / ngày, nước, pháo hoa + phản ứng + vui, tập tính pháo không tự chọn, dự báo thu / chi); sửa test cũ theo số mới. 1273 logic qua, compile check qua. Chưa thử trong Unity / trên máy: thẻ quầy, hiệu ứng pháo hoa (độ cao nổ so với khung camera), bé chạy núp, khay ăn mới.

- **18/12/2026 (tối) — Gắn 44 model gen lại / gen mới** (Dat: "xong rồi, kiểm tra và gắn model hết nhé"): bảng 44 file ở `Docs/RAW_GLB.md` mục 18/12 tối.
  - Blender: `garden_slots.py fit --split` (height / axis / sector / cluster / islands / pca / gmm / top / inner / color) tách phần sau khi giảm tam giác; `prop_slots_json.py` sinh mẫu ô đồ vật từ `PropCatalog`.
  - `PropCatalog`: ô mới `GiftBox`, 10 ô cây `Crop_Seeds / Crop_Sprout / Crop_<Loại>[_Ripe]`, 7 ô bữa ăn `Prop_FoodBowl / FoodPlate / MilkSaucer / Kibble / Fish / AppleSlices / Cookies`; `FarmBed` nay luống thẳng dài theo X (3,3 × 0,18 × 0,8 m).
  - `MealView`: tô / đĩa / chén sữa model thật, món ăn model có miếng `Bite_*` mất dần (cá ăn từ đuôi, còn xương), mặt sữa hạ dần, bánh quy cả đĩa nhỏ dần; khối code giữ làm dự phòng.
  - `FarmView`: có `FarmBed` thì luống thẳng (không võng), gắn model luống giãn đúng cỡ, đất ướt tô sẫm; cây theo giai đoạn dùng model `Crop_*` (hạt vừa gieo, mầm, đang lớn, chín).
  - `GiftBoxView`: model hộp quà, nắp tách riêng bật lên khi mở. `GardenBuilder`: hòm thư có cờ model lật lên / xuống; khay ăn mặt sàn 0,37.
  - Đã có sẵn chỗ gắn từ trước nên chỉ cần file: quầy hàng `Zone_Shop` + 13 món `Shop_*`, `ArenaGate`, `Dummy_0`, `Decor_Lanterns`, `Prop_FruitBasket`, 4 quả trong giỏ, `Tree_Birch` mới.
  - Test: sửa `Fit_LongAxis_Turns90` (luống theo X), `FoodTray_IsTheEmptiedModel` (khay mới). 1273 logic qua, compile check qua. Chưa thử trong Unity / trên máy: cỡ luống + cây trên luống, nắp hộp quà, cờ hòm thư, món ăn trong tô / đĩa, sữa.

- **22/12/2026 — Quầy gọn lại, soát compile từng assembly, soát lỗi cũ, danh sách model** (Dat: "Ẩn các mục cũ đó, quầy chỉ còn thức ăn, pháo hoa / đèn trời, thuốc, vitamin, nước tăng lực"; "Soát toàn bộ test assembly"; "Soát các lỗi cũ còn ghi mở"; "Cập nhật một danh sách trong Docs các model còn dựng bằng code"):
  - **Quầy:** `Economy/ShopMenu.cs` quyết định mục nào hiện: Thức ăn · Đồ chơi 1 lần · Thuốc & vitamin · Túi đồ. Cờ mới `Features.DurableGoods` (phụ kiện, trang trí, đồ chơi vườn) và `Features.ShopAds` (quảng cáo) mặc định tắt; hạt giống theo `Features.SeedShop`. Món đã mua vẫn còn. Đổi theo: bé chưa có đồ chơi được tặng quả bóng, lên Ultimate tặng 120 Coin thay vương miện, sửa mẹo + hướng dẫn nhắc món cũ.
  - **Coin:** dự báo 18/12 bỏ sót Coin Leo tháp, sổ quái, 1vs1, sinh nhật và tính nhầm nhiệm vụ đang ẩn. Tính đủ thì ví ngày 30 là 2.600 / 6.050 / 13.551 → giảm thưởng: tháp 3 + 0,2 × tầng, rương 15 + 5b / 10 + 5b, thám hiểm 4 + màn, sổ quái 3 / 8 / 15 / 40 và 8 / 12 / 20 / 40. Nay ví ngày 30: 897 / 1.335 / 1.761, thấp nhất > 270. `Docs/ECONOMY.md` viết lại.
  - **Compile:** `Tools/AsmdefCheck` dựng 1 project cho mỗi asmdef với đúng tham chiếu khai báo, như Unity. Thử đổi `DuelConfig.At` về `internal` thì ra đúng CS0117 ở `CatKitTests`; trả lại thì cả 15 asmdef đạt ở 3 chế độ. Không còn chỗ nào test dùng member `internal` / `private` của assembly khác.
  - **Cat_Ultimate_Steel chấm đen:** 2 nguyên nhân, đều đã sửa. Ảnh màu có 408 đốm tối (`Tools/Blender/clean_fur_spots.py` tô lại theo màu lông quanh đó); lưới có 87 lỗ nhỏ nhìn xuyên vào trong (`Tools/Blender/close_pinholes.py` vá bằng 89 tam giác, đỉnh / xương / trọng số giữ nguyên). Cổ bên trái còn vài tam giác nâu nhạt rất mờ.
  - **Chạm đúp sai bé đi:** cửa sổ 0,45 s, bán kính theo mật độ màn hình (60 px × tỉ lệ, trước cố định nên màn nét cao hay trượt); đích là chỗ chạm đầu; chạm trúng mái nhà / ghế thì tính khu của vật đó thay vì mặt đất phía sau.
  - **Đã sửa từ trước, xác nhận lại:** săn chỉ có 3 chương (sửa thêm chữ "mở chương sau" ở trùm cuối); ổ trứng ở (0,9; −0,9) giữa vườn, thêm test chặn nằm trong nhà / khu khác; mèo quay sai hướng sửa ở 9204056, cả 12 FBX mèo cùng nhìn một hướng.
  - **Model:** `Docs/MODELS_TODO.md` là danh sách duy nhất (8 món nên gen, trong đó Heo Rừng, Thủ Lĩnh Heo Rừng, Người Đá Pha Lê của Leo tháp chưa có chỗ nạp trong code). README, GDD G62 sửa theo.
  - Test: 1278 logic + 10 server qua; AsmdefCheck, NetStandardCheck, UnityCompileCheck (thường, Android, iOS, bản phát hành) 0 lỗi. `ServerTests` trước đó đỏ 1 test vì ghi cứng 30 Coin thắng 1vs1, nay đọc từ config. Chưa chạy trong Unity thật.

- **22/12/2026 — Leo tháp làm lại phần nhìn: tháp 3D chọn tầng, 10 sân đấu, hiệu ứng trong trận** (Dat: "làm UI phần leo tháp đi, tôi cần UI menu chọn tầng tháp đẹp hơn. Cảnh trong trận leo tháp cũng phải đẹp và hiệu ứng nhiều", "làm kiểu 3D hơn nhé", "làm thêm hiệu ứng nữa nhé"; GDD G63):
  - **Chọn tầng:** tháp 3D xoắn 100 tầng, vuốt để leo lên xuống, mỗi 10 tầng đổi kiến trúc + trời. Tầng đã qua sáng + có sao, tầng đang tới có cột sáng và bé đứng đó, tầng khóa tối + ổ khóa, tầng trùm là ban công lớn có trùm đứng thật. Thẻ tầng kính tối ở dưới ghi đối thủ, hệ + khắc hệ, luật bãi, điều kiện sao, thưởng, lực chiến. Mở bản đồ thì vườn tạm dừng, HUD vườn ẩn.
  - **Sân đấu:** 10 kiểu theo nhóm tầng (rừng nấm, hồ sương, đồi gió, hang pha lê, hồ dung nham, đầm lầy, đồng tuyết, sa mạc, thành cổ, đỉnh sấm), mỗi kiểu có ấn sáng, cổng, trời, sương, hạt bay riêng. Tầng trùm thêm cờ + chậu lửa.
  - **Trong trận:** bé rơi xuống sân, đối thủ hiện từ khói bóng, máy quay từ cổng cất lên góc đánh. Sóng sáng chạy trên sân, ấn bừng màu hệ khi ra chiêu, bóng mờ khi lướt, cột sáng khi Tuyệt chiêu, khựng hình khi chí mạng / đỡ / phản. Thắng: đối thủ tan, bé nhảy về cổng, pháo hoa. Bấm "Tầng N" thì bé chạy vào cổng rồi sang tầng sau.
  - **Đổi cách hiện:** kết quả trận tháp nằm ở dưới thay vì giữa màn; số sát thương vẽ trên HUD, đòn nhiều nhịp cộng dồn; hút máu gom lại mới hiện. Đối thủ mỗi tầng cố định ngoại hình (bản đồ thấy sao, vào trận đúng vậy).
  - **Sửa kèm:** `UiPop.Delay` trước giờ bị bỏ qua, nay chữ "VS", dòng khắc hệ, sao và số Elo của trận 1vs1 cũng bật lần lượt đúng nhịp. Vẽ trúng ấn thì hình ấn mẫu ẩn ngay, không đè lên tên chiêu. Model thú bật Read/Write (cho bóng mờ), nên lần mở Unity đầu sẽ nhập lại model.
  - **Nhẹ máy:** không thêm đèn thật, sân ≤ 50.000 đỉnh, bản đồ ≤ 100.000 đỉnh trong khung (có test), lưới dựng ở luồng nền. Máy yếu bớt hạt + bỏ bóng đổ. Thiếu shader thì tự về cảnh cũ. Sân, luật và cách đánh 1vs1 không đổi.
  - **Công cụ xem trước ngoài Unity:** `Tools/UiPreview` (chạy đúng `TowerMap`, `DuelScene` với 2 bot rồi chụp), `Tools/TowerPreview` (tháp + sân), `Tools/ShaderPreview` (biên dịch thử mọi shader).
  - Test: 1332 logic + 10 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; mọi shader biên dịch thử đạt. Chưa chạy trong Unity thật: hình đã gửi là vẽ thử ngoài Unity.

- **22/12/2026 — Leo tháp: đối thủ luôn đánh trả, sửa gai lưng mèo trùm, trùm biết nói** (Dat: "Hình mèo boss có 4 cục gì trên lưng nhìn như lỗi", "thỉnh thoảng boss cứ chạy mà k đánh trả khiến qua màn khá dễ ... nhất là khi tôi dí boss tới gần viền", "chơi thử xem nên làm UI, animation thêm gì cho hay"; GDD G53, G63):
  - **Vì sao boss chạy mà không đánh:** bé nhiễm bóng yếu máu thì chạy trốn tới hết trận, chạm viền vẫn chạy tại chỗ (đang chạy thì không cắn được); trùm quái đứng không giữa 2 đòn, gầm giai đoạn 2 xong nghỉ 5–7 giây; nấm đứng ngay ngoài tầm cắn của mình.
  - **Cách sửa:** `VillainBot` thay bot 1vs1 cho bé nhiễm bóng; bị ghim sát viền thì trùm / tinh anh phá vây, quái nhỏ lách ra (`DuelSimulation.Corner`); trùm tát trả khi bị ôm sát, quái chậm chồm tới; quái đang lấy đà không bị Vồ cắt ngang; bấm đỡ liên tục không ăn nữa.
  - **Đo trước → sau** (`Tools/TowerBalance play`, 100 tầng, trước 40 / sau 60 trận mỗi tầng, bot chơi thử luôn dí đối thủ vào viền). Chạy tại chỗ ở viền 3,8 giây mỗi trận → 0; quãng dài nhất không ra đòn 7,8 → 3,4 giây.

    | Đối thủ | Bot chơi thử thắng | Thời gian đối thủ không ra đòn |
    |---|---|---|
    | Bé nhiễm bóng | 88% → 89% | 23% → 3% |
    | Trùm bé nhiễm bóng | 58% → 56% | 13% → 2% |
    | Quái | 98% → 87% | 8% → 2% |
    | Trùm quái | 98% → 65% | 10–12% → 0% |

  - **Cân lại 100 tầng:** đối thủ biết đánh trả làm vài tầng thành bức tường (bot tay nghề vừa: tầng 15 75% → 17%, tầng 16 85% → 23%, tầng 19 40% → 12%). Chỉnh sức nặng từng đòn của bé nhiễm bóng theo chỗ đứng trong giai đoạn (`TowerConfig`): giờ tầng thường thấp nhất 41%, trùm 74% ở tầng 10 xuống 23% ở tầng 100, trong cùng giai đoạn trùm sau luôn khó hơn trùm trước. Có test canh `NoFloorIsAWall_ForTheReferencePet`.
  - **Nhãn độ khó trên thẻ tầng nói đúng:** trước chỉ so lực chiến nên trùm tầng 100 (bé ngang sức thắng 23%) hiện "Vừa sức", tầng 45 (91%) hiện "Khó". Giờ nhãn + lực chiến đề nghị lấy từ bảng cửa thắng đo thật (`TowerOdds`), hai thanh và nhãn luôn khớp nhau.
  - **Gai lưng:** 4 khối hộp cũ lơ lửng trên lưng mèo trùm đổi thành hàng gai bóng mọc đúng đường sống lưng, bám xương, dựng đứng khi gồng (`SpineThorns`, `VillainSpikes`).
  - **Quái dựng lại:** Heo Rừng, Thủ Lĩnh Heo Rừng, Người Đá Pha Lê từ khối ghép thành 1 lưới da liền có xương. Người Đá Dung Nham tầng 50 mặc đá nứt dung nham, rực lên lúc lấy đà.
  - **Thêm khi chơi thử:** trùm có 5 câu thoại (bong bóng không chặn màn); thanh THẾ, vạch giai đoạn, nhãn trạng thái, bảng mục tiêu sao, vòng canh đỡ thu dần; cảnh báo 10 giây cuối; kết quả ghi rõ từng sao; máy quay lúc thua thấy cả trùm; nút "Tầng N · TRÙM"; mọi màn gọi chung 1 tên "tinh anh" (trước lẫn "tinh nhuệ"); quái có model chớp sáng khi trúng đòn (trước đây trùm trúng đòn không chớp).
  - **Lỗi hình đã sửa:** chiêu Sáng + Lửa cháy trắng che mất bé gần 1 giây ở sa mạc (`GlowFx.Protect`); chữ nổi chui sau đồng hồ và đè dấu !; vầng đỏ bị mặt đất cắt ở rừng nấm + pha lê; trùm tầng 80 hiện là mèo mà vẫn tên "Đại Bàng"; bảng ấn mẫu còn lại sau trận.
  - **Không đổi:** đếm 3 · 2 · 1, điều khiển tay, hệ của quái tầng 6–45, luật + bot 1vs1 (so 1vs1 với bản cũ ra đúng kết quả cũ), số liệu Săn quái. Săn quái chỉ đổi hình dấu ! và chớp khi trúng đòn.
  - Test: 1372 logic + 10 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; mọi shader biên dịch thử đạt. Chưa chạy trong Unity thật: hình đã gửi là vẽ thử ngoài Unity, trận đánh thử là bot chơi trong bộ mô phỏng.

- **22/12/2026 — Hết giờ trong tháp là thua, trùm Săn quái hết đứng im, cân lại 5 hệ 1vs1, trùm tầng 50 sợ Nước** (Dat: "Yes, làm cả 4 việc đó luôn nhé"; GDD G21b, G52, G53, G63):
  - **Hết 90 giây trong tháp = thua**, dù bé còn nhiều máu hơn (`DuelConfig.TimeoutLoser`, 1vs1 vẫn so % máu). Thẻ tầng ghi "Thắng trong 90 giây", lời nhắc 10 giây cuối và thẻ kết quả ("Hết giờ mà chưa hạ được …") cũng nói rõ luật này. Người chơi giả chạy vòng câu giờ: trước thắng 35%, một nửa là nhờ hết giờ; giờ 14%, không trận nào nhờ hết giờ.
  - **Cảnh thua:** đối thủ bước tới đứng cạnh bé, máy chọn góc thấy trọn cả hai (`TowerDuelCam.LoseTurn`). Đo 580 trận thua: trước 45% bị cắt mất hơn 1/5 người đối thủ, giờ chưa tới 1% trên màn 21:9, 19,5:9, 16:9 và 4:3.
  - **Trận vừa dừng thì đòn đang dở thu về** (tháp + 1vs1): trước đây hết giờ đúng lúc đối thủ đang vồ thì nó treo giữa không trung, heo chạy tại chỗ, mèo đang tàng hình biến mất luôn, đạn + vùng đỏ + khiên đứng hình.
  - **Trùm Săn quái** xong đòn riêng thì đánh tiếp ngay theo nhịp đòn thường (trước lấy luôn 5–7,5 giây hồi của đòn riêng): quãng đứng im dài nhất ở giai đoạn 2 từ ~10 giây còn ~5 giây. Tỉ lệ thắng gần như cũ (bot vừa tay: chương 1 84% → 81%, chương 2 96% → 92%, chương 3 99%).
  - **5 hệ 1vs1** (Adult, hai bên cùng dí sát, né 60%; bảng đủ ở GDD G52):

    | | Lửa | Nước | Sáng | Thép | Bóng Tối |
    |---|---|---|---|---|---|
    | Trước | 45% | 88% | 47% | 55% | 15% |
    | Sau | 46% | 55% | 45% | 53% | 50% |

    Nhát tự cào mạnh tới đâu cũng là đòn nhẹ (trước, chỉnh cào mạnh lên là bên kia khựng liên tục). Còn lệch: nuôi hệ Nước mà không bao giờ lướt né thì chỉ thắng ~20%; bot hệ Thép hơi yếu (32–38%).
  - **Trùm tầng 50 Người Đá Dung Nham** sợ Nước, kháng Lửa. Bản đồ, thẻ tầng và nhãn trong trận đổi theo; Người Đá Sương ở Săn quái giữ nguyên.
  - **Đính chính số tầng 6–45 của mục trên:** lúc đo mình cho bé Child / Teen có hệ, trong khi bé thật chỉ có hệ từ Adult (G58). Đo lại đúng thì các tầng này chỉ thắng 43% chứ không phải 77%, tầng 27, 35–37, 39 gần như không qua nổi (2–6%). Đã cân lại: bot tay nghề vừa thắng 72%, người chơi giả luôn dí sát ~91%. Test + `Tools/TowerBalance` giờ dùng chung 1 bé chuẩn (`TowerReference`), bảng nhãn Dễ / Khó (`TowerOdds`) đo lại hết.

    | Trùm tầng | 10 | 20 | 30 | 40 | 50 | 60 | 70 | 80 | 90 | 100 |
    |---|---|---|---|---|---|---|---|---|---|---|
    | Bot tay nghề vừa thắng | 69% | 53% | 55% | 42% | 75% | 49% | 42% | 30% | 40% | 25% |

  - **Nhỏ:** thử thách "không dùng khiên hệ" ở tầng 27 tự hoàn thành (bé Teen chưa có khiên) → đổi thành thắng nhanh; thẻ kết quả ghi % máu đối thủ khớp nhau ở 2 chỗ; trận gặp quái cũng hiện nhãn "Bạn khắc hệ" / "Quái kháng hệ".
  - **HUD trong trận:** 5 nút thao tác mỗi nút 1 hình (trước nút vẽ ấn chồng cả mũi tên / ngôi sao / ổ khóa lên hình ấn, hình ấn lấn sang chữ "Vẽ"); lúc đỡ được đòn nút Chạm sáng viền vàng; số sát thương không chui sau chữ "PHẢN ĐÒN!" / "Choáng!"; câu "Hết giờ là thua" không bị mẹo khác ghi đè.
  - **Giao thức mạng 7:** số trận đổi nên game và máy chủ phải lên cùng bản (`NetProto.Version`).
  - Test: 1387 logic + 10 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; mọi shader biên dịch thử đạt. Chưa chạy trong Unity thật: hình đã gửi là vẽ thử ngoài Unity, tỉ lệ thắng là bot + người chơi giả đánh trong bộ mô phỏng.
- **23/12/2026 — Vườn làm lại cho đẹp, yên bình, giống thật hơn** (Dat: "làm lại cảnh quan vườn cho đẹp và hay hơn… phần nào cần thêm model 3d thì gen thay thế, model nào cần làm lại cho đẹp thì làm lại luôn… đẹp hơn và yên bình hơn. Giống thật hơn"; GDD G64, `Docs/GARDEN_SPEC.md`):
  - **Đất, cỏ:** 4 ảnh vân cỏ / đất / sỏi / đá trộn theo độ cao từng lớp (ngọn cỏ trùm mép lối, sỏi nhô khỏi cát), lối đá so le + sân đá giữa vườn, cỏ là từng lá thật lay theo gió, bóng râm nướng sẵn quanh gốc cây và chân đồ.
  - **Cây, bụi, hoa:** dựng bằng code với ảnh lá thật (`FoliageAtlas.png`, 16 ô render từ Blender): 6 loài cây, bụi nhiều múi, cẩm tú cầu, oải hương, dương xỉ, ngọc trâm, hoa đồng nội trồng thành luống. Tán che mất bé thì lá trước mặt bé tự thưa.
  - **Nước:** hồ có màu theo độ sâu, vân nắng dưới đáy, soi trời, in bóng đèn đêm; suối uốn khúc trên sỏi; thác thành sợi; vũng nước mưa soi trời.
  - **16 model mới dựng bằng Blender** (`Tools/Blender/model_kit.py`, `garden_build.py`): cầu gỗ, đèn đá, đèn bão, đèn hiên, thùng nước mưa, kệ củi, chậu hoa, nhà chim, cối xay gió, vòm hồng, góc cát cào, gốc cây có sổ da, rương kho báu, bóng, tô cháo, đĩa pate; dựng lại dây lồng đèn lụa.
  - **Yên bình:** 5 cá koi, vịt mẹ dắt 3 con, chim sẻ / oanh / bạc má, thỏ và nai con ghé lúc mát trời, khói bếp, sương sớm trôi thành dải, đom đóm, nhà gỗ lên đèn. Thú tránh ra khi bé lại gần, đêm và mưa thì về.
  - **Ngoài hàng rào:** đồng cỏ, 10 lùm cây, rừng xa từng mảng, 2 đường mòn, núi 4 lớp đổi màu theo giờ. Phía trước vườn để trống cho camera.
  - **Luống rau:** đất tơi đắp cong nhẹ, tưới thì ngấm sẫm dần; dâu, cà rốt, việt quất có lá thật; từng cây lớn tại chỗ (trước co cả hàng nên dồn về giữa).
  - **Đi dạo và bãi săn chương 1–3** chỉnh theo cùng bảng màu, bờ suối tự nhiên, nấm khổng lồ và khúc gỗ rêu dựng lại.
  - **Model cũ đã gỡ** (bản gốc còn trong lịch sử git và nhánh `raw-glb`): cảnh vật `Tree_{Oak,Apple,Birch,Pine,Cherry,Willow}`, `Bush_{Round,Flower}`, `Plant_Reeds`, `Rock_{Large,Medium}`; đồ vật `FarmBed`, `Crop_{Strawberry,Carrot,Blueberry}` (non + chín), `Crop_Seeds`, `Walk_Wildflowers`. Thả lại FBX đúng tên thì game dùng lại (riêng `Walk_Wildflowers` đã bỏ ô).
  - **Nhẹ máy** (đo ngoài Unity): góc mặc định ~122.000 tam giác / 91 lượt vẽ, góc xa nhất ~192.000 / 164. Máy rớt khung hình lâu thì tự hạ độ nét cảnh từng nấc (`FrameGovernor`, DEV ▸ Máy). Phần dựng vườn bằng code nhanh gấp đôi vườn cũ (91 so với 203 ms trên máy 4 nhân), đi dạo 428 so với 791 ms.
  - **Công cụ xem thử ngoài Unity:** `Tools/GardenShot` (vườn, `-walk`, `-arena`) vẽ bằng đúng shader + lưới của game.
  - Test: 1435 logic + 10 server. Chưa chạy trong Unity thật: hình đã gửi đều là vẽ thử từ code, chưa đo fps trên điện thoại.
- **23/12/2026 (tiếp) — Sân 1vs1 mới, vòm hồng ở chỗ mới, xóa 2 đá xám** (Dat: "Yes, làm cả 3 việc đó luôn nhé. Vòm hồng tìm chỗ nào đặt cho hợp lý hơn nhé"; GDD G64, G65):
  - **Sân 1vs1 = sới hội làng** (`DuelCourt`, `DuelCourtBuild`, `TowerArenaCourt`): sới đất nện viền rơm, cổng làng mái ngói, 2 trống hội, cờ mang màu hệ từng bé, đèn lồng, cây đào, thú nhỏ ngồi xem. Ánh sáng theo giờ trong vườn (ngày / chiều / tối). 2 bé nhảy vào sới, trống đếm 3 · 2 · 1; thắng có pháo hoa trước cổng, hòa đứng cạnh nhau, thua thì đối thủ đứng cạnh. HUD kính tối + thẻ kết quả dùng chung với tháp. Luật trận không đổi.
  - **Vòm hồng** bật lại (`Features.FlowerArch`), dời từ (−1,6; −5,4) sang (2,65; 1,55): bắc qua đầu lối dạo ven hồ, bé đi ra ghế là chui qua. Vườn nào cũng có. Lối mòn nắn lại cho đi giữa 2 chân; chỗ đào (1,8; 1,8) dời sang (3,9; −3,3), quả bóng về (1,2; 0,75). Dựng lại khung trong Blender: chân kê đá chôn sâu cho đất dốc, bỏ đầu thanh ngang chìa ra ngoài lá. Vùng chạm chừa khoảng trống giữa vòm.
  - **Quà Adult hệ Ánh Sáng** nay là dây đèn lồng (vòm đã có sẵn). Quà hệ Thép đổi từ ghế gỗ sang cối xay gió như hệ Nước (Dat duyệt), vì ghế vườn nào cũng có sẵn từ 16/12.
  - **Xóa** `Rock_Grey_Large`, `Rock_Grey_Medium` + ảnh màu (không chỗ nào dùng). Bản gốc còn ở commit `b0c14d9` và nhánh `raw-glb`.
  - **Sửa kèm:** thỏ, nai bị bé chặn đường thì lách sang bên, trước có lúc chạy xuyên qua bé (20 trong 320 lần đuổi thử, nay 1); chim nhảy lò cò không còn sượt vào đá lát; đường mòn ngoài rào không bị đứt khúc ở cảnh mở đầu.
  - Test: 1448 logic + 10 server qua; AsmdefCheck, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; mọi shader biên dịch thử đạt. Chưa chạy trong Unity thật: hình đã gửi là vẽ thử từ lưới + shader của game, chưa đo fps trên điện thoại.
- **23/12/2026 (tiếp) — Đi dạo làm lại: cảnh thật hơn, 8 chốn nhỏ để khám phá, việc nhỏ chữa lành** (Dat: "làm nét đến phần đi dạo đi, tôi cần việc đi dạo thú vị hơn, cảnh đẹp hơn. Thật hơn, mang tính khám phá chữa lành"; GDD G66):
  - **Giữ luật G51:** bé dẫn đường, chuyến 4–8 phút, không Coin, không đếm giờ, không bản đồ nhỏ, không thua.
  - **Cảnh:** camera ngang tầm bé, đường mòn hẹp, 12 khúc mỗi khúc một cảnh (`WalkFlora`, `WalkScenery`); vách đá + thác đầu nguồn; hồ thung lũng, ruộng bậc thang, xóm nhỏ nhìn từ mỏm đá (`WalkVista`, `WalkValley`). Ảnh lá thứ hai `FoliageWild.png` 16 ô (`Tools/Blender/walk_leaves.py`).
  - **Khám phá** (`WalkRunner.Nooks.cs`, `NookBook`, `NookActs`, `WalkStage.Nooks.cs`, `NookPlays.cs`): bé đánh hơi ra lối cỏ rạp, rủ bạn rẽ vào 1 trong 8 chốn nhỏ, mỗi chốn 1 việc nhỏ (đu, thở, chuông gió, thắp đèn, nấm phát sáng, xếp đá, thuyền lá, cánh hoa). Lưu số lần ghé trong `WalkData`, kỷ niệm "tìm ra", bưu thiếp + sổ ghi tên chốn. 3 model mới dựng bằng Blender: `Walk_CatShrine`, `Walk_HollowTree`, `Walk_Pergola`.
  - **Chạm cảnh** (`WalkTouch`), **sự sống** (`WalkLife`: chim, bướm, koi, vịt, chuồn chuồn, cò), **không khí** (`WalkAir`: vệt nắng, sương, hơi nước, khói bếp), **tiếng theo chỗ** + 11 tiếng mới.
  - **Trời** (`PawAISky`, vườn dùng chung): sao, ngân hà, trăng, mây xám khi mưa. Đèn đường rọi thật (2 đèn điểm nhảy theo bé). Mưa: bé ngậm lá sen che đầu (`WalkRainLeaf`).
  - **Mặt nước soi cảnh thật** (`WaterMirror`): ao sen in bóng liễu, dải hoa; hồ thung lũng in ruộng bậc thang, tối in vệt đèn cửa sổ. Không dùng camera phụ.
  - **Suối trong thấy sỏi:** trước đây khúc suối dốc bị shader coi là thác nên phủ màng trắng đục, mép cắt ngang như tấm kính. Giờ lòng suối thoải dần ra bờ, mép nước suối và ao lượn tự nhiên (`WalkMap.StreamEdge`, `PondEdge`), nước nông tan vào sỏi, có gợn sáng trôi theo dòng.
  - **Bộ nhớ:** cỏ cả tuyến ~3 triệu đỉnh, trước dựng hết một lần, giờ dựng dần quanh bé (`WalkGrassView`). Trước đây mỗi chuyến đi, mỗi trận săn quái để lại nguyên cả cảnh trong bộ nhớ, giờ rời đi là trả (`MemorySweep`). Phần C# của cảnh đi dạo đo ngoài Unity: 208 MB còn 96 MB.
  - **Sửa kèm:** nút ngã rẽ bị trống chữ nay hiện tên 2 lối; bé nhích ngang tới 0,47 m khi qua chỗ nối 2 đoạn đường; cỏ sát ống kính bị xé thành mảng xanh nằm bẹp quanh bé; cỏ quanh lối nhỏ thưa và to.
  - **Đếm ngoài Unity** (tam giác / lượt vẽ trong khung): hầm anh đào 314.000 / 171 (nặng nhất), khúc suối 240.000 / 111, đa số khúc khác dưới 250.000 / 140. Chưa đo fps trên điện thoại.
  - **Công cụ xem thử:** `Tools/GardenShot -walk` thêm góc `w<đoạn>_<mét>`, `n<chốn>`, `t<chốn>_<mét>` và tùy chọn `-rain`, `-drizzle`, `-act`, `-visits=`, `-orbit=`; `Tools/UiPreview` đặt giao diện đi dạo lên cảnh thật.
  - Test: 1493 logic + 10 server qua; AsmdefCheck, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; mọi shader biên dịch thử đạt. Chưa chạy trong Unity thật: hình đã gửi là vẽ thử từ lưới + shader của game, mèo trắng trong hình là mèo mẫu thay chỗ bé.
- **02/01/2027 — Mùa do máy chủ định, mùa xuân, tuyết; đi dạo đổi theo ngày đêm và thời tiết** (GDD **G112**, BUILD mục 47, ảnh `Docs/art/86_mua_xuan.jpg`)
  - `SeasonService` (lịch `GET /v1/season`, nhớ trong file tài khoản) → `WeatherService.Season` → `Atmosphere` → biến shader `_PawAISeason` (x = xuân, w = tuyết phủ; 0 = cảnh như cũ). Số phiên bản mạng vẫn 10. **Phải đưa máy chủ mới lên** thì lệnh `season` mới có tác dụng; máy chủ cũ thì game luôn là mùa xuân.
  - Làm mùa khác: bật trong `SeasonCalendar.Dressed`, thêm luật ở `Atmosphere`, màu ở `PawAIScenery.hlsl`, hoa / lá ở 1 bộ dựng như `SpringGen`.
  - Xem thử: `GardenShot` mặc định là mùa xuân; `-snow`, `-rain`, `-noseason`; `-walk -wonder=10..14`, `-parade`. Bảng DEV có nút Tuyết và 4 mùa.
  - Chưa chạy trong Unity thật và điện thoại: cần đo fps lúc tuyết rơi, và xem hoa xuân có làm nặng vườn không.
- **02/01/2027 — Đi dạo để ngắm cảnh, mỗi chuyến một khác** (Dat: "làm phần đi dạo hay hơn đi. Làm lại góc camera nữa, điều chỉnh các nút xuống góc dưới nhiều hơn để người dùng ngắm cảnh..."; GDD **G110**, ảnh `Docs/art/76_di_dao_moi_chuyen.jpg`)
  - **Góc máy:** 6 góc sẵn lùi xa, hạ thấp; góc mặc định tự nghiêng về phía cảnh đẹp (`WalkScenic`) và về phía bạn tí hon đang nấp. `GardenShot -walk -camera`: máy trong thân cây nhiều nhất 0,50% (góc Bên hông).
  - **Nút:** dồn xuống sát đáy, để yên 6 giây thì mờ.
  - **Mới:** 10 điều lạ trên trời, 12 bạn tí hon, ném que, 3 điều muốn ngắm + tem, trang sổ tay.
  - `GardenShot -walk -seek` đo bạn tí hon có lọt khung hình không: 119 chỗ nấp, thấy trung bình 6,9 giây, 2 chỗ dưới 1,5 giây (trước khi chỉnh máy và chọn lại chỗ nấp: 39 chỗ). Chưa tính bụi cỏ, dương xỉ che. Xem trước: `-wonder=Whale`, `-peeks=3`, `-parade`.
  - Chưa chạy trong Unity thật: cần thử trên máy nhịp máy quay nghiêng, chỗ ngậm que ở từng dáng bé, và fps lúc có đèn trời / bong bóng.
- **02/01/2027 — Vật phẩm thường cũng thành khối 3D, kém đá 1 bậc** (Dat: "Làm tương tự nhưng ko cần premium giống đá"; GDD G89, ảnh `Docs/art/84_vat_pham_xoay.jpg`)
  - `ItemSpin` + 22 ảnh xoay ở `Resources/UI/Items` chụp từ model của game; Ngọc Mắt Mèo dùng `GemCut.CatEye`. Thêm món mới: thêm dòng trong `Tools/Icons/render_models.py`, chụp với `SPIN=23,30,204`, ghép bằng `item_sheets.py`; chưa có ảnh thì tự lùi về icon dán.
  - Xem phim: cảnh `phim_da_quay`, `phim_da_an`, `phim_da_phao` của UiPreview. Chưa chạy trong Unity thật (BUILD mục 24).
- **02/01/2027 — Đá chọn hệ xoay vòng, lấp lánh, nằm trong tủ nhung viền vàng** (Dat: "Làm hiệu ứng đá xoay vòng và lấp lánh. Tạo cảm giác luxury và premium"; GDD G89, ảnh `Docs/art/82_da_xoay_lap_lanh.jpg`)
  - 5 viên đá mài 3D dựng bằng code (`GemCut`), `GemSpin` vẽ lên giao diện: 1 viên tự xoay, hoặc cả bộ chạy vòng. Gắn vào thẻ hỏi, chọn, kệ, quà, mua, xác nhận, quầy, túi, battle pass.
  - Xem phim: `DA_FPS=15 DA_SEC=7.5 dotnet run --project Tools/UiPreview -- <ra> phim_da`. Chưa chạy trong Unity thật: fps lúc mở thẻ 5 viên phải đo trên máy (BUILD mục 24).
- **02/01/2027 — Cờ ca-rô vẽ trên đất vườn** (GDD **G113**, BUILD mục 43, ảnh `Docs/art/81_co_ca_ro.jpg`; Dat: "Làm thêm trò tic tac toe khi bé qua vườn nhau ... Bé chơi bằng brain ai của mình, tùy bé thông minh hay ko")
  - Luật + đầu óc chơi cờ: `BoardMind.cs` (C# thuần). Diễn biến: `PlayDate.Board.cs`. Nền đất: `BoardBed` (lưới ~13.000 đỉnh, tính ở luồng phụ) + `BoardView`; cỏ rạp bằng biến shader `_PawAIBoard` (Grass, Foliage). Mây có bàn cờ nhỏ: `PetThought.Board`. AI chọn ô: `BrainService.AskBoard` (`MindKind.Decide` với `Board = true`). Lưu ở `BrainData.Board`, mất theo bé.
  - Máy chủ: thêm `NetTicket.Board` (lọc mã) và `VisitReport.Board`, không đổi bảng dữ liệu, số phiên bản mạng vẫn 10. **Phải đưa máy chủ mới lên** thì bé của bạn mới chơi đúng sức và trò này mới được tính điểm thân.
  - Xem thử: `Tools/GardenShot -board=... -cats=...` (ảnh), `-visit=khôn mình,khôn bạn,mầm[,ai]` (chạy đúng `VisitView` trọn buổi, in câu kể + mây); `UiPreview co_*`.
  - Chưa chạy trong Unity thật và với model AI thật: chưa biết AI chọn ô và nói câu có hay không.
  - Test: 2.222 logic (16 mới), 97 UiTap, 20 GardenTap, 71 server, AsmdefCheck, NetStandardCheck, UnityCompileCheck (Editor, Android, iOS) đều qua. Shader mới chỉ kiểm cú pháp phần vừa sửa, chưa chạy `Tools/ShaderPreview`.
  - Còn có thể làm: cho chơi ở công viên (cần 2 máy thấy cùng nước đi), chủ chơi với bé ngay trong vườn nhà.
- **02/01/2027 — Cổng vườn đóng mở, xin qua chơi trong hòm thư, nhiều khách cùng lúc** (Dat: "Làm thêm phần đóng cổng để ko ai qua vườn...", "Nếu đóng cổng thì ai muốn qua chơi phải request vào hộp thư", "Mỗi lần request hiệu lực 15p..."; GDD **G116**, BUILD mục 46, ảnh `Docs/art/85_cong_vuon.jpg`)
  - **Trước đó:** cổng chỉ là khe hở ở hàng rào, qua nhà bạn là 2 bé diễn trong máy mình, chủ nhà không thấy khách, 2 người qua cùng lúc không thấy nhau.
  - **Phòng vườn:** dùng lại `ParkHall` / `ParkSession` / `ParkMeet` của công viên với 1 `MeetPlace` khác (`MeetPlace.Yard`): ghế 0 là bé chủ nhà, tối đa 4 khách, 1 bãi trận + 2 bãi trò hiền. `LocalYard` chạy đúng bộ luật đó trong máy khi không có máy chủ. Nước cờ của bé nào do máy của chủ bé đó quyết rồi gửi cho các máy khác (`ParkMsg.Cell`).
  - **Máy chủ:** bảng `gates`, `visit_asks`; `PUT /v1/me/gate`, `/v1/friends/{id}/knock`. Cổng đóng thì máy chủ không cho vào phòng, game sửa trong máy cũng không lách được.
  - **View:** `YardCrew` dựng các bé theo phiên, `YardVisit` (qua nhà bạn, thay `VisitView` đã bỏ), `YardHost` (tiếp khách ở nhà, mượn bé thật qua `PetController.Company`). `PetPuppet`, `PetTags` tách từ công viên ra dùng chung. `GardenGateView` + `StructureGen.GateLeaf`.
  - **Công cụ:** `GardenShot -gate=open|closed|ajar`, `-visit=...,khách=4` chạy đúng `YardCrew` với 5 bé, `fbx_pose.py` bẻ dáng bé cho ảnh. `UiPreview cong_`.
  - **Test:** 2.305 logic (gồm `YardTests`, phần cổng trong `SocialTests`), 76 máy chủ (`GateServerTests`), 114 UiTap, 29 GardenTap, AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (Editor, Android, iOS) đều qua. Chưa chạy trong Unity thật, chưa chạy trên máy chủ thật, chưa đo fps 5 bé trên điện thoại.
- **02/01/2027 — Báo về điện thoại khi có bạn xin qua chơi lúc game đang tắt** (Dat: "Làm thông báo"; GDD **G117**, BUILD mục 48, cài khóa ở `Server/README.md` mục 12)
  - **Máy chủ:** `PushSender` gọi thẳng FCM HTTP v1 và APNs (HTTP/2, JWT ES256) bằng thư viện có sẵn của .NET, `PushService` xếp hàng + chặn dồn dập (`PushRules`), bảng `push_targets`, `push_log`. Phần ký khóa Google tách ra `GoogleAccount`, dùng chung với kiểm đơn nạp tiền. Biết chủ vườn đang ở trong game nhờ tin "ping" 5 giây 1 lần (`PvpHub.HeardSince`), không đổi giao thức, số phiên bản mạng vẫn 10.
  - **Game:** `VisitPush` (C# thuần) đăng ký máy, `MobilePushTokens` xin địa chỉ của Apple qua package Mobile Notifications đang có. Công tắc ở Cài đặt, menu **PawAI ▸ Thông báo đẩy iPhone**.
  - **Android** (Dat 2/1: "Thêm thư viện"): `firebase-messaging` 26.0.3, `PushGradle` thêm vào project Gradle lúc build cùng `PawPush.java` và manifest, tắt được bằng menu **PawAI ▸ Thông báo đẩy Android**. Dùng registration token (`getToken`), chưa dùng FID: Google khuyên chuyển, nhưng trên Android đang có lỗi mở gửi tới FID báo UNREGISTERED (firebase-android-sdk #8874). Máy chủ gửi vào trường `token`, nhận cả 2 loại, nên sau này đổi chỉ sửa phía game.
  - **Test:** 2.311 logic (6 mới), 97 máy chủ (21 mới, Google và Apple giả), 114 UiTap, 29 GardenTap, AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (Editor, Android, iOS), `Tools/JavaCheck` 22 bước trên điện thoại giả. Chưa biên dịch với thư viện thật của Google (máy chạy test không tải được kho của Google), chưa gửi thử qua Google / Apple thật, chưa chạy trong Unity thật.
- **02/01/2027 — Bảng mùa + 16 vật phẩm 3D theo mùa** (GDD G118): `SeasonAssets.cs` ghi cây nào, model nào thuộc mùa nào, in ra `Docs/SEASON_ASSETS.md`. Model dựng bằng `Tools/Blender/season_build.py`. Vườn 4 chỗ, đường dạo 12 chỗ bày món của mùa. Còn lại: đổi màu cây lá cho hè, thu, đông. Chưa thử trên máy thật.
- **02/01/2027 — 21 kịch bản xem pháo hoa, thả đèn; chạm là đổi góc nhìn** (Dat: "giờ chỉ còn 1 kịch bản chung. Làm nhiều kịch bản khác nhau và tap ko dismiss mà chỉ thay đổi góc nhìn. Auto chạy cảnh theo kịch bản từng món"; GDD G115, ảnh `Docs/art/83_kich_ban_phao_hoa.jpg`)
  - **Logic (C# thuần):** `ShowScripts` (21 kịch bản bằng dữ liệu), `ShowRunner` (nhịp theo thời gian / tiếng nổ), `ShowPlaces` (chỗ nấp + vật chắn), `ShowDirector` (máy quay, 5 góc, né vật che).
  - **View:** `GardenHabits.Show` diễn theo kịch bản, `ToyShowView` chờ bé rồi mới châm ngòi, `GardenCamera` giữ cảnh tới hết, `GardenInputRouter.ShowTouch`. DEV ▸ dòng Kịch bản.
  - **Công cụ:** `GardenShot -show -play=mã,giờ,từ,tới,hình/giây [-tap=giây,...] -clips=thư mục` quay cả kịch bản bằng mã thật. Lưới bé theo dáng lấy từ `PetPreview` (khóa `"clip"` trong cảnh).
  - **Test:** `ShowScriptsTests` (kịch bản nào cũng tự hết, chỗ nấp đứng được, bé trong khung ở 3 cỡ bé × 2 cỡ màn hình, chạm không làm cảnh dài ra hay ngắn đi), `ShowTapTests` (chạm, kéo, chụm, giữ khắp màn hình). Chưa chạy trong Unity thật.
- **02/01/2027 — Xóm 1.200 người chơi ảo, sống như người chơi** (Dat: "Làm thêm nhiều người chơi ảo như người thật để game có nhiều người chơi"; GDD **G114**, BUILD mục 44, ảnh `Docs/art/79_hang_xom.jpg`, `80_hang_xom_trong_game.jpg`)
  - `Town` (ai, giờ nào chơi, đang làm gì, bé lớn tới đâu, Elo), `TownCrowd` (ra vào công viên), `NeighbourTalk` (nhắn tin), `LocalFriends` viết lại, `MixedFriends` (có máy chủ: bạn thật trước, hàng xóm sau). `ParkBot` xử sự như người chơi.
  - Trước đó: hàng xóm ai cũng cùng tuổi bé mình, lúc nào cũng "đang vắng", trả lời vài câu chung; có máy chủ thì mục Bạn bè trống trơn.
  - Dấu "hàng xóm" ở hồ sơ, chat, công viên, và nay cả 1vs1 (`OpponentInfo.Near`, `NetPlayer.Near`; trước máy chủ giấu việc đối thủ là ảo).
  - Còn có thể làm: hàng xóm qua thăm vườn mình, để lại quà không có giá trị Coin; bảng xếp hạng (hiện game chưa có bảng nào).
  - Công cụ: `UiPreview <thư mục> townscenes 2027-01-02T20:30 9` ra file cảnh vài bé hàng xóm đang chơi giờ đó; `UiPreview` nay gộp cả `Online`.
  - Test: 2.204 logic (35 mới), 97 UiTap (4 mới), 20 GardenTap, 71 server, AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (Editor, Android, iOS) đều qua.
  - Chưa chạy trong Unity thật, máy chủ thật, điện thoại thật. Cần đo: 6 bé ở công viên nặng bao nhiêu so với 4.
- **02/01/2027 — Khăn tắm to hơn, trùm kín bé, màu nổi hơn** (Dat: "Khăn lau hiện tại hơi khó xem. Làm khăn trùm lên bé nhiều hơn"; GDD G61, ảnh `Docs/art/78_khan_tam_trum.jpg`)
  - Khăn 62 × 44 cm (trước 46 × 29), choàng từ mông tới vai và 2 bên hông; hàng giữa khăn bám nhẹ theo sống lưng nên bé ngồi dốc lưng khăn không tụt về đuôi. Khăn ấm và chăn không đổi.
  - Khăn xanh dương viền kem thay khăn kem; bé lông xanh / tím tự dùng khăn vàng.
  - Hình dựng bằng Blender từ đúng code vải của game. Chưa chạy trong Unity thật. Thử trên máy: BUILD mục 19.
- **02/01/2027 — Râu mèo thật, soát 12 model và cử động xương** (Dat: "model mèo đang lỗi phần râu… Scan lại toàn bộ model mèo hiện có và phần cử động xương"; GDD **G119**, ảnh `Docs/art/89_…`, `90_…`)
  - Lưới: `trim_whiskers.py` cắt râu gen, `mend_mesh.py` tách lớp + lật mặt + vá, `close_pinholes.py` bịt lỗ li ti, `coat_masks.py` nướng lại với `PET_FIXED`. 9 FBX + 29 ảnh đổi, `PetModelPostprocessor` bản 7 nên Unity tự nhập lại mèo ở lần mở đầu (hơi lâu).
  - Xương: `HeadRig` chạy lúc nhập model (sau `LegRig`, trước `SkinSmooth`). Đổi model mới thì không phải làm gì thêm.
  - Test: 19 bài mới `HeadRigTests` (khớp đầu, sừng, hàm, râu, lưới lộn, vặn tay, gối khi nhảy, giữ hoa văn). Chạy trên bản đã gộp: 2363 logic, 114 + 29 chạm, 99 máy chủ qua; compile check, asmdef, shader đạt.
  - **Chưa chạy trong Unity, chưa đo FPS trên máy.** Râu thêm 1 lượt vẽ mỗi bé. Ảnh là của `Tools/PetPreview`.
- **02/01/2027 — Bé mang nét riêng ra công viên và nhà bạn** (Dat: "Làm tiếp"; GDD **G111**, ảnh `Docs/art/77_gap_nhau_khac_tinh.jpg`)
  - `PetWays` (9 mức tính nết + nết riêng, mã ≤ 20 ký tự) đi kèm `NetTicket.Ways` → `ParkPet.Ways` và thẻ bạn bè. `MannerRules.From` tính dáng điệu từ 9 mức đó, vườn và máy bạn dùng chung.
  - `PlayDate`: chào, chọn trò, thắng / thua, liếm, hát, khoe nết riêng theo từng bé; không biết nét thì chạy y như trước. `PlayActor` diễn 7 kiểu đáp + 12 cử chỉ riêng. Hàng xóm có nét theo DNA.
  - Máy chủ: chỉ thêm việc lọc mã và chuyển đi, không đổi bảng dữ liệu. **Phải đưa máy chủ mới lên** thì người chơi khác mới thấy nét của nhau; chưa đưa thì vẫn chơi được, dáng chung.
  - DEV: **Gặp bé trái tính**. Chưa chạy trong Unity thật. Thử trên máy: BUILD mục 42.
- **02/01/2027 — Não quyết cả dáng điệu, mỗi giai đoạn thêm 1 nết riêng AI chọn** (GDD **G109**, BUILD mục 41, ảnh `Docs/art/75_hai_be_dang_dieu.jpg`; Dat: "Tôi cần ảnh hưởng nhiều lên bé hơn để tăng tính cá nhân hóa theo từng bé")
  - `MannerRules` (C# thuần) tính dáng điệu từ não; `PetController.Manner.cs` diễn; `PetBrain.Manner` đổi nhịp nghỉ, tầm đi, hay chạy; `SpeciesAvatar.IdleTaste` chọn dáng lúc rảnh; `PetVoicePlayer.Tone` giọng riêng.
  - `RitualRules` + `RitualService`: 8 lúc × 12 cử chỉ, AI chọn 1 trong 3 (`MindKind.Decide` với `Ritual = true`, không tính lượt phân vân). Lưu ở `BrainData.Rituals`, mất theo bé.
  - `BrainRules.PliantOf`: tính nết đổi nhanh hơn lúc còn nhỏ.
  - Còn có thể làm: dáng riêng ở công viên / thăm nhà (cần gửi dáng điệu trong bản sao của bé), dáng nằm ngủ riêng, dáng ăn mừng riêng khi thắng trận.
  - Test: 2.158 logic (14 mới), 93 UiTap, 20 GardenTap, 70 server, AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (Editor, Android) đều qua. Chưa chạy trong Unity thật và với model AI thật: chưa biết AI chọn nết có hợp và câu nói có hay không.
- **02/01/2027 — Gộp bạn bè (G103) và công viên (G108) vào `claude/main`** (Dat: "Gộp bạn bè công viên đi")
  - Nhánh `claude/youthful-tesla-hmu4gk` gộp vào bản có chống cheat (G105), xưng hô (G106), sống riêng lúc vắng (G107). Công viên đổi số G105 thành **G108** vì trùng với chống cheat; BUILD mục 39 (bạn bè), 40 (công viên).
  - **Phải sửa để chạy chung:** (1) khiêu chiến bạn nay qua `CheckedPet` như đấu hạng, game gửi bé lên trước khi mời / nhận lời (`OnlineService.WhenSent`); (2) bảng `matches` thêm cột `friendly`, phần kiểm Coin 1vs1 bỏ qua trận giao hữu (trước đó 2 bạn nhường nhau là có "trận thắng" để khai Coin). File dữ liệu cũ tự thêm cột.
  - Đã xem và không phải sửa: thăm nhà / công viên không có Coin, giờ lớn, điểm tập; ẩn app lúc đó thì việc vườn chờ (`InFight`); không câu nào của bé nói với chủ trong 2 phần này; dữ liệu mới nằm ở chỗ nút "Xóa hết" và `FreshStartTests` quét tới; `NetProto.Version` giữ 10 (máy chủ cũ bỏ qua tin lạ).
  - **Test hay quá giờ** `Pvp_OnlyAcceptsThePetTheServerHasChecked`: lỗi ở test, không ở máy chủ. Người chơi ảo mặc định 1,5 tới 6 giây mới tới 1 người, chừng 4 người mới có 1 người vừa Elo và lực chiến, nên 10 giây có lúc không đủ. Test nay cho người chơi ảo tới dày hơn.
  - Test: 2.144 logic, 93 UiTap, 20 GardenTap, 70 server (4 mới: 2 chống cheat với giao hữu, khiêu chiến qua mạng thật, `WhenSent`), AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (Editor, Android, iOS) đều qua. Bản máy chủ dựng từ đúng các thư mục trong `Dockerfile` chạy được. Chưa chạy trong Unity thật, máy chủ thật, 2 điện thoại thật.
- **02/01/2027 — Công viên chung: gặp người chơi khác, 8 chỗ chơi, rủ nhau chơi, kết bạn tại chỗ** (GDD **G108**, ảnh `Docs/art/74_cong_vien.jpg`)
  - **Máy chủ:** `MatchService.Park.cs`, tin `park.*` chung đường WebSocket với PvP, không có bảng mới. Luật phòng ở `ParkHall` (chạy chung cho máy chủ và bản không mạng). Phải cập nhật máy chủ thì mới gặp được người thật.
  - **Máy người chơi:** cảnh `ParkScenery`, màn `ParkStage` + `ParkHud` + `ParkCamera`, thân bé dùng chung với thăm nhà (`PlayActor`, tách từ `VisitView`). Tắt cả mục bằng `Features.Park`.
  - **Công cụ:** `Tools/GardenShot -park` vẽ cảnh, thêm `-play` thì chạy đúng `ParkStage` với bé hàng xóm, đi từng chỗ và chơi đủ 6 trò; `UiPreview vien_*`.
  - Chưa làm: báo cáo người chơi, trời mưa chung cho mọi máy, chọn công viên theo bạn đang ở đó.
  - Test: 2.095 logic, 27 server (có 2 người chơi nối máy chủ thật gặp nhau ở công viên), 93 UiTap, 20 GardenTap, AsmdefCheck, NetStandardCheck, UnityCompileCheck (thường + Android) đều qua.
  - Chưa chạy trong Unity thật. Cần đo trên điện thoại: 8 bé lông cùng lúc nặng bao nhiêu.
- **02/01/2027 — Bé xưng con gọi ba mẹ, xưng em gọi anh chị** (Dat: "Bé xưng như nào cho thân thương hơn. Bạn tôi nghe chán"; GDD G106, ảnh `Docs/art/73_be_xung_ho.jpg`)
  - Dữ kiện trong game vẫn viết trung tính "bạn" / "mình"; `Kinship.Dress` đổi ở 1 chỗ duy nhất, `LocalMindLink.Ask`: lời nhắc gửi đi và câu AI viết ra. Câu người chơi gõ thì "mình" là người chơi (`Kinship.FromOwner`).
  - Thẻ hỏi 1 lần, dòng trong Cài đặt, dặn bé lúc trò chuyện. Lưu trong não của bé.
  - Test: 2.091 logic (bộ mới `KinshipTests`), 71 UiTap, 20 GardenTap, AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck đều qua; 60 server có `Pvp_OnlyAcceptsThePetTheServerHasChecked` (G105) lúc qua lúc quá giờ 10 giây, trên bản trước thay đổi này cũng vậy. Chưa chạy trong Unity thật và với model thật; kiểm trên máy: BUILD mục 37.
- **02/01/2027 — Bé sống riêng: bỏ giờ giấc đặt sẵn, bỏ tóm tắt** (Dat: "phần tự sống lúc offline thì tùy bé đi, ko cần cứng nhắc đâu, với lại cũng k cần tóm tắt"; GDD G107)
  - `AwayLife.Sleepiness` thay khung thức 25-60 phút / ngủ 45-130 phút / 23:00-6:00: mệt dồn theo tính nết, đồng hồ riêng, nếp quen, giờ bạn hay ghé, hứng. Thông báo vẫn dùng đúng nếp đó.
  - Bỏ `TipService.WelcomeBack`, mây kể chuyện lúc vắng, phần kể trong lời đón của AI. Giữ trang nhật ký và câu trả lời khi người chơi hỏi.
  - Test: 2.114 logic, 71 UiTap, 20 GardenTap, AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck 3 nền đều qua. Chưa chạy trong Unity thật; kiểm trên máy: `Docs/BUILD.md` mục 38.
- **02/01/2027 — Bé sống riêng lúc bạn không mở game** (Dat: "Lúc giao cho bé tưới nước mà tôi home app thì bé làm xong ngay lập tức... Bé tự hoạt động riêng trong lúc người chơi k vào app"; GDD G107)
  - Lỗi: `FarmService.FinishOrders` chạy lúc ẩn app / tắt app / rời vườn, đánh dấu mọi việc xong ngay. Đã bỏ hẳn.
  - Mới: `AwayLife` (C# thuần) chạy lại khoảng vắng theo giờ thật: việc đã nhờ, rồi chơi, ngủ, uống nước, chờ ăn, ngóng bạn. `PetService.TickAway` hỏi nó; thông báo dùng bản đoán trước của chính nó; `FarmService.At / Hold / Release` để việc đổi vườn đúng lúc bé làm xong và tin báo không bị sớm.
  - Dựng lại cảnh lúc quay lại: `GardenScene.Restage`, `PetController.Restage`. Kể lại: `AwayStory`. Bảng DEV ▸ Bé ▸ Lúc bạn vắng.
  - Thông báo đoán trước nay tính cả bé mới nở hao chậm (trước đây báo đói sớm hơn thật trong 3 ngày đầu).
  - Lựa chọn của mình, Dat chưa xác nhận: nhịp thức / ngủ, bé không tự ý tưới lúc vắng, không được thêm gì, dưới 1 phút giữ nguyên cảnh, chợp mắt ban ngày thấy bạn thì tự dậy, việc chờ khi đi săn / dạo / đấu.
  - Test: 2.113 logic (bộ mới `AwayLifeTests`), 71 UiTap, 20 GardenTap, 60 server (`Pvp_OnlyAcceptsThePetTheServerHasChecked` quá giờ khi chạy chung, chạy riêng thì qua), AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck. Chưa chạy trong Unity thật; kiểm trên máy: `Docs/BUILD.md` mục 38.
- **02/01/2027 — Máy chủ kiểm dữ liệu chơi, vẫn chơi được không mạng** (Dat: "Data phải qua server để verify, vẫn có mode offline nhưng sẽ gửi lên server để verify data sau"; GDD **G105**)
  - **Xong:** sổ thu chi trong file lưu, máy chủ tính lại Coin / Ngọc / túi / battle pass / giờ lớn / sao, chỉ kéo phần sai về, thư báo; Ngọc và 1vs1 cần mạng; khôi phục bản sao lưu cũ không còn đè bản mới. Lệnh `audit` cho Dat, nút lùi `PAWAI_VERIFY=Observe`.
  - **Không đổi** `NetProto.Version` (10) và `GameSave.CurrentVersion` (16). Máy chủ lên trước hoặc cùng lúc với game.
  - Test: 2071 logic, 71 UiTap, 20 GardenTap, 60 server (39 mới) qua; AsmdefCheck, NetStandardCheck, UnityCompileCheck 3 nền 0 lỗi. Chưa chạy trong Unity thật, chưa chạy trên máy chủ thật. Việc thử ở `BUILD.md` mục 36.
- **02/01/2027 — Mây suy nghĩ: thấy bé nghĩ gì, vì sao, AI chọn việc và nói thành lời** (Dat: "làm nét lại Brain của bé… Cần thể hiện được Model AI là key feature của game"; GDD G104, ảnh `Docs/art/72_may_suy_nghi.jpg`)
  - Não có sẵn lý do cho từng việc nhưng chưa từng hiện ra: `ThoughtRules.Explain` đọc lý do, `ThoughtService` quyết lúc nào hiện, `ThoughtCloud` vẽ.
  - 2 việc mới cho AI trên máy: `MindKind.Think` (nói điều đang nghĩ), `MindKind.Decide` (chọn 1 trong 2–3 việc, bé làm thật qua `InstinctService.Resolve`). Lời nhắc có thêm giai đoạn lớn, câu dài theo tuổi.
  - Lưu thêm trong não: câu nói đầu tiên của mỗi giai đoạn, số lượt nghĩ trong ngày. File lưu cũ mở được.
  - Công cụ: DEV "Nghĩ ngay / Phân vân ngay / Nói câu đầu / Nuôi thử"; `UiPreview nghi_*`; `GardenShot -cpu` giờ vẽ được bé, thêm `-face=`, `-model=`; 5 icon mới (bàn tay, tim nứt, mưa, Zzz, lược).
  - Test: 2.065 logic (hơn 30 test mới), 71 UiTap (4 mới), 20 GardenTap, 21 server, AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) đều qua. Chưa chạy trong Unity thật, chưa chạy với model thật (máy làm việc không tải được model); kiểm trên máy: BUILD mục 35.
- **02/01/2027 — Bạn bè: kết bạn, nhắn tin, khiêu chiến, qua thăm nhà, 2 bé chơi với nhau** (GDD **G103**)
  - **Máy chủ:** `GameStore.Friends.cs`, `Api.Friends.cs`, `MatchService.Friends.cs`; bảng mới tự tạo khi khởi động. Phải cập nhật máy chủ cùng lúc với bản game này.
  - **Máy người chơi:** `SocialService` (máy chủ hoặc hàng xóm `LocalFriends`), thẻ `GardenUiFriends.cs`, `SceneFlowFriends.cs`; cảnh thăm nhà `GardenScene.Visit.cs` + `VisitView` + `VisitHud`, luật chơi của 2 bé ở `PlayDate`.
  - Menu chân mèo thành 10 mục nên vòng ngoài rộng thêm (`ActionMenu.FarWidest`). Tắt cả mục bằng `Features.Friends`.
  - Chưa làm: 2 người cùng lúc ở 1 vườn, thông báo đẩy khi có tin nhắn lúc tắt game, lọc từ xấu trong tin nhắn.
  - Chưa chạy trong Unity thật.
- **02/01/2027 — Chặn mọi chỗ spam lấy thưởng** (Dat: "Kiểm tra mọi thứ có thể spam rồi chặn giúp tôi nhé"; GDD **G102**)
  - Giờ lớn của Leo tháp và săn quái trả theo từng sao, mỗi sao 1 lần cho mỗi bé. Đánh lại tháp không thêm sao thì không có gì.
  - Hình nộm + đấu tập 60 phút / ngày, phải thắng. 1vs1 có Coin 5 trận thắng đầu mỗi ngày. Bỏ cuộc không tính nhiệm vụ. Ghế gỗ lưu giờ chờ. Chỉnh giờ máy lấy quà thì phải chờ đủ ngày thật.
  - Test thêm `SpamTests` (9) + 3 test trong `PassTests`. Máy chủ không đổi. Chưa chạy trong Unity thật. Thử trên máy: `Docs/BUILD.md` mục 34.
- **02/01/2027 — Ngủ rồi gọi dậy liên tục không cộng giờ lớn** (Dat: "Chặn luôn"; GDD G101)
  - Giấc ngủ chỉ cộng 15 phút lớn khi giấc được cộng trước đã cách ít nhất 6 giờ, lưu cùng bé, đếm riêng với tắm. Giấc không được cộng vẫn hồi sức. Bảng DEV ▸ Lớn có dòng "Ngủ".
  - Còn hở lúc đó: vào một tầng Leo tháp rồi bỏ cuộc vẫn +20 phút lớn. Sửa cùng ngày ở G102.
  - Chưa chạy trong Unity thật. Thử trên máy: `Docs/BUILD.md` mục 33.
- **31/12/2026 — Tắm liên tục không cộng giờ lớn** (Dat: "Chỉ cộng khi lâu không tắm thôi. Đang cộng liên tục, người chơi có thể spam"; GDD G101)
  - Tắm chỉ cộng 15 phút lớn khi lần được cộng trước đã cách ít nhất 20 giờ, mốc lưu cùng bé. Tắm giữa chừng vẫn sạch và vui, không hiện chữ. Bảng DEV ▸ Lớn có dòng còn bao nhiêu giờ.
  - Còn hở lúc đó: cho ngủ rồi gọi dậy ngay, lần nào cũng +15 phút khi năng lượng dưới 95 (đo: 32 lần là đầy trần 8 giờ). Sửa ngày 02/01.
  - Chưa chạy trong Unity thật. Thử trên máy: `Docs/BUILD.md` mục 33.
- **30/12/2026 — Điểm tập cộng vào mọi lực chiến, trần 20%** (Dat: "Có cộng chỉ số phụ này vào mọi lực chiến. Tuy nhiên có giới hạn trần… tối đa khoảng 20% thôi"; GDD **G100**)
  - `StatsRules.Compute` thêm điểm tập (Sức mạnh + Tốc độ + Chăm sóc): Máu, Công, Thủ, Tốc độ × tới 1,2, tăng chậm dần, đầy ở 600 điểm. Dùng chung cho Săn quái, 1vs1, Leo tháp.
  - Leo tháp: đối thủ và lực chiến đề nghị tính theo bé nuôi vừa phải, bảng `TowerOdds` giữ nguyên. Săn quái, 1vs1 không đổi số nào.
  - Máy chủ: trần chỉ số mới (sửa luôn lỗi chê vé của bé Ánh Sáng / Lửa ăn trên 5 bí ngô), bản mạng 10.
  - Test thêm: `Training_*` (3), `TrainedPet_WinsMore`, `Ticket_StrongestRealPet_IsAccepted_CheatersAreNot`. Đo: `Tools/TowerBalance -- tap`, `Tools/HuntBalance -- lực`, `DUEL_TRAIN` ở `Tools/DuelBalance`. Chưa xem trong Unity thật.
- **29/12/2026 — Mùi hôi lúc bé dơ thành làn khói mềm** (Dat: "Lỗi UI thì phải, có mấy cái màu xanh bay lơ lửng"; ảnh `Docs/art/71_mui_hoi.jpg`)
  - **Vì sao nhìn như lỗi:** mỗi "vệt mùi" ghép từ 4 thanh hộp, đầu các thanh không chạm nhau nên thành mấy vạch rời; lại đặt cứng cao 0,7 m nên với bé nhỏ thì lơ lửng trên đầu.
  - **Mới:** `StinkPlume` (C# thuần) nhả 3 làn khói so le từ lưng, lượn chữ S, càng cao càng xòe rồi tan; bé đi thì khói ngả ra sau; chỗ bốc khói theo chiều cao thật của bé. `PetNeedFx` vẽ bằng `GlowFx` (sợi giữa + bông khói): 1 lượt vẽ cho cả đám, trước là 4 khối mỗi vệt, 2 đến 3 vệt cùng lúc; không đổ bóng.
  - Màu theo ánh trời của vườn (`DayNow`): đêm, chiều tà, mưa đều dịu xuống, không phát sáng. Máy quay lùi xa thì khói to thêm tới 1,45 lần.
  - **Sửa kèm:** nét sóng lúc bụng sôi (vàng cam) cũng rời khúc y như vậy, giờ là 1 nét liền.
  - Lúc nào bốc mùi (độ dơ từ 0,3) giữ nguyên.
  - **Công cụ:** `GardenShot -stink=<cao>,<giây>,<tốc độ>,<giây chạy trước> [-rumble=] [-face=]` chạy đúng `PetNeedFx`.
  - Test: 7 ca mới `StinkPlumeTests` qua (chạy bằng bộ thay NUnit nhỏ ngoài repo); UnityCompileCheck thường + Android 0 lỗi, AsmdefCheck `--player` đạt. Chưa chạy LogicTests, UiTapTests, GardenTapTests, NetStandardCheck (cần gói NuGet). Chưa xem trong Unity thật và trên máy: BUILD mục 32.
- **29/12/2026 — Sửa lỗi NullReferenceException ở dấu chân bùn** (báo lỗi trong game, bản 0.6.0)
  - Dấu chân tự mờ rồi bị hủy sau 8,5 giây nhưng vẫn nằm trong hàng đợi; bé dơ đi chậm quá 22 dấu thì `PetNeedFx.Print` hủy lại dấu đã mất. Mỗi lần lỗi còn bỏ dở `Update` khung đó và để lại 1 dấu chân không tự mờ.
  - Test: chạy đúng `PetNeedFx` 3 phút với bộ giả lập nhỏ ngoài repo, bé đi 0,5 m/s: trước 141 lỗi, sau 0. UnityCompileCheck 0 lỗi, AsmdefCheck `--player` đạt (14 asmdef). Rà các chỗ khác giữ vật tự hủy trong danh sách / hàng đợi: không thấy lỗi tương tự. Chưa chạy lại LogicTests, UiTapTests, GardenTapTests, chưa xem trong Unity thật và trên máy.
- **29/12/2026 — Hộp quà mỗi ngày: sửa lúc mở nắp** (Dat: "Hộp quà mở mỗi ngày vẫn hơi lỗi", "Lúc mở nắp"; GDD G99, ảnh `Docs/art/70_mo_hop_qua.jpg`)
  - **Vì sao lỗi (có từ 18/12):** model là 1 vỏ rỗng bị cắt ngang mặt trên: vành nắp ở lại trên hộp, trong hộp không có thành và đáy, nắp nhìn từ dưới cũng rỗng. Nắp lại là con của hộp, hộp teo thì nắp đang bay bị kéo tụt xuống; hết cảnh trong 0,75 giây.
  - **Sửa model:** `Tools/Blender/gift_box_open.py` cắt lại dưới vành nắp, thêm lòng nắp, cổ hộp, thành trong, đáy. Đóng nắp nhìn ngoài y như cũ. 1.956 tam giác, ngân sách ô nâng 1.500 → 2.000.
  - **Sửa cảnh mở:** `GiftBoxMotion` (C# thuần) + `GiftBoxView`; nắp rời hẳn khỏi hộp lúc bật. Bỏ `TapBounce` trên hộp (giành cỡ hộp với lúc phồng lên), hết 1 hình nháy nguyên cỡ lúc hộp mới hiện.
  - **Sửa kèm:** nút DEV "Ngày mới" không cho quà lại từ khi có lịch game 26/12 (lịch không lùi nên "hôm qua" vẫn ra hôm nay).
  - **Công cụ:** `GardenShot -show -giftopen=cách,nghiêng,từ,tới,hình/giây`; `Raster` ẩn mặt sau như Cull Back.
  - Test: 1998 logic (5 test mới `GiftBoxTests`), 67 UiTap, 20 GardenTap, 20 server, AsmdefCheck 3 chế độ, NetStandard, compile thường + Android đều qua. Chưa xem trong Unity thật và trên máy: BUILD mục 31.
- **29/12/2026 — Săn quái: bé mạnh lên thì màn dễ hơn** (Dat: "còn tùy vào lực chiến của bé nữa chứ, bé mạnh lên thì qua màn sau dễ hơn. Còn bé child thì tới chương 3 là khó là đúng"; GDD G96)
  - Bỏ luật cũ cho quái mạnh lên theo bé; sức cắn giữ nguyên từ map 4 thay vì tăng tới cuối. Leo tháp, 1vs1 không đổi.
  - Tay thường: map 3 Child 24%, Teen 95%; map 6 Adult 41%, Ultimate 99%; map 10 Ultimate 38%, ăn đủ bí ngô 56%.
  - `Tools/HuntBalance -- lực` đo % thắng theo lực chiến. `HuntRig.Stage` dựng màn đúng như game; 4 test cách bé học dời sang màn đánh lâu hơn vì quái không còn trâu lên.
  - Test: 2000 logic, 67 UiTap, 20 GardenTap, AsmdefCheck, NetStandard, compile 3 chế độ đều qua. Chưa xem trong Unity thật và trên máy.
- **29/12/2026 — Quái chỉ còn chậm lúc vẽ ở map 1** (Dat: "Làm lại chỉ cho chương 1 là slow motion lúc vẽ thôi… Test thử xem khó không"; GDD G96)
  - Một chỗ làm chậm dùng chung cho nét của bạn, nét sáng của lá bùa và bé tự đánh; giờ chỉ bật ở map 1.
  - Bé học né theo chủ: đo lại số mốc theo nhịp mới, không thì bé không bao giờ né.
  - Đo cả 100 màn với 4 kiểu tay, trước và nay (`Tools/HuntBalance -- nhịp`): khó hẳn từ map 2. Đề xuất quái cắn nhẹ còn một nửa từ map 2 đang chờ Dat chọn, chưa đưa vào game.
  - Test: 1993 logic, 67 UiTap, 20 GardenTap, AsmdefCheck, NetStandard, compile 3 chế độ đều qua. Chưa xem trong Unity thật và trên máy.
- **28/12/2026 — Bé làm hết việc vườn rau, sâu mới, thẻ cây gọn, bong bóng suy nghĩ không đổ bóng** (Dat, sau khi build: "suy nghĩ đừng cho hiện shadow… làm lại model sâu… Mọi thao tác nên để bé làm… biết cây gì và thời gian đất ẩm là được"; GDD G98)
  - Nguyên nhân tưới lúc có bé lúc không: `GardenHabits.WaterPlot` từ chối khi bé không rảnh, `FarmView.Tap` liền tự tưới. Giờ mọi lần chạm vào hàng chờ `FarmService.Orders`, bé làm tới mới đổi vườn. Bỏ hẳn gieo / tưới / hái / nhặt sâu tức thì.
  - Tập tính mới `SowSeeds`, `HarvestCrops`; việc vườn gom vào `GardenHabits.Farm.cs`. Hướng dẫn đầu game chờ bé gieo + tưới xong (`PetDoing.Chore`, tin `FarmOrdered`).
  - `CaterpillarGen` + `CaterpillarView`: 1 lưới uốn theo nhịp bò, thay chuỗi khối cầu. `PetTalkView` chuyển sang canvas; thêm icon lông vũ, bồn tắm, bong bóng.
  - Thẻ luống chỉ còn tên cây, đất ẩm bao lâu và tới mấy giờ.
  - Công cụ: `GardenShot -pest -asked -leaf=… -grow=-1,…`, `UiPreview vuon_nghi vuon_noi`, `PetPreview` thêm lệnh `eat`. Chưa chạy trong Unity thật; kiểm trên máy: BUILD mục 30.
- **27/12/2026 — Cầu vồng đứng yên trong vườn, vịt hết vệt dài sau đuôi** (Dat: "Cầu vòng đang zoom theo xa gần. Sửa lại cố định theo vườn", "Vịt cũng đang có các vệt sau đuôi"; ảnh `Docs/art/66_cau_vong_co_dinh.jpg`, `67_nuoc_quanh_vit.jpg`):
  - **Cầu vồng:** bản cũ tính chỗ + cỡ từ camera (cách 7 m) nên luôn chiếm cùng một phần màn hình và nằm trước mọi vật. Giờ `RainbowArc` (C# thuần) giữ chỗ cố định ngang ao sen, `GardenRainbow` vẽ 1 tấm lưới bằng `GlowFx.DrawSheet`. Lúc hiện / tắt, bé ngước nhìn, đốm lấp lánh giữ như cũ. Chỉ khi camera chui vào sát dưới 3 m thì chỗ đó mờ bớt. Cầu vồng ở Thác thì thầm (đi dạo) vốn đã cố định, không đổi.
  - **Vịt:** shader nước vẽ 2 cánh sóng chữ V thành đường kẻ thẳng dài hơn 1 m sau mỗi con. Bỏ hẳn, còn vòng gợn sát thân và gợn cong mềm ngay sau đuôi, tan trong chừng một thân vịt. Ao lúc đi dạo dùng chung shader nên cũng hết.
  - **Bé bơi:** 2 vệt bọt trước ngực (`GardenSwimFx`) đổi thành đốm bọt mềm tan nhanh. Cá koi không có hiệu ứng này.
  - **Công cụ:** `Tools/GardenShot` thêm `-cpu`, `-rainbow` và góc tự đặt `at_<x>_<z>_<xoay>_<nghiêng>_<cách>`; `Raster` vẽ gợn nước quanh vịt đúng công thức của shader.
  - Test: 1981 logic (5 test mới `RainbowArcTests`) + 20 `GardenTapTests` (`RainbowTests`: 36 góc máy, từng đỉnh lưới trùng nhau) + 20 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; mọi shader biên dịch thử đạt. Chưa chạy trong Unity thật; ảnh là vẽ thử bằng CPU, mặt nước chỉ gần đúng.
- **27/12/2026 — Hướng dẫn đầu game bớt gấp** (Dat: "phần hướng dẫn đầu game đang bị gấp quá, ví dụ cho ăn thì phải chờ ăn xong"; GDD G97, ảnh `Docs/art/62_nhip_huong_dan.jpg`):
  - **Vì sao gấp:** mỗi bước sang bước kế ngay khi người chơi bấm, không nhìn xem bé đang làm gì: chọn món xong là camera đã lia ra hồ.
  - **Giờ:** `TutorialService` hỏi `PetController.Doing` (bé đang dở việc gì bạn nhờ), bé xong mới đi tiếp. Việc bé tự làm lúc rảnh không tính.
  - **Sửa kèm:** hỏi bật thông báo và bảng điểm danh không còn bật cùng lúc với quà chào mừng.
  - **Công cụ:** `Tools/UiPreview` thêm cảnh `vuon_hd_an_nhac`, `vuon_hd_an_cho`, `vuon_hd_an_xong`, `vuon_hd_lau`, `vuon_hd_tiep`, `vuon_hd_ngu`.
  - Test: 1939 logic (18 test mới trong `TutorialPaceTests`, có bé thật tắm đủ 4 kiểu làm khô) + 59 `UiTapTests` + 19 `GardenTapTests` qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android + iOS + bản phát hành) 0 lỗi. Chưa chạy trong Unity thật: bữa ăn (`PetController.Meal`) và camera chỉ biên dịch thử, chưa nhìn thấy chạy.
- **27/12/2026 — Cảnh trận riêng cho map săn quái 4–10** (Dat: "Dựng cảnh riêng"; GDD G96, ảnh `Docs/art/65_canh_tran_map_4_10.jpg`):
  - **Trước:** 7 map dùng lại 3 bãi cũ đổi màu (Núi Lửa vẫn có cây xanh). **Giờ:** mỗi map một cảnh dựng theo đúng tranh bản đồ; bỏ hẳn phần đổi màu cũ (`Leaf`, `Tint`, `Frozen`, nhuộm model, nhuộm nước).
  - **Không đổi luật:** hình bãi, vật cản, chỗ chậm / nhanh, độ khó, máy chủ y như cũ. Vật cản mới đứng đúng chỗ, đúng cỡ vòng chặn. Hồ Băng không bắn nước nữa, tiếng bước chân theo nền.
  - **Nhẹ hơn:** 26–50 nghìn tam giác, 5–47 lượt vẽ một cảnh (3 bãi gốc: 98–133 nghìn, 166–269).
  - **Công cụ:** `Tools/GardenShot -arena -cpu` giờ đặt máy quay đúng HuntScene (chúi 44°), có bóng nắng, vật tự sáng, dung nham / mây / cổng gần đúng; thêm `-fight` (bé, quái, vệt đỏ, nét vẽ), `-cine`, `-pad`, `-pan=`, `-count`.
  - Test: 1976 logic (mới `HuntLandsTests`) + 67 `UiTapTests` + 19 `GardenTapTests` qua; AsmdefCheck, NetStandardCheck, UnityCompileCheck (thường + Android + iOS) 0 lỗi. Chưa xem trong Unity thật và trên máy.
- **27/12/2026 — Bỏ dòng "Ấn gặp ở đây" trên thẻ màn săn quái** (Dat): màn không dạy chiêu chỉ còn tên, mục tiêu, thưởng; màn dạy chiêu vẫn ghi "Thắng thì học". Luật ấn trong trận không đổi.
- **27/12/2026 — Tranh riêng cho 10 map trên bản đồ săn quái** (Dat: "Bản đồ pve oke rồi nhưng làm đẹp hơn. Giữ dạng bản đồ vậy"; GDD G96, ảnh `Docs/art/63_tranh_10_map.jpg`, `64_ban_do_truoc_sau.jpg`):
  - **Trước:** nền 1 màu, vài lùm cây 3 chấm tròn. **Giờ:** mỗi map một sa bàn 3D dựng bằng Blender (model của game + khối dựng bằng code), đường mòn vẽ liền trong tranh; nút khoanh gỗ, dấu chân mèo, mây che map chưa mở. Chỗ 10 nút, thẻ dưới, hàng số đổi map giữ nguyên.
  - **Công cụ:** `Tools/Icons/hunt_maps.py` (+ `hunt_maps_scenes.py`, `hunt_maps_ink.py`), `HuntMapPostprocessor` tự đặt kiểu nhập ảnh. Cả 10 tranh dựng mất khoảng 13 phút. Chỉ giữ tranh của map đang xem trong bộ nhớ.
  - Cảnh trong trận chưa đổi. Test: 1939 logic + 67 `UiTapTests` (8 test mới `HuntMapTapTests`) + 19 `GardenTapTests` qua; AsmdefCheck, NetStandardCheck, UnityCompileCheck (thường + Android + iOS) 0 lỗi. Chưa xem trong Unity thật và trên máy.
- **27/12/2026 — Săn quái 10 map × 10 màn, 20 chiêu học dần, chọn 6 chiêu đi đấu** (Dat; GDD G96, ảnh `Docs/art/58_ban_do_10_map.jpg`, `59_chon_6_chieu.jpg`, `60_la_bua_san_quai.jpg`, `61_canh_10_map.jpg`):
  - **Vì sao khó:** màn 1-1 cũ có 86 quái cho bé vừa nở, tay mới thua nửa số trận. Nay 9 con, đông dần tới 75 con ở map 10.
  - **Bỏ màn nhặt quả sáng** cùng mọi thứ đi kèm (quả, mẹo, máy chơi).
  - **20 chiêu** (`SkillBook`): thắng màn đầu tiên có ấn mới thì học được. 10 chiêu chung ở map 1–3, 10 chiêu hệ từ map 4. Màn bản đồ mới (`HuntMapView`), sương phủ khi chưa có hệ.
  - **Chọn 6 chiêu** (`SkillPickView`) cho 1vs1 và Leo tháp; 16 chiêu thêm có luật đấu riêng (`DuelMoves`): bẫy, hồi máu, khiên lá, mèo thần...
  - **Cân lại:** 100 màn săn, 100 tầng tháp, 5 hệ × 6 chiêu, Coin (ECONOMY mục 3).
  - **Máy chủ phải lên cùng lúc với bản game này** (bản mạng 9).
  - **Công cụ:** `Tools/HuntBalance` (Map=, Màn=, gọn), `Tools/DuelBalance -- chieu / bo`, `Tools/UiPreview sanmap_ chonchieu_ radau_sau`, `Tools/GardenShot h0..h9 -arena -cpu` vẽ cảnh 10 map không cần trình duyệt.
  - Test: 1921 logic + 59 `UiTapTests` + 19 `GardenTapTests` + 20 máy chủ qua; AsmdefCheck, NetStandardCheck, UnityCompileCheck (thường + Android + iOS) 0 lỗi. Chưa chạy trong Unity thật, chưa đo fps lúc 75 quái, chưa thử vẽ 20 hình bằng ngón tay thật.
- **27/12/2026 — Chăn lúc bé ốm ngủ thành chăn bông mềm** (Dat: "Đổi luôn cái chăn"; GDD G61, ảnh `Docs/art/57_chan_be_om.jpg`):
  - **Trước:** 1 khối hộp cam 0,7 × 0,78 m nằm ngang ở độ cao cố định trên chỗ bé đứng (`PetMoodFx.MakeBlanket`, đã bỏ): không theo dáng nằm, ngủ trong chòi hay trên ghế thì chăn vẫn ở dưới đất.
  - **Giờ:** chăn chần bông (`TowelGen.Blanket`, 8 × 6 ô phồng, đầu chăn kem, thêu dấu chân) dùng chung vải với khăn. `LieShell` đo hình bé nằm nhìn từ trên xuống (thân, chân, đuôi, nền cỏ dốc / đệm / ghế); `BlanketMotion` chọn hướng và chỗ đắp phủ được nhiều thân nhất mà không trùm đầu, rồi cho vải rủ.
  - **Nhẹ máy:** rủ xong khoảng 2,5 giây thì thôi tính vải, chăn chỉ nhích theo xương ngực, eo, hông (nhịp thở). Bé trở mình (xương dời quá 3,5 cm) thì vải lại được tính vài giây.
  - Khăn ấm lau trên mặt chăn thật (`TowelMotion.Over`), thay cho khối hộp giả `BodyShell.Cover` (đã bỏ).
  - Đo trên cả 12 model mèo × 4 kiểu nằm: da thò qua chăn 0 mm, khăn chìm dưới chăn 0 mm; vải tính 0,6–1,1 ms mỗi khung lúc rủ, 0,1–0,3 ms lúc yên (máy làm việc).
  - Đồ vải khác lúc tắm và chăm ốm: không còn món nào là khối hộp; túi chườm trên đầu vẫn là 2 khối cầu dẹt (chưa đổi).
  - Test: 1908 logic + 59 `UiTapTests` + 19 `GardenTapTests` qua (8 test mới trong `BlanketTests`); AsmdefCheck, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; shader biên dịch thử đạt. Chưa chạy trong Unity thật; hình là vẽ thử bằng Blender, chỗ ngủ trong chòi và trên ghế mới chỉ kiểm bằng test, chưa nhìn thấy hình.
- **27/12/2026 — Khăn ấm lau người lúc bé ốm cũng thành vải thật** (Dat: "Đổi luôn khăn ấm"; GDD G61, ảnh `Docs/art/56_khan_am.jpg`):
  - **Trước:** 2 khối hộp trắng xanh trượt 0,9 giây phía trên lưng, không chạm vào bé (`PetMoodFx.Wipe`, đã bỏ).
  - **Giờ:** dùng lại vải của khăn tắm với khăn khác (`TowelGen.Warm`): khăn mặt nhỏ 38 × 25, cam đào, viền kem, 2 đầu thêu dấu chân mèo, bông xẹp và sẫm hơn vì nhúng nước ấm (`_Damp` trong `PawAI/Towel`), hơi ấm mỏng bay lên (`TowelView.Steam`).
  - **Cách chơi giữ nguyên:** chạm bé ốm = lau người, tính lượt chăm ngay lúc chạm. Chỉ hình dài hơn (1,5 giây thay 0,9), chạm liên tục thì khăn lau tiếp, không nháy (`TowelMotion.WipeOnce`).
  - Bé ốm đang ngủ đắp chăn: khăn nằm trên mặt chăn (`BodyShell.Cover`), không chui vào chăn.
  - Test: 1901 logic + 59 `UiTapTests` + 19 `GardenTapTests` qua (4 test mới trong `TowelTests`); AsmdefCheck, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; shader biên dịch thử đạt; da thò qua khăn 0 mm trên Baby, Teen, Adult Nước. Chưa chạy trong Unity thật; hình là vẽ thử bằng Blender.
- **26/12/2026 — Khăn lau sau tắm làm lại thành khăn bông thật** (Dat: "Làm lại model khăn lau sau khi tắm xong luôn nhé. Đang không thật"; GDD G61, ảnh `Docs/art/54_khan_lau.jpg`, phim `Docs/art/55_lau_khan.mp4`):
  - **Vì sao giả:** khăn cũ là 1 tấm cong cứng 18 × 9 ô, tô màu trơn, bay theo tay; khăn "gấp" chỉ là tấm đó bóp dẹt; đuôi vểnh hoặc đầu bị tính là lưng nên khăn lơ lửng trên lưng bé.
  - **Vải thật** (`TowelCloth`): 29 × 17 hạt, có trọng lượng, độ cứng khi gập, 2 lớp chồng nhau không xuyên qua nhau; phần dưới bàn tay ôm da và đi theo tay, phần còn lại bị kéo theo, dồn nếp, buông 2 bên hông.
  - **Thân bé** (`BodyShell`): đo da thân (bỏ đầu, tai, đuôi) 8 lần mỗi giây từ lưới đang cử động, nên bé ngồi / đứng / mập khăn đều ôm; bé Baby đầu to thì khăn nhỏ bớt và không chui vào đầu.
  - **Kịch bản** (`TowelMotion`): khăn gấp tư trên cỏ (nằm theo dốc bờ hồ) → tay nhấc lên thì chính tấm đó bung ra vắt qua lưng → chà → khô thì nhấc lên biến đi. Cách chơi giữ nguyên (khoảng 10 lượt xoa là khô, thưởng như cũ).
  - **Chất vải:** shader mới `PawAI/Towel`: mặt vải + 5 lớp vòng bông (máy yếu 3), dải dệt xanh hình quả trám và viền may dệt phẳng. Ảnh dựng bằng code (`TowelGen.Design`, `Terry`).
  - **Sửa kèm:** lông vừa khô là khăn cất ngay, trước đây khăn còn bám theo tay tới khi thả.
  - **Công cụ:** `Tools/TowelPreview` + `Tools/Blender/towel_film.py` chạy đúng mã khăn trên mèo thật, đo chỗ da thò qua khăn (0 mm trên Baby, Teen, Adult Nước), độ giãn vải, thời gian tính (1–1,7 ms mỗi khung trên máy làm việc).
  - Test: 1897 logic + 59 `UiTapTests` + 19 `GardenTapTests` qua (7 test mới trong `TowelTests`); AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android + iOS) 0 lỗi; shader biên dịch thử đạt. Chưa chạy trong Unity thật, chưa đo fps trên điện thoại; hình và phim là vẽ thử bằng Blender.
- **26/12/2026 — Child tới Ultimate hết cứng, nằm lăn + đuổi đuôi làm lại** (Dat: "child và teen hiện tại còn hơi cứng… nằm xoay chân lên trời cũng chưa mượt, lâu lâu bị vừa nằm vừa làm hành động khác… dí đuôi xoay vòng cũng chưa mượt… Giai đoạn cao hơn cũng đang hơi cứng"; GDD G95, ảnh `Docs/art/53_deo_nam_lan_duoi_duoi.jpg`):
  - **Vì sao cứng:** hông, lưng, ngực gần như 1 tấm ván (mỗi thứ chỉ động 1–2°), chân duỗi thẳng tịt rồi bật; NavMeshAgent lên hết tốc độ trong 0,1 giây.
  - **Vì sao vừa nằm vừa làm việc khác:** dáng nằm chạy theo % thời gian của 1 tập tính, cử chỉ khác cứ thế cộng đè lên; ở cảnh đi dạo còn hẹn lắc mông ở giây 3,2 trong khi bé nằm tới giây 4,9. Giờ `LoungeMove` giữ cả lượt, `CreatureMotion.Later` hẹn việc khác lại; `PetController`, `WalkStage` chờ bé đứng dậy mới dời (`Floored`, `GetUp`).
  - **Vì sao đuổi đuôi giật:** bé đi theo 1 điểm chạy trước mặt trên NavMesh, thân trễ 60° so với hướng đi, mỗi bước chân phải xoay tới 130° nên bàn chân vặn ngược. Giờ `TailChase` cho sẵn đường cong, `PetController.HabitSpin` dời đúng theo đó, `BodyTrack` bám sát (`TurnLed`), nhịp chân tính theo góc xoay.
  - **Chân:** bước dở dang lúc đang đứng yên mà bắt đầu đi (hoặc ngược lại) được bước nốt, không dập xuống (`PawSteps.Own`).
  - **Tỉnh dậy sau khi ngủ ngửa** (lỗi có từ trước, tùy lúc bé tỉnh mới lộ): đầu giật tới 54 mm vì góc cổ dò theo mặt đất nhảy thẳng tới 30° → `RestHead` đổi góc dần theo thời gian (`_nod`), phần chưa kịp thì đầu trượt bù; vây đuôi lật nửa vòng trong 1 khung (86 mm) → `TailChain.TwistMost`.
  - **Đo trên 12 model** (`PetPreview` khoá `pops`, độ giật lớn nhất của 1 khớp giữa 2 khung hình): lăn ngửa ≤ 13 mm, bị gọi dậy giữa chừng ≤ 14 mm, nằm vật ra ≤ 31 mm, đuổi đuôi ≤ 18 mm, ngủ ngửa rồi dậy ≤ 20 mm; đi thẳng đều ≤ 4 mm (đo 6 bé).
  - **Còn sót:** `Cat_Ultimate_Steel` lúc nằm vật ra vì mệt còn giật chân sau 31 mm; `Cat_Ultimate_Water` chạy nhanh bàn chân trước còn giật khoảng 23 mm, bị gọi dậy đi ngay thì chóp vây đuôi chìm thoáng qua 8 cm; model Ultimate có bờm, vây nên chỉ lăn được tới nằm nghiêng ngửa, không ngửa hẳn.
  - **Công cụ:** `Tools/PetPreview` thêm khoá `gait` (đo sống lưng, vai, hông theo nhịp chân), `supple` (0 / 1 để so cũ mới), bước kịch bản `chase`.
  - Test: 1898 logic (16 test mới trong `SuppleMotionTests`) + 59 chạm giao diện + 19 chạm vườn + 20 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi. Chưa chạy trong Unity thật, chưa đo fps; phim và ảnh là vẽ thử bằng mã chuyển động + shader của game.
- **26/12/2026 — Bảng kết quả sau trận to, dễ đọc; tháp có nút Về vườn** (Dat: "Làm bảng thông tin sau trận đấu to hơn, dễ nhìn hơn. Leo tháp cũng có nút về vườn"; GDD G94, ảnh `Docs/art/52_ket_qua_tran.jpg`):
  - `DuelHud.ShowSheet` (1vs1 + tháp): chữ 36–48, bảng Bé | Đối thủ, mục tiêu sao mỗi hàng 1 mục, tự co giãn theo màn. Thẻ dự phòng `ShowDuelResult` cũng nhận 3 nút.
  - `DuelScene.ShowResult`: "Về vườn" luôn có; `DuelOptions.Back` là nút thêm (tháp: "Bản đồ tháp").
  - Công cụ: `UI_SIZE=1080x2340` đổi cỡ màn cho cảnh đánh của `Tools/UiPreview`; `UiTapTests` đánh hết trận tháp rồi chạm từng nút trên bảng (thắng, thua, 3 cỡ màn), đọc lại file lưu.
  - Test: 1875 logic + 59 chạm thử (8 test mới) qua; UnityCompileCheck, NetStandardCheck, AsmdefCheck 0 lỗi. Chưa chạy trong Unity thật.
- **26/12/2026 — Thẻ chọn hệ gọn lại** (Dat: "Chọn hệ không cần chú thích hệ theo cách nuôi là gì. Giấu đi..."; GDD G89)
  - Ô "Để bé tự chọn" không nói bé nghiêng về hệ nào. Ô đá kể 5 hệ. Giá chỉ hiện ở thẻ mua từng viên. Vòng sáng chờ của bé Teen trước đây mang màu hệ sắp thành nên cũng lộ, nay để màu trung tính.
  - Test: 1876 logic + 51 UiTapTests + 19 GardenTapTests; AsmdefCheck 3 chế độ, UnityCompileCheck (Android + iOS) 0 lỗi. Chưa chạy trong Unity thật.
- **26/12/2026 — Battle pass theo mùa, giao diện sang, lối mua VIP bằng Ngọc** (Dat: "Battle pass theo season, đừng tính theo tháng. Điểm danh không cần chú thích rule, làm mờ các ngày chưa điểm danh. Battle pass làm giao diện luxury hơn... Battle pass vip nếu chưa nạp cũng làm mờ luôn. Thêm entry để mua bằng ngọc, nếu ko có ngọc thì nhảy tiếp với entry nạp ngọc bằng tiền"; GDD G92, ảnh `Docs/art/51_battle_pass.jpg`)
  - **Mùa:** 5 tuần, 4 chủ đề xoay vòng. File lưu cũ theo tháng tự chuyển, không mất điểm / VIP.
  - **Thẻ:** vật liệu riêng `GardenUiLuxe.cs`, 8 hình nhỏ ở `Resources/UI/Pass` (khoảng 400 KB) vẽ bằng `Tools/Icons/pass_art.py`.
  - **Mua VIP:** `VipFlow` + thẻ nạp nhận `GemNeed` (cần bao nhiêu, thiếu bao nhiêu, đóng thì về đâu).
  - **Sửa kèm:** dòng báo nhanh từng bị thẻ cao che mất, nay luôn nằm trên thẻ đang mở.
  - Test: 1875 logic + 51 chạm giao diện (có trọn đường 0 Ngọc → nạp cửa hàng giả → mua → nhận quà) + 19 chạm vườn + 20 server qua; AsmdefCheck, NetStandardCheck, UnityCompileCheck (thường + Android + iOS) 0 lỗi. Chưa chạy trong Unity thật, trên điện thoại, hay với cửa hàng thật.
- **26/12/2026 — Battle pass free + VIP, điểm danh tự mở, hòm thư chứa thông báo thật** (Dat: "Làm phần battle pass (có free và vip) thay cho hộp thư điểm danh, hộp thư giờ sẽ chứa thông báo thật. Battle pass có nhiệm vụ kiếm điểm. Phần điểm danh tự động hiện lúc vào game lần đầu tiên trong ngày. 1 ngày reset lúc 6h am gmt+7"; GDD G92, G93, ảnh `Docs/art/51_battle_pass.jpg`)
  - **Battle pass:** mùa theo tháng, 30 mốc × 100 điểm, 3 nhiệm vụ ngày + 5 nhiệm vụ tuần, VIP 100 Ngọc / mùa. Thay hẳn 3 nhiệm vụ ngày trả Coin. Số liệu: `Docs/ECONOMY.md` mục Battle pass.
  - **Ngày game** đổi lúc 6 giờ sáng GMT+7 cho mọi giới hạn thưởng mỗi ngày, có chốt chặn chỉnh giờ máy (`GameCalendar`).
  - **Hòm thư:** thư từ máy chủ (`dotnet PawAI.Server.dll notice`, `GET /v1/notices`) và thư của game. Cần cập nhật máy chủ mới gửi được.
  - Đụng file của phần Ngọc / đá chọn hệ: `ShopService.Deliver` (dùng lại để giao quà), `EconomyForecast` (thêm thu nhập từ pass), `ShopTests`.
  - Test: 1870 logic + 47 chạm giao diện + 19 chạm vườn + 20 server qua; AsmdefCheck, NetStandardCheck, UnityCompileCheck (thường + Android + iOS) 0 lỗi. Chưa chạy trong Unity thật, trên điện thoại, hay với máy chủ thật.
- **26/12/2026 — Xích đu + ghế gỗ vừa khổ người bé, mũi + vương miện đúng chỗ, dáng ngủ hết vặn** (Dat, 6 ảnh chụp máy; GDD G91, ảnh `Docs/art/50_xich_du_ghe_go.jpg`)
  - Mới: `SeatFit` (SitBox, Bench, Swing, Lying, Hop, Swivel), `HeadWear` (đo da đầu: vương miện, nơ, mũi, miệng), `WalkBench` (ghế là vật cứng + chỗ đứng + đường vòng), `KeepsakeGen` (12 kỷ vật ngậm ở miệng), `CreatureMotion.{MeasureSit, Plank, Lean}`.
  - Sửa: `QuadMotion` (RestHead / BendNeck / SolveHead chia góc gập; xoay người trên không lúc nhảy), `TailChain` (đuôi trên ván, rời món đỡ thì thả êm), `DecorBuilder` (hộp va chạm của ghế phủ cả mặt ghế + lưng tựa), `PetController.UpdatePerch`, `WalkPetView.Mount`, `FaceView` trong shader da + lông.
  - Công cụ: `Tools/GardenShot -walk n0|b0|b1` (bé ngồi xích đu / ghế, `-orbit -oup -odist -wear -keep -face -lie`), `Tools/PetPreview` thêm `warp`, `size`, `head`, `mount`, `seat`.
  - Test: `SeatTests` (11), thêm 2 bài ở `BodyMotionTests`.
  - Chưa làm: chưa chạy trong Unity thật, chưa đo fps.
- **26/12/2026 — Bé nằm trọn trên nệm chòi**: nệm kê theo đáy trũng làm thân lún 13–18 cm, nay kê ngang vành nệm và nằm chếch với camera (GDD G85). Test `HutNest_HoldsTheBodyOnTopOfThePillow` (lưới nệm thật), `SleepHut_PetLiesHeadToDoor_AndSlantedToCamera`. Chưa chạy trong Unity thật.
- **26/12/2026 — Nút "Xóa hết, chơi lại từ đầu" trong bảng DEV** (Dat: "Thêm nút reset all trong dev tool để tôi trải nghiệm game lại từ đầu", "Reset all sẽ xóa coin và mọi thứ nhé")
  - Tab Máy, hỏi lại 1 lần. `FreshStart` xóa cả `persistentDataPath` + PlayerPrefs trừ danh sách giữ (`models`, thư mục của Unity, log), nên file lưu thêm sau này tự được xóa. Để dấu, mở lại tiến trình, xóa trước khi có service nào (`DevReset`), nên app đang tắt có ghi thêm cũng không sót.
  - **Luật cho tính năng mới:** chỉ lưu vào `persistentDataPath` hoặc PlayerPrefs. `FreshStartTests` quét mã nguồn, lưu chỗ khác hoặc lưu vào thư mục được giữ là báo lỗi.
  - Test (sau khi gộp G91 và Ngọc Mắt Mèo): 1856 logic + 18 server + 39 UiTapTests + 19 GardenTapTests; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android Dev) 0 lỗi; bản Release không chứa nút này. Chưa chạy trong Unity thật, chưa thử app tự mở lại trên máy.
- **26/12/2026 — Màn chọn mèo gọn lại: 4 DNA ngẫu nhiên, chỉ lúc vừa nở** (Dat: "Random 4 dna thôi là được, cho coi lúc baby vừa nở thôi. Ko cần cho xem lúc lớn"; GDD G88)
  - Bỏ nút Lúc nhỏ / Lúc lớn, nút "Xem 4 bé khác", `RerollLitter`, `LitterData.Rerolls`. Thay cách chọn bé khác nhất trong 16 lần bốc bằng bốc ngẫu nhiên, chỉ bốc lại khi na ná bé khác. Trứng của bé mới dùng chung màn và luật này.
  - Test (sau khi gộp với ví Ngọc Mắt Mèo): 1836 logic + 16 server + 39 UiTapTests + 19 GardenTapTests; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi. Chưa chạy trong Unity thật.
- **26/12/2026 — Tai cụp hết răng cưa, 4 bé đầu tiên mỗi bé một dáng tai** (GDD G88)
  - **Nguyên nhân nằm trong game, không phải do ảnh dựng:** phép gập cũ quay từng đỉnh quanh 1 điểm theo góc tăng dần, nhân thẳng với trọng số xương tai (không đều). Tai mèo dày như hình nón nên lòng tai chui qua điểm quay, 16-42 mặt lưới mỗi bé lộn ngược. Ở vườn, đi săn, đấu đều bị vì dùng chung `CoatDress`.
  - **Sửa:** `ModelMorph.Fold` uốn quanh ống tròn, `MorphAnchors.FindEars` đo hướng lòng tai, `SmoothFold` vuốt lưới và tính lại pháp tuyến. Còn 0-1 mặt lộn trên Baby, Teen, Adult Light, Adult Shadow.
  - **Sửa kèm:** mèo Lửa trưởng thành tai cụp bị gập luôn 2 sừng, giờ giữ tai đứng như Nước và Thép.
  - Test: `Morph_FoldedEar_IsSmooth`, `Morph_HornedForms_KeepEarsUp`, `CatLitterTests` thêm 4 dáng tai. Tổng sau khi gộp với đá chọn hệ: 1834 logic + 16 server + 39 UiTapTests + 19 GardenTapTests; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi. Chưa chạy trong Unity thật.
- **26/12/2026 — 5 viên đá theo hệ, hình Ngọc mới** (Dat: "Giữ giá. Làm lại hình ngọc. Đá chọn hệ phải chia ra theo hệ, dùng được 1 lần thôi"; GDD G89, G90, ảnh `Docs/art/49_da_chon_he.jpg`)
  - Đá Lửa, Nước, Ánh sáng, Thép, Bóng tối: cùng giá 1.500 Coin hoặc 50 Ngọc, viên nào chỉ cho hệ đó, dùng 1 lần. Chưa có viên cần dùng thì mua ngay trong lúc chọn.
  - Quà mốc 30 VIP battle pass thành "Đá tự chọn hệ": nhận xong chọn 1 trong 5 viên, chưa chọn thì nằm trong túi. Đá chung trong file cũ cũng vậy.
  - Ngọc Mắt Mèo: viên ngọc xanh mài mặt hình đầu mèo có con ngươi. 6 hình vẽ bằng `Tools/Icons/paint_gems.py` (bỏ `render_gem.py`, `render_stone.py`).
  - Test: 1873 logic (`StoneTests` thêm 2) + 20 server + 47 UiTapTests + 19 GardenTapTests; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (Android + iOS) 0 lỗi. Chưa chạy trong Unity thật.
- **26/12/2026 — Ngọc Mắt Mèo, giảm hạt giống, cân bằng lại Coin** (Dat: "Nạp tiền cho nạp thành dạng tiền tệ khác rồi dùng đó, đừng cho thẳng vnđ. Giảm tỉ lệ rớt hạt giống đi. Cân bằng lại tiền coin rớt và giá vật phẩm trong cửa hàng"; GDD G90, `Docs/ECONOMY.md` mục 3 và 5, ảnh `Docs/art/49_da_chon_he.jpg`)
  - Tiền thật chỉ mua Ngọc (50 / 110 / 240). Đá 50 Ngọc hoặc 1.500 Coin. Mã sản phẩm đá cũ bỏ hẳn, chưa từng tạo ở cửa hàng.
  - Ví dùng chung `IGemWallet` (battle pass dùng cho thẻ VIP), `SceneFlow.OpenGems`. Hoàn tiền: máy chủ `RefundWatcher` + `/v1/apple/notifications`, máy thu lại phần chưa tiêu.
  - Hạt rơi: từ 2,6 xuống khoảng 0,15 hạt mỗi lần săn. Mô phỏng kinh tế nay tính hạt rơi thật và sức chứa của luống.
  - Test: `GemTests` (3), `StoneTests` (26), `PurchaseTests` máy chủ (8), `UiTapTests` thẻ Ngọc ở 3 cỡ màn. Tổng 1853 logic + 18 server + 39 UiTapTests + 19 GardenTapTests; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (Android + iOS) 0 lỗi. Chưa chạy trong Unity thật và cửa hàng thật.
- **26/12/2026 — Đá chọn hệ + nạp tiền** (Dat: "Đến lúc thú trưởng thành chọn hệ thì sẽ hỏi họ có muốn mua đá để tiến hóa theo hệ mong muốn không, nếu không sẽ tiến hóa theo rule hiện tại. Đá chọn hệ bán giá cao, hoặc phải nạp tiền"; GDD G89, G90, ảnh `Docs/art/49_da_chon_he.jpg`)
  - Chạm bé Teen đủ lớn: để bé tự chọn (luật cũ) hoặc dùng đá. Đá 1.200 Coin, hoặc bằng tiền (gợi ý 49.000 ₫). Đóng thẻ thì bé chờ ở Teen.
  - Gói mới: `com.unity.purchasing` 5.6.2 (Unity In-App Purchasing). Chỉ `Store/UnityStore.cs` dùng, có `PAWAI_IAP` nên gỡ gói vẫn biên dịch.
  - Máy chủ: `POST/GET /v1/purchases`, bảng `purchases`, kiểm với Google Play Developer API và chữ ký của Apple. **Cần deploy lại** và cài khóa (`Server/README.md` mục 6).
  - Công cụ: `Tools/Icons/paint_gems.py`, `Tools/UiPreview` cảnh `vuon_da_*`, `Tools/UnityCompileCheck/IapStubs.cs`; DEV ▸ Lớn ▸ "Tới lúc chọn hệ", cửa hàng giả ở bảng DEV.
  - Test: `StoneTests` (23), `PurchaseTests` máy chủ (6), `UiTapTests` thẻ đá ở 3 cỡ màn. Tổng 1833 logic + 16 server + 39 UiTapTests + 19 GardenTapTests; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android + iOS) 0 lỗi.
  - **Chưa chạy:** Unity thật, Google Play thật, App Store thật. Gói In-App Purchasing không tải được ở máy test nên phần nối cửa hàng mới biên dịch với API chép từ tài liệu Unity, chưa biên dịch với gói thật.
  - Việc Dat phải tự làm + phần pháp lý: `Docs/BUILD.md` mục 24.
- **26/12/2026 — Chọn 1 trong 4 mẫu mèo lúc đầu game** (Dat; GDD G88, ảnh `Docs/art/48_chon_meo.jpg`)
  - Người mới chọn mèo trước, rồi trứng của đúng bé đó nở. Bé mất thì trứng mới cũng cho chọn, 4 bé cùng giữ 1 nét của bé cũ. Đổi 4 bé khác miễn phí 3 lần.
  - Màn chọn quay bé thật bằng `CatPickBooth` (1 máy to + 4 ô, mỗi khung hình chỉ vẽ 2 máy). `SpeciesAvatar.ViewFrom` để lớp lông tính theo máy của sân khấu này.
  - Công cụ: `Tools/UiPreview` cảnh `chonmeo_*` + `catscenes`, `Tools/Blender/cat_pick_render.py`; `coat_bake.py` thêm mảng tam thể, mặt nạ, vệt trắng.
  - Test: `CatLitterTests` (10), `CatPickTapTests` (5, chạm thật ở 4 cỡ màn). Tổng 1809 logic + 10 server + 36 UiTapTests + 19 GardenTapTests; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi.
  - Chưa chạy trong Unity thật: chưa thấy 5 máy quay vào RenderTexture bằng URP, chưa đo fps lúc bày 4 bé có lông.
- **26/12/2026 — 1 hình nộm cho bé chơi, cổng thi đấu nổi bật, 2 ô 1vs1 · Leo tháp** (Dat; GDD G87, ảnh `Docs/art/47_cong_thi_dau.jpg`)
  - Xóa hẳn màn đấu hình nộm, sổ chiêu, bảng luyện vẽ. Chạm hình nộm thì bé ra cào móng / khoe chiêu, vẫn 6 Sức mạnh mỗi lần, trần 30 / ngày.
  - Sửa kèm: bé cào cây / hình nộm giờ đứng yên hẳn rồi mới chồm lên; trước đó động tác có thể bị hủy vì bé còn đang bước.
  - Công cụ: `Tools/Blender/yard_film.py` + `Tools/FxRender` mode `yard` quay phim sân sau; `coat_bake.py` nướng gần đúng màu lông DNA cho Blender; `Tools/Icons/render_{duel,tower}_tile.py` dựng hình 2 ô.
  - Test: `GardenTapTests` chạm thật vào khắp cổng ở 5 góc máy, hình nộm và nền sân; `GardenTests` (cào / khoe chiêu theo giai đoạn, đủ trần vẫn chơi, chỗ đặt hình nộm và cổng), `UiTapTests` bấm menu → 2 ô → 1vs1 → quay lại → tháp ở 3 cỡ màn.
  - Chưa chạy trong Unity thật: chưa thấy lửa + màn sáng của cổng với Bloom, chưa thử chạm cổng 3D trên máy.
- **26/12/2026 — Mắt có hồn, bước chân chậm lại theo tuổi, lễ tiến hóa thành đóa sen** (Dat: "phần mắt vẫn còn hơi vô hồn… di chuyển chân hơi nhanh, nhất là khi bé còn nhỏ… tiến hóa làm đẹp hơn. K hiện 1 cục bong bóng nữa"; GDD G86):
  - **Mắt:** `EyeGaze` (C# thuần) lái hướng nhìn, mí và con ngươi; shader vẽ lại mống mắt, bóng hốc mắt, đốm sáng. Ảnh `Docs/art/46_mat_co_hon.jpg`.
  - **Bước chân:** `GardenConfig.AgeSpeed` + `WalkPace` + sải bước dài hơn trong `QuadMotion` / `FelineMotion`. Test vườn tính theo tốc độ tuổi; bài "dắt bé 8 mét" cần 8 giây thay vì 4.
  - **Lễ tiến hóa:** `EvolutionBloom` (C# thuần) + `EvolutionCeremonyFx` + `EvolutionReadyFx`. Gỡ quả cầu, kén, đĩa vàng khỏi `PetMoodFx`. `GlowFx` thêm mặt cong (`DrawPatch`), dải lụa (`DrawRibbon`), vành ôm đất (`DrawRim`); ảnh hạt sáng thêm 1 hàng 8 ô. Bản nháp đầu khép cánh thành nụ, nhìn lại ra quả bóng nên bỏ; `EvolutionBloomTests` chặn chuyện đó quay lại. Phim `Docs/art/45_tien_hoa_doa_sen.mp4`.
  - **Công cụ:** `Tools/GardenShot -evolve=<cao trước>:<cao sau>:<hệ>:<giây chờ>:<mốc giây>` chạy mã lễ thật giữa vườn, mỗi khung 1 file hạt sáng + `*_frames.json` để ghép mèo của `Tools/PetPreview`.
  - Chưa chạy trong Unity thật, chưa đo fps.
- **25/12/2026 — Bé tự ngủ ở đâu cũng được trong vườn; gõ 2 lần vào chòi mới vào chòi** (Dat; GDD G85, phim `Docs/art/44_ngu_ngoai_vuon.mp4`)
  - Bộ não chọn chỗ ngủ (cỏ, bóng cây, ghế gỗ) theo nét riêng, thời tiết, độ mệt, chỗ quen. Mưa thì dậy sang chỗ khô ngủ tiếp. Điểm và tốc độ hồi năng lượng giữ nguyên.
  - Thêm `Tools/GardenTapTests`: 9 test chạm thật (vườn, máy quay, chỗ đọc ngón tay, bộ não thật; thân bé rút gọn), gõ hơn 980 điểm trên hình chòi ở 5 góc máy với bé nằm khắp vườn. Test bắt được nóc khối chặn của chòi trùng khít nóc vùng chạm, đã sửa.
  - 1787 test logic + 31 + 9 test chạm qua; UnityCompileCheck, NetStandardCheck, AsmdefCheck 0 lỗi. 14 test mới ở `SleepAnywhereTests` chạy trên địa hình thật. **Chưa chạy trong Unity thật:** cần xem bé nằm sát cỏ, lên xuống ghế, và 2 lần chạm vào chòi trên máy.
- **26/12/2026 — Album ảnh nuôi bé** (Dat: "Bắt thao tác chụp màn hình trong app, và cả bấm nút chụp hình khi đi dạo. Lưu thành album…"; GDD G84, ảnh `Docs/art/43_album_anh.jpg`)
  - `AlbumService` + `PixelShrink` là C# thuần, có test; `AlbumCamera` chụp khung hình, nén JPG ở luồng phụ; `GardenUi.ShowAlbumBook` là màn album. Plugin mới: `Plugins/Android/PawScreenshots.java`, `Plugins/iOS/PawPhotos.mm`, `Editor/GalleryPlist.cs`.
  - Bỏ `GardenUiPostcards.cs`, bỏ mức 12 ảnh / bé (trước đây tự xóa ảnh cũ mà không báo).
  - Quyền mới: `DETECT_SCREEN_CAPTURE` (Android, tự có lúc cài), `NSPhotoLibraryAddUsageDescription` (iOS, chỉ thêm ảnh). Chi tiết `Docs/BUILD.md` mục 20.
  - Test: `AlbumTests`, `UiTapTests` lật trang / ghi chú / xóa / hoàn tác ở 4 cỡ màn, dải hỏi Cất ảnh. File Java biên dịch được với bộ thư viện Android 14 và 15; file iOS chỉ kiểm cú pháp, chưa biên dịch với SDK thật. **Chưa chạy trong Unity thật, chưa lên điện thoại.**
- **26/12/2026 — Pháo hoa làm lại, đèn trời ghi điều ước** (Dat: "làm lại hiệu ứng pháo hoa luôn nhé. Thả đèn trời thì cho ghi điều ước"; GDD G83, ảnh `Docs/art/42_phao_hoa_den_troi.jpg`)
  - `FireworkShow` (8 kiểu quả), `SkyStage` (chỗ đặt, góc máy), `WishRules` (lọc chữ, chia dòng) là C# thuần, có test. `ToyShowView` viết lại; `GlowFx.DrawComet`, `GardenCamera.PlayShot`, `DayNightView.Dusk`, `GardenUi.AskWish` là mới.
  - **Công cụ:** `GardenShot -show` quay phim pháo hoa / đèn trời bằng mã thật, tô bằng CPU, không cần Chromium: `fbx_blender.py` đổi model, `raster_tex.py` chuẩn bị ảnh, rồi `-film=FireworksBig,21,0,15,12`. `UiPreview` cảnh `vuon_uoc`, `vuon_uoctrong`.
  - Test: `SkyShowTests` (mọi quả nổ gọn trong khung ở 9:16, 9:20, 9:21, 3:4; chữ vừa mặt đèn), `UiTapTests` bấm thật nút Thả đèn ở 3 cỡ màn.
  - Chưa chạy trong Unity thật: chưa thấy Bloom thật, tiếng nổ, động tác thật của bé, bàn phím điện thoại; chưa đo fps.
- **25/12/2026 — Lựa chọn ngang hàng cùng màu, Ra ngoài 2 ô vuông to, quầy hàng dạng ô** (Dat; GDD G82). `UiTapTests` thêm test: chạm ô nào ra ô đó, mọi ô cùng màu mặt.
- **25/12/2026 — Bỏ mode đánh với hình nộm (Tập luyện)** (Dat: mode này không còn). GDD G81. Sảnh còn 1vs1 · Leo tháp, mục trong menu đổi tên thành Đấu trường.
- **25/12/2026 — Sửa thẻ 1vs1 / Leo tháp bấm không ăn** (Dat báo từ bản build)
  - Nguyên nhân: lúc đổi sang thẻ giấy, 1 vòng lặp tắt luôn chỗ nhận chạm của cả 3 thẻ ở sảnh. Ảnh xem trước vẫn đúng nên không ai thấy.
  - Cùng lỗi ở tấm ảnh lúc đi dạo về (chạm / vuốt cả tấm không ăn): đã sửa. Menu chân mèo: chạm nhanh 2 lần không còn trúng nhầm mục đang bung ra.
  - Thêm `Tools/UiTapTests`: 13 test bấm thật theo toạ độ (menu → sảnh → 1vs1 → tháp ở 3 cỡ màn, và mọi nút đang hiện của các cảnh trong UiPreview).
- **25/12/2026 — Làm đẹp nét hướng dẫn và ánh sáng ngón tay khi ra chiêu** (Dat: "Làm đẹp phần hiệu ứng hướng dẫn ra chiêu và phần ánh sáng vuốt ra chiêu"; GDD G80, ảnh `Docs/art/39_net_sang_ra_chieu.jpg`)
  - Thay nét trắng + chuỗi chấm bằng dải cọ ánh sáng liền (`LightCanvas`, `RuneGlyph`, `FingerLight`); nét trên đất ở Săn quái hết răng cưa (`GlowFx.DrawBand`). Dòng nhắc 1vs1 / tháp không còn che viên "Vuốt để né".
  - `Tools/UiPreview` vẽ được lưới UI tự dựng và hạt `GlowFx` (không Bloom). 1718 test logic qua, compile Editor / Android / iOS 0 lỗi. **Chưa chạy trong Unity thật:** cần xem độ sáng ngoài trời và số khung hình trên máy yếu.
- **25/12/2026 — Dạo cùng bé: nhịp theo ý bé, hết rung lông, 6 góc máy, ảnh lưu vào máy** (Dat: "Làm lại phần đi dạo…"; GDD G79, phim `Docs/art/40_di_dao_goc_may.mp4`, ảnh `41_sau_goc_may.jpg`):
  - **Nhịp đi:** `WalkPace` (C# thuần) chọn thong thả / thường / lon ton / chạy theo tính nết, nhu cầu, trời, thứ đang chờ phía trước. Nút "Giục bé".
  - **Rung lông** có 4 nguồn, sửa cả 4: thân nhún 2 lần mỗi bước với biên độ cố định; đầu gắn cứng vào ngực; lông lắc theo nhún; toạ độ 3000 m làm lớp lông lệch nhau từng khung. Đo rung nhanh (trên 3,5 lần / giây) ở đầu bé Teen đi 1,25 m/s: 9,2 còn 1,2 mm; ngọn lông thân 1,20 còn 0,68 mm. Bé Baby chạy vẫn nảy rõ (đầu 5–13 mm) vì đó là dáng chạy.
  - **Máy quay:** `WalkCamera` viết lại theo lò xo tắt dần. Đo cả vòng đường × 6 góc × 3 chuyến (`GardenShot -walk -camera`): bé lệch ngang khung TB dưới 5°, máy đứng trong thân cây / đá dưới 0,7% thời gian, bị che dưới 2% (góc Bên hông nhiều nhất). Đổi góc lúc bé đang đi (`-swing`, 60 cú đổi, màn 9:19,5): bé tràn mép màn 34 cú → 5 cú (chóp đuôi, dưới 0,2 giây), nhờ lùi ra khi vòng qua hông và bù quãng trễ lúc bé chạy. Hoa sát ống kính hết bị kéo méo (`PawAIFoliage`: chỉ rẽ nhẹ).
  - **Tấm ảnh lúc về:** đóng được bằng 4 cách. Trước đây không có nút đóng, chạm vào lại mở album, và tấm đứng chờ câu bé viết tới 25 giây.
  - **Lưu ảnh:** `PhotoGallery` (MediaStore), `Editor/GalleryManifest` thêm quyền chỉ cho Android 9 trở xuống lúc build.
  - **Công cụ:** `PetPreview` khoá `shake` (đo rung), `GardenShot -walk` thêm `-view=`, `-tall=`, `-camera`, `-film=`; `UiPreview` cảnh `walk_views`, `walk_card`.
  - Test: 1739 logic (14 test mới; đã gộp bản giao diện giấy + gỗ và ánh sáng ra chiêu) + 10 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; mọi shader biên dịch thử đạt. Chưa chạy trong Unity thật, chưa đo fps; lưu ảnh và 2 ngón tay chưa thử trên điện thoại thật.
- **25/12/2026 — Làm lại toàn bộ giao diện: giấy + gỗ, menu vòng tròn, icon màu, lá bùa; ra chiêu bằng lá bùa** (Dat: "Làm lại toàn bộ giao diện menu, ô, chữ của game…", "Làm lại cách ra skill luôn…"; GDD G77, G78, ảnh `Docs/art/37`–`38`):
  - **Màu, khung, nút:** `UiTheme` + `UiSprites` vẽ giấy, ván gỗ, biển gỗ, lá bùa bằng code; mọi màn dùng chung (vườn, quầy hàng, hòm thư, trò chuyện, sổ tay, nhật ký, bưu thiếp, hướng dẫn, đi dạo, săn quái, 1vs1, sảnh đấu trường, bản đồ tháp, thẻ kết quả).
  - **Font:** Grandstander thay Nunito + Baloo 2. **Icon:** 57 hình màu ở `Resources/UI/Icons`, 23 hình chụp từ model của game.
  - **Menu:** 7 nút tròn quanh chân mèo, bỏ Chơi bóng, thêm Cài đặt; hòm thư chỉ còn quà + nhiệm vụ. Các câu nhắc "ở hòm thư" về cài đặt đã đổi theo.
  - **Ra chiêu:** `CardTouch` (chạm / kéo / vẽ), `RuneTrace` (lần theo nét sáng), `CardMotion` (lá bùa bay, phóng to). `HuntStroke.Aim`, `DuelGestures.Picked` cho hình đang chọn dễ nhận hơn; không chọn lá nào thì nhận hình y như cũ.
  - **Công cụ:** `Tools/UiPreview` thêm cảnh `vuon_*`, `sanh_*`, `raquai_*`, `radau_*` (ngón tay chạy theo kịch bản), `shot.py` tô ảnh không cần Chromium; `Tools/Icons` dựng icon.
  - Test: 1718 logic (12 test mới `CardCastTests`); AsmdefCheck, NetStandardCheck, UnityCompileCheck (Editor / RELEASE_CHECK / Android / iOS) 0 lỗi. Test máy chủ không chạy lại (không đụng Server). Chưa chạy trong Unity thật: ảnh vẽ từ code UI thật bằng bản Unity giả, cảnh nền là hình Blender.
- **25/12/2026 — Sửa lỗi NaN ở mọi xương của mèo + bé tự đánh ngang người dạy** (báo lỗi từ máy thật bản 0.6.0; Dat: "Giảm tự đánh xuống ngang người dạy đi"; GDD G76):
  - **Lỗi NaN:** `SpeciesAvatar.UpdateCreature` chia cỡ thế giới của xương cho cỡ thế giới của cả bé ở mỗi khung hình. Bé bị thu về cỡ 0 đúng 1 khung là 0/0, mọi xương nhận NaN. Báo lỗi chỉ có `localPosition`, không có `localRotation` hay `Visual`, chỉ 1 lần mỗi xương, nên suy ra phép chia này. Giờ tỉ lệ tính 1 lần lúc dựng từ cỡ cục bộ (`ShrinkOf`), bớt luôn mấy trăm phép đọc cỡ mỗi khung.
  - **Chưa biết ai thu bé về cỡ 0:** đọc hết mã đổi cỡ mà chưa thấy chỗ khớp. Bản DEV giờ ghi 1 cảnh báo "Bé đang bị thu về cỡ 0: ..." kèm tên các vật cha (nút **Cả cảnh báo** trong bảng lỗi).
  - **Chặn thêm:** `CreatureMotion` bỏ số hỏng ở đầu vào (điểm nhìn, gió, tốc độ), báo `Broken` nếu đầu ra hỏng thì avatar giữ dáng cũ rồi dựng lại; `PoseEase` hết chia 0/0 khi đỡ quá lâu.
  - **Tự đánh:** `HuntRecorder` đo thêm tốc độ tay, tỉ lệ vẽ ấn, nghỉ tay; `HuntLearn.Credit` ghi phong độ; `HuntPilot.SkillOf` chọn tay nghề. Bảng đo ở GDD G76.
  - **README:** phần Thám hiểm viết lại theo cách chơi mới (trước còn ghi kiểu kéo để chạy).
  - Test: 1713 logic + 10 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; không sửa shader nào. Chưa chạy trong Unity thật nên chưa thấy tận mắt lỗi NaN biến mất; độ giỏi của bé đo bằng máy chơi, chưa phải người thật.
- **25/12/2026 — Săn quái chỉ còn "Vẽ đường săn", đủ 3 chương; bỏ kiểu cũ** (Dat: "Convert pve sang mode mới hết đi. Bỏ mode cũ"; GDD G75, phim `Docs/art/36_san_quai_3_chuong.mp4`):
  - **18 màn** soạn trong `HuntScripts.cs`; trùm Chúa Nấm và Người Đá Sương có bộ ấn riêng; Đá Rêu cuộn tròn khi lăn.
  - **Gỡ kiểu cũ:** kéo để chạy, nút chiêu, đỡ đòn, Vồ ở Săn quái, `HuntStick`, `HuntBot`, bảng chọn kiểu săn. `DuelGestures` giờ chỉ của 1vs1 + tháp, số giữ nguyên.
  - **Bé học cách vẽ:** `HuntRecorder` + `HuntPilot` viết lại theo nét vẽ; nút Tự đánh nhỏ góc phải trên.
  - **Sửa lỗi:** quái bị đẩy lọt vào đá lúc bé lao theo nét; 3 chữ né chồng lên nhau; dơi / chất nhờn chương 2 chìm vào nền.
  - **Công cụ:** `Tools/UiPreview` cảnh `duong1`…`duong18`, `HUNT_AUTO=1` quay bé tự đánh; `Tools/HuntBalance` đo theo chương + hệ.
  - Test: 1704 logic + 10 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; không sửa shader nào. Chưa chạy trong Unity thật, chưa đo fps; độ khó đo bằng máy chơi, chưa phải người thật.
- **25/12/2026 — "Vẽ đường săn": chạm để chạy, nhận hình chuẩn hơn, hoạt cảnh nhanh gấp đôi, hồi chiêu chậm lại** (Dat: "mode pve đang k di chuyển được cũng hơi dở. Tap vào để di chuyển thì sao… detect sai… ultimate đang hơi lâu… hồi skill nhanh quá"; GDD G74, phim `Docs/art/35_cham_de_chay.mp4`):
  - **Chạm:** `PathTouch` (chạm hay nét), `HuntSimulation.Walk.cs` (chạy tới chỗ chạm, đuổi con được chạm, giữ chỗ). `HuntScene.Path` đọc tay, `HuntFxPath` vẽ dấu chân mèo. Bão nét mở bằng nút riêng.
  - **Nhận hình:** `HuntGlyph` thay bộ đọc cũ, làm việc trên điểm màn hình. `HandDrawn` (test) sinh nét tay nguệch ngoạc để đo.
  - **Hồi chiêu:** mỗi hình một mức hồi, thẻ hiện giây; Nộ, Bão nét, mực đầy chậm lại.
  - **Sửa lỗi:** `Waiting(Shape.None)` đếm nhầm quái không có ấn, làm nét chém thường được tính giá của hình.
  - **Công cụ:** `Tools/UiPreview` giờ biết ngón tay có nằm trên nút không (bản giả cũ luôn trả lời không, nên nút Bão nét không bấm được khi xem thử); `HUNT_LOG=1` in giờ từng sự kiện để chọn đoạn quay; cảnh mới `chamduong<n>`.
  - Test: 1712 logic + 10 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; không sửa shader nào. Chưa chạy trong Unity thật, chưa đo fps; độ chuẩn đo bằng nét tay giả, chưa phải ngón tay người.
- **25/12/2026 — Làm lại toàn bộ âm thanh** (Dat: "làm lại phần âm thanh. Tiếng kêu của bé, tiếng lúc chạm vào, tiếng di chuyển… Bé mèo thì âm thanh về mèo. Nhạc nền cũng cần làm lại. Các tiếng phản hồi cũng nên làm lại cho hay"; GDD G73):
  - **Bỏ `SoundSynth`** (tạo tiếng bằng code). Thay bằng 395 file OGG (~16 MB) trong `Resources/Audio`: 133 tiếng ngắn, 9 tiếng lặp, 6 bài nhạc. Danh sách ở `SoundBank` (C# thuần), phát bằng `Sfx` viết lại, nhập vào Unity theo `AudioImportPostprocessor`.
  - **Tiếng mèo** cắt từ bản thu mèo thật (Wikimedia Commons, CC0 / phạm vi công cộng), 13 kiểu theo tâm trạng, 2–5 bản mỗi kiểu; thêm 4 tâm trạng Từ chối, Ra đòn, Đau, Gào.
  - **Chạm + di chuyển:** `BodyTouch` báo bàn chân chạm đất, bật nhảy, tiếp đất, nằm; `PetBodyAudio` đổi thành tiếng theo mặt đất (`StepGrounds`). Bỏ kiểu đếm giờ cũ.
  - **Nhạc:** Garden, GardenNight, Walk, Battle, Hunt, Boss tự soạn; nhạc nhường tiếng ở khoảnh khắc lớn.
  - **Công cụ:** `Tools/AudioForge` (dựng, xuất, đo kiểm), nguồn + giấy phép ở `Docs/AUDIO_CREDITS.md`.
  - **Yếu nhất:** tiếng gõ kiến, thở ngủ, lắc lông, gãi, hít ngửi chưa có bản thu thật, đang dựng từ mẫu khác. Kho Freesound / OpenGameArt không cho công cụ tự động tải nên không dùng.
  - Test: 1661 logic + 10 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; `check.py` đạt cả 395 file. Chưa chạy trong Unity thật; tiếng được chọn bằng số đo và máy nhận dạng âm, chưa có người nghe.
- **24/12/2026 — Mắt mèo thật hơn, "Vẽ đường săn" dồn dập hơn, hoạt cảnh cận mặt** (Dat: "Mắt hơi to, nhìn hơi giả… cách chơi mới hơi dễ… làm nhiều quái hơn đánh cho sướng, vẽ hình nhiều hơn" và "Làm thêm các hoạt cảnh zoom cận mặt khi ra skill ultimate ở săn quái… điện ảnh lên… Hiệu ứng đẹp nhiều vào"; GDD G67, G71, G72, ảnh `Docs/art/32`, `34`, phim `33`):
  - **Mắt:** shader `ModelSkin` vẽ lại khe mắt, thớ mống mắt, con ngươi thoi, bóng mí, giác mạc ướt; cỡ mắt tính lại cho 12 model.
  - **Vẽ đường săn:** `HuntSimulation.Shapes.cs` (ấn, 5 đòn, vẽ nối, nhịp, Bão nét), kịch bản 6 màn viết lại trong `HuntPathPlans`. `HuntHudSeals` + `ShapeLook` vẽ hình trên đầu quái.
  - **Hoạt cảnh:** `HuntCine` là kịch bản thuần C# (mốc thời gian + góc máy), `HuntCineStage` là sân khấu: bé và phông nằm ở layer 29, máy chỉ vẽ layer đó nên cây, quái không che được. Sự kiện của khung hình mở cảnh được giữ lại, phát lúc về bãi. Đèn riêng cho bé qua biến toàn cục `_PawAICine*` trong `PawAIModelCoat.hlsl`. `HuntFxUlt` là đợt sóng hệ khi về bãi.
  - **Công cụ:** `Tools/UiPreview` giờ đặt được mèo thật (lông DNA, cử động) vào màn săn khi có `PET_MESH`; cảnh mới `dienanh<Hệ>`, `sieucap<Hệ>`, `baonet<Hệ>`, mốc chụp `CINE_AT`, quay phim `CINE_FILM`.
  - Test: 1658 logic + 10 server qua; AsmdefCheck, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; mọi shader biên dịch thử đạt, 3 shader mới sửa qua thêm thư viện URP thật (Vulkan, Metal, GLES3). Chưa chạy trong Unity thật, chưa đo fps, chưa có ai vẽ thử bản khó này bằng ngón tay.
- **24/12/2026 — Sửa lỗi shader `PawAI/ModelFur` trên Unity thật** (Dat gửi ảnh: "HLSLcc: Unrecognized sampler 'sampler_BaseMap'"): lớp lông đọc `_CoatMap` / `_MarkMap` bằng `sampler_BaseMap` nhưng không đọc `_BaseMap`, nên Metal / Vulkan / GLES không nhận bộ lọc. Đổi sang `sampler_CoatMap`. `Tools/ShaderPreview/compile.py` giờ báo lỗi kiểu này ở mọi shader (chạy lại trên bản cũ thì bắt được). Soát thêm một lần 22 shader bằng thư viện URP thật (bản 10.10.1 trên registry của Unity, có và không có đèn phụ): 0 lỗi.
- **24/12/2026 — Săn quái "Vẽ đường săn", bản thử chương 1** (Dat: "Oke làm thử Vẽ đường săn cho chương 1 đi"; GDD G70, phim `Docs/art/30`, ảnh `31`):
  - **Luật:** `HuntStroke` (nét vẽ, mực, nhận vòng khoanh), `HuntSimulation.Path.cs` (lao chém, nhát kết, vuốt né, gom đàn, hái quả), `HuntPathConfig` + `HuntPathPlans` (số liệu + 6 màn). `HuntConfig.Path == null` thì mọi thứ chạy như cũ.
  - **Màn hình:** `HuntScene.Path.cs` (vẽ bằng ngón tay lên mặt bãi, máy quay cao hơn, đi theo đàn), `HuntHudPath` (3 thẻ + thanh mực), `HuntFxPath` (nét sáng, vệt chém, nhát kết, vòng gom). Bé chưa có hệ dùng màu hồng riêng `ElementPalette.Kitten`.
  - **Vào chơi:** Săn quái ▸ chạm màn chương 1 ▸ "Vẽ đường săn (thử)". Bảng DEV ▸ Săn quái có nút vào thẳng 1-1…1-6.
  - **Người chơi máy** `HuntPathBot` chỉ dùng đúng những gì ngón tay làm được; đo độ khó bằng `Tools/HuntBalance -- ve [số trận] [hệ] [lệch tuổi] [Trường=số]`, dựng phim bằng `Tools/UiPreview` cảnh `duong<n>`, `soiduong<n>`, `meoduong<n>`, `duonghet<n>`, `quayduong<n>`.
  - Test: 1601 logic (29 test mới trong `HuntPathTests`) + 10 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi. Chưa chạy trong Unity thật, chưa đo fps, chưa có ai vẽ thử bằng ngón tay.
  - **Nếu Dat thích:** thêm kịch bản chương 2, 3 vào `HuntPathPlans`, mở `HuntPathConfig.Has`, dạy bé tự vẽ, rồi mới bỏ kiểu cũ.
- **24/12/2026 — Trận 1vs1 + Leo tháp: chỉ vuốt né + vẽ hình, nhịp nhanh, hiệu ứng mới** (Dat: "ko làm phần di chuyển nữa. Chỉ giữ cách vuốt để né… Và vẽ hình để ra đòn. Chạm cũng ko cần… nhịp độ phải nhanh và cuốn. Hiệu ứng đánh nhau nhiều và đẹp"; GDD G69, phim `Docs/art/27`, `28`, ảnh `29`):
  - **Luật:** `DuelSimulation.Auto.cs` (bé tự chạy, chuỗi cào 3 nhịp, bước chân, liên chiêu, gồng). Bỏ kéo, chạm, giữ khiên, đỡ đòn khỏi trận; `HuntSimulation` (Săn quái) không đổi luật.
  - **Màn hình:** `DuelHudMoves` (4 thẻ hình, chữ VUỐT!, đồng hồ liên chiêu, cắt cảnh Tuyệt chiêu), `DuelFxCombat` (hiệu ứng cào, gồng, né, liên chiêu). Bảng mẫu hình không còn đè lên hình vừa vẽ.
  - **Lỗi cũ sửa kèm:** vòng vàng báo sớm 2 bước so với đòn thật của quái, càng lệch khi quái bị làm chậm; vuốt đúng lúc mà lướt ra xa thì không được tính né chuẩn; lướt xuyên qua cột pha lê; 2 bé có lúc chồng lên nhau sát viền; đầm lầy / băng không ảnh hưởng cú lao.
  - **Công cụ mới:** `Tools/DuelBalance -- nhip` (đo nhịp trận), `-- tune` (tự dò số 5 hệ), `-- nguon` (sát thương tới từ đâu), `Tools/TowerBalance chinh` (tự dò sức từng tầng).
  - **Còn lại:** chưa chạy trong Unity thật, chưa đo fps (hiệu ứng nhiều hơn trước: xem fps trên điện thoại đầu tiên). Máy chủ phải lên cùng bản game (giao thức v8).
  - Test: 1572 logic + 10 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi. Phim và ảnh là vẽ thử ngoài Unity bằng màn trận thật của game (mèo trong phim chưa mặc bộ lông DNA).
- **24/12/2026 — Mèo tiếp đất hết giật, nằm sát đất** (Dat: "Sửa nốt chỗ giật lúc tiếp đất và thân lún khi nằm"; GDD G68, ảnh `Docs/art/25`, `26`, phim `23` dựng lại):
  - **Giật lúc tiếp đất:** lúc chúi đầu xuống, thân xoay quanh hông nên vai tụt rồi bị đất hất ngược lên. Giờ xoay quanh vai, chân về đúng chỗ đáp trước khi chạm, thân rơi tiếp theo đà rồi hãm dần. Đo 12 model × 5 kiểu nhảy và nhảy lên / xuống chỗ cao: bước giật lớn nhất trong 1 khung từ 86 mm (`Cat_Ultimate_Steel`), 48 mm (`Cat_Ultimate_Water`) còn dưới 12 mm (riêng `Cat_Ultimate_Water` nhảy xoáy còn 15 mm ở lúc nhấc chân).
  - **Lún khi nằm:** trước đây chỉ đo vài điểm da nên bụng chìm tới 5 cm, chân tới 16 cm lúc bò dậy. Giờ `GroundSkin` đo da theo đúng trọng số xương, `QuadContact` nâng đúng phần đang chìm, `LiftFlow` cho phần nâng trôi êm. Nằm yên, 12 model × 5 kiểu: bụng / ngực cách mặt đất −9 đến +12 mm, bàn chân, đùi không chìm quá 8 mm.
  - **Đuôi:** cuộn tròn thì dáng đuôi muốn tới nằm dưới mặt đất, có đốt bị dựng đứng rồi lật hướng trong 1 khung. `TailChain.LayGoal` trải dáng đó lên mặt đất trước.
  - **Còn lại:** nếp da khuất ở nách, khuỷu chìm 2–4 cm dưới bụng (ép nó lên thì cả bụng bị hở khỏi mặt đất); lúc đang lật người có chỗ chìm thoáng qua tới 3 cm. Bước giật 12–24 mm vẫn còn ở vài chỗ không phải tiếp đất: cào, vồ của bé Baby, `Cat_Ultimate_Water` quay gấp lúc chạy, ngửa bụng bò dậy.
  - Test: 1565 logic (13 test mới; chạy với mã cũ thì hỏng đúng 5 kiểu nằm + 4 kiểu nhảy) + 10 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi. Chưa chạy trong Unity thật, chưa đo fps.
- **24/12/2026 — Mèo cử động có trọng lượng, lông bay theo gió, không xuyên vật cứng** (Dat: "làm nét model và xương, cách di chuyển, cử động, lông da bay trong gió không lỗi. Không đi xuyên vật thể cứng…"; GDD G68, phim `Docs/art/23_meo_cu_dong.mp4`, ảnh `Docs/art/24`–`26`):
  - **Xương, da:** sửa lúc Unity nhập model, không gen lại. Khớp chân về giữa ống chân, trọng số mịn, thêm 5 xương thịt mềm. Da giữa 2 chân trước trước đây giãn tới 13 lần khi vung chân, giờ nặng nhất khoảng 8 lần ở `Cat_Ultimate_Fire` (cạnh lưới dưới 2 cm, nằm trong lông), đa số dưới 5.
  - **Chuyển động:** xoay có đà, chân bám đất, 5 kiểu nằm, 6 kiểu nhảy, 3 đường cào, đuôi / tai / thịt có quán tính (GDD G68).
  - **Lông:** shader `ModelFur` vẽ 5–12 lớp vỏ, sợi ngả theo gió + theo đà.
  - **Vật cứng:** vườn hỏi collider quanh bé; đi dạo (gốc cây, đá, biển, cột đèn), săn, tháp thì cảnh tự đăng ký vật cản (`MotionSolids`). Chỗ đứng của bé vẫn do luật cũ quyết định, phần này chỉ giữ đầu, đuôi, chân khỏi thò qua. Đang ngồi xích đu thì tạm bỏ qua.
  - **Đo bằng số trên 12 model** (`Tools/PetPreview`, khoá `log` và `pops`): vào tường 0 mm ở gần hết các dáng (nhiều nhất 8 mm); đi, chạy, nhảy lún đất dưới 1 cm; nằm lún 1–5 cm vào thảm cỏ. Khớp bật trong 1 khung từ tối đa 210 mm còn dưới 30 mm lúc nằm / xoay / đi; lúc tiếp đất ở `Cat_Ultimate_Steel` và `Cat_Ultimate_Water` vẫn còn chỗ 40–90 mm. (Lún và giật tiếp đất đã sửa, xem mục trên.)
  - **Muốn hơn nữa phải có model mới:** lưới hiện là 1 khối liền nên cánh của Ultimate Ánh Sáng chưa vỗ được, ngón chân và vuốt chưa xoè riêng, hàm chỉ há 1/3.
  - Test: 1552 logic (31 test mới trong `BodyMotionTests`; đã gộp bản vườn rau, bãi cát cùng ngày) + 10 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; mọi shader biên dịch thử đạt.
  - Chưa chạy trong Unity thật, chưa đo fps. Phim và ảnh là vẽ thử bằng WebGL với đúng mã chuyển động + shader của game.
- **24/12/2026 — Hết "thú trắng", DNA hiện rõ trên cả 12 model mèo, 2 hướng Dễ thương / Ngầu** (Dat: "Hiện tôi chỉ thấy mỗi thú trắng, chưa thấy dna… làm nét phần model cho thú. Có 2 hướng… ngầu… và dễ thương… vẫn có thể có cả 2"; GDD G67, ảnh `Docs/art/19`–`22`):
  - **Vì sao trắng:** (1) shader nhận ra vùng lông bằng ngưỡng đo trên ảnh sRGB nhưng game đọc ảnh ở không gian Linear, nên phần lớn lông không được nhuộm; (2) 4 trong 6 màu lông của mèo gần như trắng; (3) model gen không có hoa văn, đa số gene không nối vào đâu.
  - **Bộ lông:** `coat_masks.py` nướng cho mỗi model 2 ảnh vùng (lông, bụng, chóp, vằn, đốm, mặt nạ, vệt trắng) theo xương nên hoa văn không đứt ở đường nối ảnh. `CoatLook` đổi DNA thành màu, shader `ModelSkin` tô, vẽ lại mắt + mũi, má hồng, vệt chiến binh.
  - **Dáng:** `ModelMorph` nắn bản sao lưới của từng bé: 4 kiểu tai, 5 kiểu đuôi, má, mõm, cỡ mắt, gờ mày, bờm cổ.
  - **2 hướng:** `PetStyleRules` tính từ điểm Chăm sóc và Sức mạnh + Tốc độ. Bảng DEV ép được để xem.
  - **Trứng** lốm đốm theo màu lông thật của bé.
  - **Sửa kèm:** `Cat_Ultimate_Water` có 10.026 / 13.999 mặt lưới quay vào trong (Steel 83, Shadow 10), giờ tự lật lại lúc nhập (`MeshWinding`); bé mập lên / săn lại từ từ thì trước đây không bao giờ dựng lại dáng vì mốc so sánh bị ghi đè mỗi khung hình.
  - **Dung lượng:** 24 ảnh PNG thêm ~20 MB vào repo; trong game nén ASTC khoảng 1,5 MB mỗi model, chỉ nạp model đang dùng.
  - **Công cụ:** `Tools/PetPreview` vẽ mèo ngoài Unity bằng luật + shader của game.
  - Test: 1509 logic + 10 server qua; AsmdefCheck 3 chế độ, NetStandardCheck, UnityCompileCheck (thường + Android) 0 lỗi; mọi shader biên dịch thử đạt. Chưa chạy trong Unity thật: hình là vẽ thử bằng WebGL ở dáng đứng nghỉ, chưa xem lúc bé cử động, chưa đo fps.
- **24/12/2026 — Vườn rau, bãi cát, bong bóng, bảng chỉ đường** (Dat: "vườn rau khó click… thời gian thu hoạch sớm quá… bắt sâu (bằng bé thú)… giỏ đựng trái… trái nhỏ quá… bãi cát chưa giống thật, click vào vẫn có hiệu ứng giả, làm hiệu ứng bé cào cát lắp lại đi… đồ chơi bong bóng xấu… bảng chỉ đường ở đấu trường hiện text sai layout"; GDD G24, G54):
  - **Khó click:** khối chạm cao 0,8 m của luống trước che luống sau khi nhìn từ camera. Bỏ khối, lấy luống gần điểm chạm trên mặt đất nhất; luống giãn từ 0,8 m lên 1,25 m. Chạm luống thì cây rung, không còn cả luống nảy.
  - **Trồng lâu hơn:** dâu 8, cà rốt 14, việt quất 24, bí ngô 36 giờ (tưới đều thì một nửa), đất ẩm 1,5 giờ, sâu tới 1 / 2 / 3 / 4 lần mỗi vụ kể cả lúc tắt app. Số quả giữ nguyên nên Coin không đổi. File cũ giữ phần trăm đã lớn (`FarmData.GrowRules`).
  - **Bé bắt sâu:** chạm luống có sâu là bé ra rình, vồ, có lúc hụt phải rình lại. Sâu vẽ to 1,6 lần.
  - **Giỏ quả:** `BasketPile` xếp quả từ đáy lên, quả to 1,5–1,7 lần, tối đa 24 quả.
  - **Bãi cát:** `SandBed` + `SandView` (lưới độ cao, vân `Ground_Sand` dựng bằng `garden_textures.py sand`), model `Garden_SandCorner` chỉ còn đá + cào (`Rake`). Bỏ nảy cả bãi khi chạm. Bé cào từng nhát, lấp hố lại (`GardenHabits.Sand.cs`); bẩn thì cào tre kéo qua cào sạch.
  - **Bong bóng:** model `Toy_BubbleMachine` (`garden_build.py`), shader `PawAI/Bubble` trong suốt loang màu, bong bóng nối nhau bay ra từ miệng loa.
  - **Bảng chỉ đường:** đã bỏ hẳn (Dat, chiều 24/12: "bỏ cái bảng ngay đấu trường đi"). Chạm cổng hoặc hình nộm vẫn mở sảnh.
  - Test: 1505 logic + 10 server qua; AsmdefCheck, NetStandardCheck, UnityCompileCheck 0 lỗi. Chưa chạy trong Unity thật; shader `PawAIBubble` chưa biên dịch thử (không có trình biên dịch shader ở máy làm việc), lỗi thì game tự dùng quả cầu xanh như cũ.
- **25/12/2026 — Cây 1 / 3 / 5 / 7 ngày, thấy rõ cây lớn, 1 chỗ cho ăn** (Dat: "trồng cây lâu hơn, tùy cây, từ 1 3 5 7 ngày, cây 7 ngày cho tác dụng về chỉ số… cho thấy rõ quá trình lớn lên… phải chăm tưới nước hơn… lỗi UI phần dĩa trên khay… gộp thành 1 chỗ cho ăn thôi"; GDD G24):
  - **Thời gian:** dâu 1, cà rốt 3, việt quất 5, bí ngô 7 ngày. Ẩm = đúng tốc độ, khô = 1/4. Tưới 1 lần ẩm 8 giờ. Sâu 1 / 3 / 5 / 7 lần mỗi vụ.
  - **Bí ngô:** mỗi quả +1% Máu và Công vĩnh viễn, tối đa +10% mỗi bé.
  - **Dáng cây:** 7 giai đoạn, khát thì rũ lá + giọt nước báo, thẻ tình trạng luống.
  - **Lỗi đĩa trên khay:** `TrayDishInset` cộng cứng 0,22 m trong khi đĩa rộng 0,5 m, mép đĩa ra tới 0,47 m còn lòng khay chỉ 0,43 m nên đâm xuyên vành; lúc bé ăn vội còn đẩy đĩa thêm 12 cm. Giờ `TraySpot` tính theo cỡ đĩa thật và cú đẩy bị giữ trong lòng khay; khay rộng 1,1 m.
  - **1 chỗ cho ăn:** giỏ quả về sát khay, chạm giỏ hay khay ra cùng 1 thẻ. Chậu hoa dời xuống, hoa cỏ không mọc trong khay / giỏ.
  - **Kinh tế:** 3 luống gieo được ít hơn nên tăng số quả mỗi vụ; `ShopTests.Forecast` vẫn trong khoảng.
  - Thử chạm: `Tools/GardenShot -tap` bắn tia thật từ camera vào mọi collider, khay và giỏ trúng hết, 6 / 1152 điểm trượt ở ngọn cây đầu luống lúc máy quay thấp. `UiTapTests` có thẻ cho ăn và thẻ luống. Chưa chạy trong Unity thật.
