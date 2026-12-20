using UnityEngine;
using UnityEngine.UI;

namespace Genesis
{
    public sealed class GenesisPagePresentation : MonoBehaviour
    {
        [SerializeField] RectTransform preview;
        [SerializeField] Color backdrop = new Color(0f, 0f, 0f, 0f);
        [SerializeField] Color surface = new Color(.10f, .17f, .21f, 1f);
        [SerializeField] Color primary = new Color(.22f, .47f, .43f, 1f);
        [SerializeField] Color foreground = new Color(.88f, .94f, .93f);
        [SerializeField] Color accent = new Color(.89f, .75f, .51f);

        public Color Accent => accent;

        public Color SurfaceColor(string name, Color input, bool sliced)
        {
            if (name == "Backdrop") return backdrop;
            if (!sliced) return input;
            if (name == "Play" || name.StartsWith("Play_", System.StringComparison.Ordinal)
                || name == "RestartBtn" || name == "BackButton")
                return Color.Lerp(primary, input, .18f);
            var blended = Color.Lerp(surface, input, .54f);
            blended.a = input.a;
            return blended;
        }

        public void FormatText(Text text, bool emphasis)
        {
            if (text.color == Color.white || text.color.r > .84f && text.color.g > .91f && text.color.b > .88f)
                text.color = foreground;
            else if (text.color.r >= .84f && text.color.g > .56f && text.color.b < .55f)
                text.color = accent;
            text.fontStyle = emphasis || text.fontSize >= 36 ? FontStyle.Bold : FontStyle.Normal;
            text.lineSpacing = 1.10f;
            if (!text.TryGetComponent<Outline>(out var outline)) outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.01f, .03f, .055f, .82f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
            outline.useGraphicAlpha = true;
            if (!text.TryGetComponent<Shadow>(out var shadow)) shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, .58f);
            shadow.effectDistance = new Vector2(1.5f, -2.0f);
            shadow.useGraphicAlpha = true;
        }

        [SerializeField] RectTransform hybridDetail;

        public void ApplyLayout(RectTransform visibleRoot, GenesisScreen screen, bool hybrid)
        {
            // Templates are siblings of Layout on the prefab asset. Only Layout is instantiated.
            var template = hybrid && hybridDetail ? hybridDetail : preview;
            if (template && visibleRoot) screen.ApplyDesign(visibleRoot, template);

        }
    }
}
