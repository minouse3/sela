using System.Collections;
using UnityEngine;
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
    public AudioClip suaraPintuBenar;
    public AudioClip suaraPintuTerkunci;
    public AudioClip suaraSelesaiRetakan;

    bool sudahSelesai;
    float fadeAlpha;
    Texture2D blackTex;

    void Start()
    {
        blackTex = new Texture2D(1, 1);
        blackTex.SetPixel(0, 0, Color.black);
        blackTex.Apply();

        PlayerInteractor.Blocked = false;
        FirstPersonController.SetCursorLocked(true);

        if (suaraWhooshMasuk != null && SFXManager.instance != null)
            SFXManager.instance.PlaySFX(suaraWhooshMasuk);

        if (riftAudioSource != null && bgmRetakan != null && !GameSettings.LowAtmosphere)
        {
            riftAudioSource.clip = bgmRetakan;
            riftAudioSource.loop = true;
            riftAudioSource.Play();
        }
    }

    public void PilihPintu07()
    {
        if (sudahSelesai) return;
        sudahSelesai = true;
        StartCoroutine(CutscenePintuBenar());
    }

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
        PlayerInteractor.Blocked = true;

        if (SFXManager.instance != null)
        {
            AudioClip klipPintu = suaraPintuBenar != null ? suaraPintuBenar : SFXManager.instance.door;
            if (klipPintu != null) SFXManager.instance.PlaySFX(klipPintu);
        }

        if (daunPintu07 != null && !GameSettings.ReduceMotion)
        {
            Quaternion startRot = daunPintu07.localRotation;
            Quaternion endRot = startRot * Quaternion.Euler(0f, 0f, -Mathf.Abs(sudutBukaPintu));
            float tDoor = 0f;
            while (tDoor < 1f)
            {
                tDoor += Time.deltaTime / 0.45f;
                daunPintu07.localRotation = Quaternion.Slerp(startRot, endRot, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tDoor)));
                fadeAlpha = Mathf.Clamp01(tDoor * 1.15f);
                yield return null;
            }
        }

        fadeAlpha = 1f;
        yield return new WaitForSeconds(0.45f);

        if (suaraSelesaiRetakan != null && SFXManager.instance != null)
            SFXManager.instance.PlaySFX(suaraSelesaiRetakan);

        float volAwal = riftAudioSource != null ? riftAudioSource.volume : 1f;
        float tAudio = 0f;
        while (tAudio < 1f)
        {
            tAudio += Time.deltaTime / 0.9f;
            if (riftAudioSource != null)
                riftAudioSource.volume = Mathf.Lerp(volAwal, 0f, tAudio);
            yield return null;
        }

        if (riftAudioSource != null && riftAudioSource.isPlaying)
            riftAudioSource.Stop();

        GameLoopController.FinishActiveRiftAndReturnToMain(2, namaSceneUtama, skippedViaHelp: false);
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
