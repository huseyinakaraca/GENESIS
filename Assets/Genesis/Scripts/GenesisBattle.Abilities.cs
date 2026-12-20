using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        const int AbilityCount = 4;
        const float MaxAbilityEnergy = 100f;
        const float StartAbilityEnergy = 40f;

        [Header("Ability tuning")]
        [SerializeField, Min(0.1f)] float baseAbilityEnergyRegen = 2.6f;
        [SerializeField, Min(0f)] float abilityEnergyPerKill = 1.6f;

        [SerializeField, Min(0.5f)] float bioPulseRadius = 2.4f;
        [SerializeField, Min(1f)] float bioPulseBaseDamage = 42f;
        [SerializeField, Min(0f)] float bioPulseWaveDamage = 6f;
        [SerializeField, Min(1f)] float bioPulseSwarmMultiplier = 1.6f;
        [SerializeField, Range(0.05f, 0.5f)] float bioPulseBossMaxHpRatio = 0.18f;

        [SerializeField, Min(0.5f)] float chronoSporeRadius = 2.6f;
        [SerializeField, Min(0.5f)] float chronoSporeSlowDuration = 3.6f;
        [SerializeField, Range(0.1f, 1f)] float chronoSporeBossResist = 0.45f;

        [SerializeField, Min(1)] int coreShieldGrant = 2;
        [SerializeField, Min(1f)] float overgrowthDuration = 5.0f;
        [SerializeField, Min(1f)] float overgrowthDamageMult = 1.25f;
        [SerializeField, Min(1f)] float overgrowthSpeedMult = 1.35f;

        [SerializeField] int[] abilityCosts = { 32, 26, 40, 48 };
        [SerializeField] float[] abilityBaseCooldowns = { 15f, 16f, 24f, 26f };

        float AbilityEnergyPerKill => abilityEnergyPerKill;

        float abilityEnergy = StartAbilityEnergy;
        float[] abilityCooldowns = new float[AbilityCount];
        int targetingAbility = -1;
        float overgrowthTimer;

        void ResetAbilities()
        {
            if (abilityCooldowns == null || abilityCooldowns.Length != AbilityCount)
                abilityCooldowns = new float[AbilityCount];
            for (int i = 0; i < AbilityCount; i++)
                abilityCooldowns[i] = 0f;

            abilityEnergy = StartAbilityEnergy;
            targetingAbility = -1;
            overgrowthTimer = 0f;
        }

        void TickAbilities(float dt)
        {
            if (dt <= 0f) return;

            if (abilityCooldowns == null || abilityCooldowns.Length != AbilityCount)
                abilityCooldowns = new float[AbilityCount];

            for (int i = 0; i < AbilityCount; i++)
            {
                if (abilityCooldowns[i] > 0f)
                    abilityCooldowns[i] = Mathf.Max(0f, abilityCooldowns[i] - dt);
            }

            if (overgrowthTimer > 0f)
                overgrowthTimer = Mathf.Max(0f, overgrowthTimer - dt);

            float regenScale = Mathf.Max(0.1f, AbilityEnergyRegenScale());
            abilityEnergy = Mathf.Min(MaxAbilityEnergy, abilityEnergy + baseAbilityEnergyRegen * regenScale * dt);
        }

        void CreditAbilityEnergy(float amount)
        {
            if (amount <= 0f) return;
            float regenScale = Mathf.Max(0.1f, AbilityEnergyRegenScale());
            abilityEnergy = Mathf.Min(MaxAbilityEnergy, abilityEnergy + amount * regenScale);
        }

        int AbilityCost(int id) =>
            id >= 0 && abilityCosts != null && id < abilityCosts.Length ? abilityCosts[id] : 0;

        float AbilityBaseCooldown(int id) =>
            id >= 0 && abilityBaseCooldowns != null && id < abilityBaseCooldowns.Length ? abilityBaseCooldowns[id] : 0f;

        float AbilityCooldownRemaining(int id)
        {
            if (id < 0 || id >= AbilityCount || abilityCooldowns == null || id >= abilityCooldowns.Length)
                return 0f;
            return abilityCooldowns[id];
        }

        float AbilityRadius(int id)
        {
            switch (id)
            {
                case 0: return bioPulseRadius;
                case 1: return chronoSporeRadius;
                case 2: return 1.8f;
                case 3: return 4.5f;
                default: return 0f;
            }
        }

        bool AbilityRequiresTarget(int id) => id == 0 || id == 1;

        bool CanCastAbility(int id)
        {
            if (id < 0 || id >= AbilityCount) return false;
            if (phase != Phase.Battle) return false;
            if (AbilityCooldownRemaining(id) > 0f) return false;
            if (abilityEnergy + 0.0001f < AbilityCost(id)) return false;
            if (id == 2 && shield >= MaxCoreShield) return false;
            return true;
        }

        bool BeginOrCastAbility(int id)
        {
            if (id < 0 || id >= AbilityCount)
            {
                targetingAbility = -1;
                return false;
            }

            if (AbilityRequiresTarget(id))
            {
                if (targetingAbility == id)
                {
                    targetingAbility = -1;
                    uiDirty = true;
                    Sound();
                    return false;
                }
                if (!CanCastAbility(id))
                {
                    NotifyAbilityUnavailable(id);
                    return false;
                }
                targetingAbility = id;
                buying = -1;
                mergeFrom = -1;
                recycleConfirmSlot = -1;
                uiDirty = true;
                Sound();
                return true;
            }

            if (!CanCastAbility(id))
            {
                NotifyAbilityUnavailable(id);
                return false;
            }

            Vector2 origin = core ? (Vector2)core.transform.position : Route[Route.Length - 1];
            return CastAbilityAt(id, origin);
        }

        void NotifyAbilityUnavailable(int id)
        {
            if (id < 0 || id >= AbilityCount) return;
            PlaySfx(SfxEvent.Denied);
            if (AbilityCooldownRemaining(id) > 0f)
                Notify(L("Beklemede (" + Mathf.CeilToInt(AbilityCooldownRemaining(id)) + " sn)", "Cooldown (" + Mathf.CeilToInt(AbilityCooldownRemaining(id)) + "s)"));
            else if (abilityEnergy < AbilityCost(id))
                Notify(L("Yetersiz enerji (" + AbilityCost(id) + ")", "Need " + AbilityCost(id) + " energy"));
            else if (id == 2 && shield >= MaxCoreShield)
                Notify(L("Çekirdek kalkanı dolu", "Core shield full"));
        }

        bool CastAbilityAt(int id, Vector2 worldPos)
        {
            if (!CanCastAbility(id)) return false;

            if (abilityCooldowns == null || abilityCooldowns.Length != AbilityCount)
                abilityCooldowns = new float[AbilityCount];

            switch (id)
            {
                case 0: // BioPulse: targeted AoE damage, x1.6 vs Swarm, boss single-cast capped <= 18% maxHP
                {
                    float baseDamage = bioPulseBaseDamage + wave * bioPulseWaveDamage;
                    for (int i = enemies.Count - 1; i >= 0; i--)
                    {
                        var e = enemies[i];
                        if (e == null || !e.alive || !e.go) continue;
                        if (Vector2.Distance(worldPos, e.go.transform.position) > bioPulseRadius) continue;

                        float dmg = baseDamage;
                        if (e.kind == Strain.Swarm)
                            dmg *= bioPulseSwarmMultiplier;
                        if (e.boss)
                        {
                            float bossCap = e.max * bioPulseBossMaxHpRatio;
                            if (dmg > bossCap) dmg = bossCap;
                        }

                        float beforeHp = e.hp;
                        Hit(e, dmg, 0f, true);
                        float dealt = Mathf.Max(0f, beforeHp - Mathf.Max(0f, e.hp));
                        RecordDamage(-1, dealt);
                    }
                    PlayAbilityVfx(0, worldPos, bioPulseRadius);
                    PlaySfx(SfxEvent.BioPulse);
                    break;
                }
                case 1: // ChronoSpore: targeted AoE slow, boss resistance x0.45, non-stacking Mathf.Max
                {
                    for (int i = 0; i < enemies.Count; i++)
                    {
                        var e = enemies[i];
                        if (e == null || !e.alive || !e.go) continue;
                        if (Vector2.Distance(worldPos, e.go.transform.position) > chronoSporeRadius) continue;

                        float slowDur = e.boss ? chronoSporeSlowDuration * chronoSporeBossResist : chronoSporeSlowDuration;
                        e.slowTime = Mathf.Max(e.slowTime, slowDur);
                    }
                    PlayAbilityVfx(1, worldPos, chronoSporeRadius);
                    PlaySfx(SfxEvent.ChronoSpore);
                    break;
                }
                case 2: // CoreShield: instant capped +2 shield (respects MaxCoreShield = 3)
                {
                    if (AddCappedShield(coreShieldGrant) <= 0) return false;
                    Vector2 corePos = core ? (Vector2)core.transform.position : worldPos;
                    PlayAbilityVfx(2, corePos, 1.8f);
                    PlayShieldVfx(corePos);
                    PlaySfx(SfxEvent.CoreShield);
                    break;
                }
                case 3: // Overgrowth: instant non-stacking fire rate x1.35 & dmg x1.25
                {
                    overgrowthTimer = Mathf.Max(overgrowthTimer, overgrowthDuration);
                    Vector2 corePos = core ? (Vector2)core.transform.position : worldPos;
                    PlayAbilityVfx(3, corePos, 4.5f);
                    PlaySfx(SfxEvent.Overgrowth);
                    break;
                }
                default:
                    return false;
            }

            abilityEnergy = Mathf.Max(0f, abilityEnergy - AbilityCost(id));
            float cdScale = Mathf.Clamp(AbilityCooldownScale(), 0.2f, 1.5f);
            abilityCooldowns[id] = AbilityBaseCooldown(id) * cdScale;
            targetingAbility = -1;

            stats.abilitiesUsed++;
            if (save != null) save.totalAbilitiesUsed++;
            uiDirty = true;
            return true;
        }

        float OvergrowthDamageScale() => overgrowthTimer > 0f ? overgrowthDamageMult : 1f;
        float OvergrowthSpeedScale() => overgrowthTimer > 0f ? overgrowthSpeedMult : 1f;

        string AbilityName(int id)
        {
            switch (id)
            {
                case 0: return L("Biyo-Nabız", "Bio-Pulse");
                case 1: return L("Krono-Spor", "Chrono-Spore");
                case 2: return L("Çekirdek Kalkanı", "Core Shield");
                case 3: return L("Aşırı Büyüme", "Overgrowth");
                default: return "?";
            }
        }

        string AbilityDesc(int id)
        {
            switch (id)
            {
                case 0: return L($"Alan hasarı (r={bioPulseRadius:0.#}) • Sürüye ×{bioPulseSwarmMultiplier:0.#} • Boss maks %{Mathf.RoundToInt(bioPulseBossMaxHpRatio * 100f)}", $"AoE shockwave (r={bioPulseRadius:0.#}) • ×{bioPulseSwarmMultiplier:0.#} vs Swarm • Boss cap {Mathf.RoundToInt(bioPulseBossMaxHpRatio * 100f)}%");
                case 1: return L($"Alan yavaşlatma (r={chronoSporeRadius:0.#}) • {chronoSporeSlowDuration:0.#} sn • Boss direnci ×{chronoSporeBossResist:0.##}", $"AoE slow (r={chronoSporeRadius:0.#}) • {chronoSporeSlowDuration:0.#} s • Boss resist ×{chronoSporeBossResist:0.##}");
                case 2: return L($"Anında +{coreShieldGrant} çekirdek kalkanı (maks {MaxCoreShield})", $"Instant +{coreShieldGrant} core shield (max {MaxCoreShield})");
                case 3: return L($"{overgrowthDuration:0.#} sn tüm canlılar: +%{Mathf.RoundToInt((overgrowthSpeedMult - 1f) * 100f)} hız, +%{Mathf.RoundToInt((overgrowthDamageMult - 1f) * 100f)} hasar", $"{overgrowthDuration:0.#} s all defenders: ×{overgrowthSpeedMult:0.##} speed, ×{overgrowthDamageMult:0.##} dmg");
                default: return "";
            }
        }
    }
}
