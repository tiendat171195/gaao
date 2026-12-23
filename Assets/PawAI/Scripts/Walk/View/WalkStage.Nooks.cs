using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using Random = UnityEngine.Random;

namespace PawAI.Walk.View
{
    // Khám phá (23/12, Dat: "thú vị hơn... thật hơn, mang tính khám phá chữa lành"): bé đánh hơi thấy lối cỏ rạp thì dừng lại, nhìn vào trong rồi ngoái nhìn bạn,
    // hương bay thành dải mảnh dọc lối. Theo bé thì nút trên màn hình lui đi, nhạc nhỏ lại, cỏ dạt 2 bên, tới nơi camera hé cảnh thật chậm rồi tên chốn mới hiện.
    // Ở đó chạm, kéo để chơi việc nhỏ của chốn đó; để yên hoặc bấm Đi tiếp thì bé ra lại đường mòn.
    public sealed partial class WalkStage
    {
        private const float MusicWalk = 0.26f, MusicNook = 0.13f;

        private WalkLeaves _leaves;
        private WalkRipples _ripples;
        private WalkNookView _nooks;
        private WalkLife _life;
        private WalkZone _zone;
        private bool _zoned, _grab, _invited, _joining;
        private float _sniffT, _scent, _soothe, _nookT, _rustle;
        private int _beat, _photoNook = -1, _snapNook = -1;

        /// <summary>Dựng 8 chốn nhỏ + lá rơi + gợn nước + sương nắng. Gọi khi đã có bé, camera, trời.</summary>
        private void BuildNooks(WalkScene scene)
        {
            _leaves = WalkLeaves.Create(transform, scene, WalkWorld.LowEnd ? 90 : 170);
            _ripples = WalkRipples.Create(transform);
            WalkAir.Create(transform, scene, _sky, _cam);
            _life = WalkLife.Create(transform, scene, _sky, _ripples);
            _touch = new WalkTouch(transform, scene, _cam, _glow, _leaves, _ripples, _sky, _life);
            if (_walks != null)
            {
                _runner.NookVisits = _walks.NookVisits;
                _runner.Eager = _walks.NookEager;
            }
            _nooks = WalkNookView.Create(new NookHost
            {
                Stage = transform, Map = scene.Map, Cam = _cam, Fx = _glow, Leaves = _leaves, Name = _petName,
                PetFeet = () => _pet.Feet, Night = () => _sky.Night, Rain = () => _sky.Rain,
                Emote = e => _pet.Avatar.PlayEmote(e),
                Soothe = k => _soothe = k,
                Hint = (text, seconds) => _hud.Hint(text, seconds),
                Gust = k => _sky.AddGust(k),
                Splash = (at, k) => _ripples.Splash(at, k),
                Cheer = Cheer,
                Birds = FlushBirds,
            }, i => _walks != null ? _walks.NookVisits(i) : 0);
        }

        private void Cheer()
        {
            _pet.Avatar.PlayHop();
            _pet.Fx.Hearts(2);
            PetVoicePlayer.Play(VoiceMood.Happy, 0.4f);
        }

        // ------------------------------------------------------------------ sự kiện

        private void OnNook(WalkEvent e)
        {
            WalkNook k = _runner.Map.Nooks[e.Value];
            switch (e.Kind)
            {
                case WalkEventKind.NookCall:
                    _sniffT = 0f;
                    _beat = 0;
                    _hud.Hint(NookBook.Sense(k.Act, _petName), 5.5f);
                    break;
                case WalkEventKind.NookPass:
                    _pet.LookOverride = null;
                    break;
                case WalkEventKind.NookEnter:
                    _pet.LookOverride = null;
                    _hud.Calm(true);
                    Sfx.Music(MusicId.Walk, MusicNook);
                    Sfx.PlayVaried(SoundId.BushRustle, 0.22f, 0.1f);
                    _rustle = 0.8f;
                    if (e.Auto) _hud.Hint(_petName + " tò mò quá, rẽ vào luôn rồi", 3f);
                    else
                    {
                        _pet.Avatar.PlayHop();
                        PetVoicePlayer.Play(VoiceMood.Happy, 0.4f);
                    }
                    break;
                case WalkEventKind.NookArrive:
                {
                    int times = (_walks != null ? _walks.NookVisits(k.Id) : 0) + 1;
                    _nookT = 0f;
                    _invited = false;
                    if (_rig != null) _rig.Nook = WalkNookProps.Frame(k.Act);
                    _nooks.Enter(k.Id);
                    _hud.Place(k.Name, e.Auto ? _petName + " vừa tìm ra chốn này" : "Lần thứ " + times + " ghé lại");
                    Sfx.Play(e.Auto ? SoundId.Discover : SoundId.Bowl, e.Auto ? 0.5f : 0.22f);
                    if (e.Auto) Cheer();
                    QueueSnap(e.Auto ? 6 : 3, -1, 3.4f, k.Id);   // ảnh lúc camera vừa hé hết cảnh
                    Talk(WalkTalk.Nook, k.Id, times, false);
                    break;
                }
                case WalkEventKind.NookLeave:
                    LeaveNook();
                    Sfx.PlayVaried(SoundId.BushRustle, 0.16f, 0.1f);
                    break;
                case WalkEventKind.NookBack:
                    Sfx.Music(MusicId.Walk, MusicWalk);
                    break;
            }
        }

        /// <summary>Bé đứng dậy: trả nút, tư thế, ánh nhìn về như lúc đi đường.</summary>
        private void LeaveNook()
        {
            _nooks?.Leave();
            _grab = false;
            _soothe = 0f;
            _hud.Onward(null);
            _hud.Calm(false);
            if (_pet == null) return;
            _pet.LookOverride = null;
            _pet.Ride(null, Quaternion.identity);
            _pet.Sit = _pet.Soothe = 0f;
        }

        // ------------------------------------------------------------------ mỗi khung hình

        private void UpdateNooks(float dt)
        {
            WalkPhase ph = _runner.Phase;
            WalkNook near = _runner.NearNook;
            _joining = false;
            if (ph == WalkPhase.Sniff && near != null)
            {
                _joining = true;
                _hud.Join("Theo " + _petName, () => Follow(near.Id));
                Sniff(near, dt);
                Scent(near, dt, 1f);
            }
            else if (near != null && ph == WalkPhase.Walking && !_runner.Held && _runner.UpcomingFork == null)   // chốn đã biết: đi ngang thì hiện tên, muốn ghé thì bấm
            {
                _joining = true;
                _hud.Join("Ghé " + near.Name, () => Follow(near.Id));
                Scent(near, dt, 0.45f);
            }
            if (!_joining) _hud.Join(null);
            if ((ph == WalkPhase.TrailIn || ph == WalkPhase.TrailOut) && (_rustle -= dt) <= 0f)   // len giữa cỏ cao
            {
                _rustle = Random.Range(0.7f, 1.2f);
                Sfx.PlayVaried(SoundId.BushRustle, 0.07f, 0.2f);
            }
            if (ph == WalkPhase.AtNook) AtNook(dt);
            Vector3 ahead = _pet.Stand + new Vector3(_runner.Facing.X, 0f, _runner.Facing.Y) * 4f;
            _leaves?.Step(dt, ahead, _sky.WindDirection, _sky.Wind, _sky.Gust);
            _life?.Step(dt, _runner.Edge, _runner.S, _pet.Stand, new Vector2(_runner.Facing.X, _runner.Facing.Y));
            UpdateGlance(dt);
            UpdateZone();
        }

        private void AtNook(float dt)
        {
            _nookT += dt;
            NookPlay play = _nooks.Current;
            if (_nookT > 3.6f && _nookT - dt <= 3.6f)   // tên chốn sắp tan: trả nút về
            {
                _hud.Calm(false);
                _hud.Onward(() => _runner.LeaveNook());
            }
            _pet.Sit = _nookT > 1.1f ? 1f : 0f;
            _pet.Soothe = _soothe;
            if (play == null) return;
            _runner.NookBusy = !play.Settled;
            bool ride = play.Seat(out Vector3 at, out Quaternion facing);
            _pet.Ride(ride ? at : (Vector3?)null, facing);
            _pet.LookOverride = play.Gaze;
            if (_invited || _nookT < play.InviteAfter) return;
            _invited = true;
            _hud.Hint(play.Invite, 4.5f);
        }

        /// <summary>9 giây bé rủ: cúi đánh hơi → nhìn vào lối cỏ → ngoái nhìn bạn, kêu 1 tiếng, nhún → đánh hơi tiếp → ngoái nhìn lần nữa.</summary>
        private void Sniff(WalkNook k, float dt)
        {
            _sniffT += dt;
            float[] at = SniffBeats;
            while (_beat < at.Length && _sniffT >= at[_beat]) Beat(k, _beat++);
        }

        private static readonly float[] SniffBeats = { 0f, 1.9f, 3.2f, 3.9f, 5.2f, 6.9f, 7.4f };

        private void Beat(WalkNook k, int beat)
        {
            switch (beat)
            {
                case 0:
                case 4:
                    _pet.LookOverride = null;
                    _pet.Avatar.PlayEat();
                    Sfx.PlayVaried(SoundId.Sniff, 0.4f, 0.08f);
                    break;
                case 1:
                {
                    NVec2 p = k.Point(3.4f, out _);
                    _pet.LookOverride = transform.TransformPoint(new Vector3(p.X, _runner.Map.Height(p.X, p.Y) + 0.45f, p.Y));
                    break;
                }
                case 2:
                case 5:
                    if (_cam != null) _pet.LookOverride = _cam.transform.position;
                    break;
                case 3:
                    PetVoicePlayer.Play(VoiceMood.Ask, 0.45f);
                    _pet.Avatar.PlayHop();
                    break;
                default:
                    PetVoicePlayer.Play(VoiceMood.Ask, 0.28f);
                    break;
            }
        }

        /// <summary>Màu dải hương dẫn vào từng chốn.</summary>
        private static Color ScentOf(NookAct act)
        {
            switch (act)
            {
                case NookAct.Swing: return new Color(1f, 0.86f, 0.5f);
                case NookAct.Breathe: return new Color(0.65f, 0.95f, 1f);
                case NookAct.Chimes: return new Color(1f, 0.75f, 0.85f);
                case NookAct.Lamps: return new Color(1f, 0.7f, 0.35f);
                case NookAct.Glow: return new Color(0.5f, 1f, 0.8f);
                case NookAct.Cairn: return new Color(0.95f, 0.95f, 1f);
                case NookAct.LeafBoat: return new Color(1f, 0.8f, 0.85f);
                default: return new Color(0.82f, 0.7f, 1f);
            }
        }

        /// <summary>Hương bay dọc lối cỏ rạp: 3 dải mờ trôi chậm vào trong + bụi sáng li ti.</summary>
        private void Scent(WalkNook k, float dt, float power)
        {
            if (_glow == null) return;
            WalkMap m = _runner.Map;
            Color c = ScentOf(k.Act);
            float reach = Mathf.Min(7f, k.Length * 0.8f), t = Time.time;
            for (int i = 0; i < 3; i++)
            {
                float u = Mathf.Repeat(t * 0.17f + i / 3f, 1f), fade = Mathf.Sin(Mathf.PI * u);
                for (int j = 0; j < 7; j++)   // 1 dải = 7 chấm nối đuôi, uốn lượn
                {
                    float s = u * reach - j * 0.13f;
                    if (s < 0f) continue;
                    NVec2 p = k.Point(s, out NVec2 d);
                    float sway = 0.16f * Mathf.Sin(s * 1.9f + t * 1.3f + i * 2.1f);
                    Vector3 at = transform.TransformPoint(new Vector3(p.X - d.Y * sway, m.Height(p.X, p.Y) + 0.34f + 0.1f * Mathf.Sin(s * 1.3f + i), p.Y + d.X * sway));
                    float tail = 1f - j / 7f;
                    _glow.Draw(new Glow { Pos = at, Size = 0.2f + 0.16f * tail, Color = new Color(c.r, c.g, c.b, 0.3f * power * fade * tail), Shape = GlowShape.Dot });
                }
            }
            _scent += dt * 9f * power;
            while (_scent >= 1f)
            {
                _scent -= 1f;
                NVec2 p = k.Point(Random.Range(0.2f, reach), out NVec2 d);
                float side = Random.Range(-0.3f, 0.3f);
                _glow.Emit(new Glow
                {
                    Pos = transform.TransformPoint(new Vector3(p.X - d.Y * side, m.Height(p.X, p.Y) + Random.Range(0.12f, 0.6f), p.Y + d.X * side)),
                    Vel = new Vector3(d.X, 0f, d.Y) * Random.Range(0.25f, 0.6f) + Vector3.up * Random.Range(0.02f, 0.12f), Color = new Color(c.r * 1.2f, c.g * 1.2f, c.b * 1.2f, 0.85f),
                    EndColor = new Color(c.r, c.g, c.b, 0f), Size = 0.045f, EndSize = 0.02f, Life = Random.Range(1.6f, 2.6f), FadeIn = 0.35f, Shape = GlowShape.Dot,
                });
            }
        }

        /// <summary>Viên tên trên cùng đổi theo cảnh đang đi qua.</summary>
        private void UpdateZone()
        {
            if (_runner.Phase != WalkPhase.Walking) return;
            WalkZone z = WalkZones.At(_runner.Edge, _runner.S);
            if (_zoned && z == _zone) return;
            _zoned = true;
            _zone = _sky.Zone = z;
            _hud.SetTitle(WalkZones.Title(z));
        }

        // ------------------------------------------------------------------ chạm

        private void Follow(int nook)
        {
            if (_ready && !_leaving) _runner.EnterNook(nook);
        }

        /// <summary>Đang ở chốn nhỏ: chạm món ở đó, chạm bé.</summary>
        private void TapNook(Vector2 screen)
        {
            _runner.TouchNook();
            NookPlay play = _nooks.Current;
            if (_onPet && (play == null || !play.TapPet())) PetTap();
            else if (!_onPet) play?.Tap(screen);
        }

        /// <summary>Lối vào chốn nhỏ dưới ngón tay (chạm vào lối cỏ rạp hoặc dải hương), kể cả chốn chưa biết: người chơi tự để ý thấy cũng vào được. −1 = không có.</summary>
        private int NookAt(Vector2 screen)
        {
            if (_cam == null) return -1;
            WalkMap m = _runner.Map;
            foreach (WalkNook k in m.Nooks)
            {
                if (k.Edge != _runner.Edge || Mathf.Abs(k.S - _runner.S) > _runner.Config.NookRange || _runner.Nooks.Contains(k.Id)) continue;
                for (float s = 0.8f; s < Mathf.Min(7f, k.Length); s += 0.6f)
                {
                    NVec2 p = k.Point(s, out _);
                    Vector3 w = transform.TransformPoint(new Vector3(p.X, m.Height(p.X, p.Y) + 0.15f, p.Y));
                    Vector3 at = _cam.WorldToScreenPoint(w);
                    if (at.z <= 0.1f) continue;
                    float r = Mathf.Max(48f * _dpi, (_cam.WorldToScreenPoint(w + _cam.transform.right * 0.55f) - at).magnitude);
                    if ((new Vector2(at.x, at.y) - screen).magnitude < r) return k.Id;
                }
            }
            return -1;
        }
    }
}
