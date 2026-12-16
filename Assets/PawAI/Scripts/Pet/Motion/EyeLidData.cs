using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Mí mắt cho model 3D Hunyuan (mắt vẽ sẵn trong texture, không có xương mi): mỗi mắt 1 tấm mí mỏng ôm sát mặt đầu, màu lông quanh mắt,
    /// nướng sẵn bằng Tools/Blender/eye_lids.py vào Resources/Pets/Lids/&lt;model&gt;.txt. Game nạp tấm mí, gắn vào xương đầu, rồi shader
    /// PawAI/ModelLid chỉ vẽ phần đã khép theo độ nhắm (mí trên hạ xuống, mí dưới nhích lên, gặp nhau thành đường cong ◡ + viền mi tối).
    /// C# thuần (đọc file, kiểm tra, công thức khép mí, ghép toạ độ file vào model đã nhập) để test được ngoài Unity.
    ///
    /// Định dạng (mỗi dòng 1 mục, số kiểu en-US, toạ độ Unity của model, mét; màu sRGB):
    ///   lids 1
    ///   bone head                                   xương gắn mí
    ///   ref &lt;xương&gt; x y z                       3 xương mốc: head, socket_head_top, socket_mouth
    ///   eye cx cy cz nx ny nz ux uy uz a b          mở 1 mắt: tâm, pháp tuyến, trục lên, bán trục ngang / dọc
    ///   v x y z nx ny nz r g b lr ls                đỉnh mí: vị trí, pháp tuyến, màu lông, toạ độ mí (mắt nằm trong -1..1)
    ///   t i j k                                     tam giác (chỉ số đỉnh trong mắt đó)
    /// </summary>
    public sealed class EyeLidData
    {
        public const int Format = 1;

        /// <summary>Thư mục trong Resources (tên file = tên model, vd "Cat_Baby").</summary>
        public const string Folder = "Pets/Lids/";

        // ---- công thức khép mí (phải giống eye_lids.py --preview và shader PawAI/ModelLid) ----

        /// <summary>Tấm mí phủ tới bán kính này (mắt = 1).</summary>
        public const float Reach = 1.32f;

        /// <summary>Từ bán kính này tới Reach: mí mờ dần (mép mềm, không thấy đường cắt).</summary>
        public const float Fade = 1.1f;

        /// <summary>Hai mí gặp nhau ở độ cao này (hơi dưới tâm mắt, như mèo nhắm).</summary>
        public const float Meet = -0.12f;

        /// <summary>Đường mí khép cong xuống ◡ bấy nhiêu ở giữa.</summary>
        public const float Bow = 0.24f;

        /// <summary>Viền mi tối: dải bấy nhiêu sát mép mí.</summary>
        public const float Lash = 0.1f;

        /// <summary>Mắt khép dưới mức này thì tắt hẳn tấm mí (khỏi tốn vẽ).</summary>
        public const float MinClose = 0.02f;

        public static readonly string[] RefBones = { "head", "socket_head_top", "socket_mouth" };

        public sealed class Eye
        {
            public Vector3 Center, Normal, Up;
            public float A, B;
            public readonly List<Vector3> Positions = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector3> Colors = new List<Vector3>();
            public readonly List<Vector2> Lid = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();
        }

        public string Bone = "head";
        public readonly Dictionary<string, Vector3> Refs = new Dictionary<string, Vector3>();
        public readonly List<Eye> Eyes = new List<Eye>();

        /// <summary>
        /// Mép mí ở độ nhắm `close` (0 = mở, 1 = nhắm) tại toạ độ mí (r, s): &gt; 0 = điểm đó đã bị mí phủ
        /// (giá trị = cách mép bao xa, dùng cho viền mi tối), &lt;= 0 = còn hở.
        /// </summary>
        public static float Cover(float r, float s, float close)
        {
            close = close < 0f ? 0f : close > 1f ? 1f : close;
            float bow = Bow * close * (1f - r * r);
            float top = Reach + (Meet - Reach) * close - bow;
            float bottom = -Reach + (Meet + Reach) * close - bow;
            return Math.Max(s - top, bottom - s);
        }

        /// <summary>Độ đục của mí tại (r, s): 0 = không vẽ, 1 = đục hẳn (mép ngoài mờ dần).</summary>
        public static float Alpha(float r, float s, float close)
        {
            if (Cover(r, s, close) <= 0f) return 0f;
            float rad = (float)Math.Sqrt(r * r + s * s);
            float edge = 1f - (rad - Fade) / (Reach - Fade);
            return edge < 0f ? 0f : edge > 1f ? 1f : edge;
        }

        // ------------------------------------------------------------------ đọc file

        /// <summary>Đọc nội dung file mí. null + `error` khi hỏng (sai định dạng, thiếu dữ liệu, chỉ số tam giác lệch).</summary>
        public static EyeLidData Parse(string text, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(text))
            {
                error = "file rỗng";
                return null;
            }
            var d = new EyeLidData();
            Eye eye = null;
            bool header = false;
            string[] lines = text.Split('\n');
            for (int li = 0; li < lines.Length; li++)
            {
                string line = lines[li].Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] f = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                try
                {
                    switch (f[0])
                    {
                        case "lids":
                            if (Int(f, 1) != Format)
                            {
                                error = "định dạng " + f[1] + " (game đọc " + Format + ")";
                                return null;
                            }
                            header = true;
                            break;
                        case "bone":
                            d.Bone = f[1];
                            break;
                        case "ref":
                            d.Refs[f[1]] = V3(f, 2);
                            break;
                        case "eye":
                            eye = new Eye { Center = V3(f, 1), Normal = V3(f, 4), Up = V3(f, 7), A = Num(f, 10), B = Num(f, 11) };
                            d.Eyes.Add(eye);
                            break;
                        case "v":
                            if (eye == null) throw new FormatException("đỉnh trước dòng eye");
                            eye.Positions.Add(V3(f, 1));
                            eye.Normals.Add(V3(f, 4));
                            eye.Colors.Add(V3(f, 7));
                            eye.Lid.Add(new Vector2(Num(f, 10), Num(f, 11)));
                            break;
                        case "t":
                            if (eye == null) throw new FormatException("tam giác trước dòng eye");
                            eye.Triangles.Add(Int(f, 1));
                            eye.Triangles.Add(Int(f, 2));
                            eye.Triangles.Add(Int(f, 3));
                            break;
                        default:
                            throw new FormatException("dòng lạ '" + f[0] + "'");
                    }
                }
                catch (Exception e) when (e is FormatException || e is IndexOutOfRangeException || e is OverflowException)
                {
                    error = "dòng " + (li + 1) + ": " + e.Message;
                    return null;
                }
            }
            if (!header)
            {
                error = "thiếu dòng 'lids'";
                return null;
            }
            return d.Validate(out error) ? d : null;
        }

        /// <summary>Đủ 3 xương mốc, đúng 2 mắt, mỗi mắt có lưới, chỉ số tam giác trong tầm, số liệu hữu hạn.</summary>
        public bool Validate(out string problem)
        {
            problem = null;
            foreach (string r in RefBones)
                if (!Refs.ContainsKey(r))
                {
                    problem = "thiếu xương mốc " + r;
                    return false;
                }
            if (Eyes.Count != 2)
            {
                problem = "cần 2 mắt, có " + Eyes.Count;
                return false;
            }
            foreach (Eye e in Eyes)
            {
                if (!(e.A > 0f) || !(e.B > 0f) || !Finite(e.Center) || !Finite(e.Normal) || e.Normal.LengthSquared() < 0.5f)
                {
                    problem = "khung mắt hỏng";
                    return false;
                }
                if (e.Positions.Count < 3 || e.Triangles.Count < 3 || e.Triangles.Count % 3 != 0)
                {
                    problem = "lưới mí rỗng";
                    return false;
                }
                foreach (int t in e.Triangles)
                    if (t < 0 || t >= e.Positions.Count)
                    {
                        problem = "chỉ số tam giác " + t + " ngoài tầm";
                        return false;
                    }
                foreach (Vector3 p in e.Positions)
                    if (!Finite(p))
                    {
                        problem = "đỉnh hỏng";
                        return false;
                    }
            }
            return true;
        }

        private static bool Finite(Vector3 v) => !(float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z) || float.IsInfinity(v.X) || float.IsInfinity(v.Y) || float.IsInfinity(v.Z));

        private static float Num(string[] f, int i) => float.Parse(f[i], NumberStyles.Float, CultureInfo.InvariantCulture);
        private static int Int(string[] f, int i) => int.Parse(f[i], NumberStyles.Integer, CultureInfo.InvariantCulture);
        private static Vector3 V3(string[] f, int i) => new Vector3(Num(f, i), Num(f, i + 1), Num(f, i + 2));

        // ------------------------------------------------------------------ ghép vào model đã nhập

        /// <summary>
        /// Phép ghép (xoay + phóng đều + dời) từ toạ độ file sang toạ độ đích, tính từ 3 xương mốc (đầu, chóp đầu, mõm) ở cả 2 phía —
        /// nên Unity nhập FBX có xoay trục / đổi đơn vị / phóng to model thế nào thì mí vẫn đúng chỗ.
        /// </summary>
        public readonly struct Fit
        {
            public readonly Quaternion Rotation;
            public readonly float Scale;
            public readonly Vector3 From, To;

            public Fit(Quaternion rotation, float scale, Vector3 from, Vector3 to)
            {
                Rotation = rotation;
                Scale = scale;
                From = from;
                To = to;
            }

            public Vector3 Point(Vector3 p) => To + Vector3.Transform(p - From, Rotation) * Scale;
            public Vector3 Direction(Vector3 n) => Vector3.Normalize(Vector3.Transform(n, Rotation));
        }

        /// <summary>Tìm phép ghép từ 3 mốc của file sang 3 mốc đích (đầu, chóp đầu, mõm). false = mốc trùng / thẳng hàng.</summary>
        public static bool TryFit(Vector3 head, Vector3 top, Vector3 mouth, Vector3 toHead, Vector3 toTop, Vector3 toMouth, out Fit fit)
        {
            fit = default;
            if (!Frame(head, top, mouth, out Matrix4x4 a, out float la) || !Frame(toHead, toTop, toMouth, out Matrix4x4 b, out float lb)) return false;
            // xoay = khung đích · khung nguồn⁻¹ (khung trực chuẩn: nghịch đảo = chuyển vị)
            Matrix4x4 rot = Matrix4x4.Transpose(a) * b;
            fit = new Fit(Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(rot)), lb / la, head, toHead);
            return true;
        }

        // khung trực chuẩn (hàng = trục) theo đầu → chóp đầu và đầu → mõm; System.Numerics nhân vector theo hàng (v * M)
        private static bool Frame(Vector3 head, Vector3 top, Vector3 mouth, out Matrix4x4 m, out float length)
        {
            m = Matrix4x4.Identity;
            Vector3 u = top - head, f = mouth - head;
            length = u.Length();
            if (length < 1e-6f || f.LengthSquared() < 1e-12f) return false;
            u /= length;
            f -= u * Vector3.Dot(f, u);
            if (f.LengthSquared() < 1e-12f) return false;
            f = Vector3.Normalize(f);
            Vector3 s = Vector3.Cross(u, f);
            m = new Matrix4x4(u.X, u.Y, u.Z, 0f,
                              f.X, f.Y, f.Z, 0f,
                              s.X, s.Y, s.Z, 0f,
                              0f, 0f, 0f, 1f);
            return true;
        }
    }
}
