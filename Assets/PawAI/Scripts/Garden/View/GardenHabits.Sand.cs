using System;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using Random = UnityEngine.Random;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bé cào cát (24/12, Dat: "làm hiệu ứng bé cào cát lấp lại đi"): đổi chân từng nhát, mỗi nhát cát lõm xuống thật (<see cref="SandBed"/>), hạt cát +
    /// bụi văng ra sau; rồi lùa cát lấp hố lại. Dùng cho 2 lúc: bạn chạm góc cát (bé ra cào chơi, 2 chỗ liền), và bé đi vệ sinh (đào, ngồi, lấp).
    /// </summary>
    public sealed partial class GardenHabits
    {
        /// <summary>1 nhát cào dài bấy nhiêu giây (chạm cát ở giữa nhát); bé đứng cách hố bấy nhiêu mét.</summary>
        private const float StrokeSeconds = 0.44f, SandReach = 0.36f;
        private const int DigStrokes = 6, CoverStrokes = 7;

        private static readonly NVec2[] SandSpots = { new NVec2(0.26f, -0.38f), new NVec2(-0.22f, -0.46f), new NVec2(0.42f, 0.06f), new NVec2(0.02f, -0.12f) };

        /// <summary>Mặt cát góc vệ sinh (GardenToilet gắn).</summary>
        public Func<SandView> Sand { get; set; }

        private Vector3 _hole;
        private int _strokes, _round, _sandSpot;
        private float _strokeT;
        private bool _strokeHit;

        /// <summary>Bé đang đứng ở đâu (GardenToilet in dấu chân lên cát). null = không có bé.</summary>
        public Vector3? PetAt => _pet?.Invoke() is PetController pc && pc != null ? pc.transform.position : (Vector3?)null;

        /// <summary>Bạn chạm góc cát: bé chạy ra cào cát chơi. false = bé đang ngủ / bận.</summary>
        public bool PlaySand()
        {
            PetController pc = _pet?.Invoke();
            return pc != null && !pc.IsSleeping && pc.IsFree && Sand?.Invoke() != null && Force(HabitKind.SandPlay);
        }

        private void BeginSand()
        {
            _round = 0;
            _sandSpot = Random.Range(0, SandSpots.Length);
            PickSandSpot();
        }

        private void PickSandSpot()
        {
            SandView sand = Sand?.Invoke();
            if (sand == null) return;
            AimHole(sand.World(SandSpots[_sandSpot % SandSpots.Length]));
        }

        /// <summary>Bé đứng sau hố (phía xa camera), mặt nhìn ra: thấy rõ 2 chân trước cào.</summary>
        private void AimHole(Vector3 hole)
        {
            _hole = hole;
            _goal = new Vector3(hole.x, 0f, hole.z + SandReach);
        }

        private void StartStrokes()
        {
            _strokes = 0;
            _strokeT = 0f;
            _strokeHit = false;
        }

        /// <summary>Cào / lấp từng nhát quanh hố. true = đủ `total` nhát.</summary>
        private bool Strokes(PetController pc, Vector3 pos, float dt, int total, bool cover, float pile)
        {
            pc.HabitHold(_hole);
            if (_strokeT <= 0f)
            {
                if (_strokes >= total) return true;
                pc.Avatar.PlayEmote(PetEmote.PawBat, StrokeSeconds);   // mỗi lần gọi là đổi chân
                _strokeHit = false;
            }
            _strokeT += dt;
            if (!_strokeHit && _strokeT >= StrokeSeconds * PetEmotes.PawBatContact)
            {
                _strokeHit = true;
                SandView sand = Sand?.Invoke();
                Vector3 back = Flat(pos - _hole).normalized, side = Vector3.Cross(Vector3.up, back) * (_strokes % 2 == 0 ? 1f : -1f);
                if (sand != null)
                {
                    if (cover) sand.Fill(_hole, pile, 1.25f);
                    else sand.Scoop(_hole + side * 0.035f, back + side * 0.35f);
                }
                Grains(_hole + side * 0.04f, cover ? -back * 0.35f + side * 0.5f : back + side * 0.35f, cover ? 8 : 15, cover ? 0.6f : 1f);
                Sfx.PlayVaried(SoundId.Rake, cover ? 0.22f : 0.34f);
            }
            if (_strokeT >= StrokeSeconds)
            {
                _strokeT = 0f;
                _strokes++;
            }
            return false;
        }

        /// <summary>Hạt cát văng thành chùm + làn bụi mỏng là đất.</summary>
        private void Grains(Vector3 at, Vector3 dir, int count, float power, Color? tint = null)
        {
            Color sand = tint ?? new Color(0.86f, 0.74f, 0.54f, 1f);
            for (int i = 0; i < count; i++)
            {
                float shade = Random.Range(0.72f, 1f);
                var c = new Color(sand.r * shade, sand.g * shade, sand.b * shade, 1f);
                _g.Emit(new Glow
                {
                    Pos = at + new Vector3(Random.Range(-0.05f, 0.05f), 0.02f, Random.Range(-0.04f, 0.04f)),
                    Vel = dir * (Random.Range(0.5f, 1.5f) * power) + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.7f, 1.7f) * power, Random.Range(-0.25f, 0.25f)),
                    Color = c, EndColor = c, Size = Random.Range(0.012f, 0.028f), EndSize = 0.01f, Life = Random.Range(0.35f, 0.6f), Gravity = 6.5f, Drag = 0.4f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 1f,
                });
            }
            var dust = new Color(sand.r * 0.72f, sand.g * 0.74f, sand.b * 0.8f, 0.5f);
            _g.Emit(new Glow
            {
                Pos = at + Vector3.up * 0.05f, Vel = dir * 0.35f + Vector3.up * 0.12f, Color = dust, EndColor = new Color(dust.r, dust.g, dust.b, 0f),
                Size = 0.12f, EndSize = 0.34f, Life = 0.75f, Drag = 1.8f, Shape = GlowShape.Smoke, Facing = GlowFacing.Camera, Opacity = 0.45f, Angle = Random.Range(0f, 360f), Spin = 20f,
            });
        }

        /// <summary>Chạm góc cát: chạy ra → hít hít → cào hố → lùa cát lấp lại → sang chỗ bên cạnh cào tiếp → rũ cát khỏi lông.</summary>
        private void SandPlay(PetController pc, Vector3 pos, float dt)
        {
            if (Sand?.Invoke() == null) { Done(pc); return; }
            switch (_phase)
            {
                case 0:   // chạy ra
                    pc.HabitMove(_goal, _round == 0, _round == 0 ? 1f : 0.7f);
                    if (pc.GroundDistance(_goal) < 0.16f || _phaseT > (_round == 0 ? 12f : 2.5f))
                    {
                        Phase(1);
                        pc.HabitHold(_hole);
                        Idle(pc, IdleAct.Sniff, _round == 0 ? 0.9f : 0.5f);
                    }
                    break;
                case 1:   // hít mặt cát
                    pc.HabitHold(_hole);
                    if (_phaseT > (_round == 0 ? 0.95f : 0.55f))
                    {
                        Phase(2);
                        StartStrokes();
                    }
                    break;
                case 2:   // cào hố
                    if (Strokes(pc, pos, dt, DigStrokes, false, 0f))
                    {
                        Phase(3);
                        StartStrokes();
                    }
                    break;
                case 3:   // lấp lại
                    if (Strokes(pc, pos, dt, CoverStrokes, true, 0.012f))
                    {
                        if (++_round < 2)
                        {
                            _sandSpot++;
                            PickSandSpot();
                            Phase(0);
                            break;
                        }
                        Phase(4);
                        pc.HabitHold();
                        pc.Avatar.PlayEmote(PetEmote.ShakeOff);
                        Voice(VoiceMood.Happy);
                        Grains(pos + Vector3.up * 0.2f, Vector3.zero, 10, 0.7f);
                    }
                    break;
                default:   // rũ cát
                    pc.HabitHold();
                    if (_phaseT > PetEmotes.Seconds(PetEmote.ShakeOff) + 0.3f) Done(pc);
                    break;
            }
        }
    }
}
