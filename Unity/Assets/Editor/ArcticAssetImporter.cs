#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ArcticSledRush.Editor
{
    public class ArcticAssetImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            string p = assetPath.Replace("\\", "/");

            if (p.Contains("/Art2D/Icons/") || p.Contains("/Art2D/UI/") || p.Contains("/Art2D/Shop/"))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = p.Contains("menu_bg") ? 2048 : (p.Contains("app_icon") ? 1024 : 512);
                importer.textureCompression = TextureImporterCompression.Compressed;

                // 9-slice borders for glossy UI buttons & panels
                if (p.EndsWith("btn_green.png") || p.EndsWith("btn_blue.png") || p.EndsWith("btn_red.png"))
                    importer.spriteBorder = new Vector4(64, 56, 64, 56);
                else if (p.EndsWith("panel_ice.png"))
                    importer.spriteBorder = new Vector4(80, 80, 80, 80);
                else if (p.EndsWith("progress_bg.png") || p.EndsWith("progress_fill.png"))
                    importer.spriteBorder = new Vector4(36, 48, 36, 48);
                else if (p.Contains("badge_"))
                    importer.spriteBorder = new Vector4(42, 32, 42, 32);
            }
            else if (p.Contains("/Art2D/Particles/"))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 256;
                importer.textureCompression = TextureImporterCompression.Compressed;
            }
            else if (p.Contains("/Art2D/Skyboxes/"))
            {
                importer.textureType = TextureImporterType.Default;
                importer.textureShape = TextureImporterShape.Texture2D;
                importer.mipmapEnabled = false;
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Compressed;
            }
            else if (p.Contains("/Art2D/Textures/"))
            {
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 8;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.maxTextureSize = 512;
                importer.textureCompression = TextureImporterCompression.Compressed;
            }
            else if (p.EndsWith("palette_arctic.png"))
            {
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 256;
            }
        }

        private void OnPreprocessModel()
        {
            var importer = (ModelImporter)assetImporter;
            string p = assetPath.Replace("\\", "/");
            if (!p.Contains("/Models/")) return;

            importer.globalScale = 1f;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.isReadable = false;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;

            if (p.Contains("/Models/Characters/Penguin_Hero.fbx"))
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = true;
            }
            else
            {
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
            }
        }

        private void OnPreprocessAudio()
        {
            var importer = (AudioImporter)assetImporter;
            string p = assetPath.Replace("\\", "/");
            if (!p.Contains("/Audio/")) return;

            importer.forceToMono = true;
            var settings = importer.defaultSampleSettings;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = p.Contains("/Music/") ? 0.55f : 0.65f;
            settings.loadType = p.Contains("/Music/")
                ? AudioClipLoadType.CompressedInMemory
                : AudioClipLoadType.DecompressOnLoad;
            importer.defaultSampleSettings = settings;
        }
    }
}
#endif
