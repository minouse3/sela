using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using SELA.UI;

public class AudioSettings : MonoBehaviour
{
    public AudioMixer mainMixer;

    [Header("Masukkan 4 Slider UI ke Sini")]
    public Slider masterSlider;
    public Slider bgmSlider;
    public Slider ambienceSlider;
    public Slider sfxSlider;

    void Start()
    {
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(GameSettings.BgmVolume);
        if (ambienceSlider != null) ambienceSlider.SetValueWithoutNotify(GameSettings.AmbienceVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameSettings.EffectsVolume);
        GameSettings.ApplyMixer(mainMixer);
    }

    public void SetMasterVolume(float value)
    {
        GameSettings.MasterVolume = value;
        GameSettings.ApplyMixer(mainMixer);
    }

    public void SetBGMVolume(float value)
    {
        GameSettings.BgmVolume = value;
        GameSettings.ApplyMixer(mainMixer);
    }

    public void SetAmbienceVolume(float value)
    {
        GameSettings.AmbienceVolume = value;
        GameSettings.ApplyMixer(mainMixer);
    }

    public void SetSFXVolume(float value)
    {
        GameSettings.EffectsVolume = value;
        GameSettings.ApplyMixer(mainMixer);
    }
}
