using System.Collections;
using UnityEngine;
using SELA.Narrative;
using SELA.UI;

public class AdeganRetakan3Scene : MonoBehaviour
{
    [Header("Pengaturan Scene")]
    public string namaSceneUtama = "Kos_Main";

    [Header("Audio Adegan Retakan 3")]
    public AudioSource riftAudioSource;
    public AudioClip suaraWhooshMasuk;
    public AudioClip bgmRetakan;
    public AudioClip suaraDudukKursi;
    public AudioClip suaraSelesaiRetakan;

    bool sudahSelesai;
    int wrongAttempts;
    float fadeAlpha = 1f;
    string exitCaption;
    Texture2D blackTex;
    GUIStyle titleStyle;
    GUIStyle captionStyle;

    void Start()
    {
        blackTex = RiftSceneGuard.CreateBackdropTexture();
        RiftSceneGuard.Apply(this);

        if (riftAudioSource == null)
            riftAudioSource = GetComponent<AudioSource>();

        if (suaraWhooshMasuk != null && SFXManager.instance != null)
            SFXManager.instance.PlaySFX(suaraWhooshMasuk);

        StartRiftBgm();
        StartCoroutine(EnsureRiftBgmNextFrame());
        StartCoroutine(FadeInAndShowOpening());
    }

    IEnumerator EnsureRiftBgmNextFrame()
    {
        yield return null;
        StartRiftBgm();
    }

    void StartRiftBgm()
    {
        if (riftAudioSource == null) return;
        if (GameSettings.LowAtmosphere)
        {
            if (riftAudioSource.isPlaying) riftAudioSource.Stop();
            return;
        }
        AudioClip clip = bgmRetakan != null ? bgmRetakan : riftAudioSource.clip;
        if (clip == null) return;
        if (clip.loadState == AudioDataLoadState.Unloaded)
            clip.LoadAudioData();
        riftAudioSource.enabled = true;
        riftAudioSource.mute = false;
        riftAudioSource.spatialBlend = 0f;
        if (riftAudioSource.volume <= 0.01f) riftAudioSource.volume = 0.75f;
        riftAudioSource.clip = clip;
        riftAudioSource.loop = true;
        if (!riftAudioSource.isPlaying)
            riftAudioSource.Play();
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
            ui.ShowNoticeThought(NarrativeContent.GetRiftOpening(3, state));
    }

    public void ShowHint()
    {
        if (sudahSelesai) return;
        var ui = FindFirstObjectByType<CoreLoopDebugUI>();
        if (ui != null)
            ui.ShowNoticeThought(NarrativeContent.GetRiftHint(3));
    }

    public void PilihKursiTambahan()
    {
        if (sudahSelesai) return;

        wrongAttempts++;
        var ui = FindFirstObjectByType<CoreLoopDebugUI>();
        if (ui != null)
        {
            string line = wrongAttempts >= 3
                ? NarrativeContent.GetRiftHint(3)
                : NarrativeContent.GetRiftWrongTargetLine(3, 0);
            ui.ShowNoticeThought(line);
        }
    }

    public void PilihKursiJendela()
    {
        if (sudahSelesai) return;
        sudahSelesai = true;
        StartCoroutine(CutsceneSelesaiKursi());
    }

    IEnumerator CutsceneSelesaiKursi()
    {
        PlayerInteractor.Blocked = true;
        exitCaption = NarrativeContent.GetRiftAnchorCaption(3);

        if (SFXManager.instance != null)
        {
            AudioClip klipKursi = suaraDudukKursi != null ? suaraDudukKursi : SFXManager.instance.bed;
            if (klipKursi != null) SFXManager.instance.PlaySFX(klipKursi);
        }

        float fadeDur = RiftSceneGuard.FadeDuration(0.45f);
        float elapsed = 0f;
        while (elapsed < fadeDur)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeAlpha = Mathf.Clamp01(elapsed / fadeDur);
            yield return null;
        }
        fadeAlpha = 1f;

        if (suaraSelesaiRetakan != null && SFXManager.instance != null)
            SFXManager.instance.PlaySFX(suaraSelesaiRetakan);

        float volAwal = riftAudioSource != null ? riftAudioSource.volume : 1f;
        float holdDur = RiftSceneGuard.HoldDuration(1.0f);
        float tAudio = 0f;
        while (tAudio < holdDur)
        {
            tAudio += Time.unscaledDeltaTime;
            if (riftAudioSource != null)
                riftAudioSource.volume = Mathf.Lerp(volAwal, 0f, Mathf.Clamp01(tAudio / holdDur));
            yield return null;
        }

        if (riftAudioSource != null && riftAudioSource.isPlaying)
            riftAudioSource.Stop();

        GameLoopController.FinishActiveRiftAndReturnToMain(3, namaSceneUtama, skippedViaHelp: false);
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
