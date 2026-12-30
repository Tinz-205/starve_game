using UnityEditor;
using UnityEngine;

namespace LucDiaMoi.EditorTools
{
    /// <summary>
    /// Tự đặt cài đặt cho mọi file trong _Game/Audio: nhạc thì đọc dần từ đĩa, tiếng động ngắn thì nạp sẵn để phát ngay không trễ.
    /// Chỉ cần kéo file mới vào đúng thư mục là dùng được.
    /// </summary>
    public sealed class SoundImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/_Game/Audio";

        void OnPreprocessAudio()
        {
            // Chỉ áp dụng lần đầu, để cài đặt bạn tự chỉnh sau này không bị ghi đè.
            if (assetPath.StartsWith(Folder + "/") && assetImporter.importSettingsMissing) Configure((AudioImporter)assetImporter);
        }

        /// <summary>Sửa những file được nhập trước khi script này biên dịch xong. Dấu hiệu là nhạc chưa đọc dần từ đĩa.</summary>
        public static void FixMissed()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Folder }))
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (importer.userData == Mark) continue;
                Configure(importer);
                importer.SaveAndReimport();
            }
        }

        const string Mark = "da-dat";

        static void Configure(AudioImporter importer)
        {
            bool music = importer.assetPath.Contains("/Music/"), ambience = importer.assetPath.Contains("/Ambience/");
            var settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.Streaming : ambience ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = music || ambience ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = .6f;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = !music && !ambience;
            importer.loadInBackground = music;
            importer.userData = Mark;
        }
    }
}
