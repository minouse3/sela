using System.Collections;
using UnityEngine;
using SELA.Narrative;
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
            ui.ShowNoticeThought(NarrativeContent.GetRiftOpening(2, state));
    }

    public void ShowHint()
    {
        if (sudahSelesai) return;
        var ui = FindFirstObjectByType<CoreLoopDebugUI>();
        if (ui != null)
            ui.ShowNoticeThought(NarrativeContent.GetRiftHint(2));
    }

    public void PilihPintu07()
    {
        if (sudahSelesai) return;
        sudahSelesai = true;
        StartCoroutine(CutscenePintuBenar());
    }

    public void PilihPintuDiterima()
    {
        HandleWrongDoor(0);
    }

    public void PilihPintuTerlambat()
    {
        HandleWrongDoor(1);
    }

    public void PilihPintuSalah()
    {
        HandleWrongDoor(0);
    }

    void HandleWrongDoor(int variant)
    {
        if (sudahSelesai) return;

        if (SFXManager.instance != null)
        {
            AudioClip klip = suaraPintuTerkunci != null ? suaraPintuTerkunci : SFXManager.instance.door;
            if (klip != null) SFXManager.instance.PlaySFX(klip);
        }

        wrongAttempts++;
        var ui = FindFirstObjectByType<CoreLoopDebugUI>();
        if (ui != null)
        {
            string line = wrongAttempts >= 3
                ? NarrativeContent.GetRiftHint(2)
                : NarrativeContent.GetRiftWrongTargetLine(2, variant);
            ui.ShowNoticeThought(line);
        }
    }

    IEnumerator CutscenePintuBenar()
    {
        PlayerInteractor.Blocked = true;
        exitCaption = NarrativeContent.GetRiftAnchorCaption(2);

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
                tDoor += Time.unscaledDeltaTime / 0.45f;
                daunPintu07.localRotation = Quaternion.Slerp(startRot, endRot, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tDoor)));
                fadeAlpha = Mathf.Clamp01(tDoor * 1.15f);
                yield return null;
            }
        }
        else
        {
            float fadeDur = RiftSceneGuard.FadeDuration(0.45f);
            float elapsed = 0f;
            while (elapsed < fadeDur)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeAlpha = Mathf.Clamp01(elapsed / fadeDur);
                yield return null;
            }
        }

        fadeAlpha = 1f;

        if (suaraSelesaiRetakan != null && SFXManager.instance != null)
            SFXManager.instance.PlaySFX(suaraSelesaiRetakan);

        float volAwal = riftAudioSource != null ? riftAudioSource.volume : 1f;
        float holdDur = RiftSceneGuard.HoldDuration(0.95f);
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

        GameLoopController.FinishActiveRiftAndReturnToMain(2, namaSceneUtama, skippedViaHelp: false);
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
