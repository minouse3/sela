using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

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
        // Muat pengaturan volume tersimpan (default 1 = penuh)
        float master = PlayerPrefs.GetFloat("MasterVol", 1f);
        float bgm = PlayerPrefs.GetFloat("BGMVol", 1f);
        float ambience = PlayerPrefs.GetFloat("AmbienceVol", 1f);
        float sfx = PlayerPrefs.GetFloat("SFXVol", 1f);

        if (masterSlider != null) masterSlider.value = master;
        if (bgmSlider != null) bgmSlider.value = bgm;
        if (ambienceSlider != null) ambienceSlider.value = ambience;
        if (sfxSlider != null) sfxSlider.value = sfx;

        SetMasterVolume(master);
        SetBGMVolume(bgm);
        SetAmbienceVolume(ambience);
        SetSFXVolume(sfx);
    }

    public void SetMasterVolume(float value)
    {
        mainMixer.SetFloat("MasterVol", Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20f);
        PlayerPrefs.SetFloat("MasterVol", value);
    }

    public void SetBGMVolume(float value)
    {
        mainMixer.SetFloat("BGMVol", Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20f);
        PlayerPrefs.SetFloat("BGMVol", value);
    }

    public void SetAmbienceVolume(float value)
    {
        mainMixer.SetFloat("AmbienceVol", Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20f);
        PlayerPrefs.SetFloat("AmbienceVol", value);
    }

    public void SetSFXVolume(float value)
    {
        mainMixer.SetFloat("SFXVol", Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20f);
        PlayerPrefs.SetFloat("SFXVol", value);
    }
}
