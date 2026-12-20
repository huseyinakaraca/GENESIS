using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        enum Strain { Normal, Swift, Armored, Heavy, Swarm, Apex }
        enum Lesson { None, Place, Inspect }
        const int MaxTier=5;
        static readonly string[] tierLabels={"","1","2","3","4","5"};
        static readonly float[] power={0,1,1.85f,3.35f,5.9f,10.4f};
        static readonly Color[] hues={Color.white,Color.white,new Color(.5f,1,.96f),new Color(.88f,.58f,1),new Color(.55f,1,.38f),new Color(1,.76f,.23f)};
        [Header("Battle tuning")]
        [SerializeField,Min(40)] int reserveLimit=100;
        [SerializeField,Min(1)] float apexHealth=500;
        [SerializeField,Min(2)] float pulsePeriod=3.8f;
        [SerializeField] float[] biomeBossHpScales={1.00f,1.08f,1.16f};
        float BiomeBossHpScale(int r)=>biomeBossHpScales!=null && r>=0 && r<biomeBossHpScales.Length?Mathf.Max(0.1f,biomeBossHpScales[r]):1f;
        bool bossKilled;
        float pulse;
        int pulseHits;
        LineRenderer reach;
        Lesson lesson;
        const string TutorialKey="genesis.lesson.defense";
        int Cap=>Mathf.Max(reserveLimit+MetabolismCapBonus(),startingDna+StartingDnaBonus());
        void Credit(int value){
            earned+=value;
            stats.dnaEarned+=value;
            dna=Mathf.Min(Cap,dna+value);
        }
        int Reward(Enemy e){
            if(e.miniBoss)return dnaPerKill+6;
            switch(e.kind){
                case Strain.Swarm:return 1;
                case Strain.Heavy:return dnaPerKill+1;
                case Strain.Armored:return dnaPerKill;
                case Strain.Apex:return 0;
                default:return Mathf.Max(1,dnaPerKill-1);
            }
        }
        static int Hybrid(Unit u)=>UnitHybridId(u);
        static bool Compatible(Unit a, Unit b)=>CompatibleUnits(a,b);
        float Radius(Unit u)=>species[u.type].range+(region==2?.4f:0)+.11f*(u.tier-1)+AdaptationRangeBonus();
        float Strike(Unit u){
            float damage=species[u.type].damage*power[u.tier];
            if(u.second>=0)damage+=species[u.second].damage*.35f*power[u.tier]/power[2];
            if(u.gene==0)damage*=1.45f;
            if(u.gene==5 && Partner(u)!=null)damage*=1.6f;
            return region==1 && u.type==1?damage*1.25f:damage;
        }
        float Interval(Unit u)=>species[u.type].interval*(Hybrid(u)==1?.79f:1)/(1+.12f*(u.tier-1));
        void Decorate(Unit u){
            u.crown.gameObject.SetActive(u.tier>1);
            if(u.tier==1)return;
            u.crown.sprite=u.tier==2?membrane:u.tier==3?cells[1]:u.tier==4?cells[2]:heart;
            u.crown.color=hues[u.tier];
            u.crown.transform.localScale=Vector3.one*(u.tier==5?1.81f:1.26f);
        }
        void PrepareRange(){
            var go=new GameObject("Targeting radius");go.transform.SetParent(world.transform,false);
            reach=go.AddComponent<LineRenderer>();ConfigureLine(reach,.027f,new Color(.45f,1,.82f,.78f),-5);
            reach.useWorldSpace=false;reach.loop=true;reach.positionCount=80;
            for(int i=0;i<80;i++){float a=i*Mathf.PI/40;reach.SetPosition(i,new Vector3(Mathf.Cos(a),Mathf.Sin(a),0));}
            go.SetActive(false);
        }
        string Inspect(Unit u){
            string name=u.second<0?SpeciesTitle(u):HybridName(UnitHybridId(u));
            return name+" · "+L("Sv. ","Lv. ")+u.tier+"   "+L("Hasar ","Hit ")+Strike(u).ToString("0.#")+
                "   "+L("Menzil ","Range ")+Radius(u).ToString("0.##")+"   "+(u.gene<0?L("Evrimsiz","Base"):Gene(u.gene));
        }
        void CompleteLesson(){
            lesson=Lesson.None;
            if(!testing){PlayerPrefs.SetInt(TutorialKey,1);PlayerPrefs.Save();}
            uiDirty=true;
        }
        Strain ChooseStrain(){
            if(wave==TotalWaves && spawned==waveCount-1)return Strain.Apex;
            int shift=endlessMode?0:DifficultyEliteStrainShift();
            if(shift>=2 && wave>=5){
                if(spawned%5==4)return Strain.Heavy;
                if(spawned%3==2)return Strain.Armored;
            }
            if(shift==0 && wave>=3 && spawned%8<3)return Strain.Swarm;
            if(wave>=Mathf.Max(2,5-shift) && spawned%6==5)return Strain.Heavy;
            if(wave>=Mathf.Max(2,4-shift) && spawned%4==3)return Strain.Armored;
            if(shift>0 && wave>=Mathf.Max(2,3-shift) && spawned%8<3)return Strain.Swarm;
            if(wave>=2 && spawned%3==1)return Strain.Swift;
            return Strain.Normal;
        }
        void ConfigureEnemy(Enemy e){
            e.kind=ChooseStrain();e.boss=e.kind==Strain.Apex;
            int speedWave=endlessMode?Mathf.Min(wave,endlessBaseSpeedWaveCap):wave;
            e.max=18+wave*7;e.speed=1.18f+.072f*speedWave;e.size=.86f;e.tint=Color.white;
            e.shell.gameObject.SetActive(e.boss || e.kind==Strain.Armored);
            switch(e.kind){
                case Strain.Swift:
                    e.max*=.71f;e.speed*=1.52f;e.size=.7f;e.tint=new Color(1,.93f,.31f);break;
                case Strain.Swarm:
                    e.max*=.49f;e.size=.55f;e.tint=new Color(1,.56f,.84f);break;
                case Strain.Armored:
                    e.speed*=.87f;e.shell.sprite=membrane;e.shell.color=new Color(.6f,.85f,1);e.shell.transform.localScale=Vector3.one*1.14f;break;
                case Strain.Heavy:
                    e.max*=2.15f;e.speed*=.7f;e.size=1.14f;e.tint=new Color(.87f,.55f,1);break;
                case Strain.Apex:
                    e.speed=.98f;e.max=apexHealth;pulse=pulsePeriod*DifficultyShockPeriodScale();
                    e.shell.sprite=cells[1];e.shell.color=new Color(1,.52f,.73f);e.shell.transform.localScale=Vector3.one*1.38f;break;
            }
            e.hp=e.max;
        }
        void BossAttack(Enemy e,float dt){
            float before=pulse;pulse-=dt;
            if(before>1 && pulse<=1)Notify(L("Şok dalgası geliyor","Shockwave incoming"));
            e.shell.transform.localRotation=Quaternion.Euler(0,0,e.distance*55);
            e.shell.color=pulse<=1?gold:new Color(1,.52f,.73f);
            if(pulse>0)return;
            pulse=pulsePeriod*DifficultyShockPeriodScale();pulseHits++;
            bool absorbed=false;
            if(shield>0){shield--;absorbed=true;PlaySfx(SfxEvent.ShieldBreak);}else{hp=Mathf.Max(0,hp-2);stats.tookCoreDamage=true;}
            hurtAt=visualTime;
            PlayBossShockVfx(e.go.transform.position,core.transform.position);PlayCoreDamageVfx(absorbed);UpdateHUD();
        }
    }
}


