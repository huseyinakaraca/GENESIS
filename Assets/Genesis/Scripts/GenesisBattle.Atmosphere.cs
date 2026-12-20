using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        [Header("Biome background motion")]
        [SerializeField, Range(0f, 2f)] float bgMotionIntensity = 1f;
        [SerializeField, Range(0f, 0.35f)] float bgParallaxAmplitude = 0.14f;
        [SerializeField, Range(0f, 0.05f)] float bgBreathingAmplitude = 0.018f;
        [SerializeField, Range(0f, 2f)] float bgVeilOpacityScale = 1f;

        const int AtmoMoteCount = 18;
        const int AtmoVeilCount = 2;

        SpriteRenderer driftSr;
        Sprite lastDriftSprite;
        Vector3 driftBaseScale = Vector3.one;
        SpriteRenderer cachedAuraSr;

        Transform atmoRoot;
        Transform[] atmoMotes;
        SpriteRenderer[] atmoRenderers;
        SpriteRenderer[] atmoVeils;
        Vector2[] atmoBasePos;
        float[] atmoSpeed;
        float[] atmoPhase;
        float[] atmoAmp;
        float[] atmoSize;
        Material atmoPlanktonMat;
        Color atmoColorA;
        Color atmoColorB;
        int atmoRegion = -1;
        bool atmoBuilt;

        void BuildAtmosphere()
        {
            if (atmoBuilt || !world || !glow) return;
            var root = new GameObject("Biome Atmosphere");
            root.transform.SetParent(world.transform, false);
            atmoRoot = root.transform;

            atmoMotes = new Transform[AtmoMoteCount];
            atmoRenderers = new SpriteRenderer[AtmoMoteCount];
            atmoBasePos = new Vector2[AtmoMoteCount];
            atmoSpeed = new float[AtmoMoteCount];
            atmoPhase = new float[AtmoMoteCount];
            atmoAmp = new float[AtmoMoteCount];
            atmoSize = new float[AtmoMoteCount];
            atmoVeils = new SpriteRenderer[AtmoVeilCount];

            Material sharedMat = vfxAddMat ? vfxAddMat : defaultSpriteMat;
            var rng = new System.Random(1337);

            for (int i = 0; i < AtmoVeilCount; i++)
            {
                var veil = Art("Atmosphere Veil " + i, glow, new Vector2(i == 0 ? -1.4f : 1.4f, i == 0 ? 1.8f : -1.5f), -3.8f, atmoRoot);
                var sr = veil.GetComponent<SpriteRenderer>();
                sr.sortingOrder = -38;
                if (sharedMat) sr.sharedMaterial = sharedMat;
                veil.transform.localScale = new Vector3(9.5f, 4.2f, 1f);
                atmoVeils[i] = sr;
            }

            for (int i = 0; i < AtmoMoteCount; i++)
            {
                float bx = (float)(rng.NextDouble() * 8.2 - 4.1);
                float by = (float)(rng.NextDouble() * 14.0 - 7.0);
                atmoBasePos[i] = new Vector2(bx, by);
                atmoSpeed[i] = 0.28f + (float)rng.NextDouble() * 0.55f;
                atmoPhase[i] = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                atmoAmp[i] = 0.22f + (float)rng.NextDouble() * 0.42f;
                atmoSize[i] = 0.14f + (float)rng.NextDouble() * 0.22f;

                var go = Art("Atmo Mote " + i, glow, atmoBasePos[i], -2.6f, atmoRoot);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sortingOrder = -26;
                if (sharedMat) sr.sharedMaterial = sharedMat;
                atmoMotes[i] = go.transform;
                atmoRenderers[i] = sr;
            }

            if (plankton)
            {
                var mr = plankton.GetComponent<MeshRenderer>();
                if (mr) atmoPlanktonMat = mr.sharedMaterial;
            }

            atmoBuilt = true;
            ApplyAtmosphereBiome(region);
        }

        void ApplyAtmosphereBiome(int biomeRegion)
        {
            if (!atmoBuilt) return;
            atmoRegion = biomeRegion;

            if (biomeRegion == 1)
            {
                // Volcanic Rift: rising warm ember motes + subtle heat shimmer veil
                atmoColorA = new Color(1.00f, 0.54f, 0.18f, 0.58f);
                atmoColorB = new Color(1.00f, 0.80f, 0.28f, 0.44f);
                atmoVeils[0].color = new Color(1.00f, 0.34f, 0.10f, 0.10f);
                atmoVeils[1].color = new Color(1.00f, 0.62f, 0.18f, 0.08f);
                if (atmoPlanktonMat) atmoPlanktonMat.color = new Color(1.00f, 0.58f, 0.24f, 0.52f);
            }
            else if (biomeRegion == 2)
            {
                // Crystal Colony: twinkling violet/ice-blue crystal glints + slow harmonic pulse
                atmoColorA = new Color(0.76f, 0.54f, 1.00f, 0.62f);
                atmoColorB = new Color(0.56f, 0.94f, 1.00f, 0.54f);
                atmoVeils[0].color = new Color(0.62f, 0.38f, 1.00f, 0.11f);
                atmoVeils[1].color = new Color(0.45f, 0.86f, 1.00f, 0.09f);
                if (atmoPlanktonMat) atmoPlanktonMat.color = new Color(0.72f, 0.68f, 1.00f, 0.60f);
            }
            else
            {
                // Abyssal Current: gentle bioluminescent turquoise plankton drift + flowing current tint
                atmoColorA = new Color(0.24f, 0.96f, 0.86f, 0.56f);
                atmoColorB = new Color(0.40f, 0.84f, 1.00f, 0.42f);
                atmoVeils[0].color = new Color(0.10f, 0.72f, 0.76f, 0.11f);
                atmoVeils[1].color = new Color(0.18f, 0.62f, 0.92f, 0.08f);
                if (atmoPlanktonMat) atmoPlanktonMat.color = new Color(0.33f, 0.89f, 0.77f, 0.73f);
            }

            Sprite moteSprite = (biomeRegion == 2 && visuals && visuals.vfxFrost) ? visuals.vfxFrost : glow;
            for (int i = 0; i < AtmoMoteCount; i++)
            {
                var sr = atmoRenderers[i];
                sr.sprite = moteSprite;
                sr.color = (i & 1) == 0 ? atmoColorA : atmoColorB;
                atmoMotes[i].localScale = Vector3.one * atmoSize[i] * (biomeRegion == 2 ? 1.15f : 1.0f);
            }
        }

        void AnimateBackgroundMotion(float z)
        {
            if (!drift) return;
            if (!driftSr) driftSr = drift.GetComponent<SpriteRenderer>();
            if (driftSr && driftSr.sprite != lastDriftSprite)
            {
                lastDriftSprite = driftSr.sprite;
                driftBaseScale = drift.localScale;
            }
            float m = bgMotionIntensity;
            float px = bgParallaxAmplitude * m;
            float br = bgBreathingAmplitude * m;

            if (atmoRegion == 1)
            {
                // Volcanic Rift: subtle warm thermal rise & steady heat breathing
                drift.localPosition = new Vector3(px * 0.72f * Mathf.Sin(z * 0.22f), px * 0.92f * Mathf.Sin(z * 0.31f), -5f);
                float breath = 1f + br * (0.5f + 0.5f * Mathf.Sin(z * 0.95f));
                drift.localScale = driftBaseScale * breath;
                drift.localRotation = Quaternion.Euler(0f, 0f, 0.30f * m * Mathf.Sin(z * 0.24f));
            }
            else if (atmoRegion == 2)
            {
                // Crystal Colony: serene harmonic breathing & gentle crystalline sway
                drift.localPosition = new Vector3(px * 0.65f * Mathf.Sin(z * 0.15f), px * 0.75f * Mathf.Cos(z * 0.13f), -5f);
                float breath = 1f + br * (0.5f + 0.5f * Mathf.Sin(z * 0.52f));
                drift.localScale = driftBaseScale * breath;
                drift.localRotation = Quaternion.Euler(0f, 0f, 0.40f * m * Mathf.Sin(z * 0.18f));
            }
            else
            {
                // Abyssal Current: calm underwater drift & soft membrane breathing
                drift.localPosition = new Vector3(px * 0.85f * Mathf.Sin(z * 0.19f), px * 1.05f * Mathf.Cos(z * 0.16f), -5f);
                float breath = 1f + br * (0.5f + 0.5f * Mathf.Sin(z * 0.62f));
                drift.localScale = driftBaseScale * breath;
                drift.localRotation = Quaternion.Euler(0f, 0f, 0.55f * m * Mathf.Sin(z * 0.14f));
            }
        }

        void AnimateAtmosphere(float z)
        {
            if (!atmoBuilt || !world || !world.activeSelf) return;

            if (atmoRegion == 1)
            {
                // Volcanic: embers rise smoothly & shimmer horizontally
                for (int i = 0; i < AtmoMoteCount; i++)
                {
                    float ph = atmoPhase[i];
                    float y = Mathf.Repeat(atmoBasePos[i].y + 7.5f + z * atmoSpeed[i] * 1.45f, 15.0f) - 7.5f;
                    float x = atmoBasePos[i].x + Mathf.Sin(z * 1.15f + ph) * atmoAmp[i];
                    atmoMotes[i].localPosition = new Vector3(x, y, -2.6f);
                    float flicker = 0.55f + 0.45f * Mathf.Sin(z * 4.2f + ph * 2f);
                    Color baseCol = (i & 1) == 0 ? atmoColorA : atmoColorB;
                    atmoRenderers[i].color = new Color(baseCol.r, baseCol.g, baseCol.b, baseCol.a * flicker);
                    float sc = atmoSize[i] * (0.85f + 0.30f * flicker);
                    atmoMotes[i].localScale = new Vector3(sc, sc, 1f);
                }
                atmoVeils[0].transform.localPosition = new Vector3(-1.2f + 0.55f * Mathf.Sin(z * 0.42f), 1.4f + 0.45f * Mathf.Cos(z * 0.33f), -3.8f);
                atmoVeils[1].transform.localPosition = new Vector3(1.2f + 0.55f * Mathf.Cos(z * 0.37f), -1.6f + 0.45f * Mathf.Sin(z * 0.29f), -3.8f);
                float hPulse = (0.08f + 0.04f * Mathf.Sin(z * 1.8f)) * bgVeilOpacityScale;
                atmoVeils[0].color = new Color(1.00f, 0.34f, 0.10f, Mathf.Clamp01(hPulse));
                atmoVeils[1].color = new Color(1.00f, 0.62f, 0.18f, Mathf.Clamp01(hPulse * 0.8f));
            }
            else if (atmoRegion == 2)
            {
                // Crystal: gentle floating twinkling glints & slow harmonic breathing
                for (int i = 0; i < AtmoMoteCount; i++)
                {
                    float ph = atmoPhase[i];
                    float x = atmoBasePos[i].x + Mathf.Sin(z * 0.35f + ph) * atmoAmp[i] * 0.7f;
                    float y = atmoBasePos[i].y + Mathf.Cos(z * 0.28f + ph * 1.3f) * atmoAmp[i] * 0.8f;
                    atmoMotes[i].localPosition = new Vector3(x, y, -2.6f);
                    atmoMotes[i].localRotation = Quaternion.Euler(0f, 0f, z * (i % 2 == 0 ? 24f : -20f) + ph * 30f);
                    float glint = 0.25f + 0.75f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(z * (1.8f + atmoSpeed[i]) + ph), 3f);
                    Color baseCol = (i & 1) == 0 ? atmoColorA : atmoColorB;
                    atmoRenderers[i].color = new Color(baseCol.r, baseCol.g, baseCol.b, baseCol.a * glint);
                    float sc = atmoSize[i] * (0.75f + 0.65f * glint);
                    atmoMotes[i].localScale = new Vector3(sc, sc, 1f);
                }
                float cPulse = (0.08f + 0.05f * Mathf.Sin(z * 1.05f)) * bgVeilOpacityScale;
                atmoVeils[0].transform.localPosition = new Vector3(-0.9f + 0.35f * Mathf.Sin(z * 0.22f), 2.0f + 0.30f * Mathf.Cos(z * 0.19f), -3.8f);
                atmoVeils[1].transform.localPosition = new Vector3(0.9f + 0.35f * Mathf.Cos(z * 0.24f), -1.8f + 0.30f * Mathf.Sin(z * 0.21f), -3.8f);
                atmoVeils[0].color = new Color(0.62f, 0.38f, 1.00f, Mathf.Clamp01(cPulse));
                atmoVeils[1].color = new Color(0.45f, 0.86f, 1.00f, Mathf.Clamp01(cPulse * 0.88f));
            }
            else
            {
                // Abyssal: serene downward/lateral bioluminescent plankton current drift
                for (int i = 0; i < AtmoMoteCount; i++)
                {
                    float ph = atmoPhase[i];
                    float y = 7.5f - Mathf.Repeat(7.5f - atmoBasePos[i].y + z * atmoSpeed[i] * 0.55f, 15.0f);
                    float x = atmoBasePos[i].x + Mathf.Sin(z * 0.52f + ph) * atmoAmp[i];
                    atmoMotes[i].localPosition = new Vector3(x, y, -2.6f);
                    float breathe = 0.50f + 0.50f * Mathf.Sin(z * 1.35f + ph);
                    Color baseCol = (i & 1) == 0 ? atmoColorA : atmoColorB;
                    atmoRenderers[i].color = new Color(baseCol.r, baseCol.g, baseCol.b, baseCol.a * breathe);
                    float sc = atmoSize[i] * (0.88f + 0.24f * breathe);
                    atmoMotes[i].localScale = new Vector3(sc, sc, 1f);
                }
                atmoVeils[0].transform.localPosition = new Vector3(-1.3f + 0.65f * Mathf.Sin(z * 0.26f), 1.6f + 0.55f * Mathf.Cos(z * 0.21f), -3.8f);
                atmoVeils[1].transform.localPosition = new Vector3(1.3f + 0.65f * Mathf.Cos(z * 0.23f), -1.6f + 0.55f * Mathf.Sin(z * 0.18f), -3.8f);
                float aPulse = (0.09f + 0.04f * Mathf.Sin(z * 0.9f)) * bgVeilOpacityScale;
                atmoVeils[0].color = new Color(0.10f, 0.72f, 0.76f, Mathf.Clamp01(aPulse));
                atmoVeils[1].color = new Color(0.18f, 0.62f, 0.92f, Mathf.Clamp01(aPulse * 0.75f));
            }
        }
    }
}
