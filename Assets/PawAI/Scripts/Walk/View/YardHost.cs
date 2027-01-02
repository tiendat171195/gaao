using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Online;
using PawAI.Pet;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Walk.View
{
    /// <summary>App soạn cho lúc ngồi nhà tiếp khách.</summary>
    public sealed class YardHostIn
    {
        /// <summary>Máy chủ (bạn thật qua được); null = chơi không mạng, chỉ có hàng xóm của game.</summary>
        public IParkSource Source;
        public Func<LocalYard> Offline;
        public Func<NetTicket> Ticket;
        public Func<VisitGuest> Mine;

        /// <summary>Đang ngắm vườn nhà (không ở màn khác, không đang học hướng dẫn...).</summary>
        public Func<bool> AtHome;

        /// <summary>Bé không chơi với khách được lúc này: null = được, ParkMsg.Asleep = đang ngủ, "" = bận / mệt.</summary>
        public Func<string> Busy;

        /// <summary>Hàng xóm nào ghé chơi lúc này (-1 = không); cho biết ai đang ở đây + mấy giây vừa qua.</summary>
        public Func<ICollection<int>, float, int> Neighbour;
        public Action<string> Note;

        /// <summary>Chạm 1 bé khách: App mở thẻ rủ chơi.</summary>
        public Action<ParkPet> Tapped;

        /// <summary>Bé mình vừa chơi trọn 1 trò với bé này / khách này vừa về.</summary>
        public Action<MeetAct, ParkPet> Played;
        public Action<ParkPet> Went;
        public Action<YardCrew> Ready;
    }

    /// <summary>
    /// Vườn nhà mình lúc có khách (G116): bạn bè / hàng xóm dắt bé qua thì các bé hiện ngay trong vườn, đi lại, chơi với nhau và với bé thật nhà mình. Không có khách thì gần như
    /// không tốn gì. Rời vườn (đi dạo, đấu...) thì thôi phiên; máy chủ cho bé ở nhà tự tiếp khách tiếp.
    /// </summary>
    public sealed class YardHost : MonoBehaviour
    {
        private const float GiveUp = 12f, TryServerEvery = 120f;

        private GardenScene _garden;
        private GardenConfig _pace;
        private GameConfig _cfg;
        private YardHostIn _plan;
        private YardCrew _crew;
        private YardUrge _urge;
        private YardOverlay _over;
        private GameObject _canvas;
        private LocalYard _local;
        private float _wait = 1f, _second, _serverIn, _toldAt;
        private NVec2 _told = new NVec2(float.NaN, 0f);

        public static YardHost Create(GardenScene garden, GardenConfig pace, GameConfig cfg, YardHostIn plan)
        {
            var go = new GameObject("YardHost");
            go.transform.SetParent(garden.transform, false);
            var h = go.AddComponent<YardHost>();
            h._garden = garden;
            h._pace = pace;
            h._cfg = cfg;
            h._plan = plan;
            return h;
        }

        /// <summary>Các khách đang ở trong vườn.</summary>
        public List<ParkPet> Guests
        {
            get
            {
                var list = new List<ParkPet>();
                ParkSession s = _crew?.Session;
                if (s != null && s.Online)
                    foreach (ParkPet p in s.Pets)
                        if (!p.Host) list.Add(p);
                return list;
            }
        }

        public YardCrew Crew => _crew;

        /// <summary>Có máy chủ mà đang chạy tạm trong máy (máy chủ bản cũ / mất mạng): bạn thật chưa thấy mình ở nhà.</summary>
        public bool OnlyNeighbours => _plan.Source != null && _local != null;

        /// <summary>Rủ bé khách này chơi.</summary>
        public void Ask(int n, MeetAct act)
        {
            ParkSession s = _crew?.Session;
            if (s == null) return;
            _urge.Touch();
            s.Ask(n, (int)act);
        }

        /// <summary>Cổng vừa đóng / tiễn khách: hàng xóm trong máy chơi nốt rồi về (trên máy chủ thì máy chủ tự mời khách về).</summary>
        public void SendHome() => _local?.SendHome();

        /// <summary>Hàng xóm này ghé chơi ngay (bảng DEV).</summary>
        public void Bring(int who) => _crew?.Session?.NearCame(who);

        private void OnDestroy()
        {
            _crew?.Dispose();
            if (_canvas != null) Destroy(_canvas);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Shut();   // rời game: bé ở nhà tự tiếp khách
        }

        /// <summary>Sắp dắt bé đi chỗ khác: thôi phiên ở nhà TRƯỚC khi vào phiên mới (máy chủ coi mỗi người chỉ ở 1 nơi).</summary>
        public void Rest() => Shut();

        private void Shut()
        {
            if (_crew?.Session == null) return;
            _crew.Shut();
            Farewell();
            _local = null;
            _wait = 1f;
            if (_garden != null && _garden.Pet != null) _garden.Pet.EndCompany();
        }

        private void Open(bool server)
        {
            if (_crew == null)
            {
                RectTransform safe = Ui.Canvas("PawAI_YardHost", 28, out Canvas canvas);   // dưới mây suy nghĩ của bé nhà mình (30) và HUD
                _canvas = canvas.gameObject;
                _over = new YardOverlay(safe);
                _crew = new YardCrew(transform, _garden, _pace, _cfg, _over)
                {
                    MyLook = _plan.Mine, Borrow = Borrow, GiveBack = () => _garden.Pet?.EndCompany(), RealPet = () => _garden.Pet != null ? _garden.Pet.transform : null, Tapped = Tap,
                };
                _crew.Played += (act, other) => _plan.Played?.Invoke(act, other);
                _plan.Ready?.Invoke(_crew);
            }
            _local = server ? null : _plan.Offline();
            var s = ParkSession.AtHome(server ? _plan.Source : _local, _plan.Ticket, () => _garden.Pet != null ? _garden.Pet.transform.position.ToGround() : MeetPlace.Yard.Grounds[0]);
            _crew.Open(s);
            s.Note += t => _plan.Note?.Invoke(t);
            s.Went += n => _gone = true;
            _urge = new YardUrge(s, new SeededRandom((ulong)DateTime.Now.Ticks), () => _garden.Pet != null ? _plan.Mine()?.Ways?.Manner : null) { Busy = Busy };
            _serverIn = TryServerEvery;
            Farewell();
        }

        private readonly Dictionary<int, ParkPet> _here = new Dictionary<int, ParkPet>();
        private bool _gone;

        /// <summary>Thôi phiên: với mình thì khách đang ở đây coi như đã về (điểm thân với hàng xóm đã chơi cùng được ghi).</summary>
        private void Farewell()
        {
            var all = new List<ParkPet>(_here.Values);
            _here.Clear();
            foreach (ParkPet p in all) _plan.Went?.Invoke(p);
        }

        private string Busy()
        {
            string no = _plan.Busy?.Invoke();
            if (no != null) return no;
            return _garden.Pet != null && (_garden.Pet.CanJoinGuests || _garden.Pet.InCompany) ? null : "";
        }

        private PlayActor Borrow(float seconds)
        {
            PetController pc = _garden.Pet;
            if (pc == null || Busy() != null || !pc.BeginCompany(seconds, () => _crew.CalledAway())) return null;
            return PlayActor.Wrap(pc, _plan.Mine(), _garden.Camera);
        }

        private void Tap(int n)
        {
            ParkPet p = _crew.Session?.Find(n);
            if (p == null) return;
            _crew.React(n);
            _plan.Tapped?.Invoke(p);
        }

        private void Update()
        {
            bool home = _garden != null && _garden.Pet != null && _plan.AtHome();
            if (!home)
            {
                Shut();
                return;
            }
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            if (_crew?.Session == null)
            {
                if ((_wait -= Time.unscaledDeltaTime) <= 0f) Open(_plan.Source != null);
                return;
            }
            _urge.Tick(dt);
            _crew.Tick(dt);
            _over.Tags.Tick(Time.unscaledDeltaTime);
            ParkSession s = _crew.Session;
            if (!s.Online)
            {
                if (_local == null && s.Waiting > GiveUp) Open(false);   // máy chủ bản cũ / mất mạng: vẫn có hàng xóm ghé chơi
                return;
            }
            Remember(s);
            if ((_second -= Time.unscaledDeltaTime) > 0f) return;
            _second = 1f;
            Tell(s);
            List<ParkPet> guests = Guests;
            if (_local != null && _plan.Source != null && _plan.Source.Ready && guests.Count == 0 && (_serverIn -= 1f) <= 0f)
            {
                Open(true);   // có mạng lại: mở vườn trên máy chủ cho bạn thật qua
                return;
            }
            var near = new List<int>();
            foreach (ParkPet p in guests)
                if (p.Bot && p.Who != null) near.Add(p.Who.Value);
            int who = near.Count < ParkHall.MaxNear && guests.Count < YardPlan.Guests && _plan.Neighbour != null ? _plan.Neighbour(near, 1f) : -1;
            if (who >= 0) s.NearCame(who);
        }

        private void LateUpdate()
        {
            if (_crew?.Session != null) _crew.LateTick();
        }

        /// <summary>Nhớ ai đang ở đây, để lúc họ về thì báo App (phiên chỉ nói số chỗ vừa trống).</summary>
        private void Remember(ParkSession s)
        {
            if (_gone)
            {
                _gone = false;
                foreach (KeyValuePair<int, ParkPet> p in new List<KeyValuePair<int, ParkPet>>(_here))
                {
                    if (s.Find(p.Key) == p.Value) continue;
                    _here.Remove(p.Key);
                    _plan.Went?.Invoke(p.Value);
                }
            }
            foreach (ParkPet p in s.Pets)
                if (!p.Host) _here[p.N] = p;
        }

        /// <summary>Bé nhà mình đi lại trong vườn: báo chỗ đứng cho khách thấy (mỗi giây nhiều nhất 1 lần, đứng yên thì thôi). Không có khách thì khỏi gửi, chỉ nhắc mỗi nửa phút.</summary>
        private void Tell(ParkSession s)
        {
            if (_garden.Pet.InCompany || s.PlayOf(s.Me) != null) return;
            NVec2 at = _garden.Pet.transform.position.ToGround();
            bool guests = s.Pets.Count > 1;
            if (!guests && Time.unscaledTime < _toldAt + 30f) return;
            if (guests && !float.IsNaN(_told.X) && NVec2.Distance(at, _told) < 0.35f) return;
            NVec2 from = float.IsNaN(_told.X) ? at : _told;
            _told = at;
            _toldAt = Time.unscaledTime;
            s.Go(from, at, NVec2.Distance(from, at) > 1.6f);
        }
    }
}
