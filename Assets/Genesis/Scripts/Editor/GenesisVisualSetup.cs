#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;

namespace Genesis.Editor
{
    public static class GenesisVisualSetup
    {
        const string ArtRoot = "Assets/Genesis/Art";
        const string RtRoot = ArtRoot + "/Runtime";
        const string GlRoot = ArtRoot + "/GalleryOnly";
        const string MatRoot = ArtRoot + "/Materials";
        const string GalleryRoot = "Assets/Genesis/Gallery";
        const string GalleryPrefabRoot = GalleryRoot + "/Prefabs";
        const string GalleryMatRoot = GalleryRoot + "/Materials";
        const string GalleryScenePath = GalleryRoot + "/GENESIS_VisualGallery.unity";
        const string CatalogPath = "Assets/Genesis/Data/GenesisVisualCatalog.asset";
        const string MainScenePath = "Assets/Genesis/Genesis.unity";

        static void EnsureFolder(string fullPath)
        {
            if (AssetDatabase.IsValidFolder(fullPath)) return;
            string parent = Path.GetDirectoryName(fullPath).Replace('\\', '/');
            string leaf = Path.GetFileName(fullPath);
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        static void ConfigureTexture(string assetPath, bool isBiome, bool isRuntime, int maxSize)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (!importer) return;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
            if (importer.sRGBTexture != true) { importer.sRGBTexture = true; dirty = true; }
            if (importer.alphaIsTransparency != (!isBiome)) { importer.alphaIsTransparency = !isBiome; dirty = true; }
            if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; dirty = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; dirty = true; }

            var texSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(texSettings);
            float targetPpu = 100f;
            if (!isBiome)
            {
                int w, h;
                importer.GetSourceTextureWidthAndHeight(out w, out h);
                targetPpu = Mathf.Max(64, Mathf.Max(w, h));
            }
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

            if (isRuntime)
            {
                var android = importer.GetPlatformTextureSettings("Android");
                bool needAndroid = !android.overridden || android.maxTextureSize != maxSize || android.format != TextureImporterFormat.ASTC_6x6;
                if (needAndroid)
                {
                    android.name = "Android";
                    android.overridden = true;
                    android.maxTextureSize = maxSize;
                    android.format = TextureImporterFormat.ASTC_6x6;
                    android.textureCompression = TextureImporterCompression.Compressed;
                    importer.SetPlatformTextureSettings(android);
                    dirty = true;
                }
            }

            if (dirty)
                importer.SaveAndReimport();
        }

        static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
        static Texture2D LoadTex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        static Material EnsureMaterial(string path, string shaderName, Texture tex = null, Color? tint = null)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find(shaderName);
            if (!shader) shader = Shader.Find("Sprites/Default");
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            if (tex)
            {
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            }
            if (tint.HasValue)
            {
                if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", tint.Value);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void CreateOrUpdateAtlas(string atlasPath, string[] folderPaths)
        {
            var packables = new List<UnityEngine.Object>();
            foreach (var fp in folderPaths)
            {
                var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(fp);
                if (folder) packables.Add(folder);
            }

            var existing = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            if (existing)
            {
                AssetDatabase.DeleteAsset(atlasPath);
            }

            var atlas = new SpriteAtlasAsset();
            atlas.Add(packables.ToArray());
            SpriteAtlasAsset.Save(atlas, atlasPath);
            AssetDatabase.ImportAsset(atlasPath, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(atlasPath) as SpriteAtlasImporter;
            if (importer)
            {
                importer.includeInBuild = true;
                importer.packingSettings = new SpriteAtlasPackingSettings
                {
                    blockOffset = 1,
                    enableRotation = false,
                    enableTightPacking = false,
                    enableAlphaDilation = false,
                    padding = 4
                };
                importer.textureSettings = new SpriteAtlasTextureSettings
                {
                    readable = false,
                    generateMipMaps = false,
                    sRGB = true,
                    filterMode = FilterMode.Bilinear
                };
                importer.SetPlatformSettings(new TextureImporterPlatformSettings
                {
                    name = "Android",
                    overridden = true,
                    maxTextureSize = 2048,
                    format = TextureImporterFormat.ASTC_6x6,
                    textureCompression = TextureImporterCompression.Compressed
                });
                importer.SaveAndReimport();
            }
        }

        [MenuItem("Genesis/Visuals/1. Configure & Wire Visuals")]
        public static void ConfigureAndWireVisuals()
        {
            EnsureFolder(MatRoot);
            EnsureFolder(GalleryMatRoot);

            // Configure all 48 Runtime + 30 GalleryOnly textures
            string[] rtFolders = {
                RtRoot + "/Biomes", RtRoot + "/Bosses", RtRoot + "/Enemies",
                RtRoot + "/Towers", RtRoot + "/Hybrids", RtRoot + "/VFX"
            };
            int configured = 0;
            foreach (var folder in rtFolders)
            {
                if (!Directory.Exists(folder)) continue;
                bool isBiome = folder.EndsWith("/Biomes");
                int maxSize = isBiome ? 1024 : (folder.EndsWith("/Enemies") || folder.EndsWith("/VFX")) ? 256 : 512;
                foreach (var file in Directory.GetFiles(folder, "*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    ConfigureTexture(assetPath, isBiome, true, maxSize);
                    configured++;
                }
            }

            string[] glFolders = {
                GlRoot + "/Biomes", GlRoot + "/Bosses", GlRoot + "/Towers", GlRoot + "/Hybrids"
            };
            foreach (var folder in glFolders)
            {
                if (!Directory.Exists(folder)) continue;
                bool isBiome = folder.EndsWith("/Biomes");
                foreach (var file in Directory.GetFiles(folder, "*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    ConfigureTexture(assetPath, isBiome, false, 512);
                    configured++;
                }
            }

            // Materials
            var additiveMat = EnsureMaterial(MatRoot + "/Genesis_VFX_Additive.mat", "Legacy Shaders/Particles/Additive", null, new Color(0.5f, 0.5f, 0.5f, 0.5f));
            EnsureMaterial(MatRoot + "/Genesis_VFX_Alpha.mat", "Sprites/Default");

            // SpriteAtlases (Runtime only — GalleryOnly stays excluded from mobile builds)
            CreateOrUpdateAtlas(RtRoot + "/Genesis_Creatures.spriteatlasv2", new[] {
                RtRoot + "/Bosses", RtRoot + "/Enemies", RtRoot + "/Towers", RtRoot + "/Hybrids"
            });
            CreateOrUpdateAtlas(RtRoot + "/Genesis_VFX.spriteatlasv2", new[] {
                RtRoot + "/VFX"
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Create/Update GenesisVisualCatalog.asset
            var catalog = AssetDatabase.LoadAssetAtPath<GenesisVisualCatalog>(CatalogPath);
            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<GenesisVisualCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.abyssBg = LoadSprite(RtRoot + "/Biomes/BG_Abyss_01.png");
            catalog.volcanicBg = LoadSprite(RtRoot + "/Biomes/BG_Volcanic_01.png");
            catalog.crystalBg = LoadSprite(RtRoot + "/Biomes/BG_Crystal_03.png");

            catalog.abyssBoss = LoadSprite(RtRoot + "/Bosses/Boss_Abyss_Leviathan.png");
            catalog.volcanicBoss = LoadSprite(RtRoot + "/Bosses/Boss_Volcanic.png");
            catalog.crystalBoss = LoadSprite(RtRoot + "/Bosses/Boss_Crystal.png");

            catalog.abyssEnemies = new[] {
                LoadSprite(RtRoot + "/Enemies/Enemy_Abyss_Standard.png"),
                LoadSprite(RtRoot + "/Enemies/Enemy_Abyss_Fast.png"),
                LoadSprite(RtRoot + "/Enemies/Enemy_Abyss_Swarm.png"),
                LoadSprite(RtRoot + "/Enemies/Enemy_Abyss_Tank.png"),
            };
            catalog.volcanicEnemies = new[] {
                LoadSprite(RtRoot + "/Enemies/Enemy_Volcanic_Standard.png"),
                LoadSprite(RtRoot + "/Enemies/Enemy_Volcanic_Fast.png"),
                LoadSprite(RtRoot + "/Enemies/Enemy_Volcanic_Swarm.png"),
                LoadSprite(RtRoot + "/Enemies/Enemy_Volcanic_Tank.png"),
            };
            catalog.crystalEnemies = new[] {
                LoadSprite(RtRoot + "/Enemies/Enemy_Crystal_Standard.png"),
                LoadSprite(RtRoot + "/Enemies/Enemy_Crystal_Fast.png"),
                LoadSprite(RtRoot + "/Enemies/Enemy_Crystal_Swarm.png"),
                LoadSprite(RtRoot + "/Enemies/Enemy_Crystal_Tank.png"),
            };

            catalog.ciliumTiers = new Sprite[5];
            catalog.sporeTiers = new Sprite[5];
            catalog.vesperTiers = new Sprite[5];
            for (int lv = 1; lv <= 5; lv++)
            {
                catalog.ciliumTiers[lv - 1] = LoadSprite(RtRoot + "/Towers/Tower_Tesla_Lv" + lv + ".png");
                catalog.sporeTiers[lv - 1] = LoadSprite(RtRoot + "/Towers/Tower_Spore_Lv" + lv + ".png");
                catalog.vesperTiers[lv - 1] = LoadSprite(RtRoot + "/Towers/Tower_Frost_Lv" + lv + ".png");
            }

            catalog.hybridMira = LoadSprite(RtRoot + "/Hybrids/Hybrid_ToxicBloom.png");
            catalog.hybridLumen = LoadSprite(RtRoot + "/Hybrids/Hybrid_CryoStorm.png");
            catalog.hybridAster = LoadSprite(RtRoot + "/Hybrids/Hybrid_PlasmaCore.png");

            catalog.vfxTesla = LoadSprite(RtRoot + "/VFX/VFX_Tesla.png");
            catalog.vfxSpore = LoadSprite(RtRoot + "/VFX/VFX_Spore.png");
            catalog.vfxFrost = LoadSprite(RtRoot + "/VFX/VFX_Frost.png");
            catalog.vfxBurst = LoadSprite(RtRoot + "/VFX/VFX_Burst.png");
            catalog.vfxVenom = LoadSprite(RtRoot + "/VFX/VFX_Venom.png");
            catalog.vfxGuardian = LoadSprite(RtRoot + "/VFX/VFX_Guardian.png");
            catalog.vfxSpawn = LoadSprite(RtRoot + "/VFX/VFX_Spawn.png");
            catalog.vfxFusion = LoadSprite(RtRoot + "/VFX/VFX_Fusion.png");
            catalog.vfxEvolution = LoadSprite(RtRoot + "/VFX/VFX_Evolution.png");
            catalog.vfxApexEvolution = LoadSprite(RtRoot + "/VFX/VFX_ApexEvolution.png");
            catalog.vfxMutation = LoadSprite(RtRoot + "/VFX/VFX_Mutation.png");
            catalog.vfxDissolve = LoadSprite(RtRoot + "/VFX/VFX_Dissolve.png");
            catalog.vfxAdditiveMaterial = additiveMat;
            EditorUtility.SetDirty(catalog);

            // Wire Genesis.unity -> Genesis Colony
            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            var battle = UnityEngine.Object.FindAnyObjectByType<GenesisBattle>();
            if (!battle) throw new InvalidOperationException("GenesisBattle not found in " + MainScenePath);

            var so = new SerializedObject(battle);
            so.FindProperty("visuals").objectReferenceValue = catalog;
            so.FindProperty("abyssBackground").objectReferenceValue = catalog.abyssBg;
            so.FindProperty("volcanicBackground").objectReferenceValue = catalog.volcanicBg;
            so.FindProperty("crystalBackground").objectReferenceValue = catalog.crystalBg;
            so.FindProperty("ciliumArt").objectReferenceValue = catalog.ciliumTiers[0];
            so.FindProperty("sporeArt").objectReferenceValue = catalog.sporeTiers[0];
            so.FindProperty("vesperArt").objectReferenceValue = catalog.vesperTiers[0];
            so.FindProperty("enemyArt").objectReferenceValue = catalog.abyssEnemies[0];
            so.FindProperty("bossArt").objectReferenceValue = catalog.abyssBoss;
            so.FindProperty("miraArt").objectReferenceValue = catalog.hybridMira;
            so.FindProperty("lumenArt").objectReferenceValue = catalog.hybridLumen;
            so.FindProperty("asterArt").objectReferenceValue = catalog.hybridAster;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(battle);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            AssetDatabase.SaveAssets();
            Debug.Log("GenesisVisualSetup complete: configured=" + configured + " PNGs, 2 SpriteAtlases, catalog & Genesis.unity wired.");
        }

        static TextMesh MakeLabel(Transform parent, string text, Vector3 localPos, int fontSize, Color color, TextAnchor anchor = TextAnchor.UpperCenter, float charSize = 0.08f)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = fontSize;
            tm.characterSize = charSize;
            tm.color = color;
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            return tm;
        }

        static GameObject SavePrefab(GameObject temp, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            UnityEngine.Object.DestroyImmediate(temp);
            return prefab;
        }

        static GameObject CreateBiomePrefab(string name, string spritePath, bool selected)
        {
            var sp = LoadSprite(spritePath);
            var go = new GameObject(name);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = 0;
            if (sp)
            {
                float s = 3.2f / Mathf.Max(0.01f, sp.bounds.size.x);
                go.transform.localScale = new Vector3(s, s, 1f);
            }
            if (selected)
            {
                var frame = new GameObject("SelectionBorder");
                frame.transform.SetParent(go.transform, false);
                var lr = frame.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.loop = true;
                lr.startWidth = lr.endWidth = 0.14f;
                lr.startColor = lr.endColor = new Color(0.37f, 0.95f, 0.82f, 1f);
                lr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MatRoot + "/Genesis_VFX_Alpha.mat");
                lr.sortingOrder = 2;
                float hw = sp ? sp.bounds.extents.x + 0.25f : 7.8f;
                float hh = sp ? sp.bounds.extents.y + 0.25f : 13.8f;
                lr.positionCount = 4;
                lr.SetPositions(new[] { new Vector3(-hw, -hh, 0), new Vector3(hw, -hh, 0), new Vector3(hw, hh, 0), new Vector3(-hw, hh, 0) });
            }
            return SavePrefab(go, GalleryPrefabRoot + "/Biomes/" + name + ".prefab");
        }

        static GameObject CreateCreaturePrefab(string category, string name, string spritePath, GenesisBioAnimator.Kind kind, int tier, Color accent, float scale)
        {
            var sp = LoadSprite(spritePath);
            var addMat = AssetDatabase.LoadAssetAtPath<Material>(MatRoot + "/Genesis_VFX_Additive.mat");
            var catalog = AssetDatabase.LoadAssetAtPath<GenesisVisualCatalog>(CatalogPath);

            var root = new GameObject(name);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * scale;
            var body = visual.AddComponent<SpriteRenderer>();
            body.sprite = sp;
            body.sortingOrder = 5;

            var col = root.AddComponent<CircleCollider2D>();
            col.radius = scale * 0.42f;
            col.isTrigger = true;

            Transform auraT = null;
            SpriteRenderer auraSr = null;
            Transform secT = null;
            SpriteRenderer secSr = null;

            if (kind == GenesisBioAnimator.Kind.Tower || kind == GenesisBioAnimator.Kind.Boss || kind == GenesisBioAnimator.Kind.Hybrid)
            {
                var aura = new GameObject("BioAura");
                aura.transform.SetParent(root.transform, false);
                aura.transform.localScale = Vector3.one * scale * (kind == GenesisBioAnimator.Kind.Boss ? 1.32f : (0.98f + tier * 0.14f));
                auraSr = aura.AddComponent<SpriteRenderer>();
                auraSr.sprite = tier >= 5 && catalog && catalog.vfxApexEvolution ? catalog.vfxApexEvolution
                    : tier >= 4 && catalog && catalog.vfxMutation ? catalog.vfxMutation
                    : tier >= 3 && catalog && catalog.vfxSpawn ? catalog.vfxSpawn
                    : catalog && catalog.vfxSpawn ? catalog.vfxSpawn : sp;
                auraSr.color = new Color(accent.r, accent.g, accent.b, kind == GenesisBioAnimator.Kind.Boss ? 0.45f : (0.14f + tier * 0.11f));
                auraSr.sortingOrder = 2;
                if (addMat) auraSr.sharedMaterial = addMat;
                auraT = aura.transform;

                if (tier >= 3 || kind == GenesisBioAnimator.Kind.Hybrid || kind == GenesisBioAnimator.Kind.Boss)
                {
                    var sec = new GameObject("HarmonicRing");
                    sec.transform.SetParent(root.transform, false);
                    sec.transform.localScale = Vector3.one * scale * (tier >= 5 ? 1.48f : 1.24f);
                    secSr = sec.AddComponent<SpriteRenderer>();
                    secSr.sprite = catalog && catalog.vfxFusion ? catalog.vfxFusion : auraSr.sprite;
                    secSr.color = tier >= 5 ? new Color(1f, 0.82f, 0.34f, 0.55f) : new Color(accent.r, accent.g, accent.b, 0.34f);
                    secSr.sortingOrder = 1;
                    if (addMat) secSr.sharedMaterial = addMat;
                    secT = sec.transform;
                }

                // Ambient energy motes on high-tier towers (Lv4-5) so evolution stands out dramatically
                if (kind == GenesisBioAnimator.Kind.Tower && tier >= 4 && catalog && catalog.vfxSpawn)
                {
                    var psGo = new GameObject("TierMotes");
                    psGo.transform.SetParent(root.transform, false);
                    var ps = psGo.AddComponent<ParticleSystem>();
                    var main = ps.main;
                    main.loop = true;
                    main.startLifetime = tier == 5 ? 1.35f : 1.1f;
                    main.startSpeed = tier == 5 ? 0.45f : 0.30f;
                    main.startSize = tier == 5 ? 0.24f : 0.18f;
                    main.maxParticles = tier == 5 ? 16 : 10;
                    main.startColor = tier == 5 ? new Color(1f, 0.85f, 0.35f, 0.9f) : accent;
                    var em = ps.emission;
                    em.rateOverTime = tier == 5 ? 10f : 6f;
                    var sh = ps.shape;
                    sh.shapeType = ParticleSystemShapeType.Circle;
                    sh.radius = scale * 0.42f;
                    var psr = psGo.GetComponent<ParticleSystemRenderer>();
                    psr.sharedMaterial = addMat;
                    psr.sortingOrder = 6;
                }
            }

            var anim = root.AddComponent<GenesisBioAnimator>();
            anim.kind = kind;
            anim.tier = tier;
            anim.visualRoot = visual.transform;
            anim.bodyRenderer = body;
            anim.auraRoot = auraT;
            anim.auraRenderer = auraSr;
            anim.secondaryRing = secT;
            anim.secondaryRenderer = secSr;
            anim.accentColor = accent;
            anim.breatheAmp = kind == GenesisBioAnimator.Kind.Boss ? 0.055f : 0.042f + tier * 0.004f;
            anim.swayAngle = kind == GenesisBioAnimator.Kind.Enemy ? 6.5f : 3.2f;
            anim.floatAmp = kind == GenesisBioAnimator.Kind.Enemy ? 0.08f : kind == GenesisBioAnimator.Kind.Boss ? 0.11f : 0.03f;
            anim.auraSpinSpeed = 20f + tier * 12f;
            anim.previewInEditMode = true;

            return SavePrefab(root, GalleryPrefabRoot + "/" + category + "/" + name + ".prefab");
        }

        static GameObject CreateVfxPrefab(string name, string spritePath, Color tint, float speed, float spin, float startSize, float endSize, int rate)
        {
            var tex = LoadTex(spritePath);
            var mat = EnsureMaterial(GalleryMatRoot + "/" + name + "_Mat.mat", "Legacy Shaders/Particles/Additive", tex, new Color(0.55f, 0.55f, 0.55f, 0.65f));

            var root = new GameObject(name);

            var psGo = new GameObject("Particles");
            psGo.transform.SetParent(root.transform, false);
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.duration = 2.0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.8f, startSize * 1.15f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = tint;
            main.maxParticles = 14;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var em = ps.emission;
            em.rateOverTime = rate;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.25f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.25f),
                new Keyframe(0.35f, endSize / Mathf.Max(0.1f, startSize)),
                new Keyframe(1f, 0.1f)));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(tint, 0f), new GradientColorKey(Color.white, 0.45f), new GradientColorKey(tint, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = spin * Mathf.Deg2Rad;

            var renderer = psGo.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = 5;

            var preview = root.AddComponent<GenesisGalleryVfxPreview>();
            preview.ps = ps;
            preview.previewInEditMode = true;
            preview.loopDuration = 2.4f;

            return SavePrefab(root, GalleryPrefabRoot + "/VFX/" + name + ".prefab");
        }

        static GameObject PlacePrefab(GameObject prefab, Transform parent, Vector3 pos, string caption, Color captionColor, float labelYOffset)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.localPosition = pos;
            MakeLabel(inst.transform, caption, new Vector3(0f, labelYOffset, 0f), 26, captionColor, TextAnchor.UpperCenter, 0.068f);
            return inst;
        }

        [MenuItem("Genesis/Visuals/2. Build Visual Gallery")]
        public static void BuildVisualGallery()
        {
            EnsureFolder(GalleryRoot);
            EnsureFolder(GalleryPrefabRoot);
            EnsureFolder(GalleryMatRoot);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, -2f, -20f);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 18f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.025f, 0.042f, 0.07f, 1f);
            cam.allowHDR = false;
            cam.allowMSAA = false;

            var root = new GameObject("VisualGallery");
            Color headerColor = new Color(0.37f, 0.95f, 0.82f, 1f);
            Color activeColor = new Color(0.55f, 1f, 0.72f, 1f);
            Color altColor = new Color(0.84f, 0.86f, 0.92f, 1f);
            Color warnColor = new Color(1f, 0.65f, 0.35f, 1f);

            // 1. BIOMES (9)
            float y = 16f;
            MakeLabel(root.transform, "1 · BİYOM ARKA PLANLARI (3 SEÇİLİ + 6 ALTERNATİF)", new Vector3(0f, y + 4.3f, 0f), 40, headerColor, TextAnchor.MiddleCenter, 0.12f);
            var bgs = new (string name, string path, bool sel, string tag)[] {
                ("BG_Abyss_01",    RtRoot + "/Biomes/BG_Abyss_01.png",    true,  "Abisal 01 [SEÇİLİ]"),
                ("BG_Abyss_02",    GlRoot + "/Biomes/BG_Abyss_02.png",    false, "Abisal 02 [ALT]"),
                ("BG_Abyss_03",    GlRoot + "/Biomes/BG_Abyss_03.png",    false, "Abisal 03 [ALT]"),
                ("BG_Volcanic_01", RtRoot + "/Biomes/BG_Volcanic_01.png", true,  "Volkanik 01 [SEÇİLİ]"),
                ("BG_Volcanic_02", GlRoot + "/Biomes/BG_Volcanic_02.png", false, "Volkanik 02 [ALT]"),
                ("BG_Volcanic_03", GlRoot + "/Biomes/BG_Volcanic_03.png", false, "Volkanik 03 [ALT]"),
                ("BG_Crystal_03",  RtRoot + "/Biomes/BG_Crystal_03.png",  true,  "Kristal 03 [SEÇİLİ]"),
                ("BG_Crystal_01",  GlRoot + "/Biomes/BG_Crystal_01.png",  false, "Kristal 01 [ALT]"),
                ("BG_Crystal_02",  GlRoot + "/Biomes/BG_Crystal_02.png",  false, "Kristal 02 [ALT]"),
            };
            var bgGroup = new GameObject("01_Biomes").transform;
            bgGroup.SetParent(root.transform, false);
            for (int i = 0; i < bgs.Length; i++)
            {
                var p = CreateBiomePrefab(bgs[i].name, bgs[i].path, bgs[i].sel);
                float x = (i - 4f) * 3.85f;
                PlacePrefab(p, bgGroup, new Vector3(x, y, 0f), bgs[i].tag, bgs[i].sel ? activeColor : altColor, -3.2f);
            }

            // 2. ENEMIES (12)
            y = 7.5f;
            MakeLabel(root.transform, "2 · NORMAL DÜŞMANLAR (Biyom × Standart / Hızlı / Sürü / Tank)", new Vector3(0f, y + 2.3f, 0f), 40, headerColor, TextAnchor.MiddleCenter, 0.12f);
            var enemyGroup = new GameObject("02_Enemies").transform;
            enemyGroup.SetParent(root.transform, false);
            string[] eBiomes = { "Abyss", "Volcanic", "Crystal" };
            string[] eTypes = { "Standard", "Fast", "Swarm", "Tank" };
            Color[] eCols = { new Color(0.35f, 0.95f, 0.88f), new Color(1f, 0.48f, 0.3f), new Color(0.76f, 0.56f, 1f) };
            for (int b = 0; b < 3; b++)
            {
                for (int t = 0; t < 4; t++)
                {
                    int idx = b * 4 + t;
                    string en = "Enemy_" + eBiomes[b] + "_" + eTypes[t];
                    var p = CreateCreaturePrefab("Enemies", en, RtRoot + "/Enemies/" + en + ".png", GenesisBioAnimator.Kind.Enemy, 1, eCols[b], 2.0f);
                    float x = (idx - 5.5f) * 2.85f;
                    PlacePrefab(p, enemyGroup, new Vector3(x, y, 0f), eBiomes[b] + "\n" + eTypes[t], activeColor, -1.25f);
                }
            }

            // 3. BOSSES (9)
            y = 1.6f;
            MakeLabel(root.transform, "3 · BOSSLAR (3 SEÇİLİ + 6 ALTERNATİF / GALERİ)", new Vector3(0f, y + 2.8f, 0f), 40, headerColor, TextAnchor.MiddleCenter, 0.12f);
            var bossGroup = new GameObject("03_Bosses").transform;
            bossGroup.SetParent(root.transform, false);
            var bosses = new (string name, string path, string tag, Color accent, bool sel, bool warn)[] {
                ("Boss_Abyss_Leviathan", RtRoot + "/Bosses/Boss_Abyss_Leviathan.png", "Abyss Leviathan\n[SEÇİLİ]", new Color(0.3f, 0.95f, 0.9f), true, false),
                ("Boss_Volcanic",        RtRoot + "/Bosses/Boss_Volcanic.png",        "Volcanic\n[SEÇİLİ]", new Color(1f, 0.42f, 0.2f), true, false),
                ("Boss_Crystal",         RtRoot + "/Bosses/Boss_Crystal.png",         "Crystal\n[SEÇİLİ]", new Color(0.76f, 0.56f, 1f), true, false),
                ("Boss_Abyss",           GlRoot + "/Bosses/Boss_Abyss.png",           "Boss_Abyss\n[YANLIŞ İSİM: Volkanik]", new Color(1f, 0.35f, 0.2f), false, true),
                ("Boss_Abyss_Hydra",     GlRoot + "/Bosses/Boss_Abyss_Hydra.png",     "Abyss Hydra\n[ALT]", new Color(0.3f, 0.9f, 0.85f), false, false),
                ("Boss_Abyss_Medusa",    GlRoot + "/Bosses/Boss_Abyss_Medusa.png",    "Abyss Medusa\n[ALT]", new Color(0.35f, 0.95f, 0.9f), false, false),
                ("Boss_Armored",         GlRoot + "/Bosses/Boss_Armored.png",         "Armored\n[ALT]", new Color(1f, 0.5f, 0.3f), false, false),
                ("Boss_Crystal_Elite",   GlRoot + "/Bosses/Boss_Crystal_Elite.png",   "Crystal Elite\n[ALT]", new Color(0.76f, 0.56f, 1f), false, false),
                ("Boss_Crystal_Mini",    GlRoot + "/Bosses/Boss_Crystal_Mini.png",    "Crystal Mini\n[ALT]", new Color(0.76f, 0.56f, 1f), false, false),
            };
            for (int i = 0; i < bosses.Length; i++)
            {
                var p = CreateCreaturePrefab("Bosses", bosses[i].name, bosses[i].path, GenesisBioAnimator.Kind.Boss, 5, bosses[i].accent, 2.85f);
                float x = (i - 4f) * 3.85f;
                PlacePrefab(p, bossGroup, new Vector3(x, y, 0f), bosses[i].tag, bosses[i].warn ? warnColor : bosses[i].sel ? activeColor : altColor, -1.8f);
            }

            // 4. TOWERS (6 classes x Lv1-5 = 30)
            y = -5.4f;
            MakeLabel(root.transform, "4 · SAVUNMA CANLILARI — 6 SINIF × Lv1–Lv5 (Edit Mode Canlı Animasyon)", new Vector3(0f, y + 2.6f, 0f), 40, headerColor, TextAnchor.MiddleCenter, 0.12f);
            var towerGroup = new GameObject("04_Towers").transform;
            towerGroup.SetParent(root.transform, false);
            var tClasses = new (string prefix, string folder, string title, bool active, Color accent)[] {
                ("Tower_Tesla",    RtRoot + "/Towers", "TESLA (Silyum)\n[AKTİF]",       true,  new Color(0.38f, 0.88f, 1f)),
                ("Tower_Spore",    RtRoot + "/Towers", "SPORE (Spor Zırhı)\n[AKTİF]",   true,  new Color(0.86f, 0.98f, 0.35f)),
                ("Tower_Frost",    RtRoot + "/Towers", "FROST (Vesper)\n[AKTİF]",        true,  new Color(0.55f, 0.92f, 1f)),
                ("Tower_Burst",    GlRoot + "/Towers", "BURST\n[GALERİ]",                false, new Color(1f, 0.45f, 0.25f)),
                ("Tower_Venom",    GlRoot + "/Towers", "VENOM\n[GALERİ]",                false, new Color(0.55f, 1f, 0.32f)),
                ("Tower_Guardian", GlRoot + "/Towers", "GUARDIAN\n[GALERİ]",             false, new Color(0.45f, 0.96f, 0.78f)),
            };
            for (int c = 0; c < tClasses.Length; c++)
            {
                float rowY = y - c * 3.15f;
                MakeLabel(towerGroup, tClasses[c].title, new Vector3(-9.5f, rowY + 0.3f, 0f), 30, tClasses[c].active ? activeColor : altColor, TextAnchor.MiddleRight, 0.085f);
                for (int lv = 1; lv <= 5; lv++)
                {
                    string tn = tClasses[c].prefix + "_Lv" + lv;
                    var p = CreateCreaturePrefab("Towers", tn, tClasses[c].folder + "/" + tn + ".png", GenesisBioAnimator.Kind.Tower, lv, tClasses[c].accent, 2.05f + (lv - 1) * 0.06f);
                    float x = (lv - 3f) * 3.2f;
                    PlacePrefab(p, towerGroup, new Vector3(x, rowY, 0f), "Lv " + lv, tClasses[c].active ? activeColor : altColor, -1.2f);
                }
            }

            // 5. HYBRIDS (6)
            y = -26.5f;
            MakeLabel(root.transform, "5 · MELEZ CANLILAR (3 AKTİF + 3 GELECEK / GALERİ)", new Vector3(0f, y + 2.5f, 0f), 40, headerColor, TextAnchor.MiddleCenter, 0.12f);
            var hybGroup = new GameObject("05_Hybrids").transform;
            hybGroup.SetParent(root.transform, false);
            var hybrids = new (string name, string path, string tag, bool active, Color accent)[] {
                ("Hybrid_ToxicBloom", RtRoot + "/Hybrids/Hybrid_ToxicBloom.png", "ToxicBloom\n(Mira · AKTİF)",   true,  new Color(0.65f, 1f, 0.35f)),
                ("Hybrid_CryoStorm",  RtRoot + "/Hybrids/Hybrid_CryoStorm.png",  "CryoStorm\n(Lümen · AKTİF)",   true,  new Color(0.5f, 0.92f, 1f)),
                ("Hybrid_PlasmaCore", RtRoot + "/Hybrids/Hybrid_PlasmaCore.png", "PlasmaCore\n(Aster · AKTİF)",  true,  new Color(1f, 0.58f, 0.25f)),
                ("Hybrid_BioShield",  GlRoot + "/Hybrids/Hybrid_BioShield.png",  "BioShield\n[GALERİ]",          false, new Color(0.45f, 0.95f, 0.72f)),
                ("Hybrid_FrostBomb",  GlRoot + "/Hybrids/Hybrid_FrostBomb.png",  "FrostBomb\n[GALERİ]",          false, new Color(0.58f, 0.85f, 1f)),
                ("Hybrid_LifeSeed",   GlRoot + "/Hybrids/Hybrid_LifeSeed.png",   "LifeSeed\n[GALERİ]",           false, new Color(0.75f, 1f, 0.55f)),
            };
            for (int i = 0; i < hybrids.Length; i++)
            {
                var p = CreateCreaturePrefab("Hybrids", hybrids[i].name, hybrids[i].path, GenesisBioAnimator.Kind.Hybrid, 3, hybrids[i].accent, 2.55f);
                float x = (i - 2.5f) * 3.85f;
                PlacePrefab(p, hybGroup, new Vector3(x, y, 0f), hybrids[i].tag, hybrids[i].active ? activeColor : altColor, -1.55f);
            }

            // 6. VFX (12 animated ParticleSystems)
            y = -32.8f;
            MakeLabel(root.transform, "6 · GÖRSEL EFEKTLER — 12 ANİMASYONLU PARTICLE SYSTEM (Edit Mode Canlı)", new Vector3(0f, y + 2.6f, 0f), 40, headerColor, TextAnchor.MiddleCenter, 0.12f);
            var vfxGroup = new GameObject("06_VFX").transform;
            vfxGroup.SetParent(root.transform, false);
            var vfxs = new (string name, Color tint, float speed, float spin, float startS, float endS, int rate)[] {
                ("VFX_Tesla",         new Color(0.52f, 0.92f, 1f),   0.4f,  160f, 1.55f, 2.15f, 3),
                ("VFX_Spore",         new Color(0.86f, 1f, 0.42f),   0.5f,   70f, 1.45f, 2.0f,  4),
                ("VFX_Frost",         new Color(0.62f, 0.92f, 1f),   0.35f, -95f, 1.55f, 2.1f,  3),
                ("VFX_Burst",         new Color(1f, 0.52f, 0.25f),   0.6f,  110f, 1.5f,  2.35f, 3),
                ("VFX_Venom",         new Color(0.65f, 1f, 0.35f),   0.35f,  60f, 1.45f, 2.0f,  3),
                ("VFX_Guardian",      new Color(0.45f, 1f, 0.85f),   0.15f,  20f, 1.75f, 2.1f,  2),
                ("VFX_Spawn",         new Color(0.52f, 1f, 0.96f),   0.25f, 100f, 1.5f,  2.2f,  3),
                ("VFX_Fusion",        new Color(0.62f, 0.85f, 1f),   0.3f,  140f, 1.6f,  2.2f,  3),
                ("VFX_Evolution",     new Color(0.68f, 1f, 0.55f),   0.65f,  45f, 1.55f, 2.1f,  3),
                ("VFX_ApexEvolution", new Color(1f, 0.85f, 0.42f),   0.3f,   35f, 1.65f, 2.3f,  3),
                ("VFX_Mutation",      new Color(1f, 0.48f, 0.85f),   0.45f, 120f, 1.55f, 2.1f,  3),
                ("VFX_Dissolve",      new Color(1f, 0.58f, 0.35f),   0.7f,   90f, 1.55f, 2.25f, 3),
            };
            for (int i = 0; i < vfxs.Length; i++)
            {
                int col = i % 6;
                int row = i / 6;
                var v = vfxs[i];
                var p = CreateVfxPrefab(v.name, RtRoot + "/VFX/" + v.name + ".png", v.tint, v.speed, v.spin, v.startS, v.endS, v.rate);
                float x = (col - 2.5f) * 3.5f;
                float ry = y - row * 3.65f;
                PlacePrefab(p, vfxGroup, new Vector3(x, ry, 0f), v.name.Replace("VFX_", ""), activeColor, -1.35f);
            }

            EditorSceneManager.SaveScene(scene, GalleryScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("GENESIS_VisualGallery built at " + GalleryScenePath + " (78 editable prefabs).");
        }

        [MenuItem("Genesis/Visuals/3. Sync Battle Biome Previews")]
        public static void SyncBattleBiomePreviews()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GenesisVisualCatalog>(CatalogPath);
            if (!catalog) throw new InvalidOperationException("GenesisVisualCatalog not found: " + CatalogPath);

            var pairs = new (string prefabPath, Sprite bgSprite)[]
            {
                ("Assets/Genesis/Screens/Battle.prefab",        catalog.abyssBg),
                ("Assets/Genesis/Screens/VolcanicRift.prefab",  catalog.volcanicBg),
                ("Assets/Genesis/Screens/CrystalColony.prefab", catalog.crystalBg),
            };

            int updated = 0;
            foreach (var pair in pairs)
            {
                if (!pair.bgSprite) throw new InvalidOperationException("Missing biome sprite for " + pair.prefabPath);
                var root = PrefabUtility.LoadPrefabContents(pair.prefabPath);
                try
                {
                    var screen = root.GetComponentInChildren<GenesisScreen>();
                    if (!screen || !screen.background)
                        throw new InvalidOperationException("Missing GenesisScreen.background in " + pair.prefabPath);
                    screen.background.sprite = pair.bgSprite;
                    screen.background.color = Color.white;
                    PrefabUtility.SaveAsPrefabAsset(root, pair.prefabPath);
                    updated++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Synced " + updated + " battle prefab biome previews to GenesisVisualCatalog.");
        }

        [MenuItem("Genesis/Visuals/4. Optimize Biome Sockets")]
        public static void OptimizeBiomeSockets()
        {
            var layouts = new (string prefabPath, Vector2[] slots)[]
            {
                ("Assets/Genesis/Screens/Battle.prefab", new[] {
                    new Vector2(-2.85f,  3.55f), new Vector2(2.15f,  3.45f),
                    new Vector2(-2.55f,  1.10f), new Vector2(2.85f,  1.00f),
                    new Vector2(-2.85f, -1.35f), new Vector2(2.45f, -1.35f),
                    new Vector2(-2.15f, -3.25f), new Vector2(2.00f, -3.25f),
                }),
                ("Assets/Genesis/Screens/VolcanicRift.prefab", new[] {
                    new Vector2(-1.35f,  3.50f), new Vector2(2.75f,  3.45f),
                    new Vector2(-2.90f,  1.15f), new Vector2(1.85f,  1.00f),
                    new Vector2(-2.05f, -1.30f), new Vector2(2.65f, -1.30f),
                    new Vector2(-1.80f, -3.25f), new Vector2(2.15f, -3.25f),
                }),
                ("Assets/Genesis/Screens/CrystalColony.prefab", new[] {
                    new Vector2(-2.25f,  3.55f), new Vector2(2.45f,  3.45f),
                    new Vector2(-1.60f,  1.55f), new Vector2(2.90f,  0.70f),
                    new Vector2(-2.85f, -1.35f), new Vector2(1.90f, -1.30f),
                    new Vector2(-1.85f, -3.15f), new Vector2(1.95f, -3.25f),
                }),
            };

            int updated = 0;
            foreach (var entry in layouts)
            {
                var root = PrefabUtility.LoadPrefabContents(entry.prefabPath);
                try
                {
                    var screen = root.GetComponentInChildren<GenesisScreen>();
                    if (!screen || screen.sockets == null || screen.sockets.Length != entry.slots.Length)
                        throw new InvalidOperationException("Socket mismatch in " + entry.prefabPath);

                    for (int i = 0; i < entry.slots.Length; i++)
                    {
                        screen.sockets[i].anchoredPosition = entry.slots[i] * 120f;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, entry.prefabPath);
                    updated++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Optimized 8 socket positions on " + updated + " battle biome prefabs.");
        }
    }
}
#endif
