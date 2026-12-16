using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Đi vệ sinh trong vườn (16/12, Dat) — chỉ hình + chạm, luật ở <see cref="ToiletService"/>:
    ///  * góc cát góc trái phía sau (xa chỗ ăn): nền cát viền đá, cái cào gỗ nhỏ; bẩn thì có ụ cát vón + ruồi bay; chạm = cào sạch;
    ///  * bé tỏ ý muốn đi (chưa quen góc cát): góc cát nhấp nháy, chạm góc cát = chỉ bé ra đó;
    ///  * bãi bé bậy trên cỏ: chạm để dọn (lấp lánh sạch); để lâu có ruồi bay vo ve.
    /// </summary>
    public sealed class GardenToilet : MonoBehaviour
    {
        private sealed class MessView
        {
            public ToiletMess Data;
            public Transform Root;
            public readonly List<Transform> Flies = new List<Transform>();
        }

        private static readonly Color Sand = Prim.Hex("#E9D6A8");
        private static readonly Color SandDark = Prim.Hex("#CDB17A");
        private static readonly Color Poo = Prim.Hex("#7A4E2D");

        private ToiletService _toilet;
        private GardenHabits _habits;
        private Transform _corner, _lumps, _hint;
        private readonly List<Transform> _sandFlies = new List<Transform>();
        private readonly List<MessView> _mess = new List<MessView>();
        private int _dirtShown = -1;
        private float _poll, _hintedAt = -999f;

        public bool Paused { get; set; }

        public static GardenToilet Create(Transform parent, ToiletService toilet, GardenHabits habits)
        {
            if (toilet == null) return null;
            var go = new GameObject("GardenToilet");
            go.transform.SetParent(parent, false);
            GardenToilet t = go.AddComponent<GardenToilet>();
            t._toilet = toilet;
            t._habits = habits;
            t.BuildCorner();
            if (habits != null) habits.MessMade += t.OnMess;
            t.Sync();
            return t;
        }

        private void OnDestroy()
        {
            if (_habits != null) _habits.MessMade -= OnMess;
        }

        // ------------------------------------------------------------------ dựng hình

        private void BuildCorner()
        {
            var at = new Vector3(GardenSpots.LitterBox.X, 0f, GardenSpots.LitterBox.Y);
            _corner = Prim.Group(transform, "SandCorner", at);
            Prim.Make(PrimitiveType.Cylinder, _corner, new Vector3(0f, 0.02f, 0f), new Vector3(1.7f, 0.02f, 1.5f), Sand, smoothness: 0.05f);
            Prim.Make(PrimitiveType.Cylinder, _corner, new Vector3(0f, 0.012f, 0f), new Vector3(1.9f, 0.012f, 1.7f), SandDark, smoothness: 0.05f);
            for (int k = 0; k < 12; k++)   // viền đá cuội
            {
                float a = k / 12f * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Cos(a) * 0.95f, 0.05f, Mathf.Sin(a) * 0.85f);
                Prim.Make(PrimitiveType.Sphere, _corner, p, new Vector3(0.2f, 0.1f, 0.16f) * (0.85f + 0.25f * Mathf.Sin(k * 2.7f)), Prim.Hex("#A9A398"), smoothness: 0.2f,
                          rotation: Quaternion.Euler(0f, k * 33f, 0f));
            }
            // cái cào gỗ nhỏ dựng ở mép
            Transform rake = Prim.Group(_corner, "Rake", new Vector3(0.75f, 0f, 0.55f));
            rake.localRotation = Quaternion.Euler(0f, -30f, 18f);
            Prim.Make(PrimitiveType.Cylinder, rake, new Vector3(0f, 0.32f, 0f), new Vector3(0.025f, 0.32f, 0.025f), Prim.Hex("#B9865A"));
            Prim.Make(PrimitiveType.Cube, rake, new Vector3(0f, 0.03f, 0f), new Vector3(0.22f, 0.04f, 0.04f), Prim.Hex("#9A6B42"));
            for (int k = 0; k < 4; k++)
                Prim.Make(PrimitiveType.Cube, rake, new Vector3(-0.08f + k * 0.055f, -0.01f, 0f), new Vector3(0.012f, 0.05f, 0.012f), Prim.Hex("#9A6B42"));
            _lumps = Prim.Group(_corner, "Lumps", Vector3.zero);
            _hint = Prim.Group(_corner, "Hint", new Vector3(0f, 0.04f, 0f));
            Prim.Make(PrimitiveType.Cylinder, _hint, Vector3.zero, new Vector3(1.6f, 0.005f, 1.4f), new Color(1f, 0.95f, 0.6f), smoothness: 0.9f);
            _hint.gameObject.SetActive(false);
            for (int k = 0; k < 3; k++) _sandFlies.Add(Fly(_corner));
            var col = _corner.gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.95f;
            col.center = new Vector3(0f, 0.2f, 0f);
            _corner.gameObject.AddComponent<TapHandle>().Tapped = TapCorner;
        }

        private static Transform Fly(Transform parent)
        {
            Transform f = Prim.Make(PrimitiveType.Sphere, parent, Vector3.up * 0.4f, Vector3.one * 0.025f, Prim.Hex("#1C1C1C"), smoothness: 0.8f).transform;
            Collider c = f.GetComponent<Collider>();
            if (c != null) Destroy(c);
            f.gameObject.SetActive(false);
            return f;
        }

        private void BuildLumps(int dirt)
        {
            for (int i = _lumps.childCount - 1; i >= 0; i--) Destroy(_lumps.GetChild(i).gameObject);
            for (int k = 0; k < Mathf.Min(dirt, 6); k++)   // ụ cát vón (đã lấp)
            {
                float a = k * 2.3f + 0.4f, r = 0.2f + 0.12f * (k % 3);
                Prim.Make(PrimitiveType.Sphere, _lumps, new Vector3(Mathf.Cos(a) * r, 0.04f, Mathf.Sin(a) * r * 0.85f), new Vector3(0.18f, 0.07f, 0.15f), SandDark,
                          smoothness: 0.05f);
            }
        }

        private MessView BuildMess(ToiletMess m)
        {
            var mv = new MessView { Data = m };
            mv.Root = Prim.Group(transform, "Mess", new Vector3(m.X, 0f, m.Y));
            mv.Root.localRotation = Quaternion.Euler(0f, (m.X * 37f + m.Y * 53f) % 360f, 0f);
            for (int k = 0; k < 3; k++)   // ụ xoắn nhỏ
                Prim.Make(PrimitiveType.Sphere, mv.Root, new Vector3(0f, 0.03f + k * 0.035f, 0f), new Vector3(0.13f - k * 0.035f, 0.05f, 0.13f - k * 0.035f), Poo,
                          smoothness: 0.35f);
            for (int k = 0; k < 2; k++) mv.Flies.Add(Fly(mv.Root));
            var col = mv.Root.gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.35f;
            col.center = new Vector3(0f, 0.15f, 0f);
            mv.Root.gameObject.AddComponent<TapHandle>().Tapped = () => TapMess(mv);
            mv.Root.gameObject.AddComponent<PopIn>();
            return mv;
        }

        // ------------------------------------------------------------------ cập nhật

        private void OnMess(ToiletMess m)
        {
            _mess.Add(BuildMess(m));
            if (_toilet.MessCount <= 2 && _toilet.Learned < 0.5f)
                GardenUi.Toast("Bé đi bậy trên cỏ rồi, chạm để dọn. Lần sau bé tỏ ý muốn đi thì chạm góc cát để chỉ bé nhé", 4f);
        }

        /// <summary>Đọc lại từ dữ liệu: bãi trên cỏ (mở lại vườn vẫn còn), ụ cát vón ở góc cát.</summary>
        private void Sync()
        {
            ToiletData d = _toilet.Data;
            if (d == null) return;
            for (int i = _mess.Count - 1; i >= 0; i--)
                if (!d.Mess.Contains(_mess[i].Data))
                {
                    Destroy(_mess[i].Root.gameObject);
                    _mess.RemoveAt(i);
                }
            foreach (ToiletMess m in d.Mess)
            {
                bool shown = false;
                foreach (MessView mv in _mess) shown |= mv.Data == m;
                if (!shown) _mess.Add(BuildMess(m));
            }
            if (d.Dirt != _dirtShown)
            {
                _dirtShown = d.Dirt;
                BuildLumps(d.Dirt);
            }
        }

        private void Update()
        {
            if (Paused || _toilet == null) return;
            float dt = Time.deltaTime, t = Time.time;
            _poll -= dt;
            if (_poll <= 0f)
            {
                _poll = 2f;
                _toilet.Update();   // vệt bậy để lâu: bé bẩn dần, kém vui (không ốm)
                Sync();
            }
            bool signal = _habits != null && _habits.ToiletSignal && _toilet.Learned < 1f;
            _hint.gameObject.SetActive(signal);
            if (signal)
            {
                _hint.localScale = Vector3.one * (0.92f + 0.08f * Mathf.Sin(t * 5f));
                if (t - _hintedAt > 60f && _toilet.Learned < 0.6f)
                {
                    _hintedAt = t;
                    GardenUi.Toast("Bé muốn đi vệ sinh: chạm góc cát để chỉ bé ra đó", 3f);
                }
            }
            bool dirty = _toilet.SandDirty;
            for (int k = 0; k < _sandFlies.Count; k++) Buzz(_sandFlies[k], dirty, t, k);
            foreach (MessView mv in _mess)
            {
                bool flies = _toilet.Flies(mv.Data);
                for (int k = 0; k < mv.Flies.Count; k++) Buzz(mv.Flies[k], flies, t, k + 5);
            }
        }

        /// <summary>Ruồi bay vòng vo ve trên chỗ bẩn.</summary>
        private static void Buzz(Transform f, bool on, float t, int k)
        {
            if (f.gameObject.activeSelf != on) f.gameObject.SetActive(on);
            if (!on) return;
            float a = t * (3.1f + k * 0.7f) + k * 2.1f;
            f.localPosition = new Vector3(Mathf.Cos(a) * 0.22f, 0.28f + 0.08f * Mathf.Sin(t * 7f + k), Mathf.Sin(a * 1.3f) * 0.18f);
        }

        // ------------------------------------------------------------------ chạm

        private void TapCorner()
        {
            if (Paused) return;
            TapBounce.Play(_corner);
            if (_habits != null && _habits.ToiletSignal)   // bé đang muốn đi: chỉ bé ra góc cát
            {
                _toilet.Guide();
                Sfx.Play(SoundId.UiTap, 0.4f);
                GardenUi.Toast("Bé chạy ra góc cát rồi", 2f);
                return;
            }
            if (_toilet.Rake())
            {
                Sfx.PlayVaried(SoundId.Rake, 0.5f);
                Sync();
                GardenUi.Toast("Đã cào sạch góc cát", 2f);
                return;
            }
            float learned = _toilet.Learned;
            GardenUi.Toast(learned >= 1f ? "Góc cát sạch sẽ, bé đã quen tự ra đây đi vệ sinh" :
                           "Góc cát sạch sẽ · bé đang tập ra đây đi vệ sinh (" + Mathf.RoundToInt(learned * 100f) + "%)", 2.5f);
        }

        private void TapMess(MessView mv)
        {
            if (Paused) return;
            ToiletData d = _toilet.Data;
            int i = d != null ? d.Mess.IndexOf(mv.Data) : -1;
            if (i < 0 || !_toilet.Clean(i)) return;
            Sfx.Play(SoundId.Pop, 0.4f, 1.2f);
            Vector3 p = mv.Root.position;
            FlyingFruit.Launch(transform, p + Vector3.up * 0.1f, p + Vector3.up * 0.7f, new Color(1f, 0.97f, 0.8f), 0f);
            Destroy(mv.Root.gameObject);
            _mess.Remove(mv);
        }
    }
}
