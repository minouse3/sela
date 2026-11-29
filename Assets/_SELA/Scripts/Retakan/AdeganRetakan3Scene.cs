using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using SELA.UI;

public class AdeganRetakan3Scene : MonoBehaviour
{
    [Header("Pengaturan Scene")]
    public string namaSceneUtama = "Kos_Main";

    [Header("Audio Adegan Retakan 3")]
    public AudioSource riftAudioSource;
    public AudioClip suaraWhooshMasuk;
    public AudioClip bgmRetakan;
    public AudioClip suaraDudukKursi;     // Isi file 'bed'
    public AudioClip suaraSelesaiRetakan; // Isi file 'whoosh'

    bool sudahSelesai = false;
    float fadeAlpha = 0f;
    Texture2D blackTex;

    void Start()
    {
        blackTex = new Texture2D(1, 1);
        blackTex.SetPixel(0, 0, Color.black);
        blackTex.Apply();

        // 1. Bunyikan WHOOSH & mulai BGM Retakan saat masuk
        if (suaraWhooshMasuk != null && SFXManager.instance != null)
            SFXManager.instance.PlaySFX(suaraWhooshMasuk);

        if (riftAudioSource != null && bgmRetakan != null && !GameSettings.LowAtmosphere)
        {
            riftAudioSource.clip = bgmRetakan;
            riftAudioSource.loop = true;
            riftAudioSource.Play();
        }
    }

    // Hubungkan ke Interactable (tombol E) pada Kursi Dekat Jendela
    public void PilihKursiJendela()
    {
        if (sudahSelesai) return;
        sudahSelesai = true;
        StartCoroutine(CutsceneSelesaiKursi());
    }

    IEnumerator CutsceneSelesaiKursi()
    {
        // 1. Layar langsung hitam & bunyi suara duduk/kursi
        fadeAlpha = 1f;

        if (SFXManager.instance != null)
        {
            AudioClip klipKursi = suaraDudukKursi != null ? suaraDudukKursi : SFXManager.instance.bed;
            if (klipKursi != null) SFXManager.instance.PlaySFX(klipKursi);
        }

        yield return new WaitForSeconds(0.8f);

        // 2. Bunyikan whoosh keluar & kecilkan BGM Retakan sampai habis
        if (suaraSelesaiRetakan != null && SFXManager.instance != null)
            SFXManager.instance.PlaySFX(suaraSelesaiRetakan);

        float volAwal = riftAudioSource != null ? riftAudioSource.volume : 1f;
        float tAudio = 0f;
        while (tAudio < 1f)
        {
            tAudio += Time.deltaTime / 1.0f;
            if (riftAudioSource != null)
                riftAudioSource.volume = Mathf.Lerp(volAwal, 0f, tAudio);
            yield return null;
        }

        if (riftAudioSource != null && riftAudioSource.isPlaying)
            riftAudioSource.Stop();

        // 3. Pindah kembali ke Kos_Main
        if (Application.CanStreamedLevelBeLoaded(namaSceneUtama))
            SceneManager.LoadScene(namaSceneUtama);
    }

    void OnGUI()
    {
        if (fadeAlpha <= 0.001f || blackTex == null) return;
        GUI.depth = -1000;
        GUI.color = new Color(0f, 0f, 0f, fadeAlpha);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), blackTex);
        GUI.color = Color.white;
    }

    void OnDestroy()
    {
        if (blackTex != null) Destroy(blackTex);
    }
}
