using System.Collections;
using UnityEngine;

public class SFXManager : MonoBehaviour
{
    public static SFXManager instance;
    public AudioSource sfxSource;

    [Header("Potong Jeda Awal File Click (Detik)")]
    [Range(0f, 0.9f)]
    public float skipAwalClick = 0.24f;

    [Header("SFX Interaksi & UI")]
    public AudioClip bed;
    public AudioClip click;
    public AudioClip hover;
    public AudioClip door;
    public AudioClip keyboard;
    public AudioClip shower;
    public AudioClip lightSwitch;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this);
            return;
        }
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void ResetSourceDefaults()
    {
        if (sfxSource == null) return;
        sfxSource.pitch = 1f;
        sfxSource.volume = 1f;
    }

    public void PlayUIHover(bool raisedPitch = true)
    {
        if (sfxSource == null) return;
        AudioClip clip = hover != null ? hover : click;
        if (clip == null) return;

        sfxSource.pitch = raisedPitch ? 1.25f : 1f;
        sfxSource.PlayOneShot(clip, raisedPitch ? 0.4f : 1f);
        sfxSource.pitch = 1f;
    }

    public void PlayUIClick()
    {
        if (click == null || sfxSource == null) return;
        PlaySFX(click);
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip == null || sfxSource == null) return;
        ResetSourceDefaults();

        if (clip == click && skipAwalClick > 0f && skipAwalClick < clip.length)
        {
            CancelInvoke(nameof(StopSFX));
            sfxSource.clip = clip;
            sfxSource.time = skipAwalClick;
            sfxSource.Play();
        }
        else if (clip == shower)
        {
            CancelInvoke(nameof(StopSFX));
            sfxSource.clip = clip;
            sfxSource.time = 0f;
            sfxSource.Play();
        }
        else
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    public void StopSFX()
    {
        if (sfxSource != null && sfxSource.isPlaying)
            sfxSource.Stop();
    }

    public void PlaySFXTimed(AudioClip clip, float durasiDetik)
    {
        if (clip == null || sfxSource == null) return;
        ResetSourceDefaults();
        StopAllCoroutines();
        StartCoroutine(PutarDanHentikan(clip, durasiDetik));
    }

    IEnumerator PutarDanHentikan(AudioClip clip, float durasi)
    {
        sfxSource.clip = clip;
        sfxSource.time = 0f;
        sfxSource.Play();
        yield return new WaitForSecondsRealtime(durasi);
        if (sfxSource.clip == clip && sfxSource.isPlaying)
            sfxSource.Stop();
    }
}
