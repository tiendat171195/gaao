using PawFit.Core.Unity;
using PawFit.Pet;
using PawFit.Pet.View;
using UnityEngine;

namespace PawFit.Battle.View
{
    /// <summary>
    /// 2 chân trước của bé ở dưới màn khi nhìn bằng mắt bé (Phase 17): màu lông + màu bàn chân theo DNA, gắn vào camera.
    /// Đi thì 2 chân bước so le theo nhịp, đánh hơi thì bới đất lia lịa, vui thì giơ cả 2 chân lên, đứng yên thì thở nhè nhẹ.
    /// </summary>
    public sealed class WalkPaws : MonoBehaviour
    {
        private Transform _left, _right;
        private float _t, _cheer;
        private bool _visible = true;

        public static WalkPaws Create(Transform camera, PetDna dna)
        {
            var go = new GameObject("PetPaws");
            go.transform.SetParent(camera, false);
            var p = go.AddComponent<WalkPaws>();
            Color fur = dna != null ? DnaVisuals.Fur(dna) : new Color(0.9f, 0.8f, 0.7f);
            Color paw = dna != null ? DnaVisuals.Points(dna) : new Color(0.7f, 0.6f, 0.5f);
            if (dna != null && dna.Species != (int)Species.Cat)   // Phase 19: loài khác mèo lấy đúng màu của model theo loài (bản vẽ)
            {
                SpeciesBlueprint bp = BlueprintBuilder.For(dna, EvolutionStage.Adult, AdultForm.None);
                bool bird = bp.Plan == BodyPlan.Flyer || bp.Plan == BodyPlan.GroundBird;
                fur = Prim.Hex(bp.Color(bird ? ColorSlot.Beak : ColorSlot.Main));   // chim: chân vàng như chân thật
                paw = Prim.Hex(bp.Color(bird ? ColorSlot.Claw : dna.PawsDark >= 2 ? ColorSlot.Dark : dna.PawsDark == 1 ? ColorSlot.Second : ColorSlot.Main));
            }
            p._left = p.BuildPaw("PawL", fur, paw, -1f);
            p._right = p.BuildPaw("PawR", fur, paw, 1f);
            return p;
        }

        private Transform BuildPaw(string name, Color fur, Color paw, float side)
        {
            Transform t = Prim.Group(transform, name, new Vector3(0.12f * side, -0.22f, 0.36f));
            t.localRotation = Quaternion.Euler(-28f, 4f * side, 0f);
            // cẳng chân chạy từ dưới mép màn ra, bàn chân tròn ở đầu, 3 ngón nhô lên
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0f, -0.02f, -0.08f), new Vector3(0.085f, 0.075f, 0.24f), fur, smoothness: 0.05f);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0f, -0.01f, 0.05f), new Vector3(0.1f, 0.07f, 0.11f), paw, smoothness: 0.05f);
            for (int i = 0; i < 3; i++)
                Prim.Make(PrimitiveType.Sphere, t, new Vector3((i - 1) * 0.028f, 0.012f, 0.09f), new Vector3(0.034f, 0.03f, 0.036f), paw, smoothness: 0.05f);
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        public void SetVisible(bool on)
        {
            if (_visible == on) return;
            _visible = on;
            _left.gameObject.SetActive(on);
            _right.gameObject.SetActive(on);
        }

        /// <summary>Bé vui (gặp bạn, tìm thấy điểm mốc): giơ 2 chân lên 1 lúc.</summary>
        public void Cheer() => _cheer = 0.9f;

        /// <param name="phase">Nhịp bước (radian) — chung với nhịp nhún của camera.</param>
        /// <param name="walk01">0 = đứng yên, 1 = đi nhanh nhất.</param>
        public void Tick(float phase, float walk01, bool sniffing, float dt)
        {
            _t += dt;
            _cheer = Mathf.Max(0f, _cheer - dt);
            float breathe = Mathf.Sin(_t * 2.2f) * 0.004f;
            for (int i = 0; i < 2; i++)
            {
                Transform t = i == 0 ? _left : _right;
                float side = i == 0 ? -1f : 1f, ph = phase + (i == 0 ? 0f : Mathf.PI);
                float lift = Mathf.Max(0f, Mathf.Cos(ph)) * 0.045f * walk01;
                float reach = Mathf.Sin(ph) * 0.06f * walk01;
                if (sniffing)   // bới đất: 2 chân thay nhau cào nhanh
                {
                    float dig = Mathf.Sin(_t * 18f + i * Mathf.PI);
                    lift = Mathf.Max(0f, dig) * 0.05f;
                    reach = dig * 0.035f + 0.03f;
                }
                float up = _cheer > 0f ? Mathf.Sin(Mathf.Clamp01(_cheer / 0.9f) * Mathf.PI) * 0.12f : 0f;
                t.localPosition = new Vector3(0.12f * side, -0.22f + lift + breathe + up, 0.36f + reach);
                t.localRotation = Quaternion.Euler(-28f - up * 160f, 4f * side, -up * 90f * side);
            }
        }
    }
}
