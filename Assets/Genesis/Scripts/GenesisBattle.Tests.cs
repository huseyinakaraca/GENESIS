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
            var original=save;testing=true;save=new SaveData{sound=false};
            string result="";
            try{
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
            }finally{save=original;StartBattle();testing=false;phase=Phase.Menu;panel="";uiDirty=true;}
        }

        public string VerifySaveMigration()
        {
            // Legacy v0 save without version or expansion fields
            var v0 = LoadAndMigrateJson("{\"hybrids\":5,\"muteMusic\":true,\"haptic\":true,\"english\":true,\"samples\":42,\"best\":7,\"coreLevel\":3,\"sound\":false}", out bool m0);
            Check(m0 && v0.version == CurrentSaveVersion, "v0 migrate flag/version");
            Check(v0.hybrids == 5 && v0.muteMusic && v0.haptic && v0.english && v0.samples == 42 && v0.best == 7 && v0.coreLevel == 3 && !v0.sound, "v0 fields preserved");
            Check(v0.unlockedSpeciesMask == StarterSpeciesMask && v0.extraHybridIds != null, "v0 expansion defaults");

            // Already v1 save (round-trip preserves expansion fields without re-migrating)
            string v1Json = UnityEngine.JsonUtility.ToJson(new SaveData { version = CurrentSaveVersion, hybrids = 7, samples = 88, best = 8, coreLevel = 5, sound = true, unlockedSpeciesMask = 0x3F, extraHybridIds = new[] { "BioShield" } });
            var v1 = LoadAndMigrateJson(v1Json, out bool m1);
            Check(!m1 && v1.version == CurrentSaveVersion && v1.unlockedSpeciesMask == 0x3F && v1.extraHybridIds.Length == 1 && v1.extraHybridIds[0] == "BioShield", "v1 round-trip");

            // Empty / malformed saves
            var empty = LoadAndMigrateJson("", out _);
            var brace = LoadAndMigrateJson("{}", out _);
            var bad = LoadAndMigrateJson("{corrupt", out _);
            Check(empty.version == CurrentSaveVersion && empty.sound && empty.samples == 0 && empty.coreLevel == 0, "empty defaults");
            Check(brace.version == CurrentSaveVersion && brace.sound && brace.unlockedSpeciesMask == StarterSpeciesMask, "brace defaults");
            Check(bad.version == CurrentSaveVersion && bad.sound && bad.samples == 0, "corrupt defaults");

            // Out-of-range clamp
            var clamped = LoadAndMigrateJson("{\"version\":0,\"hybrids\":255,\"samples\":-10,\"best\":-3,\"coreLevel\":99}", out _);
            Check(clamped.hybrids == 7 && clamped.samples == 0 && clamped.best == 0 && clamped.coreLevel == 5, "clamped ranges");
            return "VerifySaveMigration OK (v0->v1, v1 round-trip, empty/corrupt, clamp)";
        }

        public string VerifyPortraits()
        {
            Check(visuals != null, "visuals catalog missing");
            string[] prefixes = { "Tower_Tesla_Lv", "Tower_Spore_Lv", "Tower_Frost_Lv" };
            var u = new Unit();
            for (int type = 0; type < 3; type++)
            {
                for (int lv = 1; lv <= MaxTier; lv++)
                {
                    u.type = type; u.second = -1; u.tier = lv;
                    var sp = UnitVisualSprite(u);
                    Check(sp != null && sp.name == prefixes[type] + lv, "tier portrait mismatch: " + prefixes[type] + lv + " got " + (sp ? sp.name : "null"));
                }
            }
            // Hybrid portraits (0=Mira/ToxicBloom, 1=Lumen/CryoStorm, 2=Aster/PlasmaCore)
            int[,] pairs = { { 1, 2 }, { 0, 2 }, { 0, 1 } };
            string[] expectedHybrids = { "Hybrid_ToxicBloom", "Hybrid_CryoStorm", "Hybrid_PlasmaCore" };
            for (int h = 0; h < 3; h++)
            {
                u.type = pairs[h, 0]; u.second = pairs[h, 1]; u.tier = 2;
                var sp = UnitVisualSprite(u);
                Check(sp != null && sp.name == expectedHybrids[h], "hybrid portrait mismatch: " + expectedHybrids[h] + " got " + (sp ? sp.name : "null"));
            }
            // Verify buy card portraits stay Lv1 even during battle
            var original = save; testing = true;
            try
            {
                StartBattle();
                units[0].tier = 5;
                panel = ""; phase = Phase.Battle; RefreshUI();
                for (int i = 0; i < 3; i++)
                    Check(portraits[i] && portraits[i].sprite && portraits[i].sprite.name == prefixes[i] + "1", "buy card must stay Lv1 for " + i);
                return "VerifyPortraits OK (15 pure Lv1-5, 3 hybrids, 3 Lv1 buy cards)";
            }
            finally { save = original; testing = false; phase = Phase.Menu; panel = ""; uiDirty = true; }
        }
    }
}
#endif
