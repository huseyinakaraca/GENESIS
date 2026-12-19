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
    }
}
#endif
