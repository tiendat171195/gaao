using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using NVec2 = System.Numerics.Vector2;

namespace GardenShot
{
    /// <summary>
    /// Quay phim pháo hoa / đèn trời ngoài Unity (26/12): vườn thật (GardenBuilder...), mã thật của màn diễn, tô bằng <see cref="Raster"/>.
    ///   ... GardenShot.dll model ra -show -tex=ảnh -clips=dáng bé -play=mã kịch bản,giờ,từ,tới,hình/giây [-tap=giây,giây]   (ShowPlay.cs)
    ///   ... GardenShot.dll model ra -show -tex=ảnh -look=x,z,yaw,pitch,cao,lùi,fov@giờ  soi góc máy
    /// </summary>
    public static partial class ShowPreview
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static Camera _cam;
        private static GameObject _root;
        private static ColorAdjustments _color;
        private static GardenBuildResult _built;
        private static GardenLayout _layout;
        private static DayCycle _cycle;
        private static DayNightView _day;
        private static GameObject _cat;
        private static int _w = 360, _h = 640;

        public static int Run(string[] args)
        {
            Raster.TexDir = args.First(a => a.StartsWith("-tex=")).Substring(5);
            string size = args.FirstOrDefault(a => a.StartsWith("-size="));
            if (size != null) { _w = int.Parse(size.Substring(6).Split('x')[0]); _h = int.Parse(size.Substring(6).Split('x')[1]); }
            Directory.CreateDirectory(args[1]);
            Build();
            foreach (string a in args.Where(x => x.StartsWith("-look=")))
            {
                string[] p = a.Substring(6).Split('@');
                float[] v = p[0].Split(',').Select(x => float.Parse(x, Inv)).ToArray();
                Hour(float.Parse(p[1], Inv));
                Quaternion yaw = Quaternion.Euler(0f, v[2], 0f);
                Vector3 at = new NVec2(v[0], v[1]).ToGarden();
                _cam.transform.position = at - yaw * Vector3.forward * v[5] + Vector3.up * v[4];
                _cam.transform.rotation = Quaternion.Euler(v[3], v[2], 0f);
                _cam.fieldOfView = v[6];
                _cat.transform.position = GardenGround.Snap(at + yaw * new Vector3(0.7f, 0f, -1.2f));
                Shoot(Path.Combine(args[1], "look_" + p[0].Replace(',', '_') + "_" + p[1] + ".ppm"));
            }
            string gift = args.FirstOrDefault(a => a.StartsWith("-giftopen="));
            if (gift != null) Gift(args[1], gift.Substring(10).Split(',').Select(x => float.Parse(x, Inv)).ToArray());
            if (args.Any(a => a.StartsWith("-play="))) Play(args[1], args);
            string film = args.FirstOrDefault(a => a.StartsWith("-film="));
            if (film != null) Film(args[1], film.Substring(6).Split(','), args.FirstOrDefault(a => a.StartsWith("-wish="))?.Substring(6) ?? "");
            return 0;
        }

        /// <summary>-film=món,giờ,từ giây,tới giây,hình/giây: chạy màn diễn + máy quay thật (GardenCamera) từ giây 0, ghi các hình trong khoảng.</summary>
        private static void Film(string dir, string[] p, string wish)
        {
            var good = (ShopGood)Enum.Parse(typeof(ShopGood), p[0]);
            float from = float.Parse(p[2], Inv), to = float.Parse(p[3], Inv);
            int fps = int.Parse(p[4]);
            Hour(float.Parse(p[1], Inv));
            UnityEngine.Random.InitState(21);
            Vector3 start = new NVec2(1.6f, -1.2f).ToGarden(), sit = (good == ShopGood.SkyLantern ? SkyStage.LanternPetSpot : SkyStage.PetSpot).ToGarden();
            _cat.transform.position = start;
            var ctl = _cam.gameObject.AddComponent<GardenCamera>();
            ctl.Init(_cam, _cat.transform, _layout);
            for (int i = 0; i < 30; i++) Tick(1f / 30f);
            ToyShowView show = ToyShowView.Play(_root.transform, good, SkyStage.Spot.ToGarden(), ShowRulesRockets(good), wish);
            _day.Dusk = true;
            float ground = GardenGround.Height(show.At.x, show.At.z);
            if (good == ShopGood.SkyLantern) ctl.PlayShot(t => SkyStage.LanternShot(t, ground, _cam.aspect), show.Seconds + 1.2f);
            else ctl.PlayShot(_ => SkyStage.Fireworks(ground, _cam.aspect), show.Seconds);
            int most = 0, sub = 3;
            MeshFilter fx = show.GetComponentsInChildren<MeshFilter>(true).First(f => f.gameObject.name == "GlowFx");
            for (int f = 0; f / (float)fps < to; f++)
            {
                for (int k = 0; k < sub; k++)
                {
                    float t = (f + k / (float)sub) / fps, u = Mathf.Clamp01((t - 0.3f) / 1.3f);
                    Vector3 was = _cat.transform.position;
                    _cat.transform.position = GardenGround.Snap(Vector3.Lerp(start, sit, u));
                    Vector3 face = u < 1f ? _cat.transform.position - was : show.LookAt - _cat.transform.position;
                    face.y = 0f;
                    if (face.sqrMagnitude > 1e-6f) _cat.transform.rotation = Quaternion.Slerp(_cat.transform.rotation, Quaternion.LookRotation(face.normalized), 0.25f);
                    if (show.Finished) _day.Dusk = false;
                    Tick(1f / (fps * sub));
                    if (fx != null && fx.sharedMesh != null) most = Math.Max(most, fx.sharedMesh.Verts.Count);
                }
                if (f / (float)fps >= from) Shoot(Path.Combine(dir, "f" + f.ToString("0000") + ".ppm"));
            }
            File.WriteAllLines(Path.Combine(dir, "lines.txt"), show.GetComponentsInChildren<TextMesh>(true).Select(t => t.text));   // raster_tex.py viết sẵn các dòng này
            Console.WriteLine(good + ": dài " + show.Seconds.ToString("0.0") + " giây, đông nhất " + most + " đỉnh hạt sáng trong 1 hình");
        }

        /// <summary>-giftopen=cách,nghiêng,từ giây,tới giây,hình/giây: chạm mở hộp quà bằng mã thật (GiftBoxView), giây 0 = lúc chạm.</summary>
        private static void Gift(string dir, float[] v)
        {
            Hour(10f);
            _cat.transform.position = new NVec2(0.45f, -0.75f).ToGarden();
            _cat.transform.rotation = Quaternion.Euler(0f, 130f, 0f);
            Vector3 at = GiftBoxView.Spot.ToGarden() + new Vector3(0.22f, 0.3f, 0f);
            _cam.transform.rotation = Quaternion.Euler(v[1], 0f, 0f);
            _cam.transform.position = at - _cam.transform.forward * v[0];
            Raster.ShadowAt = at;
            UnityEngine.Random.InitState(5);
            GiftBoxView box = GiftBoxView.Create(_root.transform, () => { });
            for (int i = 0; i < 48; i++) Tick(1f / 30f);
            int fps = (int)v[4], sub = 4;
            for (int f = (int)(v[2] * fps); f <= v[3] * fps; f++)
            {
                if (f == 0) box.Open();
                Shoot(Path.Combine(dir, "g" + (f + 100).ToString("000") + ".ppm"));
                for (int k = 0; k < sub; k++) Tick(1f / (fps * sub));
            }
        }

        private static int ShowRulesRockets(ShopGood g) => PawAI.Economy.ShowRules.RocketsOf(g);

        private static void Build()
        {
            _layout = GardenLayout.CreateDefault();
            _root = new GameObject("Garden");
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadowStrength = 0.7f;
            Screen.Set(_w * 3, _h * 3);
            _cam = new GameObject("Main Camera").AddComponent<Camera>();
            _cam.fieldOfView = 40f;
            Camera.main = _cam;
            _built = GardenBuilder.Build(_layout, _root.transform);
            RenderSettings.fog = true;
            RenderSettings.fogStartDistance = 32f;
            RenderSettings.fogEndDistance = 210f;
            _cam.farClipPlane = 420f;
            _cycle = new DayCycle(() => DateTime.Now) { DebugHour = 12f };
            _color = new ColorAdjustments();
            _day = _root.AddComponent<DayNightView>();
            _day.Init(_cycle, sun, _cam, _color, _layout, _built, () => null);
            foreach (DecorKind d in new[] { DecorKind.Bench, DecorKind.FlowerArch }) DecorBuilder.Build(d, _built.Obstacles);
            var weather = new GameObject("Weather").AddComponent<WeatherView>();
            weather.Now = new WeatherNow { Day = WeatherKind.Sunny, Cloud01 = 0.2f };
            GardenAtmosphere.Create(_root.transform, _built.Scenery, weather, _day, () => null);
            _cat = new GameObject("Cat");
            GameObject cat = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Pets/Species/Cat_Teen"));
            cat.transform.SetParent(_cat.transform, false);
            cat.transform.localScale = Vector3.one * 0.62f;
            var fur = new Material(Shader.Find("PawAI/Model"));
            fur.SetTexture("_BaseMap", Resources.Load<Texture2D>("ModelTextures/Cat_Teen_Albedo"));
            foreach (MeshRenderer r in cat.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = fur;
        }

        private static void Hour(float h)
        {
            _cycle.DebugHour = h;
            _day.Paused = true;
            _day.Paused = false;
            Tick(1f / 30f);
        }

        private static void Tick(float dt)
        {
            Time.deltaTime = dt;
            Time.time += dt;
            foreach (MonoBehaviour m in _root.GetComponentsInChildren<MonoBehaviour>(false)) if (m.enabled && !(m is GlowFx)) m.Tick();
            if (_cam.gameObject.GetComponent<GardenCamera>() is GardenCamera c) c.Tick();
            foreach (GlowFx g in _root.GetComponentsInChildren<GlowFx>(false)) g.Tick();   // LateUpdate: sau khi máy quay đứng đúng chỗ
        }

        private static void Shoot(string file)
        {
            var r = new Raster(_w, _h);
            r.Draw(_cam);
            byte[] px = r.Finish(0.35f, _color.saturation.value);
            using var f = File.Create(file);
            f.Write(System.Text.Encoding.ASCII.GetBytes("P6\n" + _w + " " + _h + "\n255\n"));
            f.Write(px);
        }
    }
}
