using UnityEditor;
using UnityEngine;

namespace PawAI.EditorTools
{
    /// <summary>
    /// Cách Unity nhập file âm thanh (24/12, G73), theo thư mục trong Resources/Audio:
    ///  * Sfx: tiếng ngắn, phát chồng nhau nhiều → ADPCM (giải nén gần như không tốn máy), 1 kênh;
    ///  * Stinger: nhạc hiệu vài giây → Vorbis nén trong bộ nhớ, giữ 2 kênh;
    ///  * Loop: tiếng lặp (gió, nước, gừ gừ) → Vorbis nén trong bộ nhớ: nối vòng không hở;
    ///  * Music: nhạc nền 1–3 phút → đọc dần từ đĩa, không chiếm bộ nhớ.
    /// Repo không giữ file .meta nên cài đặt phải nằm ở đây, máy nào mở project cũng ra như nhau.
    /// </summary>
    public sealed class AudioImportPostprocessor : AssetPostprocessor
    {
        private const string Root = "Assets/PawAI/Resources/Audio/";

        public override uint GetVersion() => 1;

        private void OnPreprocessAudio()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(Root)) return;
            var im = (AudioImporter)assetImporter;
            string folder = p.Substring(Root.Length).Split('/')[0];
            AudioImporterSampleSettings s = im.defaultSampleSettings;
            im.loadInBackground = folder == "Music";
            im.forceToMono = folder == "Sfx";
            s.preloadAudioData = folder != "Music";
            switch (folder)
            {
                case "Sfx":
                    s.loadType = AudioClipLoadType.CompressedInMemory;
                    s.compressionFormat = AudioCompressionFormat.ADPCM;
                    break;
                case "Music":
                    s.loadType = AudioClipLoadType.Streaming;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.6f;
                    break;
                default:
                    s.loadType = AudioClipLoadType.CompressedInMemory;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.6f;
                    break;
            }
            im.defaultSampleSettings = s;
        }
    }
}
