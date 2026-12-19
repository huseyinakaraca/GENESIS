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
        // A shared ribbon keeps bank and center shading in one surface, both in the editor and in battle.
        static readonly float[] Across = { -1f, -.92f, -.86f, -.74f, -.10f, -.035f, 0f, .035f, .10f, .74f, .86f, .92f, 1f };
        static readonly float[] Opacity = { 0f, .82f, 1f, .58f, .63f, .72f, .84f, .72f, .63f, .58f, 1f, .82f, 0f };

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (Route == null || Route.Length < 2) return;
            BuildRibbon(Curve(Route), color, 120f, mesh);
        }

        public static void BuildRibbon(Vector2[] sampledRoute, Color tint, float scale, VertexHelper mesh)
        {
            var points = new List<Vector2>(sampledRoute.Length);
            foreach (var point in sampledRoute)
                if (points.Count == 0 || (point - points[points.Count - 1]).sqrMagnitude > 1e-8f)
                    points.Add(point);
            if (points.Count < 2) return;

            int count = points.Count;
            var distance = new float[count];
            var direction = new Vector2[count - 1];
            var normal = new Vector2[count];
            var halfWidth = new float[count];

            for (int i = 0; i < direction.Length; i++)
            {
                Vector2 segment = points[i + 1] - points[i];
                float length = segment.magnitude;
                direction[i] = segment / length;
                distance[i + 1] = distance[i] + length;
            }
            float total = distance[count - 1];
            for (int i = 0; i < count; i++)
            {
                Vector2 incoming = direction[Mathf.Max(0, i - 1)];
                Vector2 outgoing = direction[Mathf.Min(i, direction.Length - 1)];
                Vector2 tangent = incoming + outgoing;
                if (tangent.sqrMagnitude < 1e-6f) tangent = outgoing;
                normal[i] = Vector2.Perpendicular(tangent.normalized);
                float t = distance[i] / total;
                halfWidth[i] = .37f + .045f * Mathf.Sin(16f * t) + .012f * Mathf.Sin(41f * t);
            }

            // Leave space between adjacent cross-sections on tight bends so the inner bank cannot fold over itself.
            for (int i = 0; i < direction.Length; i++)
            {
                float projection = Mathf.Abs(Vector2.Dot(normal[i], direction[i])) * halfWidth[i]
                    + Mathf.Abs(Vector2.Dot(normal[i + 1], direction[i])) * halfWidth[i + 1];
                float allowed = (distance[i + 1] - distance[i]) * .82f;
                if (projection <= allowed) continue;
                float factor = allowed / projection;
                halfWidth[i] *= factor;
                halfWidth[i + 1] *= factor;
            }

            // Spread tightening along the bank, avoiding sudden changes in width.
            for (int i = 1; i < count; i++)
                halfWidth[i] = Mathf.Min(halfWidth[i], halfWidth[i - 1] + .42f * (distance[i] - distance[i - 1]));
            for (int i = count - 2; i >= 0; i--)
                halfWidth[i] = Mathf.Min(halfWidth[i], halfWidth[i + 1] + .42f * (distance[i + 1] - distance[i]));

            int columns = Across.Length;
            for (int i = 0; i < count; i++)
            {
                float endFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(distance[i], total - distance[i]) / .48f));
                for (int j = 0; j < columns; j++)
                {
                    Color vertexColor = tint;
                    vertexColor.a *= Opacity[j] * endFade;
                    Vector2 position = points[i] + normal[i] * (Across[j] * halfWidth[i]);
                    mesh.AddVert(position * scale, vertexColor, Vector2.zero);
                    if (i == 0 || j == 0) continue;
                    int current = i * columns + j;
                    mesh.AddTriangle(current - columns - 1, current - columns, current);
                    mesh.AddTriangle(current - columns - 1, current, current - 1);
                }
            }
        }
    }
}
