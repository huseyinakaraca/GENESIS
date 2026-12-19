using UnityEngine;
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
#endif

namespace Genesis
{
    [ExecuteAlways]
    public sealed class GenesisBioAnimator : MonoBehaviour
    {
        public enum Kind { Tower, Enemy, Boss, Hybrid, VFX }

        public Kind kind = Kind.Tower;
        [Range(1, 5)] public int tier = 1;
        public Transform visualRoot;
        public Transform auraRoot;
        public Transform secondaryRing;
        public SpriteRenderer bodyRenderer;
        public SpriteRenderer auraRenderer;
        public SpriteRenderer secondaryRenderer;
        public Color accentColor = new Color(0.37f, 0.95f, 0.82f, 1f);
        public float breatheAmp = 0.045f;
        public float breatheSpeed = 2.2f;
        public float swayAngle = 4f;
        public float swaySpeed = 1.6f;
        public float floatAmp = 0.06f;
        public float auraSpinSpeed = 28f;
        public bool previewInEditMode = true;

        float phaseOffset;
        Vector3 baseVisualScale = Vector3.one;
        Vector3 baseVisualPos = Vector3.zero;
        Vector3 baseAuraScale = Vector3.one;
        Vector3 baseSecondaryScale = Vector3.one;
        bool cached;

        void OnEnable()
        {
            CacheRestPose();
            phaseOffset = (Mathf.Abs(GetEntityIdSafe()) % 997) * 0.071f;
#if UNITY_EDITOR
            GenesisBioEditorTicker.Register(this);
#endif
            ApplyPose(GetClock());
        }

        void OnDisable()
        {
#if UNITY_EDITOR
            GenesisBioEditorTicker.Unregister(this);
#endif
        }

        int GetEntityIdSafe()
        {
            return Mathf.RoundToInt((transform.position.x * 37f + transform.position.y * 91f) * 10f);
        }

        void CacheRestPose()
        {
            if (cached) return;
            if (!visualRoot) visualRoot = transform;
            baseVisualScale = visualRoot.localScale;
            baseVisualPos = visualRoot.localPosition;
            if (auraRoot) baseAuraScale = auraRoot.localScale;
            if (secondaryRing) baseSecondaryScale = secondaryRing.localScale;
            cached = true;
        }

        public void ResetRestPose()
        {
            cached = false;
            CacheRestPose();
        }

        static float GetClock()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) return (float)EditorApplication.timeSinceStartup;
#endif
            return Time.time;
        }

        void Update()
        {
            if (Application.isPlaying)
                ApplyPose(Time.time + phaseOffset);
        }

        public void ApplyPose(float t)
        {
            if (!cached) CacheRestPose();
            float speedMul = kind == Kind.Boss ? 0.65f : kind == Kind.Enemy ? 1.25f : 0.9f + tier * 0.12f;
            float breathe = Mathf.Sin(t * breatheSpeed * speedMul);
            float sway = Mathf.Sin(t * swaySpeed * speedMul + 0.8f);
            float bob = Mathf.Cos(t * (swaySpeed * 0.85f) * speedMul);

            if (visualRoot)
            {
                float sx = 1f + breathe * breatheAmp;
                float sy = 1f - breathe * (breatheAmp * (kind == Kind.Enemy ? 0.85f : 0.55f));
                visualRoot.localScale = new Vector3(baseVisualScale.x * sx, baseVisualScale.y * sy, baseVisualScale.z);

                if (kind == Kind.Enemy || kind == Kind.Boss)
                {
                    visualRoot.localPosition = baseVisualPos + new Vector3(0f, bob * floatAmp, 0f);
                    visualRoot.localRotation = Quaternion.Euler(0f, 0f, sway * swayAngle);
                }
                else
                {
                    visualRoot.localPosition = baseVisualPos + new Vector3(0f, bob * floatAmp * 0.45f, 0f);
                    visualRoot.localRotation = Quaternion.Euler(0f, 0f, sway * swayAngle * 0.55f);
                }
            }

            if (auraRoot)
            {
                float tierBoost = 1f + (tier - 1) * 0.22f;
                auraRoot.localRotation = Quaternion.Euler(0f, 0f, t * auraSpinSpeed * (tier % 2 == 0 ? -1f : 1f) * (0.75f + tier * 0.18f));
                float pulse = 1f + Mathf.Sin(t * (2.0f + tier * 0.45f)) * (0.06f + tier * 0.015f);
                auraRoot.localScale = baseAuraScale * pulse;

                if (auraRenderer)
                {
                    Color c = accentColor;
                    if (tier == 5 && kind == Kind.Tower)
                        c = Color.Lerp(accentColor, new Color(1f, 0.82f, 0.35f, 1f), 0.55f + 0.25f * Mathf.Sin(t * 3.1f));
                    float baseA = kind == Kind.Boss ? 0.48f : Mathf.Clamp01(0.14f + tier * 0.11f) * (0.82f + 0.18f * Mathf.Sin(t * 2.8f * tierBoost));
                    c.a = baseA;
                    auraRenderer.color = c;
                }
            }

            if (secondaryRing)
            {
                secondaryRing.localRotation = Quaternion.Euler(0f, 0f, -t * (auraSpinSpeed * 1.45f));
                float p2 = 1f + Mathf.Cos(t * 3.1f) * 0.08f;
                secondaryRing.localScale = baseSecondaryScale * p2;
                if (secondaryRenderer)
                {
                    Color sc = tier >= 5 ? new Color(1f, 0.82f, 0.35f, 0.58f) : new Color(accentColor.r, accentColor.g, accentColor.b, 0.38f);
                    sc.a *= 0.78f + 0.22f * Mathf.Cos(t * 3.8f);
                    secondaryRenderer.color = sc;
                }
            }
        }
    }

#if UNITY_EDITOR
    [InitializeOnLoad]
    static class GenesisBioEditorTicker
    {
        static readonly List<GenesisBioAnimator> Active = new List<GenesisBioAnimator>();
        static double lastTick;

        static GenesisBioEditorTicker()
        {
            EditorApplication.update += Tick;
        }

        public static void Register(GenesisBioAnimator anim)
        {
            if (anim && !Active.Contains(anim))
                Active.Add(anim);
        }

        public static void Unregister(GenesisBioAnimator anim)
        {
            Active.Remove(anim);
        }

        static void Tick()
        {
            if (Application.isPlaying) return;
            double now = EditorApplication.timeSinceStartup;
            if (now - lastTick < 0.033) return; // ~30 fps in Edit Mode
            lastTick = now;

            bool any = false;
            float t = (float)now;
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var a = Active[i];
                if (!a) { Active.RemoveAt(i); continue; }
                if (!a.previewInEditMode || !a.isActiveAndEnabled) continue;
                a.ApplyPose(t);
                any = true;
            }
            if (any)
                SceneView.RepaintAll();
        }
    }
#endif
}
