using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Cỏ của cảnh đi dạo dựng dần quanh camera (23/12). Cả bản đồ là ~3 triệu đỉnh lá, dựng hết một lần thì tốn hơn 100 MB mà mỗi lúc chỉ thấy vài khúc.
    /// Khúc nào sắp tới gần thì dựng lá ở luồng phụ (dùng lại chỗ chứa), xong thì đưa lên máy, mỗi khung hình tối đa 1 lưới; đi qua rồi thì huỷ.
    /// Lúc màn còn phủ (vào cảnh) thì <see cref="Fill"/> dựng xong hết các khúc quanh bé ngay.
    /// </summary>
    internal sealed class WalkGrassView
    {
        private const float Ahead = 9f, Behind = 16f;   // dựng sớm hơn chừng này trước khi thấy; bỏ khi đã xa thêm chừng này (m)
        private const int MaxJobs = 3;

        private sealed class Cell
        {
            public WalkGrassPatch Patch;
            public Vector2 Center;
            public GameObject Near, Far;
            public bool NearAsked, FarAsked;
            public float Distance;
        }

        private sealed class Job
        {
            public Cell Cell;
            public bool Near;
            public BladeMesh Mesh;
            public Task Run;
        }

        private readonly Transform _root;
        private readonly float _nearMax, _farMax;
        private readonly List<Cell> _cells = new List<Cell>();
        private readonly List<Job> _jobs = new List<Job>();
        private readonly Stack<BladeMesh> _spare = new Stack<BladeMesh>();
        private float _wait;
        private bool _failed;

        /// <summary>Số khúc đang có lưới (để đo).</summary>
        public int Built { get; private set; }

        public WalkGrassView(Transform root, List<WalkGrassPatch> patches, float nearMax, float farMax)
        {
            _root = root;
            _nearMax = nearMax;
            _farMax = farMax;
            foreach (WalkGrassPatch p in patches)
                if (p.Count > 0) _cells.Add(new Cell { Patch = p, Center = new Vector2(p.Center.X, p.Center.Y) });
        }

        private BladeMesh Take() => _spare.Count > 0 ? _spare.Pop() : new BladeMesh("WalkGrass");

        private void Return(BladeMesh m)
        {
            m.Clear();
            if (_spare.Count < 8) _spare.Push(m);
        }

        private void Measure(Vector3 eye)
        {
            var e = new Vector2(eye.x, eye.z);
            foreach (Cell c in _cells) c.Distance = Vector2.Distance(e, c.Center);
        }

        /// <summary>Dựng ngay mọi khúc cần quanh `eye` (toạ độ trong cảnh). Chỉ gọi lúc màn còn phủ.</summary>
        public void Fill(Vector3 eye)
        {
            Measure(eye);
            var ask = new List<Job>();
            foreach (Cell c in _cells)
            {
                if (c.Distance < _nearMax + Ahead && c.Near == null && !c.NearAsked) ask.Add(new Job { Cell = c, Near = true });
                if (c.Distance < _farMax + Ahead && c.Far == null && !c.FarAsked) ask.Add(new Job { Cell = c });
            }
            const int Batch = 16;   // từng mẻ, để chỗ chứa tạm không phình
            for (int from = 0; from < ask.Count; from += Batch)
            {
                int n = Mathf.Min(Batch, ask.Count - from), first = from;
                for (int i = 0; i < n; i++) ask[first + i].Mesh = Take();
                Parallel.For(0, n, i => ask[first + i].Cell.Patch.Grow(ask[first + i].Mesh, ask[first + i].Near));
                for (int i = 0; i < n; i++) Land(ask[first + i]);
            }
            Show();
        }

        /// <summary>Gọi mỗi khung hình: nhận lưới đã dựng xong, đặt việc cho các khúc sắp tới, bật tắt theo khoảng cách.</summary>
        public void Step(Vector3 eye, float dt)
        {
            for (int i = 0; i < _jobs.Count; i++)
            {
                Job j = _jobs[i];
                if (!j.Run.IsCompleted) continue;
                _jobs.RemoveAt(i);
                if (j.Run.IsFaulted)
                {
                    if (!_failed) Debug.LogError("[PawAI] Dựng cỏ đi dạo lỗi: " + j.Run.Exception);
                    _failed = true;   // khúc này đứng yên không có cỏ, không thử lại mãi
                }
                else Land(j);
                Show();
                break;   // mỗi khung hình 1 lưới
            }
            _wait -= dt;
            if (_wait > 0f) return;
            _wait = 0.2f;
            Measure(eye);
            foreach (Cell c in _cells)
            {
                if (c.Near != null && c.Distance > _nearMax + Behind) Drop(ref c.Near, ref c.NearAsked);
                if (c.Far != null && c.Distance > _farMax + Behind) Drop(ref c.Far, ref c.FarAsked);
            }
            while (_jobs.Count < MaxJobs && Next() is Job next)
            {
                next.Mesh = Take();
                if (next.Near) next.Cell.NearAsked = true;
                else next.Cell.FarAsked = true;
                next.Run = Task.Run(() => next.Cell.Patch.Grow(next.Mesh, next.Near));
                _jobs.Add(next);
            }
            Show();
        }

        /// <summary>Khúc gần nhất còn thiếu lưới (bản xa trước, nhẹ và thấy từ xa).</summary>
        private Job Next()
        {
            Job best = null;
            float at = float.MaxValue;
            foreach (Cell c in _cells)
            {
                if (!c.FarAsked && c.Distance < _farMax + Ahead && c.Distance - 8f < at)
                {
                    at = c.Distance - 8f;
                    best = new Job { Cell = c };
                }
                if (!c.NearAsked && c.Distance < _nearMax + Ahead && c.Distance < at)
                {
                    at = c.Distance;
                    best = new Job { Cell = c, Near = true };
                }
            }
            return best;
        }

        private void Land(Job j)
        {
            GameObject go = SceneryUnity.Spawn(j.Mesh, _root);
            Return(j.Mesh);
            if (j.Near)
            {
                j.Cell.Near = go;
                j.Cell.NearAsked = true;
            }
            else
            {
                j.Cell.Far = go;
                j.Cell.FarAsked = true;
            }
            if (go == null) return;   // khúc không có lá nào ở bản này
            go.SetActive(false);
            Built++;
        }

        private void Drop(ref GameObject go, ref bool asked)
        {
            Object.Destroy(go.GetComponent<MeshFilter>().sharedMesh);
            Object.Destroy(go);
            go = null;
            asked = false;
            Built--;
        }

        /// <summary>Gần thì bản đủ khóm, xa thì bản thưa; bản cần chưa kịp xong thì tạm dùng bản kia.</summary>
        private void Show()
        {
            foreach (Cell c in _cells)
            {
                bool near = c.Distance < _nearMax && c.Near != null || c.Distance < _farMax && c.Far == null && c.Near != null;
                bool far = !near && c.Distance < _farMax && c.Far != null;
                if (c.Near != null && c.Near.activeSelf != near) c.Near.SetActive(near);
                if (c.Far != null && c.Far.activeSelf != far) c.Far.SetActive(far);
            }
        }

        /// <summary>Số khúc trong tầm nhìn quanh `eye` mà chưa có lưới nào (để đo: bình thường luôn 0).</summary>
        public int Missing(Vector3 eye)
        {
            int n = 0;
            foreach (Cell c in _cells)
                if (Vector2.Distance(new Vector2(eye.x, eye.z), c.Center) < _farMax && !c.FarAsked && !c.NearAsked) n++;
            return n;
        }

        /// <summary>Huỷ hết lưới (rời cảnh). Việc dang dở ở luồng phụ tự xong rồi bỏ.</summary>
        public void Free()
        {
            foreach (Cell c in _cells)
            {
                if (c.Near != null) Drop(ref c.Near, ref c.NearAsked);
                if (c.Far != null) Drop(ref c.Far, ref c.FarAsked);
            }
            _jobs.Clear();
            _spare.Clear();
        }
    }
}
