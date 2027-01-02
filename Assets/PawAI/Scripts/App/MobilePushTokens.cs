using System;
using PawAI.Online;
#if (PAWAI_NOTIFICATIONS && UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
using UnityEngine;
#endif
#if PAWAI_NOTIFICATIONS && UNITY_IOS && !UNITY_EDITOR
using Unity.Notifications.iOS;
#endif

namespace PawAI.App
{
    /// <summary>
    /// Xin địa chỉ nhận thông báo đẩy của máy (GDD G117).
    ///  * iPhone: package Mobile Notifications có sẵn xin được device token của Apple. Cần bật menu PawAI ▸ Thông báo đẩy iPhone trước khi build (tài khoản Apple trả phí).
    ///  * Android: thư viện firebase-messaging của Google, gọi qua PawPush.java (Editor/Android~, PushGradle tự thêm lúc build). Các mã của dự án Firebase do máy chủ đưa.
    ///    Bản build bỏ phần này hoặc máy không có Google Play: KindFor trả null, mọi thứ liên quan ẩn đi.
    /// Chỉ gọi khi người chơi đã cho phép thông báo ở thẻ của game, nên không tự bật hộp thoại xin quyền của máy.
    /// </summary>
    public sealed class MobilePushTokens : IPushTokens
    {
#if PAWAI_NOTIFICATIONS && UNITY_IOS && !UNITY_EDITOR
        /// <summary>Bản build quên bật mục Push Notifications thì Apple không trả lời: chờ bấy nhiêu giây rồi thôi.</summary>
        private const float GiveUpSeconds = 20f;

        private AuthorizationRequest _request;
        private Action<string> _done;
        private float _until;

        public MobilePushTokens() => iOSNotificationCenter.OnRemoteNotificationReceived += _ => { };   // đang mở game thì không hiện đè lên: trong game đã có hòm thư

        public string KindFor(PushInfo server) => server != null && server.Apns ? PushKinds.Apns : null;

        public void Fetch(PushInfo server, Action<string> done)
        {
            _request?.Dispose();
            _done = done;
            _until = Time.realtimeSinceStartup + GiveUpSeconds;
            _request = new AuthorizationRequest(AuthorizationOption.Alert | AuthorizationOption.Badge | AuthorizationOption.Sound, true);
        }

        /// <summary>GameBootstrap gọi mỗi frame.</summary>
        public void Tick()
        {
            if (_request == null) return;
            bool got = _request.IsFinished && !string.IsNullOrEmpty(_request.DeviceToken);
            if (!got && !(_request.IsFinished && !_request.Granted) && Time.realtimeSinceStartup < _until) return;
            string token = got ? _request.DeviceToken : null;
            if (!got) Debug.Log("[PawAI] Chưa xin được địa chỉ nhận thông báo: " + (_request.IsFinished && !_request.Granted ? "máy chặn thông báo" : "Apple không trả lời " + _request.Error));
            _request.Dispose();
            _request = null;
            Action<string> done = _done;
            _done = null;
            done?.Invoke(token);
        }

        /// <summary>Apple tự không hiện khi đang mở game (xem trên).</summary>
        public void SetPlaying(bool on) { }
#elif UNITY_ANDROID && !UNITY_EDITOR
        private const string ChannelName = "Bạn bè", ChannelNote = "Báo khi có bạn xin dắt bé qua vườn lúc bạn không mở game";
        private const float GiveUpSeconds = 30f, LookEverySeconds = 0.5f;

        private readonly AndroidJavaClass _push;
        private readonly bool _usable;
        private Action<string> _done;
        private float _until, _lookAt;

        public MobilePushTokens()
        {
            try
            {
                _push = new AndroidJavaClass("com.tiedee.pawai.PawPush");
                _usable = Call(activity => _push.CallStatic<bool>("usable", activity));
            }
            catch (Exception)   // bản build không có phần này
            {
                _push = null;
            }
            SetPlaying(true);
        }

        private static T Call<T>(Func<AndroidJavaObject, T> use)
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity")) return use(activity);
        }

        public string KindFor(PushInfo server) => _usable && server?.Fcm != null ? PushKinds.Fcm : null;

        public void Fetch(PushInfo server, Action<string> done)
        {
            FcmApp app = server.Fcm;
            try
            {
                Call(activity =>
                {
                    _push.CallStatic("ask", activity, app.ProjectId, app.AppId, app.ApiKey, app.SenderId, ChannelName, ChannelNote);
                    return true;
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Chưa xin được địa chỉ nhận thông báo: " + e.Message);
                done?.Invoke(null);
                return;
            }
            _done = done;
            _until = Time.realtimeSinceStartup + GiveUpSeconds;
            _lookAt = 0f;
        }

        /// <summary>GameBootstrap gọi mỗi frame. Google trả lời ở luồng khác nên ở đây chỉ ghé xem.</summary>
        public void Tick()
        {
            if (_done == null || Time.realtimeSinceStartup < _lookAt) return;
            _lookAt = Time.realtimeSinceStartup + LookEverySeconds;
            string token = _push.CallStatic<string>("address");
            bool asking = token == "?";
            if (asking && Time.realtimeSinceStartup < _until) return;
            if (asking || string.IsNullOrEmpty(token)) token = null;
            if (token == null) Debug.Log("[PawAI] Google chưa cho địa chỉ nhận thông báo (mất mạng, mạng chặn Google, hoặc sai dự án Firebase)");
            Action<string> done = _done;
            _done = null;
            done(token);
        }

        /// <summary>Đang ở trong game thì không hiện thông báo của máy, cái đang hiện cũng gỡ đi.</summary>
        public void SetPlaying(bool on)
        {
            if (_push == null) return;
            try
            {
                Call(activity =>
                {
                    _push.CallStatic("setPlaying", activity, on);
                    return true;
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] " + e.Message);
            }
        }
#else
        public string KindFor(PushInfo server) => null;

        public void SetPlaying(bool on) { }

        public void Fetch(PushInfo server, Action<string> done) => done?.Invoke(null);

        public void Tick() { }
#endif
    }
}
