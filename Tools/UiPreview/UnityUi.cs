using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

// uGUI thu gọn CÓ TÍNH BỐ CỤC THẬT (khác stub của UnityCompileCheck): cây RectTransform, anchor / pivot / offset như Unity, vòng đời
// Awake → OnEnable → Start → Update để chạy hoạt cảnh UI. Chỉ đủ cho UiKit + TowerMap + DuelHud chạy ngoài Unity rồi ghi ra ảnh.
namespace UnityEngine
{
    public class Object
    {
        private static int _next;
        private readonly int _id = ++_next;
        internal bool Dead;
        public virtual string name { get; set; } = "";
        public int GetInstanceID() => _id;

        public static void Destroy(Object o) => Kill(o);
        public static void Destroy(Object o, float t) => Kill(o);
        public static void DestroyImmediate(Object o) => Kill(o);
        public static void DontDestroyOnLoad(Object o) { }

        /// <summary>Nhân bản cả cây vật (lưới / vật liệu dùng chung như Unity); chỉ chép các phần dựng hình.</summary>
        public static T Instantiate<T>(T src, Transform parent = null, bool worldStays = false) where T : Object
        {
            if (src is Mesh m) return (T)(object)m.Copy();
            if (src is Material mat) return (T)(object)new Material(mat);
            if (!(src is GameObject g)) throw new NotSupportedException("Instantiate " + typeof(T).Name);
            GameObject c = Clone(g);
            c.name = g.name + "(Clone)";
            if (!(parent is null)) c.transform.SetParent(parent, worldStays);
            return (T)(object)c;
        }

        private static GameObject Clone(GameObject g)
        {
            var c = new GameObject(g.name) { layer = g.layer, tag = g.tag };
            c.transform.localPosition = g.transform.localPosition;
            c.transform.localRotation = g.transform.localRotation;
            c.transform.localScale = g.transform.localScale;
            foreach (Component p in g.Parts)
                if (p is MeshFilter f) c.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
                else if (p is MeshRenderer r)
                {
                    MeshRenderer n = c.AddComponent<MeshRenderer>();
                    n.sharedMaterials = (Material[])r.sharedMaterials.Clone();
                    n.shadowCastingMode = r.shadowCastingMode;
                    n.receiveShadows = r.receiveShadows;
                    n.enabled = r.enabled;
                }
            foreach (Transform k in g.transform.Kids) Clone(k.gameObject).transform.SetParent(c.transform, false);
            return c;
        }
        public static T FindAnyObjectByType<T>() where T : Object => null;
        public static T[] FindObjectsByType<T>(FindObjectsSortMode sort) where T : Object
        {
            var l = new List<T>();
            foreach (GameObject g in GameObject.Roots) l.AddRange(g.GetComponentsInChildren<T>(false));
            return l.ToArray();
        }

        private static void Kill(Object o)
        {
            if (o is null) return;
            if (o is GameObject g)
            {
                g.Kill();
                return;
            }
            o.Dead = true;
            if (o is Component c && !(o is Transform) && !(c.gameObject is null)) c.gameObject.Drop(c);
        }

        public static bool operator ==(Object a, Object b)
        {
            bool na = a is null || a.Dead, nb = b is null || b.Dead;
            return na || nb ? na && nb : ReferenceEquals(a, b);
        }

        public static bool operator !=(Object a, Object b) => !(a == b);
        public static implicit operator bool(Object o) => !(o is null) && !o.Dead;
    }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() => gameObject.GetComponent<T>();
        public T[] GetComponentsInChildren<T>() => gameObject.GetComponentsInChildren<T>(false);
        public T[] GetComponentsInChildren<T>(bool inactive) => gameObject.GetComponentsInChildren<T>(inactive);
        public T GetComponentInChildren<T>(bool inactive = false) where T : class { T[] all = gameObject.GetComponentsInChildren<T>(inactive); return all.Length > 0 ? all[0] : null; }
        public void GetComponentsInChildren<T>(bool inactive, List<T> into)
        {
            into.Clear();
            into.AddRange(gameObject.GetComponentsInChildren<T>(inactive));
        }
    }

    public class Behaviour : Component { public bool enabled { get; set; } = true; }

    public class MonoBehaviour : Behaviour
    {
        internal bool RanStart, Enabled, Woke;

        internal void Call(string method)
        {
            for (Type t = GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
            {
                MethodInfo m = t.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                if (m == null) continue;
                try { m.Invoke(this, null); }
                catch (TargetInvocationException e) { throw new Exception(GetType().Name + "." + method + ": " + e.InnerException, e.InnerException); }
                return;
            }
        }

        /// <summary>Việc chạy ngầm nhiều khung hình: ngoài Unity không chạy.</summary>
        public object StartCoroutine(System.Collections.IEnumerator routine) => null;

        /// <summary>1 khung hình: Start (lần đầu) → Update → LateUpdate.</summary>
        internal void Tick()
        {
            if (!RanStart) { RanStart = true; Call("Start"); }
            Call("Update");
            Call("LateUpdate");
        }

        internal void Sync()
        {
            if (!gameObject.activeInHierarchy) { if (Enabled) { Enabled = false; Call("OnDisable"); } return; }
            if (!Woke) { Woke = true; Call("Awake"); }
            if (enabled && !Enabled) { Enabled = true; Call("OnEnable"); }
            else if (!enabled && Enabled) { Enabled = false; Call("OnDisable"); }
        }
    }

    public sealed class GameObject : Object
    {
        internal static readonly List<GameObject> Roots = new List<GameObject>();
        internal readonly List<Component> Parts = new List<Component>();
        private bool _active = true;
        public Transform transform { get; private set; }
        public int layer { get; set; }
        public string tag { get; set; }
        public bool activeSelf => _active;
        public bool activeInHierarchy { get { for (Transform t = transform; !(t is null); t = t.parent) if (!t.gameObject._active) return false; return true; } }

        public GameObject(string name, params Type[] components)
        {
            this.name = name;
            transform = components.Contains(typeof(RectTransform)) ? new RectTransform() : new Transform();
            transform.gameObject = this;
            transform.name = name;
            Roots.Add(this);
        }

        public void SetActive(bool v)
        {
            if (_active == v) return;
            _active = v;
            SyncAll();
        }

        internal void SyncAll()
        {
            foreach (Component c in Parts.ToArray()) if (c is MonoBehaviour m) m.Sync();
            foreach (Transform t in transform.Kids.ToArray()) t.gameObject.SyncAll();
        }

        public T AddComponent<T>() where T : Component, new()
        {
            var c = new T { gameObject = this, name = name };
            if (c is UI.Graphic || c is Canvas) EnsureRect();
            Parts.Add(c);
            if (c is MonoBehaviour m) m.Sync();
            return c;
        }

        private void EnsureRect()
        {
            if (transform is RectTransform) return;
            var r = new RectTransform { gameObject = this, name = name };
            Transform p = transform.parent;
            foreach (Transform k in transform.Kids.ToArray()) k.SetParent(r, false);
            transform.SetParent(null, false);
            transform = r;
            if (!(p is null)) r.SetParent(p, false);
        }

        public T GetComponent<T>()
        {
            if (transform is T t) return t;
            foreach (Component c in Parts) if (c is T x) return x;
            return default;
        }

        public T[] GetComponentsInChildren<T>(bool inactive)
        {
            var l = new List<T>();
            Walk(this);
            return l.ToArray();
            void Walk(GameObject g)
            {
                if (!inactive && !g._active) return;
                if (g.transform is T tr) l.Add(tr);
                foreach (Component c in g.Parts) if (c is T x) l.Add(x);
                foreach (Transform k in g.transform.Kids) Walk(k.gameObject);
            }
        }

        internal void Drop(Component c) => Parts.Remove(c);

        internal void Kill()
        {
            foreach (Transform k in transform.Kids.ToArray()) k.gameObject.Kill();
            foreach (Component c in Parts.ToArray()) if (c is MonoBehaviour m && m.Woke) m.Call("OnDestroy");
            foreach (Component c in Parts) c.Dead = true;
            Dead = true;
            transform.Dead = true;
            transform.SetParent(null, false);
            Roots.Remove(this);
        }

        public static GameObject CreatePrimitive(PrimitiveType type)
        {
            var g = new GameObject(type.ToString());
            g.AddComponent<MeshFilter>().sharedMesh = Shapes.Of(type);
            g.AddComponent<MeshRenderer>();
            g.AddComponent<Collider>();
            return g;
        }
    }

    public enum Space { World, Self }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }

    public class Transform : Component, System.Collections.IEnumerable
    {
        internal readonly List<Transform> Kids = new List<Transform>();
        private Transform _parent;
        public System.Collections.IEnumerator GetEnumerator() => Kids.ToArray().GetEnumerator();
        public new Transform transform => this;
        public Transform parent { get => _parent; set => SetParent(value, true); }
        public int childCount => Kids.Count;
        public Transform GetChild(int i) => Kids[i];
        public Vector3 localPosition { get; set; }
        public Quaternion localRotation { get; set; } = Quaternion.identity;
        public Vector3 localScale { get; set; } = Vector3.one;
        public Vector3 localEulerAngles { get => new Vector3(0f, 0f, localRotation.Z); set => localRotation = Quaternion.Euler(value.x, value.y, value.z); }

        /// <summary>Ma trận chỗ này → thế giới (hàng dọc: p' = M p).</summary>
        internal Mat34 World
        {
            get
            {
                Mat34 m = Mat34.TRS(localPosition, localRotation, localScale);
                return _parent is null ? m : _parent.World * m;
            }
        }

        public Vector3 position
        {
            get => _parent is null ? localPosition : _parent.World.Point(localPosition);
            set => localPosition = _parent is null ? value : _parent.World.Inverse().Point(value);
        }

        public Quaternion rotation
        {
            get => _parent is null ? localRotation : _parent.rotation * localRotation;
            set => localRotation = _parent is null ? value : Quaternion.Inverse(_parent.rotation) * value;
        }

        public Vector3 lossyScale => _parent is null ? localScale : Vector3.Scale(_parent.lossyScale, localScale);
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public Matrix4x4 localToWorldMatrix => new Matrix4x4 { M = World };
        public Matrix4x4 worldToLocalMatrix => new Matrix4x4 { M = World.Inverse() };
        public Vector3 TransformDirection(Vector3 v) => rotation * v;
        public Vector3 InverseTransformDirection(Vector3 v) => Quaternion.Inverse(rotation) * v;
        public Vector3 TransformVector(Vector3 v) => World.Dir(v);
        public void Rotate(float x, float y, float z, Space s = Space.Self) => Rotate(new Vector3(x, y, z), s);
        public void Rotate(Vector3 euler, Space s = Space.Self)
        {
            Quaternion q = Quaternion.Euler(euler.x, euler.y, euler.z);
            if (s == Space.Self) localRotation = localRotation * q;
            else rotation = q * rotation;
        }
        public void Rotate(Vector3 axis, float deg, Space s = Space.Self)
        {
            Quaternion q = Quaternion.AngleAxis(deg, axis);
            if (s == Space.Self) localRotation = localRotation * q;
            else rotation = q * rotation;
        }
        public Vector3 eulerAngles { get => localEulerAngles; set => rotation = Quaternion.Euler(value.x, value.y, value.z); }
        public Transform root => _parent is null ? this : _parent.root;
        public Vector3 TransformPoint(Vector3 p) => World.Point(p);
        public Vector3 InverseTransformPoint(Vector3 p) => World.Inverse().Point(p);
        public Vector3 InverseTransformVector(Vector3 v) => InverseTransformPoint(position + v);
        public void SetPositionAndRotation(Vector3 p, Quaternion r)
        {
            position = p;
            rotation = r;
        }

        public void SetParent(Transform p, bool keep)
        {
            keep &= !(this is RectTransform);   // đồ 3D: đổi cha mà giữ nguyên chỗ trong thế giới (như Unity)
            Vector3 at = keep ? position : default, size = keep ? lossyScale : default;
            Quaternion turn = keep ? rotation : default;
            _parent?.Kids.Remove(this);
            _parent = p;
            if (keep)
            {
                position = at;
                rotation = turn;
                Vector3 k = p is null ? Vector3.one : p.lossyScale;
                localScale = new Vector3(size.x / (k.x == 0f ? 1f : k.x), size.y / (k.y == 0f ? 1f : k.y), size.z / (k.z == 0f ? 1f : k.z));
            }
            if (!(p is null))
            {
                p.Kids.Add(this);
                GameObject.Roots.Remove(gameObject);
            }
            else if (!(gameObject is null) && !gameObject.Dead && !GameObject.Roots.Contains(gameObject)) GameObject.Roots.Add(gameObject);
            if (!(gameObject is null) && !gameObject.Dead) gameObject.SyncAll();
        }

        public void SetAsLastSibling() => SetSiblingIndex(int.MaxValue);
        public void SetAsFirstSibling() => SetSiblingIndex(0);
        public int GetSiblingIndex() => _parent is null ? 0 : _parent.Kids.IndexOf(this);
        public void SetSiblingIndex(int i)
        {
            if (_parent is null) return;
            _parent.Kids.Remove(this);
            _parent.Kids.Insert(Math.Max(0, Math.Min(i, _parent.Kids.Count)), this);
        }

        public Transform Find(string n)
        {
            foreach (Transform k in Kids) if (k.gameObject.name == n) return k;
            return null;
        }
    }

    public sealed class RectTransform : Transform
    {
        /// <summary>Trong canvas phủ màn: chỗ của tâm xoay tính bằng điểm ảnh màn hình (Unity thật cũng vậy).</summary>
        public new Vector3 position
        {
            get
            {
                Vector2 at = Vector2.zero;
                for (RectTransform t = this; ; t = (RectTransform)t.parent)
                {
                    if (!(t.parent is RectTransform)) { at += new Vector2(Screen.CanvasW * t.pivot.x, Screen.CanvasH * t.pivot.y); break; }
                    at += t.PivotInParent();
                    at = new Vector2(at.x * t.parent.localScale.x, at.y * t.parent.localScale.y);
                }
                return new Vector3(at.x * Screen.width / Screen.CanvasW, at.y * Screen.height / Screen.CanvasH, 0f);
            }
            set
            {
                Vector3 now = position;
                float kx = Screen.width / Screen.CanvasW, ky = Screen.height / Screen.CanvasH;
                for (Transform t = parent; t is RectTransform && t.parent is RectTransform; t = t.parent)
                {
                    kx *= t.localScale.x;
                    ky *= t.localScale.y;
                }
                anchoredPosition += new Vector2((value.x - now.x) / kx, (value.y - now.y) / ky);
            }
        }

        public Vector2 anchorMin { get; set; } = new Vector2(0.5f, 0.5f);
        public Vector2 anchorMax { get; set; } = new Vector2(0.5f, 0.5f);
        public Vector2 pivot { get; set; } = new Vector2(0.5f, 0.5f);
        public Vector2 anchoredPosition { get; set; }
        public Vector2 sizeDelta { get; set; } = new Vector2(100f, 100f);

        public Vector2 offsetMin
        {
            get => anchoredPosition - Mul(sizeDelta, pivot);
            set
            {
                Vector2 o = value - (anchoredPosition - Mul(sizeDelta, pivot));
                sizeDelta -= o;
                anchoredPosition += Mul(o, Vector2.one - pivot);
            }
        }

        public Vector2 offsetMax
        {
            get => anchoredPosition + Mul(sizeDelta, Vector2.one - pivot);
            set
            {
                Vector2 o = value - (anchoredPosition + Mul(sizeDelta, Vector2.one - pivot));
                sizeDelta += o;
                anchoredPosition += Mul(o, pivot);
            }
        }

        private static Vector2 Mul(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);

        /// <summary>Khung của chính nó, gốc ở pivot (như Unity). Gốc canvas = cỡ màn hình.</summary>
        public Rect rect
        {
            get
            {
                if (!(parent is RectTransform p)) return new Rect(-Screen.CanvasW * pivot.x, -Screen.CanvasH * pivot.y, Screen.CanvasW, Screen.CanvasH);
                Rect r = p.rect;
                float w = r.width * (anchorMax.x - anchorMin.x) + sizeDelta.x, h = r.height * (anchorMax.y - anchorMin.y) + sizeDelta.y;
                return new Rect(-w * pivot.x, -h * pivot.y, w, h);
            }
        }

        /// <summary>Chỗ của pivot trong khung cha.</summary>
        internal Vector2 PivotInParent()
        {
            if (!(parent is RectTransform p)) return new Vector2(Screen.CanvasW * 0.5f, Screen.CanvasH * 0.5f);
            Rect r = p.rect;
            float ax = r.x + r.width * anchorMin.x, ay = r.y + r.height * anchorMin.y;
            float bx = r.x + r.width * anchorMax.x, by = r.y + r.height * anchorMax.y;
            return new Vector2(ax + (bx - ax) * pivot.x + anchoredPosition.x, ay + (by - ay) * pivot.y + anchoredPosition.y);
        }
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float magnitude => MathF.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public void Normalize() => this = normalized;
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 zero => default;
        public static Vector2 one => new Vector2(1f, 1f);
        public static Vector2 right => new Vector2(1f, 0f);
        public static Vector2 operator *(float d, Vector2 a) => a * d;
        public static implicit operator Vector4(Vector2 v) => new Vector4(v.x, v.y, 0f, 0f);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator *(Vector2 a, float d) => new Vector2(a.x * d, a.y * d);
        public static Vector2 operator /(Vector2 a, float d) => new Vector2(a.x / d, a.y / d);
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => LerpUnclamped(a, b, Mathf.Clamp01(t));
        public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, float t) => a + (b - a) * t;
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0f);
    }




    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public float xMin => x;
        public float yMin => y;
        public float xMax => x + width;
        public float yMax => y + height;
        public Vector2 size => new Vector2(width, height);
        public bool Contains(Vector2 p) => p.x >= x && p.x <= xMax && p.y >= y && p.y <= yMax;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color black => new Color(0f, 0f, 0f);
        public static Color magenta => new Color(1f, 0f, 1f);
        public static Color clear => default;
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
        public static Color operator *(Color c, float d) => new Color(c.r * d, c.g * d, c.b * d, c.a * d);
        public static Color operator *(Color x, Color y) => new Color(x.r * y.r, x.g * y.g, x.b * y.b, x.a * y.a);
        public static Color operator +(Color x, Color y) => new Color(x.r + y.r, x.g + y.g, x.b + y.b, x.a + y.a);
        public Color gamma => new Color(G(r), G(g), G(b), a);
        public Color linear => new Color(L(r), L(g), L(b), a);
        private static float G(float v) => v <= 0.0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1f / 2.4f) - 0.055f;
        private static float L(float v) => v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f);
        public static Color HSVToRGB(float h, float s, float v)
        {
            float F(float n) { float k = (n + h * 6f) % 6f; return v - v * s * MathF.Max(0f, MathF.Min(MathF.Min(k, 4f - k), 1f)); }
            return new Color(F(5f), F(3f), F(1f));
        }
        public static implicit operator Color32(Color c) => new Color32(B(c.r), B(c.g), B(c.b), B(c.a));
        private static byte B(float v) => (byte)MathF.Round(Mathf.Clamp01(v) * 255f);
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
    }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string s, out Color c)
        {
            c = Color.magenta;
            if (string.IsNullOrEmpty(s) || s[0] != '#' || (s.Length != 7 && s.Length != 9)) return false;
            uint v = Convert.ToUInt32(s.Substring(1), 16);
            if (s.Length == 7) v = (v << 8) | 0xFF;
            c = new Color((v >> 24) / 255f, ((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f);
            return true;
        }
    }

    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI;
        public static float Sin(float f) => MathF.Sin(f);
        public static float Cos(float f) => MathF.Cos(f);
        public static float Tan(float f) => MathF.Tan(f);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float Asin(float f) => MathF.Asin(f);
        public static float Acos(float f) => MathF.Acos(f);
        public static float Atan(float f) => MathF.Atan(f);
        public static float Log(float f) => MathF.Log(f);
        public static float Sqrt(float f) => MathF.Sqrt(f);
        public static float Abs(float f) => MathF.Abs(f);
        public static int Abs(int f) => Math.Abs(f);
        public static float Sign(float f) => f >= 0f ? 1f : -1f;
        public static float Exp(float f) => MathF.Exp(f);
        public static float Pow(float f, float p) => MathF.Pow(f, p);
        public static float Floor(float f) => MathF.Floor(f);
        public static float Ceil(float f) => MathF.Ceiling(f);
        public static float Round(float f) => MathF.Round(f);
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Max(params float[] v) { float m = v[0]; foreach (float x in v) if (x > m) m = x; return m; }
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float LerpAngle(float a, float b, float t)
        {
            float d = Repeat(b - a, 360f);
            if (d > 180f) d -= 360f;
            return a + d * Clamp01(t);
        }
        public static float InverseLerp(float a, float b, float v) => a == b ? 0f : Clamp01((v - a) / (b - a));
        public static float MoveTowards(float c, float t, float d) => MathF.Abs(t - c) <= d ? t : c + MathF.Sign(t - c) * d;
        public static int RoundToInt(float f) => (int)MathF.Round(f);
        public static int FloorToInt(float f) => (int)MathF.Floor(f);
        public static int CeilToInt(float f) => (int)MathF.Ceiling(f);
        public static float DeltaAngle(float a, float b)
        {
            float d = Repeat(b - a, 360f);
            return d > 180f ? d - 360f : d;
        }

        public static float Repeat(float t, float l) => Clamp(t - MathF.Floor(t / l) * l, 0f, l);
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3f - 2f * t); return a + (b - a) * t; }
        public static bool Approximately(float a, float b) => MathF.Abs(a - b) < 1e-5f;
        public static float PingPong(float t, float l) { t = Repeat(t, l * 2f); return l - MathF.Abs(t - l); }
        public static float SmoothDamp(float current, float target, ref float vel, float smooth, float maxSpeed, float dt)
        {
            smooth = MathF.Max(0.0001f, smooth);
            float o = 2f / smooth, x = o * dt, exp = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x), change = current - target, goal = target, max = maxSpeed * smooth;
            change = Clamp(change, -max, max);
            target = current - change;
            float temp = (vel + o * change) * dt;
            vel = (vel - o * temp) * exp;
            float r = target + (change + temp) * exp;
            if (goal - current > 0f == r > goal) { r = goal; vel = (r - goal) / dt; }
            return r;
        }
    }

    public static class Random
    {
        private static System.Random _r = new System.Random(7);
        public static void InitState(int seed) => _r = new System.Random(seed);
        public static float value => (float)_r.NextDouble();
        public static Vector2 insideUnitCircle { get { float a = value * 2f * MathF.PI, r = MathF.Sqrt(value); return new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r); } }
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => b <= a ? a : _r.Next(a, b);
        public static Vector3 onUnitSphere { get { float z = value * 2f - 1f, t = value * 2f * MathF.PI, r = MathF.Sqrt(1f - z * z); return new Vector3(MathF.Cos(t) * r, MathF.Sin(t) * r, z); } }
        public static Vector3 insideUnitSphere => onUnitSphere * MathF.Pow(value, 1f / 3f);
        public static Quaternion rotation => Quaternion.Euler(value * 360f, value * 360f, value * 360f);
    }

    public static class Time
    {
        public static float deltaTime = 1f / 60f, unscaledDeltaTime = 1f / 60f, time, unscaledTime, timeScale = 1f;
        public static double unscaledTimeAsDouble => unscaledTime;
    }

    public static class Debug
    {
        public static void Log(object m) => Console.WriteLine(m);
        public static void LogWarning(object m) => Console.WriteLine("WARN " + m);
        public static void LogError(object m) => Console.WriteLine("ERR " + m);
    }

    public static class Screen
    {
        public static int width = 1080, height = 1920;
        public static float dpi => 400f;
        public static ScreenOrientation orientation;
        public static Rect safeArea = new Rect(0f, 0f, 1080f, 1920f);

        /// <summary>Cỡ canvas theo khung 1080 × 1920 (UiAspect: màn dài giữ chiều ngang, máy tính bảng giữ chiều cao).</summary>
        internal static float Scale => width / (float)height > 0.6f ? height / 1920f : width / 1080f;
        internal static float CanvasW => width / Scale;
        internal static float CanvasH => height / Scale;

        public static void Set(int w, int h, int top = 0, int bottom = 0)
        {
            width = w;
            height = h;
            safeArea = new Rect(0f, bottom, w, h - top - bottom);
        }
    }

    public enum ScreenOrientation { Portrait = 1 }
    public static class Application { public static bool isMobilePlatform => false; }
    public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }
    public struct Touch
    {
        public Vector2 position { get; set; }
        public TouchPhase phase { get; set; }
    }

    public static class Input
    {
        public static int touchCount => 0;
        public static bool GetMouseButton(int b) => false;
        public static bool GetMouseButtonDown(int b) => false;
        public static bool GetMouseButtonUp(int b) => false;
        public static Touch GetTouch(int i) => default;
        public static Vector3 mousePosition => default;
        public static Vector2 mouseScrollDelta => default;
        public static bool GetKeyDown(KeyCode k) => false;
    }

    public enum KeyCode { None, Return, KeypadEnter, Escape }

    public sealed class TouchScreenKeyboard
    {
        public enum Status { Visible, Done, Canceled, LostFocus }
        public Status status => Status.Visible;
    }

    public class Texture : Object
    {
        public int width { get; internal set; }
        public int height { get; internal set; }
        public int anisoLevel { get; set; }
        public TextureWrapMode wrapMode { get; set; }
        public FilterMode filterMode { get; set; }
    }

    public sealed class Texture2D : Texture
    {
        internal Color32[] Pixels;

        /// <summary>Ảnh số liệu (vân, nhiễu): không giải mã sRGB lúc đọc.</summary>
        internal readonly bool Linear;
        public Texture2D(int w, int h, TextureFormat f, bool mip, bool linear = false) { width = w; height = h; Linear = linear; }
        public void SetPixels32(Color32[] p) => Pixels = p;
        public void Apply() { }
        public void Apply(bool mip, bool readOnly) { }
    }

    public enum TextureFormat { Alpha8 = 1, RGBA32 = 4 }
    public enum TextureWrapMode { Repeat = 0, Clamp = 1 }
    public enum FilterMode { Point = 0, Bilinear = 1, Trilinear = 2 }
    public enum SpriteMeshType { FullRect = 0, Tight = 1 }

    public sealed class Sprite : Object
    {
        internal Texture2D Tex;
        internal Vector4 Border;
        public Texture2D texture => Tex;

        public static Sprite Create(Texture2D t, Rect rect, Vector2 pivot, float ppu, uint extrude, SpriteMeshType type, Vector4 border) =>
            new Sprite { Tex = t, Border = border };
        public static Sprite Create(Texture2D t, Rect rect, Vector2 pivot) => new Sprite { Tex = t };
    }

    public sealed class Font : Object { }

    public static class Resources
    {
        /// <summary>Nơi khác cắm vào để nạp model / ảnh thật (Tools/GardenShot); không có thì coi như thiếu file.</summary>
        internal static Func<string, Type, Object> Loader;
        public static T Load<T>(string path) where T : Object => typeof(T) == typeof(Font) ? (T)(object)new Font { name = path } : (T)Loader?.Invoke(path, typeof(T));
        public static T GetBuiltinResource<T>(string path) where T : Object => null;
        public static void UnloadAsset(Object o) { }
    }

    public class Collider : Component
    {
        public bool enabled { get; set; } = true;
        public bool isTrigger { get; set; }

        public T GetComponentInParent<T>() where T : class
        {
            for (Transform t = transform; !(t is null); t = t.parent)
                if (t.gameObject.GetComponent<T>() is T found) return found;
            return null;
        }
    }

    // ---- canvas
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public sealed class Canvas : Behaviour
    {
        public RenderMode renderMode { get; set; }
        public int sortingOrder { get; set; }
        public float scaleFactor { get; set; } = 1f;
        public bool overrideSorting { get; set; }
    }
    public sealed class CanvasGroup : Behaviour { public float alpha { get; set; } = 1f; public bool blocksRaycasts { get; set; } = true; public bool interactable { get; set; } = true; }
    public static class RectTransformUtility
    {
        public static Vector2 WorldToScreenPoint(Camera c, Vector3 p) => new Vector2(p.x, p.y);
        /// <summary>Điểm màn hình (gốc dưới trái) có nằm trong khung không. Bỏ qua góc xoay (nút không xoay).</summary>
        public static bool RectangleContainsScreenPoint(RectTransform r, Vector2 p, Camera c)
        {
            Vector2 at = Vector2.zero, k = Vector2.one;   // chỗ của điểm đang xét trong khung r: đi ngược từ r lên gốc canvas
            for (RectTransform t = r; ; t = (RectTransform)t.parent)
            {
                k = new Vector2(k.x * t.localScale.x, k.y * t.localScale.y);
                at = new Vector2(at.x * t.localScale.x, at.y * t.localScale.y);
                if (!(t.parent is RectTransform)) { at += new Vector2(Screen.CanvasW * t.pivot.x, Screen.CanvasH * t.pivot.y); break; }
                at += t.PivotInParent();
            }
            float x = p.x * Screen.CanvasW / Screen.width - at.x, y = p.y * Screen.CanvasH / Screen.height - at.y;
            Rect box = r.rect;
            return x >= box.x * k.x && x <= (box.x + box.width) * k.x && y >= box.y * k.y && y <= (box.y + box.height) * k.y;
        }
    }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
}

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public delegate void UnityAction<T0>(T0 a);
    public class UnityEvent
    {
        private readonly List<UnityAction> _l = new List<UnityAction>();
        public void AddListener(UnityAction a) => _l.Add(a);
        public void Invoke() { foreach (UnityAction a in _l.ToArray()) a(); }
    }
    public class UnityEvent<T0>
    {
        private readonly List<UnityAction<T0>> _l = new List<UnityAction<T0>>();
        public void AddListener(UnityAction<T0> a) => _l.Add(a);
    }
}

namespace UnityEngine.EventSystems
{
    public sealed class EventSystem : Behaviour
    {
        public static EventSystem current => null;
        public void RaycastAll(PointerEventData e, List<RaycastResult> r) { }
    }
    public struct RaycastResult { public GameObject gameObject { get; set; } }
    public interface IEventSystemHandler { }
    public interface IPointerDownHandler : IEventSystemHandler { void OnPointerDown(PointerEventData e); }
    public interface IPointerUpHandler : IEventSystemHandler { void OnPointerUp(PointerEventData e); }
    public interface IPointerExitHandler : IEventSystemHandler { void OnPointerExit(PointerEventData e); }
    public interface IDragHandler : IEventSystemHandler { void OnDrag(PointerEventData e); }
    public interface IEndDragHandler : IEventSystemHandler { void OnEndDrag(PointerEventData e); }
    public class PointerEventData { public PointerEventData(EventSystem e) { } public Vector2 position { get; set; } public Vector2 delta { get; set; } public int pointerId { get; set; } }
    public sealed class StandaloneInputModule : Behaviour { }
}

namespace UnityEngine.UI
{
    using UnityEngine.Events;

    /// <summary>Lưới UI tự dựng (nét sáng, vệt ngón tay).</summary>
    public struct UIVertex
    {
        public Vector3 position;
        public Color32 color;
        public Vector4 uv0;
    }

    public sealed class VertexHelper
    {
        internal readonly List<UIVertex> V = new List<UIVertex>();
        internal readonly List<int> I = new List<int>();
        public int currentVertCount => V.Count;
        public void Clear() { V.Clear(); I.Clear(); }
        public void AddVert(Vector3 position, Color32 color, Vector4 uv0) => V.Add(new UIVertex { position = position, color = color, uv0 = uv0 });
        public void AddTriangle(int a, int b, int c) { I.Add(a); I.Add(b); I.Add(c); }
    }

    public class CanvasRenderer : Component { public bool cull; }

    public class Graphic : Behaviour
    {
        public Color color { get; set; } = Color.white;
        public bool raycastTarget { get; set; } = true;
        public RectTransform rectTransform => (RectTransform)transform;
        public virtual Texture mainTexture => null;
        public CanvasRenderer canvasRenderer { get; } = new CanvasRenderer();
        public void SetVerticesDirty() { }
        protected virtual void OnPopulateMesh(VertexHelper vh) { }
        internal VertexHelper Populate() { var vh = new VertexHelper(); OnPopulateMesh(vh); return vh; }
    }

    public class MaskableGraphic : Graphic { }

    /// <summary>Ảnh thô (chưa có texture thì không vẽ gì), cắt theo uvRect.</summary>
    public class RawImage : Graphic
    {
        public Texture texture { get; set; }
        public Rect uvRect { get; set; } = new Rect(0f, 0f, 1f, 1f);
        public override Texture mainTexture => texture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            if (texture is null) return;
            Rect r = rectTransform.rect, u = uvRect;
            Color32 c = color;
            vh.AddVert(new Vector3(r.x, r.y, 0f), c, new Vector2(u.x, u.y));
            vh.AddVert(new Vector3(r.x, r.y + r.height, 0f), c, new Vector2(u.x, u.y + u.height));
            vh.AddVert(new Vector3(r.x + r.width, r.y + r.height, 0f), c, new Vector2(u.x + u.width, u.y + u.height));
            vh.AddVert(new Vector3(r.x + r.width, r.y, 0f), c, new Vector2(u.x + u.width, u.y));
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }

    public sealed class Image : MaskableGraphic
    {
        public enum Type { Simple = 0, Sliced = 1, Tiled = 2, Filled = 3 }
        public enum FillMethod { Horizontal = 0, Vertical = 1, Radial90 = 2, Radial180 = 3, Radial360 = 4 }
        public Sprite sprite { get; set; }
        public Type type { get; set; }
        public float pixelsPerUnitMultiplier { get; set; } = 1f;
        public bool preserveAspect { get; set; }
        public FillMethod fillMethod { get; set; } = FillMethod.Radial360;
        public float fillAmount { get; set; } = 1f;
        public int fillOrigin { get; set; }
        public bool fillClockwise { get; set; } = true;
    }

    public class BaseMeshEffect : Behaviour { }
    public class Shadow : BaseMeshEffect
    {
        public Color effectColor { get; set; } = new Color(0f, 0f, 0f, 0.5f);
        public Vector2 effectDistance { get; set; } = new Vector2(1f, -1f);
        public bool useGraphicAlpha { get; set; } = true;
    }
    public class Outline : Shadow { }

    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }

    public sealed class Text : MaskableGraphic
    {
        public Font font { get; set; }
        public string text { get; set; } = "";
        public int fontSize { get; set; } = 14;
        public FontStyle fontStyle { get; set; }
        public TextAnchor alignment { get; set; }
        public HorizontalWrapMode horizontalOverflow { get; set; }
        public VerticalWrapMode verticalOverflow { get; set; }
        public bool supportRichText { get; set; } = true;
        public float lineSpacing { get; set; } = 1f;
        public bool resizeTextForBestFit { get; set; }
        public int resizeTextMinSize { get; set; }
        public int resizeTextMaxSize { get; set; }
        public float preferredWidth => (text ?? "").Split('\n').Max(l => l.Length) * fontSize * 0.56f;   // ước chừng: chỗ thử không đo phông
    }

    public class Selectable : Behaviour
    {
        public enum Transition { None = 0, ColorTint = 1 }
        public Graphic targetGraphic { get; set; }
        public bool interactable { get; set; } = true;
        public Transition transition { get; set; }
    }

    public sealed class Button : Selectable
    {
        public sealed class ButtonClickedEvent : UnityEvent { }
        public ButtonClickedEvent onClick { get; set; } = new ButtonClickedEvent();
    }

    public sealed class CanvasScaler : Behaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize }
        public ScaleMode uiScaleMode { get; set; }
        public Vector2 referenceResolution { get; set; }
        public float matchWidthOrHeight { get; set; }
    }

    public sealed class GraphicRaycaster : Behaviour { }
    public sealed class RectMask2D : Behaviour { }

    public sealed class InputField : Selectable
    {
        public enum LineType { SingleLine, MultiLineSubmit, MultiLineNewline }
        public sealed class TextEvent { internal System.Action<string> Heard; public void AddListener(System.Action<string> a) => Heard += a; }
        private string _text = "";
        public string text { get => _text; set { _text = value ?? ""; if (characterLimit > 0 && _text.Length > characterLimit) _text = _text.Substring(0, characterLimit); if (!(textComponent is null)) textComponent.text = _text; onValueChanged.Heard?.Invoke(_text); } }
        public Text textComponent { get; set; }
        public Graphic placeholder { get; set; }
        public int characterLimit { get; set; }
        public LineType lineType { get; set; }
        public TextEvent onEndEdit { get; } = new TextEvent();
        public TextEvent onValueChanged { get; } = new TextEvent();
        public void ActivateInputField() { }
        public TouchScreenKeyboard touchScreenKeyboard => null;
    }

    public sealed class ScrollRect : Behaviour
    {
        public enum MovementType { Unrestricted, Elastic, Clamped }
        public RectTransform content { get; set; }
        public RectTransform viewport { get; set; }
        public bool horizontal { get; set; } = true;
        public bool vertical { get; set; } = true;
        public MovementType movementType { get; set; }
        public float scrollSensitivity { get; set; }
        public Vector2 velocity { get; set; }
        public float decelerationRate { get; set; }
        public float elasticity { get; set; }
    }
}

namespace PawAI.Core.Unity
{
    /// <summary>Không có tiếng ngoài Unity.</summary>
    public static class Sfx
    {
        public static void Ambience(bool on) { }
        public static void WindScale(float k) { }
        public static void Play(Audio.SoundId id, float volume = 1f, float pitch = 1f, float pan = 0f) { }
        public static void PlayVaried(Audio.SoundId id, float volume = 1f, float jitter = 0.07f) { }
        public static void Again(Audio.SoundId id, float volume, float pitch = 1f, float pan = 0f) { }
        public static void Music(Audio.MusicId id, float volume = 1f) { }
        public static void Loop(Audio.LoopId id, bool on, float volume = 1f) { }
        public static void Loop(Audio.LoopId id, bool on, float volume, float pitch) { }
        public static void Note(Audio.SoundId id, int step, float volume, float pan = 0f) { }
        public static void Duck(float amount, float seconds) { }
        public static void Night(float night, float birds) { }
    }
}
