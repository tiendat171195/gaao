using System;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>1 bé trong buổi gặp mặt: đủ để dựng hình (không cần biết gì về bạn bè / mạng).</summary>
    public sealed class VisitGuest
    {
        public string Name;
        public PetDna Dna;
        public GrowthLook Look;
        public AccessoryKind Accessory;
        public EvolutionStage Stage;
    }

    /// <summary>
    /// Hình 1 bé đang chơi với bé khác, dùng chung cho vườn nhà bạn (G103) và công viên (G105): gốc (chỗ đứng) → thân (nhún tới / lùi lúc vồ, trúng đòn) → hình.
    /// Ai đi đâu, làm gì do nơi gọi quyết; lớp này chỉ diễn cử chỉ + tiếng.
    /// </summary>
    public sealed class PlayActor
    {
        private float _lunge, _lungeT, _lungeFor = 1f, _busy;
        private Camera _cam;

        private PlayActor() { }

        public Transform Root { get; private set; }
        public Transform Body { get; private set; }
        public IPetAvatar Avatar { get; private set; }

        /// <summary>Hình đủ khớp; null = hình tạm.</summary>
        public SpeciesAvatar Full { get; private set; }
        public PetMoodFx Fx { get; private set; }
        public PetBodyAudio Steps { get; private set; }
        public EvolutionStage Stage { get; private set; }

        /// <summary>Từ tâm bé tới mũi, đo trên hình thật (m).</summary>
        public float Reach { get; private set; } = 0.4f;

        /// <summary>Đang dở 1 cử chỉ.</summary>
        public bool Busy => _busy > 0f || _lungeT > 0f;
        public bool Floored => Full != null && Full.Floored;

        /// <summary>Nghe to cỡ nào (0..1): bé ở xa máy quay thì nhỏ dần.</summary>
        public float Loud { get; set; } = 1f;

        public static PlayActor Create(Transform parent, string name, VisitGuest g, Camera cam, Func<Vector3, StepGround> ground, float steps)
        {
            var a = new PlayActor { Stage = g.Stage, _cam = cam, Root = Prim.Group(parent, name) };
            a.Body = Prim.Group(a.Root, "Body");
            var host = new GameObject("Pet");
            host.transform.SetParent(a.Body, false);
            a.Avatar = PetAvatarFactory.Create(host, g.Dna, PetController.UsePlaceholder);
            a.Full = a.Avatar as SpeciesAvatar;
            a.Avatar.SetGrowth(g.Look);
            AccessoryView.Attach(a.Avatar, g.Accessory);
            a.Fx = host.AddComponent<PetMoodFx>();
            a.Fx.Init(a.Avatar);
            a.Steps = PetBodyAudio.Attach(host, a.Avatar, ground, steps);
            a.Measure(1f);
            return a;
        }

        /// <summary>Tốc độ đi / chạy của bé ở tuổi này.</summary>
        public static float Pace(GardenConfig cfg, EvolutionStage stage, bool run)
        {
            float[] by = cfg.AgeSpeed;
            return (run ? cfg.RunSpeed : cfg.WalkSpeed) * (by == null || by.Length == 0 ? 1f : by[Mathf.Min((int)stage, by.Length - 1)]);
        }

        /// <summary>Đo từ tâm bé tới mũi trên hình thật (bé nhỏ, bé lớn, béo gầy khác nhau) để 2 bé chạm mũi đúng chỗ.</summary>
        public void Measure(float k)
        {
            Vector3 d = Avatar.MouthPosition - Root.position;
            d.y = 0f;
            Reach = Mathf.Lerp(Reach, Mathf.Clamp(d.magnitude, 0.15f, 0.9f), k);
        }

        /// <summary>Gọi mỗi khung hình: nhún tới / lùi, đếm cử chỉ.</summary>
        public void Tick(float dt)
        {
            _busy = Mathf.Max(0f, _busy - dt);
            if (_lungeT > 0f) _lungeT = Mathf.Max(0f, _lungeT - dt / _lungeFor);
            Body.localPosition = new Vector3(0f, 0f, _lunge * Mathf.Sin(_lungeT * Mathf.PI));
        }

        /// <summary>1 nhịp của <see cref="PlayDate"/>.</summary>
        public void Play(MeetBeat b)
        {
            switch (b.Cue)
            {
                case MeetCue.Sniff:
                    Lunge(0.03f, 0.5f);
                    Sound(SoundId.Sniff, 0.3f);
                    break;
                case MeetCue.Hop:
                    Avatar.PlayHop();
                    Voice(VoiceMood.Happy, 0.28f);
                    break;
                case MeetCue.Wiggle:
                    Emote(PetEmote.ButtWiggle, 0.6f);
                    break;
                case MeetCue.Pounce:
                    Full?.PlayAttack(AttackMotion.Pounce, 0.2f);
                    Lunge(Reach * 0.5f, 0.45f);
                    Sound(SoundId.Pounce, 0.35f);
                    break;
                case MeetCue.Swipe:
                    Emote(b.Arg == 0 ? PetEmote.SwipeLeft : PetEmote.SwipeRight, 0.34f);
                    Lunge(Reach * 0.18f, 0.3f);
                    Sound(SoundId.WhooshQuick, 0.3f);
                    break;
                case MeetCue.Hit:   // đùa thôi: đệm thịt vỗ "bộp", không đau
                    Lunge(-Reach * 0.2f, 0.28f);
                    Sound(SoundId.PatSoft, 0.55f);
                    if (UnityEngine.Random.value < 0.4f) Voice(VoiceMood.Surprise, 0.25f);
                    break;
                case MeetCue.Dodge:
                    Full?.PlayLeap(0.3f);
                    Sound(SoundId.WhooshQuick, 0.22f);
                    break;
                case MeetCue.Tumble:
                    Trick(TrickKind.Roll);
                    Sound(SoundId.LandSoft, 0.5f);
                    break;
                case MeetCue.Tag:
                    Voice(VoiceMood.Happy, 0.35f);
                    break;
                case MeetCue.LickOnce:
                    Emote(PetEmote.LickLips, 0.58f);
                    Lunge(0.05f, 0.5f);
                    Sound(SoundId.LapOne, 0.28f);
                    break;
                case MeetCue.Hearts:
                    Fx.Hearts(Mathf.Max(1, b.Arg));
                    break;
                case MeetCue.Refuse:
                    Avatar.PlayRefuse();
                    Voice(VoiceMood.Refuse, 0.35f);
                    break;
                case MeetCue.Call:
                    Avatar.PlayCry();
                    Voice(UnityEngine.Random.value < 0.5f ? VoiceMood.Hello : VoiceMood.Talk, 0.42f);
                    break;
                case MeetCue.Trick:
                    Trick((TrickKind)b.Arg);
                    break;
                case MeetCue.ShakeOff:
                    Emote(PetEmote.ShakeOff, 0.8f);
                    Sound(SoundId.ShakeFur, 0.35f);
                    break;
                case MeetCue.Yawn:
                    Avatar.PlayYawn();
                    Voice(VoiceMood.Sleepy, 0.35f);
                    break;
                case MeetCue.Pant:
                    Emote(PetEmote.LickLips, 1f);
                    Sound(SoundId.Sigh, 0.3f);
                    break;
            }
        }

        public void Emote(PetEmote e, float seconds)
        {
            Avatar.PlayEmote(e, seconds);
            _busy = Mathf.Max(_busy, seconds);
        }

        public void Trick(TrickKind kind)
        {
            Avatar.PlayTrick(kind);
            _busy = 1.5f;
        }

        public void Lunge(float by, float seconds)
        {
            _lunge = by;
            _lungeT = 1f;
            _lungeFor = seconds;
        }

        public void Sound(SoundId id, float volume)
        {
            if (Loud > 0.03f) Sfx.PlayVaried(id, volume * Loud);
        }

        /// <summary>Bé kêu đúng giọng tuổi của bé đó, nghe lệch về phía bé đứng trên màn hình.</summary>
        public void Voice(VoiceMood mood, float volume)
        {
            if (Loud <= 0.03f) return;
            float pan = _cam != null && Screen.width > 0 ? Mathf.Clamp(_cam.WorldToScreenPoint(Root.position).x / Screen.width * 2f - 1f, -1f, 1f) * 0.5f : 0f;
            PetVoicePlayer.PlayFor(Stage, mood, volume * Loud, pan);
        }

        /// <summary>Ngón tay ở `at` có trúng bé không: trả khoảng cách trên màn hình, không trúng = vô cực.</summary>
        public float Touch(Vector2 at, float radius)
        {
            Vector3 c = (Avatar.HeadTop + Root.position) * 0.5f, p = _cam.WorldToScreenPoint(c);
            if (p.z <= 0f) return float.PositiveInfinity;
            float size = (_cam.WorldToScreenPoint(c + _cam.transform.right * 0.45f) - p).magnitude, d = Vector2.Distance(at, new Vector2(p.x, p.y));
            return d > Mathf.Max(radius, size) ? float.PositiveInfinity : d;
        }
    }
}
