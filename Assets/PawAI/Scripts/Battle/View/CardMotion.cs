using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Chuyển động của 1 lá bùa ở đáy màn (săn quái, 1vs1, tháp dùng chung; Dat 25/12): đi theo ngón tay khi kéo, nhấc lên khi đang được chọn,
    /// <b>phóng to giữa hàng</b> khi nét vừa vẽ đúng chiêu này, lắc khi còn hồi. Chỉ là hình.
    /// </summary>
    public sealed class CardMotion
    {
        private const float CheerSeconds = 0.85f, Grow = 0.72f;

        private readonly RectTransform _root;
        private readonly Vector2 _home;
        private readonly float _tilt, _size, _edge;   // _edge = mép ngang lá bùa được phép tới khi phóng to
        private readonly Image _ring;
        private Vector2 _pull;
        private float _cheer = -1f, _pick, _shake;
        private bool _held;

        /// <summary>Vùng chạm đứng yên ở chỗ của lá bùa (lá bùa đang nảy / phóng to thì vùng chạm không đổi).</summary>
        public readonly RectTransform Slot;

        /// <summary>Đang được chọn (nét sáng của nó đang mở).</summary>
        public bool Picked;

        /// <summary>0..1: vừa đúng chiêu này (sáng nhất lúc đầu).</summary>
        public float Cheer01 => _cheer < 0f ? 0f : 1f - _cheer;

        /// <summary>size = lá bùa nhỏ lại bấy nhiêu (nhiều chiêu thì xếp bùa nhỏ); lúc vẽ đúng vẫn phóng to như bùa cỡ thường.</summary>
        public CardMotion(RectTransform root, float tilt, Color tone, float size = 1f)
        {
            _size = size;
            _root = root;
            _home = root.anchoredPosition;
            _tilt = tilt;
            Slot = Ui.Node(root.parent, root.name + "Slot");
            Slot.SetSiblingIndex(root.GetSiblingIndex());
            Slot.anchorMin = root.anchorMin;
            Slot.anchorMax = root.anchorMax;
            Slot.pivot = root.pivot;
            Slot.anchoredPosition = _home;
            Slot.sizeDelta = root.sizeDelta * size;
            _edge = 532f - root.sizeDelta.x * 0.5f * (1f + Grow);
            _ring = Ui.Img(root, UiSprites.Ring(4), Color.clear, "Cheer");
            Ui.Place(_ring.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(root.sizeDelta.x * 1.3f, root.sizeDelta.x * 1.3f));
            _ring.raycastTarget = false;
            Tone = tone;
        }

        public Color Tone;

        /// <summary>Ngón tay đang kéo lá bùa đi (dx, dy) đơn vị UI.</summary>
        public void Drag(Vector2 by)
        {
            _held = true;
            _pull = by;
            _root.SetAsLastSibling();
        }

        public void Drop() => _held = false;

        /// <summary>Vẽ đúng chiêu này: phóng to lên trước các lá khác rồi về chỗ.</summary>
        public void Cheer()
        {
            _cheer = 0f;
            _root.SetAsLastSibling();
        }

        public void Shake() => _shake = 0.35f;

        /// <summary>scale = nhịp nảy riêng của HUD.</summary>
        public void Tick(float dt, float scale)
        {
            if (!_held) _pull = Vector2.Lerp(_pull, Vector2.zero, 1f - Mathf.Exp(-14f * dt));
            _pick = Mathf.MoveTowards(_pick, Picked ? 1f : 0f, dt * 6f);
            _shake = Mathf.Max(0f, _shake - dt);
            float k = 0f;
            if (_cheer >= 0f)
            {
                _cheer += dt / CheerSeconds;
                if (_cheer >= 1f) _cheer = -1f;
                else
                {
                    if (_root.GetSiblingIndex() < _root.parent.childCount - 1) _root.SetAsLastSibling();   // dòng nhắc vừa hiện cũng không che
                    k = _cheer < 0.16f ? Out(_cheer / 0.16f) * 1.08f : _cheer < 0.28f ? Mathf.Lerp(1.08f, 1f, (_cheer - 0.16f) / 0.12f) : _cheer < 0.62f ? 1f : 1f - Smooth((_cheer - 0.62f) / 0.38f);
                }
            }
            float up = Mathf.Max(k, 0f), hold = _held ? 1f : 0f;
            float x = Mathf.Lerp(_home.x, Mathf.Clamp(_home.x, -_edge, _edge), up);
            _root.anchoredPosition = new Vector2(x, _home.y + 26f * Smooth(_pick) + 118f * up) + _pull;
            _root.localScale = Vector3.one * (Mathf.Lerp(_size, 1f, up) * scale * (1f + 0.07f * _pick + 0.05f * hold + Grow * up));
            _root.localRotation = Quaternion.Euler(0f, 0f, _tilt * (1f - Mathf.Max(up, Mathf.Max(_pick, hold))) + Mathf.Sin(_shake * 60f) * 9f * _shake / 0.35f);
            float r = _cheer >= 0f ? Mathf.Clamp01(_cheer / 0.5f) : 1f;
            _ring.rectTransform.localScale = Vector3.one * (0.7f + 1.1f * Out(r));
            _ring.color = new Color(Tone.r, Tone.g, Tone.b, r < 1f ? 0.7f * (1f - r) : 0f);
        }

        private static float Out(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
        private static float Smooth(float t) => t * t * (3f - 2f * t);
    }
}
