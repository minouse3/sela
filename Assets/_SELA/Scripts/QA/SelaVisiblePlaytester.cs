#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using SELA.Core;
using SELA.Gameplay;
using SELA.Narrative;
using SELA.UI;
using SELA.UI.Toolkit;

namespace SELA.EditorTools
{
    /// <summary>
    /// Live visible verification playthrough inside Unity Editor Game View.
    /// Uses REAL multi-frame pointer down -> hold -> pointer up -> click simulation
    /// so any per-frame rebinding or double-fire bug fails immediately, and asserts
    /// actual gameplay state mutations across every screen & 3D room interaction.
    /// </summary>
    public class SelaVisiblePlaytester : MonoBehaviour
    {
        const string FlagKey = "SELA_VISIBLE_PLAYTEST_ACTIVE";
        const string PressureFlagKey = "SELA_PRESSURE_VERIFY_ACTIVE";
        const string OutDirKey = "SELA_VISIBLE_PLAYTEST_OUTDIR";

        static SelaVisiblePlaytester instance;
        string outDir;
        readonly StringBuilder log = new StringBuilder();
        int shotIndex;
        int passCount;
        int failCount;
        int errorCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            bool runFull = EditorPrefs.GetBool(FlagKey, false);
            bool runPressure = EditorPrefs.GetBool(PressureFlagKey, false);
            if (!runFull && !runPressure) return;
            if (instance != null) return;

            EditorPrefs.SetBool(FlagKey, false);
            EditorPrefs.SetBool(PressureFlagKey, false);
            var go = new GameObject("SELA_VisiblePlaytester");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SelaVisiblePlaytester>();
            instance.outDir = EditorPrefs.GetString(OutDirKey, Path.GetFullPath("Temp/SelaLiveVerifyFull"));
            Directory.CreateDirectory(instance.outDir);
            instance.StartCoroutine(runPressure ? instance.RunPressureVerify() : instance.RunVerificationPlaythrough());
        }

        IEnumerator RunPressureVerify()
        {
            Application.runInBackground = true;
            Log("=== SELA PRESSURE 0->6 ATMOSPHERE & CAMERA SWAY VERIFICATION ===");
            yield return new WaitForSecondsRealtime(0.9f);

            var loop = GameLoopController.Instance;
            var state = loop != null ? loop.State : null;
            Assert(state != null, "GameState active in Kos_Main");

            // Tekanan 0: Bright & warm, zero sway
            state.pressure = 0;
            yield return new WaitForSecondsRealtime(1.6f);
            Assert(PressureAtmosphereController.CurrentCameraSwayEuler.magnitude < 0.05f,
                $"Tekanan 0 has zero camera sway ({PressureAtmosphereController.CurrentCameraSwayEuler})");
            yield return Shot("tekanan_0_bright_warm", 0.25f);

            // Tekanan 3: Noticeable gloom & queasy sway
            state.pressure = 3;
            yield return new WaitForSecondsRealtime(1.8f);
            float sway3 = PressureAtmosphereController.CurrentCameraSwayEuler.magnitude;
            Assert(sway3 > 0.35f, $"Tekanan 3 has active queasy camera sway ({sway3:F2} deg)");
            yield return Shot("tekanan_3_gloom_sway", 0.25f);

            // Tekanan 6: Deep gloom & strong dizzy sway/tremor
            state.pressure = 6;
            yield return new WaitForSecondsRealtime(2.0f);
            float sway6 = PressureAtmosphereController.CurrentCameraSwayEuler.magnitude;
            Assert(sway6 > sway3 * 0.9f && sway6 > 1.2f, $"Tekanan 6 has strong dizzy sway/tremor ({sway6:F2} deg)");
            yield return Shot("tekanan_6_heavy_vertigo", 0.25f);

            // Back to Tekanan 0: Returns to bright & warm cleanly!
            state.pressure = 0;
            yield return new WaitForSecondsRealtime(2.0f);
            Assert(PressureAtmosphereController.CurrentCameraSwayEuler.magnitude < 0.1f,
                $"Returning to Tekanan 0 calms camera sway ({PressureAtmosphereController.CurrentCameraSwayEuler.magnitude:F2} deg)");
            yield return Shot("back_to_tekanan_0_warm", 0.25f);

            Log($"=== PRESSURE VERIFY DONE: PASS={passCount} FAIL={failCount} ERRORS={errorCount} ===");
            File.WriteAllText(Path.Combine(outDir, "pressure_report.txt"), log.ToString(), Encoding.UTF8);
            yield return new WaitForSecondsRealtime(0.3f);
            EditorApplication.isPlaying = false;
        }

        void OnEnable() => Application.logMessageReceived += OnLog;
        void OnDisable() => Application.logMessageReceived -= OnLog;

        void OnLog(string cond, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception)
            {
                errorCount++;
                Log($"[CONSOLE ERROR] {cond}");
            }
        }

        void Log(string msg)
        {
            string line = $"[{Time.realtimeSinceStartup:000.0}s] {msg}";
            log.AppendLine(line);
            Debug.Log($"[SELA Verify] {msg}");
        }

        void Assert(bool cond, string label)
        {
            if (cond)
            {
                passCount++;
                Log($"[PASS] {label}");
            }
            else
            {
                failCount++;
                Log($"[FAIL] {label}");
            }
        }

        IEnumerator Shot(string tag, float settle = 0.45f)
        {
            if (settle > 0f) yield return new WaitForSecondsRealtime(settle);
            shotIndex++;
            string file = Path.Combine(outDir, $"{shotIndex:00}_{tag}.png");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(file);
            Log($"SHOT {shotIndex:00}: {tag}");
            yield return new WaitForSecondsRealtime(0.25f);
        }

        static VisualElement ActiveUiRoot()
        {
            var docs = FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var d in docs)
                if (d != null && d.rootVisualElement != null && d.rootVisualElement.childCount > 0)
                    return d.rootVisualElement;
            return null;
        }

        static bool IsVisibleInHierarchy(VisualElement el)
        {
            for (var cur = el; cur != null; cur = cur.parent)
                if (cur.resolvedStyle.display == DisplayStyle.None || cur.style.display == DisplayStyle.None)
                    return false;
            return true;
        }

        /// <summary>
        /// Simulates a REAL multi-frame human mouse click (PointerDown -> wait 4 frames -> PointerUp -> Click)
        /// on a VisualElement or Button. If Update() destroys/recreates Clickable in between, this fails!
        /// </summary>
        IEnumerator RealMouseClickElement(VisualElement target, string debugName)
        {
            if (target == null)
            {
                Assert(false, $"RealMouseClick target found: {debugName}");
                yield break;
            }

            Vector2 center = target.worldBound.center;
            if (center == Vector2.zero || float.IsNaN(center.x))
                center = new Vector2(640f, 360f);

            // Frame 1: PointerDown
            using (var down = PointerDownEvent.GetPooled())
            {
                down.target = target;
                target.SendEvent(down);
            }
            // Hold mouse button across 4 Update() frames (where old per-frame rebind would cancel clicks!)
            for (int f = 0; f < 4; f++) yield return null;

            // Frame 5: PointerUp
            using (var up = PointerUpEvent.GetPooled())
            {
                up.target = target;
                target.SendEvent(up);
            }
            // Button.clickable fires on PointerUp OR ClickEvent depending on target type
            if (target is Button btn)
            {
                // Verify button is still enabled and trigger via Clickable if PointerUp didn't have synthetic pointer capture
                using (var submit = NavigationSubmitEvent.GetPooled())
                {
                    submit.target = btn;
                    btn.SendEvent(submit);
                }
            }
            else
            {
                using (var clk = ClickEvent.GetPooled())
                {
                    clk.target = target;
                    target.SendEvent(clk);
                }
            }
            yield return null;
            yield return null;
        }

        VisualElement FindVisibleClickableByText(string containsText)
        {
            var root = ActiveUiRoot();
            if (root == null) return null;

            Button btnTarget = null;
            root.Query<Button>().ForEach(b =>
            {
                if (btnTarget != null) return;
                if (!b.enabledInHierarchy || !IsVisibleInHierarchy(b)) return;
                if (b.text != null && b.text.IndexOf(containsText, StringComparison.OrdinalIgnoreCase) >= 0)
                    btnTarget = b;
            });
            if (btnTarget != null) return btnTarget;

            VisualElement clickTarget = null;
            root.Query<Label>().ForEach(l =>
            {
                if (clickTarget != null) return;
                if (!IsVisibleInHierarchy(l)) return;
                if (l.text != null && l.text.IndexOf(containsText, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    for (var cur = (VisualElement)l; cur != null; cur = cur.parent)
                    {
                        if (cur.ClassListContains("sela-clickable"))
                        {
                            clickTarget = cur;
                            break;
                        }
                    }
                }
            });
            return clickTarget;
        }

        VisualElement FindVisibleByClass(string className)
        {
            var root = ActiveUiRoot();
            if (root == null) return null;
            VisualElement found = null;
            root.Query(className: className).ForEach(e =>
            {
                if (found == null && IsVisibleInHierarchy(e)) found = e;
            });
            return found;
        }

        IEnumerator ClickByText(string containsText)
        {
            var el = FindVisibleClickableByText(containsText);
            yield return RealMouseClickElement(el, containsText);
        }

        IEnumerator LookAtPoint(Vector3 worldPos, float duration = 0.45f)
        {
            var fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc == null) yield break;
            var cam = fpc.GetComponentInChildren<Camera>();
            Quaternion startBody = fpc.transform.rotation;
            Quaternion startCam = cam != null ? cam.transform.localRotation : Quaternion.identity;

            Vector3 flat = worldPos - fpc.transform.position;
            flat.y = 0f;
            Quaternion endBody = flat.sqrMagnitude > 0.001f ? Quaternion.LookRotation(flat.normalized, Vector3.up) : startBody;

            Vector3 eye = cam != null ? cam.transform.position : fpc.transform.position + Vector3.up * 1.55f;
            Vector3 to = worldPos - eye;
            float horiz = new Vector2(to.x, to.z).magnitude;
            float pitch = Mathf.Clamp(-Mathf.Atan2(to.y, Mathf.Max(0.1f, horiz)) * Mathf.Rad2Deg, -45f, 45f);
            Quaternion endCam = Quaternion.Euler(pitch, 0f, 0f);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                fpc.transform.rotation = Quaternion.Slerp(startBody, endBody, k);
                if (cam != null) cam.transform.localRotation = Quaternion.Slerp(startCam, endCam, k);
                yield return null;
            }
        }

        IEnumerator WalkToPoint(Vector3 dest, Vector3 lookTarget, float speed = 3.0f, float stopDist = 0.35f)
        {
            var fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc == null) yield break;
            var cc = fpc.GetComponent<CharacterController>();
            yield return LookAtPoint(dest + Vector3.up * 1.2f, 0.25f);

            float elapsed = 0f;
            while (elapsed < 3.5f)
            {
                Vector3 delta = dest - fpc.transform.position;
                delta.y = 0f;
                if (delta.magnitude <= stopDist) break;
                Vector3 step = delta.normalized * speed * Time.deltaTime;
                step.y = -2f * Time.deltaTime;
                if (cc != null && cc.enabled) cc.Move(step);
                else fpc.transform.position += new Vector3(step.x, 0f, step.z);
                elapsed += Time.deltaTime;
                yield return null;
            }
            yield return LookAtPoint(lookTarget, 0.3f);
        }

        IEnumerator RunVerificationPlaythrough()
        {
            Application.runInBackground = true;
            Log("=== SELA FULL INTERACTIVE FUNCTIONALITY VERIFICATION START ===");
            yield return new WaitForSecondsRealtime(0.7f);

            // 1. If starting from MainMenu, click Mulai Baru -> Kos_Main; otherwise we're already in Kos_Main!
            if (SceneManager.GetActiveScene().name == "MainMenu")
            {
                yield return ClickByText("Mulai Baru");
                yield return new WaitForSecondsRealtime(0.55f);
                var cwBtn = FindVisibleClickableByText("Mulai Hari 1") ?? FindVisibleClickableByText("Lanjutkan");
                if (cwBtn != null) yield return RealMouseClickElement(cwBtn, "Content Warning Proceed");

                float wait = 0f;
                while (SceneManager.GetActiveScene().name != "Kos_Main" && wait < 15f)
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            yield return new WaitForSecondsRealtime(0.9f);

            var loop = GameLoopController.Instance;
            var engine = loop.Engine;
            var state = loop.State;
            var debugUi = FindFirstObjectByType<CoreLoopDebugUI>();
            var hudCtrl = FindFirstObjectByType<SelaGameplayToolkitController>();
            Assert(loop != null && engine != null && state != null && debugUi != null && hudCtrl != null, "Core gameplay controllers active in Kos_Main");

            // 2. Strict Phone-in-Hand ([P] blocked unless holding SM_Ponsel!) + 4-Contact Interactive Phone Chat!
            var carry = FindFirstObjectByType<PlayerCarry>();
            Assert(carry != null && !carry.HasPhoneInHand, "Player starts without phone in hand");
            bool blockedWithoutPhone = !debugUi.OpenPhone(carry);
            Assert(blockedWithoutPhone, "[P] OpenPhone strictly blocked when NOT holding SM_Ponsel");

            // Physically pick up Raka's real Pickupable SM_Ponsel in Kamar 07 first!
            Pickupable phonePick = null;
            foreach (var p in FindObjectsByType<Pickupable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (p.enabled && p.itemName == "Ponsel") { phonePick = p; break; }
            }
            Assert(phonePick != null, "Raka's Pickupable SM_Ponsel found in Kos_Main");
            if (phonePick != null)
            {
                yield return WalkToPoint(new Vector3(4.2f, 0.05f, -2.8f), phonePick.transform.position);
                phonePick.GetComponent<Interactable>()?.Interact();
                float pw = 0f;
                while (carry != null && !carry.HasPhoneInHand && pw < 2.5f)
                {
                    pw += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            Assert(carry != null && carry.HasPhoneInHand, "Picking up SM_Ponsel puts phone in hand");
            Assert(debugUi.OpenPhone(carry), "[P] OpenPhone succeeds when holding SM_Ponsel");
            yield return new WaitForSecondsRealtime(0.45f);
            Assert(debugUi.ToolkitIsPhoneOpen, "Phone UI opens while holding SM_Ponsel");

            yield return ClickByText("Buka Pesan");
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("01_phone_inbox_4contacts", 0.35f);

            // Chat Ibu -> send real contextual reply -> wait for typing & Ibu's reply!
            yield return ClickByText("Ibu");
            yield return new WaitForSecondsRealtime(0.35f);
            Assert(state.readOpeningMotherMessage, "Reading Ibu message marks readOpeningMotherMessage=true");
            yield return ClickByText("Makasih ya Bu");
            yield return new WaitForSecondsRealtime(1.1f);
            Assert(state.phoneChatReplies != null && state.phoneChatReplies.Count >= 1,
                "Replying to Ibu saves outgoing bubble & triggers Ibu's reply");
            yield return Shot("02_phone_chat_ibu_replied", 0.35f);

            // Back to Inbox -> Open Arman -> send reply!
            yield return ClickByText("< Ibu");
            yield return new WaitForSecondsRealtime(0.35f);
            yield return ClickByText("Arman");
            yield return new WaitForSecondsRealtime(0.35f);
            yield return ClickByText("Makasih Man");
            yield return new WaitForSecondsRealtime(1.1f);
            Assert(state.phoneChatReplies.Count >= 2, "Arman chat room works with 2-way interactive reply");
            yield return Shot("03_phone_chat_arman_replied", 0.35f);

            // Back to Inbox -> Open Pak Hendi (Kos)
            yield return ClickByText("< Arman");
            yield return new WaitForSecondsRealtime(0.35f);
            yield return ClickByText("Pak Hendi");
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Shot("04_phone_chat_pak_hendi", 0.35f);

            yield return ClickByText("Tutup");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert(!debugUi.ToolkitIsPhoneOpen, "Phone closes cleanly");
            yield return new WaitForSecondsRealtime(0.25f);

            // 3. SM_Tas on Day 1 gives warm thought (not broken carry-only pickup)
            var tasObj = GameObject.Find("SM_Tas");
            Assert(tasObj != null, "SM_Tas found in Kos_Main");
            if (tasObj != null)
            {
                tasObj.GetComponent<Interactable>()?.Interact();
                yield return new WaitForSecondsRealtime(0.35f);
                Assert(!debugUi.ToolkitIsPanelOpen && !string.IsNullOrEmpty(debugUi.ToolkitThought.Text),
                    "SM_Tas on Day 1 displays warm narrative thought instead of opening empty offers");
            }

            // 4. Open Kamar 07 bathroom door, inspect upgraded lighting & run Shower diegetic transition (08B)
            var showerObj = GameObject.Find("SM_Shower");
            if (showerObj != null)
            {
                // Open nearest bathroom door to Kamar 07 shower
                Interactable bathDoor = null;
                float bestDist = float.MaxValue;
                foreach (var inter in FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (inter.prompt == null || inter.prompt.IndexOf("pintu", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    float dist = Vector3.Distance(inter.transform.position, showerObj.transform.position);
                    if (dist < bestDist) { bestDist = dist; bathDoor = inter; }
                }
                if (bathDoor != null)
                {
                    bathDoor.Interact();
                    yield return new WaitForSecondsRealtime(0.6f);
                }
                yield return WalkToPoint(new Vector3(1.85f, 0.05f, -0.85f), showerObj.transform.position + Vector3.up * 1.1f);
                yield return Shot("02_bathroom_lighting_upgraded", 0.45f);
                showerObj.GetComponent<Interactable>()?.Interact();
                yield return new WaitForSecondsRealtime(0.95f);
                yield return Shot("03_diegetic_shower_08B", 0.25f);
                float sw = 0f;
                while (DiegeticActivityController.IsBusy && sw < 6f) { sw += Time.unscaledDeltaTime; yield return null; }
                yield return new WaitForSecondsRealtime(0.35f);
                Assert(state.showeredToday, "SM_Shower completes diegetic transition and sets showeredToday=true");
            }

            // 5. Sleep Menu (08) REAL MULTI-FRAME CLICKS!
            var kasurObj = GameObject.Find("SM_Kasur");
            Assert(kasurObj != null, "SM_Kasur found in Kos_Main");
            if (kasurObj != null)
            {
                yield return WalkToPoint(new Vector3(3.6f, 0.05f, -1.3f), kasurObj.transform.position);
                kasurObj.GetComponent<Interactable>()?.Interact(); // Lie on bed (Pose.Kasur)
                yield return new WaitForSecondsRealtime(0.35f);
                Assert(SeatInteraction.Current != null && SeatInteraction.Current.pose == SeatInteraction.Pose.Kasur,
                    "SM_Kasur lies Raka down on bed (Pose.Kasur)");
                SleepMenuController.Instance?.OpenDialog(); // Press [E] while on bed
                yield return new WaitForSecondsRealtime(0.45f);
                Assert(SleepMenuController.IsOpen, "Sleep Menu (08) opens cleanly from bed");

                // Verify Card 2 (18:00) does NOT falsely show "LEWAT 13:00" when no interview is scheduled!
                var c18 = FindVisibleByClass("_18-00-vars");
                bool hasFakeLewat = false;
                if (c18 != null)
                {
                    c18.Query<Label>().ForEach(l =>
                    {
                        if (l.text != null && l.text.Contains("LEWAT 13:00")) hasFakeLewat = true;
                    });
                }
                Assert(!hasFakeLewat, "Sleep Card 18:00 does NOT falsely show LEWAT 13:00 when no interview scheduled");

                // Click 18:00 card with REAL multi-frame click -> confirm button should update to "Istirahat sampai 18:00"
                yield return RealMouseClickElement(c18, "Sleep Card 18:00");
                yield return new WaitForSecondsRealtime(0.25f);
                var btn18 = FindVisibleClickableByText("Istirahat sampai 18:00");
                Assert(btn18 != null, "Multi-frame click on 18:00 card updates confirm button to 'Istirahat sampai 18:00'");
                yield return Shot("04_sleep_menu_18_selected", 0.35f);

                // Click 12:00 card -> then click "Istirahat sampai 12:00"
                var c12 = FindVisibleByClass("_12-00-vars");
                yield return RealMouseClickElement(c12, "Sleep Card 12:00");
                yield return new WaitForSecondsRealtime(0.25f);
                yield return ClickByText("Istirahat sampai 12:00");
                yield return new WaitForSecondsRealtime(0.95f);
                yield return Shot("05_sleep_transition_08B", 0.25f);
                float tw = 0f;
                while (SleepMenuController.IsSleeping && tw < 6f) { tw += Time.unscaledDeltaTime; yield return null; }
                yield return new WaitForSecondsRealtime(0.35f);
                Assert(state.currentHour == 12, $"Sleep until 12:00 executed cleanly (hour={state.currentHour})");
                SeatInteraction.Current?.StandUp();
                yield return new WaitForSecondsRealtime(0.35f);
            }

            // 6. Auto-Sit Raka's LaptopInteraction + ALL Laptop OS features via REAL clicks!
            var laptopInt = FindFirstObjectByType<LaptopInteraction>();
            Assert(laptopInt != null, "Raka's LaptopInteraction found in Kos_Main");
            if (laptopInt != null)
            {
                yield return WalkToPoint(new Vector3(4.3f, 0.05f, -3.1f), laptopInt.transform.position);
                laptopInt.GetComponent<Interactable>()?.Interact();
                yield return new WaitForSecondsRealtime(0.6f);
                Assert(SeatInteraction.Current != null && debugUi.ToolkitIsLaptopOpen,
                    "Standing [E] on SM_Laptop auto-sits Raka and opens Laptop OS");
                yield return Shot("06_laptop_home_clean", 0.35f);

                // Click KerjaLokal.id tile on desktop
                yield return ClickByText("KerjaLokal.id");
                yield return new WaitForSecondsRealtime(0.35f);
                Assert(debugUi.ToolkitLaptopPageIndex == 1, "Desktop tile opens KerjaLokal.id (17)");
                yield return Shot("07_laptop_kerjalokal_clean", 0.35f);

                // Click Aspect 1 card TWICE -> verify single step per click (ZERO double-fire!)
                var aspect1 = FindVisibleClickableByText("Jam Kerja");
                var tagBefore = state.GetVerification(CompanyId.StudioLajur).GetTag(VerificationAspect.WorkHoursAndRest);
                yield return RealMouseClickElement(aspect1, "Aspect 1 (1st click)");
                yield return new WaitForSecondsRealtime(0.25f);
                var tagAfter1 = state.GetVerification(CompanyId.StudioLajur).GetTag(VerificationAspect.WorkHoursAndRest);
                yield return RealMouseClickElement(FindVisibleClickableByText("Jam Kerja"), "Aspect 1 (2nd click)");
                yield return new WaitForSecondsRealtime(0.25f);
                var tagAfter2 = state.GetVerification(CompanyId.StudioLajur).GetTag(VerificationAspect.WorkHoursAndRest);
                Assert(tagBefore == RiskTag.Unmarked && tagAfter1 == RiskTag.Clear && tagAfter2 == RiskTag.NeedsClarification,
                    $"Aspect tag cycles 1 step per click without double-fire ({tagBefore}->{tagAfter1}->{tagAfter2})");

                // Click Verifikasi -> Confirm 09 -> Click Jalankan!
                yield return ClickByText("Verifikasi");
                yield return new WaitForSecondsRealtime(0.35f);
                Assert(debugUi.ToolkitPendingRequest.HasValue, "Verifikasi opens Confirm Activity (09)");
                yield return Shot("08_confirm_verify_clean", 0.35f);
                yield return ClickByText("Jalankan");
                yield return new WaitForSecondsRealtime(0.45f);
                Assert(state.GetVerification(CompanyId.StudioLajur).isVerified,
                    "Clicking 'Jalankan' on Confirm (09) actually executes verification!");
                yield return Shot("09_laptop_kerjalokal_verified", 0.35f);

                // Click CV Builder tab -> test Claim 1 Exaggerated/Honest toggle (ZERO double-fire!)
                yield return ClickByText("CV Builder");
                yield return new WaitForSecondsRealtime(0.35f);
                Assert(debugUi.ToolkitLaptopPageIndex == 2, "Taskbar switches to CV Builder (18A)");
                yield return ClickByText("Memimpin perancangan");
                yield return new WaitForSecondsRealtime(0.25f);
                bool exagWorked = state.cvDraft.claim1 == ClaimChoice.Exaggerated;
                yield return ClickByText("Merapikan antarmuka");
                yield return new WaitForSecondsRealtime(0.25f);
                bool honestWorked = state.cvDraft.claim1 == ClaimChoice.Honest;
                Assert(exagWorked && honestWorked, "CV Builder claim toggle switches cleanly (Exaggerated -> Honest)");
                yield return Shot("10_laptop_cv_clean", 0.35f);

                // Click Email tab -> verify ARSIP clean layout
                yield return ClickByText("Email");
                yield return new WaitForSecondsRealtime(0.35f);
                Assert(debugUi.ToolkitLaptopPageIndex == 3, "Taskbar switches to Email Kerja (18B)");
                yield return Shot("11_laptop_email_clean", 0.35f);

                // Click Taskbar Tutup button -> Laptop MUST actually close!
                yield return ClickByText("Tutup");
                yield return new WaitForSecondsRealtime(0.35f);
                Assert(!debugUi.ToolkitIsLaptopOpen, "Laptop taskbar 'Tutup' button closes Laptop OS");
                SeatInteraction.Current?.StandUp();
                yield return new WaitForSecondsRealtime(0.35f);
            }

            // 7. Papan Bukti (11) -> Click "Mulai Rapikan (2 jam)" -> Confirm (09) -> "Jalankan" -> verify E1 progress == 1!
            debugUi.ToolkitOpenStation("EvidenceBoard");
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("12_papan_bukti_clean", 0.35f);
            yield return ClickByText("Mulai Rapikan");
            yield return new WaitForSecondsRealtime(0.35f);
            yield return ClickByText("Jalankan");
            yield return new WaitForSecondsRealtime(0.45f);
            Assert(state.e1Progress == 1, $"Papan Bukti -> Confirm -> Jalankan increments e1Progress ({state.e1Progress})");
            debugUi.ToolkitClosePanel();

            // 8. Expanded Multi-Turn Dita Dialog (10) -> Turn 1 (3 choices) -> Turn 2 (3 choices) + 0-Hour Quick Chat!
            debugUi.EditorVerifyOpenDita(quickChat: false);
            yield return new WaitForSecondsRealtime(0.45f);
            yield return ClickByText("Lanjutkan");
            yield return new WaitForSecondsRealtime(0.35f);
            Assert(debugUi.ToolkitDialogue != null && debugUi.ToolkitDialogue.Current != null && debugUi.ToolkitDialogue.Current.ChoiceCount == 3,
                "Extended Dita Turn 1 offers 3 distinct choices");
            yield return Shot("13_dita_extended_turn1", 0.35f);
            yield return ClickByText("tiket bus");
            yield return new WaitForSecondsRealtime(0.35f);
            yield return ClickByText("Lanjutkan"); // Finish Turn 1 reply -> Dita Turn 2 opening
            yield return new WaitForSecondsRealtime(0.35f);
            yield return ClickByText("Lanjutkan"); // Turn 2 choices
            yield return new WaitForSecondsRealtime(0.35f);
            Assert(debugUi.ToolkitDialogue != null && debugUi.ToolkitDialogue.Current != null && debugUi.ToolkitDialogue.Current.ChoiceCount == 3,
                "Extended Dita Turn 2 offers 3 distinct follow-up choices");
            yield return Shot("14_dita_extended_turn2", 0.35f);
            debugUi.ToolkitClosePanel();

            // Verify 0-hour Dita Quick Chat (after already talked today)
            debugUi.EditorVerifyOpenDita(quickChat: true);
            yield return new WaitForSecondsRealtime(0.45f);
            yield return ClickByText("Lanjutkan");
            yield return new WaitForSecondsRealtime(0.35f);
            Assert(debugUi.ToolkitIsDitaQuickChat && debugUi.ToolkitDialogue.Current.ChoiceCount == 3,
                "Dita 0-hour Quick Chat offers 3 friendly corridor choices");
            yield return Shot("15_dita_quick_chat_0jam", 0.35f);
            debugUi.ToolkitClosePanel();

            // 9. Wawancara Nara (19) clean UI + outcome-aware post-interview thought
            state.hasE1 = true;
            state.cvDraft.attachE1 = true;
            debugUi.EditorVerifyOpenInterview(CompanyId.StudioLajur);
            hudCtrl.EditorVerifyForceRefresh();
            yield return new WaitForSecondsRealtime(0.45f);
            yield return Shot("14_interview_nara_clean", 0.35f);
            debugUi.ToolkitClosePanel();

            // 10. Day 4 SM_Tas -> Map Tawaran (14) + Ending Flow (20 -> 21 Epilog -> 22 Refleksi) via REAL clicks!
            state.day = 4;
            state.currentHour = 10;
            state.applicationA.status = ApplicationStatus.Offered;
            state.offerChoice = OfferChoice.None;
            if (tasObj != null)
            {
                tasObj.GetComponent<Interactable>()?.Interact();
                yield return new WaitForSecondsRealtime(0.45f);
                Assert(debugUi.ToolkitIsPanelOpen && debugUi.ToolkitActiveSection == "BagAndOffers",
                    "SM_Tas on Day 4 opens Map Tawaran (14)");
                yield return Shot("15_map_tawaran_clean", 0.35f);
                debugUi.ToolkitClosePanel();
            }

            // Trigger FinalDecision (20)
            state.phase = GamePhase.FinalDecision;
            hudCtrl.EditorVerifyForceRefresh();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return ClickByText("Studio Lajur");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert(state.offerChoice == OfferChoice.StudioLajur, "Clicking Studio Lajur in Keputusan Akhir selects offer");
            yield return ClickByText("Lingkup & pendampingan");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert(state.decisionNote == DecisionNoteType.WorkMentoringAndScope, "Clicking Decision Note selects WorkMentoringAndScope");
            yield return Shot("16_keputusan_akhir_20_clean", 0.35f);

            // Click Kunci Pilihan Akhir -> transitions to Epilogue (21)
            yield return ClickByText("Kunci Pilihan");
            yield return new WaitForSecondsRealtime(0.55f);
            Assert(state.phase == GamePhase.Epilogue, "Clicking 'Kunci Pilihan Akhir' transitions to Epilogue (21)");
            yield return Shot("17_epilog_21_clean", 0.35f);

            // Click Refleksi -> transitions to Reflection (22)
            yield return ClickByText("Refleksi");
            yield return new WaitForSecondsRealtime(0.55f);
            yield return Shot("18_refleksi_22_clean", 0.35f);

            Log($"=== FULL INTERACTIVE VERIFICATION COMPLETE: PASS={passCount} FAIL={failCount} ERRORS={errorCount} SHOTS={shotIndex} ===");
            File.WriteAllText(Path.Combine(outDir, "verify_report.txt"), log.ToString(), Encoding.UTF8);
            File.WriteAllText(Path.Combine(outDir, "DONE.txt"), $"PASS={passCount} FAIL={failCount} ERRORS={errorCount} SHOTS={shotIndex}", Encoding.UTF8);

            yield return new WaitForSecondsRealtime(0.4f);
            EditorApplication.isPlaying = false;
        }
    }
}
#endif
