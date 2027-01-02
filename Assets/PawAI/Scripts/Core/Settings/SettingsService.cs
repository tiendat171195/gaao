using System;
using System.Collections.Generic;

namespace PawAI.Core
{
    /// <summary>Cài đặt của máy này (không phải dữ liệu game: không đồng bộ lên cloud ở Phase 4).</summary>
    public sealed class GameSettingsData
    {
        /// <summary>Tiếng (thú, vườn, trận, giao diện).</summary>
        public bool SoundOn = true;

        /// <summary>Nhạc nền (Phase 8.1), bật / tắt riêng với tiếng.</summary>
        public bool MusicOn = true;

        /// <summary>Mẹo hướng dẫn đã hiện / người chơi đã tự làm (mỗi mẹo chỉ hiện 1 lần).</summary>
        public List<string> SeenTips = new List<string>();

        /// <summary>Thông báo nhắc chăm thú khi tắt app: null = chưa hỏi người chơi, true = bật, false = tắt.</summary>
        public bool? NotificationsOn;

        /// <summary>Báo về máy khi có bạn xin qua chơi (GDD G117). null = theo NotificationsOn.</summary>
        public bool? VisitPushOn;

        /// <summary>Góc camera vườn bạn đã chỉnh (Phase 9.1): xoay / nghiêng (độ), khoảng cách (m). null = góc mặc định.</summary>
        public float? CameraYaw;
        public float? CameraPitch;
        public float? CameraDistance;

        /// <summary>Ngày / đêm theo giờ máy (Phase 10.1). Tắt = vườn luôn sáng như buổi trưa, bé không có giờ đi ngủ.</summary>
        public bool DayNightOn = true;

        /// <summary>Bộ não AI trên máy (Phase 14.3): bật thì bé dùng LLM nhỏ đã tải về để nói / viết nhật ký / lập chiến thuật.</summary>
        public bool MindOn = true;

        /// <summary>Không còn dùng: game tự chọn model theo RAM máy (LocalModels.ForRam). Giữ để đọc file lưu cũ.</summary>
        public string MindModel;

        /// <summary>Hướng dẫn người mới (Phase 18): bước đang làm dở (0 = chưa bắt đầu); xong / bỏ qua thì TutorialDone = true.</summary>
        public int TutorialStep;
        public bool TutorialDone;

        /// <summary>Đã nhận quà hướng dẫn (học lại không được thêm quà).</summary>
        public bool TutorialRewarded;

        /// <summary>Đã xem thẻ "cách chơi" của từng màn (Phase 18): "battle", "training", "hunt", "walk"...</summary>
        public List<string> SeenHowTo = new List<string>();

        /// <summary>Cho tải bộ não AI bằng 4G / 5G (Phase 18; mặc định chỉ tự tải khi có Wi-Fi).</summary>
        public bool MindOnCellular;

        /// <summary>
        /// Nút chụp lúc đi dạo lưu thêm 1 bản ra thư viện ảnh của máy (Dat 25/12). Mặc định bật: đúng cách nút này đang chạy ("Nút chụp ảnh lưu thẳng về gallery máy đi"),
        /// file lưu cũ chưa có dòng này cũng ra bật. Tắt thì ảnh chỉ nằm trong album của game.
        /// </summary>
        public bool WalkPhotosToGallery = true;
    }

    /// <summary>Cài đặt vừa đổi (App bật / tắt âm thanh theo).</summary>
    public readonly struct SettingsChanged
    {
        public readonly GameSettingsData Settings;
        public SettingsChanged(GameSettingsData settings) { Settings = settings; }
    }

    /// <summary>
    /// Cài đặt người chơi chỉnh ở hòm thư (C# thuần). Lưu file riêng "settings", tách khỏi file game
    /// nên xóa / đồng bộ dữ liệu game không đụng tới lựa chọn của máy này.
    /// </summary>
    public sealed class SettingsService
    {
        public const string SaveKey = "settings";

        private readonly ISaveService _save;
        private readonly EventBus _bus;
        private readonly GameSettingsData _data;

        public SettingsService(ISaveService save, EventBus bus)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _data = _save.TryLoad(SaveKey, out GameSettingsData loaded) && loaded != null ? loaded : new GameSettingsData();
        }

        public GameSettingsData Current => _data;
        public bool SoundOn => _data.SoundOn;

        public void SetSound(bool on)
        {
            if (_data.SoundOn == on) return;
            _data.SoundOn = on;
            _save.Save(SaveKey, _data);
            _bus.Publish(new SettingsChanged(_data));
        }

        public void ToggleSound() => SetSound(!_data.SoundOn);

        public bool MusicOn => _data.MusicOn;

        public void SetMusic(bool on)
        {
            if (_data.MusicOn == on) return;
            _data.MusicOn = on;
            _save.Save(SaveKey, _data);
            _bus.Publish(new SettingsChanged(_data));
        }

        public void ToggleMusic() => SetMusic(!_data.MusicOn);

        public bool DayNightOn => _data.DayNightOn;

        public void SetDayNight(bool on)
        {
            if (_data.DayNightOn == on) return;
            _data.DayNightOn = on;
            _save.Save(SaveKey, _data);
            _bus.Publish(new SettingsChanged(_data));
        }

        public bool MindOn => _data.MindOn;

        /// <summary>Model LLM đã chọn ở hòm thư (null = mặc định).</summary>
        public string MindModel => _data.MindModel;

        public void SetMind(bool on)
        {
            if (_data.MindOn == on) return;
            _data.MindOn = on;
            _save.Save(SaveKey, _data);
            _bus.Publish(new SettingsChanged(_data));
        }

        public void SetMindModel(string id)
        {
            if (_data.MindModel == id) return;
            _data.MindModel = id;
            _save.Save(SaveKey, _data);
            _bus.Publish(new SettingsChanged(_data));
        }

        /// <summary>Có góc camera đã lưu không (cả 3 số).</summary>
        public bool HasCameraView => _data.CameraYaw.HasValue && _data.CameraPitch.HasValue && _data.CameraDistance.HasValue;

        /// <summary>Lưu góc camera vườn (gọi khi thả tay sau khi chỉnh, không gọi mỗi frame).</summary>
        public void SetCameraView(float yaw, float pitch, float distance)
        {
            _data.CameraYaw = yaw;
            _data.CameraPitch = pitch;
            _data.CameraDistance = distance;
            _save.Save(SaveKey, _data);
        }

        /// <summary>Về góc mặc định: xóa góc đã lưu.</summary>
        public void ClearCameraView()
        {
            if (!HasCameraView && !_data.CameraYaw.HasValue) return;
            _data.CameraYaw = _data.CameraPitch = _data.CameraDistance = null;
            _save.Save(SaveKey, _data);
        }

        public bool HasSeenTip(string id) => _data.SeenTips != null && _data.SeenTips.Contains(id);

        public void MarkTipSeen(string id)
        {
            if (_data.SeenTips == null) _data.SeenTips = new List<string>();
            if (_data.SeenTips.Contains(id)) return;
            _data.SeenTips.Add(id);
            _save.Save(SaveKey, _data);
        }

        /// <summary>Bật / tắt thông báo nhắc chăm thú (hòm thư, hoặc lúc game hỏi lần đầu).</summary>
        public void SetNotifications(bool on)
        {
            if (_data.NotificationsOn == on) return;
            _data.NotificationsOn = on;
            _save.Save(SaveKey, _data);
            _bus.Publish(new SettingsChanged(_data));
        }

        /// <summary>Báo về máy khi có bạn xin qua chơi: chưa chỉnh riêng thì theo công tắc nhắc chăm bé (đã cho phép thông báo rồi).</summary>
        public bool VisitPushOn => _data.VisitPushOn ?? _data.NotificationsOn == true;

        public void SetVisitPush(bool on)
        {
            if (_data.VisitPushOn == on) return;
            _data.VisitPushOn = on;
            _save.Save(SaveKey, _data);
            _bus.Publish(new SettingsChanged(_data));
        }

        /// <summary>Bảng DEV: coi như chưa hỏi bật thông báo.</summary>
        public void ResetNotificationsForDebug()
        {
            _data.NotificationsOn = _data.VisitPushOn = null;
            _save.Save(SaveKey, _data);
        }

        /// <summary>Hòm thư ▸ Xem lại hướng dẫn: hiện lại mọi mẹo.</summary>
        public void ResetTips()
        {
            _data.SeenTips = new List<string>();
            _data.SeenHowTo = new List<string>();
            _save.Save(SaveKey, _data);
        }

        public int TutorialStep => _data.TutorialStep;
        public bool TutorialDone => _data.TutorialDone;

        /// <summary>Lưu bước hướng dẫn người mới đang làm (done = đã xong / bỏ qua).</summary>
        public void SetTutorial(int step, bool done)
        {
            if (_data.TutorialStep == step && _data.TutorialDone == done) return;
            _data.TutorialStep = step;
            _data.TutorialDone = done;
            _save.Save(SaveKey, _data);
        }

        public void MarkTutorialRewarded()
        {
            if (_data.TutorialRewarded) return;
            _data.TutorialRewarded = true;
            _save.Save(SaveKey, _data);
        }

        public bool HasSeenHowTo(string id) => _data.SeenHowTo != null && _data.SeenHowTo.Contains(id);

        public void MarkHowToSeen(string id)
        {
            if (_data.SeenHowTo == null) _data.SeenHowTo = new List<string>();
            if (_data.SeenHowTo.Contains(id)) return;
            _data.SeenHowTo.Add(id);
            _save.Save(SaveKey, _data);
        }

        public bool WalkPhotosToGallery => _data.WalkPhotosToGallery;

        /// <summary>Cài đặt ▸ Lưu ảnh đi dạo ra máy.</summary>
        public void SetWalkPhotosToGallery(bool on)
        {
            if (_data.WalkPhotosToGallery == on) return;
            _data.WalkPhotosToGallery = on;
            _save.Save(SaveKey, _data);
            _bus.Publish(new SettingsChanged(_data));
        }

        public bool MindOnCellular => _data.MindOnCellular;

        /// <summary>Cho / không cho tự tải bộ não AI bằng 4G / 5G.</summary>
        public void SetMindOnCellular(bool on)
        {
            if (_data.MindOnCellular == on) return;
            _data.MindOnCellular = on;
            _save.Save(SaveKey, _data);
            _bus.Publish(new SettingsChanged(_data));
        }
    }
}
