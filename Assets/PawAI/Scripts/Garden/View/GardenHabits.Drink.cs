using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Khát thì ra bờ hồ uống nước (Dat 16/12, luật khát ở <see cref="MealService"/>): bé đi (khát lắm thì chạy) ra bờ suối / bờ ao sen gần nhất
    /// (chỗ đứng tính sẵn như vọc nước: bờ khô, không dốc, mõm với tới mặt nước), khom người nhìn nước, liếm chụt chụt từng ngụm (mặt nước gợn vòng
    /// mỗi lần lưỡi chạm), giữa chừng ngẩng lên liếm mép cho nước nhỏ giọt, uống đã rồi ngồi xuống thở phào. Khát càng nhiều uống càng nhiều ngụm.
    /// </summary>
    public sealed partial class GardenHabits
    {
        private MealService _meals;
        private static readonly MealCue[] LapCues = MealCues.For(FoodKind.Milk, PetEmote.Lap);
        private int _laps;

        private void BeginDrink(HabitPlan plan, Vector3 pos)
        {
            plan.Seconds = 30f;
            float thirst = _meals != null ? _meals.Thirst : 1f;
            _laps = 3 + Mathf.RoundToInt(Mathf.Clamp01(thirst) * 4f);   // 16/12 tối: mỗi lượt liếm dài hơn (1,4 s), bớt lượt
            _spot = PawAI.Garden.Scenery.WaterPlay.Pick(WaterSpots?.Invoke(), new System.Numerics.Vector2(pos.x, pos.z), Random.value, Random.value);
            if (_spot == null)   // vườn không có hồ (vườn phẳng cũ): coi như uống ở chậu nước, không để bé đòi mãi
            {
                _goal = pos;
                _anchor = pos + Vector3.forward * 0.5f;
                return;
            }
            _goal = new Vector3(_spot.Stand.X, 0f, _spot.Stand.Y);
            _anchor = new Vector3(_spot.Water.X, _spot.Surface, _spot.Water.Y);
        }

        private void Drink(PetController pc, Vector3 pos, float dt)
        {
            if (_spot == null)
            {
                _meals?.Drank();
                Done(pc);
                return;
            }
            Vector3 water = _anchor;
            switch (_phase)
            {
                case 0:   // ra bờ: khát lắm thì chạy
                    pc.HabitMove(_goal, _laps >= 8, 1f);
                    if (pc.GroundDistance(_goal) < 0.22f || _phaseT > 9f)
                    {
                        Phase(1);
                        pc.HabitHold(water);
                    }
                    break;
                case 1:   // khom người nhìn mặt nước
                    pc.HabitHold(water);
                    if (_phaseT > 0.6f)
                    {
                        Phase(2);
                        Lap(pc, water);
                    }
                    break;
                case 2:   // liếm từng ngụm
                    pc.HabitHold(water);
                    foreach (MealCue c in LapCues)   // tiếng liếm khớp từng lần lưỡi chạm nước
                    {
                        float at = c.At * PetEmotes.Seconds(PetEmote.Lap);
                        if (_phaseT >= at && _phaseT - dt < at) Sfx.PlayVaried(c.Sound, 0.26f * c.Gain, 0.1f);
                    }
                    if (_phaseT >= PetEmotes.Seconds(PetEmote.Lap))
                    {
                        _count++;
                        if (_count >= _laps)
                        {
                            Phase(4);
                            _meals?.Drank();
                            pc.Avatar?.PlayEmote(PetEmote.LickLips);
                            Sfx.PlayVaried(SoundId.Swallow, 0.3f, 0.08f);
                            Voice(VoiceMood.Content);
                        }
                        else if (_count == _laps / 2)   // ngẩng lên nghỉ 1 nhịp: liếm mép, nước nhỏ giọt
                        {
                            Phase(3);
                            pc.Avatar?.PlayEmote(PetEmote.LickLips);
                            WaterSplash?.Invoke(water, 0.12f);
                        }
                        else
                        {
                            Phase(2);
                            Lap(pc, water);
                        }
                    }
                    break;
                case 3:   // nghỉ giữa chừng
                    pc.HabitHold(water);
                    if (_phaseT > PetEmotes.Seconds(PetEmote.LickLips))
                    {
                        Phase(2);
                        Lap(pc, water);
                    }
                    break;
                default:   // uống đã: ngồi thở phào
                    pc.HabitHold();
                    if (_phaseT > 0.9f && _phaseT - dt <= 0.9f) Idle(pc, IdleAct.Sit, 1.8f);
                    if (_phaseT > 2.8f) Done(pc);
                    break;
            }
        }

        private void Lap(PetController pc, Vector3 water)
        {
            PlayLap(pc, PetEmote.Lap);
            WaterSplash?.Invoke(water + new Vector3(Random.Range(-0.06f, 0.06f), 0f, Random.Range(-0.06f, 0.06f)), 0.18f);   // gợn vòng nhỏ chỗ lưỡi chạm
        }

        /// <summary>Thân có dáng liếm riêng (thú 4 chân) thì liếm; chưa có thì cúi ăn kiểu cũ.</summary>
        private static void PlayLap(PetController pc, PetEmote e)
        {
            if (pc.Avatar == null) return;
            if (pc.Avatar is PawAI.Pet.View.SpeciesAvatar sa && sa.Motion is QuadMotion) pc.Avatar.PlayEmote(e);
            else pc.Avatar.PlayEat();
        }
    }
}
