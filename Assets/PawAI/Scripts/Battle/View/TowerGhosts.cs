using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Bóng mờ của bé trên sân tháp (GDD G63): chụp lưới bé đang cử động (BakeMesh) rồi vẽ cộng sáng bằng shader PawAI/Ghost, mờ dần —
    /// vệt người lúc lướt né, 3 bóng tách ra lúc né chuẩn, thân loé vàng lúc đỡ, loé trắng lúc trúng đòn mạnh.
    /// Lưới + vật thể dùng lại xoay vòng (tối đa <see cref="Max"/>), máy yếu thì không dựng.
    /// </summary>
    internal sealed class TowerGhosts : MonoBehaviour
    {
        public const int Max = 10;

        private sealed class Ghost
        {
            public GameObject Go;
            public Mesh Mesh;
            public MeshFilter Filter;
            public MeshRenderer View;
            public Color Color;
            public Vector3 Drift;
            public float Age, Life, Grow;
            public bool On;
        }

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private readonly List<Ghost> _all = new List<Ghost>();
        private readonly List<SkinnedMeshRenderer> _skins = new List<SkinnedMeshRenderer>();
        private MaterialPropertyBlock _block;
        private Material _mat;

        public static TowerGhosts Create(Transform parent, float floorY)
        {
            Shader sh = Shader.Find("PawAI/Ghost");
            if (sh == null || !sh.isSupported || TowerMats.LowEnd) return null;
            var go = new GameObject("Ghosts");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<TowerGhosts>();
            g._mat = new Material(sh) { name = "Tower_Ghost" };
            g._mat.SetFloat("_FloorY", floorY);
            g._block = new MaterialPropertyBlock();
            return g;
        }

        /// <summary>Chụp dáng hiện tại của `body`. shift = đặt lệch chỗ, drift = trôi (m/giây), grow = phình thêm bao nhiêu phần suốt đời.</summary>
        public void Stamp(Transform body, Color hdr, float life, Vector3 shift = default, Vector3 drift = default, float grow = 0f)
        {
            if (body == null || !body.gameObject.activeInHierarchy) return;
            body.GetComponentsInChildren(false, _skins);
            foreach (SkinnedMeshRenderer s in _skins)
            {
                if (!s.enabled || s.sharedMesh == null) continue;
                Ghost g = Free();
                s.BakeMesh(g.Mesh, true);   // đã nhân sẵn cỡ: đỉnh thế giới = vị trí + xoay × đỉnh
                if (g.Mesh.vertexCount == 0) continue;
                Transform t = s.transform;
                g.Go.transform.SetPositionAndRotation(t.position + shift, t.rotation);
                g.Go.transform.localScale = Vector3.one;
                g.Color = hdr;
                g.Drift = drift;
                g.Life = Mathf.Max(0.05f, life);
                g.Age = 0f;
                g.Grow = grow;
                g.On = true;
                g.Go.SetActive(true);
                Paint(g, 1f);
            }
            _skins.Clear();
        }

        private Ghost Free()
        {
            Ghost old = null;
            foreach (Ghost g in _all)
            {
                if (!g.On) return g;
                if (old == null || g.Age / g.Life > old.Age / old.Life) old = g;
            }
            if (_all.Count >= Max) return old;   // hết chỗ: lấy bóng sắp tan nhất
            var go = new GameObject("Ghost");
            go.transform.SetParent(transform, false);
            var n = new Ghost { Go = go, Mesh = new Mesh { name = "Ghost" }, Filter = go.AddComponent<MeshFilter>(), View = go.AddComponent<MeshRenderer>() };
            n.Mesh.MarkDynamic();
            n.Filter.sharedMesh = n.Mesh;
            n.View.sharedMaterial = _mat;
            n.View.shadowCastingMode = ShadowCastingMode.Off;
            n.View.receiveShadows = false;
            _all.Add(n);
            return n;
        }

        private void Paint(Ghost g, float k)
        {
            _block.SetVector(ColorId, new Vector4(g.Color.r * k, g.Color.g * k, g.Color.b * k, 1f));
            g.View.SetPropertyBlock(_block);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            foreach (Ghost g in _all)
            {
                if (!g.On) continue;
                g.Age += dt;
                float t = g.Age / g.Life;
                if (t >= 1f)
                {
                    g.On = false;
                    g.Go.SetActive(false);
                    continue;
                }
                g.Go.transform.position += g.Drift * dt;
                g.Go.transform.localScale = Vector3.one * (1f + g.Grow * t);
                Paint(g, (1f - t) * (1f - t));
            }
        }

        private void OnDestroy()
        {
            foreach (Ghost g in _all)
                if (g.Mesh != null) Destroy(g.Mesh);
            if (_mat != null) Destroy(_mat);
        }
    }
}
