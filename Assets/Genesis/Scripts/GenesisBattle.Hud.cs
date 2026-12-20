using UnityEngine;
using UnityEngine.UI;
namespace Genesis {
 public sealed partial class GenesisBattle {
    int buying=-1,shield,detail=-1;
    Enemy boss;
    float noticeUntil,hurtAt=-5,rewardAt=-5,lastBeat,dnaWarnTimer;
    readonly float[] cardWarn=new float[3];
    readonly Vector2[] cardBasePos=new Vector2[3];
    Text[] costs=new Text[3];Image waveFill,hpFill,bossFill,ghost;
    Text toast,bossName,battleCoreValue;
    string note;
    AudioClip[] sounds=new AudioClip[4];
    void MakeSounds(){
        for(int j=0;j<4;j++){
            float hz=new float[]{360,920,480,130}[j];
            var a=new float[j==2?16538:5512];
            for(int i=0;i<a.Length;i++){
                float t=i/22050f;
                float phase=hz*t*(1+(j==3?-.9f:j==0?-1.4f:.65f)*t)*Mathf.PI*2;
                a[i]=.13f*Mathf.Min(1,t*140)*Mathf.Exp(-t*(j==2?5:19))*(Mathf.Sin(phase)+.38f*Mathf.Sin(phase*1.5f));
            }
            sounds[j]=AudioClip.Create("Signal "+j,a.Length,1,22050,false);sounds[j].SetData(a,0);
        }
    }
    void Tone(int j){if(testing)return;
        if(save.sound && (j!=0||visualTime-lastBeat>.09f)){audioSource.PlayOneShot(sounds[j],j==0?.2f:.68f);if(j==0)lastBeat=visualTime;}
#if UNITY_ANDROID || UNITY_IOS
        if(save.haptic && j>=2 && !Application.isEditor)Handheld.Vibrate();
#endif
    }
    void Notify(string text){note=text;noticeUntil=visualTime+2.2f;}
    Unit Partner(Unit a){foreach(var u in units)if(u!=null&&u!=a&&Vector2.Distance(a.go.transform.position,u.go.transform.position)<3.7f)return u;return null;}
    void WarnInsufficientDna(int slotIndex=-1){
        Notify(L("Yetersiz DNA","Insufficient DNA"));
        PlaySfx(SfxEvent.Denied);
        dnaWarnTimer=0.38f;
        if(slotIndex>=0 && slotIndex<3) cardWarn[slotIndex]=0.38f;
    }
    void Buy(int slot,int type){
        if(type<0||type>=species.Length||!species[type])return;
        if(dna<species[type].cost){
            int cardSlot=-1;
            for(int i=0;i<3;i++)if(DeckSpeciesIndex(i)==type){cardSlot=i;break;}
            WarnInsufficientDna(cardSlot);
            return;
        }
        if(slot<0||units[slot]!=null){Notify(L("Boş bir yuvaya bırak","Drop on a free niche"));return;}
        Place(slot,type);PlaySpawnVfx(Slots[slot]);
    }
    Image Meter(float x,float y,float w,float h,Color c){
        var track=Box(content,new Vector2(x,y),new Vector2(w,h),edge);
        var a=Box(track.transform,Vector2.zero,new Vector2(w,h),c);
        if(!binding){a.rectTransform.pivot=new Vector2(0,.5f);a.rectTransform.anchoredPosition=new Vector2(-w/2,0);}
        return a;
    }
    void Fill(Image a,float value){a.rectTransform.localScale=new Vector3(Mathf.Clamp01(value),1,1);}
    Color HudTint(Graphic element, Color state) => hudDesign ? hudDesign.Tint(element, state) : state;

    void TickHud(){
        if(phase!=Phase.Battle || panel!=""|| !toast)return;
        if(visualTime<noticeUntil){
            toast.text=note;toast.transform.localScale=Vector3.one*(1+.08f*Mathf.Sin(Mathf.Clamp01((visualTime-noticeUntil+2.2f)*4)*Mathf.PI));
        }else if(toast.text!="")toast.text="";
        float r=Mathf.Clamp01((visualTime-rewardAt)*2.4f);
        resources.transform.localScale=Vector3.one*(1+.16f*Mathf.Sin(r*Mathf.PI));
        if(dnaWarnTimer>0f){
            dnaWarnTimer=Mathf.Max(0f,dnaWarnTimer-Time.unscaledDeltaTime);
            float wt=Mathf.Clamp01(dnaWarnTimer/0.38f);
            resources.color=HudTint(resources, Color.Lerp(gold,new Color(1f,.32f,.28f),wt));
            resources.rectTransform.localScale*=1f+0.08f*Mathf.Sin(wt*Mathf.PI);
        }else if(resources.color!=gold) resources.color=HudTint(resources, gold);
        for(int i=0;i<3;i++){
            if(cardWarn[i]>0f && cards[i]){
                cardWarn[i]=Mathf.Max(0f,cardWarn[i]-Time.unscaledDeltaTime);
                float wt=Mathf.Clamp01(cardWarn[i]/0.38f);
                if(cardWarn[i]<=0f){
                    cards[i].rectTransform.anchoredPosition=cardBasePos[i];
                    ApplyCardAffordabilityVisual(i);
                }else{
                    float shake=Mathf.Sin(wt*Mathf.PI*5f)*10f*wt;
                    cards[i].rectTransform.anchoredPosition=cardBasePos[i]+new Vector2(shake,0f);
                    cards[i].color=HudTint(cards[i], Color.Lerp(new Color(0.24f,0.30f,0.36f,0.72f),new Color(0.85f,0.28f,0.26f,0.92f),wt));
                }
            }
        }
        coreArt.color=Color.Lerp(new Color(1,.25f,.22f),coreDesignColor,(visualTime-hurtAt)*3);
        if(hpFill){
            if(IsCoreLowHp()){
                float lw=(0.45f+0.55f*Mathf.Sin(visualTime*5.2f))*lowHpPulseStrength;
                hpFill.color=HudTint(hpFill, Color.Lerp(mint,new Color(1f,.36f,.30f),lw));
            }else if(hpFill.color!=mint) hpFill.color=HudTint(hpFill, mint);
        }
        Enemy activeMini=null;
        for(int i=0;i<enemies.Count;i++){if(enemies[i].alive && enemies[i].miniBoss){activeMini=enemies[i];break;}}
        bool showFinal=boss!=null && boss.alive && wave==TotalWaves;
        bool show=showFinal || activeMini!=null;
        if(bossName.gameObject.activeSelf!=show){bossName.gameObject.SetActive(show);bossFill.transform.parent.gameObject.SetActive(show);}
        if(showFinal){
            bossName.text=L("YIRTICI","PREDATOR");
            Fill(bossFill,boss.hp/boss.max);bossFill.color=HudTint(bossFill, pulse<=1?gold:new Color(1,.4f,.37f));
        }else if(activeMini!=null){
            bossName.text=MiniBossName(region,activeMini.miniVariant);
            Fill(bossFill,activeMini.hp/activeMini.max);bossFill.color=HudTint(bossFill, activeMini.miniWarn>0?gold:MiniBossTone(region));
        }
        Fill(waveFill,waveActive?(float)(spawned-enemies.Count)/Mathf.Max(1,waveCount):wave==0?0:1);
    }
    void UpdateHUD(){
        if(!status || !hpFill || !status.gameObject.activeInHierarchy)return;
        status.text=endlessMode?(L("DALGA  ","WAVE  ")+wave+" ∞"):(L("DALGA  ","WAVE  ")+wave+" / "+TotalWaves);
        resources.text=dna+" DNA"+(dna>=Cap?L(" · DOLU"," · FULL"):"");
        countdown.text=lesson!=Lesson.None?L("Hazırlık","Practice"):
            waveActive?L("Dalga ilerliyor","Wave in progress"):
            L("Yeni dalga  ","Next wave  ")+Mathf.CeilToInt(Mathf.Max(0,nextWaveTimer))+" s";
        int maxHealth=coreHealth+GetUpgradeLevel(0)*2;
        if(battleCoreValue)
            battleCoreValue.text=L("ÇEKİRDEK  ","CORE  ")+Mathf.Max(0,hp)+" / "+maxHealth+(shield>0?"  +"+shield:"");

        for(int i=0;i<3;i++) ApplyCardAffordabilityVisual(i);
        Fill(hpFill,(float)hp/(coreHealth+GetUpgradeLevel(0)*2));
    }
    void ApplyCardAffordabilityVisual(int i){
        if(i<0||i>=3||!cards[i])return;
        int sid=DeckSpeciesIndex(i);
        var sp=(sid>=0 && sid<species.Length)?species[sid]:null;
        bool afford=sp && dna>=sp.cost;
        if(costs[i]) costs[i].color=HudTint(costs[i], afford?gold:new Color(1f,.44f,.40f,1f));
        if(titles[i]) titles[i].color=HudTint(titles[i], afford?white:new Color(.66f,.72f,.76f,.85f));
        if(portraits[i]) portraits[i].color=HudTint(portraits[i], afford?Color.white:new Color(.48f,.52f,.58f,.78f));
        if(cardWarn[i]<=0f)
            cards[i].color=HudTint(cards[i], buying==sid?new Color(.25f,.47f,.43f,1f):afford?new Color(.16f,.29f,.33f,1f):new Color(.12f,.19f,.24f,.86f));
    }
    readonly Text[] levels=new Text[8];
    readonly Image[] badges=new Image[8], cards=new Image[3], portraits=new Image[3];
    readonly Text[] titles=new Text[3];
    Image mergeButton,evolveButton;
    Text hintLine,speedLine;
    void BattleUI(){
        Box(content,new Vector2(0,815),new Vector2(1080,290),ink);
        Picture(content,glyph[0],-448,854,82,82,gold);
        resources=Title("",854,46,gold,-272,272);
        if (hudDesign) hudDesign.FitLabel(resources, 26, 46);
        status=Title("",854,40,white,106,398);
        if (hudDesign) hudDesign.FitLabel(status, 24, 40);
        ActionKey("",5,420,850,160,138,()=>{phase=Phase.Paused;uiDirty=true;});
        countdown=Title("",736,31,mint,-330,386);
        if (hudDesign) hudDesign.FitLabel(countdown, 20, 31);
        hpFill=Meter(-246,724,426,17,mint);waveFill=Meter(231,724,419,13,gold);
        bossName=Title(L("YIRTICI","PREDATOR"),555,31,gold,312,320);
        if (hudDesign) hudDesign.FitLabel(bossName, 20, 31);
        bossFill=Meter(315,518,281,16,new Color(1,.4f,.37f));
        toast=Title("",610,34,gold);
        for(int i=0;i<units.Length;i++){
            var p=Slots[i]*120+new Vector2(62,-54);
            badges[i]=Picture(content,valve,p.x,p.y,83,63,Color.white);
            levels[i]=Title("1",p.y,34,white,p.x,76);
            if(binding){var shift=(Vector2)p-new Vector2(62,-54)-binding.badgeOrigins[i];badges[i].rectTransform.anchoredPosition+=shift;levels[i].rectTransform.anchoredPosition+=shift;}
        }
        Box(content,new Vector2(0,-754),new Vector2(1080,412),ink);
        Box(content,new Vector2(0,-549),new Vector2(1080,3),mint);
        hintLine=Title("",-602,33,mint);
            mergeButton=ActionKey(L("Birleştir","Merge"),14,-238,-730,447,141,()=>{
                var u=units[selected];if(u.tier>=MaxTier)Notify(L("Bu canlı son formunda","Final form reached"));
                else {mergeFrom=selected;uiDirty=true;}
            });
            evolveButton=ActionKey(L("Evrim","Evolve"),3,238,-730,447,141,()=>{panel="genes";uiDirty=true;},true);
        for(int j=0;j<3;j++){
            int slotIndex=j;int initialId=DeckSpeciesIndex(j);var sp=species[initialId];float x=-350+350*j;
            var a=cards[j]=ActionKey("",-1,x,-745,346,201,()=>{
                int id=DeckSpeciesIndex(slotIndex);var cur=species[id];
                if(selected>=0)Buy(selected,id);
                else if(dna<cur.cost)WarnInsufficientDna(slotIndex);
                else{ buying=id;uiDirty=true;}
            },buying==initialId);
            cardBasePos[j]=a.rectTransform.anchoredPosition;
            cardWarn[j]=0f;
            a.GetComponent<TouchValve>().drag=(p,end)=>{
                int id=DeckSpeciesIndex(slotIndex);
                ghost.sprite=visuals?visuals.GetTowerTier(id,1):cells[Mathf.Clamp(id,0,cells.Length-1)];ghost.gameObject.SetActive(!end);
                ghost.rectTransform.anchoredPosition=(p-playRect.center)/scaler.scaleFactor;
                if(!end)return;
                Vector2 w=cam.ScreenToWorldPoint(p);int slot=-1;
                for(int k=0;k<Slots.Length;k++)if(Vector2.Distance(w,Slots[k])<.86f)slot=k;
                Buy(slot,id);
            };
            portraits[j]=Icon(a.transform,j,new Vector2(0,47),104);
            titles[j]=Title(save.english?sp.englishName:sp.turkishName,-766,31,white,x,325);
            if (hudDesign) hudDesign.FitLabel(titles[j], 19, 31);
            costs[j]=Title(sp.cost+" DNA",-808,29,dna>=sp.cost?gold:new Color(1,.44f,.40f),x,310);
            if (hudDesign) hudDesign.FitLabel(costs[j], 19, 29);
        }
        ActionKey(L("Vazgeç","Cancel"),7,-227,-894,411,111,()=>{if(lesson!=Lesson.None)CompleteLesson();buying=mergeFrom=selected=recycleConfirmSlot=-1;uiDirty=true;});
        speedLine=ActionKey(fast?"2×":"1×",12,224,-894,366,111,()=>{fast=!fast;uiDirty=true;}).GetComponentInChildren<Text>(true);
        ghost=Picture(content,cells[0],0,0,157,157,Color.white);ghost.gameObject.SetActive(false);
        deckHintPosition = hintLine.rectTransform.anchoredPosition;
        deckHintSize = hintLine.rectTransform.sizeDelta;
        BuildDeckSwitcher(content);
        BuildRecycleButton(content);
        BuildAbilityBar(content);
        BuildPriorityButton(content);
        if (hudDesign)
        {
            hudDesign.StyleHud(deckSwitchBg.rectTransform);
            hudDesign.StyleHud(recycleBtnBg.rectTransform);
            hudDesign.StyleHud(priorityBtnBg.rectTransform);
            StyleNotifications();
        }
        SyncBattle();
    }
    static void Visible(Component c,bool v){if(c.gameObject.activeSelf!=v)c.gameObject.SetActive(v);}
    void SyncBattle(){
        var u=selected<0?null:units[selected];
        string hint=mergeFrom>=0?L("Aynı seviyede ikinci canlıyı seç","Choose an equal-tier partner"):u!=null?Inspect(u):buying>=0?L("Boş yuvaya dokun","Tap a free niche"):selected>=0?L("Bu yuva için canlı seç","Choose a cell for this niche"):L("Kartı boş yuvaya sürükle veya dokun","Drag a card to a niche or tap it");

        if(lesson!=Lesson.None)hint=LessonHint();
        reach.gameObject.SetActive(u!=null);
        if(u!=null){reach.transform.position=Slots[selected];reach.transform.localScale=Vector3.one*Radius(u);}
        if (hudDesign) hudDesign.FitLabel(hintLine, 23, 33);
        hintLine.text=hint; speedLine.text=fast?"2×":"1×";
        for(int i=0;i<units.Length;i++){
            bool active=units[i]!=null;
            Visible(levels[i],active); Visible(badges[i],active);
            if(active)levels[i].text=tierLabels[units[i].tier];
        }
        Visible(mergeButton,u!=null);Visible(evolveButton,u!=null);
        for(int i=0;i<3;i++){
            Visible(cards[i],u==null);Visible(costs[i],u==null);Visible(titles[i],u==null);
            ApplyCardAffordabilityVisual(i);
        }
        SyncSelectedActionBar(u);
        SyncPriorityButton(u);
        SyncAbilityBar();
        UpdateHUD();
    }
 }
}




