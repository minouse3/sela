using System.Collections;
using UnityEngine;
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

    public void SelesaikanRetakan()
    {
        if (sudahSelesai) return;
        sudahSelesai = true;
        StartCoroutine(ProsesKeluarRetakan());
    }

    IEnumerator ProsesKeluarRetakan()
    {
        PlayerInteractor.Blocked = true;
        fadeAlpha = 1f;

        if (suaraSelesaiRetakan != null && SFXManager.instance != null)
            SFXManager.instance.PlaySFX(suaraSelesaiRetakan);

        float volAwal = riftAudioSource != null ? riftAudioSource.volume : 1f;
        float tAudio = 0f;
        while (tAudio < 1f)
        {
            tAudio += Time.deltaTime / 0.8f;
            if (riftAudioSource != null)
                riftAudioSource.volume = Mathf.Lerp(volAwal, 0f, tAudio);
            yield return null;
        }

        if (riftAudioSource != null && riftAudioSource.isPlaying)
            riftAudioSource.Stop();

        GameLoopController.FinishActiveRiftAndReturnToMain(1, namaSceneUtama, skippedViaHelp: false);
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
