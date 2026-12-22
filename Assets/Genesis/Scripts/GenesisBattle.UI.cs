using System;
using UnityEngine;
using UnityEngine.UI;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        Canvas canvas;
        CanvasScaler scaler;
        RectTransform frame, content;
        Text status, resources, countdown;
        string panel = "";
        readonly Color ink=new Color(.025f,.065f,.105f,.97f);
        readonly Color edge=new Color(.09f,.24f,.28f,.98f);
        readonly Color mint=new Color(.37f,.95f,.82f);
        readonly Color gold=new Color(1,.77f,.39f);
        readonly Color white=new Color(.89f,.96f,.95f);
        Font font;
        void BuildUI()
        {
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go=new GameObject("Genesis interface",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas=go.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            scaler=go.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
            frame=Rect("Portrait frame",go.transform,Vector2.zero,new Vector2(1080,1920));
            ResizeUI();
        }
        void ResizeUI()
        {
            if (!scaler) return;
            scaler.scaleFactor = playRect.width / 1080f;
            frame.anchoredPosition = (playRect.center - new Vector2(sw, sh) * .5f) / scaler.scaleFactor;
            ApplyMenuHeight();
            ApplyBattleHudHeight();
            FitStartup();
        }

        const float StartupDuration = 2f;
        RectTransform startupPanel;
        RectTransform startupArtwork;
        float startupEndsAt;

        void ShowStartup()
        {
            var panelImage = UiBox("GENESIS startup", frame, Vector2.zero, Vector2.zero, Color.black);
            startupPanel = panelImage.rectTransform;
            startupArtwork = UiRect("Artwork", startupPanel, Vector2.zero, Vector2.zero);
            var logo = UiBox("GENESIS logo", startupArtwork, new Vector2(0f, 265f), new Vector2(820f, 200f), Color.white, false);
            logo.sprite = menuView && menuView.nodes.Length > 0 &&
                menuView.nodes[0].TryGetComponent<Image>(out var source) && source.sprite ? source.sprite : word;
            logo.preserveAspect = true;
            var nucleus = UiBox("Golden nucleus", startupArtwork, new Vector2(0f, -100f), new Vector2(670f, 450f), Color.white, false);
            nucleus.sprite = heart;
            nucleus.preserveAspect = true;
            FitStartup();
            startupEndsAt = Time.realtimeSinceStartup + StartupDuration;
        }

        void FitStartup()
        {
            if (!startupPanel) return;
            startupPanel.sizeDelta = new Vector2(sw, sh) / scaler.scaleFactor;
            startupPanel.anchoredPosition = -frame.anchoredPosition;
            startupArtwork.anchoredPosition = frame.anchoredPosition;
        }

        bool TickStartup()
        {
            if (!startupPanel) return false;
            if (Time.realtimeSinceStartup < startupEndsAt) return true;
            startupPanel.gameObject.SetActive(false);
            Destroy(startupPanel.gameObject);
            startupPanel = startupArtwork = null;
            return false;
        }

        // Preserve authored groups and sizes while distributing vertical space inside the safe area.
        readonly System.Collections.Generic.List<MenuElement> menuElements = new();
        MenuLayoutMode menuLayoutMode;

        enum MenuZone { Center, Top, Bottom, Hero, Viewport, FullscreenScrim }
        enum MenuLayoutMode { Standard, MainMenu, Compact, Scroll, Results, Pause, Adaptation }

        struct MenuElement
        {
            public RectTransform rect;
            public Vector2 position, size;
            public MenuZone zone;
        }

        void CaptureMenuLayout()
        {
            menuElements.Clear();
            if (!content || (phase == Phase.Battle && panel == "")) return;
            var page = premiumPageRoot ? premiumPageRoot : content;

            bool isMainMenu = phase == Phase.Menu && panel == "";
            bool isPause = phase == Phase.Paused;
            bool isAdaptation = panel == "genes";
            bool isResults = phase == Phase.Won || phase == Phase.Lost;
            bool isScroll = false;

            foreach (Transform child in page)
            {
                if (child is RectTransform r && r.gameObject.activeSelf && r.TryGetComponent<ScrollRect>(out _))
                {
                    isScroll = true;
                    break;
                }
            }

            menuLayoutMode = isMainMenu ? MenuLayoutMode.MainMenu
                : isPause ? MenuLayoutMode.Pause
                : isAdaptation ? MenuLayoutMode.Adaptation
                : isResults ? MenuLayoutMode.Results
                : panel == "biomes" || panel == "settings" ? MenuLayoutMode.Compact
                : isScroll ? MenuLayoutMode.Scroll
                : MenuLayoutMode.Standard;

            foreach (Transform child in page)
            {
                if (child is not RectTransform rect || !rect.gameObject.activeSelf ||
                    rect.anchorMin != Vector2.one * .5f || rect.anchorMax != rect.anchorMin) continue;

                bool isBackdrop = rect.name == "Backdrop" ||
                    (rect.sizeDelta.x >= 1079f && rect.sizeDelta.y >= 1919f &&
                     Mathf.Abs(rect.anchoredPosition.y) < 1f && rect.TryGetComponent<Image>(out var bImg) && !bImg.sprite);

                if (isBackdrop)
                {
                    if (isPause || isAdaptation)
                    {
                        menuElements.Add(new MenuElement
                        {
                            rect = rect,
                            position = rect.anchoredPosition,
                            size = rect.sizeDelta,
                            zone = MenuZone.FullscreenScrim
                        });
                    }
                    else if (rect.TryGetComponent<Image>(out var bgImg))
                    {
                        bgImg.enabled = false;
                        bgImg.raycastTarget = false;
                    }
                    continue;
                }

                MenuZone zone;
                float py = rect.anchoredPosition.y;
                if (rect.TryGetComponent<ScrollRect>(out _))
                    zone = MenuZone.Viewport;
                else if (isPause)
                    zone = MenuZone.Center;
                else if (isMainMenu)
                    zone = py >= 460f ? MenuZone.Top : py > -120f ? MenuZone.Hero : MenuZone.Bottom;
                else if (isResults)
                    zone = py >= 670f ? MenuZone.Top : py <= -420f ? MenuZone.Bottom : MenuZone.Center;
                else if (isScroll)
                    zone = py >= 620f ? MenuZone.Top : py <= -740f ? MenuZone.Bottom : MenuZone.Center;
                else
                    zone = py >= 680f ? MenuZone.Top : py <= -740f ? MenuZone.Bottom : MenuZone.Center;

                menuElements.Add(new MenuElement
                {
                    rect = rect,
                    position = rect.anchoredPosition,
                    size = rect.sizeDelta,
                    zone = zone
                });
            }
            ApplyMenuHeight();
            ApplyBattleHudHeight();
        }

        void ApplyMenuHeight()
        {
            if (!scaler || scaler.scaleFactor <= 0f) return;
            float scale = scaler.scaleFactor;
            float safeHeight = safe.height > 0f ? safe.height : sh;
            float extra = Mathf.Max(0f, safeHeight / scale - 1920f);
            float halfExtra = extra * 0.5f;

            float topShift, botShift, heroShift = 0f, viewportGrow = 0f;
            if (menuLayoutMode == MenuLayoutMode.MainMenu)
            {
                topShift = halfExtra * .9f;
                heroShift = halfExtra * .35f;
                botShift = halfExtra * .45f;
            }
            else if (menuLayoutMode == MenuLayoutMode.Compact)
            {
                topShift = botShift = 0f;
            }
            else if (menuLayoutMode == MenuLayoutMode.Scroll)
            {
                float edgeShift = halfExtra * 0.85f;
                topShift = edgeShift;
                botShift = edgeShift;
                viewportGrow = edgeShift * 2f;
            }
            else
            {
                float edgeShift = Mathf.Min(halfExtra * 0.60f, 130f);
                topShift = edgeShift;
                botShift = edgeShift;
            }

            foreach (var element in menuElements)
            {
                if (!element.rect) continue;
                var pos = element.position;
                var size = element.size;
                switch (element.zone)
                {
                    case MenuZone.FullscreenScrim:
                        size = new Vector2(sw / scale + 16f, sh / scale + 16f);
                        pos = -frame.anchoredPosition;
                        break;
                    case MenuZone.Top:
                        pos.y += topShift;
                        break;
                    case MenuZone.Hero:
                        pos.y += heroShift;
                        break;
                    case MenuZone.Bottom:
                        pos.y -= botShift;
                        break;
                    case MenuZone.Viewport:
                        size.y += viewportGrow;
                        break;
                }
                element.rect.anchoredPosition = pos;
                element.rect.sizeDelta = size;
            }
            if (hero)
                for (int i = 0; i < floaters.Length; i++)
                    if (floaters[i]) origins[i] = floaters[i].anchoredPosition;
        }
        RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size)
        {
            if(binding!=null){
                if(binding.nodes==null || cursor>=binding.nodes.Length || !binding.nodes[cursor]){
                    Debug.LogError("[GenesisScreen] Binding drift on '"+binding.name+"' at cursor "+cursor+" (expected '"+name+"').");
                    cursor++;
                }else return binding.nodes[cursor++];
            }
            var go=new GameObject(name,typeof(RectTransform)); var r=go.GetComponent<RectTransform>();
            r.SetParent(parent,false); r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);
            r.pivot=new Vector2(.5f,.5f); r.anchoredPosition=pos; r.sizeDelta=size;
#if UNITY_EDITOR
            captureNodes?.Add(r);
#endif
            return r;
        }
        Image Box(Transform parent,Vector2 pos,Vector2 size,Color color)
        {
            var r=Rect("Panel",parent,pos,size);
            if(binding){
                if(!r.TryGetComponent<Image>(out var existingImg)){
                    Debug.LogError("[GenesisScreen] Expected Image on '"+binding.name+"' node "+Mathf.Max(0,cursor-1)+" ('"+r.name+"').");
                    return r.gameObject.AddComponent<Image>();
                }
                return existingImg;
            }
            var im=r.gameObject.AddComponent<Image>();
            im.color=color; return im;
        }
        Text Label(Transform parent,string text,Vector2 pos,Vector2 size,int fontSize,Color color,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var r=Rect("Label",parent,pos,size);
            if(binding){
                if(!r.TryGetComponent<Text>(out var existing)){
                    Debug.LogError("[GenesisScreen] Expected Text on '"+binding.name+"' node "+Mathf.Max(0,cursor-1)+" ('"+r.name+"').");
                    existing=r.gameObject.AddComponent<Text>(); existing.font=font; existing.fontSize=fontSize; existing.color=color; existing.alignment=align; existing.text=text;
                    return existing;
                }
                existing.text = binding.Caption(existing, text);
                return existing;
            }
            var t=r.gameObject.AddComponent<Text>();
            t.font=font; t.fontSize=fontSize; t.color=color; t.alignment=align; t.text=text;
            t.raycastTarget=false; t.horizontalOverflow=HorizontalWrapMode.Wrap; t.verticalOverflow=VerticalWrapMode.Overflow; return t;
        }
        void ButtonAt(Transform parent,string title,Vector2 pos,Vector2 size,Action action,Color? color=null)
        {
            var im = Box(parent, pos, size, color ?? edge);
            if (!binding) { im.sprite = valve; im.color = Color.white; }
            GetOrAdd<TouchValve>(im.gameObject);
            var b = GetOrAdd<Button>(im.gameObject);
            b.targetGraphic=im; b.onClick.AddListener(()=>action());
            Label(im.transform,title,Vector2.zero,size- new Vector2(12,4),30,white);
        }
        Image Icon(Transform parent,int index,Vector2 pos,float size)
        {
            var r=Rect("Species portrait",parent,pos,Vector2.one*size);
            if(binding){
                if(!r.TryGetComponent<Image>(out var existingImg)){
                    Debug.LogError("[GenesisScreen] Expected Image (Icon) on '"+binding.name+"' node "+Mathf.Max(0,cursor-1)+" ('"+r.name+"').");
                    return r.gameObject.AddComponent<Image>();
                }
                return existingImg;
            }
            var im=r.gameObject.AddComponent<Image>(); im.sprite=cells[index]; im.preserveAspect=true; im.raycastTarget=false;return im;
        }
        GenesisPagePresentation premiumPage;
        RectTransform premiumPageRoot;

        void FinishPremiumPage()
        {
            if (!premiumPage || !premiumPageRoot) return;
            premiumPage.ApplyLayout(premiumPageRoot, binding, panel == "collection" && detail >= 6);
            // Destroy duplicate legacy node clones on the live runtime instance (prefab asset untouched).
            // Never destroy premiumPageRoot or any non-node runtime child (GenesisScreen sits directly on Layout).
            if (binding && binding.nodes != null)
            {
                for (int i = 0; i < binding.nodes.Length; i++)
                {
                    var node = binding.nodes[i];
                    if (node && node.parent == content && node != premiumPageRoot)
                    {
                        node.gameObject.SetActive(false);
                        Destroy(node.gameObject);
                    }
                }
            }
        }


        void RefreshUI()
        {
            menuElements.Clear();
            if(!SelectView())return;
            premiumPage = binding ? binding.GetComponent<GenesisPagePresentation>() : null;
            premiumPageRoot = null;
            if(panel=="biomes")ChooseBiome();
            else if(panel!="") SubPanel();
            else if(phase==Phase.Menu) MenuUI();
            else if(phase==Phase.Won || phase==Phase.Lost) EndUI();
            else if(phase==Phase.Paused) PauseUI();
            else BattleUI();
            FinishPremiumPage();
            CaptureMenuLayout();
            RestoreAchievementScroll();
            premiumPage = null;
            if(binding && binding.nodes!=null && cursor!=binding.nodes.Length)
                Debug.LogWarning("[GenesisScreen] Node count mismatch on '"+binding.name+"': consumed "+cursor+" / "+binding.nodes.Length);
        }
        string SpeciesTitle(Unit u)
        {
            string n=save.english?species[u.type].englishName:species[u.type].turkishName;
            return u.second<0?n:n+" + "+(save.english?species[u.second].englishName:species[u.second].turkishName);
        }
        void PauseUI()
        {
            Box(content,Vector2.zero,new Vector2(1080,1920),new Color(.018f,.045f,.08f,.86f));
            Label(content,L("Duraklatıldı","Paused"),new Vector2(0,220),new Vector2(950,110),60,white);
            ButtonAt(content,L("Devam et","Resume"),new Vector2(0,70),new Vector2(620,100),()=>{phase=Phase.Battle;uiDirty=true;});
            ButtonAt(content,L("Yeniden başlat","Restart"),new Vector2(0,-60),new Vector2(620,100),()=>{
                bool wasEndless=endlessMode;
                FlushRunProgressBeforeExit();
                if(wasEndless)StartEndless(region);
                else StartBattle();
            });
            ButtonAt(content,L("Ana menü","Main menu"),new Vector2(0,-190),new Vector2(620,100),()=>{
                FlushRunProgressBeforeExit();endlessMode=false;phase=Phase.Menu;uiDirty=true;
            });
        }
        void SubPanel(){
            Box(content,Vector2.zero,new Vector2(1080,1920),new Color(.006f,.048f,.086f,.86f));
            if(panel=="achievements"){
                Title(L("BAŞARIMLAR","ACHIEVEMENTS"),816,54,white);
                Title(L("Koloni başarılarını takip et","Track your colony milestones"),750,26,mint);
                BuildAchievementsUI();
                return;
            }
            if(panel=="encyclopedia"){
                Title(L("ANSİKLOPEDİ","ENCYCLOPEDIA"),816,54,white);
                Title(L("Türler, melezler ve düşmanlar","Species, hybrids and threats"),750,26,mint);
                BuildEncyclopediaUI();
                return;
            }
            if(panel=="settings"){
                Title(L("Ayarlar","Settings"),665,70,white);
                ActionKey(save.english?"English":"Türkçe",4,0,375,795,155,()=>{save.english=!save.english;Persist();uiDirty=true;});
                ActionKey(L("Müzik","Music")+Toggle(!save.muteMusic),10,0,152,795,155,()=>{save.muteMusic=!save.muteMusic;SyncMusicMute();Persist();uiDirty=true;});
                ActionKey(L("Efektler","Effects")+Toggle(save.sound),12,0,-71,795,155,()=>{save.sound=!save.sound;Persist();uiDirty=true;});
                ActionKey(L("Titreşim","Vibration")+Toggle(save.haptic),13,0,-294,795,155,()=>{save.haptic=!save.haptic;Persist();uiDirty=true;});
            }else if(panel=="collection")Archive();else Tree();
            ActionKey(L("Geri","Back"),15,0,-825,498,126,()=>{if(detail>=0)detail=-1;else panel="";branch=-1;uiDirty=true;});
            if(panel=="settings")BuildModernSettings();
            else if(panel=="collection")BuildExpandedArchive();
            else if(panel=="upgrade")BuildPermanentUpgradesUI();
        }
        string Toggle(bool v)=>v?L("  ·  Açık","  ·  On"):L("  ·  Kapalı","  ·  Off");
        int branch=-1;
        static readonly string[] tr={"Saldırı","Savunma","Enerji","Zehir","Hız","Ortak yaşam"};
        static readonly string[] en={"Attack","Defense","Energy","Venom","Speed","Symbiosis"};
        string Gene(int i)=>save.english?en[i]:tr[i];
        static readonly string[] perkTR={"+%45 vuruş hasarı","Her dalga sonunda bir kalkan","+10 DNA her dalga sonunda","2 sn boyunca saniyede 6 hasar","+%50 saldırı hızı","Yakında bir dost varsa +%60 hasar"};
        static readonly string[] perkEN={"+45% hit damage","One shield after every wave","+10 DNA after every wave","6 damage per second for 2 s","+50% attack speed","+60% damage near an ally"};
        void ApplyGene(Unit u,int j){
            u.gene=j;u.bloom=1;
            u.organ=Art("Adaptation",glyph[8+j],Vector2.zero,3,u.go.transform);
            u.organ.transform.localPosition=new Vector3(-.23f,.23f,0);u.organ.transform.localScale=Vector3.one*.28f;
            u.organ.GetComponent<SpriteRenderer>().color=j%2==0?gold:mint;
            var tissue=Art("Evolved membrane",membrane,Vector2.zero,0,u.go.transform);
            tissue.transform.localPosition=Vector3.zero;tissue.transform.localScale=Vector3.one*(1.09f+j*.024f);
            tissue.GetComponent<SpriteRenderer>().color=Color.HSVToRGB(.135f*j+.08f,.72f,1);
        }
        void Tree(){
            bool inBattle=panel=="genes";
            Title(L("Evrim","Evolution"),790,57,white);
            Title(inBattle?SpeciesTitle(units[selected])+"    /    "+dna+" DNA":L("Hücre başına bir dal seç","Choose one branch per cell"),713,33,gold);
            Picture(content,glow,0,222,895,895,new Color(.1f,.85f,.76f,.23f));
            Picture(content,membrane,0,222,560,560,mint);
            Picture(content,inBattle?UnitVisualSprite(units[selected]):heart,0,222,inBattle?276:440,286,Color.white);
            for(int i=0;i<6;i++){
                int id=i;float a=i*Mathf.PI/3+Mathf.PI/6;float x=Mathf.Cos(a)*370,y=230+Mathf.Sin(a)*359;
                ActionKey("",8+i,x,y,198,132,()=>{branch=id;uiDirty=true;},branch==i);
                var label = Title(Gene(i),y-105,32,i==branch?gold:white,x,315);
                if(inBattle) label.color = binding ? binding.Tint(label, i==branch?gold:white) : (i==branch?gold:white);
            }
            Title(branch<0?L("Bir dalı incele","Explore a branch"): (save.english?perkEN:perkTR)[branch],-367,36,mint);
            if(inBattle){
                var u=units[selected];
                Title(u.gene>=0?Gene(u.gene):dna<evolutionCost?L("Yetersiz DNA","Insufficient DNA"):L("Seçim bu savaş boyunca kalır","Lasts for this battle"),-473,32,gold);
                var evolve=ActionKey(L("Evrim","Evolve")+"  ·  "+evolutionCost+" DNA",3,0,-622,776,149,()=>{
                    adaptations++;dna-=evolutionCost;stats.dnaSpent+=evolutionCost;ApplyGene(u,branch);PlayMutationVfx(Slots[selected],branch);PlaySfx(SfxEvent.Evolve);branch=-1;panel="";CheckBattleAchievements(persist: false);uiDirty=true;
                },true);
                evolve.gameObject.SetActive(u.gene<0 && dna>=evolutionCost && branch>=0);
            }else{
                Title(L("Çekirdek  ","Core  ")+save.coreLevel+" / 5     ·     "+save.samples+L(" örnek"," samples"),-490,35,gold);
                ActionKey(save.coreLevel>=5?L("En üst seviye","Max level"):L("Geliştir  ·  20 örnek","Upgrade  ·  20 samples"),6,0,-632,801,143,()=>{
                    if(save.samples>=20&&save.coreLevel<5){save.samples-=20;save.coreLevel++;Persist();uiDirty=true;}
                });
            }
        }
        string NameAt(int i)=>i<3?(save.english?species[i].englishName:species[i].turkishName):i==3?"Mira":i==4?"Lümen":"Aster";
        string Rarity(int i)=>i>=3?L("Melez","Hybrid"):i==0?L("Yaygın","Common"):i==1?L("Nadir","Rare"):L("Destansı","Epic");
        void Archive(){
            Title(L("B İ Y O A R Ş İ V","B I O A R C H I V E"),787,55,white);
            if(detail<0){
                Title(L("Temel türler","Foundation species"),640,36,mint);
                for(int i=0;i<6;i++){
                    int id=i;float x=(i%3-1)*342,y=i<3?376:-255;bool locked=i>=3&&(save.hybrids&(1<<(i-3)))==0;
                    var a=Box(content,new Vector2(x,y),new Vector2(332,342),new Color(.04f,.32f,.37f,.62f));a.sprite=membrane;
                    var b=GetOrAdd<Button>(a.gameObject);b.targetGraphic=a;GetOrAdd<TouchValve>(a.gameObject);
                    b.onClick.AddListener(()=>{detail=id;uiDirty=true;});
                    var mixed=i<3?null:MixedArt(i-3);
                    Picture(a.transform,mixed?mixed:cells[i<3?i:(i+1)%3],0,0,232,232,locked?Color.black:Color.white);
                    if(i>=3)Picture(a.transform,cells[(i+2)%3],60,23,148,148,locked?Color.black:Color.white).gameObject.SetActive(!mixed);
                    Title(locked?"?":NameAt(i),y-203,36,white,x,330);
                    Title(locked?L("Kilitli","Locked"):Rarity(i),y-263,28,gold,x,327);
                }
                Title(L("Melezler","Hybrids"),0,36,mint);
                Title(L("Farklı türleri birleştirerek keşfet","Merge different species to discover hybrids"),-636,31,mint);return;
            }
            bool hybrid = detail >= BaseSpeciesCount;
            int hybridId = detail - BaseSpeciesCount;
            bool known = !hybrid || IsHybridDiscovered(hybridId);
            int k = detail, other = 0;
            if (hybrid && !HybridRecipePair(hybridId, out k, out other)) return;
            var s = species[k];
            var art = hybrid ? MixedArt(hybridId) : null;
            Title((known ? (hybrid ? HybridName(hybridId) : SpeciesNameById(k)) : "???") +
                "   /   " + (hybrid ? L("Melez", "Hybrid") : L("Temel Tür", "Base Species")), 653, 43, gold);
            Picture(content,membrane,0,378,441,441,mint);
            Picture(content,art?art:cells[k % cells.Length],0,378,355,355,known?Color.white:Color.black);
            Picture(content,cells[other % cells.Length],100,421,204,204,known?Color.white:Color.black).gameObject.SetActive(hybrid && !art);
            Title(known ? (hybrid ? HybridNote(hybridId) : SpeciesTraitLine(k, s)) : L("Henüz keşfedilmedi","Undiscovered"),101,37,white);
            var sample=new Unit{type=k,second=hybrid?other:-1,tier=hybrid?2:1};
            Title(L("Hasar       /       Atış/sn       /       Menzil","Damage       /       Hits/s       /       Range"),-34,34,mint);
            float damage=s.damage*power[sample.tier]+(hybrid?species[other].damage*.35f:0);
            Title(known?damage.ToString("0.#")+"             "+(1/Interval(sample)).ToString("0.00")+"             "+(s.range+.11f*(sample.tier-1)).ToString("0.##"):"—          —          —",-115,43,white);
            Title(known?L("Keşfedildi","Discovered"):L("Keşif koşulu","Discovery condition"),-264,34,gold);
            Title(hybrid?HybridRecipe(hybridId):L("Başlangıç türü","Starter species"),-346,39,white);
            Title(hybrid?L("Eş seviyede birleştir. Hedef tür ana gövde olur.","Merge equal tiers. The target is the base."):L("Tüm biyomlarda kullanılabilir","Available in all biomes"),-435,29,mint);
            Title(L("Önerilen evrim","Suggested evolution"),-565,30,gold);
            Title(known?Gene(k % 3)+"   ·   "+Gene(k % 3 + 3):"—",-646,36,white);
        }
    }
}
