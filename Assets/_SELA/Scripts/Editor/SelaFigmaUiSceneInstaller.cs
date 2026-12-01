using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Audio;
using UnityEngine.UIElements;
using SELA.UI;
using SELA.UI.Toolkit;

namespace SELA.Editor
{
    public static class SelaFigmaUiSceneInstaller
    {
        public const string FigmaRoot = "Assets/Figma/SELA---UI-Design-System---Game-Screens--Cat-Poster-Kos/";
        public const string PanelSettingsPath = "Assets/_SELA/UI/SELA_PanelSettings.asset";
        public const string GlobalStylePath = "Assets/_SELA/UI/SELA_ToolkitGlobal.uss";
        public const string MainMenuScenePath = "Assets/_SELA/Scenes/MainMenu/MainMenu.unity";

        static readonly string[] GameplayScenePaths =
        {
            "Assets/_SELA/Scenes/Gameplay/Kos_Main.unity",
            "Assets/_SELA/Scenes/Gameplay/Kos_RetakanSatu.unity",
            "Assets/_SELA/Scenes/Gameplay/Kos_RetakanDua.unity",
            "Assets/_SELA/Scenes/Gameplay/Kos_RetakanTiga.unity"
        };

        public static PanelSettings EnsurePanelSettings()
        {
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (ps == null)
            {
                ps = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(ps, PanelSettingsPath);
            }

            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1280, 720);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            ps.sortingOrder = 100;

            if (ps.themeStyleSheet == null)
            {
                var customTheme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/_SELA/UI/SELA_RuntimeTheme.tss");
                if (customTheme != null)
                {
                    ps.themeStyleSheet = customTheme;
                }
                else
                {
                    string[] guids = AssetDatabase.FindAssets("t:ThemeStyleSheet UnityDefaultRuntimeTheme");
                    if (guids.Length == 0)
                        guids = AssetDatabase.FindAssets("t:ThemeStyleSheet");
                    if (guids.Length > 0)
                    {
                        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                        ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(path);
                    }
                }
            }

            EditorUtility.SetDirty(ps);
            AssetDatabase.SaveAssets();
            return ps;
        }

        public static VisualTreeAsset LoadFigma(string fileName)
        {
            var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(FigmaRoot + fileName);
            if (asset == null)
                Debug.LogWarning($"[SelaFigmaUiSceneInstaller] Missing Figma UXML: {FigmaRoot + fileName}");
            return asset;
        }

        [MenuItem("SELA/UI Toolkit/Install All Scenes (Figma v3)")]
        public static void InstallAllScenes()
        {
            InstallMainMenu();
            for (int i = 0; i < GameplayScenePaths.Length; i++)
                InstallGameplayScene(GameplayScenePaths[i]);
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            Debug.Log("[SelaFigmaUiSceneInstaller] Installed Figma v3 UI Toolkit across ALL 5 scenes!");
        }

        [MenuItem("SELA/UI Toolkit/Install Main Menu (Figma v3)")]
        public static void InstallMainMenu()
        {
            EnsurePanelSettings();
            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            var globalUss = AssetDatabase.LoadAssetAtPath<StyleSheet>(GlobalStylePath);

            AudioMixer mixer = null;
            AudioSource audioSrc = null;
            AudioClip clickClip = null;

            var legacyMenu = Object.FindFirstObjectByType<MainMenuController>(FindObjectsInactive.Include);
            if (legacyMenu != null)
            {
                var so = new SerializedObject(legacyMenu);
                mixer = so.FindProperty("mainMixer")?.objectReferenceValue as AudioMixer;
                audioSrc = so.FindProperty("uiAudioSource")?.objectReferenceValue as AudioSource;
                clickClip = so.FindProperty("clickClip")?.objectReferenceValue as AudioClip;

                var canvas = legacyMenu.GetComponentInParent<Canvas>();
                if (canvas != null) canvas.gameObject.SetActive(false);
                else legacyMenu.gameObject.SetActive(false);
            }

            if (mixer == null) mixer = FindDefaultMixer();

            var existing = Object.FindFirstObjectByType<SelaMainMenuToolkitController>(FindObjectsInactive.Include);
            GameObject go = existing != null ? existing.gameObject : new GameObject("SELA_MainMenu_FigmaUI");
            go.SetActive(true);

            var doc = go.GetComponent<UIDocument>() ?? go.AddComponent<UIDocument>();
            doc.panelSettings = ps;
            doc.sortingOrder = 100;
            doc.visualTreeAsset = LoadFigma("01---Main-Menu---Ada-Simpanan--1280-720.uxml");

            var ctrl = go.GetComponent<SelaMainMenuToolkitController>() ?? go.AddComponent<SelaMainMenuToolkitController>();
            var ctrlSo = new SerializedObject(ctrl);
            ctrlSo.FindProperty("gameplaySceneName").stringValue = "Kos_Main";
            ctrlSo.FindProperty("mainMixer").objectReferenceValue = mixer;
            ctrlSo.FindProperty("uiAudioSource").objectReferenceValue = audioSrc;
            ctrlSo.FindProperty("clickClip").objectReferenceValue = clickClip;
            ctrlSo.FindProperty("mainMenuWithSaveUxml").objectReferenceValue = LoadFigma("01---Main-Menu---Ada-Simpanan--1280-720.uxml");
            ctrlSo.FindProperty("mainMenuNoSaveUxml").objectReferenceValue = LoadFigma("01B---Main-Menu---Tanpa-Simpanan--1280-720.uxml");
            ctrlSo.FindProperty("loadSaveUxml").objectReferenceValue = LoadFigma("02---Muat-Simpanan--1280-720.uxml");
            ctrlSo.FindProperty("confirmSlotUxml").objectReferenceValue = LoadFigma("02C---Modal-Konfirmasi-Slot--1280-720.uxml");
            ctrlSo.FindProperty("contentNoticeUxml").objectReferenceValue = LoadFigma("03---Informasi-Konten---Aksesibilitas-Awal--1280-720.uxml");
            ctrlSo.FindProperty("settingsUxml").objectReferenceValue = LoadFigma("04---Pengaturan--1280-720.uxml");
            ctrlSo.FindProperty("creditsUxml").objectReferenceValue = LoadFigma("04B---Kredit--1280-720.uxml");
            ctrlSo.FindProperty("globalStyleSheet").objectReferenceValue = globalUss;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[SelaFigmaUiSceneInstaller] Installed Figma v3 UI Toolkit Main Menu.");
        }

        public static void InstallGameplayScene(string scenePath)
        {
            EnsurePanelSettings();
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            var globalUss = AssetDatabase.LoadAssetAtPath<StyleSheet>(GlobalStylePath);

            AudioMixer mixer = null;
            AudioSource audioSrc = null;
            AudioClip clickClip = null;

            var legacyPause = Object.FindFirstObjectByType<PauseMenuController>(FindObjectsInactive.Include);
            if (legacyPause != null)
            {
                var pSo = new SerializedObject(legacyPause);
                mixer = pSo.FindProperty("mainMixer")?.objectReferenceValue as AudioMixer;
                audioSrc = pSo.FindProperty("uiAudioSource")?.objectReferenceValue as AudioSource;
                clickClip = pSo.FindProperty("clickClip")?.objectReferenceValue as AudioClip;
            }
            if (mixer == null) mixer = FindDefaultMixer();

            var existing = Object.FindFirstObjectByType<SelaGameplayToolkitController>(FindObjectsInactive.Include);
            GameObject go = existing != null ? existing.gameObject : new GameObject("SELA_Gameplay_FigmaUI");
            go.SetActive(true);

            var doc = go.GetComponent<UIDocument>() ?? go.AddComponent<UIDocument>();
            doc.panelSettings = ps;
            doc.sortingOrder = 100;
            doc.visualTreeAsset = null;

            var ctrl = go.GetComponent<SelaGameplayToolkitController>() ?? go.AddComponent<SelaGameplayToolkitController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("mainMixer").objectReferenceValue = mixer;
            so.FindProperty("uiAudioSource").objectReferenceValue = audioSrc;
            so.FindProperty("clickClip").objectReferenceValue = clickClip;
            so.FindProperty("globalStyleSheet").objectReferenceValue = globalUss;

            // HUD, Pause, Log, Save/Load, Settings
            so.FindProperty("hudFreeRoamUxml").objectReferenceValue = LoadFigma("06---Gameplay-HUD---Free-Roam--1280-720.uxml");
            so.FindProperty("hudRiftUxml").objectReferenceValue = LoadFigma("07---Gameplay-HUD---Retakan-1-3--1280-720.uxml");
            so.FindProperty("pauseUxml").objectReferenceValue = LoadFigma("05---Jeda--Pause---1280-720.uxml");
            so.FindProperty("pauseLogUxml").objectReferenceValue = LoadFigma("05B---Log-Dialog--1280-720.uxml");
            so.FindProperty("logEntryItemUxml").objectReferenceValue = LoadFigma("SELA---Item---LogEntry.uxml");
            so.FindProperty("saveManualUxml").objectReferenceValue = LoadFigma("02B---Simpan-Permainan--1280-720.uxml");
            so.FindProperty("loadManualUxml").objectReferenceValue = LoadFigma("02---Muat-Simpanan--1280-720.uxml");
            so.FindProperty("confirmSlotUxml").objectReferenceValue = LoadFigma("02C---Modal-Konfirmasi-Slot--1280-720.uxml");
            so.FindProperty("settingsUxml").objectReferenceValue = LoadFigma("04---Pengaturan--1280-720.uxml");
            so.FindProperty("creditsUxml").objectReferenceValue = LoadFigma("04B---Kredit--1280-720.uxml");

            // Sleep, Confirm, Jeda 6/6, Dialog 3D
            so.FindProperty("sleepUxml").objectReferenceValue = LoadFigma("08---Menu-Tidur---Istirahat--1280-720.uxml");
            so.FindProperty("sleepTransitionUxml").objectReferenceValue = LoadFigma("08B---Transisi-Tidur---Bangun--1280-720.uxml");
            so.FindProperty("confirmActivityUxml").objectReferenceValue = LoadFigma("09---Konfirmasi-Aktivitas--1280-720.uxml");
            so.FindProperty("jedaUxml").objectReferenceValue = LoadFigma("09B---Jeda-Singkat-6-6--1280-720.uxml");
            so.FindProperty("dialogDitaUxml").objectReferenceValue = LoadFigma("10---Dialog-3D---Dita--Kamar-06---1280-720.uxml");
            so.FindProperty("dialogueChoiceItemUxml").objectReferenceValue = LoadFigma("SELA---Item---DialogueChoice.uxml");

            // Room Stations
            so.FindProperty("boardUxml").objectReferenceValue = LoadFigma("11---Papan-Bukti---Papan-Gabus-Kamar-07--1280-720.uxml");
            so.FindProperty("calendarUxml").objectReferenceValue = LoadFigma("12---Kalender-Dinding---7-Hari-Kamar-07--1280-720.uxml");
            so.FindProperty("notesUxml").objectReferenceValue = LoadFigma("13---Catatan-Raka--Tab----Buku-Tulis-2-Halaman--1280-720.uxml");
            so.FindProperty("offerFolderUxml").objectReferenceValue = LoadFigma("14---Map-Tawaran---Map-Manila---Sobekan-Tiket-Bus--1280-720.uxml");

            // Phone & Laptop OS
            so.FindProperty("phoneHomeUxml").objectReferenceValue = LoadFigma("15A---Ponsel---Beranda--1280-720.uxml");
            so.FindProperty("phoneInboxUxml").objectReferenceValue = LoadFigma("15B---Ponsel---Kotak-Masuk--1280-720.uxml");
            so.FindProperty("phoneChatUxml").objectReferenceValue = LoadFigma("15C---Ponsel---Ruang-Chat--1280-720.uxml");
            so.FindProperty("laptopHomeUxml").objectReferenceValue = LoadFigma("16---Laptop---Desktop-Home.uxml");
            so.FindProperty("laptopJobsUxml").objectReferenceValue = LoadFigma("17---Laptop---KerjaLokal-id---Verifikasi-4-Aspek.uxml");
            so.FindProperty("laptopCvUxml").objectReferenceValue = LoadFigma("18A---Laptop---CV-Builder--1280-720.uxml");
            so.FindProperty("laptopEmailUxml").objectReferenceValue = LoadFigma("18B---Laptop---Email-Kerja--1280-720.uxml");
            so.FindProperty("workEmailItemUxml").objectReferenceValue = LoadFigma("SELA---Item---WorkEmail.uxml");
            so.FindProperty("laptopInterviewUxml").objectReferenceValue = LoadFigma("19---Laptop---Wawancara-Video-Call--Nara.uxml");

            // Ending Flow
            so.FindProperty("decisionUxml").objectReferenceValue = LoadFigma("20---Keputusan-Akhir--1280-720.uxml");
            so.FindProperty("riskModalUxml").objectReferenceValue = LoadFigma("20B---Modal-Risiko-Akses-Prima--1280-720.uxml");
            so.FindProperty("epilogueUxml").objectReferenceValue = LoadFigma("21---Epilog---Hari-8--Surat-Pagi.uxml");
            so.FindProperty("reflectionUxml").objectReferenceValue = LoadFigma("22---Refleksi---Penutup.uxml");

            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[SelaFigmaUiSceneInstaller] Installed Figma v3 UI Toolkit in {scenePath}.");
        }

        static AudioMixer FindDefaultMixer()
        {
            string[] mGuids = AssetDatabase.FindAssets("t:AudioMixer");
            if (mGuids.Length > 0)
                return AssetDatabase.LoadAssetAtPath<AudioMixer>(AssetDatabase.GUIDToAssetPath(mGuids[0]));
            return null;
        }
    }
}
