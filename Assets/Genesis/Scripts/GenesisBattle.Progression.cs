using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        const int UpgradeBranchCount = 6;
        const int BiomeCount = 3;
        const int AchievementTotal = 22;
        const float EfficiencyCooldownStep = 0.05f;
        const float EfficiencyMinCooldownScale = 0.65f;
        const float AdaptationRangeStep = 0.06f;

        enum Difficulty
        {
            Normal = 0,
            Hard = 1,
            Nightmare = 2
        }

        struct AchievementDef
        {
            public readonly string id;
            public readonly string trTitle;
            public readonly string enTitle;
            public readonly string trDesc;
            public readonly string enDesc;
            public readonly int target;
            public readonly int reward;

            public AchievementDef(string id, string trTitle, string enTitle, string trDesc, string enDesc, int target, int reward)
            {
                this.id = id;
                this.trTitle = trTitle;
                this.enTitle = enTitle;
                this.trDesc = trDesc;
                this.enDesc = enDesc;
                this.target = target;
                this.reward = reward;
            }
        }

        static readonly GenesisProgressionConfig.UpgradeBranchDef[] DefaultUpgradeDefs =
            GenesisProgressionConfig.CreateDefaultUpgrades();

        static readonly GenesisProgressionConfig.DifficultyDef[] DefaultDifficultyDefs =
            GenesisProgressionConfig.CreateDefaultDifficulties();

        static readonly AchievementDef[] Achievements =
        {
            new AchievementDef("FirstDefense",      "İlk Savunma",        "First Defense",       "Bir kampanya savaşını kazan",                   "Win a campaign battle",                         1,   20),
            new AchievementDef("FirstEvolution",    "İlk Evrim",          "First Evolution",     "Bir hücreye evrim uygula",                      "Evolve a guardian cell",                        1,   15),
            new AchievementDef("GeneticPeak",       "Genetik Zirve",      "Genetic Peak",        "Bir birimi Sv. 5 seviyesine ulaştır",           "Reach tier Lv. 5 with a guardian",              5,   40),
            new AchievementDef("HybridMaster",      "Melez Ustası",       "Hybrid Master",       "6 melez türün tamamını keşfet",                 "Discover all 6 hybrid species",                 6,   60),
            new AchievementDef("FlawlessCore",      "Kusursuz Çekirdek",  "Flawless Core",       "Çekirdek hasarı almadan savaş kazan",           "Win a battle without core damage",              1,   50),
            new AchievementDef("AbyssHunter",       "Abisal Avcı",        "Abyss Hunter",        "Abisal Akıntı biyomunu tamamla",                "Clear the Abyssal Current biome",               1,   25),
            new AchievementDef("MagmaConqueror",    "Magma Fatihi",       "Magma Conqueror",     "Volkanik Yarık biyomunu tamamla",               "Clear the Volcanic Rift biome",                 1,   35),
            new AchievementDef("CrystalBreaker",    "Kristal Kıran",      "Crystal Breaker",     "Kristal Koloni biyomunu tamamla",               "Clear the Crystal Colony biome",                1,   45),
            new AchievementDef("BioArmy",           "Biyo-Ordu",          "Bio Army",            "6 temel türün tamamını konuşlandır",            "Deploy all 6 base species",                     6,   30),
            new AchievementDef("Endless10",         "Sonsuzluk X",        "Endless X",           "Sonsuz modda 10. dalgaya ulaş",                 "Reach wave 10 in Endless mode",                 10,  35),
            new AchievementDef("Endless15",         "Sonsuzluk XV",       "Endless XV",          "Sonsuz modda 15. dalgaya ulaş",                 "Reach wave 15 in Endless mode",                 15,  60),
            new AchievementDef("NightmareConqueror","Kâbus Fatihi",       "Nightmare Conqueror", "Kâbus zorluğunda bir biyomu tamamla",           "Clear any biome on Nightmare difficulty",       1,   75),
            new AchievementDef("HardConqueror",     "Zorluk Fatihi",      "Hard Conqueror",      "Zor veya üstü zorlukta bir biyomu tamamla",     "Clear any biome on Hard or higher",             1,   40),
            new AchievementDef("Recycler",          "Geri Dönüştürücü",   "Recycler",            "Toplam 10 hücreyi geri dönüştür",               "Recycle 10 guardian cells",                     10,  20),
            new AchievementDef("Tactician",         "Taktisyen",          "Tactician",           "Toplam 250 düşmanı yok et",                     "Defeat 250 enemies in total",                   250, 35),
            new AchievementDef("AbilityUser",       "Enerji Hâkimi",      "Ability Master",      "Aktif yetenekleri 15 kez kullan",               "Cast active abilities 15 times",                15,  25),
            new AchievementDef("MergeMaster",       "Birleşme Ustası",    "Merge Master",        "Toplam 20 birleşme gerçekleştir",               "Complete 20 cell merges",                       20,  30),
            new AchievementDef("WaveClearer",       "Biyom Kaşifi",       "Biome Explorer",      "3 farklı biyomun tamamında zafer kazan",        "Clear all 3 distinct biomes",                   3,   50),
            new AchievementDef("VenomSpecialist",   "Zehir Uzmanı",       "Venom Specialist",    "Venom türünü Sv. 3'e çıkar veya zaferde kullan","Reach Lv. 3 Venom or win with Venom deployed",  1,   25),
            new AchievementDef("BurstSpecialist",   "Patlama Uzmanı",     "Burst Specialist",    "Burst türünü Sv. 3'e çıkar veya zaferde kullan","Reach Lv. 3 Burst or win with Burst deployed",  1,   25),
            new AchievementDef("GuardianProtector", "Koruyucu Kalkan",    "Guardian Protector",  "Guardian türünü Sv. 3'e çıkar veya zaferde kullan","Reach Lv. 3 Guardian or win with Guardian deployed", 1, 25),
            new AchievementDef("CoreArchitect",     "Çekirdek Mimarı",    "Core Architect",      "Toplam 10 kalıcı çekirdek geliştirmesi al",     "Purchase 10 total permanent core upgrades",     10,  45),
        };

        [Header("Progression & Difficulty")]
        [SerializeField] GenesisProgressionConfig progressionConfig;

        Difficulty difficulty = Difficulty.Normal;

        readonly int[] achievementToastQueue = new int[AchievementTotal];
        int achievementToastHead;
        int achievementToastCount;
        string lastAchievementToastTitle = "";

        void EnsureProgressionSaveArrays()
        {
            if (save == null) return;
            if (save.biomeClears == null || save.biomeClears.Length < BiomeCount)
            {
                var next = new int[BiomeCount];
                if (save.biomeClears != null)
                {
                    int copy = Mathf.Min(save.biomeClears.Length, BiomeCount);
                    for (int i = 0; i < copy; i++) next[i] = save.biomeClears[i];
                }
                save.biomeClears = next;
            }
            if (save.biomeBestWaves == null || save.biomeBestWaves.Length < BiomeCount)
            {
                var next = new int[BiomeCount];
                if (save.biomeBestWaves != null)
                {
                    int copy = Mathf.Min(save.biomeBestWaves.Length, BiomeCount);
                    for (int i = 0; i < copy; i++) next[i] = save.biomeBestWaves[i];
                }
                save.biomeBestWaves = next;
            }
            if (save.endlessBestWaves == null || save.endlessBestWaves.Length < BiomeCount)
            {
                var next = new int[BiomeCount];
                if (save.endlessBestWaves != null)
                {
                    int copy = Mathf.Min(save.endlessBestWaves.Length, BiomeCount);
                    for (int i = 0; i < copy; i++) next[i] = save.endlessBestWaves[i];
                }
                save.endlessBestWaves = next;
            }
            if (save.endlessBestKills == null || save.endlessBestKills.Length < BiomeCount)
            {
                var next = new int[BiomeCount];
                if (save.endlessBestKills != null)
                {
                    int copy = Mathf.Min(save.endlessBestKills.Length, BiomeCount);
                    for (int i = 0; i < copy; i++) next[i] = save.endlessBestKills[i];
                }
                save.endlessBestKills = next;
            }
            if (save.endlessBestTime == null || save.endlessBestTime.Length < BiomeCount)
            {
                var next = new float[BiomeCount];
                if (save.endlessBestTime != null)
                {
                    int copy = Mathf.Min(save.endlessBestTime.Length, BiomeCount);
                    for (int i = 0; i < copy; i++) next[i] = save.endlessBestTime[i];
                }
                save.endlessBestTime = next;
            }
            if (save.upgradeLevels == null || save.upgradeLevels.Length < UpgradeBranchCount)
            {
                var next = new int[UpgradeBranchCount];
                if (save.upgradeLevels != null)
                {
                    int copy = Mathf.Min(save.upgradeLevels.Length, UpgradeBranchCount);
                    for (int i = 0; i < copy; i++) next[i] = save.upgradeLevels[i];
                }
                save.upgradeLevels = next;
            }
            // Keep legacy coreLevel mirrored into branch 0 without ever regressing old saves
            int syncedCore = Mathf.Clamp(Mathf.Max(save.coreLevel, save.upgradeLevels[0]), 0, UpgradeMaxLevel(0));
            save.coreLevel = syncedCore;
            save.upgradeLevels[0] = syncedCore;
        }

        GenesisProgressionConfig.UpgradeBranchDef GetUpgradeDef(int branch)
        {
            if (branch < 0 || branch >= UpgradeBranchCount) return DefaultUpgradeDefs[0];
            if (progressionConfig)
            {
                var def = progressionConfig.GetUpgrade(branch);
                if (def != null) return def;
            }
            return DefaultUpgradeDefs[branch];
        }

        GenesisProgressionConfig.DifficultyDef GetDifficultyDef(int diffIndex)
        {
            int clamped = Mathf.Clamp(diffIndex, 0, GenesisProgressionConfig.DifficultyCount - 1);
            if (progressionConfig)
            {
                var def = progressionConfig.GetDifficulty(clamped);
                if (def != null) return def;
            }
            return DefaultDifficultyDefs[clamped];
        }

        // --- Biome Progression ---

        bool IsBiomeUnlocked(int biomeRegion)
        {
            if (biomeRegion <= 0) return true;
            if (biomeRegion >= BiomeCount) return false;
            EnsureProgressionSaveArrays();
            if (save != null && save.legacyBiomeBypass) return true;
            return save != null && save.biomeClears[biomeRegion - 1] > 0;
        }

        void RecordBiomeVictory(int biomeRegion, Difficulty diff, int bestWave)
        {
            if (save == null) return;
            int r = Mathf.Clamp(biomeRegion, 0, BiomeCount - 1);
            int d = Mathf.Clamp((int)diff, 0, GenesisProgressionConfig.DifficultyCount - 1);
            EnsureProgressionSaveArrays();

            int bit = 1 << d;
            save.biomeClears[r] |= bit;
            if (bestWave > save.biomeBestWaves[r])
                save.biomeBestWaves[r] = bestWave;
            if (diff == Difficulty.Nightmare)
                save.nightmareClearsMask |= (1 << r);

            Persist();
        }

        int GetBiomeClearsMask(int biomeRegion)
        {
            if (save == null || biomeRegion < 0 || biomeRegion >= BiomeCount) return 0;
            EnsureProgressionSaveArrays();
            return save.biomeClears[biomeRegion];
        }

        int GetBiomeBestWave(int biomeRegion)
        {
            if (save == null || biomeRegion < 0 || biomeRegion >= BiomeCount) return 0;
            EnsureProgressionSaveArrays();
            return save.biomeBestWaves[biomeRegion];
        }

        bool IsBiomeClearedOn(int biomeRegion, Difficulty diff)
        {
            int mask = GetBiomeClearsMask(biomeRegion);
            return (mask & (1 << (int)diff)) != 0;
        }

        // --- Difficulty Multipliers (Normal stays exact 1.00f) ---

        float DifficultyHpScale() => GetDifficultyDef((int)difficulty).hpScale;
        float DifficultySpeedScale() => GetDifficultyDef((int)difficulty).speedScale;
        float DifficultyMiniBossScale() => GetDifficultyDef((int)difficulty).miniBossScale;
        float DifficultyShockPeriodScale() => GetDifficultyDef((int)difficulty).shockPeriodScale;
        float DifficultyRewardScale() => GetDifficultyDef((int)difficulty).rewardScale;

        string DifficultyName(Difficulty d)
        {
            var def = GetDifficultyDef((int)d);
            return L(def.turkishName, def.englishName);
        }

        // --- Biome Info Helpers (TR / EN) ---

        string BiomeEnemiesHint(int r)
        {
            switch (r)
            {
                case 0:
                    return L(
                        "Standart, Hızlı, Sürü ve Dengeli Abisal Mini-Bosslar",
                        "Standard, Swift, Swarm, and Balanced Abyssal Mini-Bosses");
                case 1:
                    return L(
                        "Hızlandırılmış akınlar (+%15), Zırhlı ve Magma Mini-Bossları",
                        "Accelerated surges (+15%), Armored, and Magma Mini-Bosses");
                case 2:
                    return L(
                        "Güçlendirilmiş Zırhlılar (+%30 can), Ağır ve Kristal Mini-Bosslar",
                        "Reinforced Armored (+30% HP), Heavy, and Crystal Mini-Bosses");
                default:
                    return "";
            }
        }

        string BiomeStrategyHint(int r)
        {
            switch (r)
            {
                case 0:
                    return L(
                        "Silyum ve Spor ile başla; sürüler için Burst, ağırlar için Venom ekle.",
                        "Start with Cilium and Spore; add Burst for swarms and Venom for heavies.");
                case 1:
                    return L(
                        "Spor hasarı +%25! Vesper yavaşlatması ve ChronoSpore ile hızlı akınları tut.",
                        "Spore damage +25%! Pair Vesper slow and ChronoSpore to curb fast waves.");
                case 2:
                    return L(
                        "Menzil +0,4 avantajını kullan; zırh delmek için Venom ve BioShield kur.",
                        "Leverage +0.4 range; deploy Venom and BioShield to pierce armored foes.");
                default:
                    return "";
            }
        }

        string BiomeUnlockCondition(int r)
        {
            switch (r)
            {
                case 0:
                    return L("Açık", "Unlocked");
                case 1:
                    return IsBiomeUnlocked(1)
                        ? L("Açık", "Unlocked")
                        : L("Abisal Akıntı'yı tamamla", "Clear Abyssal Current");
                case 2:
                    return IsBiomeUnlocked(2)
                        ? L("Açık", "Unlocked")
                        : L("Volkanik Yarık'ı tamamla", "Clear Volcanic Rift");
                default:
                    return L("Kilitli", "Locked");
            }
        }

        // --- 6 Permanent Core Upgrades (branch 0 synced <-> save.coreLevel) ---

        int GetUpgradeLevel(int branch)
        {
            if (save == null || branch < 0 || branch >= UpgradeBranchCount) return 0;
            EnsureProgressionSaveArrays();
            int max = UpgradeMaxLevel(branch);
            if (branch == 0)
            {
                int synced = Mathf.Clamp(Mathf.Max(save.coreLevel, save.upgradeLevels[0]), 0, max);
                save.coreLevel = synced;
                save.upgradeLevels[0] = synced;
                return synced;
            }
            return Mathf.Clamp(save.upgradeLevels[branch], 0, max);
        }

        int UpgradeMaxLevel(int branch)
        {
            if (branch < 0 || branch >= UpgradeBranchCount) return 0;
            return Mathf.Max(1, GetUpgradeDef(branch).maxLevel);
        }

        int UpgradeCost(int branch)
        {
            if (branch < 0 || branch >= UpgradeBranchCount) return 0;
            int lv = GetUpgradeLevel(branch);
            var def = GetUpgradeDef(branch);
            if (lv >= def.maxLevel) return 0;
            return def.CostForNextLevel(lv);
        }

        bool CanBuyUpgrade(int branch)
        {
            if (save == null || branch < 0 || branch >= UpgradeBranchCount) return false;
            int lv = GetUpgradeLevel(branch);
            if (lv >= UpgradeMaxLevel(branch)) return false;
            int cost = UpgradeCost(branch);
            return cost > 0 && save.samples >= cost;
        }

        bool BuyUpgrade(int branch)
        {
            if (!CanBuyUpgrade(branch)) return false;
            EnsureProgressionSaveArrays();
            int cost = UpgradeCost(branch);
            save.samples -= cost;
            int nextLv = Mathf.Clamp(GetUpgradeLevel(branch) + 1, 0, UpgradeMaxLevel(branch));
            save.upgradeLevels[branch] = nextLv;
            if (branch == 0) save.coreLevel = nextLv;
            CheckBattleAchievements();
            Persist();
            return true;
        }

        string UpgradeTitle(int branch)
        {
            if (branch < 0 || branch >= UpgradeBranchCount) return "";
            var def = GetUpgradeDef(branch);
            return L(def.turkishName, def.englishName);
        }

        string UpgradeDesc(int branch)
        {
            if (branch < 0 || branch >= UpgradeBranchCount) return "";
            var def = GetUpgradeDef(branch);
            return L(def.turkishDesc, def.englishDesc);
        }

        int TotalUpgradeLevels()
        {
            int sum = 0;
            for (int i = 0; i < UpgradeBranchCount; i++) sum += GetUpgradeLevel(i);
            return sum;
        }

        // --- Combat Helpers Driven by Permanent Upgrades ---

        int StartingDnaBonus()
        {
            return Mathf.RoundToInt(GetUpgradeLevel(1) * GetUpgradeDef(1).perLevelValue);
        }

        int StartingShieldBonus()
        {
            int raw = Mathf.RoundToInt(GetUpgradeLevel(2) * GetUpgradeDef(2).perLevelValue);
            return Mathf.Clamp(raw, 0, MaxCoreShield);
        }

        float AbilityEnergyRegenScale()
        {
            return 1f + GetUpgradeLevel(3) * GetUpgradeDef(3).perLevelValue;
        }

        float AbilityCooldownScale()
        {
            return Mathf.Max(EfficiencyMinCooldownScale, 1f - GetUpgradeLevel(3) * EfficiencyCooldownStep);
        }

        float AdaptationDamageScale()
        {
            return 1f + GetUpgradeLevel(4) * GetUpgradeDef(4).perLevelValue;
        }

        float AdaptationRangeBonus()
        {
            return GetUpgradeLevel(4) * AdaptationRangeStep;
        }

        int RegenHealForWave(int clearedWave)
        {
            if (clearedWave <= 0 || clearedWave % 2 != 0) return 0;
            return Mathf.RoundToInt(GetUpgradeLevel(5) * GetUpgradeDef(5).perLevelValue);
        }

        // --- 22 Original GENESIS Achievements ---

        static int PopCountBits(int mask)
        {
            int count = 0;
            uint v = (uint)mask;
            while (v != 0u)
            {
                count += (int)(v & 1u);
                v >>= 1;
            }
            return count;
        }

        int MaxEndlessBestWave()
        {
            if (save == null) return 0;
            EnsureProgressionSaveArrays();
            int best = 0;
            for (int i = 0; i < BiomeCount; i++)
                if (save.endlessBestWaves[i] > best) best = save.endlessBestWaves[i];
            return best;
        }

        int ClearedBiomeCount()
        {
            if (save == null) return 0;
            EnsureProgressionSaveArrays();
            int count = 0;
            for (int i = 0; i < BiomeCount; i++)
                if (save.biomeClears[i] > 0) count++;
            return count;
        }

        bool HasAnyBiomeClearAtLeast(Difficulty minDiff)
        {
            if (save == null) return false;
            EnsureProgressionSaveArrays();
            int mask = minDiff == Difficulty.Nightmare ? 4 : minDiff == Difficulty.Hard ? 6 : 7;
            for (int i = 0; i < BiomeCount; i++)
                if ((save.biomeClears[i] & mask) != 0) return true;
            return minDiff == Difficulty.Nightmare && save.nightmareClearsMask > 0;
        }

        int HighestUnitTierOnBoard()
        {
            if (units == null) return 0;
            int best = 0;
            for (int i = 0; i < units.Length; i++)
            {
                var u = units[i];
                if (u != null && u.tier > best) best = u.tier;
            }
            return best;
        }

        bool HasSpeciesOnBoard(int speciesIndex, int minTier)
        {
            if (units == null) return false;
            for (int i = 0; i < units.Length; i++)
            {
                var u = units[i];
                if (u == null) continue;
                if ((u.type == speciesIndex || u.second == speciesIndex) && u.tier >= minTier)
                    return true;
            }
            return false;
        }

        bool IsAchievementConditionMet(int id)
        {
            if (save == null) return false;
            switch (id)
            {
                case 0:  return save.totalWins >= 1;
                case 1:  return save.totalEvolutions >= 1;
                case 2:  return HighestUnitTierOnBoard() >= 5;
                case 3:  return PopCountBits(save.hybrids & HybridMaskAll) >= 6;
                case 4:  return phase == Phase.Won && hp >= coreHealth + GetUpgradeLevel(0) * 2;
                case 5:  return GetBiomeClearsMask(0) > 0;
                case 6:  return GetBiomeClearsMask(1) > 0;
                case 7:  return GetBiomeClearsMask(2) > 0;
                case 8:  return PopCountBits(save.lifetimeSpeciesUsedMask & 0x3F) >= 6;
                case 9:  return MaxEndlessBestWave() >= 10;
                case 10: return MaxEndlessBestWave() >= 15;
                case 11: return HasAnyBiomeClearAtLeast(Difficulty.Nightmare);
                case 12: return HasAnyBiomeClearAtLeast(Difficulty.Hard);
                case 13: return save.totalRecycles >= 10;
                case 14: return save.totalKills >= 250;
                case 15: return save.totalAbilitiesUsed >= 15;
                case 16: return save.totalMerges >= 20;
                case 17: return ClearedBiomeCount() >= 3;
                case 18: return HasSpeciesOnBoard(3, 3) || (phase == Phase.Won && HasSpeciesOnBoard(3, 1));
                case 19: return HasSpeciesOnBoard(4, 3) || (phase == Phase.Won && HasSpeciesOnBoard(4, 1));
                case 20: return HasSpeciesOnBoard(5, 3) || (phase == Phase.Won && HasSpeciesOnBoard(5, 1));
                case 21: return TotalUpgradeLevels() >= 10;
                default: return false;
            }
        }

        int AchievementCount() => AchievementTotal;

        string AchievementTitle(int id)
        {
            if (id < 0 || id >= AchievementTotal) return "";
            return L(Achievements[id].trTitle, Achievements[id].enTitle);
        }

        string AchievementDesc(int id)
        {
            if (id < 0 || id >= AchievementTotal) return "";
            return L(Achievements[id].trDesc, Achievements[id].enDesc);
        }

        int AchievementReward(int id)
        {
            if (id < 0 || id >= AchievementTotal) return 0;
            return Achievements[id].reward;
        }

        int AchievementTarget(int id)
        {
            if (id < 0 || id >= AchievementTotal) return 1;
            return Achievements[id].target;
        }

        int AchievementProgress(int id)
        {
            if (save == null || id < 0 || id >= AchievementTotal) return 0;
            int target = Achievements[id].target;
            if (IsAchievementUnlocked(id)) return target;

            int raw;
            switch (id)
            {
                case 0:  raw = save.totalWins; break;
                case 1:  raw = save.totalEvolutions; break;
                case 2:  raw = HighestUnitTierOnBoard(); break;
                case 3:  raw = PopCountBits(save.hybrids & HybridMaskAll); break;
                case 4:  raw = (phase == Phase.Won && hp >= coreHealth + GetUpgradeLevel(0) * 2) ? 1 : 0; break;
                case 5:  raw = GetBiomeClearsMask(0) > 0 ? 1 : 0; break;
                case 6:  raw = GetBiomeClearsMask(1) > 0 ? 1 : 0; break;
                case 7:  raw = GetBiomeClearsMask(2) > 0 ? 1 : 0; break;
                case 8:  raw = PopCountBits(save.lifetimeSpeciesUsedMask & 0x3F); break;
                case 9:
                case 10: raw = MaxEndlessBestWave(); break;
                case 11: raw = HasAnyBiomeClearAtLeast(Difficulty.Nightmare) ? 1 : 0; break;
                case 12: raw = HasAnyBiomeClearAtLeast(Difficulty.Hard) ? 1 : 0; break;
                case 13: raw = save.totalRecycles; break;
                case 14: raw = save.totalKills; break;
                case 15: raw = save.totalAbilitiesUsed; break;
                case 16: raw = save.totalMerges; break;
                case 17: raw = ClearedBiomeCount(); break;
                case 18: raw = IsAchievementConditionMet(18) ? 1 : 0; break;
                case 19: raw = IsAchievementConditionMet(19) ? 1 : 0; break;
                case 20: raw = IsAchievementConditionMet(20) ? 1 : 0; break;
                case 21: raw = TotalUpgradeLevels(); break;
                default: raw = 0; break;
            }
            return Mathf.Clamp(raw, 0, target);
        }

        bool IsAchievementUnlocked(int id)
        {
            if (save == null || id < 0 || id >= AchievementTotal) return false;
            return (save.achievementUnlockedMask & (1 << id)) != 0;
        }

        bool IsAchievementClaimed(int id)
        {
            if (save == null || id < 0 || id >= AchievementTotal) return false;
            return (save.achievementClaimedMask & (1 << id)) != 0;
        }

        bool ClaimAchievement(int id)
        {
            if (save == null || id < 0 || id >= AchievementTotal) return false;
            int bit = 1 << id;
            if ((save.achievementUnlockedMask & bit) == 0) return false;
            if ((save.achievementClaimedMask & bit) != 0) return false;

            save.achievementClaimedMask |= bit;
            save.samples += Achievements[id].reward;
            Persist();
            return true;
        }

        int CheckBattleAchievements()
        {
            if (save == null) return 0;
            EnsureProgressionSaveArrays();
            int newlyUnlocked = 0;
            for (int i = 0; i < AchievementTotal; i++)
            {
                int bit = 1 << i;
                if ((save.achievementUnlockedMask & bit) != 0) continue;
                if (!IsAchievementConditionMet(i)) continue;

                save.achievementUnlockedMask |= bit;
                EnqueueAchievementToast(i);
                newlyUnlocked++;
            }
            if (newlyUnlocked > 0) Persist();
            return newlyUnlocked;
        }

        void EnqueueAchievementToast(int id)
        {
            if (achievementToastCount >= AchievementTotal) return;
            int tail = (achievementToastHead + achievementToastCount) % AchievementTotal;
            achievementToastQueue[tail] = id;
            achievementToastCount++;
        }

        int PopAchievementToast()
        {
            if (achievementToastCount <= 0) return -1;
            int id = achievementToastQueue[achievementToastHead];
            achievementToastHead = (achievementToastHead + 1) % AchievementTotal;
            achievementToastCount--;
            lastAchievementToastTitle = AchievementTitle(id);
            return id;
        }

        string LastAchievementToastTitle() => lastAchievementToastTitle;

        // --- Encyclopedia Discovery Recording (bit flags, e.g. 1 << (int)kind) ---

        void MarkEnemyDiscovered(int strainBit)
        {
            if (save == null || strainBit <= 0) return;
            int next = save.discoveredEnemiesMask | strainBit;
            if (next == save.discoveredEnemiesMask) return;
            save.discoveredEnemiesMask = next;
            Persist();
        }

        void MarkBossDiscovered(int bossBit)
        {
            if (save == null || bossBit <= 0) return;
            int next = save.discoveredBossesMask | bossBit;
            if (next == save.discoveredBossesMask) return;
            save.discoveredBossesMask = next;
            Persist();
        }
    }
}
