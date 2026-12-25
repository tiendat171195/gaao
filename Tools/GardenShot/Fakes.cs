using System;
using PawAI.Garden;
using UnityEngine;

// Lớp nặng của game không cần cho ảnh vườn: chỉ giữ đúng tên + hàm được gọi.
namespace PawAI.Battle.View
{
    /// <summary>Nhân vật trong ảnh (bé thú): model FBX + bề cao, engine.js nạp lúc tô.</summary>
    public sealed class ActorModel : MonoBehaviour
    {
        public string Path;
        public float Height;
        public Color? Fur;
        public Mesh Rig() => null;
        public Transform[] Bones() => null;
    }
}

namespace PawAI.Garden.View
{
    public sealed class PondBathView { public float WetAny => 0f; }
    public sealed class PetAvatar { public void PlayEat() { } }

    public sealed class PetController : MonoBehaviour
    {
        public bool IsFree => true;
        public bool IsSleeping => false;
        public bool InMeal => false;
        public PondBathView Bath => null;
        public PetAvatar Avatar => null;
        public void Admire(Vector3 at) { }
        public void Cheer(int n) { }
        public void Refuse() { }
        public void MoveTo(Vector3 at) { }
        public bool IsGoingTo(Vector3 at, float r) => false;
        public void ServeMeal(FoodKind k, Vector3 at, Color? tint = null, bool record = true, string fruit = null) { }
    }

    public sealed class WeatherView : MonoBehaviour
    {
        public WeatherNow Now;
        public float Wet;
        public bool Paused;
    }

    public sealed class GardenSwimFx : MonoBehaviour
    {
        public static GardenSwimFx Create(Transform parent, GardenScenery scenery, Func<PetController> pet) => new GameObject("SwimFx").AddComponent<GardenSwimFx>();
        public void Step(float dt) { }
    }

    public static class GardenUi
    {
        public static void Toast(string text, float seconds = 2f) { }
        public static void ShowChoice(string title, string body, string[] labels, Action<int> pick, bool[] enabled = null) { }
        public static void ShowCrop(string title, PawAI.Core.Unity.UiIcon icon, float grown, float[] marks, string[] names, string now, string left, float moisture, string soil, string note) { }
    }

    /// <summary>Món thêm trên thẻ cho ăn (thật ở GardenInputRouter.cs, không biên dịch ở đây).</summary>
    public sealed class FeedOption
    {
        public string Name, Sub;
        public PawAI.Core.Unity.UiIcon Icon;
        public Action Pick;
    }

    public static class PetTalkView { public static string DishColor(int i) => "#FFFFFF"; }

    /// <summary>Tập tính của bé: ảnh vườn chỉ cần tên cho góc cát (GardenToilet).</summary>
    public sealed class GardenHabits : MonoBehaviour
    {
        public event Action<PawAI.Core.ToiletMess> MessMade { add { } remove { } }
        public bool ToiletSignal => false;
        public Func<SandView> Sand { get; set; }
        public Vector3? PetAt => null;
        public bool PlaySand() => false;
    }

    /// <summary>Chữ 3D: engine.js không vẽ (không có phông); Raster vẽ dòng nào có ảnh chữ viết sẵn.</summary>
    public static class MemorialView
    {
        public static TextMesh Text3D(Transform parent, Vector3 localPos, string text, float height, Color color, FontStyle style)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.color = color;
            tm.characterSize = height;   // ở đây = cỡ chữ (m), Raster đọc
            return tm;
        }
    }
}

namespace UnityEngine
{
    public sealed class ParticleSystemRenderer : Renderer { }
}

namespace PawAI.Core.Unity
{
    /// <summary>Tên icon mà mã vườn nhắc tới (ảnh vườn không vẽ giao diện).</summary>
    public enum UiIcon { Flame, Bowl, Strawberry, Carrot, Blueberry, Pumpkin }
}

namespace UnityEngine.Rendering.Universal
{
    public sealed class FloatParameter { public float value { get; set; } }
    public sealed class ColorAdjustments { public FloatParameter saturation { get; } = new FloatParameter { value = 8f }; }
}

namespace PawAI.Pet.View
{
    /// <summary>Không có tiếng ở đây.</summary>
    public static class PetVoicePlayer
    {
        public static void Play(PawAI.Pet.VoiceMood mood, float volume = 1f) { }
        public static void Echo(float volume, float pan) { }
    }
}
