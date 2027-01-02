using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using Random = UnityEngine.Random;

namespace PawAI.Walk.View
{
    // Mỗi chuyến 1 khác (2/1, G110, Dat: "nhiều tương tác hơn, kéo người dùng ngắm cảnh, tránh đi 1 lần là chán"): điều lạ trên trời, bạn tí hon nấp dọc đường,
    // ném que cho bé nhặt, 3 điều muốn ngắm. Luật + chọn nội dung: WalkExtras (C# thuần). Không điểm, không đếm giờ, bỏ qua hết cũng được.
    public sealed partial class WalkStage
    {
        private WalkExtrasPlan _extras;
        private WalkWishes _wishes;
        private WalkWonderView _wonders;
        private WalkPeekView _peeks;
        private readonly List<int> _peeked = new List<int>(), _wondered = new List<int>();
        private int _wonderNext, _wonderTaps;
        private float _wonderAt = WalkExtras.FirstAt;
        private bool _wonderOn;

        private void BuildExtras(WalkScene scene, int seed)
        {
            var rng = new System.Random(seed ^ 0x33A1F);
            _extras = _walks != null ? _walks.PlanExtras(scene.Map, scene.Blockers, rng) : WalkExtras.Plan(scene.Map, scene.Blockers, WalkConditions.Plain(_sky.Hour), null, rng);
            _wishes = new WalkWishes(_extras.Wishes);
            _wonders = WalkWonderView.Create(transform, scene.Map, _cam, _glow, _sky);
            _wonders.Scatter = (at, n) => _leaves?.Burst(at, 0.9f, n, new Color(1f, 0.76f, 0.85f), new Color(1f, 0.93f, 0.96f), 1.6f, 0.055f);
            _peeks = WalkPeekView.Create(transform, scene.Map, _cam, _glow, _extras.Hiders);
            _peeks.FirstPeek = () =>
            {
                if (!_hud.Hinting) _hud.Hint("Hình như có ai đang nấp... Thấy ai thò đầu ra thì chạm vào nhé", 4f);
            };
            _peeks.Found = FoundPeek;
            ShowWishes(0f);
        }

        // ------------------------------------------------------------------ mỗi khung hình

        private void UpdateExtras(float dt)
        {
            if (_extras == null) return;
            var way = new Vector3(_runner.Facing.X, 0f, _runner.Facing.Y);
            if (!_wonderOn && _wonderNext < _extras.Wonders.Count && (_wonderAt -= dt) <= 0f && _runner.Phase == WalkPhase.Walking && _runner.UpcomingFork == null)
            {
                int k = _extras.Wonders[_wonderNext++];
                _wonderOn = true;
                _wondered.Add(k);
                _wonders.Begin((WalkWonder)k, WalkExtras.Stay);
                _hud.Hint(WalkExtras.WonderLine(k), 5f);
                Sfx.Play(SoundId.Sparkle, 0.3f);
                PetVoicePlayer.Play(VoiceMood.Surprise, 0.35f);
            }
            _wonders.Step(dt, way * _pet.Speed);
            if (_wonderOn && _wonders.Kind < 0)
            {
                _wonderOn = false;
                _wonderAt = WalkExtras.Between;
            }
            _peeks.Step(dt, _runner.Edge, _runner.S, _pet.Stand, _pet.Speed);
            UpdateStick(dt);
        }

        /// <summary>Máy nên nghiêng về phía nào lúc bé đi đường (chỉ dùng khi để góc mặc định).</summary>
        private void LeanCamera()
        {
            if (_peeks?.Near is Vector3 p) _peeks.Lean(_rig, p, _runner.Pos, _runner.Facing);
            else
            {
                _rig.ScenicTime = 2.6f;
                _rig.Scenic = WalkScenic.Yaw(_runner.Map, _runner.Edge, _runner.S, _runner.Pos, _runner.Facing);
            }
        }

        // ------------------------------------------------------------------ chạm

        /// <summary>Chạm trúng bạn tí hon / điều lạ trên trời. true = đã có thứ đáp lại.</summary>
        private bool TapExtras(Vector2 screen)
        {
            if (_extras == null) return false;
            if (_peeks.Tap(screen, _dpi, out Vector3 at))
            {
                LookAt(at);
                return true;
            }
            if (!_wonders.Tap(screen, _dpi, out at)) return false;
            LookAt(at);
            if (++_wonderTaps % 3 == 1 && _runner.Phase == WalkPhase.Walking) _pet.Avatar.PlayHop();
            Did(WalkWish.Wonder);
            return true;
        }

        private void LookAt(Vector3 at)
        {
            _glance = at;
            _glanceT = 1.7f;
        }

        private void FoundPeek(int kind)
        {
            bool fresh = (_walks == null || _walks.Peeked(kind) == 0) && !_peeked.Contains(kind);
            _peeked.Add(kind);
            Sfx.Play(fresh ? SoundId.Discover : SoundId.Sparkle, fresh ? 0.45f : 0.35f);
            _pet.Avatar.PlayHop();
            PetVoicePlayer.Play(VoiceMood.Hello, 0.4f);
            string name = WalkExtras.PeekName(kind);
            _hud.Hint(fresh ? "Tìm ra bạn mới: " + name + "! Bạn ấy đòi đi theo " + _petName : "A, " + name + "! Lại đi cùng nhau nhé", 3.4f);
            Did(WalkWish.Peeks);
        }

        // ------------------------------------------------------------------ điều muốn ngắm

        private void Did(WalkWish wish)
        {
            if (_wishes == null || _leaving) return;
            bool all = _wishes.AllDone;
            if (!_wishes.Add(wish))
            {
                ShowWishes(0f);
                return;
            }
            ShowWishes(4f);
            Sfx.Play(SoundId.Success, 0.3f);
            if (all || !_wishes.AllDone) return;
            _pet.Fx.Hearts(3);
            _hud.Hint("Ngắm đủ cả rồi! Sổ đi dạo có thêm một con tem", 4.5f);
        }

        private void ShowWishes(float seconds)
        {
            var lines = new List<string>();
            var done = new List<bool>();
            foreach (int w in _wishes.Kinds)
            {
                lines.Add(_wishes.Line(w));
                done.Add(_wishes.Done(w));
            }
            _hud.Wishes(lines, done, seconds);
        }

        private void FillExtras(WalkTrip trip)
        {
            trip.Peeks.AddRange(_peeked);
            trip.Wonders.AddRange(_wondered);
            if (_wishes == null) return;
            trip.Wishes.AddRange(_wishes.Kinds);
            trip.WishesDone = _wishes.AllDone;
        }

        // ------------------------------------------------------------------ ném que

        private const float Flight = 0.85f;
        private Transform _stick, _wood, _ball;
        private bool _snowball;
        private Vector3 _stickFrom, _stickTo;
        private float _stickT = -1f;   // giây kể từ lúc ném; -1 = không có que
        private bool _stickHeld;

        /// <summary>Nút "Ném que": que bay ra chỗ trống phía trước ống kính, bé phóng ra nhặt rồi ngậm chạy về.</summary>
        private void ThrowStick()
        {
            if (!_ready || _leaving || _runner.Held) return;
            if (_stickT >= 0f || _runner.Fetching) return;   // que trước chưa về
            if (_runner.CurrentMoment >= 0 || _runner.UpcomingFork != null || !Aim())
            {
                _hud.Hint(_petName + " đang bận ngắm, lát nữa ném nhé", 2f);
                return;
            }
            NVec2 to = _runner.Target;
            _stickTo = new Vector3(to.X, _runner.Map.FootY(to.X, to.Y) + 0.03f, to.Y);
            _stickFrom = transform.InverseTransformPoint(_cam.transform.position + _cam.transform.forward * 0.9f - _cam.transform.up * 0.55f);
            // có tuyết thì nắm cầu tuyết thay que: rơi xuống là vỡ tung, bé chạy ra ngơ ngác tìm
            _snowball = _sky.Snow > 0.35f;
            if (_snowball && _ball == null) _ball = SceneryUnity.Spawn(WalkWonderGen.Snowball(), transform, "Snowball").transform;
            if (!_snowball && _wood == null) _wood = SceneryUnity.Spawn(WalkWonderGen.Stick(), transform, "Stick").transform;
            _stick = _snowball ? _ball : _wood;
            _stick.SetParent(transform, false);
            _stick.gameObject.SetActive(true);
            _stick.localScale = Vector3.one;
            _stickT = 0f;
            _stickHeld = false;
            _moments.ShowCarry(false);
            _pet.Avatar.PlayHop();
            PetVoicePlayer.Play(VoiceMood.Happy, 0.45f);
            Sfx.Play(SoundId.Throw, 0.45f);
        }

        /// <summary>Tìm chỗ ném: xa 6–10 m, nằm trong khung hình, bé chạy tới được. Ném cái nào cũng lệch đi 1 chút cho khác nhau.</summary>
        private bool Aim()
        {
            if (_cam == null) return false;
            Vector3 f = _cam.transform.forward;
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, side = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < 10; i++)
            {
                float a = (yaw + side * (i % 2 == 0 ? 1f : -1f) * Random.Range(6f, 15f)) * Mathf.Deg2Rad, far = Random.Range(6f, 10f) - i * 0.3f;
                NVec2 to = _runner.Pos + new NVec2(Mathf.Sin(a), Mathf.Cos(a)) * far;
                if (_runner.Blocked != null && _runner.Blocked(to) || _runner.Map.Water(to.X, to.Y, out _)) continue;
                if (_runner.Fetch(to)) return true;
            }
            return false;
        }

        private void UpdateStick(float dt)
        {
            if (_stickT < 0f) return;
            float was = _stickT;
            _stickT += dt;
            if (!_stickHeld)
            {
                float k = Mathf.Clamp01(_stickT / Flight);
                Vector3 p = Vector3.Lerp(_stickFrom, _stickTo, k);
                p.y += Mathf.Sin(k * Mathf.PI) * 2.2f;
                _stick.localPosition = p;
                _stick.localRotation = k < 1f ? Quaternion.Euler(k * 300f, k * 900f, 0f) : Quaternion.Euler(0f, 70f, 0f);
                if (was < Flight && _stickT >= Flight) Landed();
                if (_runner.Phase == WalkPhase.Linger && _stickT > Flight + 0.15f) Grab();
            }
            if (_runner.Fetching) return;
            // về tới đường mòn (hoặc bạn đổi ý bảo bé đi chỗ khác): nhả que
            bool brought = _stickHeld || (_snowball && _stick != null && !_stick.gameObject.activeSelf);
            _stickT = -1f;
            if (_stick != null) _stick.gameObject.SetActive(false);
            _moments.ShowCarry(true);
            if (!brought) return;
            _pet.Fx.Hearts(1);
            PetVoicePlayer.Play(VoiceMood.Happy, 0.4f);
            _fetched++;
            if (_fetched == 1) _hud.Hint(_snowball ? _petName + " tìm mãi không thấy cầu tuyết đâu, đòi ném nữa kìa" : _petName + " mang que về cho bạn, đòi ném nữa kìa", 2.6f);
            Did(WalkWish.Fetch);
        }

        private int _fetched;

        /// <summary>Que rơi xuống cỏ: bụi lá tung lên, đôi khi làm cả đàn chim giật mình bay vút.</summary>
        private void Landed()
        {
            if (_snowball)
            {
                _stick.gameObject.SetActive(false);
                SnowFx.Puff(_glow, transform.TransformPoint(_stickTo), 30, 2f);
                Sfx.Play(SoundId.BushRustle, 0.4f, 1.5f);
                return;
            }
            Sfx.Play(SoundId.BushRustle, 0.25f, Random.Range(0.9f, 1.2f));
            _leaves?.Burst(_stickTo + Vector3.up * 0.1f, 0.3f, 9, new Color(0.55f, 0.7f, 0.3f), new Color(0.85f, 0.75f, 0.4f), 0.9f, 0.05f);
            _life?.Stir(_stickTo + Vector3.up * 0.3f);
            if (Random.value < 0.4f && _life != null)
            {
                Vector3 r = _cam.transform.right * (Random.value < 0.5f ? 1f : -1f) + _cam.transform.forward * 0.6f;
                _life.Release(_stickTo + _cam.transform.forward * 2f + Vector3.up * 0.4f, new Vector2(r.x, r.z), Random.Range(4, 8));
            }
        }

        /// <summary>Bé ngậm que lên (gắn vào đầu nên cúi, ngoái vẫn đúng chỗ).</summary>
        private void Grab()
        {
            Transform head = _pet.Avatar.HeadAnchor;
            if (head == null || _snowball) return;
            _stickHeld = true;
            _stick.SetParent(head, false);
            _stick.localPosition = head.InverseTransformPoint(_pet.Avatar.MouthPosition);
            _stick.localRotation = Quaternion.identity;
            float size = _pet.Avatar.HeadRadius / 0.25f * 0.95f / Mathf.Max(0.01f, head.lossyScale.x);
            _stick.localScale = Vector3.one * size;
            Sfx.Play(SoundId.BiteDry, 0.25f);
            _glow.Twinkle(_pet.Avatar.MouthPosition, new Color(1f, 0.95f, 0.7f, 1f), 0.25f, 0.5f);
        }
    }
}
