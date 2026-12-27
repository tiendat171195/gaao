using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.View;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// G71: ấn trên đầu quái, đòn của từng hình, NHỊP và Bão nét trên màn Săn quái (chữ / tiếng / rung / nhập tay lúc bão). Luật ở HuntSimulation.Shapes.
    /// </summary>
    public sealed partial class HuntScene
    {
        private static readonly HashSet<Shape> Taught = new HashSet<Shape>();   // hình nào đã nhắc bằng chữ trong lần mở game này
        private readonly Dictionary<int, float> _tossed = new Dictionary<int, float>();
        private readonly List<int> _landed = new List<int>();
        private bool _stormTouch;
        private float _sealSoundAt = -9f, _sealedAt = -9f;

        /// <summary>Bão nét: chạm nút BÃO NÉT là bung (giữ luôn ngón tay đó mà quẹt cũng được), ngón tay tới đâu bé chém tới đó. true = khung hình này ngón tay thuộc về bão.</summary>
        private bool ReadStorm(PointerSample p)
        {
            HuntSimulation sim = _session.Sim;
            if (p.Phase == PointerPhase.Began && _hud.IsOverStorm(p.Position) && sim.StormReady && _session.StartStorm())
            {
                _touch.Cancel();
                StopDrawing();
                _stormTouch = true;
            }
            if (sim.Storming)
            {
                bool down = p.Phase == PointerPhase.Began || p.Phase == PointerPhase.Moved || p.Phase == PointerPhase.Ended;
                if (down && GroundAt(p.Position, out float x, out float y)) _session.StormMove(x, y);
                _stormTouch = p.Phase == PointerPhase.Began || p.Phase == PointerPhase.Moved;
                _hud.DrawTag(p.Position, down && sim.StormCuts > 0 ? "x" + sim.StormCuts : null, Color.Lerp(CutColor, StormColor, Mathf.Clamp01(sim.StormCuts / 40f)));
                return true;
            }
            if (!_stormTouch) return false;
            _hud.DrawTag(Vector2.zero, null, Color.white);   // bão vừa hết mà tay còn đặt trên màn: đợi nhấc tay rồi mới vẽ nét mới
            _stormTouch = p.Phase == PointerPhase.Moved;
            return true;
        }

        private Vector3 SealPos(MonsterView v) => v.transform.position + Vector3.up * (v.Height + v.Monster.Def.Flying + (v.Monster.Def.Boss ? 0.75f : 0.5f));

        /// <summary>Mỗi khung hình: đặt ấn theo đầu quái, thẻ hình sáng theo số con đang chờ, thanh Bão nét.</summary>
        private void SyncSeals()
        {
            HuntSimulation sim = _session.Sim;
            Camera cam = Camera.main;
            Shape drawn = _drawing && _fx.Plot != null ? _fx.Plot.Shape : Shape.None;
            if (cam != null)
                foreach (KeyValuePair<int, MonsterView> kv in _monsters)
                {
                    MonsterView v = kv.Value;
                    if (v == null || !v.Monster.IsAlive || !v.Monster.Entered || !v.Monster.SealShown) continue;
                    HuntMonster m = v.Monster;
                    _hud.SealAt(kv.Key, m.Seals, cam.WorldToScreenPoint(SealPos(v)), m.Def.Boss ? 124f : m.Elite ? 104f : 80f, drawn != Shape.None && m.Seal == drawn);
                }
            _hud.EndSeals();
            foreach (Shape s in _hud.Cards) _hud.SetWaiting(s, sim.Waiting(s));
            _hud.SetStorm(sim.Storming ? sim.StormLeft / sim.Config.Path.StormSeconds : sim.Storm01, sim.StormReady, sim.Storming);
            _hud.SetFlow(sim.Flow);
        }

        /// <summary>Con vừa bị ∧ hất: tung lên rồi rơi xuống.</summary>
        private void TickTossed(float dt)
        {
            if (_tossed.Count == 0) return;
            _landed.Clear();
            _landed.AddRange(_tossed.Keys);
            foreach (int id in _landed)
            {
                float t = _tossed[id] + dt / 0.6f;
                bool there = _monsters.TryGetValue(id, out MonsterView v) && v != null;
                if (t >= 1f || !there)
                {
                    if (there) v.Offset = Vector3.zero;
                    _tossed.Remove(id);
                    continue;
                }
                _tossed[id] = t;
                v.Offset = Vector3.up * (1.5f * 4f * t * (1f - t));
            }
        }

        private void OnShapeEvent(HuntEvent e, Vector3 at, MonsterView mv)
        {
            HuntSimulation sim = _session.Sim;
            switch (e.Kind)
            {
                case HuntEventKind.SealOn:
                    if (mv != null && mv.Monster.Def.Boss)
                    {
                        _hud.Big("ẤN HỘ THỂ!", 1.2f);
                        _hud.Hint("Vẽ lần lượt từng hình trên đầu nó để phá thế!", 2.6f);
                        Sfx.Play(SoundId.Guard, 0.5f, 0.7f);
                    }
                    else if (_tut == null && Taught.Add((Shape)e.Value)) _hud.Hint("Vẽ " + ShapeLook.Say((Shape)e.Value) + " như trên đầu quái để phá ấn!", 2.8f);
                    break;
                case HuntEventKind.Drawn:
                {
                    var s = (Shape)e.Value;
                    int n = Mathf.RoundToInt(e.Amount);
                    Taught.Add(s);
                    _hud.ShapeDone(s);
                    ClosePick();
                    if (n >= 2) _hud.Big("PHÁ " + n + " ẤN!", 0.8f);
                    FxBurst.Popup(transform, at + Vector3.up * 0.8f, (sim.Knows(s) ? ShapeLook.Word(s) : "PHÁ ẤN") + "!", ShapeLook.Of(s), 0.3f);
                    Sfx.Note(SoundId.DrawOk, n - 1, 0.42f);
                    break;
                }
                case HuntEventKind.SealBreak:
                {
                    if (mv != null && Camera.main != null) _hud.SealPop((Shape)e.Value, Camera.main.WorldToScreenPoint(SealPos(mv)), mv.Monster.Def.Boss ? 130f : 92f);
                    if (Time.unscaledTime == _sealSoundAt) break;   // cả nhóm vỡ cùng lúc: 1 tiếng, 1 nhịp khựng
                    _sealSoundAt = Time.unscaledTime;
                    Sfx.Play(SoundId.SealBreak, 0.55f);
                    Sfx.PlayVaried(e.Crit ? SoundId.HitCrit : SoundId.HitHeavy, 0.5f, 0.06f);
                    _freeze = Mathf.Max(_freeze, e.Crit ? 0.07f : 0.04f);
                    if (e.Crit && mv != null && mv.Monster.Def.Boss) Punch(0.9f);
                    Shake(e.Crit ? 0.09f : 0.05f);
                    break;
                }
                case HuntEventKind.ShapeHit:
                    switch ((Shape)e.Value)
                    {
                        case Shape.V:
                            Sfx.PlayVaried(SoundId.Boom, 0.5f, 0.08f);
                            _freeze = Mathf.Max(_freeze, 0.05f);
                            Shake(0.12f);
                            break;
                        case Shape.Caret:
                            Sfx.PlayVaried(SoundId.WhooshHeavy, 0.5f, 0.06f);
                            Shake(0.06f);
                            foreach (HuntMonster m in sim.Monsters)
                                if (m.IsAlive && m.Entered && !m.HasPoise && HuntMath.Dist(m.X, m.Y, e.X, e.Y) <= e.Amount + m.Size) _tossed[m.Id] = 0f;
                            break;
                        case Shape.Z:
                            Sfx.PlayVaried(SoundId.Zap, 0.5f, 0.08f);
                            Shake(0.06f);
                            break;
                        case Shape.Spiral:
                            Sfx.PlayVaried(SoundId.DarkWhoosh, 0.55f, 0.05f);
                            break;
                        case Shape.W:
                            _hunter.OnCast(true);
                            Sfx.PlayVaried(SoundId.Claw, 0.55f, 0.08f);
                            Shake(0.08f);
                            break;
                        case Shape.M:
                            _hunter.OnCast(true);
                            Sfx.Play(SoundId.MonsterRoar, 0.55f, 1.5f);
                            _freeze = Mathf.Max(_freeze, 0.05f);
                            Shake(0.14f);
                            break;
                        case Shape.Heart:
                        case Shape.Spring:
                            Sfx.Play(SoundId.Heal, 0.5f);
                            break;
                        case Shape.Clover:
                            _hud.Big("MẠNH HƠN!", 0.9f);
                            Sfx.Play(SoundId.RageFull, 0.5f);
                            break;
                        case Shape.Gem:
                            _hud.Big("NGƯNG ĐỌNG!", 1f);
                            Sfx.Play(SoundId.LightHit, 0.6f, 0.7f);
                            Shake(0.08f);
                            break;
                        case Shape.Crown:
                            _hunter.OnCast(true);
                            Sfx.PlayVaried(SoundId.WhooshSpecial, 0.55f, 0.05f);
                            break;
                        case Shape.CatFace:
                            _hud.Big("LINH MIÊU!", 1f);
                            PetVoicePlayer.Play(VoiceMood.Happy, 0.6f);
                            Sfx.Play(SoundId.WhooshSpecial, 0.55f);
                            break;
                    }
                    break;
                case HuntEventKind.TrapSet:
                    Sfx.PlayVaried(SoundId.PlantPop, 0.45f, 0.1f);
                    break;
                case HuntEventKind.TrapGone:
                    if (!e.Crit) break;   // hết giờ, không ai giẫm
                    Sfx.PlayVaried((SkillId)e.Value == SkillId.Net ? SoundId.Zap : SoundId.Boom, 0.5f, 0.1f);
                    _freeze = Mathf.Max(_freeze, 0.03f);
                    Shake((SkillId)e.Value == SkillId.Mine ? 0.16f : 0.07f);
                    break;
                case HuntEventKind.Zap:
                    if (e.Value % 2 == 1) Sfx.Play(SoundId.Zap, 0.3f, 1.05f + 0.04f * e.Value);
                    break;
                case HuntEventKind.Flow:
                    if (e.Amount >= 0f && e.Value >= 3) Sfx.Note(SoundId.Note, e.Value - 3, 0.35f);
                    break;
                case HuntEventKind.StormReady:
                    _hud.Big("BÃO NÉT SẴN SÀNG!", 1.3f);
                    _hud.Hint("Chạm nút BÃO NÉT rồi quẹt loạn xạ khắp đàn quái!", 3f);
                    Sfx.Play(SoundId.RageFull, 0.55f);
                    break;
                case HuntEventKind.StormStart:
                    Sfx.Play(SoundId.WhooshSpecial, 0.6f);   // chữ "BÃO NÉT!" + tiếng tụ lực nằm trong hoạt cảnh cận mặt (G72)
                    Shake(0.12f);
                    break;
                case HuntEventKind.StormCut:
                    Sfx.Play(SoundId.Claw, 0.4f, 1f + 0.012f * Mathf.Min(24, e.Value)); Sfx.Note(SoundId.Note, e.Value / 3, 0.2f);
                    Shake(0.025f);
                    break;
                case HuntEventKind.StormEnd:
                    if (e.Value > 0) _hud.Big("x" + e.Value + " NHÁT!", 1.1f);
                    Punch(1f);
                    Sfx.Play(SoundId.Boom, 0.6f);
                    Sfx.Play(SoundId.HitCrit, 0.6f, 0.85f);
                    _freeze = Mathf.Max(_freeze, 0.14f);
                    Shake(0.2f);
                    break;
            }
        }

        /// <summary>Đánh vào con còn ấn: tiếng cộc, lâu lâu nhắc "Còn ấn!". true = đã lo xong.</summary>
        private bool SealedHit(HuntEvent e, Vector3 at)
        {
            if ((e.Tag & HuntHitTag.Sealed) == 0) return false;
            if (Time.unscaledTime - _sealedAt < 0.9f) return true;
            _sealedAt = Time.unscaledTime;
            FxBurst.Popup(transform, at + Vector3.up * 0.4f, "Còn ấn!", new Color(0.78f, 0.8f, 0.9f), 0.2f);
            Sfx.PlayVaried(SoundId.Block, 0.35f, 0.08f);
            return true;
        }
    }
}
