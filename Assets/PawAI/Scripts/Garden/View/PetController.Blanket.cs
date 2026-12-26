using System.Collections.Generic;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Đắp chăn cho bé ốm lúc ngủ (27/12, Dat: "Đổi luôn cái chăn"; trước là khối hộp trong PetMoodFx): bé nằm hẳn xuống thì chăn rơi nhẹ, phủ theo dáng nằm,
    /// chừa đầu; bé trở mình thì chăn rủ lại; bé dậy thì chăn cất. Chỉ là hình: lượt chăm "đắp chăn" vẫn tính lúc bé đi ngủ (CareActionService).
    /// </summary>
    public sealed partial class PetController
    {
        /// <summary>Ngủ được bấy nhiêu giây (đã nằm xuống) mới đắp.</summary>
        private const float BlanketAfter = 1.6f;

        private const int FloorGrid = 11;
        private const float FloorSpan = 2.4f;

        private BlanketView _blanket;
        private float _blanketT, _blanketMeasureT;
        private readonly List<NVec3> _tailPts = new List<NVec3>();
        private readonly float[] _floorY = new float[FloorGrid * FloorGrid];

        /// <summary>Mỗi frame (sau UpdateTowel).</summary>
        private void UpdateBlanket(float dt)
        {
            bool asleep = _fx.SickInBed && _brain.Activity == PetActivity.Sleeping && !_bathHeld;
            _blanketT = asleep && _kneadT <= 0f && _agent.velocity.sqrMagnitude < 0.01f ? _blanketT + dt : 0f;
            if (!asleep)
            {
                if (_blanket != null) _blanket.Motion.TakeOff();
                return;
            }
            if (_blanketT < BlanketAfter) return;
            if (_blanket == null) _blanket = BlanketView.Create(transform.parent != null ? transform.parent : transform);
            BlanketMotion m = _blanket.Motion;
            if (m.Laid)
            {
                if (m.Settling && Time.time >= _blanketMeasureT) MeasureLying();
                return;
            }
            MeasureFloor();
            if (!MeasureLying()) return;
            var body = _avatar as SpeciesAvatar;
            Transform[] bones = body != null
                ? new[] { body.Bone(SpeciesBones.Chest), body.Bone("waist"), body.Bone(SpeciesBones.Body) }
                : new Transform[0];
            _blanket.Lay(transform, bones, Bedded);
        }

        private bool MeasureLying()
        {
            _blanketMeasureT = Time.time + 0.12f;
            CollectSkin();
            return _blanket.Motion.Body.Measure(_bodyPts, _tailPts, _headPts, FloorAt);
        }

        /// <summary>Nền quanh chỗ nằm (tọa độ của bé), đo 1 lần lúc đắp: cỏ dốc, phiến đá; trên đệm chòi = mặt đệm; trên ghế = mặt ghế, trước mép ghế thì hẫng, sau lưng là lưng tựa.</summary>
        private void MeasureFloor()
        {
            _onBench = _perched && _benchSeat.HasValue;
            if (Bedded) return;   // trên đệm / ghế: FloorAt tính thẳng
            for (int j = 0; j < FloorGrid; j++)
            for (int i = 0; i < FloorGrid; i++)
            {
                Vector3 w = transform.TransformPoint(new Vector3((i / (FloorGrid - 1f) - 0.5f) * FloorSpan, 0f, (j / (FloorGrid - 1f) - 0.5f) * FloorSpan));
                w = GardenGround.Rest(GardenGround.Terrain != null ? GardenGround.Snap(w) : w, 0.02f);
                _floorY[j * FloorGrid + i] = transform.InverseTransformPoint(w).y;
            }
        }

        private bool _onBench;

        /// <summary>Hình bé đang ở trên đệm chòi / ghế, không phải trên mặt đất.</summary>
        private bool Bedded => _perchWorld.sqrMagnitude > 0.0025f;

        private float FloorAt(float x, float z)
        {
            if (Bedded)
            {
                Vector3 c = transform.InverseTransformVector(_perchWorld);
                if (_onBench)
                {
                    float ahead = Vector3.Dot(transform.TransformPoint(new Vector3(x, 0f, z)) - _benchSeat.Value, _benchFront);
                    if (ahead > _benchEdge + 0.03f) return c.y - 0.35f / transform.lossyScale.y;
                    if (ahead < _benchBack - 0.02f) return c.y + 0.4f / transform.lossyScale.y;
                }
                return c.y;
            }
            float fx = Mathf.Clamp((x / FloorSpan + 0.5f) * (FloorGrid - 1), 0f, FloorGrid - 1.001f), fz = Mathf.Clamp((z / FloorSpan + 0.5f) * (FloorGrid - 1), 0f, FloorGrid - 1.001f);
            int i = (int)fx, j = (int)fz, k = j * FloorGrid + i;
            return Mathf.Lerp(Mathf.Lerp(_floorY[k], _floorY[k + 1], fx - i), Mathf.Lerp(_floorY[k + FloorGrid], _floorY[k + FloorGrid + 1], fx - i), fz - j);
        }
    }
}
