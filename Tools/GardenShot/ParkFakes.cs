using System;
using System.Collections.Generic;
using System.Reflection;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Garden;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

// ParkStage chạy thật trong GardenShot -park -play; phần uGUI, hình khớp xương, tiếng thay bằng bản rút gọn cùng tên hàm.
namespace PawAI.Garden.View
{
    public sealed class VisitGuest
    {
        public string Name;
        public PetDna Dna;
        public GrowthLook Look;
        public AccessoryKind Accessory;
        public EvolutionStage Stage;
        public PetWays Ways;
    }

    public static class VisitHud { public static string NameOf(MeetAct a) => a.ToString(); }

    public class FakeAvatar : DispatchProxy
    {
        public Transform Pet;
        public float Tall;
        public AvatarPose Pose;

        protected override object Invoke(MethodInfo m, object[] args)
        {
            if (m.Name == "get_HeadTop") return Pet.position + Pet.rotation * new Vector3(0f, Tall, Tall * 0.3f);
            if (m.Name == "get_MouthPosition") return Pet.position + Pet.rotation * new Vector3(0f, Tall * 0.6f, Tall * 0.55f);
            if (m.Name == "SetPose") Pose = (AvatarPose)args[0];
            return m.ReturnType.IsValueType && m.ReturnType != typeof(void) ? Activator.CreateInstance(m.ReturnType) : null;
        }
    }

    public sealed class FakeFull
    {
        public void GetUp() { }
        public void SetProwl(float k) { }
        public void SetHeld(float sit = 0f, float belly = 0f) { }
        public void PlayLeap(float s) { }
    }

    public sealed class FakeFx { public void Hearts(int n) { } }
    public sealed class FakeSteps { public float Volume, Wet; }

    public sealed class PlayActor
    {
        public static readonly List<string> Log = new List<string>();
        public Transform Root;
        public IPetAvatar Avatar;
        public FakeFull Full;
        public FakeFx Fx = new FakeFx();
        public FakeSteps Steps = new FakeSteps();
        public float Reach = 0.4f, Loud = 1f;
        public bool Busy, Floored;
        public Manner Manner;
        public float Glad => 0f;
        public bool Turned => false;
        public bool Glancing => false;
        private PetWays _ways;
        private string _name;

        public static PlayActor Create(Transform parent, string name, VisitGuest g, Camera cam, Func<Vector3, StepGround> ground, float steps)
        {
            bool baby = g.Stage <= EvolutionStage.Baby;
            var a = new PlayActor { Root = new GameObject(name).transform, _name = g.Name, _ways = g.Ways, Manner = g.Ways?.Manner };
            a.Root.SetParent(parent, false);
            a.Avatar = DispatchProxy.Create<IPetAvatar, FakeAvatar>();
            var f = (FakeAvatar)(object)a.Avatar;
            f.Pet = a.Root;
            f.Tall = baby ? 0.42f : 0.62f;
            GardenShot.ParkPreview.Cat(a.Root, Vector3.zero, Vector3.forward, baby, Math.Abs(g.Name.Length) % 4);
            return a;
        }

        public static float Pace(GardenConfig cfg, EvolutionStage stage, bool run, PetWays ways = null) => (run ? cfg.RunSpeed : cfg.WalkSpeed) * (ways?.Manner.Pace ?? 1f);
        public void Measure(float k) { }
        public void Tick(float dt) { }
        public AvatarLook Look(float enjoy, bool asleep, bool moving) => default;
        public void Hush() { }
        public void React() => Log.Add(_name + ":đáp " + (Manner == null ? "chung" : MannerRules.Word(Manner.Tap)));
        public bool Quirk(RitualCue cue)
        {
            int act = _ways?.ActAt(cue) ?? -1;
            if (act >= 0) Log.Add(_name + ":nết " + RitualRules.Label((int)cue, act));
            return act >= 0;
        }
        public void Play(MeetBeat b) => Log.Add(_name + ":" + b.Cue);
        public void Emote(PetEmote e, float s) => Log.Add(_name + ":" + e);
        public void Trick(TrickKind k) => Log.Add(_name + ":" + k);
        public void Sound(SoundId id, float v) { }
        public void Voice(VoiceMood m, float v) { }
        public float Touch(Vector2 at, float r) => float.PositiveInfinity;
    }
}

namespace PawAI.Walk.View
{
    public static class Ui { public static bool OverUi(Vector2 p) => false; }

    public sealed class WalkFadeOut { public static void Begin(float s) { } }

    public sealed class ParkCard { public string Title, Sub, Friend; }

    public sealed class ParkHud : MonoBehaviour
    {
        public static ParkHud Last;
        public readonly Dictionary<int, string> Names = new Dictionary<int, string>();
        public string Line, Invited, Info;
        public event Action Home, Stop, Befriend;
        public event Action<int> Said, Place;
        public event Action<MeetAct> Asked;
        public event Action<bool> Answered;
        public bool Covered => true;
        public bool PanelOpen => false;
        public bool CardOpen => false;
        public static ParkHud Create(Transform parent) => Last = new GameObject("ParkUI").AddComponent<ParkHud>();
        public void Press(int spot) => Place?.Invoke(spot);
        public void Speak(int k) => Said?.Invoke(k);
        public void Reply(bool yes) => Answered?.Invoke(yes);
        public void Ask(MeetAct a) => Asked?.Invoke(a);
        public void Quit() { Stop?.Invoke(); Befriend?.Invoke(); }
        public void Exit() => Home?.Invoke();
        public void SetFade(float a, float s, string t) { }
        public void FadeText(string t) { }
        public void Note(string t) => Console.WriteLine("  báo: " + t);
        public void Status(string t) => Info = t;
        public void SpotCount(int i, int n) { }
        public void ClosePanels() { }
        public void ShowCard(ParkCard c) { }
        public void Invite(string t, float left) => Invited = t;
        public void Tell(string t, bool playing) => Line = t;
        public void AddPet(int n, string t, bool friend) => Names[n] = t;
        public void RemovePet(int n) => Names.Remove(n);
        public void ClearPets() => Names.Clear();
        public void Bubble(int n, string t) => Console.WriteLine("  " + n + " nói: " + t);
        public void PlacePet(int n, Camera c, Vector3 at, float far) { }
        public void PlaceSpot(int i, Camera c, Vector3 at, bool on) { }
    }
}
