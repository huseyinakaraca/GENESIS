using UnityEngine;

namespace Genesis
{
    [CreateAssetMenu(menuName = "Genesis/Visual Catalog")]
    public sealed class GenesisVisualCatalog : ScriptableObject
    {
        [Header("Biome Backgrounds (9:16)")]
        public Sprite abyssBg;
        public Sprite volcanicBg;
        public Sprite crystalBg;

        [Header("Enemies per Biome (0=Standard, 1=Fast, 2=Swarm, 3=Tank)")]
        public Sprite[] abyssEnemies = new Sprite[4];
        public Sprite[] volcanicEnemies = new Sprite[4];
        public Sprite[] crystalEnemies = new Sprite[4];

        [Header("Bosses per Biome")]
        public Sprite abyssBoss;
        public Sprite volcanicBoss;
        public Sprite crystalBoss;

        [Header("Defender Tiers (Lv1..Lv5)")]
        public Sprite[] ciliumTiers = new Sprite[5]; // Mapped to Tower_Tesla
        public Sprite[] sporeTiers = new Sprite[5];  // Mapped to Tower_Spore
        public Sprite[] vesperTiers = new Sprite[5]; // Mapped to Tower_Frost
        public Sprite[] venomTiers = new Sprite[5];  // Mapped to Tower_Venom
        public Sprite[] burstTiers = new Sprite[5];  // Mapped to Tower_Burst
        public Sprite[] guardianTiers = new Sprite[5]; // Mapped to Tower_Guardian

        [Header("Hybrids")]
        public Sprite hybridMira;      // ToxicBloom (Spore + Vesper)
        public Sprite hybridLumen;     // CryoStorm  (Cilium + Vesper)
        public Sprite hybridAster;     // PlasmaCore (Cilium + Spore)
        public Sprite hybridBioShield; // BioShield  (Venom + Guardian)
        public Sprite hybridFrostBomb; // FrostBomb  (Vesper + Burst)
        public Sprite hybridLifeSeed;  // LifeSeed   (Spore + Guardian)

        [Header("Mini-Bosses per Biome (W4=Mini1, W6=Mini2)")]
        public Sprite abyssMini1;    // Boss_Abyss_Hydra
        public Sprite abyssMini2;    // Boss_Abyss_Medusa
        public Sprite volcanicMini1; // Boss_Armored
        public Sprite volcanicMini2; // Boss_Abyss (Magma Overlord)
        public Sprite crystalMini1;  // Boss_Crystal_Mini
        public Sprite crystalMini2;  // Boss_Crystal_Elite

        [Header("UI Icons & Frame")]
        public Sprite[] uiIcons = new Sprite[16];
        public Sprite[] abilityIcons = new Sprite[8];
        public Sprite uiPanelFrame;

        [Header("VFX Sprites")]
        public Sprite vfxTesla;
        public Sprite vfxSpore;
        public Sprite vfxFrost;
        public Sprite vfxBurst;
        public Sprite vfxVenom;
        public Sprite vfxGuardian;
        public Sprite vfxSpawn;
        public Sprite vfxFusion;
        public Sprite vfxEvolution;
        public Sprite vfxApexEvolution;
        public Sprite vfxMutation;
        public Sprite vfxDissolve;

        [Header("Materials")]
        public Material vfxAdditiveMaterial;

        public Sprite GetBiomeBg(int region) =>
            region == 1 ? volcanicBg : region == 2 ? crystalBg : abyssBg;

        public Sprite GetBoss(int region) =>
            region == 1 ? volcanicBoss : region == 2 ? crystalBoss : abyssBoss;

        public Sprite GetEnemy(int region, int strainIndex)
        {
            Sprite[] arr = region == 1 ? volcanicEnemies : region == 2 ? crystalEnemies : abyssEnemies;
            if (arr != null && strainIndex >= 0 && strainIndex < arr.Length && arr[strainIndex])
                return arr[strainIndex];
            if (abyssEnemies != null && strainIndex >= 0 && strainIndex < abyssEnemies.Length && abyssEnemies[strainIndex])
                return abyssEnemies[strainIndex];
            return null;
        }

        public Sprite GetTowerTier(int type, int tier)
        {
            Sprite[] arr;
            switch (type)
            {
                case 0: arr = ciliumTiers; break;
                case 1: arr = sporeTiers; break;
                case 2: arr = vesperTiers; break;
                case 3: arr = venomTiers; break;
                case 4: arr = burstTiers; break;
                case 5: arr = guardianTiers; break;
                default: arr = ciliumTiers; break;
            }
            if (arr == null || arr.Length == 0) return null;
            int idx = Mathf.Clamp(tier - 1, 0, arr.Length - 1);
            if (arr[idx]) return arr[idx];
            return arr[0];
        }

        public Sprite GetHybrid(int hybridIndex)
        {
            switch (hybridIndex)
            {
                case 0: return hybridMira;
                case 1: return hybridLumen;
                case 2: return hybridAster;
                case 3: return hybridBioShield;
                case 4: return hybridFrostBomb;
                case 5: return hybridLifeSeed;
                default: return null;
            }
        }

        public Sprite GetMiniBoss(int region, int variant)
        {
            bool second = variant == 1;
            switch (region)
            {
                case 1: return second ? volcanicMini2 : volcanicMini1;
                case 2: return second ? crystalMini2 : crystalMini1;
                default: return second ? abyssMini2 : abyssMini1;
            }
        }
    }
}
