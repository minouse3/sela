using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SELA.Core;
using SELA.UI;

public class Retakan1LorongSusun : MonoBehaviour
{
    [Header("1. Objek Ujung yang Kedorong Mundur")]
    [Tooltip("Grup berisi meja, kursi, papan, pintu/dinding ujung (biarkan di posisi lorong panjangmu)")]
    public Transform ujungLorong;

    [Header("2. Titik Posisi Normal (Sebelum Retakan)")]
    [Tooltip("Objek kosong penanda posisi dinding/meja saat kamar masih normal")]
    public Transform titikUjungNormal;

    [Header("3. Potongan Lorong Sambungan")]
    [Tooltip("Masukkan semua potongan lantai/dinding/plafon sambungan yang berada di luar kamar normal")]
    public List<Transform> potonganSambungan = new List<Transform>();

    [Header("4. Pengaturan Animasi & Audio")]
    public float durasiDorong = 2.5f;
    [Tooltip("Tarik objek BGM_Game dari Hierarchy ke sini")]
    public AudioSource bgmGameSource;
    public AudioSource riftAudioSource;
    public AudioClip suaraWhoosh;      
    public AudioClip suaraDorongMeja;   
    public AudioClip bgmRetakan;        


    Vector3 posUjungRetakan;
    Quaternion rotUjungRetakan;
    bool sedangRetakan = false;
    Coroutine animRoutine;

    void Start()
    {
        if (ujungLorong != null)
        {
            // Simpan posisi lorong panjang yang sudah kamu susun di Scene
            posUjungRetakan = ujungLorong.position;
            rotUjungRetakan = ujungLorong.rotation;
        }

        if (riftAudioSource != null)
        {
            riftAudioSource.playOnAwake = false;
            riftAudioSource.loop = true;
        }

        // Atur ke kondisi kamar normal di awal permainan
        SetKeKondisiNormalLangsung();
    }

    void Update()
    {
        var state = GameLoopController.Instance?.State;
        if (state == null) return;

        bool harusAktif = (state.phase == GamePhase.InRift && state.activeRiftIndex == 1);

        if (harusAktif && !sedangRetakan)
            MulaiRetakan();
        else if (!harusAktif && sedangRetakan)
            SelesaiRetakan();
    }

    void SetKeKondisiNormalLangsung()
    {
        if (ujungLorong != null && titikUjungNormal != null)
        {
            ujungLorong.position = titikUjungNormal.position;
            ujungLorong.rotation = titikUjungNormal.rotation;
        }

        foreach (var potongan in potonganSambungan)
        {
            if (potongan != null) potongan.gameObject.SetActive(false);
        }
    }

    [ContextMenu("Tes Mulai Retakan 1 (Saat Play)")]
    public void MulaiRetakan()
    {
        if (ujungLorong == null || titikUjungNormal == null) return;

        sedangRetakan = true;
        if (animRoutine != null) StopCoroutine(animRoutine);
        animRoutine = StartCoroutine(AnimasiDorong(titikUjungNormal.position, posUjungRetakan, durasiDorong, true));

                // 1. Bunyikan efek WHOOSH lewat jalur SFX
        if (suaraWhoosh != null && SFXManager.instance != null)
            SFXManager.instance.PlaySFX(suaraWhoosh);

        // 2. Jeda BGM normal dan ganti dengan audio Retakan
        if (bgmGameSource != null && bgmGameSource.isPlaying)
            bgmGameSource.Pause();

        if (riftAudioSource != null)
        {
            if (suaraDorongMeja != null)
                riftAudioSource.PlayOneShot(suaraDorongMeja);

            if (bgmRetakan != null && !GameSettings.LowAtmosphere)
            {
                riftAudioSource.clip = bgmRetakan;
                riftAudioSource.loop = true;
                riftAudioSource.Play();
            }
        }

    }

    [ContextMenu("Tes Kembalikan Normal (Saat Play)")]
    public void SelesaiRetakan()
    {
        if (ujungLorong == null || titikUjungNormal == null) return;

        sedangRetakan = false;
        if (animRoutine != null) StopCoroutine(animRoutine);
        animRoutine = StartCoroutine(AnimasiDorong(ujungLorong.position, titikUjungNormal.position, 1.0f, false));

        if (riftAudioSource != null && riftAudioSource.isPlaying)
            riftAudioSource.Stop();

        if (bgmGameSource != null)
            bgmGameSource.UnPause();
    }

    IEnumerator AnimasiDorong(Vector3 dariPos, Vector3 kePos, float durasi, bool memanjang)
    {
        Vector3 arahLorong = (posUjungRetakan - titikUjungNormal.position).normalized;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, durasi);
            float k = memanjang
                ? 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f) // Cepat di awal, melambat di ujung
                : Mathf.SmoothStep(0f, 1f, t);

            ujungLorong.position = Vector3.Lerp(dariPos, kePos, k);

            // Munculkan/sembunyikan potongan sambungan secara otomatis saat dilewati dinding ujung
            float batasUjung = Vector3.Dot(ujungLorong.position - titikUjungNormal.position, arahLorong);
            foreach (var potongan in potonganSambungan)
            {
                if (potongan == null) continue;
                float posisiPotongan = Vector3.Dot(potongan.position - titikUjungNormal.position, arahLorong);
                potongan.gameObject.SetActive(posisiPotongan <= batasUjung + 0.5f);
            }

            yield return null;
        }

        ujungLorong.position = kePos;
        foreach (var potongan in potonganSambungan)
        {
            if (potongan != null) potongan.gameObject.SetActive(memanjang);
        }
        animRoutine = null;
    }
}
