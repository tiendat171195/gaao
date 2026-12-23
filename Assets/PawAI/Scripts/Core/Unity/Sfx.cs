using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using PawAI.Core.Audio;
using UnityEngine;

namespace PawAI.Core.Unity
{
    /// <summary>
    /// Phát âm thanh của cả game (Phase 8.1). Âm tạo bằng code ở <see cref="SoundSynth"/> (C# thuần);
    /// lớp này chỉ đổi mảng mẫu thành AudioClip và phát:
    ///  * tiếng ngắn (12 kênh xoay vòng, mỗi tiếng chỉnh được to nhỏ / cao độ / trái phải);
    ///  * nhạc nền (2 kênh chuyển mượt 1 giây);
    ///  * tiếng lặp (gió, nước hồ, tắm, thở khi ngủ, gừ gừ) — to nhỏ dần, không bật / tắt cụt;
    ///  * nền vườn: gió + lá xào xạc + chim hót ngẫu nhiên; đêm (Phase 10.1) gió nhỏ lại, dế kêu thay chim, thỉnh thoảng cú mèo.
    /// Mở game là tạo sẵn toàn bộ âm ở luồng nền (không giật); tiếng nào cần trước khi xong thì tạo ngay lúc đó.
    /// Nhạc nền và tiếng bật / tắt riêng (hòm thư).
    /// </summary>
    public static class Sfx
    {
        private static SfxRunner _runner;

        /// <summary>Tiếng (thú, vườn, trận, giao diện, nền gió).</summary>
        public static bool SoundOn
        {
            get => Runner.SoundOn;
            set => Runner.SoundOn = value;
        }

        public static bool MusicOn
        {
            get => Runner.MusicOn;
            set => Runner.MusicOn = value;
        }

        /// <summary>Bắt đầu tạo sẵn âm ở luồng nền (gọi lúc mở game).</summary>
        public static void Prewarm() => _ = Runner;

        public static void Play(SoundId id, float volume = 1f, float pitch = 1f, float pan = 0f) => Runner.Play(id, volume, pitch, pan);

        /// <summary>Như Play nhưng cao độ lệch ngẫu nhiên ±`jitter` (lặp lại nhiều lần không bị nhàm).</summary>
        public static void PlayVaried(SoundId id, float volume = 1f, float jitter = 0.07f) =>
            Runner.Play(id, volume, 1f + UnityEngine.Random.Range(-jitter, jitter), 0f);

        /// <summary>Phát lại đúng bản vừa nghe của tiếng này (tiếng vọng: phải giống hệt tiếng gọi).</summary>
        public static void Again(SoundId id, float volume, float pitch = 1f, float pan = 0f) => Runner.Play(id, volume, pitch, pan, true);

        /// <summary>Đổi nhạc nền (chuyển mượt). None = tắt nhạc.</summary>
        public static void Music(MusicId id, float volume = 0.32f) => Runner.SetMusic(id, volume);

        /// <summary>Bật / tắt 1 tiếng lặp với độ to mong muốn (gọi mỗi frame cũng được: chỉ đổi đích, to nhỏ dần).</summary>
        public static void Loop(LoopId id, bool on, float volume = 1f) => Runner.SetLoop(id, on, volume);

        /// <summary>Nền vườn: gió + lá + chim (tắt khi vào màn đấu).</summary>
        public static void Ambience(bool on) => Runner.Ambience = on;

        /// <summary>Gió nền to hơn (đỉnh đồi trống) hay nhỏ hơn (giữa rừng) bình thường; 1 = như vườn. Đi dạo về phải trả lại 1.</summary>
        public static void WindScale(float k) => Runner.WindScale = k;

        /// <summary>
        /// Ngày / đêm của nền vườn (Phase 10.1, vườn gọi mỗi frame): `night` 0..1 (1 = đêm hẳn: dế kêu, gió nhỏ, cú mèo),
        /// `birds` 0..1 = chim hót nhiều hay ít (bình minh rộn ràng, đêm im).
        /// </summary>
        public static void Night(float night, float birds) => Runner.SetNight(night, birds);

        private static SfxRunner Runner
        {
            get
            {
                if (_runner != null) return _runner;
                var go = new GameObject("PawAI_Audio");
                UnityEngine.Object.DontDestroyOnLoad(go);
                _runner = go.AddComponent<SfxRunner>();
                return _runner;
            }
        }
    }

    /// <summary>Phần chạy của <see cref="Sfx"/> (1 GameObject ẩn, sống suốt game).</summary>
    public sealed class SfxRunner : MonoBehaviour
    {
        private const int SoundKey = 0x10000, LoopKey = 0x20000, MusicKey = 0x30000;
        private const float MusicFadeSeconds = 1.2f;

        private readonly Dictionary<int, AudioClip> _clips = new Dictionary<int, AudioClip>();
        private readonly ConcurrentQueue<KeyValuePair<int, float[]>> _ready = new ConcurrentQueue<KeyValuePair<int, float[]>>();
        private readonly AudioSource[] _shots = new AudioSource[12];
        private readonly Dictionary<LoopId, AudioSource> _loops = new Dictionary<LoopId, AudioSource>();
        private readonly Dictionary<LoopId, float> _loopTarget = new Dictionary<LoopId, float>();
        private int _next;
        private AudioSource _musicA, _musicB;
        private MusicId _music = MusicId.None, _wanted = MusicId.None;
        private float _musicVolume = 0.32f, _fade = 1f;
        private float _birdTimer = 5f, _owlTimer = 40f;
        private float _night, _birds = 0.5f;
        private bool _soundOn = true, _musicOn = true;

        public bool Ambience { get; set; }
        public float WindScale { get; set; } = 1f;

        public bool SoundOn
        {
            get => _soundOn;
            set
            {
                _soundOn = value;
                if (!value)
                    foreach (AudioSource s in _shots)
                        if (s != null) s.Stop();
            }
        }

        public bool MusicOn
        {
            get => _musicOn;
            set => _musicOn = value;
        }

        private void Awake()
        {
            for (int i = 0; i < _shots.Length; i++) _shots[i] = NewSource(false);
            _musicA = NewSource(true);
            _musicB = NewSource(true);
            // tạo sẵn ở luồng nền: nền gió + nhạc vườn trước, tiếng ngắn, rồi các tiếng lặp khác, nhạc trận sau cùng
            Task.Run(() =>
            {
                try
                {
                    Enqueue(LoopKey + (int)LoopId.Wind, SoundSynth.Loop(LoopId.Wind));
                    Enqueue(MusicKey + (int)MusicId.Garden, SoundSynth.Music(MusicId.Garden));
                    foreach (SoundId id in (SoundId[])Enum.GetValues(typeof(SoundId)))
                        for (int v = 0; v < Variants(id); v++) Enqueue(ShotKey(id, v), SoundSynth.Sound(id, v));
                    foreach (LoopId id in (LoopId[])Enum.GetValues(typeof(LoopId)))
                        if (id != LoopId.Wind) Enqueue(LoopKey + (int)id, SoundSynth.Loop(id));
                    Enqueue(MusicKey + (int)MusicId.Walk, SoundSynth.Music(MusicId.Walk));   // dạo cùng bé
                    Enqueue(MusicKey + (int)MusicId.Battle, SoundSynth.Music(MusicId.Battle));
                }
                catch (Exception)
                {
                    // tạo nền lỗi: tiếng nào cần thì tạo ngay lúc cần (Get)
                }
            });
        }

        private void Enqueue(int key, float[] data) => _ready.Enqueue(new KeyValuePair<int, float[]>(key, data));

        // 17/12 (Dat: tiếng ăn / tiếng kêu khi chạm "nghe không tự nhiên"): tiếng có nhiều bản thì mỗi lần phát bốc 1 bản,
        // không lặp lại bản vừa phát (nhai / liếm / kêu liên tục không còn như 1 đoạn băng tua đi tua lại)

        private const int MaxVariants = 8;
        private readonly Dictionary<SoundId, int> _lastVariant = new Dictionary<SoundId, int>();

        private static int Variants(SoundId id) => Mathf.Clamp(SoundSynth.Variants(id), 1, MaxVariants);

        private static int ShotKey(SoundId id, int variant) => SoundKey + (int)id * MaxVariants + variant;

        private int PickVariant(SoundId id)
        {
            int count = Variants(id);
            if (count <= 1) return 0;
            int v = UnityEngine.Random.Range(0, count);
            if (_lastVariant.TryGetValue(id, out int last) && v == last) v = (v + 1 + UnityEngine.Random.Range(0, count - 1)) % count;
            _lastVariant[id] = v;
            return v;
        }

        private AudioSource NewSource(bool loop)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.loop = loop;
            return s;
        }

        public void Play(SoundId id, float volume, float pitch, float pan, bool again = false)
        {
            if (!_soundOn || volume <= 0.001f) return;
            int variant = again && _lastVariant.TryGetValue(id, out int heard) ? heard : PickVariant(id);
            AudioClip clip = Get(ShotKey(id, variant), () => SoundSynth.Sound(id, variant), id + "_" + variant);
            AudioSource s = _shots[_next];
            _next = (_next + 1) % _shots.Length;
            s.Stop();
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume);
            s.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            s.panStereo = Mathf.Clamp(pan, -1f, 1f);
            s.Play();
        }

        public void SetNight(float night, float birds)
        {
            _night = Mathf.Clamp01(night);
            _birds = Mathf.Clamp01(birds);
        }

        public void SetMusic(MusicId id, float volume)
        {
            _wanted = id;
            _musicVolume = volume;
        }

        public void SetLoop(LoopId id, bool on, float volume)
        {
            float target = on ? Mathf.Clamp01(volume) : 0f;
            _loopTarget[id] = target;
            if (target <= 0f || _loops.ContainsKey(id)) return;
            AudioSource s = NewSource(true);
            s.clip = Get(LoopKey + (int)id, () => SoundSynth.Loop(id), id.ToString());
            s.volume = 0f;
            s.Play();
            _loops[id] = s;
        }

        /// <summary>Clip đã có thì trả ngay; chưa có thì tạo luôn trên luồng chính (tiếng ngắn: dưới 1 ms).</summary>
        private AudioClip Get(int key, Func<float[]> render, string name)
        {
            if (_clips.TryGetValue(key, out AudioClip c)) return c;
            c = ToClip(name, render());
            _clips[key] = c;
            return c;
        }

        private static AudioClip ToClip(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create("pawai_" + name, data.Length, 1, SoundSynth.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;   // khựng hình / chậm lại trong trận không làm âm thanh khựng theo
            for (int k = 0; k < 4 && _ready.TryDequeue(out KeyValuePair<int, float[]> item); k++)
                if (!_clips.ContainsKey(item.Key)) _clips[item.Key] = ToClip("bg_" + item.Key.ToString("X"), item.Value);
            UpdateMusic(dt);
            UpdateLoops(dt);
            UpdateAmbience(dt);
        }

        /// <summary>Đổi bài: bài cũ nhỏ dần, bài mới (khi đã tạo xong) to dần. Tắt nhạc thì nhỏ về 0.</summary>
        private void UpdateMusic(float dt)
        {
            if (_wanted != _music)
            {
                bool ready = _wanted == MusicId.None || _clips.ContainsKey(MusicKey + (int)_wanted);
                if (ready)
                {
                    AudioSource old = _musicA;
                    _musicA = _musicB;
                    _musicB = old;   // B = bài cũ đang nhỏ dần
                    _music = _wanted;
                    if (_music != MusicId.None)
                    {
                        _musicA.clip = _clips[MusicKey + (int)_music];
                        _musicA.volume = 0f;
                        _musicA.Play();
                    }
                    _fade = 0f;
                }
            }
            _fade = Mathf.Min(1f, _fade + dt / MusicFadeSeconds);
            float target = _musicOn && _music != MusicId.None ? _musicVolume : 0f;
            _musicA.volume = Mathf.MoveTowards(_musicA.volume, target, dt / MusicFadeSeconds);
            _musicB.volume = Mathf.MoveTowards(_musicB.volume, 0f, dt / MusicFadeSeconds);
            if (_musicB.isPlaying && _musicB.volume <= 0.001f) _musicB.Stop();
        }

        private void UpdateLoops(float dt)
        {
            float ambienceWind = Ambience ? Mathf.Min(0.5f, 0.22f * (1f - 0.45f * _night) * WindScale) : 0f;   // đêm gió lặng hơn
            _loopTarget[LoopId.Wind] = ambienceWind;
            if (ambienceWind > 0f && !_loops.ContainsKey(LoopId.Wind) && _clips.ContainsKey(LoopKey + (int)LoopId.Wind))
                SetLoop(LoopId.Wind, true, ambienceWind);
            // dế kêu ban đêm (Phase 10.1): chỉ tạo nguồn phát khi tiếng đã tạo xong ở luồng nền
            float crickets = Ambience ? 0.16f * _night : 0f;
            if (_loops.ContainsKey(LoopId.Crickets)) _loopTarget[LoopId.Crickets] = crickets;
            else if (crickets > 0.005f && _clips.ContainsKey(LoopKey + (int)LoopId.Crickets)) SetLoop(LoopId.Crickets, true, crickets);
            foreach (KeyValuePair<LoopId, AudioSource> kv in _loops)
            {
                float target = _soundOn && _loopTarget.TryGetValue(kv.Key, out float v) ? v : 0f;
                AudioSource s = kv.Value;
                s.volume = Mathf.MoveTowards(s.volume, target, dt * 1.5f);
                if (target > 0f && !s.isPlaying) s.Play();
                else if (target <= 0f && s.volume <= 0.001f && s.isPlaying) s.Pause();
            }
        }

        /// <summary>
        /// Chim hót ngẫu nhiên mỗi 4–12 giây (bình minh dày hơn, chiều tối thưa dần, đêm im hẳn), lệch trái / phải cho có cảm giác
        /// không gian. Đêm khuya thỉnh thoảng có tiếng cú mèo xa xa (Phase 10.1).
        /// </summary>
        private void UpdateAmbience(float dt)
        {
            if (!Ambience || !_soundOn) return;
            if (_night > 0.7f)
            {
                _owlTimer -= dt;
                if (_owlTimer <= 0f)
                {
                    _owlTimer = UnityEngine.Random.Range(35f, 80f);
                    Play(SoundId.Owl, UnityEngine.Random.Range(0.08f, 0.14f), UnityEngine.Random.Range(0.95f, 1.05f), UnityEngine.Random.Range(-0.6f, 0.6f));
                }
            }
            _birdTimer -= dt;
            if (_birdTimer > 0f) return;
            _birdTimer = UnityEngine.Random.Range(4f, 12f) / Mathf.Lerp(0.6f, 1.6f, _birds);
            if (UnityEngine.Random.value > _birds * 1.4f) return;   // ít chim: bỏ lượt này
            SoundId bird = UnityEngine.Random.value < 0.4f ? SoundId.BirdA : UnityEngine.Random.value < 0.6f ? SoundId.BirdB : SoundId.BirdC;
            Play(bird, UnityEngine.Random.Range(0.1f, 0.22f), UnityEngine.Random.Range(0.9f, 1.15f), UnityEngine.Random.Range(-0.7f, 0.7f));
        }
    }
}
