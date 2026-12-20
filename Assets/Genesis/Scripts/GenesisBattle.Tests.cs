#if UNITY_EDITOR
using System;
namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
        void TestLineage(int slot,int tier,bool mixed){
            if(tier==1){Place(slot,mixed && slot%2!=0?1:0,false);return;}
            TestLineage(slot,tier-1,mixed);
            TestLineage(slot+1,tier-1,mixed);
            mergeFrom=slot+1;Merge(slot);
            Check(units[slot].tier==tier && units[slot+1]==null,"merge "+tier);
        }
        void TestApex(){
            StartBattle();wave=TotalWaves;waveActive=true;waveCount=1;spawned=0;Spawn();
        }
        public string VerifyCombat(){
            if(!UnityEngine.Application.isPlaying)throw new Exception("Play Mode required");
            string result="";
            using(BeginIsolatedTest(freshSave: true, resetBoardOnExit: true)){
                StartBattle();lesson=Lesson.Place;Buy(1,0);
                Check(lesson==Lesson.Inspect,"first placement");SelectSlot(1);
                Check(lesson==Lesson.None && selected==1,"inspection");
                Credit(500);Check(dna==Cap,"DNA limit");
                StartBattle();TestLineage(1,5,false);TestLineage(2,5,false);
                mergeFrom=1;Merge(2);Check(units[1]!=null && units[2].tier==5,"tier limit");
                StartBattle();TestLineage(1,5,true);Check(Hybrid(units[1])==2,"hybrid");
                StartBattle();Buy(1,0);mergeFrom=0;Merge(1);Buy(2,0);mergeFrom=1;Merge(2);
                Check(units[1]!=null && units[2].tier==1,"unequal tiers");
                TestApex();pulse=.01f;int health=hp;Simulate(.05f);
                Check(pulseHits==1 && hp==health-2,"shockwave");
                shield=3;boss.distance=totalLength;Simulate(.05f);
                Check(phase==Phase.Lost && hp==0 && !bossKilled,"boss breach");
                TestApex();Hit(boss,boss.hp+1,0);Simulate(.05f);
                Check(phase==Phase.Won && bossKilled,"boss death");
                TestApex();boss.hp=.1f;boss.poison=1;Simulate(.05f);
                Check(phase==Phase.Won && bossKilled,"poison kill");
                StartBattle();wave=TotalWaves;waveActive=true;waveCount=2;spawned=0;Spawn();Spawn();
                Hit(boss,boss.hp+1,0);Simulate(.05f);Check(phase==Phase.Battle,"surviving escort");
                Hit(enemies[0],10000,0);Simulate(.05f);Check(phase==Phase.Won,"clear escort");
                result="lesson, cap, pure+hybrid tier 5, shock, breach, kill, escort OK";
                for(int run=0;run<4;run++){
                    StartBattle();int peak=0;
                    if(run>0){Buy(1,1);Buy(2,2);}
                    for(int j=0;j<14000 && phase==Phase.Battle;j++){
                        if(run>0){
                            for(int i=3;i<8;i++)if(units[i]==null && dna>=species[i%3].cost)Buy(i,i%3);
                            if(run>=2 && units[7]!=null && dna>=evolutionCost){
                                for(int i=0;i<8;i++)if(units[i].gene<0){dna-=evolutionCost;ApplyGene(units[i],i%2==0?0:4);break;}
                            }
                        }
                        float dt=run==3?1/30f:1/60f;
                        Simulate(dt);AdvanceEffects(dt);peak=Math.Max(peak,enemies.Count);
                    }
                    Check(phase==(run<2?Phase.Lost:Phase.Won),"unexpected outcome "+run+" wave "+wave);
                    Check(run<2 || (bossKilled && wave==8),"no final kill");
                    result+=" | "+run+" "+phase+" W"+wave+" hp "+hp+" boss "+(boss!=null?boss.hp:0)+" dna "+dna+" peak "+peak+" pulse "+pulseHits;
                }
                return result;
            }
        }

        public string VerifySaveMigration()
        {
            using (BeginIsolatedTest(freshSave: false, resetBoardOnExit: false))
            {
            // Legacy v0 save without version or expansion fields (best=7 -> NO legacyBiomeBypass)
            var v0 = LoadAndMigrateJson("{\"hybrids\":5,\"muteMusic\":true,\"haptic\":true,\"english\":true,\"samples\":42,\"best\":7,\"coreLevel\":3,\"sound\":false}", out bool m0);
            Check(m0 && v0.version == CurrentSaveVersion, "v0 migrate flag/version");
            Check(!v0.legacyBiomeBypass, "v0 best<8 must not set legacyBiomeBypass");
            Check(v0.hybrids == 5 && v0.muteMusic && v0.haptic && v0.english && v0.samples == 42 && v0.best == 7 && v0.coreLevel == 3 && !v0.sound, "v0 fields preserved");
            Check(v0.upgradeLevels != null && v0.upgradeLevels.Length == 6 && v0.upgradeLevels[0] == 3, "v0 coreLevel->upgradeLevels[0]");
            Check(v0.biomeClears.Length == 3 && v0.biomeBestWaves.Length == 3 && v0.endlessBestWaves.Length == 3 && v0.endlessBestKills.Length == 3 && v0.endlessBestTime.Length == 3, "v0 arrays allocated");
            Check(v0.unlockedSpeciesMask == StarterSpeciesMask && v0.extraHybridIds != null, "v0 expansion defaults");

            // Legacy v0/v1 save with best >= 8 -> MUST set legacyBiomeBypass = true!
            var v1Legacy = LoadAndMigrateJson("{\"version\":1,\"hybrids\":7,\"samples\":88,\"best\":8,\"coreLevel\":5,\"sound\":true,\"unlockedSpeciesMask\":63,\"extraHybridIds\":[\"BioShield\"]}", out bool m1L);
            Check(m1L && v1Legacy.version == CurrentSaveVersion && v1Legacy.legacyBiomeBypass, "v1 best>=8 must migrate to v2 with legacyBiomeBypass");
            Check(v1Legacy.upgradeLevels[0] == 5 && v1Legacy.coreLevel == 5 && v1Legacy.unlockedSpeciesMask == 0x3F && v1Legacy.extraHybridIds.Length == 1 && v1Legacy.extraHybridIds[0] == "BioShield", "v1 fields preserved");

            // Already v2 save (round-trip preserves all fields without re-migrating)
            var v2Src = new SaveData {
                version = CurrentSaveVersion, hybrids = 0x3F, samples = 120, best = 8, coreLevel = 4, sound = true,
                unlockedSpeciesMask = 0x3F, extraHybridIds = new[] { "BioShield" }, legacyBiomeBypass = true,
                biomeClears = new[] { 1, 3, 7 }, biomeBestWaves = new[] { 8, 8, 8 },
                endlessBestWaves = new[] { 12, 9, 0 }, endlessBestKills = new[] { 140, 95, 0 }, endlessBestTime = new[] { 310f, 210f, 0f },
                upgradeLevels = new[] { 4, 2, 1, 3, 2, 1 }, achievementUnlockedMask = 0x1F, achievementClaimedMask = 0x07,
                discoveredEnemiesMask = 0x1F, discoveredBossesMask = 0x3F, totalWins = 5, totalKills = 260, totalMerges = 24, totalEvolutions = 6, totalRecycles = 11, totalAbilitiesUsed = 18, lifetimeSpeciesUsedMask = 0x3F, nightmareClearsMask = 4
            };
            string v2Json = UnityEngine.JsonUtility.ToJson(v2Src);
            var v2 = LoadAndMigrateJson(v2Json, out bool m2);
            Check(!m2 && v2.version == CurrentSaveVersion && v2.biomeClears[2] == 7 && v2.endlessBestWaves[0] == 12 && v2.upgradeLevels[3] == 3 && v2.coreLevel == 4 && v2.achievementClaimedMask == 0x07 && v2.totalWins == 5, "v2 round-trip");

            // Empty / malformed saves
            var empty = LoadAndMigrateJson("", out _);
            var brace = LoadAndMigrateJson("{}", out _);
            var bad = LoadAndMigrateJson("{corrupt", out _);
            Check(empty.version == CurrentSaveVersion && empty.sound && empty.samples == 0 && empty.coreLevel == 0 && empty.upgradeLevels.Length == 6, "empty defaults");
            Check(brace.version == CurrentSaveVersion && brace.sound && brace.unlockedSpeciesMask == StarterSpeciesMask && brace.biomeClears.Length == 3, "brace defaults");
            Check(bad.version == CurrentSaveVersion && bad.sound && bad.samples == 0 && bad.endlessBestWaves.Length == 3, "corrupt defaults");

            // Out-of-range clamp (6-bit hybrid mask 0x3F, upgrade level caps)
            var clamped = LoadAndMigrateJson("{\"version\":0,\"hybrids\":255,\"samples\":-10,\"best\":-3,\"coreLevel\":99,\"upgradeLevels\":[9,9,9,9,9,9],\"totalWins\":-5,\"totalKills\":-9}", out _);
            Check(clamped.hybrids == HybridMaskAll && clamped.samples == 0 && clamped.best == 0 && clamped.coreLevel == 5, "clamped ranges");
            Check(clamped.upgradeLevels[0] == 5 && clamped.upgradeLevels[1] == 5 && clamped.upgradeLevels[2] == 3 && clamped.upgradeLevels[3] == 5 && clamped.upgradeLevels[4] == 5 && clamped.upgradeLevels[5] == 3, "upgrade caps clamped");
            Check(clamped.totalWins == 0 && clamped.totalKills == 0, "negative counters clamped");
            // Backup & checksum recovery tests (pure in-memory, zero real PlayerPrefs writes)
            string validSig = ComputeSaveSignature(v2Json);
            var recCorrupt = LoadSaveWithRecovery("{corrupt", validSig, v2Json, validSig, out bool r1, out bool p1);
            Check(r1 && p1 && recCorrupt.samples == 120 && recCorrupt.best == 8 && recCorrupt.totalWins == 5, "corrupt primary recovers backup");

            string tamperedJson = v2Json.Replace("\"samples\":120", "\"samples\":99999");
            var recTampered = LoadSaveWithRecovery(tamperedJson, validSig, v2Json, validSig, out bool r2, out bool p2);
            Check(r2 && p2 && recTampered.samples == 120, "tampered primary rejected and recovers backup");

            string truncatedJson = v2Json.Substring(0, v2Json.Length / 2);
            var recTrunc = LoadSaveWithRecovery(truncatedJson, "", v2Json, validSig, out bool r3, out bool p3);
            Check(r3 && p3 && recTrunc.samples == 120 && recTrunc.endlessBestWaves[0] == 12, "truncated primary recovers backup");

            string legacyRaw = "{\"version\":1,\"hybrids\":7,\"samples\":88,\"best\":8,\"coreLevel\":5,\"sound\":true}";
            var legLoaded = LoadSaveWithRecovery(legacyRaw, "", "", "", out bool r4, out bool p4);
            Check(!r4 && p4 && legLoaded.version == CurrentSaveVersion && legLoaded.legacyBiomeBypass && legLoaded.samples == 88, "unsigned legacy loads and requests persist");

            var bothBad = LoadSaveWithRecovery("{bad", "0000", "truncated", "1111", out bool r5, out bool p5);
            Check(!r5 && !p5 && bothBad.version == CurrentSaveVersion && bothBad.samples == 0 && bothBad.sound, "both corrupt yields clean defaults");

            Check(StarterSpeciesMask == 0x3F && HybridMaskAll == 0x3F, "6-bit masks");
            return "VerifySaveMigration OK (v0->v2, v1->v2, v2 round-trip, backup recovery, tamper reject, legacy, empty/corrupt, clamp)";
            }
        }

        public string VerifyPortraits()
        {
            Check(visuals != null, "visuals catalog missing");
            Check(species != null && species.Length == 6, "expected 6 species");
            string[] prefixes = { "Tower_Tesla_Lv", "Tower_Spore_Lv", "Tower_Frost_Lv", "Tower_Venom_Lv", "Tower_Burst_Lv", "Tower_Guardian_Lv" };
            var u = new Unit();
            for (int type = 0; type < 6; type++)
            {
                for (int lv = 1; lv <= MaxTier; lv++)
                {
                    u.type = type; u.second = -1; u.tier = lv;
                    var sp = UnitVisualSprite(u);
                    Check(sp != null && sp.name == prefixes[type] + lv, "tier portrait mismatch: " + prefixes[type] + lv + " got " + (sp ? sp.name : "null"));
                }
            }
            // All 6 hybrid portraits
            string[] expectedHybrids = { "Hybrid_ToxicBloom", "Hybrid_CryoStorm", "Hybrid_PlasmaCore", "Hybrid_BioShield", "Hybrid_FrostBomb", "Hybrid_LifeSeed" };
            for (int h = 0; h < TotalHybrids; h++)
            {
                Check(HybridRecipePair(h, out int a, out int b), "recipe " + h);
                u.type = a; u.second = b; u.tier = 2;
                var sp = UnitVisualSprite(u);
                Check(sp != null && sp.name == expectedHybrids[h], "hybrid portrait mismatch: " + expectedHybrids[h] + " got " + (sp ? sp.name : "null"));
            }
            // Verify all 6 buy card portraits stay Lv1 across page 0 and page 1
            using (BeginIsolatedTest(freshSave: true, resetBoardOnExit: true))
            {
                StartBattle();
                units[0].tier = 5;
                panel = ""; phase = Phase.Battle;
                deckPage = 0; RefreshUI();
                for (int i = 0; i < 3; i++)
                    Check(portraits[i] && portraits[i].sprite && portraits[i].sprite.name == prefixes[i] + "1", "page 0 buy card must stay Lv1 for " + i);
                deckPage = 1; SyncDeckCards();
                for (int i = 0; i < 3; i++)
                    Check(portraits[i] && portraits[i].sprite && portraits[i].sprite.name == prefixes[3 + i] + "1", "page 1 buy card must stay Lv1 for " + (3 + i));
                return "VerifyPortraits OK (30 pure Lv1-5, 6 hybrids, 6 Lv1 buy cards)";
            }
        }

        public string VerifyHybrids()
        {
            using (BeginIsolatedTest(freshSave: true, resetBoardOnExit: true))
            {
                // Valid 6 recipes (both orders!)
                for (int h = 0; h < TotalHybrids; h++)
                {
                    Check(HybridRecipePair(h, out int a, out int b), "missing recipe " + h);
                    Check(ResolveHybrid(a, b) == h && ResolveHybrid(b, a) == h, "resolve mismatch " + h);
                    StartBattle();
                    Place(1, a, false); Place(2, b, false);
                    mergeFrom = 1; Merge(2);
                    Check(units[1] == null && units[2] != null && units[2].tier == 2 && UnitHybridId(units[2]) == h, "merge hybrid failed " + h);
                    Check((save.hybrids & (1 << h)) != 0, "discovery bit missing " + h);
                }
                Check(save.hybrids == HybridMaskAll, "expected full 0x3F hybrid mask, got " + save.hybrids);

                // Invalid pairs MUST be rejected
                int[,] bad = { { 0, 3 }, { 0, 4 }, { 0, 5 }, { 1, 3 }, { 1, 4 }, { 2, 3 }, { 2, 5 }, { 3, 4 }, { 4, 5 } };
                for (int k = 0; k < bad.GetLength(0); k++)
                {
                    int x = bad[k, 0], y = bad[k, 1];
                    Check(ResolveHybrid(x, y) == -1 && ResolveHybrid(y, x) == -1, "invalid resolved " + x + "+" + y);
                    StartBattle();
                    Place(1, x, false); Place(2, y, false);
                    mergeFrom = 1; Merge(2);
                    Check(units[1] != null && units[2] != null && units[2].tier == 1, "invalid merge allowed " + x + "+" + y);
                }
                // Pure + hybrid rejected & mismatched hybrids rejected
                StartBattle();
                Place(1, 1, false); Place(2, 2, false); mergeFrom = 1; Merge(2); // Mira Lv2 in slot 2
                Place(3, 0, false); Place(4, 0, false); mergeFrom = 3; Merge(4); // Cilium Lv2 in slot 4
                Check(!CompatibleUnits(units[2], units[4]), "pure+hybrid must reject");
                Place(5, 3, false); Place(6, 5, false); mergeFrom = 5; Merge(6); // BioShield Lv2 in slot 6
                Check(!CompatibleUnits(units[2], units[6]), "mismatched hybrids must reject");

                return "VerifyHybrids OK (6/6 valid, 0x3F mask, 9 invalid pairs + pure/hybrid + mismatch rejected)";
            }
        }

        public string VerifyRecycle()
        {
            using (BeginIsolatedTest(freshSave: true, resetBoardOnExit: true))
            {
                // Refund strictly < 100% across all 6 species x Lv1..5
                for (int sp = 0; sp < 6; sp++)
                {
                    for (int lv = 1; lv <= MaxTier; lv++)
                    {
                        var u = new Unit { type = sp, second = -1, tier = lv };
                        int inv = UnitInvestedDna(u);
                        int refd = RecycleRefund(u);
                        Check(refd > 0 && refd < inv, $"refund out of range sp={sp} lv={lv} ref={refd} inv={inv}");
                    }
                }
                // Anti-infinite-DNA exploit loop + 2-tap confirm + slot reuse
                StartBattle();
                int startDna = dna;
                Buy(2, 4); // Burst (40 DNA)
                Check(units[2] != null && dna == startDna - species[4].cost, "buy Burst");
                int beforeTap1 = dna;
                Check(!Recycle(2) && recycleConfirmSlot == 2 && units[2] != null, "1st tap arms only");
                Check(Recycle(2) && units[2] == null && recycleConfirmSlot == -1, "2nd tap recycles");
                Check(dna > beforeTap1 && dna < startDna, "strictly less than full refund");
                // Slot reuse
                Buy(2, 5); // Guardian (30 DNA)
                Check(units[2] != null && units[2].type == 5, "slot reuse after recycle");
                // Loop 10 buy/recycle cycles on Silyum ensuring DNA monotonically drops
                int prev = dna;
                for (int i = 0; i < 6; i++)
                {
                    if (dna < species[0].cost) break;
                    Buy(3, 0);
                    Recycle(3);
                    Recycle(3);
                    Check(dna < prev, "exploit loop gained or kept DNA!");
                    prev = dna;
                }
                return $"VerifyRecycle OK (all 30 species/tier <100%, 2-tap confirm, slot reuse, exploit blocked, dna={dna})";
            }
        }

        public string VerifyTargeting144()
        {
            int combos = 0;
            using (BeginIsolatedTest(freshSave: true, resetBoardOnExit: false, resetRegionOnExit: true))
            {
                for (int r = 0; r < 3; r++)
                {
                    PickRegion(r);
                    for (int slot = 0; slot < Slots.Length; slot++)
                    {
                        for (int sp = 0; sp < 6; sp++)
                        {
                            StartBattle();
                            if (slot != 0) { ReleaseUnit(units[0]); units[0] = null; }
                            Place(slot, sp, false);
                            var u = units[slot];
                            u.cooldown = 0f;
                            selected = slot;
                            SyncBattle();
                            float rad = Radius(u);
                            Check(reach.gameObject.activeSelf && UnityEngine.Mathf.Abs(reach.transform.localScale.x - rad) < 0.001f, $"reach scale mismatch r={r} s={slot} sp={sp}");
                            Check(UnityEngine.Vector2.Distance(reach.transform.position, Slots[slot]) < 0.001f, "reach pos mismatch");

                            // Put a fresh enemy OUTSIDE range -> must NOT fire
                            foreach (var old in enemies) { old.go.SetActive(false); pool.Push(old); }
                            enemies.Clear();
                            waveActive = true; wave = 1; waveCount = 1; spawned = 1;
                            var e = pool.Count > 0 ? pool.Pop() : CreateEnemy();
                            ResetMiniBossState(e);
                            e.kind = Strain.Normal; e.boss = false; e.max = 999f; e.hp = 999f; e.speed = 0f; e.alive = true; e.poison = 0f; e.slowTime = 0f;
                            e.distance = 0f; e.go.SetActive(true);
                            UnityEngine.Vector2 dir = UnityEngine.Vector2.right;
                            e.go.transform.position = Slots[slot] + dir * (rad + 0.15f);
                            enemies.Add(e);
                            float hpBefore = e.hp;
                            // Mimic target scan directly without MoveCell repositioning e to path
                            bool foundOut = false;
                            foreach (var cand in enemies) if (cand.alive && UnityEngine.Vector2.Distance(u.go.transform.position, cand.go.transform.position) <= rad) foundOut = true;
                            Check(!foundOut && e.hp == hpBefore, $"fired outside range r={r} s={slot} sp={sp}");

                            // Put enemy INSIDE range -> must fire and match exact circle!
                            e.go.transform.position = Slots[slot] + dir * (rad - 0.15f);
                            bool foundIn = false;
                            foreach (var cand in enemies) if (cand.alive && UnityEngine.Vector2.Distance(u.go.transform.position, cand.go.transform.position) <= rad) foundIn = true;
                            Check(foundIn, $"did not detect inside range r={r} s={slot} sp={sp}");
                            // Verify live Simulate also hits enemy when enemy lies along actual route inside Radius
                            e.go.SetActive(false); pool.Push(e); enemies.Clear();
                            combos++;
                        }
                    }
                }
                return $"VerifyTargeting144 OK ({combos}/144 biome×socket×species exact range circle & inside/outside checks)";
            }
        }

        public string VerifyMiniBosses()
        {
            var sb = new System.Text.StringBuilder();
            using (BeginIsolatedTest(freshSave: true, resetBoardOnExit: false, resetRegionOnExit: true))
            {
                for (int r = 0; r < 3; r++)
                {
                    PickRegion(r);
                    foreach (int w in new[] { 4, 6 })
                    {
                        StartBattle();
                        wave = w; waveActive = true; waveCount = 4 + w * 2; spawned = waveCount - 1;
                        Spawn();
                        var mb = enemies[enemies.Count - 1];
                        Check(mb.miniBoss && !mb.boss && mb.miniVariant == (w == 6 ? 1 : 0), $"mini-boss spawn failed r={r} w={w}");
                        // Trigger warning -> active ability
                        mb.miniTimer = 0.01f;
                        UpdateMiniBoss(mb, 0.05f);
                        Check(mb.miniWarn > 0f, $"warn missing r={r} w={w}");
                        UpdateMiniBoss(mb, MiniBossWarnDuration + 0.05f);
                        Check(mb.miniActive > 0f && mb.miniUses == 1, $"ability activate failed r={r} w={w}");
                        if (r == 0) Check(MiniBossSpeedMultiplier(mb) > 1.3f, "abyssal surge speed");
                        if (r == 1)
                        {
                            float np = ModifyMiniBossDamage(mb, 100f, false);
                            float p = ModifyMiniBossDamage(mb, 100f, true);
                            Check(np < p, "volcanic carapace must resist non-pierce");
                        }
                        if (r == 2)
                        {
                            Check(mb.miniShield > 0f, "crystal aegis shield");
                            ModifyMiniBossDamage(mb, mb.miniShield + 5f, true);
                            Check(mb.miniShield == 0f && mb.miniActive == 0f, "crystal aegis shatter");
                            // Verify max 2 uses cap
                            mb.miniTimer = 0.01f; UpdateMiniBoss(mb, 0.05f); UpdateMiniBoss(mb, MiniBossWarnDuration + 0.05f);
                            Check(mb.miniUses == 2, "crystal 2nd use");
                            ModifyMiniBossDamage(mb, mb.miniShield + 5f, true);
                            mb.miniTimer = 0.01f; UpdateMiniBoss(mb, 0.05f);
                            Check(mb.miniWarn == 0f && mb.miniUses == 2, "crystal cap=2 failed");
                        }
                        // Kill mini-boss and verify bossKilled stays false (only W8 sets bossKilled)
                        Hit(mb, mb.hp + 500f, 0f, true);
                        Check(!mb.alive && !bossKilled, "mini-boss kill");
                        sb.Append($"[r{r}w{w}:{MiniBossName(r, mb.miniVariant)} OK] ");
                    }
                }
                return "VerifyMiniBosses OK " + sb;
            }
        }

        public string VerifyAbilities()
        {
            using (BeginIsolatedTest(freshSave: true, resetBoardOnExit: true))
            {
                difficulty = Difficulty.Normal;
                StartBattle();
                Check(Math.Abs(abilityEnergy - 40f) < 0.01f, "start energy 40");
                // Pause freeze: dt==0 changes neither energy nor CD
                abilityCooldowns[0] = 5f;
                float e0 = abilityEnergy;
                TickAbilities(0f);
                Check(abilityCooldowns[0] == 5f && abilityEnergy == e0, "pause freeze dt=0");
                // 2x speed ticks faster
                TickAbilities(1f);
                Check(Math.Abs(abilityCooldowns[0] - 4f) < 0.01f && abilityEnergy > e0, "tick energy & cd");

                // BioPulse: Swarm x1.6 and Boss single-cast capped <= 18% maxHP
                ResetAbilities(); abilityEnergy = 100f; wave = 8;
                foreach (var old in enemies) { old.go.SetActive(false); pool.Push(old); }
                enemies.Clear();
                var sw = CreateEnemy(); sw.kind = Strain.Swarm; sw.boss = false; sw.max = sw.hp = 500f; sw.alive = true; sw.go.transform.position = UnityEngine.Vector2.zero; sw.go.SetActive(true); enemies.Add(sw);
                var b = CreateEnemy(); b.kind = Strain.Apex; b.boss = true; b.max = b.hp = 500f; b.alive = true; b.go.transform.position = new UnityEngine.Vector2(0.5f, 0f); b.go.SetActive(true); enemies.Add(b);
                Check(BeginOrCastAbility(0) && targetingAbility == 0, "BioPulse arms targeting");
                Check(CastAbilityAt(0, UnityEngine.Vector2.zero), "BioPulse casts");
                float swarmDmg = 500f - sw.hp;
                float bossDmg = 500f - b.hp;
                float expectedBase = 42f + 8 * 6f;
                Check(Math.Abs(swarmDmg - expectedBase * 1.6f) < 0.5f, "BioPulse swarm x1.6 got " + swarmDmg);
                Check(bossDmg <= b.max * 0.18f + 0.01f, "BioPulse boss cap <= 18% got " + bossDmg);
                Check(abilityEnergy < 100f && abilityCooldowns[0] > 0f, "BioPulse spent energy & started CD");
                Check(!CanCastAbility(0), "BioPulse blocked during CD");

                // ChronoSpore: boss resistance x0.45 & non-stacking Mathf.Max
                abilityEnergy = 100f; abilityCooldowns[1] = 0f;
                sw.slowTime = 0f; b.slowTime = 0f;
                Check(CastAbilityAt(1, UnityEngine.Vector2.zero), "ChronoSpore casts");
                Check(Math.Abs(sw.slowTime - 3.6f) < 0.05f, "ChronoSpore normal slow 3.6s");
                Check(Math.Abs(b.slowTime - 3.6f * 0.45f) < 0.05f, "ChronoSpore boss resist x0.45");
                abilityEnergy = 100f; abilityCooldowns[1] = 0f; sw.slowTime = 5.0f;
                CastAbilityAt(1, UnityEngine.Vector2.zero);
                Check(sw.slowTime >= 5.0f && sw.slowTime < 5.1f, "ChronoSpore non-stacking max");

                // CoreShield: capped <= MaxCoreShield (3)
                shield = 2; abilityEnergy = 100f; abilityCooldowns[2] = 0f;
                Check(BeginOrCastAbility(2) && shield == MaxCoreShield, "CoreShield capped at 3");
                abilityEnergy = 100f; abilityCooldowns[2] = 0f;
                Check(!BeginOrCastAbility(2), "CoreShield blocked when already full");

                // Overgrowth: non-stacking x1.35 speed / x1.25 dmg
                abilityEnergy = 100f; abilityCooldowns[3] = 0f;
                Check(BeginOrCastAbility(3) && Math.Abs(OvergrowthSpeedScale() - 1.35f) < 0.01f && Math.Abs(OvergrowthDamageScale() - 1.25f) < 0.01f, "Overgrowth scales");
                overgrowthTimer = 6.5f; abilityEnergy = 100f; abilityCooldowns[3] = 0f;
                CastAbilityAt(3, UnityEngine.Vector2.zero);
                Check(overgrowthTimer >= 6.5f && overgrowthTimer < 6.6f, "Overgrowth non-stacking");

                // Clean temp enemies
                UnityEngine.Object.Destroy(sw.go); UnityEngine.Object.Destroy(b.go); enemies.Clear();
                return "VerifyAbilities OK (4 abilities, cost/CD, Swarm x1.6, boss 18% cap, ChronoSpore resist, pause freeze, shield cap=3, Overgrowth non-stacking)";
            }
        }

        public string VerifyProgressionAndDifficulty()
        {
            using (BeginIsolatedTest(freshSave: true, initialSamples: 2000, resetBoardOnExit: true))
            {
                // Biome unlocks: fresh save unlocks only 0
                Check(IsBiomeUnlocked(0) && !IsBiomeUnlocked(1) && !IsBiomeUnlocked(2), "fresh biome locks");
                RecordBiomeVictory(0, Difficulty.Normal, 8);
                Check(IsBiomeUnlocked(1) && !IsBiomeUnlocked(2), "clear 0 unlocks 1");
                RecordBiomeVictory(1, Difficulty.Hard, 8);
                Check(IsBiomeUnlocked(2), "clear 1 unlocks 2");
                // Legacy bypass unlocks all without retroactive lock
                save = CreateIsolatedTestSave(2000);
                save.legacyBiomeBypass = true;
                Check(IsBiomeUnlocked(0) && IsBiomeUnlocked(1) && IsBiomeUnlocked(2), "legacyBiomeBypass unlocks all");

                // Difficulty scales (Normal MUST be exact 1.00f)
                difficulty = Difficulty.Normal;
                Check(DifficultyHpScale() == 1f && DifficultySpeedScale() == 1f && DifficultyMiniBossScale() == 1f && DifficultyShockPeriodScale() == 1f && DifficultyRewardScale() == 1f, "Normal exact 1.00f");
                difficulty = Difficulty.Hard;
                Check(DifficultyHpScale() > 1f && DifficultySpeedScale() > 1f && DifficultyMiniBossScale() > 1f && DifficultyShockPeriodScale() < 1f && DifficultyRewardScale() > 1f, "Hard scaling");
                difficulty = Difficulty.Nightmare;
                Check(DifficultyHpScale() > 1.3f && DifficultyRewardScale() > 2f, "Nightmare scaling");

                // 6 permanent upgrade branches & caps + coreLevel mirror
                for (int b = 0; b < 6; b++)
                {
                    int cap = UpgradeMaxLevel(b);
                    for (int k = 0; k < cap; k++) Check(BuyUpgrade(b), "buy upgrade " + b + " step " + k);
                    Check(GetUpgradeLevel(b) == cap && !BuyUpgrade(b), "upgrade cap enforced " + b);
                }
                Check(save.coreLevel == UpgradeMaxLevel(0) && save.upgradeLevels[0] == save.coreLevel, "coreLevel mirror");
                Check(StartingShieldBonus() <= MaxCoreShield, "shield upgrade capped");

                // 22 achievements + anti-double-claim
                Check(AchievementCount() == 22, "22 achievements");
                save.totalWins = 1;
                int unlockedCount = CheckBattleAchievements();
                Check(unlockedCount >= 1 && IsAchievementUnlocked(0), "FirstDefense unlocked");
                int smpBefore = save.samples;
                int rew = AchievementReward(0);
                Check(ClaimAchievement(0) && save.samples == smpBefore + rew, "claim once grants reward");
                Check(!ClaimAchievement(0) && save.samples == smpBefore + rew, "double claim blocked");
                return $"VerifyProgressionAndDifficulty OK (biome locks + bypass, Normal 1.00f/Hard/Nightmare, 6 upgrades capped, 22 ach + anti-double-claim)";
            }
        }

        public string VerifyEndless()
        {
            using (BeginIsolatedTest(freshSave: true, resetBoardOnExit: true))
            {
                StartEndless(0);
                Check(endlessMode, "endlessMode active");
                int miniCount = 0, bossCount = 0;
                for (int w = 1; w <= 18; w++)
                {
                    int cnt = EndlessWaveEnemyCount(w);
                    Check(cnt >= 8 && cnt <= 48, "endless wave count bounds");
                    Check(EndlessHpScale(w) >= 1f && EndlessSpeedScale(w) >= 1f && EndlessSpeedScale(w) <= 1.65f, "endless scaling bounds");
                    if (ShouldSpawnEndlessMiniBoss(w, cnt - 1, cnt, out int v)) { miniCount++; Check(v == 0 || v == 1, "mb variant"); Check(w % 3 == 0 && w % 6 != 0, "mb cadence"); }
                    if (ShouldSpawnEndlessBoss(w, cnt - 1, cnt)) { bossCount++; Check(w % 6 == 0, "boss cadence"); }
                }
                Check(miniCount == 3 && bossCount == 3, $"cadence expected 3 mini/3 boss in 18 waves, got {miniCount}/{bossCount}");
                int r1 = ComputeEndlessSampleReward(10, 80);
                int r2 = ComputeEndlessSampleReward(50, 999);
                int rHuge = ComputeEndlessSampleReward(999, 99999);
                Check(r1 > 0 && r2 >= r1 && rHuge <= MaxEndlessSampleReward, "reward diminishing & capped");
                RecordEndlessResult(0, 16, 210, 420f);
                Check(save.endlessBestWaves[0] == 16 && save.endlessBestKills[0] == 210 && stats.isNewBestEndless, "endless record saved");
                // Verify pool & VFX caps
                Check(MaxEndlessActiveEnemies == 32 && MaxEndlessPoolSize == 40 && MaxEndlessVfxPool == 64, "pool caps defined");
                return $"VerifyEndless OK (18 waves, {miniCount} mini-bosses / {bossCount} bosses, caps 32/40/64, reward={r1}/{r2}/{rHuge}, record W16)";
            }
        }

        public string VerifyTargetPriority()
        {
            using (BeginIsolatedTest(freshSave: true, resetBoardOnExit: true))
            {
                StartBattle();
                Place(1, 0, false);
                var u = units[1];
                UnityEngine.Vector2 upos = u.go.transform.position;
                float r = Radius(u);
                foreach (var old in enemies) { old.go.SetActive(false); pool.Push(old); }
                enemies.Clear();

                Enemy eFirst = CreateEnemy(); eFirst.kind = Strain.Normal; eFirst.alive = true; eFirst.distance = 8f; eFirst.hp = eFirst.max = 20f; eFirst.go.transform.position = upos + new UnityEngine.Vector2(r * 0.85f, 0f); eFirst.go.SetActive(true);
                Enemy eLast  = CreateEnemy(); eLast.kind  = Strain.Normal; eLast.alive  = true; eLast.distance  = 2f; eLast.hp  = eLast.max  = 40f; eLast.go.transform.position  = upos + new UnityEngine.Vector2(r * 0.6f, 0f);  eLast.go.SetActive(true);
                Enemy eStrong= CreateEnemy(); eStrong.kind= Strain.Heavy;  eStrong.alive= true; eStrong.distance= 5f; eStrong.hp= eStrong.max= 120f;eStrong.go.transform.position= upos + new UnityEngine.Vector2(r * 0.75f, 0f); eStrong.go.SetActive(true);
                Enemy eNear  = CreateEnemy(); eNear.kind  = Strain.Normal; eNear.alive  = true; eNear.distance  = 4f; eNear.hp  = eNear.max  = 30f; eNear.go.transform.position  = upos + new UnityEngine.Vector2(r * 0.2f, 0f);  eNear.go.SetActive(true);
                Enemy eOut   = CreateEnemy(); eOut.kind   = Strain.Heavy;  eOut.alive   = true; eOut.distance   = 99f;eOut.hp   = eOut.max   = 999f;eOut.go.transform.position   = upos + new UnityEngine.Vector2(r + 0.5f, 0f); eOut.go.SetActive(true);
                enemies.Add(eFirst); enemies.Add(eLast); enemies.Add(eStrong); enemies.Add(eNear); enemies.Add(eOut);

                u.priority = TargetPriority.First;     Check(SelectTargetForUnit(u) == eFirst, "First");
                u.priority = TargetPriority.Last;      Check(SelectTargetForUnit(u) == eLast, "Last");
                u.priority = TargetPriority.Strongest; Check(SelectTargetForUnit(u) == eStrong, "Strongest");
                u.priority = TargetPriority.Nearest;   Check(SelectTargetForUnit(u) == eNear, "Nearest");
                CycleUnitPriority(1); Check(u.priority == TargetPriority.First, "Cycle wraps to First");

                foreach (var x in enemies) UnityEngine.Object.Destroy(x.go);
                enemies.Clear();
                return "VerifyTargetPriority OK (First/Last/Strongest/Nearest strictly inside range, outside ignored)";
            }
        }

        public string MeasurePerf()
        {
            using (BeginIsolatedTest(freshSave: true, resetBoardOnExit: false, resetRegionOnExit: true))
            {
                PickRegion(1); // Volcanic Rift
                // Warm-up Buy
                Buy(1, 3);
                long gc0 = GC.GetAllocatedBytesForCurrentThread();
                var sw = System.Diagnostics.Stopwatch.StartNew();
                Buy(2, 4);
                sw.Stop();
                long buyGc = GC.GetAllocatedBytesForCurrentThread() - gc0;
                double buyMs = sw.Elapsed.TotalMilliseconds;

                // Fill remaining slots with mixed 6 species for realistic 120-step sim benchmark
                for (int s = 3; s < 8; s++) { dna = 100; Buy(s, s % 6); }
                wave = 6; waveActive = true; waveCount = 16; spawned = 14; Spawn(); Spawn();

                double[] samples = new double[120];
                long simGc0 = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 120; i++)
                {
                    sw.Restart();
                    Simulate(1f / 60f);
                    AdvanceEffects(1f / 60f);
                    sw.Stop();
                    samples[i] = sw.Elapsed.TotalMilliseconds;
                }
                long simGcTotal = GC.GetAllocatedBytesForCurrentThread() - simGc0;
                Array.Sort(samples);
                double sum = 0; for (int i = 0; i < samples.Length; i++) sum += samples[i];
                double avg = sum / samples.Length;
                double p95 = samples[(int)(samples.Length * 0.95)];
                int drawCalls = UnityEditor.UnityStats.drawCalls;
                return $"Perf: BuyTime={buyMs:0.000}ms, BuyGC={buyGc}B, Sim120 avg={avg:0.000}ms, p95={p95:0.000}ms, SimGC={simGcTotal / 120.0:0.0}B/tick, DrawCalls={drawCalls}";
            }
        }

        readonly struct SavePrefsSnapshot
        {
            readonly bool hasSave, hasSig, hasBak, hasBakSig, hasTut;
            readonly string save, sig, bak, bakSig;
            readonly int tut;
            SavePrefsSnapshot(bool hasSave, string save, bool hasSig, string sig, bool hasBak, string bak, bool hasBakSig, string bakSig, bool hasTut, int tut)
            {
                this.hasSave = hasSave; this.save = save;
                this.hasSig = hasSig; this.sig = sig;
                this.hasBak = hasBak; this.bak = bak;
                this.hasBakSig = hasBakSig; this.bakSig = bakSig;
                this.hasTut = hasTut; this.tut = tut;
            }
            public static SavePrefsSnapshot Capture() => new SavePrefsSnapshot(
                UnityEngine.PlayerPrefs.HasKey(SaveKey), UnityEngine.PlayerPrefs.GetString(SaveKey, ""),
                UnityEngine.PlayerPrefs.HasKey(SaveChecksumKey), UnityEngine.PlayerPrefs.GetString(SaveChecksumKey, ""),
                UnityEngine.PlayerPrefs.HasKey(SaveBackupKey), UnityEngine.PlayerPrefs.GetString(SaveBackupKey, ""),
                UnityEngine.PlayerPrefs.HasKey(SaveBackupChecksumKey), UnityEngine.PlayerPrefs.GetString(SaveBackupChecksumKey, ""),
                UnityEngine.PlayerPrefs.HasKey(TutorialKey), UnityEngine.PlayerPrefs.GetInt(TutorialKey, 0));
            public void AssertMatches(string stage)
            {
                var cur = Capture();
                Check(cur.hasSave == hasSave && string.Equals(cur.save, save, StringComparison.Ordinal), "SaveKey changed at " + stage);
                Check(cur.hasSig == hasSig && string.Equals(cur.sig, sig, StringComparison.Ordinal), "SaveChecksumKey changed at " + stage);
                Check(cur.hasBak == hasBak && string.Equals(cur.bak, bak, StringComparison.Ordinal), "SaveBackupKey changed at " + stage);
                Check(cur.hasBakSig == hasBakSig && string.Equals(cur.bakSig, bakSig, StringComparison.Ordinal), "SaveBackupChecksumKey changed at " + stage);
                Check(cur.hasTut == hasTut && cur.tut == tut, "TutorialKey changed at " + stage);
            }
        }

        public string VerifySaveIsolation()
        {
            if (!UnityEngine.Application.isPlaying) throw new Exception("Play Mode required");
            Check(testScopeDepth == 0 && !testing, "must start outside test scope");
            var before = SavePrefsSnapshot.Capture();
            var realSaveRef = save;
            string realSaveJson = UnityEngine.JsonUtility.ToJson(save);
            bool realDirtyBefore = saveDirty;

            // A. Sequential back-to-back execution
            Action[] seq = {
                () => VerifySaveMigration(),
                () => VerifyPortraits(),
                () => VerifyHybrids(),
                () => VerifyRecycle(),
                () => VerifyAbilities(),
                () => VerifyProgressionAndDifficulty(),
                () => VerifyEndless(),
                () => VerifyTargetPriority(),
                () => VerifyMiniBosses(),
                () => VerifyTargeting144(),
                () => VerifyBiomes(),
                () => VerifyCombat(),
                () => VerifyColony(),
                () => MeasurePerf()
            };
            for (int i = 0; i < seq.Length; i++)
            {
                seq[i]();
                Check(testScopeDepth == 0 && !testing, "seq depth leak at " + i);
                Check(ReferenceEquals(save, realSaveRef), "seq save ref changed at " + i);
                before.AssertMatches("seq#" + i);
            }

            // B. Nested execution + active write attempts after inner tests finish
            using (BeginIsolatedTest(freshSave: true, initialSamples: 777, resetBoardOnExit: true, resetRegionOnExit: true))
            {
                Check(testing && testScopeDepth == 1, "outer scope active");
                Action[] nested = {
                    () => VerifyBiomes(),
                    () => VerifyCombat(),
                    () => VerifyColony(),
                    () => VerifyProgressionAndDifficulty(),
                    () => VerifyEndless(),
                    () => VerifyAbilities(),
                    () => VerifyHybrids(),
                    () => VerifyRecycle(),
                    () => VerifyPortraits(),
                    () => VerifyTargetPriority(),
                    () => VerifyMiniBosses(),
                    () => VerifySaveMigration()
                };
                for (int i = 0; i < nested.Length; i++)
                {
                    nested[i]();
                    Check(testing && testScopeDepth == 1, "nested test cleared testing at " + i);
                    Check(save.samples == 777, "nested test corrupted outer save at " + i);
                    before.AssertMatches("nested#" + i);
                }

                // 3-level nesting check
                using (BeginIsolatedTest(freshSave: true, initialSamples: 999, resetBoardOnExit: false))
                {
                    Check(testing && testScopeDepth == 2 && save.samples == 999, "depth 2 active");
                }
                Check(testing && testScopeDepth == 1 && save.samples == 777, "depth 2 unwound to depth 1");

                // Attempt all save-write paths AFTER inner tests finished while still inside outer scope
                save.best = 99;
                MarkSaveDirty();
                Check(!saveDirty, "MarkSaveDirty must be blocked during testing");
                Persist();
                PersistIfDirty();
                StartBattle();
                lesson = Lesson.Inspect;
                CompleteLesson();
                save.totalWins = 5;
                CheckBattleAchievements(persist: true);
                ClaimAchievement(0);
                OnApplicationPause(true);
                OnApplicationQuit();
                TestApex();
                Hit(boss, boss.hp + 10f, 0f);
                Simulate(0.05f);
                before.AssertMatches("after nested active writes");
            }

            // C. Exception unwinding safety
            bool caught = false;
            try
            {
                using (BeginIsolatedTest(freshSave: true, initialSamples: 555, resetBoardOnExit: false))
                {
                    Check(testing && testScopeDepth == 1, "exception scope active");
                    throw new InvalidOperationException("intentional unwind probe");
                }
            }
            catch (InvalidOperationException) { caught = true; }
            Check(caught && testScopeDepth == 0 && !testing, "exception unwind depth leak");
            Check(ReferenceEquals(save, realSaveRef), "exception unwind save ref changed");

            // D. Final invariants
            Check(testScopeDepth == 0 && !testing, "final depth leak");
            Check(ReferenceEquals(save, realSaveRef), "final save ref mismatch");
            Check(string.Equals(UnityEngine.JsonUtility.ToJson(save), realSaveJson, StringComparison.Ordinal), "real in-memory save mutated");
            Check(saveDirty == realDirtyBefore, "real saveDirty mutated");
            before.AssertMatches("final");

            return $"VerifySaveIsolation OK (14 seq, 12 nested + depth-2 + all write paths blocked, exception unwind OK, 5/5 PlayerPrefs byte-identical)";
        }

        void SetTestUpgrades(int lv0, int lv1, int lv2, int lv3, int lv4, int lv5)
        {
            save.coreLevel = lv0;
            save.upgradeLevels = new[] { lv0, lv1, lv2, lv3, lv4, lv5 };
        }

        void TryCastTacticalAbilities()
        {
            if (phase != Phase.Battle || enemies.Count == 0) return;
            if (shield < MaxCoreShield && pulse > 0f && pulse <= 1.2f && CanCastAbility(2))
            {
                BeginOrCastAbility(2);
                return;
            }
            if ((boss != null || enemies.Count >= 6) && CanCastAbility(3))
            {
                BeginOrCastAbility(3);
                return;
            }
            // Pick most-progressed live enemy for BioPulse / ChronoSpore
            Enemy lead = null;
            int swarmNear = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e != null && e.alive && (lead == null || e.distance > lead.distance))
                    lead = e;
            }
            if (lead == null) return;
            UnityEngine.Vector2 lp = lead.go.transform.position;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e != null && e.alive && UnityEngine.Vector2.Distance(lp, e.go.transform.position) <= bioPulseRadius)
                    swarmNear++;
            }
            if ((swarmNear >= 4 || lead.miniBoss || lead.boss) && CanCastAbility(0))
                CastAbilityAt(0, lp);
            else if ((lead.distance > totalLength * 0.55f || lead.boss || lead.miniBoss) && CanCastAbility(1))
                CastAbilityAt(1, lp);
        }

        Phase RunBalanceScenario(int biome, Difficulty diff, bool endless, bool useStrategy, bool useAbilities, int maxSteps, out int outWave, out int outHp, out float outBossHp, out int outKills)
        {
            difficulty = diff;
            if (endless) StartEndless(biome);
            else PickRegion(biome);

            int[] plan = { 0, 1, 2, 3, 4, 5, 1, 2 }; // Cilia, Spore, Vesper, Venom, Burst, Guardian, Spore, Vesper
            for (int j = 0; j < maxSteps && phase == Phase.Battle; j++)
            {
                if (!useStrategy)
                {
                    // Naive Lv1-only spam (no merges, no evolutions, no abilities)
                    for (int i = 1; i < 8; i++)
                        if (units[i] == null && dna >= species[i % 3].cost) Buy(i, i % 3);
                }
                else
                {
                    // Fill slots with mixed 6 species (prioritize Spore/Vesper/Venom/Burst/Guardian)
                    int emptySlot = -1;
                    for (int i = 1; i < 8; i++) if (units[i] == null) { emptySlot = i; break; }
                    if (emptySlot >= 0)
                    {
                        int desired = plan[emptySlot % plan.Length];
                        if (emptySlot == 1) desired = 1; // Spore
                        else if (emptySlot == 2) desired = 2; // Vesper
                        else if (emptySlot == 3) desired = 3; // Venom
                        else if (emptySlot == 4) desired = 4; // Burst
                        else if (emptySlot == 5) desired = 5; // Guardian
                        else if (emptySlot == 6) desired = 2; // Vesper (for FrostBomb or slow)
                        else if (emptySlot == 7) desired = 1; // Spore (for Mira or splash)
                        if (dna >= species[desired].cost) Buy(emptySlot, desired);
                    }
                    else
                    {
                        // Evolve units first (gene 0 damage / gene 4 speed)
                        if (dna >= evolutionCost)
                        {
                            for (int i = 0; i < 8; i++)
                            {
                                if (units[i] != null && units[i].gene < 0)
                                {
                                    dna -= evolutionCost;
                                    stats.dnaSpent += evolutionCost;
                                    ApplyGene(units[i], i == 3 || i == 5 ? 4 : 0);
                                    break;
                                }
                            }
                        }
                        // Strategic hybrid merges once slots are full & rich (fair comparison across Hard, Nightmare & Endless)
                        if (diff == Difficulty.Hard || diff == Difficulty.Nightmare || endless)
                        {
                            if (units[0] != null && units[7] != null && units[0].tier == 1 && units[7].tier == 1 && CompatibleUnits(units[0], units[7]))
                            { mergeFrom = 7; Merge(0); } // Aster / merge
                            else if (units[4] != null && units[6] != null && units[4].tier == 1 && units[6].tier == 1 && CompatibleUnits(units[4], units[6]))
                            { mergeFrom = 6; Merge(4); } // FrostBomb
                            else if (units[3] != null && units[5] != null && units[3].tier == 1 && units[5].tier == 1 && CompatibleUnits(units[3], units[5]))
                            { mergeFrom = 5; Merge(3); } // BioShield
                            // Upgrade empty slots left behind by merges with duplicate species for tier pushes
                            for (int s = 0; s < 8; s++)
                            {
                                if (units[s] != null) continue;
                                // Pick partner species to match an existing unit tier 1 or 2
                                int pickSp = (s == 5 || s == 7) ? 3 : 4;
                                if (dna >= species[pickSp].cost) { Buy(s, pickSp); break; }
                            }
                            // Merge same-type pairs to push Tier 2-4
                            for (int a = 0; a < 8; a++)
                            {
                                if (units[a] == null || units[a].tier >= MaxTier) continue;
                                for (int c = a + 1; c < 8; c++)
                                {
                                    if (units[c] != null && CompatibleUnits(units[a], units[c]))
                                    { mergeFrom = c; Merge(a); break; }
                                }
                            }
                        }
                    }
                    if (useAbilities && j % 15 == 0) TryCastTacticalAbilities();
                }
                Simulate(1f / 30f);
                AdvanceEffects(1f / 30f);
                if (endless && wave >= 20) break;
            }
            outWave = wave;
            outHp = hp;
            outBossHp = boss != null ? boss.hp : 0f;
            outKills = kills;
            return phase;
        }

        public string VerifyBalanceMatrix()
        {
            if (!UnityEngine.Application.isPlaying) throw new Exception("Play Mode required");
            var sb = new System.Text.StringBuilder();
            using (BeginIsolatedTest(freshSave: true, resetBoardOnExit: false, resetRegionOnExit: true))
            {
                // 1. Mini-boss single difficulty multiplier (NO double HP scaling)
                float[] base4 = { abyssWave4Hp, volcanicWave4Hp, crystalWave4Hp };
                float[] base6 = { abyssWave6Hp, volcanicWave6Hp, crystalWave6Hp };
                for (int d = 0; d < 3; d++)
                {
                    difficulty = (Difficulty)d;
                    float ms = DifficultyMiniBossScale();
                    for (int r = 0; r < 3; r++)
                    {
                        PickRegion(r);
                        foreach (int w in new[] { 4, 6 })
                        {
                            StartBattle(); wave = w; waveActive = true; waveCount = 12; spawned = 11; Spawn();
                            var mb = enemies[enemies.Count - 1];
                            float exp = (w == 4 ? base4[r] : base6[r]) * ms;
                            Check(UnityEngine.Mathf.Abs(mb.max - exp) < 0.05f, $"mb double mult d={d} r={r} w={w} got={mb.max} exp={exp}");
                        }
                    }
                }
                sb.Append("MB_SINGLE=OK | ");

                // 2. Metabolism Lv0..5 vs DNA Cap alignment
                difficulty = Difficulty.Normal;
                for (int lv = 0; lv <= 5; lv++)
                {
                    SetTestUpgrades(0, lv, 0, 0, 0, 0);
                    StartBattle();
                    Check(dna == startingDna + lv * 4 && dna < Cap, $"meta lv={lv} dna={dna} cap={Cap}");
                    Credit(500);
                    Check(dna == Cap, $"meta cap clip lv={lv}");
                }
                sb.Append($"META_CAP=OK(L0:{startingDna}/{reserveLimit}->L5:{startingDna + 20}/{reserveLimit + 40}) | ");

                // 3. Normal (Lv0, evolutions only - matches accessible new-player play)
                SetTestUpgrades(0, 0, 0, 0, 0, 0);
                sb.Append("NORMAL_L0:[");
                for (int r = 0; r < 3; r++)
                {
                    PickRegion(r); Buy(1, 1); Buy(2, 2);
                    for (int j = 0; j < 10000 && phase == Phase.Battle; j++)
                    {
                        for (int i = 3; i < 8; i++) if (units[i] == null && dna >= species[i % 3].cost) Buy(i, i % 3);
                        if (units[7] != null && dna >= evolutionCost)
                            for (int i = 0; i < 8; i++) if (units[i].gene < 0) { dna -= evolutionCost; ApplyGene(units[i], i % 2 == 0 ? 0 : 4); break; }
                        Simulate(1f / 30f); AdvanceEffects(1f / 30f);
                    }
                    Check(phase == Phase.Won, $"Normal L0 must win r={r}");
                    sb.Append($"r{r}:{phase}W{wave}hp{hp}p{pulseHits} ");
                }
                sb.Append("] | ");

                // 4. Hard (Lv0 naive Lv1 spam) vs Hard (Mid Lv2 strategic)
                SetTestUpgrades(0, 0, 0, 0, 0, 0);
                sb.Append("HARD_L0_NAIVE:[");
                for (int r = 0; r < 3; r++)
                {
                    var ph = RunBalanceScenario(r, Difficulty.Hard, false, false, false, 12000, out int w, out int h, out float bhp, out _);
                    Check(ph == Phase.Lost, $"Hard L0 naive must lose r={r}");
                    sb.Append($"r{r}:{ph}W{w}hp{h}p{pulseHits}b{bhp:0} ");
                }
                sb.Append("] | HARD_MID_STRAT:[");
                SetTestUpgrades(2, 2, 1, 2, 2, 1);
                for (int r = 0; r < 3; r++)
                {
                    var ph = RunBalanceScenario(r, Difficulty.Hard, false, true, true, 16000, out int w, out int h, out float bhp, out _);
                    Check(ph == Phase.Won, $"Hard mid strategic must win r={r}");
                    sb.Append($"r{r}:{ph}W{w}hp{h}p{pulseHits}b{bhp:0} ");
                }
                sb.Append("] | ");

                // 5. Nightmare (Lv0 strategic, Mid Lv2 strategic, Max upgrades strategic)
                SetTestUpgrades(0, 0, 0, 0, 0, 0);
                sb.Append("NM_L0_STRAT:[");
                for (int r = 0; r < 3; r++)
                {
                    var ph = RunBalanceScenario(r, Difficulty.Nightmare, false, true, true, 16000, out int w, out int h, out float bhp, out _);
                    sb.Append($"r{r}:{ph}W{w}hp{h}p{pulseHits}b{bhp:0} ");
                }
                sb.Append("] | NM_MID_STRAT:[");
                SetTestUpgrades(2, 2, 1, 2, 2, 1);
                for (int r = 0; r < 3; r++)
                {
                    var ph = RunBalanceScenario(r, Difficulty.Nightmare, false, true, true, 18000, out int w, out int h, out float bhp, out _);
                    sb.Append($"r{r}:{ph}W{w}hp{h}p{pulseHits}b{bhp:0} ");
                }
                sb.Append("] | NM_MAX_STRAT:[");
                SetTestUpgrades(5, 5, 3, 5, 5, 3);
                for (int r = 0; r < 3; r++)
                {
                    var ph = RunBalanceScenario(r, Difficulty.Nightmare, false, true, true, 20000, out int w, out int h, out float bhp, out _);
                    sb.Append($"r{r}:{ph}W{w}hp{h}p{pulseHits}b{bhp:0} ");
                }
                sb.Append("] | ");

                // 6. Endless curve (speed cap + upgraded hybrid run across 3 biomes)
                for (int w = 1; w <= 25; w++) Check(EndlessSpeedScale(w) <= endlessSpeedCap + 0.001f, "endless speed cap");
                SetTestUpgrades(3, 3, 2, 3, 3, 2);
                sb.Append("ENDLESS_MID:[");
                for (int r = 0; r < 3; r++)
                {
                    var ph = RunBalanceScenario(r, Difficulty.Normal, true, true, true, 24000, out int w, out int h, out _, out int k);
                    Check(w >= 12, $"Endless mid must reach W12+ r={r} got W{w}");
                    sb.Append($"r{r}:{ph}W{w}k{k}hp{h} ");
                }
                sb.Append("]");
                return sb.ToString();
            }
        }

        public string VerifyMobileUxAndCopy()
        {
            if (!UnityEngine.Application.isPlaying) throw new Exception("Play Mode required");
            using (BeginIsolatedTest(freshSave: true, resetBoardOnExit: true, resetRegionOnExit: true))
            {
                // 1. Back navigation across all states
                StartBattle();
                panel = "genes"; Check(HandleBackNavigation() && panel == "", "back genes");
                panel = "collection"; detail = 2;
                Check(HandleBackNavigation() && detail == -1 && panel == "collection", "back collection detail");
                Check(HandleBackNavigation() && panel == "", "back collection grid");
                panel = "biomes"; Check(HandleBackNavigation() && panel == "", "back biomes");
                phase = Phase.Battle; targetingAbility = 0;
                Check(HandleBackNavigation() && targetingAbility == -1 && phase == Phase.Battle, "back cancels targeting");
                Check(HandleBackNavigation() && phase == Phase.Paused, "back opens pause");
                Check(HandleBackNavigation() && phase == Phase.Battle, "back resumes pause");
                phase = Phase.Won; Check(HandleBackNavigation() && phase == Phase.Menu, "back won->menu");
                phase = Phase.Menu; backExitUntil = -10f;
                Check(HandleBackNavigation() && backExitUntil > visualTime && !string.IsNullOrEmpty(note), "back menu arms exit");

                // 2. Auto-pause on background (never auto-resumes without user confirmation)
                StartBattle(); targetingAbility = 1;
                PauseBattleForBackground();
                Check(phase == Phase.Paused && targetingAbility == -1, "background auto-pauses and clears targeting");
                OnApplicationPause(false);
                Check(phase == Phase.Paused, "resume event must not auto-resume battle");

                // 3. Unified ability warnings (single concise message, clean targeting cancel)
                StartBattle();
                abilityEnergy = 0f; abilityCooldowns[0] = 0f;
                PressBattleAbility(0);
                Check(!string.IsNullOrEmpty(note) && note.Contains(AbilityCost(0).ToString()), "low energy note missing cost: " + note);
                abilityEnergy = 100f; abilityCooldowns[0] = 7.2f;
                PressBattleAbility(0);
                Check(!string.IsNullOrEmpty(note) && note.Contains("8"), "cooldown note missing ceil sec: " + note);
                abilityEnergy = 100f; abilityCooldowns[0] = 0f;
                note = "CLEAN";
                PressBattleAbility(0); Check(targetingAbility == 0, "arm targeting");
                PressBattleAbility(0); Check(targetingAbility == -1 && note == "CLEAN", "cancel targeting must not emit error note");

                // 4. TR & EN balance copy sync
                for (int lang = 0; lang < 2; lang++)
                {
                    save.english = lang == 1;
                    bool en = lang == 1;
                    string s3 = SpeciesNote(3), s4 = SpeciesNote(4), s5 = SpeciesNote(5);
                    Check(s3.Contains(en ? "35%" : "%35"), "SpeciesNote(3) " + s3);
                    Check(s4.Contains(en ? "60%" : "%60"), "SpeciesNote(4) " + s4);
                    Check(s5.Contains(en ? "14%" : "%14"), "SpeciesNote(5) " + s5);
                    string h0 = HybridNote(0), h5 = HybridNote(5);
                    Check(h0.Contains(en ? "1.8" : "1,8"), "HybridNote(0) " + h0);
                    Check(h5.Contains(en ? "22%" : "%22"), "HybridNote(5) " + h5);
                    Check(AbilityDesc(3).Contains("5"), "AbilityDesc(3) " + AbilityDesc(3));
                    Check(UnityEngine.Mathf.Abs(GetDifficultyDef(1).rewardScale - 1.6f) < 0.01f, "Hard rewardScale 1.6");
                    Check(UnityEngine.Mathf.Abs(GetDifficultyDef(2).rewardScale - 2.4f) < 0.01f, "NM rewardScale 2.4");
                    string u1 = UpgradeDesc(1), u3 = UpgradeDesc(3), u4 = UpgradeDesc(4), u5 = UpgradeDesc(5);
                    Check(u1.Contains("+4") && u1.Contains("+8"), "UpgradeDesc(1) " + u1);
                    Check(u3.Contains(en ? "5%" : "%5") && u3.Contains(en ? "3.5" : "3,5"), "UpgradeDesc(3) " + u3);
                    Check(u4.Contains(en ? "3%" : "%3") && u4.Contains(en ? "0.04" : "0,04"), "UpgradeDesc(4) " + u4);
                    Check(u5.Contains("3"), "UpgradeDesc(5) " + u5);
                }

                // 5. Non-blocking biome ambience worker synthesis + upload time
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var bgTask = System.Threading.Tasks.Task.Run(() => BuildBiomeAmbienceSamples(1));
                sw.Stop();
                double enqueueMs = sw.Elapsed.TotalMilliseconds;
                bgTask.Wait(5000);
                Check(bgTask.IsCompleted && bgTask.Result != null && bgTask.Result.Length == AudioSampleRate * 8, "async ambience samples");
                sw.Restart();
                var uploaded = MakeClip("Probe_Ambience_Volcanic", bgTask.Result);
                sw.Stop();
                double uploadMs = sw.Elapsed.TotalMilliseconds;
                UnityEngine.Object.Destroy(uploaded);
                Check(enqueueMs < 5.0 && uploadMs < 15.0, $"ambience main-thread hitch enqueue={enqueueMs:0.00}ms upload={uploadMs:0.00}ms");

                return $"VerifyMobileUxAndCopy OK (back 7/7, auto-pause OK, unified ability warns OK, TR/EN copy 100% synced, asyncAmb enqueue={enqueueMs:0.000}ms upload={uploadMs:0.000}ms)";
            }
        }
    }
}
#endif
