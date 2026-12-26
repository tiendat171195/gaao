using System;
using PawAI.Core;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Phase 22 (G40) — chỉ là hình: bé tới chỗ lớp phản ứng chọn (ngồi chờ ở chòi ăn, ra trước mặt bạn, bỏ ra xa liếm lông...)
    /// thì làm dáng tương ứng (ngồi, liếm lông, ngửi, vẫy đuôi). Luật ở InstinctService + PetBrain (C# thuần).
    /// </summary>
    public sealed class GardenInstinct : MonoBehaviour
    {
        private Func<PetController> _pet;
        private PetBrain _brain;
        private InstinctChoice _posed;
        private float _again;

        private int _poseIndex;

        public static GardenInstinct Create(Transform parent, ServiceLocator s, Func<PetController> pet)
        {
            var go = new GameObject("GardenInstinct");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<GardenInstinct>();
            g._pet = pet;
            g._brain = s.TryGet(out PetBrain brain) ? brain : null;
            return g;
        }

        private void Update()
        {
            if (_brain == null) return;
            InstinctChoice c = _brain.Choice;
            if (!_brain.Lingering || c == null || !c.Pose.HasValue)
            {
                _posed = null;
                return;
            }
            _again -= Time.deltaTime;
            if (_posed == c && _again > 0f) return;
            PetController pc = _pet?.Invoke();
            if (pc == null) return;
            float seconds = Mathf.Clamp(c.Linger, 1.5f, 4f);
            if (pc.Avatar is SpeciesAvatar sa)
            {
                if (sa.EmotePlaying) return;   // bé đang "nói" nhu cầu (bụng sôi, thở dài...): diễn xong cử chỉ đó rồi mới làm dáng
                // nhiều dáng (trú mưa: ngồi, liếm lông, ngó quanh; chơi mưa: lăn, đào, vẫy đuôi...): đổi dáng mỗi lượt
                _poseIndex = _posed == c ? _poseIndex + 1 : 0;
                IdleAct pose = c.Poses != null && c.Poses.Length > 0 ? c.Poses[_poseIndex % c.Poses.Length] : c.Pose.Value;
                if (pose == IdleAct.RollOver) seconds = Mathf.Clamp(c.Linger, LoungeMove.Shortest, 5.4f);   // lăn ngửa cần đủ giờ lăn qua, lăn về
                sa.PlayIdle(pose, seconds);
            }
            _posed = c;
            _again = seconds + 0.3f;   // đứng lâu thì làm lại dáng (ngồi tiếp, liếm lông tiếp)
        }
    }
}
