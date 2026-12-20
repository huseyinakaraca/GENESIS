using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Genesis
{
    public sealed class GenesisScreen : MonoBehaviour
    {
        // Baseline values distinguish a deliberate Inspector edit from a sample
        // (e.g. a locked card, a record or a portrait from a different species).
        [System.Serializable]
        struct OriginalStyle
        {
            public Graphic graphic;
            public Color color;
            public Sprite sprite;
            public string text;
            public int fontSize;
        }

        [SerializeField, HideInInspector] OriginalStyle[] originalStyles;
        [SerializeField, HideInInspector] RectTransform hudTemplates;
        readonly Dictionary<Graphic, Color> customColors = new();
        readonly Dictionary<Image, Sprite> customSprites = new();
        readonly Dictionary<Text, string> customLabels = new();
        readonly HashSet<Text> customSizes = new();

        internal void ReadDesign()
        {
            if (hudTemplates) hudTemplates.gameObject.SetActive(false);
            if (originalStyles == null) return;
            foreach (var original in originalStyles)
            {
                var element = original.graphic;
                if (!element) continue;
                if (element.color != original.color) customColors[element] = element.color;
                if (element is Image image && original.sprite != image.sprite)
                    customSprites[image] = image.sprite;
                if (element is Text label)
                {
                    if (label.fontSize != original.fontSize) customSizes.Add(label);
                    if (label.text != original.text) customLabels[label] = label.text;
                }
            }
        }

        internal Color Tint(Graphic graphic, Color state) =>
            customColors.TryGetValue(graphic, out var color) ? color : state;

        internal Sprite Artwork(Image graphic, Sprite state) =>
            customSprites.TryGetValue(graphic, out var sprite) ? sprite : state;

        internal string Caption(Text label, string value) =>
            customLabels.TryGetValue(label, out var title) ? title.Replace("{value}", value) : value;

        internal void FitLabel(Text text, int min, int max)
        {
            if (customSizes.Contains(text)) text.resizeTextForBestFit = false;
            else
            {
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = min;
                text.resizeTextMaxSize = max;
            }
        }

        internal void StyleHud(RectTransform target)
        {
            if (!hudTemplates) return;
            var template = hudTemplates.Find(target.name) as RectTransform;
            if (template) ApplyDesign(target, template);
        }

        internal void ApplyDesign(RectTransform target, RectTransform template)
        {
            // Keep the viewport editable. The list itself is sized by its live row count.
            if (!target.parent.TryGetComponent<ScrollRect>(out var scroll) || scroll.content != target)
            {
                target.anchorMin = template.anchorMin;
                target.anchorMax = template.anchorMax;
                target.pivot = template.pivot;
                target.anchoredPosition = template.anchoredPosition;
                target.sizeDelta = template.sizeDelta;
            }
            target.localRotation = template.localRotation;
            if (target.name != "ProgFill") target.localScale = template.localScale;

            if (target.TryGetComponent<Button>(out var button) && template.TryGetComponent<Button>(out var buttonDesign))
            {
                button.colors = buttonDesign.colors;
                button.spriteState = buttonDesign.spriteState;
                button.transition = buttonDesign.transition;
            }
            if (target.TryGetComponent<Graphic>(out var graphic) && template.TryGetComponent<Graphic>(out var source))
            {
                // Frame-level notifications survive a biome switch. Reset their previous skin.
                if (hudTemplates && template.IsChildOf(hudTemplates))
                {
                    graphic.color = source.color;
                    if (graphic is Image targetImage && source is Image sourceImage)
                        targetImage.sprite = sourceImage.sprite;
                }
                if (customColors.TryGetValue(source, out var color))
                    graphic.color = customColors[graphic] = color;
                if (graphic is Image image && source is Image original)
                {
                    if (customSprites.TryGetValue(original, out var sprite))
                        image.sprite = customSprites[image] = sprite;
                    image.type = original.type;
                    image.pixelsPerUnitMultiplier = original.pixelsPerUnitMultiplier;
                    image.fillCenter = original.fillCenter;
                    image.preserveAspect = original.preserveAspect;
                }
                if (graphic is Text text && source is Text label)
                {
                    text.font = label.font;
                    text.supportRichText = label.supportRichText;
                    text.fontSize = label.fontSize;
                    text.fontStyle = label.fontStyle;
                    text.alignment = label.alignment;
                    text.lineSpacing = label.lineSpacing;
                    text.horizontalOverflow = label.horizontalOverflow;
                    text.verticalOverflow = label.verticalOverflow;
                    text.resizeTextForBestFit = (label.resizeTextForBestFit || text.resizeTextForBestFit) && !customSizes.Contains(label);
                    if (label.resizeTextForBestFit)
                    {
                        text.resizeTextMinSize = label.resizeTextMinSize;
                        text.resizeTextMaxSize = label.resizeTextMaxSize;
                    }
                    if (customLabels.TryGetValue(label, out var caption))
                    {
                        customLabels[text] = caption;
                        text.text = Caption(label, text.text);
                    }
                }
            }
            foreach (RectTransform child in target)
            {
                var match = template.Find(child.name) as RectTransform;
                if (match) ApplyDesign(child, match);
            }
        }

        internal bool IsEssentialRuntimeChild(Transform child) => child == layout || child == hudTemplates;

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
        GenesisScreen activeScreenRoot, cachedBattleRoot;
        int cursor;
        RectTransform cachedBattle;
        bool hudEnglish;
        GenesisScreen hudDesign;
        static T GetOrAdd<T>(GameObject go) where T:Component =>
            go.TryGetComponent<T>(out var component)?component:go.AddComponent<T>();

        void WarmViews()
        {
            if(!battleView)return;
            phase=Phase.Battle;
            RefreshUI();
            if(cachedBattleRoot)cachedBattleRoot.gameObject.SetActive(false);
            else if(cachedBattle)cachedBattle.gameObject.SetActive(false);
            activeScreenRoot=null;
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
            bool hadContent=content!=null || activeScreenRoot!=null;
            if(activeScreenRoot){
                activeScreenRoot.gameObject.SetActive(false);
                if(activeScreenRoot!=cachedBattleRoot)Destroy(activeScreenRoot.gameObject);
                activeScreenRoot=null;
            }else if(content){
                content.gameObject.SetActive(false);
                if(content!=cachedBattle)Destroy(content.gameObject);
            }
            if(hadContent && !testing && !fight && phase!=Phase.Won && phase!=Phase.Lost)
                PlaySfx(SfxEvent.MenuTransition);
            if(cachedBattleRoot && hudEnglish!=save.english){
                Destroy(cachedBattleRoot.gameObject);cachedBattleRoot=null;cachedBattle=null;hudDesign=null;
            }else if(cachedBattle && hudEnglish!=save.english){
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
            if(fight && cachedBattle && cachedBattleRoot){
                ApplyBoardDesign(hudDesign, bg);
                cachedBattleRoot.gameObject.SetActive(true);
                activeScreenRoot=cachedBattleRoot;
                content=cachedBattle;content.gameObject.SetActive(true);
                fade=content.GetComponent<CanvasGroup>();Change();SyncBattle();return false;
            }
            if(source){
                binding=Instantiate(source,frame,false);
                activeScreenRoot=binding;
                binding.ReadDesign();
                if (fight)
                {
                    hudDesign = binding;
                    ApplyBoardDesign(binding, bg);
                }
                content=binding.layout;
            }else content=Rect("Screen",frame,Vector2.zero,new Vector2(1080,1920));
            fade=GetOrAdd<CanvasGroup>(content.gameObject);
            fade.alpha=1;
            if(fight){cachedBattle=content;cachedBattleRoot=binding;hudEnglish=save.english;}
            Change();
            return true;
        }
    }
}


