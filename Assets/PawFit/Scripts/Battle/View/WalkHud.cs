using System;
using System.Collections.Generic;
using PawFit.Core.Audio;
using PawFit.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawFit.Battle.View
{
    /// <summary>
    /// Giao diện màn Đi dạo (màn DỌC; Phase 17: nhìn bằng mắt bé, bản đồ khám phá; Phase 18 làm lại theo bộ giao diện chung):
    /// thẻ kính trên cùng (tên nơi, thanh sức bé, nút Về nhà), la bàn kính mờ (B / Đ / N / T, "?" = điểm mốc lạ gần đây,
    /// ★ = điểm mốc đã biết, ♥ = bạn nhỏ), 2 chip đồ nhặt / khám phá, bản đồ nhỏ bo góc phủ sương mù (chạm = mở bản đồ to, chọn
    /// điểm mốc đã biết để bé tự đi tới), nút đổi góc nhìn. Cần điều khiển hiện ở chỗ ngón tay chạm, chữ lớn / gợi ý giữa màn,
    /// thẻ kết quả khi về nhà. Chỉ hiển thị, luật ở WalkSimulation.
    /// </summary>
    public sealed class WalkHud : MonoBehaviour
    {
        private const float MapSize = 300f;
        private const int BaseRes = 128;
        private static readonly Color Gold = UiTheme.Gold;
        private static readonly Color Pink = Prim.Hex("#FF9BB3");
        private static readonly Color Energy = Prim.Hex("#FFD15C");

        private Canvas _canvas;
        private RectTransform _safe, _home, _viewBtn, _mapBtn, _compass;
        private Text _loot, _explore, _hint, _big;
        private Image _hintBox;
        private UiBar _time;
        private Button _view;
        private BattleUi.Stick _stick;
        private GameObject _result, _bigMap;
        private float _hintT, _bigT;

        private WalkMap _map;
        private Texture2D _baseTex, _fogTex;
        private Color32[] _fogPx;
        private Color32 _fogColor;
        private int _fogVer = -1;
        private MapView _mini, _large;
        private readonly List<Text> _compassMarks = new List<Text>();

        /// <summary>1 bản đồ đang hiện (nhỏ ở góc hoặc to giữa màn): nền + sương + chấm điểm mốc + mũi tên của bé.</summary>
        private sealed class MapView
        {
            public RectTransform Root;
            public float Size;
            public RectTransform Pet;
            public readonly List<Text> Marks = new List<Text>();
            public Text Friend;
        }

        public bool ResultShown => _result != null;

        /// <summary>Đang mở bản đồ to (màn đi dạo tạm dừng).</summary>
        public bool MapOpen => _bigMap != null;

        public static WalkHud Create(Transform parent, string title, Action onHome, Action onView, Action onMap)
        {
            var go = new GameObject("WalkUI");
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<WalkHud>();
            hud.Build(title, onHome, onView, onMap);
            return hud;
        }

        private void Build(string title, Action onHome, Action onView, Action onMap)
        {
            _safe = Ui.Canvas("WalkCanvas", 40, out _canvas, transform);
            _stick = new BattleUi.Stick(_canvas);

            // ---- thẻ trên cùng: nơi đang dạo + sức bé + Về nhà
            RectTransform top = BattleUi.Glass(_safe, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -16f), 150f);
            BattleUi.Badge(top, out _, new Vector2(0f, 0.5f), new Vector2(88f, 0f), 116f, UiIcon.Leaf, UiStyle.Mint);
            Text t = BattleUi.Outlined(top, title, 34, Color.white, TextAnchor.MiddleLeft, 2f);
            Ui.Fit(t, 20);
            Ui.Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(160f + 300f, -40f), new Vector2(600f, 46f));
            Image bolt = Ui.Icon(top, UiIcon.Bolt, Energy, 38f);
            Ui.Place(bolt.rectTransform, new Vector2(0f, 1f), new Vector2(160f + 20f, -94f), new Vector2(38f, 38f));
            _time = Ui.Bar(top, new Vector2(540f, 26f), Energy, new Color(0f, 0f, 0f, 0.4f), false, "Energy");
            Ui.Place((RectTransform)_time.transform, new Vector2(0f, 1f), new Vector2(160f + 50f + 270f, -94f), new Vector2(540f, 26f));
            Button home = Ui.Button(top, "Về nhà", UiStyle.Light, new Vector2(204f, 84f), UiIcon.Home, 30);
            _home = (RectTransform)home.transform;
            Ui.Place(_home, new Vector2(1f, 0.5f), new Vector2(-120f, 0f), new Vector2(204f, 84f));
            home.onClick.AddListener(() => onHome?.Invoke());

            // ---- la bàn: viên thuốc kính, chữ trượt theo hướng bé nhìn, vạch vàng ở giữa = hướng đang nhìn
            float y0 = -16f - 150f - 16f;
            Image compass = BattleUi.Pill(_safe, new Vector2(0f, 1f), new Vector2(24f + 330f, y0 - 34f), new Vector2(660f, 68f), "Compass");
            _compass = compass.rectTransform;
            Image tick = Ui.Rounded(_compass, Gold, 3f, "Tick");
            Ui.Place(tick.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(6f, 16f));

            // ---- 2 chip: đồ nhặt được + khám phá
            RectTransform loot = Ui.Chip(_safe, UiIcon.Bag, Color.white, "", new Vector2(660f, 64f), out _loot, UiStyle.Glass, "Loot");
            Ui.Place(loot, new Vector2(0f, 1f), new Vector2(24f + 330f, y0 - 68f - 14f - 32f), new Vector2(660f, 64f));
            _loot.fontSize = 27;
            RectTransform explore = Ui.Chip(_safe, UiIcon.Compass, Color.white, "", new Vector2(660f, 64f), out _explore, UiStyle.Glass, "Explore");
            Ui.Place(explore, new Vector2(0f, 1f), new Vector2(24f + 330f, y0 - 68f - 14f - 64f - 12f - 32f), new Vector2(660f, 64f));
            _explore.fontSize = 27;

            // ---- bản đồ nhỏ (khung trắng bo góc, chạm = mở bản đồ to) + nút đổi góc nhìn
            _mapBtn = Ui.Node(_safe, "MiniMap");
            Ui.Place(_mapBtn, new Vector2(1f, 1f), new Vector2(-24f - 158f, y0 - 158f), new Vector2(MapSize + 16f, MapSize + 16f));
            Ui.ShadowFor(_mapBtn, 40f, 0.3f, 8f);
            Image frame = Ui.Rounded(_mapBtn, Color.white, 40f, "Frame");
            Ui.Stretch(frame.rectTransform);
            frame.raycastTarget = true;
            var mb = _mapBtn.gameObject.AddComponent<Button>();
            mb.targetGraphic = frame;
            mb.transition = Selectable.Transition.None;
            mb.onClick.AddListener(() =>
            {
                Sfx.Play(SoundId.UiTap, 0.3f);
                onMap?.Invoke();
            });
            Image tag = Ui.Rounded(_mapBtn, UiTheme.Main(UiStyle.Teal), 30f, "Tag");   // dấu "chạm để mở"
            Ui.Place(tag.rectTransform, new Vector2(1f, 0f), new Vector2(-22f, 22f), new Vector2(60f, 60f));
            Image ti = Ui.Icon(tag.rectTransform, UiIcon.Map, Color.white, 36f);
            Ui.Place(ti.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f));

            _view = Ui.Button(_safe, "Nhìn bé", UiStyle.Light, new Vector2(MapSize + 16f, 84f), UiIcon.Eye, 30);
            _viewBtn = (RectTransform)_view.transform;
            Ui.Place(_viewBtn, new Vector2(1f, 1f), new Vector2(-24f - 158f, y0 - MapSize - 16f - 18f - 42f), new Vector2(MapSize + 16f, 84f));
            _view.onClick.AddListener(() => onView?.Invoke());

            // ---- giữa màn
            _hintBox = BattleUi.Pill(_safe, new Vector2(0.5f, 0f), new Vector2(0f, 330f), new Vector2(1000f, 124f), "Hint");
            _hint = Ui.Fit(Ui.Label(_hintBox.rectTransform, "", 34, Color.white), 20);
            Ui.Stretch(_hint.rectTransform, 30f, 8f, 30f, 8f);
            _hintBox.gameObject.SetActive(false);
            _big = BattleUi.Outlined(_safe, "", 64, Prim.Hex("#FFF0A0"), TextAnchor.MiddleCenter, 3f);
            Ui.Fit(_big, 30);
            Ui.Place(_big.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 240f), new Vector2(1040f, 150f));
        }

        // ------------------------------------------------------------------ thẻ cách chơi (lần đầu)

        private GameObject _howTo;

        /// <summary>Đang mở thẻ "cách chơi" (màn tạm dừng).</summary>
        public bool HowToOpen => _howTo != null;

        public void ShowHowTo(string title, IList<BattleUi.HowToRow> rows)
        {
            if (_howTo != null) return;
            _howTo = BattleUi.HowTo(_canvas.transform, title, rows, () => _howTo = null);
        }

        /// <summary>Chạm này rơi vào nút / bản đồ (để không tính là kéo cần điều khiển hay chạm đất).</summary>
        public bool IsOverButton(Vector2 screen) =>
            _result != null || _bigMap != null || _howTo != null || Over(_home, screen) || Over(_viewBtn, screen) || Over(_mapBtn, screen);

        private static bool Over(RectTransform rt, Vector2 screen) => rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, screen, null);

        /// <summary>Phần sức bé còn lại (0..1).</summary>
        public void SetTime(float left01) => _time.Set(left01);

        public void SetLoot(string text) => _loot.text = text;

        public void SetExplore(string text) => _explore.text = text;

        /// <summary>Đang nhìn bằng mắt bé thì nút ghi "Nhìn bé" (bấm để lùi camera ra sau lưng), và ngược lại.</summary>
        public void SetView(bool eyes) => Ui.SetLabel(_view, eyes ? "Nhìn bé" : "Mắt bé");

        public void SetStick(bool active, Vector2 basePos, Vector2 knobPos) => _stick.Set(active, basePos, knobPos);

        public void Hint(string text, float seconds = 2f)
        {
            _hint.text = text;
            _hintT = seconds;
            _hintBox.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public bool HintShowing => _hintT > 0f;

        public void Big(string text, float seconds = 1.4f)
        {
            _big.text = text;
            _bigT = seconds;
            _big.transform.localScale = Vector3.one * 1.25f;
        }

        // ================================================================== la bàn

        /// <summary>La bàn theo hướng bé nhìn: chữ B / Đ / N / T, "?" điểm mốc lạ trong tầm gợi ý, ★ điểm mốc đã biết (gần), ♥ bạn nhỏ đã thấy.</summary>
        public void SetCompass(float yawDeg, WalkSimulation sim)
        {
            int used = 0;
            void Mark(float bearingDeg, string text, Color c, int size)
            {
                float rel = Mathf.DeltaAngle(yawDeg, bearingDeg);
                if (Mathf.Abs(rel) > 70f) return;
                if (used >= _compassMarks.Count)
                {
                    Text nt = BattleUi.Outlined(_compass, "", 34, Color.white, TextAnchor.MiddleCenter, 2f);
                    Ui.Place(nt.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80f, 60f));
                    _compassMarks.Add(nt);
                }
                Text m = _compassMarks[used++];
                m.gameObject.SetActive(true);
                m.text = text;
                m.color = c;
                m.fontSize = size;
                m.rectTransform.anchoredPosition = new Vector2(rel / 70f * 300f, 2f);
            }
            Mark(0f, "B", Color.white, 34);
            Mark(90f, "Đ", Color.white, 34);
            Mark(180f, "N", Color.white, 34);
            Mark(270f, "T", Color.white, 34);
            List<WalkLandmark> lms = sim.Map.Landmarks;
            for (int i = 0; i < lms.Count; i++)
            {
                float d = WalkMap.Dist(lms[i].X, lms[i].Y, sim.PetX, sim.PetY);
                float bearing = Mathf.Atan2(lms[i].X - sim.PetX, lms[i].Y - sim.PetY) * Mathf.Rad2Deg;
                if (!sim.LandmarkFound(i))
                {
                    if (d <= sim.Config.HintRange) Mark(bearing, "?", Gold, 42);
                }
                else if (d < 35f) Mark(bearing, "★", new Color(1f, 0.92f, 0.6f, 0.95f), 32);
            }
            WalkItem f = sim.Friend;
            if (f != null && f.Seen) Mark(Mathf.Atan2(f.X - sim.PetX, f.Y - sim.PetY) * Mathf.Rad2Deg, "♥", Pink, 36);
            for (int i = used; i < _compassMarks.Count; i++) _compassMarks[i].gameObject.SetActive(false);
        }

        // ================================================================== bản đồ

        /// <summary>Dựng ảnh nền bản đồ (đất, nước, cầu, đường mòn, cây đá) + lớp sương mù 1 lần lúc vào màn.</summary>
        public void InitMap(WalkMap map, WalkLook look)
        {
            _map = map;
            _baseTex = new Texture2D(BaseRes, BaseRes, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[BaseRes * BaseRes];
            float cell = 2f * map.Half / BaseRes;
            Color land = look.Cave ? look.Ground3 * 1.4f : look.Ground2, water = look.Water, wood = new Color(0.62f, 0.45f, 0.3f);
            for (int y = 0; y < BaseRes; y++)
                for (int x = 0; x < BaseRes; x++)
                {
                    float mx = -map.Half + (x + 0.5f) * cell, my = -map.Half + (y + 0.5f) * cell;
                    Color c = land;
                    if (map.BridgeAt(mx, my) >= 0) c = wood;
                    else if (map.InWater(mx, my)) c = water;
                    px[y * BaseRes + x] = c;
                }
            Color trail = look.Trail;
            foreach (float[] t in map.Trails)
                for (int i = 0; i + 3 < t.Length; i += 2)
                {
                    float len = WalkMap.Dist(t[i], t[i + 1], t[i + 2], t[i + 3]);
                    for (float s = 0f; s <= len; s += cell * 0.5f)
                    {
                        float k = len > 0f ? s / len : 0f;
                        Splat(px, t[i] + (t[i + 2] - t[i]) * k, t[i + 1] + (t[i + 3] - t[i + 1]) * k, 0.6f, trail, cell);
                    }
                }
            Color tree = Color.Lerp(look.Leaf3, Color.black, 0.25f), rock = Color.Lerp(look.Rock2, Color.black, 0.2f);
            foreach (WalkProp p in map.Props)
            {
                if (!p.Solid || p.Kind == WalkPropKind.Core) continue;
                bool green = p.Kind == WalkPropKind.Tree || p.Kind == WalkPropKind.Pine || p.Kind == WalkPropKind.Bush || p.Kind == WalkPropKind.Bamboo;
                Splat(px, p.X, p.Y, Mathf.Max(p.R, cell * 0.8f), green ? tree : rock, cell);
            }
            _baseTex.SetPixels32(px);
            _baseTex.Apply();

            int n = map.FogN;
            _fogTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            _fogPx = new Color32[n * n];
            _fogColor = look.Cave ? new Color32(6, 6, 12, 240) : new Color32(30, 34, 44, 225);
            _mini = MakeMap(_mapBtn, MapSize, false, 32f);
        }

        private void Splat(Color32[] px, float mx, float my, float r, Color c, float cell)
        {
            int cx = Mathf.FloorToInt((mx + _map.Half) / cell), cy = Mathf.FloorToInt((my + _map.Half) / cell), k = Mathf.CeilToInt(r / cell);
            Color32 c32 = c;
            for (int dy = -k; dy <= k; dy++)
                for (int dx = -k; dx <= k; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (x < 0 || y < 0 || x >= BaseRes || y >= BaseRes || (dx * dx + dy * dy) * cell * cell > r * r + cell * cell * 0.25f) continue;
                    px[y * BaseRes + x] = c32;
                }
        }

        /// <summary>Bản đồ bo góc (khung cắt tròn góc bằng Mask): nền, sương, điểm mốc, bạn nhỏ, mũi tên của bé.</summary>
        private MapView MakeMap(RectTransform parent, float size, bool labels, float radius)
        {
            var v = new MapView { Size = size };
            Image clip = Ui.Rounded(parent, Color.white, radius, "Clip");
            Ui.Place(clip.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            v.Root = clip.rectTransform;
            var bg = new GameObject("Map", typeof(RectTransform));
            bg.transform.SetParent(v.Root, false);
            Ui.Stretch((RectTransform)bg.transform);
            RawImage baseImg = bg.AddComponent<RawImage>();
            baseImg.texture = _baseTex;
            baseImg.raycastTarget = false;
            var fog = new GameObject("Fog", typeof(RectTransform));
            fog.transform.SetParent(v.Root, false);
            Ui.Stretch((RectTransform)fog.transform);
            RawImage fogImg = fog.AddComponent<RawImage>();
            fogImg.texture = _fogTex;
            fogImg.raycastTarget = false;
            foreach (WalkLandmark lm in _map.Landmarks)
            {
                Text m = BattleUi.Outlined(v.Root, "", labels ? 30 : 32, Gold, TextAnchor.MiddleCenter, 2f);
                Ui.Place(m.rectTransform, new Vector2(0.5f, 0.5f), MapPos(lm.X, lm.Y, size), new Vector2(labels ? 260f : 60f, labels ? 84f : 48f));
                v.Marks.Add(m);
            }
            v.Friend = BattleUi.Outlined(v.Root, "♥", 32, Pink, TextAnchor.MiddleCenter, 2f);
            Ui.Place(v.Friend.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50f, 46f));
            Text pet = Ui.Outlined(Ui.Label(v.Root, "▲", labels ? 50 : 38, Prim.Hex("#FF5A4E"), TextAnchor.MiddleCenter, true), Color.white, 2.5f);
            Ui.Place(pet.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
            v.Pet = pet.rectTransform;
            return v;
        }

        private Vector2 MapPos(float x, float y, float size) => new Vector2(x / (2f * _map.Half) * size, y / (2f * _map.Half) * size);

        /// <summary>Cập nhật bản đồ: sương mù (khi có ô mới tan), mũi tên của bé, điểm mốc (đã biết = ★, gần mà chưa biết = ?), bạn nhỏ.</summary>
        public void UpdateMap(WalkSimulation sim, float yawDeg)
        {
            if (_map == null) return;
            if (sim.Fog.Version != _fogVer)
            {
                _fogVer = sim.Fog.Version;
                for (int i = 0; i < _fogPx.Length; i++) _fogPx[i] = sim.Fog.Has(i) ? new Color32(0, 0, 0, 0) : _fogColor;
                _fogTex.SetPixels32(_fogPx);
                _fogTex.Apply();
            }
            Sync(_mini, sim, yawDeg, false);
            if (_large != null) Sync(_large, sim, yawDeg, true);
        }

        private void Sync(MapView v, WalkSimulation sim, float yawDeg, bool labels)
        {
            v.Pet.anchoredPosition = MapPos(sim.PetX, sim.PetY, v.Size);
            v.Pet.localRotation = Quaternion.Euler(0f, 0f, -yawDeg);
            List<WalkLandmark> lms = sim.Map.Landmarks;
            for (int i = 0; i < lms.Count && i < v.Marks.Count; i++)
            {
                Text m = v.Marks[i];
                bool found = sim.LandmarkFound(i);
                bool near = !found && (WalkMap.Dist(lms[i].X, lms[i].Y, sim.PetX, sim.PetY) <= sim.Config.HintRange || sim.Fog.Has(sim.Map.FogIndex(lms[i].X, lms[i].Y)));
                m.text = found ? (labels ? "★\n" + lms[i].Name : "★") : near ? "?" : "";
                m.color = found ? Gold : new Color(1f, 1f, 1f, 0.95f);
            }
            WalkItem f = sim.Friend;
            v.Friend.gameObject.SetActive(f != null && f.Seen);
            if (f != null) v.Friend.rectTransform.anchoredPosition = MapPos(f.X, f.Y, v.Size);
        }

        /// <summary>Bản đồ to giữa màn: đã khám phá bao nhiêu, điểm mốc đã biết (bấm để bé tự đi tới), nút đóng.</summary>
        public void ShowBigMap(WalkSimulation sim, string summary, Action<int> goTo, Action close)
        {
            if (_bigMap != null || _map == null) return;
            Sfx.Play(SoundId.UiOpen, 0.3f);
            RectTransform layer = Ui.Node(_canvas.transform, "BigMap");
            Ui.Stretch(layer);
            Ui.Dim(layer, new Color(0.04f, 0.04f, 0.08f, 0.9f));
            _bigMap = layer.gameObject;
            RectTransform safe = Ui.Node(layer, "Safe");
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<UiSafeArea>();
            var pop = safe.gameObject.AddComponent<UiPop>();
            pop.From = 0.94f;

            RectTransform head = Ui.Node(safe, "Head");
            Ui.Place(head, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(1000f, 120f));
            BattleUi.Badge(head, out _, new Vector2(0f, 0.5f), new Vector2(60f, 0f), 110f, UiIcon.Map, UiStyle.Teal);
            Text title = BattleUi.Outlined(head, "Bản đồ " + sim.Def.Name, 54, Color.white, TextAnchor.MiddleLeft, 2.5f);
            Ui.Fit(title, 30);
            Ui.Stretch(title.rectTransform, 140f, 40f, 0f, 0f);
            Text sub = Ui.Fit(Ui.Label(head, summary, 30, new Color(0.85f, 0.92f, 1f), TextAnchor.MiddleLeft), 18);
            Ui.Stretch(sub.rectTransform, 140f, 0f, 0f, 76f);

            RectTransform frame = Ui.Node(safe, "Frame");
            Ui.Place(frame, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(948f, 948f));
            Ui.ShadowFor(frame, 50f, 0.4f, 10f);
            Image border = Ui.Rounded(frame, Color.white, 50f, "Border");
            Ui.Stretch(border.rectTransform);
            _large = MakeMap(frame, 920f, true, 40f);
            UpdateMap(sim, sim.Yaw * Mathf.Rad2Deg);

            // điểm mốc đã biết: bấm để bé tự đi tới
            var known = new List<int>();
            for (int i = 0; i < sim.Map.Landmarks.Count; i++)
                if (sim.LandmarkFound(i)) known.Add(i);
            Text ask = Ui.Fit(Ui.Label(safe, known.Count > 0 ? "Chạm 1 điểm mốc để bé tự đi tới:" : "Chưa tìm thấy điểm mốc nào — đi theo dấu \"?\" trên la bàn nhé",
                                       30, new Color(0.88f, 0.88f, 0.95f)), 18);
            Ui.Place(ask.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 476f), new Vector2(1000f, 50f));
            for (int k = 0; k < known.Count; k++)
            {
                int index = known[k];
                float x = (k % 3 - 1) * 330f, y = 386f - (k / 3) * 104f;
                Button b = Ui.Button(safe, sim.Map.Landmarks[index].Name, UiTheme.Cycle[k % UiTheme.Cycle.Length], new Vector2(316f, 88f), UiIcon.Pin, 28);
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(x, y), new Vector2(316f, 88f));
                b.onClick.AddListener(() => goTo?.Invoke(index));
            }
            Button c = Ui.Button(safe, "Đóng", UiStyle.Light, new Vector2(420f, 100f), UiIcon.Close, 36);
            Ui.Place((RectTransform)c.transform, new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(420f, 100f));
            c.onClick.AddListener(() => close?.Invoke());
        }

        public void CloseBigMap()
        {
            if (_bigMap == null) return;
            Destroy(_bigMap);
            _bigMap = null;
            _large = null;
        }

        // ================================================================== thẻ kết quả

        public void ShowResult(string title, string body, IList<KeyValuePair<string, Action>> buttons)
        {
            if (_result != null) return;
            CloseBigMap();
            _stick.Set(false, Vector2.zero, Vector2.zero);
            _result = BattleUi.ResultCard(_canvas.transform, title, body, buttons);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_hintT > 0f && (_hintT -= dt) <= 0f) _hintBox.gameObject.SetActive(false);
            if (_bigT > 0f && (_bigT -= dt) <= 0f) _big.text = "";
            _big.transform.localScale = Vector3.MoveTowards(_big.transform.localScale, Vector3.one, dt * 2f);
        }

        private void OnDestroy()
        {
            if (_baseTex != null) Destroy(_baseTex);
            if (_fogTex != null) Destroy(_fogTex);
        }
    }
}
