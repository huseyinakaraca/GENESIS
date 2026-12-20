using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        [Header("Mini-boss tuning")]
        [SerializeField, Min(0.2f)] float miniBossWarnDuration = 1.2f;
        [SerializeField, Min(1f)] float abyssWave4Hp = 135f;
        [SerializeField, Min(1f)] float abyssWave6Hp = 225f;
        [SerializeField, Min(0.2f)] float abyssSurgeDuration = 1.8f;
        [SerializeField, Min(1f)] float abyssSurgeCooldown = 4.6f;
        [SerializeField, Min(1f)] float abyssSurgeSpeedMult = 1.45f;

        [SerializeField, Min(1f)] float volcanicWave4Hp = 130f;
        [SerializeField, Min(1f)] float volcanicWave6Hp = 215f;
        [SerializeField, Min(0.2f)] float volcanicCarapaceDuration = 2.4f;
        [SerializeField, Min(1f)] float volcanicCarapaceCooldown = 5.0f;
        [SerializeField, Range(0.1f, 1f)] float volcanicCarapaceDamageMult = 0.55f;

        [SerializeField, Min(1f)] float crystalWave4Hp = 125f;
        [SerializeField, Min(1f)] float crystalWave6Hp = 210f;
        [SerializeField, Min(0.2f)] float crystalAegisDuration = 3.2f;
        [SerializeField, Min(1f)] float crystalAegisCooldown = 5.2f;
        [SerializeField, Range(0.05f, 0.8f)] float crystalAegisMaxRatio = 0.25f;
        [SerializeField, Range(0f, 0.2f)] float crystalAegisRegenPerSec = 0.025f;
        [SerializeField, Min(1)] int crystalAegisMaxUses = 2;

        float MiniBossWarnDuration => miniBossWarnDuration;

        static readonly Color AbyssMiniWarnColor = new Color(0.28f, 0.96f, 1.00f, 0.92f);
        static readonly Color VolcanicMiniWarnColor = new Color(1.00f, 0.52f, 0.18f, 0.92f);
        static readonly Color CrystalMiniWarnColor = new Color(0.78f, 0.52f, 1.00f, 0.92f);

        bool ShouldSpawnMiniBoss(int waveNum, int spawnedCount, int totalWaveCount, out int variant)
        {
            variant = -1;
            if (totalWaveCount <= 0 || spawnedCount != totalWaveCount - 1) return false;
            if (waveNum >= TotalWaves) return false;
            if (waveNum == 4) { variant = 0; return true; }
            if (waveNum == 6) { variant = 1; return true; }
            return false;
        }

        void ResetMiniBossState(Enemy e)
        {
            e.miniBoss = false;
            e.miniVariant = 0;
            e.miniTimer = 0f;
            e.miniWarn = 0f;
            e.miniActive = 0f;
            e.miniUses = 0;
            e.miniShield = 0f;
            e.miniShieldMax = 0f;
        }

        string MiniBossName(int biomeRegion, int variant)
        {
            bool second = variant == 1;
            switch (biomeRegion)
            {
                case 1: return second ? L("Magma Hükümdarı", "Magma Overlord") : L("Zırhlı Kor", "Armored Ember");
                case 2: return second ? L("Kristal Elit", "Crystal Elite") : L("Kristal Muhafız", "Crystal Sentinel");
                default: return second ? L("Abisal Medusa", "Abyssal Medusa") : L("Abisal Hidra", "Abyssal Hydra");
            }
        }

        string MiniBossAbilityName(int biomeRegion)
        {
            switch (biomeRegion)
            {
                case 1: return L("Termal Kabuk!", "Thermal Carapace!");
                case 2: return L("Kristal Kalkan!", "Crystal Aegis!");
                default: return L("Akıntı Hamlesi!", "Current Surge!");
            }
        }

        Color MiniBossTone(int biomeRegion)
        {
            switch (biomeRegion)
            {
                case 1: return VolcanicMiniWarnColor;
                case 2: return CrystalMiniWarnColor;
                default: return AbyssMiniWarnColor;
            }
        }

        void ConfigureMiniBoss(Enemy e, int variant)
        {
            ResetMiniBossState(e);
            bool second = variant == 1;
            e.boss = false;
            e.miniBoss = true;
            e.miniVariant = second ? 1 : 0;
            // Use Heavy so Armored/Crystal passive modifiers never stack unfairly with Thermal Carapace / Aegis
            e.kind = Strain.Heavy;

            if (region == 1)
            {
                e.max = second ? volcanicWave6Hp : volcanicWave4Hp;
                e.speed = second ? 0.96f : 0.92f;
                e.size = second ? 1.26f : 1.16f;
                e.miniTimer = second ? 3.0f : 3.4f;
            }
            else if (region == 2)
            {
                e.max = second ? crystalWave6Hp : crystalWave4Hp;
                e.speed = second ? 0.94f : 0.90f;
                e.size = second ? 1.24f : 1.14f;
                e.miniTimer = second ? 3.0f : 3.3f;
                e.miniShieldMax = e.max * crystalAegisMaxRatio;
            }
            else
            {
                e.max = second ? abyssWave6Hp : abyssWave4Hp;
                e.speed = second ? 0.94f : 0.90f;
                e.size = second ? 1.24f : 1.15f;
                e.miniTimer = second ? 2.9f : 3.2f;
            }

            e.miniTimer *= DifficultyAbilityCooldownScale();
            e.hp = e.max;
            e.tint = Color.white;
            e.art.sprite = EnemyVisualSprite(e);
            if (e.shell)
            {
                e.shell.sprite = membrane;
                e.shell.color = MiniBossTone(region);
                e.shell.transform.localScale = Vector3.one * 1.28f;
                e.shell.gameObject.SetActive(false);
            }
        }

        float MiniBossSpeedMultiplier(Enemy e)
        {
            return (e.miniBoss && region == 0 && e.miniActive > 0f) ? abyssSurgeSpeedMult : 1f;
        }

        void UpdateMiniBoss(Enemy e, float dt)
        {
            if (!e.miniBoss || !e.alive || dt <= 0f) return;

            bool canTrigger = region != 2 || e.miniUses < crystalAegisMaxUses;
            Color tone = MiniBossTone(region);

            if (e.miniActive > 0f)
            {
                e.miniActive -= dt;
                if (region == 2 && e.miniShield > 0f)
                {
                    e.miniShield = Mathf.Min(e.miniShieldMax, e.miniShield + e.max * crystalAegisRegenPerSec * dt);
                }

                if (e.shell)
                {
                    e.shell.gameObject.SetActive(true);
                    float pulseAlpha = 0.62f + 0.24f * Mathf.Sin(visualTime * 10f);
                    e.shell.color = new Color(tone.r, tone.g, tone.b, pulseAlpha);
                    float scaleRatio = region == 2 && e.miniShieldMax > 0f
                        ? Mathf.Lerp(1.12f, 1.38f, Mathf.Clamp01(e.miniShield / e.miniShieldMax))
                        : 1.30f + 0.08f * Mathf.Sin(visualTime * 8f);
                    e.shell.transform.localScale = Vector3.one * scaleRatio;
                    e.shell.transform.localRotation = Quaternion.Euler(0f, 0f, visualTime * (region == 0 ? 110f : 55f));
                }

                if (e.miniActive <= 0f)
                {
                    e.miniActive = 0f;
                    if (region == 2) e.miniShield = 0f;
                    if (e.shell) e.shell.gameObject.SetActive(false);
                }
                return;
            }

            if (e.miniWarn > 0f)
            {
                e.miniWarn -= dt;
                if (e.shell)
                {
                    e.shell.gameObject.SetActive(true);
                    float flash = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(visualTime * 18f));
                    Color warn = Color.Lerp(tone, Color.white, 0.35f);
                    e.shell.color = new Color(warn.r, warn.g, warn.b, flash);
                    e.shell.transform.localScale = Vector3.one * (1.18f + 0.22f * (1f - Mathf.Clamp01(e.miniWarn / MiniBossWarnDuration)));
                    e.shell.transform.localRotation = Quaternion.Euler(0f, 0f, visualTime * -90f);
                }

                if (e.miniWarn <= 0f)
                {
                    e.miniWarn = 0f;
                    e.miniUses++;
                    float cdScale = DifficultyAbilityCooldownScale();
                    if (region == 0)
                    {
                        e.miniActive = abyssSurgeDuration;
                        e.miniTimer = abyssSurgeCooldown * cdScale;
                    }
                    else if (region == 1)
                    {
                        e.miniActive = volcanicCarapaceDuration;
                        e.miniTimer = volcanicCarapaceCooldown * cdScale;
                    }
                    else
                    {
                        e.miniShieldMax = e.max * crystalAegisMaxRatio;
                        e.miniShield = e.miniShieldMax;
                        e.miniActive = crystalAegisDuration;
                        e.miniTimer = crystalAegisCooldown * cdScale;
                    }
                    PlayMiniBossTelegraphVfx(e.go.transform.position, tone, false);
                    Notify(MiniBossAbilityName(region));
                }
                return;
            }

            if (!canTrigger)
            {
                if (e.shell && e.shell.gameObject.activeSelf) e.shell.gameObject.SetActive(false);
                return;
            }

            e.miniTimer -= dt;
            if (e.miniTimer <= 0f)
            {
                e.miniWarn = MiniBossWarnDuration;
                PlayMiniBossTelegraphVfx(e.go.transform.position, tone, false);
            }
        }

        float ModifyMiniBossDamage(Enemy e, float dmg, bool pierce)
        {
            if (!e.miniBoss || !e.alive || dmg <= 0f) return dmg;

            if (region == 1 && e.miniActive > 0f && !pierce)
                dmg *= volcanicCarapaceDamageMult;

            if (region == 2 && e.miniShield > 0f)
            {
                float absorbed = Mathf.Min(e.miniShield, dmg);
                e.miniShield -= absorbed;
                dmg -= absorbed;
                if (e.miniShield <= 0f)
                {
                    e.miniShield = 0f;
                    e.miniActive = 0f;
                    if (e.shell) e.shell.gameObject.SetActive(false);
                    PlayMiniBossTelegraphVfx(e.go.transform.position, CrystalMiniWarnColor, true);
                    Notify(L("Kristal kalkan kırıldı!", "Crystal Aegis shattered!"));
                }
            }
            return dmg;
        }
    }
}
