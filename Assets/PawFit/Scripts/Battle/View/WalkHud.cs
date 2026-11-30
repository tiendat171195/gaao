using System;
using System.Collections.Generic;
using PawFit.Core.Audio;
using PawFit.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawFit.Battle.View
{
    /// <summary>
    /// Giao diện màn Đi dạo (màn DỌC; Phase 17: nhìn bằng mắt bé, bản đồ khám phá):
    /// trên cùng là tên nơi + thanh sức bé, la bàn (B / Đ / N / T, "?" = điểm mốc lạ gần đây, ★ = điểm mốc đã biết, ♥ = bạn nhỏ),
    /// góc phải: nút Về nhà, bản đồ nhỏ phủ sương mù (chạm = mở bản đồ to, chọn điểm mốc đã biết để bé tự đi tới), nút đổi góc nhìn.
    /// Cần điều khiển hiện ở chỗ ngón tay chạm, chữ lớn / gợi ý giữa màn, thẻ kết quả khi về nhà. Chỉ hiển thị, luật ở WalkSimulation.
    /// </summary>
    public sealed class WalkHud : MonoBehaviour
    {
        private const float MapSize = 300f;
        private const int BaseRes = 128;
        private static readonly Color Back = new Color(0f, 0f, 0f, 0.28f);
        private static readonly Color Gold = new Color(1f, 0.85f, 0.35f);

        private Canvas _canvas;
        private Font _font;
        private RectTransform _timeFill, _home, _viewBtn, _mapBtn, _stickBase, _stickKnob, _compass;
        private Text _loot, _explore, _hint, _big, _viewLabel;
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
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 40;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            Transform root = transform;

            _stickBase = (RectTransform)Label(root, "◯", 260, Vector2.zero, Vector2.zero, new Vector2(300f, 300f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.35f)).transform;
            _stickKnob = (RectTransform)Label(root, "●", 130, Vector2.zero, Vector2.zero, new Vector2(160f, 160f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.6f)).transform;
            _stickBase.gameObject.SetActive(false);
            _stickKnob.gameObject.SetActive(false);

            Text t = Label(root, title, 36, new Vector2(0f, 1f), new Vector2(40f, -46f), new Vector2(640f, 50f), TextAnchor.UpperLeft, Color.white);
            t.fontStyle = FontStyle.Bold;
            _timeFill = Bar(root, new Vector2(0f, 1f), new Vector2(40f, -82f), new Vector2(560f, 20f), new Color(1f, 0.85f, 0.45f, 0.9f));
            _loot = Label(root, "", 30, new Vector2(0f, 1f), new Vector2(40f, -205f), new Vector2(660f, 44f), TextAnchor.UpperLeft, Color.white);
            _explore = Label(root, "", 30, new Vector2(0f, 1f), new Vector2(40f, -248f), new Vector2(660f, 44f), TextAnchor.UpperLeft, new Color(0.85f, 0.95f, 1f));
            _home = Button(root, "Về nhà", new Vector2(1f, 1f), new Vector2(-130f, -64f), new Vector2(210f, 80f), onHome);

            // la bàn: dải ngang trên cùng, chữ trượt theo hướng bé nhìn
            _compass = Panel(root, "Compass", Back);
            Place(_compass, new Vector2(0f, 1f), new Vector2(380f, -142f), new Vector2(680f, 52f));
            _compass.pivot = new Vector2(0.5f, 0.5f);
            _compass.anchoredPosition = new Vector2(380f, -142f);
            Label(_compass, "|", 34, new Vector2(0.5f, 0.5f), new Vector2(0f, -2f), new Vector2(20f, 50f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.6f));

            // bản đồ nhỏ (chạm = mở bản đồ to) + nút đổi góc nhìn
            _mapBtn = Button(root, null, new Vector2(1f, 1f), new Vector2(-180f, -290f), new Vector2(MapSize + 16f, MapSize + 16f), onMap);
            _mapBtn.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
            _viewBtn = Button(root, "Nhìn bé", new Vector2(1f, 1f), new Vector2(-180f, -500f), new Vector2(MapSize + 16f, 76f), onView);
            _viewLabel = _viewBtn.GetComponentInChildren<Text>();

            _hint = Label(root, "", 34, new Vector2(0.5f, 0f), new Vector2(0f, 320f), new Vector2(1000f, 120f), TextAnchor.MiddleCenter, Color.white);
            _big = Label(root, "", 60, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1040f, 140f), TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.6f));
            _big.fontStyle = FontStyle.Bold;
        }

        /// <summary>Chạm này rơi vào nút / bản đồ (để không tính là kéo cần điều khiển hay chạm đất).</summary>
        public bool IsOverButton(Vector2 screen) =>
            _result != null || _bigMap != null || Over(_home, screen) || Over(_viewBtn, screen) || Over(_mapBtn, screen);

        private static bool Over(RectTransform rt, Vector2 screen) => rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, screen, null);

        /// <summary>Phần sức bé còn lại (0..1).</summary>
        public void SetTime(float left01) => SetFill(_timeFill, left01);

        public void SetLoot(string text) => _loot.text = text;

        public void SetExplore(string text) => _explore.text = text;

        /// <summary>Đang nhìn bằng mắt bé thì nút ghi "Nhìn bé" (bấm để lùi camera ra sau lưng), và ngược lại.</summary>
        public void SetView(bool eyes) => _viewLabel.text = eyes ? "Nhìn bé" : "Mắt bé";

        public void SetStick(bool active, Vector2 basePos, Vector2 knobPos)
        {
            _stickBase.gameObject.SetActive(active);
            _stickKnob.gameObject.SetActive(active);
            if (!active) return;
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            _stickBase.anchoredPosition = basePos * k;
            _stickKnob.anchoredPosition = knobPos * k;
        }

        public void Hint(string text, float seconds = 2f)
        {
            _hint.text = text;
            _hintT = seconds;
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
                    _compassMarks.Add(Label(_compass, "", 34, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80f, 50f), TextAnchor.MiddleCenter, Color.white));
                Text m = _compassMarks[used++];
                m.gameObject.SetActive(true);
                m.text = text;
                m.color = c;
                m.fontSize = size;
                m.rectTransform.anchoredPosition = new Vector2(rel / 70f * 320f, 0f);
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
                    if (d <= sim.Config.HintRange) Mark(bearing, "?", Gold, 40);
                }
                else if (d < 35f) Mark(bearing, "★", new Color(1f, 0.92f, 0.6f, 0.9f), 30);
            }
            WalkItem f = sim.Friend;
            if (f != null && f.Seen) Mark(Mathf.Atan2(f.X - sim.PetX, f.Y - sim.PetY) * Mathf.Rad2Deg, "♥", new Color(1f, 0.6f, 0.72f), 36);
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
            _mini = MakeMap(_mapBtn, MapSize, false);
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

        private MapView MakeMap(RectTransform parent, float size, bool labels)
        {
            var v = new MapView { Size = size };
            var bg = new GameObject("Map", typeof(RectTransform));
            bg.transform.SetParent(parent, false);
            v.Root = (RectTransform)bg.transform;
            Place(v.Root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            RawImage baseImg = bg.AddComponent<RawImage>();
            baseImg.texture = _baseTex;
            baseImg.raycastTarget = false;
            var fog = new GameObject("Fog", typeof(RectTransform));
            fog.transform.SetParent(v.Root, false);
            var fr = (RectTransform)fog.transform;
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = Vector2.one;
            fr.offsetMin = fr.offsetMax = Vector2.zero;
            RawImage fogImg = fog.AddComponent<RawImage>();
            fogImg.texture = _fogTex;
            fogImg.raycastTarget = false;
            foreach (WalkLandmark lm in _map.Landmarks)
            {
                Text m = Label(v.Root, "", labels ? 30 : 30, new Vector2(0.5f, 0.5f), MapPos(lm.X, lm.Y, size), new Vector2(labels ? 260f : 60f, labels ? 80f : 44f),
                               TextAnchor.MiddleCenter, Gold);
                m.fontStyle = FontStyle.Bold;
                v.Marks.Add(m);
            }
            v.Friend = Label(v.Root, "♥", 30, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50f, 44f), TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.72f));
            v.Pet = (RectTransform)Label(v.Root, "▲", labels ? 48 : 36, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f), TextAnchor.MiddleCenter,
                                         new Color(1f, 0.35f, 0.3f)).transform;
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
                m.color = found ? Gold : new Color(1f, 1f, 1f, 0.9f);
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
            RectTransform dim = Panel(transform, "BigMap", new Color(0.03f, 0.04f, 0.07f, 0.92f));
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.offsetMin = dim.offsetMax = Vector2.zero;
            _bigMap = dim.gameObject;
            Text title = Label(dim, "Bản đồ " + sim.Def.Name, 56, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(1000f, 80f), TextAnchor.MiddleCenter, Color.white);
            title.fontStyle = FontStyle.Bold;
            Label(dim, summary, 32, new Vector2(0.5f, 1f), new Vector2(0f, -185f), new Vector2(1000f, 60f), TextAnchor.MiddleCenter, new Color(0.85f, 0.9f, 1f));
            RectTransform frame = Panel(dim, "Frame", new Color(0f, 0f, 0f, 0.5f));
            Place(frame, new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(940f, 940f));
            _large = MakeMap(frame, 920f, true);
            UpdateMap(sim, sim.Yaw * Mathf.Rad2Deg);

            // điểm mốc đã biết: bấm để bé tự đi tới
            var known = new List<int>();
            for (int i = 0; i < sim.Map.Landmarks.Count; i++)
                if (sim.LandmarkFound(i)) known.Add(i);
            Label(dim, known.Count > 0 ? "Chạm 1 điểm mốc để bé tự đi tới:" : "Chưa tìm thấy điểm mốc nào — đi theo dấu \"?\" trên la bàn nhé",
                  30, new Vector2(0.5f, 0f), new Vector2(0f, 470f), new Vector2(1000f, 50f), TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.9f));
            for (int k = 0; k < known.Count; k++)
            {
                int index = known[k];
                float x = (k % 3 - 1) * 330f, y = 380f - (k / 3) * 100f;
                RectTransform b = Button(dim, sim.Map.Landmarks[index].Name, new Vector2(0.5f, 0f), new Vector2(x, y), new Vector2(310f, 84f), () => goTo?.Invoke(index));
                b.GetComponentInChildren<Text>().fontSize = 28;
            }
            Button(dim, "Đóng", new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(420f, 96f), close);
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
            RectTransform dim = Panel(transform, "Result", new Color(0f, 0f, 0f, 0.45f));
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.offsetMin = dim.offsetMax = Vector2.zero;
            RectTransform card = Panel(dim, "Card", new Color(0.99f, 0.97f, 0.92f, 1f));
            Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 1200f));
            Text t = Label(card, title, 66, new Vector2(0.5f, 0.5f), new Vector2(0f, 500f), new Vector2(900f, 110f), TextAnchor.MiddleCenter, new Color(0.25f, 0.2f, 0.2f));
            t.fontStyle = FontStyle.Bold;
            Label(card, body, 31, new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(880f, 640f), TextAnchor.MiddleCenter, new Color(0.3f, 0.28f, 0.3f));
            int n = Mathf.Clamp(buttons.Count, 1, 3);
            for (int i = 0; i < n; i++)
            {
                Action act = buttons[i].Value;
                Button(card, buttons[i].Key, new Vector2(0.5f, 0.5f), new Vector2(0f, -320f - i * 120f), new Vector2(560f, 100f), act);
            }
            _result = dim.gameObject;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_hintT > 0f && (_hintT -= dt) <= 0f) _hint.text = "";
            if (_bigT > 0f && (_bigT -= dt) <= 0f) _big.text = "";
            _big.transform.localScale = Vector3.MoveTowards(_big.transform.localScale, Vector3.one, dt * 2f);
        }

        private void OnDestroy()
        {
            if (_baseTex != null) Destroy(_baseTex);
            if (_fogTex != null) Destroy(_fogTex);
        }

        // ================================================================== dựng UI (giống HuntHud)

        private static void SetFill(RectTransform fill, float v)
        {
            if (fill == null) return;
            Vector3 s = fill.localScale;
            s.x = Mathf.Clamp01(v);
            fill.localScale = s;
        }

        private RectTransform Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color fill)
        {
            RectTransform bg = Panel(parent, "Bar", Back);
            Place(bg, anchor, pos, size);
            bg.pivot = new Vector2(anchor.x >= 0.5f && anchor.x < 1f ? 0.5f : anchor.x, 1f);
            bg.anchoredPosition = pos;
            RectTransform f = Panel(bg, "Fill", fill);
            f.anchorMin = Vector2.zero;
            f.anchorMax = Vector2.one;
            f.offsetMin = f.offsetMax = Vector2.zero;
            f.pivot = new Vector2(0f, 0.5f);
            return f;
        }

        private RectTransform Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick)
        {
            RectTransform rt = Panel(parent, "Button", new Color(1f, 1f, 1f, 0.88f));
            Place(rt, anchor, pos, size);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = rt.GetComponent<Image>();
            b.onClick.AddListener(() =>
            {
                Sfx.Play(SoundId.UiTap, 0.3f);
                onClick?.Invoke();
            });
            if (!string.IsNullOrEmpty(label))
                Label(rt, label, 36, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAnchor.MiddleCenter, new Color(0.2f, 0.2f, 0.25f));
            return rt;
        }

        private Text Label(Transform parent, string text, int size, Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Place(rt, anchor, pos, box);
            rt.pivot = new Vector2(align == TextAnchor.UpperLeft ? 0f : align == TextAnchor.UpperRight ? 1f : 0.5f, 0.5f);
            rt.anchoredPosition = pos;
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static RectTransform Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = color;
            return (RectTransform)go.transform;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
