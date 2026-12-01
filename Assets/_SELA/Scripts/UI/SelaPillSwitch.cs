using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SELA.UI
{
    /// <summary>
    /// Keeps Figma v2 rounded pill Toggle switches ("Mati" / "Aktif") visually crisp without overlapping labels.
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public class SelaPillSwitch : MonoBehaviour
    {
        [SerializeField] Image pillBackground;
        [SerializeField] TMP_Text stateLabel;

        Toggle toggle;

        public void Configure(Image bg, TMP_Text label)
        {
            pillBackground = bg;
            stateLabel = label;
            toggle = GetComponent<Toggle>();
            ApplyVisual(toggle != null && toggle.isOn);
        }

        void Awake()
        {
            toggle = GetComponent<Toggle>();
            if (toggle != null)
            {
                toggle.onValueChanged.AddListener(ApplyVisual);
                ApplyVisual(toggle.isOn);
            }
        }

        void OnEnable()
        {
            if (toggle == null) toggle = GetComponent<Toggle>();
            if (toggle != null) ApplyVisual(toggle.isOn);
        }

        public void ApplyVisual(bool isOn)
        {
            if (pillBackground != null)
                pillBackground.color = isOn ? SelaUiTheme.SageGreen : SelaUiTheme.PaperFold;
            if (stateLabel != null)
            {
                stateLabel.text = isOn ? "Aktif" : "Mati";
                stateLabel.color = isOn ? SelaUiTheme.CardPaper : SelaUiTheme.MutedInk;
            }
        }
    }
}
