using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using SELA.UI;

namespace SELA.EditorTools
{
    public static class MainMenuSceneBuilder
    {
        public const string MainMenuScenePath = "Assets/_SELA/Scenes/MainMenu/MainMenu.unity";
        const string OfficialGameplayScenePath = "Assets/_SELA/Scenes/Gameplay/Kos_Main.unity";
        const string DefaultGameplayScenePath = "Assets/_SELA/Scenes/Test/KosV2_PlayerTest.unity";
        const string ProgressScenePath = "Assets/progress.unity";
        const string PostProcessProfilePath = "Assets/_SELA/Settings/SELA_PostProcessProfile.asset";

        static readonly Color ColPaper = Hex("#F2E7CF");
        static readonly Color ColPaperFold = Hex("#D8C8A8");
        static readonly Color ColBtnNormal = Hex("#FAF3E3");
        static readonly Color ColBtnHover = Hex("#E6D5B4");
        static readonly Color ColBtnPressed = Hex("#D4BE95");
        static readonly Color ColBtnQuit = Hex("#EFE0D6");
        static readonly Color ColInk = Hex("#2D3A34");
        static readonly Color ColMutedInk = Hex("#5A6660");
        static readonly Color ColClay = Hex("#AE7462");
        static readonly Color ColInkBlue = Hex("#596C80");
        static readonly Color ColShadow = new Color(0.176f, 0.227f, 0.204f, 0.34f);

        [MenuItem("SELA/Build Main Menu Scene")]
        public static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildBackdrop3D();
            BuildEventSystem();
            BuildMenuCanvas();

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(MainMenuScenePath));
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
            RegisterBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[SELA] MainMenu scene rebuilt in Cat Poster paper style: " + MainMenuScenePath);
        }

        static void BuildBackdrop3D()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = Hex("#242E2A");
            cam.fieldOfView = 50f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(2.95f, 1.44f, -1.02f);
            camGo.transform.rotation = Quaternion.Euler(6f, 136f, 0f);

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            urpCam.antialiasingQuality = AntialiasingQuality.High;

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProcessProfilePath);
            if (profile != null)
            {
                var volGo = new GameObject("Global Volume");
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.sharedProfile = profile;
            }

            var skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_SELA/Art/Materials/M_SELA_Sky.mat");
            if (skyMat != null)
                RenderSettings.skybox = skyMat;

            var lightGo = new GameObject("Directional Light");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1.0f, 0.89f, 0.72f);
            dirLight.intensity = 1.75f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(22f, 258f, 0f);
            RenderSettings.sun = dirLight;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.48f, 0.52f, 0.57f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.41f, 0.35f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.21f, 0.18f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.89f, 0.83f, 0.73f);
            RenderSettings.fogDensity = 0.0055f;

            var backdropRoot = new GameObject("MenuBackdrop_Kos");

            // Warm ceiling light matching Kos_Main Kamar 07
            AddPointLight(backdropRoot.transform, "RoomCeilingLight", new Vector3(4.32f, 2.55f, -1.93f), new Color(1.0f, 0.88f, 0.72f), 1.15f, 6.5f);

            // Actual Kamar 07 room shell (SM_Kamar_Kiri) at its exact Kos_Main transform
            PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Environments/Kos/SM_Kamar_Kiri.fbx", new Vector3(-0.09f, 0f, 0.58f), 0f, preservePrefabRotation: true);

            PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Furniture/SM_Meja.fbx", new Vector3(4.90f, 0f, -3.44f), 0f);
            PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Electronics/SM_Laptop.fbx", new Vector3(4.92f, 0.752f, -3.37f), 0f);
            PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Electronics/SM_Ponsel.fbx", new Vector3(4.56f, 0.752f, -3.33f), 15f);
            var deskLamp = PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Electronics/SM_Lampu_Meja.fbx", new Vector3(5.46f, 0.76f, -3.40f), -18f);
            var deskLampShade = deskLamp
                ? deskLamp.transform.TransformPoint(new Vector3(-0.0765f, 0.225f, 0f))
                : new Vector3(5.387244f, 0.985f, -3.42364f);
            AddSpotLight(backdropRoot.transform, "DeskLampLight", deskLampShade, Quaternion.Euler(90f, 0f, 0f),
                         new Color(1.0f, 0.84f, 0.62f), 0.4f, 1.8f, 78f);
            PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Furniture/SM_Papan_Bukti.fbx", new Vector3(4.91f, 1.29f, -3.72f), 0f);
            PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Furniture/SM_Kursi_Jendela.fbx", new Vector3(5.04f, 0f, -2.72f), 172f);
            PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Environments/Kos/SM_Jendela.fbx", new Vector3(5.66f, 0.97f, -1.92f), -90f);

            var curtainL = PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Decorations/SM_Tirai.fbx", new Vector3(5.64f, 0.96f, -2.48f), -90f);
            if (curtainL != null) curtainL.transform.localScale = new Vector3(0.26f, 0.90f, 1f);
            var curtainR = PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Decorations/SM_Tirai.fbx", new Vector3(5.64f, 0.96f, -1.36f), -90f);
            if (curtainR != null) { curtainR.name = "SM_Tirai_R"; curtainR.transform.localScale = new Vector3(0.26f, 0.90f, 1f); }

            PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Furniture/SM_Rak.fbx", new Vector3(3.79f, 0f, -3.69f), 0f);
            PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Documents/SM_Buku_Berdiri.fbx", new Vector3(3.67f, 0.795f, -3.65f), 0f);
            PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Documents/SM_Buku_Berdiri.fbx", new Vector3(3.87f, 0.795f, -3.65f), 0f);
            PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Documents/SM_Buku_Berdiri.fbx", new Vector3(3.69f, 0.41f, -3.65f), 0f);
            PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Documents/SM_Kalender.fbx", new Vector3(5.60f, 1.41f, -0.69f), -90f);
            PlaceFbx(backdropRoot.transform, "Assets/_SELA/Art/Props/Electronics/SM_Kipas.fbx", new Vector3(5.27f, 0f, -1.41f), -88f);

            // Clean courtyard backdrop visible through the open morning window
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_SELA/Art/Materials/M_CatPoster_RoomFinish.mat");
            var capMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_SELA/Art/Materials/Exterior/M_Ext_Terracotta.mat");
            var yardWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            yardWall.name = "MenuExterior_CourtyardWall";
            yardWall.transform.SetParent(backdropRoot.transform, false);
            yardWall.transform.position = new Vector3(11.5f, 1.0f, -2.0f);
            yardWall.transform.localScale = new Vector3(0.3f, 2.2f, 14f);
            if (wallMat != null) yardWall.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

            var yardCap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            yardCap.name = "MenuExterior_WallCap";
            yardCap.transform.SetParent(backdropRoot.transform, false);
            yardCap.transform.position = new Vector3(11.5f, 2.15f, -2.0f);
            yardCap.transform.localScale = new Vector3(0.4f, 0.14f, 14.1f);
            if (capMat != null) yardCap.GetComponent<MeshRenderer>().sharedMaterial = capMat;
        }

        static void AddPointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        static void AddSpotLight(Transform parent, string name, Vector3 pos, Quaternion rotation, Color color, float intensity, float range, float angle)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rotation);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = angle;
            l.innerSpotAngle = angle * 0.58f;
            l.shadows = LightShadows.None;
        }

        static GameObject PlaceFbx(Transform parent, string assetPath, Vector3 pos, float rotY, bool preservePrefabRotation = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (inst == null) return null;
            inst.transform.position = pos;
            if (!preservePrefabRotation)
                inst.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            return inst;
        }

        static void BuildEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        static void BuildMenuCanvas()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            var canvasGo = new GameObject("MainMenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            var controller = canvasGo.AddComponent<MainMenuController>();
            var so = new SerializedObject(controller);

            // Tilted backing paper sheet behind the main poster card (Figma v2)
            var backPaper = CreateFigmaSlicedPanel("LayeredBackingPaper", canvasGo.transform, "card_manila_9s", Color.white, true);
            var bpRt = backPaper.GetComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(0f, 0.5f);
            bpRt.anchorMax = new Vector2(0f, 0.5f);
            bpRt.pivot = new Vector2(0f, 0.5f);
            bpRt.anchoredPosition = new Vector2(54f, -4f);
            bpRt.sizeDelta = new Vector2(396f, 580f);
            bpRt.localRotation = Quaternion.Euler(0f, 0f, -1.6f);

            // Main Poster Card (Figma v2: real Figma poster_border_9s + craft_tape + craft_dogear)
            var posterCard = CreateFigmaSlicedPanel("MainMenuPosterCard", canvasGo.transform, "poster_border_9s", Color.white, true);
            var posterRt = posterCard.GetComponent<RectTransform>();
            posterRt.anchorMin = new Vector2(0f, 0.5f);
            posterRt.anchorMax = new Vector2(0f, 0.5f);
            posterRt.pivot = new Vector2(0f, 0.5f);
            posterRt.anchoredPosition = new Vector2(64f, 0f);
            posterRt.sizeDelta = new Vector2(396f, 580f);
            SelaUiTheme.AddPaperShadow(posterCard, 6f, -8f, 0.34f);
            SelaUiTheme.AddDogEar(posterCard.transform, 24f);
            SelaUiTheme.AddMaskingTape(posterCard.transform, new Vector2(0.5f, 1f), new Vector2(0f, 2f), 92f, 26f, -2f);

            var stackGo = new GameObject("MenuColumn", typeof(RectTransform));
            stackGo.transform.SetParent(posterCard.transform, false);
            var stackRt = stackGo.GetComponent<RectTransform>();
            stackRt.anchorMin = Vector2.zero;
            stackRt.anchorMax = Vector2.one;
            stackRt.offsetMin = new Vector2(34f, 28f);
            stackRt.offsetMax = new Vector2(-34f, -38f);

            var vlg = stackGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var titleText = CreateText("TitleText", stackGo.transform, "S  E  L  A", font, 46f, FontStyles.Bold, ColInk, TextAlignmentOptions.Left);
            SetHeight(titleText.gameObject, 60f);

            var rule = CreatePanel("TitleRule", stackGo.transform, ColClay, false);
            SetHeight(rule, 3f);

            AddSpacer("TitleGap", stackGo.transform, 16f);

            // Editorial Figma v2 Nav Rows (zero overlapping tags, real badge_9s pills!)
            var btnContinue = CreateEditorialNavButton("ContinueButton", stackGo.transform, "Lanjutkan", "SLOT 01", font, isFeatured: true, isMuted: false, out var continueSub);
            var btnLoad = CreateEditorialNavButton("LoadGameButton", stackGo.transform, "Muat Simpanan", "2 SLOT", font, isFeatured: false, isMuted: false, out _);
            var btnNew = CreateEditorialNavButton("NewGameButton", stackGo.transform, "Mulai Baru", null, font, isFeatured: false, isMuted: false, out _);
            var btnSettings = CreateEditorialNavButton("SettingsButton", stackGo.transform, "Pengaturan", null, font, isFeatured: false, isMuted: false, out _);
            var btnCredits = CreateEditorialNavButton("CreditsButton", stackGo.transform, "Kredit", null, font, isFeatured: false, isMuted: false, out _);
            var btnQuit = CreateEditorialNavButton("QuitGameButton", stackGo.transform, "Keluar", null, font, isFeatured: false, isMuted: true, out _);

            AddSpacer("ToastGap", stackGo.transform, 10f);
            var toast = CreateText("StatusToast", stackGo.transform, "", font, 14f, FontStyles.Bold, ColClay, TextAlignmentOptions.Left);
            SetHeight(toast.gameObject, 24f);

            // Bottom-right keyboard hints pill (Figma v2)
            var hints = CreateFigmaSlicedPanel("KeyHintsBar", canvasGo.transform, "card_white_9s", SelaUiTheme.Charcoal, false);
            var hRt = hints.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(1f, 0f);
            hRt.anchorMax = new Vector2(1f, 0f);
            hRt.pivot = new Vector2(1f, 0f);
            hRt.anchoredPosition = new Vector2(-32f, 24f);
            hRt.sizeDelta = new Vector2(246f, 38f);
            var hTxt = CreateText("HintsText", hints.transform, "[Panah] Pilih   ·   [Enter] Buka", font, 13f, FontStyles.Bold, ColBtnNormal, TextAlignmentOptions.Center);
            StretchFull(hTxt.rectTransform);

            // Sub-Panels (Cat Poster paper sheets)
            var loadPanel = BuildLoadPanel(canvasGo.transform, font,
                out var autosaveInfo, out var loadAutoBtn, out var dayStartInfo, out var loadDayBtn, out var closeLoadBtn);

            var confirmPanel = BuildConfirmNewGamePanel(canvasGo.transform, font,
                out var confirmYesBtn, out var confirmCancelBtn);

            var settingsPanel = BuildSettingsPanel(canvasGo.transform, font,
                out var masterSlider, out var masterVal,
                out var bgmSlider, out var bgmVal,
                out var sfxSlider, out var sfxVal,
                out var sensSlider, out var sensVal,
                out var fovSlider, out var fovVal,
                out var invertToggle, out var reduceToggle, out var lowAtmosToggle,
                out var textScaleBtn, out var textScaleVal,
                out var closeSettingsBtn);

            var creditsPanel = BuildCreditsPanel(canvasGo.transform, font, out var closeCreditsBtn);

            // Fullscreen Fade Overlay
            var fadeGo = CreatePanel("FadeOverlay", canvasGo.transform, new Color(0.08f, 0.11f, 0.10f, 1f), false);
            StretchFull(fadeGo.GetComponent<RectTransform>());
            var fadeGroup = fadeGo.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
            fadeGroup.interactable = false;

            so.FindProperty("gameplaySceneName").stringValue = "Kos_Main";
            so.FindProperty("newGameButton").objectReferenceValue = btnNew;
            so.FindProperty("continueButton").objectReferenceValue = btnContinue;
            so.FindProperty("continueSubtitleText").objectReferenceValue = continueSub;
            so.FindProperty("loadGameButton").objectReferenceValue = btnLoad;
            so.FindProperty("settingsButton").objectReferenceValue = btnSettings;
            so.FindProperty("creditsButton").objectReferenceValue = btnCredits;
            so.FindProperty("quitButton").objectReferenceValue = btnQuit;

            so.FindProperty("loadPanel").objectReferenceValue = loadPanel;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            so.FindProperty("creditsPanel").objectReferenceValue = creditsPanel;
            so.FindProperty("confirmNewGamePanel").objectReferenceValue = confirmPanel;
            so.FindProperty("statusToastText").objectReferenceValue = toast;

            so.FindProperty("autosaveInfoText").objectReferenceValue = autosaveInfo;
            so.FindProperty("loadAutosaveButton").objectReferenceValue = loadAutoBtn;
            so.FindProperty("dayStartInfoText").objectReferenceValue = dayStartInfo;
            so.FindProperty("loadDayStartButton").objectReferenceValue = loadDayBtn;
            so.FindProperty("closeLoadButton").objectReferenceValue = closeLoadBtn;

            so.FindProperty("confirmNewGameYesButton").objectReferenceValue = confirmYesBtn;
            so.FindProperty("confirmNewGameCancelButton").objectReferenceValue = confirmCancelBtn;

            so.FindProperty("masterVolumeSlider").objectReferenceValue = masterSlider;
            so.FindProperty("masterVolumeValue").objectReferenceValue = masterVal;
            so.FindProperty("bgmVolumeSlider").objectReferenceValue = bgmSlider;
            so.FindProperty("bgmVolumeValue").objectReferenceValue = bgmVal;
            so.FindProperty("effectsVolumeSlider").objectReferenceValue = sfxSlider;
            so.FindProperty("effectsVolumeValue").objectReferenceValue = sfxVal;
            so.FindProperty("sensitivitySlider").objectReferenceValue = sensSlider;
            so.FindProperty("sensitivityValue").objectReferenceValue = sensVal;
            so.FindProperty("fovSlider").objectReferenceValue = fovSlider;
            so.FindProperty("fovValue").objectReferenceValue = fovVal;
            so.FindProperty("invertYToggle").objectReferenceValue = invertToggle;
            so.FindProperty("reduceMotionToggle").objectReferenceValue = reduceToggle;
            so.FindProperty("lowAtmosphereToggle").objectReferenceValue = lowAtmosToggle;
            so.FindProperty("textScaleButton").objectReferenceValue = textScaleBtn;
            so.FindProperty("textScaleValue").objectReferenceValue = textScaleVal;
            so.FindProperty("closeSettingsButton").objectReferenceValue = closeSettingsBtn;

            so.FindProperty("closeCreditsButton").objectReferenceValue = closeCreditsBtn;
            so.FindProperty("fadeOverlay").objectReferenceValue = fadeGroup;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject BuildLoadPanel(
            Transform parent, TMP_FontAsset font,
            out TMP_Text autosaveInfo, out Button loadAutosaveBtn,
            out TMP_Text dayStartInfo, out Button loadDayStartBtn,
            out Button closeBtn)
        {
            var panel = CreateModalSheet("LoadGamePanel", parent, "Muat Simpanan", font, 650f, 490f, out var body);

            var h1 = CreateText("AutosaveHeading", body, "Autosave Terakhir", font, 19f, FontStyles.Bold, ColInk, TextAlignmentOptions.Left);
            SetHeight(h1.gameObject, 36f);
            autosaveInfo = CreateText("AutosaveInfo", body, "Belum ada autosave.", font, 16f, FontStyles.Normal, ColMutedInk, TextAlignmentOptions.Left);
            SetHeight(autosaveInfo.gameObject, 36f);
            loadAutosaveBtn = CreatePaperActionButton("LoadAutosaveButton", body, "Muat Autosave", font, ColBtnNormal);

            AddSpacer("LoadGap", body, 6f);

            var h2 = CreateText("DayStartHeading", body, "Awal Hari", font, 19f, FontStyles.Bold, ColInk, TextAlignmentOptions.Left);
            SetHeight(h2.gameObject, 36f);
            dayStartInfo = CreateText("DayStartInfo", body, "Belum ada simpanan awal hari.", font, 16f, FontStyles.Normal, ColMutedInk, TextAlignmentOptions.Left);
            SetHeight(dayStartInfo.gameObject, 36f);
            loadDayStartBtn = CreatePaperActionButton("LoadDayStartButton", body, "Ulangi Awal Hari (08:00)", font, ColBtnNormal);

            AddSpacer("LoadFooterGap", body, 8f);
            closeBtn = CreatePaperActionButton("CloseLoadButton", body, "Kembali", font, ColPaperFold);

            panel.SetActive(false);
            return panel;
        }

        static GameObject BuildConfirmNewGamePanel(
            Transform parent, TMP_FontAsset font,
            out Button yesBtn, out Button cancelBtn)
        {
            var panel = CreateModalSheet("ConfirmNewGamePanel", parent, "Mulai Baru?", font, 500f, 280f, out var body);

            var desc = CreateText("ConfirmDesc", body,
                "Simpanan lama akan diganti ke Hari 1 · 08:00.\nPengaturan tetap aman.",
                font, 17f, FontStyles.Normal, ColInk, TextAlignmentOptions.Left);
            SetHeight(desc.gameObject, 52f);

            AddSpacer("ConfirmGap", body, 6f);
            yesBtn = CreatePaperActionButton("ConfirmNewGameYesButton", body, "Ya, Mulai Baru", font, ColBtnQuit);
            cancelBtn = CreatePaperActionButton("ConfirmNewGameCancelButton", body, "Batal", font, ColBtnNormal);

            panel.SetActive(false);
            return panel;
        }

        static GameObject BuildSettingsPanel(
            Transform parent, TMP_FontAsset font,
            out Slider masterSlider, out TMP_Text masterVal,
            out Slider bgmSlider, out TMP_Text bgmVal,
            out Slider sfxSlider, out TMP_Text sfxVal,
            out Slider sensSlider, out TMP_Text sensVal,
            out Slider fovSlider, out TMP_Text fovVal,
            out Toggle invertToggle,
            out Toggle reduceToggle,
            out Toggle lowAtmosToggle,
            out Button textScaleBtn, out TMP_Text textScaleVal,
            out Button closeBtn)
        {
            var panel = CreateModalSheet("SettingsPanel", parent, "Pengaturan", font, 640f, 604f, out var body);

            CreateSliderRow(body, "Volume Utama", font, 0f, 1f, 0.85f, out masterSlider, out masterVal);
            CreateSliderRow(body, "Volume Musik", font, 0f, 1f, 1.00f, out bgmSlider, out bgmVal);
            CreateSliderRow(body, "Volume SFX", font, 0f, 1f, 0.90f, out sfxSlider, out sfxVal);
            CreateSliderRow(body, "Sensitivitas", font, 0.03f, 0.35f, 0.10f, out sensSlider, out sensVal);
            CreateSliderRow(body, "FOV", font, 60f, 90f, 70f, out fovSlider, out fovVal);

            invertToggle = CreateToggleRow(body, "Balik Sumbu Y", font);
            reduceToggle = CreateToggleRow(body, "Kurangi Gerak Kamera", font);
            lowAtmosToggle = CreateToggleRow(body, "Atmosfer Tenang", font);

            var row = CreateHorizontalRow("TextScaleRow", body, 36f);
            var lbl = CreateText("Label", row.transform, "Ukuran Teks", font, 17f, FontStyles.Bold, ColInk, TextAlignmentOptions.Left);
            SetFlexWidth(lbl.gameObject, 1f);
            textScaleBtn = CreateCompactPaperButton("TextScaleButton", row.transform, "100%", font, 120f, out textScaleVal);

            AddSpacer("SettingsFooterGap", body, 6f);
            closeBtn = CreatePaperActionButton("CloseSettingsButton", body, "Simpan & Kembali", font, ColInkBlue);
            var closeLbl = closeBtn.GetComponentInChildren<TMP_Text>(true);
            if (closeLbl != null) closeLbl.color = ColBtnNormal;

            panel.SetActive(false);
            return panel;
        }

        static GameObject BuildCreditsPanel(Transform parent, TMP_FontAsset font, out Button closeBtn)
        {
            var panel = CreateModalSheet("CreditsPanel", parent, "Kredit", font, 580f, 380f, out var body);

            var teamTag = CreateText("TeamTag", body, "KELOMPOK VI — GRAFIKA KOMPUTER", font, 13f, FontStyles.Bold, ColClay, TextAlignmentOptions.Left);
            SetHeight(teamTag.gameObject, 24f);

            AddCreditRow(body, font, "Steven Bong", "Gameplay & Sistem");
            AddCreditRow(body, font, "Luhur Pangaribowo H.", "Narasi & UI");
            AddCreditRow(body, font, "Naila Rifda Rahmah", "3D & Audio");

            AddSpacer("CreditsFooterGap", body, 16f);
            closeBtn = CreatePaperActionButton("CloseCreditsButton", body, "Kembali", font, ColBtnNormal);

            panel.SetActive(false);
            return panel;
        }

        static void AddCreditRow(Transform parent, TMP_FontAsset font, string memberName, string role)
        {
            var row = CreateHorizontalRow("Credit_" + memberName, parent, 36f);
            var nameTxt = CreateText("Name", row.transform, memberName, font, 17f, FontStyles.Bold, ColInk, TextAlignmentOptions.Left);
            SetFlexWidth(nameTxt.gameObject, 1f);
            var roleTxt = CreateText("Role", row.transform, role, font, 15f, FontStyles.Normal, ColMutedInk, TextAlignmentOptions.Right);
            SetFlexWidth(roleTxt.gameObject, 0.85f);
        }

        static GameObject CreatePaperCard(string name, Transform parent, Color fill, float height, bool withDogEar)
        {
            var go = CreatePanel(name, parent, fill, true);
            SetHeight(go, height);

            var outline = go.AddComponent<Outline>();
            outline.effectColor = ColInk;
            outline.effectDistance = new Vector2(2f, -2f);

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = ColShadow;
            shadow.effectDistance = new Vector2(6f, -6f);

            if (withDogEar)
                AddDogEar(go.transform, 24f);

            return go;
        }

        static GameObject CreateFigmaSlicedPanel(string name, Transform parent, string spriteName, Color tint, bool raycastTarget)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.raycastTarget = raycastTarget;
            SelaUiTheme.ApplyFigmaSliced(img, spriteName, tint);
            return go;
        }

        static Button CreateEditorialNavButton(
            string name, Transform parent, string label, string rightTag,
            TMP_FontAsset font, bool isFeatured, bool isMuted, out TMP_Text rightTagComp)
        {
            var go = CreateFigmaSlicedPanel(
                name, parent,
                isFeatured ? "card_focus_9s" : "card_white_9s",
                isFeatured ? SelaUiTheme.AmberSoft : new Color(0.96f, 0.92f, 0.84f, 0.01f),
                true);
            SetHeight(go, isFeatured ? 52f : 44f);

            var img = go.GetComponent<Image>();
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = isFeatured
                ? MakeColorBlock(Color.white, new Color(0.97f, 0.95f, 0.90f, 1f), new Color(0.90f, 0.87f, 0.80f, 1f))
                : MakeColorBlock(new Color(0.95f, 0.91f, 0.80f, 0.01f), SelaUiTheme.AmberSoft, ColPaperFold);

            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 6, 6);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            if (isFeatured)
            {
                var bar = CreateFigmaSlicedPanel("AccentBar", go.transform, "pill_9s", ColClay, false);
                var barLe = bar.AddComponent<LayoutElement>();
                barLe.minWidth = 4f; barLe.preferredWidth = 4f;
                barLe.minHeight = 22f; barLe.preferredHeight = 22f;
            }

            var mainTxt = CreateText("Label", go.transform, label, font, isFeatured ? 20f : 18f, FontStyles.Bold, isMuted ? ColMutedInk : ColInk, TextAlignmentOptions.Left);
            mainTxt.textWrappingMode = TextWrappingModes.NoWrap;
            var mainLe = mainTxt.gameObject.AddComponent<LayoutElement>();
            mainLe.flexibleWidth = 1f;

            rightTagComp = null;
            if (rightTag != null)
            {
                var pill = CreateFigmaSlicedPanel("SaveBadge", go.transform, "badge_9s", isFeatured ? SelaUiTheme.AmberSoft : SelaUiTheme.PaperCream, false);
                var pillLe = pill.AddComponent<LayoutElement>();
                pillLe.minHeight = 26f;
                pillLe.preferredHeight = 26f;
                var pHlg = pill.AddComponent<HorizontalLayoutGroup>();
                pHlg.padding = new RectOffset(10, 10, 3, 3);
                pHlg.childAlignment = TextAnchor.MiddleCenter;
                pHlg.childControlWidth = true;
                pHlg.childControlHeight = true;

                rightTagComp = CreateText("SaveTag", pill.transform, rightTag, font, 11.5f, FontStyles.Bold, isFeatured ? ColInk : ColMutedInk, TextAlignmentOptions.Center);
                rightTagComp.textWrappingMode = TextWrappingModes.NoWrap;
            }

            return btn;
        }

        static void AddDogEar(Transform parent, float size)
        {
            SelaUiTheme.AddDogEar(parent, size);
        }

        static GameObject CreateModalSheet(string name, Transform parent, string heading, TMP_FontAsset font, float width, float height, out Transform bodyTransform)
        {
            var overlay = CreatePanel(name, parent, SelaUiTheme.BackdropDark, true);
            StretchFull(overlay.GetComponent<RectTransform>());

            var card = CreateFigmaSlicedPanel("Sheet", overlay.transform, "poster_border_9s", Color.white, true);
            var cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(width, height);
            SelaUiTheme.AddPaperShadow(card, 6f, -8f, 0.38f);
            SelaUiTheme.AddDogEar(card.transform, 24f);

            var bodyGo = new GameObject("Body", typeof(RectTransform));
            bodyGo.transform.SetParent(card.transform, false);
            var bodyRt = bodyGo.GetComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(32f, 24f);
            bodyRt.offsetMax = new Vector2(-32f, -26f);

            var vlg = bodyGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var title = CreateText("Heading", bodyGo.transform, heading, font, 28f, FontStyles.Bold, ColInk, TextAlignmentOptions.Left);
            SetHeight(title.gameObject, 42f);

            var div = CreatePanel("Divider", bodyGo.transform, new Color(0.74f, 0.70f, 0.61f, 0.75f), false);
            SetHeight(div, 1.5f);

            bodyTransform = bodyGo.transform;
            return overlay;
        }

        static Button CreatePaperActionButton(string name, Transform parent, string label, TMP_FontAsset font, Color normalColor)
        {
            string spr = normalColor == ColInkBlue ? "btn_primary_9s"
                : normalColor == ColClay ? "btn_warm_9s"
                : normalColor == ColPaperFold ? "btn_subtle_9s"
                : "btn_secondary_9s";

            var go = CreateFigmaSlicedPanel(name, parent, spr, Color.white, true);
            SetHeight(go, 44f);

            var img = go.GetComponent<Image>();
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = MakeColorBlock(Color.white, new Color(0.94f, 0.92f, 0.89f, 1f), new Color(0.85f, 0.83f, 0.79f, 1f));

            Color textCol = (normalColor == ColInkBlue || normalColor == ColClay) ? ColBtnNormal : ColInk;
            var txt = CreateText("Label", go.transform, label, font, 16f, FontStyles.Bold, textCol, TextAlignmentOptions.Center);
            StretchFull(txt.rectTransform);
            return btn;
        }

        static Button CreateCompactPaperButton(string name, Transform parent, string label, TMP_FontAsset font, float width, out TMP_Text textComp)
        {
            var go = CreateFigmaSlicedPanel(name, parent, "btn_primary_9s", Color.white, true);
            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;
            le.preferredHeight = 36f;

            var img = go.GetComponent<Image>();
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = MakeColorBlock(Color.white, new Color(0.92f, 0.92f, 0.94f, 1f), new Color(0.82f, 0.84f, 0.88f, 1f));

            textComp = CreateText("Label", go.transform, label, font, 15f, FontStyles.Bold, ColBtnNormal, TextAlignmentOptions.Center);
            StretchFull(textComp.rectTransform);
            return btn;
        }

        static void CreateSliderRow(
            Transform parent, string labelText, TMP_FontAsset font,
            float min, float max, float initial,
            out Slider slider, out TMP_Text valueText)
        {
            var row = CreateHorizontalRow(labelText.Replace(" ", "") + "Row", parent, 36f);

            var lbl = CreateText("Label", row.transform, labelText, font, 16f, FontStyles.Bold, ColInk, TextAlignmentOptions.Left);
            var lblLe = lbl.gameObject.AddComponent<LayoutElement>();
            lblLe.preferredWidth = 176f;

            var sliderGo = new GameObject("Slider", typeof(RectTransform));
            sliderGo.transform.SetParent(row.transform, false);
            var sliderLe = sliderGo.AddComponent<LayoutElement>();
            sliderLe.flexibleWidth = 1f;
            sliderLe.preferredHeight = 22f;

            var bg = CreateFigmaSlicedPanel("Background", sliderGo.transform, "pill_9s", SelaUiTheme.PaperFold, false);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.34f);
            bgRt.anchorMax = new Vector2(1f, 0.66f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            var faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.34f);
            faRt.anchorMax = new Vector2(1f, 0.66f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            var fill = CreateFigmaSlicedPanel("Fill", fillArea.transform, "pill_9s", ColInkBlue, false);
            StretchFull(fill.GetComponent<RectTransform>());

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            StretchFull(handleArea.GetComponent<RectTransform>());

            var handle = CreateFigmaSlicedPanel("Handle", handleArea.transform, "badge_9s", ColInk, true);
            var handleRt = handle.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(16f, 20f);

            slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handleRt;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = initial;

            valueText = CreateText("Value", row.transform, "", font, 15f, FontStyles.Normal, ColInk, TextAlignmentOptions.Right);
            var valLe = valueText.gameObject.AddComponent<LayoutElement>();
            valLe.preferredWidth = 68f;
        }

        static Toggle CreateToggleRow(Transform parent, string labelText, TMP_FontAsset font)
        {
            var row = CreateHorizontalRow(labelText.Replace(" ", "") + "Row", parent, 36f);

            var lbl = CreateText("Label", row.transform, labelText, font, 16f, FontStyles.Normal, ColInk, TextAlignmentOptions.Left);
            SetFlexWidth(lbl.gameObject, 1f);

            // Figma v2 rounded pill switch driven cleanly by SelaPillSwitch (no overlapping Mati/Aktif text!)
            var toggleGo = new GameObject("Toggle", typeof(RectTransform));
            toggleGo.transform.SetParent(row.transform, false);
            var tLe = toggleGo.AddComponent<LayoutElement>();
            tLe.preferredWidth = 74f;
            tLe.preferredHeight = 28f;

            var bg = CreateFigmaSlicedPanel("Background", toggleGo.transform, "pill_9s", SelaUiTheme.PaperFold, true);
            StretchFull(bg.GetComponent<RectTransform>());
            var stateTxt = CreateText("StateLabel", bg.transform, "Mati", font, 12f, FontStyles.Bold, ColMutedInk, TextAlignmentOptions.Center);
            StretchFull(stateTxt.rectTransform);

            var toggle = toggleGo.AddComponent<Toggle>();
            toggle.targetGraphic = bg.GetComponent<Image>();
            toggle.graphic = null;
            toggle.isOn = false;

            var pillSwitch = toggleGo.AddComponent<SelaPillSwitch>();
            pillSwitch.Configure(bg.GetComponent<Image>(), stateTxt);
            return toggle;
        }

        static GameObject CreateHorizontalRow(string name, Transform parent, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SetHeight(go, height);

            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            return go;
        }

        static GameObject CreatePanel(string name, Transform parent, Color color, bool raycastTarget)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycastTarget;
            return go;
        }

        static TMP_Text CreateText(string name, Transform parent, string text, TMP_FontAsset font, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        static void AddSpacer(string name, Transform parent, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SetHeight(go, height);
        }

        static void SetHeight(GameObject go, float height)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
        }

        static void SetFlexWidth(GameObject go, float flex)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.flexibleWidth = flex;
        }

        static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static ColorBlock MakeColorBlock(Color normal, Color highlighted, Color pressed)
        {
            var cb = ColorBlock.defaultColorBlock;
            cb.normalColor = normal;
            cb.highlightedColor = highlighted;
            cb.selectedColor = highlighted;
            cb.pressedColor = pressed;
            cb.disabledColor = new Color(normal.r * 0.88f, normal.g * 0.88f, normal.b * 0.88f, 0.55f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.1f;
            return cb;
        }

        static void RegisterBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            AddSceneIfExists(list, MainMenuScenePath);
            AddSceneIfExists(list, OfficialGameplayScenePath);
            AddSceneIfExists(list, DefaultGameplayScenePath);
            AddSceneIfExists(list, ProgressScenePath);
            EditorBuildSettings.scenes = list.ToArray();
        }

        static void AddSceneIfExists(List<EditorBuildSettingsScene> list, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                list.Add(new EditorBuildSettingsScene(path, true));
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
