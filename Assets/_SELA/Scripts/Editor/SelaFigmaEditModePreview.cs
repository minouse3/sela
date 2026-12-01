#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using SELA.UI.Toolkit;

namespace SELA.EditorTools
{
    /// <summary>
    /// Renders a clean, mockup-stripped preview of the active Figma UI Toolkit screen
    /// directly inside Unity Editor's Game View during Edit Mode for MainMenu, Kos_Main,
    /// and Retakan 1-3 — with zero runtime overhead and zero mutation of scene assets.
    /// </summary>
    [InitializeOnLoad]
    static class SelaFigmaEditModePreview
    {
        const string GlobalUssPath = "Assets/_SELA/UI/SELA_ToolkitGlobal.uss";
        const string MainMenuUxmlPath = "Assets/Figma/SELA---UI-Design-System---Game-Screens--Cat-Poster-Kos/01---Main-Menu---Ada-Simpanan--1280-720.uxml";
        const string FreeRoamHudUxmlPath = "Assets/Figma/SELA---UI-Design-System---Game-Screens--Cat-Poster-Kos/06---Gameplay-HUD---Free-Roam--1280-720.uxml";
        const string RiftHudUxmlPath = "Assets/Figma/SELA---UI-Design-System---Game-Screens--Cat-Poster-Kos/07---Gameplay-HUD---Retakan-1-3--1280-720.uxml";
        const string PreviewTagName = "SELA_EditModePreviewRoot";

        static double nextCheckTime;

        static SelaFigmaEditModePreview()
        {
            EditorSceneManager.sceneOpened += (_, __) => { nextCheckTime = 0; };
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode) nextCheckTime = 0;
            };
            AssemblyReloadEvents.afterAssemblyReload += () => { nextCheckTime = 0; };
            EditorApplication.update += TickEditModePreview;
        }

        static void TickEditModePreview()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.timeSinceStartup < nextCheckTime) return;
            nextCheckTime = EditorApplication.timeSinceStartup + 0.35;

            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return;

            var doc = Object.FindFirstObjectByType<UIDocument>();
            if (doc == null || doc.rootVisualElement == null) return;
            if (doc.rootVisualElement.Q(PreviewTagName) != null) return;

            ApplyPreview(scene, doc);
        }

        static void ApplyPreview(Scene scene, UIDocument doc)
        {
            var globalUss = AssetDatabase.LoadAssetAtPath<StyleSheet>(GlobalUssPath);
            var root = doc.rootVisualElement;

            var mainMenuCtrl = doc.GetComponent<SelaMainMenuToolkitController>();
            if (mainMenuCtrl != null)
            {
                var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(MainMenuUxmlPath);
                if (uxml == null) return;

                root.Clear();
                if (globalUss != null && !root.styleSheets.Contains(globalUss))
                    root.styleSheets.Add(globalUss);

                var host = new VisualElement { name = PreviewTagName };
                host.style.position = Position.Absolute;
                host.style.left = 0; host.style.top = 0; host.style.right = 0; host.style.bottom = 0;
                root.Add(host);

                var screen = SelaFigmaUiRuntime.InstantiateScreen(uxml, host, stripMockupRoom: true, keepDimOverlay: false);
                var rail = screen.Q(className: "leftnavrail-vars");
                if (rail != null) SelaFigmaUiRuntime.ApplyGap(rail, 6f, isRow: false);
                var rightCol = screen.Q(className: "savepreviewcard-vars")?.parent;
                if (rightCol != null) SelaFigmaUiRuntime.ApplyGap(rightCol, 14f, isRow: false);
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                return;
            }

            var gameplayCtrl = doc.GetComponent<SelaGameplayToolkitController>();
            if (gameplayCtrl != null)
            {
                bool isRift = scene.name.Contains("Retakan");
                var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(isRift ? RiftHudUxmlPath : FreeRoamHudUxmlPath);
                if (uxml == null) return;

                root.Clear();
                if (globalUss != null && !root.styleSheets.Contains(globalUss))
                    root.styleSheets.Add(globalUss);

                var host = new VisualElement { name = PreviewTagName };
                host.style.position = Position.Absolute;
                host.style.left = 0; host.style.top = 0; host.style.right = 0; host.style.bottom = 0;
                root.Add(host);

                var screen = SelaFigmaUiRuntime.InstantiateScreen(uxml, host, stripMockupRoom: true, keepDimOverlay: false);

                var statSlip = screen.Q(className: isRift ? "statslip-vars-2" : "statslip-vars");
                if (statSlip != null)
                {
                    SelaFigmaUiRuntime.ApplyGap(statSlip, 6f, isRow: false);
                    statSlip.style.left = StyleKeyword.Auto;
                    statSlip.style.right = 24;
                    statSlip.style.width = StyleKeyword.Auto;
                }
                foreach (var cls in new[] { "sela-statmeter-tenaga", "sela-statmeter-tekanan" })
                {
                    var meter = screen.Q(className: cls);
                    var nameLbl = meter?.Q<Label>("text-0");
                    if (nameLbl != null)
                    {
                        nameLbl.style.width = StyleKeyword.Auto;
                        nameLbl.style.minWidth = 76;
                        nameLbl.style.whiteSpace = WhiteSpace.NoWrap;
                    }
                }

                var thoughtBar = screen.Q(className: isRift ? "riftline-vars" : "thoughtbar-vars");
                if (thoughtBar != null) thoughtBar.style.display = DisplayStyle.None;

                var prompt = screen.Q(className: isRift ? "interactprompt-vars-2" : "interactprompt-vars")
                             ?? screen.Q(className: "interactprompt-vars");
                if (prompt != null) prompt.style.display = DisplayStyle.None;
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            }
        }
    }
}
#endif
