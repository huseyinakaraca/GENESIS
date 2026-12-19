#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Genesis.Editor
{
    public static class GenesisUpgrade2IconsAndScreens
    {
        const string UiFolder = "Assets/Genesis/Art/Runtime/UI";
        const string AbilityAtlasPath = UiFolder + "/Genesis_AbilityIcons.png";
        const string CatalogPath = "Assets/Genesis/Data/GenesisVisualCatalog.asset";
        const string ScreensFolder = "Assets/Genesis/Screens";
        const string MenuPagesFolder = "Assets/Genesis/Pages/01_Menu";
        const string MainScenePath = "Assets/Genesis/Genesis.unity";
        const string GalleryScenePath = "Assets/Genesis/Gallery/GENESIS_VisualGallery.unity";
        const string BgSpritePath = ScreensFolder + "/Sprite00.asset";
        const string Section7Name = "07_AbilityAndUIIcons";

        const int AtlasW = 512;
        const int AtlasH = 256;
        const int Cell = 128;
        const int Cols = 4;
        const int Rows = 2;

        static readonly string[] IconNames =
        {
            "BioPulse",
            "ChronoSpore",
            "CoreShield",
            "Overgrowth",
            "Trophy",
            "Endless",
            "Target",
            "Difficulty"
        };

        [MenuItem("Genesis/Upgrade2/2. Build Upgrade2 Icons, Prefabs & Pages")]
        public static void BuildAll()
        {
            EnsureFolder(UiFolder);
            EnsureFolder(ScreensFolder);
            EnsureFolder(MenuPagesFolder);

            BuildAbilityAtlasPng();
            AssetDatabase.ImportAsset(AbilityAtlasPath, ImportAssetOptions.ForceSynchronousImport);
            ConfigureAbilityAtlasImporter();
            WireAbilityIconsIntoCatalog();

            var achievementsPrefab = CreateEditableScreenPrefab(
                "Achievements",
                "BAŞARIMLAR",
                "22 koloni hedefi ve örnek ödülleri");
            var encyclopediaPrefab = CreateEditableScreenPrefab(
                "Encyclopedia",
                "BİYO-ANSİKLOPEDİ",
                "Savunmalar, melezler, düşmanlar, bosslar ve yetenekler");

            CreatePageScene(MenuPagesFolder + "/Achievements.unity", achievementsPrefab, "Achievements");
            CreatePageScene(MenuPagesFolder + "/Encyclopedia.unity", encyclopediaPrefab, "Encyclopedia");

            WireScreensIntoMainScene(achievementsPrefab, encyclopediaPrefab);
            AppendGallerySection7();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GenesisUpgrade2IconsAndScreens] Built Genesis_AbilityIcons.png (8 icons), Achievements & Encyclopedia prefabs + pages, wired catalog/main scene, and appended Gallery Section 7.");
        }

        static void EnsureFolder(string fullPath)
        {
            if (AssetDatabase.IsValidFolder(fullPath)) return;
            string parent = Path.GetDirectoryName(fullPath).Replace('\\', '/');
            string leaf = Path.GetFileName(fullPath);
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        // ---- 1. Procedural 512x256 (4x2) Ability & UI Icon Atlas ----

        static void BuildAbilityAtlasPng()
        {
            var tex = new Texture2D(AtlasW, AtlasH, TextureFormat.RGBA32, false);
            var px = new Color32[AtlasW * AtlasH];
            float pUnit = 2f / Cell;

            for (int idx = 0; idx < 8; idx++)
            {
                int col = idx % Cols;
                int row = Rows - 1 - (idx / Cols); // top row first: 0..3 top, 4..7 bottom
                int ox = col * Cell;
                int oy = row * Cell;

                for (int y = 0; y < Cell; y++)
                {
                    float ny = ((y + 0.5f) / Cell) * 2f - 1f;
                    for (int x = 0; x < Cell; x++)
                    {
                        float nx = ((x + 0.5f) / Cell) * 2f - 1f;
                        Vector2 p = new Vector2(nx, ny);

                        float d = EvalIconSdf(idx, p);
                        float core = 1f - SmoothStep(-0.6f * pUnit, 1.1f * pUnit, d);
                        float glow = Mathf.Exp(-Mathf.Max(0f, d) * 10.5f) * 0.36f;
                        float edgeDist = 1f - Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                        float cellMask = SmoothStep(0.025f, 0.10f, edgeDist);

                        float alpha = Mathf.Clamp01(Mathf.Max(core, glow * 0.85f + core * 0.15f)) * cellMask;
                        byte lum = (byte)Mathf.Clamp(Mathf.RoundToInt((0.90f + 0.10f * core) * 255f), 0, 255);
                        byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255);
                        px[(oy + y) * AtlasW + (ox + x)] = new Color32(lum, lum, lum, a);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            File.WriteAllBytes(AbilityAtlasPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        static void ConfigureAbilityAtlasImporter()
        {
            var importer = AssetImporter.GetAtPath(AbilityAtlasPath) as TextureImporter;
            if (!importer) throw new InvalidOperationException("Failed to get TextureImporter for " + AbilityAtlasPath);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = AtlasW;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spritePixelsPerUnit = Cell;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);

            var android = importer.GetPlatformTextureSettings("Android");
            android.name = "Android";
            android.overridden = true;
            android.maxTextureSize = AtlasW;
            android.format = TextureImporterFormat.ASTC_6x6;
            android.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(android);

            importer.SaveAndReimport();

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            var rects = new SpriteRect[8];
            for (int i = 0; i < 8; i++)
            {
                int col = i % Cols;
                int row = Rows - 1 - (i / Cols);
                rects[i] = new SpriteRect
                {
                    name = "Genesis_AbilityIcon_" + i.ToString("D2") + "_" + IconNames[i],
                    rect = new Rect(col * Cell, row * Cell, Cell, Cell),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = Vector4.zero,
                    spriteID = GUID.Generate()
                };
            }
            dataProvider.SetSpriteRects(rects);
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        static Sprite[] LoadAbilitySprites()
        {
            var map = new Sprite[8];
            var all = AssetDatabase.LoadAllAssetsAtPath(AbilityAtlasPath);
            foreach (var obj in all)
            {
                if (obj is Sprite sp && sp.name.StartsWith("Genesis_AbilityIcon_"))
                {
                    string numStr = sp.name.Substring("Genesis_AbilityIcon_".Length, 2);
                    if (int.TryParse(numStr, out int idx) && idx >= 0 && idx < 8)
                        map[idx] = sp;
                }
            }
            return map;
        }

        static void WireAbilityIconsIntoCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CatalogPath);
            if (!catalog)
            {
                Debug.LogWarning("[GenesisUpgrade2IconsAndScreens] GenesisVisualCatalog.asset not found at " + CatalogPath);
                return;
            }
            var map = LoadAbilitySprites();
            var so = new SerializedObject(catalog);
            var prop = so.FindProperty("abilityIcons");
            if (prop != null && prop.isArray)
            {
                prop.arraySize = 8;
                for (int i = 0; i < 8; i++)
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = map[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
            }
            else
            {
                Debug.LogWarning("[GenesisUpgrade2IconsAndScreens] Property 'abilityIcons' not found on GenesisVisualCatalog yet (add public Sprite[] abilityIcons = new Sprite[8]; then re-run menu).");
            }
        }

        // ---- 2. Two New Editable 1080x1920 GenesisScreen Prefabs & Menu Pages ----

        static GameObject CreateEditableScreenPrefab(string screenName, string headerText, string subtitleText)
        {
            string prefabPath = ScreensFolder + "/" + screenName + ".prefab";
            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BgSpritePath);
            var builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var root = new GameObject(screenName, typeof(RectTransform), typeof(Canvas));
            var rootRt = (RectTransform)root.transform;
            rootRt.sizeDelta = new Vector2(1080f, 1920f);
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

            var bgGo = new GameObject("Biome", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(root.transform, false);
            var bgRt = (RectTransform)bgGo.transform;
            bgRt.anchorMin = bgRt.anchorMax = bgRt.pivot = new Vector2(0.5f, 0.5f);
            bgRt.anchoredPosition = Vector2.zero;
            bgRt.sizeDelta = new Vector2(1167f, 2074f);
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;

            var layoutGo = new GameObject("Layout", typeof(RectTransform), typeof(GenesisScreen));
            layoutGo.transform.SetParent(root.transform, false);
            var layoutRt = (RectTransform)layoutGo.transform;
            layoutRt.anchorMin = layoutRt.anchorMax = layoutRt.pivot = new Vector2(0.5f, 0.5f);
            layoutRt.anchoredPosition = Vector2.zero;
            layoutRt.sizeDelta = new Vector2(1080f, 1920f);

            var gs = layoutGo.GetComponent<GenesisScreen>();
            gs.layout = layoutRt;
            gs.background = bgImg;

            // Minimal valid editable node layout (dynamic UI renders into its own child container)
            var dimRt = MakeUiNode("01 Backdrop", layoutRt, Vector2.zero, new Vector2(1080f, 1920f));
            var dimImg = dimRt.gameObject.AddComponent<Image>();
            dimImg.color = new Color(0.008f, 0.036f, 0.068f, 0.90f);
            dimImg.raycastTarget = true;

            var hdrRt = MakeUiNode("02 Title", layoutRt, new Vector2(0f, 816f), new Vector2(960f, 82f));
            var hdrTxt = hdrRt.gameObject.AddComponent<Text>();
            hdrTxt.font = builtinFont;
            hdrTxt.fontSize = 54;
            hdrTxt.color = new Color(0.89f, 0.96f, 0.95f, 1f);
            hdrTxt.alignment = TextAnchor.MiddleCenter;
            hdrTxt.text = headerText;
            hdrTxt.raycastTarget = false;

            var subRt = MakeUiNode("03 Subtitle", layoutRt, new Vector2(0f, 750f), new Vector2(920f, 44f));
            var subTxt = subRt.gameObject.AddComponent<Text>();
            subTxt.font = builtinFont;
            subTxt.fontSize = 26;
            subTxt.color = new Color(0.37f, 0.95f, 0.82f, 1f);
            subTxt.alignment = TextAnchor.MiddleCenter;
            subTxt.text = subtitleText;
            subTxt.raycastTarget = false;

            gs.nodes = new[] { dimRt, hdrRt, subRt };
            gs.defaults = new[] { "", headerText, subtitleText };

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static RectTransform MakeUiNode(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static void CreatePageScene(string scenePath, GameObject prefab, string instanceName)
        {
            var prevPath = SceneManager.GetActiveScene().path;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -100f);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 960f;
            cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.012f, 0.025f, 0.06f, 1f);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            inst.name = instanceName;
            var rt = (RectTransform)inst.transform;
            rt.anchoredPosition = Vector2.zero;
            rt.localPosition = Vector3.zero;
            rt.sizeDelta = new Vector2(1080f, 1920f);

            EditorSceneManager.SaveScene(scene, scenePath);

            if (!string.IsNullOrEmpty(prevPath) && File.Exists(prevPath))
                EditorSceneManager.OpenScene(prevPath, OpenSceneMode.Single);
        }

        static void WireScreensIntoMainScene(GameObject achievementsPrefab, GameObject encyclopediaPrefab)
        {
            if (!File.Exists(MainScenePath)) return;
            var prevPath = SceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            var battle = UnityEngine.Object.FindAnyObjectByType<GenesisBattle>();
            if (battle)
            {
                var achScreen = achievementsPrefab.GetComponentInChildren<GenesisScreen>();
                var encScreen = encyclopediaPrefab.GetComponentInChildren<GenesisScreen>();
                var so = new SerializedObject(battle);
                bool dirty = false;

                var achProp = so.FindProperty("achievementsView");
                if (achProp != null && achScreen)
                {
                    achProp.objectReferenceValue = achScreen;
                    dirty = true;
                }
                var encProp = so.FindProperty("encyclopediaView");
                if (encProp != null && encScreen)
                {
                    encProp.objectReferenceValue = encScreen;
                    dirty = true;
                }

                if (dirty)
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(battle);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }

            if (!string.IsNullOrEmpty(prevPath) && prevPath != MainScenePath && File.Exists(prevPath))
                EditorSceneManager.OpenScene(prevPath, OpenSceneMode.Single);
        }

        // ---- 3. Append Section 7 in GENESIS_VisualGallery.unity (never touches rows 1-6 or existing 78 prefabs) ----

        static void AppendGallerySection7()
        {
            if (!File.Exists(GalleryScenePath))
            {
                Debug.LogWarning("[GenesisUpgrade2IconsAndScreens] Gallery scene not found at " + GalleryScenePath);
                return;
            }
            var prevPath = SceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(GalleryScenePath, OpenSceneMode.Single);

            var root = GameObject.Find("VisualGallery");
            if (!root)
            {
                Debug.LogWarning("[GenesisUpgrade2IconsAndScreens] 'VisualGallery' root not found in gallery scene.");
                return;
            }

            var existing = root.transform.Find(Section7Name);
            if (existing) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var group = new GameObject(Section7Name).transform;
            group.SetParent(root.transform, false);

            float y = -40.8f;
            Color headerCol = new Color(0.37f, 0.95f, 0.82f, 1f);
            Color abilityCol = new Color(0.55f, 1f, 0.72f, 1f);
            Color uiCol = new Color(1f, 0.82f, 0.38f, 1f);

            MakeWorldLabel(group, "7 · YETENEK VE ARAYÜZ İKONLARI (4 Yetenek + 4 UI — Procedural SDF)",
                new Vector3(0f, y + 2.3f, 0f), 40, headerCol, TextAnchor.MiddleCenter, 0.12f);

            var sprites = LoadAbilitySprites();
            for (int i = 0; i < 8; i++)
            {
                float x = (i - 3.5f) * 3.1f;
                bool isAbility = i < 4;

                // Dark backing badge tile so crisp white icons pop nicely in the gallery
                var holder = new GameObject("Icon_" + i.ToString("D2") + "_" + IconNames[i]);
                holder.transform.SetParent(group, false);
                holder.transform.localPosition = new Vector3(x, y, 0f);

                if (sprites[i])
                {
                    var sr = holder.AddComponent<SpriteRenderer>();
                    sr.sprite = sprites[i];
                    sr.color = isAbility ? abilityCol : uiCol;
                    sr.sortingOrder = 5;
                    holder.transform.localScale = Vector3.one * 2.1f;
                }

                string tag = IconNames[i] + (isAbility ? "\n[YETENEK]" : "\n[UI]");
                MakeWorldLabel(group, tag, new Vector3(x, y - 1.45f, 0f), 26, isAbility ? abilityCol : uiCol, TextAnchor.UpperCenter, 0.068f);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (!string.IsNullOrEmpty(prevPath) && prevPath != GalleryScenePath && File.Exists(prevPath))
                EditorSceneManager.OpenScene(prevPath, OpenSceneMode.Single);
        }

        static void MakeWorldLabel(Transform parent, string text, Vector3 pos, int fontSize, Color color, TextAnchor anchor, float charSize)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = fontSize;
            tm.characterSize = charSize;
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font)
            {
                tm.font = font;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr) mr.sharedMaterial = font.material;
            }
        }

        // ---- SDF Primitives & 8 Crisp Bio-Sci-Fi Icons ----

        static float SmoothStep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / Mathf.Max(1e-5f, e1 - e0));
            return t * t * (3f - 2f * t);
        }

        static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        static Vector2 Rot(Vector2 p, float rad)
        {
            float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
        }

        static float SdCircle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;
        static float SdRing(Vector2 p, Vector2 c, float r, float halfW) => Mathf.Abs((p - c).magnitude - r) - halfW;

        static float SdCapsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - r;
        }

        static float SdHexagon(Vector2 p, float r)
        {
            Vector2 k = new Vector2(-0.8660254f, 0.5f);
            p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            p -= 2f * Mathf.Min(Vector2.Dot(k, p), 0f) * k;
            p -= new Vector2(Mathf.Clamp(p.x, -0.57735027f * r, 0.57735027f * r), r);
            return p.magnitude * Mathf.Sign(p.y);
        }

        static float SdRoundedBox(Vector2 p, Vector2 b, float r)
        {
            var q = new Vector2(Mathf.Abs(p.x) - (b.x - r), Mathf.Abs(p.y) - (b.y - r));
            float outD = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude;
            float inD = Mathf.Min(Mathf.Max(q.x, q.y), 0f);
            return outD + inD - r;
        }

        static float EvalIconSdf(int idx, Vector2 p)
        {
            switch (idx)
            {
                case 0: return IconBioPulse(p);
                case 1: return IconChronoSpore(p);
                case 2: return IconCoreShield(p);
                case 3: return IconOvergrowth(p);
                case 4: return IconTrophy(p);
                case 5: return IconEndless(p);
                case 6: return IconTarget(p);
                case 7: return IconDifficulty(p);
                default: return SdCircle(p, Vector2.zero, 0.4f);
            }
        }

        // 0 = BioPulse shockwave (radiant pulse core + 2 concentric rings + 4 pulse tips)
        static float IconBioPulse(Vector2 p)
        {
            float d = SdCircle(p, Vector2.zero, 0.19f);
            d = Mathf.Min(d, SdRing(p, Vector2.zero, 0.44f, 0.06f));
            d = Mathf.Min(d, SdRing(p, Vector2.zero, 0.72f, 0.05f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                d = Mathf.Min(d, SdCapsule(p, dir * 0.44f, dir * 0.78f, 0.042f));
            }
            return d;
        }

        // 1 = ChronoSpore clock-spore (dial ring + hands + 4 spore buds)
        static float IconChronoSpore(Vector2 p)
        {
            float d = SdRing(p, Vector2.zero, 0.56f, 0.07f);
            // Clock hands
            d = Mathf.Min(d, SdCapsule(p, Vector2.zero, new Vector2(0f, 0.34f), 0.052f));
            d = Mathf.Min(d, SdCapsule(p, Vector2.zero, new Vector2(0.28f, -0.10f), 0.048f));
            d = Mathf.Min(d, SdCircle(p, Vector2.zero, 0.09f));
            // Spore crown nodes
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + Mathf.PI / 6f;
                Vector2 tip = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.76f;
                d = Mathf.Min(d, SdCircle(p, tip, 0.08f));
            }
            return d;
        }

        // 2 = CoreShield hex-shield (outer hollow hex + inner solid core hex)
        static float IconCoreShield(Vector2 p)
        {
            Vector2 q = Rot(p, Mathf.PI * 0.5f);
            float outer = SdHexagon(q, 0.66f);
            float ring = Mathf.Abs(outer + 0.05f) - 0.085f;
            float inner = SdHexagon(q, 0.28f);
            // Horizontal energy brace
            float cross = Mathf.Min(
                SdCapsule(p, new Vector2(-0.56f, 0f), new Vector2(0.56f, 0f), 0.036f),
                SdCapsule(p, new Vector2(0f, -0.62f), new Vector2(0f, 0.62f), 0.036f));
            return Mathf.Min(ring, Mathf.Min(inner, cross));
        }

        // 3 = Overgrowth double-leaf / helix sprout
        static float IconOvergrowth(Vector2 p)
        {
            // Central stem
            float d = SdCapsule(p, new Vector2(0f, -0.72f), new Vector2(0f, 0.68f), 0.055f);
            // Left leaf
            Vector2 lp = Rot(p - new Vector2(-0.28f, 0.14f), 0.62f);
            float leafL = new Vector2(lp.x * 1.45f, lp.y).magnitude - 0.34f;
            // Right leaf
            Vector2 rp = Rot(p - new Vector2(0.28f, 0.22f), -0.62f);
            float leafR = new Vector2(rp.x * 1.45f, rp.y).magnitude - 0.34f;
            // Lower mini pair
            Vector2 ll = Rot(p - new Vector2(-0.24f, -0.30f), 0.72f);
            float leafLL = new Vector2(ll.x * 1.55f, ll.y).magnitude - 0.24f;
            Vector2 lr = Rot(p - new Vector2(0.24f, -0.30f), -0.72f);
            float leafLR = new Vector2(lr.x * 1.55f, lr.y).magnitude - 0.24f;
            // Top bud
            float top = SdCircle(p, new Vector2(0f, 0.66f), 0.13f);
            return SmoothMin(d, Mathf.Min(Mathf.Min(leafL, leafR), Mathf.Min(Mathf.Min(leafLL, leafLR), top)), 0.05f);
        }

        // 4 = Trophy cup
        static float IconTrophy(Vector2 p)
        {
            // Cup body
            float cup = SdRoundedBox(p - new Vector2(0f, 0.26f), new Vector2(0.36f, 0.36f), 0.12f);
            // Taper bottom of cup nicely
            float lip = SdRoundedBox(p - new Vector2(0f, 0.56f), new Vector2(0.42f, 0.08f), 0.04f);
            // Stem & base
            float stem = SdRoundedBox(p - new Vector2(0f, -0.26f), new Vector2(0.11f, 0.22f), 0.03f);
            float baseBar = SdRoundedBox(p - new Vector2(0f, -0.58f), new Vector2(0.38f, 0.11f), 0.05f);
            // Handles
            float handleL = SdRing(p, new Vector2(-0.42f, 0.30f), 0.20f, 0.055f);
            handleL = Mathf.Max(handleL, p.x + 0.28f);
            float handleR = SdRing(p, new Vector2(0.42f, 0.30f), 0.20f, 0.055f);
            handleR = Mathf.Max(handleR, -p.x + 0.28f);
            return Mathf.Min(Mathf.Min(cup, lip), Mathf.Min(Mathf.Min(stem, baseBar), Mathf.Min(handleL, handleR)));
        }

        // 5 = Endless infinity loop
        static float IconEndless(Vector2 p)
        {
            float left = SdRing(p, new Vector2(-0.36f, 0f), 0.31f, 0.085f);
            float right = SdRing(p, new Vector2(0.36f, 0f), 0.31f, 0.085f);
            // Smooth cross bridge
            float cross = Mathf.Min(
                SdCapsule(p, new Vector2(-0.18f, -0.18f), new Vector2(0.18f, 0.18f), 0.075f),
                SdCapsule(p, new Vector2(-0.18f, 0.18f), new Vector2(0.18f, -0.18f), 0.075f));
            return SmoothMin(Mathf.Min(left, right), cross, 0.05f);
        }

        // 6 = Target crosshair
        static float IconTarget(Vector2 p)
        {
            float outer = SdRing(p, Vector2.zero, 0.54f, 0.07f);
            float center = SdCircle(p, Vector2.zero, 0.13f);
            float ticks = Mathf.Min(
                Mathf.Min(
                    SdCapsule(p, new Vector2(0f, 0.36f), new Vector2(0f, 0.80f), 0.055f),
                    SdCapsule(p, new Vector2(0f, -0.36f), new Vector2(0f, -0.80f), 0.055f)),
                Mathf.Min(
                    SdCapsule(p, new Vector2(0.36f, 0f), new Vector2(0.80f, 0f), 0.055f),
                    SdCapsule(p, new Vector2(-0.36f, 0f), new Vector2(-0.80f, 0f), 0.055f)));
            return Mathf.Min(outer, Mathf.Min(center, ticks));
        }

        // 7 = Difficulty triple chevron crest
        static float IconDifficulty(Vector2 p)
        {
            float d = 10f;
            for (int i = 0; i < 3; i++)
            {
                float oy = -0.36f + i * 0.34f;
                float l = SdCapsule(p, new Vector2(-0.56f, oy - 0.18f), new Vector2(0f, oy + 0.24f), 0.082f);
                float r = SdCapsule(p, new Vector2(0.56f, oy - 0.18f), new Vector2(0f, oy + 0.24f), 0.082f);
                d = Mathf.Min(d, Mathf.Min(l, r));
            }
            return d;
        }
    }
}
#endif
