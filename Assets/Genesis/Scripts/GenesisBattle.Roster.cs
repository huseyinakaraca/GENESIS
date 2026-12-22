using System.Collections.Generic;
using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        const int BaseSpeciesCount = 6;
        const int TotalHybrids = 6;
        const int HybridMaskAll = 0x3F;
        const int MaxCoreShield = 3;
        const float DefaultPoisonDps = 6f;

        [Header("Hybrid & roster tuning")]
        [SerializeField, Min(0.5f)] float defaultAuraRadius = 3.2f;
        [SerializeField, Range(0f, 0.15f)] float guardianAuraTierStep = 0.02f;
        [SerializeField, Range(0f, 0.6f)] float lifeSeedAuraBonus = 0.22f;
        [SerializeField, Min(0)] int lifeSeedWaveDna = 6;
        [SerializeField, Min(0.5f)] float frostBombSplashRadius = 1.65f;
        [SerializeField, Min(0.2f)] float frostBombSlowDuration = 1.8f;
        [SerializeField, Min(0.2f)] float miraPoisonDuration = 1.8f;
        [SerializeField, Min(0.5f)] float miraPoisonDps = 6f;
        [SerializeField, Min(0.2f)] float bioShieldPoisonDuration = 3f;
        [SerializeField, Min(0.5f)] float bioShieldPoisonDps = 7.5f;
        [SerializeField, Min(1f)] float asterExecuteBonus = 1.55f;
        [SerializeField, Range(0f, 1.5f)] float poisonTierStep = 0.45f;
        [SerializeField, Range(0.1f, 0.95f)] float recycleRefundRatio = 0.65f;
        [SerializeField, Min(1)] int maxPassiveWaveShield = 1;

        float PoisonTierScale(Unit u) => u == null ? 1f : 1f + poisonTierStep * (Mathf.Clamp(u.tier, 1, MaxTier) - 1);

        // Exact 6-hybrid recipe table (bits 0..2 preserve legacy SaveData compatibility):
        // 0 = Mira      (Spore 1 + Vesper 2)   bit 1<<0 — toxic spores (1.2s DoT)
        // 1 = Lümen     (Silyum 0 + Vesper 2)  bit 1<<1 — faster pulses (interval * 0.79)
        // 2 = Aster     (Silyum 0 + Spore 1)   bit 1<<2 — +55% dmg under 50% HP
        // 3 = BioShield (Venom 3 + Guardian 5) bit 1<<3 — toxic barrier (DoT + capped shield)
        // 4 = FrostBomb (Vesper 2 + Burst 4)   bit 1<<4 — slowing explosive AoE (1.65 radius, 1.8s slow)
        // 5 = LifeSeed  (Spore 1 + Guardian 5) bit 1<<5 — nearby ally +25% aura + wave +6 DNA
        static readonly int[,] HybridRecipes =
        {
            { 1, 2 }, // 0 Mira
            { 0, 2 }, // 1 Lümen
            { 0, 1 }, // 2 Aster
            { 3, 5 }, // 3 BioShield
            { 2, 4 }, // 4 FrostBomb
            { 1, 5 }, // 5 LifeSeed
        };

        int recycleConfirmSlot = -1;
        int rosterLessonStep;
        readonly Dictionary<Enemy, float> enemyPoisonDps = new Dictionary<Enemy, float>();

        static int ResolveHybrid(int a, int b)
        {
            if (a < 0 || b < 0 || a == b) return -1;
            int lo = a < b ? a : b;
            int hi = a < b ? b : a;
            for (int i = 0; i < TotalHybrids; i++)
            {
                if (HybridRecipes[i, 0] == lo && HybridRecipes[i, 1] == hi)
                    return i;
            }
            return -1;
        }

        static bool HybridRecipePair(int hybridId, out int a, out int b)
        {
            if (hybridId < 0 || hybridId >= TotalHybrids)
            {
                a = b = -1;
                return false;
            }
            a = HybridRecipes[hybridId, 0];
            b = HybridRecipes[hybridId, 1];
            return true;
        }

        static int UnitHybridId(Unit u) =>
            u == null || u.second < 0 ? -1 : ResolveHybrid(u.type, u.second);

        static bool CompatibleUnits(Unit a, Unit b)
        {
            if (a == null || b == null) return false;
            if (a.tier != b.tier || a.tier >= MaxTier) return false;
            if (a.gene >= 0 && b.gene >= 0 && a.gene != b.gene) return false;

            bool pureA = a.second < 0;
            bool pureB = b.second < 0;
            if (pureA && pureB)
                return a.type == b.type || ResolveHybrid(a.type, b.type) >= 0;

            if (!pureA && !pureB)
            {
                int ha = UnitHybridId(a);
                int hb = UnitHybridId(b);
                return ha >= 0 && ha == hb;
            }

            return false;
        }

        bool IsHybridDiscovered(int hybridId) =>
            hybridId >= 0 && hybridId < TotalHybrids && (save.hybrids & (1 << hybridId)) != 0;

        void MarkHybridDiscovered(int hybridId)
        {
            if (hybridId < 0 || hybridId >= TotalHybrids) return;
            int next = save.hybrids | (1 << hybridId);
            if (next == save.hybrids) return;
            save.hybrids = next;
            MarkSaveDirty();
        }

        int AddCappedShield(int amount)
        {
            if (amount <= 0) return 0;
            int before = shield;
            shield = Mathf.Min(MaxCoreShield, shield + amount);
            return shield - before;
        }

        float AllyAuraBonus(Unit u)
        {
            if (u == null || !u.go || units == null) return 0f;
            Vector2 pos = u.go.transform.position;
            float best = 0f;

            for (int i = 0; i < units.Length; i++)
            {
                var other = units[i];
                if (other == null || other == u || !other.go || !other.go.activeInHierarchy) continue;

                float aura = 0f;
                float radius = 0f;

                if (species != null && other.type >= 0 && other.type < species.Length && species[other.type])
                {
                    var sp = species[other.type];
                    if (sp.allyDamageAura > 0f)
                    {
                        float scaled = sp.allyDamageAura + guardianAuraTierStep * (Mathf.Clamp(other.tier, 1, MaxTier) - 1);
                        if (scaled > aura)
                        {
                            aura = scaled;
                            radius = sp.auraRadius > 0f ? sp.auraRadius : defaultAuraRadius;
                        }
                    }
                }
                if (other.second >= 0 && species != null && other.second < species.Length && species[other.second])
                {
                    var sp2 = species[other.second];
                    if (sp2.allyDamageAura > 0f)
                    {
                        float scaled2 = sp2.allyDamageAura + guardianAuraTierStep * (Mathf.Clamp(other.tier, 1, MaxTier) - 1);
                        if (scaled2 > aura)
                        {
                            aura = scaled2;
                            radius = Mathf.Max(radius, sp2.auraRadius > 0f ? sp2.auraRadius : defaultAuraRadius);
                        }
                    }
                }
                if (UnitHybridId(other) == 5)
                {
                    float lsAura = lifeSeedAuraBonus + guardianAuraTierStep * (Mathf.Clamp(other.tier, 1, MaxTier) - 1);
                    if (lsAura > aura)
                    {
                        aura = lsAura;
                        radius = Mathf.Max(radius, defaultAuraRadius);
                    }
                }

                if (aura > best && Vector2.Distance(pos, other.go.transform.position) <= radius)
                    best = aura;
            }
            return best;
        }

        float ComputeUnitDamageBonus(Unit u, Enemy target)
        {
            if (u == null) return 1f;
            float mult = 1f;

            if (target != null && species != null)
            {
                bool isHeavy = target.kind == Strain.Armored || target.kind == Strain.Heavy || target.boss || target.miniBoss;
                bool isSwarm = target.kind == Strain.Swarm;

                float heavyBonus = 1f;
                float swarmBonus = 1f;

                if (u.type >= 0 && u.type < species.Length && species[u.type])
                {
                    var s = species[u.type];
                    if (isHeavy && s.bonusVsHeavy > heavyBonus) heavyBonus = s.bonusVsHeavy;
                    if (isSwarm && s.bonusVsSwarm > swarmBonus) swarmBonus = s.bonusVsSwarm;
                }
                if (u.second >= 0 && u.second < species.Length && species[u.second])
                {
                    var s2 = species[u.second];
                    if (isHeavy && s2.bonusVsHeavy > heavyBonus) heavyBonus = s2.bonusVsHeavy;
                    if (isSwarm && s2.bonusVsSwarm > swarmBonus) swarmBonus = s2.bonusVsSwarm;
                }

                if (isHeavy) mult *= heavyBonus;
                if (isSwarm) mult *= swarmBonus;

                if (UnitHybridId(u) == 2 && target.max > 0f && target.hp < target.max * 0.5f)
                    mult *= asterExecuteBonus;
            }

            float aura = AllyAuraBonus(u);
            if (aura > 0f) mult *= (1f + aura);

            return mult;
        }

        void SetEnemyPoison(Enemy target, float duration, float dps)
        {
            if (target == null || !target.alive || duration <= 0f) return;
            target.poison = Mathf.Max(target.poison, duration);
            float prev = enemyPoisonDps.TryGetValue(target, out float cur) ? cur : DefaultPoisonDps;
            float next = Mathf.Max(prev, dps > 0f ? dps : DefaultPoisonDps);
            enemyPoisonDps[target] = next;
        }

        float EnemyPoisonDps(Enemy e)
        {
            if (e != null && enemyPoisonDps.TryGetValue(e, out float dps))
                return dps;
            return DefaultPoisonDps;
        }

        void ClearEnemyPoison(Enemy e)
        {
            if (e != null) enemyPoisonDps.Remove(e);
        }

        void ClearAllEnemyPoison()
        {
            enemyPoisonDps.Clear();
        }

        void ApplySpeciesOnHit(Unit u, Enemy target, ref float slow)
        {
            if (u == null || target == null || !target.alive) return;
            float poisonScale = PoisonTierScale(u);

            if (species != null)
            {
                if (u.type >= 0 && u.type < species.Length && species[u.type])
                {
                    var s = species[u.type];
                    if (s.poisonDps > 0f && s.poisonDuration > 0f)
                        SetEnemyPoison(target, s.poisonDuration, s.poisonDps * poisonScale);
                    if (s.slow > 0f)
                        slow = Mathf.Max(slow, 1.8f);
                }
                if (u.second >= 0 && u.second < species.Length && species[u.second])
                {
                    var s2 = species[u.second];
                    if (s2.poisonDps > 0f && s2.poisonDuration > 0f)
                        SetEnemyPoison(target, s2.poisonDuration, s2.poisonDps * poisonScale);
                    if (s2.slow > 0f)
                        slow = Mathf.Max(slow, 1.8f);
                }
            }

            int hid = UnitHybridId(u);
            if (hid == 0) SetEnemyPoison(target, miraPoisonDuration, miraPoisonDps * poisonScale);
            else if (hid == 3) SetEnemyPoison(target, bioShieldPoisonDuration, bioShieldPoisonDps * poisonScale);
            else if (hid == 4) slow = Mathf.Max(slow, frostBombSlowDuration);

            if (u.gene == 3) SetEnemyPoison(target, 2f, DefaultPoisonDps * poisonScale);
        }

        float UnitSplashRadius(Unit u)
        {
            if (u == null || species == null || u.type < 0 || u.type >= species.Length || !species[u.type])
                return 0f;
            float splash = species[u.type].splash;
            if (u.second >= 0 && u.second < species.Length && species[u.second])
                splash = Mathf.Max(splash, species[u.second].splash * 0.7f);
            if (UnitHybridId(u) == 4)
                splash = Mathf.Max(splash, frostBombSplashRadius);
            return splash;
        }

        bool UnitPiercesArmor(Unit u)
        {
            if (u == null) return false;
            if (UnitSplashRadius(u) > 0f) return true;
            if (species != null)
            {
                if (u.type >= 0 && u.type < species.Length && species[u.type] && species[u.type].poisonDps > 0f)
                    return true;
                if (u.second >= 0 && u.second < species.Length && species[u.second] && species[u.second].poisonDps > 0f)
                    return true;
            }
            return UnitHybridId(u) == 3;
        }

        int UnitWaveShield(Unit u)
        {
            if (u == null) return 0;
            int amount = 0;
            if (species != null)
            {
                if (u.type >= 0 && u.type < species.Length && species[u.type])
                    amount = Mathf.Max(amount, species[u.type].waveShield);
                if (u.second >= 0 && u.second < species.Length && species[u.second])
                    amount = Mathf.Max(amount, species[u.second].waveShield);
            }
            if (UnitHybridId(u) == 3)
                amount = Mathf.Max(amount, 1);
            return amount;
        }

        int UnitWaveDna(Unit u) =>
            u != null && UnitHybridId(u) == 5 ? lifeSeedWaveDna : 0;

        int UnitInvestedDna(Unit u)
        {
            if (u == null || species == null || u.type < 0 || u.type >= species.Length || !species[u.type])
                return 0;
            int baseCost = species[u.type].cost;
            if (u.second >= 0 && u.second < species.Length && species[u.second])
                baseCost = Mathf.Min(baseCost, species[u.second].cost);
            int tier = Mathf.Clamp(u.tier, 1, MaxTier);
            return Mathf.Max(1, baseCost) * (1 << (tier - 1));
        }

        int RecycleRefund(Unit u)
        {
            if (u == null) return 0;
            int invested = UnitInvestedDna(u);
            if (invested <= 1) return 0;
            int refund = Mathf.FloorToInt(invested * recycleRefundRatio);
            // Strictly < 100% of cost so buy->recycle can never create infinite DNA
            return Mathf.Clamp(Mathf.Max(5, refund), 0, invested - 1);
        }

        bool Recycle(int slot)
        {
            if (phase != Phase.Battle || units == null || slot < 0 || slot >= units.Length || units[slot] == null)
            {
                recycleConfirmSlot = -1;
                return false;
            }
            if (recycleConfirmSlot != slot)
            {
                recycleConfirmSlot = slot;
                uiDirty = true;
                return false;
            }

            var u = units[slot];
            int refund = RecycleRefund(u);
            Vector2 pos = Slots[slot];
            units[slot] = null;
            ReleaseUnit(u);
            if (selected == slot) selected = -1;
            if (mergeFrom == slot) mergeFrom = -1;
            recycleConfirmSlot = -1;

            Credit(refund);
            rewardAt = visualTime;
            stats.unitsRecycled++;
            PlayDnaGainVfx(pos, refund);
            PlayDissolveVfx(pos, false);
            PlaySfx(SfxEvent.Recycle);
            Notify(L("Geri dönüştürüldü  +" + refund + " DNA", "Recycled  +" + refund + " DNA"));
            if (lesson != Lesson.None && rosterLessonStep == 4) CompleteLesson();
            uiDirty = true;
            return true;
        }

        string SpeciesNameById(int id)
        {
            if (species == null || id < 0 || id >= species.Length || !species[id])
                return "?";
            return save.english ? species[id].englishName : species[id].turkishName;
        }

        string SpeciesNote(int id)
        {
            var sp = species != null && id >= 0 && id < species.Length ? species[id] : null;
            switch (id)
            {
                case 0: return L("Tek hedefe seri atış", "Rapid single-target pulses");
                case 1: return L("Zırh delen alan saldırısı", "Armor-piercing spore bursts");
                case 2: return L("Yavaşlatma ve hızlılara %35 ek hasar", "Slows targets and hits runners 35% harder");
                case 3:
                {
                    int hvPct = sp && sp.bonusVsHeavy > 1f ? Mathf.RoundToInt((sp.bonusVsHeavy - 1f) * 100f) : 0;
                    return L($"Zehir DoT • Zırhlı ve bosslara %{hvPct} ek hasar", $"Venom DoT • +{hvPct}% vs Armored & Bosses");
                }
                case 4:
                {
                    int swPct = sp && sp.bonusVsSwarm > 1f ? Mathf.RoundToInt((sp.bonusVsSwarm - 1f) * 100f) : 0;
                    return L($"Geniş patlama • Sürülere %{swPct} ek hasar", $"Heavy AoE blast • +{swPct}% vs Swarms");
                }
                case 5:
                {
                    int sh = sp ? sp.waveShield : 1;
                    int auraPct = sp ? Mathf.RoundToInt(sp.allyDamageAura * 100f) : 0;
                    return L($"Dalga kalkanı (+{sh}) • Yakına +%{auraPct} hasar aurası", $"Wave shield (+{sh}) • +{auraPct}% nearby ally aura");
                }
                default: return "";
            }
        }

        string HybridName(int id)
        {
            switch (id)
            {
                case 0: return "Mira";
                case 1: return "Lümen";
                case 2: return "Aster";
                case 3: return "BioShield";
                case 4: return "FrostBomb";
                case 5: return "LifeSeed";
                default: return "?";
            }
        }

        string HybridNote(int id)
        {
            switch (id)
            {
                case 0: return L($"Sporları düşmanı zehirler ve isabetten sonra {miraPoisonDuration:0.#} sn hasar verir.", $"Spores poison enemies and keep dealing damage for {miraPoisonDuration.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} s.");
                case 1: return L("İki atış arasındaki süre %21 daha kısadır. Menzilde kalan düşmanlara sık sık vurur.", "Time between shots is 21% shorter, so it hits enemies in range more often.");
                case 2:
                {
                    int exPct = Mathf.RoundToInt((asterExecuteBonus - 1f) * 100f);
                    return L($"Canı yarının altına düşen düşmanlara %{exPct} ek hasar verir. Yaralı ağır düşmanları bitirmek için uygundur.", $"Deals {exPct}% extra damage to enemies below half health. Useful for finishing wounded heavy enemies.");
                }
                case 3: return L($"Düşmanları zehirler ve dalga sonunda çekirdeğe kalkan verir. Toplam kalkan sınırı {MaxCoreShield}.", $"Poisons enemies and adds a core shield at wave end. The core holds up to {MaxCoreShield} shields.");
                case 4: return L($"Patlama hedefin çevresindeki düşmanlara da vurur ve onları {frostBombSlowDuration:0.#} sn yavaşlatır.", $"The blast hits enemies near the target and slows them for {frostBombSlowDuration.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} s.");
                case 5:
                {
                    int auraPct = Mathf.RoundToInt(lifeSeedAuraBonus * 100f);
                    return L($"Yakındaki savunmacılar %{auraPct} daha fazla hasar verir. Her dalga sonunda +{lifeSeedWaveDna} DNA kazandırır.", $"Nearby defenders deal {auraPct}% more damage. Grants {lifeSeedWaveDna} DNA at wave end.");
                }
                default: return "";
            }
        }

        string HybridRecipe(int id)
        {
            if (!HybridRecipePair(id, out int a, out int b)) return "";
            return SpeciesNameById(a) + " + " + SpeciesNameById(b);
        }

        void ResetLessonFlow()
        {
            rosterLessonStep = 0;
        }

        void AdvanceLessonStep(int step)
        {
            if (lesson == Lesson.None) return;
            if (step > rosterLessonStep)
            {
                rosterLessonStep = step;
                if (rosterLessonStep >= 5) CompleteLesson();
                else uiDirty = true;
            }
        }

        string LessonHint()
        {
            if (lesson == Lesson.None) return "";
            int step = lesson == Lesson.Place ? 0 : Mathf.Max(1, rosterLessonStep);
            switch (step)
            {
                case 0: return buying >= 0
                    ? L("1/5  Boş bir yuvaya dokun", "1/5  Tap a free niche")
                    : L("1/5  Kartı boş yuvaya sürükle veya dokun", "1/5  Drag or tap a card to place");
                case 1: return L("2/5  Canlıya dokun ve menzilini gör", "2/5  Tap a defender to inspect range");
                case 2: return L("3/5  Aynı seviyede iki canlıyı birleştir", "3/5  Merge two equal-tier defenders");
                case 3: return L("4/5  Canlıyı seçip Evrim dalı aç", "4/5  Select a defender to Evolve");
                case 4: return L("5/5  İki kez dokunarak Geri Dönüştür", "5/5  Double-tap Recycle to refund DNA");
                default: return "";
            }
        }
    }
}
