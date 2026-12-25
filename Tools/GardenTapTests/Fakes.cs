using System;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Pet;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

// Phần của game mà bài chạm không cần: chỉ giữ đúng tên + hàm được gọi.
namespace PawAI.Garden.View
{
    /// <summary>
    /// Thân bé rút gọn: vùng chạm, chỗ đứng và cách chuyển lệnh sang PetBrain chép theo PetController thật (Spawn, UpdatePerch, Tap, MoveTo, GoTo, ZoneAt).
    /// </summary>
    public sealed class PetController : MonoBehaviour
    {
        private static readonly Vector3 ColCenter = new Vector3(0f, 0.5f, 0.1f);
        public PetBrain Brain;
        public Vector3? BenchSeat;
        public int Taps;
        private CapsuleCollider _col;
        private Vector3 _perch;

        public static PetController Spawn(PetBrain brain, Vector3 at)
        {
            var go = new GameObject("Pet");
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var pc = go.AddComponent<PetController>();
            pc.Brain = brain;
            pc._col = go.AddComponent<CapsuleCollider>();
            pc._col.direction = 2;
            pc._col.center = ColCenter;
            pc._col.radius = 0.45f;
            pc._col.height = 1.5f;
            return pc;
        }

        /// <summary>1 khung hình: bộ não nghĩ, thân đi thẳng tới đích, ngủ trên ghế / trong chòi thì hình + vùng chạm nhảy lên đó.</summary>
        public void Step(float dt, GardenConfig cfg)
        {
            NVec2 p = transform.position.ToGround();
            Brain.Update(dt, p);
            if (Brain.IsMoving)
            {
                NVec2 d = Brain.Target - p;
                float len = d.Length(), go = (Brain.Run ? cfg.RunSpeed : cfg.WalkSpeed) * dt;
                transform.position = (len <= go ? Brain.Target : p + d / len * go).ToGarden();
            }
            _perch = Vector3.zero;
            Vector3? on = !IsSleeping ? null : SleepingAt == SleepPlace.Hut ? GardenBuilder.BedNest : SleepingAt == SleepPlace.Bench ? BenchSeat : null;
            if (on.HasValue) _perch = on.Value - transform.position;
            _col.center = ColCenter + transform.InverseTransformPoint(transform.position + _perch);
        }

        public bool IsSleeping => Brain.Activity == PetActivity.Sleeping;
        public SleepPlace SleepingAt => Brain.SleepingAt;
        public Vector3 BodyCenter => transform.position + _perch + Vector3.up * 0.5f;
        public void Tap() { Taps++; Brain.OnTapped(); }
        public bool MoveTo(Vector3 g) => Brain.CommandMoveTo(g.ToGround(), transform.position.ToGround());
        public bool GoTo(Vector3 g, out ZoneType zone) => Brain.CommandGoTo(g.ToGround(), transform.position.ToGround(), out zone);
        public bool GoToZone(ZoneType z) => Brain.CommandUseZone(z, transform.position.ToGround());
        public ZoneType ZoneAt(Vector3 g) => Brain.ZoneAtTap(g.ToGround());

        public bool Attend(float s) => false;
        public void Refuse() { }
        public void BeginStroke() { }
        public void StrokeAt(Vector3 at, int passes) { }
        public void EndStroke() { }
        public void BeginLead(Vector3 g) { }
        public void LeadTo(Vector3 g) { }
        public void EndLead(Vector3 g) { }
        public MealService Meals => null;
        public bool InMeal => false;
        public bool IsIll => false;
        public bool TryServe(FoodKind k, Vector3 at) => false;
    }

    public static class GardenUi
    {
        public static string Last;
        public static bool CapturesInput => false;
        public static bool IsOpen => false;
        public static void Toast(string text, float seconds = 2f) => Last = text;
        public static void ShowChoice(string title, string body, string[] labels, Action<int> pick, bool[] enabled = null, PawAI.Core.Unity.UiIcon[] icons = null) { }
        public static void ShowTiles(string title, string body, string[] names, string[] subs, PawAI.Core.Unity.UiIcon[] icons, Action<int> pick, int hot = -1, string badge = null, int split = -1, string splitTitle = null) { }
    }

    public sealed class EggView : MonoBehaviour { }
    public sealed class MemorialStone : MonoBehaviour { }
    public sealed class TreasureSpotView : MonoBehaviour { public int Index; }
    public sealed class DecorHandle : MonoBehaviour { public DecorKind Kind; }
    public sealed class FarmHandle : MonoBehaviour { public int Plot; }
    public sealed class ToyHandle : MonoBehaviour { public ToyKind Kind; public object Bubble; }
    public sealed class MealView : MonoBehaviour { public static MealView Create(Transform p, FoodKind k, Vector3 at) => new GameObject("Meal").AddComponent<MealView>(); }

    public sealed class ToyPlayground : MonoBehaviour
    {
        public void BubbleTap(object b) { }
        public void BallTap() { }
        public void BallGrab() { }
        public void BallHold(Vector3 g) { }
        public void BallThrow() { }
        public void FeatherGrab(Vector3 g) { }
        public void FeatherHold(Vector3 g) { }
        public void FeatherRelease() { }
        public void MachineTap() { }
    }

    public static class ShadowRange { public static void Fit(Camera cam, float groundY) { } public static void Reset() { } }

    public static class MemorialView
    {
        public static TextMesh Text3D(Transform parent, Vector3 localPos, string text, float height, Color color, FontStyle style) => new GameObject("Text").AddComponent<TextMesh>();
    }
}

namespace PawAI.Core.Unity
{
    public enum UiIcon { Coin, Close, Bowl, Fish, Milk, Apple, Kibble, Pate, Porridge }
    public static class Ui { public static bool OverUi(Vector2 p) => false; }
}

namespace PawAI.Battle.View
{
    public sealed class ActorModel
    {
        public UnityEngine.Mesh Rig() => null;
        public UnityEngine.Transform[] Bones() => null;
    }
}
