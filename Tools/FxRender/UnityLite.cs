using System;
using System.Collections.Generic;

// Bản UnityEngine thu gọn, CÓ TÍNH TOÁN THẬT (khác stub của UnityCompileCheck), chỉ đủ để GlowFx + MoveFx chạy ngoài Unity.
namespace UnityEngine
{
    public struct Vector2
    {
        public static Vector2 zero => new Vector2(0f, 0f);
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => default;
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 left => new Vector3(-1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 back => new Vector3(0, 0, -1);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public void Normalize() => this = normalized;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator *(float d, Vector3 a) => a * d;
        public static Vector3 operator /(Vector3 a, float d) => new Vector3(a.x / d, a.y / d, a.z / d);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) { float m = n.sqrMagnitude; return m < 1e-8f ? v : v - n * (Dot(v, n) / m); }
        public static Vector3 MoveTowards(Vector3 c, Vector3 t, float d) { Vector3 v = t - c; float m = v.magnitude; return m <= d || m < 1e-6f ? t : c + v / m * d; }
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion AngleAxis(float deg, Vector3 axis)
        {
            axis = axis.normalized;
            float h = deg * Mathf.Deg2Rad * 0.5f, s = MathF.Sin(h);
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, MathF.Cos(h));
        }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
            a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x,
            a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z);
            Vector3 t = 2f * Vector3.Cross(u, v);
            return v + q.w * t + Vector3.Cross(u, t);
        }
        public static Quaternion LookRotation(Vector3 fwd, Vector3 up)
        {
            Vector3 f = fwd.normalized, r = Vector3.Cross(up, f).normalized, u = Vector3.Cross(f, r);
            float m00 = r.x, m01 = u.x, m02 = f.x, m10 = r.y, m11 = u.y, m12 = f.y, m20 = r.z, m21 = u.z, m22 = f.z;
            float tr = m00 + m11 + m22;
            if (tr > 0) { float s = MathF.Sqrt(tr + 1) * 2; return new Quaternion((m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s, 0.25f * s); }
            if (m00 > m11 && m00 > m22) { float s = MathF.Sqrt(1 + m00 - m11 - m22) * 2; return new Quaternion(0.25f * s, (m01 + m10) / s, (m02 + m20) / s, (m21 - m12) / s); }
            if (m11 > m22) { float s = MathF.Sqrt(1 + m11 - m00 - m22) * 2; return new Quaternion((m01 + m10) / s, 0.25f * s, (m12 + m21) / s, (m02 - m20) / s); }
            { float s = MathF.Sqrt(1 + m22 - m00 - m11) * 2; return new Quaternion((m02 + m20) / s, (m12 + m21) / s, 0.25f * s, (m10 - m01) / s); }
        }
    }

    public struct Color : IEquatable<Color>
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color black => new Color(0, 0, 0, 1);
        public static Color white => new Color(1, 1, 1, 1);
        public static Color clear => new Color(0, 0, 0, 0);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
        public static Color operator *(Color c, float d) => new Color(c.r * d, c.g * d, c.b * d, c.a * d);
        public static Color operator *(Color x, Color y) => new Color(x.r * y.r, x.g * y.g, x.b * y.b, x.a * y.a);
        public static Color operator +(Color x, Color y) => new Color(x.r + y.r, x.g + y.g, x.b + y.b, x.a + y.a);
        public bool Equals(Color o) => r == o.r && g == o.g && b == o.b && a == o.a;
        public override bool Equals(object o) => o is Color c && Equals(c);
        public override int GetHashCode() => HashCode.Combine(r, g, b, a);
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
    }

    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = MathF.PI / 180f, Rad2Deg = 180f / MathF.PI;
        public static float Sin(float f) => MathF.Sin(f);
        public static float Cos(float f) => MathF.Cos(f);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float Sqrt(float f) => MathF.Sqrt(f);
        public static float Abs(float f) => MathF.Abs(f);
        public static float Exp(float f) => MathF.Exp(f);
        public static float Pow(float f, float p) => MathF.Pow(f, p);
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float MoveTowards(float c, float t, float d) => MathF.Abs(t - c) <= d ? t : c + MathF.Sign(t - c) * d;
        public static float Floor(float v) => MathF.Floor(v);
        public static int CeilToInt(float v) => (int)System.Math.Ceiling(v);
        public static int RoundToInt(float f) => (int)MathF.Round(f);
        public static int FloorToInt(float f) => (int)MathF.Floor(f);
        public static float Repeat(float t, float l) => Clamp(t - MathF.Floor(t / l) * l, 0f, l);
        public static float PingPong(float t, float l) { t = Repeat(t, l * 2f); return l - MathF.Abs(t - l); }
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3f - 2f * t); return a + (b - a) * t; }
    }

    /// <summary>Ngẫu nhiên có hạt giống (ảnh dựng lại giống hệt mỗi lần chạy).</summary>
    public static class Random
    {
        private static System.Random _r = new System.Random(7);
        public static void InitState(int seed) => _r = new System.Random(seed);
        public static float value => (float)_r.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => b <= a ? a : _r.Next(a, b);
    }

    public static class Time
    {
        public static float deltaTime = 1f / 60f;
        public static float time;
        public static float timeScale = 1f;
    }

    public static class Debug
    {
        public static void Log(object m) => Console.WriteLine(m);
        public static void LogWarning(object m) => Console.WriteLine("WARN " + m);
        public static void LogError(object m) => Console.WriteLine("ERR " + m);
    }

    public class Object
    {
        public string name;
        public static void Destroy(Object o) { }
    }

    public sealed class Transform
    {
        private Transform _parent;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public void SetParent(Transform p, bool keep) => _parent = p;
        public Transform parent => _parent;
        public string name = "";
    }

    public class GameObject : Object
    {
        public readonly Transform transform = new Transform();
        private readonly List<Component> _c = new List<Component>();
        public GameObject(string n) { name = n; }
        public T AddComponent<T>() where T : Component, new()
        {
            var c = new T();
            c.gameObject = this;
            _c.Add(c);
            return c;
        }
        public T GetComponent<T>() where T : Component { foreach (Component c in _c) if (c is T t) return t; return null; }
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
    }

    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }

    public sealed class Mesh : Object
    {
        public readonly List<Vector3> Verts = new List<Vector3>();
        public readonly List<Color> Cols = new List<Color>();
        public readonly List<Vector2> Uv0 = new List<Vector2>(), Uv1 = new List<Vector2>();
        public readonly List<int> Tris = new List<int>();
        public void MarkDynamic() { }
        public void Clear() { Verts.Clear(); Cols.Clear(); Uv0.Clear(); Uv1.Clear(); Tris.Clear(); }
        public void SetVertices(List<Vector3> v) { Verts.Clear(); Verts.AddRange(v); }
        public void SetColors(List<Color> c) { Cols.Clear(); Cols.AddRange(c); }
        public void SetUVs(int ch, List<Vector2> u) { var d = ch == 0 ? Uv0 : Uv1; d.Clear(); d.AddRange(u); }
        public void SetTriangles(List<int> t, int sub) { Tris.Clear(); Tris.AddRange(t); }
    }

    public sealed class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component
    {
        public Rendering.ShadowCastingMode shadowCastingMode;
        public bool receiveShadows;
        public Material sharedMaterial;
    }
    public sealed class MeshRenderer : Renderer { }

    public sealed class Shader : Object
    {
        public bool isSupported => true;
        public static Shader Find(string n) => new Shader { name = n };
    }

    public class Texture : Object { public TextureWrapMode wrapMode; public FilterMode filterMode; }
    public enum TextureFormat { RGBA32 = 4 }
    public enum TextureWrapMode { Repeat = 0, Clamp = 1 }
    public enum FilterMode { Point = 0, Bilinear = 1 }

    public sealed class Texture2D : Texture
    {
        public readonly int width, height;
        public Color32[] Pixels;
        public Texture2D(int w, int h, TextureFormat f, bool mip) { width = w; height = h; }
        public void SetPixels32(Color32[] p) => Pixels = p;
        public void Apply(bool mip, bool readOnly) { }
    }

    public sealed class Material : Object
    {
        public readonly Dictionary<string, Texture> Textures = new Dictionary<string, Texture>();
        public Material(Shader s) { }
        public void SetTexture(string n, Texture t) => Textures[n] = t;
        public void SetFloat(string n, float v) { }
    }

    public static class Screen { public static int width = 1080, height = 1920; }

    public sealed class Camera : Component
    {
        public static Camera main;
        public float fieldOfView = 40f;
        public Vector3 WorldToScreenPoint(Vector3 p) => new Vector3(0f, 0f, 1f);
    }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off = 0, On = 1 }
}
