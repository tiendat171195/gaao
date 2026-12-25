using System;
using System.Collections;
using System.Collections.Generic;
using PawAI.Core.Audio;
using UnityEngine;

namespace PawAI.Core.Unity
{
    /// <summary>
    /// Phát âm thanh của cả game. Bản 24/12 (G73): tiếng là file thu thật trong Resources/Audio (bảng ở <see cref="SoundBank"/>), không còn
    /// tạo bằng công thức. Lớp này lo:
    ///  * tiếng ngắn: 24 kênh, mỗi tiếng nhiều bản thu bốc xoay vòng, giới hạn số tiếng chồng nhau, đầy kênh thì tiếng nhỏ nhất nhường;
    ///  * nhạc nền: 2 kênh chuyển mượt, tự đổi bài đêm, nhường nhạc hiệu và Tuyệt chiêu (nhỏ xuống rồi to lại);
    ///  * tiếng lặp (gió, lá, nước, mưa, dế, tắm, thở ngủ, gừ gừ): to nhỏ dần, không bật / tắt cụt;
    ///  * nền vườn: gió + chim hót ngẫu nhiên; đêm gió lặng, dế kêu, thỉnh thoảng cú mèo.
    /// Mở game thì nạp dần mọi file ở nền; tiếng nào cần trước thì nạp ngay lúc đó. Nhạc và tiếng bật / tắt riêng (hòm thư).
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

        /// <summary>Bắt đầu nạp sẵn mọi tiếng ở nền (gọi lúc mở game).</summary>
        public static void Prewarm() => _ = Runner;

        public static void Play(SoundId id, float volume = 1f, float pitch = 1f, float pan = 0f) => Runner.Play(id, volume, pitch, pan);

        /// <summary>Như Play nhưng cao độ lệch ngẫu nhiên ±`jitter` (lặp lại nhiều lần không bị nhàm).</summary>
        public static void PlayVaried(SoundId id, float volume = 1f, float jitter = 0.07f) =>
            Runner.Play(id, volume, 1f + UnityEngine.Random.Range(-jitter, jitter), 0f);

        /// <summary>Nốt thưởng khi đếm tăng dần (nét vẽ trúng thêm con nữa, sao, chuỗi đúng...): `step` 0, 1, 2... leo thang âm hợp với mọi bài nhạc.</summary>
        public static void Note(SoundId id, int step, float volume, float pan = 0f) => Runner.Play(id, volume, SoundBank.Step(step), pan);

        /// <summary>Phát lại đúng bản vừa nghe của tiếng này (tiếng vọng: phải giống hệt tiếng gọi).</summary>
        public static void Again(SoundId id, float volume, float pitch = 1f, float pan = 0f) => Runner.Play(id, volume, pitch, pan, true);

        /// <summary>Đổi nhạc nền (chuyển mượt). None = tắt nhạc.</summary>
        public static void Music(MusicId id, float volume = 0.32f) => Runner.SetMusic(id, volume);

        /// <summary>Nhạc nền nhỏ xuống còn (1 − amount) trong `seconds` giây rồi to lại (cảnh cận mặt, lúc cần nghe rõ tiếng).</summary>
        public static void Duck(float amount, float seconds) => Runner.Duck(amount, seconds);

        /// <summary>Bật / tắt 1 tiếng lặp với độ to mong muốn (gọi mỗi frame cũng được: chỉ đổi đích, to nhỏ dần).</summary>
        public static void Loop(LoopId id, bool on, float volume = 1f) => Runner.SetLoop(id, on, volume, 1f);

        /// <summary>Như trên, kèm cao độ (tiếng gừ của bé nhỏ cao hơn bé lớn).</summary>
        public static void Loop(LoopId id, bool on, float volume, float pitch) => Runner.SetLoop(id, on, volume, pitch);

        /// <summary>Nền vườn: gió + lá + chim (tắt khi vào màn đấu).</summary>
        public static void Ambience(bool on) => Runner.Ambience = on;

        /// <summary>Gió nền to hơn (đỉnh đồi trống) hay nhỏ hơn (giữa rừng) bình thường; 1 = như vườn. Đi dạo về phải trả lại 1.</summary>
        public static void WindScale(float k) => Runner.WindScale = k;

        /// <summary>
        /// Ngày / đêm của nền vườn (Phase 10.1, vườn gọi mỗi frame): `night` 0..1 (1 = đêm hẳn: dế kêu, gió nhỏ, cú mèo, nhạc đêm),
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
        private const float MusicFadeSeconds = 1.6f;

        private struct Shot
        {
            public AudioSource Source;
            public SoundId Id;
            public float At, Volume;
            public bool Used;
        }

        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly Shot[] _shots = new Shot[24];
        private readonly float[] _lastAt = new float[Enum.GetValues(typeof(SoundId)).Length];
        private readonly int[] _lastVariant = new int[Enum.GetValues(typeof(SoundId)).Length];
        private readonly Dictionary<LoopId, AudioSource> _loops = new Dictionary<LoopId, AudioSource>();
        private readonly Dictionary<LoopId, float> _loopTarget = new Dictionary<LoopId, float>();
        private readonly Dictionary<MusicId, float> _resume = new Dictionary<MusicId, float>();
        private AudioSource _musicA, _musicB;
        private MusicId _music = MusicId.None, _asked = MusicId.None;
        private float _musicVolume = 0.32f, _aVolume, _bVolume;
        private float _duck, _duckGoal, _duckT;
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
                    foreach (Shot s in _shots)
                        if (s.Source != null) s.Source.Stop();
            }
        }

        public bool MusicOn
        {
            get => _musicOn;
            set => _musicOn = value;
        }

        private void Awake()
        {
            for (int i = 0; i < _shots.Length; i++) _shots[i].Source = NewSource(false);
            for (int i = 0; i < _lastAt.Length; i++)
            {
                _lastAt[i] = -10f;
                _lastVariant[i] = -1;
            }
            _musicA = NewSource(true);
            _musicB = NewSource(true);
            StartCoroutine(Preload());
        }

        /// <summary>Nạp dần ở nền theo thứ tự hay cần nhất: gió, giao diện, giọng mèo, bước chân... mỗi lần 4 file nên không giật hình.</summary>
        private IEnumerator Preload()
        {
            yield return LoadLater(SoundBank.Path(LoopId.Wind));
            var batch = new List<ResourceRequest>();
            var names = new List<string>();
            foreach (SoundBus bus in new[] { SoundBus.Ui, SoundBus.Voice, SoundBus.Body, SoundBus.World, SoundBus.Battle, SoundBus.Stinger })
                foreach (SoundId id in (SoundId[])Enum.GetValues(typeof(SoundId)))
                {
                    if (SoundBank.Info(id).Bus != bus) continue;
                    for (int v = 0; v < SoundBank.Variants(id); v++)
                    {
                        string path = SoundBank.Path(id, v);
                        if (_clips.ContainsKey(path)) continue;
                        names.Add(path);
                        batch.Add(Resources.LoadAsync<AudioClip>(path));
                        if (batch.Count < 4) continue;
                        for (int i = 0; i < batch.Count; i++)
                        {
                            yield return batch[i];
                            Keep(names[i], batch[i].asset as AudioClip);
                        }
                        batch.Clear();
                        names.Clear();
                    }
                }
            for (int i = 0; i < batch.Count; i++)
            {
                yield return batch[i];
                Keep(names[i], batch[i].asset as AudioClip);
            }
            foreach (LoopId id in (LoopId[])Enum.GetValues(typeof(LoopId)))
                if (id != LoopId.Wind) yield return LoadLater(SoundBank.Path(id));
        }

        private IEnumerator LoadLater(string path)
        {
            if (_clips.ContainsKey(path)) yield break;
            ResourceRequest r = Resources.LoadAsync<AudioClip>(path);
            yield return r;
            Keep(path, r.asset as AudioClip);
        }

        private void Keep(string path, AudioClip clip)
        {
            if (clip != null) _clips[path] = clip;
        }

        /// <summary>Clip đã nạp thì trả ngay; chưa thì nạp luôn. Thiếu file: báo 1 lần rồi im (game vẫn chạy).</summary>
        private AudioClip Get(string path)
        {
            if (path == null) return null;
            if (_clips.TryGetValue(path, out AudioClip c)) return c;
            c = Resources.Load<AudioClip>(path);
            if (c == null) Debug.LogWarning("PawAI: thiếu file âm thanh Resources/" + path);
            _clips[path] = c;
            return c;
        }

        private AudioSource NewSource(bool loop)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.loop = loop;
            s.priority = loop ? 0 : 128;
            return s;
        }

        // ------------------------------------------------------------------ tiếng ngắn

        public void Play(SoundId id, float volume, float pitch, float pan, bool again = false)
        {
            if (!_soundOn || volume <= 0.001f) return;
            SoundInfo info = SoundBank.Info(id);
            float now = Time.unscaledTime;
            int n = (int)id;
            if (!again && now - _lastAt[n] < info.Gap) return;   // cùng 1 khoảnh khắc: tai chỉ nghe 1 tiếng, kêu chồng thì chói
            int k = PickShot(id, info, volume);
            if (k < 0) return;
            int variant = again && _lastVariant[n] >= 0 ? _lastVariant[n] : PickVariant(n, info.Variants);
            AudioClip clip = Get(SoundBank.Path(id, variant));
            if (clip == null) return;
            _lastAt[n] = now;
            _lastVariant[n] = variant;
            AudioSource s = _shots[k].Source;
            s.Stop();
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume);
            s.pitch = Mathf.Clamp(pitch * (again || info.Drift <= 0f ? 1f : 1f + UnityEngine.Random.Range(-info.Drift, info.Drift)), 0.4f, 2.5f);
            s.panStereo = Mathf.Clamp(pan, -1f, 1f);
            s.Play();
            _shots[k].Id = id;
            _shots[k].At = now;
            _shots[k].Volume = volume;
            _shots[k].Used = true;
            if (info.Duck > 0f) Duck(info.Duck, info.DuckSeconds);
        }

        /// <summary>
        /// Kênh cho tiếng mới: tiếng này đã kêu đủ số chồng thì thay bản cũ nhất của nó; còn kênh rảnh thì lấy; hết kênh thì tiếng nhỏ
        /// nhất nhường (nhạc hiệu không nhường); tiếng mới còn nhỏ hơn cả thì thôi.
        /// </summary>
        private int PickShot(SoundId id, in SoundInfo info, float volume)
        {
            int free = -1, same = 0, oldest = -1, quiet = -1;
            for (int i = 0; i < _shots.Length; i++)
            {
                if (!_shots[i].Used || !_shots[i].Source.isPlaying)
                {
                    free = i;
                    continue;
                }
                if (_shots[i].Id == id)
                {
                    same++;
                    if (oldest < 0 || _shots[i].At < _shots[oldest].At) oldest = i;
                }
                if (SoundBank.Info(_shots[i].Id).Bus == SoundBus.Stinger) continue;
                if (quiet < 0 || _shots[i].Volume < _shots[quiet].Volume) quiet = i;
            }
            if (same >= info.Voices) return oldest;
            if (free >= 0) return free;
            return quiet >= 0 && (_shots[quiet].Volume <= volume || info.Bus == SoundBus.Stinger) ? quiet : -1;
        }

        private int PickVariant(int id, int count)
        {
            if (count <= 1) return 0;
            int v = UnityEngine.Random.Range(0, count);
            return v == _lastVariant[id] ? (v + 1 + UnityEngine.Random.Range(0, count - 1)) % count : v;
        }

        // ------------------------------------------------------------------ nhạc nền

        public void SetNight(float night, float birds)
        {
            _night = Mathf.Clamp01(night);
            _birds = Mathf.Clamp01(birds);
        }

        public void SetMusic(MusicId id, float volume)
        {
            _asked = id;
            _musicVolume = volume;
        }

        public void Duck(float amount, float seconds)
        {
            _duckGoal = Mathf.Max(_duckT > 0f ? _duckGoal : 0f, Mathf.Clamp01(amount));
            _duckT = Mathf.Max(_duckT, seconds);
        }

        /// <summary>
        /// Đổi bài: bài cũ nhỏ dần, bài mới to dần cùng lúc. Bài vườn / đi dạo nghe tiếp từ chỗ lần trước dừng (đi săn về không
        /// nghe lại mãi 1 khúc mở đầu); bài trận luôn vào từ đầu.
        /// </summary>
        private void UpdateMusic(float dt)
        {
            MusicId want = SoundBank.ForNight(_asked, _music, _night);
            if (want != _music)
            {
                if (_music != MusicId.None && _musicA.clip != null) _resume[_music] = _musicA.time;
                (_musicA, _musicB) = (_musicB, _musicA);   // B = bài cũ đang nhỏ dần
                (_aVolume, _bVolume) = (0f, _aVolume);
                _music = want;
                _musicA.Stop();
                AudioClip clip = Get(SoundBank.Path(want));
                _musicA.clip = clip;
                if (clip != null)
                {
                    bool calm = want == MusicId.Garden || want == MusicId.GardenNight || want == MusicId.Walk;
                    _musicA.volume = 0f;
                    _musicA.Play();
                    if (calm && _resume.TryGetValue(want, out float at) && at < clip.length - 8f) _musicA.time = at;
                }
            }
            _duckT -= dt;
            _duck = Mathf.MoveTowards(_duck, _duckT > 0f ? _duckGoal : 0f, dt * (_duckT > 0f ? 6f : 0.8f));   // nhường nhanh, to lại từ từ
            float target = _musicOn && _music != MusicId.None ? _musicVolume : 0f, step = dt * 0.36f / MusicFadeSeconds;
            _aVolume = Mathf.MoveTowards(_aVolume, target, step);
            _bVolume = Mathf.MoveTowards(_bVolume, 0f, step);
            _musicA.volume = _aVolume * (1f - _duck);
            _musicB.volume = _bVolume * (1f - _duck);
            if (_musicB.isPlaying && _bVolume <= 0.001f) _musicB.Stop();
            if (!_musicOn && _aVolume <= 0.001f && _musicA.isPlaying) _musicA.Pause();   // tắt nhạc: khỏi giải nén ngầm
            else if (_musicOn && _music != MusicId.None && _musicA.clip != null && !_musicA.isPlaying) _musicA.Play();
        }

        // ------------------------------------------------------------------ tiếng lặp + nền vườn

        public void SetLoop(LoopId id, bool on, float volume, float pitch)
        {
            float target = on ? Mathf.Clamp01(volume) : 0f;
            _loopTarget[id] = target;
            if (_loops.TryGetValue(id, out AudioSource s))
            {
                if (target > 0f) s.pitch = pitch;
                return;
            }
            if (target <= 0f) return;
            AudioClip clip = Get(SoundBank.Path(id));
            if (clip == null) return;
            s = NewSource(true);
            s.clip = clip;
            s.volume = 0f;
            s.pitch = pitch;
            s.Play();
            _loops[id] = s;
        }

        private void Update()
        {
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);   // khựng hình / chậm lại trong trận không làm âm thanh khựng theo
            UpdateMusic(dt);
            UpdateLoops(dt);
            UpdateAmbience(dt);
        }

        private void UpdateLoops(float dt)
        {
            Background(LoopId.Wind, Ambience ? Mathf.Min(0.5f, 0.22f * (1f - 0.45f * _night) * WindScale) : 0f);   // đêm gió lặng hơn
            Background(LoopId.Crickets, Ambience ? 0.16f * _night : 0f);   // dế kêu ban đêm (Phase 10.1)
            foreach (KeyValuePair<LoopId, AudioSource> kv in _loops)
            {
                float target = _soundOn && _loopTarget.TryGetValue(kv.Key, out float v) ? v : 0f;
                AudioSource s = kv.Value;
                s.volume = Mathf.MoveTowards(s.volume, target, dt * 1.5f);
                if (target > 0f && !s.isPlaying) s.Play();
                else if (target <= 0f && s.volume <= 0.001f && s.isPlaying) s.Pause();
            }
        }

        /// <summary>Tiếng lặp của nền: chưa nạp xong ở nền thì chờ, không nạp chen giữa khung hình.</summary>
        private void Background(LoopId id, float volume)
        {
            if (_loops.ContainsKey(id) || volume > 0.005f && _clips.ContainsKey(SoundBank.Path(id))) SetLoop(id, volume > 0.005f, volume, 1f);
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
                    Play(SoundId.Owl, UnityEngine.Random.Range(0.08f, 0.14f), 1f, UnityEngine.Random.Range(-0.6f, 0.6f));
                }
            }
            _birdTimer -= dt;
            if (_birdTimer > 0f) return;
            _birdTimer = UnityEngine.Random.Range(4f, 12f) / Mathf.Lerp(0.6f, 1.6f, _birds);
            if (UnityEngine.Random.value > _birds * 1.4f) return;   // ít chim: bỏ lượt này
            SoundId bird = UnityEngine.Random.value < 0.4f ? SoundId.BirdA : UnityEngine.Random.value < 0.6f ? SoundId.BirdB : SoundId.BirdC;
            Play(bird, UnityEngine.Random.Range(0.1f, 0.22f), UnityEngine.Random.Range(0.94f, 1.08f), UnityEngine.Random.Range(-0.7f, 0.7f));
        }
    }
}
