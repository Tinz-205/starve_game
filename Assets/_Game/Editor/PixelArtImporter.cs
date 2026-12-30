using UnityEditor;
using UnityEngine;

namespace LucDiaMoi.EditorTools
{
    /// <summary>
    /// Tự đặt cài đặt đúng cho mọi hình trong _Game/Art: 16 pixel một ô, không làm nhòe, không nén.
    /// Chỉ cần kéo hình mới vào thư mục là dùng được.
    /// </summary>
    public sealed class PixelArtImporter : AssetPostprocessor
    {
        const string ArtFolder = "Assets/_Game/Art/";

        void OnPreprocessTexture()
        {
            // Chỉ áp dụng lần đầu, để cài đặt bạn tự chỉnh sau này không bị ghi đè.
            if (!assetPath.StartsWith(ArtFolder) || !assetImporter.importSettingsMissing) return;

            Configure((TextureImporter)assetImporter);
        }

        void OnPreprocessAsset()
        {
            // Phông chữ pixel phải vẽ không khử răng cưa thì mới sắc nét.
            if (assetPath.StartsWith(ArtFolder) && assetImporter is TrueTypeFontImporter font && font.fontRenderingMode != FontRenderingMode.HintedRaster)
                font.fontRenderingMode = FontRenderingMode.HintedRaster;
        }

        /// <summary>
        /// Khi thêm hình cùng lúc với script, Unity có thể nhập hình trước khi biên dịch xong script này.
        /// Hàm này sửa lại những hình bị nhập với cài đặt mặc định.
        /// </summary>
        public static void FixMissed()
        {
            FixFonts();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder.TrimEnd('/') }))
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (importer == null) continue;
                if (importer.isReadable == ReadByCode(importer.assetPath) && importer.spritePixelsPerUnit == 16 && importer.spriteBorder == BorderFor(importer.assetPath) && importer.spritePivot == PivotFor(importer.assetPath)) continue;
                Configure(importer);
                importer.SaveAndReimport();
            }
        }

        /// <summary>Nhập lại phông chữ nếu nó đã vào project trước script này.</summary>
        static void FixFonts()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Font", new[] { ArtFolder.TrimEnd('/') }))
            {
                var font = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TrueTypeFontImporter;
                if (font != null && font.fontRenderingMode != FontRenderingMode.HintedRaster) font.SaveAndReimport();
            }
        }

        static void Configure(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = ReadByCode(importer.assetPath);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = PivotFor(importer.assetPath);
            settings.spriteBorder = BorderFor(importer.assetPath);
            importer.SetTextureSettings(settings);
        }

        /// <summary>Hình nhân vật được LookPainter đọc từng pixel để đổi màu, nên phải cho phép đọc.</summary>
        static bool ReadByCode(string path) => path.Contains("/Player/");

        /// <summary>Viền không bị kéo giãn khi khung giao diện to ra hay nhỏ lại (9-slice).</summary>
        static Vector4 BorderFor(string path)
        {
            if (path.EndsWith("/minimap_frame.png")) return Vector4.one * 5;
            if (path.EndsWith("/minimap_view.png")) return Vector4.one;
            if (path.EndsWith("/UI/panel.png")) return Vector4.one * 4;
            if (path.EndsWith("/UI/slot.png") || path.EndsWith("/UI/slot_selected.png") || path.EndsWith("/UI/button.png")) return Vector4.one * 2;
            if (path.EndsWith("/UI/bar.png")) return Vector4.one * 2;
            return Vector4.zero;
        }

        /// <summary>Điểm neo nằm ở chân vật, để Unity biết vật nào đứng trước, vật nào đứng sau.</summary>
        static Vector2 PivotFor(string path)
        {
            if (path.Contains("/Terrain/") || path.Contains("/UI/") || path.Contains("/Items/") || path.EndsWith("/shadow.png") || path.Contains("/ripple_")) return new Vector2(.5f, .5f);
            if (path.EndsWith("/Animals/boulder.png")) return new Vector2(.5f, .5f);
            if (path.Contains("/Animals/")) return new Vector2(.5f, 3f / AnimalHeight(path));
            if (path.EndsWith("/Building/boat_side.png")) return new Vector2(.5f, 6f / 30f); // ngay mép nước
            if (path.EndsWith("/Building/boat_front.png")) return new Vector2(.5f, 4f / 38f);
            if (path.EndsWith("/Building/raft.png")) return new Vector2(.5f, 3f / 30f);
            if (path.Contains("/diving_")) return new Vector2(.5f, .5f);
            if (path.Contains("/crop_")) return new Vector2(.5f, 2f / 18f);
            if (path.EndsWith("/Building/furnace.png")) return new Vector2(.5f, 4f / 34f);
            if (path.EndsWith("/Building/chest.png")) return new Vector2(.5f, 1f / 18f);
            if (path.Contains("/Building/")) return new Vector2(.5f, 0); // lấp kín một ô, chân ở mép dưới
            if (path.EndsWith("/rock_snow.png")) return new Vector2(.5f, 4f / 32f);
            if (path.EndsWith("/rock_ice.png")) return new Vector2(.5f, 4f / 34f);
            if (path.EndsWith("/rock_desert.png")) return new Vector2(.5f, 7f / 42f);
            if (path.EndsWith("/rock_basalt.png")) return new Vector2(.5f, 6f / 46f);
            if (path.EndsWith("/rock_azure.png")) return new Vector2(.5f, 4f / 30f);
            if (path.EndsWith("/rock_fire.png")) return new Vector2(.5f, 4f / 34f);
            if (path.EndsWith("/vent.png")) return new Vector2(.5f, 3f / 16f);
            if (path.EndsWith("/bones.png")) return new Vector2(.5f, 4f / 20f);
            if (path.EndsWith("/dry_bush.png")) return new Vector2(.5f, 3f / 18f);
            if (path.Contains("/cactus_")) return new Vector2(.5f, 4f / 48f);
            if (path.EndsWith("/rock_gold.png")) return new Vector2(.5f, 4f / 24f);
            if (path.Contains("/palm_")) return new Vector2(.5f, 4f / 56f);
            if (path.Contains("/treasure")) return new Vector2(.5f, 4f / 26f);
            if (path.EndsWith("/rock_iron.png")) return new Vector2(.5f, 4f / 24f);
            if (path.EndsWith("/workbench.png")) return new Vector2(.5f, 4f / 28f);
            if (path.EndsWith("/sleeping_bag.png")) return new Vector2(.5f, 4f / 20f);
            if (path.Contains("/Player/")) return new Vector2(.5f, 1f / 24f);
            if (path.Contains("/tree_")) return new Vector2(.5f, 4f / 64f);
            if (path.EndsWith("/rock_big.png")) return new Vector2(.5f, 6f / 40f);
            if (path.EndsWith("/rock_small.png")) return new Vector2(.5f, 6f / 28f);
            if (path.EndsWith("/tree_stump.png")) return new Vector2(.5f, 3f / 18f);
            if (path.Contains("/campfire")) return new Vector2(.5f, 4f / 30f);
            if (path.Contains("/bush")) return new Vector2(.5f, 3f / 16f);
            return new Vector2(.5f, .1f);
        }

        /// <summary>Chiều cao hình của từng loài. Chân luôn cách mép dưới 3 pixel.</summary>
        static float AnimalHeight(string path)
        {
            if (path.Contains("/wolf_")) return 28;
            if (path.Contains("/boar_")) return 26;
            if (path.Contains("/bear_") || path.Contains("/icebear_")) return 38;
            if (path.Contains("/deer_")) return 50;
            if (path.Contains("/crab_")) return 20;
            if (path.Contains("/shark_")) return 40;
            if (path.Contains("/monster_")) return 66;
            if (path.Contains("/fish_")) return 14;
            if (path.Contains("/croc_")) return 22;
            if (path.Contains("/lizard_")) return 16;
            if (path.Contains("/scorpion_")) return 46;
            if (path.Contains("/salamander_")) return 40;
            if (path.Contains("/giant_")) return 100;
            return 18; // gà
        }
    }
}
