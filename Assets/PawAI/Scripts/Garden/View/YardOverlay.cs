using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>Lớp nổi trên đầu các bé lúc vườn có khách (G116): bảng tên từng bé + 2 mây suy nghĩ (2 bé đang chơi cờ, G113).</summary>
    public sealed class YardOverlay
    {
        private readonly RectTransform _sky;
        private readonly ThoughtCloud[] _clouds = new ThoughtCloud[2];

        public YardOverlay(RectTransform parent)
        {
            Tags = new PetTags(Ui.Stretch(Ui.Node(parent, "Tags")));
            _sky = Ui.Stretch(Ui.Node(parent, "Thoughts"));
            for (int i = 0; i < 2; i++) _clouds[i] = new ThoughtCloud(Ui.Stretch(Ui.Node(_sky, "Pet" + i)), null);
        }

        public PetTags Tags { get; }

        /// <summary>Chấm "đang nghĩ" theo màu mắt, nhịp mây theo tính nết của từng bé.</summary>
        public void Nature(int cloud, Color eye, Personality p)
        {
            _clouds[cloud].Eye = eye;
            _clouds[cloud].Nature = p;
        }

        /// <summary>Mây số `cloud` hiện `t`; null = thôi. `busy` = bộ não AI đang chạy thật.</summary>
        public void Think(int cloud, PetThought t, bool busy)
        {
            if (t != null || _clouds[cloud].Visible) _clouds[cloud].Show(t, busy);
        }

        public bool Thinking(int cloud) => _clouds[cloud].Visible;

        /// <summary>Mỗi khung hình: mây bám theo đầu bé.</summary>
        public void TickCloud(int cloud, Camera cam, Vector3 head, float dt)
        {
            if (!_clouds[cloud].Visible) return;
            bool seen = PetTalkView.OnScreen(cam, _sky, head, out Vector2 at, out float zoom);
            _clouds[cloud].Tick(dt, at, zoom, seen, false, _sky.rect.width * 0.5f);
        }
    }
}
