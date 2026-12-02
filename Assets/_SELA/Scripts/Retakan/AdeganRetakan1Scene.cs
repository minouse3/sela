using System.Collections;
using UnityEngine;
using SELA.Narrative;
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
    float fadeAlpha = 1f;
    string exitCaption;
    Texture2D blackTex;
    GUIStyle titleStyle;
    GUIStyle captionStyle;

    void Start()
    {
        blackTex = RiftSceneGuard.CreateBackdropTexture();
        RiftSceneGuard.Apply(this);

        if (suaraWhooshMasuk != null && SFXManager.instance != null)
            SFXManager.instance.PlaySFX(suaraWhooshMasuk);

        if (riftAudioSource != null && bgmRetakan != null)
    {
        riftAudioSource.clip = bgmRetakan;
        riftAudioSource.loop = true;
        riftAudioSource.volume = GameSettings.LowAtmosphere ? 0.35f : 1f;
        riftAudioSource.Play();
    }


        StartCoroutine(FadeInAndShowOpening());
    }

    IEnumerator FadeInAndShowOpening()
    {
        float duration = RiftSceneGuard.FadeDuration(0.45f);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeAlpha = 1f - Mathf.Clamp01(elapsed / duration);
            yield return null;
        }
        fadeAlpha = 0f;

        var ctrl = GameLoopController.Instance;
        var state = ctrl != null ? ctrl.State : null;
        var ui = FindFirstObjectByType<CoreLoopDebugUI>();
        if (ui != null)
            ui.ShowNoticeThought(NarrativeContent.GetRiftOpening(1, state));
    }

    public void ShowHint()
    {
        if (sudahSelesai) return;
        var ui = FindFirstObjectByType<CoreLoopDebugUI>();
        if (ui != null)
            ui.ShowNoticeThought(NarrativeContent.GetRiftHint(1));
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
        exitCaption = NarrativeContent.GetRiftAnchorCaption(1);

        if (suaraSelesaiRetakan != null && SFXManager.instance != null)
            SFXManager.instance.PlaySFX(suaraSelesaiRetakan);

        float fadeDur = RiftSceneGuard.FadeDuration(0.45f);
        float elapsed = 0f;
        float volAwal = riftAudioSource != null ? riftAudioSource.volume : 1f;
        while (elapsed < fadeDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDur);
            fadeAlpha = t;
            if (riftAudioSource != null)
                riftAudioSource.volume = Mathf.Lerp(volAwal, 0f, t * 0.6f);
            yield return null;
        }
        fadeAlpha = 1f;

        float holdDur = RiftSceneGuard.HoldDuration(0.9f);
        float tHold = 0f;
        while (tHold < holdDur)
        {
            tHold += Time.unscaledDeltaTime;
            if (riftAudioSource != null)
                riftAudioSource.volume = Mathf.Lerp(volAwal * 0.4f, 0f, Mathf.Clamp01(tHold / holdDur));
            yield return null;
        }

        if (riftAudioSource != null && riftAudioSource.isPlaying)
            riftAudioSource.Stop();

        GameLoopController.FinishActiveRiftAndReturnToMain(1, namaSceneUtama, skippedViaHelp: false);
    }

    void OnGUI()
    {
        RiftSceneGuard.DrawFadeAndCaption(blackTex, fadeAlpha, null, exitCaption, ref titleStyle, ref captionStyle);
    }

    void OnDestroy()
    {
        if (blackTex != null) Destroy(blackTex);
    }
}
