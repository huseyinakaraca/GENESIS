#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Genesis.Editor
{
    static class GenesisBoardGizmos
    {
        const float UnitsToCanvas = 120f;
        const float SilyumRange = 2.6f;
        const float SporeRange = 3.1f;
        const float VesperRange = 3.5f;
        const float CrystalBonus = 0.4f;

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected | GizmoType.InSelectionHierarchy)]
        static void DrawBoardOverlay(GenesisScreen screen, GizmoType gizmoType)
        {
            if (!screen || !screen.channel || screen.sockets == null || screen.sockets.Length == 0 || !screen.layout)
                return;
            if (screen.channel.Route == null || screen.channel.Route.Length < 2)
                return;

            bool isCrystal = screen.transform.root.name.Contains("Crystal") || screen.name.Contains("Crystal");
            float rangeBonus = isCrystal ? CrystalBonus : 0f;

            var route = (Vector2[])screen.channel.Route.Clone();
            if (screen.nucleus)
                route[route.Length - 1] = screen.nucleus.rectTransform.anchoredPosition / UnitsToCanvas;
            var path = GenesisChannel.Curve(route);

            Transform space = screen.layout;
            Matrix4x4 prevMatrix = Gizmos.matrix;
            Gizmos.matrix = space.localToWorldMatrix;

            // Draw exact enemy spline + direction chevrons
            Color routeColor = screen.channel.color;
            routeColor.a = 0.9f;
            Gizmos.color = routeColor;
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector3 a = (Vector3)(path[i] * UnitsToCanvas);
                Vector3 b = (Vector3)(path[i + 1] * UnitsToCanvas);
                Gizmos.DrawLine(a, b);
                if (i % 10 == 4)
                {
                    Vector2 dir = (path[i + 1] - path[i]).normalized;
                    Vector2 n = Vector2.Perpendicular(dir);
                    Vector3 tip = (Vector3)((path[i + 1] + dir * 0.14f) * UnitsToCanvas);
                    Gizmos.DrawLine(tip, (Vector3)((path[i + 1] - dir * 0.08f + n * 0.12f) * UnitsToCanvas));
                    Gizmos.DrawLine(tip, (Vector3)((path[i + 1] - dir * 0.08f - n * 0.12f) * UnitsToCanvas));
                }
            }

            // Nucleus marker
            if (screen.nucleus)
            {
                Gizmos.color = new Color(1f, 0.72f, 0.25f, 0.85f);
                Handles.color = Gizmos.color;
                Handles.matrix = space.localToWorldMatrix;
                Handles.DrawWireDisc((Vector3)(route[route.Length - 1] * UnitsToCanvas), Vector3.forward, 0.75f * UnitsToCanvas);
            }

            // Draw sockets and Lv1 range circles for selected socket(s)
            Transform activeT = Selection.activeTransform;
            bool boardSelected = (gizmoType & (GizmoType.Selected | GizmoType.InSelectionHierarchy)) != 0;

            Handles.matrix = space.localToWorldMatrix;
            var style = new GUIStyle(EditorStyles.miniBoldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            for (int i = 0; i < screen.sockets.Length; i++)
            {
                var sock = screen.sockets[i];
                if (!sock) continue;

                Vector2 boardPos = sock.anchoredPosition / UnitsToCanvas;
                float minDist = float.MaxValue;
                for (int k = 0; k < path.Length; k++)
                {
                    float d = Vector2.Distance(boardPos, path[k]);
                    if (d < minDist) minDist = d;
                }

                bool deadForSilyum = minDist > SilyumRange + rangeBonus;
                bool sockSelected = activeT && (activeT == sock || activeT.IsChildOf(sock));

                Color ringCol = deadForSilyum
                    ? new Color(1f, 0.28f, 0.22f, 0.95f)
                    : (sockSelected ? new Color(1f, 0.9f, 0.35f, 1f) : new Color(0.37f, 0.95f, 0.82f, 0.85f));

                Handles.color = ringCol;
                Vector3 center = (Vector3)sock.anchoredPosition;
                Handles.DrawWireDisc(center, Vector3.forward, 0.68f * UnitsToCanvas);
                Handles.Label(center + new Vector3(0f, 0.92f * UnitsToCanvas, 0f),
                    deadForSilyum ? $"S{i} (UZAK! {minDist:0.00})" : $"S{i} ({minDist:0.00})", style);

                if (sockSelected || (boardSelected && deadForSilyum))
                {
                    Handles.color = new Color(0.38f, 0.88f, 1f, sockSelected ? 0.9f : 0.4f);
                    Handles.DrawWireDisc(center, Vector3.forward, (SilyumRange + rangeBonus) * UnitsToCanvas);

                    if (sockSelected)
                    {
                        Handles.color = new Color(0.86f, 0.98f, 0.35f, 0.65f);
                        Handles.DrawWireDisc(center, Vector3.forward, (SporeRange + rangeBonus) * UnitsToCanvas);
                        Handles.color = new Color(0.55f, 0.92f, 1f, 0.45f);
                        Handles.DrawWireDisc(center, Vector3.forward, (VesperRange + rangeBonus) * UnitsToCanvas);
                    }
                }
            }

            Gizmos.matrix = prevMatrix;
            Handles.matrix = Matrix4x4.identity;
        }
    }
}
#endif
