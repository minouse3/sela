using UnityEngine;
using SELA.Core;

[RequireComponent(typeof(AudioSource))]
public class PhoneNotificationAudio : MonoBehaviour
{
    [Header("Audio Notifikasi (GDD 3.10)")]
    public AudioClip klipNotif;
    [Range(0f, 1f)] public float volumeSeragam = 0.55f;
    public float jedaMinimalAntarNotif = 1.5f;

    [Header("Caption / Petunjuk Teks")]
    public bool tampilkanCaption = true;
    public string teksCaption = "Ponsel bergetar — ada pesan baru masuk.";

    AudioSource audioSource;
    CoreLoopDebugUI ui;
    float waktuTerakhirNotif = -10f;

    int lastDay = -1;
    int lastHour = -1;
    ApplicationStatus lastStatusA;
    ApplicationStatus lastStatusB;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 0.8f;
        audioSource.maxDistance = 8f;
        audioSource.volume = volumeSeragam;
    }

    void Start()
    {
        ui = FindFirstObjectByType<CoreLoopDebugUI>();
        var ctrl = GameLoopController.Instance;
        if (ctrl != null && ctrl.Engine != null)
        {
            SimpanSnapshot(ctrl.State);
            ctrl.Engine.OnStateChanged += CekPerubahanUntukNotif;
        }
    }

    void OnDestroy()
    {
        var ctrl = GameLoopController.Instance;
        if (ctrl != null && ctrl.Engine != null)
            ctrl.Engine.OnStateChanged -= CekPerubahanUntukNotif;
    }

    void SimpanSnapshot(GameState s)
    {
        if (s == null) return;
        lastDay = s.day;
        lastHour = s.currentHour;
        lastStatusA = s.applicationA.status;
        lastStatusB = s.applicationB.status;
    }

    void CekPerubahanUntukNotif(GameState s)
    {
        if (s == null) return;

        bool adaPesanBaru =
            (s.day != lastDay) ||
            (s.currentHour != lastHour && s.currentHour > GameState.StartHour) ||
            (s.applicationA.status != lastStatusA && s.applicationA.status != ApplicationStatus.NotSent) ||
            (s.applicationB.status != lastStatusB && s.applicationB.status != ApplicationStatus.NotSent);

        SimpanSnapshot(s);

        if (adaPesanBaru)
            PicuNotif();
    }

    public void PicuNotif(string pesanKustom = null)
    {
        if (Time.unscaledTime - waktuTerakhirNotif < jedaMinimalAntarNotif) return;
        waktuTerakhirNotif = Time.unscaledTime;

        if (klipNotif != null && audioSource != null)
        {
            audioSource.volume = volumeSeragam;
            audioSource.PlayOneShot(klipNotif, volumeSeragam);
        }

        if (tampilkanCaption && ui != null)
        {
            string caption = string.IsNullOrWhiteSpace(pesanKustom) ? teksCaption : pesanKustom;
            ui.ShowNoticeThought(caption);
        }
    }
}
