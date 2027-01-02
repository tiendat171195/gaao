using System;
using System.Collections;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Đời sống của bé trong vườn (Phase 13). View chỉ nối hình với luật; luật nằm ở WishService / WeatherService / ChatterService (C# thuần).
    ///  * Mong muốn: bong bóng suy nghĩ trên đầu bé. Bạn làm đúng thì bé mừng rỡ, Coin bay lên, bé cảm ơn.
    ///    Quá hạn thì bong bóng xẹp, bé tiếc xíu.
    ///  * Bé nói chuyện: thỉnh thoảng lúc rảnh, khi được chạm, cho ăn, tắm, chơi, nấu món, tặng quà, làm trò, ra chào, sinh nhật.
    ///    Mỗi câu cách nhau ít nhất vài giây cho khỏi ồn.
    ///  * Thời tiết: mưa, vũng nước, cầu vồng (WeatherView). Bé phản ứng theo tính cách:
    ///    thích mưa thì nhảy cẫng, ghét ướt thì lắc đầu; tạnh mưa thì rũ lông; có cầu vồng thì ngước nhìn.
    ///    Bé lội qua vũng nước thì tóe nước.
    /// GardenScene dựng, gọi Paused khi vào màn đấu / săn quái.
    /// </summary>
    public sealed class GardenLife : MonoBehaviour
    {
        /// <summary>Hai câu nói (không bắt buộc) cách nhau ít nhất bấy nhiêu giây.</summary>
        private const float LineGap = 7f;

        private Func<PetController> _pet;
        private PetService _pets;
        private WishService _wishes;
        private WeatherService _weather;
        private ChatterService _chatter;
        private BrainService _brain;
        private WeatherView _weatherView;
        private PetTalkView _talk;
        private ThoughtService _thoughts;
        private RitualService _rituals;
        private InstinctService _instinct;
        private TipService _tips;
        private PetThought _toasted;
        private PetController _bound;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private float _tick = 1f, _chatIn = 25f, _lastLineAt = -999f, _startedAt, _puddleIn;
        private bool _paused, _inPuddle;
        private Vector3 _lastPos;

        public WeatherView Weather => _weatherView;

        public PetTalkView Talk => _talk;

        /// <summary>
        /// Dạo cùng bé mốc 5: bé đang ngồi chờ ở cổng đi dạo (gần giờ bạn hay dẫn đi) thì chạm bé = đi dạo luôn. Trả true nếu đã đi
        /// (bé không nói câu chạm thường).
        /// </summary>
        public Func<bool> TapToWalk { get; set; }

        /// <summary>G104: nghe bé nghĩ xong, bạn chạm mây lần nữa = mở ô trò chuyện để trả lời bé.</summary>
        public Action TalkBack { get; set; }

        public static GardenLife Create(Transform parent, ServiceLocator s, Func<PetController> pet, DayNightView dayNight)
        {
            var go = new GameObject("GardenLife");
            go.transform.SetParent(parent, false);
            var life = go.AddComponent<GardenLife>();
            life.Init(s, pet, dayNight);
            return life;
        }

        private void Init(ServiceLocator s, Func<PetController> pet, DayNightView dayNight)
        {
            _pet = pet;
            _pets = s.Get<PetService>();
            var bus = s.Get<EventBus>();
            _startedAt = Time.unscaledTime;
            _talk = PetTalkView.Create(transform);
            s.TryGet(out _chatter);
            s.TryGet(out _brain);   // bộ não của bé (Phase 14): câu chào khi bạn tới đúng giờ quen / sau khi vắng lâu
            if (s.TryGet(out _weather))
            {
                if (dayNight != null) dayNight.Weather = () => _weather.Now;   // mây / mưa: trời ngả xám, nắng yếu
                _weatherView = WeatherView.Create(transform, _weather, () => dayNight != null ? dayNight.Night : 0f);
                _subs.Add(bus.Subscribe<WeatherChanged>(OnWeather));
            }
            if (s.TryGet(out _wishes))
            {
                _subs.Add(bus.Subscribe<WishChanged>(OnWishChanged));
                _subs.Add(bus.Subscribe<WishFulfilled>(OnWishFulfilled));
            }
            // câu nói theo việc bạn vừa làm cho bé
            _subs.Add(bus.Subscribe<CareDone>(e =>
            {
                if (e.Result != CareResult.Ok) return;
                if (e.Kind == CareKind.Feed) Say(ChatterCue.Fed, 0.55f, 1.2f);
                // tắm hồ thật (Phase 21.5): lúc ngâm bé đã nói câu theo kiểu tắm → câu "thơm tho" để sau khi lên bờ lắc mình
                else if (e.Kind == CareKind.Bathe) Say(ChatterCue.Bathed, 0.8f, GardenGround.Terrain != null ? 7.4f : 1.5f);
            }));
            _subs.Add(bus.Subscribe<FruitEaten>(e => Say(ChatterCue.Fed, 0.5f, 1.2f)));
            _subs.Add(bus.Subscribe<DishEaten>(e => Say(ChatterCue.Fed, 0.9f, 1.2f)));
            _subs.Add(bus.Subscribe<PlayDone>(e => Say(ChatterCue.Played, 0.35f, 0.6f)));
            _subs.Add(bus.Subscribe<DishCooked>(e => Say(ChatterCue.Cooked, 1f, 0.8f, true)));
            _subs.Add(bus.Subscribe<BondGiftOpened>(e => Say(ChatterCue.Gift, 1f, 0.9f, true)));
            _subs.Add(bus.Subscribe<PetGreeted>(e => Say(ChatterCue.Greeted, 1f, 0.6f, true)));
            _subs.Add(bus.Subscribe<PetBirthday>(e => Say(ChatterCue.Birthday, 1f, 1.4f, true)));
            // mốc 5: bé trả lời chủ (câu LLM tới sau vài giây): nói ngay, không xếp hàng
            _subs.Add(bus.Subscribe<PetAnswered>(e =>
            {
                if (_paused || _bound == null) return;
                _talk.Voice(e.Line, 4.5f);
                _lastLineAt = Time.unscaledTime;
            }));
            s.TryGet(out _tips);
            s.TryGet(out _instinct);
            if (s.TryGet(out _rituals)) _rituals.Perform = act => _bound != null && !_paused && _bound.PerformRitual(act);   // G109: nết riêng
            if (s.TryGet(out _thoughts))   // G104: mây suy nghĩ
            {
                _subs.Add(bus.Subscribe<ThoughtChanged>(OnThought));
                _talk.ThoughtFaded = _thoughts.Faded;
                _talk.ThoughtTapped = () =>
                {
                    Sfx.Play(SoundId.Bubble, 0.35f, 1.3f);
                    if (_thoughts.Tap() == ThoughtTap.Talk) TalkBack?.Invoke();
                };
            }
            _subs.Add(bus.Subscribe<TrickDone>(e =>
            {
                if (e.Performed && e.Success) Say(ChatterCue.Trick, 0.5f, 2f);
            }));
            Rebind();
        }

        /// <summary>Vào màn đấu / săn quái: tắt mưa, cầu vồng, bong bóng, câu nói.</summary>
        public bool Paused
        {
            get => _paused;
            set
            {
                if (_paused == value) return;
                _paused = value;
                if (_weatherView != null) _weatherView.Paused = value;
                if (_talk != null) _talk.gameObject.SetActive(!value);
            }
        }

        private void OnDestroy()
        {
            foreach (IDisposable d in _subs) d.Dispose();
            _subs.Clear();
            if (_rituals != null) _rituals.Perform = null;
            if (_bound != null) _bound.Tapped = null;
        }

        // ------------------------------------------------------------------ mỗi frame / mỗi giây

        private void Update()
        {
            if (_pet() != _bound) Rebind();
            if (_paused) return;
            float dt = Time.deltaTime;
            UpdatePuddle(dt);
            if ((_tick -= dt) > 0f) return;
            _tick = 1f;
            TuneVoice();   // lớn lên thì kêu trầm dần
            _weather?.Update();   // trời đổi: báo WeatherView / DayNightView; mưa tưới vườn rau
            if (_wishes != null)
            {
                _wishes.Update();   // hết hạn / nghĩ ra điều mới: sự kiện WishChanged
                _talk.SetSecondsLeft(_wishes.SecondsLeft);
            }
            PetController pet = _bound;
            if (_thoughts != null && pet != null && !GardenUi.IsOpen && !_talk.Speaking && Time.unscaledTime - _startedAt > 6f) _thoughts.Tick();   // G104: phân vân, câu đầu tiên
            if (_rituals != null && pet != null && !GardenUi.IsOpen && !_talk.Speaking && Time.unscaledTime - _startedAt > 4f) _rituals.Tick();
            // câu bé muốn nói với bạn (chào lúc bạn tới, báo điều mong nhất hôm nay, mừng khi được chiều): lần lượt, cách nhau ít nhất 4 giây
            if (_brain != null && pet != null && Time.unscaledTime - _startedAt > 2.5f && Time.unscaledTime - _lastLineAt > 4f && !GardenUi.IsOpen &&
                _pets.Current != null && !_pets.Current.IsSleeping)
            {
                PetLine? line = _brain.TakeLine();
                if (line.HasValue)
                {
                    _talk.Voice(line.Value, 3.8f);
                    _lastLineAt = Time.unscaledTime;
                }
            }
            if (pet == null || _chatter == null || (_chatIn -= 1f) > 0f) return;
            _chatIn = UnityEngine.Random.Range(50f, 90f) * Mathf.Lerp(1.9f, 0.7f, _instinct?.Manner?.Chatty ?? 0.7f);   // G109: bé nói nhiều, bé ít lời
            if (pet.IsFree && !GardenUi.IsOpen) Say(ChatterCue.Idle, 1f);   // rảnh rỗi: bé nói vu vơ
        }

        /// <summary>Thú mới / trứng nở / thú mất: gắn bong bóng + chạm vào bé cho thú đang có.</summary>
        private void Rebind()
        {
            if (_bound != null) _bound.Tapped = null;
            _bound = _pet();
            _talk.Bind(_bound);
            if (_bound == null) return;
            TuneVoice();
            PetData cur = _pets.Current;
            if (cur?.Dna != null)   // mây suy nghĩ riêng của bé này: màu mắt + tính cách
            {
                PetColor eye = CoatLook.For(cur.Dna, cur.Growth?.Stage ?? EvolutionStage.Baby, AdultForm.None, default).IrisL;
                _talk.Nature(new Color(eye.R, eye.G, eye.B), cur.Hidden != null ? cur.Hidden.Personality : Personality.Calm);
            }
            _bound.Tapped = tickled =>
            {
                if (!tickled && (TapToWalk?.Invoke() ?? false)) return;
                Say(ChatterCue.Tapped, tickled ? 1f : 0.35f, 0.5f);
            };
            _lastPos = _bound.transform.position;
            if (_wishes != null) _talk.ShowWish(_wishes.Current);   // điều bé đang mong (mở game lại vẫn còn)
        }

        /// <summary>Bé kêu đúng loài, đúng tuổi (bé nhỏ kêu cao, bé lớn kêu trầm).</summary>
        private void TuneVoice()
        {
            PetData cur = _pets.Current;
            if (cur == null) return;
            PetVoicePlayer.Species = PetService.SpeciesOf(cur);
            PetVoicePlayer.Stage = cur.Growth?.Stage ?? EvolutionStage.Baby;
            PetVoicePlayer.Tone = _instinct?.Manner?.Pitch ?? 1f;   // G109: mỗi bé 1 giọng
        }

        /// <summary>Bé lội qua vũng nước: tóe nước + tiếng lép nhép (kiểm 4 lần mỗi giây).</summary>
        private void UpdatePuddle(float dt)
        {
            if (_weatherView == null || _bound == null || (_puddleIn -= dt) > 0f) return;
            _puddleIn = 0.25f;
            Vector3 p = _bound.transform.position;
            bool moving = (p - _lastPos).sqrMagnitude > 0.0025f;
            _lastPos = p;
            bool inside = _weatherView.PuddleAt(new NVec2(p.x, p.z));
            if (inside && moving && !_inPuddle)
            {
                _weatherView.Splash(p);
                Sfx.Play(SoundId.SplashSmall, 0.4f);
            }
            _inPuddle = inside;
        }

        // ------------------------------------------------------------------ bé nói

        /// <summary>
        /// Bé nói 1 câu cho lúc `cue` (có `chance` phần trăm, sau `delay` giây). `force` = nói luôn dù vừa nói xong
        /// (mong muốn, chào bạn, sinh nhật...).
        /// </summary>
        public void Say(ChatterCue cue, float chance, float delay = 0f, bool force = false)
        {
            if (_chatter == null || _paused || _bound == null) return;
            if (!force && Time.unscaledTime - _lastLineAt < LineGap) return;
            if (chance < 1f && UnityEngine.Random.value > chance) return;
            _lastLineAt = Time.unscaledTime + delay;
            if (delay <= 0f) SayNow(cue);
            else StartCoroutine(SayLater(cue, delay));
        }

        private IEnumerator SayLater(ChatterCue cue, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!_paused) SayNow(cue);
        }

        private void SayNow(ChatterCue cue)
        {
            PetLine? line = _chatter.Say(cue);
            if (line.HasValue) _talk.Voice(line.Value);
        }

        // ------------------------------------------------------------------ suy nghĩ (G104)

        private void OnThought(ThoughtChanged e)
        {
            if (_paused || _bound == null) return;
            bool fresh = e.Thought != null && _talk.Cloud.Thought != e.Thought;
            _talk.Think(e.Thought, e.Busy);
            if (fresh) Sfx.Play(SoundId.Bubble, 0.28f, 1.25f);
            if (e.Thought == null || e.Busy) return;
            if (e.Thought.First && e.Thought.Words != null && _toasted != e.Thought)
            {
                _toasted = e.Thought;
                Sfx.Play(SoundId.Success, 0.45f);
                string name = _pets.Current != null ? _pets.Current.Name : "Bé";
                GardenUi.Toast(_brain != null && _brain.Data != null && _brain.Data.Sayings.Count > 1
                    ? name + " lớn rồi, đây là câu đầu tiên · đã giữ trong nhật ký"
                    : "Câu đầu tiên " + name + " tự nghĩ bằng bộ não AI · đã giữ trong nhật ký", 4f);
                return;
            }
            if (_tips == null || _tips.Seen(TipId.Thought) || GardenUi.IsOpen || e.Thought.Key.StartsWith("work:", StringComparison.Ordinal)) return;
            _tips.Done(TipId.Thought);
            GardenUi.Tip(TipService.Text(TipId.Thought), 7f);
        }

        // ------------------------------------------------------------------ mong muốn

        private void OnWishChanged(WishChanged e)
        {
            if (e.Wish != null)
            {
                _talk.ShowWish(e.Wish);
                Sfx.Play(SoundId.Bubble, 0.45f, 1.1f);
                Say(ChatterCue.WishMade, 1f, 0.5f, true);
                return;
            }
            _talk.ClearWish(!e.Expired);
            if (e.Expired) Say(ChatterCue.WishExpired, 1f, 0.3f, true);
        }

        private void OnWishFulfilled(WishFulfilled e)
        {
            _talk.ClearWish(true);
            if (_bound != null) StartCoroutine(CelebrateWhenFree(_bound));
            Sfx.Play(SoundId.Success, 0.55f);
            string name = _pets.Current != null ? _pets.Current.Name : "bé";
            GardenUi.Toast("Bạn hiểu ý " + name + "! +" + e.Coins + " Coin" + (e.Count == 1 ? " · lần đầu tiên hiểu ý bé ♥" : ""), 3f);
            Say(ChatterCue.WishDone, 1f, 1.4f, true);
        }

        /// <summary>Bé đang ăn / tắm / đi ngủ (đúng điều bé mong) thì để bé làm xong rồi mới nhảy cẫng lên mừng.</summary>
        private IEnumerator CelebrateWhenFree(PetController pet)
        {
            for (float t = 0f; t < 4f; t += 0.2f)
            {
                if (pet == null) yield break;
                if (pet.IsFree)
                {
                    pet.Celebrate(3);
                    yield break;
                }
                yield return new WaitForSeconds(0.2f);
            }
            if (pet != null) pet.Cheer(2);   // vẫn đang bận (ngủ, tắm lâu): tim bay là đủ
        }

        // ------------------------------------------------------------------ thời tiết

        private void OnWeather(WeatherChanged e)
        {
            // vừa vào vườn giữa cơn mưa / cầu vồng: trời cứ thế hiện, bé không "giật mình"
            if (Time.unscaledTime - _startedAt < 3f || _bound == null || _pets.Current == null || _pets.Current.IsSleeping) return;
            PetController pet = _bound;
            string name = _pets.Current.Name;
            if (e.RainStarted)
            {
                int taste = WeatherService.RainTaste(_pets.Current.Hidden?.Personality ?? Personality.Calm);
                if (taste > 0) pet.Cheer(2);
                else if (taste < 0 && pet.IsFree) pet.Refuse();   // lắc đầu: không thích ướt
                GardenUi.Toast(e.Now.Day == WeatherKind.Showers ? "Trời đổ mưa rào! Mưa tưới vườn rau giúp bạn luôn"
                                                                 : "Mưa phùn lất phất... vườn rau được tưới rồi", 3f);
                Say(ChatterCue.Idle, 1f, 1.2f, true);   // đang mưa: câu về mưa (thích / ghét theo tính cách)
            }
            else if (e.SnowStarted)
            {
                pet.Cheer(2);
                GardenUi.Toast("Tuyết rơi rồi! " + name + " để lại dấu chân khắp vườn", 3f);
            }
            else if (e.RainStopped && !e.RainbowStarted)
            {
                if (pet.IsFree) pet.Avatar?.PlayBathe();   // rũ nước khỏi lông
                Say(ChatterCue.Idle, 0.6f, 1.5f);
            }
            if (e.RainbowStarted)
            {
                if (pet.IsFree) pet.Avatar?.PlayBathe();
                if (_weatherView != null) StartCoroutine(AdmireRainbow(pet));
                GardenUi.Toast("Tạnh mưa rồi, cầu vồng kìa! " + name + " vui hẳn lên", 3.2f);
                Say(ChatterCue.Idle, 1f, 2.2f, true);   // có cầu vồng: câu về cầu vồng
            }
        }

        private IEnumerator AdmireRainbow(PetController pet)
        {
            yield return new WaitForSeconds(1.4f);   // rũ lông xong mới ngước nhìn
            if (pet != null && !_paused && pet.IsFree) pet.Admire(_weatherView.RainbowTop);
        }
    }
}
