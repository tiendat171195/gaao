#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PawAI.App
{
    /// <summary>
    /// Ô báo lỗi của bản dev (Dat 13/12/2026: "ô console hiện lỗi cũng làm dễ nhìn hơn để tôi chụp gửi bạn khi lỗi").
    /// Thay ô console nhỏ xíu mặc định của Unity trên bản Development: gom lỗi giống nhau thành 1 dòng (×số lần), nền tối đặc, chữ to,
    /// dòng đầu có bản game / máy / giờ để ảnh chụp tự đủ thông tin. Có lỗi thì góc trên phải hiện nút đỏ "LỖI (n)"; lần lỗi đầu tiên
    /// trên điện thoại tự mở bảng. Nút "Sao chép" chép cả báo cáo dạng chữ (dán thẳng vào chat được, khỏi chụp).
    /// Bắt lỗi ngay từ lúc mở app (trước cả GameBootstrap). Bản phát hành không có.
    /// </summary>
    public sealed class ErrorConsole : MonoBehaviour
    {
        private const int MaxEntries = 40;
        private const int StackLines = 5;

        private sealed class Entry
        {
            public LogType Type;
            public string Message, Stack, Key;
            public int Count;
            public float FirstAt, LastAt;
        }

        private static readonly object Gate = new object();
        private static readonly List<Entry> Entries = new List<Entry>();   // cũ trước, mới sau
        private static int _errors, _warnings;
        private static float _now;   // Time.realtimeSinceStartup chỉ đọc được ở luồng chính
        private static ErrorConsole _instance;

        private bool _open, _showWarnings;
#if !UNITY_EDITOR
        private bool _autoOpened;   // lỗi đầu tiên trên điện thoại tự mở bảng 1 lần
#endif
        private float _scale = 1f;
        private Rect _badgeRect, _panelRect;
        private Vector2 _scroll;
        private GUIStyle _head, _info, _tag, _msg, _stack, _button, _badge;
        private Texture2D _pixel;
        private string _copiedNote;
        private float _copiedUntil;
        private bool _showCopied;
        private List<Entry> _shown = new List<Entry>();   // chụp ở bước Layout, Repaint dùng lại (số ô phải khớp, không thì Unity báo lỗi GUI)

        /// <summary>Số lỗi (Error / Exception / Assert) đã gặp từ lúc mở app.</summary>
        public static int ErrorCount { get { lock (Gate) return _errors; } }

        /// <summary>Mở bảng lỗi (nút "Lỗi" trong bảng DEV).</summary>
        public static void Open()
        {
            if (_instance != null) _instance._open = true;
        }

        /// <summary>Chạm rơi vào nút đỏ / bảng lỗi thì vườn bỏ qua (tọa độ Input: gốc dưới trái). Bảng DEV gọi qua PointerBlocker.</summary>
        public static bool BlocksPointer(Vector2 screen)
        {
            ErrorConsole c = _instance;
            if (c == null) return false;
            var gui = new Vector2(screen.x / c._scale, (Screen.height - screen.y) / c._scale);
            return (ErrorCount > 0 && c._badgeRect.Contains(gui)) || (c._open && c._panelRect.Contains(gui));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (_instance != null) return;
#if !UNITY_EDITOR
            Debug.developerConsoleEnabled = false;   // ô console mặc định của Unity: chữ nhỏ, khó chụp → dùng ô này thay
#endif
            Application.logMessageReceivedThreaded -= OnLog;
            Application.logMessageReceivedThreaded += OnLog;
            var go = new GameObject("PawAI ErrorConsole");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<ErrorConsole>();
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            bool isError = type == LogType.Error || type == LogType.Exception || type == LogType.Assert;
            if (!isError && type != LogType.Warning) return;
            string first = FirstLine(stack);
            string key = (int)type + "|" + message + "|" + first;
            lock (Gate)
            {
                if (isError) _errors++;
                else _warnings++;
                for (int i = Entries.Count - 1; i >= 0; i--)
                {
                    if (Entries[i].Key != key) continue;
                    Entry e = Entries[i];
                    e.Count++;
                    e.LastAt = _now;
                    Entries.RemoveAt(i);   // đưa lên đầu (mới nhất)
                    Entries.Add(e);
                    return;
                }
                Entries.Add(new Entry { Type = type, Message = message ?? "", Stack = Shorten(stack), Key = key, Count = 1, FirstAt = _now, LastAt = _now });
                if (Entries.Count > MaxEntries) Entries.RemoveAt(0);
            }
        }

        private void Update()
        {
            _now = Time.realtimeSinceStartup;
#if !UNITY_EDITOR
            if (!_autoOpened && ErrorCount > 0)   // lỗi đầu tiên trên điện thoại: mở luôn để khỏi bỏ lỡ
            {
                _autoOpened = true;
                _open = true;
            }
#endif
        }

        private void OnGUI()
        {
            int errors, warnings;
            lock (Gate)
            {
                errors = _errors;
                warnings = _warnings;
            }
            if (errors == 0 && !_open) return;
            GUI.depth = -100;   // nằm trên bảng DEV + giao diện game
            _scale = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) / 540f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(_scale, _scale, 1f));
            EnsureStyles();
            float vw = Screen.width / _scale, vh = Screen.height / _scale;
            Rect safe = Screen.safeArea;
            float top = (Screen.height - safe.yMax) / _scale + 6f;

            _badgeRect = new Rect(vw - 104f, top, 96f, 32f);
            if (!_open)
            {
                Color bg = GUI.backgroundColor;
                GUI.backgroundColor = new Color(1f, 0.2f, 0.2f);
                if (GUI.Button(_badgeRect, "LỖI (" + errors + ")", _badge)) _open = true;
                GUI.backgroundColor = bg;
                return;
            }

            _panelRect = new Rect(6f, top, vw - 12f, vh - top - 6f);
            Fill(_panelRect, new Color(0.06f, 0.06f, 0.08f, 0.97f));
            GUILayout.BeginArea(new Rect(_panelRect.x + 10f, _panelRect.y + 8f, _panelRect.width - 20f, _panelRect.height - 16f));

            GUILayout.Label("PawAI · " + errors + " lỗi" + (warnings > 0 ? " · " + warnings + " cảnh báo" : ""), _head);
            GUILayout.Label(DeviceLine(), _info);
            Line(new Color(1f, 1f, 1f, 0.25f));

            if (Event.current.type == EventType.Layout)
            {
                _shown = Snapshot();
                _showCopied = _copiedNote != null && Time.unscaledTime < _copiedUntil;
            }
            List<Entry> shown = _shown;
            _scroll = GUILayout.BeginScrollView(_scroll);
            if (shown.Count == 0) GUILayout.Label(errors == 0 ? "Chưa có lỗi nào." : "Không có gì để hiện (đã xóa).", _msg);
            for (int i = shown.Count - 1; i >= 0; i--)   // mới nhất ở trên
            {
                Entry e = shown[i];
                GUI.contentColor = TagColor(e.Type);
                GUILayout.Label(TagText(e.Type) + (e.Count > 1 ? "  ×" + e.Count : "") + "   " + Clock(e.FirstAt) +
                                (e.Count > 1 ? " → " + Clock(e.LastAt) : ""), _tag);
                GUI.contentColor = Color.white;
                GUILayout.Label(e.Message, _msg);
                if (e.Stack.Length > 0)
                {
                    GUI.contentColor = new Color(0.72f, 0.75f, 0.8f);
                    GUILayout.Label(e.Stack, _stack);
                    GUI.contentColor = Color.white;
                }
                GUILayout.Space(6f);
                Line(new Color(1f, 1f, 1f, 0.12f));
            }
            GUILayout.EndScrollView();

            if (_showCopied)
            {
                GUI.contentColor = new Color(0.5f, 0.95f, 0.55f);
                GUILayout.Label(_copiedNote, _info);
                GUI.contentColor = Color.white;
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Sao chép", _button))
            {
                GUIUtility.systemCopyBuffer = Report();
                _copiedNote = "Đã chép báo cáo lỗi, dán vào chat gửi Claude được luôn";
                _copiedUntil = Time.unscaledTime + 3f;
            }
            if (GUILayout.Button("Xóa", _button)) Clear();
            if (GUILayout.Button(_showWarnings ? "Ẩn cảnh báo" : "Cả cảnh báo", _button)) _showWarnings = !_showWarnings;
            if (GUILayout.Button("Đóng", _button)) _open = false;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private List<Entry> Snapshot()
        {
            var list = new List<Entry>();
            lock (Gate)
                foreach (Entry e in Entries)
                    if (_showWarnings || e.Type != LogType.Warning) list.Add(e);
            return list;
        }

        private static void Clear()
        {
            lock (Gate)
            {
                Entries.Clear();
                _errors = 0;
                _warnings = 0;
            }
        }

        /// <summary>Báo cáo dạng chữ (nút Sao chép): đầu là bản game / máy, sau là từng lỗi mới nhất trước.</summary>
        private string Report()
        {
            var sb = new StringBuilder();
            sb.Append("PawAI báo lỗi · ").Append(DeviceLine()).Append('\n');
            List<Entry> shown = Snapshot();
            for (int i = shown.Count - 1; i >= 0; i--)
            {
                Entry e = shown[i];
                sb.Append('\n').Append(TagText(e.Type));
                if (e.Count > 1) sb.Append(" ×").Append(e.Count);
                sb.Append(' ').Append(Clock(e.FirstAt)).Append('\n').Append(e.Message).Append('\n');
                if (e.Stack.Length > 0) sb.Append(e.Stack).Append('\n');
            }
            return sb.ToString();
        }

        private static string DeviceLine() =>
            "bản " + Application.version + " · " + SystemInfo.deviceModel + " · " + SystemInfo.operatingSystem + " · " +
            DateTime.Now.ToString("dd/MM HH:mm") + " · chơi " + Clock(Time.realtimeSinceStartup);

        private static string TagText(LogType t) =>
            t == LogType.Exception ? "NGOẠI LỆ" : t == LogType.Warning ? "CẢNH BÁO" : t == LogType.Assert ? "ASSERT" : "LỖI";

        private static Color TagColor(LogType t) =>
            t == LogType.Warning ? new Color(1f, 0.82f, 0.3f) : new Color(1f, 0.42f, 0.38f);

        private static string Clock(float seconds)
        {
            int s = Mathf.Max(0, (int)seconds);
            return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60:00}:{s % 60:00}";
        }

        private static string FirstLine(string stack)
        {
            if (string.IsNullOrEmpty(stack)) return "";
            int n = stack.IndexOf('\n');
            return n < 0 ? stack : stack.Substring(0, n);
        }

        /// <summary>Giữ vài dòng đầu của stack, bỏ dòng của Unity / hệ thống, rút gọn đường dẫn file cho đỡ dài.</summary>
        private static string Shorten(string stack)
        {
            if (string.IsNullOrEmpty(stack)) return "";
            var sb = new StringBuilder();
            int kept = 0;
            foreach (string raw in stack.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith("UnityEngine.Debug", StringComparison.Ordinal) || line.StartsWith("UnityEngine.Logger", StringComparison.Ordinal) ||
                    line.StartsWith("UnityEngine.DebugLogHandler", StringComparison.Ordinal)) continue;
                line = line.Replace("(at Assets/PawAI/Scripts/", "(").Replace("Assets/PawAI/Scripts/", "");
                if (sb.Length > 0) sb.Append('\n');
                sb.Append("  ").Append(line);
                if (++kept >= StackLines) break;
            }
            return sb.ToString();
        }

        private void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _pixel);
            GUI.color = old;
        }

        private void Line(Color c)
        {
            GUILayout.Label(GUIContent.none, _stack, GUILayout.Height(1f));
            Rect r = GUILayoutUtility.GetLastRect();
            Fill(new Rect(r.x, r.y, r.width, 1f), c);
        }

        private void EnsureStyles()
        {
            if (_head != null) return;
            _pixel = Texture2D.whiteTexture;
            _head = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, wordWrap = true };
            _info = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            _tag = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            _msg = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            _stack = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 15, fixedHeight = 38f };
            _badge = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold, fixedHeight = 32f };
            foreach (GUIStyle s in new[] { _head, _info, _msg, _stack }) s.normal.textColor = Color.white;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }
    }
}
#endif
