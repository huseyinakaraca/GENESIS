using System;
using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        public enum TargetPriority
        {
            First = 0,
            Last = 1,
            Strongest = 2,
            Nearest = 3
        }

        struct BattleStats
        {
            public float totalDamage;
            public int enemiesKilled;
            public int miniBossKills;
            public int bossKills;
            public int mergesMade;
            public int hybridsCreated;
            public int abilitiesUsed;
            public int unitsRecycled;
            public int dnaEarned;
            public int dnaSpent;
            public float battleDuration;
            public bool tookCoreDamage;
            public bool isNewBestWave;
            public bool isNewBestEndless;
            public float[] damageBySpecies;
            public bool[] speciesUsed;
        }

        BattleStats stats;
        bool endStatsRecorded;
        int flushedKills, flushedMerges, flushedEvolutions, flushedRecycles;

        void EnsureBattleStatsArrays()
        {
            if (stats.damageBySpecies == null || stats.damageBySpecies.Length != BaseSpeciesCount)
                stats.damageBySpecies = new float[BaseSpeciesCount];
            if (stats.speciesUsed == null || stats.speciesUsed.Length != BaseSpeciesCount)
                stats.speciesUsed = new bool[BaseSpeciesCount];
        }

        void ResetBattleStats()
        {
            EnsureBattleStatsArrays();
            stats.totalDamage = 0f;
            stats.enemiesKilled = 0;
            stats.miniBossKills = 0;
            stats.bossKills = 0;
            stats.mergesMade = 0;
            stats.hybridsCreated = 0;
            stats.abilitiesUsed = 0;
            stats.unitsRecycled = 0;
            stats.dnaEarned = 0;
            stats.dnaSpent = 0;
            stats.battleDuration = 0f;
            stats.tookCoreDamage = false;
            stats.isNewBestWave = false;
            stats.isNewBestEndless = false;
            Array.Clear(stats.damageBySpecies, 0, BaseSpeciesCount);
            Array.Clear(stats.speciesUsed, 0, BaseSpeciesCount);
            flushedKills = flushedMerges = flushedEvolutions = flushedRecycles = 0;
            endStatsRecorded = false;
        }

        void RecordDamage(int speciesType, float amount)
        {
            if (amount <= 0f) return;
            EnsureBattleStatsArrays();
            stats.totalDamage += amount;
            if (speciesType >= 0 && speciesType < BaseSpeciesCount)
                stats.damageBySpecies[speciesType] += amount;
        }

        void RecordSpeciesPlaced(int type)
        {
            if (type < 0 || type >= BaseSpeciesCount) return;
            EnsureBattleStatsArrays();
            stats.speciesUsed[type] = true;
            if (save != null)
                save.lifetimeSpeciesUsedMask |= (1 << type);
        }

        int TopSpeciesIndex()
        {
            EnsureBattleStatsArrays();
            int bestIdx = -1;
            float bestDmg = 0f;
            for (int i = 0; i < BaseSpeciesCount; i++)
            {
                if (stats.damageBySpecies[i] > bestDmg)
                {
                    bestDmg = stats.damageBySpecies[i];
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        float TopSpeciesDamage()
        {
            int idx = TopSpeciesIndex();
            return idx >= 0 ? stats.damageBySpecies[idx] : 0f;
        }

        bool FlushIncrementalRunProgress()
        {
            if (save == null) return false;
            EnsureBattleStatsArrays();
            int curKills = Mathf.Max(kills, stats.enemiesKilled);
            int curMerges = Mathf.Max(merges, stats.mergesMade);
            int curEvos = adaptations;
            int curRecycles = stats.unitsRecycled;

            bool changed = false;
            int dKills = curKills - flushedKills;
            if (dKills > 0) { save.totalKills += dKills; flushedKills = curKills; changed = true; }
            int dMerges = curMerges - flushedMerges;
            if (dMerges > 0) { save.totalMerges += dMerges; flushedMerges = curMerges; changed = true; }
            int dEvos = curEvos - flushedEvolutions;
            if (dEvos > 0) { save.totalEvolutions += dEvos; flushedEvolutions = curEvos; changed = true; }
            int dRecycles = curRecycles - flushedRecycles;
            if (dRecycles > 0) { save.totalRecycles += dRecycles; flushedRecycles = curRecycles; changed = true; }

            if (endlessMode && wave > 0)
            {
                EnsureEndlessSaveArrays();
                int r = Mathf.Clamp(region, 0, 2);
                int prevW = save.endlessBestWaves[r];
                int prevK = save.endlessBestKills[r];
                float prevT = save.endlessBestTime[r];
                RecordEndlessResult(region, wave, curKills, stats.battleDuration);
                if (save.endlessBestWaves[r] != prevW || save.endlessBestKills[r] != prevK || !Mathf.Approximately(save.endlessBestTime[r], prevT))
                    changed = true;
            }
            if (changed) MarkSaveDirty();
            return changed;
        }

        void RecordEndStats()
        {
            if (endStatsRecorded) return;
            endStatsRecorded = true;
            EnsureBattleStatsArrays();

            if (kills > stats.enemiesKilled) stats.enemiesKilled = kills;
            if (merges > stats.mergesMade) stats.mergesMade = merges;
            if (earned > stats.dnaEarned) stats.dnaEarned = earned;

            if (save != null)
            {
                if (!endlessMode && wave > save.best)
                    stats.isNewBestWave = true;

                FlushIncrementalRunProgress();
            }
        }

        void FlushRunProgressBeforeExit()
        {
            if (endStatsRecorded || save == null) return;
            if (phase != Phase.Battle && phase != Phase.Paused) return;
            bool hasProgress = kills > 0 || stats.enemiesKilled > 0
                || merges > 0 || stats.mergesMade > 0
                || adaptations > 0 || stats.unitsRecycled > 0
                || (endlessMode && wave > 0);
            if (!hasProgress) return;
            RecordEndStats();
            CheckBattleAchievements(persist: false);
            PersistIfDirty();
        }

        Enemy SelectTargetForUnit(Unit u)
        {
            if (u == null || !u.go) return null;

            Vector2 unitPos = u.go.transform.position;
            float range = Radius(u);
            TargetPriority prio = u.priority;

            Enemy best = null;
            float bestMetric = 0f;
            float bestDist = -1f;

            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e == null || !e.alive || !e.go) continue;

                Vector2 ePos = e.go.transform.position;
                if (Vector2.Distance(unitPos, ePos) > range) continue;

                bool pick = false;
                float metric = 0f;

                switch (prio)
                {
                    case TargetPriority.Last:
                        metric = e.distance;
                        pick = best == null || metric < bestMetric;
                        break;

                    case TargetPriority.Strongest:
                        metric = e.hp;
                        pick = best == null || metric > bestMetric || (Mathf.Approximately(metric, bestMetric) && e.distance > bestDist);
                        break;

                    case TargetPriority.Nearest:
                        metric = (ePos - unitPos).sqrMagnitude;
                        pick = best == null || metric < bestMetric || (Mathf.Approximately(metric, bestMetric) && e.distance > bestDist);
                        break;

                    default: // TargetPriority.First — matches original targeting behavior
                        metric = e.distance;
                        pick = best == null || metric > bestMetric;
                        break;
                }

                if (pick)
                {
                    best = e;
                    bestMetric = metric;
                    bestDist = e.distance;
                }
            }

            return best;
        }

        void CycleUnitPriority(int slot)
        {
            if (units == null || slot < 0 || slot >= units.Length || units[slot] == null) return;
            var u = units[slot];
            u.priority = (TargetPriority)(((int)u.priority + 1) & 3);
            Sound();
            Notify(L("Hedef: ", "Target: ") + PriorityLabel(u.priority));
            uiDirty = true;
        }

        string PriorityLabel(TargetPriority p)
        {
            switch (p)
            {
                case TargetPriority.Last: return L("Son", "Last");
                case TargetPriority.Strongest: return L("Güçlü", "Strong");
                case TargetPriority.Nearest: return L("Yakın", "Near");
                default: return L("İlk", "First");
            }
        }
    }
}
