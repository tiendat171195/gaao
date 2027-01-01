using System;
using System.Collections.Generic;
using PawAI.Battle.View;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Walk.View
{
    /// <summary>Thẻ 1 bé khác ở công viên.</summary>
    public sealed class ParkCard
    {
        public string Title, Sub;

        /// <summary>Chữ trên nút kết bạn; null = không có nút (bé hàng xóm, đã là bạn).</summary>
        public string Friend;
    }

    /// <summary>
    /// Giao diện công viên (G105): bảng tên + số người (trên trái), Về nhà (trên phải), 2 nút tròn Nói / Chỗ chơi ở dưới, dòng kể chuyện, lời rủ, thẻ bé khác.
    /// Trên đầu mỗi bé có bảng tên và bong bóng câu nói; mỗi chỗ chơi gần đó có 1 nhãn bấm được. Chỉ hiển thị, không có luật.
    /// </summary>
    public sealed class ParkHud : MonoBehaviour
    {
        private sealed class NameTag
        {
            public RectTransform Root, Say;
            public Text SayText;
            public float Age = -1f, For;
        }

        private static readonly UiIcon[] SpotIcons = { UiIcon.Drop, UiIcon.Bowl, UiIcon.Up, UiIcon.Down, UiIcon.Fish, UiIcon.Paw, UiIcon.Sun, UiIcon.BubbleToy };
        private static readonly Color Rim = Prim.Hex("#B98A54");

        private readonly Dictionary<int, NameTag> _tags = new Dictionary<int, NameTag>();
        private readonly RectTransform[] _spots = new RectTransform[ParkPlan.Spots.Length];
        private readonly Text[] _spotCounts = new Text[ParkPlan.Spots.Length];
        private readonly List<GameObject> _busyOff = new List<GameObject>();
        private RectTransform _world, _phrases, _places, _card, _invite, _line;
        private Canvas _canvas;
        private Text _title, _sub, _lineText, _inviteText, _fadeText;
        private UiBar _inviteLeft;
        private CanvasGroup _lineGroup;
        private Button _stop, _home;
        private Image _fade;
        private string _told, _note;
        private float _noteT, _fadeA = 1f, _fadeTo = 1f, _fadeSpeed = 2f;

        public event Action Home, Stop, Befriend;
        public event Action<int> Said, Place;
        public event Action<MeetAct> Asked;
        public event Action<bool> Answered;

        /// <summary>Màn mờ đang phủ kín.</summary>
        public bool Covered => _fadeA > 0.98f;
        public bool PanelOpen => _phrases.gameObject.activeSelf || _places.gameObject.activeSelf || _card.gameObject.activeSelf;
        public bool CardOpen => _card.gameObject.activeSelf;

        public static ParkHud Create(Transform parent)
        {
            var go = new GameObject("ParkUI");
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<ParkHud>();
            hud.Build();
            return hud;
        }

        private void Build()
        {
            RectTransform safe = Ui.Canvas("PawAI_ParkHud", 40, out _canvas, transform);
            _world = Ui.Node(safe, "World");
            Ui.Stretch(_world);

            RectTransform chip = Ui.Chip(safe, UiIcon.Leaf, "Công viên", new Vector2(620f, 120f), out _title, UiStyle.Glass, "ParkChip");
            Ui.Place(chip, new Vector2(0f, 1f), new Vector2(334f, -100f), new Vector2(620f, 120f));
            Ui.Stretch(_title.rectTransform, 128f, 54f, 26f, 8f);
            _title.fontSize = 36;
            _title.alignment = TextAnchor.LowerLeft;
            _sub = Ui.Fit(Ui.Label(chip, "", 27, UiTheme.OnWoodSoft, TextAnchor.UpperLeft), 18);
            Ui.Shadowed(_sub, new Color(0.22f, 0.12f, 0.05f, 0.7f), -2f);
            Ui.Stretch(_sub.rectTransform, 128f, 14f, 26f, 68f);

            _home = Ui.Button(safe, "Về nhà", UiStyle.Sun, new Vector2(250f, 104f), UiIcon.Back, 38, -1f, "GoHome");
            Ui.Place((RectTransform)_home.transform, new Vector2(1f, 1f), new Vector2(-149f, -100f), new Vector2(250f, 104f));
            _home.onClick.AddListener(() => Home?.Invoke());

            Corner(safe, UiIcon.Chat, "Nói", 0f, TogglePhrases);
            Corner(safe, UiIcon.Compass, "Chỗ chơi", 1f, TogglePlaces);

            _line = Ui.Node(safe, "Line");
            Ui.ShadowFor(_line, 26f, 0.3f, 5f);
            Ui.Board(_line, 24f);
            Ui.Place(_line, new Vector2(0.5f, 0f), new Vector2(0f, 306f), new Vector2(980f, 96f));
            _lineGroup = _line.gameObject.AddComponent<CanvasGroup>();
            _lineGroup.alpha = 0f;
            _lineGroup.blocksRaycasts = false;
            _lineText = Ui.Fit(Ui.Label(_line, "", 34, UiTheme.OnWood, TextAnchor.MiddleCenter, true), 22);
            Ui.Stretch(_lineText.rectTransform, 26f, 4f, 26f, 4f);

            _stop = Ui.Button(safe, "Nghỉ chơi", UiStyle.Light, new Vector2(320f, 104f), UiIcon.Pause, 36, -1f, "StopPlay");
            Ui.Place((RectTransform)_stop.transform, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(320f, 104f));
            _stop.onClick.AddListener(() => Stop?.Invoke());
            _stop.gameObject.SetActive(false);

            BuildPhrases(safe);
            BuildPlaces(safe);
            _card = Ui.Node(safe, "PetCard");
            _card.gameObject.SetActive(false);
            BuildInvite(safe);

            _fade = Ui.Img(_canvas.transform, null, UiTheme.Paper, "Fade");
            Ui.Stretch(_fade.rectTransform);
            _fade.raycastTarget = true;
            _fadeText = Ui.Label(_fade.rectTransform, "", 40, UiTheme.InkSoft, TextAnchor.MiddleCenter, true);
            Ui.Stretch(_fadeText.rectTransform, 60f, 0f, 60f, 0f);
        }

        private void Corner(RectTransform safe, UiIcon icon, string label, float side, Action press)
        {
            Button b = Ui.IconButton(safe, icon, UiStyle.Light, 136f, "Corner" + side);
            Ui.Place((RectTransform)b.transform, new Vector2(side, 0f), new Vector2(side > 0.5f ? -112f : 112f, 166f), new Vector2(136f, 142f));
            b.onClick.AddListener(() => press());
            Image pill = BattleUi.Pill((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(0f, -28f), new Vector2(168f, 44f), "Tag");
            Ui.Stretch(Ui.Fit(Ui.Label(pill.rectTransform, label, 26, UiTheme.OnWood), 16).rectTransform, 8f, 0f, 8f, 0f);
            _busyOff.Add(b.gameObject);
        }

        private static RectTransform Panel(RectTransform p, float height, string title, out RectTransform body)
        {
            Ui.Place(p, new Vector2(0.5f, 0f), new Vector2(0f, 270f + height * 0.5f), new Vector2(1010f, height));
            Image back = Ui.Sheet(p, 40f);
            back.raycastTarget = true;
            Text t = Ui.Fit(Ui.Label(p, title, 36, UiTheme.Ink, TextAnchor.MiddleLeft, true), 22);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(-50f, -56f), new Vector2(820f, 64f));
            Button x = Ui.IconButton(p, UiIcon.Close, UiStyle.Light, 78f, "Close");
            Ui.Place((RectTransform)x.transform, new Vector2(1f, 1f), new Vector2(-64f, -58f), new Vector2(78f, 84f));
            x.onClick.AddListener(() => p.gameObject.SetActive(false));
            body = Ui.Node(p, "Body");
            Ui.Stretch(body);
            p.gameObject.SetActive(false);
            return p;
        }

        private void BuildPhrases(RectTransform safe)
        {
            int rows = (ParkPlan.Phrases.Length + 1) / 2;
            _phrases = Panel(Ui.Node(safe, "Phrases"), 124f + rows * 106f, "Nói với mọi người", out RectTransform body);
            for (int i = 0; i < ParkPlan.Phrases.Length; i++)
            {
                int k = i;
                var size = new Vector2(464f, 92f);
                Button b = Ui.Button(body, ParkPlan.Phrases[i], UiStyle.Light, size, null, 30, -1f, "Say" + i);
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(i % 2 == 0 ? -240f : 240f, -152f - i / 2 * 106f), size);
                b.onClick.AddListener(() =>
                {
                    _phrases.gameObject.SetActive(false);
                    Said?.Invoke(k);
                });
            }
        }

        private void BuildPlaces(RectTransform safe)
        {
            int n = ParkPlan.Spots.Length;
            _places = Panel(Ui.Node(safe, "Places"), 124f + (n + 1) / 2 * 106f, "Dắt bé tới chỗ nào?", out RectTransform body);
            for (int i = 0; i < n; i++)
            {
                int k = i;
                var size = new Vector2(464f, 92f);
                Button b = Ui.Button(body, ParkPlan.SpotNames[i], UiStyle.Light, size, SpotIcons[i], 30, -1f, "Place" + i);
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(i % 2 == 0 ? -240f : 240f, -152f - i / 2 * 106f), size);
                _spotCounts[i] = Ui.Label(b.transform, "", 26, UiTheme.InkSoft, TextAnchor.MiddleRight);
                Ui.Place(_spotCounts[i].rectTransform, new Vector2(1f, 0.5f), new Vector2(-62f, 3f), new Vector2(80f, 50f));
                b.onClick.AddListener(() =>
                {
                    _places.gameObject.SetActive(false);
                    Place?.Invoke(k);
                });

                // nhãn nổi trên chỗ chơi (chỉ hiện khi bé ở gần)
                RectTransform tag = Ui.Node(_world, "Spot" + i);
                float w = 92f + ParkPlan.SpotNames[i].Length * 15.5f;
                Ui.Place(tag, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, 60f));
                Image back = Ui.Rounded(tag, BattleUi.PillColor, 30f, "Back");
                Ui.Stretch(back.rectTransform);
                back.raycastTarget = true;
                Ui.Edge(back.rectTransform, 30f);
                Image icon = Ui.Art(tag, SpotIcons[i], UiTheme.OnWood, 40f);
                Ui.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(40f, 40f));
                Text t = Ui.Fit(Ui.Label(tag, ParkPlan.SpotNames[i], 27, UiTheme.OnWood, TextAnchor.MiddleLeft, true), 16);
                Ui.Stretch(t.rectTransform, 64f, 0f, 16f, 0f);
                var press = tag.gameObject.AddComponent<Button>();
                press.targetGraphic = back;
                press.onClick.AddListener(() => Place?.Invoke(k));
                tag.gameObject.SetActive(false);
                _spots[i] = tag;
            }
        }

        private void BuildInvite(RectTransform safe)
        {
            _invite = Ui.Node(safe, "Invite");
            Ui.Place(_invite, new Vector2(0.5f, 0f), new Vector2(0f, 500f), new Vector2(900f, 262f));
            Image back = Ui.Sheet(_invite, 40f);
            back.raycastTarget = true;
            _inviteText = Ui.Fit(Ui.Label(_invite, "", 36, UiTheme.Ink, TextAnchor.MiddleCenter, true), 22);
            Ui.Place(_inviteText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(820f, 70f));
            _inviteLeft = Ui.Bar(_invite, new Vector2(780f, 16f), UiTheme.Accent, null, false, "Left");
            Ui.Place((RectTransform)_inviteLeft.transform, new Vector2(0.5f, 1f), new Vector2(0f, -114f), new Vector2(780f, 16f));
            for (int i = 0; i < 2; i++)
            {
                bool yes = i == 1;
                var size = new Vector2(380f, 100f);
                Button b = Ui.Button(_invite, yes ? "Chơi luôn" : "Để sau", UiStyle.Light, size, yes ? UiIcon.Check : UiIcon.Close, 36, -1f, yes ? "Yes" : "No");
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(yes ? 204f : -204f, 80f), size);
                b.onClick.AddListener(() => Answered?.Invoke(yes));
            }
            _invite.gameObject.SetActive(false);
        }

        public void TogglePhrases() => Toggle(_phrases);
        public void TogglePlaces() => Toggle(_places);

        private void Toggle(RectTransform panel)
        {
            bool open = !panel.gameObject.activeSelf;
            ClosePanels();
            panel.gameObject.SetActive(open);
        }

        public void ClosePanels()
        {
            _phrases.gameObject.SetActive(false);
            _places.gameObject.SetActive(false);
            _card.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ trạng thái

        public void Status(string text)
        {
            if (_sub.text != text) _sub.text = text;
        }

        /// <summary>1 chỗ chơi đang có mấy bé.</summary>
        public void SpotCount(int spot, int count)
        {
            string t = count + "/" + ParkPlan.SpotSeats[spot];
            if (_spotCounts[spot].text != t) _spotCounts[spot].text = t;
        }

        /// <summary>Dòng kể bé mình đang chơi gì (null = ẩn); `playing` = đang chơi với bé khác: có nút Nghỉ chơi.</summary>
        public void Tell(string text, bool playing)
        {
            _told = text;
            if (_stop.gameObject.activeSelf == playing) return;
            _stop.gameObject.SetActive(playing);
            foreach (GameObject g in _busyOff) g.SetActive(!playing);
            if (playing) ClosePanels();
        }

        /// <summary>Báo 1 câu vài giây (đè lên dòng kể).</summary>
        public void Note(string text)
        {
            _note = text;
            _noteT = string.IsNullOrEmpty(text) ? 0f : 2.4f + 0.045f * text.Length;
        }

        public void Invite(string text, float left)
        {
            bool on = text != null;
            if (on && !_invite.gameObject.activeSelf) ClosePanels();
            if (_invite.gameObject.activeSelf != on) _invite.gameObject.SetActive(on);
            if (!on) return;
            if (_inviteText.text != text) _inviteText.text = text;
            _inviteLeft.Set(left, true);
        }

        /// <summary>Thẻ bé vừa chạm vào: 6 trò ngang hàng + kết bạn.</summary>
        public void ShowCard(ParkCard card)
        {
            ClosePanels();
            for (int i = _card.childCount - 1; i >= 0; i--)
            {
                GameObject old = _card.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }
            bool friend = card.Friend != null;
            Panel(_card, friend ? 536f : 424f, card.Title, out RectTransform body);
            Text sub = Ui.Fit(Ui.Label(body, card.Sub, 28, UiTheme.InkSoft, TextAnchor.MiddleLeft), 18);
            Ui.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(-50f, -108f), new Vector2(820f, 44f));
            for (int i = 0; i < VisitHud.Acts.Length; i++)
            {
                MeetAct act = VisitHud.Acts[i];
                var size = new Vector2(306f, 104f);
                Button b = Ui.Button(body, VisitHud.NameOf(act), UiStyle.Light, size, VisitHud.IconOf(act), 32, -1f, "Ask" + act);
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2((i % 3 - 1) * 320f, -194f - i / 3 * 118f), size);
                b.onClick.AddListener(() =>
                {
                    _card.gameObject.SetActive(false);
                    Asked?.Invoke(act);
                });
            }
            if (friend)
            {
                Button f = Ui.Button(body, card.Friend, UiStyle.Light, new Vector2(520f, 96f), UiIcon.Heart, 34, -1f, "Befriend");
                Ui.Place((RectTransform)f.transform, new Vector2(0.5f, 1f), new Vector2(0f, -434f), new Vector2(520f, 96f));
                f.onClick.AddListener(() =>
                {
                    _card.gameObject.SetActive(false);
                    Befriend?.Invoke();
                });
            }
            _card.gameObject.SetActive(true);
        }

        // ------------------------------------------------------------------ bảng tên, câu nói trên đầu

        public void AddPet(int n, string text, bool friend)
        {
            RemovePet(n);
            var t = new NameTag { Root = Ui.Node(_world, "Pet" + n) };
            t.Root.SetAsLastSibling();
            Ui.Place(t.Root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 46f));
            if (!string.IsNullOrEmpty(text))
            {
                Image back = Ui.Rounded(t.Root, BattleUi.PillColor, 23f, "Back");
                Ui.Stretch(back.rectTransform);
                Text label = Ui.Label(t.Root, text, 26, friend ? UiTheme.Gold : UiTheme.OnWood, TextAnchor.MiddleCenter, true);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.Root.sizeDelta = new Vector2(Mathf.Max(70f, label.preferredWidth + 36f), 46f);
                Ui.Stretch(label.rectTransform, friend ? 30f : 8f, 0f, 8f, 0f);
                if (friend)
                {
                    t.Root.sizeDelta += new Vector2(30f, 0f);
                    Image heart = Ui.Icon(t.Root, UiIcon.Heart, UiTheme.HeartPink, 26f);
                    Ui.Place(heart.rectTransform, new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(26f, 26f));
                }
            }
            t.Say = Ui.Node(t.Root, "Say");
            Ui.Place(t.Say, new Vector2(0.5f, 1f), new Vector2(0f, 62f), new Vector2(200f, 78f));
            Ui.Stretch(Ui.Rounded(t.Say, Rim, 30f, "Rim").rectTransform, -4f, -4f, -4f, -4f);
            Tail(t.Say, Rim, 28f, -2f);
            Ui.Stretch(Ui.Rounded(t.Say, UiTheme.Card, 27f, "Paper").rectTransform);
            Tail(t.Say, UiTheme.Card, 20f, 2f);
            t.SayText = Ui.Label(t.Say, "", 32, UiTheme.Ink, TextAnchor.MiddleCenter, true);
            t.SayText.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Stretch(t.SayText.rectTransform, 10f, 4f, 10f, 4f);
            t.Say.gameObject.SetActive(false);
            _tags[n] = t;
        }

        private static void Tail(RectTransform parent, Color color, float size, float y)
        {
            Image t = Ui.Img(parent, null, color, "Tail");
            Ui.Place(t.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, y), new Vector2(size, size));
            t.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        public void RemovePet(int n)
        {
            if (!_tags.TryGetValue(n, out NameTag t)) return;
            _tags.Remove(n);
            Destroy(t.Root.gameObject);
        }

        public void ClearPets()
        {
            foreach (NameTag t in _tags.Values) Destroy(t.Root.gameObject);
            _tags.Clear();
        }

        public void Bubble(int n, string text)
        {
            if (!_tags.TryGetValue(n, out NameTag t)) return;
            t.SayText.text = text;
            t.Say.sizeDelta = new Vector2(Mathf.Max(90f, t.SayText.preferredWidth + 56f), 78f);
            t.Age = 0f;
            t.For = 3f + 0.05f * text.Length;
            t.Say.gameObject.SetActive(true);
            t.Root.SetAsLastSibling();
        }

        /// <summary>Đặt bảng tên trên đầu bé; khuất / xa quá thì ẩn.</summary>
        public void PlacePet(int n, Camera cam, Vector3 head, float far)
        {
            if (!_tags.TryGetValue(n, out NameTag t)) return;
            bool on = OnScreen(cam, head, out Vector2 at, out float depth) && depth < far;
            if (t.Root.gameObject.activeSelf != on) t.Root.gameObject.SetActive(on);
            if (!on) return;
            float zoom = Mathf.Clamp(7f / depth, 0.62f, 1f);
            t.Root.localScale = Vector3.one * zoom;
            t.Root.anchoredPosition = at + new Vector2(0f, 40f * zoom);
        }

        public void PlaceSpot(int spot, Camera cam, Vector3 at, bool show)
        {
            RectTransform t = _spots[spot];
            Vector2 p = Vector2.zero;
            float depth = 0f;
            bool on = show && !PanelOpen && OnScreen(cam, at, out p, out depth);
            if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            if (!on) return;
            t.localScale = Vector3.one * Mathf.Clamp(8f / depth, 0.7f, 1f);
            t.anchoredPosition = p;
        }

        private bool OnScreen(Camera cam, Vector3 world, out Vector2 at, out float depth)
        {
            at = Vector2.zero;
            depth = 0f;
            if (cam == null) return false;
            Vector3 p = cam.WorldToScreenPoint(world);
            depth = p.z;
            if (p.z <= 0.3f) return false;
            Vector3 l = _world.InverseTransformPoint(new Vector3(p.x, p.y, 0f));
            at = new Vector2(l.x, l.y);
            return true;
        }

        // ------------------------------------------------------------------ màn mờ

        public void SetFade(float alpha, float seconds, string text)
        {
            _fadeTo = Mathf.Clamp01(alpha);
            _fadeSpeed = seconds > 0f ? 1f / seconds : 1000f;
            if (seconds <= 0f) _fadeA = _fadeTo;
            if (text != null) _fadeText.text = text;
            ApplyFade();
        }

        public void FadeText(string text) => _fadeText.text = text ?? "";

        private void ApplyFade()
        {
            float a = Mathf.SmoothStep(0f, 1f, _fadeA);
            Color c = UiTheme.Paper;
            c.a = a;
            _fade.color = c;
            c = UiTheme.InkSoft;
            c.a = a;
            _fadeText.color = c;
            bool on = _fadeA > 0.001f;
            if (_fade.gameObject.activeSelf != on) _fade.gameObject.SetActive(on);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _fadeA = Mathf.MoveTowards(_fadeA, _fadeTo, dt * _fadeSpeed);
            ApplyFade();

            _noteT = Mathf.Max(0f, _noteT - dt);
            string now = _noteT > 0f ? _note : _told;
            bool show = !string.IsNullOrEmpty(now) && !PanelOpen;
            if (show && _lineText.text != now)
            {
                _lineText.text = now;
                _lineGroup.alpha = Mathf.Min(_lineGroup.alpha, 0.35f);
            }
            _lineGroup.alpha = Mathf.MoveTowards(_lineGroup.alpha, show ? 1f : 0f, dt * 4f);

            foreach (NameTag t in _tags.Values)
            {
                if (t.Age < 0f) continue;
                t.Age += dt;
                float s = t.Age < 0.18f ? UiPop.EaseOutBack(t.Age / 0.18f) : 1f - Mathf.Clamp01((t.Age - t.For) / 0.2f);
                t.Say.localScale = Vector3.one * s;
                if (t.Age < t.For + 0.2f) continue;
                t.Age = -1f;
                t.Say.gameObject.SetActive(false);
            }
        }
    }
}
