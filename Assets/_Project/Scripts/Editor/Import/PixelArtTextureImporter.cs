using UnityEditor;
using UnityEngine;

namespace SecretMission.Editor.Import
{
    /// <summary>
    /// Tự động áp tiêu chuẩn Pixel Art (CLAUDE.md mục 5.4) cho texture mới nhập vào Assets/_Project/Art/:
    /// Sprite, PPU 16, Filter Point, không nén, không mipmap.
    /// Pivot Bottom Center cho Characters & Props, Center cho phần còn lại (tileset, background, UI, VFX).
    /// Chỉ áp ở lần import ĐẦU TIÊN – sau đó có thể chỉnh tay trong Inspector mà không bị ghi đè.
    /// </summary>
    public sealed class PixelArtTextureImporter : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/_Project/Art/";
        private const int PixelsPerUnit = 16;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            if (!importer.importSettingsMissing)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)(UsesBottomPivot(assetPath) ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
        }

        private static bool UsesBottomPivot(string path) =>
            path.Contains("/Characters/") || path.Contains("/Props/");
    }
}
