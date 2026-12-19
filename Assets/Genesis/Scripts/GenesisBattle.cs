using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace Genesis
{
    public sealed partial class GenesisBattle : MonoBehaviour
    {
        const int CurrentSaveVersion = 1;
        const int StarterSpeciesMask = 0x3F;
        [Serializable] public class SaveData
        {
            public int version;
            public int hybrids;
            public bool muteMusic, haptic;
            public bool english;
            public int samples;
            public int best;
            public int coreLevel;
            public bool sound = true;
            // Reserved for future species/hybrid expansion without breaking legacy saves
            public int unlockedSpeciesMask;
            public string[] extraHybridIds;
        }
        static SaveData LoadAndMigrateJson(string raw, out bool migrated)
        {
            SaveData data = null;
            if (!string.IsNullOrEmpty(raw))
            {
                try { data = JsonUtility.FromJson<SaveData>(raw); }
                catch { data = null; }
            }
            if (data == null)
            {
                migrated = !string.IsNullOrEmpty(raw);
                return new SaveData
                {
                    version = CurrentSaveVersion,
                    sound = true,
                    unlockedSpeciesMask = StarterSpeciesMask,
                    extraHybridIds = Array.Empty<string>()
                };
            }
            migrated = data.version < CurrentSaveVersion;
            data.samples = Mathf.Max(0, data.samples);
            data.best = Mathf.Max(0, data.best);
            data.coreLevel = Mathf.Clamp(data.coreLevel, 0, 5);
            data.hybrids &= HybridMaskAll;
            if (data.unlockedSpeciesMask == 0) { data.unlockedSpeciesMask = StarterSpeciesMask; migrated = true; }
            if (data.extraHybridIds == null) { data.extraHybridIds = Array.Empty<string>(); migrated = true; }
            data.version = CurrentSaveVersion;
            return data;
        }
        public GenesisSpecies[] species;
        SaveData save;
        enum Phase { Menu, Battle, Won, Lost, Paused }
        Phase phase;
        [Header("Colony balance")]
        [SerializeField, Min(1)] int TotalWaves = 8;
        [SerializeField, Min(0)] int startingDna=65;
        [SerializeField, Min(1)] int coreHealth=20;
        [SerializeField, Min(0)] int evolutionCost=25;
        [SerializeField, Min(.1f)] float spawnPeriod=.8f;
        [SerializeField, Min(0)] int dnaPerKill=4;
        [SerializeField, Min(0)] int waveIncome=12;
        [SerializeField, Min(.1f)] float waveBreak=5;
        [SerializeField, Min(0)] float firstWaveDelay=2;
        Vector2[] Route = {
            new Vector2(0,5.45f), new Vector2(-1.25f,4.35f), new Vector2(-1.3f,2.9f),
            new Vector2(.9f,1.65f), new Vector2(1.25f,.15f), new Vector2(-.9f,-1.2f),
            new Vector2(-.65f,-2.45f), new Vector2(0,-3.65f) };
        readonly Vector2[] Slots = {
            new Vector2(-3.05f,3.55f), new Vector2(2.65f,3.35f),
            new Vector2(-3.05f,1.1f), new Vector2(3.05f,1.05f),
            new Vector2(-3.05f,-1.35f), new Vector2(3.05f,-1.4f),
            new Vector2(-2.2f,-3.3f), new Vector2(2.2f,-3.3f) };
        class Unit { public SpriteRenderer crown; public int gene=-1; public GameObject organ; public float bloom=1,kick; public int type, second = -1, tier = 1; public float cooldown; public GameObject go; public SpriteRenderer art; }
        class Enemy { public Strain kind; public SpriteRenderer shell; public Color tint; public float size; public GameObject go; public SpriteRenderer art; public float hp, max, speed, distance, slowTime; public float poison,flash; public Transform bar; public bool boss; public bool alive; public bool miniBoss; public int miniVariant, miniUses; public float miniTimer, miniWarn, miniActive, miniShield, miniShieldMax; }
        class Effect { public float bend, spin, startScale, endScale, delay; public bool additive; public GameObject go; public SpriteRenderer art; public Vector2 from, to; public float time, duration; public bool shot; }
        Unit[] units, residents;
        readonly List<Enemy> enemies = new List<Enemy>();
        readonly Stack<Enemy> pool = new Stack<Enemy>();
        readonly List<Effect> effects = new List<Effect>();
        Sprite[] cells;
        Sprite glow, backdrop;
        Camera cam;
        GameObject world, core, selectionHalo;
        SpriteRenderer coreArt;
        AudioSource audioSource, ambience;
        AudioClip ping;
        int dna, hp, wave, spawned, waveCount, selected = -1, mergeFrom = -1, earned;
        float spawnTimer, nextWaveTimer, visualTime;
        bool waveActive, fast;
        float[] lengths;
        Vector2[] path;
        
        float totalLength;
        float saveTimer;
        bool uiDirty;

        string L(string tr, string en) => save.english ? en : tr;
        void Awake()
        {
            string rawSave = PlayerPrefs.GetString("genesis.save", "");
            save = LoadAndMigrateJson(rawSave, out bool saveMigrated);
            if (saveMigrated && !string.IsNullOrEmpty(rawSave)) Persist();
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            cam = Camera.main;
            if (!cam) { var c = new GameObject("Main Camera"); c.tag = "MainCamera"; cam = c.AddComponent<Camera>(); }
            cam.allowHDR=false;cam.allowMSAA=false;cam.orthographic = true; cam.orthographicSize = 8; cam.transform.position = new Vector3(0,0,-10); cam.transform.rotation=Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.012f,.025f,.06f);
            FitScreen();
            ApplyVisualCatalog();
            cells = new Sprite[4];
            if (!HasCompleteCatalogCells())
            {
                var tex = Resources.Load<Texture2D>("Genesis/Tissue");
                if (tex)
                {
                    int w = tex.width / 2, h = tex.height / 2;
                    for (int i=0;i<4;i++) cells[i] = Sprite.Create(tex, new Rect((i%2)*w, (1-i/2)*h,w,h),new Vector2(.5f,.5f),w);
                }
            }
            if (abyssBackground)
            {
                backdrop = abyssBackground;
            }
            else
            {
                var bg = Resources.Load<Texture2D>("Genesis/Abyss");
                if (bg) backdrop = Sprite.Create(bg,new Rect(0,0,bg.width,bg.height),new Vector2(.5f,.5f),bg.height/16f);
            }
            var g = new Texture2D(128,128,TextureFormat.RGBA32,false);
            var pixels = new Color32[128*128];
            for(int y=0;y<128;y++) for(int x=0;x<128;x++)
            {
                float d = Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f))/63.5f;
                byte a = (byte)(255*Mathf.Pow(Mathf.Clamp01(1-d),2.1f));
                pixels[y*128+x] = new Color32(255,255,255,a);
            }
            g.SetPixels32(pixels); g.Apply(); g.wrapMode = TextureWrapMode.Clamp;
            glow = Sprite.Create(g,new Rect(0,0,128,128),new Vector2(.5f,.5f),128);
            units=new Unit[Slots.Length]; residents=new Unit[Slots.Length];
            if(battleView && battleView.sockets.Length==Slots.Length)
                for(int i=0;i<Slots.Length;i++)Slots[i]=battleView.sockets[i].anchoredPosition/120f;
            if(battleView && battleView.channel && battleView.channel.Route.Length>=2)
                Route=(Vector2[])battleView.channel.Route.Clone();
            if(battleView && battleView.nucleus)Route[Route.Length-1]=battleView.nucleus.rectTransform.anchoredPosition/120;
            originalBoard=battleView;ApplyVisualCatalog();OverrideArt();BuildPath();
            LoadSkin(); world = new GameObject("Abyss ecosystem");
            var bgGo = Art("Pelagic membrane",backdrop,Vector2.zero,-5,null);
            if(backdrop) bgGo.transform.localScale = Vector3.one * Mathf.Max(1, 9f / backdrop.bounds.size.x);
            drift=bgGo.transform; drift.localScale*=1.08f; DrawRoute();ShapeCurrent();
            for(int i=0;i<Slots.Length;i++)
            {
                var cell=Art("Guardian "+(i+1),cells[0],Slots[i],1,world.transform);
                residents[i]=new Unit{go=cell,art=cell.GetComponent<SpriteRenderer>()};var crown=Art("Tier membrane",membrane,Vector2.zero,0,cell.transform);
                crown.transform.localPosition=Vector3.zero;residents[i].crown=crown.GetComponent<SpriteRenderer>();
                cell.SetActive(false);
                var halo=Art("Colony niche",glow,Slots[i],-2,world.transform);
                niches[i]=halo.transform;halo.transform.localScale=Vector3.one*1.65f; halo.GetComponent<SpriteRenderer>().color=new Color(.12f,.85f,.79f,.32f);
                var ring=Art("Binding membrane",membrane,Slots[i],-1,world.transform);rims[i]=ring.transform;ring.transform.localScale=Vector3.one*1.62f;ring.GetComponent<SpriteRenderer>().color=new Color(.55f,.92f,1,.68f);
            }
            var coreTex=battleView && battleView.nucleus ? null : Resources.Load<Texture2D>("Genesis/Nucleus");
            var coreSprite=coreTex?Sprite.Create(coreTex,new Rect(0,0,coreTex.width,coreTex.height),new Vector2(.5f,.5f),coreTex.width):cells[1];
            if(battleView && battleView.nucleus && battleView.nucleus.sprite)coreSprite=battleView.nucleus.sprite;
            heart=coreSprite; core=Art("Life nucleus",coreSprite,Route[Route.Length-1],2,world.transform);
            coreArt=core.GetComponent<SpriteRenderer>(); core.transform.localScale=Vector3.one*1.95f;
            var cg=Art("Nucleus radiance",glow,Route[Route.Length-1],-1,world.transform);
            aura=cg.transform; cg.transform.localScale=Vector3.one*3.5f; cg.GetComponent<SpriteRenderer>().color=new Color(1,.66f,.2f,.8f);
            selectionHalo=Art("Selected niche",glow,Vector2.zero,-1,world.transform);
            selectionHalo.GetComponent<SpriteRenderer>().color=new Color(.25f,1,.8f,.85f);
            selectionHalo.SetActive(false);
            audioSource=gameObject.AddComponent<AudioSource>(); audioSource.playOnAwake=false;
            var samples=new float[2205];
            for(int i=0;i<samples.Length;i++) { float t=i/22050f; samples[i]=Mathf.Sin(2*Mathf.PI*(640*t+900*t*t))*Mathf.Exp(-t*42)*.18f; }
            ping=AudioClip.Create("Nucleus chime",samples.Length,1,22050,false); ping.SetData(samples,0);
            BuildAmbience();MakeSounds();
            BuildPlankton();BuildAtmosphere();
            for(int j=0;j<40;j++)Rent(Vector2.zero,Color.clear,0,false,.01f); for(int i=0;i<14;i++){var e=CreateEnemy();e.go.SetActive(false);pool.Push(e);}
            EnsureEventSystem(); PrepareRange();PrepareEnhancedRange();BuildUI(); WarmViews(); phase=Phase.Menu; RefreshUI(); uiDirty=false;
        }
        int sw,sh; Rect safe;
        void FitScreen()
        {
            if(sw==Screen.width && sh==Screen.height && safe==Screen.safeArea)return;
            sw=Screen.width;sh=Screen.height;safe=Screen.safeArea;
            cam.pixelRect=Viewport(safe.width>0?safe:new Rect(0,0,sw,sh)); ResizeUI();
        }
        static Rect Viewport(Rect area){
            float scale=Mathf.Min(area.width/1080,area.height/1920);
            return new Rect(area.center.x-scale*540,area.center.y-scale*960,scale*1080,scale*1920);
        }
        GameObject Art(string name, Sprite sprite, Vector2 p, float z, Transform parent)
        {
            var go=new GameObject(name); go.transform.SetParent(parent,false);
            go.transform.position=new Vector3(p.x,p.y,z);
            var r=go.AddComponent<SpriteRenderer>(); r.sprite=sprite; r.sortingOrder=(int)(z*10); return go;
        }
        static Material lineMat;
        void ConfigureLine(LineRenderer lr,float width,Color color,int order)
        {
            if(!lineMat) lineMat=new Material(Shader.Find("Sprites/Default"));
            lr.sharedMaterial=lineMat; lr.startWidth=lr.endWidth=width; lr.startColor=lr.endColor=color;
            lr.useWorldSpace=true; lr.sortingOrder=order;
        }
        void BuildPath()
        {
            totalLength=0;path=GenesisChannel.Curve(Route);
            lengths=new float[path.Length-1];
            for(int i=0;i<lengths.Length;i++) { lengths[i]=Vector2.Distance(path[i],path[i+1]); totalLength+=lengths[i]; }
        }
        void DrawRoute()
        {
            var go=new GameObject("Current channel"); go.transform.SetParent(world.transform);
            var lr=go.AddComponent<LineRenderer>(); ConfigureLine(lr,.85f,battleView && battleView.channel ? battleView.channel.color : new Color(.16f,.65f,.63f,.18f),-35);
            var tex=new Texture2D(4,64,TextureFormat.RGBA32,false);
            for(int y=0;y<64;y++) for(int x=0;x<4;x++) tex.SetPixel(x,y,new Color(1,1,1,Mathf.Sin(y*Mathf.PI/63)));
            tex.Apply(); tex.wrapMode=TextureWrapMode.Clamp;
            var mat=new Material(lineMat); mat.mainTexture=tex; lr.sharedMaterial=mat;
            stream=lr;lr.positionCount=path.Length;
            for(int side=-1;side<=1;side+=2){
                var wall=new GameObject("Capillary wall");wall.transform.SetParent(world.transform);
                var w=wall.AddComponent<LineRenderer>();ConfigureLine(w,.048f,new Color(.16f,.78f,.71f,.28f),-33);banks[(side+1)/2]=w;w.positionCount=path.Length;
                for(int i=0;i<path.Length;i++)w.SetPosition(i,path[i]+Vector2.Perpendicular((path[Mathf.Min(path.Length-1,i+1)]-path[Mathf.Max(0,i-1)]).normalized)*side*(.32f+.047f*Mathf.Sin(i*1.47f)));
            }
            for(int i=0;i<path.Length;i++) lr.SetPosition(i,path[i]);
            var edge=new GameObject("Current filament"); edge.transform.SetParent(world.transform);
            var l=edge.AddComponent<LineRenderer>(); ConfigureLine(l,.016f,new Color(.35f,.85f,.8f,.16f),-34);
            filament=l;l.positionCount=path.Length; for(int i=0;i<path.Length;i++) l.SetPosition(i,path[i]);
        }
        void EnsureEventSystem()
        {
            if(FindAnyObjectByType<EventSystem>()) return;
            var go=new GameObject("EventSystem",typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }
        void StartBattle()
        {
            kills=merges=adaptations=0;rewardText=null;
            foreach(var u in units) if(u!=null) ReleaseUnit(u);
            Array.Clear(units,0,units.Length);
            foreach(var e in enemies) { ResetMiniBossState(e); ClearEnemyPoison(e); e.go.SetActive(false); pool.Push(e); }
            enemies.Clear();
            ClearAllEnemyPoison();
            foreach(var f in effects) Release(f); effects.Clear();
            dna=startingDna; hp=coreHealth+save.coreLevel*2; wave=0; earned=0; selected=mergeFrom=recycleConfirmSlot=-1;
            bossKilled=false;pulseHits=0;
            ResetLessonFlow();
            lesson=!testing && save.best==0 && PlayerPrefs.GetInt(TutorialKey,0)==0?Lesson.Place:Lesson.None;
            shield=0;boss=null; buying=-1;noticeUntil=0;fast=false; waveActive=false; nextWaveTimer=firstWaveDelay; phase=Phase.Battle; uiDirty=true;
            ApplyAtmosphereBiome(region);
            Place(0,0,false); dna=startingDna; selected=-1;
        }
        void BuildAmbience()
        {
            const int rate=22050, count=rate*8;
            var data=new float[count];float[] notes={440,659.25f,880,554.37f,329.63f,493.88f,659.25f,415.3f};
            for(int i=0;i<count;i++) {
                float t=(float)i/rate, swell=.65f+.35f*Mathf.Cos(2*Mathf.PI*t/4);
                float u=t%1f;float bell=Mathf.Sin(2*Mathf.PI*notes[(int)t]*u)*Mathf.Sin(Mathf.PI*u)*Mathf.Exp(-3*u);
                data[i]=.17f*bell+.035f*swell*(Mathf.Sin(2*Mathf.PI*110*t)+.48f*Mathf.Sin(2*Mathf.PI*165*t)+.24f*Mathf.Sin(2*Mathf.PI*220*t));
            }
            var clip=AudioClip.Create("Pelagic ambience",count,1,rate,false); clip.SetData(data,0);
            ambience=gameObject.AddComponent<AudioSource>(); ambience.clip=clip; ambience.loop=true; ambience.volume=.35f;
            if(!save.muteMusic) ambience.Play();
        }
        void Place(int slot,int type,bool charge=true)
        {
            if(units[slot]!=null || type<0 || type>=species.Length || !species[type]) return;
            if(charge && dna<species[type].cost) return;
            if(charge) dna-=species[type].cost;
            var u=residents[slot]; u.type=type;u.tier=1;u.second=u.gene=-1;
            u.bloom=1;u.kick=u.cooldown=0;u.go.SetActive(true); units[slot]=u; UpdateUnit(u);
            if(charge && lesson==Lesson.Place)lesson=Lesson.Inspect;selected=-1; buying=-1; Sound(); uiDirty=true;
        }
        void ReleaseUnit(Unit u){
            u.go.SetActive(false);
            foreach(Transform child in u.go.transform){if(child==u.crown.transform)continue;child.gameObject.SetActive(false);Destroy(child.gameObject);}
            u.organ=null;
        }
        void UpdateUnit(Unit u)
        {
            u.go.transform.localScale=Vector3.one*(1.4f+.17f*(u.tier-1));
            Decorate(u);
            var sp=UnitVisualSprite(u);
            var hybridArt=u.second>=0?MixedArt(Hybrid(u)):null;
            u.art.sprite=sp;
            u.art.color=u.second<0 || hybridArt?Color.white:Color.Lerp(Color.white,species[u.second].accent,.28f);
            if(visuals)DecorateTierVisual(u);
        }
        void Merge(int target)
        {
            if(mergeFrom<0 || target==mergeFrom || units[target]==null || units[mergeFrom]==null) return;
            var a=units[mergeFrom]; var b=units[target];
            if(!CompatibleUnits(a,b)){Notify(L("Aynı seviye ve uyumlu tür gerekli","Match tier and compatible species"));return;}
            if(b.gene<0 && a.gene>=0)ApplyGene(b,a.gene);
            merges++;
            int newHybrid=b.second<0 && a.type!=b.type ? ResolveHybrid(b.type,a.type) : -1;
            bool becameHybrid=newHybrid>=0;
            b.tier++;
            if(becameHybrid){
                b.second=a.type;
                MarkHybridDiscovered(newHybrid);
                var symSprite=visuals?visuals.GetTowerTier(a.type,1):cells[Mathf.Clamp(a.type,0,cells.Length-1)];
                var sym=Art("Symbiont",symSprite,Vector2.zero,2,b.go.transform);sym.transform.localPosition=new Vector3(.26f,.12f,0);sym.transform.localScale=Vector3.one*.62f;if(MixedArt(newHybrid))sym.SetActive(false);
            }Tone(2);
            PlayMergeVfx(Slots[target],species[b.type].accent,becameHybrid,b.tier);
            if(lesson!=Lesson.None && rosterLessonStep==2)AdvanceLessonStep(3);
            b.bloom=1;ReleaseUnit(a); units[mergeFrom]=null; mergeFrom=-1; recycleConfirmSlot=-1; selected=target;
            UpdateUnit(b); Sound(); uiDirty=true;
        }
        Enemy CreateEnemy(){
            var e=new Enemy();e.go=Art("Drifter",cells[3],Route[0],2,world.transform);
            var shell=Art("Carapace",membrane,Vector2.zero,1,e.go.transform);shell.transform.localPosition=Vector3.zero;
            e.shell=shell.GetComponent<SpriteRenderer>();e.art=e.go.GetComponent<SpriteRenderer>();e.bar=Health(e.go.transform);
            return e;
        }
        void Spawn()
        {
            Enemy e;
            if(pool.Count>0) e=pool.Pop();
            else {
                e=CreateEnemy();
            }
            ResetMiniBossState(e);
            ClearEnemyPoison(e);
            ConfigureEnemy(e);
            bool spawnMini=ShouldSpawnMiniBoss(wave,spawned,waveCount,out int mbVar);
            if(spawnMini){
                ConfigureMiniBoss(e,mbVar);
            }else{
                var customEnemy=EnemyVisualSprite(e);
                e.art.sprite=customEnemy;
                bool usingCustom=visuals && ((e.boss && visuals.GetBoss(region)) || (!e.boss && hasCustomEnemyArt));
                if(usingCustom){
                    e.tint=Color.white;
                    if(e.boss)e.shell.gameObject.SetActive(false);
                }else if(e.boss && bossArt){e.shell.gameObject.SetActive(false);}
                if(region==1 && !e.boss)e.speed*=1.15f;
                if(region==2 && e.kind==Strain.Armored)e.hp=e.max*=1.3f;
            }
            e.distance=0; e.slowTime=0; e.alive=true; e.go.SetActive(true);
            e.go.transform.position=Route[0]; e.go.transform.localScale=Vector3.one*(e.boss?1.2f:e.miniBoss?1.05f:.68f);
            e.poison=0;if(e.boss){boss=e;PlayBossSpawnVfx(Route[0],true);Notify(L("Büyük yırtıcı","Apex predator"));} e.flash=0;e.art.color=e.tint; enemies.Add(e); spawned++;
        }
        Vector2 Along(float d)
        {
            for(int i=0;i<lengths.Length;i++) {
                if(d<=lengths[i]) return Vector2.Lerp(path[i],path[i+1],d/lengths[i]);
                d-=lengths[i];
            }
            return Route[Route.Length-1];
        }
        void Hit(Enemy e,float damage,float slow,bool pierce=false)
        {
            if(!e.alive) return;
            if(!pierce && e.kind==Strain.Armored)damage*=.55f;
            damage=ModifyMiniBossDamage(e,damage,pierce);
            if(e.boss)slow*=.45f;
            e.flash=.14f; e.hp-=damage; e.slowTime=Mathf.Max(e.slowTime,slow);
            e.art.color=Color.Lerp(new Color(.45f,.36f,.43f),Color.white,Mathf.Clamp01(e.hp/e.max));
            if(e.hp<=0) {
                e.alive=false;ClearEnemyPoison(e);kills++;if(e.boss){bossKilled=true;e.hp=0;}Credit(Reward(e));rewardAt=visualTime;Tone(1);
                PlayDissolveVfx(e.go.transform.position,e.boss||e.miniBoss); UpdateHUD();
            }
        }
        void Update()
        {
            if(Screen.width!=sw || Screen.height!=sh || safe!=Screen.safeArea) FitScreen(); visualTime+=Time.unscaledDeltaTime; AnimateSkin();AnimateResults();
            if(selectionHalo) {
                bool visible=phase==Phase.Battle && selected>=0;
                if(selectionHalo.activeSelf!=visible) selectionHalo.SetActive(visible);
                if(visible) {
                    selectionHalo.transform.position=new Vector3(Slots[selected].x,Slots[selected].y,-1);
                    selectionHalo.transform.localScale=Vector3.one*(1.85f+.12f*Mathf.Sin(visualTime*3));
                }
            }
            
            if(core) { core.transform.rotation=Quaternion.Euler(0,0,Mathf.Sin(visualTime*.8f)*8); }
            if(phase==Phase.Battle && panel=="")
            {
                WorldInput();
                if(lesson==Lesson.None)Simulate(Time.deltaTime*(fast?2:1));
            }
            float fxDt = phase==Phase.Battle && panel=="" ? Time.deltaTime*(fast?2:1) : phase==Phase.Paused ? 0f : Time.unscaledDeltaTime;
            AdvanceEffects(fxDt);
            if(uiDirty) { RefreshUI(); uiDirty=false; } TickHud(); TickUIUpgrade();
        }
        void Simulate(float dt){
                if(!waveActive) {
                    nextWaveTimer-=dt;
                    if(nextWaveTimer<=0 && wave<TotalWaves) {
                        wave++; waveCount=4+wave*2; spawned=0; spawnTimer=0; waveActive=true; UpdateHUD();
                    }
                } else {
                    spawnTimer-=dt;
                    if(spawned<waveCount && spawnTimer<=0) { Spawn(); spawnTimer=enemies[enemies.Count-1].kind==Strain.Swarm?.29f:spawnPeriod; }
                }
                for(int i=enemies.Count-1;i>=0;i--) {
                    var e=enemies[i];
                    if(e.alive) {
                        if(e.poison>0){e.poison-=dt;Hit(e,EnemyPoisonDps(e)*dt,0,true);if(!e.alive){ClearEnemyPoison(e);e.go.SetActive(false);pool.Push(e);enemies.RemoveAt(i);continue;}}
                        e.distance+=e.speed*MiniBossSpeedMultiplier(e)*dt*(e.slowTime>0?.55f:1); e.slowTime-=dt;
                        MoveCell(e,i,dt);
                        
                        if(e.distance>=totalLength) { if(e.boss)hp=0;else if(shield>0)shield--;else hp-=e.kind==Strain.Heavy?2:1; hurtAt=visualTime;Tone(3); e.alive=false; ClearEnemyPoison(e); UpdateHUD(); Burst(Route[Route.Length-1],Color.red,1.6f); }
                        else if(e.boss)BossAttack(e,dt);
                        else if(e.miniBoss)UpdateMiniBoss(e,dt);
                    }
                    if(!e.alive) { ClearEnemyPoison(e); e.go.SetActive(false); pool.Push(e); enemies.RemoveAt(i); }
                }
                foreach(var u in units) if(u!=null) {
                    u.cooldown=Mathf.Max(0,u.cooldown-dt*(u.gene==4?1.5f:1));
                    if(u.cooldown>0) continue;
                    var s=species[u.type]; Enemy target=null;
                    foreach(var e in enemies) if(e.alive && Vector2.Distance(u.go.transform.position,e.go.transform.position)<=Radius(u) && (target==null || e.distance>target.distance)) target=e;
                    if(target==null) continue;
                    u.cooldown=Interval(u);
                    float damage=Strike(u)*ComputeUnitDamageBonus(u,target);
                    float slow=0f;
                    ApplySpeciesOnHit(u,target,ref slow);
                    if(s.slow>0 && target.kind==Strain.Swift)damage*=1.35f;
                    bool pierce=UnitPiercesArmor(u);
                    Vector2 hit=target.go.transform.position;
                    Tone(0);u.kick=.26f;AttackFx(u,hit,s.accent);
                    Hit(target,damage,slow,pierce);
                    float splash=UnitSplashRadius(u);
                    if(splash>0) foreach(var e in enemies) if(e!=target && e.alive && Vector2.Distance(e.go.transform.position,hit)<splash) Hit(e,damage*.6f,slow,pierce);
                }
                if(hp<=0) Finish(false);
                else if(waveActive && spawned==waveCount && enemies.TrueForAll(e=>!e.alive)) {
                    waveActive=false;
                    if(wave==TotalWaves)Finish(bossKilled);
                    else {Notify(L("Dalga tamamlandı","Wave cleared"));Tone(2);int bonus=waveIncome;bool gainedShield=false;foreach(var cell in units)if(cell!=null){if(cell.gene==2)bonus+=10;bonus+=UnitWaveDna(cell);int ws=(cell.gene==1?1:0)+UnitWaveShield(cell);if(ws>0 && AddCappedShield(ws)>0)gainedShield=true;}if(gainedShield)PlayShieldVfx(core.transform.position);Credit(bonus); nextWaveTimer=waveBreak; UpdateHUD(); }
                }
                saveTimer+=Time.unscaledDeltaTime;
                if(!waveActive && saveTimer>.25f) { saveTimer=0; UpdateHUD(); }
        }
        void AdvanceEffects(float delta){
            if(delta<=0f) return;
            for(int i=effects.Count-1;i>=0;i--) {
                var f=effects[i];
                if(f.delay>0f){ f.delay-=delta; if(f.art.enabled) f.art.enabled=false; continue; }
                if(!f.art.enabled) f.art.enabled=true;
                f.time+=delta; float t=Mathf.Clamp01(f.time/f.duration);
                if(f.shot) {
                    f.go.transform.position=Vector2.Lerp(f.from,f.to,t)+Vector2.Perpendicular(f.to-f.from)*(f.bend*4*t*(1-t));
                    if(f.endScale!=f.startScale) f.go.transform.localScale=Vector3.one*Mathf.Lerp(f.startScale,f.endScale,t);
                } else {
                    float targetEnd=f.endScale>0?f.endScale:f.to.x;
                    float targetStart=f.startScale>0?f.startScale:.2f;
                    f.go.transform.localScale=Vector3.one*Mathf.Lerp(targetStart,targetEnd,1f-(1f-t)*(1f-t));
                }
                if(f.spin!=0f) f.go.transform.Rotate(0f,0f,f.spin*delta);
                var c=f.art.color; c.a=t<.15f?t/.15f:1f-(t-.15f)/.85f; f.art.color=c;
                if(t>=1) { Release(f); effects.RemoveAt(i); }
            }
        }
        #if UNITY_EDITOR
        public string VerifyColony(){
            var original=save;testing=true;save=new SaveData{sound=false};
            string msg="";
            try{
                foreach(Rect area in new[]{new Rect(0,0,1080,1920),new Rect(0,60,1080,2260),new Rect(24,30,702,1210),new Rect(0,0,1536,2048)}){
                    Rect r=Viewport(area);
                    if(!area.Contains(r.center)||r.xMin<area.xMin-.01f||r.yMin<area.yMin-.01f||r.xMax>area.xMax+.01f||r.yMax>area.yMax+.01f)throw new Exception("safe area");
                }
                StartBattle();Buy(0,1);if(dna!=65)throw new Exception("occupied");
                Buy(1,0);mergeFrom=0;Merge(1);if(units[1].tier!=2 || dna!=45)throw new Exception("tier");
                for(int i=0;i<3;i++){StartBattle();Buy(1,i==0?1:0);Buy(2,i==2?1:2);mergeFrom=1;Merge(2);}
                if(save.hybrids!=7)throw new Exception("hybrids");
                for(int run=0;run<2;run++){
                    StartBattle();
                    if(run==1){Buy(1,1);Buy(2,2);Buy(3,0);if(units[3]!=null)throw new Exception("funds");}
                    for(int j=0;j<8000 && phase==Phase.Battle;j++){
                        if(run==1)for(int i=3;i<8;i++)if(units[i]==null && dna>=species[i%3].cost)Buy(i,i%3);
                        Simulate(.05f);AdvanceEffects(.05f);
                    }
                    msg+=phase+" wave="+wave+" hp="+hp+" ";
                    if(run==1)for(int i=0;i<6;i++)if(units[i]!=null)ApplyGene(units[i],i);
                }
                return msg+" atlas="+save.hybrids;
            }finally{save=original;testing=false;StartBattle();phase=Phase.Menu;uiDirty=true;}
        }
#endif
        readonly Stack<Effect> free = new Stack<Effect>();
        void Release(Effect e){
            e.delay=0f; e.bend=0f; e.spin=0f; e.startScale=0f; e.endScale=0f; e.additive=false;
            e.from=Vector2.zero; e.to=Vector2.zero; e.time=0f; e.shot=false;
            e.art.enabled=true; e.art.sprite=glow; if(defaultSpriteMat)e.art.sharedMaterial=defaultSpriteMat;
            e.go.transform.localRotation=Quaternion.identity;
            e.go.SetActive(false); free.Push(e);
        }
        Effect Rent(Vector2 p,Color c,float size,bool shot,float duration){
            Effect e;
            if(free.Count>0)e=free.Pop();
            else {var go=Art("Pulse",glow,p,3,world.transform);var sr=go.GetComponent<SpriteRenderer>();if(!defaultSpriteMat)defaultSpriteMat=sr.sharedMaterial;e=new Effect{go=go,art=sr};}
            e.delay=0f;e.bend=0f;e.spin=0f;e.startScale=size;e.endScale=0f;e.additive=false;e.to=Vector2.zero;
            e.art.enabled=true;e.art.sprite=glow;if(defaultSpriteMat)e.art.sharedMaterial=defaultSpriteMat;
            e.go.transform.localRotation=Quaternion.identity;e.time=0;e.duration=duration;e.shot=shot;e.art.color=c;e.from=p;
            e.go.transform.position=p;e.go.transform.localScale=Vector3.one*size;e.go.SetActive(true);effects.Add(e);return e;
        }
        void Shot(Vector2 from,Vector2 to,Color color)=>Rent(from,color,.52f,true,.22f).to=to;
        void Burst(Vector2 p,Color color,float size)=>Rent(p,color,.2f,false,.45f).to=new Vector2(size,0);
        void Finish(bool won)
        {
            if(phase!=Phase.Battle || (won && !bossKilled))return;
            Tone(won?2:3);phase=won?Phase.Won:Phase.Lost; save.best=Mathf.Max(save.best,wave);
            if(won && core) PlayVictoryVfx(core.transform.position);
            save.samples+=earned/4+(won?15:0); Persist(); uiDirty=true;
        }
        bool testing;
        void Persist() { if(testing)return; save.version=CurrentSaveVersion; PlayerPrefs.SetString("genesis.save",JsonUtility.ToJson(save)); PlayerPrefs.Save(); }
        void Sound() { if(!testing && save.sound && audioSource && ping) audioSource.PlayOneShot(ping,.6f); }
        void WorldInput()
        {
            bool pressed=false; Vector2 pos=Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            if(Pointer.current!=null && Pointer.current.press.wasPressedThisFrame) { pressed=true; pos=Pointer.current.position.ReadValue(); }
#else
            if(Input.GetMouseButtonDown(0)) { pressed=true; pos=Input.mousePosition; }
#endif
            if(!pressed || panel!="" || pos.y<cam.pixelRect.y+cam.pixelHeight*.216f || pos.y>cam.pixelRect.y+cam.pixelHeight*.85f) return;
            if(!cam.pixelRect.Contains(pos)) return;
            Vector3 p=cam.ScreenToWorldPoint(new Vector3(pos.x,pos.y,10));
            for(int i=0;i<Slots.Length;i++) if(Vector2.Distance(p,Slots[i])<.72f) { SelectSlot(i); break; }
        }
        void SelectSlot(int i)
        {
            if(phase!=Phase.Battle) return;
            if(lesson==Lesson.Place && units[i]!=null && buying<0){Notify(L("Boş bir yuva seç","Choose a free niche"));return;}
            if(buying>=0){Buy(i,buying);return;}
            if(mergeFrom>=0){if(units[i]==null||i==mergeFrom)Notify(L("Başka bir dolu yuva seç","Select a different occupied niche"));else Merge(i);return;}
            if(lesson==Lesson.Inspect && units[i]!=null)CompleteLesson();
            if(selected!=i)recycleConfirmSlot=-1;
            selected=i; mergeFrom=-1; uiDirty=true; Sound();
        }
    }
}






