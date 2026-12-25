// FrogsAssetImport.cs (added Nov 2026)
//
// Import settings for the new free art, applied automatically whenever Unity imports it:
//   Resources/Characters  - the frog and eagle: simple ("legacy") looping animations, so
//                           CharacterVisual.cs can play "idle", "walk", "Flying" by name.
//   Resources/Nature      - trees, plants and rocks: no animation, no colliders.
//   */Textures, Biomes    - up to 2048 px in the desktop apps, 1024 px on the web and phones.
//   Resources/Audio       - short sound effects: mono, loaded when the game starts.
//   Materials/Textures/bird - the 2017 bird (only a backup look now): 512 px.
// See CREDITS.md for who made each asset (all free: CC0 or CC BY).

using UnityEditor;
using UnityEngine;

namespace FrogsNLogs.EditorTools
{
    public class FrogsAssetImport : AssetPostprocessor
    {
        // Bump this whenever the rules below change, so Unity re-imports everything with them.
        // 2: 4K ground in the desktop apps, 2K on phones and the web.
        // 5: the Storybook menus and shadows.
        // 3: the hidden 2017 bird's textures kept at 512 px.
        public override uint GetVersion() { return 5; }

        private bool In(string folder)
        {
            return assetPath.Replace('\\', '/').Contains("/Resources/" + folder + "/");
        }

        void OnPreprocessModel()
        {
            var model = (ModelImporter)assetImporter;
            if (In("Characters"))
            {
                model.animationType = ModelImporterAnimationType.Legacy;
                model.importAnimation = true;
                model.animationWrapMode = WrapMode.Loop;
                model.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
                model.importCameras = false;
                model.importLights = false;
                model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                model.addCollider = false;
            }
            else if (In("Nature"))
            {
                model.animationType = ModelImporterAnimationType.None;
                model.importAnimation = false;
                model.importCameras = false;
                model.importLights = false;
                model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                model.addCollider = false;
                model.meshCompression = ModelImporterMeshCompression.Medium;
            }
        }

        // Nov 2026: the sharpest art each device can hold.
        //   Windows / Mac / Linux apps:  full detail (the ground is 4K)
        //   iPhone / iPad / Android apps: up to 2K
        //   Web:                          2K ground, 1K for everything else (a browser tab on a
        //                                 phone has little memory, and too much crashes it)
        // Mipmaps let far-away ground use smaller copies automatically.
        void OnPreprocessTexture()
        {
            // Apple TV home-screen art (Nov 2026): kept full size and uncompressed (the Top Shelf
            // banners are up to 4640 px wide, and odd sizes mustn't be rounded to powers of two).
            // The controller picture on the Controls page follows the same rules, but compressed.
            string unixPath = assetPath.Replace('\\', '/');
            if (unixPath.Contains("/Art/Icon/TV/") || unixPath.Contains("/Resources/Controller/"))
            {
                var art = (TextureImporter)assetImporter;
                art.textureType = TextureImporterType.Default;
                art.textureShape = TextureImporterShape.Texture2D; // never a cubemap
                art.npotScale = TextureImporterNPOTScale.None;
                art.maxTextureSize = 8192;
                art.mipmapEnabled = false;
                art.textureCompression = unixPath.Contains("/Resources/Controller/")
                    ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
                art.alphaIsTransparency = art.DoesSourceTextureHaveAlpha();
                return;
            }
            // Storybook menus (Dec 2026): small pictures drawn for the game, kept crisp.
            if (unixPath.Contains("/Resources/Storybook/"))
            {
                var ui = (TextureImporter)assetImporter;
                ui.textureType = TextureImporterType.Default;
                ui.textureShape = TextureImporterShape.Texture2D; // never a cubemap
                ui.npotScale = TextureImporterNPOTScale.None;
                ui.mipmapEnabled = false;
                ui.wrapMode = TextureWrapMode.Clamp;
                ui.textureCompression = unixPath.Contains("/Page") || unixPath.Contains("/Skins/") || unixPath.Contains("/Shop/") ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed; // (the chapter pages are full pictures)
                ui.alphaIsTransparency = true;
                if (unixPath.Contains("/Page"))
                {
                    // On the web they're "crunched" too: half the download, and they're only seen for a moment.
                    TextureImporterPlatformSettings page = ui.GetPlatformTextureSettings("WebGL");
                    page.overridden = true;
                    page.maxTextureSize = 2048;
                    page.format = TextureImporterFormat.Automatic;
                    page.textureCompression = TextureImporterCompression.Compressed;
                    page.crunchedCompression = true;
                    page.compressionQuality = 90;
                    ui.SetPlatformTextureSettings(page);
                }
                return;
            }
            // The 2017 bird's textures (Nov 2026): the bird now wears the eagle model
            // (CharacterVisual.cs) and the old one only shows if the eagle ever fails to load,
            // so its textures are kept small instead of shipping at full size.
            if (unixPath.Contains("/Materials/Textures/bird/"))
            {
                var old = (TextureImporter)assetImporter;
                old.maxTextureSize = 512;
                foreach (string platform in new[] { "WebGL", "Android", "iPhone", "tvOS", "Standalone" })
                {
                    TextureImporterPlatformSettings p = old.GetPlatformTextureSettings(platform);
                    p.overridden = true;
                    p.maxTextureSize = 512;
                    p.format = TextureImporterFormat.Automatic;
                    old.SetPlatformTextureSettings(p);
                }
                return;
            }
            bool biome = In("Biomes");
            // Dec 2026, Chapter 2: tiling grounds, and big pictures painted over the whole map.
            if (In("Worlds"))
            {
                var world = (TextureImporter)assetImporter;
                bool paint = unixPath.Contains("/Paint_");
                world.textureType = TextureImporterType.Default;
                world.textureShape = TextureImporterShape.Texture2D;
                world.sRGBTexture = true;
                world.npotScale = TextureImporterNPOTScale.ToNearest;
                world.maxTextureSize = 2048;
                world.mipmapEnabled = true;
                world.wrapMode = paint ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                world.anisoLevel = 8;
                TextureImporterPlatformSettings web = world.GetPlatformTextureSettings("WebGL");
                web.overridden = true;
                web.maxTextureSize = 2048;
                web.format = TextureImporterFormat.Automatic;
                web.crunchedCompression = true;  // (a much smaller download)
                web.compressionQuality = 80;
                world.SetPlatformTextureSettings(web);
                return;
            }
            if (!In("Characters/Textures") && !In("Nature/Textures") && !In("Textures") && !biome) return;
            var tex = (TextureImporter)assetImporter;
            tex.maxTextureSize = 4096;
            tex.mipmapEnabled = true;
            tex.alphaIsTransparency = tex.DoesSourceTextureHaveAlpha();
            if (biome)
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.anisoLevel = 8; // ground seen at an angle stays sharp
            }
            foreach (string platform in new[] { "WebGL", "Android", "iPhone" })
            {
                TextureImporterPlatformSettings p = tex.GetPlatformTextureSettings(platform);
                p.overridden = true;
                p.maxTextureSize = platform == "WebGL" && !biome ? 1024 : 2048;
                p.format = TextureImporterFormat.Automatic;
                p.crunchedCompression = platform == "WebGL"; // (Dec 2026: a much smaller download, see BuildOptimizations.cs)
                p.compressionQuality = 80;
                tex.SetPlatformTextureSettings(p);
            }
        }

        void OnPreprocessAudio()
        {
            if (!In("Audio")) return;
            var audio = (AudioImporter)assetImporter;
            audio.forceToMono = true;
            AudioImporterSampleSettings s = audio.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.5f;
            audio.defaultSampleSettings = s;
        }
    }
}
