using UnityEngine;
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
#endif

namespace Genesis
{
    [ExecuteAlways]
    public sealed class GenesisGalleryVfxPreview : MonoBehaviour
    {
        public ParticleSystem ps;
        public bool previewInEditMode = true;
        public float loopDuration = 2.4f;
        float offset;

        void OnEnable()
        {
            if (!ps) ps = GetComponent<ParticleSystem>();
            offset = (Mathf.Abs(Mathf.RoundToInt(transform.position.x * 19f + transform.position.y * 31f)) % 100) * 0.024f;
#if UNITY_EDITOR
            GenesisVfxEditorTicker.Register(this);
#endif
            Step(0.35f);
        }

        void OnDisable()
        {
#if UNITY_EDITOR
            GenesisVfxEditorTicker.Unregister(this);
#endif
        }

        public void Step(float t)
        {
            if (!ps) return;
            float simTime = Mathf.Repeat(t + offset, Mathf.Max(0.4f, loopDuration));
            ps.Simulate(simTime, true, true, true);
        }
    }

#if UNITY_EDITOR
    [InitializeOnLoad]
    static class GenesisVfxEditorTicker
    {
        static readonly List<GenesisGalleryVfxPreview> Active = new List<GenesisGalleryVfxPreview>();
        static double lastTick;

        static GenesisVfxEditorTicker()
        {
            EditorApplication.update += Tick;
        }

        public static void Register(GenesisGalleryVfxPreview p)
        {
            if (p && !Active.Contains(p)) Active.Add(p);
        }

        public static void Unregister(GenesisGalleryVfxPreview p)
        {
            Active.Remove(p);
        }

        static void Tick()
        {
            if (Application.isPlaying) return;
            double now = EditorApplication.timeSinceStartup;
            if (now - lastTick < 0.05) return; // ~20 fps preview for gallery VFX
            lastTick = now;

            bool any = false;
            float t = (float)now;
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var p = Active[i];
                if (!p) { Active.RemoveAt(i); continue; }
                if (!p.previewInEditMode || !p.isActiveAndEnabled) continue;
                p.Step(t);
                any = true;
            }
            if (any) SceneView.RepaintAll();
        }
    }
#endif
}
