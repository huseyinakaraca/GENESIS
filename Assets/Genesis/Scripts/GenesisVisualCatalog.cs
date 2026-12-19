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

        [Header("Hybrids")]
        public Sprite hybridMira;  // ToxicBloom (Cilium + Spore? -> 3-0-1=2; 0=Spore+Vesper)
        public Sprite hybridLumen; // CryoStorm  (Cilium + Vesper)
        public Sprite hybridAster; // PlasmaCore (Cilium + Spore)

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
            Sprite[] arr = type == 0 ? ciliumTiers : type == 1 ? sporeTiers : vesperTiers;
            if (arr == null || arr.Length == 0) return null;
            int idx = Mathf.Clamp(tier - 1, 0, arr.Length - 1);
            if (arr[idx]) return arr[idx];
            return arr[0];
        }

        public Sprite GetHybrid(int hybridIndex) =>
            hybridIndex == 0 ? hybridMira : hybridIndex == 1 ? hybridLumen : hybridIndex == 2 ? hybridAster : null;
    }
}
