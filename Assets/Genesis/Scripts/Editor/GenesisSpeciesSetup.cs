#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;

namespace Genesis.Editor
{
    public static class GenesisSpeciesSetup
    {
        const string DataRoot = "Assets/Genesis/Data";
        const string CatalogPath = DataRoot + "/GenesisVisualCatalog.asset";
        const string MainScenePath = "Assets/Genesis/Genesis.unity";
        const string GalleryTowers = "Assets/Genesis/Art/GalleryOnly/Towers";
        const string RuntimeTowers = "Assets/Genesis/Art/Runtime/Towers";
        const string GalleryHybrids = "Assets/Genesis/Art/GalleryOnly/Hybrids";
        const string RuntimeHybrids = "Assets/Genesis/Art/Runtime/Hybrids";
        const string CreaturesAtlasPath = "Assets/Genesis/Art/Runtime/Genesis_Creatures.spriteatlasv2";

        static readonly string[] NewTowerClasses = { "Venom", "Burst", "Guardian" };
        static readonly string[] NewHybridNames = { "BioShield", "FrostBomb", "LifeSeed" };

        static void EnsureFolder(string fullPath)
        {
            if (AssetDatabase.IsValidFolder(fullPath)) return;
            string parent = Path.GetDirectoryName(fullPath).Replace('\\', '/');
            string leaf = Path.GetFileName(fullPath);
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        static GenesisSpecies EnsureSpeciesAsset(
            string fileName,
            string trName,
            string enName,
            int cost,
            float damage,
            float interval,
            float range,
            float slow,
            float splash,
            int atlasIndex,
            Color accent,
            float poisonDps,
            float poisonDuration,
            float bonusVsHeavy,
            float bonusVsSwarm,
            int waveShield,
            float allyDamageAura,
            float auraRadius)
        {
            string path = DataRoot + "/" + fileName + ".asset";
            var sp = AssetDatabase.LoadAssetAtPath<GenesisSpecies>(path);
            if (!sp)
            {
                sp = ScriptableObject.CreateInstance<GenesisSpecies>();
                AssetDatabase.CreateAsset(sp, path);
            }

            sp.turkishName = trName;
            sp.englishName = enName;
            sp.cost = cost;
            sp.damage = damage;
            sp.interval = interval;
            sp.range = range;
            sp.slow = slow;
            sp.splash = splash;
            sp.atlasIndex = atlasIndex;
            sp.accent = accent;
            sp.poisonDps = poisonDps;
            sp.poisonDuration = poisonDuration;
            sp.bonusVsHeavy = bonusVsHeavy;
            sp.bonusVsSwarm = bonusVsSwarm;
            sp.waveShield = waveShield;
            sp.allyDamageAura = allyDamageAura;
            sp.auraRadius = auraRadius;
            EditorUtility.SetDirty(sp);
            return sp;
        }

        static string MoveAssetIfNeeded(string srcPath, string dstPath)
        {
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(dstPath) != null)
                return dstPath;

            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(srcPath) == null)
            {
                Debug.LogWarning("[GenesisSpeciesSetup] Missing asset: " + srcPath);
                return null;
            }

            EnsureFolder(Path.GetDirectoryName(dstPath).Replace('\\', '/'));
            string err = AssetDatabase.MoveAsset(srcPath, dstPath);
            if (!string.IsNullOrEmpty(err))
                throw new InvalidOperationException("MoveAsset failed (" + srcPath + " -> " + dstPath + "): " + err);
            return dstPath;
        }

        static void ConfigureRuntimeSprite(string assetPath, int maxSize = 512)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (!importer) return;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
            if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; dirty = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; dirty = true; }

            var texSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(texSettings);
            importer.GetSourceTextureWidthAndHeight(out int w, out int h);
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
            if (!android.overridden || android.maxTextureSize != maxSize || android.format != TextureImporterFormat.ASTC_6x6)
            {
                android.name = "Android";
                android.overridden = true;
                android.maxTextureSize = maxSize;
                android.format = TextureImporterFormat.ASTC_6x6;
                android.textureCompression = TextureImporterCompression.Compressed;
                importer.SetPlatformTextureSettings(android);
                dirty = true;
            }

            if (dirty) importer.SaveAndReimport();
        }

        static void AssignSpriteArray(SerializedObject so, string propName, Sprite[] sprites)
        {
            var prop = so.FindProperty(propName);
            if (prop == null || !prop.isArray)
            {
                Debug.LogWarning("[GenesisSpeciesSetup] Catalog property missing: " + propName);
                return;
            }
            prop.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }

        static void AssignSpriteField(SerializedObject so, string propName, Sprite sprite)
        {
            var prop = so.FindProperty(propName);
            if (prop == null)
            {
                Debug.LogWarning("[GenesisSpeciesSetup] Catalog property missing: " + propName);
                return;
            }
            prop.objectReferenceValue = sprite;
        }

        [MenuItem("Genesis/Upgrade/1. Setup 6 Species & 6 Hybrids")]
        public static void Setup6SpeciesAnd6Hybrids()
        {
            EnsureFolder(DataRoot);
            EnsureFolder(RuntimeTowers);
            EnsureFolder(RuntimeHybrids);

            // 1. Load legacy species (untouched) and create/update the 3 new species
            var cilia = AssetDatabase.LoadAssetAtPath<GenesisSpecies>(DataRoot + "/Cilia.asset");
            var spore = AssetDatabase.LoadAssetAtPath<GenesisSpecies>(DataRoot + "/Spore.asset");
            var vesper = AssetDatabase.LoadAssetAtPath<GenesisSpecies>(DataRoot + "/Vesper.asset");
            if (!cilia || !spore || !vesper)
                throw new InvalidOperationException("Legacy species assets missing in " + DataRoot);

            var venom = EnsureSpeciesAsset(
                "Venom", "Venom", "Venom",
                cost: 35, damage: 7f, interval: 1.05f, range: 3.2f,
                slow: 0f, splash: 0f, atlasIndex: 3,
                accent: new Color(0.28f, 0.96f, 0.36f, 1f),
                poisonDps: 9f, poisonDuration: 3f, bonusVsHeavy: 1.45f,
                bonusVsSwarm: 0f, waveShield: 0, allyDamageAura: 0f, auraRadius: 0f);

            var burst = EnsureSpeciesAsset(
                "Burst", "Burst", "Burst",
                cost: 40, damage: 18f, interval: 1.55f, range: 3.0f,
                slow: 0f, splash: 1.55f, atlasIndex: 4,
                accent: new Color(1f, 0.45f, 0.14f, 1f),
                poisonDps: 0f, poisonDuration: 0f, bonusVsHeavy: 0f,
                bonusVsSwarm: 1.55f, waveShield: 0, allyDamageAura: 0f, auraRadius: 0f);

            var guardian = EnsureSpeciesAsset(
                "Guardian", "Guardian", "Guardian",
                cost: 30, damage: 5f, interval: 1.15f, range: 2.9f,
                slow: 0f, splash: 0f, atlasIndex: 5,
                accent: new Color(0.32f, 0.98f, 0.78f, 1f),
                poisonDps: 0f, poisonDuration: 0f, bonusVsHeavy: 0f,
                bonusVsSwarm: 0f, waveShield: 1, allyDamageAura: 0.18f, auraRadius: 3.5f);

            // 2. Move 15 tower PNGs & 3 hybrid PNGs (preserving GUIDs so GENESIS_VisualGallery stays intact)
            int moved = 0;
            var venomTiers = new Sprite[5];
            var burstTiers = new Sprite[5];
            var guardianTiers = new Sprite[5];

            for (int c = 0; c < NewTowerClasses.Length; c++)
            {
                string cls = NewTowerClasses[c];
                Sprite[] targetArr = c == 0 ? venomTiers : c == 1 ? burstTiers : guardianTiers;
                for (int lv = 1; lv <= 5; lv++)
                {
                    string file = "Tower_" + cls + "_Lv" + lv + ".png";
                    string src = GalleryTowers + "/" + file;
                    string dst = RuntimeTowers + "/" + file;
                    bool existed = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(dst) != null;
                    string finalPath = MoveAssetIfNeeded(src, dst);
                    if (!string.IsNullOrEmpty(finalPath))
                    {
                        if (!existed) moved++;
                        ConfigureRuntimeSprite(finalPath, 512);
                        targetArr[lv - 1] = AssetDatabase.LoadAssetAtPath<Sprite>(finalPath);
                    }
                }
            }

            var hybridSprites = new Sprite[3];
            for (int h = 0; h < NewHybridNames.Length; h++)
            {
                string file = "Hybrid_" + NewHybridNames[h] + ".png";
                string src = GalleryHybrids + "/" + file;
                string dst = RuntimeHybrids + "/" + file;
                bool existed = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(dst) != null;
                string finalPath = MoveAssetIfNeeded(src, dst);
                if (!string.IsNullOrEmpty(finalPath))
                {
                    if (!existed) moved++;
                    ConfigureRuntimeSprite(finalPath, 512);
                    hybridSprites[h] = AssetDatabase.LoadAssetAtPath<Sprite>(finalPath);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 3. Repack Genesis_Creatures.spriteatlasv2 (keeps existing GUID & folder packables)
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(CreaturesAtlasPath);
            if (atlas)
            {
                SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget);
                AssetDatabase.ImportAsset(CreaturesAtlasPath, ImportAssetOptions.ForceUpdate);
            }
            else
            {
                Debug.LogWarning("[GenesisSpeciesSetup] SpriteAtlas not found at " + CreaturesAtlasPath);
            }

            // 4. Populate GenesisVisualCatalog.asset via SerializedObject
            var catalog = AssetDatabase.LoadAssetAtPath<GenesisVisualCatalog>(CatalogPath);
            if (catalog)
            {
                var catSo = new SerializedObject(catalog);
                AssignSpriteArray(catSo, "venomTiers", venomTiers);
                AssignSpriteArray(catSo, "burstTiers", burstTiers);
                AssignSpriteArray(catSo, "guardianTiers", guardianTiers);
                AssignSpriteField(catSo, "hybridBioShield", hybridSprites[0]);
                AssignSpriteField(catSo, "hybridFrostBomb", hybridSprites[1]);
                AssignSpriteField(catSo, "hybridLifeSeed", hybridSprites[2]);
                catSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
            }
            else
            {
                Debug.LogWarning("[GenesisSpeciesSetup] Catalog not found at " + CatalogPath);
            }

            // 5. Wire species[0..5] in Assets/Genesis/Genesis.unity
            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            var battle = UnityEngine.Object.FindAnyObjectByType<GenesisBattle>();
            if (!battle) throw new InvalidOperationException("GenesisBattle not found in " + MainScenePath);

            var battleSo = new SerializedObject(battle);
            var speciesProp = battleSo.FindProperty("species");
            if (speciesProp == null || !speciesProp.isArray)
                throw new InvalidOperationException("species array property not found on GenesisBattle");

            GenesisSpecies[] allSix = { cilia, spore, vesper, venom, burst, guardian };
            speciesProp.arraySize = allSix.Length;
            for (int i = 0; i < allSix.Length; i++)
                speciesProp.GetArrayElementAtIndex(i).objectReferenceValue = allSix[i];

            battleSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(battle);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            AssetDatabase.SaveAssets();
            Debug.Log("[GenesisSpeciesSetup] Done: 6 species wired, moved=" + moved + " PNGs to Runtime, catalog updated, Creatures atlas repacked.");
        }
    }
}
#endif
