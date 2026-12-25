using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Phần Leo tháp của màn đấu: sự kiện quái / trùm / luật bãi → chữ trên HUD + tiếng, quái con do trùm gọi ra, sương theo chủ đề.
    /// Hình hiệu ứng ở <see cref="DuelFx"/> (DuelFxTower.cs); luật ở DuelSimulation.
    /// </summary>
    public sealed partial class DuelScene
    {
        /// <summary>Sự kiện riêng của quái / trùm. true = xong (không qua phần chung).</summary>
        private bool TowerEvent(DuelEvent e, DuelFighter f, bool mine, Vector3 at)
        {
            switch (e.Kind)
            {
                case HuntEventKind.Telegraph:
                    if (e.Value == (int)MonsterMove.Burst)   // bị dồn vào viền lâu quá: gồng phá vây
                    {
                        Sfx.Play(SoundId.UltCharge, 0.5f, 0.72f);
                        Say(at + Vector3.up * (f.IsMonster && _mon != null ? _mon.Height * 0.45f + 1.05f : 0.75f), "PHÁ VÂY!", new Color(1f, 0.35f, 0.38f), 0.24f);   // quái: trên dấu !
                        if (_burstHints++ < 2) _hud.Hint("Dồn sát viền lâu quá, " + (_opt.FoeName ?? "đối thủ") + " sắp phá vây — vuốt lúc lóe vàng để né chuẩn!", 2.4f);
                        return true;
                    }
                    if (f.IsMonster && (f.Boss != DuelBossKind.None || f.Monster.Elite)) Sfx.Play(SoundId.MonsterRoar, 0.35f, 1.1f);   // trùm lấy đà: gầm trầm
                    return true;
                case HuntEventKind.Attack:
                    if (e.Value == (int)MonsterMove.Smash) Sfx.PlayVaried(SoundId.HitHeavy, 0.45f, 0.08f);
                    else if (e.Value == (int)MonsterMove.Melee) Sfx.PlayVaried(SoundId.WhooshQuick, 0.32f, 0.1f);
                    return true;
                case HuntEventKind.Charge:
                    Sfx.PlayVaried(SoundId.WhooshHeavy, 0.4f, 0.06f);
                    return true;
                case HuntEventKind.Slam:
                    if (e.Value == (int)MonsterMove.Burst)
                    {
                        Sfx.Play(SoundId.Boom, 0.62f, 0.75f);
                        int other = 1 - (e.Side == 1 ? 1 : 0);
                        if (Sim.Fighters[other].PullLeft <= 0f) return true;   // lướt ra / đứng ngoài kịp: không bị hất
                        _views[other]?.OnBlown();
                        _freeze = Mathf.Max(_freeze, 0.05f);
                        return true;
                    }
                    Sfx.PlayVaried(SoundId.Boom, 0.45f, 0.1f);
                    return true;
                case HuntEventKind.Staggered:
                    _hud.Big("PHÁ THẾ!", 1.1f);
                    if (!mine) _hud.Hint((_opt.FoeName ?? "Quái") + " choáng váng — vẽ hình ra đòn ngay!", 2f);
                    Sfx.Play(SoundId.Anvil, 0.5f, 0.8f);
                    _freeze = Mathf.Max(_freeze, 0.1f);
                    Shake(0.1f);
                    return true;
                case HuntEventKind.Interrupted:
                    Say(at + Vector3.up * 0.4f, "Cắt đòn!", new Color(0.7f, 0.9f, 1f), 0.16f, 1f);
                    return true;
                case HuntEventKind.Summon:
                    _hud.Hint((_opt.FoeName ?? "Trùm") + " gọi thêm quái con!", 1.6f);
                    Sfx.Play(SoundId.Boing, 0.45f, 0.9f);
                    return true;
                case HuntEventKind.Spawn:
                case HuntEventKind.MinionGone:
                    return true;   // hình quái con: TickMinions đọc thẳng danh sách trong trận
                case HuntEventKind.BossPhase:
                    _hud.Big("GIAI ĐOẠN 2!", 1.4f);
                    _hud.Hint((_opt.FoeName ?? "Trùm") + " mạnh lên — cẩn thận đòn mới!", 2.2f);
                    Speak(VillainCue.PhaseTwo, 2.4f, 0.15f);
                    Sfx.Play(SoundId.MonsterRoar, 0.65f, 0.85f); Sfx.Play(SoundId.BossIn, 0.5f);
                    _slow = Mathf.Max(_slow, 0.5f);
                    return true;
                case HuntEventKind.Enrage:
                    _hud.Big((_opt.FoeName ?? "Trùm").ToUpperInvariant() + " NỔI GIẬN!", 1.4f);
                    Speak(VillainCue.Enraged, 2.4f, 0.15f);
                    Sfx.Play(SoundId.MonsterRoar, 0.6f, 0.95f);
                    return true;
                case HuntEventKind.Shift:   // Chúa Tể Bóng Đêm đổi hệ
                {
                    var el = (BattleElement)e.Value;
                    DuelFighter me = Sim.Fighters[Me];
                    _hud.Big("ĐỔI HỆ: " + ElementSkills.ElementName(el).ToUpperInvariant(), 1.2f);
                    _hud.SetElements(me.Kit.Element, el);
                    _hud.SetMatchup(DuelElements.Match(me.Kit.Element, el));
                    Sfx.Play(SoundId.WhooshSpecial, 0.45f);
                    return true;
                }
            }
            return false;
        }

        private int _burstHints, _tick = 11;
        private Vector3 _foeHead;

        /// <summary>Trùm nói 1 câu (<see cref="VillainTalk"/>); tầng không có trùm hoặc máy không có sân 3D thì thôi.</summary>
        private void Speak(VillainCue cue, float seconds, float wait) => _hud.Speech?.Say(VillainTalk.Line(_opt.Tower, cue), seconds, wait);

        /// <summary>Bong bóng đi theo đỉnh đầu trùm (dấu ! đang hiện thì nằm trên dấu !); trùm tan rồi thì ở lại chỗ cũ cho đọc nốt câu cuối.</summary>
        private void TickSpeech(float dt, float mark)
        {
            if (_hud.Speech == null) return;
            if (!_foeGone)
            {
                if (_views[Foe] != null) _foeHead = _views[Foe].Avatar.HeadTop;
                else if (_mon != null) _foeHead = _mon.transform.position + Vector3.up * (_mon.Height + 0.12f);
                _foeHead.y = Mathf.Max(_foeHead.y, mark);
            }
            Vector3 p = _cam.WorldToScreenPoint(_foeHead);
            float k = _hud.CanvasScale;
            Vector4 at = _hud.Speech.Tick(dt, new Vector2(p.x, p.y) * k, p.z > 0f, Screen.width * k, _hud.SpeechTop, _hud.BigAt);
            if (at.z > 0f) _hud.Numbers.Keep.Add(at);
        }

        /// <summary>10 giây cuối: 1 dòng lớn + nhắc luật hết giờ (tháp: thua; 1vs1: so máu nên nói luôn đang hơn hay kém), rồi tiếng tích mỗi giây, 3 giây cuối vang hơn.</summary>
        private void LastSeconds()
        {
            if (_session.Finished) return;
            int s = Mathf.CeilToInt(Sim.TimeLeft);
            if (s >= _tick || s > 10 || s <= 0) return;
            if (_tick == 11)
            {
                _hud.Big("CÒN 10 GIÂY!", 1.2f);
                float mine = Sim.Fighters[Me].Hp01, his = Sim.Fighters[Foe].Hp01;
                _hud.Hint(_opt.Tower == null ? DuelHud.Percent(mine) > DuelHud.Percent(his) ? "Bé đang hơn máu — giữ chắc nhé!" : DuelHud.Percent(mine) < DuelHud.Percent(his) ? "Bé đang kém máu — đánh dồn đi!" : "Đang ngang máu — ai trúng đòn trước là thua!"
                          : his < 0.25f ? "Sắp hạ được rồi — hết giờ là thua đó!" : "Hết giờ là thua — vẽ dồn đòn đi!", 3.5f, true);
            }
            _tick = s;
            if (s <= 3 && Court) Sfx.Play(SoundId.Drum, 0.45f, s == 1 ? 1.25f : 1f);
            else if (s <= 3) Sfx.Note(SoundId.CountBeat, s == 1 ? 2 : 0, 0.45f);
            if (s <= 3) _arena?.Drum();
            if (s > 3) Sfx.Play(SoundId.Tick, 0.5f, s % 2 == 0 ? 1f : 0.85f);
        }

        /// <summary>Dáng riêng của đối thủ tháp mà hình tự nó không biết (gồng phá vây, nhảy lùi, dấu ! vàng lúc đỡ được).</summary>
        private void FoePose()
        {
            DuelFighter f = Sim.Fighters[Foe];
            if (_views[Foe] != null) _views[Foe].Brace = _fx.Bracing(f);
            if (_mon == null) return;
            _mon.Hop = f.HopLeft > 0f ? 1f - f.HopLeft / Sim.Config.HopSeconds : -1f;
            _mon.Golden = Sim.SwipeNow(Me);   // dấu ! hóa vàng: vuốt lúc này là né chuẩn
        }

        /// <summary>Nhãn trạng thái của đối thủ trên HUD.</summary>
        private DuelHud.FoeMood FoeMoodNow(DuelFighter f, float dazed)
        {
            if (!f.Alive || Sim.IsOver) return DuelHud.FoeMood.None;
            HuntMonster m = f.Monster;
            if (dazed > 0f) return DuelHud.FoeMood.Dazed;
            if (_fx.Bracing(f) >= 0f) return DuelHud.FoeMood.Brace;
            if (f.Hp01 <= DuelHud.NearDeathAt) return DuelHud.FoeMood.NearDeath;
            if (m != null ? m.Enraged : f.Enraged) return DuelHud.FoeMood.Enraged;
            return (m != null ? m.BossPhase : f.BossPhase) >= 1 ? DuelHud.FoeMood.PhaseTwo : DuelHud.FoeMood.None;
        }

        /// <summary>Luật bãi: tiếng + lần đầu gặp thì hiện mẹo của chủ đề.</summary>
        private void HazardEvent(DuelEvent e)
        {
            var kind = (DuelHazard)e.Value;
            if (e.Kind == HuntEventKind.Telegraph) HazardHint();
            if (e.Kind != HuntEventKind.Hazard) return;
            switch (kind)
            {
                case DuelHazard.Lightning:
                    Sfx.Play(SoundId.Thunder, 0.55f);
                    break;
                case DuelHazard.Lava:
                    Sfx.PlayVaried(SoundId.FireRoar, 0.4f, 0.08f);
                    break;
                case DuelHazard.Spores:
                    Sfx.Play(SoundId.Bubble, 0.4f, 0.75f);
                    break;
                case DuelHazard.Wind:
                    Sfx.PlayVaried(SoundId.WhooshHeavy, 0.35f, 0.06f);
                    break;
                case DuelHazard.Crystals:
                    Sfx.Play(SoundId.LightHit, 0.35f);
                    break;
                case DuelHazard.Quicksand:
                    Sfx.PlayVaried(SoundId.Swish, 0.3f, 0.1f);
                    break;
            }
        }

        /// <summary>Mẹo luật bãi của chủ đề: 1 lần mỗi trận, lúc luật bãi báo lần đầu hoặc sau 4 giây (luật cố định như lầy / băng).</summary>
        private void HazardHint()
        {
            if (_hazardHinted || _opt.Tower == null || string.IsNullOrEmpty(_opt.Tower.Theme.HazardHint)) return;
            _hazardHinted = true;
            _hud.Hint(_opt.Tower.Theme.HazardHint, 3.2f);
        }

        /// <summary>Quái con của trùm: dựng hình khi trận gọi ra, rã đi khi bị hạ / hết giờ.</summary>
        private void TickMinions(float dt)
        {
            if (!Sim.Fighters[Foe].IsMonster && _minions.Count == 0) return;
            int region = Mathf.Clamp(_opt.Tower != null ? _opt.Tower.Theme.Arena : 0, 0, 4);
            foreach (HuntMonster m in Sim.Minions)
                if (!_minions.ContainsKey(m.Id)) _minions[m.Id] = MonsterView.Create(transform, m, region);
            _minionGone.Clear();
            foreach (System.Collections.Generic.KeyValuePair<int, MonsterView> kv in _minions)
            {
                MonsterView mv = kv.Value;
                if (mv == null)
                {
                    _minionGone.Add(kv.Key);
                    continue;
                }
                bool alive = false;
                foreach (HuntMonster m in Sim.Minions)
                    if (m.Id == kv.Key) alive = true;
                if (!alive) mv.Die();
                mv.Resting = _session.Finished;
                mv.Tick(dt);
                if (mv.Gone)
                {
                    Destroy(mv.gameObject);
                    _minionGone.Add(kv.Key);
                }
            }
            foreach (int id in _minionGone) _minions.Remove(id);
        }

        /// <summary>Sương theo chủ đề tháp: Hồ Sương dày, Thành Cổ tối, còn lại sương nhẹ màu trời của chủ đề.</summary>
        private void TowerFog(TowerTheme theme)
        {
            int t = Mathf.Clamp(theme.Arena, 0, ArenaBuilder.ThemeColors.Length - 1);
            Color sky = Prim.Hex(ArenaBuilder.ThemeColors[t][3]);
            float start = 16f, end = 40f;
            switch (theme.Hazard)
            {
                case DuelHazard.Fog:
                    sky = Color.Lerp(sky, new Color(0.85f, 0.9f, 0.92f), 0.5f);
                    start = 5f;
                    end = 17f;
                    break;
                case DuelHazard.Darkness:
                    sky = new Color(0.08f, 0.06f, 0.12f);
                    start = 9f;
                    end = 24f;
                    break;
                case DuelHazard.Lightning:
                    sky = Color.Lerp(sky, new Color(0.15f, 0.17f, 0.24f), 0.6f);
                    start = 12f;
                    end = 32f;
                    break;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = start;
            RenderSettings.fogEndDistance = end;
            RenderSettings.fogColor = sky;
            _cam.backgroundColor = sky;
        }
    }

    /// <summary>Đồ cố định của luật bãi dựng bằng khối (khớp vị trí trong trận): cột pha lê, vũng lầy, cột đèn.</summary>
    public static class DuelTowerProps
    {
        public static void Build(Transform root, DuelSimulation sim)
        {
            foreach (ArenaObstacle o in sim.Pillars)   // Hang Pha Lê: cụm tinh thể chặn đường
            {
                var at = new Vector3(o.X, 0f, o.Y);
                Prim.Make(PrimitiveType.Cylinder, root, at + Vector3.up * 0.04f, new Vector3(o.Radius * 2.4f, 0.04f, o.Radius * 2.4f), Prim.Hex("#3E3557"), smoothness: 0.3f);
                for (int k = 0; k < 3; k++)
                {
                    float h = k == 0 ? 2f : 1.1f + 0.25f * k;
                    Vector3 off = k == 0 ? Vector3.zero : new Vector3(Mathf.Cos(k * 2.2f), 0f, Mathf.Sin(k * 2.2f)) * o.Radius * 0.6f;
                    Prim.Make(PrimitiveType.Cube, root, at + off + Vector3.up * h * 0.45f, new Vector3(o.Radius * (k == 0 ? 0.9f : 0.55f), h, o.Radius * (k == 0 ? 0.9f : 0.55f)),
                              Prim.Hex(k == 0 ? "#7FE3F0" : k == 1 ? "#B58CF2" : "#E3A6F5") * 1.3f, smoothness: 0.95f,
                              rotation: Quaternion.Euler(k * 9f, 45f + k * 30f, k == 0 ? 0f : 14f));
                }
            }
            foreach (DuelPatch p in sim.Patches)
            {
                if (!p.Fixed) continue;
                var at = new Vector3(p.X, 0f, p.Y);
                switch (p.Kind)
                {
                    case DuelHazard.Swamp:   // vũng lầy: mặt nước đục, lá bèo
                        Prim.Make(PrimitiveType.Cylinder, root, at + Vector3.up * 0.012f, new Vector3(p.Radius * 2f, 0.01f, p.Radius * 2f), Prim.Hex("#3F5A2C"), smoothness: 0.85f);
                        for (int k = 0; k < 4; k++)
                        {
                            float a = k * 1.7f + p.Id;
                            Prim.Make(PrimitiveType.Cylinder, root, at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * p.Radius * 0.55f + Vector3.up * 0.025f,
                                      new Vector3(0.28f, 0.005f, 0.22f), Prim.Hex("#7FB24A"), smoothness: 0.4f);
                        }
                        break;
                    case DuelHazard.Darkness:   // cột đèn (ánh sáng vẽ bằng GlowFx)
                        Prim.Make(PrimitiveType.Cylinder, root, at + Vector3.up * 0.55f, new Vector3(0.1f, 0.55f, 0.1f), Prim.Hex("#3B3328"));
                        Prim.Make(PrimitiveType.Cube, root, at + Vector3.up * 1.2f, new Vector3(0.26f, 0.3f, 0.26f), Prim.Hex("#FFC86B") * 1.6f, smoothness: 0.9f);
                        break;
                }
            }
        }
    }
}
