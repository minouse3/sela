using System;
using UnityEngine;
using UnityEngine.Audio;

namespace SELA.UI
{
    public enum BootLoadMode
    {
        Default = 0,
        NewGame = 1,
        ContinueAutosave = 2,
        LoadDayStart = 3,
        LoadManualSlot = 4
    }

    public static class GameSettings
    {
        public static BootLoadMode PendingBootMode = BootLoadMode.Default;
        public static int PendingLoadSlotIndex = -1;
        public static string PendingRiftStateJson;
        public static int PendingRiftSceneIndex;
        public static int PendingCompletedRiftIndex;
        public static bool PendingCompletedRiftSkipped;
        public static bool UseFigmaToolkitUI;
        public static event Action OnTextScaleChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            PendingBootMode = BootLoadMode.Default;
            PendingLoadSlotIndex = -1;
            PendingRiftStateJson = null;
            PendingRiftSceneIndex = 0;
            PendingCompletedRiftIndex = 0;
            PendingCompletedRiftSkipped = false;
            UseFigmaToolkitUI = false;
            OnTextScaleChanged = null;
        }

        const string KeyMasterVol = "SELA_MasterVol";
        const string KeyBgmVol = "SELA_BGMVolume";
        const string KeyAmbienceVol = "SELA_AmbienceVol";
        const string KeyEffectsVol = "SELA_EffectsVol";
        const string KeySensitivity = "SELA_Sensitivity";
        const string KeyInvertY = "SELA_InvertY";
        const string KeyFov = "SELA_Fov";
        const string KeyReduceMotion = "SELA_ReduceMotion";
        const string KeyTextScaleIndex = "SELA_TextScaleIndex"; // 0 = 100%, 1 = 125%, 2 = 150%
        const string KeyLowAtmosphere = "SELA_LowAtmosphere";
        const string KeyContentNoticeSeen = "SELA_ContentNoticeSeen";

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(KeyMasterVol, 0.85f);
            set { PlayerPrefs.SetFloat(KeyMasterVol, Mathf.Clamp01(value)); AudioListener.volume = Mathf.Clamp01(value); }
        }

        public static float BgmVolume
        {
            get => PlayerPrefs.GetFloat(KeyBgmVol, 1f);
            set => PlayerPrefs.SetFloat(KeyBgmVol, Mathf.Clamp01(value));
        }

        public static float AmbienceVolume
        {
            get => EffectsVolume;
            set => EffectsVolume = value;
        }

        public static float EffectsVolume
        {
            get => PlayerPrefs.GetFloat(KeyEffectsVol, 0.9f);
            set
            {
                float clamped = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(KeyEffectsVol, clamped);
                PlayerPrefs.SetFloat(KeyAmbienceVol, clamped);
            }
        }

        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(KeySensitivity, 0.1f);
            set => PlayerPrefs.SetFloat(KeySensitivity, Mathf.Clamp(value, 0.03f, 0.35f));
        }

        public static bool InvertY
        {
            get => PlayerPrefs.GetInt(KeyInvertY, 0) == 1;
            set => PlayerPrefs.SetInt(KeyInvertY, value ? 1 : 0);
        }

        public static float FieldOfView
        {
            get => PlayerPrefs.GetFloat(KeyFov, 70f);
            set => PlayerPrefs.SetFloat(KeyFov, Mathf.Clamp(value, 60f, 90f));
        }

        public static bool ReduceMotion
        {
            get => PlayerPrefs.GetInt(KeyReduceMotion, 0) == 1;
            set => PlayerPrefs.SetInt(KeyReduceMotion, value ? 1 : 0);
        }

        /// <summary>0 = 100%, 1 = 125%, 2 = 150%.</summary>
        public static int TextScaleIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeyTextScaleIndex, 0), 0, 2);
            set
            {
                int clamped = Mathf.Clamp(value, 0, 2);
                PlayerPrefs.SetInt(KeyTextScaleIndex, clamped);
                OnTextScaleChanged?.Invoke();
            }
        }

        public static float TextScaleMultiplier => TextScaleIndex == 2 ? 1.5f : (TextScaleIndex == 1 ? 1.25f : 1.0f);

        public static bool HasSeenContentNotice
        {
            get => PlayerPrefs.GetInt(KeyContentNoticeSeen, 0) == 1;
            set => PlayerPrefs.SetInt(KeyContentNoticeSeen, value ? 1 : 0);
        }

        public static bool LowAtmosphere
        {
            get => PlayerPrefs.GetInt(KeyLowAtmosphere, 0) == 1;
            set => PlayerPrefs.SetInt(KeyLowAtmosphere, value ? 1 : 0);
        }

        public static void ApplyAudio()
        {
            AudioListener.volume = MasterVolume;
        }

        public static void ApplyMixer(AudioMixer mixer)
        {
            if (mixer == null) return;
            ApplyAudio();
            // Master volume is handled via AudioListener.volume so mixer MasterVol stays at 0 dB.
            mixer.SetFloat("MasterVol", 0f);
            mixer.SetFloat("BGMVol", ToDecibels(BgmVolume));
            mixer.SetFloat("AmbienceVol", ToDecibels(AmbienceVolume));
            mixer.SetFloat("SFXVol", ToDecibels(EffectsVolume));
        }

        static float ToDecibels(float linear)
        {
            float v = linear > 1f ? linear / 100f : linear;
            return v <= 0.001f ? -80f : Mathf.Log10(Mathf.Clamp01(v)) * 20f;
        }

        public static void Save()
        {
            PlayerPrefs.Save();
        }
    }
}
