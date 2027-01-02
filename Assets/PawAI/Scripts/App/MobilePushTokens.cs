using System;
using PawAI.Online;
#if PAWAI_NOTIFICATIONS && UNITY_IOS && !UNITY_EDITOR
using Unity.Notifications.iOS;
using UnityEngine;
#endif

namespace PawAI.App
{
    /// <summary>
    /// Xin địa chỉ nhận thông báo đẩy của máy (GDD G117).
    ///  * iPhone: package Mobile Notifications có sẵn xin được device token của Apple. Cần bật menu PawAI ▸ Thông báo đẩy iPhone trước khi build (tài khoản Apple trả phí).
    ///  * Android: phải có thư viện firebase-messaging của Google, game chưa có, nên máy Android chưa nhận được (KindFor trả null, mọi thứ liên quan ẩn đi).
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
#else
        public string KindFor(PushInfo server) => null;

        public void Fetch(PushInfo server, Action<string> done) => done?.Invoke(null);

        public void Tick() { }
#endif
    }
}
