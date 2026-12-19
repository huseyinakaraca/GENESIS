#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Genesis.Editor
{
    public static class GenesisIconAtlasBuilder
    {
        const string UiFolder = "Assets/Genesis/Art/Runtime/UI";
        const string IconsPath = UiFolder + "/Genesis_Icons.png";
        const string FramePath = UiFolder + "/Genesis_PanelFrame.png";
        const string CatalogPath = "Assets/Genesis/Data/GenesisVisualCatalog.asset";

        const int AtlasSize = 512;
        const int CellSize = 128;
        const int Grid = 4;
        const int FrameSize = 256;
        const int FrameBorder = 48;

        [MenuItem("Genesis/Upgrade/2. Build UI Icons & Frame")]
        public static void BuildIconsAndFrame()
        {
            EnsureFolder(UiFolder);

            BuildIconAtlasPng();
            BuildPanelFramePng();

            AssetDatabase.ImportAsset(IconsPath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(FramePath, ImportAssetOptions.ForceSynchronousImport);

            ConfigureIconsImporter();
            ConfigureFrameImporter();

            AssignIntoCatalog();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GenesisIconAtlasBuilder] Built Genesis_Icons.png (16 bio-sci-fi icons), Genesis_PanelFrame.png (9-slice border=48), and wired into GenesisVisualCatalog.asset.");
        }

        static void EnsureFolder(string fullPath)
        {
            if (AssetDatabase.IsValidFolder(fullPath)) return;
            string parent = Path.GetDirectoryName(fullPath).Replace('\\', '/');
            string leaf = Path.GetFileName(fullPath);
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        static void BuildIconAtlasPng()
        {
            var tex = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, false);
            var pixels = new Color32[AtlasSize * AtlasSize];
            float px = 2f / CellSize;

            for (int idx = 0; idx < 16; idx++)
            {
                int col = idx % Grid;
                int row = Grid - 1 - (idx / Grid); // Match LoadSkin() top-to-bottom order
                int ox = col * CellSize;
                int oy = row * CellSize;

                for (int y = 0; y < CellSize; y++)
                {
                    float ny = ((y + 0.5f) / CellSize) * 2f - 1f;
                    for (int x = 0; x < CellSize; x++)
                    {
                        float nx = ((x + 0.5f) / CellSize) * 2f - 1f;
                        var p = new Vector2(nx, ny);

                        float d = EvalIconSdf(idx, p);
                        // Crisp anti-aliased white silhouette with delicate inner/outer bio-glow
                        float core = 1f - SmoothStep(-0.55f * px, 1.05f * px, d);
                        float glow = Mathf.Exp(-Mathf.Max(0f, d) * 11f) * 0.34f;
                        // Subtle edge margin fade so sprites never bleed across cells
                        float edgeDist = 1f - Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                        float cellMask = SmoothStep(0.02f, 0.10f, edgeDist);

                        float alpha = Mathf.Clamp01(Mathf.Max(core, glow * 0.85f + core * 0.15f)) * cellMask;
                        // Slight luminance lift on core silhouette so tints stay crisp
                        byte lum = (byte)Mathf.Clamp(Mathf.RoundToInt((0.88f + 0.12f * core) * 255f), 0, 255);
                        byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255);
                        pixels[(oy + y) * AtlasSize + (ox + x)] = new Color32(lum, lum, lum, a);
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(IconsPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        static void BuildPanelFramePng()
        {
            var tex = new Texture2D(FrameSize, FrameSize, TextureFormat.RGBA32, false);
            var pixels = new Color32[FrameSize * FrameSize];
            float half = FrameSize * 0.5f;
            var boxHalf = new Vector2(half - 6f, half - 6f);
            const float cornerR = 34f;

            for (int y = 0; y < FrameSize; y++)
            {
                float py = (y + 0.5f) - half;
                float vNorm = (y + 0.5f) / FrameSize;
                for (int x = 0; x < FrameSize; x++)
                {
                    float px = (x + 0.5f) - half;
                    var p = new Vector2(px, py);

                    // Subtle organic membrane undulation only along edges
                    float sd = SdRoundedBox(p, boxHalf, cornerR);

                    // Fill: dark translucent cell-membrane interior
                    float insideMask = 1f - SmoothStep(-1.5f, 1.0f, sd);
                    // Vertical subtle gradient for depth
                    float topLight = SmoothStep(0.1f, 0.98f, vNorm);
                    // Inner rim darkening near edge for glassy cellular bevel
                    float innerEdge = 1f - SmoothStep(-18f, -1.5f, sd);
                    float rimHighlight = SmoothStep(-6.5f, -2.8f, sd) * (1f - SmoothStep(-2.2f, 0.2f, sd));
                    float rimSharp = Mathf.Exp(-Mathf.Abs(sd + 1.4f) * 0.85f);
                    float outerGlow = Mathf.Exp(-Mathf.Max(0f, sd) * 0.35f) * 0.42f * (1f - SmoothStep(4.5f, 6.0f, sd));
                    float fineInnerLine = Mathf.Exp(-Mathf.Abs(sd + 7.5f) * 1.1f) * 0.22f;

                    // Cool neutral base so Unity Image.color tints cleanly for all biomes
                    Color fillCol = Color.Lerp(
                        new Color(0.55f, 0.64f, 0.72f, 0.86f),
                        new Color(0.76f, 0.86f, 0.92f, 0.92f),
                        topLight * 0.55f + (1f - innerEdge) * 0.25f);

                    float rimAmt = Mathf.Clamp01(rimSharp * 0.95f + rimHighlight * 0.5f + fineInnerLine);
                    Color rimCol = new Color(0.95f, 1.0f, 1.0f, 1f);

                    float r = fillCol.r * insideMask + rimCol.r * rimAmt * 0.65f + outerGlow * 0.8f;
                    float g = fillCol.g * insideMask + rimCol.g * rimAmt * 0.78f + outerGlow * 0.95f;
                    float b = fillCol.b * insideMask + rimCol.b * rimAmt * 0.85f + outerGlow * 1.0f;
                    float a = Mathf.Clamp01(Mathf.Max(insideMask * fillCol.a, Mathf.Max(rimAmt * 0.96f, outerGlow)));

                    pixels[y * FrameSize + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(r) * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(g) * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(b) * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(FramePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        static void ConfigureIconsImporter()
        {
            var importer = AssetImporter.GetAtPath(IconsPath) as TextureImporter;
            if (!importer) throw new InvalidOperationException("Failed to get TextureImporter for " + IconsPath);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = AtlasSize;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spritePixelsPerUnit = CellSize;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);

            var android = importer.GetPlatformTextureSettings("Android");
            android.name = "Android";
            android.overridden = true;
            android.maxTextureSize = AtlasSize;
            android.format = TextureImporterFormat.ASTC_6x6;
            android.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(android);

            importer.SaveAndReimport();

            // Slice 4x4 grid using modern Unity 6 SpriteDataProvider API
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            var rects = new SpriteRect[16];
            for (int i = 0; i < 16; i++)
            {
                int col = i % Grid;
                int row = Grid - 1 - (i / Grid);
                rects[i] = new SpriteRect
                {
                    name = "Genesis_Icon_" + i.ToString("D2"),
                    rect = new Rect(col * CellSize, row * CellSize, CellSize, CellSize),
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

        static void ConfigureFrameImporter()
        {
            var importer = AssetImporter.GetAtPath(FramePath) as TextureImporter;
            if (!importer) throw new InvalidOperationException("Failed to get TextureImporter for " + FramePath);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = FrameSize;
            importer.spriteBorder = new Vector4(FrameBorder, FrameBorder, FrameBorder, FrameBorder);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spritePixelsPerUnit = 100f;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteBorder = new Vector4(FrameBorder, FrameBorder, FrameBorder, FrameBorder);
            importer.SetTextureSettings(settings);

            var android = importer.GetPlatformTextureSettings("Android");
            android.name = "Android";
            android.overridden = true;
            android.maxTextureSize = FrameSize;
            android.format = TextureImporterFormat.ASTC_6x6;
            android.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(android);

            importer.SaveAndReimport();
        }

        static void AssignIntoCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CatalogPath);
            if (!catalog)
            {
                Debug.LogWarning("[GenesisIconAtlasBuilder] GenesisVisualCatalog.asset not found at " + CatalogPath);
                return;
            }

            var allIcons = AssetDatabase.LoadAllAssetsAtPath(IconsPath);
            var iconMap = new Sprite[16];
            foreach (var obj in allIcons)
            {
                if (obj is Sprite sp && sp.name.StartsWith("Genesis_Icon_"))
                {
                    if (int.TryParse(sp.name.Substring("Genesis_Icon_".Length), out int idx) && idx >= 0 && idx < 16)
                        iconMap[idx] = sp;
                }
            }
            var frameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FramePath);

            var so = new SerializedObject(catalog);
            var iconsProp = so.FindProperty("uiIcons");
            if (iconsProp != null && iconsProp.isArray)
            {
                iconsProp.arraySize = 16;
                for (int i = 0; i < 16; i++)
                    iconsProp.GetArrayElementAtIndex(i).objectReferenceValue = iconMap[i];
            }
            else
            {
                Debug.LogWarning("[GenesisIconAtlasBuilder] SerializedProperty 'uiIcons' not found on GenesisVisualCatalog yet.");
            }

            var frameProp = so.FindProperty("uiPanelFrame");
            if (frameProp != null)
            {
                frameProp.objectReferenceValue = frameSprite;
            }
            else
            {
                Debug.LogWarning("[GenesisIconAtlasBuilder] SerializedProperty 'uiPanelFrame' not found on GenesisVisualCatalog yet.");
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        // ---- SDF Primitives & 16 Bio-Sci-Fi Icon Shapes ----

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

        static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        static float SdCapsule(Vector2 p, Vector2 a, Vector2 b, float r) => SdSegment(p, a, b) - r;

        static float SdRoundedBox(Vector2 p, Vector2 b, float r)
        {
            var q = new Vector2(Mathf.Abs(p.x) - (b.x - r), Mathf.Abs(p.y) - (b.y - r));
            float outD = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude;
            float inD = Mathf.Min(Mathf.Max(q.x, q.y), 0f);
            return outD + inD - r;
        }

        static float SdTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            var e0 = p1 - p0; var e1 = p2 - p1; var e2 = p0 - p2;
            var v0 = p - p0; var v1 = p - p1; var v2 = p - p2;
            var pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            var pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            var pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            var d0 = new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x));
            var d1 = new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x));
            var d2 = new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x));
            float minSq = Mathf.Min(d0.x, Mathf.Min(d1.x, d2.x));
            float minSign = Mathf.Min(d0.y, Mathf.Min(d1.y, d2.y));
            return -Mathf.Sqrt(minSq) * Mathf.Sign(minSign);
        }

        static float SdArc(Vector2 p, float centerRad, float halfSpanRad, float radius, float halfW)
        {
            var q = Rot(p, -centerRad);
            // Center arc along +X axis
            q.y = Mathf.Abs(q.y);
            float ang = Mathf.Atan2(q.y, q.x);
            if (ang <= halfSpanRad)
                return Mathf.Abs(q.magnitude - radius) - halfW;
            var end = new Vector2(Mathf.Cos(halfSpanRad), Mathf.Sin(halfSpanRad)) * radius;
            return (q - end).magnitude - halfW;
        }

        static float SdEllipseStroke(Vector2 p, float rx, float ry, float halfW)
        {
            float nx = p.x / rx, ny = p.y / ry;
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            if (r < 1e-4f) return Mathf.Min(rx, ry) - halfW;
            float gradLen = Mathf.Sqrt((nx / rx) * (nx / rx) + (ny / ry) * (ny / ry)) / r;
            return Mathf.Abs(r - 1f) / Mathf.Max(1e-4f, gradLen) - halfW;
        }

        static float EvalIconSdf(int idx, Vector2 p)
        {
            switch (idx)
            {
                case 0: return IconDna(p);
                case 1: return IconPlay(p);
                case 2: return IconInfo(p);
                case 3: return IconEvolution(p);
                case 4: return IconGlobe(p);
                case 5: return IconPause(p);
                case 6: return IconUpgrade(p);
                case 7: return IconCancel(p);
                case 8: return IconMusicNote(p);
                case 9: return IconSpeaker(p);
                case 10: return IconVibratePhone(p);
                case 11: return IconBackArrow(p);
                case 12: return IconFastForward(p);
                case 13: return IconLock(p);
                case 14: return IconMerge(p);
                case 15: return IconRecycle(p);
                default: return SdCircle(p, Vector2.zero, 0.4f);
            }
        }

        // 0 = DNA double helix
        static float IconDna(Vector2 p)
        {
            var q = Rot(p, -0.42f);
            float d = 10f;
            const int segs = 18;
            for (int i = 0; i < segs; i++)
            {
                float y0 = Mathf.Lerp(-0.72f, 0.72f, i / (float)segs);
                float y1 = Mathf.Lerp(-0.72f, 0.72f, (i + 1) / (float)segs);
                float x0a = Mathf.Sin(y0 * 4.35f) * 0.30f;
                float x1a = Mathf.Sin(y1 * 4.35f) * 0.30f;
                d = Mathf.Min(d, SdCapsule(q, new Vector2(x0a, y0), new Vector2(x1a, y1), 0.068f));
                d = Mathf.Min(d, SdCapsule(q, new Vector2(-x0a, y0), new Vector2(-x1a, y1), 0.068f));
            }
            // Connecting rungs
            float[] rungs = { -0.52f, -0.26f, 0f, 0.26f, 0.52f };
            foreach (float ry in rungs)
            {
                float rx = Mathf.Sin(ry * 4.35f) * 0.30f;
                if (Mathf.Abs(rx) > 0.08f)
                    d = Mathf.Min(d, SdCapsule(q, new Vector2(-rx * 0.92f, ry), new Vector2(rx * 0.92f, ry), 0.042f));
            }
            return d;
        }

        // 1 = Play triangle
        static float IconPlay(Vector2 p)
        {
            var a = new Vector2(-0.36f, -0.56f);
            var b = new Vector2(-0.36f, 0.56f);
            var c = new Vector2(0.56f, 0f);
            float tri = SdTriangle(p, a, b, c) - 0.09f;
            return tri;
        }

        // 2 = Info (i)
        static float IconInfo(Vector2 p)
        {
            float ring = SdRing(p, Vector2.zero, 0.64f, 0.072f);
            float dot = SdCircle(p, new Vector2(0f, 0.32f), 0.088f);
            float stem = SdCapsule(p, new Vector2(0f, -0.34f), new Vector2(0f, 0.08f), 0.072f);
            float foot = SdCapsule(p, new Vector2(-0.14f, -0.34f), new Vector2(0.14f, -0.34f), 0.055f);
            return Mathf.Min(Mathf.Min(ring, dot), SmoothMin(stem, foot, 0.05f));
        }

        // 3 = Evolution branch (organic branching nodes)
        static float IconEvolution(Vector2 p)
        {
            float root = SdCircle(p, new Vector2(0f, -0.55f), 0.145f);
            float mid = SdCapsule(p, new Vector2(0f, -0.52f), new Vector2(0f, -0.02f), 0.068f);
            float leftB = SdCapsule(p, new Vector2(0f, -0.05f), new Vector2(-0.46f, 0.38f), 0.058f);
            float rightB = SdCapsule(p, new Vector2(0f, -0.05f), new Vector2(0.46f, 0.38f), 0.058f);
            float topB = SdCapsule(p, new Vector2(0f, -0.02f), new Vector2(0f, 0.52f), 0.058f);
            float nL = SdCircle(p, new Vector2(-0.48f, 0.40f), 0.135f);
            float nR = SdCircle(p, new Vector2(0.48f, 0.40f), 0.135f);
            float nT = SdCircle(p, new Vector2(0f, 0.56f), 0.155f);
            float d = SmoothMin(mid, leftB, 0.08f);
            d = SmoothMin(d, rightB, 0.08f);
            d = SmoothMin(d, topB, 0.08f);
            d = Mathf.Min(d, Mathf.Min(Mathf.Min(root, nL), Mathf.Min(nR, nT)));
            return d;
        }

        // 4 = Globe (Language)
        static float IconGlobe(Vector2 p)
        {
            float outer = SdRing(p, Vector2.zero, 0.62f, 0.062f);
            float inner = SdCircle(p, Vector2.zero, 0.62f);
            float eq = SdCapsule(p, new Vector2(-0.60f, 0f), new Vector2(0.60f, 0f), 0.042f);
            float mer = SdCapsule(p, new Vector2(0f, -0.60f), new Vector2(0f, 0.60f), 0.042f);
            float lon = SdEllipseStroke(p, 0.31f, 0.62f, 0.044f);
            float latUp = Mathf.Max(inner, SdRing(p, new Vector2(0f, 0.78f), 0.55f, 0.042f));
            float latDn = Mathf.Max(inner, SdRing(p, new Vector2(0f, -0.78f), 0.55f, 0.042f));
            float grid = Mathf.Min(Mathf.Min(eq, mer), Mathf.Min(lon, Mathf.Min(latUp, latDn)));
            return Mathf.Min(outer, Mathf.Max(inner, grid));
        }

        // 5 = Pause bars
        static float IconPause(Vector2 p)
        {
            float left = SdRoundedBox(p - new Vector2(-0.27f, 0f), new Vector2(0.145f, 0.54f), 0.08f);
            float right = SdRoundedBox(p - new Vector2(0.27f, 0f), new Vector2(0.145f, 0.54f), 0.08f);
            return Mathf.Min(left, right);
        }

        // 6 = Upgrade chevron (double upward)
        static float IconUpgrade(Vector2 p)
        {
            float u1 = SdCapsule(p, new Vector2(-0.46f, 0.06f), new Vector2(0f, 0.50f), 0.082f);
            float u2 = SdCapsule(p, new Vector2(0.46f, 0.06f), new Vector2(0f, 0.50f), 0.082f);
            float l1 = SdCapsule(p, new Vector2(-0.44f, -0.44f), new Vector2(0f, 0.00f), 0.072f);
            float l2 = SdCapsule(p, new Vector2(0.44f, -0.44f), new Vector2(0f, 0.00f), 0.072f);
            return Mathf.Min(SmoothMin(u1, u2, 0.04f), SmoothMin(l1, l2, 0.04f));
        }

        // 7 = Cancel (X)
        static float IconCancel(Vector2 p)
        {
            float a = SdCapsule(p, new Vector2(-0.46f, -0.46f), new Vector2(0.46f, 0.46f), 0.095f);
            float b = SdCapsule(p, new Vector2(-0.46f, 0.46f), new Vector2(0.46f, -0.46f), 0.095f);
            return SmoothMin(a, b, 0.06f);
        }

        // 8 = MusicNote (beamed eighth notes)
        static float IconMusicNote(Vector2 p)
        {
            var h1p = Rot(p - new Vector2(-0.34f, -0.38f), -0.35f);
            var h2p = Rot(p - new Vector2(0.26f, -0.26f), -0.35f);
            float h1 = SdRoundedBox(h1p, new Vector2(0.19f, 0.135f), 0.125f);
            float h2 = SdRoundedBox(h2p, new Vector2(0.19f, 0.135f), 0.125f);
            float s1 = SdCapsule(p, new Vector2(-0.19f, -0.34f), new Vector2(-0.19f, 0.42f), 0.056f);
            float s2 = SdCapsule(p, new Vector2(0.41f, -0.22f), new Vector2(0.41f, 0.56f), 0.056f);
            float beam = SdCapsule(p, new Vector2(-0.19f, 0.40f), new Vector2(0.41f, 0.55f), 0.088f);
            float beam2 = SdCapsule(p, new Vector2(-0.19f, 0.18f), new Vector2(0.41f, 0.33f), 0.052f);
            return Mathf.Min(Mathf.Min(h1, h2), SmoothMin(Mathf.Min(s1, s2), Mathf.Min(beam, beam2), 0.04f));
        }

        // 9 = Speaker + sound waves
        static float IconSpeaker(Vector2 p)
        {
            float box = SdRoundedBox(p - new Vector2(-0.43f, 0f), new Vector2(0.18f, 0.22f), 0.05f);
            float cone = SdTriangle(p, new Vector2(-0.32f, -0.18f), new Vector2(0.06f, -0.50f), new Vector2(0.06f, 0.50f));
            float cone2 = SdTriangle(p, new Vector2(-0.32f, -0.18f), new Vector2(0.06f, 0.50f), new Vector2(-0.32f, 0.18f));
            float body = SmoothMin(box, Mathf.Min(cone, cone2) - 0.04f, 0.04f);
            float w1 = SdArc(p - new Vector2(-0.02f, 0f), 0f, 0.72f, 0.34f, 0.055f);
            float w2 = SdArc(p - new Vector2(-0.02f, 0f), 0f, 0.78f, 0.58f, 0.055f);
            return Mathf.Min(body, Mathf.Min(w1, w2));
        }

        // 10 = VibratePhone
        static float IconVibratePhone(Vector2 p)
        {
            float outer = SdRoundedBox(p, new Vector2(0.30f, 0.56f), 0.09f);
            float inner = SdRoundedBox(p, new Vector2(0.20f, 0.38f), 0.03f);
            float phone = Mathf.Max(outer, -inner);
            float dot = SdCircle(p, new Vector2(0f, -0.46f), 0.045f);
            phone = Mathf.Min(phone, dot);
            float wl = SdArc(p - new Vector2(-0.24f, 0f), Mathf.PI, 0.62f, 0.28f, 0.052f);
            float wl2 = SdArc(p - new Vector2(-0.24f, 0f), Mathf.PI, 0.66f, 0.44f, 0.048f);
            float wr = SdArc(p - new Vector2(0.24f, 0f), 0f, 0.62f, 0.28f, 0.052f);
            float wr2 = SdArc(p - new Vector2(0.24f, 0f), 0f, 0.66f, 0.44f, 0.048f);
            return Mathf.Min(phone, Mathf.Min(Mathf.Min(wl, wl2), Mathf.Min(wr, wr2)));
        }

        // 11 = BackArrow
        static float IconBackArrow(Vector2 p)
        {
            float head1 = SdCapsule(p, new Vector2(-0.50f, 0f), new Vector2(-0.02f, 0.46f), 0.085f);
            float head2 = SdCapsule(p, new Vector2(-0.50f, 0f), new Vector2(-0.02f, -0.46f), 0.085f);
            float shaft = SdCapsule(p, new Vector2(-0.46f, 0f), new Vector2(0.56f, 0f), 0.085f);
            return SmoothMin(SmoothMin(head1, head2, 0.04f), shaft, 0.04f);
        }

        // 12 = FastForward (>>)
        static float IconFastForward(Vector2 p)
        {
            float t1 = SdTriangle(p, new Vector2(-0.58f, -0.46f), new Vector2(-0.58f, 0.46f), new Vector2(0.06f, 0f)) - 0.065f;
            float t2 = SdTriangle(p, new Vector2(-0.02f, -0.46f), new Vector2(-0.02f, 0.46f), new Vector2(0.62f, 0f)) - 0.065f;
            return Mathf.Min(t1, t2);
        }

        // 13 = Lock (padlock with keyhole)
        static float IconLock(Vector2 p)
        {
            float body = SdRoundedBox(p - new Vector2(0f, -0.22f), new Vector2(0.46f, 0.36f), 0.10f);
            float keyCircle = SdCircle(p, new Vector2(0f, -0.15f), 0.105f);
            float keySlot = SdCapsule(p, new Vector2(0f, -0.18f), new Vector2(0f, -0.36f), 0.055f);
            float keyhole = Mathf.Min(keyCircle, keySlot);
            body = Mathf.Max(body, -keyhole);

            float arch = SdArc(p - new Vector2(0f, 0.24f), Mathf.PI * 0.5f, Mathf.PI * 0.5f, 0.28f, 0.078f);
            float legL = SdCapsule(p, new Vector2(-0.28f, 0.04f), new Vector2(-0.28f, 0.24f), 0.078f);
            float legR = SdCapsule(p, new Vector2(0.28f, 0.04f), new Vector2(0.28f, 0.24f), 0.078f);
            return Mathf.Min(body, SmoothMin(arch, Mathf.Min(legL, legR), 0.03f));
        }

        // 14 = Merge (Y-arrows converging down)
        static float IconMerge(Vector2 p)
        {
            float leftArm = SdCapsule(p, new Vector2(-0.46f, 0.48f), new Vector2(0f, 0.02f), 0.078f);
            float rightArm = SdCapsule(p, new Vector2(0.46f, 0.48f), new Vector2(0f, 0.02f), 0.078f);
            float stem = SdCapsule(p, new Vector2(0f, 0.04f), new Vector2(0f, -0.52f), 0.078f);
            float head = SdTriangle(p, new Vector2(-0.28f, -0.26f), new Vector2(0.28f, -0.26f), new Vector2(0f, -0.62f)) - 0.04f;
            float nL = SdCircle(p, new Vector2(-0.48f, 0.50f), 0.115f);
            float nR = SdCircle(p, new Vector2(0.48f, 0.50f), 0.115f);
            float yShape = SmoothMin(SmoothMin(leftArm, rightArm, 0.07f), stem, 0.07f);
            return Mathf.Min(Mathf.Min(yShape, head), Mathf.Min(nL, nR));
        }

        // 15 = Recycle (3-arc bio-loop arrows)
        static float IconRecycle(Vector2 p)
        {
            float d = 10f;
            const float radius = 0.49f;
            for (int i = 0; i < 3; i++)
            {
                float aCenter = i * (Mathf.PI * 2f / 3f) + Mathf.PI * 0.5f;
                float arc = SdArc(p, aCenter, 0.62f, radius, 0.068f);
                // Arrowhead at clockwise leading end (aCenter - 0.68)
                float tipA = aCenter - 0.72f;
                Vector2 tipPos = new Vector2(Mathf.Cos(tipA), Mathf.Sin(tipA)) * radius;
                Vector2 tangent = new Vector2(Mathf.Sin(tipA), -Mathf.Cos(tipA)); // CW tangent
                Vector2 normal = new Vector2(Mathf.Cos(tipA), Mathf.Sin(tipA));
                Vector2 p0 = tipPos + tangent * 0.16f;
                Vector2 p1 = tipPos - tangent * 0.10f + normal * 0.17f;
                Vector2 p2 = tipPos - tangent * 0.10f - normal * 0.17f;
                float head = SdTriangle(p, p0, p1, p2) - 0.025f;
                d = Mathf.Min(d, SmoothMin(arc, head, 0.025f));
            }
            return d;
        }
    }
}
#endif
