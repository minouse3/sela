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
                if (img == null) continue;

                if (img.name == "DogEar")
                {
                    img.sprite = SelaUiTheme.GetFigmaSprite("craft_dogear");
                    img.type = Image.Type.Simple;
                    img.preserveAspect = true;
                    img.color = Color.white;
                    continue;
                }

                if (img.name == "DayTimeCard" || img.name == "StatCard")
                {
                    SelaUiTheme.ApplyFigmaSliced(img, "card_paper_9s", Color.white);
                    SelaUiTheme.AddPaperShadow(img.gameObject, 3f, -4f, 0.24f);
                    if (img.transform.Find("Craft_MaskingTape") == null)
                    {
                        float rot = img.name == "DayTimeCard" ? -3f : 2.5f;
                        SelaUiTheme.AddMaskingTape(img.transform, new Vector2(0.5f, 1f), new Vector2(0f, 3f), 64f, 18f, rot);
                    }
                    continue;
                }

                if (img.name == "PromptPill")
                {
                    SelaUiTheme.ApplyFigmaSliced(img, "card_white_9s", SelaUiTheme.Charcoal);
                    var pTxt = img.GetComponentInChildren<TMP_Text>(true);
                    if (pTxt != null) pTxt.color = SelaUiTheme.CardPaper;
                }
            }
        }

        void BuildObjectiveAndNotificationCard()
        {
            if (hudRoot == null) return;

            // Figma v2: Warm Amber Sticky Note pinned with MaskingTape at bottom-left
            var cardImg = SelaUiTheme.CreatePanel("ObjectiveCard", hudRoot.transform, SelaUiTheme.AmberSoft, withGrain: true);
            var cardRt = cardImg.rectTransform;
            cardRt.anchorMin = new Vector2(0f, 0f);
            cardRt.anchorMax = new Vector2(0f, 0f);
            cardRt.pivot = new Vector2(0f, 0f);
            cardRt.anchoredPosition = new Vector2(24f, 24f);
            cardRt.sizeDelta = new Vector2(360f, 0f);

            SelaUiTheme.AddBorder(cardImg.gameObject, SelaUiTheme.Ochre, 1.5f);
            SelaUiTheme.AddPaperShadow(cardImg.gameObject, 4f, -5f, 0.26f);
            SelaUiTheme.AddMaskingTape(cardImg.transform, new Vector2(0.5f, 1f), new Vector2(0f, 2f), 64f, 15f, -2.5f);

            var vlg = cardImg.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 14, 14, 12);
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = cardImg.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Top row: TUJUAN · [Tab] + optional notification badge
            var topRow = SelaUiTheme.CreateUIObject("HeaderRow", cardImg.transform);
            var hlg = topRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var title = SelaUiTheme.CreateText("ObjectiveHeader", topRow.transform, "TUJUAN  ·  [Tab]", 11.5f, SelaUiTheme.Terracotta, FontStyles.Bold);
            var titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.flexibleWidth = 1f;

            var badgeImg = SelaUiTheme.CreatePanel("NotifBadge", topRow.transform, SelaUiTheme.WarningSoft, withGrain: false);
            badgeRoot = badgeImg.gameObject;
            SelaUiTheme.AddBorder(badgeRoot, SelaUiTheme.WarningBrick, 1f);
            var badgeHlg = badgeRoot.AddComponent<HorizontalLayoutGroup>();
            badgeHlg.padding = new RectOffset(8, 8, 2, 2);
            badgeHlg.childControlWidth = true;
            badgeHlg.childControlHeight = true;

            badgeText = SelaUiTheme.CreateText("BadgeText", badgeRoot.transform, "Pesan Baru [P]", 11f, SelaUiTheme.WarningBrick, FontStyles.Bold, TextAlignmentOptions.Center);
            badgeRoot.SetActive(false);

            objectiveText = SelaUiTheme.CreateText("ObjectiveBody", cardImg.transform, "Cek pesan Ibu di Ponsel [P]", 14.5f, SelaUiTheme.InkDark, FontStyles.Bold);
        }

        void Update()
        {
            if (GameSettings.UseFigmaToolkitUI)
            {
                if (hudRoot != null && hudRoot.activeSelf) hudRoot.SetActive(false);
                return;
            }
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
                dayTimeText.text = $"HARI {state.day} · {state.session.ToString().ToUpperInvariant()}\n{state.FormattedTime}";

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
