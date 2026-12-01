using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SELA.Core;
using SELA.UI;

namespace SELA.Gameplay
{
    /// <summary>
    /// Smoothly modulates URP Post-Processing (Vignette, WhiteBalance, ColorAdjustments)
    /// based on Raka's current Tekanan (0-6) without harsh flashes or jumpscares.
    /// Automatically returns to calm baseline whenever GameSettings.LowAtmosphere is enabled.
    /// </summary>
    public class PressureAtmosphereController : MonoBehaviour
    {
        [Header("Target Volume (auto-found if empty)")]
        [SerializeField] Volume globalVolume;

        [Header("Smoothing")]
        [SerializeField] float blendSpeed = 2.5f;

        Vignette vignette;
        WhiteBalance whiteBalance;
        ColorAdjustments colorAdjustments;

        float baseVignette = 0.18f;
        float baseTemperature = 5f;
        float baseSaturation = 8f;

        VolumeProfile runtimeProfile;
        bool initialized;

        void Start()
        {
            InitializeVolume();
        }

        void OnDestroy()
        {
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

            // Clone profile at runtime so SELA_PostProcessProfile.asset is never mutated on disk.
            runtimeProfile = Instantiate(globalVolume.sharedProfile);
            globalVolume.profile = runtimeProfile;

            if (runtimeProfile.TryGet(out vignette))
                baseVignette = vignette.intensity.value;
            if (runtimeProfile.TryGet(out whiteBalance))
                baseTemperature = whiteBalance.temperature.value;
            if (runtimeProfile.TryGet(out colorAdjustments))
                baseSaturation = colorAdjustments.saturation.value;

            initialized = true;
        }

        void Update()
        {
            if (!initialized) return;

            int pressure = 0;
            var ctrl = GameLoopController.Instance;
            if (ctrl != null && ctrl.State != null)
                pressure = ctrl.State.pressure;

            float targetVignette = baseVignette;
            float targetTemp = baseTemperature;
            float targetSat = baseSaturation;

            if (!GameSettings.LowAtmosphere && pressure >= 3)
            {
                if (pressure == 3)
                {
                    targetVignette = Mathf.Max(baseVignette, 0.27f);
                    targetTemp = baseTemperature - 8f;
                    targetSat = baseSaturation - 10f;
                }
                else if (pressure == 4)
                {
                    targetVignette = Mathf.Max(baseVignette, 0.34f);
                    targetTemp = baseTemperature - 14f;
                    targetSat = baseSaturation - 18f;
                }
                else
                {
                    // Tekanan 5-6: heavy focus without harsh darkness
                    targetVignette = Mathf.Max(baseVignette, 0.42f);
                    targetTemp = baseTemperature - 20f;
                    targetSat = baseSaturation - 26f;
                }
            }

            float step = GameSettings.ReduceMotion ? 1f : Mathf.Clamp01(Time.unscaledDeltaTime * blendSpeed);

            if (vignette != null)
                vignette.intensity.value = Mathf.Lerp(vignette.intensity.value, targetVignette, step);
            if (whiteBalance != null)
                whiteBalance.temperature.value = Mathf.Lerp(whiteBalance.temperature.value, targetTemp, step);
            if (colorAdjustments != null)
                colorAdjustments.saturation.value = Mathf.Lerp(colorAdjustments.saturation.value, targetSat, step);
        }
    }
}
