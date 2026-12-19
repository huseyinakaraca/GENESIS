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

        Sprite UnitVisualSprite(Unit u)
        {
            if (u.second >= 0)
            {
                var hybrid = MixedArt(Hybrid(u));
                if (hybrid) return hybrid;
            }
            if (visuals)
            {
                var tiered = visuals.GetTowerTier(u.type, u.tier);
                if (tiered) return tiered;
            }
            return cells[species[u.type].atlasIndex];
        }

        Sprite EnemyVisualSprite(Enemy e)
        {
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
            bool show = u.tier > 1 || (visuals && u.second >= 0);
            u.crown.gameObject.SetActive(show);
            if (!show) return;

            // Assign distinct per-tier biological energy halo behind defender so Lv1-5 stand out clearly
            Color baseHue = hues[Mathf.Clamp(u.tier, 0, hues.Length - 1)];
            if (u.tier == 2)
            {
                u.crown.sprite = membrane;
                u.crown.color = new Color(0.45f, 0.98f, 0.92f, 0.42f);
                u.crown.transform.localScale = Vector3.one * 1.18f;
            }
            else if (u.tier == 3)
            {
                u.crown.sprite = visuals && visuals.vfxSpawn ? visuals.vfxSpawn : membrane;
                u.crown.color = new Color(0.84f, 0.56f, 1f, 0.55f);
                u.crown.transform.localScale = Vector3.one * 1.30f;
            }
            else if (u.tier == 4)
            {
                u.crown.sprite = visuals && visuals.vfxMutation ? visuals.vfxMutation : membrane;
                u.crown.color = new Color(0.48f, 1f, 0.58f, 0.62f);
                u.crown.transform.localScale = Vector3.one * 1.44f;
            }
            else if (u.tier >= 5)
            {
                u.crown.sprite = visuals && visuals.vfxApexEvolution ? visuals.vfxApexEvolution : glow;
                u.crown.color = new Color(1f, 0.80f, 0.30f, 0.78f);
                u.crown.transform.localScale = Vector3.one * 1.62f;
            }
            else
            {
                u.crown.sprite = glow;
                u.crown.color = new Color(baseHue.r, baseHue.g, baseHue.b, 0.42f);
                u.crown.transform.localScale = Vector3.one * 1.25f;
            }

            if (vfxAddMat && u.tier >= 3)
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
            }
            else
            {
                AttackFxLegacy(unit, end, color);
                return;
            }

            if (visuals && visuals.vfxVenom && (unit.gene == 3 || (unit.second >= 0 && Hybrid(unit) == 0)))
                SpawnVfx(visuals.vfxVenom, end, new Color(0.78f, 1f, 0.38f, 0.85f), 0.20f, 0.95f, 0.30f, 75f, true, unit.type == 0 ? 0f : 0.09f);
        }

        void PlayMergeVfx(Vector2 p, Color c, bool isHybrid, int newTier)
        {
            if (!visuals) { Flourish(p, c, false); Burst(p, c, 1.8f); return; }
            if (isHybrid && visuals.vfxFusion)
            {
                SpawnVfx(visuals.vfxFusion, p, Color.white, 0.5f, 2.75f, 0.72f, 180f, true);
                SpawnVfx(visuals.vfxEvolution ? visuals.vfxEvolution : visuals.vfxSpawn, p, new Color(0.6f, 0.95f, 1f, 0.9f), 0.4f, 2.1f, 0.58f, -140f, true);
            }
            else if (newTier >= 5 && visuals.vfxApexEvolution)
            {
                SpawnVfx(visuals.vfxApexEvolution, p, new Color(1f, 0.88f, 0.45f, 1f), 0.45f, 3.0f, 0.82f, 65f, true);
                SpawnVfx(visuals.vfxBurst ? visuals.vfxBurst : visuals.vfxEvolution, p, gold, 0.3f, 2.2f, 0.55f, -90f, true);
            }
            else if (visuals.vfxEvolution)
            {
                SpawnVfx(visuals.vfxEvolution, p, new Color(0.75f, 1f, 0.78f, 0.95f), 0.4f, 2.2f, 0.60f, 95f, true);
            }
            Flourish(p, c, false);
        }

        void PlayMutationVfx(Vector2 p)
        {
            if (visuals && visuals.vfxMutation)
                SpawnVfx(visuals.vfxMutation, p, Color.white, 0.45f, 2.55f, 0.68f, 130f, true);
            if (visuals && visuals.vfxApexEvolution)
                SpawnVfx(visuals.vfxApexEvolution, p, new Color(1f, 0.86f, 0.42f, 0.88f), 0.35f, 2.25f, 0.75f, -45f, true);
            Flourish(p, gold, true);
        }

        void PlayDissolveVfx(Vector2 p, bool isBoss)
        {
            if (visuals && visuals.vfxDissolve)
            {
                SpawnVfx(visuals.vfxDissolve, p, isBoss ? new Color(1f, 0.72f, 0.45f, 1f) : new Color(1f, 0.65f, 0.48f, 0.92f),
                    isBoss ? 0.8f : 0.35f, isBoss ? 3.4f : 1.35f, isBoss ? 0.85f : 0.48f, isBoss ? 60f : 110f, true);
            }
            else
            {
                Burst(p, new Color(1f, 0.29f, 0.23f), isBoss ? 2.6f : 1.1f);
            }
            if (isBoss && visuals && visuals.vfxBurst)
                SpawnVfx(visuals.vfxBurst, p, new Color(1f, 0.55f, 0.28f, 1f), 0.6f, 4.2f, 0.72f, -75f, true);
        }

        void PlayBossShockVfx(Vector2 from, Vector2 to)
        {
            if (visuals && visuals.vfxBurst)
                SpawnVfx(visuals.vfxBurst, to, new Color(1f, 0.38f, 0.22f, 1f), 0.5f, 2.9f, 0.55f, 110f, true);
            else
                Burst(to, Color.red, 2.6f);
            Shot(from, to, new Color(1f, 0.28f, 0.16f));
        }

        void PlayShieldVfx(Vector2 p)
        {
            if (visuals && visuals.vfxGuardian)
                SpawnVfx(visuals.vfxGuardian, p, new Color(0.55f, 1f, 0.86f, 0.88f), 1.4f, 2.85f, 0.72f, 0f, true);
        }
    }
}
