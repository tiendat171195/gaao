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
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;

namespace GardenShot
{
    /// <summary>
    /// Quay 1 kịch bản pháo hoa / đèn trời (2/1): ShowRunner, ShowDirector, ShowPlaces, ToyShowView, GardenCamera là mã thật của game; bé là lưới Cat_Teen ở các dáng
    /// do CreatureMotion thật của game tạo ra (Tools/PetPreview, khoá "clip"), còn việc chạy tới chỗ / chọn dáng mô phỏng lại GardenHabits.Show cho gọn.
    ///   ... GardenShot.dll model ra -show -tex=ảnh -clips=thư mục -play=kịch bản,giờ,từ giây,tới giây,hình/giây [-tap=giây,giây...] [-pet=x,z]
    /// </summary>
    internal sealed class ShowPlay
    {
        private sealed class Clip
        {
            public readonly List<Mesh> Frames = new List<Mesh>();
        }

        private static readonly Dictionary<string, Clip> Clips = new Dictionary<string, Clip>();

        public static string Dir;

        private static Clip Load(string name)
        {
            if (Clips.TryGetValue(name, out Clip c)) return c;
            c = new Clip();
            using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.Combine(Dir, name + ".clip"))));
            int nv = r.ReadInt32(), nt = r.ReadInt32(), nf = r.ReadInt32();
            var uv = new List<Vector2>();
            for (int i = 0; i < nv; i++) uv.Add(new Vector2(r.ReadSingle(), r.ReadSingle()));
            var tri = new List<int>();
            for (int i = 0; i < nt; i++) tri.Add(r.ReadInt32());
            for (int f = 0; f < nf; f++)
            {
                var m = new Mesh { name = name + f };
                for (int i = 0; i < nv; i++)
                {
                    m.Verts.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                    m.Normals.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                }
                m.Uv0.AddRange(uv);
                m.Subs.Add(tri);
                c.Frames.Add(m);
            }
            return Clips[name] = c;
        }

        private readonly GameObject _root;
        private readonly MeshFilter _mesh;
        private readonly ShowPlaces _places;
        private readonly ShowRunner _run;
        private readonly ToyShowView _show;
        private readonly NVec2 _from;
        private readonly int _bush;
        private Vector3 _spot;
        private int _act, _bangs, _lap;
        private float _clock, _once, _speed;
        private string _clip = "stand", _shot;

        public readonly ShowDirector Director;
        public readonly float Tall;

        public Transform Pet => _root.transform;

        public bool Over => _run.Over;

        public string Beat => _run.Index + ":" + _run.Acting.Go + "/" + _run.Cam + (Director.Auto ? "" : "*" + Director.Now);

        public ShowPlay(Transform parent, ShowScript script, ToyShowView show, Material fur, GardenLayout layout, GardenScenery scenery, Vector3 start)
        {
            _root = new GameObject("Actor");
            _root.transform.SetParent(parent, false);
            _root.transform.position = start;
            var body = new GameObject("Body");
            body.transform.SetParent(_root.transform, false);
            _mesh = body.AddComponent<MeshFilter>();
            body.AddComponent<MeshRenderer>().sharedMaterial = fur;
            _mesh.sharedMesh = Load("stand").Frames[0];
            Tall = _mesh.sharedMesh.Verts.Max(v => v.y);
            _show = show;
            _places = new ShowPlaces(layout, scenery.Trees, scenery.HideBushes);
            _from = start.ToGround();
            _bush = _places.NearestBush(_from);
            _run = new ShowRunner(script);
            Director = new ShowDirector(_places, GardenGround.Height);
            _spot = start;
        }

        private Vector3 SpotOf(ShowBeat b, Vector3 pos) =>
            b.Go == ShowSpot.Lap ? ShowPlaces.Lap(_lap).ToGarden() : b.Go == ShowSpot.Stay ? pos
            : _places.At(b.Go, _from, Tall, Mathf.Max(1, _show.Bangs), _bush, _show.IsLantern, Lantern.ToGround()).ToGarden();

        private Vector3 Lantern => _show.IsLantern ? _show.LanternAt : _show.At;

        private Vector3 FaceTo(ShowBeat b, Vector3 pos, Camera cam)
        {
            Vector3 box = SkyStage.Spot.ToGarden(), off = pos - box;
            off.y = 0f;
            switch (b.Look)
            {
                case ShowLook.Box: return box;
                case ShowLook.Away: return pos + off.normalized * 3f;
                case ShowLook.You: return cam.transform.position;
                default: return _show.IsLantern ? Lantern : (SkyStage.Spot + SkyStage.Away * SkyStage.BurstAway).ToGarden();
            }
        }

        private static float Flat(Vector3 a, Vector3 b) => Mathf.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));

        private static string ClipOf(ShowAct a)
        {
            switch (a)
            {
                case ShowAct.Hop: case ShowAct.Leap: case ShowAct.Spin: return "hop";
                case ShowAct.PawWave: return "paw";
                case ShowAct.Sniff: case ShowAct.Scan: return "sniff";
                case ShowAct.Groom: return "groom";
                case ShowAct.Wiggle: return "wiggle";
                case ShowAct.ShakeOff: return "shake";
                case ShowAct.Stretch: return "stretch";
                default: return null;
            }
        }

        private void Once(string clip)
        {
            if (clip == null) return;
            _shot = clip;
            _once = 0f;
        }

        public void Step(float dt, Camera cam)
        {
            Vector3 pos = Pet.position;
            _run.Step(dt, _show.Bangs, _show.Finished, _act == _run.ActSerial && Flat(pos, _spot) < 0.32f);
            if (_run.Ready) _show.Light();
            ShowBeat b = _run.Acting;
            if (_act != _run.ActSerial)
            {
                _act = _run.ActSerial;
                _spot = SpotOf(b, pos);
                Once(ClipOf(b.Act));
            }
            else if (b.Go == ShowSpot.UnderLantern) _spot = SpotOf(b, pos);
            bool bang = _show.Bangs > _bangs && !_show.IsLantern;
            _bangs = _show.Bangs;
            bool moving = b.Go != ShowSpot.Stay && Flat(pos, _spot) > 0.25f && (b.Go == ShowSpot.Lap || b.Go == ShowSpot.UnderLantern || !_run.Arrived);
            if (b.Go == ShowSpot.Lap && !moving)
            {
                _spot = ShowPlaces.Lap(++_lap).ToGarden();
                moving = true;
            }
            bool run = b.Run || (_run.Index == 0 && Flat(pos, _spot) > 2.5f);
            _speed = Mathf.MoveTowards(_speed, moving ? run ? 3.4f * (b.Run ? b.Speed : 1.25f) : 1.6f : 0f, dt * 12f);
            Vector3 to = (moving ? _spot : FaceTo(b, pos, cam)) - pos;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) Pet.rotation = Quaternion.Slerp(Pet.rotation, Quaternion.LookRotation(to.normalized), 1f - Mathf.Exp(-(moving ? 9f : 5f) * dt));
            if (moving) Pet.position = GardenGround.Snap(pos + to.normalized * Mathf.Min(_speed * dt, to.magnitude));
            if (bang && !moving && (b.OnBang == ShowBang.Hop || b.OnBang == ShowBang.Cheer && _bangs % 2 == 1 || b.OnBang == ShowBang.Dance)) Once(b.OnBang == ShowBang.Dance && _bangs % 3 == 0 ? "paw" : "hop");

            _clock += dt;
            string want = moving ? _speed > 2.4f ? "run" : "walk"
                        : b.Pose == ShowPose.Sit ? "sit" : b.Pose == ShowPose.Crouch ? "crouch" : b.Pose == ShowPose.Cower ? "cower" : b.Pose == ShowPose.Belly ? "belly" : "stand";
            Mesh m;
            if (_shot != null && !moving)
            {
                List<Mesh> f = Load(_shot).Frames;
                int i = (int)((_once += dt) * 12f);
                if (i >= f.Count) _shot = null;
                m = f[Math.Min(i, f.Count - 1)];
            }
            else
            {
                if (want != _clip) { _clip = want; _clock = 0f; }
                List<Mesh> f = Load(want).Frames;
                m = f[(int)(_clock * 12f) % f.Count];
            }
            _mesh.sharedMesh = m;
        }

        public SkyPose Shot(float dt, Camera cam)
        {
            Vector3 pet = Pet.position, seat = _run.Arrived ? pet : _spot, to = _run.Arrived || Flat(pet, _spot) < 2.5f ? FaceTo(_run.Acting, seat, cam) - seat : _spot - pet;
            to.y = 0f;
            float face = _run.Acting.Look != ShowLook.You && to.sqrMagnitude > 0.04f ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : float.NaN;
            var f = new ShowFrame
            {
                Pet = pet.ToNumerics(), Goal = _spot.ToNumerics(), PetYaw = Mathf.Atan2(Pet.forward.x, Pet.forward.z) * Mathf.Rad2Deg, FaceYaw = face, PetTall = Tall,
                Lantern = Lantern.ToNumerics(), IsLantern = _show.IsLantern, T = _show.T, Aspect = cam.aspect,
            };
            return Director.Step(dt, _run.Cam, _run.CamSerial, f);
        }
    }

    public static partial class ShowPreview
    {
        private static void Play(string dir, string[] args)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            string[] p = args.First(a => a.StartsWith("-play=")).Substring(6).Split(',');
            ShowPlay.Dir = args.First(a => a.StartsWith("-clips=")).Substring(7);
            float[] taps = args.FirstOrDefault(a => a.StartsWith("-tap="))?.Substring(5).Split(',').Select(x => float.Parse(x, inv)).ToArray() ?? Array.Empty<float>();
            float[] at = args.FirstOrDefault(a => a.StartsWith("-pet="))?.Substring(5).Split(',').Select(x => float.Parse(x, inv)).ToArray() ?? new[] { 1.9f, -5.6f };
            ShowScript script = ShowScripts.Find(p[0]) ?? throw new ArgumentException("không có kịch bản " + p[0]);
            Hour(float.Parse(p[1], inv));
            float from = float.Parse(p[2], inv), to = float.Parse(p[3], inv);
            int fps = int.Parse(p[4]), sub = Mathf.Max(2, Mathf.CeilToInt(24f / fps));
            UnityEngine.Random.InitState(21);
            _cat.SetActive(false);
            Vector3 start = new NVec2(at[0], at[1]).ToGarden();
            ShopGood good = script.Goods[0];
            ToyShowView show = ToyShowView.Play(_root.transform, good, SkyStage.Spot.ToGarden(), ShowRulesRockets(good), args.FirstOrDefault(a => a.StartsWith("-wish="))?.Substring(6) ?? "", true);
            var play = new ShowPlay(_root.transform, script, show, _cat.GetComponentsInChildren<MeshRenderer>(true)[0].sharedMaterial, _layout, _built.Scenery, start);
            var ctl = _cam.gameObject.AddComponent<GardenCamera>();
            ctl.Init(_cam, play.Pet, _layout);
            for (int i = 0; i < 30; i++) Tick(1f / 30f);
            _day.Dusk = true;
            float last = 0f;
            ctl.PlayShot(t => { float dt = Mathf.Max(0f, t - last); last = t; return play.Shot(dt, _cam); }, float.MaxValue, true);
            int tap = 0;
            string beat = null;
            bool done = false;
            for (int f = 0; f / (float)fps < to; f++)
            {
                for (int k = 0; k < sub; k++)
                {
                    float t = (f + k / (float)sub) / fps;
                    if (tap < taps.Length && t >= taps[tap]) { Console.WriteLine(t.ToString("0.00", inv) + " chạm: " + play.Director.Tap()); tap++; }
                    play.Step(1f / (fps * sub), _cam);
                    if (show.Finished) _day.Dusk = false;
                    if (play.Over && !done) { done = true; ctl.FinishShot(); Console.WriteLine(t.ToString("0.00", inv) + " hết"); }
                    Tick(1f / (fps * sub));
                    if (play.Beat != beat) Console.WriteLine(t.ToString("0.00", inv) + " " + (beat = play.Beat) + " nổ " + show.Bangs);
                }
                Raster.ShadowAt = play.Pet.position;
                if (f / (float)fps >= from) Shoot(Path.Combine(dir, "f" + f.ToString("0000") + ".ppm"));
            }
            File.WriteAllLines(Path.Combine(dir, "lines.txt"), show.GetComponentsInChildren<TextMesh>(true).Select(t => t.text));
        }
    }
}
