#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        [ContextMenu("Validate screen bindings")]
        public void ValidateScreens()
        {
            Debug.Log(ValidateScreensReport());
        }

        public string ValidateScreensReport()
        {
            var screens = new (string label, GenesisScreen screen, bool isBoard)[]
            {
                ("menuView",       menuView,       false),
                ("battleView",     battleView,     true),
                ("collectionView", collectionView, false),
                ("evolutionView",  evolutionView,  false),
                ("settingsView",   settingsView,   false),
                ("biomePicker",    biomePicker,    false),
                ("victory",        victory,        false),
                ("defeat",         defeat,         false),
                ("dossier",        dossier,        false),
                ("pauseView",      pauseView,      false),
                ("geneView",       geneView,       false),
                ("volcanic",       volcanic,       true),
                ("crystal",        crystal,        true),
                ("achievementsView", achievementsView, false),
                ("encyclopediaView", encyclopediaView, false),
            };

            var issues = new List<string>();
            int checkedNodes = 0;
            GenesisScreen refBoard = battleView;

            foreach (var entry in screens)
            {
                var s = entry.screen;
                if (!s)
                {
                    issues.Add(entry.label + ": missing GenesisScreen reference");
                    continue;
                }
                if (!s.layout) issues.Add(entry.label + ": missing layout RectTransform");
                if (!s.background) issues.Add(entry.label + ": missing background Image");
                else if (!s.background.sprite) issues.Add(entry.label + ": missing background sprite");

                if (s.nodes == null || s.nodes.Length == 0)
                {
                    issues.Add(entry.label + ": empty nodes array");
                    continue;
                }

                var seen = new HashSet<RectTransform>();
                for (int i = 0; i < s.nodes.Length; i++)
                {
                    var node = s.nodes[i];
                    if (!node)
                    {
                        issues.Add(entry.label + ": null node at index " + i);
                        continue;
                    }
                    if (!seen.Add(node))
                        issues.Add(entry.label + ": duplicate node '" + node.name + "' at index " + i);
                    if (s.layout && !node.IsChildOf(s.layout))
                        issues.Add(entry.label + ": node '" + node.name + "' (index " + i + ") is not under layout");
                }
                checkedNodes += s.nodes.Length;

                if (s.defaults == null || s.defaults.Length != s.nodes.Length)
                    issues.Add(entry.label + ": defaults length mismatch (" + (s.defaults == null ? 0 : s.defaults.Length) + " vs " + s.nodes.Length + ")");

                if (entry.isBoard)
                {
                    if (s.sockets == null || s.sockets.Length != Slots.Length)
                        issues.Add(entry.label + ": socket count mismatch (" + (s.sockets == null ? 0 : s.sockets.Length) + " vs " + Slots.Length + ")");
                    else
                    {
                        for (int k = 0; k < s.sockets.Length; k++)
                            if (!s.sockets[k]) issues.Add(entry.label + ": null socket at " + k);
                    }
                    if (!s.channel || s.channel.Route == null || s.channel.Route.Length < 2)
                        issues.Add(entry.label + ": invalid channel route");
                    if (!s.nucleus)
                        issues.Add(entry.label + ": missing nucleus reference");

                    // Structural parity against battleView so board indices cannot drift
                    if (refBoard && s != refBoard && refBoard.nodes != null)
                    {
                        if (s.nodes.Length != refBoard.nodes.Length)
                        {
                            issues.Add(entry.label + ": node count drift vs battleView (" + s.nodes.Length + " vs " + refBoard.nodes.Length + ")");
                        }
                        else
                        {
                            for (int i = 0; i < s.nodes.Length; i++)
                            {
                                var a = refBoard.nodes[i];
                                var b = s.nodes[i];
                                if (!a || !b) continue;
                                int sigA = (a.GetComponent<Image>() ? 1 : 0) | (a.GetComponent<Text>() ? 2 : 0) | (a.GetComponent<Button>() ? 4 : 0);
                                int sigB = (b.GetComponent<Image>() ? 1 : 0) | (b.GetComponent<Text>() ? 2 : 0) | (b.GetComponent<Button>() ? 4 : 0);
                                if (sigA != sigB)
                                    issues.Add(entry.label + ": component mismatch vs battleView at index " + i + " (" + b.name + ")");
                            }
                        }
                    }
                }
            }

            if (issues.Count > 0)
                throw new InvalidOperationException("ValidateScreens failed (" + issues.Count + " issues): " + string.Join("; ", issues));

            return "ValidateScreens OK: " + screens.Length + "/15 screens, " + checkedNodes + " nodes verified (3 board parity OK).";
        }
    }
}
#endif
