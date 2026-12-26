using PawAI.Economy;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Pet;

namespace PawAI.App
{
    /// <summary>
    /// Hướng dẫn người mới (Phase 18): lần đầu vào vườn thì bắt đầu (hoặc làm tiếp bước đang dở), lớp chỉ tay nằm trên HUD.
    /// Mở quầy hàng / hòm thư / sổ tay thì báo cho hướng dẫn; xong cả hướng dẫn thì cộng Coin quà chào mừng.
    /// </summary>
    public static partial class SceneFlow
    {
        private static TutorialView _tutorialView;
        private static bool _tutorialHooked;

        /// <summary>Người mới chưa có mẫu mèo: mở màn chọn, chọn xong thì vào hướng dẫn (trứng của đúng bé đó nở). false = không phải chọn.</summary>
        internal static bool PickStarter()
        {
            if (_services == null || Garden == null || !_services.Get<PetService>().IsChoosing) return false;
            return Garden.PickCat("Chọn bé mèo của bạn", "Bộ lông, màu mắt và dáng tai theo bé cả đời.\nBạn thích bé nào nhất?", StartTutorial);
        }

        private static void StartTutorial()
        {
            if (_services == null || !_services.TryGet(out TutorialService tut)) return;
            if (!_tutorialHooked)
            {
                _tutorialHooked = true;
                tut.Completed += OnTutorialDone;
            }
            if (_tutorialView == null)
                _tutorialView = TutorialView.Create(tut, Garden, _hud, _services.Get<PetService>(), () => Garden != null && !InFight);
            tut.Start();
        }

        /// <summary>Báo hướng dẫn: người chơi vừa làm 1 việc (mở quầy hàng, hòm thư, sổ tay...).</summary>
        private static void TutorialDid(TutorialSignal s)
        {
            if (_services != null && _services.TryGet(out TutorialService tut)) tut.Signal(s);
        }

        /// <summary>Cài đặt ▸ Xem lại hướng dẫn: học lại từ đầu (mẹo lẻ cũng hiện lại).</summary>
        private static void RestartTutorial()
        {
            if (_services.TryGet(out TipService tips)) tips.Restart();
            if (_services.TryGet(out TutorialService tut))
            {
                tut.Restart();
                StartTutorial();
            }
        }

        private static void OnTutorialDone(int reward)
        {
            if (reward > 0 && _services.TryGet(out EconomyService economy))
            {
                economy.Add(reward, "quà hướng dẫn");
                if (_services.TryGet(out GrowthService growth)) growth.TutorialDone();   // +1 giờ lớn (Phase 23)
                GardenUi.Toast("+" + reward + " Coin · +1 giờ lớn · quà chào mừng bạn tới PawAI!", 3.5f);
            }
            else GardenUi.Toast("Xem lại hướng dẫn ở Cài đặt bất cứ lúc nào nhé", 2.5f);
        }
    }
}
