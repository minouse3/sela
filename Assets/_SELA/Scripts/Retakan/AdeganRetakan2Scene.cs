using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using SELA.UI;

public class AdeganRetakan2Scene : MonoBehaviour
{
    [Header("Pengaturan Scene & Pintu 07")]
    public string namaSceneUtama = "Kos_Main";
    [Tooltip("Tarik objek engsel / daun pintu 07 agar ikut beranimasi terbuka saat dipilih")]
    public Transform daunPintu07;
    public float sudutBukaPintu = 85f;

    [Header("Audio Adegan Retakan 2")]
    public AudioSource riftAudioSource;
    public AudioClip suaraWhooshMasuk;
    public AudioClip bgmRetakan;
    public AudioClip suaraPintuBenar;    // Isi file 'door'
    public AudioClip suaraPintuTerkunci; // Suara gagang pintu terkunci jika salah pilih
    public AudioClip suaraSelesaiRetakan;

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

    // Hubungkan ke Interactable pada Pintu 07 (Pilihan Benar)
    public void PilihPintu07()
    {
        if (sudahSelesai) return;
        sudahSelesai = true;
        StartCoroutine(CutscenePintuBenar());
    }

    // Hubungkan ke Interactable pada Pintu DITERIMA & TERLAMBAT (Pilihan Salah)
    public void PilihPintuSalah()
    {
        if (sudahSelesai) return;

        if (SFXManager.instance != null)
        {
            AudioClip klip = suaraPintuTerkunci != null ? suaraPintuTerkunci : SFXManager.instance.door;
            if (klip != null) SFXManager.instance.PlaySFX(klip);
        }

        var ui = FindFirstObjectByType<CoreLoopDebugUI>();
        if (ui != null)
            ui.ShowNoticeThought("Pintu ini terkunci... Bukan pintu kamar.");

    }

    IEnumerator CutscenePintuBenar()
    {
        // 1. Layar LANGSUNG hitam pekat seketika pintu dibuka
        fadeAlpha = 1f;

        // 2. Bunyikan suara pintu terbuka di dalam gelap
        if (SFXManager.instance != null)
        {
            AudioClip klipPintu = suaraPintuBenar != null ? suaraPintuBenar : SFXManager.instance.door;
            if (klipPintu != null) SFXManager.instance.PlaySFX(klipPintu);
        }

        yield return new WaitForSeconds(0.8f);

        // 3. Bunyikan whoosh keluar & kecilkan BGM Retakan sampai habis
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

        // 4. Pindah kembali ke Kos_Main
        if (Application.CanStreamedLevelBeLoaded(namaSceneUtama))
            SceneManager.LoadScene(namaSceneUtama);
    }

    void OnGUI()
    {
        if (fadeAlpha <= 0.001f || blackTex == null) return;
        GUI.depth = -1000; // Pastikan layar hitam menutupi semua UI di layar
        GUI.color = new Color(0f, 0f, 0f, fadeAlpha);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), blackTex);
        GUI.color = Color.white;
    }


    void OnDestroy()
    {
        if (blackTex != null) Destroy(blackTex);
    }
}
