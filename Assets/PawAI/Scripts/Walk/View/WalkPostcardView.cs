using System;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Bưu thiếp khi đi dạo về (mốc 6): 1 tấm nhỏ trượt vào mép phải màn vườn, hơi nghiêng. Ảnh chuyến đi + câu bé viết (có bộ não AI)
    /// hoặc dấu chân + khoảnh khắc (chưa có), kỷ vật, tem ngày / giờ / tuyến / trời. Không chặn gì: chạm vào tấm thì mở album,
    /// không chạm thì vài giây sau tự trượt đi (bưu thiếp vẫn nằm trong album). Câu bé viết tới sau vài giây thì hiện thêm.
    /// </summary>
    public sealed class WalkPostcardView : MonoBehaviour
    {
        private const float ShowFor = 9f, WaitCaption = 25f, AskEvery = 2f, AnswerWait = 14f;

        private RectTransform _card;
        private Text _caption, _writing;
        private RectTransform _paws;
        private Texture2D _photo;
        private Action _open;
        private Func<bool> _ask;
        private float _born, _x = 1f, _nextAsk, _askedAt = -1f, _hideAt;
        private bool _captioned, _leaving;

        private static WalkPostcardView _current;

        /// <summary>
        /// Hiện bưu thiếp. `photo` (có thể null) thuộc về tấm này. `ask` gửi yêu cầu viết câu (true = đã gửi, câu tới sau qua SetCaption);
        /// null = không xin câu. `open` = chạm vào tấm (mở album).
        /// </summary>
        public static WalkPostcardView Show(WalkPostcard card, string petName, Texture2D photo, Func<bool> ask, Action open)
        {
            if (_current != null) Destroy(_current.gameObject);
            var go = new GameObject("WalkPostcard");
            DontDestroyOnLoad(go);
            var v = go.AddComponent<WalkPostcardView>();
            v.Build(card, petName, photo, ask, open);
            _current = v;
            return v;
        }

        /// <summary>Đóng tấm đang hiện (vd vào trận, mở sổ).</summary>
        public static void HideNow()
        {
            if (_current != null) Destroy(_current.gameObject);
            _current = null;
        }

        private void Build(WalkPostcard card, string petName, Texture2D photo, Func<bool> ask, Action open)
        {
            _photo = photo;
            _open = open;
            _ask = ask;
            _born = Time.unscaledTime;
            _hideAt = _born + ShowFor + (photo != null ? 2f : 0f);
            _captioned = !string.IsNullOrEmpty(card?.Caption);

            RectTransform safe = Ui.Canvas("WalkPostcardCanvas", 48, out _, transform);
            _card = Ui.Node(safe, "Postcard");
            Ui.Place(_card, new Vector2(1f, 0.5f), new Vector2(-280f, 40f), new Vector2(480f, 600f));
            _card.localRotation = Quaternion.Euler(0f, 0f, 4f);
            Ui.ShadowFor(_card, 22f, 0.28f, 10f);
            Image paper = Ui.Rounded(_card, UiTheme.Paper, 22f, "Paper");
            Ui.Stretch(paper.rectTransform);
            var tap = _card.gameObject.AddComponent<Button>();
            tap.targetGraphic = paper;
            tap.onClick.AddListener(Tapped);

            // ảnh: khung trắng như ảnh in
            RectTransform frame = Ui.Node(_card, "Frame");
            Ui.Place(frame, new Vector2(0.5f, 1f), new Vector2(0f, -186f), new Vector2(430f, 330f));
            Image white = Ui.Rounded(frame, Color.white, 10f, "White");
            white.raycastTarget = false;
            Ui.Stretch(white.rectTransform);
            if (photo != null)
            {
                var pgo = new GameObject("Photo", typeof(RectTransform));
                pgo.transform.SetParent(frame, false);
                Ui.Stretch((RectTransform)pgo.transform, 10f, 10f, 10f, 10f);
                var img = pgo.AddComponent<RawImage>();
                img.texture = photo;
                img.raycastTarget = false;
            }
            else
            {
                Image ic = Ui.Icon(frame, UiIcon.Paw, new Color(UiTheme.InkSoft.r, UiTheme.InkSoft.g, UiTheme.InkSoft.b, 0.35f), 110f);
                Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 110f));
                ic.raycastTarget = false;
            }

            _caption = Ui.Label(_card, _captioned ? Quote(card.Caption) : "", 28, UiTheme.Ink, TextAnchor.MiddleCenter);
            _caption.fontStyle = FontStyle.Italic;
            _caption.supportRichText = false;
            _caption.raycastTarget = false;
            Ui.Place(Ui.Fit(_caption, 18).rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 172f), new Vector2(430f, 110f));

            // chưa có câu: dấu chân + khoảnh khắc (không bộ não AI thì giữ luôn)
            _paws = Ui.Node(_card, "Paws");
            Ui.Place(_paws, new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(300f, 70f));
            for (int i = 0; i < 3; i++)
            {
                Image p = Ui.Icon(_paws, UiIcon.Paw, UiTheme.Accent, 46f, "Paw" + i);
                p.raycastTarget = false;
                Ui.Place(p.rectTransform, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 80f, i == 1 ? 10f : -4f), new Vector2(46f, 46f));
                p.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 12f - 12f);
            }
            _paws.gameObject.SetActive(!_captioned);
            _writing = Ui.Label(_card, ask != null && !_captioned ? petName + " đang viết..." : "", 22, UiTheme.InkSoft);
            _writing.raycastTarget = false;
            Ui.Place(_writing.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(430f, 36f));

            string moment = card != null && card.Moment >= 0 ? WalkCatalog.MomentName(card.Moment) : null;
            string kept = card != null && card.Keepsake >= 0 ? WalkCatalog.KeepsakeName(card.Keepsake) : null;
            string place = card != null ? NookBook.Name(card.Nook) : null;
            string line = kept != null ? "Ngậm về " + kept : place != null ? place : moment != null ? "Được " + moment : petName + " đi dạo về";
            Text keep = Ui.Fit(Ui.Label(_card, line, 26, UiTheme.Ink, TextAnchor.MiddleCenter, true), 18);
            keep.raycastTarget = false;
            Ui.Place(keep.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(430f, 40f));
            Text stamp = Ui.Fit(Ui.Label(_card, WalkMind.PostcardStamp(card), 20, UiTheme.InkSoft), 14);
            stamp.raycastTarget = false;
            Ui.Place(stamp.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(440f, 34f));

            _card.anchoredPosition = new Vector2(-280f + 640f, 40f);   // trượt vào từ mép phải
            Sfx.Play(SoundId.UiOpen, 0.35f, 1.1f);
        }

        private static string Quote(string s) => "“" + s + "”";

        /// <summary>Câu bé viết vừa tới: hiện lên tấm, giữ tấm thêm vài giây cho kịp đọc.</summary>
        public void SetCaption(string text)
        {
            if (this == null || _captioned || string.IsNullOrEmpty(text)) return;
            _captioned = true;
            _caption.text = Quote(text);
            _paws.gameObject.SetActive(false);
            _writing.text = "";
            if (!_leaving) _hideAt = Mathf.Max(_hideAt, Time.unscaledTime + 7f);
            Sfx.Play(SoundId.UiTap, 0.3f, 1.2f);
        }

        private void Tapped()
        {
            if (_leaving) return;
            Sfx.Play(SoundId.UiTap, 0.4f);
            Action open = _open;
            _open = null;
            Destroy(gameObject);
            open?.Invoke();
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (!_captioned && _ask != null)
            {
                bool waiting = _askedAt >= 0f && now - _askedAt < AnswerWait;
                if (now - _born > WaitCaption)
                {
                    _ask = null;
                    _writing.text = "";
                }
                else
                {
                    if (!waiting && now >= _nextAsk)
                    {
                        _nextAsk = now + AskEvery;
                        if (_ask()) _askedAt = now;
                    }
                    _hideAt = Mathf.Max(_hideAt, now + 1.5f);   // đang chờ câu bé viết: chưa trượt đi
                }
            }
            if (!_leaving && now >= _hideAt) _leaving = true;
            float target = _leaving ? 1f : 0f;
            _x = Mathf.MoveTowards(_x, target, Time.unscaledDeltaTime * (_leaving ? 1.6f : 2.4f));
            float e = _x * _x * (3f - 2f * _x);
            _card.anchoredPosition = new Vector2(-280f + 640f * e, 40f);
            if (_leaving && _x >= 1f) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_current == this) _current = null;
            if (_photo != null) Destroy(_photo);
        }
    }
}
