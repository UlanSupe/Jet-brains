using UnityEditor;
using UnityEngine;

namespace Updraft.Editor
{
    // Import rules for tools/make_art.py output: crisp sprites, 1 world unit wide, no mips,
    // 9-slice borders on the UI pieces. Re-import happens automatically when the PNGs change.
    public class ArtImporter : AssetPostprocessor
    {
        // Dropped-in sounds: short SFX decompress on load (zero latency); long music loops stay compressed in memory.
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            var music = System.IO.Path.GetFileName(assetPath).StartsWith("music");
            var s = ai.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.6f : 0.8f;
            ai.defaultSampleSettings = s;
            ai.forceToMono = !music;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);

            // Pixels-per-unit = PNG width (read from the header), so every sprite is 1 unit wide and scale = size in units.
            var head = new byte[24];
            using (var f = System.IO.File.OpenRead(assetPath)) f.Read(head, 0, 24);
            ti.spritePixelsPerUnit = (head[16] << 24) | (head[17] << 16) | (head[18] << 8) | head[19];

            var name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            ti.spriteBorder = name switch
            {
                "ui_panel" or "ui_frame" => new Vector4(40, 40, 40, 40),
                "ui_pill" => new Vector4(16, 15, 16, 15),
                _ => Vector4.zero
            };
        }
    }
}
