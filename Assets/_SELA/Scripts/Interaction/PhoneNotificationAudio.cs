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
    bool lastHasRiskyOffer;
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
        if (ctrl != null && !ctrl.IsInRiftScene && ctrl.Engine != null)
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
        lastHasRiskyOffer = s.HasOffer(CompanyId.AksesPrima);
        lastStatusA = s.applicationA.status;
        lastStatusB = s.applicationB.status;
    }

    void CekPerubahanUntukNotif(GameState s)
    {
        if (s == null || s.phase != GamePhase.FreeRoam) return;

        bool hariBaru = s.day != lastDay;
        bool tawaranBaruC = !lastHasRiskyOffer && s.HasOffer(CompanyId.AksesPrima);
        bool statusABerubah = s.applicationA.status != lastStatusA && s.applicationA.status != ApplicationStatus.NotSent;
        bool statusBBerubah = s.applicationB.status != lastStatusB && s.applicationB.status != ApplicationStatus.NotSent;

        SimpanSnapshot(s);

        if (hariBaru || tawaranBaruC || statusABerubah || statusBBerubah)
        {
            string caption = tawaranBaruC
                ? "Ponsel bergetar — ada email tawaran langsung dari Akses Prima."
                : (statusABerubah || statusBBerubah)
                    ? "Ponsel bergetar — ada balasan baru di Email Laptop."
                    : "Ponsel bergetar — ada pesan pagi baru dari Ibu dan Dita.";
            PicuNotif(caption);
        }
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
