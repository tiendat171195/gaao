using System.Collections.Generic;
using System.Threading.Tasks;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.Rendering;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;
using NVec4 = System.Numerics.Vector4;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bàn cờ ca-rô 2 bé vẽ trên đất vườn (G113): chép <see cref="BoardBed"/> ra lưới, dùng chung vật liệu mặt đất vườn nên ăn nắng, bóng, mưa như đất thật;
    /// cỏ trong khoảng đó rạp xuống (biến _PawAIBoard của shader cỏ); đất vụn văng ra theo nhát cào.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        private const float UploadGap = 0.04f;
        private static readonly int BoardId = Shader.PropertyToID("_PawAIBoard");

        private MeetBoard _for;
        private Task<BoardBed> _making;
        private BoardBed _bed;
        private Mesh _mesh;
        private MeshRenderer _r;
        private GlowFx _dust;
        private float _wait;
        private readonly List<Vector3> _pos = new List<Vector3>(), _nrm = new List<Vector3>();
        private readonly List<Color> _col = new List<Color>();
        private readonly List<Vector2> _uv = new List<Vector2>();
        private readonly List<Vector4> _ex = new List<Vector4>();

        public static BoardView Create(Transform parent)
        {
            var go = new GameObject("Board");
            go.transform.SetParent(parent, false);
            BoardView v = go.AddComponent<BoardView>();
            v._dust = GlowFx.Create(parent, 160);
            return v;
        }

        private void OnDestroy()
        {
            Shader.SetGlobalVector(BoardId, Vector4.zero);
            if (_mesh != null) Destroy(_mesh);
        }

        /// <summary>
        /// Gọi mỗi khung hình với bàn cờ đang có (null = không có). Nền đất (~13.000 đỉnh) tính ở luồng phụ trong lúc 2 bé còn đang đi tới chỗ,
        /// nên không khựng hình; `now` = đợi tính xong ngay (ảnh xem thử).
        /// </summary>
        public void Show(MeetBoard b, float dt, bool now = false)
        {
            if (b != _for)
            {
                _for = b;
                _bed = null;
                GardenTerrain t = GardenGround.Terrain;
                _making = b == null ? null : Task.Run(() => new BoardBed(b, t));
                if (_r != null) _r.enabled = false;
                Shader.SetGlobalVector(BoardId, Vector4.zero);
            }
            if (b == null) return;
            if (_making != null)
            {
                if (now) _making.Wait();
                if (!_making.IsCompleted) return;
                if (_making.IsFaulted) Debug.LogError("[PawAI] Không dựng được nền bàn cờ: " + _making.Exception);
                else Begin(_making.Result);
                _making = null;
            }
            if (_bed == null) return;
            Shader.SetGlobalVector(BoardId, new Vector4(b.Center.X, b.Center.Y, _bed.HalfSoil, Mathf.Clamp01(b.Clear * 1.4f)));
            _wait -= dt;
            if (_bed.Shown == b.Version || _wait > 0f) return;
            _wait = UploadGap;
            _bed.Refresh();
            Copy();
        }

        /// <summary>Chân bé đứng trên đất bàn cờ cao hơn mặt vườn bao nhiêu (m).</summary>
        public float Lift(NVec2 at) => _bed == null ? 0f : _bed.Stand(at - _bed.Board.Center);

        private void Begin(BoardBed bed)
        {
            _bed = bed;
            MeetBoard b = bed.Board;
            transform.position = new Vector3(b.Center.X, _bed.Origin, b.Center.Y);
            Shader.SetGlobalFloat("_PawAIBoardY", _bed.Origin);
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "BoardBed" };
                _mesh.MarkDynamic();
                gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
                _r = gameObject.AddComponent<MeshRenderer>();
                _r.sharedMaterial = SceneryUnity.Mat(SceneryMat.Terrain);
                _r.shadowCastingMode = ShadowCastingMode.Off;
                _r.receiveShadows = true;
            }
            _bed.Refresh();
            Copy();
            _mesh.triangles = _bed.Triangles();
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(_bed.Size, 1f, _bed.Size));
            _r.enabled = true;
            _wait = 0f;
        }

        private void Copy()
        {
            _pos.Clear();
            _nrm.Clear();
            _col.Clear();
            _uv.Clear();
            _ex.Clear();
            for (int i = 0; i < _bed.Pos.Length; i++)
            {
                NVec3 p = _bed.Pos[i], q = _bed.Nrm[i];
                NVec4 c = _bed.Col[i];
                _pos.Add(new Vector3(p.X, p.Y, p.Z));
                _nrm.Add(new Vector3(q.X, q.Y, q.Z));
                _col.Add(new Color(c.X, c.Y, c.Z, c.W));
                _uv.Add(new Vector2(_bed.Dirt[i], 0f));
                _ex.Add(new Vector4(0f, 0f, _bed.Tone[i], _bed.Broad(i)));
            }
            _mesh.SetVertices(_pos);
            _mesh.SetNormals(_nrm);
            _mesh.SetColors(_col);
            _mesh.SetUVs(0, _uv);
            _mesh.SetUVs(1, _ex);
        }

        /// <summary>1 nhát cào: đất vụn văng lên ở `at`, hất về phía `back`. `big` = đang cào cả khoảng đất (có lẫn cỏ).</summary>
        public void Dust(Vector3 at, Vector3 back, bool big)
        {
            for (int i = 0; i < (big ? 14 : 7); i++)
            {
                bool leaf = big && i % 4 == 0;
                float shade = Random.Range(0.7f, 1.05f);
                Color c = leaf ? new Color(0.33f * shade, 0.45f * shade, 0.17f * shade, 1f) : new Color(0.5f * shade, 0.37f * shade, 0.24f * shade, 1f);
                _dust.Emit(new Glow
                {
                    Pos = at + new Vector3(Random.Range(-0.06f, 0.06f), 0.02f, Random.Range(-0.05f, 0.05f)),
                    Vel = back * (Random.Range(0.4f, 1.3f) * (big ? 1f : 0.6f)) + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.6f, 1.5f) * (big ? 1f : 0.7f), Random.Range(-0.3f, 0.3f)),
                    Color = c, EndColor = c, Size = Random.Range(0.016f, big ? 0.04f : 0.03f), EndSize = 0.012f, Life = Random.Range(0.35f, 0.6f), Gravity = 6.5f, Drag = 0.4f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 1f,
                });
            }
        }
    }
}
