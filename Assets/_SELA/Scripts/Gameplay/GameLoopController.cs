using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using SELA.Core;
using SELA.Gameplay;
using SELA.Narrative;
using SELA.UI;

public class GameLoopController : MonoBehaviour
{
    public static GameLoopController Instance { get; private set; }

    public const string MainGameplaySceneName = "Kos_Main";
    public const string Rift1SceneName = "Kos_RetakanSatu";
    public const string Rift2SceneName = "Kos_RetakanDua";
    public const string Rift3SceneName = "Kos_RetakanTiga";

    [Header("Startup")]
    [SerializeField] bool autoLoadSaveOnStart = false;

    [Header("Optional Session Lighting")]
    [SerializeField] EnvironmentTimeController environmentTimeController;
    [SerializeField] Light mainDirectionalLight;
    [SerializeField] Color morningLightColor = new Color(1.00f, 0.92f, 0.78f);
    [SerializeField] float morningIntensity = 1.6f;
    [SerializeField] Color noonLightColor = new Color(0.98f, 0.98f, 0.96f);
    [SerializeField] float noonIntensity = 2.0f;
    [SerializeField] Color nightLightColor = new Color(0.55f, 0.65f, 0.85f);
    [SerializeField] float nightIntensity = 0.45f;

    public GameLoopEngine Engine { get; private set; }
    public GameState State => Engine?.State;
    public bool IsInRiftScene { get; private set; }
    public int ActiveSceneRiftIndex { get; private set; }
    public bool IsLoadingRiftScene { get; private set; }

    float screenFadeAlpha;
    string transitionTitle;
    string transitionCaption;
    Texture2D fadeTex;
    GUIStyle fadeTitleStyle;
    GUIStyle fadeCaptionStyle;

    public event Action<string> OnWorldFocusRequested;

    public static int InferRiftIndexFromSceneName(string sceneName)
    {
        if (string.Equals(sceneName, Rift1SceneName, StringComparison.OrdinalIgnoreCase)) return 1;
        if (string.Equals(sceneName, Rift2SceneName, StringComparison.OrdinalIgnoreCase)) return 2;
        if (string.Equals(sceneName, Rift3SceneName, StringComparison.OrdinalIgnoreCase)) return 3;
        return 0;
    }

    public static string GetRiftSceneName(int riftIndex)
    {
        switch (riftIndex)
        {
            case 1: return Rift1SceneName;
            case 2: return Rift2SceneName;
            case 3: return Rift3SceneName;
            default: return string.Empty;
        }
    }

    public static void FinishActiveRiftAndReturnToMain(int fallbackRiftIndex, string mainSceneName = MainGameplaySceneName, bool skippedViaHelp = false)
    {
        int resolvedIndex = fallbackRiftIndex;
        if (Instance != null && Instance.State != null && Instance.State.activeRiftIndex > 0)
            resolvedIndex = Instance.State.activeRiftIndex;

        if (Instance != null && Instance.State != null)
            GameSettings.PendingRiftStateJson = JsonUtility.ToJson(Instance.State);

        GameSettings.PendingRiftSceneIndex = 0;
        GameSettings.PendingCompletedRiftIndex = Mathf.Clamp(resolvedIndex, 1, 3);
        GameSettings.PendingCompletedRiftSkipped = skippedViaHelp;
        GameSettings.PendingBootMode = BootLoadMode.Default;

        Time.timeScale = 1f;
        PlayerInteractor.Blocked = false;

        string target = string.IsNullOrWhiteSpace(mainSceneName) ? MainGameplaySceneName : mainSceneName;
        if (Application.CanStreamedLevelBeLoaded(target))
            SceneManager.LoadScene(target);
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        ActiveSceneRiftIndex = InferRiftIndexFromSceneName(SceneManager.GetActiveScene().name);
        IsInRiftScene = ActiveSceneRiftIndex > 0;
        IsLoadingRiftScene = false;

        GameSettings.ApplyAudio();
        Engine = new GameLoopEngine { AutoSaveEnabled = false };
        Engine.OnStateChanged += HandleStateChanged;
        if (!IsInRiftScene)
            Engine.OnRiftTriggered += HandleRiftTriggered;
    }

    void Start()
    {
        if (environmentTimeController == null)
        {
            environmentTimeController = GetComponent<EnvironmentTimeController>();
            if (environmentTimeController == null)
                environmentTimeController = FindFirstObjectByType<EnvironmentTimeController>();
        }

        if (mainDirectionalLight == null)
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional)
                {
                    mainDirectionalLight = l;
                    break;
                }
            }
        }

        if (IsInRiftScene)
        {
            // Restore in-memory Rift transition state without touching manual saves.
            if (!string.IsNullOrEmpty(GameSettings.PendingRiftStateJson))
            {
                var restored = JsonUtility.FromJson<GameState>(GameSettings.PendingRiftStateJson);
                if (restored != null)
                    Engine.RestoreStateInMemory(restored);
                else
                    Engine.StartNewGame(saveInitialCheckpoints: false);
            }
            else if (Engine.Save.HasAnyManualSave())
                Engine.LoadTopManualSlot();
            else
                Engine.StartNewGame(saveInitialCheckpoints: false);

            int riftIndex = GameSettings.PendingRiftSceneIndex > 0
                ? GameSettings.PendingRiftSceneIndex
                : ActiveSceneRiftIndex;
            GameSettings.PendingRiftSceneIndex = 0;

            Engine.State.phase = GamePhase.InRift;
            Engine.State.activeRiftIndex = riftIndex;
            Engine.State.riftTriggeredToday = true;
            return;
        }

        BootLoadMode boot = GameSettings.PendingBootMode;
        int requestedSlot = GameSettings.PendingLoadSlotIndex;
        string riftReturnJson = GameSettings.PendingRiftStateJson;
        GameSettings.PendingBootMode = BootLoadMode.Default;
        GameSettings.PendingLoadSlotIndex = -1;
        GameSettings.PendingRiftStateJson = null;

        int completedRift = GameSettings.PendingCompletedRiftIndex;
        bool completedSkipped = GameSettings.PendingCompletedRiftSkipped;
        GameSettings.PendingCompletedRiftIndex = 0;
        GameSettings.PendingCompletedRiftSkipped = false;

        if (!string.IsNullOrEmpty(riftReturnJson))
        {
            var restored = JsonUtility.FromJson<GameState>(riftReturnJson);
            if (restored != null) Engine.RestoreStateInMemory(restored);
            else Engine.StartNewGame(saveInitialCheckpoints: false);
        }
        else if (boot == BootLoadMode.NewGame)
        {
            Engine.StartNewGame(saveInitialCheckpoints: false);
        }
        else if (boot == BootLoadMode.LoadManualSlot && requestedSlot > 0)
        {
            var res = Engine.LoadManualSlot(requestedSlot);
            if (!res.Success) Engine.StartNewGame(saveInitialCheckpoints: false);
        }
        else if (boot == BootLoadMode.ContinueAutosave && Engine.Save.HasAnyManualSave())
        {
            Engine.LoadTopManualSlot();
        }
        else if (boot == BootLoadMode.LoadDayStart && Engine.Save.HasDayStartCheckpoint())
        {
            Engine.LoadDayStartCheckpoint();
        }
        else if (autoLoadSaveOnStart && Engine.Save.HasAnyManualSave())
        {
            Engine.LoadTopManualSlot();
        }
        else
        {
            Engine.StartNewGame(saveInitialCheckpoints: false);
        }

        if (completedRift > 0)
        {
            Engine.State.phase = GamePhase.InRift;
            Engine.State.activeRiftIndex = completedRift;
            Engine.State.riftTriggeredToday = true;
            Engine.ResolveRift(skippedViaHelp: completedSkipped);
            StartCoroutine(ShowPostRiftNotice(completedSkipped));
        }
        else if (State.phase == GamePhase.InRift)
        {
            screenFadeAlpha = 1f;
            if (TryLaunchRiftScene(State.activeRiftIndex)) return;
        }

        fadeTex = RiftSceneGuard.CreateBackdropTexture();
        screenFadeAlpha = 1f;
        StartCoroutine(FadeInMainScene());
    }

    IEnumerator FadeInMainScene()
    {
        float duration = RiftSceneGuard.FadeDuration(0.45f);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            screenFadeAlpha = 1f - Mathf.Clamp01(elapsed / duration);
            yield return null;
        }
        screenFadeAlpha = 0f;
    }

    IEnumerator ShowPostRiftNotice(bool skipped)
    {
        yield return new WaitForSecondsRealtime(RiftSceneGuard.FadeDuration(0.35f));
        var ui = FindFirstObjectByType<CoreLoopDebugUI>();
        if (ui != null)
        {
            ui.ShowNoticeThought(skipped
                ? "Tarik napas pelan. Kamar kembali seperti biasa."
                : "Napas mulai teratur lagi. Kamar kembali seperti biasa.");
        }
    }

    void OnDestroy()
    {
        if (Engine != null)
        {
            Engine.OnStateChanged -= HandleStateChanged;
            Engine.OnRiftTriggered -= HandleRiftTriggered;
        }
        if (fadeTex != null) Destroy(fadeTex);
        if (Instance == this)
            Instance = null;
    }

    void OnGUI()
    {
        if (screenFadeAlpha <= 0.001f || fadeTex == null) return;
        RiftSceneGuard.DrawFadeAndCaption(
            fadeTex,
            screenFadeAlpha,
            transitionTitle,
            transitionCaption,
            ref fadeTitleStyle,
            ref fadeCaptionStyle);
    }

    public void RequestWorldFocus(string stationId)
    {
        OnWorldFocusRequested?.Invoke(stationId);
    }

    public bool TryLaunchRiftScene(int riftIndex)
    {
        if (IsInRiftScene || IsLoadingRiftScene) return false;
        string sceneName = GetRiftSceneName(riftIndex);
        if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            return false;
        if (Engine.HasSaveFailure && !Engine.RetryAutosave())
            return false;

        IsLoadingRiftScene = true;
        StartCoroutine(TransitionToRiftScene(riftIndex, sceneName));
        return true;
    }

    void HandleRiftTriggered(int riftIndex, GameState state)
    {
        TryLaunchRiftScene(riftIndex);
    }

    IEnumerator TransitionToRiftScene(int riftIndex, string sceneName)
    {
        PlayerInteractor.Blocked = true;
        if (fadeTex == null)
            fadeTex = RiftSceneGuard.CreateBackdropTexture();

        transitionTitle = NarrativeContent.GetRiftTitle(riftIndex);
        transitionCaption = string.Empty;

        float fadeDuration = RiftSceneGuard.FadeDuration(0.45f);
        float elapsed = screenFadeAlpha * fadeDuration;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            screenFadeAlpha = Mathf.Clamp01(elapsed / fadeDuration);
            yield return null;
        }
        screenFadeAlpha = 1f;

        yield return new WaitForSecondsRealtime(RiftSceneGuard.HoldDuration(0.75f));
        if (State != null)
            GameSettings.PendingRiftStateJson = JsonUtility.ToJson(State);
        GameSettings.PendingRiftSceneIndex = riftIndex;
        Time.timeScale = 1f;
        PlayerInteractor.Blocked = false;
        SceneManager.LoadScene(sceneName);
    }

    void HandleStateChanged(GameState state)
    {
        if (!IsInRiftScene)
            ApplySessionLighting(state);
    }

    void ApplySessionLighting(GameState state)
    {
        if (state == null) return;

        if (environmentTimeController != null)
        {
            environmentTimeController.ApplyHour(state.currentHour);
            return;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;

        switch (state.session)
        {
            case SessionType.Pagi:
                if (mainDirectionalLight != null)
                {
                    mainDirectionalLight.color = morningLightColor;
                    mainDirectionalLight.intensity = morningIntensity;
                    mainDirectionalLight.transform.rotation = Quaternion.Euler(36f, 238f, 0f);
                }
                RenderSettings.ambientSkyColor = new Color(0.46f, 0.50f, 0.54f, 1f);
                RenderSettings.ambientEquatorColor = new Color(0.42f, 0.39f, 0.35f, 1f);
                RenderSettings.ambientGroundColor = new Color(0.24f, 0.21f, 0.18f, 1f);
                break;
            case SessionType.Siang:
                if (mainDirectionalLight != null)
                {
                    mainDirectionalLight.color = noonLightColor;
                    mainDirectionalLight.intensity = noonIntensity;
                    mainDirectionalLight.transform.rotation = Quaternion.Euler(52f, 225f, 0f);
                }
                RenderSettings.ambientSkyColor = new Color(0.54f, 0.57f, 0.60f, 1f);
                RenderSettings.ambientEquatorColor = new Color(0.46f, 0.44f, 0.40f, 1f);
                RenderSettings.ambientGroundColor = new Color(0.27f, 0.24f, 0.21f, 1f);
                break;
            case SessionType.Malam:
                if (mainDirectionalLight != null)
                {
                    mainDirectionalLight.color = nightLightColor;
                    mainDirectionalLight.intensity = nightIntensity;
                    mainDirectionalLight.transform.rotation = Quaternion.Euler(28f, 250f, 0f);
                }
                RenderSettings.ambientSkyColor = new Color(0.16f, 0.20f, 0.28f, 1f);
                RenderSettings.ambientEquatorColor = new Color(0.20f, 0.19f, 0.21f, 1f);
                RenderSettings.ambientGroundColor = new Color(0.12f, 0.11f, 0.11f, 1f);
                break;
        }
    }
}
