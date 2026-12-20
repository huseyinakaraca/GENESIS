using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
namespace Genesis {
 public sealed partial class GenesisBattle {
    Sprite valve,membrane,word,heart;
    Sprite[] glyph=new Sprite[16];
    RectTransform[] floaters=new RectTransform[3];Transform drift,aura,hero;
    CanvasGroup fade;
    float changed;
    string screenKey;
    Sprite Slice(Texture2D a,int x,int y,int w,int h)=>Sprite.Create(a,new Rect(x,y,w,h),Vector2.one*.5f,w,0,SpriteMeshType.FullRect);
    void LoadSkin(){
        var a=Resources.Load<Texture2D>("Genesis/Interface");
        valve=Slice(a,0,774,1000,250);membrane=Slice(a,512,0,512,512);word=Slice(a,0,512,1024,256);
        for(int i=0;i<16;i++)glyph[i]=Slice(a,i%4*128,(3-i/4)*128,128,128);
    }
    Transform plankton;
    void BuildPlankton(){
        const int count=48;
        var rng=new System.Random(42);
        var go=new GameObject("Plankton veil",typeof(MeshFilter),typeof(MeshRenderer));
        plankton=go.transform;
        var mesh=new Mesh();var vertices=new Vector3[count*4];var uv=new Vector2[count*4];var triangles=new int[count*6];
        for(int i=0;i<count;i++){
            var p=new Vector3((float)rng.NextDouble()*9-4.5f,(float)rng.NextDouble()*16-8,0);
            float size=.045f+(float)rng.NextDouble()*.16f;
            for(int j=0;j<4;j++){
                Vector2 v=new Vector2(j%2,j/2);vertices[i*4+j]=p+(Vector3)((v-Vector2.one*.5f)*size);uv[i*4+j]=v;
            }
            int n=i*4,k=6*i;triangles[k]=n;triangles[k+1]=n+2;triangles[k+2]=n+1;triangles[k+3]=n+1;triangles[k+4]=n+2;triangles[k+5]=n+3;
        }
        mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.UploadMeshData(true);
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=new Material(lineMat){mainTexture=glow.texture,color=new Color(.33f,.89f,.77f,.73f)};r.sortingOrder=-30;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
    }
    Image Picture(Transform p,Sprite sp,float x,float y,float w,float h,Color color){
        var a=Box(p,new Vector2(x,y),new Vector2(w,h),color);if(!binding || panel=="collection" || panel=="genes" || panel=="biomes"){a.sprite=binding?binding.Artwork(a,sp):sp;a.color=binding?binding.Tint(a,color):color;}a.raycastTarget=false;return a;
    }
    Text Title(string str,float y,int size,Color color,float x=0,float width=1020){
        var a=Label(content,str,new Vector2(x,y),new Vector2(width,size*1.45f),size,color);return a;
    }
    Image ActionKey(string title,int icon,float x,float y,float w,float h,Action action,bool highlight=false){
        var a=Box(content,new Vector2(x,y),new Vector2(w,h),highlight?Color.white:new Color(.48f,.66f,.8f));
        if(!binding)a.sprite=valve;
        else if(panel=="genes" && icon>=8)a.color=binding.Tint(a, highlight?new Color(.23f,.43f,.40f):new Color(.13f,.25f,.30f));
        var b=GetOrAdd<Button>(a.gameObject);b.targetGraphic=a;b.onClick.AddListener(()=>{Sound();action();});GetOrAdd<TouchValve>(a.gameObject);
        if(icon>=0)Picture(a.transform,glyph[icon],title==""?0:-w*.31f,0,h*.45f,h*.45f,highlight?gold:mint);
        if(title!="")Label(a.transform,title,new Vector2(icon>=0?w*.065f:0,0),new Vector2(w*.8f,h),Mathf.RoundToInt(Mathf.Min(highlight?44:35,h*.36f)),white);
        return a;
    }
    readonly Vector2[] origins=new Vector2[3];
    void Change(){
        world.SetActive(phase==Phase.Battle || phase==Phase.Paused);
        string key=phase+panel;
        if(screenKey!=key){screenKey=key;changed=visualTime;fade.alpha=0;}
    }
    void MenuUI(){
        Picture(content,word,0,661,882,221,Color.white);
        Title(L("İ L K   Y A Ş A M","F I R S T   L I F E"),468,34,gold);
        Picture(content,glow,0,155,850,830,new Color(.06f,.77f,.71f,.33f));
        hero=Picture(content,heart,0,155,841,561,Color.white).transform;
        for(int i=0;i<3;i++)floaters[i]=Picture(content,cells[i],i==1?355:-366,i==0?328:i==1?40:-94,105+i*20,105+i*20,new Color(.7f,1,1,.52f)).rectTransform;
        for(int i=0;i<3;i++)origins[i]=floaters[i].anchoredPosition;
        string bestWave = L("En iyi dalga ", "Best wave ") + save.best;
        Title(bestWave, -744, 28, white, -210, 390);
        ActionKey(L("Biyom seç","Select biome"),1,0,-242,836,130,()=>{panel="biomes";uiDirty=true;},true);
        ActionKey(L("Koleksiyon","Collection"),2,-215,-404,404,111,()=>{panel="collection";uiDirty=true;});
        ActionKey(L("Evrim","Evolution"),3,215,-404,404,111,()=>{panel="upgrade";uiDirty=true;});
        ActionKey(L("Ayarlar","Settings"),4,286,-554,263,106,()=>{panel="settings";uiDirty=true;});
        string samples = save.samples + L(" örnek", " samples");
        Title(samples, -744, 28, gold, 210, 390);
        var achievements = ActionKey(L("Başarımlar","Achievements"),6,-286,-554,263,106,()=>{panel="achievements";uiDirty=true;});
        menuAchDot = Picture(achievements.transform,glow,108,32,22,22,gold).gameObject;
        menuAchDot.SetActive(HasClaimableAchievement());
        ActionKey(L("Ansiklopedi","Codex"),2,0,-554,263,106,()=>{panel="encyclopedia";uiDirty=true;});
    }
    static Sprite barPixel;
    Transform Health(Transform root){
        if(!barPixel){var tx=new Texture2D(2,2,TextureFormat.RGBA32,false);tx.SetPixels32(new[]{new Color32(255,255,255,255),new Color32(255,255,255,255),new Color32(255,255,255,255),new Color32(255,255,255,255)});tx.Apply();barPixel=Sprite.Create(tx,new Rect(0,0,2,2),Vector2.one*.5f,2,0,SpriteMeshType.FullRect);}
        var back=Art("Vitality",barPixel,Vector2.zero,3,root);back.transform.localPosition=new Vector3(0,.56f,0);back.transform.localScale=new Vector3(.88f,.095f,1);back.GetComponent<SpriteRenderer>().color=new Color(0,0,0,.85f);
        var fill=Art("Life",barPixel,Vector2.zero,4,back.transform);fill.GetComponent<SpriteRenderer>().color=new Color(1,.46f,.38f,1f);
        fill.transform.localPosition=Vector3.zero;return fill.transform;
    }
    void MoveCell(Enemy e,int i,float dt){
        float x=e.distance*3.5f;
        Vector2 p0=Along(e.distance);
        Vector2 p1=Along(Mathf.Min(totalLength,e.distance+0.12f));
        float dx=p1.x-p0.x;
        if(Mathf.Abs(dx)>0.01f && !e.boss && !e.miniBoss) e.art.flipX=dx>0f;
        e.flash=Mathf.Max(0,e.flash-dt);
        float hitT=Mathf.Clamp01(e.flash/0.14f);
        float jitterAmp=(e.boss||e.miniBoss)?0.032f:0.068f;
        Vector2 hitOffset=hitT>0f?new Vector2(Mathf.Sin(visualTime*92f+i)*jitterAmp*hitT,Mathf.Cos(visualTime*78f+i)*jitterAmp*0.55f*hitT):Vector2.zero;
        e.go.transform.position=p0+new Vector2(.085f*Mathf.Sin(x+i),.035f*Mathf.Cos(x))+hitOffset;
        e.revealRemaining=Mathf.Max(0f,e.revealRemaining-dt);
        float k=BossRevealScale(e)*(e.boss?1.85f:e.miniBoss?e.size*1.28f:e.size*1.12f)*(1+.055f*Mathf.Sin(x*1.2f));
        float hitSx=1f+0.16f*hitT;
        float hitSy=1f-0.14f*hitT;
        e.go.transform.localScale=new Vector3(k*hitSx,k*(1+.07f*Mathf.Cos(x*1.2f))*hitSy,1);
        e.go.transform.localRotation=Quaternion.Euler(0,0,(e.boss||e.miniBoss)?Mathf.Sin(x*.6f)*5f:Mathf.Sin(x+i)*(e.kind==Strain.Swift?9f:4.5f));
        e.art.color=hitT>0f?Color.Lerp(e.tint,new Color(1f,.86f,.82f),hitT):e.slowTime>0?new Color(.52f,.95f,1):e.tint;
        if(e.revealRemaining>0f)
        {
            Color revealColor=e.art.color;
            revealColor.a=Mathf.Lerp(.42f,1f,1f-e.revealRemaining/e.revealDuration);
            e.art.color=revealColor;
        }
        float h=Mathf.Clamp01(e.hp/e.max);e.bar.localScale=new Vector3(h,1,1);e.bar.localPosition=new Vector3((h-1)*.5f,0,0);
        KeepHealthBarHorizontal(e);
    }
    void AnimateSkin(){
        float z=visualTime;
        plankton.localPosition=new Vector3(.23f*Mathf.Sin(z*.37f),.42f*Mathf.Cos(z*.19f),-3);
        AnimateBackgroundMotion(z);
        if(fade && fade.alpha<1)fade.alpha=Mathf.Clamp01((z-changed)*5);
        if(hero){hero.localScale=Vector3.one*(1+.045f*Mathf.Sin(z*1.7f));hero.localRotation=Quaternion.Euler(0,0,z*3);for(int j=0;j<3;j++)if(floaters[j])floaters[j].anchoredPosition=origins[j]+new Vector2(22*Mathf.Sin(z*.65f+j),21*Mathf.Cos(z*.8f+j));}
        if(!world.activeSelf)return;
        AnimateAtmosphere(z);
        float hitAge=visualTime-hurtAt;
        float hitPulse=hitAge>=0f && hitAge<coreHitFlashDuration ? 1f-hitAge/coreHitFlashDuration : 0f;
        bool lowHp=IsCoreLowHp();
        float beatFreq=lowHp ? 3.8f : 2f;
        float coreRecoil=hitPulse>0f ? -0.18f*Mathf.Sin(hitPulse*Mathf.PI) : 0f;
        core.transform.localScale=coreDesignScale*(2.19f+.09f*Mathf.Sin(z*beatFreq)+coreRecoil);
        aura.localScale=Vector3.one*(3.5f+.52f*Mathf.Sin(z*beatFreq-.6f)+hitPulse*0.65f);
        if(!cachedAuraSr && aura) cachedAuraSr=aura.GetComponent<SpriteRenderer>();
        if(cachedAuraSr){
            if(!auraBaseCached){auraBaseColor=cachedAuraSr.color;auraBaseCached=true;}
            float lowWave=lowHp ? (0.45f+0.55f*Mathf.Sin(z*4.2f))*lowHpPulseStrength : 0f;
            float warnT=Mathf.Clamp01(Mathf.Max(hitPulse*0.85f, lowWave));
            Color targetAura = warnT>0.001f ? Color.Lerp(auraBaseColor, new Color(1f,0.22f,0.18f,Mathf.Max(auraBaseColor.a,0.52f)), warnT) : auraBaseColor;
            if(cachedAuraSr.color!=targetAura) cachedAuraSr.color=targetAura;
        }
        for(int i=0;i<units.Length;i++){
            var u=units[i];if(u==null)continue;
            u.kick=Mathf.Max(0,u.kick-Time.deltaTime*(fast?1.35f:1f));u.bloom=Mathf.Max(0,u.bloom-Time.deltaTime*1.8f);
            bool anticipating=waveActive && enemies.Count>0 && u.cooldown>0f && u.cooldown<0.22f;
            float prepT=anticipating?(1f-u.cooldown/0.22f):0f;
            float kT=Mathf.Clamp01(u.kick/0.26f);
            float recoil=Mathf.Sin(kT*Mathf.PI);
            Vector2 dir=u.aimDir.sqrMagnitude>0.0001f?u.aimDir:Vector2.up;
            u.go.transform.position=Slots[i]+(-dir*(0.13f*recoil+0.055f*prepT));
            float a=z*(1.65f+u.type*.7f)+i, pulse=Mathf.Sin(a);
            float baseScale=1.4f+.17f*(u.tier-1);
            float bloomScale=1f-u.bloom*u.bloom+.15f*Mathf.Sin(u.bloom*5f);
            float prepSquashX=1f+0.08f*prepT;
            float prepSquashY=1f-0.09f*prepT;
            float recStretch=u.type==4?0.22f:u.type==1?0.18f:u.type==2?0.17f:u.type==3?0.15f:0.14f;
            float sx=baseScale*bloomScale*prepSquashX*(1f+.044f*pulse+(u.type==0?0.14f*recoil:-0.08f*recoil));
            float sy=baseScale*bloomScale*prepSquashY*(1f+(u.type==2?-.07f:.042f)*pulse+recStretch*recoil);
            u.go.transform.localScale=new Vector3(sx,sy,1f);
            float aimTilt=recoil*(dir.x>=0f?-10f:10f)+prepT*(dir.x>=0f?4f:-4f);
            float idleRot=u.type==1?Mathf.Sin(z*1.4f+i)*4.5f:u.type==5?Mathf.Sin(z*0.9f+i)*3f:pulse*(u.type==2?7f:4f);
            u.go.transform.rotation=Quaternion.Euler(0,0,idleRot+aimTilt);
            if(u.crown && u.crown.gameObject.activeSelf){
                u.crown.transform.localRotation=Quaternion.Euler(0,0,z*(18+u.tier*14)*(u.tier%2==0?-1:1));
                var cc=u.crown.color;cc.a=(u.tier>=5?.72f:u.tier==4?.58f:u.tier==3?.50f:.38f)*(.82f+.18f*Mathf.Sin(z*(2.2f+u.tier*.5f)));u.crown.color=cc;
            }
        }
    }
 }
}




