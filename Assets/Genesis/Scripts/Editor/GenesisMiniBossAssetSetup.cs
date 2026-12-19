#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Genesis.Editor
{
    public static class GenesisMiniBossAssetSetup
    {
        const string GalleryBossDir = "Assets/Genesis/Art/GalleryOnly/Bosses";
        const string RuntimeBossDir = "Assets/Genesis/Art/Runtime/Bosses";
        const string CreaturesAtlasPath = "Assets/Genesis/Art/Runtime/Genesis_Creatures.spriteatlasv2";
        const string CatalogPath = "Assets/Genesis/Data/GenesisVisualCatalog.asset";

        static readonly (string file, string field)[] MiniBossEntries =
        {
            ("Boss_Abyss_Hydra.png",   "abyssMini1"),
            ("Boss_Abyss_Medusa.png",  "abyssMini2"),
            ("Boss_Armored.png",       "volcanicMini1"),
            ("Boss_Abyss.png",         "volcanicMini2"),
            ("Boss_Crystal_Mini.png",  "crystalMini1"),
            ("Boss_Crystal_Elite.png", "crystalMini2"),
        };

        static void ConfigureMiniBossTexture(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (!importer) return;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
            if (importer.maxTextureSize != 512) { importer.maxTextureSize = 512; dirty = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; dirty = true; }

            var texSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(texSettings);
            int w, h;
            importer.GetSourceTextureWidthAndHeight(out w, out h);
            float targetPpu = Mathf.Max(64, Mathf.Max(w, h));
            if (Mathf.Abs(texSettings.spritePixelsPerUnit - targetPpu) > 0.1f ||
                Mathf.Abs(importer.spritePixelsPerUnit - targetPpu) > 0.1f ||
                texSettings.spriteMeshType != SpriteMeshType.FullRect)
            {
                texSettings.spritePixelsPerUnit = targetPpu;
                texSettings.spriteMeshType = SpriteMeshType.FullRect;
                importer.spritePixelsPerUnit = targetPpu;
                importer.SetTextureSettings(texSettings);
                dirty = true;
            }

            var android = importer.GetPlatformTextureSettings("Android");
            if (!android.overridden || android.maxTextureSize != 512 || android.format != TextureImporterFormat.ASTC_6x6)
            {
                android.name = "Android";
                android.overridden = true;
                android.maxTextureSize = 512;
                android.format = TextureImporterFormat.ASTC_6x6;
                android.textureCompression = TextureImporterCompression.Compressed;
                importer.SetPlatformTextureSettings(android);
                dirty = true;
            }

            if (dirty)
                importer.SaveAndReimport();
        }

        [MenuItem("Genesis/Upgrade/3. Move MiniBosses to Runtime & Repack")]
        public static void MoveMiniBossesToRuntimeAndRepack()
        {
            if (!AssetDatabase.IsValidFolder(RuntimeBossDir))
            {
                AssetDatabase.CreateFolder("Assets/Genesis/Art/Runtime", "Bosses");
            }

            int moved = 0;
            int configured = 0;
            foreach (var entry in MiniBossEntries)
            {
                string src = GalleryBossDir + "/" + entry.file;
                string dst = RuntimeBossDir + "/" + entry.file;

                if (File.Exists(src) && !File.Exists(dst))
                {
                    string err = AssetDatabase.MoveAsset(src, dst);
                    if (!string.IsNullOrEmpty(err))
                        throw new InvalidOperationException("Failed to move " + src + " -> " + dst + ": " + err);
                    moved++;
                }

                if (!File.Exists(dst))
                    throw new FileNotFoundException("Mini-boss PNG missing at both GalleryOnly and Runtime: " + entry.file);

                ConfigureMiniBossTexture(dst);
                configured++;
            }

            // Repack Genesis_Creatures.spriteatlasv2 while preserving atlas GUID (Runtime/Bosses is already a packable folder)
            var atlasAsset = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(CreaturesAtlasPath);
            if (atlasAsset)
            {
                AssetDatabase.ImportAsset(CreaturesAtlasPath, ImportAssetOptions.ForceUpdate);
                SpriteAtlasUtility.PackAtlases(new[] { atlasAsset }, EditorUserBuildSettings.activeBuildTarget);
            }

            // Wire abyssMini1..crystalMini2 into GenesisVisualCatalog.asset via SerializedObject
            var catalog = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(CatalogPath);
            if (!catalog)
                throw new InvalidOperationException("GenesisVisualCatalog not found at " + CatalogPath);

            var so = new SerializedObject(catalog);
            int wired = 0;
            foreach (var entry in MiniBossEntries)
            {
                string dst = RuntimeBossDir + "/" + entry.file;
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(dst);
                if (!sp)
                    throw new InvalidOperationException("Sprite failed to load from " + dst);

                var prop = so.FindProperty(entry.field);
                if (prop == null)
                    throw new InvalidOperationException("Missing property '" + entry.field + "' on GenesisVisualCatalog");

                prop.objectReferenceValue = sp;
                wired++;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("GenesisMiniBossAssetSetup complete: moved=" + moved + ", configured=" + configured + ", wired=" + wired + " mini-bosses & repacked Creatures atlas.");
        }
    }
}
#endif
