using System;
using PawAI.Core;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>Vườn nhà bạn trông thế nào (App soạn).</summary>
    public sealed class VisitPlan
    {
        /// <summary>Đồ trang trí bạn có: bit thứ (int)DecorKind.</summary>
        public int Decor;

        /// <summary>Cổng nhà bạn đang mở không (mình được cho qua thì vào được dù cổng đóng).</summary>
        public bool GateOpen = true;

        /// <summary>Ghế gỗ + vòm hoa: vườn nào cũng có sẵn (16/12, 23/12).</summary>
        public bool HasDecor(DecorKind d) => d == DecorKind.Bench || (d == DecorKind.FlowerArch ? Features.FlowerArch : (Decor & (1 << (int)d)) != 0);
    }

    /// <summary>Buổi chơi ở nhà bạn (G103, G116): vườn chỉ cần biết máy quay nhìn đâu, chân bé mình ở đâu, và lúc nào dọn. Phần diễn nằm ở Walk.View.YardVisit.</summary>
    public abstract class VisitStage : MonoBehaviour
    {
        /// <summary>Máy quay đi theo điểm này.</summary>
        public abstract Transform Focus { get; }
        public abstract Vector3 MyFeet { get; }

        /// <summary>Sắp về nhà (gọi đúng 1 lần, trước khi dọn).</summary>
        public event Action Closing;

        public void Close()
        {
            Action done = Closing;
            Closing = null;
            done?.Invoke();
        }
    }
}
