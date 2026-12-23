using System;
using System.Collections.Generic;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Thỏ và nai con ghé vườn (23/12): đi đâu, lúc nào ăn, lúc nào chạy = <see cref="WildVisitors"/> (C# thuần, có test); ở đây đặt model đứng đúng
    /// mặt đất, đổi trạng thái thành góc khớp cho shader PawAI/Critter (cúi gặm, ngoảnh nhìn, bốn chân bước, thỏ chụm người bật nhảy).
    /// </summary>
    public sealed class GardenWildlife : MonoBehaviour
    {
        private readonly List<GardenCritter> _bodies = new List<GardenCritter>();
        private WildVisitors _life;
        private Func<Vector3?> _pet;

        public WildVisitors Life => _life;

        public static GardenWildlife Create(Transform parent, GardenScenery scenery, Func<Vector3?> pet, int rabbits, int deer)
        {
            if (scenery == null || scenery.Terrain == null || scenery.Plan == null) return null;
            var go = new GameObject("Wildlife");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var w = go.AddComponent<GardenWildlife>();
            w._pet = pet;
            w._life = new WildVisitors(scenery.Terrain, scenery.Plan, rabbits, deer);
            foreach (WildAnimal a in w._life.Animals)
            {
                GardenCritter c = GardenCritter.Create(a.Kind == WildKind.Deer ? CritterRig.Deer : CritterRig.Rabbit, go.transform, a.Kind.ToString(), 0f, true);
                if (c == null)   // thiếu model / shader: vườn không có thú rừng
                {
                    Destroy(go);
                    return null;
                }
                c.Root.localScale = Vector3.one * a.Scale;
                c.Root.gameObject.SetActive(false);
                w._bodies.Add(c);
            }
            return w;
        }

        /// <param name="rain">0..1 mưa. Mưa / đêm / màn đấu: thú về rừng.</param>
        public void Step(float dt, float hour, float rain, float night, bool paused)
        {
            if (_life == null) return;
            if (!paused)
            {
                Vector3? pet = _pet != null ? _pet() : null;
                (int rabbits, int deer) = WildVisitors.Wanted(hour, rain, night);
                _life.Step(dt, pet.HasValue ? new NVec2(pet.Value.x, pet.Value.z) : (NVec2?)null, rabbits, deer);
            }
            for (int i = 0; i < _bodies.Count; i++)
            {
                WildAnimal a = _life.Animals[i];
                GardenCritter c = _bodies[i];
                bool show = !paused && a.State != WildAnimal.Mode.Gone;
                if (c.Root.gameObject.activeSelf != show) c.Root.gameObject.SetActive(show);
                if (show) Pose(c, a, Time.time + i * 3.7f);
            }
        }

        /// <summary>Trạng thái → dáng (bảng xem thử cũng gọi hàm này).</summary>
        public static void Pose(GardenCritter c, WildAnimal a, float t)
        {
            bool deer = a.Kind == WildKind.Deer;
            NVec2 f = a.Forward;
            float reach = deer ? 0.28f * a.Scale : 0.05f;
            float ground = GardenGround.Height(a.Pos.X, a.Pos.Y);
            float front = GardenGround.Height(a.Pos.X + f.X * reach, a.Pos.Y + f.Y * reach), back = GardenGround.Height(a.Pos.X - f.X * reach, a.Pos.Y - f.Y * reach);
            float slope = Mathf.Atan2(back - front, 2f * reach);   // dương = dốc xuống phía trước
            float chew = a.Graze > 0.6f ? Mathf.Sin(t * (deer ? 7f : 13f)) : 0f;
            if (deer)
            {
                float gait = a.Gait, k = a.Stride, bob = Mathf.Abs(Mathf.Sin(gait)) * 0.03f * k;
                c.Root.localPosition = new Vector3(a.Pos.X, Mathf.Min(ground, (front + back) * 0.5f) + bob * a.Scale, a.Pos.Y);
                c.Root.localRotation = Quaternion.Euler(0f, a.Heading * Mathf.Rad2Deg, 0f);
                c.Body.localRotation = Quaternion.Euler((slope + Mathf.Sin(gait * 2f) * 0.02f * k) * Mathf.Rad2Deg, 0f, 0f);
                // bước thường: sau trái, trước trái, sau phải, trước phải; chạy: hai chân trước rồi hai chân sau
                float run = Mathf.Clamp01((k - 0.6f) / 0.4f), amp = Mathf.Lerp(0.34f, 0.62f, run) * Mathf.Clamp01(k / 0.5f);
                float fl = gait + Mathf.Lerp(1.57f, 0f, run), fr = gait + Mathf.Lerp(4.71f, 0.5f, run), bl = gait + Mathf.Lerp(0f, 3.4f, run), br = gait + Mathf.Lerp(3.14f, 3.9f, run);
                c.Legs(new Vector4(Mathf.Sin(fl), Mathf.Sin(fr), Mathf.Sin(bl), Mathf.Sin(br)) * amp, new Vector4(Knee(fl), Knee(fr), Knee(bl) * 0.75f, Knee(br) * 0.75f) * (amp * 1.5f));
                float down = a.Graze;
                c.Bend(1.72f * down + 0.02f * chew + 0.05f * Mathf.Sin(gait * 2f) * k + 0.25f * run, -0.5f * down + 0.05f * chew, 0f, a.Look * (1f - 0.6f * down));
                return;
            }
            c.Root.localPosition = new Vector3(a.Pos.X, ground + a.Hop, a.Pos.Y);
            c.Root.localRotation = Quaternion.Euler(0f, a.Heading * Mathf.Rad2Deg, 0f);
            c.Body.localRotation = Quaternion.Euler((slope * 0.8f + a.Pitch) * Mathf.Rad2Deg, 0f, 0f);
            // chụm bốn chân: thân đổ về trước, cổ ngóc lại cho mặt nhìn thẳng; gặm cỏ: cúi mặt; tai cụp ra sau khi chạy, thỉnh thoảng giật
            float twitch = Mathf.Max(0f, Mathf.Sin(t * 1.9f) * Mathf.Sin(t * 0.73f) - 0.72f) * 1.4f * Mathf.Sin(t * 26f);
            float fast = Mathf.Clamp01(a.Speed / 2f);
            c.Bend(0.95f * a.Crouch, -0.72f * a.Crouch + 0.85f * a.Graze + 0.05f * chew, -0.35f * a.Crouch - 0.6f * fast + twitch, a.Look);
        }

        /// <summary>Ống chân chỉ gập lúc đưa chân ra trước (chân đang nhấc khỏi đất).</summary>
        private static float Knee(float phase) => Mathf.Max(0f, -Mathf.Cos(phase));

        private void OnDestroy()
        {
            foreach (GardenCritter c in _bodies) c.Destroy();
        }
    }
}
