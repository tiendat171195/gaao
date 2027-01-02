using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Vật phẩm thường trên giao diện (Dat 2/1: "Làm các vật phẩm khác nhìn đẹp tương tự... nhưng ko cần premium giống đá"): chính model của món, xoay qua xoay lại như người bán đưa cho xem,
    /// vệt đèn trượt trên mặt, lâu lâu lóe 1 tia nhỏ. Kém đá 1 bậc có chủ ý: không xoay trọn vòng, không quầng sáng, không bụi lấp lánh, không nhung vàng.
    /// Ảnh: Resources/UI/Items/&lt;icon&gt;.png = 23 góc chụp + 1 ô bóng mềm + 1 ô tia (Tools/Icons/item_sheets.py). Mỗi món 1 lượt vẽ, chỉ vài tấm vuông nên rất nhẹ.
    /// </summary>
    public sealed class ItemSpin : MaskableGraphic
    {
        public const int Cols = 5, Frames = 23;
        private const int GlowCell = 23, StarCell = 24;

        /// <summary>1 lượt qua lại, giây.</summary>
        public const float Swing = 6.4f;

        private static readonly Dictionary<UiIcon, Texture2D> Sheets = new Dictionary<UiIcon, Texture2D>();

        private Texture2D _sheet;
        private float _size, _born, _seed, _dim = 1f;
        private bool _still, _drawn;

        public override Texture mainTexture => _sheet != null ? _sheet : base.mainTexture;

        private static Texture2D Sheet(UiIcon icon)
        {
            if (Sheets.TryGetValue(icon, out Texture2D t) && t != null) return t;
            string f = UiArt.FileName(icon);
            return Sheets[icon] = f == null ? null : Resources.Load<Texture2D>("UI/Items/" + f);
        }

        public static bool Has(UiIcon icon) => Sheet(icon) != null;

        /// <summary>Bày 1 món. Trả null khi món chưa có ảnh xoay (bên gọi dùng icon thường).</summary>
        /// <param name="size">Cỡ như <see cref="Ui.Disc"/>.</param>
        /// <param name="on">Đang khóa / đã nhận: mờ và đứng yên.</param>
        /// <param name="lively">false = cùng hình đẹp nhưng đứng yên (danh sách dài, chỉ món nhận được mới động).</param>
        public static ItemSpin Show(Transform parent, UiIcon icon, float size, Vector2 anchor, Vector2 pos, bool on = true, bool lively = true)
        {
            Texture2D sheet = Sheet(icon);
            if (sheet == null) return null;
            RectTransform rt = Ui.Node(parent, "Item");
            Ui.Place(rt, anchor, pos, new Vector2(size, size));
            var g = rt.gameObject.AddComponent<ItemSpin>();
            g.raycastTarget = false;
            g.color = Color.white;
            g._sheet = sheet;
            g._size = size * 1.24f;
            g._dim = on ? 1f : 0.45f;
            g._still = !on || !lively;
            g._born = Time.unscaledTime;
            g._seed = (int)icon * 2.4f;   // mỗi món 1 nhịp, không cả kệ cùng quay 1 hướng
            return g;
        }

        private void Update()
        {
            if (_still || _drawn && canvasRenderer.cull) return;
            _drawn = true;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_sheet == null) return;
            float t = Mathf.Max(0f, Time.unscaledTime - _born), s = _size;
            Quad(vh, new Vector2(0f, -s * 0.43f), s * 0.92f, s * 0.24f, 0f, new Color(0.35f, 0.2f, 0.08f, 0.42f * _dim), GlowCell);
            if (_still)
            {
                Quad(vh, Vector2.zero, s, s, 0f, new Color(1f, 1f, 1f, _dim), Frames / 2);
                return;
            }
            s *= GemMotion.Grow(t);
            var at = new Vector2(0f, Mathf.Sin(t * 1.3f + _seed) * s * 0.015f);
            float f = (0.5f + 0.5f * Mathf.Sin(t / Swing * Mathf.PI * 2f + _seed)) * (Frames - 1);
            int a = Mathf.Min((int)f, Frames - 2);
            Quad(vh, at, s, s, 0f, Color.white, a);
            Quad(vh, at, s, s, 0f, new Color(1f, 1f, 1f, f - a), a + 1);   // trộn 2 góc kề nhau: quay mượt dù chỉ có 23 góc

            const float Every = 4.2f, Life = 0.7f;   // 1 tia nhỏ, thưa
            float x = t + _seed, k = (x - Mathf.Floor(x / Every) * Every) / Life;
            if (k >= 1f || t < 0.8f) return;
            float n = Mathf.Floor(x / Every), pulse = Mathf.Sin(k * Mathf.PI), r = s * 0.24f * pulse;
            var p = at + new Vector2(-0.20f + 0.14f * Mathf.Sin(n * 2.3f + _seed), 0.20f + 0.10f * Mathf.Cos(n * 3.7f)) * s;
            Quad(vh, p, r * 1.3f, r * 1.3f, k * 30f, new Color(1f, 0.72f, 0.2f, 0.75f * pulse), StarCell);
            Quad(vh, p, r, r, k * 30f, new Color(1f, 1f, 1f, pulse), StarCell);
        }

        private static void Quad(VertexHelper vh, Vector2 at, float w, float h, float deg, Color c, int cell)
        {
            if (c.a <= 0.004f || w <= 0.3f) return;
            float r = deg * Mathf.Deg2Rad, cs = Mathf.Cos(r), sn = Mathf.Sin(r);
            Vector2 x = new Vector2(cs, sn) * (w * 0.5f), y = new Vector2(-sn, cs) * (h * 0.5f);
            const float one = 1f / Cols;
            float u = cell % Cols * one, v = 1f - (cell / Cols + 1) * one;   // ô 0 ở góc trên trái của ảnh
            int b = vh.currentVertCount;
            vh.AddVert(at - x - y, c, new Vector2(u, v));
            vh.AddVert(at - x + y, c, new Vector2(u, v + one));
            vh.AddVert(at + x + y, c, new Vector2(u + one, v + one));
            vh.AddVert(at + x - y, c, new Vector2(u + one, v));
            vh.AddTriangle(b, b + 1, b + 2);
            vh.AddTriangle(b, b + 2, b + 3);
        }
    }
}
