using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// HUD kính tối, phần giúp đọc trận (22/12): thanh nhỏ dưới máu đối thủ có tên (trùm quái = THẾ, đánh dồn tới đầy là phá thế; bé nhiễm bóng = NỘ;
    /// quái nhỏ không có thì ẩn), vạch chia giai đoạn trên máu trùm, nhãn trạng thái (gồng phá vây / choáng / nổi giận / sắp gục / giai đoạn 2),
    /// và các mục tiêu sao + thử thách ngay trong trận — đang giữ được thì vàng, trượt thì xám.
    /// </summary>
    public sealed partial class DuelHud
    {
        /// <summary>Đối thủ đang thế nào; cùng lúc nhiều thứ thì hiện số lớn nhất.</summary>
        public enum FoeMood { None = 0, PhaseTwo = 1, Enraged = 2, NearDeath = 3, Brace = 4, Dazed = 5 }

        private sealed class GoalRow
        {
            public TowerGoal Goal;
            public Image Icon;
            public Text Label;
            public bool Met = true;
            public float Punch;
            public int Shown = -1;
        }

        private const float TagW = 62f, BarX = 160f, BarW = 820f;
        private static readonly Color PoiseColor = Prim.Hex("#8FD3FF"), DazedColor = Prim.Hex("#FFD15C"), GoalOff = new Color(1f, 1f, 1f, 0.36f);

        private readonly List<GoalRow> _goals = new List<GoalRow>();
        private readonly List<Image> _marks = new List<Image>();
        private readonly List<float> _markAt = new List<float>();
        private TowerFloor _floor;   // null = sân 1vs1: không có mục tiêu sao
        private Image _moodPill;
        private Text _moodText;
        private Color _moodColor;
        private FoeMood _mood;
        private float _moodT, _readT;

        /// <summary>`poise` = trùm quái / đầu đàn có thế đứng; `marks` = các mốc máu (0..1) trùm đổi giai đoạn.</summary>
        private void BuildRead(RectTransform all, TowerFloor f, bool poise, float[] marks)
        {
            _floor = f;
            NameBar(_foeRage, poise ? "THẾ" : "NỘ", poise || f == null || !f.Monster);
            NameBar(_myRage, "NỘ", true);
            if (poise) _foeRage.SetColor(PoiseColor);

            var hp = (RectTransform)_foeHp.transform;
            foreach (float m in marks)
            {
                Image n = Ui.Rounded(hp, new Color(0.105f, 0.061f, 0.035f, 0.9f), 2f, "Mark");
                RectTransform rt = n.rectTransform;
                rt.anchorMin = new Vector2(m, 0f);
                rt.anchorMax = new Vector2(m, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(6f, 6f);
                _marks.Add(n);
                _markAt.Add(m);
            }

            _moodPill = Ui.Rounded(hp.parent, Color.clear, 21f, "Mood");
            Ui.Place(_moodPill.rectTransform, Vector2.zero, new Vector2(316f, -6f), new Vector2(250f, 42f));
            _moodText = Ui.Fit(Ui.Label(_moodPill.rectTransform, "", 24, UiTheme.OnWood, TextAnchor.MiddleCenter, true), 12);
            Ui.Stretch(_moodText.rectTransform, 10f, 0f, 10f, 0f);
            _moodPill.gameObject.SetActive(false);

            if (f == null) return;
            const float w = 326f, line = 38f;
            List<TowerGoal> goals = TowerGoals.Of(f);
            float h = goals.Count * line + 16f;
            Image box = Ui.Rounded(all, BattleUi.PillColor, 22f, "Goals");
            Ui.Place(box.rectTransform, new Vector2(0f, 1f), new Vector2(16f + w * 0.5f, -208f - h * 0.5f), new Vector2(w, h));
            for (int i = 0; i < goals.Count; i++)
            {
                float y = -8f - line * (i + 0.5f);
                var g = new GoalRow { Goal = goals[i] };
                g.Icon = Ui.Icon(box.rectTransform, goals[i].Kind == TowerGoalKind.Trial ? UiIcon.Trophy : UiIcon.Star, UiTheme.Gold, 28f, "Goal");
                Ui.Place(g.Icon.rectTransform, new Vector2(0f, 1f), new Vector2(30f, y), new Vector2(28f, 28f));
                g.Label = Ui.Fit(Ui.Label(box.rectTransform, goals[i].Text, 24, UiTheme.OnWood, TextAnchor.MiddleLeft), 14);
                Ui.Place(g.Label.rectTransform, new Vector2(0f, 1f), new Vector2(54f + (w - 66f) * 0.5f, y), new Vector2(w - 66f, 36f));
                _goals.Add(g);
            }
            foreach (Graphic g in box.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        /// <summary>Chữ nhỏ đầu thanh ("THẾ" / "NỘ"), thanh ngắn lại nhường chỗ. show = false: bên này không có thứ đó, ẩn thanh trống.</summary>
        private static void NameBar(UiBar bar, string tag, bool show)
        {
            bar.gameObject.SetActive(show);
            if (!show) return;
            var rt = (RectTransform)bar.transform;
            Text t = Ui.Fit(BattleUi.Outlined(rt.parent, tag, 21, UiTheme.OnWoodSoft, TextAnchor.MiddleLeft, 1.5f), 12);
            Ui.Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(BarX + TagW * 0.5f, -118f), new Vector2(TagW, 30f));
            Ui.Place(rt, new Vector2(0f, 1f), new Vector2(BarX + TagW + (BarW - TagW) * 0.5f, -118f), new Vector2(BarW - TagW, 14f));
        }

        /// <summary>Mỗi khung hình: trạng thái đối thủ; `dazed01` = đang bị phá thế, còn khựng bao nhiêu phần (thanh THẾ đổi vàng và cạn dần).</summary>
        public void SetFoeState(FoeMood mood, float dazed01)
        {
            if (_moodPill == null) return;
            if (_foeRage.gameObject.activeSelf && _floor != null && _floor.Monster) _foeRage.SetColor(dazed01 > 0f ? DazedColor : PoiseColor);
            if (mood == _mood) return;
            _mood = mood;
            _moodT = 0f;
            _moodPill.gameObject.SetActive(mood != FoeMood.None);
            switch (mood)
            {
                case FoeMood.PhaseTwo:
                    Mood("GIAI ĐOẠN 2", new Color(0.42f, 0.22f, 0.68f, 0.94f));
                    break;
                case FoeMood.Enraged:
                    Mood("NỔI GIẬN", new Color(0.78f, 0.13f, 0.18f, 0.94f));
                    break;
                case FoeMood.NearDeath:
                    Mood("SẮP GỤC!", new Color(0.86f, 0.42f, 0.1f, 0.94f));
                    break;
                case FoeMood.Brace:
                    Mood("GỒNG PHÁ VÂY", new Color(0.88f, 0.08f, 0.14f, 0.96f));
                    break;
                case FoeMood.Dazed:
                    Mood("CHOÁNG — RA ĐÒN!", new Color(0.72f, 0.5f, 0.08f, 0.96f));
                    break;
            }
        }

        private void Mood(string text, Color c)
        {
            _moodText.text = text;
            _moodColor = c;
            _moodPill.color = c;
        }

        /// <summary>Mỗi khung hình: thắng ngay lúc này thì được những mục tiêu nào.</summary>
        public void SetGoals(float hp01, float seconds, bool usedGuard)
        {
            foreach (GoalRow g in _goals)
            {
                bool met = TowerGoals.Met(_floor, g.Goal.Kind, hp01, seconds, usedGuard);
                if (met != g.Met)
                {
                    g.Met = met;
                    g.Punch = 1f;
                    g.Shown = -1;
                }
                int left = g.Goal.Seconds > 0f && met ? Mathf.CeilToInt(g.Goal.Seconds - seconds) : 0;   // chỉ đổi chữ khi số giây đổi
                if (left == g.Shown) continue;
                g.Shown = left;
                g.Label.text = left > 0 ? g.Goal.Text + " · còn " + left : g.Goal.Text;
                g.Label.color = !met ? GoalOff : left > 0 && left <= 10 ? Prim.Hex("#FFB199") : Color.white;
            }
        }

        private void TickRead(float dt)
        {
            if (_moodPill == null) return;
            _readT += dt;
            _moodT += dt;
            if (_mood != FoeMood.None)
            {
                float pop = 1f + 0.3f * Mathf.Clamp01(1f - _moodT / 0.22f), beat = _mood == FoeMood.Brace ? Mathf.Abs(Mathf.Sin(_readT * 13f)) : _mood >= FoeMood.NearDeath ? Mathf.Abs(Mathf.Sin(_readT * 5f)) : 0f;
                _moodPill.transform.localScale = Vector3.one * (pop + 0.05f * beat);
                _moodPill.color = Color.Lerp(_moodColor, new Color(1f, 0.85f, 0.7f, 0.96f), 0.35f * beat);
            }
            float hp = _foeHp.Value;
            _foeHp.SetColor(hp > 0f && hp <= NearDeathAt ? Color.Lerp(FoeHp, Color.white, 0.55f * Mathf.Abs(Mathf.Sin(_readT * 6f))) : FoeHp);
            for (int i = 0; i < _marks.Count; i++) _marks[i].color = hp > _markAt[i] ? new Color(0.105f, 0.061f, 0.035f, 0.9f) : new Color(1f, 1f, 1f, 0.16f);   // đã qua mốc thì mờ đi
            foreach (GoalRow g in _goals)
            {
                g.Punch = Mathf.MoveTowards(g.Punch, 0f, dt * 2.4f);
                g.Icon.color = g.Met ? UiTheme.Gold : GoalOff;
                float k = g.Punch * g.Punch;
                g.Icon.transform.localScale = Vector3.one * (g.Met ? 1f + 0.7f * k : 0.86f + 0.5f * k);
                g.Icon.transform.localRotation = Quaternion.Euler(0f, 0f, g.Met ? 0f : 26f * Mathf.Sin(g.Punch * 20f) * k);
            }
        }

        /// <summary>Phần máu còn → số % để đọc: mọi chỗ trên thẻ kết quả làm tròn như nhau, còn sống thì ít nhất 1%.</summary>
        public static int Percent(float hp01) => hp01 <= 0f ? 0 : Mathf.Max(1, Mathf.RoundToInt(hp01 * 100f));

        /// <summary>Máu còn dưới mức này: "sắp gục".</summary>
        public const float NearDeathAt = 0.15f;
    }
}
