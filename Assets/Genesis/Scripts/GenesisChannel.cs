using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
namespace Genesis
{
    // Editor preview and gameplay use the same spline, in board units.
    public sealed class GenesisChannel : MaskableGraphic
    {
        public Vector2[] Route = {
            new Vector2(0,5.45f), new Vector2(-1.25f,4.35f), new Vector2(-1.3f,2.9f),
            new Vector2(.9f,1.65f), new Vector2(1.25f,.15f), new Vector2(-.9f,-1.2f),
            new Vector2(-.65f,-2.45f), new Vector2(0,-3.65f) };
        public static Vector2[] Curve(Vector2[] Route){
            var points=new List<Vector2>();
            for(int i=0;i<Route.Length-1;i++) {
                Vector2 a=Route[Mathf.Max(0,i-1)], b=Route[i], c=Route[i+1], d=Route[Mathf.Min(Route.Length-1,i+2)];
                for(int j=0;j<10;j++) {
                    float t=j/10f, t2=t*t, t3=t2*t;
                    points.Add(.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t2+(-a+3*b-3*c+d)*t3));
                }
            }
            points.Add(Route[Route.Length-1]); return points.ToArray();
        }
        protected override void OnPopulateMesh(VertexHelper mesh){
            mesh.Clear();
            if(Route==null || Route.Length<2)return;
            var path=Curve(Route);
            for(int i=0;i<path.Length;i++){
                var normal=Vector2.Perpendicular((path[Mathf.Min(path.Length-1,i+1)]-path[Mathf.Max(i-1,0)]).normalized);
                for(int j=-2;j<=2;j++){
                    Color c=color;c.a*=j==0?.7f:Mathf.Abs(j)==1?1:0;
                    float offset=j==0?0:Mathf.Sign(j)*(Mathf.Abs(j)==1?.32f:.38f);
                    mesh.AddVert((path[i]+normal*offset)*120f,c,Vector2.zero);
                    if(i>0 && j>-2){
                        int n=mesh.currentVertCount-1;mesh.AddTriangle(n-6,n-5,n);mesh.AddTriangle(n-6,n,n-1);
                    }
                }
            }
        }
    }
}
