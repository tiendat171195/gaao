using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Qua thăm nhà bạn (G103). Vườn nào cũng chung 1 khung cảnh nên nhà bạn = chính cảnh này, cất bé + đồ đạc của mình đi, bày đồ trang trí
    /// của bạn ra; ngày đêm, gió, hồ nước vẫn chạy. Về nhà thì bày lại đúng như cũ, không dựng lại vườn.
    /// </summary>
    public sealed partial class GardenScene
    {
        private readonly List<GameObject> _stowed = new List<GameObject>();
        private Transform _guestDecor;
        private Action _visitClosed;

        /// <summary>Đang ở nhà bạn (null = đang ở nhà mình).</summary>
        public VisitView Visit { get; private set; }

        /// <summary>Sang nhà bạn. `closed` gọi khi đã về (bấm Về nhà hoặc bị gọi về).</summary>
        public VisitView BeginVisit(VisitPlan plan, Action closed)
        {
            if (Visit != null || Pet == null || plan?.Mine == null || plan.Theirs == null) return null;
            SetPaused(true);
            if (_dayNight != null) _dayNight.Paused = false;   // nhà bạn cũng theo giờ thật: tối thì tối
            if (_bloom != null) _bloom.intensity.value = GardenBloom;
            Sfx.Ambience(true);
            if (_camCtl != null) _camCtl.enabled = true;

            Stow(Pet.gameObject);
            if (_toys != null) Stow(_toys.gameObject);
            if (_gift != null) Stow(_gift.gameObject);
            if (_book != null) Stow(_book.gameObject);
            if (_memorial != null) Stow(_memorial.gameObject);
            foreach (TreasureSpotView t in _treasures)
                if (t != null) Stow(t.gameObject);
            if (_farm != null) _farm.ShowCrops(false);
            if (_decor != null) _decor.ShowOnly(plan.HasDecor);
            _guestDecor = Prim.Group(transform, "GuestDecor");
            foreach (DecorKind d in new[] { DecorKind.Lanterns, DecorKind.Bench, DecorKind.Windmill, DecorKind.FlowerArch })
                if (plan.HasDecor(d) && (_decor == null || !_decor.ContainsKey(d))) DecorBuilder.Build(d, _guestDecor);

            _visitClosed = closed;
            Visit = VisitView.Create(transform, Camera, _camCtl, _s.Get<GardenConfig>(), plan, EndVisit);
            _camCtl.SetFollow(Visit.Focus);
            return Visit;
        }

        /// <summary>Về nhà (gọi lại nhiều lần cũng không sao).</summary>
        public void EndVisit()
        {
            if (Visit == null) return;
            Visit.Close();
            Destroy(Visit.gameObject);
            Visit = null;
            if (_guestDecor != null) Destroy(_guestDecor.gameObject);
            foreach (GameObject g in _stowed)
                if (g != null) g.SetActive(true);
            _stowed.Clear();
            if (_farm != null) _farm.ShowCrops(true);
            if (_decor != null) _decor.ShowOnly(null);
            _camCtl.SetFollow(Pet != null ? Pet.transform : _focus);
            SetPaused(false);
            Action done = _visitClosed;
            _visitClosed = null;
            done?.Invoke();
        }

        private void Stow(GameObject g)
        {
            if (!g.activeSelf) return;
            g.SetActive(false);
            _stowed.Add(g);
        }
    }
}
