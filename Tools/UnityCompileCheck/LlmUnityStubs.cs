// Stub API của plugin LLMUnity v3.0.3 (gói "ai.undream.llm", github.com/undreamai/LLMUnity, Apache-2.0) — chỉ những gì
// PawFit.Mind.Llama dùng, để kiểm tra biên dịch nhánh PAWFIT_LLM ngoài Unity. Không phải API Unity nên công cụ soát API bỏ qua file này.
// Tên + kiểu lấy theo mã nguồn LLMUnity v3.0.3 (Runtime/LLM.cs, LLMClient.cs, LLMAgent.cs); khi nâng cấp plugin thì soát lại.
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace LLMUnity
{
    /// <summary>Component giữ model GGUF (llama.cpp chạy trong máy).</summary>
    public class LLM : MonoBehaviour
    {
        public string model { get; set; }
        public int numThreads { get; set; } = -1;
        public int numGPULayers { get; set; }
        public int contextSize { get; set; } = 8192;
        public bool dontDestroyOnLoad = true;
        public bool started { get; private set; }
        public bool failed { get; private set; }
        public Task WaitUntilReady() => Task.CompletedTask;
    }

    /// <summary>Phần nhờ LLM viết chữ (thông số lấy mẫu + ngữ pháp GBNF).</summary>
    public class LLMClient : MonoBehaviour
    {
        public LLM llm { get; set; }
        public int numPredict = -1;
        public float temperature = 0.2f;
        public string grammar { get; set; }
        public void CancelRequests() { }
    }

    /// <summary>Phần chat (lời nhắc hệ thống + lịch sử chat, mẫu chat áp ở llama.cpp).</summary>
    public class LLMAgent : LLMClient
    {
        public string systemPrompt { get; set; }
        public Task<string> Chat(string query, Action<string> callback = null, Action completionCallback = null, bool addToHistory = true) =>
            Task.FromResult("");
        public void ClearHistory() { }
    }
}
