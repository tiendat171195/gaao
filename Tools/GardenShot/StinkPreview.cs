using System;
using System.Globalization;
using System.Reflection;
using PawAI.Core.Unity;
using PawAI.Pet.View;
using UnityEngine;

namespace GardenShot
{
    /// <summary>
    /// Bé dơ giữa vườn: chạy đúng mã <see cref="PetNeedFx"/> rồi để Raster vẽ. `-stink=` cao tới đỉnh đầu (m), giây, tốc độ đi (m/giây, đi theo hướng mặt), giây chạy trước.
    /// Nhiều cảnh trong 1 lần chạy thì khói chạy tiếp từ cảnh trước: để 1/15 giây mỗi cảnh là quay được phim.
    /// `-rumble=` thêm nét sóng bụng sôi ở giây đó (trước lúc chụp).
    /// </summary>
    public class StinkPreview : DispatchProxy
    {
        private Transform _pet;
        private float _tall;

        protected override object Invoke(MethodInfo m, object[] args)
        {
            switch (m.Name)
            {
                case "get_HeadTop": return _pet.position + Vector3.up * _tall + _pet.forward * (_tall * 0.35f);
                case "get_MouthPosition": return _pet.position + Vector3.up * (_tall * 0.6f) + _pet.forward * (_tall * 0.55f);
            }
            return m.ReturnType.IsValueType && m.ReturnType != typeof(void) ? Activator.CreateInstance(m.ReturnType) : null;
        }

        private static PetNeedFx _fx;
        private static bool _ran;

        /// <summary>Raster không tô ActorModel: gắn lưới mèo thật, nhuộm tím như bé trong ảnh báo lỗi.</summary>
        private static void Body(Transform pet, float tall)
        {
            GameObject cat = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Pets/Species/Cat_Teen"));
            cat.transform.SetParent(pet, false);
            cat.transform.localScale = Vector3.one * tall;
            var fur = new Material(Shader.Find("PawAI/Model")) { color = new Color(0.62f, 0.42f, 0.66f) };
            fur.SetTexture("_BaseMap", Resources.Load<Texture2D>("ModelTextures/Cat_Teen_Albedo"));
            foreach (MeshRenderer r in cat.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = fur;
        }

        /// <summary>Chạy xong thì bé đứng đúng chỗ cũ, khói đang ở giây cuối.</summary>
        public static void Run(Transform pet, string stink, string rumble)
        {
            float[] v = Array.ConvertAll(stink.Split(','), s => float.Parse(s, CultureInfo.InvariantCulture));
            float seconds = v.Length > 1 ? v[1] : 4f, speed = v.Length > 2 ? v[2] : 0f, belly = rumble != null ? float.Parse(rumble, CultureInfo.InvariantCulture) : -1f;
            if (_fx == null)
            {
                IPetAvatar av = Create<IPetAvatar, StinkPreview>();
                var me = (StinkPreview)(object)av;
                me._pet = pet;
                me._tall = v[0];
                Body(pet, v[0]);
                _fx = pet.gameObject.AddComponent<PetNeedFx>();
                _fx.Init(av);
                _fx.SetLasting(false, true, false);
            }
            float ahead = _ran || v.Length < 4 ? 0f : v[3];
            _ran = true;
            Vector3 home = pet.position;
            const float dt = 1f / 60f;
            int n = Mathf.RoundToInt((seconds + ahead) / dt);
            for (int i = n - 1; i >= 0; i--)
            {
                pet.position = home - pet.forward * (speed * i * dt);
                Time.deltaTime = dt;
                Time.time += dt;
                if (belly >= 0f && i == Mathf.RoundToInt(belly / dt)) _fx.Rumble();
                _fx.Tick();
                foreach (GameObject g in GameObject.Roots)
                    if (g.name == "PetNeedFx") foreach (GlowFx soft in g.GetComponentsInChildren<GlowFx>(true)) soft.Tick();
            }
            pet.position = home;
        }
    }
}
