using UnityEngine;

namespace SELA.Gameplay
{
    [RequireComponent(typeof(Interactable))]
    public class RoomApplianceToggle : MonoBehaviour
    {
        public enum ApplianceKind
        {
            CeilingLight,
            DeskLamp,
            Fan
        }

        [SerializeField] ApplianceKind kind = ApplianceKind.CeilingLight;
        [SerializeField] bool startOn = true;
        [SerializeField] Light[] targetLights;
        [SerializeField] Transform[] switchLevers;
        [SerializeField] Spin fanSpinner;
        [SerializeField] string promptWhenOn = "Matikan lampu";
        [SerializeField] string promptWhenOff = "Nyalakan lampu";

        Interactable interactable;
        AudioSource applianceAudio;
        bool isOn;

        void Awake()
        {
            interactable = GetComponent<Interactable>();
            applianceAudio = GetComponent<AudioSource>();
            if (applianceAudio == null && fanSpinner != null)
                applianceAudio = fanSpinner.GetComponentInParent<AudioSource>();
            isOn = startOn;
            ApplyState();
        }

        public void Toggle()
        {
            isOn = !isOn;
            ApplyState();

            if (SFXManager.instance != null)
                SFXManager.instance.PlayUIClick();

            var ui = FindFirstObjectByType<CoreLoopDebugUI>();
            if (ui != null)
            {
                string caption = kind == ApplianceKind.Fan
                    ? (isOn ? "[Suara kipas berputar pelan]" : "[Kipas berhenti — kamar lebih sunyi]")
                    : (isOn ? "[Klik saklar — lampu menyala]" : "[Klik saklar — lampu padam]");
                ui.ShowNoticeThought(caption);
            }
        }

        void ApplyState()
        {
            if (targetLights != null)
            {
                for (int i = 0; i < targetLights.Length; i++)
                {
                    if (targetLights[i] != null)
                        targetLights[i].enabled = isOn;
                }
            }

            if (switchLevers != null)
            {
                float angle = isOn ? 14f : -14f;
                for (int i = 0; i < switchLevers.Length; i++)
                {
                    if (switchLevers[i] != null)
                        switchLevers[i].localRotation = Quaternion.Euler(angle, 0f, 0f);
                }
            }

            if (kind == ApplianceKind.Fan)
            {
                if (fanSpinner != null)
                    fanSpinner.running = isOn;
                if (applianceAudio != null)
                    applianceAudio.mute = !isOn;
            }

            if (interactable != null)
                interactable.prompt = isOn ? promptWhenOn : promptWhenOff;
        }
    }
}
