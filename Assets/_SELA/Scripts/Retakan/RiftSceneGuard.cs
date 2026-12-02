using UnityEngine;
using SELA.Gameplay;
using SELA.UI;

public static class RiftSceneGuard
{
    public static float FadeDuration(float normalSeconds)
    {
        return GameSettings.ReduceMotion ? 0.06f : Mathf.Max(0.05f, normalSeconds);
    }

    public static float HoldDuration(float normalSeconds)
    {
        return GameSettings.ReduceMotion ? 0.15f : Mathf.Max(0.05f, normalSeconds);
    }

    public static void Apply(MonoBehaviour riftController)
    {
        DisableAll<LaptopInteraction>();
        DisableAll<PlayerCarry>();
        DisableAll<RoomApplianceToggle>();
        DisableAll<WorldObjectHook>();
        DisableAll<DiegeticActivityController>();
        DisableAll<PhoneNotificationAudio>();
        DisableAll<SleepMenuController>();
        DisableAll<SeatInteraction>();
        DisableAll<RoomStateVisualizer>();
        DisableAll<EnvironmentTimeController>();

        var interactables = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < interactables.Length; i++)
        {
            var interactable = interactables[i];
            if (interactable == null) continue;

            bool isRiftAnchor = IsBoundToController(interactable, riftController);
            interactable.canInteract = isRiftAnchor;
            interactable.enabled = isRiftAnchor;
        }

        var npcs = Object.FindObjectsByType<NPCRoutine>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < npcs.Length; i++)
        {
            if (npcs[i] != null)
                npcs[i].gameObject.SetActive(false);
        }

        if (GameSettings.LowAtmosphere)
        {
            var audioSources = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < audioSources.Length; i++)
            {
                var src = audioSources[i];
                if (src != null && src.loop)
                    src.Stop();
            }
        }

        // Ensure darkened vision (URP post-processing + dimmed scene lighting & dark fog)
        // and violent lamp flickering are active in every Retakan scene
        if (riftController != null && Object.FindFirstObjectByType<PressureAtmosphereController>() == null)
            riftController.gameObject.AddComponent<PressureAtmosphereController>();
        ApplyRiftDarkening();
        if (riftController != null && Object.FindFirstObjectByType<RiftLampFlickerController>() == null)
            riftController.gameObject.AddComponent<RiftLampFlickerController>();

        PlayerInteractor.Blocked = false;
        FirstPersonController.SetCursorLocked(true);
    }

    static void ApplyRiftDarkening()
    {
        float dimFactor = GameSettings.LowAtmosphere ? 0.65f : 0.42f;
        RenderSettings.ambientIntensity = dimFactor;
        RenderSettings.ambientSkyColor *= dimFactor;
        RenderSettings.ambientEquatorColor *= dimFactor;
        RenderSettings.ambientGroundColor *= dimFactor;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.08f, 1f);
        RenderSettings.fogDensity = GameSettings.LowAtmosphere ? 0.024f : 0.045f;

        var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            var l = lights[i];
            if (l == null || !l.enabled) continue;
            float mult = l.type == LightType.Directional
                ? (GameSettings.LowAtmosphere ? 0.55f : 0.35f)
                : (GameSettings.LowAtmosphere ? 0.72f : 0.50f);
            l.intensity *= mult;
        }
    }

    static bool IsBoundToController(Interactable interactable, MonoBehaviour controller)
    {
        if (controller == null || interactable.onInteract == null) return false;
        int count = interactable.onInteract.GetPersistentEventCount();
        for (int i = 0; i < count; i++)
        {
            if (interactable.onInteract.GetPersistentTarget(i) == controller)
                return true;
        }
        return false;
    }

    static void DisableAll<T>() where T : Behaviour
    {
        var list = Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < list.Length; i++)
        {
            if (list[i] != null)
                list[i].enabled = false;
        }
    }

    public static Texture2D CreateBackdropTexture()
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, new Color(0.055f, 0.071f, 0.067f, 1f));
        tex.Apply();
        return tex;
    }

    public static void DrawFadeAndCaption(
        Texture2D backdropTex,
        float alpha,
        string title,
        string caption,
        ref GUIStyle titleStyle,
        ref GUIStyle captionStyle)
    {
        if (alpha <= 0.001f || backdropTex == null) return;

        GUI.depth = -1000;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), backdropTex);

        bool hasTitle = !string.IsNullOrEmpty(title);
        bool hasCaption = !string.IsNullOrEmpty(caption);
        if ((hasTitle || hasCaption) && alpha > 0.15f)
        {
            float scale = GameSettings.TextScaleMultiplier;
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true
                };
            }
            if (captionStyle == null)
            {
                captionStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Normal,
                    wordWrap = true
                };
            }

            titleStyle.fontSize = Mathf.RoundToInt(22f * scale);
            captionStyle.fontSize = Mathf.RoundToInt(17f * scale);

            Color textColor = new Color(0.941f, 0.902f, 0.824f, Mathf.Clamp01((alpha - 0.15f) / 0.65f));
            titleStyle.normal.textColor = textColor;
            captionStyle.normal.textColor = textColor;

            float width = Mathf.Min(760f, Screen.width - 80f);
            float x = (Screen.width - width) * 0.5f;
            float centerY = Screen.height * 0.5f;

            GUI.color = Color.white;
            if (hasTitle && hasCaption)
            {
                GUI.Label(new Rect(x, centerY - 56f, width, 42f), title, titleStyle);
                GUI.Label(new Rect(x, centerY - 8f, width, 72f), caption, captionStyle);
            }
            else if (hasTitle)
            {
                GUI.Label(new Rect(x, centerY - 28f, width, 56f), title, titleStyle);
            }
            else
            {
                GUI.Label(new Rect(x, centerY - 40f, width, 80f), caption, captionStyle);
            }
        }

        GUI.color = Color.white;
    }
}
