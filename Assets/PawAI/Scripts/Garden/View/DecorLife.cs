using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>Vùng chạm của 1 đồ trang trí (router đọc Kind). Là trigger nằm ngoài nhóm Obstacles: không làm đổi NavMesh, bóng bay xuyên qua.</summary>
    public sealed class DecorHandle : MonoBehaviour
    {
        public DecorKind Kind;
    }

    /// <summary>
    /// Đồ trang trí "sống" (Phase 8.4) — bé dùng được đồ mua ở quầy, không chỉ để ngắm:
    ///  * Ghế gỗ: bé hơi mệt tự ra ghế nhảy lên ngồi nghỉ (bộ não quyết); chạm ghế / thả bé lên ghế = bé ra ngồi.
    ///  * Dây đèn lồng: chạng vạng + đêm (theo ngày / đêm của vườn, Phase 10.1) đèn sáng ấm; chạm = đèn lấp lánh lần lượt + chuông,
    ///    bé ngước nhìn, nhảy lên.
    ///  * Cối xay gió: mỗi ngày 1 túi bánh ở chân cối; chạm = bé chạy tới ăn (no + vui — DailyService quyết).
    ///  * Vòm hoa: 3 con bướm bay quanh vòm; thỉnh thoảng 1 con bay tới rủ bé đuổi (PlayService thưởng); chạm vòm = gọi bướm.
    ///    Đêm bướm đậu nghỉ trong vòm (ẩn đi), sáng lại bay ra.
    /// Luật (tác dụng, thưởng, mỗi ngày 1 túi bánh) nằm ở C# thuần; ở đây chỉ có hình + đưa lệnh.
    /// </summary>
    public sealed class DecorLife : MonoBehaviour
    {
        private sealed class Butterfly
        {
            public Transform Body, WingL, WingR;
            public float Phase, Radius, Height, Scale = 1f;
            public Vector3 Pos;
        }

        private PetBrain _brain;
        private PlayService _play;
        private DailyService _daily;
        private Func<PetController> _pet;
        private readonly Dictionary<DecorKind, Collider> _touch = new Dictionary<DecorKind, Collider>();

        // ghế gỗ
        private bool _hasBench;
        private Vector3 _seat, _benchFront;
        private float _seatBack, _seatFront;   // mặt trước lưng ghế / mép trước mặt ghế, tính từ tâm ghế ra trước (m)
        private PetController _benchPet;

        // dây đèn lồng
        private readonly List<Material> _bulbMats = new List<Material>();
        private readonly List<Color> _bulbBase = new List<Color>();
        private Light _lanternLight;
        private Vector3 _lanternPoint;
        private float _night, _nightGoal, _nightCheck, _twinkleT = -1f, _admireCd;

        // cối xay gió
        private GameObject _basket;
        private GlowFx _treatFx;
        private float _twinkleIn;
        private Vector3 _basketStand;
        private bool _treatTrip, _treatHinted;
        private float _treatLeft, _hintIn = 6f;

        // vòm hoa
        private readonly List<Butterfly> _flies = new List<Butterfly>();
        private Vector3 _archCenter;
        private int _chaser = -1;
        private float _awake = 1f;
        private Vector3 _chaseGoal;
        private float _chaseIn, _chaseLeft, _pounceCd, _dartIn;
        private int _pounces;

        public bool Paused { get; set; }

        /// <summary>Ngày / đêm của vườn (Phase 10.1, GardenScene nối vào DayNightView.Night): 0 = ngày, 1 = đêm. null = theo giờ máy.</summary>
        public Func<float> NightLevel { get; set; }

        private float CurrentNight()
        {
            if (NightLevel != null) return NightLevel();
            int h = DateTime.Now.Hour;
            return h >= 18 || h < 6 ? 1f : 0f;
        }

        public void Init(PetBrain brain, PlayService play, DailyService daily, Func<PetController> pet)
        {
            _brain = brain;
            _play = play;
            _daily = daily;
            _pet = pet;
            _chaseIn = UnityEngine.Random.Range(25f, 45f);
        }

        /// <summary>Món này đã có trong vườn chưa.</summary>
        public bool ContainsKey(DecorKind kind) => _touch.ContainsKey(kind);

        private readonly Dictionary<DecorKind, Transform> _roots = new Dictionary<DecorKind, Transform>();

        /// <summary>Qua thăm nhà bạn (G103): cất đồ bạn ấy không có. null = bày lại hết đồ của mình.</summary>
        public void ShowOnly(System.Func<DecorKind, bool> keep)
        {
            foreach (KeyValuePair<DecorKind, Transform> d in _roots)
                if (d.Value != null) d.Value.gameObject.SetActive(keep == null || keep(d.Key));
        }

        /// <summary>Gắn "sự sống" cho 1 món vừa dựng (lúc vào vườn hoặc vừa mua). `root` = gốc món do DecorBuilder dựng.</summary>
        public void Add(DecorKind kind, Transform root)
        {
            if (root == null || _touch.ContainsKey(kind)) return;
            _roots[kind] = root;
            switch (kind)
            {
                case DecorKind.Bench:
                    AddTouch(kind, root, new Vector3(0f, 0.5f, 0f), new Vector3(1.8f, 1.0f, 0.8f));
                    bool model = PropModels.Has("Decor_Bench");   // cùng model với ghế gỗ ven đường đi dạo
                    _seat = At(root, new Vector3(0f, model ? WalkBench.SeatY : 0.49f, 0f));
                    _seatBack = model ? WalkBench.SeatBack : -0.18f;
                    _seatFront = model ? WalkBench.SeatFront : 0.22f;
                    _benchFront = root.rotation * Vector3.back;   // mặt trước ghế nhìn ra (về phía camera)
                    if (_brain != null)
                    {
                        _brain.BenchStand = At(root, new Vector3(0f, 0f, -GardenSpots.BenchStep)).ToGround();
                        _brain.BenchCenter = root.position.ToGround();
                    }
                    _hasBench = true;
                    _benchPet = null;
                    break;
                case DecorKind.Lanterns:
                    AddTouch(kind, root, new Vector3(0f, 1.5f, 0f), new Vector3(3f, 2.4f, 0.9f));
                    for (int i = 0; i < 3; i++)
                    {
                        Transform hang = PropModels.FindPart(root, "Lantern" + i);   // bản code hoặc phần của model ngoài
                        Transform bulb = PropModels.FindPart(hang, "Bulb") ?? hang;
                        Renderer r = bulb != null ? bulb.GetComponentInChildren<Renderer>() : null;
                        if (r == null || r.sharedMaterial == null) continue;
                        var m = new Material(r.sharedMaterial);   // bản riêng: sáng lên không làm đổi màu đồ khác cùng màu
                        r.sharedMaterial = m;
                        _bulbMats.Add(m);
                        _bulbBase.Add(MatColor.Get(m));
                    }
                    var lg = new GameObject("LanternLight");
                    lg.transform.SetParent(root, false);
                    lg.transform.localPosition = new Vector3(0f, 1.5f, -0.4f);
                    _lanternLight = lg.AddComponent<Light>();
                    _lanternLight.type = LightType.Point;
                    _lanternLight.color = new Color(1f, 0.78f, 0.45f);
                    _lanternLight.range = 5.5f;
                    _lanternLight.shadows = LightShadows.None;
                    _lanternLight.intensity = 0f;
                    _lanternLight.enabled = false;
                    _lanternPoint = At(root, new Vector3(0f, 1.7f, 0f));
                    _nightCheck = 0f;
                    break;
                case DecorKind.Windmill:
                    AddTouch(kind, root, new Vector3(0f, 1.6f, 0f), new Vector3(1.6f, 3.4f, 1.6f));
                    BuildBasket(root);
                    _basketStand = At(root, new Vector3(0.85f, 0f, -1.35f));
                    break;
                case DecorKind.FlowerArch:
                    // 23/12: vòm bắc ngang lối đi nên chỉ mái + 2 chân bắt chạm; khoảng trống ở giữa để chạm lọt qua tới ụ kho báu, ghế gỗ, mặt đất phía sau
                    AddTouch(kind, root, new Vector3(0f, 2.45f, 0f), new Vector3(2.4f, 1.1f, 0.9f));
                    foreach (float x in new[] { -0.95f, 0.95f }) AddTouchBox(_touch[kind].gameObject, new Vector3(x, 0.95f, 0f), new Vector3(0.6f, 1.9f, 0.8f));
                    _archCenter = At(root, new Vector3(0f, 1.3f, 0f));
                    string[] colors = { "#FFB3D1", "#FFE066", "#9AD8FF" };
                    for (int i = 0; i < 3; i++) _flies.Add(MakeButterfly(Prim.Hex(colors[i]), i));
                    break;
            }
        }

        /// <summary>Chạm vào đồ trang trí (router gọi).</summary>
        public void Tap(DecorKind kind)
        {
            PetController pet = _pet();
            switch (kind)
            {
                case DecorKind.Bench:
                    if (pet == null) return;
                    Sfx.Play(SoundId.UiTap, 0.4f);
                    if (!pet.GoToZone(ZoneType.Bench)) GardenUi.Toast("Bé đang ngủ, dậy rồi bé ra ghế ngồi nhé");
                    break;
                case DecorKind.Lanterns:
                    _twinkleT = 0f;
                    Sfx.Play(SoundId.LampLight, 0.6f);
                    if (pet != null && _admireCd <= 0f && Vector3.Distance(pet.transform.position, _lanternPoint) < 12f)
                    {
                        _admireCd = 2.5f;
                        pet.Admire(_lanternPoint);
                    }
                    break;
                case DecorKind.Windmill:
                    TapWindmill(pet);
                    break;
                case DecorKind.FlowerArch:
                    if (_chaser >= 0 || _flies.Count == 0 || pet == null || _play == null) return;
                    if (CurrentNight() > 0.5f)
                    {
                        GardenUi.Toast("Bướm đậu ngủ trong vòm hoa rồi, sáng mai bướm lại bay ra chơi với bé nhé");
                        Sfx.PlayVaried(SoundId.Swish, 0.2f);
                        return;
                    }
                    bool canPlay = _play.CanPlay(out string why);
                    if (pet.IsIll || !canPlay)
                    {
                        GardenUi.Toast("Bé chưa đuổi bướm được: " + (pet.IsIll ? "bé đang ốm" : why));
                        Sfx.PlayVaried(SoundId.Swish, 0.25f);
                        return;
                    }
                    StartChase(pet);
                    break;
            }
        }

        // ------------------------------------------------------------------ mỗi frame

        private void Update()
        {
            float dt = Time.deltaTime;
            _admireCd -= dt;
            PetController pet = _pet();
            UpdateBench(pet);
            UpdateLanterns(dt);
            UpdateWindmill(pet, dt);
            UpdateButterflies(pet, dt);
        }

        private void UpdateBench(PetController pet)
        {
            if (!_hasBench) return;
            if (pet != null && pet != _benchPet)   // bé mới nở: cho biết chỗ ghế
            {
                pet.SetBench(_seat, _benchFront, _seatBack, _seatFront);
                _benchPet = pet;
            }
            // bé đang ngồi / ngủ trên ghế: tắt vùng chạm ghế để chạm trúng bé (vuốt ve bé trên ghế)
            if (_touch.TryGetValue(DecorKind.Bench, out Collider c)) c.enabled = pet == null || !pet.IsResting && pet.SleepingAt != SleepPlace.Bench;
        }

        /// <summary>Tối thì đèn sáng ấm (đèn điểm + lồng sáng màu); vừa chạm thì từng lồng lóe sáng lần lượt.</summary>
        private void UpdateLanterns(float dt)
        {
            if (_lanternLight == null) return;
            _nightCheck -= dt;
            if (_nightCheck <= 0f)
            {
                _nightCheck = 0.5f;
                _nightGoal = Mathf.Clamp01(CurrentNight() * 1.8f);   // sáng hẳn từ lúc chạng vạng
            }
            _night = Mathf.MoveTowards(_night, _nightGoal, dt * 0.5f);
            float flashSum = 0f;
            if (_twinkleT >= 0f)
            {
                _twinkleT += dt;
                if (_twinkleT > 1.6f) _twinkleT = -1f;
            }
            for (int i = 0; i < _bulbMats.Count; i++)
            {
                float flash = _twinkleT >= 0f ? Mathf.Clamp01(1f - Mathf.Abs(_twinkleT * 3f - i * 0.7f - 0.4f) * 2f) : 0f;
                flashSum += flash;
                float glow = _night * (0.62f + 0.08f * Mathf.Sin(Time.time * 2.3f + i * 1.7f)) + flash * 0.65f;
                DecorBuilder.LightLantern(_bulbMats[i], _bulbBase[i], glow);
            }
            float intensity = _night * 1.5f + flashSum * 0.8f;
            _lanternLight.intensity = intensity;
            _lanternLight.enabled = intensity > 0.02f;
        }

        // ------------------------------------------------------------------ cối xay gió

        /// <summary>Giỏ mây đựng bánh ở chân cối + sao nhỏ lóe phía trên (có bánh thì mới hiện).</summary>
        private void BuildBasket(Transform root)
        {
            Transform b = Prim.Group(root, "TreatBasket", new Vector3(0.85f, 0f, -0.75f));
            SceneryUnity.Spawn(TrinketGen.WickerBasket(), b, "Wicker");   // 23/12: giỏ mây đan lót khăn kẻ ô, bánh thật xếp bên trong
            for (int i = 0; i < 2; i++)
            {
                Transform pile = Prim.Group(b, "Cookies", new Vector3(i == 0 ? -0.045f : 0.05f, TrinketGen.BasketFloor + 0.005f, i == 0 ? 0.02f : -0.03f));
                pile.localRotation = Quaternion.Euler(i == 0 ? 6f : -5f, i * 140f, 0f);
                pile.localScale = Vector3.one * 0.62f;
                if (PropModels.Mount("Prop_Cookies", pile) != null) continue;
                for (int k = 0; k < 3; k++)
                    Prim.Make(PrimitiveType.Cylinder, pile, new Vector3(Mathf.Cos(k * 2.1f) * 0.07f, 0.02f + k * 0.03f, Mathf.Sin(k * 2.1f) * 0.07f), new Vector3(0.16f, 0.015f, 0.16f), Prim.Hex("#E0A458"),
                              smoothness: 0.15f, rotation: Quaternion.Euler(12f, k * 84f, 0f));
            }
            _treatFx = GlowFx.Create(b, 40);
            _basket = b.gameObject;
            _basket.SetActive(_daily != null && _daily.WindmillReady);
        }

        private void TapWindmill(PetController pet)
        {
            Sfx.Play(SoundId.UiTap, 0.4f);
            if (_daily == null || pet == null) return;
            if (!_daily.WindmillReady)
            {
                GardenUi.Toast("Hôm nay bé ăn bánh của cối xay gió rồi, mai lại có túi mới nhé");
                return;
            }
            if (!pet.MoveTo(_basketStand))
            {
                GardenUi.Toast("Bé đang ngủ, dậy rồi bé ra ăn bánh nhé (túi bánh vẫn để dành đó)");
                return;
            }
            _treatTrip = true;
            _treatLeft = 15f;
        }

        private void UpdateWindmill(PetController pet, float dt)
        {
            if (_basket == null || _daily == null) return;
            bool ready = _daily.WindmillReady;
            if (_basket.activeSelf != ready) _basket.SetActive(ready);
            if (ready && _treatFx != null && (_twinkleIn -= dt) <= 0f)   // có bánh: thỉnh thoảng lóe 1 ngôi sao trên giỏ
            {
                float R(float a, float b) => UnityEngine.Random.Range(a, b);
                _twinkleIn = R(0.5f, 1.1f);
                _treatFx.Twinkle(_basket.transform.position + new Vector3(R(-0.16f, 0.16f), R(0.2f, 0.42f), R(-0.1f, 0.1f)), GlowFx.Hdr(new Color(1f, 0.86f, 0.45f), 2.2f), R(0.12f, 0.2f), 0.7f, 60f);
            }
            if (ready && !_treatHinted && pet != null && !Paused)   // mới vào vườn: nhắc 1 lần
            {
                _hintIn -= dt;
                if (_hintIn <= 0f && !GardenUi.IsOpen)
                {
                    _treatHinted = true;
                    GardenUi.Toast("Cối xay gió vừa xay xong túi bánh! Chạm cối xay gió để bé ra ăn", 3.5f);
                }
            }
            if (!_treatTrip) return;
            _treatLeft -= dt;
            if (pet == null || _treatLeft <= 0f)
            {
                _treatTrip = false;
                return;
            }
            float d = Vector3.Distance(Flat(pet.transform.position), Flat(_basketStand));
            if (d > 0.9f && pet.IsGoingTo(_basketStand, 0.5f)) return;   // còn đang chạy tới
            _treatTrip = false;
            if (d > 1.6f) return;   // bạn bảo bé đi chỗ khác
            if (_daily.TakeWindmillTreat(out string why))
            {
                pet.EatSnack(_basket.transform.position + Vector3.up * 0.2f);
                Sfx.Play(SoundId.Treasure, 0.4f);
                GardenUi.Toast("Bé ăn túi bánh của cối xay gió: no bụng + vui hẳn lên!");
            }
            else
            {
                pet.Refuse();
                GardenUi.Toast("Chưa ăn được: " + why);
            }
        }

        // ------------------------------------------------------------------ vòm hoa: bướm

        private Butterfly MakeButterfly(Color color, int i)
        {
            // cùng kiểu cánh vẽ với đàn bướm vườn (Dat 13/12 ẩn mẫu bướm khối cũ); không có shader cảnh vật thì tạm hình khối
            Transform body = ButterflyModel.Build(transform, "Butterfly" + i, i, 1.35f, out Transform wl, out Transform wr);
            var f = new Butterfly { Body = body, WingL = wl, WingR = wr, Phase = i * 2.1f, Radius = 0.9f + i * 0.2f, Height = 0.4f * i, Scale = 1.35f };
            if (body == null)
            {
                body = Prim.Group(transform, "Butterfly" + i);
                Prim.Make(PrimitiveType.Sphere, body, Vector3.zero, new Vector3(0.025f, 0.025f, 0.09f), Prim.Hex("#3A3A3A"));
                f.Body = body;
                f.Scale = 1f;
                f.WingL = Prim.Group(body, "WingL");
                f.WingR = Prim.Group(body, "WingR");
                Prim.Make(PrimitiveType.Cube, f.WingL, new Vector3(-0.055f, 0f, 0f), new Vector3(0.1f, 0.004f, 0.085f), color, smoothness: 0.4f);
                Prim.Make(PrimitiveType.Cube, f.WingR, new Vector3(0.055f, 0f, 0f), new Vector3(0.1f, 0.004f, 0.085f), color, smoothness: 0.4f);
            }
            f.Pos = IdlePos(f, 0f);
            body.position = f.Pos;
            return f;
        }

        /// <summary>Bay lượn quanh vòm hoa (vòng lệch + lên xuống).</summary>
        private Vector3 IdlePos(Butterfly f, float t) =>
            _archCenter + new Vector3(Mathf.Cos(t * 0.6f + f.Phase) * f.Radius,
                                      f.Height + Mathf.Sin(t * 1.3f + f.Phase) * 0.35f,
                                      Mathf.Sin(t * 0.45f + f.Phase) * f.Radius * 0.7f);

        private void StartChase(PetController pet)
        {
            _chaser = 0;
            _pounces = 0;
            _chaseLeft = 10f;
            _pounceCd = 0.8f;
            _dartIn = 1.2f;
            Vector3 p = pet.transform.position;
            _chaseGoal = ClampGarden(p + pet.transform.forward * 1.3f + Vector3.up * 0.8f);
            pet.PlayTo(Flat(_flies[0].Pos), true, this);
            Sfx.PlayVaried(SoundId.Swish, 0.3f);
        }

        private void EndChase(PetController pet, bool reward)
        {
            _chaser = -1;
            _chaseIn = _play != null && _play.LovesButterflies ? UnityEngine.Random.Range(20f, 40f) : UnityEngine.Random.Range(45f, 90f);   // bé mê đuổi bướm: hay rủ hơn
            if (pet == null) return;
            if (reward && _play.Reward(PlayKind.Butterfly)) pet.Cheer(2);
            if (pet.PlayOwner == (object)this) pet.StopPlay();
        }

        private void UpdateButterflies(PetController pet, float dt)
        {
            if (_flies.Count == 0) return;
            float t = Time.time;
            // đêm: bướm đậu nghỉ trong vòm (thu nhỏ dần rồi ẩn), sáng lại bay ra (Phase 10.1)
            _awake = Mathf.MoveTowards(_awake, CurrentNight() > 0.5f && _chaser < 0 ? 0f : 1f, dt * 0.5f);
            foreach (Butterfly b in _flies)
            {
                bool show = _awake > 0.01f;
                if (b.Body.gameObject.activeSelf != show) b.Body.gameObject.SetActive(show);
                if (show) b.Body.localScale = Vector3.one * (_awake * b.Scale);
            }
            if (_awake <= 0.01f) return;
            for (int i = 0; i < _flies.Count; i++)
            {
                Butterfly f = _flies[i];
                Vector3 goal = i == _chaser ? _chaseGoal : IdlePos(f, t);
                float speed = i == _chaser ? 1.7f : 2.5f;
                Vector3 prev = f.Pos;
                f.Pos = Vector3.MoveTowards(f.Pos, goal, speed * dt) + new Vector3(0f, Mathf.Sin(t * 9f + f.Phase) * 0.004f, 0f);
                f.Body.position = f.Pos;
                Vector3 v = f.Pos - prev;
                v.y = 0f;
                if (v.sqrMagnitude > 1e-6f) f.Body.rotation = Quaternion.Slerp(f.Body.rotation, Quaternion.LookRotation(v), dt * 6f);
                float flap = 22f + Mathf.Sin(t * 20f + f.Phase) * 48f;   // vỗ cánh (cánh nâng lên quanh thân)
                f.WingL.localRotation = Quaternion.Euler(0f, 0f, -flap);
                f.WingR.localRotation = Quaternion.Euler(0f, 0f, flap);
            }
            if (Paused || pet == null || _play == null) return;
            if (_chaser < 0)
            {
                _chaseIn -= dt;
                if (_chaseIn > 0f) return;
                _chaseIn = UnityEngine.Random.Range(30f, 60f);
                // bé rảnh + còn sức + ở không quá xa vòm hoa: 1 con bướm bay tới rủ bé đuổi (ban ngày)
                if (_awake >= 1f && pet.IsFree && _play.CanPlay() && Vector3.Distance(Flat(pet.transform.position), Flat(_archCenter)) < 16f) StartChase(pet);
                return;
            }
            UpdateChase(pet, dt);
        }

        /// <summary>Bé đuổi bướm: bướm bay chậm hơn bé, bé tới gần thì vồ, bướm vụt lên né sang chỗ khác; vồ 2 lần = 1 lượt chơi.</summary>
        private void UpdateChase(PetController pet, float dt)
        {
            Butterfly f = _flies[_chaser];
            _chaseLeft -= dt;
            _pounceCd -= dt;
            _dartIn -= dt;
            if (pet.PlayOwner != (object)this || !_play.CanPlay())   // bạn ném bóng / dắt bé đi / bé mệt
            {
                EndChase(pet, false);
                return;
            }
            if (_chaseLeft <= 0f)
            {
                EndChase(pet, _pounces > 0);
                return;
            }
            Vector3 pp = Flat(pet.transform.position);
            pet.PlayTo(Flat(f.Pos), true, this);
            if (_dartIn <= 0f)   // thỉnh thoảng tự đổi hướng bay
            {
                _dartIn = UnityEngine.Random.Range(1f, 1.8f);
                _chaseGoal = ClampGarden(f.Pos + new Vector3(UnityEngine.Random.Range(-1.6f, 1.6f), 0f, UnityEngine.Random.Range(-1.6f, 1.6f)));
                _chaseGoal.y = UnityEngine.Random.Range(0.6f, 1.1f);
            }
            if (Vector3.Distance(pp, Flat(f.Pos)) >= 0.8f || _pounceCd > 0f) return;
            _pounceCd = 1.1f;
            _pounces++;
            pet.Pounce();
            Vector3 away = Flat(f.Pos) - pp;
            if (away.sqrMagnitude < 0.01f) away = pet.transform.forward;
            away.y = 0f;
            _chaseGoal = ClampGarden(f.Pos + away.normalized * UnityEngine.Random.Range(1.6f, 2.3f));
            _chaseGoal.y = UnityEngine.Random.Range(1.1f, 1.5f);   // vụt lên né
            _dartIn = 1.4f;
            if (_pounces >= 2) EndChase(pet, true);
        }

        // ------------------------------------------------------------------

        private void AddTouch(DecorKind kind, Transform root, Vector3 center, Vector3 size)
        {
            var go = new GameObject("Touch_" + kind);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(root.position, root.rotation);
            go.AddComponent<DecorHandle>().Kind = kind;
            _touch[kind] = AddTouchBox(go, center, size);
        }

        private static BoxCollider AddTouchBox(GameObject go, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            box.isTrigger = true;
            return box;
        }

        /// <summary>Điểm local của món → thế giới (chỉ xoay + dời; món vừa mua đang phóng to dần nên không nhân tỉ lệ).</summary>
        private static Vector3 At(Transform root, Vector3 local) => root.position + root.rotation * local;

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static Vector3 ClampGarden(Vector3 p) => new Vector3(Mathf.Clamp(p.x, -9f, 9f), p.y, Mathf.Clamp(p.z, -12f, 13f));

        private void OnDestroy()
        {
            foreach (Material m in _bulbMats)
                if (m != null) Destroy(m);
        }
    }
}
