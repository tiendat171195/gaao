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
        public BoardMind Mind;
    }

    public static class Ui { public static bool OverUi(Vector2 p) => false; }
    public static class UiTheme { public static readonly Color InkAccent = Color.black; }

    public static class VisitHud { public static string NameOf(MeetAct a) => a.ToString(); }

    /// <summary>Bảng tên trên đầu bé: chỉ nhớ bé nào tên gì.</summary>
    public sealed class PetTags
    {
        public readonly Dictionary<int, string> Names = new Dictionary<int, string>();
        public void Add(int n, string text, bool friend) => Names[n] = text;
        public void Remove(int n) => Names.Remove(n);
        public void Clear() => Names.Clear();
        public void Pick(int n) { }
        public void Place(int n, Camera cam, Vector3 head, float far) { }
    }

    /// <summary>Lớp nổi trên đầu các bé (G116): ở đây chỉ ghi lại ai đang nghĩ gì (BoardPreview -visit).</summary>
    public sealed class YardOverlay
    {
        public readonly PetThought[] Clouds = new PetThought[2];
        public readonly bool[] Dots = new bool[2];
        public readonly List<string> Log = new List<string>();
        public PetTags Tags { get; } = new PetTags();
        public void Nature(int who, Color eye, Personality p) { }
        public void TickCloud(int who, Camera cam, Vector3 head, float dt) { }
        public void Think(int who, PetThought t, bool busy)
        {
            if (t == Clouds[who] && busy == Dots[who] && (t == null || t.Words == null)) return;
            Clouds[who] = t;
            Dots[who] = busy;
            Log.Add("mây " + who + ": " + (t == null ? "tan" : (t.Board != null ? "bàn cờ " + string.Concat(Array.ConvertAll(t.Board.Cells, c => c == 1 ? "X" : c == 2 ? "O" : ".")) : string.Join(" ", t.Pics)) + (busy ? " ..." : "") + (t.Words != null ? " \"" + t.Words + "\"" : "")));
        }
    }

    /// <summary>YardCrew chỉ hỏi vườn mấy thứ này; ở đây dựng thẳng bằng hàm tạo nhận từng món.</summary>
    public sealed class GardenScene : MonoBehaviour
    {
        public Camera Camera => null;
        public GardenLayout Layout => null;
        public GardenScenery Scenery => null;
        public GardenGateView Gate => null;
    }

    public class FakeAvatar : DispatchProxy
    {
        public Transform Pet;
        public float Tall;
        public AvatarPose Pose;
        public PosedBody Body = new PosedBody();

        protected override object Invoke(MethodInfo m, object[] args)
        {
            if (m.Name == "get_HeadTop") return Pet.position + Pet.rotation * new Vector3(0f, Tall, Tall * 0.3f);
            if (m.Name == "get_MouthPosition") return Pet.position + Pet.rotation * new Vector3(0f, Tall * 0.6f, Tall * 0.55f);
            if (m.Name == "SetPose") Body.Pose = Pose = (AvatarPose)args[0];
            return m.ReturnType.IsValueType && m.ReturnType != typeof(void) ? Activator.CreateInstance(m.ReturnType) : null;
        }
    }

    /// <summary>Hình bé theo dáng (Raster không chạy khung xương): mỗi dáng 1 model bẻ sẵn bằng fbx_pose.py, không có thì đứng thẳng. Dáng do lệnh thật của game quyết.</summary>
    public sealed class PosedBody
    {
        private readonly Dictionary<string, GameObject> _all = new Dictionary<string, GameObject>();
        public AvatarPose Pose;
        public float Sit, Belly, Prowl, CueT;
        public string Cue;

        public void Add(string pose, GameObject go)
        {
            _all[pose] = go;
            go.SetActive(pose == "stand");
        }

        public void Tick(float dt)
        {
            CueT -= dt;
            string want = Pose == AvatarPose.Sleep ? "sleep" : Pose == AvatarPose.Run ? "run" : Pose == AvatarPose.Walk ? "walk" : CueT > 0f ? Cue : Belly > 0.5f ? "belly" : Sit > 0.5f ? "sit" : Prowl > 0.4f ? "bow" : "stand";
            if (!_all.ContainsKey(want)) want = "stand";
            foreach (KeyValuePair<string, GameObject> p in _all)
                if (p.Value.activeSelf != (p.Key == want)) p.Value.SetActive(p.Key == want);
        }
    }

    public sealed class FakeFull
    {
        public PosedBody Body;
        public void GetUp() { }
        public void SetProwl(float k) => Body.Prowl = k;
        public void SetHeld(float sit = 0f, float belly = 0f)
        {
            Body.Sit = sit;
            Body.Belly = belly;
        }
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
        public Vector3 Nudge => Vector3.zero;
        public bool Busy, Floored;
        public Manner Manner;
        public float Glad => 0f;
        public bool Turned => false;
        public bool Glancing => false;
        public PetWays Ways => _ways;
        private PetWays _ways;
        private PosedBody _body;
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
            int coat = Math.Abs(g.Name.Length) % 4;
            a._body = f.Body;
            a._body.Add("stand", GardenShot.ParkPreview.Cat(a.Root, Vector3.zero, Vector3.forward, baby, coat));
            if (!baby)
                foreach (string pose in new[] { "sit", "belly", "sleep", "walk", "run", "lick", "sing", "bow", "paw" })
                {
                    GameObject p = GardenShot.ParkPreview.Cat(a.Root, Vector3.zero, Vector3.forward, false, coat, "Posed/" + pose);
                    if (p != null) a._body.Add(pose, p);
                }
            a.Full = new FakeFull { Body = a._body };
            return a;
        }

        public static float Pace(GardenConfig cfg, EvolutionStage stage, bool run, PetWays ways = null) => (run ? cfg.RunSpeed : cfg.WalkSpeed) * (ways?.Manner.Pace ?? 1f);
        public void Measure(float k) { }
        public void Tick(float dt) => _body.Tick(dt);
        public AvatarLook Look(float enjoy, bool asleep, bool moving) => default;
        public void Hush() { }
        public void Later(float seconds, Action act) => act();
        public void React() => Log.Add(_name + ":đáp " + (Manner == null ? "chung" : MannerRules.Word(Manner.Tap)));
        public bool Quirk(RitualCue cue)
        {
            int act = _ways?.ActAt(cue) ?? -1;
            if (act >= 0) Log.Add(_name + ":nết " + RitualRules.Label((int)cue, act));
            return act >= 0;
        }
        public void Play(MeetBeat b)
        {
            Log.Add(_name + ":" + b.Cue);
            string pose = b.Cue == MeetCue.LickOnce ? "lick" : b.Cue == MeetCue.Call ? "sing" : b.Cue == MeetCue.Dig || b.Cue == MeetCue.Scratch ? "paw" : null;
            if (pose == null) return;
            _body.Cue = pose;
            _body.CueT = 1.2f;
        }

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
