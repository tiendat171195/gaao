using System;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>Dữ liệu sảnh đấu trường (App điền từ RankService / thú mình). Chỉ chữ + số: View không đọc Online.</summary>
    public sealed class ArenaLobbyInfo
    {
        /// <summary>Tên bậc (tiếng Việt) + số bậc 0 Đồng .. 4 Cao Thủ (chọn màu huy hiệu).</summary>
        public string Tier;
        public int TierIndex;

        public int Elo;

        /// <summary>Elo đầu bậc này và đầu bậc kế (TierTo &lt;= TierFrom = bậc cao nhất), tên bậc kế.</summary>
        public int TierFrom, TierTo;
        public string NextTier;

        public int Wins, Losses;

        /// <summary>"Mùa 3 · còn 12 ngày".</summary>
        public string Season;

        /// <summary>Dòng máy chủ ("Máy chủ: đã nối · Na99") hoặc null.</summary>
        public string Server;

        public int WinCoins;

        public string PetName;
        public BattleElement Element;

        /// <summary>"Mèo · Lửa · Teen".</summary>
        public string PetLine;
        public int Power;

        /// <summary>Đấu được không (thú khỏe, thức, đủ sức) + lý do nếu không.</summary>
        public bool CanFight;
        public string Cant;

        /// <summary>Leo tháp bật: dòng trên nút "Leo tháp" (vd "Tầng 12 · ★ 30"); null = không có nút.</summary>
        public string TowerLine;

        /// <summary>Sân tập (16/12, gộp với đấu trường): có trang Tập luyện không, dòng mỗi hình nộm (vd "Thắng +10 Coin"),
        /// dòng sổ chiêu (vd "Thuộc 2/4 chiêu"). Pvp = có trang 1vs1 không.</summary>
        public bool Training = true;
        public bool Pvp = true;
        public string[] DummyLines;
        public string SkillLine;

        /// <summary>Vào sân tập được không (thú khỏe, thức) + lý do. Khác CanFight (1vs1 còn đòi bé đủ lớn).</summary>
        public bool CanTrain = true;
        public string CantTrain;
    }

    /// <summary>Trang mở đầu của sảnh sân tập &amp; đấu trường.</summary>
    public enum LobbyPage { Hub = 0, Training = 1, Duel = 2 }

    /// <summary>Trạng thái lúc tìm trận (App trả mỗi khung).</summary>
    public struct ArenaSearchState
    {
        public float Seconds;

        /// <summary>Dòng chính (vd "Elo 1000 ±100 · lực chiến ±10%"), dòng phụ (vd "Đã nới khoảng tìm").</summary>
        public string Line, Note;

        /// <summary>Hiện nút "Đấu tập" (tìm lâu chưa thấy ai).</summary>
        public bool SuggestPractice;

        /// <summary>Không hiện đồng hồ (đang nối máy chủ).</summary>
        public bool HideTimer;
    }

    /// <summary>Đối thủ vừa ghép được.</summary>
    public sealed class ArenaFoe
    {
        public string PetName, Player, Tier, Line;
        public int Elo, Power;
        public BattleElement Element;
    }

    /// <summary>
    /// Sảnh đấu trường (màn DỌC, phủ cả màn trên vườn, dưới các thẻ thông báo):
    ///  * Sảnh: huy hiệu bậc (vòng tia xoay, màu theo bậc), Elo đếm chạy, thanh tiến tới bậc kế, thắng / thua / mùa, thẻ bé mình
    ///    (huy hiệu hệ, loài · hệ · giai đoạn, lực chiến), nút lớn "Tìm trận" phập phồng, nút "Đấu tập với bot" (không tính Elo).
    ///  * Đang tìm: radar (vòng sóng lan từ huy hiệu bé), thẻ bé mình VS thẻ "?" đổi màu 5 hệ liên tục, đồng hồ, khoảng tìm, nút Hủy.
    ///  * Tìm thấy: thẻ "?" dừng ở hệ đối thủ, lóe sáng, thẻ đối thủ (tên bé, người chơi, bậc · Elo, loài · hệ, lực chiến, khắc hệ).
    /// Chỉ hiển thị + gọi lại; luật tìm trận ở App / Online.
    /// </summary>
    public sealed class ArenaLobby : MonoBehaviour
    {
        private static readonly Color Back = new Color(0.137f, 0.079f, 0.045f, 0.94f);
        private static readonly Color Soft = UiTheme.OnWoodSoft;
        private static readonly BattleElement[] Cycle =
            { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow };

        private Canvas _canvas;
        private RectTransform _safe, _page;
        private ArenaLobbyInfo _info;
        private Action _onFind, _onPractice, _onClose, _onTower, _onSkillBook;
        private Action<int, bool> _onDummy;

        // đang tìm
        private Func<ArenaSearchState> _poll;
        private Action _onCancel;
        private readonly Image[] _waves = new Image[3];
        private Image _mystery, _mysteryIcon;
        private Text _mysteryText, _timer, _line, _note;
        private GameObject _practiceBtn;
        private float _cycleT;
        private int _cycleI;

        // tìm thấy
        private Image _flash;
        private float _foundT = -1f, _flashT;
        private Action _onFoundDone;

        private float _t;

        public bool Searching => _poll != null;

        /// <summary>Mở sảnh. onFind = bấm Tìm trận, onPractice = Đấu tập, onClose = đóng sảnh (bấm X).
        /// 16/12 (sân tập gộp đấu trường): onDummy(cấp 0..2, true = Huấn luyện / false = Đấu thử), onSkillBook = sổ chiêu;
        /// page = trang mở đầu (Hub: 3 thẻ Tập luyện · 1vs1 · Leo tháp).</summary>
        public static ArenaLobby Open(ArenaLobbyInfo info, Action onFind, Action onPractice, Action onClose, Action onTower = null,
                                      Action<int, bool> onDummy = null, Action onSkillBook = null, LobbyPage page = LobbyPage.Duel)
        {
            var go = new GameObject("PawAI_ArenaLobby");
            var lobby = go.AddComponent<ArenaLobby>();
            lobby._onTower = onTower;
            lobby._onDummy = onDummy;
            lobby._onSkillBook = onSkillBook;
            lobby._onFind = onFind;
            lobby._onPractice = onPractice;
            lobby._onClose = onClose;
            lobby._safe = Ui.Canvas("ArenaCanvas", 47, out lobby._canvas, go.transform);   // trên HUD vườn (45), dưới thẻ báo (50)
            Image dim = Ui.Img(lobby._canvas.transform, null, Back, "Back");
            Ui.Stretch(dim.rectTransform);
            dim.raycastTarget = true;   // chạm không lọt xuống vườn
            dim.transform.SetAsFirstSibling();
            Image glow = Ui.Img(lobby._canvas.transform, UiSprites.SoftGlow(), new Color(0.55f, 0.35f, 1f, 0.18f), "Glow");
            Ui.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 420f), new Vector2(1500f, 1500f));
            glow.raycastTarget = false;
            glow.transform.SetSiblingIndex(1);
            lobby._info = info;
            if (page == LobbyPage.Hub && onDummy != null) lobby.ShowHub(info);
            else if (page == LobbyPage.Training && onDummy != null) lobby.ShowTraining(info);
            else lobby.ShowHome(info);
            return lobby;
        }

        private bool HasHub => _onDummy != null;

        // ------------------------------------------------------------------ sảnh chung (16/12)

        /// <summary>Trang đầu: 3 thẻ lớn Tập luyện (hình nộm, học chiêu) · 1vs1 (xếp hạng) · Leo tháp.</summary>
        public void ShowHub(ArenaLobbyInfo info)
        {
            if (info != null) _info = info;
            ArenaLobbyInfo d = _info;
            NewPage();
            _poll = null;
            Title("SÂN TẬP & ĐẤU TRƯỜNG", d.PetName + " · lực chiến " + d.Power);
            CloseButton(() => _onClose?.Invoke());
            PetCard(_page, new Vector2(0f, 560f), d.PetName, d.Element, d.PetLine, "Lực chiến " + d.Power, true, 0.92f);
            float y = 250f;
            if (d.Training)
            {
                HubCard(new Vector2(0f, y), "Tập luyện", "3 hình nộm Dễ · Thường · Khó · học chiêu, đấu thử 90 giây", UiIcon.Paw,
                        UiStyle.Mint, Prim.Hex("#7BC67B"), true, () => ShowTraining(null));
                y -= 300f;
            }
            if (d.Pvp)
            {
                HubCard(new Vector2(0f, y), "1vs1", d.Tier + " · " + d.Elo + " Elo · " + d.Season, UiIcon.Sword, UiStyle.Gold,
                        TierColor(d.TierIndex), true, () => ShowHome(null));
                y -= 300f;
            }
            if (_onTower != null && d.TowerLine != null)
                HubCard(new Vector2(0f, y), "Leo tháp", d.TowerLine, UiIcon.Up, UiStyle.Grape, Prim.Hex("#B48CFF"), true, () => _onTower?.Invoke());
            if (!d.CanTrain)
            {
                Text why = Ui.Fit(Ui.Label(_page, "Thú " + (d.CantTrain ?? "chưa đấu được lúc này"), 30, Prim.Hex("#FFB4B4"), TextAnchor.MiddleCenter, true), 18);
                Ui.Place(why.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(900f, 44f));
            }
        }

        /// <summary>Thẻ ngang to: icon tròn trái, tên lớn, dòng phụ, mũi tên phải. Cả thẻ là 1 nút.</summary>
        private void HubCard(Vector2 pos, string title, string line, UiIcon icon, UiStyle style, Color accent, bool enabled, Action onClick)
        {
            Button b = Ui.Button(_page, "", style, new Vector2(920f, 250f), null, 10);
            RectTransform card = (RectTransform)b.transform;
            Ui.Place(card, new Vector2(0.5f, 0.5f), pos, new Vector2(920f, 250f));
            Ui.Restyle(b, style, enabled);
            Image disc = Ui.Img(card, UiSprites.Dot(), accent, "Disc");
            Ui.Place(disc.rectTransform, new Vector2(0f, 0.5f), new Vector2(130f, 0f), new Vector2(170f, 170f));
            Image ic = Ui.Icon(disc.rectTransform, icon, Color.white, 100f);
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
            Text t = Ui.Fit(BattleUi.Outlined(card, title, 62, UiTheme.OnWood, TextAnchor.MiddleLeft, 3f), 28);
            Ui.Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(250f + 290f, 38f), new Vector2(580f, 80f));
            Text l = Ui.Fit(Ui.Label(card, line ?? "", 28, UiTheme.TextOn(style), TextAnchor.MiddleLeft, true), 16);
            Ui.Place(l.rectTransform, new Vector2(0f, 0.5f), new Vector2(250f + 290f, -40f), new Vector2(580f, 70f));
            Image arrow = Ui.Icon(card, UiIcon.Next, UiTheme.TextOn(style), 70f);
            Ui.Place(arrow.rectTransform, new Vector2(1f, 0.5f), new Vector2(-70f, 0f), new Vector2(70f, 70f));
            if (enabled) b.onClick.AddListener(() => onClick?.Invoke());
            card.gameObject.AddComponent<UiPop>().From = 0.85f;
        }

        /// <summary>Trang Tập luyện: 3 hình nộm (màu Dễ / Thường / Khó), mỗi thẻ có nút Huấn luyện (học chiêu) + Đấu thử; nút Sổ chiêu.</summary>
        public void ShowTraining(ArenaLobbyInfo info)
        {
            if (info != null) _info = info;
            ArenaLobbyInfo d = _info;
            NewPage();
            _poll = null;
            Title("TẬP LUYỆN", "Làm đúng chiêu 10 lần là thuộc · đấu thử 90 giây");
            CloseButton(() => _onClose?.Invoke());
            BackButton(() => ShowHub(null));
            string[] names = { "Hình nộm Dễ", "Hình nộm Thường", "Hình nộm Khó" };
            string[] colors = { "#7BC67B", "#F2C84B", "#E06A5A" };
            for (int i = 0; i < 3; i++)
            {
                int level = i;
                Color c = Prim.Hex(colors[i]);
                RectTransform card = Ui.Node(_page, "Dummy" + i);
                Ui.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0f, 520f - i * 330f), new Vector2(920f, 290f));
                Image edge = Ui.Rounded(card, new Color(c.r, c.g, c.b, 0.95f), 44f, "Edge");
                Ui.Stretch(edge.rectTransform, -5f, -5f, -5f, -5f);
                Image back = Ui.Rounded(card, new Color(0.179f, 0.104f, 0.059f, 0.92f), 40f, "Back");
                Ui.Stretch(back.rectTransform);
                // hình nộm vẽ bằng 3 khối: đầu tròn, thân con nhộng màu cấp, cọc gỗ
                Image pole = Ui.Rounded(card, Prim.Hex("#8B5E3C"), 8f, "Pole");
                Ui.Place(pole.rectTransform, new Vector2(0f, 0.5f), new Vector2(120f, -60f), new Vector2(22f, 120f));
                Image body = Ui.Rounded(card, c, 50f, "Body");
                Ui.Place(body.rectTransform, new Vector2(0f, 0.5f), new Vector2(120f, 10f), new Vector2(110f, 120f));
                Image head = Ui.Img(card, UiSprites.Dot(), Prim.Hex("#E8D9C4"), "Head");
                Ui.Place(head.rectTransform, new Vector2(0f, 0.5f), new Vector2(120f, 92f), new Vector2(80f, 80f));
                { var bob = head.gameObject.AddComponent<UiBob>(); bob.Move = new Vector2(0f, 6f); bob.Speed = 1.6f + i * 0.4f; }
                Text n = Ui.Fit(BattleUi.Outlined(card, names[i], 50, UiTheme.OnWood, TextAnchor.MiddleLeft, 2.5f), 24);
                Ui.Place(n.rectTransform, new Vector2(0f, 0.5f), new Vector2(240f + 320f, 85f), new Vector2(640f, 66f));
                string line = d.DummyLines != null && i < d.DummyLines.Length ? d.DummyLines[i] : "";
                Text l = Ui.Fit(Ui.Label(card, line, 28, Soft, TextAnchor.MiddleLeft, true), 16);
                Ui.Place(l.rectTransform, new Vector2(0f, 0.5f), new Vector2(240f + 320f, 30f), new Vector2(640f, 40f));
                Button learn = Ui.Button(card, "Huấn luyện", UiStyle.Mint, new Vector2(300f, 100f), UiIcon.Book, 34);
                Ui.Place((RectTransform)learn.transform, new Vector2(0f, 0.5f), new Vector2(240f + 160f, -60f), new Vector2(300f, 100f));
                Ui.Restyle(learn, UiStyle.Mint, d.CanTrain);
                Button fight = Ui.Button(card, "Đấu thử", UiStyle.Coral, new Vector2(300f, 100f), UiIcon.Sword, 34);
                Ui.Place((RectTransform)fight.transform, new Vector2(0f, 0.5f), new Vector2(240f + 480f, -60f), new Vector2(300f, 100f));
                Ui.Restyle(fight, UiStyle.Coral, d.CanTrain);
                if (d.CanTrain)
                {
                    learn.onClick.AddListener(() => _onDummy?.Invoke(level, true));
                    fight.onClick.AddListener(() => _onDummy?.Invoke(level, false));
                }
            }
            Button book = Ui.Button(_page, "Sổ chiêu" + (string.IsNullOrEmpty(d.SkillLine) ? "" : " · " + d.SkillLine), UiStyle.Sky,
                                    new Vector2(760f, 110f), UiIcon.Book, 38);
            Ui.Place((RectTransform)book.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -510f), new Vector2(760f, 110f));
            book.onClick.AddListener(() => _onSkillBook?.Invoke());
            if (!d.CanTrain)
            {
                Text why = Ui.Fit(Ui.Label(_page, "Thú " + (d.CantTrain ?? "chưa tập được lúc này"), 30, Prim.Hex("#FFB4B4"), TextAnchor.MiddleCenter, true), 18);
                Ui.Place(why.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -620f), new Vector2(900f, 44f));
            }
        }

        private void BackButton(Action onClick)
        {
            Button b = Ui.IconButton(_page, UiIcon.Back, UiStyle.Light, 96f, "Back");
            Ui.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(80f, -110f), new Vector2(96f, 102f));
            b.onClick.AddListener(() => onClick?.Invoke());
        }

        public void Close()
        {
            _poll = null;
            _onFoundDone = null;
            if (this != null && gameObject != null) Destroy(gameObject);
        }

        // ------------------------------------------------------------------ sảnh

        public void ShowHome(ArenaLobbyInfo info)
        {
            if (info != null) _info = info;
            ArenaLobbyInfo d = _info;
            NewPage();
            _poll = null;
            Title("ĐẤU TRƯỜNG 1VS1", d.Season);
            CloseButton(() => _onClose?.Invoke());
            if (HasHub) BackButton(() => ShowHub(null));

            // huy hiệu bậc
            Color tier = TierColor(d.TierIndex);
            RectTransform em = Ui.Node(_page, "Emblem");
            Ui.Place(em, new Vector2(0.5f, 0.5f), new Vector2(0f, 470f), new Vector2(420f, 420f));
            Image halo = Ui.Img(em, UiSprites.SoftGlow(), new Color(tier.r, tier.g, tier.b, 0.45f), "Halo");
            Ui.Stretch(halo.rectTransform, -120f, -120f, -120f, -120f);
            RectTransform rays = Ui.Node(em, "Rays");
            Ui.Stretch(rays);
            for (int i = 0; i < 12; i++)   // tia sáng quanh huy hiệu
            {
                RectTransform arm = Ui.Node(rays, "Ray");
                Ui.Place(arm, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 400f));
                arm.localRotation = Quaternion.Euler(0f, 0f, i * 30f);
                Image r = Ui.Rounded(arm, new Color(tier.r, tier.g, tier.b, i % 2 == 0 ? 0.35f : 0.18f), 5f, "Beam");
                Ui.Stretch(r.rectTransform);
            }
            rays.gameObject.AddComponent<UiSpin>().Speed = 14f;
            Image ring = Ui.Img(em, UiSprites.Ring(10), new Color(1f, 1f, 1f, 0.85f), "Ring");
            Ui.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 300f));
            Image disc = Ui.Img(em, UiSprites.Dot(), tier, "Disc");
            Ui.Place(disc.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(270f, 270f));
            Image shine = Ui.Img(disc.rectTransform, UiSprites.Dot(), new Color(1f, 1f, 1f, 0.28f), "Shine");
            Ui.Place(shine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 48f), new Vector2(190f, 120f));
            Image cup = Ui.Icon(disc.rectTransform, UiIcon.Trophy, Color.white, 150f);
            Ui.Place(cup.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(150f, 150f));
            em.gameObject.AddComponent<UiPop>().From = 0.6f;

            Text tierName = Ui.Fit(BattleUi.Outlined(_page, d.Tier, 70, tier, TextAnchor.MiddleCenter, 3f), 30);
            Ui.Place(tierName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 205f), new Vector2(900f, 90f));
            Text elo = Ui.Fit(BattleUi.Outlined(_page, "", 50, UiTheme.OnWood, TextAnchor.MiddleCenter, 2.5f), 24);
            Ui.Place(elo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 135f), new Vector2(900f, 64f));
            var count = elo.gameObject.AddComponent<UiCount>();
            count.Label = elo;
            count.Suffix = " Elo";
            count.Set(Mathf.Max(0, d.Elo - 60), true);
            count.Set(d.Elo);

            bool top = d.TierTo <= d.TierFrom;
            float p = top ? 1f : Mathf.Clamp01((d.Elo - d.TierFrom) / (float)Mathf.Max(1, d.TierTo - d.TierFrom));
            UiBar bar = Ui.Bar(_page, new Vector2(720f, 30f), tier, new Color(1f, 1f, 1f, 0.12f), false, "TierBar");
            Ui.Place((RectTransform)bar.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 78f), new Vector2(720f, 30f));
            bar.Set(0f, true);
            bar.Speed = 0.8f;
            bar.Set(p);
            Text toNext = Ui.Fit(Ui.Label(_page, top ? "Bậc cao nhất — giữ vững nhé!" : "Còn " + Mathf.Max(0, d.TierTo - d.Elo) + " Elo lên " + d.NextTier,
                                          28, Soft, TextAnchor.MiddleCenter, true), 18);
            Ui.Place(toNext.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 34f), new Vector2(900f, 40f));

            // thắng / thua / thưởng
            StatChip(new Vector2(-300f, -50f), UiIcon.Trophy, UiTheme.Gold, "Thắng " + d.Wins);
            StatChip(new Vector2(0f, -50f), UiIcon.Heart, Prim.Hex("#FF8A9A"), "Thua " + d.Losses);
            StatChip(new Vector2(300f, -50f), UiIcon.Coin, UiTheme.Gold, "Thắng +" + d.WinCoins);

            // thẻ bé mình
            PetCard(_page, new Vector2(0f, -235f), d.PetName, d.Element, d.PetLine, "Lực chiến " + d.Power, true);

            // nút
            Button find = Ui.Button(_page, d.CanFight ? "Tìm trận" : "Chưa đấu được", d.CanFight ? UiStyle.Gold : UiStyle.Stone,
                                    new Vector2(760f, 150f), UiIcon.Sword, 56);
            Ui.Place((RectTransform)find.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -490f), new Vector2(760f, 150f));
            Ui.Restyle(find, UiStyle.Gold, d.CanFight);
            if (d.CanFight)
            {
                var bob = find.gameObject.AddComponent<UiBob>();
                bob.Move = Vector2.zero;
                bob.Scale = 0.035f;
                bob.Speed = 4f;
                find.onClick.AddListener(() => _onFind?.Invoke());
            }
            else
            {
                Text why = Ui.Fit(Ui.Label(_page, "Thú " + (d.Cant ?? "chưa đấu được lúc này"), 30, Prim.Hex("#FFB4B4"), TextAnchor.MiddleCenter, true), 18);
                Ui.Place(why.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -395f), new Vector2(900f, 44f));
            }
            Button practice = Ui.Button(_page, "Đấu tập với bot", UiStyle.Sky, new Vector2(760f, 112f), UiIcon.Paw, 40);
            Ui.Place((RectTransform)practice.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -650f), new Vector2(760f, 112f));
            Ui.Restyle(practice, UiStyle.Sky, d.CanFight);
            if (d.CanFight) practice.onClick.AddListener(() => _onPractice?.Invoke());
            Text sub = Ui.Fit(Ui.Label(_page, "Đấu tập: đối thủ ngẫu nhiên mọi hệ, không tính Elo", 26, Soft, TextAnchor.MiddleCenter), 16);
            Ui.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -735f), new Vector2(900f, 36f));
            if (_onTower != null && d.TowerLine != null)   // Leo tháp (G53): đấu bot leo 100 tầng
            {
                Button tower = Ui.Button(_page, "Leo tháp · " + d.TowerLine, UiStyle.Grape, new Vector2(760f, 100f), UiIcon.Up, 36);
                Ui.Place((RectTransform)tower.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -835f), new Vector2(760f, 100f));
                tower.onClick.AddListener(() => _onTower?.Invoke());
            }
            if (!string.IsNullOrEmpty(d.Server))
            {
                Text srv = Ui.Fit(Ui.Label(_page, d.Server, 24, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleCenter), 14);
                Ui.Place(srv.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(900f, 34f));
            }
        }

        // ------------------------------------------------------------------ đang tìm

        /// <summary>Màn tìm trận: poll mỗi khung lấy đồng hồ + dòng chữ; onCancel = bấm Hủy; onPractice = nút Đấu tập (khi gợi ý).</summary>
        public void ShowSearching(string title, Func<ArenaSearchState> poll, Action onCancel, Action onPractice)
        {
            NewPage();
            _poll = poll;
            _onCancel = onCancel;
            _onPractice = onPractice ?? _onPractice;
            _foundT = -1f;
            Title(title, null);

            // radar quanh huy hiệu bé mình
            RectTransform radar = Ui.Node(_page, "Radar");
            Ui.Place(radar, new Vector2(0.5f, 0.5f), new Vector2(0f, 420f), new Vector2(300f, 300f));
            Color el = UiTheme.Main(BattleUi.StyleOf(_info.Element));
            for (int i = 0; i < _waves.Length; i++)
            {
                _waves[i] = Ui.Img(radar, UiSprites.Ring(6), new Color(el.r, el.g, el.b, 0f), "Wave");
                Ui.Stretch(_waves[i].rectTransform);
            }
            RectTransform orbit = Ui.Node(radar, "Orbit");
            Ui.Stretch(orbit, -90f, -90f, -90f, -90f);
            Image track = Ui.Img(orbit, UiSprites.Ring(3), new Color(1f, 1f, 1f, 0.18f), "Track");
            Ui.Stretch(track.rectTransform);
            Image sat = Ui.Img(orbit, UiSprites.SoftGlow(), new Color(1f, 0.9f, 0.5f, 0.95f), "Dot");
            Ui.Place(sat.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(54f, 54f));
            orbit.gameObject.AddComponent<UiSpin>().Speed = -150f;
            BattleUi.Element(radar, out _, new Vector2(0.5f, 0.5f), Vector2.zero, _info.Element, 200f);

            // bé mình VS "?"
            MiniCard(new Vector2(-250f, 40f), _info.PetName, _info.Element, "Bạn", out _, out _, out _);
            Text vs = BattleUi.Outlined(_page, "VS", 84, Prim.Hex("#FFE27A"), TextAnchor.MiddleCenter, 4f);
            Ui.Place(vs.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(200f, 120f));
            MiniCard(new Vector2(250f, 40f), "?", Cycle[0], "Đang tìm...", out _mystery, out _mysteryIcon, out _mysteryText);

            _timer = Ui.Fit(BattleUi.Outlined(_page, "0:00", 80, UiTheme.OnWood, TextAnchor.MiddleCenter, 3f), 30);
            Ui.Place(_timer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -200f), new Vector2(600f, 100f));
            _line = Ui.Fit(Ui.Label(_page, "", 32, Soft, TextAnchor.MiddleCenter, true), 18);
            Ui.Place(_line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -280f), new Vector2(940f, 48f));
            _note = Ui.Fit(Ui.Label(_page, "", 28, UiTheme.Gold, TextAnchor.MiddleCenter, true), 16);
            Ui.Place(_note.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(940f, 44f));

            Button cancel = Ui.Button(_page, "Hủy tìm", UiStyle.Light, new Vector2(520f, 112f), UiIcon.Close, 40);
            Ui.Place((RectTransform)cancel.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -490f), new Vector2(520f, 112f));
            cancel.onClick.AddListener(() => _onCancel?.Invoke());
            Button practice = Ui.Button(_page, "Đấu tập trong lúc chờ", UiStyle.Sky, new Vector2(720f, 104f), UiIcon.Paw, 36);
            Ui.Place((RectTransform)practice.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -640f), new Vector2(720f, 104f));
            practice.onClick.AddListener(() => _onPractice?.Invoke());
            _practiceBtn = practice.gameObject;
            _practiceBtn.SetActive(false);
            PollSearch();
        }

        // ------------------------------------------------------------------ tìm thấy

        /// <summary>Ghép được: thẻ "?" dừng ở hệ đối thủ + lóe sáng + thẻ đối thủ; sau `seconds` gọi onDone (vào trận).</summary>
        public void ShowFound(ArenaFoe foe, float seconds, Action onDone)
        {
            NewPage();
            _poll = null;
            _onFoundDone = onDone;
            _foundT = Mathf.Max(0.3f, seconds);
            Title("TÌM THẤY ĐỐI THỦ!", null);
            PetCard(_page, new Vector2(0f, 330f), foe.PetName, foe.Element, foe.Line, "Lực chiến " + foe.Power, false, 1.15f);
            Text who = Ui.Fit(BattleUi.Outlined(_page, foe.Player + " · " + foe.Tier + " · " + foe.Elo + " Elo", 36, Soft, TextAnchor.MiddleCenter, 2f), 20);
            Ui.Place(who.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(960f, 56f));
            Text vs = BattleUi.Outlined(_page, "VS", 120, Prim.Hex("#FFE27A"), TextAnchor.MiddleCenter, 5f);
            Ui.Place(vs.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(300f, 160f));
            vs.gameObject.AddComponent<UiPop>().From = 2.2f;
            PetCard(_page, new Vector2(0f, -200f), _info.PetName, _info.Element, _info.PetLine, "Lực chiến " + _info.Power, true);
            string match = MatchLine(_info.Element, foe.Element);
            if (!string.IsNullOrEmpty(match))
            {
                bool good = DuelElements.Match(_info.Element, foe.Element) > 0;
                Image pill = BattleUi.Pill(_page, new Vector2(0.5f, 0.5f), new Vector2(0f, -400f), new Vector2(760f, 80f), "Match");
                pill.color = good ? new Color(0.15f, 0.45f, 0.25f, 0.85f) : new Color(0.55f, 0.18f, 0.2f, 0.85f);
                Text m = Ui.Fit(Ui.Label(pill.rectTransform, match, 32, UiTheme.OnWood, TextAnchor.MiddleCenter, true), 18);
                Ui.Stretch(m.rectTransform, 20f, 0f, 20f, 0f);
            }
            Text go = Ui.Fit(BattleUi.Outlined(_page, "Chuẩn bị...", 40, UiTheme.Gold, TextAnchor.MiddleCenter, 2.5f), 20);
            Ui.Place(go.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -540f), new Vector2(700f, 60f));
            var bob = go.gameObject.AddComponent<UiBob>();
            bob.Move = Vector2.zero;
            bob.Scale = 0.06f;
            bob.Speed = 6f;
            _flash = Ui.Img(_page, null, new Color(1f, 1f, 1f, 0.85f), "Flash");
            Ui.Stretch(_flash.rectTransform, -200f, -200f, -200f, -200f);
            _flash.raycastTarget = false;
            _flashT = 0.45f;
        }

        // ------------------------------------------------------------------ báo lỗi (nối máy chủ hỏng...)

        public void ShowMessage(string title, string body, string action, Action onAction)
        {
            NewPage();
            _poll = null;
            Title(title, null);
            CloseButton(() => ShowHome(null));
            Image icon = Ui.Icon(_page, UiIcon.Info, Soft, 180f);
            Ui.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 320f), new Vector2(180f, 180f));
            Text b = Ui.Label(_page, body, 38, UiTheme.OnWood);
            b.lineSpacing = 1.15f;
            Ui.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(900f, 320f));
            b.resizeTextForBestFit = true;
            b.resizeTextMinSize = 22;
            b.resizeTextMaxSize = 38;
            if (!string.IsNullOrEmpty(action))
            {
                Button a = Ui.Button(_page, action, UiStyle.Sky, new Vector2(720f, 120f), UiIcon.Paw, 42);
                Ui.Place((RectTransform)a.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -260f), new Vector2(720f, 120f));
                a.onClick.AddListener(() => onAction?.Invoke());
            }
            Button back = Ui.Button(_page, "Quay lại", UiStyle.Light, new Vector2(520f, 108f), UiIcon.Back, 38);
            Ui.Place((RectTransform)back.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -410f), new Vector2(520f, 108f));
            back.onClick.AddListener(() => ShowHome(null));
        }

        // ------------------------------------------------------------------ dựng

        private void NewPage()
        {
            if (_page != null) Destroy(_page.gameObject);
            _page = Ui.Node(_safe, "Page");
            Ui.Stretch(_page);
            _practiceBtn = null;
            _mystery = null;
            _flash = null;
        }

        private void Title(string text, string sub)
        {
            Text t = Ui.Fit(BattleUi.Outlined(_page, text, 66, UiTheme.OnWood, TextAnchor.MiddleCenter, 3f), 30);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(820f, 96f));
            if (string.IsNullOrEmpty(sub)) return;
            Image pill = BattleUi.Pill(_page, new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(520f, 58f), "Season");
            Text s = Ui.Fit(Ui.Label(pill.rectTransform, sub, 28, Soft, TextAnchor.MiddleCenter, true), 16);
            Ui.Stretch(s.rectTransform, 16f, 0f, 16f, 0f);
        }

        private void CloseButton(Action onClick)
        {
            Button x = Ui.IconButton(_page, UiIcon.Close, UiStyle.Light, 96f, "Close");
            Ui.Place((RectTransform)x.transform, new Vector2(1f, 1f), new Vector2(-80f, -110f), new Vector2(96f, 102f));
            x.onClick.AddListener(() => onClick?.Invoke());
        }

        private void StatChip(Vector2 pos, UiIcon icon, Color iconColor, string text)
        {
            RectTransform c = Ui.Chip(_page, icon, text, new Vector2(270f, 76f), out _);
            Ui.Place(c, new Vector2(0.5f, 0.5f), pos, new Vector2(270f, 76f));
        }

        /// <summary>Thẻ kính 1 bé: huy hiệu hệ trái, tên lớn, dòng loài · hệ · giai đoạn, lực chiến; viền màu hệ.</summary>
        private static void PetCard(RectTransform parent, Vector2 pos, string name, BattleElement e, string line, string power, bool mine, float scale = 1f)
        {
            Color el = UiTheme.Main(BattleUi.StyleOf(e));
            RectTransform card = Ui.Node(parent, mine ? "MyCard" : "FoeCard");
            Ui.Place(card, new Vector2(0.5f, 0.5f), pos, new Vector2(920f, 220f));
            card.localScale = Vector3.one * scale;
            Image edge = Ui.Rounded(card, new Color(el.r, el.g, el.b, 0.9f), 48f, "Edge");
            Ui.Stretch(edge.rectTransform, -5f, -5f, -5f, -5f);
            Image back = Ui.Rounded(card, UiTheme.WoodGlass, 44f, "Back");
            Ui.Stretch(back.rectTransform);
            back.color = new Color(0.179f, 0.104f, 0.059f, 0.92f);
            Image tint = Ui.Img(card, UiSprites.SoftGlow(), new Color(el.r, el.g, el.b, 0.3f), "Tint");
            Ui.Place(tint.rectTransform, new Vector2(0f, 0.5f), new Vector2(110f, 0f), new Vector2(420f, 420f));
            BattleUi.Element(card, out _, new Vector2(0f, 0.5f), new Vector2(115f, 0f), e, 160f);
            Text n = Ui.Fit(BattleUi.Outlined(card, name, 52, UiTheme.OnWood, TextAnchor.MiddleLeft, 2.5f), 24);
            Ui.Place(n.rectTransform, new Vector2(0f, 0.5f), new Vector2(230f + 330f, 52f), new Vector2(660f, 70f));
            Text l = Ui.Fit(Ui.Label(card, line ?? "", 30, Soft, TextAnchor.MiddleLeft, true), 16);
            Ui.Place(l.rectTransform, new Vector2(0f, 0.5f), new Vector2(230f + 330f, -8f), new Vector2(660f, 44f));
            Text p = Ui.Fit(Ui.Label(card, power, 28, UiTheme.Gold, TextAnchor.MiddleLeft, true), 16);
            Ui.Place(p.rectTransform, new Vector2(0f, 0.5f), new Vector2(230f + 330f, -58f), new Vector2(660f, 40f));
            card.gameObject.AddComponent<UiPop>().From = 0.8f;
        }

        /// <summary>Thẻ nhỏ đứng: đĩa hệ + tên + dòng phụ (màn đang tìm).</summary>
        private void MiniCard(Vector2 pos, string name, BattleElement e, string sub, out Image disc, out Image icon, out Text label)
        {
            RectTransform card = Ui.Node(_page, "Mini");
            Ui.Place(card, new Vector2(0.5f, 0.5f), pos, new Vector2(330f, 300f));
            Image back = Ui.Rounded(card, new Color(0.179f, 0.104f, 0.059f, 0.9f), 40f, "Back");
            Ui.Stretch(back.rectTransform);
            disc = BattleUi.Element(card, out icon, new Vector2(0.5f, 1f), new Vector2(0f, -95f), e, 140f);
            label = Ui.Fit(BattleUi.Outlined(card, name, 40, UiTheme.OnWood, TextAnchor.MiddleCenter, 2f), 20);
            Ui.Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(310f, 54f));
            Text s = Ui.Fit(Ui.Label(card, sub, 26, Soft, TextAnchor.MiddleCenter, true), 14);
            Ui.Place(s.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(310f, 38f));
        }

        private static Color TierColor(int tier)
        {
            switch (tier)
            {
                case 0: return Prim.Hex("#D9965F");   // Đồng
                case 1: return Prim.Hex("#C9D6E6");   // Bạc
                case 2: return Prim.Hex("#FFD15C");   // Vàng
                case 3: return Prim.Hex("#7FE3FF");   // Kim Cương
                default: return Prim.Hex("#D59CFF");  // Cao Thủ
            }
        }

        /// <summary>Dòng khắc hệ giữa bé mình và đối thủ ("Lửa khắc Thép — lợi thế!"), rỗng nếu không khắc nhau.</summary>
        public static string MatchLine(BattleElement mine, BattleElement foe)
        {
            int m = DuelElements.Match(mine, foe);
            if (m > 0) return ElementSkills.ElementName(mine) + " khắc " + ElementSkills.ElementName(foe) + " — lợi thế!";
            if (m < 0) return ElementSkills.ElementName(foe) + " khắc " + ElementSkills.ElementName(mine) + " — cẩn thận!";
            return "";
        }

        // ------------------------------------------------------------------ mỗi khung

        private void PollSearch()
        {
            if (_poll == null) return;
            ArenaSearchState s = _poll();
            if (_poll == null || _timer == null) return;   // poll vừa đổi màn
            int t = Mathf.Max(0, Mathf.FloorToInt(s.Seconds));
            _timer.text = s.HideTimer ? "" : (t / 60) + ":" + (t % 60).ToString("00");
            _line.text = s.Line ?? "";
            _note.text = s.Note ?? "";
            if (_practiceBtn != null && _practiceBtn.activeSelf != s.SuggestPractice) _practiceBtn.SetActive(s.SuggestPractice);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _t += dt;
            if (_poll != null)
            {
                for (int i = 0; i < _waves.Length; i++)   // sóng radar lan ra rồi mờ
                {
                    if (_waves[i] == null) continue;
                    float k = Mathf.Repeat(_t * 0.55f + i / (float)_waves.Length, 1f);
                    _waves[i].rectTransform.localScale = Vector3.one * (0.6f + 2.2f * k);
                    Color c = _waves[i].color;
                    _waves[i].color = new Color(c.r, c.g, c.b, 0.75f * (1f - k));
                }
                if (_mystery != null && (_cycleT -= dt) <= 0f)   // thẻ "?" đổi hệ liên tục: đối thủ có thể là bất kỳ hệ nào
                {
                    _cycleT = 0.16f;
                    _cycleI = (_cycleI + 1) % Cycle.Length;
                    BattleUi.Paint(_mystery, _mysteryIcon, Cycle[_cycleI]);
                    _mysteryText.transform.localScale = Vector3.one * 1.1f;
                }
                if (_mysteryText != null)
                    _mysteryText.transform.localScale = Vector3.MoveTowards(_mysteryText.transform.localScale, Vector3.one, dt * 2f);
                PollSearch();
            }
            if (_flash != null)
            {
                _flashT = Mathf.Max(0f, _flashT - dt);
                _flash.color = new Color(1f, 1f, 1f, 0.85f * (_flashT / 0.45f));
            }
            if (_foundT > 0f && (_foundT -= dt) <= 0f)
            {
                Action done = _onFoundDone;
                _onFoundDone = null;
                done?.Invoke();
            }
        }
    }
}
