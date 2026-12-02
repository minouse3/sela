using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SELA.Core;
using SELA.UI;

namespace SELA.Gameplay
{
    /// <summary>
    /// Smoothly modulates URP Post-Processing (Vignette, WhiteBalance, ColorAdjustments,
    /// LensDistortion, ChromaticAberration) and queasy camera sway/tremble progressively
    /// from Tekanan 0 (bright & warm) up to Tekanan 6 (heavy gloom, dizzy sway & tremble).
    /// Performs a true deep-clone of every VolumeComponent so SELA_PostProcessProfile.asset
    /// is NEVER mutated on disk or in Unity Editor memory.
    /// </summary>
    public class PressureAtmosphereController : MonoBehaviour
    {
        public static Vector3 CurrentCameraSwayEuler { get; private set; }
        public static Vector3 CurrentCameraSwayPos { get; private set; }
        public static float CurrentFovOffset { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            CurrentCameraSwayEuler = Vector3.zero;
            CurrentCameraSwayPos = Vector3.zero;
            CurrentFovOffset = 0f;
        }

        [Header("Target Volume (auto-found if empty)")]
        [SerializeField] Volume globalVolume;

        [Header("Smoothing")]
        [SerializeField] float blendSpeed = 2.6f;

        Vignette vignette;
        WhiteBalance whiteBalance;
        ColorAdjustments colorAdjustments;
        LensDistortion lensDistortion;
        ChromaticAberration chromaticAberration;

        VolumeProfile runtimeProfile;
        readonly List<VolumeComponent> clonedComponents = new List<VolumeComponent>();
        bool initialized;

        float currentSwayStrength;
        float swayPhase;

        // Bright, warm baseline at Tekanan 0 (Cat Poster Kos)
        const float WarmVignette = 0.14f;
        const float WarmTemperature = 8f;
        const float WarmSaturation = 12f;
        const float WarmPostExposure = 0.20f;
        const float WarmContrast = 8f;

        void Start()
        {
            InitializeVolume();
        }

        void OnDestroy()
        {
            CurrentCameraSwayEuler = Vector3.zero;
            CurrentCameraSwayPos = Vector3.zero;
            CurrentFovOffset = 0f;

            for (int i = 0; i < clonedComponents.Count; i++)
            {
                if (clonedComponents[i] != null)
                    Destroy(clonedComponents[i]);
            }
            clonedComponents.Clear();

            if (runtimeProfile != null)
                Destroy(runtimeProfile);
        }

        void InitializeVolume()
        {
            if (globalVolume == null)
            {
                var volumes = FindObjectsByType<Volume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < volumes.Length; i++)
                {
                    if (volumes[i] != null && volumes[i].isGlobal && volumes[i].sharedProfile != null)
                    {
                        globalVolume = volumes[i];
                        break;
                    }
                }
            }

            if (globalVolume == null || globalVolume.sharedProfile == null)
                return;

            // TRUE deep-clone: create a brand-new VolumeProfile and Instantiate every VolumeComponent
            // individually so sharedProfile sub-assets are NEVER mutated in Editor memory or on disk!
            runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            runtimeProfile.name = "SELA_PostProcessProfile_RuntimeClone";
            var srcComponents = globalVolume.sharedProfile.components;
            for (int i = 0; i < srcComponents.Count; i++)
            {
                if (srcComponents[i] == null) continue;
                var clone = Instantiate(srcComponents[i]);
                clone.name = srcComponents[i].name + "_Runtime";
                runtimeProfile.components.Add(clone);
                clonedComponents.Add(clone);
            }

            if (!runtimeProfile.TryGet(out vignette))
            {
                vignette = runtimeProfile.Add<Vignette>(true);
                clonedComponents.Add(vignette);
            }
            if (!runtimeProfile.TryGet(out whiteBalance))
            {
                whiteBalance = runtimeProfile.Add<WhiteBalance>(true);
                clonedComponents.Add(whiteBalance);
            }
            if (!runtimeProfile.TryGet(out colorAdjustments))
            {
                colorAdjustments = runtimeProfile.Add<ColorAdjustments>(true);
                clonedComponents.Add(colorAdjustments);
            }
            if (!runtimeProfile.TryGet(out lensDistortion))
            {
                lensDistortion = runtimeProfile.Add<LensDistortion>(true);
                clonedComponents.Add(lensDistortion);
            }
            if (!runtimeProfile.TryGet(out chromaticAberration))
            {
                chromaticAberration = runtimeProfile.Add<ChromaticAberration>(true);
                clonedComponents.Add(chromaticAberration);
            }

            // Enable override states cleanly on our runtime clones
            vignette.active = true;
            vignette.intensity.overrideState = true;
            vignette.smoothness.overrideState = true;
            vignette.color.overrideState = true;
            whiteBalance.active = true;
            whiteBalance.temperature.overrideState = true;
            colorAdjustments.active = true;
            colorAdjustments.saturation.overrideState = true;
            colorAdjustments.postExposure.overrideState = true;
            colorAdjustments.contrast.overrideState = true;
            lensDistortion.active = true;
            lensDistortion.intensity.overrideState = true;
            lensDistortion.scale.overrideState = true;
            chromaticAberration.active = true;
            chromaticAberration.intensity.overrideState = true;

            // Initialize cleanly: snap straight to darkened Retakan vision if inside a Rift scene,
            // otherwise start warm at Tekanan 0 baseline.
            if (IsRiftActive())
            {
                vignette.color.value = new Color(0.03f, 0.04f, 0.06f, 1f);
                vignette.smoothness.value = 0.45f;
                vignette.intensity.value = GameSettings.LowAtmosphere ? 0.52f : 0.72f;
                whiteBalance.temperature.value = -38f;
                colorAdjustments.saturation.value = GameSettings.LowAtmosphere ? -38f : -68f;
                colorAdjustments.postExposure.value = GameSettings.LowAtmosphere ? -0.75f : -1.25f;
                colorAdjustments.contrast.value = 30f;
                lensDistortion.intensity.value = (GameSettings.LowAtmosphere || GameSettings.ReduceMotion) ? -0.04f : -0.12f;
                lensDistortion.scale.value = 1.02f;
                chromaticAberration.intensity.value = GameSettings.LowAtmosphere ? 0f : 0.24f;
            }
            else
            {
                vignette.color.value = Color.black;
                vignette.smoothness.value = 0.35f;
                vignette.intensity.value = WarmVignette;
                whiteBalance.temperature.value = WarmTemperature;
                colorAdjustments.saturation.value = WarmSaturation;
                colorAdjustments.postExposure.value = WarmPostExposure;
                colorAdjustments.contrast.value = WarmContrast;
                lensDistortion.intensity.value = 0f;
                lensDistortion.scale.value = 1f;
                chromaticAberration.intensity.value = 0f;
            }

            globalVolume.profile = runtimeProfile;
            initialized = true;
        }

        static bool IsRiftActive()
        {
            var ctrl = GameLoopController.Instance;
            if (ctrl != null)
            {
                return ctrl.IsInRiftScene || ctrl.IsLoadingRiftScene ||
                       (ctrl.State != null && ctrl.State.phase == GamePhase.InRift);
            }
            return GameLoopController.InferRiftIndexFromSceneName(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name) > 0;
        }

        void Update()
        {
            int pressure = 0;
            var ctrl = GameLoopController.Instance;
            if (ctrl != null && ctrl.State != null)
                pressure = Mathf.Clamp(ctrl.State.pressure, GameState.MinPressure, GameState.MaxPressure);

            bool inRift = IsRiftActive();
            float pulse = Mathf.Sin(Time.unscaledTime * 1.45f) * 0.5f + 0.5f;

            float targetVignette;
            float targetSmoothness;
            Color targetVignetteColor;
            float targetTemp;
            float targetSat;
            float targetExposure;
            float targetContrast;
            float targetDistortion;
            float targetChromatic;

            if (inRift)
            {
                // Darkened, closing-in tunnel vision during Retakan 1-3 (and onset transition)
                float breathe = GameSettings.ReduceMotion ? 0f : (Mathf.Sin(Time.unscaledTime * 1.15f) * 0.035f);
                targetVignette = GameSettings.LowAtmosphere ? 0.52f : (0.72f + breathe);
                targetSmoothness = 0.45f;
                targetVignetteColor = new Color(0.03f, 0.04f, 0.06f, 1f);
                targetTemp = -38f;
                targetSat = GameSettings.LowAtmosphere ? -38f : -68f;
                targetExposure = GameSettings.LowAtmosphere ? -0.75f : -1.25f;
                targetContrast = 30f;
                targetDistortion = (GameSettings.LowAtmosphere || GameSettings.ReduceMotion)
                    ? -0.04f
                    : -(0.12f + 0.04f * pulse);
                targetChromatic = GameSettings.LowAtmosphere ? 0f : 0.24f;
            }
            else
            {
                // Normalized 0..1 progression from Tekanan 0 (bright & warm) -> Tekanan 6 (heavy gloom)
                float t = GameSettings.LowAtmosphere ? 0f : (pressure / (float)GameState.MaxPressure);
                float gloomCurve = Mathf.Pow(t, 1.18f);

                targetVignette = Mathf.Lerp(WarmVignette, 0.52f, gloomCurve);
                targetSmoothness = 0.35f;
                targetVignetteColor = Color.black;
                targetTemp = Mathf.Lerp(WarmTemperature, -34f, gloomCurve);
                targetSat = Mathf.Lerp(WarmSaturation, -56f, gloomCurve);
                targetExposure = Mathf.Lerp(WarmPostExposure, -0.48f, gloomCurve);
                targetContrast = Mathf.Lerp(WarmContrast, 26f, gloomCurve);

                // Vertigo/queasy optical warp kicks in progressively from Tekanan 2 -> 6
                float opticalT = GameSettings.LowAtmosphere ? 0f : Mathf.InverseLerp(1.5f, 6f, pressure);
                targetDistortion = GameSettings.ReduceMotion
                    ? -0.05f * opticalT
                    : -(0.04f + 0.16f * opticalT + 0.04f * opticalT * pulse);
                if (opticalT <= 0.001f) targetDistortion = 0f;
                targetChromatic = 0.28f * opticalT * opticalT;
            }

            float targetScale = 1f + Mathf.Abs(targetDistortion) * 0.18f;
            float step = GameSettings.ReduceMotion ? 1f : Mathf.Clamp01(Time.unscaledDeltaTime * (inRift ? blendSpeed * 1.4f : blendSpeed));

            if (initialized)
            {
                if (vignette != null)
                {
                    vignette.intensity.value = Mathf.Lerp(vignette.intensity.value, targetVignette, step);
                    vignette.smoothness.value = Mathf.Lerp(vignette.smoothness.value, targetSmoothness, step);
                    vignette.color.value = Color.Lerp(vignette.color.value, targetVignetteColor, step);
                }
                if (whiteBalance != null)
                    whiteBalance.temperature.value = Mathf.Lerp(whiteBalance.temperature.value, targetTemp, step);
                if (colorAdjustments != null)
                {
                    colorAdjustments.saturation.value = Mathf.Lerp(colorAdjustments.saturation.value, targetSat, step);
                    colorAdjustments.postExposure.value = Mathf.Lerp(colorAdjustments.postExposure.value, targetExposure, step);
                    colorAdjustments.contrast.value = Mathf.Lerp(colorAdjustments.contrast.value, targetContrast, step);
                }
                if (lensDistortion != null)
                {
                    lensDistortion.intensity.value = Mathf.Lerp(lensDistortion.intensity.value, targetDistortion, step);
                    lensDistortion.scale.value = Mathf.Lerp(lensDistortion.scale.value, targetScale, step);
                }
                if (chromaticAberration != null)
                    chromaticAberration.intensity.value = Mathf.Lerp(chromaticAberration.intensity.value, targetChromatic, step);
            }

            UpdateCameraSway(inRift ? Mathf.Max(pressure, 4) : pressure);
        }

        void UpdateCameraSway(int pressure)
        {
            bool suppressAll = GameSettings.ReduceMotion || GameSettings.LowAtmosphere ||
                               PauseMenuController.IsPaused || SleepMenuController.IsSleeping ||
                               EndingFlowController.IsOpen || DiegeticActivityController.IsBusy;

            // Starts gently at Tekanan 1, gets progressively more swaying/queasy & trembling toward Tekanan 6
            float targetStrength = suppressAll ? 0f : Mathf.Clamp01(pressure / (float)GameState.MaxPressure);
            // Reduce sway cleanly while reading UI panels/laptop/phone so text remains legible
            if (CoreLoopDebugUI.IsPanelOpen || LaptopInteraction.AnyOpen || SleepMenuController.IsOpen)
                targetStrength *= 0.15f;

            currentSwayStrength = Mathf.Lerp(currentSwayStrength, targetStrength, Mathf.Clamp01(Time.unscaledDeltaTime * 3.2f));

            if (currentSwayStrength <= 0.005f)
            {
                CurrentCameraSwayEuler = Vector3.zero;
                CurrentCameraSwayPos = Vector3.zero;
                CurrentFovOffset = 0f;
                return;
            }

            // Quadratic intensity curve so Tekanan 1-2 = light unease, 3-4 = distinct queasy sway, 5-6 = strong dizzy rock & tremor
            float intensity = Mathf.Pow(currentSwayStrength, 1.35f);
            float tremorWeight = Mathf.InverseLerp(0.30f, 1.0f, currentSwayStrength); // Tremble kicks in noticeably from Tekanan 2-3+

            swayPhase += Time.unscaledDeltaTime * Mathf.Lerp(0.95f, 1.75f, currentSwayStrength);
            float t = swayPhase;

            // Mismatched low-frequency seasick waves (creates genuine queasy horizon sway!)
            float rollWave = (Mathf.Sin(t * 1.15f) * 0.65f + Mathf.Sin(t * 0.67f + 1.4f) * 0.35f) * 6.2f * intensity;
            float pitchWave = (Mathf.Sin(t * 0.89f + 0.7f) * 0.6f + Mathf.Cos(t * 1.43f) * 0.4f) * 3.1f * intensity;
            float yawWave = (Mathf.Cos(t * 0.77f + 2.1f) * 0.65f + Mathf.Sin(t * 1.31f) * 0.35f) * 2.4f * intensity;

            // High-frequency nervous micro-tremor via Perlin noise
            float nt = Time.unscaledTime * Mathf.Lerp(8.5f, 15.0f, currentSwayStrength);
            float tremorPitch = (Mathf.PerlinNoise(nt, 1.7f) - 0.5f) * 2f * 0.95f * tremorWeight;
            float tremorYaw = (Mathf.PerlinNoise(3.1f, nt) - 0.5f) * 2f * 0.85f * tremorWeight;
            float tremorRoll = (Mathf.PerlinNoise(nt * 0.8f, 7.3f) - 0.5f) * 2f * 1.10f * tremorWeight;

            CurrentCameraSwayEuler = new Vector3(
                pitchWave + tremorPitch,
                yawWave + tremorYaw,
                rollWave + tremorRoll);

            // Subtle dizzy head-drift position offset (meters)
            CurrentCameraSwayPos = new Vector3(
                Mathf.Sin(t * 0.92f) * 0.032f * intensity,
                Mathf.Sin(t * 1.54f + 0.5f) * 0.022f * intensity,
                Mathf.Cos(t * 0.74f) * 0.018f * intensity);

            // Subtle dizzy FOV breathing warp (expands/contracts gently at high pressure)
            CurrentFovOffset = Mathf.Sin(t * 1.05f + 0.3f) * 3.6f * intensity * tremorWeight;
        }
    }
}
