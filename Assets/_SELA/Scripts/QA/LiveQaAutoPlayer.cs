#if DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SELA.Core;
using SELA.UI;

namespace SELA.QA
{
    /// <summary>
    /// Live end-to-end QA playthrough driver.
    /// Compiled ONLY in Development builds and active ONLY when launched with -qa-live-playthrough.
    /// </summary>
    public class LiveQaAutoPlayer : MonoBehaviour
    {
        static LiveQaAutoPlayer instance;

        string outputDir;
        string logFilePath;
        readonly StringBuilder auditLog = new StringBuilder();
        readonly List<string> runtimeErrors = new List<string>();
        readonly List<string> runtimeWarnings = new List<string>();
        string currentStatus = "Menyiapkan QA Live...";
        int shotCounter;
        GUIStyle pillStyle;
        Texture2D pillBg;

        bool epilogueOnly;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootstrapIfRequested()
        {
            if (instance != null) return;
            var args = Environment.GetCommandLineArgs();
            bool enabled = false;
            bool epilogueMode = false;
            string outDir = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-qa-live-playthrough", StringComparison.OrdinalIgnoreCase))
                    enabled = true;
                else if (string.Equals(args[i], "-qa-live-epilogue", StringComparison.OrdinalIgnoreCase))
                {
                    enabled = true;
                    epilogueMode = true;
                }
                else if (string.Equals(args[i], "-qa-out", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    outDir = args[i + 1];
            }

            if (!enabled) return;

            var go = new GameObject("SELA_LiveQaAutoPlayer");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<LiveQaAutoPlayer>();
            instance.epilogueOnly = epilogueMode;
            instance.Initialize(outDir);
        }

        void Initialize(string outDir)
        {
            outputDir = string.IsNullOrWhiteSpace(outDir)
                ? Path.Combine(Application.persistentDataPath, "QA_Live")
                : outDir;
            Directory.CreateDirectory(outputDir);
            logFilePath = Path.Combine(outputDir, epilogueOnly ? "qa_live_epilogue.log" : "qa_live_audit.log");
            Application.logMessageReceived += HandleUnityLog;

            LogAudit($"=== SELA LIVE QA {(epilogueOnly ? "EPILOGUE CONTINUATION" : "PLAYTHROUGH")} STARTED ({DateTime.Now:yyyy-MM-dd HH:mm:ss}) ===");
            LogAudit($"Resolution: {Screen.width}x{Screen.height}, FullScreen={Screen.fullScreen}, ActiveScene={SceneManager.GetActiveScene().name}");
            StartCoroutine(epilogueOnly ? RunEpilogueContinuation() : RunFullPlaythrough());
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= HandleUnityLog;
            if (pillBg != null) Destroy(pillBg);
            FlushLog();
        }

        void HandleUnityLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                string entry = $"[{type}] {condition}";
                runtimeErrors.Add(entry);
                LogAudit($"RUNTIME {entry}");
            }
            else if (type == LogType.Warning)
            {
                string entry = $"[Warning] {condition}";
                runtimeWarnings.Add(entry);
                LogAudit($"RUNTIME {entry}");
            }
        }

        void SetStatus(string text)
        {
            currentStatus = text;
            LogAudit($"STEP: {text}");
        }

        void LogAudit(string message)
        {
            string line = $"[{Time.realtimeSinceStartup:000.0}s] {message}";
            auditLog.AppendLine(line);
            FlushLog();
        }

        void FlushLog()
        {
            if (string.IsNullOrEmpty(logFilePath)) return;
            try { File.WriteAllText(logFilePath, auditLog.ToString(), Encoding.UTF8); }
            catch { }
        }

        IEnumerator CaptureShot(string tag)
        {
            shotCounter++;
            string fileName = $"live_{shotCounter:00}_{tag}.png";
            string fullPath = Path.Combine(outputDir, fileName);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(fullPath);
            LogAudit($"SHOT: {fileName}");
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator WaitForScene(string sceneName, float timeoutSec = 20f)
        {
            float t = 0f;
            while (SceneManager.GetActiveScene().name != sceneName && t < timeoutSec)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            LogAudit($"SCENE ACTIVE: {SceneManager.GetActiveScene().name} (expected {sceneName}, waited {t:0.0}s)");
        }

        static Button FindButtonByName(string exactName)
        {
            var buttons = FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var b in buttons)
                if (b.gameObject.name == exactName && b.gameObject.activeInHierarchy)
                    return b;
            return null;
        }

        static Button FindButtonContaining(string labelSubstring)
        {
            var buttons = FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var b in buttons)
            {
                if (!b.gameObject.activeInHierarchy || !b.interactable) continue;
                var tmp = b.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (tmp != null && tmp.text != null && tmp.text.IndexOf(labelSubstring, StringComparison.OrdinalIgnoreCase) >= 0)
                    return b;
            }
            return null;
        }

        IEnumerator LookAndWalkTo(Transform target, float stopDistance = 1.6f, float maxWalkSeconds = 3.0f)
        {
            if (target == null) yield break;
            var fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc == null) yield break;
            var cam = fpc.GetComponentInChildren<Camera>();
            var cc = fpc.GetComponent<CharacterController>();

            // 1. Smoothly turn toward target
            float turnTime = 0.65f;
            float elapsed = 0f;
            Quaternion startBody = fpc.transform.rotation;
            Quaternion startCam = cam != null ? cam.transform.localRotation : Quaternion.identity;

            Vector3 flatDir = target.position - fpc.transform.position;
            flatDir.y = 0f;
            Quaternion endBody = flatDir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(flatDir.normalized, Vector3.up) : startBody;

            Vector3 eyePos = cam != null ? cam.transform.position : fpc.transform.position + Vector3.up * 1.5f;
            Vector3 toTarget = (target.position - eyePos);
            float horiz = new Vector2(toTarget.x, toTarget.z).magnitude;
            float pitchDeg = Mathf.Clamp(-Mathf.Atan2(toTarget.y, Mathf.Max(0.1f, horiz)) * Mathf.Rad2Deg, -45f, 45f);
            Quaternion endCam = Quaternion.Euler(pitchDeg, 0f, 0f);

            while (elapsed < turnTime)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / turnTime));
                fpc.transform.rotation = Quaternion.Slerp(startBody, endBody, k);
                if (cam != null) cam.transform.localRotation = Quaternion.Slerp(startCam, endCam, k);
                yield return null;
            }

            // 2. Smoothly walk toward target using CharacterController if needed
            if (cc != null && cc.enabled)
            {
                float walkElapsed = 0f;
                while (walkElapsed < maxWalkSeconds)
                {
                    Vector3 delta = target.position - fpc.transform.position;
                    delta.y = 0f;
                    if (delta.magnitude <= stopDistance) break;

                    Vector3 step = delta.normalized * (2.2f * Time.deltaTime);
                    step.y = -4.5f * Time.deltaTime;
                    cc.Move(step);

                    // Keep looking smoothly toward target while walking
                    Quaternion look = Quaternion.LookRotation(delta.normalized, Vector3.up);
                    fpc.transform.rotation = Quaternion.Slerp(fpc.transform.rotation, look, Time.deltaTime * 6f);
                    walkElapsed += Time.deltaTime;
                    yield return null;
                }
            }

            // Final gentle aim at target
            if (cam != null)
            {
                Vector3 toFinal = target.position - cam.transform.position;
                float hFinal = new Vector2(toFinal.x, toFinal.z).magnitude;
                float pFinal = Mathf.Clamp(-Mathf.Atan2(toFinal.y, Mathf.Max(0.1f, hFinal)) * Mathf.Rad2Deg, -50f, 50f);
                cam.transform.localRotation = Quaternion.Euler(pFinal, 0f, 0f);
            }
        }

        IEnumerator RunFullPlaythrough()
        {
            // Ensure clean default text scale (100%)
            GameSettings.TextScaleIndex = 0;
            GameSettings.Save();

            // ==================== 1. MAIN MENU ====================
            yield return WaitForScene("MainMenu", 10f);
            SetStatus("MainMenu · Memeriksa tampilan awal & diorama Kamar 07");
            yield return new WaitForSecondsRealtime(2.2f);
            yield return CaptureShot("mainmenu");

            var mm = FindFirstObjectByType<MainMenuController>();
            if (mm == null)
            {
                LogAudit("ERROR: MainMenuController not found!");
                yield break;
            }

            SetStatus("MainMenu · Membuka Pengaturan");
            mm.OnOpenSettingsPanel();
            yield return new WaitForSecondsRealtime(1.8f);
            yield return CaptureShot("mm_settings");

            SetStatus("MainMenu · Membuka Kredit");
            mm.OnOpenCreditsPanel();
            yield return new WaitForSecondsRealtime(1.8f);
            yield return CaptureShot("mm_credits");

            mm.OnCloseSubPanelsClicked();
            yield return new WaitForSecondsRealtime(0.6f);

            SetStatus("MainMenu · Klik Mulai Baru");
            GameSettings.HasSeenContentNotice = false;
            mm.OnNewGameClicked();
            yield return new WaitForSecondsRealtime(1.2f);

            // If existing save prompted Confirm New Game dialog, confirm it
            var yesBtn = FindButtonContaining("Ya, Mulai Baru");
            if (yesBtn != null)
            {
                SetStatus("MainMenu · Konfirmasi Mulai Baru (menimpa simpanan lama)");
                yield return CaptureShot("mm_confirm_newgame");
                yesBtn.onClick.Invoke();
                yield return new WaitForSecondsRealtime(1.2f);
            }

            // Informasi Konten panel
            var startDay1Btn = FindButtonByName("StartDay1Btn") ?? FindButtonContaining("Paham, Mulai Hari 1");
            if (startDay1Btn != null)
            {
                SetStatus("MainMenu · Membaca Informasi Konten");
                yield return new WaitForSecondsRealtime(1.8f);
                yield return CaptureShot("mm_content_notice");
                startDay1Btn.onClick.Invoke();
            }

            // ==================== 2. HARI 1 — ONBOARDING & E1 & RETAKAN 1 ====================
            yield return WaitForScene("Kos_Main", 15f);
            SetStatus("Hari 1 · Masuk Kamar 07 (fade-in & spawn)");
            yield return new WaitForSecondsRealtime(2.2f);
            yield return CaptureShot("day1_spawn");

            var loop = GameLoopController.Instance;
            var ui = loop != null ? loop.GetComponent<CoreLoopDebugUI>() : FindFirstObjectByType<CoreLoopDebugUI>();
            var carry = FindFirstObjectByType<PlayerCarry>();

            if (loop == null || ui == null)
            {
                LogAudit("ERROR: GameLoopController or CoreLoopDebugUI missing in Kos_Main!");
                yield break;
            }

            // 2A. Pick up & open Phone -> Inbox -> Mother -> Dita
            var phoneObj = GameObject.Find("SM_Ponsel");
            if (phoneObj != null && carry != null)
            {
                SetStatus("Hari 1 · Mengambil Ponsel & membaca pesan Ibu");
                yield return LookAndWalkTo(phoneObj.transform, 1.5f, 2.5f);
                var pickup = phoneObj.GetComponent<Pickupable>();
                if (pickup != null)
                {
                    carry.PickUp(pickup);
                    yield return new WaitForSecondsRealtime(0.9f);
                }
                if (carry.HasPhoneInHand)
                {
                    ui.OpenPhone(carry);
                    yield return new WaitForSecondsRealtime(1.0f);
                    ui.QaSetPhonePage(1); // Inbox
                    yield return new WaitForSecondsRealtime(1.4f);
                    yield return CaptureShot("day1_phone_inbox");

                    ui.QaSetPhonePage(2); // Mother
                    yield return new WaitForSecondsRealtime(2.0f);
                    yield return CaptureShot("day1_phone_ibu");

                    ui.QaSetPhonePage(3); // Dita
                    yield return new WaitForSecondsRealtime(1.5f);

                    ui.QaClosePanel();
                    yield return new WaitForSecondsRealtime(0.8f);
                }
            }
            LogAudit($"STATE after Phone: readOpeningMotherMessage={loop.State.readOpeningMotherMessage}");

            // 2B. Evidence Board
            var boardObj = GameObject.Find("SM_Papan_Bukti");
            if (boardObj != null)
            {
                SetStatus("Hari 1 · Memeriksa Papan Bukti");
                yield return LookAndWalkTo(boardObj.transform, 1.6f, 2.5f);
                var it = boardObj.GetComponent<Interactable>();
                if (it != null) it.Interact();
                yield return new WaitForSecondsRealtime(2.0f);
                yield return CaptureShot("day1_evidence_board");
                ui.QaClosePanel();
                yield return new WaitForSecondsRealtime(0.8f);
            }
            LogAudit($"STATE after Board: inspectedEvidenceBoard={loop.State.inspectedEvidenceBoard}");

            // 2C. Sit at desk & Open Laptop
            yield return SitAndOpenLaptop(ui, "Hari 1 · Duduk & membuka Laptop");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return CaptureShot("day1_laptop_desktop");
            LogAudit($"STATE after Laptop: openedLaptopOnce={loop.State.openedLaptopOnce}");

            // 2D. Work on E1 Stage 1 & Stage 2 via Laptop
            SetStatus("Hari 1 · Mengerjakan Bukti E1 (Tahap 1/2)");
            ui.QaSetLaptopPage(2); // CvBuilder
            yield return new WaitForSecondsRealtime(1.2f);
            yield return CaptureShot("day1_laptop_cv");

            var e1Req = new ActivityRequest(ActivityType.ImproveUiExample);
            ui.QaRequestActivity(e1Req);
            yield return new WaitForSecondsRealtime(1.4f);
            ui.QaConfirmActivity(e1Req);
            yield return new WaitForSecondsRealtime(1.3f);
            LogAudit($"After E1 stage 1: Hour={loop.State.currentHour}, E={loop.State.energy}, P={loop.State.pressure}, e1Progress={loop.State.e1Progress}");

            SetStatus("Hari 1 · Menyelesaikan Bukti E1 (Tahap 2/2)");
            ui.QaRequestActivity(e1Req);
            yield return new WaitForSecondsRealtime(1.2f);
            ui.QaConfirmActivity(e1Req);
            yield return new WaitForSecondsRealtime(1.3f);
            LogAudit($"After E1 stage 2: Hour={loop.State.currentHour}, E={loop.State.energy}, P={loop.State.pressure}, hasE1={loop.State.hasE1}");

            // Attach E1 honestly to CV
            loop.Engine.UpdateCvDraft(ClaimChoice.Honest, ClaimChoice.Honest, attachE1: true, attachE2: false);
            ui.QaSetLaptopPage(2); // CvBuilder showing E1 attached
            yield return new WaitForSecondsRealtime(1.4f);
            yield return CaptureShot("day1_cv_e1_attached");

            // 2E. Open Job Portal -> Submit Studio Lajur (Energy=1 -> Tekanan hits 5 -> Retakan 1!)
            SetStatus("Hari 1 · Membuka KerjaLokal.id & melamar Studio Lajur");
            ui.QaSetLaptopPage(1); // Applications
            yield return new WaitForSecondsRealtime(1.8f);
            yield return CaptureShot("day1_job_portal");

            var submitReq = new ActivityRequest(ActivityType.SubmitApplication, CompanyId.StudioLajur);
            ui.QaRequestActivity(submitReq);
            yield return new WaitForSecondsRealtime(1.8f);
            yield return CaptureShot("day1_submit_confirm_rift_warning");
            ui.QaConfirmActivity(submitReq);
            yield return new WaitForSecondsRealtime(1.2f);

            LogAudit($"After Submit Studio Lajur: phase={loop.State.phase}, activeRift={loop.State.activeRiftIndex}, P={loop.State.pressure}, appA={loop.State.applicationA.status}");

            // ==================== 3. RETAKAN 1 (3D LIVE WALKTHROUGH) ====================
            if (loop.State.phase == GamePhase.InRift || SceneManager.GetActiveScene().name == "Kos_RetakanSatu")
            {
                // Close laptop panel cleanly if still open before scene transition finishes
                if (ui != null && ui.QaIsPanelOpen) ui.QaClosePanel();
                yield return WaitForScene("Kos_RetakanSatu", 15f);
                SetStatus("Retakan 1 · Masuk ruang retakan (Tekanan memuncak)");
                yield return new WaitForSecondsRealtime(2.4f);
                yield return CaptureShot("retakan1_entry");

                // Audit active interactables in Retakan 1
                var r1Interactables = FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                var activeNames = new List<string>();
                foreach (var it in r1Interactables)
                    if (it.enabled && it.gameObject.activeInHierarchy) activeNames.Add(it.gameObject.name);
                LogAudit($"AUDIT Retakan 1 active interactables ({activeNames.Count}): {string.Join(", ", activeNames)}");

                var mejaObj = GameObject.Find("SM_Meja");
                if (mejaObj != null)
                {
                    SetStatus("Retakan 1 · Berjalan menuju jangkar SM_Meja");
                    yield return LookAndWalkTo(mejaObj.transform, 1.4f, 4.0f);
                    yield return new WaitForSecondsRealtime(0.8f);
                    var mejaIt = mejaObj.GetComponent<Interactable>();
                    if (mejaIt != null) mejaIt.Interact();
                    yield return new WaitForSecondsRealtime(1.0f);
                    yield return CaptureShot("retakan1_resolve");
                }
                else
                {
                    var r1Mgr = FindFirstObjectByType<AdeganRetakan1Scene>();
                    if (r1Mgr != null) r1Mgr.SelesaikanRetakan();
                }

                yield return WaitForScene("Kos_Main", 15f);
                SetStatus("Hari 1 · Kembali dari Retakan 1 (Tekanan turun ke 3)");
                yield return new WaitForSecondsRealtime(2.5f);
                yield return CaptureShot("day1_post_rift");
            }

            // Re-acquire Kos_Main references after reload
            loop = GameLoopController.Instance;
            ui = loop != null ? loop.GetComponent<CoreLoopDebugUI>() : FindFirstObjectByType<CoreLoopDebugUI>();

            // ==================== 4. HARI 1 SORE — MANDI, CATATAN, PAUSE, TIDUR ====================
            var showerObj = GameObject.Find("SM_Shower");
            if (showerObj != null && !loop.State.showeredToday)
            {
                SetStatus("Hari 1 · Mandi untuk pulihkan Tenaga & Tekanan");
                yield return LookAndWalkTo(showerObj.transform, 1.8f, 2.5f);
                var hook = showerObj.GetComponent<WorldObjectHook>();
                if (hook != null) hook.PlayShowerSFX();
                loop.Engine.ExecuteActivity(new ActivityRequest(ActivityType.Shower));
                yield return new WaitForSecondsRealtime(1.6f);
                LogAudit($"After Shower: Hour={loop.State.currentHour}, E={loop.State.energy}, P={loop.State.pressure}");
            }

            // Open Notes [Tab]
            SetStatus("Hari 1 · Memeriksa Catatan [Tab]");
            ui.QaOpenStation("Notes");
            yield return new WaitForSecondsRealtime(1.8f);
            yield return CaptureShot("day1_notes_tab");
            ui.QaClosePanel();
            yield return new WaitForSecondsRealtime(0.6f);

            // Check Pause Menu briefly
            var pause = FindFirstObjectByType<PauseMenuController>();
            if (pause != null)
            {
                SetStatus("Hari 1 · Memeriksa Menu Pause");
                pause.Pause();
                yield return new WaitForSecondsRealtime(1.5f);
                yield return CaptureShot("day1_pause_menu");
                pause.Resume();
                yield return new WaitForSecondsRealtime(0.6f);
            }

            // Open Sleep Menu & sleep to Day 2 Morning
            yield return SleepViaMenu("Hari 1 · Membuka Menu Tidur & tidur ke Hari 2", SleepTarget.UntilNight, captureFirst: true);
            yield return SleepViaMenu("Hari 1 Malam · Tidur sampai Hari 2 Pagi (08:00)", SleepTarget.UntilMorning, captureFirst: false);

            // ==================== 5. HARI 2 — WAWANCARA 13:00 DENGAN NARA ====================
            SetStatus("Hari 2 Pagi · Persiapan menuju wawancara Studio Lajur 13:00");
            yield return new WaitForSecondsRealtime(1.8f);
            yield return CaptureShot("day2_morning");

            yield return SleepViaMenu("Hari 2 · Istirahat sampai Siang (12:00) jelang wawancara", SleepTarget.UntilNoon, captureFirst: false);

            yield return SitAndOpenLaptop(ui, "Hari 2 Siang · Membuka Laptop untuk Wawancara Studio Lajur (Nara)");
            ui.QaSetLaptopPage(1); // Applications
            yield return new WaitForSecondsRealtime(1.4f);

            var intReq = new ActivityRequest(ActivityType.AttendInterview, CompanyId.StudioLajur);
            ui.QaRequestActivity(intReq);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return CaptureShot("day2_interview_confirm");
            ui.QaConfirmActivity(intReq);
            yield return new WaitForSecondsRealtime(1.6f);

            // Step through Nara's interview dialogue live!
            SetStatus("Hari 2 · Menjalani wawancara live dengan Nara (Studio Lajur)");
            int safety = 0;
            bool capturedInterview = false;
            while (ui.QaHasDialogue && safety < 25)
            {
                safety++;
                LogAudit($"INTERVIEW LINE {safety}: {ui.QaDialogueCurrentText}");
                if (!capturedInterview && safety >= 2)
                {
                    yield return CaptureShot("day2_interview_nara");
                    capturedInterview = true;
                }
                yield return new WaitForSecondsRealtime(1.6f);
                int choices = ui.QaDialogueChoiceCount;
                ui.QaAdvanceDialogue(choices > 0 ? 0 : -1);
            }
            yield return new WaitForSecondsRealtime(1.6f);
            yield return CaptureShot("day2_offer_received");
            LogAudit($"After Interview: appA={loop.State.applicationA.status}, Hour={loop.State.currentHour}, E={loop.State.energy}, P={loop.State.pressure}");

            CloseLaptopAndStand(ui);
            yield return new WaitForSecondsRealtime(1.2f);

            // ==================== 6. HARI 3 — NGOBROL DENGAN DITA ====================
            yield return SleepViaMenu("Hari 2 · Tidur sampai Malam (18:00)", SleepTarget.UntilNight, captureFirst: false);
            yield return SleepViaMenu("Hari 2 Malam · Tidur sampai Hari 3 Pagi (08:00)", SleepTarget.UntilMorning, captureFirst: false);

            var ditaObj = GameObject.Find("Casual1");
            if (ditaObj != null)
            {
                SetStatus("Hari 3 · Mengobrol dengan Dita (kamera percakapan 3D)");
                yield return LookAndWalkTo(ditaObj.transform, 1.8f, 3.0f);
                ui.OpenDita(ditaObj.transform);
                yield return new WaitForSecondsRealtime(1.8f);
                yield return CaptureShot("day3_dita_dialogue");

                int dSafety = 0;
                while (ui.QaHasDialogue && dSafety < 15)
                {
                    dSafety++;
                    LogAudit($"DITA LINE {dSafety}: {ui.QaDialogueCurrentText}");
                    yield return new WaitForSecondsRealtime(1.5f);
                    int choices = ui.QaDialogueChoiceCount;
                    ui.QaAdvanceDialogue(choices > 0 ? 0 : -1);
                }
                yield return new WaitForSecondsRealtime(1.0f);
                if (ui.QaIsPanelOpen) ui.QaClosePanel();
            }

            // Advance to Day 4 Morning (Early Finalization unlocks Day 4+)
            yield return SleepViaMenu("Hari 3 · Tidur sampai Malam (18:00)", SleepTarget.UntilNight, captureFirst: false);
            yield return SleepViaMenu("Hari 3 Malam · Tidur sampai Hari 4 Pagi (08:00)", SleepTarget.UntilMorning, captureFirst: false);

            // ==================== 7. HARI 4 — MAP TAWARAN → KEPUTUSAN AKHIR → EPILOG → REFLEKSI ====================
            SetStatus("Hari 4 · Membuka Map Tawaran");
            var offerObj = GameObject.Find("SM_Map_Tawaran");
            if (offerObj != null && offerObj.activeInHierarchy)
                yield return LookAndWalkTo(offerObj.transform, 1.6f, 2.5f);

            ui.QaOpenStation("BagAndOffers");
            yield return new WaitForSecondsRealtime(2.0f);
            yield return CaptureShot("day4_offer_folder");

            // Select Studio Lajur and launch FinalPrep -> EndingFlowController auto-opens!
            SetStatus("Hari 4 · Memilih Studio Lajur & memulai Persiapan Final");
            loop.Engine.SetOfferChoice(OfferChoice.StudioLajur);
            ui.QaClosePanel();
            yield return new WaitForSecondsRealtime(0.5f);

            var prepRes = loop.Engine.ExecuteActivity(new ActivityRequest(ActivityType.FinalPrep));
            LogAudit($"FinalPrep executed={prepRes.Executed}, openedFinalDecision={prepRes.OpenedFinalDecision}, phase={loop.State.phase}, EndingFlow.IsOpen={EndingFlowController.IsOpen}");
            yield return new WaitForSecondsRealtime(2.2f);
            yield return CaptureShot("ending_decision");

            // Interact with real EndingFlowController buttons
            SetStatus("Keputusan Akhir · Memilih tawaran Studio Lajur & catatan batas kerja");
            var lajurBtn = FindButtonByName("BtnStudioLajur") ?? FindButtonContaining("Studio Lajur");
            if (lajurBtn != null && lajurBtn.interactable) lajurBtn.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.8f);

            var note1Btn = FindButtonByName("BtnNote1") ?? FindButtonContaining("Minta kejelasan");
            if (note1Btn != null && note1Btn.interactable) note1Btn.onClick.Invoke();
            yield return new WaitForSecondsRealtime(1.4f);
            yield return CaptureShot("ending_decision_selected");

            var confirmBtn = FindButtonByName("BtnConfirm") ?? FindButtonContaining("Kunci Keputusan");
            if (confirmBtn != null && confirmBtn.interactable)
            {
                SetStatus("Keputusan Akhir · Mengunci keputusan -> Masuk Epilog Hari 8");
                confirmBtn.onClick.Invoke();
            }
            yield return new WaitForSecondsRealtime(4.0f);
            yield return CaptureShot("ending_epilogue");
            LogAudit($"EPILOGUE STATE: phase={loop.State.phase}, ending={loop.State.ending}, offerChoice={loop.State.offerChoice}");

            var nextRefBtn = FindButtonByName("NextToReflectionBtn") ?? FindButtonContaining("Refleksi");
            if (nextRefBtn != null)
            {
                SetStatus("Epilog · Membuka halaman Refleksi & Catatan Penutup");
                nextRefBtn.onClick.Invoke();
                yield return new WaitForSecondsRealtime(4.0f);
                yield return CaptureShot("ending_reflection");
            }

            var menuBtn = FindButtonByName("MainMenuBtn") ?? FindButtonContaining("Menu Utama");
            if (menuBtn != null)
            {
                SetStatus("Refleksi · Kembali ke Menu Utama");
                menuBtn.onClick.Invoke();
                yield return WaitForScene("MainMenu", 15f);
                yield return new WaitForSecondsRealtime(2.2f);
                yield return CaptureShot("back_to_mainmenu");
            }

            SetStatus($"QA LIVE SELESAI · {shotCounter} screenshot · {runtimeErrors.Count} error · {runtimeWarnings.Count} warning");
            LogAudit($"=== SUMMARY: Shots={shotCounter}, Errors={runtimeErrors.Count}, Warnings={runtimeWarnings.Count} ===");
            FlushLog();

            yield return new WaitForSecondsRealtime(2.5f);
            Application.Quit();
        }

        IEnumerator RunEpilogueContinuation()
        {
            shotCounter = 29;
            yield return WaitForScene("MainMenu", 10f);
            SetStatus("MainMenu · Uji tombol Lanjutkan langsung ke Keputusan Akhir (Hari 4)");
            yield return new WaitForSecondsRealtime(1.8f);

            var mm = FindFirstObjectByType<MainMenuController>();
            if (mm != null) mm.OnContinueClicked();

            yield return WaitForScene("Kos_Main", 15f);
            yield return new WaitForSecondsRealtime(2.0f);

            var loop = GameLoopController.Instance;
            LogAudit($"CONTINUED STATE: day={loop?.State?.day}, hour={loop?.State?.currentHour}, phase={loop?.State?.phase}, EndingFlow.IsOpen={EndingFlowController.IsOpen}");

            SetStatus("Keputusan Akhir · Memilih Studio Lajur & catatan batas kerja");
            var lajurBtn = FindButtonByName("BtnStudioLajur") ?? FindButtonContaining("Studio Lajur");
            if (lajurBtn != null && lajurBtn.interactable) lajurBtn.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.8f);

            var note1Btn = FindButtonByName("BtnNote1") ?? FindButtonContaining("Minta kejelasan");
            if (note1Btn != null && note1Btn.interactable) note1Btn.onClick.Invoke();
            yield return new WaitForSecondsRealtime(1.5f);
            yield return CaptureShot("ending_decision_checked");

            var confirmBtn = FindButtonByName("BtnConfirm") ?? FindButtonContaining("Kunci Keputusan");
            if (confirmBtn != null && confirmBtn.interactable)
            {
                SetStatus("Keputusan Akhir · Mengunci keputusan -> Masuk Epilog Hari 8");
                confirmBtn.onClick.Invoke();
            }
            yield return new WaitForSecondsRealtime(4.2f);
            yield return CaptureShot("ending_epilogue");
            LogAudit($"EPILOGUE STATE: phase={loop?.State?.phase}, ending={loop?.State?.ending}, offerChoice={loop?.State?.offerChoice}");

            var nextRefBtn = FindButtonByName("NextToReflectionBtn") ?? FindButtonContaining("Refleksi");
            if (nextRefBtn != null)
            {
                SetStatus("Epilog · Membuka halaman Refleksi & Catatan Penutup");
                nextRefBtn.onClick.Invoke();
                yield return new WaitForSecondsRealtime(4.2f);
                yield return CaptureShot("ending_reflection");
            }

            var menuBtn = FindButtonByName("MainMenuBtn") ?? FindButtonContaining("Menu Utama");
            if (menuBtn != null)
            {
                SetStatus("Refleksi · Kembali ke Menu Utama");
                menuBtn.onClick.Invoke();
                yield return WaitForScene("MainMenu", 15f);
                yield return new WaitForSecondsRealtime(2.2f);
                yield return CaptureShot("back_to_mainmenu");
            }

            SetStatus($"QA LIVE EPILOG SELESAI · {runtimeErrors.Count} error · {runtimeWarnings.Count} warning");
            LogAudit($"=== EPILOGUE SUMMARY: Errors={runtimeErrors.Count}, Warnings={runtimeWarnings.Count} ===");
            FlushLog();

            yield return new WaitForSecondsRealtime(2.0f);
            Application.Quit();
        }

        IEnumerator SitAndOpenLaptop(CoreLoopDebugUI ui, string status)
        {
            SetStatus(status);
            var laptopInt = FindFirstObjectByType<LaptopInteraction>();
            if (laptopInt != null)
            {
                yield return LookAndWalkTo(laptopInt.transform, 1.6f, 2.5f);

                // Find desk seat if laptop requires seated
                if (laptopInt.requireSeated && SeatInteraction.Current == null)
                {
                    var seats = FindObjectsByType<SeatInteraction>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                    SeatInteraction deskSeat = null;
                    float bestDist = float.PositiveInfinity;
                    foreach (var s in seats)
                    {
                        if (s.pose == SeatInteraction.Pose.Kasur) continue;
                        float d = Vector3.Distance(s.transform.position, laptopInt.transform.position);
                        if (d < bestDist) { bestDist = d; deskSeat = s; }
                    }
                    if (deskSeat != null)
                    {
                        deskSeat.Sit();
                        yield return new WaitForSecondsRealtime(1.2f);
                    }
                }

                laptopInt.Open();
                yield return new WaitForSecondsRealtime(1.0f);
            }
        }

        void CloseLaptopAndStand(CoreLoopDebugUI ui)
        {
            if (ui != null && ui.QaIsPanelOpen) ui.QaClosePanel();
            var laptopInt = FindFirstObjectByType<LaptopInteraction>();
            if (laptopInt != null && LaptopInteraction.AnyOpen) laptopInt.Close();
            if (SeatInteraction.Current != null) SeatInteraction.Current.StandUp();
        }

        IEnumerator SleepViaMenu(string status, SleepTarget target, bool captureFirst)
        {
            var loop = GameLoopController.Instance;
            if (loop == null || loop.Engine == null) yield break;
            var preview = loop.Engine.GetSleepPreview(target);
            if (!preview.IsAvailable) yield break;

            SetStatus(status);
            var bedObj = GameObject.Find("SM_Kasur");
            if (captureFirst && bedObj != null)
                yield return LookAndWalkTo(bedObj.transform, 1.8f, 2.0f);

            var sleep = FindFirstObjectByType<SleepMenuController>();
            if (sleep != null)
            {
                sleep.OpenDialog();
                yield return new WaitForSecondsRealtime(captureFirst ? 1.8f : 0.7f);
                if (captureFirst) yield return CaptureShot("sleep_menu");

                string btnKeyword = target == SleepTarget.UntilNoon ? "Siang"
                    : target == SleepTarget.UntilNight ? "Malam"
                    : "Pagi";
                var btn = FindButtonContaining(btnKeyword);
                if (btn != null && btn.interactable)
                {
                    btn.onClick.Invoke();
                    // Wait for SleepRoutine fade & completion
                    float wait = 0f;
                    while ((SleepMenuController.IsSleeping || SleepMenuController.IsOpen) && wait < 8f)
                    {
                        wait += Time.unscaledDeltaTime;
                        yield return null;
                    }
                    yield return new WaitForSecondsRealtime(0.5f);
                    yield break;
                }
                sleep.CloseDialog();
            }

            // Fallback direct engine call if button unavailable
            loop.Engine.SleepUntil(target);
            yield return new WaitForSecondsRealtime(0.6f);
        }

        void OnGUI()
        {
            if (pillBg == null)
            {
                pillBg = new Texture2D(1, 1);
                pillBg.SetPixel(0, 0, new Color(0.08f, 0.11f, 0.10f, 0.84f));
                pillBg.Apply();
            }
            if (pillStyle == null)
            {
                pillStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    padding = new RectOffset(14, 14, 5, 5)
                };
                pillStyle.normal.textColor = new Color(0.96f, 0.92f, 0.84f, 1f);
                pillStyle.normal.background = pillBg;
            }

            float w = Mathf.Min(Screen.width - 40f, 700f);
            var rect = new Rect((Screen.width - w) * 0.5f, 8f, w, 28f);
            GUI.depth = -1000;
            GUI.Label(rect, $"QA LIVE  ·  {currentStatus}", pillStyle);
        }
    }
}
#endif
