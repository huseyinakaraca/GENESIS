#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Genesis {
 public sealed partial class GenesisBattle {
    const string Screens="Assets/Genesis/Screens/";
    List<RectTransform> captureNodes;
    static Sprite Existing(int i)=>AssetDatabase.LoadAssetAtPath<Sprite>(Screens+"Sprite"+i.ToString("D2")+".asset");
    static GenesisScreen ReadScreen(string name)=>AssetDatabase.LoadAssetAtPath<GameObject>(Screens+name+".prefab").GetComponentInChildren<GenesisScreen>();
    static void MakeBoard(string name,Color tint,Color light,Vector2[] waypoints){
        var root=PrefabUtility.LoadPrefabContents(Screens+"Battle.prefab");
        try{
            root.name=name;
            var v=root.GetComponentInChildren<GenesisScreen>();
            v.background.color=tint;v.channel.Route=waypoints;v.channel.color=light;
            PrefabUtility.SaveAsPrefabAsset(root,Screens+name+".prefab");
        }finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    public void CreateLayouts(){
        if(Application.isPlaying || biomePicker)throw new System.InvalidOperationException("Needs an unbound scene in Edit Mode");
        var sandbox=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        try{
            var staging=UnityEditor.EditorUtility.CreateGameObjectWithHideFlags("Author",HideFlags.DontSave,typeof(GenesisBattle));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(staging,sandbox);
            var temp=staging.GetComponent<GenesisBattle>();
            temp.species=species;temp.originalBoard=battleView;
            MakeBoard("VolcanicRift",new Color(1,.43f,.32f),new Color(1,.34f,.08f,.34f),new[]{
                new Vector2(-1,5.45f),new Vector2(.87f,4.18f),new Vector2(1.44f,2.91f),new Vector2(-.43f,1.74f),new Vector2(-1.72f,.24f),new Vector2(.64f,-1.16f),new Vector2(1.09f,-2.35f),new Vector2(0,-3.65f)});
            MakeBoard("CrystalColony",new Color(.74f,.61f,1),new Color(.72f,.49f,1,.34f),new[]{
                new Vector2(1.1f,5.45f),new Vector2(-.72f,4.27f),new Vector2(.68f,2.96f),new Vector2(1.81f,1.75f),new Vector2(.25f,.52f),new Vector2(-1.65f,-.46f),new Vector2(-.27f,-1.77f),new Vector2(.55f,-2.69f),new Vector2(0,-3.65f)});
            volcanic=temp.volcanic=ReadScreen("VolcanicRift");crystal=temp.crystal=ReadScreen("CrystalColony");
            temp.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");temp.save=new SaveData{hybrids=7};
            temp.valve=Existing(7);temp.membrane=Existing(12);temp.heart=Existing(3);temp.glow=Existing(2);
            temp.cells=new[]{Existing(4),Existing(5),Existing(6)};
            int[] map={13,8,9,10,11,14,24,16,19,20,21,22,17,23,15,18};
            for(int i=0;i<16;i++)temp.glyph[i]=Existing(map[i]);
            temp.units=new Unit[8];temp.units[0]=new Unit();temp.selected=0;temp.dna=55;temp.branch=0;
            temp.earned=164;temp.kills=48;temp.merges=4;temp.adaptations=2;temp.wave=8;temp.hp=14;
            biomePicker=temp.MakeScreen("Biomes","biomes",Phase.Menu);
            victory=temp.MakeScreen("Victory","",Phase.Won);temp.hp=0;
            defeat=temp.MakeScreen("Defeat","",Phase.Lost);
            pauseView=temp.MakeScreen("Pause","",Phase.Paused);
            temp.detail=3;dossier=temp.MakeScreen("SpeciesDetail","collection",Phase.Menu);temp.detail=-1;
            geneView=temp.MakeScreen("Adaptation","genes",Phase.Battle);
            var evo=PrefabUtility.LoadPrefabContents(Screens+"Evolution.prefab");
            try{
                var v=evo.GetComponentInChildren<GenesisScreen>();
                int i=0;
                foreach(var b in evo.GetComponentsInChildren<Button>()){
                    if(i>=6)break;
                    float a=i*Mathf.PI/3+Mathf.PI/6;
                    Vector2 p=new Vector2(Mathf.Cos(a)*370,230+Mathf.Sin(a)*359);
                    var r=(RectTransform)b.transform;r.anchoredPosition=p;r.sizeDelta=new Vector2(198,132);
                    var label=v.nodes[System.Array.IndexOf(v.nodes,r)+2];
                    label.anchoredPosition=p-new Vector2(0,105);label.sizeDelta=new Vector2(315,53);
                    label.GetComponent<Text>().fontSize=32;i++;
                }
                v.nodes[2].anchoredPosition=new Vector2(0,713);
                v.nodes[4].sizeDelta=Vector2.one*560;
                PrefabUtility.SaveAsPrefabAsset(evo,Screens+"Evolution.prefab");
            }finally{PrefabUtility.UnloadPrefabContents(evo);}
            EditorUtility.SetDirty(this);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(gameObject.scene);
        }finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(sandbox);}
    }
    GenesisScreen MakeScreen(string name,string page,Phase state){
        var root=new GameObject(name,typeof(RectTransform),typeof(Canvas));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,gameObject.scene);
        root.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        var size=new Vector2(1080,1920);((RectTransform)root.transform).sizeDelta=size;
        var bg=Picture(root.transform,Existing(0),0,0,1167,2074,Color.white);
        bg.name="Biome";content=Rect("Layout",root.transform,Vector2.zero,size);
        var v=content.gameObject.AddComponent<GenesisScreen>();v.background=bg;v.layout=content;
        captureNodes=new List<RectTransform>();panel=page;phase=state;
        if(page=="biomes")ChooseBiome();else if(page!="")SubPanel();else if(state==Phase.Paused)PauseUI();else EndUI();
        v.nodes=captureNodes.ToArray();captureNodes=null;v.defaults=new string[v.nodes.Length];
        for(int i=0;i<v.nodes.Length;i++){
            var node=v.nodes[i];var txt=node.GetComponent<Text>();var btn=node.GetComponent<Button>();
            v.defaults[i]=txt?txt.text:"";
            node.name=(i+1).ToString("D2")+" "+(txt?txt.text.Replace("/","·"):btn?"Button":"Art");
        }
        PrefabUtility.SaveAsPrefabAsset(root,Screens+name+".prefab");
        return ReadScreen(name);
    }
 }
}
#endif
