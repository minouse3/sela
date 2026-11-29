using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using SELA.UI;

public class AdeganRetakan1Scene : MonoBehaviour
{
    [Header("Pengaturan Scene")]
    public string namaSceneUtama = "Kos_Main";

    [Header("Audio Adegan Retakan")]
    public AudioSource riftAudioSource;
    public AudioClip suaraWhooshMasuk;
    public AudioClip bgmRetakan;
    public AudioClip suaraSelesaiRetakan;

    bool sudahSelesai = false;

    void Start()
    {
        // 1. Bunyikan WHOOSH saat baru masuk ke scene retakan
        if (suaraWhooshMasuk != null && SFXManager.instance != null)
            SFXManager.instance.PlaySFX(suaraWhooshMasuk);

        // 2. Putar BGM Retakan
        if (riftAudioSource != null && bgmRetakan != null && !GameSettings.LowAtmosphere)
        {
            riftAudioSource.clip = bgmRetakan;
            riftAudioSource.loop = true;
            riftAudioSource.Play();
        }
    }

    // Hubungkan fungsi ini ke Interactable (tombol E) pada Meja di ujung lorong
    public void SelesaikanRetakan()
    {
        if (sudahSelesai) return;
        sudahSelesai = true;
        StartCoroutine(ProsesKeluarRetakan());
    }

    IEnumerator ProsesKeluarRetakan()
    {
        if (suaraSelesaiRetakan != null && SFXManager.instance != null)
            SFXManager.instance.PlaySFX(suaraSelesaiRetakan);

        if (riftAudioSource != null && riftAudioSource.isPlaying)
            riftAudioSource.Stop();

        yield return new WaitForSeconds(0.8f);

        if (Application.CanStreamedLevelBeLoaded(namaSceneUtama))
            SceneManager.LoadScene(namaSceneUtama);
    }
}
