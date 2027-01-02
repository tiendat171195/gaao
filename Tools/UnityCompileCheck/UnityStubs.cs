// Stub TỐI THIỂU của các API Unity mà code PawAI đang dùng — CHỈ để compile thử bằng dotnet trong
// container (không có Unity Editor). Chữ ký hàm chép theo Unity 6; không có logic thật.
// Khi code Unity dùng thêm API mới mà stub chưa có => compile check báo lỗi => bổ sung stub ở đây.
#pragma warning disable CS0067, CS0649, CS1591, CS8618
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }
        public static void Destroy(Object obj) { }
        public static void Destroy(Object obj, float t) { }
        public static void DestroyImmediate(Object obj) { }
        public static void DontDestroyOnLoad(Object target) { }
        public static T FindAnyObjectByType<T>() where T : Object => null;
        public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode) where T : Object => new T[0];
        public static T Instantiate<T>(T original, Transform parent) where T : Object => original;
        public static T Instantiate<T>(T original) where T : Object => original;
        public int GetInstanceID() => 0;
        public static implicit operator bool(Object o) => !ReferenceEquals(o, null);
    }

    public enum FindObjectsSortMode { None, InstanceID }

    public class Component : Object
    {
        public Transform transform => null;
        public GameObject gameObject => null;
        public T GetComponent<T>() => default;
        public T GetComponentInParent<T>() => default;
        public T GetComponentInChildren<T>() => default;
        public T GetComponentInChildren<T>(bool includeInactive) => default;
        public T[] GetComponentsInChildren<T>() => new T[0];
        public T[] GetComponentsInChildren<T>(bool includeInactive) => new T[0];
        public void GetComponentsInChildren<T>(bool includeInactive, System.Collections.Generic.List<T> result) { }
    }

    public class Behaviour : Component { public bool enabled { get; set; } }
    public sealed class CanvasRenderer : Component { public bool cull { get; set; } }
    public class Texture : Object
    {
        public TextureWrapMode wrapMode { get; set; }
        public FilterMode filterMode { get; set; }
        public int anisoLevel { get; set; }
        public UnityEngine.Experimental.Rendering.GraphicsFormat graphicsFormat => default;
        public virtual int width { get; set; }
        public virtual int height { get; set; }
    }

    public class Texture2D : Texture
    {
        public Texture2D(int width, int height) { }
        public static Texture2D whiteTexture => null;
        public Texture2D(int width, int height, TextureFormat textureFormat, bool mipChain) { }
        public Texture2D(int width, int height, TextureFormat textureFormat, bool mipChain, bool linear) { }
        public void SetPixels32(Color32[] colors) { }
        public void ReadPixels(Rect source, int destX, int destY) { }
        public byte[] GetRawTextureData() => new byte[0];
        public void Apply() { }
        public void Apply(bool updateMipmaps, bool makeNoLongerReadable) { }
    }

    public enum RenderTextureFormat { ARGB32 = 0, Default = 7, RGB111110Float = 22 }
    public class RenderTexture : Texture
    {
        public RenderTexture(int width, int height, int depth) { }
        public RenderTexture(int width, int height, int depth, RenderTextureFormat format) { }
        public static RenderTexture active { get; set; }
        public void Release() { }
    }

    public sealed class Sprite : Object
    {
        public Texture2D texture => null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot) => null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, SpriteMeshType meshType, Vector4 border) => null;
    }

    public static class ImageConversion
    {
        public static byte[] EncodeToPNG(this Texture2D tex) => new byte[0];
        public static byte[] EncodeToJPG(this Texture2D tex, int quality) => new byte[0];
        public static byte[] EncodeArrayToJPG(Array array, UnityEngine.Experimental.Rendering.GraphicsFormat format, uint width, uint height, uint rowBytes = 0, int quality = 75) => new byte[0];
        public static bool LoadImage(this Texture2D tex, byte[] data) => true;
        public static bool LoadImage(this Texture2D tex, byte[] data, bool markNonReadable) => true;
    }

    public enum TextureFormat { Alpha8 = 1, ARGB4444 = 2, RGB24 = 3, RGBA32 = 4, ARGB32 = 5 }
    public enum FilterMode { Point = 0, Bilinear = 1, Trilinear = 2 }
    public enum TextureWrapMode { Repeat = 0, Clamp = 1, Mirror = 2, MirrorOnce = 3 }
    public sealed class CanvasGroup : Behaviour { public float alpha { get; set; } public bool blocksRaycasts { get; set; } public bool interactable { get; set; } }

    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(System.Collections.IEnumerator routine) => null;
        public void StopCoroutine(Coroutine routine) { }
    }

    public sealed class Coroutine { }

    public class YieldInstruction { }

    public sealed class WaitForSeconds : YieldInstruction { public WaitForSeconds(float seconds) { } }
    public sealed class WaitForSecondsRealtime : YieldInstruction { public WaitForSecondsRealtime(float time) { } }
    public sealed class WaitForEndOfFrame : YieldInstruction { }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject, new() => new T();
    }

    public sealed class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string name) { }
        public GameObject(string name, params Type[] components) { }
        public int layer { get; set; }
        public bool activeSelf => true;
        public bool activeInHierarchy => true;
        public void SetActive(bool value) { }
        public Transform transform => null;
        public string tag { get; set; }
        public T AddComponent<T>() where T : Component => default;
        public T GetComponent<T>() => default;
        public T[] GetComponentsInChildren<T>(bool includeInactive) => new T[0];
        public static GameObject CreatePrimitive(PrimitiveType type) => new GameObject();
    }

    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }

    public enum SpriteMeshType { FullRect = 0, Tight = 1 }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Vector4 zero => default;
        public static implicit operator Vector3(Vector4 v) => new Vector3(v.x, v.y, v.z);
        public static Vector4 operator *(Vector4 v, float k) => v;
    }

    public class Transform : Component, System.Collections.IEnumerable
    {
        public System.Collections.IEnumerator GetEnumerator() => null;
        public Transform parent { get; set; }
        public int childCount => 0;
        public Transform GetChild(int index) => null;
        public bool IsChildOf(Transform parent) => false;
        public Vector3 right => default;
        public Vector3 up => default;
        public Vector3 forward => default;
        public Vector3 lossyScale => default;
        public Vector3 InverseTransformPoint(Vector3 position) => position;
        public Vector3 InverseTransformDirection(Vector3 direction) => direction;
        public Vector3 InverseTransformVector(Vector3 vector) => vector;
        public Vector3 TransformDirection(Vector3 direction) => direction;
        public Vector3 TransformVector(Vector3 vector) => vector;
        public void Rotate(float xAngle, float yAngle, float zAngle) { }
        public void Rotate(Vector3 eulers, Space relativeTo) { }
        public void Rotate(float xAngle, float yAngle, float zAngle, Space relativeTo) { }
        public Matrix4x4 worldToLocalMatrix => default;
        public Matrix4x4 localToWorldMatrix => default;
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Quaternion rotation { get; set; }
        public Quaternion localRotation { get; set; }
        public Vector3 localScale { get; set; }
        public Vector3 localEulerAngles { get; set; }
        public Vector3 eulerAngles { get; set; }
        public void SetParent(Transform parent, bool worldPositionStays) { }
        public void SetAsLastSibling() { }
        public void SetAsFirstSibling() { }
        public void SetSiblingIndex(int index) { }
        public int GetSiblingIndex() => 0;
        public Transform Find(string n) => null;
        public void SetPositionAndRotation(Vector3 position, Quaternion rotation) { }
        public Vector3 TransformPoint(Vector3 position) => position;
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float magnitude => 0f;
        public float sqrMagnitude => 0f;
        public static Vector2 zero => default;
        public static Vector2 one => new Vector2(1, 1);
        public static Vector2 operator -(Vector2 a, Vector2 b) => a;
        public static Vector2 operator -(Vector2 a) => a;
        public static Vector2 operator +(Vector2 a, Vector2 b) => a;
        public static Vector2 operator *(Vector2 a, float d) => a;
        public static Vector2 operator *(float d, Vector2 a) => a;
        public static Vector2 right => default;
        public static Vector2 operator /(Vector2 a, float d) => a;
        public static float Dot(Vector2 a, Vector2 b) => 0f;
        public static float Distance(Vector2 a, Vector2 b) => 0f;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a;
        public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, float t) => a;
        public Vector2 normalized => this;
        public void Normalize() { }
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0f);
        public static implicit operator Vector4(Vector2 v) => new Vector4(v.x, v.y, 0f, 0f);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public float this[int index] { get => index == 0 ? x : index == 1 ? y : z; set { if (index == 0) x = value; else if (index == 1) y = value; else z = value; } }
        public static Vector3 zero => default;
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 left => new Vector3(-1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 back => new Vector3(0, 0, -1);
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 operator -(Vector3 a) => a;
        public Vector3 normalized => this;
        public void Normalize() { }
        public float magnitude => 0f;
        public float sqrMagnitude => 0f;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a;
        public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 velocity, float smoothTime) => current;
        public static bool operator ==(Vector3 a, Vector3 b) => a.x == b.x && a.y == b.y && a.z == b.z;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object o) => o is Vector3 v && v == this;
        public override int GetHashCode() => 0;
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => a;
        public static Vector3 MoveTowards(Vector3 current, Vector3 target, float maxDistanceDelta) => target;
        public static Vector3 Scale(Vector3 a, Vector3 b) => a;
        public static Vector3 Min(Vector3 lhs, Vector3 rhs) => lhs;
        public static Vector3 Max(Vector3 lhs, Vector3 rhs) => lhs;
        public static float Distance(Vector3 a, Vector3 b) => 0f;
        public static float Dot(Vector3 lhs, Vector3 rhs) => 0f;
        public static Vector3 Cross(Vector3 lhs, Vector3 rhs) => lhs;
        public static Vector3 ProjectOnPlane(Vector3 vector, Vector3 planeNormal) => vector;
        public static Vector3 operator +(Vector3 a, Vector3 b) => a;
        public static Vector3 operator -(Vector3 a, Vector3 b) => a;
        public static Vector3 operator *(Vector3 a, float d) => a;
        public static Vector3 operator *(float d, Vector3 a) => a;
        public static Vector3 operator /(Vector3 a, float d) => a;
    }

    public enum Space { World = 0, Self = 1 }

    public struct Quaternion
    {
        public Vector3 eulerAngles { get => default; set { } }
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }   // UnityCsReference: Runtime/Export/Math/Quaternion.cs
        public static Quaternion identity => default;
        public static Quaternion Euler(float x, float y, float z) => default;
        public static Quaternion LookRotation(Vector3 forward) => default;
        public static Quaternion LookRotation(Vector3 forward, Vector3 upwards) => default;
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => a;
        public static Quaternion AngleAxis(float angle, Vector3 axis) => default;
        public static Quaternion Inverse(Quaternion rotation) => rotation;
        public static Quaternion operator *(Quaternion a, Quaternion b) => a;
        public static Vector3 operator *(Quaternion rotation, Vector3 point) => point;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color linear => this;
        public static Color white => new Color(1, 1, 1);
        public static Color black => new Color(0, 0, 0);
        public static Color magenta => new Color(1, 0, 1);
        public static Color clear => default;
        public static Color Lerp(Color a, Color b, float t) => a;
        public static Color HSVToRGB(float h, float s, float v) => default;
        public static implicit operator Color32(Color c) => default;
        public static Color operator *(Color a, float b) => a;
        public static Color operator *(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
        public Color gamma => this;
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
    }

    public static class ColorUtility { public static bool TryParseHtmlString(string htmlString, out Color color) { color = default; return true; } }

    public static class Mathf
    {
        public static float SmoothDamp(float current, float target, ref float currentVelocity, float smoothTime, float maxSpeed, float deltaTime) => target;
        public const float PI = 3.14159265f;
        public const float Deg2Rad = PI / 180f;
        public const float Rad2Deg = 57.29578f;
        public static float Sign(float f) => 1f;
        public static float Atan2(float y, float x) => 0f;
        public static float Floor(float f) => 0f;
        public static float Min(float a, float b) => a;
        public static int Min(int a, int b) => a;
        public static float MoveTowards(float current, float target, float maxDelta) => target;
        public static int CeilToInt(float f) => 0;
        public static int FloorToInt(float f) => 0;
        public static bool Approximately(float a, float b) => true;
        public static int Clamp(int v, int min, int max) => v;
        public static float Sin(float f) => 0f;
        public static float Cos(float f) => 0f;
        public static float Tan(float f) => 0f;
        public static float Abs(float f) => 0f;
        public static int Abs(int value) => value;
        public static float Ceil(float f) => f;
        public static float Exp(float f) => 0f;
        public static float Pow(float f, float p) => 0f;
        public static float Asin(float f) => 0f;
        public static float Repeat(float t, float length) => t;
        public static float Sqrt(float f) => 0f;
        public static float Max(float a, float b) => a;
        public static float Max(params float[] values) => 0f;
        public static float SmoothStep(float from, float to, float t) => from;
        public static int Max(int a, int b) => a;
        public static float Clamp(float v, float min, float max) => v;
        public static float Clamp01(float v) => v;
        public static float Lerp(float a, float b, float t) => a;
        public static float InverseLerp(float a, float b, float value) => 0f;
        public static float LerpAngle(float a, float b, float t) => a;
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float DeltaAngle(float current, float target) => 0f;
        public static int RoundToInt(float f) => 0;
        public static float Round(float f) => 0f;
    }

    public class Material : Object
    {
        public void CopyPropertiesFromMaterial(Material mat) { }
        public void SetVector(int nameID, Vector4 value) { }
        public Material(Shader shader) { }
        public Material(Material source) { }
        public Color color { get; set; }
        public bool HasProperty(string name) => true;
        public bool HasProperty(int id) => true;
        public void SetFloat(string name, float value) { }
        public void SetFloat(int id, float value) { }
        public void SetColor(string name, Color value) { }
        public void SetColor(int nameID, Color value) { }
        public void SetVector(string name, Vector4 value) { }
        public void SetTexture(string name, Texture value) { }
        public Texture GetTexture(string name) => null;
        public Shader shader { get; set; }
        public Color GetColor(string name) => default;
        public Color GetColor(int nameID) => default;
        public float GetFloat(string name) => 0f;
        public bool IsKeywordEnabled(string keyword) => false;
        public Vector2 GetTextureScale(string name) => default;
        public Vector2 GetTextureOffset(string name) => default;
        public void SetTextureScale(string name, Vector2 value) { }
        public void SetTextureOffset(string name, Vector2 value) { }
        public int renderQueue { get; set; }
        public void SetShaderPassEnabled(string passName, bool enabled) { }
    }

    public sealed class MaterialPropertyBlock
    {
        public void Clear() { }
        public void SetFloat(string name, float value) { }
        public void SetFloat(int nameID, float value) { }
        public void SetVector(string name, Vector4 value) { }
        public void SetVector(int nameID, Vector4 value) { }
        public void SetColor(string name, Color value) { }
        public bool isEmpty => true;
    }

    public sealed class Shader : Object
    {
        public static Shader Find(string name) => null;
        public static int PropertyToID(string name) => 0;
        public bool isSupported => true;
        public static void SetGlobalFloat(string name, float value) { }
        public static void SetGlobalVector(string name, Vector4 value) { }
        public static void SetGlobalVector(int nameID, Vector4 value) { }
        public static Vector4 GetGlobalVector(string name) => default;
        public static Vector4 GetGlobalVector(int nameID) => default;
        public static float GetGlobalFloat(string name) => 0f;
        public static void SetGlobalColor(string name, Color value) { }
        public static void SetGlobalTexture(string name, Texture value) { }
    }

    public class Renderer : Component
    {
        public bool enabled { get; set; }
        public Material sharedMaterial { get; set; }
        public Bounds bounds { get; set; }
        public Rendering.ShadowCastingMode shadowCastingMode { get; set; }
        public bool receiveShadows { get; set; }
        public Material[] sharedMaterials { get; set; }
        public void GetPropertyBlock(MaterialPropertyBlock properties) { }
        public void SetPropertyBlock(MaterialPropertyBlock properties) { }
    }

    public sealed class ParticleSystemRenderer : Renderer { }

    public sealed class Mesh : Object
    {
        public bool isReadable => true;
        public Bounds bounds { get; set; }
        public void MarkDynamic() { }
        public void Clear() { }
        public void SetVertices(List<Vector3> inVertices) { }
        public void GetVertices(List<Vector3> vertices) { }
        public void SetNormals(List<Vector3> inNormals) { }
        public Rendering.IndexFormat indexFormat { get; set; }
        public int[] GetTriangles(int submesh) => new int[0];
        public void SetTriangles(int[] triangles, int submesh) { }
        public void RecalculateBounds() { }
        public void RecalculateNormals() { }
        public Vector3[] vertices { get; set; }
        public Vector3[] normals { get; set; }
        public Vector2[] uv { get; set; }
        public int[] triangles { get; set; }
        public void SetColors(List<Color> inColors) { }
        public void SetColors(List<Color32> inColors) { }
        public void UploadMeshData(bool markNoLongerReadable) { }
        public void SetUVs(int channel, List<Vector2> uvs) { }
        public void SetUVs(int channel, List<Vector4> uvs) { }
        public void GetUVs(int channel, List<Vector2> uvs) { }
        public int subMeshCount { get; set; }
        public uint GetIndexCount(int submesh) => 0;
        public void SetTriangles(List<int> triangles, int submesh) { }
        public BoneWeight[] boneWeights { get; set; }
        public Vector4[] tangents { get; set; }
        public Matrix4x4[] bindposes { get; set; }
        public int blendShapeCount => 0;
        public int vertexCount => 0;
        public string GetBlendShapeName(int shapeIndex) => "";
    }

    public struct BoneWeight
    {
        public float weight0 { get; set; }
        public float weight1 { get; set; }
        public float weight2 { get; set; }
        public float weight3 { get; set; }
        public int boneIndex0 { get; set; }
        public int boneIndex1 { get; set; }
        public int boneIndex2 { get; set; }
        public int boneIndex3 { get; set; }
    }

    public sealed class SkinnedMeshRenderer : Renderer
    {
        public Mesh sharedMesh { get; set; }
        public Bounds localBounds { get; set; }
        public Transform[] bones { get; set; }
        public Transform rootBone { get; set; }
        public bool updateWhenOffscreen { get; set; }
        public void SetBlendShapeWeight(int index, float value) { }
        public void BakeMesh(Mesh mesh, bool useScale) { }
    }

    public static class Resources
    {
        public static T Load<T>(string path) where T : Object => null;
        public static ResourceRequest LoadAsync<T>(string path) where T : Object => null;
        public static T GetBuiltinResource<T>(string path) where T : Object => null;
        public static AsyncOperation UnloadUnusedAssets() => null;
        public static void UnloadAsset(Object assetToUnload) { }
    }

    public sealed class Font : Object { public Material material => null; }

    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }

    public enum TextAlignment { Left, Center, Right }

    public sealed class TextMesh : Component
    {
        public string text { get; set; }
        public Font font { get; set; }
        public int fontSize { get; set; }
        public float characterSize { get; set; }
        public float lineSpacing { get; set; }
        public TextAnchor anchor { get; set; }
        public TextAlignment alignment { get; set; }
        public FontStyle fontStyle { get; set; }
        public Color color { get; set; }
    }

    public class MeshRenderer : Renderer { public int sortingOrder { get; set; } }
    public sealed class MeshFilter : Component { public Mesh sharedMesh { get; set; } }

    public struct LOD { public float screenRelativeTransitionHeight; public float fadeTransitionWidth; public Renderer[] renderers; }
    public class LODGroup : Component { public LOD[] GetLODs() => new LOD[0]; }

    public sealed class StaticBatchingUtility
    {
        public static void Combine(GameObject staticBatchRoot) { }
        public static void Combine(GameObject[] gos, GameObject staticBatchRoot) { }
    }

    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }

    public sealed class Canvas : Behaviour
    {
        public RenderMode renderMode { get; set; }
        public int sortingOrder { get; set; }
        public float scaleFactor { get; set; }
    }

    public static class RectTransformUtility
    {
        public static bool RectangleContainsScreenPoint(RectTransform rect, Vector2 screenPoint, Camera cam) => false;
        public static Vector2 WorldToScreenPoint(Camera cam, Vector3 worldPoint) => default;
    }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }
        public Vector2 anchorMax { get; set; }
        public Vector2 pivot { get; set; }
        public Vector2 anchoredPosition { get; set; }
        public Vector2 sizeDelta { get; set; }
        public Vector2 offsetMin { get; set; }
        public Vector2 offsetMax { get; set; }
        public Rect rect => default;
    }

    public sealed class TextAsset : Object { public string text => ""; }

    public static class JsonUtility { public static T FromJson<T>(string json) => default; }

    public static class PlayerPrefs
    {
        public static string GetString(string key, string defaultValue) => defaultValue;
        public static void SetString(string key, string value) { }
        public static int GetInt(string key, int defaultValue) => defaultValue;
        public static void SetInt(string key, int value) { }
        public static void DeleteKey(string key) { }
        public static void DeleteAll() { }
        public static void Save() { }
    }

    public static class Random
    {
        public static Vector3 insideUnitSphere => default;
        public static float value => 0f;
        public static int Range(int minInclusive, int maxExclusive) => minInclusive;
        public static float Range(float minInclusive, float maxInclusive) => minInclusive;
        public static Vector2 insideUnitCircle => default;
        public static Quaternion rotation => default;
    }

    public sealed class AudioClip : Object
    {
        public float length => 0f;
        public int channels => 1;
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) => new AudioClip();
        public bool SetData(float[] data, int offsetSamples) => true;
    }

    public enum AudioClipLoadType { DecompressOnLoad, CompressedInMemory, Streaming }

    public enum AudioCompressionFormat { PCM, Vorbis, ADPCM, MP3, VAG, HEVAG, XMA, AAC, GCADPCM, ATRAC9 }

    public sealed class AudioSource : Behaviour
    {
        public bool playOnAwake { get; set; }
        public float spatialBlend { get; set; }
        public float volume { get; set; }
        public float pitch { get; set; }
        public float panStereo { get; set; }
        public bool loop { get; set; }
        public AudioClip clip { get; set; }
        public float time { get; set; }
        public int priority { get; set; }
        public bool isPlaying => false;
        public void Play() { }
        public void Stop() { }
        public void Pause() { }
        public void PlayOneShot(AudioClip clip) { }
    }

    public sealed class AudioListener : Behaviour { public static float volume { get; set; } }

    public sealed class Animator : Behaviour { }

    public struct Rect
    {
        public float x, y, width, height;
        public float xMin => x;
        public float yMin => y;
        public float xMax => x + width;
        public float yMax => y + height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public bool Contains(Vector2 point) => false;
        public Vector2 size => default;
    }

    public struct Matrix4x4 { public static Matrix4x4 identity => default; public static Matrix4x4 Scale(Vector3 vector) => default; public static Matrix4x4 Translate(Vector3 vector) => default; public static Matrix4x4 TRS(Vector3 pos, Quaternion q, Vector3 s) => default; public Vector3 MultiplyPoint3x4(Vector3 point) => point; public Vector3 MultiplyVector(Vector3 vector) => vector; public Matrix4x4 inverse => this; public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => a; }

    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }

    public sealed class GUIStyle
    {
        public GUIStyle() { }
        public GUIStyle(GUIStyle other) { }
        public int fontSize { get; set; }
        public bool wordWrap { get; set; }
        public FontStyle fontStyle { get; set; }
        public float fixedHeight { get; set; }
        public GUIStyleState normal => null;
    }

    public sealed class GUIStyleState { public Color textColor { get; set; } }

    public sealed class GUISkin : Object { public GUIStyle label => null; public GUIStyle button => null; public GUIStyle textField => null; }

    public sealed class GUIContent { public static GUIContent none => null; }

    public sealed class GUILayoutOption { }

    public static class GUI
    {
        public static Matrix4x4 matrix { get; set; }
        public static GUISkin skin => null;
        public static int depth { get; set; }
        public static Color color { get; set; }
        public static Color backgroundColor { get; set; }
        public static Color contentColor { get; set; }
        public static void DrawTexture(Rect position, Texture image) { }
        public static bool Button(Rect position, string text, GUIStyle style) => false;
        public static void Box(Rect position, GUIContent content) { }
    }

    public static class GUILayout
    {
        public static void BeginArea(Rect screenRect) { }
        public static void EndArea() { }
        public static Vector2 BeginScrollView(Vector2 scrollPosition, params GUILayoutOption[] options) => scrollPosition;
        public static void EndScrollView() { }
        public static void BeginHorizontal(params GUILayoutOption[] options) { }
        public static void EndHorizontal() { }
        public static void Space(float pixels) { }
        public static void Label(string text, GUIStyle style, params GUILayoutOption[] options) { }
        public static void Label(GUIContent content, GUIStyle style, params GUILayoutOption[] options) { }
        public static GUILayoutOption Height(float height) => null;
        public static bool Button(string text, GUIStyle style, params GUILayoutOption[] options) => false;
        public static string TextField(string text, GUIStyle style, params GUILayoutOption[] options) => text;
        public static GUILayoutOption Width(float width) => null;
    }

    public enum EventType { MouseDown, MouseUp, MouseMove, MouseDrag, KeyDown, KeyUp, ScrollWheel, Repaint, Layout, DragUpdated, DragPerform, Ignore, Used }

    public sealed class Event { public static Event current => null; public EventType type { get; set; } }

    public static class GUILayoutUtility { public static Rect GetLastRect() => default; }

    public enum LogType { Error, Assert, Warning, Log, Exception }

    public static class SleepTimeout { public const int NeverSleep = -1; public const int SystemSetting = -2; }

    public static class Debug
    {
        public static bool developerConsoleEnabled { get; set; }
        public static void Log(object message) { }
        public static void LogWarning(object message) { }
        public static void LogError(object message) { }
        public static bool isDebugBuild => true;
    }

    public static class Time
    {
        public static int frameCount => 0;
        public static float deltaTime => 0f;
        public static float unscaledDeltaTime => 0f;
        public static float time => 0f;
        public static float unscaledTime => 0f;
        public static double unscaledTimeAsDouble => 0.0;
        public static float timeScale { get; set; }
        public static float realtimeSinceStartup => 0f;
    }

    public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }

    public struct Touch { public Vector2 position { get; set; } public TouchPhase phase { get; set; } }

    public enum KeyCode { None, Escape, Alpha1, Alpha2, Alpha3, N, F1, F12, LeftShift, Return, KeypadEnter }

    public sealed class TouchScreenKeyboard
    {
        public enum Status { Visible, Done, Canceled, LostFocus }
        public Status status { get; set; }
    }

    public static class Input
    {
        public static int touchCount => 0;
        public static bool simulateMouseWithTouches { get; set; }
        public static Vector3 mousePosition => default;
        public static Touch GetTouch(int index) => default;
        public static bool GetMouseButton(int button) => false;
        public static Vector2 mouseScrollDelta => default;
        public static bool GetMouseButtonDown(int button) => false;
        public static bool GetMouseButtonUp(int button) => false;
        public static bool GetKeyDown(KeyCode key) => false;
        public static bool GetKey(KeyCode key) => false;
    }

    public enum ScreenOrientation { Portrait, PortraitUpsideDown, LandscapeLeft, LandscapeRight, AutoRotation }

    public static class Screen
    {
        public static float dpi => 0f;
        public static int width => 1080;
        public static int height => 1920;
        public static Rect safeArea => new Rect(0f, 0f, 1080f, 1920f);
        public static ScreenOrientation orientation { get; set; }
        public static int sleepTimeout { get; set; }
    }

    public static class Application
    {
        public static string persistentDataPath => "";
        public static string dataPath => "";
        public static bool isMobilePlatform => false;
        public static bool isEditor => false;
        public static NetworkReachability internetReachability => NetworkReachability.ReachableViaLocalAreaNetwork;
        public static int targetFrameRate { get; set; }
        public static string version => "";
        public delegate void LogCallback(string condition, string stackTrace, LogType type);
        public static event LogCallback logMessageReceivedThreaded { add { } remove { } }
        public static void Quit() { }
    }

    public class ResourceRequest : AsyncOperation { public Object asset => null; }

    public class AsyncOperation
    {
        public event Action<AsyncOperation> completed { add { } remove { } }
    }

    public static class GUIUtility { public static string systemCopyBuffer { get; set; } }

    public enum CameraClearFlags { Skybox, SolidColor, Depth, Nothing }

    public sealed class Camera : Behaviour
    {
        public static Camera main => null;
        public float fieldOfView { get; set; }
        public float aspect { get; set; }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
        public RenderTexture targetTexture { get; set; }
        public float depth { get; set; }
        public int cullingMask { get; set; }
        public void CopyFrom(Camera other) { }
        public void ResetAspect() { }
        public Ray ScreenPointToRay(Vector3 pos) => default;
        public Vector3 WorldToScreenPoint(Vector3 position) => default;
    }

    public struct Ray { public Vector3 origin => default; public Vector3 direction => default; public Vector3 GetPoint(float distance) => default; }

    public struct Plane
    {
        public Plane(Vector3 inNormal, Vector3 inPoint) { }
        public bool Raycast(Ray ray, out float enter) { enter = 0f; return false; }
    }

    public struct RaycastHit { public float distance { get; set; } public Collider collider => null; public Vector3 point { get; set; } }

    public static class Physics
    {
        public static bool Raycast(Ray ray, out RaycastHit hitInfo, float maxDistance) { hitInfo = default; return false; }
        public static int RaycastNonAlloc(Ray ray, RaycastHit[] results, float maxDistance) => 0;
        public static void IgnoreCollision(Collider collider1, Collider collider2, bool ignore = true) { }
        public static int OverlapSphereNonAlloc(Vector3 position, float radius, Collider[] results, int layerMask, QueryTriggerInteraction queryTriggerInteraction) => 0;
    }

    public enum QueryTriggerInteraction { UseGlobal = 0, Ignore = 1, Collide = 2 }

    public struct Bounds
    {
        public Bounds(Vector3 center, Vector3 size) : this() { }
        public Vector3 center { get; set; }
        public Vector3 size { get; set; }
        public Vector3 extents { get; set; }
        public void Expand(float amount) { }
        public void Expand(Vector3 amount) { }
        public void Encapsulate(Bounds bounds) { }
        public Vector3 min => default;
        public Vector3 max => default;
    }

    public class Collider : Component { public Rigidbody attachedRigidbody => null; public bool enabled { get; set; } public bool isTrigger { get; set; } public PhysicsMaterial sharedMaterial { get; set; } }
    public sealed class MeshCollider : Collider { public Mesh sharedMesh { get; set; } public bool convex { get; set; } }

    public enum ForceMode { Force = 0, Acceleration = 5, Impulse = 1, VelocityChange = 2 }
    public enum RigidbodyInterpolation { None = 0, Interpolate = 1, Extrapolate = 2 }
    public enum CollisionDetectionMode { Discrete = 0, Continuous = 1, ContinuousDynamic = 2, ContinuousSpeculative = 3 }
    public enum PhysicsMaterialCombine { Average = 0, Multiply, Minimum, Maximum }

    public class PhysicsMaterial : Object
    {
        public PhysicsMaterial() { }
        public PhysicsMaterial(string name) { }
        public float bounciness { get; set; }
        public float dynamicFriction { get; set; }
        public float staticFriction { get; set; }
        public PhysicsMaterialCombine frictionCombine { get; set; }
        public PhysicsMaterialCombine bounceCombine { get; set; }
    }

    public sealed class Rigidbody : Component
    {
        public Vector3 position { get; set; }
        public Vector3 linearVelocity { get; set; }
        public Vector3 angularVelocity { get; set; }
        public float linearDamping { get; set; }
        public float angularDamping { get; set; }
        public float mass { get; set; }
        public bool isKinematic { get; set; }
        public bool useGravity { get; set; }
        public RigidbodyInterpolation interpolation { get; set; }
        public CollisionDetectionMode collisionDetectionMode { get; set; }
        public void AddForce(Vector3 force, ForceMode mode) { }
        public void AddTorque(Vector3 torque, ForceMode mode) { }
    }

    public class Collision { public Vector3 relativeVelocity => default; }

    public sealed class BoxCollider : Collider { public Vector3 size { get; set; } public Vector3 center { get; set; } }

    public sealed class SphereCollider : Collider { public Vector3 center { get; set; } public float radius { get; set; } }

    public sealed class CapsuleCollider : Collider
    {
        public int direction { get; set; }
        public Vector3 center { get; set; }
        public float radius { get; set; }
        public float height { get; set; }
    }

    public enum LightType { Spot, Directional, Point }

    public enum LightShadows { None, Hard, Soft }

    public sealed class Light : Behaviour
    {
        public LightType type { get; set; }
        public Color color { get; set; }
        public float intensity { get; set; }
        public float range { get; set; }
        public LightShadows shadows { get; set; }
        public float shadowStrength { get; set; }
    }

    public enum FogMode { Linear = 1, Exponential, ExponentialSquared }

    public static class RenderSettings
    {
        public static Rendering.AmbientMode ambientMode { get; set; }
        public static Color ambientSkyColor { get; set; }
        public static Color ambientEquatorColor { get; set; }
        public static Color ambientGroundColor { get; set; }
        public static bool fog { get; set; }
        public static FogMode fogMode { get; set; }
        public static Color fogColor { get; set; }
        public static float fogStartDistance { get; set; }
        public static float fogEndDistance { get; set; }
    }

    public static class QualitySettings
    {
        public static string[] names => new string[0];
        public static int GetQualityLevel() => 0;
        public static void SetQualityLevel(int index, bool applyExpensiveChanges) { }
        public static Rendering.RenderPipelineAsset renderPipeline { get; set; }
        public static ColorSpace activeColorSpace => ColorSpace.Linear;
    }

    public enum ColorSpace { Uninitialized = -1, Gamma = 0, Linear = 1 }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int order) { } }
    public sealed class RequireComponent : Attribute { public RequireComponent(Type t) { } }

    public enum RuntimeInitializeLoadType { AfterSceneLoad = 0, BeforeSceneLoad = 1, AfterAssembliesLoaded = 2, BeforeSplashScreen = 3, SubsystemRegistration = 4 }

    public enum NetworkReachability { NotReachable = 0, ReachableViaCarrierDataNetwork = 1, ReachableViaLocalAreaNetwork = 2 }

    public sealed class SystemInfo
    {
        public static int systemMemorySize => 4096;
        public static bool SupportsRenderTextureFormat(RenderTextureFormat format) => true;
        public static string deviceModel => "";
        public static string operatingSystem => "";
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
}

namespace UnityEngine.Networking
{
    public class DownloadHandler : IDisposable
    {
        public string text => "";
        public void Dispose() { }
    }

    public sealed class DownloadHandlerBuffer : DownloadHandler { }

    public sealed class DownloadHandlerFile : DownloadHandler
    {
        public DownloadHandlerFile(string path) { }
        public DownloadHandlerFile(string path, bool append) { }
        public bool removeFileOnAbort { get; set; }
    }

    public class UploadHandler : IDisposable
    {
        public void Dispose() { }
    }

    public sealed class UploadHandlerRaw : UploadHandler
    {
        public UploadHandlerRaw(byte[] data) { }
    }

    public sealed class UnityWebRequestAsyncOperation : UnityEngine.AsyncOperation { }

    public sealed class UnityWebRequest : IDisposable
    {
        public enum Result { InProgress, Success, ConnectionError, ProtocolError, DataProcessingError }

        public UnityWebRequest(string url, string method) { }
        public static UnityWebRequest Get(string uri) => new UnityWebRequest(uri, "GET");
        public DownloadHandler downloadHandler { get; set; }
        public UploadHandler uploadHandler { get; set; }
        public int timeout { get; set; }
        public Result result => Result.Success;
        public long responseCode => 200;
        public string error => null;
        public bool isDone => true;
        public ulong downloadedBytes => 0;
        public string GetResponseHeader(string name) => null;
        public void Abort() { }
        public void SetRequestHeader(string name, string value) { }
        public UnityWebRequestAsyncOperation SendWebRequest() => new UnityWebRequestAsyncOperation();
        public void Dispose() { }
    }
}

namespace UnityEngine.iOS
{
    public sealed class Device
    {
        public static void SetNoBackupFlag(string path) { }
    }
}

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public delegate void UnityAction<T0>(T0 arg0);

    public class UnityEvent { public void AddListener(UnityAction call) { } }
    public class UnityEvent<T0> { public void AddListener(UnityAction<T0> call) { } }
}

namespace UnityEngine.EventSystems
{
    public sealed class EventSystem : Behaviour
    {
        public static EventSystem current => null;
        public void RaycastAll(PointerEventData eventData, System.Collections.Generic.List<RaycastResult> raycastResults) { }
    }

    public struct RaycastResult { public GameObject gameObject { get; set; } }

    public interface IEventSystemHandler { }
    public interface IPointerDownHandler : IEventSystemHandler { void OnPointerDown(PointerEventData eventData); }
    public interface IPointerUpHandler : IEventSystemHandler { void OnPointerUp(PointerEventData eventData); }
    public interface IPointerExitHandler : IEventSystemHandler { void OnPointerExit(PointerEventData eventData); }
    public interface IPointerClickHandler : IEventSystemHandler { void OnPointerClick(PointerEventData eventData); }
    public class BaseEventData { }
    public class PointerEventData : BaseEventData
    {
        public PointerEventData(EventSystem eventSystem) { }
        public Vector2 delta { get; set; }
        public Vector2 position { get; set; }
        public int pointerId { get; set; }
    }

    public interface IDragHandler : IEventSystemHandler { void OnDrag(PointerEventData eventData); }
    public interface IEndDragHandler : IEventSystemHandler { void OnEndDrag(PointerEventData eventData); }

    public sealed class StandaloneInputModule : Behaviour { }
}

namespace UnityEngine.UI
{
    using UnityEngine.Events;

    public struct UIVertex
    {
        public Vector3 position;
        public Color32 color;
        public Vector4 uv0;
    }

    public class VertexHelper : System.IDisposable
    {
        public int currentVertCount => 0;
        public void Clear() { }
        public void AddVert(Vector3 position, Color32 color, Vector4 uv0) { }
        public void AddTriangle(int idx0, int idx1, int idx2) { }
        public void Dispose() { }
    }

    public class Graphic : Behaviour
    {
        public Color color { get; set; }
        public bool raycastTarget { get; set; }
        public RectTransform rectTransform => null;
        public virtual Texture mainTexture => null;
        public UnityEngine.CanvasRenderer canvasRenderer => null;
        public virtual void SetVerticesDirty() { }
        protected virtual void OnPopulateMesh(VertexHelper vh) { }
    }

    public class MaskableGraphic : Graphic { }

    public sealed class Image : MaskableGraphic
    {
        public enum Type { Simple = 0, Sliced = 1, Tiled = 2, Filled = 3 }
        public enum FillMethod { Horizontal = 0, Vertical = 1, Radial90 = 2, Radial180 = 3, Radial360 = 4 }
        public UnityEngine.Sprite sprite { get; set; }
        public Type type { get; set; }
        public float pixelsPerUnitMultiplier { get; set; }
        public bool preserveAspect { get; set; }
        public FillMethod fillMethod { get; set; }
        public float fillAmount { get; set; }
        public int fillOrigin { get; set; }
        public bool fillClockwise { get; set; }
    }

    public abstract class BaseMeshEffect : Behaviour { }
    public class Shadow : BaseMeshEffect
    {
        public Color effectColor { get; set; }
        public Vector2 effectDistance { get; set; }
        public bool useGraphicAlpha { get; set; }
    }
    public class Outline : Shadow { }

    public sealed class RawImage : MaskableGraphic { public UnityEngine.Texture texture { get; set; } public UnityEngine.Rect uvRect { get; set; } }

    public class Mask : Behaviour { public bool showMaskGraphic { get; set; } }

    public enum HorizontalWrapMode { Wrap, Overflow }

    public enum VerticalWrapMode { Truncate, Overflow }

    public sealed class Text : MaskableGraphic
    {
        public Font font { get; set; }
        public string text { get; set; }
        public int fontSize { get; set; }
        public FontStyle fontStyle { get; set; }
        public TextAnchor alignment { get; set; }
        public HorizontalWrapMode horizontalOverflow { get; set; }
        public VerticalWrapMode verticalOverflow { get; set; }
        public bool supportRichText { get; set; }
        public float lineSpacing { get; set; }
        public bool resizeTextForBestFit { get; set; }
        public int resizeTextMinSize { get; set; }
        public int resizeTextMaxSize { get; set; }
        public float preferredWidth => 0f;
    }

    public class Selectable : Behaviour
    {
        public enum Transition { None = 0, ColorTint = 1, SpriteSwap = 2, Animation = 3 }
        public Graphic targetGraphic { get; set; }
        public bool interactable { get; set; }
        public Transition transition { get; set; }
    }

    public sealed class Button : Selectable
    {
        public sealed class ButtonClickedEvent : UnityEvent { }
        public ButtonClickedEvent onClick { get; set; } = new ButtonClickedEvent();
    }

    public sealed class InputField : Selectable
    {
        public enum LineType { SingleLine, MultiLineSubmit, MultiLineNewline }
        public string text { get; set; }
        public Text textComponent { get; set; }
        public Graphic placeholder { get; set; }
        public int characterLimit { get; set; }
        public LineType lineType { get; set; }
        public void ActivateInputField() { }
        public class SubmitEvent : UnityEngine.Events.UnityEvent<string> { }
        public SubmitEvent onEndEdit { get; set; } = new SubmitEvent();
        public class OnChangeEvent : UnityEngine.Events.UnityEvent<string> { }
        public OnChangeEvent onValueChanged { get; set; } = new OnChangeEvent();
        public TouchScreenKeyboard touchScreenKeyboard => null;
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

    public sealed class ScrollRect : Behaviour
    {
        public enum MovementType { Unrestricted, Elastic, Clamped }
        public RectTransform content { get; set; }
        public RectTransform viewport { get; set; }
        public bool horizontal { get; set; }
        public bool vertical { get; set; }
        public MovementType movementType { get; set; }
        public float scrollSensitivity { get; set; }
        public float verticalNormalizedPosition { get; set; }
        public Vector2 velocity { get; set; }
    }
}

namespace UnityEngine.AI
{
    public enum NavMeshObstacleShape { Capsule = 0, Box = 1 }

    public sealed class NavMeshObstacle : Behaviour
    {
        public bool carving { get; set; }
        public bool carveOnlyStationary { get; set; }
        public NavMeshObstacleShape shape { get; set; }
        public Vector3 center { get; set; }
        public Vector3 size { get; set; }
    }

    public sealed class NavMeshAgent : Behaviour
    { public void Move(Vector3 offset) { } 
        public float radius { get; set; }
        public float height { get; set; }
        public float speed { get; set; }
        public float acceleration { get; set; }
        public float angularSpeed { get; set; }
        public float stoppingDistance { get; set; }
        public bool isStopped { get; set; }
        public bool isOnNavMesh => true;
        public Vector3 velocity => default;
        public Vector3 nextPosition { get; set; }
        public bool updatePosition { get; set; }
        public bool updateRotation { get; set; }
        public bool SetDestination(Vector3 target) => true;
        public bool Warp(Vector3 newPosition) => true;
        public void ResetPath() { }
    }

    public struct NavMeshBuildSettings
    {
        public float agentRadius { get; set; }
        public float agentHeight { get; set; }
        public float agentClimb { get; set; }
        public float agentSlope { get; set; }
    }

    public struct NavMeshBuildSource
    {
        public Matrix4x4 transform { get; set; }
        public Vector3 size { get; set; }
        public NavMeshBuildSourceShape shape { get; set; }
        public int area { get; set; }
        public Object sourceObject { get; set; }
        public Component component { get; set; }
    }

    public enum NavMeshBuildSourceShape { Mesh = 0, Terrain = 1, Box = 2, Sphere = 3, Capsule = 4, ModifierBox = 5 }

    public struct NavMeshBuildMarkup
    {
        public bool overrideArea { get; set; }
        public int area { get; set; }
        public Transform root { get; set; }
    }

    public enum NavMeshCollectGeometry { RenderMeshes, PhysicsColliders }

    public sealed class NavMeshData : Object { }

    public struct NavMeshDataInstance { public bool valid => false; public void Remove() { } }

    public static class NavMesh
    {
        public static NavMeshBuildSettings GetSettingsByID(int agentTypeID) => default;
        public static NavMeshDataInstance AddNavMeshData(NavMeshData data) => default;
        public const int AllAreas = -1;
        public static bool SamplePosition(Vector3 sourcePosition, out NavMeshHit hit, float maxDistance, int areaMask) { hit = default; return false; }
    }

    public struct NavMeshHit
    {
        public Vector3 position;
    }

    public static class NavMeshBuilder
    {
        public static void CollectSources(Transform root, int includedLayerMask, NavMeshCollectGeometry geometry, int defaultArea,
                                          List<NavMeshBuildMarkup> markups, List<NavMeshBuildSource> results) { }
        public static NavMeshData BuildNavMeshData(NavMeshBuildSettings buildSettings, List<NavMeshBuildSource> sources,
                                                   Bounds localBounds, Vector3 position, Quaternion rotation) => null;
        public static bool UpdateNavMeshData(NavMeshData data, NavMeshBuildSettings buildSettings, List<NavMeshBuildSource> sources,
                                             Bounds localBounds) => true;
    }
}

namespace UnityEngine.Rendering
{
    public enum BlendMode { Zero = 0, One = 1, DstColor = 2, SrcColor = 3, OneMinusDstColor = 4, SrcAlpha = 5, OneMinusSrcColor = 6, DstAlpha = 7, OneMinusDstAlpha = 8, SrcAlphaSaturate = 9, OneMinusSrcAlpha = 10 }
    public enum AmbientMode { Skybox, Trilight, Flat, Custom }

    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }

    public enum IndexFormat { UInt16 = 0, UInt32 = 1 }

    public class RenderPipelineAsset : ScriptableObject { }

    public static class GraphicsSettings
    {
        public static RenderPipelineAsset defaultRenderPipeline { get; set; }
        public static RenderPipelineAsset currentRenderPipeline => null;
    }

    public class VolumeParameter<T> { public void Override(T x) { } public virtual T value { get; set; } }

    public class ClampedFloatParameter : VolumeParameter<float> { }

    public class MinFloatParameter : VolumeParameter<float> { }

    public class FloatParameter : VolumeParameter<float> { }

    public class VolumeComponent : ScriptableObject { }

    public sealed class VolumeProfile : ScriptableObject { public T Add<T>(bool overrides = false) where T : VolumeComponent, new() => new T(); }

    public sealed class Volume : MonoBehaviour
    {
        public bool isGlobal { get; set; }
        public VolumeProfile sharedProfile { get; set; }
    }
}

namespace UnityEngine.Rendering.Universal
{
    public sealed class Bloom : VolumeComponent { public MinFloatParameter intensity = new MinFloatParameter(); public MinFloatParameter threshold = new MinFloatParameter(); }

    public sealed class ColorAdjustments : VolumeComponent { public ClampedFloatParameter saturation = new ClampedFloatParameter(); public FloatParameter postExposure = new FloatParameter(); }

    public enum TonemappingMode { None, Neutral, ACES }

    public sealed class TonemappingModeParameter : VolumeParameter<TonemappingMode> { }

    public sealed class Tonemapping : VolumeComponent { public TonemappingModeParameter mode = new TonemappingModeParameter(); }

    public sealed class Vignette : VolumeComponent { public ClampedFloatParameter intensity = new ClampedFloatParameter(); }

    public sealed class UniversalAdditionalCameraData : MonoBehaviour { public bool renderPostProcessing { get; set; } }

    public static class CameraExtensions { public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera camera) => null; }

    public class ScriptableRendererData : ScriptableObject { }

    public sealed class UniversalRendererData : ScriptableRendererData { }

    public sealed class UniversalRenderPipelineAsset : RenderPipelineAsset
    {
        public static UniversalRenderPipelineAsset Create(ScriptableRendererData rendererData = null) => null;
        public float shadowDistance { get; set; }
        public float renderScale { get; set; }
        public int msaaSampleCount { get; set; }
    }
}

namespace UnityEditor
{
    using UnityEngine;

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class MenuItem : Attribute { public MenuItem(string itemName) { } public MenuItem(string itemName, bool isValidateFunction) { } }

    public static class Menu { public static void SetChecked(string menuPath, bool isChecked) { } }

    public static class EditorPrefs
    {
        public static bool GetBool(string key, bool defaultValue) => defaultValue;
        public static void SetBool(string key, bool value) { }
    }

    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string path) where T : Object => null;
        public static Object[] LoadAllAssetsAtPath(string path) => new Object[0];
        public static void CreateAsset(Object asset, string path) { }
        public static void SaveAssets() { }
        public static bool IsValidFolder(string path) => true;
        public static string CreateFolder(string parentFolder, string newFolderName) => "";
        public static void Refresh() { }
    }

    public static class EditorUtility
    {
        public static void SetDirty(Object target) { }
        public static bool DisplayDialog(string title, string message, string ok) => true;
        public static bool DisplayDialog(string title, string message, string ok, string cancel) => true;
        public static void RevealInFinder(string path) { }
    }

    public enum BuildTarget { StandaloneOSX = 2, StandaloneWindows64 = 19, iOS = 9, Android = 13 }
    public enum BuildTargetGroup { Unknown = 0, Standalone = 1, iOS = 4, Android = 7 }

    [Flags]
    public enum BuildOptions { None = 0, Development = 1, AutoRunPlayer = 4 }

    public enum ScriptingImplementation { Mono2x = 0, IL2CPP = 1 }
    public enum IconKind { Any = -1, Application = 0, Settings = 1, Notification = 2, Spotlight = 3, Store = 4 }

    [Flags]
    public enum AndroidArchitecture { None = 0, ARMv7 = 1, ARM64 = 2, X86_64 = 8 }

    public struct BuildPlayerOptions
    {
        public string[] scenes { get; set; }
        public string locationPathName { get; set; }
        public BuildTarget target { get; set; }
        public BuildTargetGroup targetGroup { get; set; }
        public BuildOptions options { get; set; }
    }

    public static class BuildPipeline
    {
        public static UnityEditor.Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions options) => null;
        public static bool IsBuildTargetSupported(BuildTargetGroup group, BuildTarget target) => true;
    }

    public static class EditorUserBuildSettings
    {
        public static BuildTarget activeBuildTarget => BuildTarget.Android;
        public static bool buildAppBundle { get; set; }
        public static bool SwitchActiveBuildTarget(BuildTargetGroup group, BuildTarget target) => true;
    }

    public enum UIOrientation { Portrait, PortraitUpsideDown, LandscapeRight, LandscapeLeft, AutoRotation }

    public enum InsecureHttpOption { NotAllowed = 0, DevelopmentOnly = 1, AlwaysAllowed = 2 }

    public static class EditorApplication
    {
        public static bool isPlaying { get; set; }
        public delegate void CallbackFunction();
        public static CallbackFunction delayCall;
        public static event Action<PlayModeStateChange> playModeStateChanged { add { } remove { } }
    }

    public enum PlayModeStateChange { EnteredEditMode, ExitingEditMode, EnteredPlayMode, ExitingPlayMode }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class InitializeOnLoadMethodAttribute : Attribute { }

    public class EditorWindow : Object { }

    public static class SettingsService { public static EditorWindow OpenProjectSettings(string settingsPath = null) => null; }

    public static class PlayerSettings
    {
        public static InsecureHttpOption insecureHttpOption { get; set; }
        public static string productName { get; set; }
        public static string companyName { get; set; }
        public static UIOrientation defaultInterfaceOrientation { get; set; }
        public static bool allowedAutorotateToPortrait { get; set; }
        public static bool allowedAutorotateToPortraitUpsideDown { get; set; }
        public static bool allowedAutorotateToLandscapeLeft { get; set; }
        public static bool allowedAutorotateToLandscapeRight { get; set; }
        public static string bundleVersion { get; set; }
        public static ColorSpace colorSpace { get; set; }
        public static void SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget target, string identifier) { }
        public static void SetScriptingBackend(UnityEditor.Build.NamedBuildTarget target, ScriptingImplementation backend) { }
        public static void SetIcons(UnityEditor.Build.NamedBuildTarget target, Texture2D[] icons, IconKind kind) { }

        public static class Android
        {
            public static AndroidArchitecture targetArchitectures { get; set; }
            public static int bundleVersionCode { get; set; }
            public static bool useCustomKeystore { get; set; }
            public static string keystoreName { get; set; }
            public static string keystorePass { get; set; }
            public static string keyaliasName { get; set; }
            public static string keyaliasPass { get; set; }
        }

        public static class iOS
        {
            public static string buildNumber { get; set; }
            public static bool appleEnableAutomaticSigning { get; set; }
        }
    }

    public sealed class SerializedProperty { public int intValue { get; set; } public float floatValue { get; set; } public bool boolValue { get; set; } }

    public sealed class SerializedObject
    {
        public SerializedObject(Object obj) { }
        public SerializedProperty FindProperty(string propertyPath) => null;
        public bool ApplyModifiedProperties() => true;
    }

    public sealed class EditorBuildSettingsScene { public EditorBuildSettingsScene(string path, bool enabled) { } }

    public class AssetImporter : Object
    {
        public static AssetImporter GetAtPath(string path) => null;
        public string userData { get; set; }
        public void SaveAndReimport() { }
    }

    public enum TextureImporterType { Default = 0, NormalMap = 1, GUI = 2, Sprite = 8, Cursor = 7, Cookie = 4, Lightmap = 6, SingleChannel = 10 }

    public enum TextureImporterAlphaSource { None = 0, FromInput = 1, FromGrayScale = 2 }
    public enum TextureImporterFormat { Automatic = -1, RGBA32 = 4, ASTC_4x4 = 48, ASTC_5x5 = 49, ASTC_6x6 = 50, ASTC_8x8 = 51 }

    public sealed class TextureImporterPlatformSettings
    {
        public string name { get; set; }
        public bool overridden { get; set; }
        public int maxTextureSize { get; set; }
        public TextureImporterFormat format { get; set; }
    }

    public enum TextureImporterNPOTScale { None, ToNearest, ToLarger, ToSmaller }

    public sealed class TextureImporter : AssetImporter
    {
        public TextureImporterNPOTScale npotScale { get; set; }
        public bool sRGBTexture { get; set; }
        public TextureImporterAlphaSource alphaSource { get; set; }
        public bool mipmapEnabled { get; set; }
        public TextureWrapMode wrapMode { get; set; }
        public FilterMode filterMode { get; set; }
        public int anisoLevel { get; set; }
        public int maxTextureSize { get; set; }
        public void SetPlatformTextureSettings(TextureImporterPlatformSettings platformSettings) { }
        public TextureImporterType textureType { get; set; }
        public bool isReadable { get; set; }
        public bool alphaIsTransparency { get; set; }
    }

    public class AssetPostprocessor
    {
        public string assetPath => "";
        public AssetImporter assetImporter => null;
        public virtual uint GetVersion() => 0;
    }

    public struct AudioImporterSampleSettings
    {
        public UnityEngine.AudioClipLoadType loadType;
        public UnityEngine.AudioCompressionFormat compressionFormat;
        public float quality;
        public bool preloadAudioData;
    }

    public sealed class AudioImporter : AssetImporter
    {
        public bool forceToMono { get; set; }
        public bool loadInBackground { get; set; }
        public AudioImporterSampleSettings defaultSampleSettings { get; set; }
    }

    public enum ModelImporterMeshCompression { Off, Low, Medium, High }
    public enum ModelImporterNormals { Import, Calculate, None }
    public enum ModelImporterTangents { Import, CalculateLegacy, CalculateLegacyWithSplitTangents, None, CalculateMikk }
    public enum ModelImporterMaterialImportMode { None, ImportStandard, ImportViaMaterialDescription }
    public enum ModelImporterAnimationType { None, Legacy, Generic, Human }

    public sealed class ModelImporter : AssetImporter
    {
        public float globalScale { get; set; }
        public bool useFileScale { get; set; }
        public bool importBlendShapes { get; set; }
        public bool importVisibility { get; set; }
        public bool importCameras { get; set; }
        public bool importLights { get; set; }
        public bool isReadable { get; set; }
        public ModelImporterMeshCompression meshCompression { get; set; }
        public ModelImporterNormals importNormals { get; set; }
        public float normalSmoothingAngle { get; set; }
        public ModelImporterNormals importBlendShapeNormals { get; set; }
        public ModelImporterTangents importTangents { get; set; }
        public bool weldVertices { get; set; }
        public bool generateSecondaryUV { get; set; }
        public ModelImporterMaterialImportMode materialImportMode { get; set; }
        public ModelImporterAnimationType animationType { get; set; }
        public bool importAnimation { get; set; }
        public bool optimizeGameObjects { get; set; }
    }

    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes { get; set; } }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { }
}

namespace UnityEditor.SceneManagement
{
    using UnityEngine.SceneManagement;

    public enum NewSceneSetup { EmptyScene, DefaultGameObjects }

    public enum NewSceneMode { Single, Additive }

    public static class EditorSceneManager
    {
        public static bool SaveCurrentModifiedScenesIfUserWantsTo() => true;
        public static Scene NewScene(NewSceneSetup setup, NewSceneMode mode) => default;
        public static bool SaveScene(Scene scene, string dstScenePath) => true;
    }
}

namespace UnityEditor.Build
{
    public struct NamedBuildTarget
    {
        public static readonly NamedBuildTarget Unknown = default;
        public static readonly NamedBuildTarget Android = default;
        public static readonly NamedBuildTarget iOS = default;
    }
}

namespace UnityEditor.Build.Reporting
{
    public enum BuildResult { Unknown = 0, Succeeded = 1, Failed = 2, Cancelled = 3 }

    public struct BuildSummary
    {
        public BuildResult result { get; set; }
        public string outputPath { get; set; }
        public ulong totalSize { get; set; }
        public System.TimeSpan totalTime { get; set; }
        public int totalErrors { get; set; }
    }

    public sealed class BuildReport { public BuildSummary summary { get; set; } }
}

// ---- package com.unity.mobile.notifications 2.5.0 (chữ ký soát với mã nguồn package thật) ----
namespace Unity.Notifications
{
    using System;

    [Flags]
    public enum NotificationPresentation { Alert = 1, Badge = 1 << 1, Sound = 1 << 2, Vibrate = 1 << 3 }

    public enum NotificationSettingsSection { Application, Category }

    public struct NotificationCenterArgs
    {
        public static NotificationCenterArgs Default => new NotificationCenterArgs();
        public NotificationPresentation PresentationOptions { get; set; }
        public string AndroidChannelId { get; set; }
        public string AndroidChannelName { get; set; }
        public string AndroidChannelDescription { get; set; }
        public string AndroidSmallIcon { get; set; }
    }

    public enum NotificationsPermissionStatus { RequestPending, Granted, Denied }

    public class NotificationsPermissionRequest
    {
        public NotificationsPermissionStatus Status => NotificationsPermissionStatus.Granted;
    }

    public struct Notification
    {
        public int? Identifier { get; set; }
        public string Title { get; set; }
        public string Text { get; set; }
        public bool ShowInForeground { get; set; }
    }

    public interface NotificationSchedule { }

    public struct NotificationIntervalSchedule : NotificationSchedule
    {
        public NotificationIntervalSchedule(TimeSpan interval, bool repeats = false)
        {
            Interval = interval;
            Repeats = repeats;
        }

        public TimeSpan Interval { get; set; }
        public bool Repeats { get; set; }
    }

    public static class NotificationCenter
    {
        public static void Initialize(NotificationCenterArgs args) { }
        public static NotificationsPermissionRequest RequestPermission() => new NotificationsPermissionRequest();
        public static int ScheduleNotification<T>(Notification notification, T schedule) where T : NotificationSchedule => 0;
        public static void CancelAllScheduledNotifications() { }
        public static void CancelAllDeliveredNotifications() { }
        public static void ClearBadge() { }
        public static void OpenNotificationSettings(NotificationSettingsSection section = NotificationSettingsSection.Application) { }
    }

    // Editor (assembly Unity.Notifications của package)
    public enum NotificationIconType { Small = 0, Large = 1 }

    public class NotificationSettings
    {
        public static class AndroidSettings
        {
            public static bool RescheduleOnDeviceRestart { get; set; }
            public static void AddDrawableResource(string id, UnityEngine.Texture2D image, NotificationIconType type) { }
            public static void ClearDrawableResources() { }
        }

        public static class iOSSettings
        {
            public static bool RequestAuthorizationOnAppLaunch { get; set; }
            public static bool AddRemoteNotificationCapability { get; set; }
            public static bool UseAPSReleaseEnvironment { get; set; }
        }
    }
}

// trang tài liệu của package: Unity.Notifications.iOS.AuthorizationRequest / iOSNotificationCenter
namespace Unity.Notifications.iOS
{
    using System;

    [Flags]
    public enum AuthorizationOption { Badge = 1, Sound = 1 << 1, Alert = 1 << 2 }

    public class AuthorizationRequest : IDisposable
    {
        public AuthorizationRequest(AuthorizationOption authorizationOption, bool registerForRemoteNotifications) { }
        public bool IsFinished => true;
        public bool Granted => true;
        public string Error => "";
        public string DeviceToken => "";
        public void Dispose() { }
    }

    public class iOSNotification { }

    public class iOSNotificationCenter
    {
        public delegate void NotificationReceivedCallback(iOSNotification notification);
        public static event NotificationReceivedCallback OnRemoteNotificationReceived { add { } remove { } }
    }
}

namespace UnityEngine.Experimental.Rendering
{
    public enum GraphicsFormat { None = 0, R8G8B8_SRGB = 3 }
}

namespace UnityEngine
{
    public class AndroidJavaObject : IDisposable
    {
        public AndroidJavaObject(string className, params object[] args) { }
        public void Call(string methodName, params object[] args) { }
        public T Call<T>(string methodName, params object[] args) => default;
        public void CallStatic(string methodName, params object[] args) { }
        public T CallStatic<T>(string methodName, params object[] args) => default;
        public T GetStatic<T>(string fieldName) => default;
        public void Dispose() { }
    }

    public delegate void AndroidJavaRunnable();

    public sealed class AndroidJavaClass : AndroidJavaObject { public AndroidJavaClass(string className) : base(className) { } }
}

namespace UnityEngine.Android
{
    public struct Permission
    {
        public const string ExternalStorageWrite = "android.permission.WRITE_EXTERNAL_STORAGE";
        public static bool HasUserAuthorizedPermission(string permission) => true;
        public static void RequestUserPermission(string permission, PermissionCallbacks callbacks) { }
    }

    public sealed class PermissionCallbacks
    {
        public event Action<string> PermissionGranted { add { } remove { } }
        public event Action<string> PermissionDenied { add { } remove { } }
    }
}

namespace UnityEditor.Android
{
    public interface IPostGenerateGradleAndroidProject { int callbackOrder { get; } void OnPostGenerateGradleAndroidProject(string path); }
}

namespace AOT
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class MonoPInvokeCallbackAttribute : Attribute { public MonoPInvokeCallbackAttribute(Type type) { } }
}

namespace UnityEditor.Callbacks
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class PostProcessBuildAttribute : Attribute { public PostProcessBuildAttribute(int callbackOrder) { } }
}

namespace UnityEditor.iOS.Xcode
{
    public class PlistElementDict { public void SetString(string key, string val) { } }

    public class PlistDocument
    {
        public PlistElementDict root = new PlistElementDict();
        public void ReadFromFile(string path) { }
        public void WriteToFile(string path) { }
    }

    public class PBXProject
    {
        public static string GetPBXProjectPath(string buildPath) => buildPath;
        public void ReadFromFile(string path) { }
        public void WriteToFile(string path) { }
        public string GetUnityFrameworkTargetGuid() => null;
        public void AddFrameworkToProject(string targetGuid, string framework, bool weak) { }
    }
}
