using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerInteractor : MonoBehaviour
{
    public Camera cam;
    public float range = 2f;
    public Key key = Key.E;
    public Text promptText;
    public TMP_Text promptTmpText;
    public GameObject promptContainer;
    public LayerMask mask = ~0;

    public static bool Blocked;
    public static string CurrentPromptMessage { get; private set; }

    readonly RaycastHit[] hits = new RaycastHit[32];
    InteractionOutline outline;
    PlayerCarry carry;
    Interactable target;
    string message;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Blocked = false;
        CurrentPromptMessage = null;
    }

    void Awake()
    {
        Blocked = false;
        outline = GetComponent<InteractionOutline>();
        carry = GetComponent<PlayerCarry>();
        if (promptContainer != null) promptContainer.SetActive(false);
    }

    void OnDisable()
    {
        SetTarget(null);
        SetMessage(null);
    }

    void Update()
    {
        if (Blocked || !cam ||
            SELA.UI.PauseMenuController.IsPaused ||
            SELA.UI.SleepMenuController.IsOpen ||
            SELA.UI.SleepMenuController.IsSleeping ||
            SELA.UI.EndingFlowController.IsOpen ||
            SELA.Gameplay.DiegeticActivityController.IsBusy)
        {
            SetTarget(null);
            SetMessage(null);
            return;
        }

        var kb = Keyboard.current;
        var seat = SeatInteraction.Current;
        if (seat != null && seat.pose == SeatInteraction.Pose.Kasur)
        {
            SetTarget(null);
            SetMessage($"[{key}] Tidur / Istirahat   ·   [Q] Bangun");
            return;
        }

        var found = FindTarget();
        var laptop = found != null ? found.GetComponent<LaptopInteraction>() : null;
        if (seat != null && laptop == null) found = null;
        SetTarget(seat == null ? found : null);

        bool phoneInHand = carry != null && carry.HasPhoneInHand;
        if (kb != null && kb.pKey.wasPressedThisFrame &&
            GameLoopController.Instance is GameLoopController loop &&
            !loop.IsInRiftScene &&
            loop.TryGetComponent<CoreLoopDebugUI>(out var panel))
        {
            if (phoneInHand)
            {
                if (panel.OpenPhone(carry))
                {
                    SetTarget(null);
                    SetMessage(null);
                    return;
                }
            }
            else if (!CoreLoopDebugUI.IsPanelOpen)
            {
                panel.ShowNoticeThought("Ponselku masih di kamar. Ambil dulu baru bisa kubuka.");
            }
        }

        string promptLabel = null;
        if (found != null)
            promptLabel = $"[{key}] {(string.IsNullOrWhiteSpace(found.prompt) ? "Interaksi" : found.prompt)}";
        if (phoneInHand) AppendHint(ref promptLabel, "[P] Cek ponsel");
        if (seat != null)
        {
            if (SELA.Gameplay.DiegeticActivityController.Instance != null && found == null)
                AppendHint(ref promptLabel, $"[{key}] Duduk tenang (1 jam)");
            AppendHint(ref promptLabel, "[Q] Berdiri");
        }
        else if (carry != null && carry.Carrying)
            AppendHint(ref promptLabel, $"[G] Letakkan {carry.CarriedItemName}");
        SetMessage(promptLabel);

        if (kb == null) return;
        if (seat != null && found == null && kb[key].wasPressedThisFrame &&
            SELA.Gameplay.DiegeticActivityController.Instance != null)
        {
            SELA.Gameplay.DiegeticActivityController.Instance.TriggerSitWithoutScreen();
            return;
        }
        if (found == null) return;
        if (kb[key].wasPressedThisFrame)
        {
            found.Interact();
            if (!found || !found.canInteract || Blocked) { SetTarget(null); SetMessage(null); }
        }
    }

    Interactable FindTarget()
    {
        Interactable found = null;
        int count = Physics.RaycastNonAlloc(cam.transform.position, cam.transform.forward, hits,
                                           range, mask, QueryTriggerInteraction.Ignore);
        float closest = float.PositiveInfinity;
        for (int n = 0; n < count; n++)
        {
            var hit = hits[n];
            if (hit.collider.transform.IsChildOf(transform) || hit.distance >= closest) continue;
            var candidate = hit.collider.GetComponentInParent<Interactable>();
            if (candidate == null || !candidate.canInteract) continue;
            closest = hit.distance;
            found = candidate;
        }
        return found;
    }

    static void AppendHint(ref string current, string hint)
    {
        current = string.IsNullOrEmpty(current) ? hint : $"{current}   ·   {hint}";
    }

    void SetTarget(Interactable value)
    {
        if (ReferenceEquals(target, value)) return;
        target = value;
        if (outline) outline.SetTarget(value);
    }

    void SetMessage(string value)
    {
        CurrentPromptMessage = value;
        if (message == value) return;
        message = value;

        bool hasMessage = !string.IsNullOrEmpty(value) && !SELA.UI.GameSettings.UseFigmaToolkitUI;
        if (promptContainer != null) promptContainer.SetActive(hasMessage);
        if (promptTmpText != null) promptTmpText.text = value ?? "";
        if (promptText != null) promptText.text = value ?? "";
    }
}
