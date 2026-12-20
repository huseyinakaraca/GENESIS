using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        [Header("Visual Catalog (GENESIS_Visuals)")]
        [SerializeField] GenesisVisualCatalog visuals;

        Material defaultSpriteMat;
        Material vfxAddMat;
        bool hasCustomEnemyArt;
        bool hasCustomBossArt;

        bool HasCompleteCatalogCells() => visuals && ciliumArt && sporeArt && vesperArt && enemyArt;

        void ApplyVisualCatalog()
        {
            if (!visuals) return;
            if (!abyssBackground && visuals.abyssBg) abyssBackground = visuals.abyssBg;
            if (!volcanicBackground && visuals.volcanicBg) volcanicBackground = visuals.volcanicBg;
            if (!crystalBackground && visuals.crystalBg) crystalBackground = visuals.crystalBg;

            if (!ciliumArt) ciliumArt = visuals.GetTowerTier(0, 1);
            if (!sporeArt) sporeArt = visuals.GetTowerTier(1, 1);
            if (!vesperArt) vesperArt = visuals.GetTowerTier(2, 1);

            if (!miraArt) miraArt = visuals.hybridMira;
            if (!lumenArt) lumenArt = visuals.hybridLumen;
            if (!asterArt) asterArt = visuals.hybridAster;

            if (!enemyArt) enemyArt = visuals.GetEnemy(0, 0);
            if (!bossArt) bossArt = visuals.GetBoss(0);

            hasCustomEnemyArt = enemyArt != null || (visuals.abyssEnemies != null && visuals.abyssEnemies.Length > 0 && visuals.abyssEnemies[0] != null);
            hasCustomBossArt = bossArt != null || visuals.abyssBoss != null;
            vfxAddMat = visuals.vfxAdditiveMaterial ? visuals.vfxAdditiveMaterial : null;
        }

        static readonly Color[] ClassAccentHues =
        {
            new Color(0.38f, 0.88f, 1.00f), // 0: Silyum (Tesla)
            new Color(0.86f, 0.98f, 0.35f), // 1: Spor Zırhı (Spore)
            new Color(0.55f, 0.92f, 1.00f), // 2: Vesper (Frost)
            new Color(0.52f, 1.00f, 0.32f), // 3: Venom
            new Color(1.00f, 0.46f, 0.24f), // 4: Burst
            new Color(0.42f, 0.96f, 0.78f), // 5: Guardian
        };

        Color ClassHue(int type) => ClassAccentHues[Mathf.Clamp(type, 0, ClassAccentHues.Length - 1)];

        Sprite UnitVisualSprite(Unit u)
        {
            if (u.second >= 0)
            {
                int hid = UnitHybridId(u);
                if (visuals && hid >= 0)
                {
                    var catHybrid = visuals.GetHybrid(hid);
                    if (catHybrid) return catHybrid;
                }
                var hybrid = MixedArt(hid);
                if (hybrid) return hybrid;
            }
            if (visuals)
            {
                var tiered = visuals.GetTowerTier(u.type, u.tier);
                if (tiered) return tiered;
            }
            int ai = Mathf.Clamp(species[u.type].atlasIndex, 0, cells.Length - 1);
            return cells[ai];
        }

        Sprite EnemyVisualSprite(Enemy e)
        {
            if (e.miniBoss)
            {
                if (visuals)
                {
                    var mb = visuals.GetMiniBoss(region, e.miniVariant);
                    if (mb) return mb;
                    var fb = visuals.GetBoss(region);
                    if (fb) return fb;
                }
                return bossArt ? bossArt : cells[3];
            }
            if (e.boss)
            {
                if (visuals)
                {
                    var b = visuals.GetBoss(region);
                    if (b) return b;
                }
                return bossArt ? bossArt : cells[3];
            }
            if (visuals)
            {
                int idx = e.kind == Strain.Swift ? 1 : e.kind == Strain.Swarm ? 2 : (e.kind == Strain.Armored || e.kind == Strain.Heavy) ? 3 : 0;
                var sp = visuals.GetEnemy(region, idx);
                if (sp) return sp;
            }
            return cells[3];
        }

        void DecorateTierVisual(Unit u)
        {
            bool isHybrid = u.second >= 0;
            bool show = u.tier > 1 || (visuals && (isHybrid || u.type >= 0));
            u.crown.gameObject.SetActive(show);
            if (!show) return;

            Color classHue = ClassHue(u.type);
            if (isHybrid)
                classHue = Color.Lerp(classHue, ClassHue(u.second), 0.5f);

            // Distinct per-tier biological energy halo across all 6 classes (AnimateSkin drives harmonic spin & pulse)
            if (u.tier == 1)
            {
                u.crown.sprite = isHybrid && visuals && visuals.vfxFusion ? visuals.vfxFusion : glow;
                u.crown.color = new Color(classHue.r, classHue.g, classHue.b, isHybrid ? 0.44f : 0.18f);
                u.crown.transform.localScale = Vector3.one * (isHybrid ? 1.24f : 1.06f);
            }
            else if (u.tier == 2)
            {
                u.crown.sprite = isHybrid && visuals && visuals.vfxFusion ? visuals.vfxFusion : membrane;
                Color c = Color.Lerp(new Color(0.45f, 0.98f, 0.92f), classHue, 0.45f);
                u.crown.color = new Color(c.r, c.g, c.b, 0.44f);
                u.crown.transform.localScale = Vector3.one * 1.20f;
            }
            else if (u.tier == 3)
            {
                u.crown.sprite = visuals && visuals.vfxSpawn ? visuals.vfxSpawn : membrane;
                Color c = Color.Lerp(new Color(0.84f, 0.56f, 1f), classHue, 0.40f);
                u.crown.color = new Color(c.r, c.g, c.b, 0.56f);
                u.crown.transform.localScale = Vector3.one * 1.34f;
            }
            else if (u.tier == 4)
            {
                u.crown.sprite = visuals && visuals.vfxMutation ? visuals.vfxMutation : membrane;
                Color c = Color.Lerp(new Color(0.48f, 1f, 0.58f), classHue, 0.35f);
                u.crown.color = new Color(c.r, c.g, c.b, 0.66f);
                u.crown.transform.localScale = Vector3.one * 1.48f;
            }
            else
            {
                u.crown.sprite = visuals && visuals.vfxApexEvolution ? visuals.vfxApexEvolution : glow;
                Color c = Color.Lerp(new Color(1f, 0.80f, 0.30f), classHue, 0.22f);
                u.crown.color = new Color(c.r, c.g, c.b, 0.84f);
                u.crown.transform.localScale = Vector3.one * 1.66f;
            }

            if (vfxAddMat && (u.tier >= 3 || isHybrid))
                u.crown.sharedMaterial = vfxAddMat;
            else if (defaultSpriteMat)
                u.crown.sharedMaterial = defaultSpriteMat;
        }

        Effect SpawnVfx(Sprite sp, Vector2 p, Color c, float startSize, float endSize, float duration, float spinDeg, bool additive, float delay = 0f)
        {
            if (!sp) return null;
            var e = Rent(p, c, startSize, false, duration);
            e.art.sprite = sp;
            e.startScale = startSize;
            e.endScale = endSize;
            e.spin = spinDeg;
            e.additive = additive;
            e.delay = delay;
            e.art.enabled = delay <= 0f;
            if (additive && vfxAddMat) e.art.sharedMaterial = vfxAddMat;
            else if (defaultSpriteMat) e.art.sharedMaterial = defaultSpriteMat;
            return e;
        }

        void PlaySpawnVfx(Vector2 p)
        {
            if (!visuals || !visuals.vfxSpawn) { Burst(p, mint, 2f); return; }
            SpawnVfx(visuals.vfxSpawn, p, new Color(0.6f, 1f, 0.96f, 0.95f), 0.35f, 2.0f, 0.55f, 120f, true);
        }

        void PlayAttackVfx(Unit unit, Vector2 end, Color color)
        {
            Vector2 origin = unit.go.transform.position;
            Vector2 dir = end - origin;
            float dist = dir.magnitude;
            Vector2 fwd = dist > 0.001f ? dir / dist : Vector2.right;
            Vector2 start = origin + fwd * 0.22f;
            float angle = Mathf.Atan2(fwd.y, fwd.x) * Mathf.Rad2Deg;
            float span = Mathf.Max(0.2f, (end - start).magnitude);
            int hid = unit.second >= 0 ? UnitHybridId(unit) : -1;
            float impactDelay = unit.type == 0 ? 0f : 0.09f;

            if (unit.type == 0 && visuals && visuals.vfxTesla)
            {
                // VFX_Tesla artwork is diagonal BL->TR (+45°); bridge cleanly from muzzle midpoint to target
                Vector2 mid = (start + end) * 0.5f;
                var bolt = Rent(mid, new Color(0.76f, 0.97f, 1f, 1f), 1.0f, false, 0.14f);
                bolt.art.sprite = visuals.vfxTesla;
                bolt.startScale = Mathf.Max(0.45f, span / 1.18f);
                bolt.endScale = Mathf.Max(0.42f, span / 1.24f);
                bolt.go.transform.localScale = Vector3.one * bolt.startScale;
                bolt.go.transform.rotation = Quaternion.Euler(0, 0, angle - 45f);
                if (vfxAddMat) bolt.art.sharedMaterial = vfxAddMat;
                SpawnVfx(visuals.vfxTesla, end, new Color(0.58f, 0.94f, 1f, 0.9f), 0.22f, 0.78f, 0.16f, 220f, true, 0f);
            }
            else if (unit.type == 1 && visuals && visuals.vfxSpore)
            {
                // VFX_Spore head points TR (+45°); rotate by angle - 45° so head leads toward enemy
                var orb = Rent(start, new Color(0.92f, 1f, 0.52f, 1f), 0.50f, true, 0.11f);
                orb.art.sprite = visuals.vfxSpore;
                orb.to = end;
                orb.bend = 0.08f;
                orb.startScale = 0.50f;
                orb.endScale = 0.65f;
                orb.go.transform.rotation = Quaternion.Euler(0, 0, angle - 45f);
                if (vfxAddMat) orb.art.sharedMaterial = vfxAddMat;
                SpawnVfx(visuals.vfxBurst ? visuals.vfxBurst : visuals.vfxSpore, end, new Color(0.95f, 0.88f, 0.35f, 0.9f), 0.24f, 1.45f, 0.28f, 95f, true, 0.09f);
            }
            else if (unit.type == 2 && visuals && visuals.vfxFrost)
            {
                var wave = Rent(start, new Color(0.74f, 0.96f, 1f, 1f), 0.42f, true, 0.12f);
                wave.art.sprite = visuals.vfxFrost;
                wave.to = end;
                wave.startScale = 0.42f;
                wave.endScale = 0.92f;
                wave.go.transform.rotation = Quaternion.Euler(0, 0, angle);
                if (vfxAddMat) wave.art.sharedMaterial = vfxAddMat;
                SpawnVfx(visuals.vfxFrost, end, new Color(0.72f, 0.95f, 1f, 0.85f), 0.28f, 1.15f, 0.28f, -110f, true, 0.10f);
                impactDelay = 0.10f;
            }
            else if (unit.type == 3 && visuals && visuals.vfxVenom)
            {
                // Venom: toxic globule projectile + splash & DoT aura ring
                var glob = Rent(start, new Color(0.62f, 1f, 0.34f, 1f), 0.44f, true, 0.12f);
                glob.art.sprite = visuals.vfxVenom;
                glob.to = end;
                glob.bend = -0.07f;
                glob.startScale = 0.42f;
                glob.endScale = 0.68f;
                glob.spin = 160f;
                if (vfxAddMat) glob.art.sharedMaterial = vfxAddMat;
                SpawnVfx(visuals.vfxVenom, end, new Color(0.58f, 1f, 0.30f, 0.92f), 0.28f, 1.25f, 0.34f, 85f, true, 0.10f);
                SpawnVfx(visuals.vfxDissolve ? visuals.vfxDissolve : visuals.vfxVenom, end, new Color(0.45f, 0.95f, 0.28f, 0.55f), 0.22f, 1.05f, 0.44f, -60f, true, 0.14f);
                impactDelay = 0.10f;
            }
            else if (unit.type == 4 && visuals && visuals.vfxBurst)
            {
                // Burst: heavy magma orb + wide AoE explosion
                var shell = Rent(start, new Color(1f, 0.54f, 0.22f, 1f), 0.52f, true, 0.14f);
                shell.art.sprite = visuals.vfxBurst;
                shell.to = end;
                shell.bend = 0.12f;
                shell.startScale = 0.46f;
                shell.endScale = 0.78f;
                shell.spin = 180f;
                if (vfxAddMat) shell.art.sharedMaterial = vfxAddMat;
                SpawnVfx(visuals.vfxBurst, end, new Color(1f, 0.48f, 0.18f, 0.96f), 0.38f, 2.25f, 0.36f, 115f, true, 0.12f);
                SpawnVfx(visuals.vfxSpawn ? visuals.vfxSpawn : visuals.vfxBurst, end, new Color(1f, 0.80f, 0.32f, 0.78f), 0.30f, 1.85f, 0.30f, -95f, true, 0.13f);
                impactDelay = 0.12f;
            }
            else if (unit.type == 5 && visuals && visuals.vfxGuardian)
            {
                // Guardian: bio-shield pulse around defender + gentle mint dart to target
                SpawnVfx(visuals.vfxGuardian, origin, new Color(0.46f, 1f, 0.84f, 0.65f), 0.72f, 1.48f, 0.34f, 35f, true, 0f);
                var shieldDart = Rent(start, new Color(0.55f, 1f, 0.88f, 0.95f), 0.38f, true, 0.11f);
                shieldDart.art.sprite = visuals.vfxGuardian;
                shieldDart.to = end;
                shieldDart.startScale = 0.36f;
                shieldDart.endScale = 0.60f;
                if (vfxAddMat) shieldDart.art.sharedMaterial = vfxAddMat;
                SpawnVfx(visuals.vfxGuardian, end, new Color(0.52f, 1f, 0.84f, 0.80f), 0.25f, 0.98f, 0.26f, -55f, true, 0.09f);
                impactDelay = 0.09f;
            }
            else
            {
                AttackFxLegacy(unit, end, color);
                return;
            }

            // Hybrid-specific signature overlays (0..5)
            if (visuals)
            {
                if (hid == 0 && visuals.vfxVenom)
                {
                    SpawnVfx(visuals.vfxVenom, end, new Color(0.78f, 1f, 0.38f, 0.85f), 0.20f, 0.95f, 0.30f, 75f, true, impactDelay);
                }
                else if (hid == 1 && visuals.vfxFrost)
                {
                    SpawnVfx(visuals.vfxFrost, end, new Color(0.58f, 0.96f, 1f, 0.72f), 0.18f, 0.82f, 0.22f, -150f, true, impactDelay);
                }
                else if (hid == 2 && visuals.vfxBurst)
                {
                    SpawnVfx(visuals.vfxBurst, end, new Color(1f, 0.68f, 0.28f, 0.82f), 0.22f, 1.05f, 0.24f, 130f, true, impactDelay);
                }
                else if (hid == 3)
                {
                    // BioShield: poison-shield dual pulse
                    if (visuals.vfxVenom)
                        SpawnVfx(visuals.vfxVenom, end, new Color(0.56f, 1f, 0.42f, 0.88f), 0.24f, 1.15f, 0.34f, 80f, true, impactDelay);
                    if (visuals.vfxGuardian)
                        SpawnVfx(visuals.vfxGuardian, origin, new Color(0.42f, 1f, 0.78f, 0.72f), 0.85f, 1.68f, 0.42f, -35f, true, 0f);
                }
                else if (hid == 4)
                {
                    // FrostBomb: frost-burst explosive AoE
                    if (visuals.vfxFrost)
                        SpawnVfx(visuals.vfxFrost, end, new Color(0.68f, 0.94f, 1f, 0.92f), 0.34f, 2.05f, 0.38f, -125f, true, impactDelay);
                    if (visuals.vfxBurst)
                        SpawnVfx(visuals.vfxBurst, end, new Color(0.75f, 0.92f, 1f, 0.85f), 0.32f, 1.85f, 0.32f, 95f, true, impactDelay + 0.02f);
                }
                else if (hid == 5)
                {
                    // LifeSeed: golden-green harmonic pulse
                    var lifeSp = visuals.vfxEvolution ? visuals.vfxEvolution : visuals.vfxGuardian;
                    if (lifeSp)
                        SpawnVfx(lifeSp, origin, new Color(0.84f, 1f, 0.46f, 0.78f), 0.75f, 1.90f, 0.46f, 55f, true, 0f);
                    if (visuals.vfxGuardian)
                        SpawnVfx(visuals.vfxGuardian, end, new Color(0.95f, 0.96f, 0.48f, 0.76f), 0.24f, 1.05f, 0.28f, -45f, true, impactDelay);
                }
                else if (unit.gene == 3 && visuals.vfxVenom)
                {
                    SpawnVfx(visuals.vfxVenom, end, new Color(0.78f, 1f, 0.38f, 0.85f), 0.20f, 0.95f, 0.30f, 75f, true, impactDelay);
                }
            }
        }

        [Header("Merge & evolution VFX")]
        [SerializeField, Range(0.6f, 1.8f)] float mergeVfxScale = 1.15f;
        [SerializeField, Range(0.6f, 2f)] float hybridVfxScale = 1.30f;
        [SerializeField, Range(0.6f, 1.8f)] float evolutionVfxScale = 1.20f;
        [SerializeField, Range(0.10f, 0.45f)] float mergeTrailDuration = 0.22f;

        void PlayMergeVfx(Vector2 p, Color c, bool isHybrid, int newTier, Vector2? fromPos = null, Color? secondColor = null)
        {
            Color c2 = secondColor ?? Color.Lerp(c, Color.white, 0.4f);
            float scale = isHybrid ? hybridVfxScale : mergeVfxScale;

            // Source -> Target convergence trails (makes merges visibly connect the two cells)
            if (fromPos.HasValue && Vector2.Distance(fromPos.Value, p) > 0.08f && free.Count > 2)
            {
                int streams = isHybrid ? 4 : 2;
                int avail = Mathf.Min(streams, Mathf.Max(0, free.Count - 2));
                for (int i = 0; i < avail; i++)
                {
                    Color tc = (isHybrid && (i & 1) == 1) ? c2 : c;
                    tc.a = 0.92f;
                    var trail = Rent(fromPos.Value, tc, isHybrid ? 0.34f : 0.26f, true, mergeTrailDuration + (i / 2) * 0.06f);
                    trail.to = p;
                    trail.bend = (i % 2 == 0 ? 1f : -1f) * (isHybrid ? 0.48f : 0.26f);
                    trail.startScale = isHybrid ? 0.36f : 0.28f;
                    trail.endScale = 0.14f;
                    if (vfxAddMat) trail.art.sharedMaterial = vfxAddMat;
                }
            }

            if (!visuals) { Flourish(p, c, false); Burst(p, c, 1.8f * scale); return; }

            if (isHybrid)
            {
                if (visuals.vfxFusion)
                    SpawnVfx(visuals.vfxFusion, p, Color.white, 0.45f * scale, 2.70f * scale, 0.72f, 185f, true);
                if (visuals.vfxEvolution ? visuals.vfxEvolution : visuals.vfxSpawn)
                    SpawnVfx(visuals.vfxEvolution ? visuals.vfxEvolution : visuals.vfxSpawn, p, Color.Lerp(c, c2, 0.5f), 0.38f * scale, 2.25f * scale, 0.62f, -150f, true, 0.04f);

                // Dual-color orbiting hybrid sparks
                int sparks = Mathf.Min(6, Mathf.Max(0, free.Count - 1));
                for (int i = 0; i < sparks; i++)
                {
                    float a = i * (Mathf.PI * 2f / Mathf.Max(1, sparks));
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Color sc = (i & 1) == 0 ? c : c2;
                    sc.a = 0.95f;
                    var orb = Rent(p + dir * 0.2f, sc, 0.26f * scale, true, 0.52f);
                    orb.to = p + dir * (1.45f * scale);
                    orb.bend = 0.36f;
                    orb.startScale = 0.28f * scale;
                    orb.endScale = 0.05f;
                    if (vfxAddMat) orb.art.sharedMaterial = vfxAddMat;
                }

                if (entranceShakeRemaining <= 0f || 0.022f >= entranceShakeAmplitude)
                {
                    entranceShakeDuration = entranceShakeRemaining = 0.22f;
                    entranceShakeAmplitude = 0.022f;
                }
            }
            else if (newTier >= 5 && visuals.vfxApexEvolution)
            {
                SpawnVfx(visuals.vfxApexEvolution, p, new Color(1f, 0.88f, 0.45f, 1f), 0.42f * scale, 2.95f * scale, 0.82f, 70f, true);
                SpawnVfx(visuals.vfxBurst ? visuals.vfxBurst : visuals.vfxEvolution, p, gold, 0.30f * scale, 2.20f * scale, 0.56f, -95f, true, 0.05f);
                int petals = Mathf.Min(5, Mathf.Max(0, free.Count - 1));
                for (int i = 0; i < petals; i++)
                {
                    float a = i * (Mathf.PI * 2f / Mathf.Max(1, petals));
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var pt = Rent(p + dir * 0.14f, Color.Lerp(c, gold, 0.55f), 0.28f * scale, true, 0.54f);
                    pt.to = p + dir * (1.35f * scale);
                    pt.bend = 0.16f;
                    pt.startScale = 0.28f * scale;
                    pt.endScale = 0.04f;
                    if (vfxAddMat) pt.art.sharedMaterial = vfxAddMat;
                }
            }
            else
            {
                if (visuals.vfxEvolution)
                    SpawnVfx(visuals.vfxEvolution, p, Color.Lerp(new Color(0.75f, 1f, 0.78f, 0.95f), c, 0.45f), 0.36f * scale, 2.15f * scale, 0.58f, 95f, true);
                int petals = Mathf.Min(5, Mathf.Max(0, free.Count - 1));
                for (int i = 0; i < petals; i++)
                {
                    float a = i * (Mathf.PI * 2f / Mathf.Max(1, petals)) + 0.3f;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var pt = Rent(p + dir * 0.12f, new Color(c.r, c.g, c.b, 0.92f), 0.22f * scale, true, 0.42f);
                    pt.to = p + dir * (1.05f * scale);
                    pt.bend = 0.12f;
                    pt.startScale = 0.24f * scale;
                    pt.endScale = 0.04f;
                    if (vfxAddMat) pt.art.sharedMaterial = vfxAddMat;
                }
            }
            Flourish(p, c, false);
        }

        void PlayMutationVfx(Vector2 p, int geneBranch = -1)
        {
            Color branchCol = geneBranch >= 0 ? Color.HSVToRGB(0.135f * geneBranch + 0.08f, 0.78f, 1f) : gold;
            float s = evolutionVfxScale;
            if (visuals && visuals.vfxMutation)
                SpawnVfx(visuals.vfxMutation, p, Color.Lerp(branchCol, Color.white, 0.32f), 0.42f * s, 2.55f * s, 0.70f, 138f, true);
            if (visuals && visuals.vfxApexEvolution)
                SpawnVfx(visuals.vfxApexEvolution, p, new Color(branchCol.r, branchCol.g, branchCol.b, 0.88f), 0.32f * s, 2.25f * s, 0.76f, -55f, true, 0.08f);

            // Staggered inward-converging then outward-blooming DNA motes (distinct from Merge/Fusion)
            int motes = Mathf.Min(6, Mathf.Max(0, free.Count - 1));
            for (int i = 0; i < motes; i++)
            {
                float a = i * (Mathf.PI * 2f / Mathf.Max(1, motes));
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                bool inward = i < 3;
                Vector2 from = inward ? p + dir * (1.15f * s) : p + dir * 0.16f;
                Vector2 to = inward ? p + dir * 0.12f : p + dir * (1.35f * s);
                Color mc = i % 2 == 0 ? branchCol : Color.Lerp(branchCol, gold, 0.45f);
                mc.a = 0.94f;
                var m = Rent(from, mc, 0.24f * s, true, inward ? 0.28f : 0.46f);
                m.to = to;
                m.bend = inward ? 0.28f : -0.22f;
                m.delay = inward ? 0f : 0.22f;
                m.art.enabled = m.delay <= 0f;
                m.startScale = 0.24f * s;
                m.endScale = 0.05f;
                if (vfxAddMat) m.art.sharedMaterial = vfxAddMat;
            }
            Flourish(p, branchCol, true);
        }

        [Header("Death fragmentation VFX")]
        [SerializeField, Range(2, 10)] int deathFragmentCount = 5;
        [SerializeField, Range(0.5f, 2f)] float deathBurstScale = 1.15f;
        [SerializeField, Range(0.4f, 2f)] float deathDispersionRadius = 1.05f;

        void PlayDissolveVfx(Vector2 p, bool isBoss) => PlayDissolveVfx(p, isBoss, Color.white);

        void PlayDissolveVfx(Vector2 p, bool isBoss, Color tint)
        {
            Color coreTone = isBoss ? new Color(1f, 0.72f, 0.45f, 1f) : Color.Lerp(tint, new Color(1f, 0.65f, 0.48f, 1f), 0.55f);
            coreTone.a = isBoss ? 1f : 0.94f;
            if (visuals && visuals.vfxDissolve)
            {
                SpawnVfx(visuals.vfxDissolve, p, coreTone,
                    (isBoss ? 0.78f : 0.34f) * deathBurstScale,
                    (isBoss ? 3.2f : 1.42f) * deathBurstScale,
                    isBoss ? 0.85f : 0.48f,
                    isBoss ? 60f : 120f, true);
            }
            else
            {
                Burst(p, new Color(1f, 0.29f, 0.23f), (isBoss ? 2.6f : 1.1f) * deathBurstScale);
            }
            if (isBoss && visuals && visuals.vfxBurst)
                SpawnVfx(visuals.vfxBurst, p, new Color(1f, 0.55f, 0.28f, 1f), 0.6f * deathBurstScale, 4.0f * deathBurstScale, 0.72f, -75f, true);

            // Additive expanding membrane ring (uses pooled Rent safely)
            if (free.Count > 1 && membrane)
            {
                var ring = Rent(p, new Color(coreTone.r, coreTone.g, coreTone.b, 0.78f), 0.24f * deathBurstScale, false, isBoss ? 0.56f : 0.34f);
                ring.art.sprite = membrane;
                ring.startScale = (isBoss ? 0.60f : 0.24f) * deathBurstScale;
                ring.endScale = (isBoss ? 3.60f : 1.55f) * deathBurstScale;
                ring.spin = isBoss ? -55f : 80f;
                if (vfxAddMat) ring.art.sharedMaterial = vfxAddMat;
            }

            // Pooled curving biological fragments dispersing outward
            int targetCount = deathFragmentCount + (isBoss ? 3 : 0);
            int avail = Mathf.Min(targetCount, Mathf.Max(0, free.Count - 2));
            Color biomeHi = MiniBossTone(region);
            float radius = deathDispersionRadius * (isBoss ? 1.85f : 1f);
            float baseAngle = (p.x * 1.7f + p.y * 2.3f);
            for (int i = 0; i < avail; i++)
            {
                float a = baseAngle + i * (Mathf.PI * 2f / Mathf.Max(1, avail));
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float dist = radius * (0.68f + (i % 3) * 0.22f);
                Color fragCol = (i % 2 == 0) ? Color.Lerp(tint, biomeHi, 0.45f) : coreTone;
                fragCol.a = 0.92f;
                var frag = Rent(p + dir * 0.08f, fragCol, (isBoss ? 0.34f : 0.22f) * deathBurstScale, true, (isBoss ? 0.58f : 0.38f) + (i % 2) * 0.08f);
                frag.to = p + dir * dist;
                frag.bend = (i % 2 == 0 ? 1f : -1f) * 0.16f;
                frag.startScale = (isBoss ? 0.34f : 0.22f) * deathBurstScale;
                frag.endScale = 0.05f;
                if (vfxAddMat) frag.art.sharedMaterial = vfxAddMat;
            }

            // Two soft rising energy wisps
            int wisps = Mathf.Min(2, Mathf.Max(0, free.Count - 1));
            for (int w = 0; w < wisps; w++)
            {
                float side = w == 0 ? -0.28f : 0.28f;
                var wc = Color.Lerp(biomeHi, Color.white, 0.38f);
                wc.a = 0.65f;
                var wisp = Rent(p, wc, (isBoss ? 0.42f : 0.26f) * deathBurstScale, true, isBoss ? 0.72f : 0.46f);
                wisp.to = p + new Vector2(side * (isBoss ? 1.6f : 1f), isBoss ? 1.5f : 0.85f);
                wisp.bend = -side * 0.3f;
                wisp.startScale = (isBoss ? 0.40f : 0.24f) * deathBurstScale;
                wisp.endScale = 0.04f;
                if (vfxAddMat) wisp.art.sharedMaterial = vfxAddMat;
            }
        }

        [Header("DNA gain VFX")]
        [SerializeField, Range(1, 5)] int dnaOrbCount = 2;
        [SerializeField, Range(0.25f, 1f)] float dnaOrbDuration = 0.50f;
        [SerializeField, Range(0f, 0.6f)] float dnaOrbArc = 0.24f;
        [SerializeField] Color dnaOrbColor = new Color(1f, 0.84f, 0.34f, 0.95f);

        Vector2 DnaHudWorldPoint()
        {
            if (cam)
            {
                Rect pr = cam.pixelRect;
                if (pr.width > 10f && pr.height > 10f)
                {
                    Vector3 sp = new Vector3(pr.x + pr.width * 0.14f, pr.y + pr.height * 0.935f, Mathf.Abs(cam.transform.position.z));
                    return cam.ScreenToWorldPoint(sp);
                }
            }
            return new Vector2(-3.1f, 6.85f);
        }

        void PlayDnaGainVfx(Vector2 fromWorld, int amount)
        {
            if (testing || amount <= 0 || !world || free.Count <= 2) return;
            PlaySfx(SfxEvent.DnaGain);
            int desired = amount >= 10 ? dnaOrbCount : Mathf.Min(dnaOrbCount, 1 + amount / 5);
            int count = Mathf.Clamp(Mathf.Min(desired, free.Count - 2), 1, 5);
            Vector2 dest = DnaHudWorldPoint();
            Color coreGold = Color.Lerp(dnaOrbColor, Color.white, 0.25f);
            for (int i = 0; i < count; i++)
            {
                float offsetAngle = (i - (count - 1) * 0.5f) * 0.9f;
                Vector2 start = fromWorld + new Vector2(Mathf.Cos(offsetAngle), Mathf.Sin(offsetAngle)) * 0.16f;
                float dur = dnaOrbDuration * (0.92f + i * 0.08f);
                var orb = Rent(start, i == 0 ? coreGold : dnaOrbColor, 0.32f, true, dur);
                orb.art.sprite = glow;
                orb.to = dest;
                orb.bend = (i % 2 == 0 ? 1f : -1f) * dnaOrbArc * (0.8f + i * 0.18f);
                orb.startScale = 0.34f;
                orb.endScale = 0.14f;
                orb.delay = i * 0.045f;
                orb.art.enabled = orb.delay <= 0f;
                if (vfxAddMat) orb.art.sharedMaterial = vfxAddMat;
            }
            if (free.Count > 1)
            {
                var pop = Rent(dest, dnaOrbColor, 0.18f, false, 0.22f);
                pop.art.sprite = visuals && visuals.vfxSpawn ? visuals.vfxSpawn : glow;
                pop.startScale = 0.18f;
                pop.endScale = 0.85f;
                pop.spin = 120f;
                pop.delay = dnaOrbDuration * 0.86f;
                pop.art.enabled = false;
                if (vfxAddMat) pop.art.sharedMaterial = vfxAddMat;
            }
        }

        void PlayBossShockVfx(Vector2 from, Vector2 to)
        {
            if (visuals && visuals.vfxBurst)
                SpawnVfx(visuals.vfxBurst, to, new Color(1f, 0.38f, 0.22f, 1f), 0.5f, 2.9f, 0.55f, 110f, true);
            else
                Burst(to, Color.red, 2.6f);
            Shot(from, to, new Color(1f, 0.28f, 0.16f));
        }

        [Header("Core damage & low-HP warning")]
        [SerializeField, Range(0f, 0.12f)] float coreHitShake = 0.045f;
        [SerializeField, Range(0.15f, 0.8f)] float coreHitFlashDuration = 0.36f;
        [SerializeField, Range(0.15f, 0.6f)] float lowHpThresholdRatio = 0.35f;
        [SerializeField, Range(0f, 1f)] float lowHpPulseStrength = 0.55f;

        Color auraBaseColor;
        bool auraBaseCached;

        bool IsCoreLowHp()
        {
            if (phase != Phase.Battle || hp <= 0) return false;
            float maxHp = Mathf.Max(1f, coreHealth + GetUpgradeLevel(0) * 2);
            return (hp / maxHp) <= lowHpThresholdRatio;
        }

        void PlayCoreDamageVfx(bool shieldAbsorbed)
        {
            if (testing || !world) return;
            Vector2 p = core ? (Vector2)core.transform.position : Route[Route.Length - 1];
            if (shieldAbsorbed)
            {
                if (visuals && visuals.vfxGuardian)
                    SpawnVfx(visuals.vfxGuardian, p, new Color(0.44f, 1f, 0.88f, 0.92f), 1.65f, 3.15f, 0.48f, -65f, true);
                else
                    PlayShieldVfx(p);
                int shards = Mathf.Min(4, Mathf.Max(0, free.Count - 1));
                for (int i = 0; i < shards; i++)
                {
                    float a = i * Mathf.PI * 0.5f + 0.4f;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var s = Rent(p + dir * 0.6f, new Color(0.58f, 1f, 0.92f, 0.9f), 0.28f, true, 0.38f);
                    s.to = p + dir * 1.9f;
                    s.startScale = 0.28f;
                    s.endScale = 0.05f;
                    if (vfxAddMat) s.art.sharedMaterial = vfxAddMat;
                }
                return;
            }

            PlaySfx(SfxEvent.CoreDamage);
            if (visuals && visuals.vfxBurst)
                SpawnVfx(visuals.vfxBurst, p, new Color(1f, 0.26f, 0.20f, 0.95f), 0.55f, 3.10f, 0.44f, 85f, true);
            else
                Burst(p, new Color(1f, 0.24f, 0.20f), 2.1f);

            if (free.Count > 1 && membrane)
            {
                var ring = Rent(p, new Color(1f, 0.34f, 0.28f, 0.85f), 0.5f, false, 0.46f);
                ring.art.sprite = membrane;
                ring.startScale = 0.55f;
                ring.endScale = 3.65f;
                if (vfxAddMat) ring.art.sharedMaterial = vfxAddMat;
            }
            int sparks = Mathf.Min(6, Mathf.Max(0, free.Count - 1));
            for (int i = 0; i < sparks; i++)
            {
                float a = i * (Mathf.PI * 2f / Mathf.Max(1, sparks)) + 0.2f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var sp = Rent(p + dir * 0.25f, new Color(1f, 0.40f, 0.26f, 0.92f), 0.26f, true, 0.36f);
                sp.to = p + dir * 1.75f;
                sp.bend = (i % 2 == 0 ? 1f : -1f) * 0.14f;
                sp.startScale = 0.26f;
                sp.endScale = 0.05f;
                if (vfxAddMat) sp.art.sharedMaterial = vfxAddMat;
            }
            if (coreHitShake > 0f && (entranceShakeRemaining <= 0f || coreHitShake >= entranceShakeAmplitude))
            {
                entranceShakeDuration = entranceShakeRemaining = 0.28f;
                entranceShakeAmplitude = coreHitShake;
            }
        }

        void PlayShieldVfx(Vector2 p)
        {
            if (visuals && visuals.vfxGuardian)
                SpawnVfx(visuals.vfxGuardian, p, new Color(0.55f, 1f, 0.86f, 0.88f), 1.4f, 2.85f, 0.72f, 0f, true);
        }

        void PlayRecycleVfx(Vector2 p)
        {
            if (visuals && visuals.vfxDissolve)
                SpawnVfx(visuals.vfxDissolve, p, new Color(0.56f, 1f, 0.78f, 0.92f), 1.35f, 0.25f, 0.46f, -195f, true);
            else
                Burst(p, mint, 1.3f);
            if (visuals && visuals.vfxSpawn)
                SpawnVfx(visuals.vfxSpawn, p, new Color(1f, 0.84f, 0.36f, 0.85f), 0.30f, 1.55f, 0.40f, 145f, true, 0.06f);
        }

        [Header("Boss entrances")]
        [SerializeField, Range(.25f, 1.5f)] float miniBossRevealDuration = .48f;
        [SerializeField, Range(.35f, 2f)] float finalBossRevealDuration = .93f;
        [SerializeField, Range(0f, .10f)] float miniBossShake = .026f;
        [SerializeField, Range(0f, .15f)] float finalBossShake = .059f;

        Vector3 entranceCameraOffset;
        float entranceShakeDuration, entranceShakeRemaining, entranceShakeAmplitude;

        void BeginBossEntrance(Enemy enemy)
        {
            bool finalBoss = enemy.boss;
            Color energy = MiniBossTone(region);
            Color highlight = Color.Lerp(energy, Color.white, .42f);
            enemy.revealDuration = enemy.revealRemaining = finalBoss ? finalBossRevealDuration : miniBossRevealDuration;
            enemy.go.transform.localScale *= BossRevealScale(enemy);
            Color spriteColor = enemy.tint;
            spriteColor.a = .42f;
            enemy.art.color = spriteColor;

            string warning = finalBoss ? L("BÜYÜK YIRTICI!", "APEX PREDATOR!") : MiniBossName(region, enemy.miniVariant);
            ShowWaveBanner(warning, highlight, finalBoss ? 1.35f : .95f, compact: true);
            PlayBossEntranceSfx(region, finalBoss);

            float amplitude = finalBoss ? finalBossShake : miniBossShake;
            if (entranceShakeRemaining <= 0f || amplitude >= entranceShakeAmplitude)
            {
                entranceShakeDuration = entranceShakeRemaining = finalBoss ? .43f : .25f;
                entranceShakeAmplitude = amplitude;
            }
            PlayBossSpawnVfx(Along(.48f), energy, highlight, finalBoss);
        }

        static float BossRevealScale(Enemy enemy)
        {
            if (enemy.revealRemaining <= 0f) return 1f;
            float progress = 1f - enemy.revealRemaining / enemy.revealDuration;
            float expansion = Mathf.SmoothStep(enemy.boss ? .44f : .68f, 1f, Mathf.Clamp01(progress * 1.5f));
            return expansion + Mathf.Sin(progress * Mathf.PI) * (enemy.boss ? .12f : .065f);
        }

        void UpdateEntranceShake(float delta)
        {
            if (entranceCameraOffset != Vector3.zero)
            {
                if (cam) cam.transform.position -= entranceCameraOffset;
                entranceCameraOffset = Vector3.zero;
            }
            if (phase != Phase.Battle || panel != "")
            {
                entranceShakeRemaining = 0f;
                return;
            }
            entranceShakeRemaining = Mathf.Max(0f, entranceShakeRemaining - delta);
            if (entranceShakeRemaining <= 0f || !cam) return;
            float life = entranceShakeRemaining / entranceShakeDuration;
            float elapsed = entranceShakeDuration - entranceShakeRemaining;
            float falloff = life * life * entranceShakeAmplitude;
            entranceCameraOffset = new Vector3(Mathf.Sin(elapsed * 82f), .58f * Mathf.Sin(elapsed * 113f), 0f) * falloff;
            cam.transform.position += entranceCameraOffset;
        }

        void PlayBossSpawnVfx(Vector2 position, Color energy, Color highlight, bool finalBoss)
        {
            Sprite wave = visuals && visuals.vfxSpawn ? visuals.vfxSpawn : membrane;
            Sprite flash = visuals && visuals.vfxBurst ? visuals.vfxBurst : glow;
            SpawnEntranceLayer(wave, position, energy, .40f, finalBoss ? 3.15f : 2.38f, finalBoss ? .63f : .43f, 45f);
            SpawnEntranceLayer(flash, position, highlight, .45f, finalBoss ? 2.35f : 1.48f, .35f, -72f, .07f);
            if (!finalBoss) return;

            Sprite crown = visuals && visuals.vfxApexEvolution ? visuals.vfxApexEvolution : membrane;
            SpawnEntranceLayer(crown, position, highlight, .92f, 2.7f, .79f, -48f, .11f);
            SpawnEntranceLayer(wave, position, energy, .90f, 3.8f, .72f, 64f, .22f);
        }

        void SpawnEntranceLayer(Sprite sprite, Vector2 position, Color tint, float start, float end, float duration, float spin, float delay = 0f)
        {
            // Entrance polish is optional when the effect pool is busy.
            if (free.Count == 0) return;
            var layer = SpawnVfx(sprite, position, tint, start, end, duration, spin, true, delay);
            if (layer != null) layer.opacity = .64f;
        }
        [Header("Wave clear VFX")]
        [SerializeField, Range(0.3f, 1.4f)] float waveClearDuration = 0.68f;
        [SerializeField, Range(1.5f, 4.5f)] float waveClearScale = 2.9f;
        [SerializeField, Range(0, 12)] int waveClearSparkCount = 6;

        void PlayWaveClearVfx(Vector2 corePos, int clearedWave, int bonusDna)
        {
            if (testing || !world) return;
            if (free.Count > 1 && membrane)
            {
                var ring = Rent(corePos, new Color(mint.r, mint.g, mint.b, 0.85f), 0.75f, false, waveClearDuration);
                ring.art.sprite = membrane;
                ring.startScale = 0.75f;
                ring.endScale = waveClearScale;
                ring.spin = 48f;
                if (vfxAddMat) ring.art.sharedMaterial = vfxAddMat;
            }
            if (visuals && visuals.vfxSpawn && free.Count > 1)
                SpawnVfx(visuals.vfxSpawn, corePos, Color.Lerp(mint, gold, 0.45f), 0.6f, waveClearScale * 0.92f, waveClearDuration * 0.9f, -72f, true, 0.05f);

            int sparks = Mathf.Min(waveClearSparkCount, Mathf.Max(0, free.Count - 1));
            for (int i = 0; i < sparks; i++)
            {
                float a = i * (Mathf.PI * 2f / Mathf.Max(1, sparks)) + 0.25f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Color sc = (i & 1) == 0 ? mint : gold;
                sc.a = 0.92f;
                var sp = Rent(corePos + dir * 0.45f, sc, 0.26f, true, waveClearDuration * 0.88f);
                sp.to = corePos + dir * (1.85f + (i % 2) * 0.35f) + Vector2.up * 0.55f;
                sp.bend = (i % 2 == 0 ? 1f : -1f) * 0.22f;
                sp.startScale = 0.26f;
                sp.endScale = 0.05f;
                if (vfxAddMat) sp.art.sharedMaterial = vfxAddMat;
            }

            ShowWaveBanner(L("DALGA " + clearedWave + " TAMAMLANDI!  +" + bonusDna + " DNA", "WAVE " + clearedWave + " CLEARED!  +" + bonusDna + " DNA"), Color.Lerp(mint, gold, 0.35f), 1.25f, compact: true);
            PlaySfx(SfxEvent.WaveClear);
        }

        void PlayVictoryVfx(Vector2 p)
        {
            if (!visuals) { Flourish(p, gold, true); Burst(p, gold, 3.2f); return; }
            if (visuals.vfxApexEvolution)
                SpawnVfx(visuals.vfxApexEvolution, p, new Color(1f, 0.88f, 0.38f, 1f), 0.55f, 4.20f, 1.05f, 48f, true);
            if (visuals.vfxEvolution)
                SpawnVfx(visuals.vfxEvolution, p, new Color(0.66f, 1f, 0.82f, 0.92f), 0.40f, 3.10f, 0.82f, -85f, true, 0.12f);
            if (visuals.vfxBurst)
                SpawnVfx(visuals.vfxBurst, p, new Color(1f, 0.78f, 0.28f, 0.90f), 0.45f, 3.45f, 0.70f, 115f, true, 0.24f);
            if (visuals.vfxFusion)
                SpawnVfx(visuals.vfxFusion, p, new Color(1f, 0.96f, 0.72f, 0.88f), 0.60f, 4.60f, 0.95f, -55f, true, 0.34f);
        }

        void PlayMiniBossTelegraphVfx(Vector2 p, Color c, bool shatter)
        {
            if (!visuals) { Burst(p, c, shatter ? 2.0f : 1.3f); return; }
            if (shatter)
            {
                if (visuals.vfxFrost)
                    SpawnVfx(visuals.vfxFrost, p, new Color(0.84f, 0.68f, 1f, 1f), 0.40f, 2.25f, 0.44f, 190f, true);
                if (visuals.vfxBurst)
                    SpawnVfx(visuals.vfxBurst, p, Color.Lerp(c, Color.white, 0.45f), 0.32f, 1.85f, 0.36f, -140f, true, 0.04f);
            }
            else if (visuals.vfxSpawn)
            {
                SpawnVfx(visuals.vfxSpawn, p, c, 0.35f, 1.75f, 0.42f, 110f, true);
            }
        }
    }
}
