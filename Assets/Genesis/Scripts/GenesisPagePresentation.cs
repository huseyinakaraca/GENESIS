using UnityEngine;
using UnityEngine.UI;

namespace Genesis
{
    public sealed class GenesisPagePresentation : MonoBehaviour
    {
        [SerializeField] RectTransform preview;
        [SerializeField] Color backdrop = new Color(.025f, .066f, .100f, .91f);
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
        }

        public void ApplyLayout(RectTransform visibleRoot)
        {
            if (!preview || !visibleRoot) return;
            ApplyChildren(visibleRoot, preview);
        }

        static void ApplyChildren(RectTransform runtime, RectTransform authored)
        {
            foreach (Transform child in runtime)
            {
                var target = child as RectTransform;
                var source = authored.Find(child.name) as RectTransform;
                if (!source || !target) continue;

                // The list body height is calculated from live content. The viewport and rows are editable.
                var scroll = runtime.GetComponent<ScrollRect>();
                if (!scroll || scroll.content != target)
                {
                    target.anchorMin = source.anchorMin;
                    target.anchorMax = source.anchorMax;
                    target.pivot = source.pivot;
                    target.anchoredPosition = source.anchoredPosition;
                    target.sizeDelta = source.sizeDelta;
                }

                if (target.TryGetComponent<Text>(out var text) && source.TryGetComponent<Text>(out var template))
                {
                    text.font = template.font;
                    text.fontSize = template.fontSize;
                    text.fontStyle = template.fontStyle;
                    text.alignment = template.alignment;
                    text.lineSpacing = template.lineSpacing;
                    text.resizeTextForBestFit = template.resizeTextForBestFit;
                    text.resizeTextMinSize = template.resizeTextMinSize;
                    text.resizeTextMaxSize = template.resizeTextMaxSize;
                }
                ApplyChildren(target, source);
            }
        }
    }
}
