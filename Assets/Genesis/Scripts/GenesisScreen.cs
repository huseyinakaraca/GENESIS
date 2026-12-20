using UnityEngine;
using UnityEngine.UI;

namespace Genesis
{
    public sealed class GenesisScreen : MonoBehaviour
    {
        public RectTransform layout;
        public Image background, nucleus;
        public GenesisChannel channel;
        [HideInInspector] public Vector2[] badgeOrigins=new Vector2[8];
        public RectTransform[] sockets = new RectTransform[0];
        [HideInInspector] public RectTransform[] nodes;
        [HideInInspector] public string[] defaults;
    }

    public sealed partial class GenesisBattle
    {
        [Header("Editable screens")]
        [SerializeField] GenesisScreen menuView, battleView, collectionView, evolutionView, settingsView;

        [SerializeField] GenesisScreen biomePicker, victory, defeat, dossier, pauseView, geneView;
        [SerializeField] GenesisScreen volcanic, crystal;
        [SerializeField] GenesisScreen achievementsView, encyclopediaView;
        [Header("Optional art overrides • empty uses original atlas")]
        public Sprite ciliumArt, sporeArt, vesperArt, enemyArt, bossArt;
        public Sprite abyssBackground, volcanicBackground, crystalBackground;
        public Sprite miraArt, lumenArt, asterArt;
        GenesisScreen binding;
        int cursor;
        RectTransform cachedBattle;
        bool hudEnglish;
        static T GetOrAdd<T>(GameObject go) where T:Component =>
            go.TryGetComponent<T>(out var component)?component:go.AddComponent<T>();

        void WarmViews()
        {
            if(!battleView)return;
            phase=Phase.Battle;
            RefreshUI();
            cachedBattle.gameObject.SetActive(false);
            content=null;binding=null;
            phase=Phase.Menu;
        }

        bool SelectView()
        {
            bool fight=phase==Phase.Battle && panel=="";
            if(fight && cachedBattle && cachedBattle==content && hudEnglish==save.english)
            {
                SyncBattle();
                return false;
            }
            bool hadContent=content!=null;
            if(content){
                content.gameObject.SetActive(false);
                if(content!=cachedBattle)Destroy(content.gameObject);
            }
            if(hadContent && !testing && !fight && phase!=Phase.Won && phase!=Phase.Lost)
                PlaySfx(SfxEvent.MenuTransition);
            if(cachedBattle && hudEnglish!=save.english){
                Destroy(cachedBattle.gameObject);cachedBattle=null;
            }
            hero=null;binding=null;cursor=0;
            var source=fight?battleView:panel=="collection"?(detail<0?collectionView:dossier):
                panel=="biomes"?biomePicker:panel=="genes"?geneView:
                panel=="achievements"?achievementsView:panel=="encyclopedia"?encyclopediaView:
                phase==Phase.Won?victory:phase==Phase.Lost?defeat:phase==Phase.Paused?pauseView:
                panel=="settings"?settingsView:panel=="upgrade"?evolutionView:
                phase==Phase.Menu && panel==""?menuView:null;
            var bg=drift.GetComponent<SpriteRenderer>();
            bg.sprite=source && source.background && source.background.sprite?source.background.sprite:backdrop;
            bg.color=source && source.background?source.background.color:Color.white;
            if(fight)ApplyBackdrop(bg);
            else FitBackdrop(bg);
            if(fight && cachedBattle){
                content=cachedBattle;content.gameObject.SetActive(true);
                fade=content.GetComponent<CanvasGroup>();Change();SyncBattle();return false;
            }
            if(source){
                binding=Instantiate(source,frame,false);
                content=binding.layout;
            }else content=Rect("Screen",frame,Vector2.zero,new Vector2(1080,1920));
            fade=GetOrAdd<CanvasGroup>(content.gameObject);
            fade.alpha=1;
            if(fight){cachedBattle=content;hudEnglish=save.english;}
            Change();
            return true;
        }
    }
}


