using PawAI.Battle;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet.View;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bé chơi với hình nộm ở sân sau (Dat 26/12: "xem hình nộm là vật trang trí vườn cho bé tương tác, bé ra đó thể hiện skill hoặc cào móng"):
    /// cào thì dùng dáng cào cây, rơm bay, hình nộm lắc theo từng nhịp cào; khoe chiêu thì dùng hiệu ứng khoe kỹ năng có sẵn, nhắm vào bụng hình nộm.
    /// Chọn việc nào: HabitService.DummyPlay.
    /// </summary>
    public sealed partial class GardenHabits
    {
        /// <summary>Đứng yên bấy lâu rồi mới chồm lên; chồm + cào bấy lâu; nhát đầu / mỗi nhát (khớp nhịp 2 chân của FelineMotion ClawTree: 1,8 nhát / giây mỗi chân).</summary>
        private const float ClawSettle = 0.35f, ClawSeconds = 3.6f, ClawFirst = 0.55f, ClawBeat = 0.278f;
        private static readonly Color Straw = new Color(0.9f, 0.74f, 0.36f), StrawDark = new Color(0.62f, 0.45f, 0.2f);
        private bool _atSpot;
        private int _dummyHits;

        private void BeginDummy(HabitPlan plan, Vector3 pos)
        {
            GardenZone yard = _layout.Get(ZoneType.TrainingGround);
            _dummyHits = 0;
            _atSpot = false;
            _tree = _dummy.transform.position;
            _treeScale = 1f;
            if (plan.Kind == HabitKind.SkillShow)
            {
                _goal = _tree;   // hướng nhìn
                _anchor = (HabitService.Melee(plan.Look) ? GardenSpots.DummyStand(yard) : GardenSpots.DummyShow(yard)).ToGarden();
            }
            else _goal = GardenSpots.DummyStand(yard).ToGarden();
        }

        /// <summary>Mỗi nhịp cào: hình nộm nghiêng ra rồi bật lại, rơm bung, tiếng cào.</summary>
        private void ClawDummy(Vector3 pos)
        {
            float t = _phaseT - ClawSettle;
            if (t > ClawSeconds * 0.85f || t < ClawFirst + _dummyHits * ClawBeat) return;
            _dummyHits++;
            Vector3 dir = Flat(_tree - pos).normalized;
            _dummy.Hit(dir, 0.2f + 0.07f * (_dummyHits % 3));
            Puff(_dummy.Belly - dir * 0.16f + Vector3.up * Random.Range(-0.12f, 0.1f), -dir, 4);
            Sfx.PlayVaried(SoundId.Scratch, 0.4f, 0.08f);
        }

        private void HitDummy(HabitPlan p, Pal pal, Vector3 fwd)
        {
            _dummyHits = 1;
            _dummy.Hit(fwd, p.Hits > 1 ? 0.6f : 1f);
            Puff(_dummy.Belly, -fwd, 12);
            _g.Flash(_dummy.Belly, pal.Core, 0.5f, 0.12f);
        }

        /// <summary>Chiêu nhiều nhát: từng nhát sau trúng tiếp.</summary>
        private void MoreHits(HabitPlan p, Pal pal, Vector3 fwd)
        {
            if (_dummyHits >= p.Hits || _phaseT < _dummyHits * 0.16f) return;
            _dummyHits++;
            _dummy.Hit(fwd, 0.45f);
            Puff(_dummy.Belly, -fwd, 4);
            _g.Burst(_dummy.Belly, pal.Core, 5, 2.2f, 0.05f, 0.3f, pal.Edge, 3f, 1.5f, true);
        }

        /// <summary>Cọng rơm văng ra khỏi bụng hình nộm rồi rơi xuống.</summary>
        private void Puff(Vector3 at, Vector3 dir, int count)
        {
            for (int i = 0; i < count; i++)
                _g.Emit(new Glow
                {
                    Pos = at + GlowFx.RandomDirection() * 0.07f, Vel = dir * Random.Range(0.5f, 1.4f) + GlowFx.RandomDirection() * 0.6f + Vector3.up * Random.Range(0.6f, 1.5f),
                    Color = Color.Lerp(Straw, StrawDark, Random.value), EndColor = StrawDark, Size = 0.035f, EndSize = 0.025f, Life = Random.Range(0.55f, 0.9f), Gravity = 4.5f, Drag = 0.8f,
                    Stretch = 3.5f, Shape = GlowShape.Dot, Facing = GlowFacing.Velocity, Opacity = 0.95f,
                });
        }
    }
}
