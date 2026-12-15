#if PAWAI_LLM
using System;
using System.IO;
using System.Threading.Tasks;
using LLMUnity;
using PawAI.Pet;
using UnityEngine;
#endif

namespace PawAI.Mind.Llama
{
#if PAWAI_LLM
    /// <summary>
    /// Bộ chạy LLM nhỏ trên điện thoại (Phase 14.3) bằng plugin LLMUnity v3 (llama.cpp, gói "ai.undream.llm"):
    /// 1 GameObject riêng giữ component LLM (model GGUF, chạy bằng CPU) + LLMAgent (lời nhắc hệ thống cố định, ngữ pháp GBNF đổi theo
    /// từng lần nhờ, không giữ lịch sử chat). Mỗi lúc chỉ viết 1 việc. Tự đăng ký vào <see cref="LocalLlmRegistry"/> lúc mở game.
    /// Chỉ biên dịch khi đã cài plugin (asmdef versionDefines → PAWAI_LLM). Cách cài: Docs/BUILD.md mục "Bộ não AI trên máy".
    /// </summary>
    public sealed class LlamaUnityLlm : ILocalLlm
    {
        /// <summary>Ngữ cảnh 2048 token là đủ cho lời nhắc của bé (ít RAM hơn mặc định 8192 của LLMUnity).</summary>
        public const int ContextSize = MindBudget.ContextTokens;

        /// <summary>Đợi model chạy tối đa bấy nhiêu giây (model nạp kiểu ánh xạ file, thường vài giây).</summary>
        public const float StartTimeoutSeconds = 120f;

        private GameObject _host;
        private LLM _llm;
        private LLMAgent _agent;
        private bool _busy;
        private int _job;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() => LocalLlmRegistry.Factory = () => new LlamaUnityLlm();

        public LocalLlmState State { get; private set; } = LocalLlmState.Missing;
        public string Error { get; private set; }

        public void Load(string modelPath, string systemPrompt)
        {
            if (State == LocalLlmState.Loading || State == LocalLlmState.Ready) return;
            if (string.IsNullOrEmpty(modelPath) || !File.Exists(modelPath))
            {
                State = LocalLlmState.Missing;
                return;
            }
            Error = null;
            State = LocalLlmState.Loading;
            try
            {
                _host = new GameObject("PawAI_LLM");
                _host.SetActive(false);   // gắn đủ thông số rồi mới bật: Awake của LLM khởi động model đúng 1 lần
                UnityEngine.Object.DontDestroyOnLoad(_host);
                _llm = _host.AddComponent<LLM>();
                _llm.model = modelPath;   // đường dẫn tuyệt đối tới file đã tải về máy (LLMUnity nhận file có thật)
                // điện thoại: chỉ 2 luồng, chừa lõi cho Unity vẽ vườn / trận mượt (bé nghĩ trong nền, chậm chút không sao)
                _llm.numThreads = Application.isMobilePlatform ? 2 : -1;
                _llm.numGPULayers = 0;    // chạy CPU cho chắc chắn trên mọi máy
                _llm.contextSize = ContextSize;
                _agent = _host.AddComponent<LLMAgent>();
                _agent.llm = _llm;
                _agent.systemPrompt = systemPrompt ?? "";
                _agent.temperature = 0.7f;
                _agent.numPredict = 160;
                _host.SetActive(true);
                WaitReady();
            }
            catch (Exception e)
            {
                Fail(e.Message);
            }
        }

        /// <summary>
        /// Tự đợi model chạy (không dùng WaitUntilReady: thiếu thư viện / model lỗi thì LLM có thể không bao giờ "started",
        /// bé sẽ kẹt ở "đang nạp" mãi). Lỗi / quá lâu thì báo lỗi rõ ràng.
        /// </summary>
        private async void WaitReady()
        {
            LLM llm = _llm;
            float waited = 0f;
            try
            {
                while (llm == _llm && llm != null && !llm.started && !llm.failed && waited < StartTimeoutSeconds)
                {
                    await Task.Delay(200);
                    waited += 0.2f;
                }
                if (llm != _llm) return;   // đã giải phóng (hoặc nạp lại) trong lúc chờ
                if (llm == null || llm.failed) Fail("không chạy được bộ AI" + LibraryHint);
                else if (!llm.started) Fail("nạp model quá lâu");
                else State = LocalLlmState.Ready;
            }
            catch (Exception e)
            {
                if (llm == _llm) Fail(e.Message);
            }
        }

        /// <summary>Lỗi trên điện thoại hay gặp nhất: bản build thiếu thư viện chạy AI (LLMUnity chưa tải xong lúc build).</summary>
        private static string LibraryHint => Application.isMobilePlatform
            ? " (bản build có thể thiếu thư viện libllamalib — build lại theo Docs/BUILD.md mục 16)" : "";

        public async void Generate(LlmCall call, Action<string> done)
        {
            if (State != LocalLlmState.Ready || _busy || call == null || _agent == null)
            {
                done?.Invoke(null);
                return;
            }
            _busy = true;
            int job = ++_job;
            string text = null;
            try
            {
                _agent.grammar = call.Grammar ?? "";
                _agent.numPredict = Math.Max(8, call.MaxTokens);
                _agent.temperature = call.Temperature;
                text = await _agent.Chat(call.User, null, null, false);   // không giữ lịch sử: mỗi lần nhờ là 1 việc riêng
            }
            catch (Exception e)
            {
                Error = e.Message;
                text = null;
            }
            _busy = false;
            done?.Invoke(job == _job ? text : null);   // bị hủy giữa chừng: báo null
        }

        public void Cancel()
        {
            _job++;
            if (_agent != null) _agent.CancelRequests();
        }

        public void Unload()
        {
            Cancel();
            if (_host != null) UnityEngine.Object.Destroy(_host);
            _host = null;
            _llm = null;
            _agent = null;
            _busy = false;
            State = LocalLlmState.Missing;
        }

        private void Fail(string error)
        {
            Error = error;
            if (_agent != null) _agent.CancelRequests();
            if (_host != null) UnityEngine.Object.Destroy(_host);   // bỏ hẳn: plugin không thử lại + không ghi lỗi mãi
            _host = null;
            _llm = null;
            _agent = null;
            _busy = false;
            State = LocalLlmState.Failed;
            Debug.LogWarning("[PawAI] Bộ não AI trên máy lỗi: " + error + " — bé dùng bộ não cục bộ");
        }
    }
#endif
}
