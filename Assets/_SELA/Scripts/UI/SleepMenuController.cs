using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using SELA.Core;

namespace SELA.UI
{
    public class SleepMenuController : MonoBehaviour
    {
        public static SleepMenuController Instance { get; private set; }
        public static bool IsOpen { get; private set; }
        public static bool IsSleeping { get; private set; }
        public static float SleepOverlayAlpha { get; private set; }
        public static string CurrentWakeCaption { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            IsOpen = false;
            IsSleeping = false;
            SleepOverlayAlpha = 0f;
            CurrentWakeCaption = null;
        }

        [Header("Panels & Fade")]
        [SerializeField] GameObject dialogRoot;
        [SerializeField] CanvasGroup fadeOverlay;
        [SerializeField] TMP_Text wakeCaptionText;

        [Header("Header & Info")]
        [SerializeField] TMP_Text currentTimeText;
        [SerializeField] TMP_Text warningBannerText;

        [Header("Sleep Option Buttons")]
        [SerializeField] UnityEngine.UI.Button noonButton;
        [SerializeField] TMP_Text noonDetailText;
        [SerializeField] UnityEngine.UI.Button nightButton;
        [SerializeField] TMP_Text nightDetailText;
        [SerializeField] UnityEngine.UI.Button morningButton;
        [SerializeField] TMP_Text morningLabelText;
        [SerializeField] TMP_Text morningDetailText;
        [SerializeField] UnityEngine.UI.Button cancelButton;

        [Header("Transition Timing")]
        [SerializeField] float fadeDuration = 0.4f;
        [SerializeField] float holdBlackDuration = 0.9f;

        [Header("Optional Audio Hooks")]
        [SerializeField] AudioSource uiAudioSource;
        [SerializeField] AudioClip clickClip;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            IsOpen = false;
            IsSleeping = false;

            if (noonButton) noonButton.onClick.AddListener(() => OnChooseSleep(SleepTarget.UntilNoon));
            if (nightButton) nightButton.onClick.AddListener(() => OnChooseSleep(SleepTarget.UntilNight));
            if (morningButton) morningButton.onClick.AddListener(() => OnChooseSleep(SleepTarget.UntilMorning));
            if (cancelButton) cancelButton.onClick.AddListener(CloseDialog);

            if (dialogRoot)
            {
                ApplyFigmaV2SleepCraft();
                dialogRoot.SetActive(false);
            }
            if (fadeOverlay)
            {
                fadeOverlay.alpha = 0f;
                fadeOverlay.blocksRaycasts = false;
                fadeOverlay.gameObject.SetActive(false);
            }
        }

        void ApplyFigmaV2SleepCraft()
        {
            if (dialogRoot == null) return;
            var imgs = dialogRoot.GetComponentsInChildren<UnityEngine.UI.Image>(true);
            for (int i = 0; i < imgs.Length; i++)
            {
                var img = imgs[i];
                if (img == null) continue;
                if (img.name == "DogEar")
                {
                    img.gameObject.SetActive(false);
                    continue;
                }
                if (img.name == "SleepSheet" || (img.color.a >= 0.85f && img.rectTransform.rect.width >= 380f))
                {
                    SelaUiTheme.ApplyFigmaSliced(img, "card_manila_9s", Color.white);
                    var ol = img.GetComponent<UnityEngine.UI.Outline>();
                    if (ol != null) ol.enabled = false;
                    if (img.transform.Find("Craft_BrassClip") == null)
                        SelaUiTheme.AddBrassClip(img.transform, new Vector2(1f, 1f), new Vector2(-42f, 4f), 34f, 34f);
                    SelaUiTheme.AddPaperShadow(img.gameObject, 6f, -8f, 0.36f);
                }
            }

            StyleSleepCardBtn(noonButton, "card_paper_9s");
            StyleSleepCardBtn(nightButton, "card_paper_9s");
            StyleSleepCardBtn(morningButton, "card_focus_9s");
            StyleSleepCardBtn(cancelButton, "btn_secondary_9s");
        }

        static void StyleSleepCardBtn(UnityEngine.UI.Button btn, string figmaSprite)
        {
            if (btn == null) return;
            var img = btn.GetComponent<UnityEngine.UI.Image>();
            if (img != null) SelaUiTheme.ApplyFigmaSliced(img, figmaSprite, Color.white);
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.95f, 0.93f, 0.88f, 1f);
            colors.pressedColor = new Color(0.86f, 0.84f, 0.79f, 1f);
            colors.selectedColor = new Color(0.96f, 0.94f, 0.89f, 1f);
            btn.colors = colors;
            var oldOutline = btn.GetComponent<UnityEngine.UI.Outline>();
            if (oldOutline != null) oldOutline.enabled = false;
        }

        void Start()
        {
            GameSettings.OnTextScaleChanged += HandleTextScaleChanged;
            HandleTextScaleChanged();
        }

        void OnDestroy()
        {
            GameSettings.OnTextScaleChanged -= HandleTextScaleChanged;
            if (Instance == this)
            {
                Instance = null;
                IsOpen = false;
                IsSleeping = false;
            }
        }

        void HandleTextScaleChanged()
        {
            SelaUiTheme.ApplyTextScaleToHierarchy(transform);
        }

        void Update()
        {
            if (IsSleeping || PauseMenuController.IsPaused) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            if (IsOpen)
            {
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    PlayClick();
                    CloseDialog();
                }
                return;
            }

            // While lying on the bed (Pose.Kasur), press E to open Sleep options.
            var seat = SeatInteraction.Current;
            if (seat != null && seat.pose == SeatInteraction.Pose.Kasur &&
                !PlayerInteractor.Blocked && !CoreLoopDebugUI.IsPanelOpen && !LaptopInteraction.AnyOpen)
            {
                var cam = Camera.main;
                var fly = cam != null ? cam.GetComponent<FlyCamera>() : null;
                if (fly != null && fly.IsFlying) return;

                if (kb.eKey.wasPressedThisFrame)
                    OpenDialog();
            }
        }

        public void OpenDialog()
        {
            if (IsOpen || IsSleeping) return;
            var ctrl = GameLoopController.Instance;
            if (ctrl == null || ctrl.State == null || ctrl.State.phase != GamePhase.FreeRoam) return;

            IsOpen = true;
            PlayerInteractor.Blocked = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            RefreshOptions();
            if (dialogRoot) dialogRoot.SetActive(!GameSettings.UseFigmaToolkitUI);
            if (!GameSettings.UseFigmaToolkitUI) FocusOptions();
        }

        public void ChooseSleep(SleepTarget target) => OnChooseSleep(target);

        internal void FocusOptions()
        {
            SelaUiTheme.FocusControl(null, dialogRoot != null ? dialogRoot.transform : null);
        }

        public void CloseDialog()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (dialogRoot) dialogRoot.SetActive(false);
            SelaUiTheme.FocusControl(null);

            if (!IsSleeping && !PauseMenuController.IsPaused)
            {
                PlayerInteractor.Blocked = false;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void RefreshOptions()
        {
            var ctrl = GameLoopController.Instance;
            if (ctrl == null || ctrl.Engine == null || ctrl.State == null) return;

            var state = ctrl.State;
            var engine = ctrl.Engine;

            if (currentTimeText)
                currentTimeText.text = $"Hari {state.day}  ·  {state.FormattedTime} ({state.session})";

            var pNoon = engine.GetSleepPreview(SleepTarget.UntilNoon);
            var pNight = engine.GetSleepPreview(SleepTarget.UntilNight);
            var pMorning = engine.GetSleepPreview(SleepTarget.UntilMorning);

            ApplyOption(noonButton, null, noonDetailText, pNoon, "Siang  ·  12:00");
            ApplyOption(nightButton, null, nightDetailText, pNight, "Malam  ·  18:00");
            ApplyOption(morningButton, morningLabelText, morningDetailText, pMorning,
                pMorning.OpensFinalDecision ? "Tutup Hari 7" : $"Pagi  ·  Hari {pMorning.TargetDay} (08:00)");

            if (warningBannerText)
            {
                bool hasInterviewToday = state.HasScheduledInterviewOn(state.day, out CompanyId scheduled) &&
                                         state.currentHour <= GameState.InterviewHour;
                warningBannerText.gameObject.SetActive(hasInterviewToday);
                if (hasInterviewToday)
                    warningBannerText.text = $"Ada interview {ActivitySystem.GetCompanyName(scheduled)} jam 13:00. Tidur melewatinya bikin lamaran gugur.";
            }
        }

        static void ApplyOption(UnityEngine.UI.Button btn, TMP_Text labelTxt, TMP_Text detailTxt, SleepPreview p, string label)
        {
            if (btn) btn.interactable = p.IsAvailable;
            if (labelTxt) labelTxt.text = label;
            if (!detailTxt) return;

            if (!p.IsAvailable)
            {
                detailTxt.text = p.UnavailableReason;
            }
            else if (p.OpensFinalDecision)
            {
                detailTxt.text = "Masuk ke keputusan akhir";
            }
            else
            {
                int eDelta = p.EnergyAfter - p.EnergyBefore;
                int pDelta = p.PressureAfter - p.PressureBefore;
                string eStr = eDelta >= 0 ? $"+{eDelta} TENAGA" : $"{eDelta} TENAGA";
                string pStr = pDelta >= 0 ? $"+{pDelta} TEKANAN" : $"{pDelta} TEKANAN";
                string miss = p.WillMissScheduledInterview ? "  ·  [GUGUR INTERVIEW]" : "";
                detailTxt.text = $"{eStr}  ·  {pStr}{miss}";
            }
        }

        void OnChooseSleep(SleepTarget target)
        {
            if (IsSleeping) return;
            var ctrl = GameLoopController.Instance;
            if (ctrl == null || ctrl.Engine == null) return;

            var preview = ctrl.Engine.GetSleepPreview(target);
            if (!preview.IsAvailable) return;

            PlayClick();
            IsOpen = false;
            if (dialogRoot) dialogRoot.SetActive(false);
            StartCoroutine(SleepRoutine(target));
        }

        IEnumerator SleepRoutine(SleepTarget target)
        {
            IsSleeping = true;
            CurrentWakeCaption = string.Empty;
            SleepOverlayAlpha = 0f;
            PlayerInteractor.Blocked = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            float fadeTime = GameSettings.ReduceMotion ? 0.05f : fadeDuration;
            float holdTime = GameSettings.ReduceMotion ? 0.35f : holdBlackDuration;

            if (GameSettings.UseFigmaToolkitUI)
            {
                if (fadeOverlay)
                {
                    fadeOverlay.alpha = 0f;
                    fadeOverlay.blocksRaycasts = false;
                    fadeOverlay.gameObject.SetActive(false);
                }
                yield return FadeToolkitAlpha(0f, 1f, fadeTime);
            }
            else if (fadeOverlay)
            {
                fadeOverlay.gameObject.SetActive(true);
                fadeOverlay.blocksRaycasts = true;
                if (wakeCaptionText) wakeCaptionText.text = "";
                yield return FadeAlpha(0f, 1f, fadeTime);
            }

            var res = GameLoopController.Instance.Engine.SleepUntil(target);

            if (res.Executed)
            {
                CurrentWakeCaption = res.WakeCaption;
                if (wakeCaptionText && !GameSettings.UseFigmaToolkitUI)
                    wakeCaptionText.text = res.WakeCaption;
            }

            yield return new WaitForSecondsRealtime(holdTime);

            // Stand up smoothly from bed if currently lying on it (unless FinalDecision opened).
            var seat = SeatInteraction.Current;
            if (seat != null && seat.pose == SeatInteraction.Pose.Kasur && !res.OpenedFinalDecision)
                seat.StandUp();

            if (GameSettings.UseFigmaToolkitUI)
            {
                yield return FadeToolkitAlpha(1f, 0f, fadeTime);
            }
            else if (fadeOverlay)
            {
                yield return FadeAlpha(1f, 0f, fadeTime);
                fadeOverlay.blocksRaycasts = false;
                fadeOverlay.gameObject.SetActive(false);
            }

            CurrentWakeCaption = null;
            SleepOverlayAlpha = 0f;
            IsSleeping = false;

            // If FinalDecision / Rift / Jeda opened, CoreLoopDebugUI takes over cursor/blocking.
            bool stillInFreeRoam = GameLoopController.Instance != null &&
                                   GameLoopController.Instance.State != null &&
                                   GameLoopController.Instance.State.phase == GamePhase.FreeRoam;
            if (stillInFreeRoam && !CoreLoopDebugUI.IsPanelOpen && !PauseMenuController.IsPaused)
            {
                PlayerInteractor.Blocked = false;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        IEnumerator FadeToolkitAlpha(float from, float to, float duration)
        {
            if (duration <= 0f)
            {
                SleepOverlayAlpha = to;
                yield break;
            }
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / duration;
                SleepOverlayAlpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            SleepOverlayAlpha = to;
        }

        IEnumerator FadeAlpha(float from, float to, float duration)
        {
            if (fadeOverlay == null) yield break;
            if (duration <= 0f)
            {
                fadeOverlay.alpha = to;
                yield break;
            }
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / duration;
                fadeOverlay.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            fadeOverlay.alpha = to;
        }

        void PlayClick()
        {
            if (uiAudioSource && clickClip)
                uiAudioSource.PlayOneShot(clickClip, GameSettings.EffectsVolume);
        }
    }
}
