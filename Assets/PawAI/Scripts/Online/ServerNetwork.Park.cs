using System;
using PawAI.Core;

namespace PawAI.Online
{
    /// <summary>Công viên qua máy chủ (G105): dùng chung đường WebSocket đang giữ nối của bạn bè, tin "park.*" chuyển thẳng cho <see cref="ParkSession"/>.</summary>
    public sealed partial class ServerNetworkManager : IParkSource
    {
        private Action<ParkMsg> _parkGot;

        bool IParkSource.Live => true;
        bool IParkSource.Ready => State == NetworkState.Online;

        event Action<ParkMsg> IParkSource.Got
        {
            add => _parkGot += value;
            remove => _parkGot -= value;
        }

        void IParkSource.Send(ParkMsg m) => Send(m);

        void IParkSource.Update(float dt)
        {
            // GameBootstrap đã chạy Update chung mỗi khung hình
        }
    }
}
