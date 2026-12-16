using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Vòng chọn việc quanh bé (HUD kiểu B, 16/12): chạm bé thì vài nút tròn kính tối xếp hình cung phía trên đầu bé
    /// (Trò chuyện, Cho ăn, Chơi, Ra ngoài, Nhật ký...). Vòng bám theo bé trên màn hình. Bấm 1 nút, chạm chỗ khác, bé chạy
    /// khuất màn hoặc để yên vài giây thì vòng tự đóng. Không chặn màn (chỉ các nút nhận chạm).
    /// </summary>
    public sealed class PetRing : MonoBehaviour
    {
        public readonly struct Item
        {
            public readonly string Label;
            public readonly UiIcon Icon;
            public readonly bool Highlight;
            public readonly Action Act;

            public Item(string label, UiIcon icon, Action act, bool highlight = false)
            {
                Label = label;
                Icon = icon;
                Act = act;
                Highlight = highlight;
            }
        }

        private const float ButtonSize = 132f;
        private const float Radius = 300f;
        private const float StayOpenSeconds = 7f;

        private static PetRing _instance;
        private RectTransform _root;
        private Canvas _canvas;
        private Func<Transform> _target;
        private Camera _cam;
        private float _openedAt;
        private bool _armed;

        public static bool IsOpen => _instance != null && _instance._root != null;

        /// <summary>Mở vòng quanh `target` (thường là bé). Gọi lại khi đang mở = đóng (chạm bé lần nữa).</summary>
        public static void Toggle(Func<Transform> target, IList<Item> items)
        {
            if (IsOpen)
            {
                Close();
                return;
            }
            Open(target, items);
        }

        public static void Open(Func<Transform> target, IList<Item> items)
        {
            if (target == null || items == null || items.Count == 0) return;
            if (_instance == null)
            {
                Ui.Canvas("PawAI_PetRing", 48, out Canvas canvas);
                _instance = canvas.gameObject.AddComponent<PetRing>();
                _instance._canvas = canvas;
            }
            _instance.Build(target, items);
        }

        public static void Close()
        {
            if (_instance == null || _instance._root == null) return;
            Destroy(_instance._root.gameObject);
            _instance._root = null;
            _instance._target = null;
        }

        private void Build(Func<Transform> target, IList<Item> items)
        {
            if (_root != null) Destroy(_root.gameObject);
            _target = target;
            _cam = Camera.main;
            _openedAt = Time.unscaledTime;
            _armed = false;
            _root = Ui.Node(_canvas.transform, "Ring");   // gốc dưới trái của canvas phủ màn: vị trí = điểm ảnh màn hình / scale
            _root.anchorMin = _root.anchorMax = Vector2.zero;
            _root.sizeDelta = Vector2.zero;
            int n = items.Count;
            // cung phía trên bé: trải đều từ trái sang phải, rộng hơn khi nhiều nút
            float spread = Mathf.Min(170f, 34f * (n - 1) + 30f);
            for (int i = 0; i < n; i++)
            {
                Item it = items[i];
                float t = n == 1 ? 0.5f : i / (float)(n - 1);
                float deg = 90f + spread * 0.5f - spread * t;
                Vector2 pos = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * Radius;
                RectTransform slot = Ui.Node(_root, "Item" + i);
                slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(ButtonSize + 40f, ButtonSize + 60f);
                slot.anchoredPosition = pos;
                Button b = Ui.IconButton(slot, it.Icon, it.Highlight ? UiStyle.Sun : UiStyle.Sky, ButtonSize, "Button");
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(ButtonSize, ButtonSize + 6f));
                Text label = Ui.Label(slot, it.Label, 28, Color.white, TextAnchor.MiddleCenter, true);
                Ui.Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -ButtonSize * 0.5f - 6f), new Vector2(ButtonSize + 80f, 40f));
                Ui.Shadowed(label, new Color(0f, 0f, 0f, 0.55f), -2f);
                Action act = it.Act;
                b.onClick.AddListener(() =>
                {
                    Close();
                    act?.Invoke();
                });
                slot.gameObject.AddComponent<UiPop>();
            }
            Follow();
        }

        private void LateUpdate()
        {
            if (_root == null) return;
            Transform t = _target?.Invoke();
            if (t == null || Time.unscaledTime - _openedAt > StayOpenSeconds || !Follow())
            {
                Close();
                return;
            }
            // chạm chỗ khác (không phải nút của vòng) = đóng; bỏ qua lần nhấc tay đã mở vòng
            bool down = Input.GetMouseButtonDown(0);
            if (!_armed)
            {
                if (!Input.GetMouseButton(0)) _armed = true;
                return;
            }
            if (down && !Ui.OverUi(Input.mousePosition)) Close();
        }

        /// <summary>Đặt vòng ngay trên đầu bé (theo màn hình). false = bé khuất màn / sau camera.</summary>
        private bool Follow()
        {
            Transform t = _target?.Invoke();
            if (_cam == null) _cam = Camera.main;
            if (t == null || _cam == null) return false;
            Vector3 sp = _cam.WorldToScreenPoint(t.position + Vector3.up * 0.55f);
            if (sp.z <= 0f || sp.x < -80f || sp.x > Screen.width + 80f || sp.y < -80f || sp.y > Screen.height + 80f) return false;
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            Vector2 local = new Vector2(sp.x, sp.y) * k;
            // giữ cả vòng trong màn (tránh 2 chip trên cùng và nút ≡ dưới cùng)
            float w = Screen.width * k, h = Screen.height * k;
            float half = Radius + ButtonSize * 0.5f;
            local.x = Mathf.Clamp(local.x, half, Mathf.Max(half, w - half));
            local.y = Mathf.Clamp(local.y, 260f, Mathf.Max(260f, h - Radius - ButtonSize - 260f));
            _root.anchoredPosition = local;
            return true;
        }
    }
}
