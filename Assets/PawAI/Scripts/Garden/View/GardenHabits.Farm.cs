using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bé làm vườn rau (28/12, Dat: "mọi thao tác nên để bé làm: từ gieo hạt, bắt sâu, tưới nước, thu hoạch"). Bạn chạm luống = nhờ bé 1 việc, vào hàng chờ
    /// <see cref="FarmService.Orders"/>; bé rảnh (hay đang chơi linh tinh) là ra làm lần lượt, bị gọi đi giữa chừng thì lát sau quay lại làm tiếp,
    /// đang ngủ / ốm / ăn thì để đó.
    ///  * gieo: đào 3 hố nhỏ dọc luống, nhả hạt vào từng hố, rồi đi múc nước về tưới;
    ///  * bắt sâu: rình, lắc mông, vồ (có lúc vồ hụt);
    ///  * tưới: ra ao ngậm lá sen múc nước, đi chậm về nghiêng lá đổ dọc luống;
    ///  * hái: cúi hái từng cụm bỏ lên lá sen, tha ra giỏ cạnh khay ăn đổ vào.
    /// Vườn rau chỉ đổi đúng lúc bé làm tới (<see cref="FarmService.Do"/>).
    /// </summary>
    public sealed partial class GardenHabits
    {
        private static readonly float[] WorkSpots = { 0.18f, 0.5f, 0.82f };
        private static readonly Color Soil = new Color(0.4f, 0.27f, 0.18f, 1f);

        private float _orderIn;
        private int _spotNo, _gain;
        private CropKind _gainKind;
        private bool _farmDone;   // việc này đã đổi vườn rau rồi (hạt đã xuống đất / sâu đã trúng / quả đã hái)
        private Transform _load;  // quả trên lá sen lúc tha ra giỏ

        // ------------------------------------------------------------------ nhận việc

        /// <summary>Bạn nhờ bé làm 1 việc ở luống `plot`. Trả về bé làm ngay hay vì sao chưa. Nobody = chưa có bé, không nhận.</summary>
        public PetHelp AskFarm(int plot, FarmJob job, CropKind crop = CropKind.Strawberry)
        {
            PetController pc = _pet?.Invoke();
            if (pc == null || _farmSvc == null || _pets == null || !_pets.HasPet) return PetHelp.Nobody;
            bool waiting = _farmSvc.NextOrder() != null;
            if (!_farmSvc.Order(plot, job, crop) && _farmSvc.OrderAt(plot, job) == null) return PetHelp.Nobody;
            if (pc.IsSleeping) return PetHelp.Asleep;
            if (HealthRules.IsIll(_pets.Current.Health.Stage)) return PetHelp.Ill;
            if (waiting || !Ready(pc)) return PetHelp.Later;
            _orderIn = 0.15f;
            return PetHelp.Going;
        }

        /// <summary>Bé nhận việc vườn được ngay: đang rảnh, hoặc đang làm chuyện bỏ dở được (đuổi bướm, phơi nắng...).</summary>
        private static bool Ready(PetController pc)
        {
            PetDoing d = pc.Doing;   // đang được vuốt, chờ khăn, ăn dở...: để yên
            return (d == PetDoing.Free || d == PetDoing.MealLeft) && !pc.InCeremony &&
                   (pc.IsFree || (pc.Habit != null && pc.Habit.Order == null && HabitService.YieldsToOrder(pc.Habit.Kind)));
        }

        private void TickOrders(PetController pc, float dt)
        {
            if (_farmSvc == null || _farmSvc.Orders.Count == 0) return;
            if (!Ready(pc) || HealthRules.IsIll(_pets.Current.Health.Stage))
            {
                _orderIn = Mathf.Max(_orderIn, 0.6f);   // vừa xong việc khác: thở 1 nhịp rồi mới đi
                return;
            }
            if ((_orderIn -= dt) > 0f) return;
            FarmOrder o = _farmSvc.NextOrder();
            if (o == null) return;
            _orderIn = 0.6f;
            Farm?.Invoke()?.RefreshNow();   // sâu vừa bò tới, cây vừa chín: hình phải có trước khi bé ra
            HabitKind k = HabitService.KindOf(o.Job);
            pc.BeginHabit(new HabitPlan { Kind = k, Seconds = 70f, Voice = HabitService.VoiceOf(k), Order = o });
        }

        /// <summary>Còn việc khác đang chờ: khỏi vẫy đuôi lâu, làm tiếp luôn.</summary>
        private float RestAfterJob => _farmSvc != null && _farmSvc.NextOrder() != null ? 0.35f : 2.2f;

        /// <summary>Tới lúc việc thành thật. Bé tự ý làm mà bạn cũng vừa nhờ đúng việc đó thì tính là việc bạn nhờ.</summary>
        private FarmResult DoJob(FarmJob job, out int count)
        {
            _farmDone = true;
            count = 0;
            FarmOrder o = _plan.Order ?? _farmSvc.OrderAt(_plot, job);
            FarmResult r = o != null ? _farmSvc.Do(o, out count) : job == FarmJob.Water ? _farmSvc.Water(_plot, byPet: true) : job == FarmJob.Bug ? _farmSvc.CatchPest(_plot) : FarmResult.Empty;
            Farm?.Invoke()?.RefreshNow();
            return r;
        }

        /// <summary>Việc bạn nhờ không còn cần nữa (mưa vừa tưới, sâu đã đi...): bé thôi.</summary>
        private bool Pointless => _plan.Order != null && !_farmDone && !_farmSvc.Fits(_plan.Order);

        private void BeginFarm(HabitPlan plan, Vector3 pos)
        {
            FarmView fv = Farm?.Invoke();
            _farmDone = false;
            _dodged = false;
            _spotNo = 0;
            _gain = 0;
            _plot = plan.Order != null ? plan.Order.Plot
                  : _farmSvc == null ? -1 : plan.Kind == HabitKind.CatchBug ? _farmSvc.PestPlot : plan.Kind == HabitKind.WaterCrops ? _farmSvc.DryPlot() : -1;
            bool ok = fv != null && _plot >= 0 && _plot < fv.RowCount;
            if (ok && plan.Kind == HabitKind.CatchBug) ok = fv.PestAt(_plot).HasValue;
            if (ok && plan.Kind == HabitKind.WaterCrops)
            {
                _spot = PondSpot(_plot);
                if (_spot == null)   // vườn không có ao: ngậm lá có sẵn nước mưa ra tưới luôn
                {
                    if (plan.Order == null) ok = false;
                    else
                    {
                        HoldLotus(true, true);
                        Phase(2);
                    }
                }
                else AimPond();
            }
            else if (ok && plan.Kind == HabitKind.CatchBug) _goal = fv.PestAt(_plot).Value;
            else if (ok) _goal = WorkStand(fv);
            if (ok) return;
            plan.Kind = HabitKind.Explore;
            _goal = PointNear(pos, 2f, 4f);
        }

        /// <summary>Hết việc vườn (xong / bị gọi đi): trả lại cây chưa hái, quả đã hái thì vào giỏ.</summary>
        private void EndFarm()
        {
            ClearLoad();
            if (_plan?.Order != null) _plan.Order.StartedUtc = null;
            FarmView fv = Farm?.Invoke();
            if (fv == null || _plan == null) return;
            if (_plan.Kind == HabitKind.HarvestCrops)
            {
                fv.PutBack(_plot);
                fv.HoldBasket(false);
            }
            if (_plan.Order != null && _farmDone) _orderIn = 0.3f;
            else if (_plan.Order != null) _orderIn = 1.5f;   // bạn gọi đi giữa chừng: lát nữa quay lại làm tiếp
        }

        /// <summary>Chỗ đứng sau luống ở điểm làm việc đang tới (mặt nhìn ra camera, thấy rõ chân trước).</summary>
        private Vector3 WorkStand(FarmView fv) => fv.RowPoint(_plot, WorkSpots[Mathf.Min(_spotNo, WorkSpots.Length - 1)]) + new Vector3(0f, 0f, 0.42f);

        private Vector3 WorkPoint(FarmView fv) => fv.RowPoint(_plot, WorkSpots[Mathf.Min(_spotNo, WorkSpots.Length - 1)]) + Vector3.up * 0.13f;

        private void AimPond()
        {
            _goal = new Vector3(_spot.Stand.X, 0f, _spot.Stand.Y);
            _anchor = new Vector3(_spot.Water.X, _spot.Surface, _spot.Water.Y);
        }

        // ------------------------------------------------------------------ gieo hạt

        /// <summary>Chạy ra luống → ở 3 chỗ dọc luống: cào 1 hố nhỏ, nhả hạt vào → lấp đất, vẫy đuôi. Tưới là việc kế tiếp trong hàng chờ.</summary>
        private void SowSeeds(PetController pc, Vector3 pos, float dt)
        {
            FarmView fv = Farm?.Invoke();
            if (fv == null || Pointless) { Done(pc); return; }
            Vector3 hole = WorkPoint(fv);
            switch (_phase)
            {
                case 0:   // tới chỗ gieo
                    _goal = WorkStand(fv);
                    pc.HabitMove(_goal, _spotNo == 0, _spotNo == 0 ? 1f : 0.8f);
                    if (pc.GroundDistance(_goal) < 0.17f || _phaseT > (_spotNo == 0 ? 14f : 2.5f))
                    {
                        Phase(1);
                        StartStrokes();
                    }
                    break;
                case 1:   // cào hố
                    if (SoilStrokes(pc, hole, pos, dt, 3, false))
                    {
                        Phase(2);
                        pc.Avatar.PlayEat();   // cúi nhả hạt
                        _impactDone = false;
                    }
                    break;
                case 2:   // hạt rơi xuống hố
                    pc.HabitHold(hole);
                    if (_phaseT > 0.4f && !_impactDone)
                    {
                        _impactDone = true;
                        fv.SeedsFall(pc.MouthPosition, hole);
                    }
                    if (_phaseT > 0.95f)
                    {
                        Phase(3);
                        StartStrokes();
                    }
                    break;
                case 3:   // lấp đất
                    if (!SoilStrokes(pc, hole, pos, dt, 2, true)) break;
                    if (++_spotNo < WorkSpots.Length)
                    {
                        Phase(0);
                        break;
                    }
                    if (DoJob(FarmJob.Sow, out _) == FarmResult.Ok) Voice(VoiceMood.Happy);
                    Phase(4);
                    Idle(pc, IdleAct.TailFlick, 1.4f);
                    break;
                default:
                    pc.HabitHold();
                    if (_phaseT > RestAfterJob) Done(pc);
                    break;
            }
        }

        /// <summary>Cào đất luống từng nhát đổi chân, đất tơi văng ra. true = đủ `total` nhát.</summary>
        private bool SoilStrokes(PetController pc, Vector3 hole, Vector3 pos, float dt, int total, bool cover)
        {
            pc.HabitHold(hole);
            if (_strokeT <= 0f)
            {
                if (_strokes >= total) return true;
                pc.Avatar.PlayEmote(PetEmote.PawBat, StrokeSeconds);
                _strokeHit = false;
            }
            _strokeT += dt;
            if (!_strokeHit && _strokeT >= StrokeSeconds * PetEmotes.PawBatContact)
            {
                _strokeHit = true;
                Vector3 back = Flat(pos - hole).normalized, side = Vector3.Cross(Vector3.up, back) * (_strokes % 2 == 0 ? 1f : -1f);
                Grains(hole + side * 0.05f, cover ? side * 0.4f - back * 0.2f : back * 0.8f + side * 0.4f, cover ? 7 : 12, cover ? 0.55f : 0.9f, Soil);
                Sfx.PlayVaried(SoundId.Dig, cover ? 0.2f : 0.32f);
            }
            if (_strokeT >= StrokeSeconds)
            {
                _strokeT = 0f;
                _strokes++;
            }
            return false;
        }

        // ------------------------------------------------------------------ hái

        /// <summary>Chạy ra luống → cúi hái từng cụm (3 chỗ), quả nhảy lên lá sen bé ngậm → đi ra giỏ cạnh khay ăn, nghiêng lá đổ vào giỏ → vẫy đuôi.</summary>
        private void HarvestCrops(PetController pc, Vector3 pos, float dt)
        {
            FarmView fv = Farm?.Invoke();
            if (fv == null || Pointless) { Done(pc); return; }
            switch (_phase)
            {
                case 0:   // tới cụm cây
                    _goal = WorkStand(fv);
                    pc.HabitMove(_goal, _spotNo == 0, _spotNo == 0 ? 1f : 0.8f);
                    if (pc.GroundDistance(_goal) < 0.17f || _phaseT > (_spotNo == 0 ? 14f : 2.5f))
                    {
                        Phase(1);
                        _impactDone = false;
                        _gainKind = _farmSvc.Plot(_plot).Crop;
                        if (!_lotusHeld) HoldLotus(true, false);
                        pc.Avatar.PlayEat();
                    }
                    break;
                case 1:   // cúi hái, quả nhảy lên lá
                    pc.HabitHold(WorkPoint(fv));
                    if (_phaseT > 0.45f && !_impactDone)
                    {
                        _impactDone = true;
                        int total = _farmSvc.Def(_gainKind).Yield, part = WorkSpots.Length;
                        int from = total * _spotNo / part, to = total * (_spotNo + 1) / part;
                        fv.Pick(_plot, WorkSpots[_spotNo], 0.5f / part + 0.01f);
                        for (int i = from; i < to; i++) Load(fv, i, WorkPoint(fv));
                        Sfx.PlayVaried(SoundId.PlantPop, 0.4f);
                    }
                    if (_phaseT < 1.05f) break;
                    if (++_spotNo < WorkSpots.Length)
                    {
                        Phase(0);
                        break;
                    }
                    fv.HoldBasket(true);   // quả còn trên lá: giỏ chưa đầy lên vội
                    if (DoJob(FarmJob.Harvest, out _gain) != FarmResult.Ok) { Done(pc); return; }
                    Phase(2);
                    break;
                case 2:   // tha ra giỏ (đi nhẹ cho khỏi rơi quả)
                    _goal = fv.BasketStand;
                    pc.HabitMove(_goal, false, 1.15f);
                    if (pc.GroundDistance(_goal) < 0.25f || _phaseT > 18f)
                    {
                        Phase(3);
                        _impactDone = false;
                    }
                    break;
                case 3:   // nghiêng lá đổ vào giỏ
                    pc.HabitHold(fv.BasketTop);
                    _lotusTilt = Mathf.MoveTowards(_lotusTilt, 1f, dt * 2.5f);
                    if (_phaseT > 0.3f && !_impactDone)
                    {
                        _impactDone = true;
                        Vector3 leaf = _lotus != null ? _lotus.position : pc.MouthPosition;
                        ClearLoad();
                        for (int i = 0; i < _gain; i++) fv.FruitHop(_gainKind, leaf, () => fv.BasketTop, 0.4f, i * 0.07f, 0.25f);
                    }
                    if (_phaseT > 0.85f + 0.07f * _gain)
                    {
                        fv.HoldBasket(false);
                        fv.RefreshNow();
                        Sfx.Play(SoundId.Success, 0.45f);
                        Voice(VoiceMood.Happy);
                        GardenUi.Toast("+" + _gain + " " + _farmSvc.Def(_gainKind).Name + " vào giỏ cạnh khay ăn", 2.6f);
                        Phase(4);
                        DropLotus();
                        Idle(pc, IdleAct.TailFlick, 1.4f);
                    }
                    break;
                default:
                    pc.HabitHold();
                    if (_phaseT > RestAfterJob) Done(pc);
                    break;
            }
        }

        /// <summary>Quả thứ i nhảy từ cây lên lá sen: quả nằm sẵn trên lá, hiện lên lúc bay tới nơi.</summary>
        private void Load(FarmView fv, int i, Vector3 from)
        {
            EnsureLotus();
            if (_load == null)
            {
                _load = new GameObject("Load").transform;
                _load.SetParent(_lotus, false);
            }
            Vector3 at = FarmView.LeafSpot(i);
            Transform fruit = fv.FruitOn(_gainKind, _load, at, 0.045f);
            fruit.gameObject.AddComponent<PopLater>().Wait(0.45f);
            fv.FruitHop(_gainKind, from + new Vector3(Random.Range(-0.12f, 0.12f), 0.05f, 0f), () => _load != null ? _load.TransformPoint(at) : from, 0.45f, 0f, 0.35f);
        }

        private void ClearLoad()
        {
            if (_load == null) return;
            Destroy(_load.gameObject);
            _load = null;
        }

        // ------------------------------------------------------------------ tưới + bắt sâu (16/12)

        /// <summary>Bờ ao sen gần luống nhất (bé múc nước ao, không múc suối); vườn không có bờ ao thì lấy bờ suối gần nhất.</summary>
        private WaterSpot PondSpot(int plot)
        {
            IReadOnlyList<WaterSpot> spots = WaterSpots?.Invoke();
            FarmView fv = Farm?.Invoke();
            if (spots == null || spots.Count == 0 || fv == null) return null;
            Vector3 row = fv.RowPoint(plot, 0.5f);
            WaterSpot best = null;
            float bestD = float.MaxValue;
            for (int pass = 0; pass < 2 && best == null; pass++)
                foreach (WaterSpot w in spots)
                {
                    if (pass == 0 && w.Stream) continue;
                    float d = (new Vector3(w.Stand.X, 0f, w.Stand.Y) - Flat(row)).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = w; }
                }
            return best;
        }

        /// <summary>
        /// Bé tưới rau: chạy ra bờ ao sen → cúi ngậm 1 lá sen, múc đầy nước → đi chậm về (lá nước sóng sánh) → đứng sau luống nghiêng lá đổ nước dọc luống
        /// (đất sẫm lại) → đặt lá xuống, vẫy đuôi. Bé tự ý đi tưới mà còn luống khô thì quay lại ao múc tiếp.
        /// </summary>
        private void WaterCrops(PetController pc, Vector3 pos, float dt)
        {
            FarmView fv = Farm?.Invoke();
            if (fv == null || _farmSvc == null || _plot < 0 || Pointless) { Done(pc); return; }
            Vector3 water = _anchor;
            switch (_phase)
            {
                case 0:   // chạy ra bờ ao
                    pc.HabitMove(_goal, true);
                    if (pc.GroundDistance(_goal) < 0.25f || _phaseT > 14f)
                    {
                        Phase(1);
                        pc.HabitHold(water);
                        pc.Avatar.PlayEat();   // cúi xuống mặt ao
                    }
                    break;
                case 1:   // ngậm lá sen, múc nước
                    pc.HabitHold(water);
                    if (_phaseT > 0.5f && !_lotusHeld) HoldLotus(true, false);
                    if (_phaseT > 0.9f && _count == 0)
                    {
                        _count = 1;
                        Splash(water, Flat(water - pos));
                        HoldLotus(true, true);
                    }
                    if (_phaseT > 1.6f) Phase(2);
                    break;
                case 2:   // đi về luống (đi nhẹ cho khỏi đổ nước)
                    _goal = fv.RowStand(_plot);
                    pc.HabitMove(_goal, false, 1.05f);
                    if (pc.GroundDistance(_goal) < 0.3f || _phaseT > 16f)
                    {
                        Phase(3);
                        _count = 0;
                        pc.HabitHold(fv.RowPoint(_plot, 0.5f));
                        Sfx.PlayVaried(SoundId.WaterPour, 0.45f);
                    }
                    break;
                case 3:   // nghiêng lá đổ nước dọc luống
                    pc.HabitHold(fv.RowPoint(_plot, 0.5f));
                    _lotusTilt = Mathf.MoveTowards(_lotusTilt, 1f, dt * 2.5f);
                    if (_phaseT > 0.35f && _count == 0)
                    {
                        _count = 1;
                        fv.PourFx(_plot, _lotus != null ? _lotus.position : pc.MouthPosition);
                    }
                    if (_phaseT > 1.5f)
                    {
                        HoldLotus(true, false);
                        _lotusTilt = 0f;
                        if (DoJob(FarmJob.Water, out _) == FarmResult.Ok) _bus?.Publish(new PetDeed(DeedKind.WaterCrops));
                        int next = _plan.Order == null ? _farmSvc.DryPlot((_plot + 1) % Mathf.Max(1, _farmSvc.PlotCount)) : -1;
                        if (next >= 0 && _t < _plan.Seconds - 14f)
                        {
                            _plot = next;   // còn luống khô: quay lại ao múc tiếp
                            _spot = PondSpot(_plot) ?? _spot;
                            AimPond();
                            _count = 0;
                            Phase(0);
                        }
                        else
                        {
                            Phase(4);
                            Voice(VoiceMood.Happy);
                            Idle(pc, IdleAct.TailFlick, 1.6f);
                        }
                    }
                    break;
                default:   // đặt lá xuống, vẫy đuôi
                    pc.HabitHold();
                    if (_phaseT > 0.3f && _lotusHeld) DropLotus();
                    if (_phaseT > RestAfterJob) Done(pc);
                    break;
            }
        }

        /// <summary>Bé bắt sâu: chạy tới luống có sâu → khom rình lắc mông → vồ chân trúng sâu (sâu văng đi, lá bay) → ngồi vẫy đuôi.</summary>
        private void CatchBug(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            FarmView fv = Farm?.Invoke();
            Vector3? at = fv != null && _plot >= 0 ? fv.PestAt(_plot) : null;
            if (_phase < 3 && !_farmDone && !at.HasValue)   // sâu đi mất (cây vừa chín): bé ngó quanh rồi thôi
            {
                Phase(3);
                _farmDone = true;
                sa?.SetProwl(0f);
                Idle(pc, IdleAct.ScanAround, 1.4f);
                return;
            }
            Vector3 bug = at ?? _goal;
            if (at.HasValue) _goal = bug;
            Vector3 stand = bug + new Vector3(0f, 0f, 0.74f);   // rình cách 1 đoạn, mũi chưa chạm sâu (28/12: sâu to hơn)
            switch (_phase)
            {
                case 0:   // chạy tới
                    pc.HabitMove(stand, true);
                    if (pc.GroundDistance(stand) < 0.3f || _phaseT > 10f)
                    {
                        Phase(1);
                        pc.HabitHold(bug);
                        pc.Stalk(bug);
                    }
                    break;
                case 1:   // khom rình
                    pc.HabitHold(bug);
                    sa?.SetProwl(0.8f);
                    if (_phaseT > PetEmotes.Seconds(PetEmote.ButtWiggle))
                    {
                        Phase(2);
                        sa?.SetProwl(0f);
                        pc.PawBat(bug);
                    }
                    break;
                case 2:   // nhào tới vồ
                    if (_impactDone) pc.HabitHold(bug);
                    else pc.HabitMove(bug + new Vector3(0f, 0f, 0.48f), true);
                    if (_phaseT > PetEmotes.Seconds(PetEmote.PawBat) * PetEmotes.PawBatContact && !_impactDone)
                    {
                        _impactDone = true;
                        if (!_dodged && Random.value < 0.4f)   // vồ hụt: sâu búng mình sang chỗ khác trên luống, bé rình lại
                        {
                            _dodged = true;
                            fv.PestDodge(_plot);
                            Sfx.PlayVaried(SoundId.Swish, 0.3f);
                            break;
                        }
                        fv.PestCaughtFx(_plot);
                        if (DoJob(FarmJob.Bug, out _) == FarmResult.Ok) _bus?.Publish(new PetDeed(DeedKind.CatchBug));
                        _g.Burst(new Vector3(pos.x, pos.y + 0.5f, pos.z), new Color(2.2f, 1.9f, 1.1f), 6, 1.2f, 0.05f, 0.35f, null, 0f, 2f);
                        Voice(VoiceMood.Happy);
                    }
                    if (_phaseT > 0.9f)
                    {
                        _impactDone = false;
                        int more = _farmSvc.HasPest(_plot) ? _plot : _plan.Order == null ? _farmSvc.PestPlot : -1;   // vồ hụt: rình tiếp; tự ý đi bắt thì sang luống khác
                        if (more >= 0 && fv.PestAt(more).HasValue && _t < _plan.Seconds - 8f)
                        {
                            if (more != _plot) _dodged = false;
                            _plot = more;
                            _farmDone = false;
                            Phase(0);
                            break;
                        }
                        Phase(3);
                        Idle(pc, IdleAct.TailFlick, 1.6f);
                    }
                    break;
                default:
                    pc.HabitHold();
                    if (_phaseT > RestAfterJob) Done(pc);
                    break;
            }
        }
    }

    /// <summary>Ẩn 1 lúc rồi bật lên đúng cỡ (quả vừa bay tới lá).</summary>
    public sealed class PopLater : MonoBehaviour
    {
        private Vector3 _full;
        private float _left;

        public void Wait(float seconds)
        {
            _full = transform.localScale;
            _left = seconds;
            transform.localScale = Vector3.zero;
        }

        private void Update()
        {
            if ((_left -= Time.deltaTime) > 0f) return;
            transform.localScale = _full;
            Destroy(this);
        }
    }
}
