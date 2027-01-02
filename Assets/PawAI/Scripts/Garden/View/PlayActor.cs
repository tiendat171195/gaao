using System;
using System.Collections.Generic;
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

        /// <summary>G111: nét riêng của bé. null = chưa biết, bé đi dáng chung.</summary>
        public PetWays Ways;

        /// <summary>G113: khôn cỡ nào lúc chơi cờ ca-rô. null = đoán theo tính nết.</summary>
        public BoardMind Mind;
    }

    /// <summary>
    /// Hình 1 bé đang chơi với bé khác, dùng chung cho vườn nhà bạn (G103) và công viên (G108): gốc (chỗ đứng) → thân (nhún tới / lùi lúc vồ, trúng đòn) → hình.
    /// Ai đi đâu, làm gì do nơi gọi quyết; lớp này chỉ diễn cử chỉ + tiếng.
    /// </summary>
    public sealed class PlayActor
    {
        private float _lunge, _lungeT, _lungeFor = 1f, _busy, _glad, _turned, _clock;
        private readonly List<KeyValuePair<float, Action>> _later = new List<KeyValuePair<float, Action>>();
        private Camera _cam;
        private Func<AvatarLook, AvatarLook> _dress;

        private PlayActor() { }

        public Transform Root { get; private set; }
        public Transform Body { get; private set; }
        public IPetAvatar Avatar { get; private set; }

        /// <summary>Hình đủ khớp; null = hình tạm.</summary>
        public SpeciesAvatar Full { get; private set; }
        public PetMoodFx Fx { get; private set; }
        public PetBodyAudio Steps { get; private set; }
        public EvolutionStage Stage { get; private set; }

        /// <summary>G111: nét riêng / dáng điệu của bé (null = dáng chung).</summary>
        public PetWays Ways { get; private set; }
        public Manner Manner => Ways?.Manner;

        /// <summary>Đang lim dim vì được cưng 0..1; đang quay lưng làm ngơ.</summary>
        public float Glad => Mathf.Clamp01(_glad);
        public bool Turned => _turned > 0f;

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
            a.Ways = g.Ways;
            a._clock = UnityEngine.Random.Range(0f, MannerRules.GazeCycle);
            if (a.Full != null && g.Ways != null)
            {
                Species species = g.Dna != null ? (Species)g.Dna.Species : PetVoicePlayer.Species;
                a.Full.IdleTaste = roll => MannerRules.PickIdle(g.Ways.Manner, species, roll);
                a.Full.IdleRest = () => g.Ways.Manner.Rest;
            }
            AccessoryView.Attach(a.Avatar, g.Accessory);
            a.Fx = host.AddComponent<PetMoodFx>();
            a.Fx.Init(a.Avatar);
            a.Steps = PetBodyAudio.Attach(host, a.Avatar, ground, steps);
            a.Measure(1f);
            return a;
        }

        /// <summary>
        /// G116: dùng luôn bé thật đang sống trong vườn nhà mình (không dựng thêm hình), chỉ trong lúc <see cref="PetController.InCompany"/>. Bé không có lớp thân riêng nên nhún tới / lùi
        /// nằm ở <see cref="Nudge"/>, nơi đặt chỗ đứng cộng vào.
        /// </summary>
        public static PlayActor Wrap(PetController pet, VisitGuest g, Camera cam)
        {
            var a = new PlayActor
            {
                Stage = g.Stage, _cam = cam, Root = pet.transform, Avatar = pet.Avatar, Full = pet.Avatar as SpeciesAvatar, Ways = g.Ways, Fx = pet.GetComponent<PetMoodFx>(), Steps = pet.GetComponent<PetBodyAudio>(),
                _dress = pet.Dress,
            };
            a.Measure(1f);
            return a;
        }

        /// <summary>Đang nhún tới / lùi bấy nhiêu (bé thật trong vườn nhà; bé khác thì lớp thân tự lo = 0).</summary>
        public Vector3 Nudge => Body != null || _lungeT <= 0f ? Vector3.zero : Root.forward * (_lunge * Mathf.Sin(_lungeT * Mathf.PI));

        /// <summary>Tốc độ đi / chạy của bé ở tuổi này.</summary>
        public static float Pace(GardenConfig cfg, EvolutionStage stage, bool run, PetWays ways = null)
        {
            float[] by = cfg.AgeSpeed;
            float own = ways?.Manner.Pace ?? 1f;
            if (run) own = 1f + (own - 1f) * 0.5f;   // chạy thì chênh ít hơn: chơi đuổi vẫn bắt được nhau
            return own * (run ? cfg.RunSpeed : cfg.WalkSpeed) * (by == null || by.Length == 0 ? 1f : by[Mathf.Min((int)stage, by.Length - 1)]);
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
            _glad = Mathf.Max(0f, _glad - dt * 0.8f);
            _turned = Mathf.Max(0f, _turned - dt);
            _clock += dt;
            for (int i = _later.Count - 1; i >= 0; i--)
            {
                float left = _later[i].Key - dt;
                Action act = _later[i].Value;
                _later.RemoveAt(i);
                if (left > 0f) _later.Insert(i, new KeyValuePair<float, Action>(left, act));
                else act();
            }
            if (_lungeT > 0f) _lungeT = Mathf.Max(0f, _lungeT - dt / _lungeFor);
            if (Body != null) Body.localPosition = new Vector3(0f, 0f, _lunge * Mathf.Sin(_lungeT * Mathf.PI));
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
                case MeetCue.Quirk:
                    Quirk((RitualAct)b.Arg);
                    break;
                case MeetCue.Dig:   // cào cỏ ra thành đất trống: bới mạnh, lần lượt 2 chân
                    Emote(PetEmote.PawBat, 0.78f);
                    Sound(SoundId.Rake, 0.3f);
                    break;
                case MeetCue.Scratch:   // vạch 1 nét trên đất
                    Emote(PetEmote.PawBat, 0.42f);
                    Sound(SoundId.Rake, 0.2f);
                    break;
                case MeetCue.Pant:
                    Emote(PetEmote.LickLips, 1f);
                    Sound(SoundId.Sigh, 0.3f);
                    break;
            }
        }

        // ------------------------------------------------------------------ nét riêng (G111)

        /// <summary>Dáng lúc này: bé hiếu động bước nảy, bé nhát đi thấp người.</summary>
        public AvatarLook Look(float enjoy, bool asleep, bool moving)
        {
            Manner m = Manner;
            float bounce = m == null ? 0.7f : 0.3f + 0.65f * m.Energy;
            var look = new AvatarLook { EyeOpen = asleep ? 0f : 1f - 0.6f * Mathf.Max(enjoy, Glad), Bounce = asleep ? 0f : bounce, Slump = m != null && moving ? m.Low : 0f };
            return _dress != null ? _dress(look) : look;
        }

        /// <summary>Đứng rảnh lúc này có đang ngoái nhìn chủ không (bé quấn người nhìn nhiều).</summary>
        public bool Glancing => MannerRules.Glancing(Manner, _clock);

        /// <summary>Có người chạm, hoặc có bé khác lại gần: bé đáp theo nết của mình.</summary>
        public void React()
        {
            TapStyle how = Manner == null ? TapStyle.Hop : MannerRules.PickTap(Manner, UnityEngine.Random.value);
            if (Full == null && how != TapStyle.PawBat) how = TapStyle.Hop;
            switch (how)
            {
                case TapStyle.Nuzzle:
                    _glad = 1.5f;
                    _busy = 1.6f;
                    Lunge(0.05f, 0.9f);
                    Fx.Hearts(1);
                    Voice(VoiceMood.Content, 0.35f);
                    break;
                case TapStyle.BellyUp:
                    Full.PlayIdle(IdleAct.RollOver, LoungeMove.Shortest + 0.4f);
                    _busy = LoungeMove.Shortest + 0.8f;
                    Fx.Hearts(2);
                    Voice(VoiceMood.Happy, 0.35f);
                    break;
                case TapStyle.StepBack:
                    Lunge(-Reach * 0.55f, 1.1f);
                    Voice(VoiceMood.Surprise, 0.26f);
                    Full.PlayIdle(IdleAct.ScanAround, 2f);
                    _busy = 2.2f;
                    break;
                case TapStyle.PawBat:
                    Emote(PetEmote.PawBat, PetEmotes.Seconds(PetEmote.PawBat) + 0.2f);
                    Sound(SoundId.Swish, 0.2f);
                    Voice(VoiceMood.Ask, 0.3f);
                    break;
                case TapStyle.TurnAway:
                    _turned = 2.8f;
                    _busy = 2.8f;
                    Full.PlayIdle(IdleAct.Groom, 2.6f);
                    break;
                case TapStyle.Sniff:
                    _busy = 1.8f;
                    Full.PlayIdle(IdleAct.Sniff, 1.6f);
                    Sound(SoundId.Sniff, 0.3f);
                    break;
                default:
                    Avatar.PlayHop();
                    _busy = Mathf.Max(_busy, 0.6f);
                    Fx.Hearts(1);
                    Voice(VoiceMood.Happy, 0.35f);
                    break;
            }
        }

        /// <summary>Nết riêng cho lúc này (không có thì thôi).</summary>
        public bool Quirk(RitualCue cue)
        {
            int act = Ways?.ActAt(cue) ?? -1;
            if (act < 0) return false;
            Quirk((RitualAct)act);
            return true;
        }

        /// <summary>Diễn 1 cử chỉ của nết riêng (cùng bộ với PetController.PerformRitual trong vườn).</summary>
        public void Quirk(RitualAct act)
        {
            void Idle(IdleAct a, float seconds)
            {
                Full?.PlayIdle(a, seconds);
                _busy = Mathf.Max(_busy, seconds + 0.2f);
            }
            switch (act)
            {
                case RitualAct.Spin: Trick(TrickKind.Spin); break;
                case RitualAct.Bow: Trick(TrickKind.Bow); break;
                case RitualAct.Jump: Trick(TrickKind.Jump); break;
                case RitualAct.WashFace: Emote(PetEmote.WashFace, PetEmotes.Seconds(PetEmote.WashFace)); break;
                case RitualAct.PawWave:
                    float wave = PetEmotes.Seconds(PetEmote.PawBat);
                    Emote(PetEmote.PawBat, wave);
                    Later(wave + 0.08f, () => Emote(PetEmote.PawBat, wave));
                    break;
                case RitualAct.Roll: Idle(IdleAct.RollOver, LoungeMove.Shortest + 0.4f); break;
                case RitualAct.Stretch: Idle(IdleAct.Stretch, 2.6f); break;
                case RitualAct.TailWiggle: Emote(PetEmote.ButtWiggle, PetEmotes.Seconds(PetEmote.ButtWiggle)); break;
                case RitualAct.Gaze: Idle(IdleAct.Sit, 2.4f); break;
                case RitualAct.LookAround: Idle(IdleAct.ScanAround, 2.4f); break;
                case RitualAct.Sing:
                    VoiceMood[] song = { VoiceMood.Hello, VoiceMood.Content, VoiceMood.Happy };
                    for (int i = 0; i < song.Length; i++)
                    {
                        VoiceMood v = song[i];
                        Later(0.85f * i, () =>
                        {
                            Avatar.PlayCry();
                            Voice(v, 0.42f);
                        });
                    }
                    _busy = Mathf.Max(_busy, 2.6f);
                    break;
                default:
                    Emote(PetEmote.ShakeOff, PetEmotes.Seconds(PetEmote.ShakeOff));
                    Sound(SoundId.ShakeFur, 0.35f);
                    break;
            }
        }

        /// <summary>Làm `act` sau `seconds` giây (bỏ nếu bé chạy đi chỗ khác).</summary>
        public void Later(float seconds, Action act) => _later.Add(new KeyValuePair<float, Action>(seconds, act));

        /// <summary>Thôi các cử chỉ còn hẹn (bé đi chỗ khác).</summary>
        public void Hush()
        {
            _later.Clear();
            _turned = 0f;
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
            Manner m = Manner;   // bé hay nói kêu to hơn, giọng mỗi bé lệch nhau một chút
            PetVoicePlayer.PlayFor(Stage, mood, volume * Loud * (m == null ? 1f : 0.65f + 0.5f * m.Chatty), pan, m?.Pitch ?? 1f);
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
