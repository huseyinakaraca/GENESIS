#if UNITY_EDITOR
namespace Genesis {
 public sealed partial class GenesisBattle {
    public string VerifyBiomes(){
        string log="";
        using(BeginIsolatedTest(freshSave: true, resetBoardOnExit: false, resetRegionOnExit: true)){
            for(int n=0;n<3;n++){
                PickRegion(n);Buy(1,1);Buy(2,2);
                for(int j=0;j<8000 && phase==Phase.Battle;j++){
                    for(int i=3;i<8;i++)if(units[i]==null && dna>=species[i%3].cost)Buy(i,i%3);
                    if(units[7]!=null && dna>=evolutionCost){
                        for(int i=0;i<8;i++)if(units[i].gene<0){dna-=evolutionCost;ApplyGene(units[i],i%2==0?0:4);adaptations++;break;}
                    }
                    Simulate(1/30f);AdvanceEffects(1/30f);
                }
                log+=RegionName(n)+" "+totalLength+" "+phase+" W"+wave+" kills "+kills+" hp "+hp+" boss "+(boss==null?-1:boss.hp)+"; ";
            }
            return log;
        }
    }
 }
}
#endif
