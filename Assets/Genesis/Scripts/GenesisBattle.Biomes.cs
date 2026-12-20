using UnityEngine;
using UnityEngine.UI;

namespace Genesis {
 public sealed partial class GenesisBattle {
    GenesisScreen originalBoard;
    int region,kills,merges,adaptations;
    Mesh channelMesh;
    readonly Transform[] niches=new Transform[8], rims=new Transform[8];
    readonly Transform[] flow=new Transform[6];
    Text rewardText;
    int lastReward,reward;
    float rewardStart;

    Sprite BoardSprite(Sprite sprite){
        if(!sprite || Mathf.Abs(sprite.bounds.size.x-1)<.001f || sprite.packed)return sprite;
        return Sprite.Create(sprite.texture,sprite.rect,Vector2.one*.5f,Mathf.Max(sprite.rect.width,sprite.rect.height),0,SpriteMeshType.FullRect);
    }
    void OverrideArt(){
        ciliumArt=BoardSprite(ciliumArt);sporeArt=BoardSprite(sporeArt);vesperArt=BoardSprite(vesperArt);
        enemyArt=BoardSprite(enemyArt);bossArt=BoardSprite(bossArt);
        miraArt=BoardSprite(miraArt);lumenArt=BoardSprite(lumenArt);asterArt=BoardSprite(asterArt);
        if(ciliumArt)cells[0]=ciliumArt;
        if(sporeArt)cells[1]=sporeArt;
        if(vesperArt)cells[2]=vesperArt;
        if(enemyArt)cells[3]=enemyArt;
    }
    Sprite MixedArt(int i)=>visuals?visuals.GetHybrid(i):(i==0?miraArt:i==1?lumenArt:i==2?asterArt:null);
    GenesisScreen Board(int index)=>index==1?volcanic:index==2?crystal:originalBoard;
    Sprite Landscape(int index)=>index==1?volcanicBackground:index==2?crystalBackground:abyssBackground;
    string RegionName(int index)=>index==0?L("Abisal Akıntı","Abyssal Current"):index==1?L("Volkanik Yarık","Volcanic Rift"):L("Kristal Koloni","Crystal Colony");
    string Trait(int index)=>index==0?L("Dengeli akıntı  ·  Standart menzil","Balanced current  ·  Standard range"):
        index==1?L("Boss dışı hız +%15   /   Spor hasarı +%25","Non-boss speed +15%   /   Spore damage +25%"):
        L("Menzil +0,4   /   Zırhlıların canı +%30","Range +0.4   /   Armored health +30%");
    void FitBackdrop(SpriteRenderer bg){
        var size=bg.sprite.bounds.size;
        // Include asymmetric cutouts on either edge and leave room for parallax.
        float width = 2f * Mathf.Max(playRect.center.x, sw - playRect.center.x);
        float height = 2f * Mathf.Max(playRect.center.y, sh - playRect.center.y);
        float cover = Mathf.Max(width / size.x, height / size.y) * 16f / playRect.height;
        driftBaseScale = Vector3.one * (1.08f * cover);
        drift.localScale = driftBaseScale;
    }
    Vector3 coreDesignScale = Vector3.one;
    Color coreDesignColor = Color.white;

    void ApplyBoardDesign(GenesisScreen screen, SpriteRenderer background)
    {
        background.sprite = screen.Artwork(screen.background, background.sprite);
        background.color = screen.Tint(screen.background, background.color);
        FitBackdrop(background);
        var nucleus = screen.nucleus;
        var size = nucleus.rectTransform.sizeDelta;
        coreDesignScale = new Vector3(size.x / 267f, size.y / 178f, 1);
        coreDesignColor = screen.Tint(nucleus, Color.white);
        coreArt.sprite = nucleus.sprite ? nucleus.sprite : heart;
        for (int i = 0; i < screen.sockets.Length; i++)
        {
            var socket = screen.sockets[i];
            if (!socket.TryGetComponent<Image>(out var image)) continue;
            var ring = rims[i].GetComponent<SpriteRenderer>();
            ring.color = screen.Tint(image, new Color(.55f, .92f, 1, .68f));
            ring.sprite = screen.Artwork(image, membrane);
            var dimensions = socket.sizeDelta / 194f;
            var scale = new Vector3(dimensions.x, dimensions.y, 1);
            rims[i].localScale = scale * 1.62f;
            niches[i].localScale = scale * 1.65f;
        }
    }

    void ApplyBackdrop(SpriteRenderer bg){
        var art=Landscape(region);
        if(art){bg.sprite=art;bg.color=new Color(0.84f,0.86f,0.90f,1f);}
        FitBackdrop(bg);
    }
    void PickRegion(int index){
        panel="";region=index;
        var next=Board(index);
        if(next!=battleView){
            battleView=next;
            if(cachedBattleRoot){
                if(activeScreenRoot==cachedBattleRoot)activeScreenRoot=null;
                if(content==cachedBattle){content=null;fade=null;}
                cachedBattleRoot.gameObject.SetActive(false);Destroy(cachedBattleRoot.gameObject);
            }else if(cachedBattle){
                if(content==cachedBattle){content=null;fade=null;}
                cachedBattle.gameObject.SetActive(false);Destroy(cachedBattle.gameObject);
            }
            cachedBattleRoot=null;cachedBattle=null;
            for(int i=0;i<Slots.Length;i++){
                Slots[i]=next.sockets[i].anchoredPosition/120;
                var p=Slots[i];
                residents[i].go.transform.position=new Vector3(p.x,p.y,1);
                niches[i].position=new Vector3(p.x,p.y,-2);rims[i].position=new Vector3(p.x,p.y,-1);
            }
            Route=(Vector2[])next.channel.Route.Clone();
            var end=next.nucleus.rectTransform.anchoredPosition/120;
            Route[Route.Length-1]=end;
            core.transform.position=new Vector3(end.x,end.y,2);
            aura.position=new Vector3(end.x,end.y,-1);
            BuildPath();ShapeCurrent();
        }
        ApplyAtmosphereBiome(region);
        ApplyBiomeAmbience(region);
        StartBattle();
    }
    void ShapeCurrent(){
        Color tint = battleView.channel.color;
        using (var ribbon = new VertexHelper())
        {
            GenesisChannel.BuildRibbon(path, tint, 1f, ribbon);
            ribbon.FillMesh(channelMesh);
        }
        tint.a = .30f;
        for(int i=0;i<flow.Length;i++){
            if(!flow[i])flow[i]=Art("Current",glow,Vector2.zero,-2,world.transform).transform;
            flow[i].localScale=Vector3.one*(.13f+.045f*(i%3));flow[i].GetComponent<SpriteRenderer>().color=tint;
        }
    }
    void AttackFx(Unit unit,Vector2 end,Color color){
        if(visuals){PlayAttackVfx(unit,end,color);return;}
        AttackFxLegacy(unit,end,color);
    }
    void AttackFxLegacy(Unit unit,Vector2 end,Color color){
        Vector2 start=unit.go.transform.position;
        if(unit.type==0){
            var e=Rent(start,color,.55f,true,.15f);e.to=end;
            var dir=end-start;
            e.go.transform.localScale=new Vector3(1.1f,.22f,1);
            e.go.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
        }else if(unit.type==1){
            Shot(start,end,color);
            var wavelet=Rent(end,color,.14f,false,.38f);wavelet.art.sprite=membrane;
            wavelet.to=new Vector2(1.98f,0);
        }else{
            for(int j=-1;j<=1;j+=2){
                var e=Rent(start,color,.46f,true,.3f);e.to=end;e.bend=j*.16f;
            }
        }
    }
    void Flourish(Vector2 p,Color c,bool evolve){
        for(int i=0;i<8;i++){
            float a=i*Mathf.PI*.25f;Vector2 tip=p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(evolve?1.3f:1);
            var e=Rent(evolve?p:tip,i%2==0?gold:c,.32f,true,.52f);
            e.to=evolve?tip:p;e.bend=.23f;
        }
        var ring=Rent(p,c,.1f,false,.67f);ring.art.sprite=membrane;ring.to=new Vector2(2.28f,0);
    }
    void ChooseBiome(){
        Box(content,Vector2.zero,new Vector2(1080,1920),new Color(.008f,.041f,.086f,.8f));
        Title(L("B İ Y O M L A R","B I O M E S"),790,55,white);
        Title(L("Koloninin yaşam alanını seç","Choose your colony's habitat"),679,33,mint);
        for(int i=0;i<3;i++){
            int index=i;float y=426-i*410;
            var board=Board(i);var tone=board.channel.color;tone.a=1;
            Picture(content,glow,0,y,1010,490,new Color(tone.r,tone.g,tone.b,.33f));
            Title("0"+(i+1),y+126,31,tone);
            var button=ActionKey(RegionName(i),1,0,y,841,165,()=>PickRegion(index),true);
            button.color=i==0?Color.white:i==1?new Color(1,.61f,.49f):new Color(.83f,.66f,1);
            Title(Trait(i),y-127,32,white);
        }
        ActionKey(L("Geri","Back"),15,0,-790,485,126,()=>{panel="";uiDirty=true;});
        BuildBiomeProgressionUI();
    }
    void EndUI(){
        bool won=phase==Phase.Won;
        Color tone=won?mint:new Color(1,.57f,.43f);
        Box(content,Vector2.zero,new Vector2(1080,1920),new Color(.008f,.04f,.074f,.9f));
        Title(RegionName(region),780,37,tone);
        Picture(content,glow,0,513,685,620,new Color(tone.r,tone.g,tone.b,.35f));
        Picture(content,membrane,0,513,395,395,tone);
        Picture(content,heart,0,513,419,279,won?Color.white:new Color(.73f,.43f,.45f));
        Title(won?L("Koloni yaşadı","Colony survived"):L("Çekirdek düştü","Core lost"),241,66,white);
        Title(L("Dalga  ","Wave  ")+wave+" / "+TotalWaves+"     ·     "+L("Çekirdek  ","Core  ")+Mathf.Max(0,hp),125,36,tone);
        Title(L("Elenen","Defeated"),-24,31,mint,-330,305);Title(L("Birleşme","Merges"),-24,31,mint,0,305);Title(L("Evrim","Evolutions"),-24,31,mint,330,305);
        Title(kills.ToString(),-102,52,white,-330,305);Title(merges.ToString(),-102,52,white,0,305);Title(adaptations.ToString(),-102,52,white,330,305);
        reward=endlessMode?ComputeEndlessSampleReward(wave,stats.enemiesKilled):Mathf.RoundToInt((earned/4+(won?15:0))*DifficultyRewardScale());lastReward=-1;rewardStart=visualTime;
        rewardText=Title("+"+reward+L(" örnek"," samples"),-284,52,gold);
        ActionKey(L("Tekrar başla","Restart"),1,0,-526,745,167,()=> { if(endlessMode) StartEndless(region); else StartBattle(); },true);
        ActionKey(L("Ana menü","Main menu"),15,0,-748,605,130,()=>{endlessMode=false;phase=Phase.Menu;uiDirty=true;});
        BuildEnhancedEndUI(won);
    }
    void AnimateResults(){
        if(phase==Phase.Battle && panel==""){
            for(int i=0;i<flow.Length;i++)flow[i].position=Along(Mathf.Repeat(visualTime*.52f+i*totalLength/flow.Length,totalLength));
        }
        if(!rewardText || (phase!=Phase.Won && phase!=Phase.Lost))return;
        float t=Mathf.Clamp01((visualTime-rewardStart)*.91f);int value=Mathf.RoundToInt(reward*(1-(1-t)*(1-t)));
        if(value!=lastReward){rewardText.text="+"+value+L(" örnek"," samples");lastReward=value;}
        rewardText.transform.localScale=Vector3.one*(1+.13f*Mathf.Sin(t*Mathf.PI));
    }
 }
}
