using UnityEngine;

public class SFXManager : MonoBehaviour
{
    public static SFXManager instance;
    public AudioSource sfxSource;

    [Header("Potong Jeda Awal File Click (Detik)")]
    [Range(0f, 0.9f)]
    public float skipAwalClick = 0.24f; // Pas dengan file click (1 detik)

    [Header("SFX Interaksi & UI")]
    public AudioClip bed;
    public AudioClip click;
    public AudioClip hover;
    public AudioClip door;
    public AudioClip keyboard;
    public AudioClip shower;
    public AudioClip lightSwitch;

    void Awake()
    {
        instance = this;
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip == null || sfxSource == null) return;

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
        {
            sfxSource.Stop();
        }
    }

    public void PlaySFXTimed(AudioClip clip, float durasiDetik)
    {
        if (clip == null || sfxSource == null) return;
        StopAllCoroutines();
        StartCoroutine(PutarDanHentikan(clip, durasiDetik));
    }

    System.Collections.IEnumerator PutarDanHentikan(AudioClip clip, float durasi)
    {
        sfxSource.clip = clip;
        sfxSource.time = 0f;
        sfxSource.Play();
        yield return new WaitForSecondsRealtime(durasi);
        if (sfxSource.clip == clip && sfxSource.isPlaying)
        {
            sfxSource.Stop();
        }
    }

}
