using System;
using System.Collections.Generic;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Garden
{
    /// <summary>1 lúc đáng chụp ảnh bé: của bé nào, nhãn (ghi vào tên file ảnh), chú thích dưới ảnh.</summary>
    public sealed class PhotoMoment
    {
        public string PetId;
        public string Tag;
        public string Caption;
    }

    /// <summary>
    /// Những lúc đáng chụp ảnh bé (Phase 15.4, C# thuần): ngày chào đời, lên giai đoạn, sinh nhật, thân với bạn hơn 1 cấp.
    /// View chụp khi bé thức + rảnh + bạn đang ở vườn (ảnh lưu file riêng của máy). Bé mất: ảnh còn lại trên bia mộ + album.
    /// </summary>
    public sealed class PhotoMoments : IDisposable
    {
        /// <summary>Hàng chờ tối đa bấy nhiêu ảnh (lâu không ở vườn thì giữ những lúc gần nhất).</summary>
        public const int MaxQueue = 3;

        private readonly PetService _pets;
        private readonly List<PhotoMoment> _queue = new List<PhotoMoment>();
        private readonly List<IDisposable> _subs = new List<IDisposable>();

        public PhotoMoments(PetService pets, EventBus bus)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            if (bus == null) throw new ArgumentNullException(nameof(bus));
            _subs.Add(bus.Subscribe<PetCreated>(e => Add(e.Pet, "no")));
            _subs.Add(bus.Subscribe<PetEvolved>(e => Add(e.Pet, "len-" + (int)e.To)));
            _subs.Add(bus.Subscribe<PetBirthday>(e => Add(_pets.Current, "sinh-nhat-" + e.Days)));
            _subs.Add(bus.Subscribe<BondLevelUp>(e => Add(_pets.Current, "than-" + e.Level)));
            _subs.Add(bus.Subscribe<PetDied>(e => _queue.RemoveAll(m => m.PetId == e.Pet?.Id)));   // bé mất: thôi chụp
        }

        public int Count => _queue.Count;

        /// <summary>Lúc đang chờ chụp của bé hiện tại (null = không có).</summary>
        public PhotoMoment Peek()
        {
            string id = _pets.Current?.Id;
            _queue.RemoveAll(m => m.PetId != id);
            return _queue.Count > 0 ? _queue[0] : null;
        }

        /// <summary>View đã chụp xong (hoặc bỏ) lúc đầu hàng.</summary>
        public void Done(PhotoMoment m) => _queue.Remove(m);

        /// <summary>Bé chưa có ảnh nào (vd bé có từ trước bản này): chụp 1 ảnh đầu tiên.</summary>
        public void EnsureFirst(int photos)
        {
            if (photos <= 0 && _pets.Current != null) Add(_pets.Current, "anh-dau");
        }

        /// <summary>Bảng DEV: chụp ngay 1 ảnh.</summary>
        public void AddForDebug() => Add(_pets.Current, "anh");

        private void Add(PetData pet, string tag)
        {
            if (pet == null || string.IsNullOrEmpty(pet.Id)) return;
            if (_queue.Exists(m => m.PetId == pet.Id && m.Tag == tag)) return;
            if (_queue.Count >= MaxQueue) _queue.RemoveAt(0);
            _queue.Add(new PhotoMoment { PetId = pet.Id, Tag = tag, Caption = Caption(tag) });
        }

        /// <summary>Chú thích theo nhãn ("len-3" → "Lên Adult"). Nhãn lạ: "Ảnh chụp".</summary>
        public static string Caption(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return "Ảnh chụp";
            if (tag == "no") return "Ngày chào đời";
            if (tag == "anh-dau") return "Ảnh đầu tiên";
            if (tag == "chan-dung") return "Chân dung";
            if (tag.StartsWith("len-", StringComparison.Ordinal) && int.TryParse(tag.Substring(4), out int stage))
                return "Lên " + ((EvolutionStage)Math.Max(0, Math.Min(4, stage)));
            if (tag.StartsWith("sinh-nhat-", StringComparison.Ordinal) && int.TryParse(tag.Substring(10), out int days))
                return "Sinh nhật " + days + " ngày";
            if (tag.StartsWith("than-", StringComparison.Ordinal) && int.TryParse(tag.Substring(5), out int level))
                return "Thân hơn: " + BondRules.Title(level);
            return "Ảnh chụp";
        }

        public void Dispose()
        {
            foreach (IDisposable s in _subs) s.Dispose();
            _subs.Clear();
        }
    }
}
