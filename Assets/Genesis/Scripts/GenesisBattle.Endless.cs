using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        const int MaxEndlessActiveEnemies = 32;
        const int MaxEndlessPoolSize = 40;
        const int MaxEndlessVfxPool = 64;
        const int MaxEndlessSampleReward = 120;

        [Header("Campaign & Endless curves")]
        [SerializeField, Min(0.01f)] float endlessHpLinear = 0.11f;
        [SerializeField, Min(0f)] float endlessHpQuad = 0.0085f;
        [SerializeField, Min(0f)] float endlessSpeedStep = 0.028f;
        [SerializeField, Range(1f, 1.65f)] float endlessSpeedCap = 1.60f;
        [SerializeField, Min(1)] int endlessBaseSpeedWaveCap = 10;
        [SerializeField, Min(0)] int endlessWaveIncomeStep = 2;
        [SerializeField, Min(0)] int endlessWaveIncomeMaxBonus = 12;

        bool endlessMode;

        void StartEndless(int biomeRegion)
        {
            int targetRegion = Mathf.Clamp(biomeRegion, 0, 2);
            panel = "";
            region = targetRegion;

            var next = Board(targetRegion);
            if (next && next != battleView)
            {
                battleView = next;
                if (cachedBattleRoot)
                {
                    if (activeScreenRoot == cachedBattleRoot) activeScreenRoot = null;
                    if (content == cachedBattle) { content = null; fade = null; }
                    cachedBattleRoot.gameObject.SetActive(false);
                    Destroy(cachedBattleRoot.gameObject);
                }
                else if (cachedBattle)
                {
                    if (content == cachedBattle) { content = null; fade = null; }
                    cachedBattle.gameObject.SetActive(false);
                    Destroy(cachedBattle.gameObject);
                }
                cachedBattleRoot = null;
                cachedBattle = null;

                if (next.sockets != null && next.sockets.Length == Slots.Length)
                {
                    for (int i = 0; i < Slots.Length; i++)
                    {
                        Slots[i] = next.sockets[i].anchoredPosition / 120f;
                        Vector2 p = Slots[i];
                        if (residents != null && residents[i] != null && residents[i].go)
                            residents[i].go.transform.position = new Vector3(p.x, p.y, 1f);
                        if (niches != null && niches[i])
                            niches[i].position = new Vector3(p.x, p.y, -2f);
                        if (rims != null && rims[i])
                            rims[i].position = new Vector3(p.x, p.y, -1f);
                    }
                }
                if (next.channel && next.channel.Route != null && next.channel.Route.Length >= 2)
                    Route = (Vector2[])next.channel.Route.Clone();
                if (next.nucleus)
                {
                    Vector2 end = next.nucleus.rectTransform.anchoredPosition / 120f;
                    Route[Route.Length - 1] = end;
                    if (core) core.transform.position = new Vector3(end.x, end.y, 2f);
                    if (aura) aura.position = new Vector3(end.x, end.y, -1f);
                }
                BuildPath();
                ShapeCurrent();
            }

            ApplyAtmosphereBiome(region);
            StartBattle(true);
            uiDirty = true;
        }

        int CountActiveEnemies()
        {
            int count = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] != null && enemies[i].alive)
                    count++;
            }
            return count;
        }

        bool IsEndlessWaveComplete()
        {
            return endlessMode && waveActive && spawned >= waveCount && CountActiveEnemies() == 0;
        }

        bool CanSpawnEndlessEnemy() => !endlessMode || enemies.Count < MaxEndlessActiveEnemies;
        bool CanPoolEndlessEnemy() => !endlessMode || pool.Count < MaxEndlessPoolSize;
        bool CanSpawnEndlessVfx() => !endlessMode || effects.Count < MaxEndlessVfxPool;

        int EndlessWaveEnemyCount(int w)
        {
            int safeWave = Mathf.Max(1, w);
            return Mathf.Clamp(6 + safeWave * 2, 8, 48);
        }

        float EndlessHpScale(int w)
        {
            if (w <= 1) return 1f;
            float d = w - 1;
            return 1f + d * endlessHpLinear + d * d * endlessHpQuad;
        }

        float EndlessSpeedScale(int w)
        {
            if (w <= 1) return 1f;
            return Mathf.Min(endlessSpeedCap, 1f + (w - 1) * endlessSpeedStep);
        }

        bool ShouldSpawnEndlessMiniBoss(int w, int spawnedNow, int totalNow, out int variant)
        {
            variant = -1;
            if (w < 3 || totalNow <= 0 || spawnedNow != totalNow - 1) return false;
            if (w % 6 == 0) return false;
            if (w % 3 != 0) return false;
            variant = ((w / 3) - 1) & 1;
            return true;
        }

        bool ShouldSpawnEndlessBoss(int w, int spawnedNow, int totalNow)
        {
            if (w < 6 || totalNow <= 0 || spawnedNow != totalNow - 1) return false;
            return w % 6 == 0;
        }

        int ComputeEndlessSampleReward(int clearedWave, int killCount)
        {
            int w = Mathf.Max(0, clearedWave);
            int k = Mathf.Max(0, killCount);
            if (w == 0 && k == 0) return 0;

            float waveTerm = w <= 0 ? 0f : 12f * Mathf.Log(1f + w * 0.55f);
            float killTerm = k <= 0 ? 0f : Mathf.Min(25f, 0.9f * Mathf.Sqrt(k));
            float rewardScale = Mathf.Clamp(DifficultyRewardScale(), 0.5f, 2.5f);
            int total = Mathf.RoundToInt((waveTerm + killTerm) * rewardScale);
            return Mathf.Clamp(total, 0, MaxEndlessSampleReward);
        }

        void EnsureEndlessSaveArrays()
        {
            if (save == null) return;
            if (save.endlessBestWaves == null || save.endlessBestWaves.Length != 3)
                save.endlessBestWaves = new int[3];
            if (save.endlessBestKills == null || save.endlessBestKills.Length != 3)
                save.endlessBestKills = new int[3];
            if (save.endlessBestTime == null || save.endlessBestTime.Length != 3)
                save.endlessBestTime = new float[3];
        }

        void SaveEndlessRecordIfActive()
        {
            if (!endlessMode || save == null || wave <= 0) return;
            RecordEndlessResult(region, wave, Mathf.Max(kills, stats.enemiesKilled), stats.battleDuration);
            CheckBattleAchievements(persist: false);
            Persist();
        }

        void RecordEndlessResult(int biomeRegion, int reachedWave, int killCount, float elapsedSec)
        {
            if (save == null) return;
            EnsureEndlessSaveArrays();

            int r = Mathf.Clamp(biomeRegion, 0, 2);
            int w = Mathf.Max(0, reachedWave);
            int k = Mathf.Max(0, killCount);
            float t = Mathf.Max(0f, elapsedSec);

            int prevWave = save.endlessBestWaves[r];
            int prevKills = save.endlessBestKills[r];
            float prevTime = save.endlessBestTime[r];

            if (w > prevWave)
            {
                save.endlessBestWaves[r] = w;
                save.endlessBestKills[r] = k;
                save.endlessBestTime[r] = t;
                stats.isNewBestEndless = true;
            }
            else if (w == prevWave && k > prevKills)
            {
                save.endlessBestKills[r] = k;
                save.endlessBestTime[r] = t;
            }
            else if (w == prevWave && k == prevKills && w > 0 && (prevTime <= 0f || t > prevTime))
            {
                save.endlessBestTime[r] = t;
            }
        }
    }
}
