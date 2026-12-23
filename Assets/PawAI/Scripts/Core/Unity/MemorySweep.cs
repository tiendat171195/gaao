using System.Collections;
using UnityEngine;

namespace PawAI.Core.Unity
{
    /// <summary>
    /// Dọn bộ nhớ sau khi rời một cảnh lớn (đi dạo, sân đấu, bãi săn) — 23/12. Lưới, ảnh, vật liệu dựng bằng code không tự mất theo vật thể: không dọn thì
    /// mỗi trận, mỗi chuyến để lại vài chục MB, chơi một lúc là máy yếu tắt game. Chờ vài khung hình cho cảnh cũ mất hẳn rồi mới dọn,
    /// lúc đó màn hình đang chuyển cảnh nên không thấy khựng.
    /// </summary>
    public sealed class MemorySweep : MonoBehaviour
    {
        private const int WaitFrames = 3;

        private static MemorySweep _running;

        public static void Later()
        {
            if (_running != null) return;
            var go = new GameObject("MemorySweep");
            _running = go.AddComponent<MemorySweep>();
            _running.StartCoroutine(_running.Run());
        }

        private IEnumerator Run()
        {
            for (int i = 0; i < WaitFrames; i++) yield return null;
            yield return Resources.UnloadUnusedAssets();
            _running = null;
            Destroy(gameObject);
        }
    }
}
