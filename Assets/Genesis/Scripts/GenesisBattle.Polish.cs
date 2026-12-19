using System;
using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        // Keeps HP bars strictly horizontal above enemies/bosses even while their sprites wobble
        void KeepHealthBarHorizontal(Enemy e)
        {
            if (e == null || !e.bar || !e.bar.parent || !e.go) return;
            Transform barRoot = e.bar.parent;
            barRoot.rotation = Quaternion.identity;

            float worldOffsetY = e.boss ? 1.18f : e.miniBoss ? 0.92f : Mathf.Clamp(e.size * 0.62f, 0.44f, 0.78f);
            Vector3 enemyPos = e.go.transform.position;
            barRoot.position = new Vector3(enemyPos.x, enemyPos.y + worldOffsetY, enemyPos.z - 0.1f);

            float sx = Mathf.Max(0.05f, Mathf.Abs(e.go.transform.localScale.x));
            float sy = Mathf.Max(0.05f, Mathf.Abs(e.go.transform.localScale.y));
            float targetW = e.boss ? 1.55f : e.miniBoss ? 1.20f : 0.72f;
            float targetH = e.boss ? 0.14f : e.miniBoss ? 0.115f : 0.088f;
            barRoot.localScale = new Vector3(targetW / sx, targetH / sy, 1f);
        }

        // Organic core collapse VFX on defeat using pooled Rent/SpawnVfx
        public void PlayDefeatDissolveVfx(Vector2 corePos)
        {
            Color hot = new Color(1f, 0.36f, 0.24f, 0.95f);
            Color ember = new Color(1f, 0.64f, 0.26f, 0.90f);
            Color voidTint = new Color(0.28f, 0.08f, 0.14f, 0.85f);

            if (visuals && visuals.vfxDissolve)
            {
                SpawnVfx(visuals.vfxDissolve, corePos, hot, 0.55f, 3.6f, 0.95f, 70f, true);
                SpawnVfx(visuals.vfxDissolve, corePos, ember, 0.35f, 2.5f, 0.78f, -95f, true, 0.12f);
            }
            if (visuals && visuals.vfxBurst)
            {
                SpawnVfx(visuals.vfxBurst, corePos, hot, 0.4f, 3.1f, 0.68f, 45f, true, 0.04f);
            }

            // Implosion ring + radial fragments
            var shock = Rent(corePos, ember, 0.35f, false, 0.85f);
            shock.art.sprite = membrane ? membrane : glow;
            shock.startScale = 2.6f;
            shock.endScale = 0.2f;
            shock.to = new Vector2(0.2f, 0f);
            shock.spin = -90f;

            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float dist = 1.6f + (i % 3) * 0.55f;
                var shard = Rent(corePos + dir * 0.15f, i % 3 == 0 ? ember : i % 3 == 1 ? hot : voidTint, 0.34f, true, 0.72f + (i % 3) * 0.12f);
                shard.to = corePos + dir * dist;
                shard.bend = (i % 2 == 0 ? 1f : -1f) * 0.18f;
                shard.endScale = 0.06f;
            }
        }

        // Pooled additive VFX for the 4 active biological abilities (0=BioPulse, 1=ChronoSpore, 2=CoreShield, 3=Overgrowth)
        public void PlayAbilityVfx(int id, Vector2 pos, float radius)
        {
            float r = Mathf.Max(0.8f, radius);
            if (id == 0)
            {
                // BioPulse shockwave
                Color c = new Color(0.32f, 1f, 0.82f, 0.95f);
                Color coreC = new Color(0.82f, 1f, 0.96f, 0.92f);
                if (visuals && visuals.vfxBurst)
                    SpawnVfx(visuals.vfxBurst, pos, c, 0.45f, r * 1.45f, 0.52f, 80f, true);
                if (visuals && visuals.vfxSpawn)
                    SpawnVfx(visuals.vfxSpawn, pos, coreC, 0.3f, r * 1.15f, 0.42f, -120f, true, 0.05f);

                var ring = Rent(pos, c, 0.25f, false, 0.55f);
                ring.art.sprite = membrane ? membrane : glow;
                ring.startScale = 0.3f;
                ring.endScale = r * 1.85f;
                ring.to = new Vector2(r * 1.85f, 0f);
                if (vfxAddMat) ring.art.sharedMaterial = vfxAddMat;

                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * 0.25f;
                    var ray = Rent(pos, coreC, 0.36f, true, 0.36f);
                    ray.to = pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r * 0.92f);
                    ray.endScale = 0.08f;
                    if (vfxAddMat) ray.art.sharedMaterial = vfxAddMat;
                }
            }
            else if (id == 1)
            {
                // ChronoSpore frost-time field
                Color c = new Color(0.48f, 0.90f, 1f, 0.92f);
                Color violet = new Color(0.76f, 0.62f, 1f, 0.80f);
                if (visuals && visuals.vfxFrost)
                    SpawnVfx(visuals.vfxFrost, pos, c, 0.4f, r * 1.55f, 0.78f, -65f, true);
                if (visuals && visuals.vfxSpore)
                    SpawnVfx(visuals.vfxSpore, pos, violet, 0.35f, r * 1.3f, 0.70f, 55f, true, 0.08f);

                var field = Rent(pos, new Color(c.r, c.g, c.b, 0.65f), 0.3f, false, 0.90f);
                field.art.sprite = membrane ? membrane : glow;
                field.startScale = r * 1.9f;
                field.endScale = r * 1.55f;
                field.to = new Vector2(r * 1.55f, 0f);
                field.spin = -42f;
                if (vfxAddMat) field.art.sharedMaterial = vfxAddMat;
            }
            else if (id == 2)
            {
                // CoreShield barrier activation
                Vector2 target = core ? (Vector2)core.transform.position : pos;
                Color c = new Color(0.38f, 0.98f, 0.86f, 0.95f);
                Color hi = new Color(1f, 0.90f, 0.46f, 0.85f);
                if (visuals && visuals.vfxGuardian)
                    SpawnVfx(visuals.vfxGuardian, target, c, 0.8f, 3.3f, 0.68f, 35f, true);
                var hex = Rent(target, c, 0.6f, false, 0.62f);
                hex.art.sprite = membrane ? membrane : glow;
                hex.startScale = 0.8f;
                hex.endScale = 3.2f;
                hex.to = new Vector2(3.2f, 0f);
                hex.spin = 60f;
                if (vfxAddMat) hex.art.sharedMaterial = vfxAddMat;
                var glint = Rent(target, hi, 0.4f, false, 0.45f);
                glint.startScale = 0.5f;
                glint.endScale = 2.4f;
                glint.to = new Vector2(2.4f, 0f);
                if (vfxAddMat) glint.art.sharedMaterial = vfxAddMat;
            }
            else if (id == 3)
            {
                // Overgrowth surge across active units
                Color leaf = new Color(0.56f, 1f, 0.40f, 0.95f);
                Color goldTint = new Color(1f, 0.86f, 0.34f, 0.85f);
                if (visuals && visuals.vfxEvolution)
                    SpawnVfx(visuals.vfxEvolution, pos, leaf, 0.5f, 3.4f, 0.72f, 48f, true);

                if (units != null)
                {
                    for (int i = 0; i < units.Length; i++)
                    {
                        var u = units[i];
                        if (u == null || !u.go || !u.go.activeInHierarchy) continue;
                        Vector2 up = u.go.transform.position;
                        if (visuals && visuals.vfxEvolution)
                            SpawnVfx(visuals.vfxEvolution, up, leaf, 0.35f, 1.55f, 0.58f, 95f, true);
                        else
                            Burst(up, leaf, 1.5f);
                        var ring = Rent(up, goldTint, 0.2f, false, 0.48f);
                        ring.art.sprite = membrane ? membrane : glow;
                        ring.startScale = 0.4f;
                        ring.endScale = 1.65f;
                        ring.to = new Vector2(1.65f, 0f);
                        if (vfxAddMat) ring.art.sharedMaterial = vfxAddMat;
                    }
                }
            }
        }

        // Checks Viewport(Rect) across standard mobile portrait aspect ratios
        public string VerifyAspectRatiosReport()
        {
            var cases = new (string label, Rect area)[]
            {
                ("16:9",   new Rect(0, 0, 1080, 1920)),
                ("18:9",   new Rect(0, 0, 1080, 2160)),
                ("19.5:9", new Rect(0, 0, 1170, 2532)),
                ("20:9",   new Rect(0, 0, 1080, 2400)),
            };

            string summary = "";
            for (int i = 0; i < cases.Length; i++)
            {
                var c = cases[i];
                Rect v = Viewport(c.area);
                float aspect = v.width / Mathf.Max(1f, v.height);
                bool inside = v.xMin >= c.area.xMin - 0.01f && v.yMin >= c.area.yMin - 0.01f
                    && v.xMax <= c.area.xMax + 0.01f && v.yMax <= c.area.yMax + 0.01f;
                bool centered = Mathf.Abs(v.center.x - c.area.center.x) < 0.05f
                    && Mathf.Abs(v.center.y - c.area.center.y) < 0.05f;
                bool ratioOk = Mathf.Abs(aspect - (1080f / 1920f)) < 0.002f;

                if (!inside || !centered || !ratioOk)
                    throw new Exception($"Aspect ratio check failed on {c.label}: area={c.area} vp={v} inside={inside} centered={centered} ratio={aspect:0.000}");

                if (summary.Length > 0) summary += "; ";
                summary += $"{c.label}=({v.width:0}x{v.height:0} @ {v.x:0},{v.y:0})";
            }

            return "VerifyAspectRatios OK: 4/4 safe centered zero-overflow [" + summary + "]";
        }
    }
}
