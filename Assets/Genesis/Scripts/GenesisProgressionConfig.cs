using System;
using UnityEngine;

namespace Genesis
{
    [CreateAssetMenu(menuName = "Genesis/Progression Config")]
    public sealed class GenesisProgressionConfig : ScriptableObject
    {
        public const int BranchCount = 6;
        public const int DifficultyCount = 3;

        [Serializable]
        public class UpgradeBranchDef
        {
            public string id;
            public string turkishName;
            public string englishName;
            public string turkishDesc;
            public string englishDesc;
            [Min(1)] public int maxLevel = 5;
            [Min(0)] public int baseCost = 20;
            [Min(0)] public int costStep = 15;
            public float perLevelValue = 1f;
            public float secondaryPerLevelValue = 0f;

            public int CostForNextLevel(int currentLevel)
            {
                if (currentLevel < 0) currentLevel = 0;
                if (currentLevel >= maxLevel) return 0;
                return baseCost + currentLevel * costStep;
            }
        }

        [Serializable]
        public class DifficultyDef
        {
            public string turkishName;
            public string englishName;
            [Min(0.1f)] public float hpScale = 1f;
            [Min(0.1f)] public float speedScale = 1f;
            [Min(0.1f)] public float miniBossScale = 1f;
            [Min(0.1f)] public float bossHpScale = 1f;
            [Min(0.1f)] public float shockPeriodScale = 1f;
            [Min(0.25f)] public float spawnRateScale = 1f;
            [Min(0)] public int extraWaveEnemies = 0;
            [Min(0.3f)] public float abilityCooldownScale = 1f;
            [Range(0, 3)] public int eliteStrainShift = 0;
            [Min(0.1f)] public float rewardScale = 1f;
        }

        [Header("Permanent Core Upgrades (6 branches)")]
        public UpgradeBranchDef[] upgrades = CreateDefaultUpgrades();
        [Min(1)] public int regenWaveInterval = 3;
        [Range(0.5f, 1f)] public float efficiencyMinCooldownScale = 0.75f;

        [Header("Difficulty Modes (Normal / Hard / Nightmare)")]
        public DifficultyDef[] difficulties = CreateDefaultDifficulties();

        void Reset()
        {
            ApplyDefaults();
        }

        public void ApplyDefaults()
        {
            upgrades = CreateDefaultUpgrades();
            difficulties = CreateDefaultDifficulties();
        }

        public static UpgradeBranchDef[] CreateDefaultUpgrades()
        {
            return new[]
            {
                new UpgradeBranchDef
                {
                    id = "CellularEndurance",
                    turkishName = "Hücresel Dayanıklılık",
                    englishName = "Cellular Endurance",
                    turkishDesc = "Çekirdek maksimum canı +2 / seviye",
                    englishDesc = "Max core HP +2 / level",
                    maxLevel = 5,
                    baseCost = 25,
                    costStep = 20,
                    perLevelValue = 2f,
                    secondaryPerLevelValue = 0f
                },
                new UpgradeBranchDef
                {
                    id = "Metabolism",
                    turkishName = "Metabolizma",
                    englishName = "Metabolism",
                    turkishDesc = "Başlangıç DNA +4 ve DNA kapasitesi +8 / seviye",
                    englishDesc = "Starting DNA +4 & DNA cap +8 / level",
                    maxLevel = 5,
                    baseCost = 30,
                    costStep = 20,
                    perLevelValue = 4f,
                    secondaryPerLevelValue = 8f
                },
                new UpgradeBranchDef
                {
                    id = "BioBarrier",
                    turkishName = "Biyolojik Bariyer",
                    englishName = "Bio Barrier",
                    turkishDesc = "Başlangıç kalkanı +1 / seviye (maks. 3)",
                    englishDesc = "Starting shield +1 / level (cap 3)",
                    maxLevel = 3,
                    baseCost = 40,
                    costStep = 30,
                    perLevelValue = 1f,
                    secondaryPerLevelValue = 0f
                },
                new UpgradeBranchDef
                {
                    id = "GeneticEfficiency",
                    turkishName = "Genetik Verimlilik",
                    englishName = "Genetic Efficiency",
                    turkishDesc = "Enerji +%5 ve bekleme -%3,5 / seviye",
                    englishDesc = "Energy +5% & cooldown -3.5% / level",
                    maxLevel = 5,
                    baseCost = 35,
                    costStep = 20,
                    perLevelValue = 0.05f,
                    secondaryPerLevelValue = 0.035f
                },
                new UpgradeBranchDef
                {
                    id = "Adaptation",
                    turkishName = "Adaptasyon",
                    englishName = "Adaptation",
                    turkishDesc = "Hasar +%3 ve menzil +0,04 / seviye",
                    englishDesc = "Damage +3% & range +0.04 / level",
                    maxLevel = 5,
                    baseCost = 40,
                    costStep = 25,
                    perLevelValue = 0.03f,
                    secondaryPerLevelValue = 0.04f
                },
                new UpgradeBranchDef
                {
                    id = "Regeneration",
                    turkishName = "Rejenerasyon",
                    englishName = "Regeneration",
                    turkishDesc = "Her 3 dalgada +1 çekirdek canı / seviye",
                    englishDesc = "+1 core HP every 3 waves / level",
                    maxLevel = 3,
                    baseCost = 45,
                    costStep = 30,
                    perLevelValue = 1f,
                    secondaryPerLevelValue = 0f
                }
            };
        }

        public static DifficultyDef[] CreateDefaultDifficulties()
        {
            return new[]
            {
                new DifficultyDef
                {
                    turkishName = "Normal",
                    englishName = "Normal",
                    hpScale = 1.00f,
                    speedScale = 1.00f,
                    miniBossScale = 1.00f,
                    bossHpScale = 1.00f,
                    shockPeriodScale = 1.00f,
                    spawnRateScale = 1.00f,
                    extraWaveEnemies = 0,
                    abilityCooldownScale = 1.00f,
                    eliteStrainShift = 0,
                    rewardScale = 1.00f
                },
                new DifficultyDef
                {
                    turkishName = "Zor",
                    englishName = "Hard",
                    hpScale = 1.45f,
                    speedScale = 1.14f,
                    miniBossScale = 1.55f,
                    bossHpScale = 1.65f,
                    shockPeriodScale = 0.82f,
                    spawnRateScale = 0.88f,
                    extraWaveEnemies = 2,
                    abilityCooldownScale = 0.85f,
                    eliteStrainShift = 1,
                    rewardScale = 1.60f
                },
                new DifficultyDef
                {
                    turkishName = "Kâbus",
                    englishName = "Nightmare",
                    hpScale = 2.15f,
                    speedScale = 1.24f,
                    miniBossScale = 2.35f,
                    bossHpScale = 2.85f,
                    shockPeriodScale = 0.65f,
                    spawnRateScale = 0.78f,
                    extraWaveEnemies = 3,
                    abilityCooldownScale = 0.72f,
                    eliteStrainShift = 2,
                    rewardScale = 2.40f
                }
            };
        }

        public UpgradeBranchDef GetUpgrade(int branch)
        {
            if (upgrades == null || branch < 0 || branch >= upgrades.Length || upgrades[branch] == null)
                return null;
            return upgrades[branch];
        }

        public DifficultyDef GetDifficulty(int diffIndex)
        {
            if (difficulties == null || diffIndex < 0 || diffIndex >= difficulties.Length || difficulties[diffIndex] == null)
                return null;
            return difficulties[diffIndex];
        }
    }
}
