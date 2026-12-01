using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SELA.Core;

namespace SELA.UI
{
    public class GameplayHudController : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] GameObject hudRoot;
        [SerializeField] GameObject crosshair;

        [Header("Clock")]
        [SerializeField] TMP_Text dayTimeText;

        [Header("Stats")]
        [SerializeField] Image[] energySlots;
        [SerializeField] Image[] pressureSlots;

        [Header("Cat Poster Palette")]
        [SerializeField] Color energyFilledColor = new Color(0.682f, 0.455f, 0.384f, 1f);
        [SerializeField] Color pressureFilledColor = new Color(0.769f, 0.361f, 0.243f, 1f);
        [SerializeField] Color pressureHighColor = new Color(0.706f, 0.220f, 0.165f, 1f);
        [SerializeField] Color slotEmptyColor = new Color(0.812f, 0.776f, 0.706f, 1f);

        bool subscribed;
        Color[] targetEnergyColors;
        Color[] targetPressureColors;
        TMP_Text objectiveText;
        GameObject badgeRoot;
        TMP_Text badgeText;

        void Awake()
        {
            if (energySlots != null) targetEnergyColors = new Color[energySlots.Length];
            if (pressureSlots != null) targetPressureColors = new Color[pressureSlots.Length];
            BuildObjectiveAndNotificationCard();
            ApplyPaperGrainToExistingCards();
        }

        void Start()
        {
            GameSettings.OnTextScaleChanged += HandleTextScaleChanged;
            HandleTextScaleChanged();
            TrySubscribe();
        }

        void OnDestroy()
        {
            GameSettings.OnTextScaleChanged -= HandleTextScaleChanged;
            if (subscribed && GameLoopController.Instance != null && GameLoopController.Instance.Engine != null)
                GameLoopController.Instance.Engine.OnStateChanged -= Refresh;
        }

        void HandleTextScaleChanged()
        {
            SelaUiTheme.ApplyTextScaleToHierarchy(transform);
        }

        void ApplyPaperGrainToExistingCards()
        {
            if (hudRoot == null) return;
            var images = hudRoot.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                var img = images[i];
                if (img == null || img.color.a < 0.85f) continue;
                if (img.color.r > 0.8f && img.color.g > 0.75f && img.color.b > 0.65f)
                    SelaUiTheme.ApplyPaperGrainIfPlain(img);
            }
        }

        void BuildObjectiveAndNotificationCard()
        {
            if (hudRoot == null) return;

            var cardImg = SelaUiTheme.CreatePanel("ObjectiveCard", hudRoot.transform, new Color32(248, 241, 227, 252), withGrain: true);
            var cardRt = cardImg.rectTransform;
            cardRt.anchorMin = new Vector2(0f, 0f);
            cardRt.anchorMax = new Vector2(0f, 0f);
            cardRt.pivot = new Vector2(0f, 0f);
            cardRt.anchoredPosition = new Vector2(22f, 22f);
            cardRt.sizeDelta = new Vector2(380f, 0f);

            var outline = cardImg.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.18f, 0.23f, 0.20f, 0.28f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var vlg = cardImg.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 14, 10, 10);
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = cardImg.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Subtle terracotta left accent bar (ignored by layout)
            var bar = SelaUiTheme.CreatePanel("AccentBar", cardImg.transform, SelaUiTheme.Terracotta, withGrain: false);
            var barLe = bar.gameObject.AddComponent<LayoutElement>();
            barLe.ignoreLayout = true;
            var barRt = bar.rectTransform;
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(0f, 1f);
            barRt.pivot = new Vector2(0f, 0.5f);
            barRt.anchoredPosition = Vector2.zero;
            barRt.sizeDelta = new Vector2(5f, 0f);

            // Top row: TUJUAN + optional notification badge
            var topRow = SelaUiTheme.CreateUIObject("HeaderRow", cardImg.transform);
            var hlg = topRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var title = SelaUiTheme.CreateText("ObjectiveHeader", topRow.transform, "TUJUAN  ·  [Tab] Catatan", 12f, new Color32(148, 72, 50, 255), FontStyles.Bold);
            var titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.flexibleWidth = 1f;

            var badgeImg = SelaUiTheme.CreatePanel("NotifBadge", topRow.transform, new Color32(244, 214, 203, 255), withGrain: false);
            badgeRoot = badgeImg.gameObject;
            var badgeHlg = badgeRoot.AddComponent<HorizontalLayoutGroup>();
            badgeHlg.padding = new RectOffset(8, 8, 2, 2);
            badgeHlg.childControlWidth = true;
            badgeHlg.childControlHeight = true;

            badgeText = SelaUiTheme.CreateText("BadgeText", badgeRoot.transform, "Pesan Baru [P]", 11f, new Color32(150, 48, 30, 255), FontStyles.Bold, TextAlignmentOptions.Center);
            badgeRoot.SetActive(false);

            objectiveText = SelaUiTheme.CreateText("ObjectiveBody", cardImg.transform, "Cek pesan Ibu di Ponsel [P]", 14f, new Color32(34, 44, 40, 255), FontStyles.Bold);
        }

        void Update()
        {
            if (!subscribed)
                TrySubscribe();

            var ctrl = GameLoopController.Instance;
            var state = ctrl != null ? ctrl.State : null;
            bool phaseShowsHud = state == null || state.phase == GamePhase.FreeRoam || state.phase == GamePhase.InRift;

            bool shouldShow = phaseShowsHud &&
                              !PauseMenuController.IsPaused &&
                              !SleepMenuController.IsOpen &&
                              !SleepMenuController.IsSleeping &&
                              !CoreLoopDebugUI.IsPanelOpen &&
                              !LaptopInteraction.AnyOpen;
            if (hudRoot != null && hudRoot.activeSelf != shouldShow)
                hudRoot.SetActive(shouldShow);
            if (crosshair != null && crosshair.activeSelf != shouldShow)
                crosshair.SetActive(shouldShow);

            AnimateStatSlots();
            if (shouldShow && state != null)
                UpdateNotificationBadge(state);
        }

        void AnimateStatSlots()
        {
            float step = GameSettings.ReduceMotion ? 1f : Mathf.Clamp01(Time.unscaledDeltaTime * 9f);
            if (energySlots != null && targetEnergyColors != null)
            {
                for (int i = 0; i < energySlots.Length && i < targetEnergyColors.Length; i++)
                {
                    if (energySlots[i] != null)
                        energySlots[i].color = Color.Lerp(energySlots[i].color, targetEnergyColors[i], step);
                }
            }
            if (pressureSlots != null && targetPressureColors != null)
            {
                for (int i = 0; i < pressureSlots.Length && i < targetPressureColors.Length; i++)
                {
                    if (pressureSlots[i] != null)
                        pressureSlots[i].color = Color.Lerp(pressureSlots[i].color, targetPressureColors[i], step);
                }
            }
        }

        void UpdateNotificationBadge(GameState state)
        {
            if (badgeRoot == null || badgeText == null) return;
            if (state.phase == GamePhase.InRift)
            {
                badgeRoot.SetActive(false);
                return;
            }

            if (CoreLoopDebugUI.HasUnreadPhoneMessages(state))
            {
                badgeRoot.SetActive(true);
                badgeText.text = "Pesan Baru [P]";
            }
            else if (state.HasOffer(CompanyId.StudioLajur) || state.HasOffer(CompanyId.KoperasiPijar))
            {
                badgeRoot.SetActive(true);
                badgeText.text = "Ada Tawaran";
            }
            else if (state.HasScheduledInterviewOn(state.day, out _) && state.currentHour <= GameState.InterviewHour)
            {
                badgeRoot.SetActive(true);
                badgeText.text = "Interview 13:00";
            }
            else
            {
                badgeRoot.SetActive(false);
            }
        }

        void TrySubscribe()
        {
            if (GameLoopController.Instance == null || GameLoopController.Instance.Engine == null) return;
            GameLoopController.Instance.Engine.OnStateChanged -= Refresh;
            GameLoopController.Instance.Engine.OnStateChanged += Refresh;
            subscribed = true;
            Refresh(GameLoopController.Instance.State);
        }

        public void Refresh(GameState state)
        {
            if (state == null) return;

            if (dayTimeText != null)
                dayTimeText.text = $"Hari {state.day} | {state.session}\n{state.FormattedTime}";

            if (energySlots != null)
            {
                if (targetEnergyColors == null || targetEnergyColors.Length != energySlots.Length)
                    targetEnergyColors = new Color[energySlots.Length];
                for (int i = 0; i < energySlots.Length; i++)
                    targetEnergyColors[i] = i < state.energy ? energyFilledColor : slotEmptyColor;
            }

            if (pressureSlots != null)
            {
                if (targetPressureColors == null || targetPressureColors.Length != pressureSlots.Length)
                    targetPressureColors = new Color[pressureSlots.Length];
                Color activePressure = state.pressure >= 4 ? pressureHighColor : pressureFilledColor;
                for (int i = 0; i < pressureSlots.Length; i++)
                    targetPressureColors[i] = i < state.pressure ? activePressure : slotEmptyColor;
            }

            if (objectiveText != null)
                objectiveText.text = GameLoopController.Instance?.Engine.HasSaveFailure == true
                    ? SelaUiTheme.SaveWarningText + "\n" + ActivitySystem.GetObjectiveHint(state)
                    : ActivitySystem.GetObjectiveHint(state);

            UpdateNotificationBadge(state);
        }
    }
}
