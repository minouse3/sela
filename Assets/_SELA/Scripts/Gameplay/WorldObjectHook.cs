using UnityEngine;
using SELA.Core;

[RequireComponent(typeof(Interactable))]
public class WorldObjectHook : MonoBehaviour
{
    public enum StationKind
    {
        Laptop,
        EvidenceBoard,
        Bed,
        Bathroom,
        DitaRoom = 5,
        Desk,
        WindowChair,
        BagAndOffers,
        Calendar
    }

    public StationKind station = StationKind.Laptop;

    Interactable interactable;

    void Awake()
    {
        interactable = GetComponent<Interactable>();
    }

    void OnEnable()
    {
        if (GameLoopController.Instance != null && GameLoopController.Instance.Engine != null)
        {
            GameLoopController.Instance.Engine.OnStateChanged += RefreshPrompt;
            RefreshPrompt(GameLoopController.Instance.State);
        }
    }

    void Start()
    {
        if (GameLoopController.Instance != null && GameLoopController.Instance.Engine != null)
        {
            GameLoopController.Instance.Engine.OnStateChanged -= RefreshPrompt;
            GameLoopController.Instance.Engine.OnStateChanged += RefreshPrompt;
            RefreshPrompt(GameLoopController.Instance.State);
        }
    }

    void OnDisable()
    {
        if (GameLoopController.Instance != null && GameLoopController.Instance.Engine != null)
            GameLoopController.Instance.Engine.OnStateChanged -= RefreshPrompt;
    }

    public void TriggerStation()
    {
        var loop = GameLoopController.Instance;
        if (loop == null || loop.IsInRiftScene) return;

        if (station == StationKind.Bathroom)
        {
            PlayShowerSFX();
            if (SELA.Gameplay.DiegeticActivityController.Instance != null)
                SELA.Gameplay.DiegeticActivityController.Instance.TriggerShower();
            return;
        }

        if (station == StationKind.Desk)
        {
            if (SELA.Gameplay.DiegeticActivityController.Instance != null)
                SELA.Gameplay.DiegeticActivityController.Instance.TriggerTidyDesk();
            return;
        }

        if (station == StationKind.Bed)
        {
            if (SELA.UI.SleepMenuController.Instance != null)
                SELA.UI.SleepMenuController.Instance.OpenDialog();
            return;
        }

        if (station == StationKind.BagAndOffers)
        {
            var st = loop.State;
            bool canInspectOffers = st != null && (st.day >= GameState.EarlyFinalizationMinDay ||
                st.HasOffer(CompanyId.StudioLajur) || st.HasOffer(CompanyId.KoperasiPijar) || st.HasOffer(CompanyId.AksesPrima));
            if (!canInspectOffers && gameObject.name.Contains("Tas"))
            {
                if (loop.TryGetComponent<CoreLoopDebugUI>(out var ui))
                    ui.ShowNoticeThought("Tas ranselku buat pulang atau pindah nanti. Map tawaran bisa dibuka mulai Hari 4 atau setelah ada tawaran kerja.");
                return;
            }
        }

        if (station == StationKind.DitaRoom)
        {
            if (loop.TryGetComponent<CoreLoopDebugUI>(out var panel)) panel.OpenDita(transform);
            return;
        }
        loop.RequestWorldFocus(station.ToString());
    }


    void RefreshPrompt(GameState state)
    {
        if (interactable == null || state == null) return;
        if (GameLoopController.Instance != null && GameLoopController.Instance.IsInRiftScene) return;

        switch (station)
        {
            case StationKind.Laptop:
                interactable.prompt = "Buka laptop";
                break;
            case StationKind.EvidenceBoard:
                interactable.prompt = "Papan bukti";
                break;
            case StationKind.Bed:
                if (state.CanSleepNow)
                    interactable.prompt = state.day >= GameState.MaxDay ? "Keputusan akhir" : "Tidur";
                else
                    interactable.prompt = "Istirahat (2 jam)";
                break;
            case StationKind.Bathroom:
                interactable.prompt = state.showeredToday ? "Kamar mandi" : "Mandi (1 jam)";
                break;
            case StationKind.DitaRoom:
                interactable.prompt = "Ngobrol dengan Dita";
                break;
            case StationKind.Desk:
                interactable.prompt = state.deskTidiedToday ? "Lihat meja" : "Rapikan meja (1 jam)";
                break;
            case StationKind.WindowChair:
                interactable.prompt = "Duduk di jendela (1 jam)";
                break;
            case StationKind.BagAndOffers:
                interactable.prompt = state.day >= GameState.EarlyFinalizationMinDay ? "Kemas barang" : "Map tawaran";
                break;
            case StationKind.Calendar:
                interactable.prompt = "Lihat kalender";
                break;
        }
    }

        public void PlayShowerSFX()
    {
        var loop = GameLoopController.Instance;
        // Bunyikan shower HANYA jika hari ini belum mandi
        if (loop != null && loop.State != null && !loop.State.showeredToday)
        {
            if (SFXManager.instance != null)
            {
                SFXManager.instance.PlaySFXTimed(SFXManager.instance.shower, 1.5f);
            }
        }
    }


}
