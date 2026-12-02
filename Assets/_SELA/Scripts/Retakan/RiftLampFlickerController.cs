using System.Collections.Generic;
using UnityEngine;
using SELA.UI;

namespace SELA.Gameplay
{
    /// <summary>
    /// Makes all indoor/corridor lamps (Point & Spot lights + emissive lamp meshes) blink violently
    /// with erratic short-circuit bursts, sudden blackouts, and power surges during Retakan 1-3.
    /// Automatically steps down to a gentle slow pulse when Reduce Motion or Atmosfer Tenang is active.
    /// </summary>
    public class RiftLampFlickerController : MonoBehaviour
    {
        struct LampEntry
        {
            public Light light;
            public float baseIntensity;
            public float stateTimer;
            public float stepTimer;
            public int mode; // 0 = violent strobe burst, 1 = dead blackout, 2 = unstable buzz
            public float currentMult;
            public float phaseOffset;
        }

        struct EmissiveEntry
        {
            public Renderer renderer;
            public Color baseEmission;
            public int lampIndex;
        }

        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        readonly List<LampEntry> lamps = new List<LampEntry>();
        readonly List<EmissiveEntry> emissives = new List<EmissiveEntry>();
        MaterialPropertyBlock mpb;

        float globalOutageCooldown = 2.8f;
        float globalOutageRemaining;
        float globalSurgeRemaining;

        void Start()
        {
            mpb = new MaterialPropertyBlock();
            CollectLamps();
        }

        void CollectLamps()
        {
            lamps.Clear();
            emissives.Clear();

            var allLights = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allLights.Length; i++)
            {
                var l = allLights[i];
                if (l == null || !l.enabled) continue;
                if (l.type != LightType.Point && l.type != LightType.Spot) continue;

                float baseInt = Mathf.Max(0.25f, l.intensity);
                lamps.Add(new LampEntry
                {
                    light = l,
                    baseIntensity = baseInt,
                    stateTimer = Random.Range(0.2f, 0.7f),
                    stepTimer = Random.Range(0.02f, 0.06f),
                    mode = Random.Range(0, 3),
                    currentMult = 1f,
                    phaseOffset = Random.Range(0f, 12f)
                });
            }

            if (lamps.Count == 0) return;

            // Match emissive lamp meshes (SM_Lampu*) to their closest lamp light so bulbs flash in sync
            var renderers = FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || r.sharedMaterial == null) continue;
                string n = r.gameObject.name.ToLowerInvariant();
                string pn = r.transform.parent != null ? r.transform.parent.name.ToLowerInvariant() : string.Empty;
                if (!n.Contains("lampu") && !pn.Contains("lampu")) continue;
                if (!r.sharedMaterial.HasProperty(EmissionColorId)) continue;

                Color baseEm = r.sharedMaterial.GetColor(EmissionColorId);
                if (baseEm.maxColorComponent <= 0.01f)
                    baseEm = new Color(1.0f, 0.88f, 0.65f, 1f);

                int bestIdx = 0;
                float bestDist = float.PositiveInfinity;
                Vector3 pos = r.transform.position;
                for (int j = 0; j < lamps.Count; j++)
                {
                    float d = (lamps[j].light.transform.position - pos).sqrMagnitude;
                    if (d < bestDist) { bestDist = d; bestIdx = j; }
                }

                emissives.Add(new EmissiveEntry
                {
                    renderer = r,
                    baseEmission = baseEm,
                    lampIndex = bestIdx
                });
            }
        }

        void Update()
        {
            if (lamps.Count == 0) return;

            float dt = Time.unscaledDeltaTime;
            bool safeMode = GameSettings.ReduceMotion || GameSettings.LowAtmosphere;

            if (safeMode)
            {
                float slowPulse = 0.55f + 0.25f * Mathf.Sin(Time.unscaledTime * 1.4f);
                for (int i = 0; i < lamps.Count; i++)
                {
                    var e = lamps[i];
                    if (e.light == null) continue;
                    e.currentMult = slowPulse;
                    e.light.intensity = e.baseIntensity * slowPulse;
                    lamps[i] = e;
                }
                SyncEmissives();
                return;
            }

            // Periodic corridor-wide violent blackout + bright power surge
            if (globalOutageRemaining > 0f)
            {
                globalOutageRemaining -= dt;
                if (globalOutageRemaining <= 0f)
                    globalSurgeRemaining = Random.Range(0.08f, 0.16f);
            }
            else if (globalSurgeRemaining > 0f)
            {
                globalSurgeRemaining -= dt;
            }
            else
            {
                globalOutageCooldown -= dt;
                if (globalOutageCooldown <= 0f)
                {
                    globalOutageRemaining = Random.Range(0.14f, 0.34f);
                    globalOutageCooldown = Random.Range(2.6f, 5.2f);
                }
            }

            for (int i = 0; i < lamps.Count; i++)
            {
                var e = lamps[i];
                if (e.light == null) continue;

                e.stateTimer -= dt;
                if (e.stateTimer <= 0f)
                {
                    // Heavily bias toward violent strobe bursts (55%) & abrupt blackouts (25%)
                    float roll = Random.value;
                    if (roll < 0.55f)
                    {
                        e.mode = 0;
                        e.stateTimer = Random.Range(0.30f, 0.90f);
                    }
                    else if (roll < 0.80f)
                    {
                        e.mode = 1;
                        e.stateTimer = Random.Range(0.10f, 0.38f);
                    }
                    else
                    {
                        e.mode = 2;
                        e.stateTimer = Random.Range(0.18f, 0.50f);
                    }
                    e.stepTimer = 0f;
                }

                e.stepTimer -= dt;
                if (e.stepTimer <= 0f)
                {
                    if (e.mode == 0)
                    {
                        // Violent rapid on/off + high-intensity electrical spike
                        e.stepTimer = Random.Range(0.022f, 0.068f);
                        float r = Random.value;
                        if (r < 0.46f) e.currentMult = 0f;
                        else if (r < 0.72f) e.currentMult = Random.Range(1.45f, 2.25f);
                        else e.currentMult = Random.Range(0.12f, 0.45f);
                    }
                    else if (e.mode == 1)
                    {
                        // Pitch-black drop with rare micro-spark
                        e.stepTimer = Random.Range(0.04f, 0.11f);
                        e.currentMult = Random.value < 0.16f ? Random.Range(0.95f, 1.65f) : 0f;
                    }
                    else
                    {
                        // Erratic buzzing dim glow
                        e.stepTimer = Random.Range(0.03f, 0.08f);
                        e.currentMult = Random.Range(0.25f, 0.95f);
                    }
                }

                float finalMult = e.currentMult;
                if (globalOutageRemaining > 0f)
                    finalMult = 0f;
                else if (globalSurgeRemaining > 0f)
                    finalMult = 1.95f;

                e.light.intensity = e.baseIntensity * finalMult;
                lamps[i] = e;
            }

            SyncEmissives();
        }

        void SyncEmissives()
        {
            for (int i = 0; i < emissives.Count; i++)
            {
                var em = emissives[i];
                if (em.renderer == null || em.lampIndex < 0 || em.lampIndex >= lamps.Count) continue;
                float mult = lamps[em.lampIndex].currentMult;
                if (globalOutageRemaining > 0f) mult = 0f;
                else if (globalSurgeRemaining > 0f) mult = 1.95f;

                em.renderer.GetPropertyBlock(mpb);
                mpb.SetColor(EmissionColorId, em.baseEmission * Mathf.Clamp(mult, 0f, 2.2f));
                em.renderer.SetPropertyBlock(mpb);
            }
        }
    }
}
