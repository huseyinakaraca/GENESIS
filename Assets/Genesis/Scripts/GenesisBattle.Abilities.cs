using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        const int AbilityCount = 4;
        const float MaxAbilityEnergy = 100f;
        const float StartAbilityEnergy = 40f;
        const float BaseAbilityEnergyRegen = 3.5f;
        const float AbilityEnergyPerKill = 2f;

        const float BioPulseRadius = 2.4f;
        const float BioPulseBaseDamage = 42f;
        const float BioPulseWaveDamage = 6f;
        const float BioPulseSwarmMultiplier = 1.6f;
        const float BioPulseBossMaxHpRatio = 0.18f;

        const float ChronoSporeRadius = 2.6f;
        const float ChronoSporeSlowDuration = 3.6f;
        const float ChronoSporeBossResist = 0.45f;

        const int CoreShieldGrant = 2;
        const float OvergrowthDuration = 5.5f;
        const float OvergrowthDamageMult = 1.25f;
        const float OvergrowthSpeedMult = 1.35f;

        static readonly int[] AbilityCosts = { 30, 25, 35, 40 };
        static readonly float[] AbilityBaseCooldowns = { 14f, 16f, 22f, 24f };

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
            abilityEnergy = Mathf.Min(MaxAbilityEnergy, abilityEnergy + BaseAbilityEnergyRegen * regenScale * dt);
        }

        void CreditAbilityEnergy(float amount)
        {
            if (amount <= 0f) return;
            float regenScale = Mathf.Max(0.1f, AbilityEnergyRegenScale());
            abilityEnergy = Mathf.Min(MaxAbilityEnergy, abilityEnergy + amount * regenScale);
        }

        int AbilityCost(int id) =>
            id >= 0 && id < AbilityCount ? AbilityCosts[id] : 0;

        float AbilityBaseCooldown(int id) =>
            id >= 0 && id < AbilityCount ? AbilityBaseCooldowns[id] : 0f;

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
                case 0: return BioPulseRadius;
                case 1: return ChronoSporeRadius;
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
            if (abilityEnergy + 0.0001f < AbilityCosts[id]) return false;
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

            if (id == 2 && shield >= MaxCoreShield)
            {
                Notify(L("Çekirdek kalkanı zaten dolu", "Core shield already full"));
                return false;
            }

            Vector2 origin = core ? (Vector2)core.transform.position : Route[Route.Length - 1];
            return CastAbilityAt(id, origin);
        }

        void NotifyAbilityUnavailable(int id)
        {
            if (id < 0 || id >= AbilityCount) return;
            if (AbilityCooldownRemaining(id) > 0f)
                Notify(L("Hazırlanıyor: ", "Cooldown: ") + Mathf.CeilToInt(AbilityCooldownRemaining(id)) + " s");
            else if (abilityEnergy < AbilityCosts[id])
                Notify(L("Yetersiz Biyo-Enerji", "Insufficient Bio-Energy"));
            else if (id == 2 && shield >= MaxCoreShield)
                Notify(L("Çekirdek kalkanı zaten dolu", "Core shield already full"));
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
                    float baseDamage = BioPulseBaseDamage + wave * BioPulseWaveDamage;
                    for (int i = enemies.Count - 1; i >= 0; i--)
                    {
                        var e = enemies[i];
                        if (e == null || !e.alive || !e.go) continue;
                        if (Vector2.Distance(worldPos, e.go.transform.position) > BioPulseRadius) continue;

                        float dmg = baseDamage;
                        if (e.kind == Strain.Swarm)
                            dmg *= BioPulseSwarmMultiplier;
                        if (e.boss)
                        {
                            float bossCap = e.max * BioPulseBossMaxHpRatio;
                            if (dmg > bossCap) dmg = bossCap;
                        }

                        float beforeHp = e.hp;
                        Hit(e, dmg, 0f, true);
                        float dealt = Mathf.Max(0f, beforeHp - Mathf.Max(0f, e.hp));
                        RecordDamage(-1, dealt);
                    }
                    PlayAbilityVfx(0, worldPos, BioPulseRadius);
                    PlaySfx(SfxEvent.BioPulse);
                    break;
                }
                case 1: // ChronoSpore: targeted AoE slow, boss resistance x0.45, non-stacking Mathf.Max
                {
                    for (int i = 0; i < enemies.Count; i++)
                    {
                        var e = enemies[i];
                        if (e == null || !e.alive || !e.go) continue;
                        if (Vector2.Distance(worldPos, e.go.transform.position) > ChronoSporeRadius) continue;

                        float slowDur = e.boss ? ChronoSporeSlowDuration * ChronoSporeBossResist : ChronoSporeSlowDuration;
                        e.slowTime = Mathf.Max(e.slowTime, slowDur);
                    }
                    PlayAbilityVfx(1, worldPos, ChronoSporeRadius);
                    PlaySfx(SfxEvent.ChronoSpore);
                    break;
                }
                case 2: // CoreShield: instant capped +2 shield (respects MaxCoreShield = 3)
                {
                    if (AddCappedShield(CoreShieldGrant) <= 0) return false;
                    Vector2 corePos = core ? (Vector2)core.transform.position : worldPos;
                    PlayAbilityVfx(2, corePos, 1.8f);
                    PlayShieldVfx(corePos);
                    PlaySfx(SfxEvent.CoreShield);
                    break;
                }
                case 3: // Overgrowth: instant 5.5s non-stacking fire rate x1.35 & dmg x1.25
                {
                    overgrowthTimer = Mathf.Max(overgrowthTimer, OvergrowthDuration);
                    Vector2 corePos = core ? (Vector2)core.transform.position : worldPos;
                    PlayAbilityVfx(3, corePos, 4.5f);
                    PlaySfx(SfxEvent.Overgrowth);
                    break;
                }
                default:
                    return false;
            }

            abilityEnergy = Mathf.Max(0f, abilityEnergy - AbilityCosts[id]);
            float cdScale = Mathf.Clamp(AbilityCooldownScale(), 0.2f, 1.5f);
            abilityCooldowns[id] = AbilityBaseCooldowns[id] * cdScale;
            targetingAbility = -1;

            stats.abilitiesUsed++;
            if (save != null) save.totalAbilitiesUsed++;
            uiDirty = true;
            return true;
        }

        float OvergrowthDamageScale() => overgrowthTimer > 0f ? OvergrowthDamageMult : 1f;
        float OvergrowthSpeedScale() => overgrowthTimer > 0f ? OvergrowthSpeedMult : 1f;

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
                case 0: return L("Alan hasarı (r=2,4) • Sürüye ×1,6 • Boss maks %18", "AoE shockwave (r=2.4) • ×1.6 vs Swarm • Boss cap 18%");
                case 1: return L("Alan yavaşlatma (r=2,6) • 3,6 sn • Boss direnci ×0,45", "AoE slow (r=2.6) • 3.6 s • Boss resist ×0.45");
                case 2: return L("Anında +2 çekirdek kalkanı (maks 3)", "Instant +2 core shield (max 3)");
                case 3: return L("5,5 sn tüm canlılar: +35% hız, +25% hasar", "5.5 s all defenders: ×1.35 speed, ×1.25 dmg");
                default: return "";
            }
        }
    }
}
