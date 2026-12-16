using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bụi cây bé trốn được (16/12, Dat: "bụi cỏ thì bé có thể trốn vào đó + hiệu ứng nếu bé chui vào hoặc đi xuyên qua") — chỉ là hình:
    ///  * bé chui vào / lách qua bụi: lá rung mạnh (shader, _PawAIBush0/1), vài chiếc lá bật ra rơi lả tả, tiếng sột soạt;
    ///  * bé đang trốn trong bụi: thỉnh thoảng bụi khẽ rung (bé cựa quậy);
    ///  * bạn chạm vào bụi: bụi rung + sột soạt; bé đang trốn ở đó thì <see cref="Tapped"/> báo cho tập tính trốn tìm (bé bị tìm thấy, nhảy ra).
    /// </summary>
    public sealed class GardenBushes : MonoBehaviour
    {
        private const string Bush0 = "_PawAIBush0";
        private const string Bush1 = "_PawAIBush1";

        private GardenScenery _scenery;
        private Func<PetController> _pet;
        private Func<GardenLeaves> _leaves;
        private float[] _shake = Array.Empty<float>();
        private int _inside = -1;
        private bool _paused;

        /// <summary>Bạn chạm vào bụi số i.</summary>
        public Action<int> Tapped { get; set; }

        /// <summary>Bụi bé đang đứng trong (-1 = không).</summary>
        public int Inside => _inside;

        public IReadOnlyList<BushSpot> Spots => _scenery != null ? _scenery.HideBushes : (IReadOnlyList<BushSpot>)Array.Empty<BushSpot>();

        public bool Paused
        {
            get => _paused;
            set
            {
                _paused = value;
                if (value) Clear();
            }
        }

        public static GardenBushes Create(Transform parent, GardenScenery scenery, Func<PetController> pet, Func<GardenLeaves> leaves)
        {
            var go = new GameObject("GardenBushes");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<GardenBushes>();
            b._scenery = scenery;
            b._pet = pet;
            b._leaves = leaves;
            IReadOnlyList<BushSpot> spots = scenery != null ? scenery.HideBushes : null;
            int n = spots != null ? spots.Count : 0;
            b._shake = new float[n];
            for (int i = 0; i < n; i++)
            {
                BushSpot s = spots[i];
                var h = new GameObject("HideBush_" + i);
                h.transform.SetParent(go.transform, false);
                h.transform.position = new Vector3(s.Pos.X, s.Pos.Y + s.Radius * 0.6f, s.Pos.Z);
                var col = h.AddComponent<SphereCollider>();
                col.isTrigger = true;   // chỉ để chạm, bé lách xuyên qua được
                col.radius = s.Radius * 0.95f;
                int idx = i;
                h.AddComponent<TapHandle>().Tapped = () => b.OnTap(idx);
            }
            return b;
        }

        /// <summary>Lá bụi i rung (0..1), `leaves` chiếc lá bật ra, có tiếng sột soạt.</summary>
        public void Rustle(int i, float strength, int leaves, bool sound = true)
        {
            if (i < 0 || i >= _shake.Length) return;
            _shake[i] = Mathf.Max(_shake[i], Mathf.Clamp01(strength));
            BushSpot s = Spots[i];
            if (leaves > 0) _leaves?.Invoke()?.BurstAt(new Vector3(s.Pos.X, s.Pos.Y, s.Pos.Z), s.Radius * 0.8f, leaves);
            if (sound) Sfx.PlayVaried(SoundId.BushRustle, 0.25f + 0.3f * strength);
        }

        /// <summary>Bụi gần chỗ p nhất (trong `within` m), -1 = không có.</summary>
        public int Nearest(Vector3 p, float within)
        {
            int best = -1;
            float bd = within;
            IReadOnlyList<BushSpot> spots = Spots;
            for (int i = 0; i < spots.Count; i++)
            {
                float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(spots[i].Pos.X, spots[i].Pos.Z));
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        private void OnTap(int i)
        {
            Rustle(i, 0.8f, 2);
            Tapped?.Invoke(i);
        }

        private void Clear()
        {
            for (int i = 0; i < _shake.Length; i++) _shake[i] = 0f;
            Shader.SetGlobalVector(Bush0, Vector4.zero);
            Shader.SetGlobalVector(Bush1, Vector4.zero);
        }

        private void Update()
        {
            if (_paused || _shake.Length == 0) return;
            float dt = Time.deltaTime;
            IReadOnlyList<BushSpot> spots = Spots;
            PetController pc = _pet?.Invoke();
            int now = -1;
            if (pc != null)
            {
                Vector3 p = pc.transform.position;
                for (int i = 0; i < spots.Count; i++)
                    if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(spots[i].Pos.X, spots[i].Pos.Z)) < spots[i].Radius * 0.8f) { now = i; break; }
            }
            if (now != _inside)
            {
                if (now >= 0) Rustle(now, 1f, 4);            // chui vào: lá xô mạnh, bật lá
                if (_inside >= 0) Rustle(_inside, 0.7f, 2);  // lách ra
                _inside = now;
            }
            // lặng dần + 2 bụi rung mạnh nhất đưa cho shader
            int a = -1, b = -1;
            for (int i = 0; i < _shake.Length; i++)
            {
                _shake[i] = Mathf.MoveTowards(_shake[i], 0f, dt * 0.9f);
                if (_shake[i] <= 0.001f) continue;
                if (a < 0 || _shake[i] > _shake[a]) { b = a; a = i; }
                else if (b < 0 || _shake[i] > _shake[b]) b = i;
            }
            Shader.SetGlobalVector(Bush0, a >= 0 ? new Vector4(spots[a].Pos.X, spots[a].Pos.Y, spots[a].Pos.Z, _shake[a]) : Vector4.zero);
            Shader.SetGlobalVector(Bush1, b >= 0 ? new Vector4(spots[b].Pos.X, spots[b].Pos.Y, spots[b].Pos.Z, _shake[b]) : Vector4.zero);
        }

        private void OnDisable() => Clear();
    }
}
