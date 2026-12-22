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
        const int CurrentSaveVersion = 2;
        const int StarterSpeciesMask = 0x3F;
        const string SaveKey = "genesis.save";
        const string SaveBackupKey = "genesis.save.bak";
        const string SaveChecksumKey = "genesis.save.sig";
        const string SaveBackupChecksumKey = "genesis.save.bak.sig";
        bool saveDirty;
        static readonly int[] UpgradeMaxLevelsStatic = { 5, 5, 3, 5, 5, 3 };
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
            // Upgrade 2 progression, difficulty, endless & achievement fields
            public bool legacyBiomeBypass;
            public int[] biomeClears = new int[3];
            public int[] biomeBestWaves = new int[3];
            public int[] endlessBestWaves = new int[3];
            public int[] endlessBestKills = new int[3];
            public float[] endlessBestTime = new float[3];
            public int[] upgradeLevels = new int[6];
            public int achievementUnlockedMask;
            public int achievementClaimedMask;
            public List<int> pendingAchievementToasts = new();
            public int discoveredEnemiesMask;
            public int discoveredBossesMask;
            public int totalWins;
            public int totalKills;
            public int totalMerges;
            public int totalEvolutions;
            public int totalRecycles;
            public int totalAbilitiesUsed;
            public int lifetimeSpeciesUsedMask;
            public int nightmareClearsMask;
        }
        static T[] ResizeArray<T>(T[] src, int targetLen, ref bool changed)
        {
            if (src != null && src.Length == targetLen) return src;
            changed = true;
            var dst = new T[targetLen];
            if (src != null)
            {
                int copy = Mathf.Min(src.Length, targetLen);
                Array.Copy(src, dst, copy);
            }
            return dst;
        }
        static string ComputeSaveSignature(string json)
        {
            if (json == null) return "";
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < json.Length; i++)
            {
                hash ^= json[i];
                hash *= 1099511628211UL;
            }
            return hash.ToString("x16");
        }
        static SaveData CreateDefaultSaveData()
        {
            return new SaveData
            {
                version = CurrentSaveVersion,
                sound = true,
                unlockedSpeciesMask = StarterSpeciesMask,
                extraHybridIds = Array.Empty<string>(),
                biomeClears = new int[3],
                biomeBestWaves = new int[3],
                endlessBestWaves = new int[3],
                endlessBestKills = new int[3],
                endlessBestTime = new float[3],
                upgradeLevels = new int[6],
                pendingAchievementToasts = new List<int>()
            };
        }
        static SaveData NormalizeAndMigrateSave(SaveData data, out bool migrated)
        {
            int originalVersion = data.version;
            migrated = originalVersion < CurrentSaveVersion;
            data.samples = Mathf.Max(0, data.samples);
            data.best = Mathf.Max(0, data.best);
            data.coreLevel = Mathf.Clamp(data.coreLevel, 0, 5);
            data.hybrids &= HybridMaskAll;
            if (originalVersion < 2 && data.best >= 8 && !data.legacyBiomeBypass)
            {
                data.legacyBiomeBypass = true;
                migrated = true;
            }
            if (data.unlockedSpeciesMask == 0) { data.unlockedSpeciesMask = StarterSpeciesMask; migrated = true; }
            if (data.extraHybridIds == null) { data.extraHybridIds = Array.Empty<string>(); migrated = true; }
            data.biomeClears = ResizeArray(data.biomeClears, 3, ref migrated);
            data.biomeBestWaves = ResizeArray(data.biomeBestWaves, 3, ref migrated);
            data.endlessBestWaves = ResizeArray(data.endlessBestWaves, 3, ref migrated);
            data.endlessBestKills = ResizeArray(data.endlessBestKills, 3, ref migrated);
            data.endlessBestTime = ResizeArray(data.endlessBestTime, 3, ref migrated);
            data.upgradeLevels = ResizeArray(data.upgradeLevels, 6, ref migrated);
            int syncedCore = Mathf.Clamp(Mathf.Max(data.coreLevel, data.upgradeLevels[0]), 0, 5);
            data.coreLevel = syncedCore;
            data.upgradeLevels[0] = syncedCore;
            for (int i = 1; i < UpgradeMaxLevelsStatic.Length; i++)
                data.upgradeLevels[i] = Mathf.Clamp(data.upgradeLevels[i], 0, UpgradeMaxLevelsStatic[i]);
            data.totalWins = Mathf.Max(0, data.totalWins);
            data.totalKills = Mathf.Max(0, data.totalKills);
            data.totalMerges = Mathf.Max(0, data.totalMerges);
            data.totalEvolutions = Mathf.Max(0, data.totalEvolutions);
            data.totalRecycles = Mathf.Max(0, data.totalRecycles);
            data.totalAbilitiesUsed = Mathf.Max(0, data.totalAbilitiesUsed);
            data.lifetimeSpeciesUsedMask &= 0x3F;
            int validAchievements = (1 << AchievementTotal) - 1;
            data.achievementClaimedMask &= validAchievements;
            data.achievementUnlockedMask = (data.achievementUnlockedMask | data.achievementClaimedMask) & validAchievements;
            data.pendingAchievementToasts ??= new List<int>();
            int seenToasts = 0;
            data.pendingAchievementToasts.RemoveAll(id =>
            {
                if (id < 0 || id >= AchievementTotal) return true;
                int bit = 1 << id;
                if ((data.achievementUnlockedMask & bit) == 0 || (seenToasts & bit) != 0) return true;
                seenToasts |= bit;
                return false;
            });
            data.version = CurrentSaveVersion;
            return data;
        }
        static bool TryParseValidSave(string raw, string expectedSig, out SaveData data, out bool migrated)
        {
            data = null;
            migrated = false;
            if (string.IsNullOrEmpty(raw)) return false;
            string trimmed = raw.Trim();
            if (trimmed.Length < 2 || trimmed[0] != '{' || trimmed[trimmed.Length - 1] != '}') return false;
            if (!string.IsNullOrEmpty(expectedSig) && ComputeSaveSignature(raw) != expectedSig) return false;
            SaveData parsed = null;
            try { parsed = JsonUtility.FromJson<SaveData>(raw); }
            catch { return false; }
            if (parsed == null) return false;
            data = NormalizeAndMigrateSave(parsed, out migrated);
            return true;
        }
        static SaveData LoadSaveWithRecovery(string primaryRaw, string primarySig, string backupRaw, string backupSig, out bool recoveredFromBackup, out bool needsPersist)
        {
            recoveredFromBackup = false;
            if (TryParseValidSave(primaryRaw, primarySig, out var primary, out bool primaryMigrated))
            {
                needsPersist = primaryMigrated || string.IsNullOrEmpty(primarySig) || string.IsNullOrEmpty(backupRaw);
                return primary;
            }
            if (TryParseValidSave(backupRaw, backupSig, out var backup, out _))
            {
                recoveredFromBackup = true;
                needsPersist = true;
                return backup;
            }
            needsPersist = false;
            return CreateDefaultSaveData();
        }
        static SaveData LoadAndMigrateJson(string raw, out bool migrated)
        {
            if (TryParseValidSave(raw, null, out var parsed, out migrated)) return parsed;
            migrated = !string.IsNullOrEmpty(raw);
            return CreateDefaultSaveData();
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
        class Unit { public SpriteRenderer crown; public int gene=-1; public GameObject organ; public float bloom=1,kick; public Vector2 aimDir=Vector2.up; public int type, second = -1, tier = 1; public TargetPriority priority; public float cooldown; public GameObject go; public SpriteRenderer art; }
        class Enemy { public Strain kind; public SpriteRenderer shell; public Color tint; public float size; public GameObject go; public SpriteRenderer art; public float hp, max, speed, distance, slowTime; public float poison,flash,revealRemaining,revealDuration; public Transform bar; public bool boss; public bool alive; public bool miniBoss; public int miniVariant, miniUses; public float miniTimer, miniWarn, miniActive, miniShield, miniShieldMax; }
        class Effect { public float opacity=1f; public float bend, spin, startScale, endScale, delay; public bool additive; public GameObject go; public SpriteRenderer art; public Vector2 from, to; public float time, duration; public bool shot; }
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
        int dna, hp, wave, spawned, waveCount, selected = -1, mergeFrom = -1, earned;
        float spawnTimer, nextWaveTimer, visualTime;
        bool waveActive, fast;
        float[] lengths;
        Vector2[] path;
        
        float totalLength;
        float saveTimer;
        float backExitUntil = -10f;
        bool uiDirty;

        string L(string tr, string en) => save.english ? en : tr;
        void Awake()
        {
            string rawSave = PlayerPrefs.GetString(SaveKey, "");
            string rawSig = PlayerPrefs.GetString(SaveChecksumKey, "");
            string backupSave = PlayerPrefs.GetString(SaveBackupKey, "");
            string backupSig = PlayerPrefs.GetString(SaveBackupChecksumKey, "");
            save = LoadSaveWithRecovery(rawSave, rawSig, backupSave, backupSig, out bool recoveredFromBackup, out bool needsPersist);
            if (recoveredFromBackup)
                Debug.LogWarning("[GenesisSave] Primary save was invalid; recovered from backup.");
            if (needsPersist) Persist();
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
            originalBoard=battleView;OverrideArt();BuildPath();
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
            ambience=gameObject.AddComponent<AudioSource>(); ambience.loop=true; ambience.playOnAwake=false;
            BuildUpgrade2Audio();ApplyBiomeAmbience(region);
            BuildPlankton();BuildAtmosphere();
            for(int j=0;j<40;j++)Rent(Vector2.zero,Color.clear,0,false,.01f); for(int i=0;i<14;i++){var e=CreateEnemy();e.go.SetActive(false);pool.Push(e);}
            EnsureEventSystem(); PrepareRange();PrepareEnhancedRange();BuildUI(); WarmViews(); phase=Phase.Menu; RefreshUI(); uiDirty=false; ShowStartup();
        }
        int sw,sh; Rect safe;
        Rect playRect;

        void FitScreen()
        {
            if(sw==Screen.width && sh==Screen.height && safe==Screen.safeArea)return;
            sw=Screen.width;sh=Screen.height;safe=Screen.safeArea;
            ApplyScreenLayout();
        }

        void ApplyScreenLayout()
        {
            if (sw <= 0 || sh <= 0) return;
            // Render edge to edge. Keep the authored board and all input in the safe frame.
            playRect = Viewport(safe.width > 0 && safe.height > 0 ? safe : new Rect(0, 0, sw, sh));
            float pixelsPerUnit = playRect.height / 16f;
            cam.rect = new Rect(0, 0, 1, 1);
            cam.orthographicSize = sh / (2f * pixelsPerUnit);
            Vector2 offset = (new Vector2(sw, sh) * .5f - playRect.center) / pixelsPerUnit;
            cam.transform.position = new Vector3(offset.x, offset.y, -10f) + entranceCameraOffset;
            if (drift) FitBackdrop(drift.GetComponent<SpriteRenderer>());
            ResizeUI();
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
            var channel = new GameObject("Current channel", typeof(MeshFilter), typeof(MeshRenderer));
            channel.transform.SetParent(world.transform, false);
            channelMesh = new Mesh { name = "Battle channel ribbon" };
            channel.GetComponent<MeshFilter>().sharedMesh = channelMesh;
            if (!lineMat) lineMat = new Material(Shader.Find("Sprites/Default"));
            var renderer = channel.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = lineMat;
            renderer.sortingOrder = -35;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        void OnDestroy()
        {
            entranceShakeRemaining=0f;UpdateEntranceShake(0f);
            ClearPendingAmbienceTasks();
            if (channelMesh) Destroy(channelMesh);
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
        void StartBattle() => StartBattle(false);
        void StartBattle(bool isEndless)
        {
            entranceShakeRemaining=0f;UpdateEntranceShake(0f);
            endlessMode=isEndless;
            kills=merges=adaptations=0;rewardText=null;
            ResetAbilities();
            ResetBattleStats();
            foreach(var u in units) if(u!=null) ReleaseUnit(u);
            Array.Clear(units,0,units.Length);
            foreach(var e in enemies) { ResetMiniBossState(e); ClearEnemyPoison(e); e.go.SetActive(false); pool.Push(e); }
            enemies.Clear();
            ClearAllEnemyPoison();
            foreach(var f in effects) Release(f); effects.Clear();
            int startPool=startingDna+StartingDnaBonus();
            dna=startPool; hp=coreHealth+GetUpgradeLevel(0)*2; wave=0; earned=0; selected=mergeFrom=recycleConfirmSlot=-1;
            bossKilled=false;pulseHits=0;
            ResetLessonFlow();
            lesson=!isEndless && !testing && save.best==0 && PlayerPrefs.GetInt(TutorialKey,0)==0?Lesson.Place:Lesson.None;
            shield=StartingShieldBonus();boss=null; buying=-1;noticeUntil=0;fast=false; waveActive=false; nextWaveTimer=firstWaveDelay; phase=Phase.Battle; uiDirty=true;
            ApplyAtmosphereBiome(region);
            ApplyBiomeAmbience(region);
            Place(0,0,false); dna=startPool; selected=-1;
        }
        void Place(int slot,int type,bool charge=true)
        {
            if(units[slot]!=null || type<0 || type>=species.Length || !species[type]) return;
            if(charge && dna<species[type].cost) return;
            if(charge) { dna-=species[type].cost; stats.dnaSpent+=species[type].cost; }
            var u=residents[slot]; u.type=type;u.tier=1;u.second=u.gene=-1;u.priority=TargetPriority.First;
            u.bloom=1;u.kick=u.cooldown=0;u.aimDir=Vector2.up;u.go.SetActive(true); units[slot]=u; UpdateUnit(u);
            RecordSpeciesPlaced(type);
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
            stats.mergesMade++;
            int newHybrid=b.second<0 && a.type!=b.type ? ResolveHybrid(b.type,a.type) : -1;
            bool becameHybrid=newHybrid>=0;
            b.tier++;
            if(becameHybrid){
                b.second=a.type;
                stats.hybridsCreated++;
                MarkHybridDiscovered(newHybrid);
                var symSprite=visuals?visuals.GetTowerTier(a.type,1):cells[Mathf.Clamp(a.type,0,cells.Length-1)];
                var sym=Art("Symbiont",symSprite,Vector2.zero,2,b.go.transform);sym.transform.localPosition=new Vector3(.26f,.12f,0);sym.transform.localScale=Vector3.one*.62f;if(MixedArt(newHybrid))sym.SetActive(false);
                PlaySfx(SfxEvent.Fusion);
            }else PlaySfx(SfxEvent.Merge);
            PlayMergeVfx(Slots[target],species[b.type].accent,becameHybrid,b.tier,Slots[mergeFrom],species[a.type].accent);
            if(lesson!=Lesson.None && rosterLessonStep==2)AdvanceLessonStep(3);
            b.bloom=1;ReleaseUnit(a); units[mergeFrom]=null; mergeFrom=-1; recycleConfirmSlot=-1; selected=target;
            UpdateUnit(b); CheckBattleAchievements(persist: false); Sound(); uiDirty=true;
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
            bool spawnEndlessBoss=endlessMode && ShouldSpawnEndlessBoss(wave,spawned,waveCount);
            if(spawnEndlessBoss){
                e.kind=Strain.Apex;e.boss=true;e.speed=.98f;e.max=apexHealth;e.hp=e.max;pulse=pulsePeriod*DifficultyShockPeriodScale();
                e.shell.gameObject.SetActive(true);e.shell.sprite=cells[1];e.shell.color=new Color(1,.52f,.73f);e.shell.transform.localScale=Vector3.one*1.38f;
            }
            int mbVar=-1;
            bool spawnMini=endlessMode?(!spawnEndlessBoss && ShouldSpawnEndlessMiniBoss(wave,spawned,waveCount,out mbVar)):ShouldSpawnMiniBoss(wave,spawned,waveCount,out mbVar);
            if(spawnMini){
                ConfigureMiniBoss(e,mbVar);
                MarkBossDiscovered(1<<(region*2+Mathf.Clamp(e.miniVariant,0,1)));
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
                if(e.boss)MarkBossDiscovered(1<<(6+region));
                else MarkEnemyDiscovered(1<<(int)e.kind);
            }
            if(endlessMode){e.hp=e.max*=EndlessHpScale(wave);e.speed*=EndlessSpeedScale(wave);}
            float diffHpScale=e.miniBoss?DifficultyMiniBossScale():(e.boss?DifficultyBossHpScale():DifficultyHpScale());
            if(e.boss && !endlessMode)diffHpScale*=BiomeBossHpScale(region);
            e.hp=e.max*=diffHpScale;
            if(e.miniBoss && region==2)e.miniShieldMax=e.max*crystalAegisMaxRatio;
            e.speed*=DifficultySpeedScale();
            e.distance=0; e.slowTime=0; e.alive=true; e.go.SetActive(true);
            e.go.transform.position=Route[0]; e.go.transform.localScale=Vector3.one*(e.boss?1.2f:e.miniBoss?1.05f:.68f);
            e.poison=0; e.flash=0; e.revealRemaining=0f; e.art.color=e.tint;
            if(e.boss){boss=e;}
            if(e.boss || e.miniBoss)BeginBossEntrance(e);
            enemies.Add(e); spawned++;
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
                e.alive=false;ClearEnemyPoison(e);kills++;stats.enemiesKilled++;
                if(e.miniBoss)stats.miniBossKills++;
                if(e.boss){stats.bossKills++;bossKilled=true;e.hp=0;}
                CreditAbilityEnergy(AbilityEnergyPerKill);
                int gain=Reward(e);
                Credit(gain);rewardAt=visualTime;PlaySfx(SfxEvent.Kill);
                PlayDnaGainVfx(e.go.transform.position,gain);
                PlayDissolveVfx(e.go.transform.position,e.boss||e.miniBoss,e.tint); UpdateHUD();
            }
        }
        void Update()
        {
            if(Screen.width!=sw || Screen.height!=sh || safe!=Screen.safeArea) FitScreen();
            if (TickStartup()) return;
            visualTime+=Time.unscaledDeltaTime; AnimateSkin();AnimateResults();
            if(!testing && BackPressedThisFrame()) HandleBackNavigation();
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
            UpdateEntranceShake(Time.unscaledDeltaTime);
            AdvanceEffects(fxDt);
            if(uiDirty) { RefreshUI(); uiDirty=false; } TickHud(); TickUIUpgrade(); TickUIExpansion(fxDt); TickAudio(Time.unscaledDeltaTime);
        }
        void Simulate(float dt){
                stats.battleDuration+=dt;
                TickAbilities(dt);
                if(!waveActive) {
                    nextWaveTimer-=dt;
                    if(nextWaveTimer<=0 && (endlessMode || wave<TotalWaves)) {
                        wave++; waveCount=endlessMode?EndlessWaveEnemyCount(wave):4+wave*2+(wave>=2?DifficultyExtraWaveEnemies():0); spawned=0; spawnTimer=0; waveActive=true;
                        ShowWaveBanner(endlessMode?(L("SONSUZ DALGA ","ENDLESS WAVE ")+wave):(L("DALGA ","WAVE ")+wave+" / "+TotalWaves),gold);
                        UpdateHUD();
                    }
                } else {
                    spawnTimer-=dt;
                    if(spawned<waveCount && spawnTimer<=0 && CanSpawnEndlessEnemy()) { Spawn(); spawnTimer=(enemies[enemies.Count-1].kind==Strain.Swarm?.29f:spawnPeriod)*DifficultySpawnRateScale(); }
                }
                for(int i=enemies.Count-1;i>=0;i--) {
                    var e=enemies[i];
                    if(e.alive) {
                        if(e.poison>0){e.poison-=dt;Hit(e,EnemyPoisonDps(e)*dt,0,true);if(!e.alive){ClearEnemyPoison(e);e.go.SetActive(false);if(CanPoolEndlessEnemy())pool.Push(e);else Destroy(e.go);enemies.RemoveAt(i);continue;}}
                        e.distance+=e.speed*MiniBossSpeedMultiplier(e)*dt*(e.slowTime>0?.55f:1); e.slowTime-=dt;
                        MoveCell(e,i,dt);
                        
                        if(e.distance>=totalLength) { bool absorbed=false; if(e.boss){hp=0;stats.tookCoreDamage=true;}else if(shield>0){shield--;absorbed=true;PlaySfx(SfxEvent.ShieldBreak);}else{hp-=e.kind==Strain.Heavy?2:1;stats.tookCoreDamage=true;} hurtAt=visualTime; e.alive=false; ClearEnemyPoison(e); UpdateHUD(); PlayCoreDamageVfx(absorbed); }
                        else if(e.boss)BossAttack(e,dt);
                        else if(e.miniBoss)UpdateMiniBoss(e,dt);
                    }
                    if(!e.alive) { ClearEnemyPoison(e); e.go.SetActive(false); if(CanPoolEndlessEnemy())pool.Push(e);else Destroy(e.go); enemies.RemoveAt(i); }
                }
                foreach(var u in units) if(u!=null) {
                    u.cooldown=Mathf.Max(0,u.cooldown-dt*(u.gene==4?1.5f:1)*OvergrowthSpeedScale());
                    if(u.cooldown>0) continue;
                    var s=species[u.type]; Enemy target=SelectTargetForUnit(u);
                    if(target==null) continue;
                    u.cooldown=Interval(u);
                    float damage=Strike(u)*ComputeUnitDamageBonus(u,target)*OvergrowthDamageScale()*AdaptationDamageScale();
                    float slow=0f;
                    ApplySpeciesOnHit(u,target,ref slow);
                    if(s.slow>0 && target.kind==Strain.Swift)damage*=1.35f;
                    bool pierce=UnitPiercesArmor(u);
                    Vector2 hit=target.go.transform.position;
                    Vector2 aim=hit-(Vector2)u.go.transform.position;
                    u.aimDir=aim.sqrMagnitude>0.0001f?aim.normalized:Vector2.up;
                    PlayUnitAttackSfx(u.type,u.second>=0?UnitHybridId(u):-1);u.kick=.26f;AttackFx(u,hit,s.accent);
                    float hpBefore=target.hp;
                    Hit(target,damage,slow,pierce);
                    RecordDamage(u.type,Mathf.Max(0f,hpBefore-Mathf.Max(0f,target.hp)));
                    float splash=UnitSplashRadius(u);
                    if(splash>0) foreach(var e in enemies) if(e!=target && e.alive && Vector2.Distance(e.go.transform.position,hit)<splash){
                        float shBefore=e.hp;
                        Hit(e,damage*.6f,slow,pierce);
                        RecordDamage(u.type,Mathf.Max(0f,shBefore-Mathf.Max(0f,e.hp)));
                    }
                }
                if(hp<=0) Finish(false);
                else if(waveActive && spawned==waveCount && enemies.TrueForAll(e=>!e.alive)) {
                    waveActive=false;
                    if(!endlessMode && wave==TotalWaves)Finish(bossKilled);
                    else {
                        Notify(L("Dalga tamamlandı","Wave cleared"));
                        int bonus=waveIncome+(endlessMode?Mathf.Min(endlessWaveIncomeMaxBonus,(wave/3)*endlessWaveIncomeStep):0);bool gainedShield=false;
                        int passiveShield=0;
                        foreach(var cell in units)if(cell!=null){if(cell.gene==2)bonus+=10;bonus+=UnitWaveDna(cell);passiveShield+=(cell.gene==1?1:0)+UnitWaveShield(cell);}
                        if(passiveShield>0 && AddCappedShield(Mathf.Min(maxPassiveWaveShield,passiveShield))>0)gainedShield=true;
                        int heal=RegenHealForWave(wave);if(heal>0)hp=Mathf.Min(coreHealth+GetUpgradeLevel(0)*2,hp+heal);
                        if(gainedShield){PlayShieldVfx(core.transform.position);PlaySfx(SfxEvent.ShieldForm);}
                        Credit(bonus);rewardAt=visualTime;Vector2 corePos=core?(Vector2)core.transform.position:Route[Route.Length-1];PlayDnaGainVfx(corePos,bonus);PlayWaveClearVfx(corePos,wave,bonus);FlushIncrementalRunProgress();CheckBattleAchievements(persist: false);PersistIfDirty();nextWaveTimer=waveBreak;UpdateHUD();
                    }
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
                var c=f.art.color; c.a=f.opacity*(t<.15f?t/.15f:1f-(t-.15f)/.85f); f.art.color=c;
                if(t>=1) { Release(f); effects.RemoveAt(i); }
            }
        }
        #if UNITY_EDITOR
        static SaveData CreateIsolatedTestSave(int samples = 0)
        {
            var data = CreateDefaultSaveData();
            data.sound = false;
            data.samples = samples;
            return data;
        }
        readonly struct TestIsolationScope : IDisposable
        {
            readonly GenesisBattle owner;
            readonly SaveData prevSave;
            readonly bool prevSaveDirty;
            readonly int prevRegion;
            readonly Difficulty prevDifficulty;
            readonly bool prevEndless;
            readonly int prevDeckPage;
            readonly Phase prevPhase;
            readonly string prevPanel;
            readonly Lesson prevLesson;
            readonly bool resetBoardOnExit;
            readonly bool resetRegionOnExit;
            public TestIsolationScope(GenesisBattle owner, bool freshSave, int initialSamples, bool resetBoardOnExit, bool resetRegionOnExit)
            {
                this.owner = owner;
                this.resetBoardOnExit = resetBoardOnExit;
                this.resetRegionOnExit = resetRegionOnExit;
                owner.testScopeDepth++;
                prevSave = owner.save;
                prevSaveDirty = owner.saveDirty;
                prevRegion = owner.region;
                prevDifficulty = owner.difficulty;
                prevEndless = owner.endlessMode;
                prevDeckPage = owner.deckPage;
                prevPhase = owner.phase;
                prevPanel = owner.panel;
                prevLesson = owner.lesson;
                owner.saveDirty = false;
                if (freshSave) owner.save = CreateIsolatedTestSave(initialSamples);
            }
            public void Dispose()
            {
                if (owner == null) return;
                try
                {
                    owner.endlessMode = prevEndless;
                    owner.difficulty = prevDifficulty;
                    owner.deckPage = prevDeckPage;
                    owner.save = prevSave;
                    if (resetRegionOnExit) owner.PickRegion(prevRegion);
                    else if (resetBoardOnExit) owner.StartBattle();
                    owner.lesson = prevLesson;
                    if (owner.testScopeDepth == 1)
                    {
                        owner.phase = Phase.Menu;
                        owner.panel = "";
                    }
                    else
                    {
                        owner.phase = prevPhase;
                        owner.panel = prevPanel;
                    }
                    owner.saveDirty = prevSaveDirty;
                    owner.uiDirty = true;
                }
                finally
                {
                    owner.testScopeDepth = Mathf.Max(0, owner.testScopeDepth - 1);
                }
            }
        }
        TestIsolationScope BeginIsolatedTest(bool freshSave = true, int initialSamples = 0, bool resetBoardOnExit = true, bool resetRegionOnExit = false)
            => new TestIsolationScope(this, freshSave, initialSamples, resetBoardOnExit, resetRegionOnExit);
        public string VerifyColony(){
            string msg="";
            using(BeginIsolatedTest(freshSave: true, resetBoardOnExit: true)){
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
            }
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
            if(!CanSpawnEndlessVfx() && effects.Count>0){var old=effects[0];effects.RemoveAt(0);Release(old);}
            Effect e;
            if(free.Count>0)e=free.Pop();
            else {var go=Art("Pulse",glow,p,3,world.transform);var sr=go.GetComponent<SpriteRenderer>();if(!defaultSpriteMat)defaultSpriteMat=sr.sharedMaterial;e=new Effect{go=go,art=sr};}
            e.delay=0f;e.bend=0f;e.spin=0f;e.startScale=size;e.endScale=0f;e.additive=false;e.to=Vector2.zero;
            e.opacity=1f;e.art.enabled=true;e.art.sprite=glow;if(defaultSpriteMat)e.art.sharedMaterial=defaultSpriteMat;
            e.go.transform.localRotation=Quaternion.identity;e.time=0;e.duration=duration;e.shot=shot;e.art.color=c;e.from=p;
            e.go.transform.position=p;e.go.transform.localScale=Vector3.one*size;e.go.SetActive(true);effects.Add(e);return e;
        }
        void Shot(Vector2 from,Vector2 to,Color color)=>Rent(from,color,.52f,true,.22f).to=to;
        void Burst(Vector2 p,Color color,float size)=>Rent(p,color,.2f,false,.45f).to=new Vector2(size,0);
        void Finish(bool won)
        {
            if(phase!=Phase.Battle || (won && !bossKilled))return;
            PlaySfx(won?SfxEvent.Victory:SfxEvent.Defeat);
            phase=won?Phase.Won:Phase.Lost;
            RecordEndStats();
            if(won){
                save.totalWins++;
                RecordBiomeVictory(region,difficulty,wave);
                if(core) PlayVictoryVfx(core.transform.position);
            }else if(core){
                PlayDefeatDissolveVfx(core.transform.position);
            }
            if(!endlessMode)save.best=Mathf.Max(save.best,wave);
            int rewardAmt=endlessMode?ComputeEndlessSampleReward(wave,stats.enemiesKilled):Mathf.RoundToInt((earned/4+(won?15:0))*DifficultyRewardScale());
            save.samples+=rewardAmt;
            CheckBattleAchievements(persist: false);
            Persist();
            uiDirty=true;
        }
        int testScopeDepth;
        bool testing => testScopeDepth > 0;
        void MarkSaveDirty() { if (!testing) saveDirty = true; }
        void PersistIfDirty() { if (!testing && saveDirty) Persist(); }
        void Persist()
        {
            if (testing || save == null) return;
            save.version = CurrentSaveVersion;
            string json = JsonUtility.ToJson(save);
            string sig = ComputeSaveSignature(json);
            string prev = PlayerPrefs.GetString(SaveKey, "");
            string prevSig = PlayerPrefs.GetString(SaveChecksumKey, "");
            if (!string.IsNullOrEmpty(prev) && prev != json && TryParseValidSave(prev, prevSig, out _, out _))
            {
                PlayerPrefs.SetString(SaveBackupKey, prev);
                PlayerPrefs.SetString(SaveBackupChecksumKey, ComputeSaveSignature(prev));
            }
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.SetString(SaveChecksumKey, sig);
            if (string.IsNullOrEmpty(PlayerPrefs.GetString(SaveBackupKey, "")))
            {
                PlayerPrefs.SetString(SaveBackupKey, json);
                PlayerPrefs.SetString(SaveBackupChecksumKey, sig);
            }
            PlayerPrefs.Save();
            saveDirty = false;
        }
        bool BackPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
        internal bool HandleBackNavigation()
        {
            if (panel == "genes")
            {
                panel = ""; branch = -1; uiDirty = true; Sound();
                return true;
            }
            if (panel == "collection" && detail >= 0)
            {
                detail = -1; uiDirty = true; Sound();
                return true;
            }
            if (panel != "")
            {
                panel = ""; branch = -1; detail = -1; uiDirty = true; Sound();
                return true;
            }
            if (phase == Phase.Battle)
            {
                if (targetingAbility >= 0 || buying >= 0 || mergeFrom >= 0 || recycleConfirmSlot >= 0 || selected >= 0)
                {
                    targetingAbility = buying = mergeFrom = recycleConfirmSlot = selected = -1;
                    uiDirty = true; Sound();
                    return true;
                }
                phase = Phase.Paused; uiDirty = true; Sound();
                return true;
            }
            if (phase == Phase.Paused)
            {
                phase = Phase.Battle; uiDirty = true; Sound();
                return true;
            }
            if (phase == Phase.Won || phase == Phase.Lost)
            {
                endlessMode = false; panel = ""; phase = Phase.Menu; uiDirty = true; Sound();
                return true;
            }
            if (phase == Phase.Menu)
            {
                if (visualTime <= backExitUntil)
                {
                    if (!Application.isEditor) Application.Quit();
                    return true;
                }
                backExitUntil = visualTime + 2.0f;
                Notify(L("Çıkmak için tekrar geri tuşuna bas", "Press back again to exit"));
                Sound();
                return true;
            }
            return false;
        }
        internal void PauseBattleForBackground()
        {
            if (save == null) return;
            if (!testing && (phase == Phase.Battle || phase == Phase.Paused))
            {
                FlushIncrementalRunProgress();
                CheckBattleAchievements(persist: false);
            }
            if (phase == Phase.Battle)
            {
                targetingAbility = buying = mergeFrom = recycleConfirmSlot = -1;
                panel = "";
                phase = Phase.Paused;
                uiDirty = true;
            }
            if (!testing) PersistIfDirty();
        }
        void OnApplicationPause(bool paused)
        {
            if (!paused || testing || save == null) return;
            PauseBattleForBackground();
        }
        void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus || Application.isEditor || testing || save == null) return;
            PauseBattleForBackground();
        }
        void OnApplicationQuit()
        {
            if (testing || save == null) return;
            if (phase == Phase.Battle || phase == Phase.Paused)
            {
                FlushIncrementalRunProgress();
                CheckBattleAchievements(persist: false);
            }
            PersistIfDirty();
        }
        void Sound() { PlaySfx(SfxEvent.UiClick); }
        void WorldInput()
        {
            bool pressed=false; Vector2 pos=Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            if(Pointer.current!=null && Pointer.current.press.wasPressedThisFrame) { pressed=true; pos=Pointer.current.position.ReadValue(); }
#else
            if(Input.GetMouseButtonDown(0)) { pressed=true; pos=Input.mousePosition; }
#endif
            if(!pressed || panel!="" || pos.y<playRect.y+playRect.height*.216f-BattleHudInsetPixels || pos.y>playRect.y+playRect.height*.85f+BattleHudInsetPixels) return;
            if(!playRect.Contains(pos) || IsAbilityHudPress(pos)) return;
            Vector3 p=cam.ScreenToWorldPoint(new Vector3(pos.x,pos.y,10));
            if(targetingAbility>=0){CastAbilityAt(targetingAbility,p);return;}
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






