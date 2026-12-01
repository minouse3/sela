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
using SELA.Narrative;

namespace SELA.UI.Toolkit
{
    /// <summary>
    /// End-to-end visual + interactive gameplay test suite for ALL Figma v3 UI Toolkit screens & features.
    /// Captures live 3D + UI Toolkit composites and asserts actual runtime state transitions.
    /// </summary>
    public class SelaUiToolkitVisualVerifier : MonoBehaviour
    {
        public const string PrefKey = "SELA_RUN_VISUAL_VERIFY_MODE";
        static string OutputDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "SelaUiVerify"));

        int passCount;
        int failCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            string mode = EditorPrefs.GetString(PrefKey, "");
            if (string.IsNullOrEmpty(mode)) return;

            if (FindFirstObjectByType<SelaUiToolkitVisualVerifier>() != null) return;
            var go = new GameObject("SELA_VisualVerifier");
            DontDestroyOnLoad(go);
            var runner = go.AddComponent<SelaUiToolkitVisualVerifier>();
            runner.StartCoroutine(runner.RunMode(mode));
        }

        void Assert(bool cond, string label, StringBuilder log)
        {
            if (cond)
            {
                passCount++;
                log.AppendLine($"[PASS] {label}");
            }
            else
            {
                failCount++;
                log.AppendLine($"[FAIL] {label}");
                Debug.LogError($"[SelaUiToolkitVisualVerifier] FAIL: {label}");
            }
        }

        IEnumerator RunMode(string mode)
        {
            Application.runInBackground = true;
            Directory.CreateDirectory(OutputDir);
            string logPath = Path.Combine(OutputDir, $"report_{mode}.txt");
            var log = new StringBuilder();
            log.AppendLine($"=== SELA v3 Visual + Gameplay Verification === Mode={mode} Scene={SceneManager.GetActiveScene().name}");

            yield return null;
            yield return null;

            int savedScaleIdx = GameSettings.TextScaleIndex;
            GameSettings.TextScaleIndex = 0; // Verify default 100% layout cleanly

            if (mode == "mainmenu")
                yield return CaptureMainMenuFlow(log);
            else if (mode == "gameplay")
                yield return CaptureGameplayFlow(log);
            else if (mode == "rift")
                yield return CaptureRiftFlow(log);
            else if (mode == "mainmenu_and_rift")
            {
                yield return CaptureMainMenuFlow(log);
                SceneManager.LoadScene("Kos_RetakanSatu");
                yield return new WaitForSecondsRealtime(0.4f);
                yield return CaptureRiftFlow(log);
            }

            GameSettings.TextScaleIndex = savedScaleIdx;
            GameSettings.Save();

            log.AppendLine($"SUMMARY: PASS={passCount} FAIL={failCount}");
            File.WriteAllText(logPath, log.ToString());
            EditorPrefs.SetString(PrefKey, "");
            Debug.Log($"[SelaUiToolkitVisualVerifier] Finished mode={mode} PASS={passCount} FAIL={failCount} -> {OutputDir}");
            yield return new WaitForSecondsRealtime(0.2f);
            EditorApplication.isPlaying = false;
        }

        IEnumerator CaptureMainMenuFlow(StringBuilder log)
        {
            var mm = FindFirstObjectByType<SelaMainMenuToolkitController>();
            var doc = mm != null ? mm.GetComponent<UIDocument>() : null;
            Assert(mm != null && doc != null, "MainMenu Toolkit controller & UIDocument mounted", log);
            if (mm == null || doc == null) yield break;

            yield return new WaitForSecondsRealtime(0.45f);

            var save = new SaveSystem();
            string[] backups = BackupManualSaves(save);

            // 1. Main Menu WITHOUT saves (01B)
            mm.EditorVerifyCloseAll();
            yield return WaitFrames(3);
            Assert(SelaFigmaUiRuntime.FindLabelExact(doc.rootVisualElement, "Lanjutkan") == null, "01B hides Lanjutkan when 0 saves", log);
            Assert(SelaFigmaUiRuntime.FindLabelExact(doc.rootVisualElement, "Muat Simpanan") == null, "01B hides Muat Simpanan when 0 saves", log);
            yield return CaptureComposite(doc, "01B_mainmenu_nosave.png", log);

            // Create 2 manual saves
            var st1 = new GameState { day = 3, currentHour = 14, session = SessionType.Siang, energy = 3, pressure = 2, hasE1 = true };
            save.SaveManualSlot(1, st1);
            var st2 = new GameState { day = 1, currentHour = 18, session = SessionType.Malam, energy = 2, pressure = 1 };
            save.SaveManualSlot(2, st2);

            // 2. Main Menu WITH saves (01)
            mm.EditorVerifyCloseAll();
            yield return WaitFrames(3);
            Assert(SelaFigmaUiRuntime.FindLabelExact(doc.rootVisualElement, "Lanjutkan") != null, "01 shows Lanjutkan when saves exist", log);
            Assert(SelaFigmaUiRuntime.FindLabelExact(doc.rootVisualElement, "Muat Simpanan") != null, "01 shows Muat Simpanan when saves exist", log);
            yield return CaptureComposite(doc, "01_mainmenu_withsave.png", log);

            // 3. Load Save modal (02)
            mm.EditorVerifyOpenLoad();
            yield return WaitFrames(3);
            Assert(SelaFigmaUiRuntime.FindLabelContaining(doc.rootVisualElement, "2 dari 3 slot") != null, "02 Load modal shows 2/3 filled count", log);
            yield return CaptureComposite(doc, "02_mainmenu_load.png", log);

            // 4. Delete Slot Confirm modal (02C)
            mm.EditorVerifyShowDeleteConfirm();
            yield return WaitFrames(3);
            Assert(SelaFigmaUiRuntime.FindLabelContaining(doc.rootVisualElement, "KONFIRMASI HAPUS") != null, "02C Delete confirm modal displayed", log);
            yield return CaptureComposite(doc, "02C_confirm_delete.png", log);

            // 5. Settings modal (04)
            mm.EditorVerifyOpenSettings();
            yield return WaitFrames(3);
            Assert(SelaFigmaUiRuntime.FindLabelExact(doc.rootVisualElement, "Volume Utama") != null, "04 Settings shows Volume Utama", log);
            Assert(SelaFigmaUiRuntime.FindLabelExact(doc.rootVisualElement, "Volume Musik") != null, "04 Settings shows Volume Musik", log);
            Assert(SelaFigmaUiRuntime.FindLabelExact(doc.rootVisualElement, "Volume SFX") != null, "04 Settings shows Volume SFX", log);
            yield return CaptureComposite(doc, "04_mainmenu_settings.png", log);

            // 6. Credits modal (04B)
            mm.EditorVerifyOpenCredits();
            yield return WaitFrames(3);
            Assert(SelaFigmaUiRuntime.FindLabelContaining(doc.rootVisualElement, "KELOMPOK VI") != null, "04B Credits shows Kelompok VI", log);
            yield return CaptureComposite(doc, "04B_mainmenu_credits.png", log);

            // 7. Content Notice (03)
            mm.EditorVerifyOpenNotice();
            yield return WaitFrames(3);
            Assert(SelaFigmaUiRuntime.FindLabelContaining(doc.rootVisualElement, "Atur Kenyamanan") != null, "03 Content Notice displayed", log);
            yield return CaptureComposite(doc, "03_mainmenu_notice.png", log);

            RestoreManualSaves(save, backups);
        }

        IEnumerator CaptureGameplayFlow(StringBuilder log)
        {
            var gp = FindFirstObjectByType<SelaGameplayToolkitController>();
            var doc = gp != null ? gp.GetComponent<UIDocument>() : null;
            var loop = GameLoopController.Instance;
            var debugUi = FindFirstObjectByType<CoreLoopDebugUI>();
            var pause = PauseMenuController.Instance;
            var sleep = SleepMenuController.Instance;

            Assert(gp != null && doc != null && loop != null && debugUi != null, "Gameplay controllers mounted", log);
            if (gp == null || doc == null || loop == null || debugUi == null) yield break;

            var save = loop.Engine.Save;
            string[] backups = BackupManualSaves(save);

            yield return WaitFrames(4);

            // 06. HUD Free Roam
            yield return CaptureComposite(doc, "06_hud_freeroam.png", log);

            // 05. Pause Menu WITH 0 saves -> Verify BOTH Simpan Permainan & Muat Simpanan visible!
            pause?.Pause();
            yield return WaitFrames(3);
            Assert(gp.EditorVerifyPauseSaveButton != null && gp.EditorVerifyPauseSaveButton.style.display != DisplayStyle.None,
                "05 Pause shows Simpan Permainan in FreeRoam", log);
            Assert(gp.EditorVerifyPauseLoadButton != null && gp.EditorVerifyPauseLoadButton.style.display != DisplayStyle.None,
                "05 Pause ALWAYS shows Muat Simpanan (even with 0 saves)", log);
            Assert(gp.EditorVerifyPauseLoadButton.text.Contains("Kosong") && !gp.EditorVerifyPauseLoadButton.enabledSelf,
                "05 Pause Muat Simpanan disabled + labeled (Kosong) when 0 saves", log);

            // Perform real Manual Save into Slot 1 and check Pause updates!
            var saveRes = loop.Engine.SaveManualSlot(1);
            Assert(saveRes.Success && save.GetManualSlots()[0].HasSave, "Manual Save Slot 1 persisted to disk", log);

            // Capture 05 Pause with active Save & Load
            pause?.Resume();
            yield return WaitFrames(2);
            pause?.Pause();
            yield return WaitFrames(3);
            Assert(gp.EditorVerifyPauseLoadButton.enabledSelf && gp.EditorVerifyPauseLoadButton.text == "Muat Simpanan",
                "05 Pause Muat Simpanan enabled after manual save", log);
            yield return CaptureComposite(doc, "05_pause.png", log);

            // 05B. Standalone Log Dialog with SELA---Item---LogEntry
            loop.State.dialogueLog.Add(new DialogueLogEntry("Dita", "Gimana tawaran yang masuk? Sudah kamu bandingkan isinya satu-satu?"));
            loop.State.dialogueLog.Add(new DialogueLogEntry("Raka", "Studio Lajur lebih jelas jam kerjanya, tapi aku cek dulu kontraknya."));
            loop.State.dialogueLog.Add(new DialogueLogEntry("Ibu", "Tiket bus tanggal 8 pagi sudah Ibu belikan, Nak. Jangan lupa makan."));
            gp.EditorVerifyOpenPauseLog();
            yield return WaitFrames(3);
            Assert(doc.rootVisualElement.Query(className: "sela-item-logentry").ToList().Count >= 3,
                "05B Log Dialog instantiates SELA---Item---LogEntry dynamically", log);
            yield return CaptureComposite(doc, "05B_pause_log.png", log);
            gp.EditorVerifyClosePauseLog();
            yield return WaitFrames(2);

            // 02B. Save Manual modal from Pause + 02C Overwrite Confirm
            gp.EditorVerifyOpenSaveModal();
            yield return WaitFrames(3);
            yield return CaptureComposite(doc, "02B_pause_save.png", log);

            gp.EditorVerifyShowOverwriteConfirm(1);
            yield return WaitFrames(3);
            Assert(SelaFigmaUiRuntime.FindLabelContaining(doc.rootVisualElement, "KONFIRMASI TIMPA") != null,
                "02C Overwrite Confirm modal displayed for occupied Slot 1", log);
            yield return CaptureComposite(doc, "02C_confirm_overwrite.png", log);
            gp.EditorVerifyCloseSaveLoad();
            pause?.Resume();
            yield return WaitFrames(3);

            // 15A/15B/15C. Phone (Beranda -> Kotak Masuk -> Chat Ibu)
            debugUi.EditorVerifyOpenPhone(0);
            yield return WaitFrames(3);
            Assert(SelaFigmaUiRuntime.FindLabelContaining(doc.rootVisualElement, "PONSEL RAKA") != null, "15A Phone Beranda displayed", log);
            yield return CaptureComposite(doc, "15A_phone_home.png", log);

            debugUi.ToolkitSetPhonePage(1);
            yield return WaitFrames(3);
            Assert(SelaFigmaUiRuntime.FindLabelExact(doc.rootVisualElement, "Pesan") != null, "15B Phone Kotak Masuk displayed", log);
            yield return CaptureComposite(doc, "15B_phone_inbox.png", log);

            debugUi.ToolkitSetPhonePage(2);
            yield return WaitFrames(3);
            Assert(loop.State.IsPhoneMessageRead(PhoneContact.Mother, loop.State.day),
                "15C Opening Ibu chat marks today's mother message read", log);
            yield return CaptureComposite(doc, "15C_phone_chat.png", log);
            debugUi.ToolkitClosePanel();
            yield return WaitFrames(2);

            // 11. Papan Bukti -> 09 Confirm Activity -> Execute E1 progress 1/2 & 2/2!
            debugUi.ToolkitOpenStation("EvidenceBoard");
            yield return WaitFrames(3);
            yield return CaptureComposite(doc, "11_board.png", log);

            var e1Req = new ActivityRequest(ActivityType.ImproveUiExample);
            debugUi.ToolkitRequestActivity(e1Req);
            yield return WaitFrames(3);
            yield return CaptureComposite(doc, "09_confirm_activity.png", log);

            debugUi.ToolkitStartPendingActivity();
            yield return WaitFrames(2);
            Assert(loop.State.e1Progress == 1, "Executing E1 stage 1 increments e1Progress to 1", log);
            debugUi.ToolkitStartActivityDirect(e1Req);
            yield return WaitFrames(2);
            Assert(loop.State.hasE1, "Executing E1 stage 2 unlocks E1", log);
            loop.Engine.UpdateCvDraft(loop.State.cvDraft.claim1, loop.State.cvDraft.claim2, true, loop.State.cvDraft.attachE2);
            Assert(loop.State.cvDraft.attachE1, "Attaching E1 updates CV draft cleanly", log);
            debugUi.ToolkitClosePanel();
            yield return WaitFrames(2);

            // 12. Kalender & 13. Catatan Raka
            debugUi.ToolkitOpenStation("Calendar");
            yield return WaitFrames(3);
            yield return CaptureComposite(doc, "12_calendar.png", log);
            debugUi.ToolkitClosePanel();
            yield return WaitFrames(2);

            debugUi.ToolkitOpenStation("Notes");
            yield return WaitFrames(3);
            yield return CaptureComposite(doc, "13_notes.png", log);
            debugUi.ToolkitClosePanel();
            yield return WaitFrames(2);

            // 16. Laptop Home -> 18A CV Builder (test live claim toggle + A4 preview!)
            debugUi.EditorVerifyOpenLaptop(0);
            yield return WaitFrames(3);
            yield return CaptureComposite(doc, "16_laptop_home.png", log);

            debugUi.ToolkitSetLaptopPage(2);
            yield return WaitFrames(3);
            // Toggle Claim 1 to Exaggerated & verify A4 preview updates live!
            loop.Engine.UpdateCvDraft(ClaimChoice.Exaggerated, ClaimChoice.Honest, true, false);
            gp.EditorVerifyForceRefresh();
            yield return WaitFrames(3);
            var previewC1 = doc.rootVisualElement.Q<Label>(className: "previewclaim1-vars");
            Assert(previewC1 != null && previewC1.text.Contains("Berlebih"), "18A CV Builder live A4 preview updates on Exaggerated claim", log);
            // Reset to Honest for clean screenshot
            loop.Engine.UpdateCvDraft(ClaimChoice.Honest, ClaimChoice.Honest, true, false);
            gp.EditorVerifyForceRefresh();
            yield return WaitFrames(3);
            Assert(previewC1 != null && previewC1.text.Contains("Merapikan antarmuka"), "18A CV Builder live A4 preview updates back to Honest", log);
            yield return CaptureComposite(doc, "18A_laptop_cv.png", log);

            // 17. KerjaLokal.id -> Verify & Submit Application Studio Lajur!
            loop.State.day = 2;
            loop.State.currentHour = 8;
            loop.State.energy = 4;
            loop.State.pressure = 1;
            debugUi.ToolkitSetLaptopPage(1);
            yield return WaitFrames(3);
            var verRes = loop.Engine.ExecuteActivity(new ActivityRequest(ActivityType.VerifyCompany, CompanyId.StudioLajur));
            Assert(verRes.Executed && loop.State.GetVerification(CompanyId.StudioLajur).isVerified, "17 Verify Studio Lajur succeeds", log);
            var appRes = loop.Engine.ExecuteActivity(new ActivityRequest(ActivityType.SubmitApplication, CompanyId.StudioLajur));
            Assert(appRes.Executed && loop.State.applicationA.status == ApplicationStatus.Scheduled, "17 Submit Application schedules Studio Lajur interview", log);
            gp.EditorVerifyForceRefresh();
            yield return WaitFrames(3);
            yield return CaptureComposite(doc, "17_laptop_jobs.png", log);

            // 18B. Email Kerja (dynamic SELA---Item---WorkEmail list!)
            loop.State.day = 4; // also unlock Akses Prima email so multiple WorkEmail items populate!
            debugUi.ToolkitSetLaptopPage(3);
            gp.EditorVerifyForceRefresh();
            yield return WaitFrames(3);
            int emailCount = doc.rootVisualElement.Query(className: "sela-item-workemail").ToList().Count;
            Assert(emailCount >= 2, $"18B Email Kerja instantiates {emailCount} SELA---Item---WorkEmail cards", log);
            yield return CaptureComposite(doc, "18B_laptop_email.png", log);

            // 19. Wawancara Video Call (Nara / Studio Lajur)
            debugUi.EditorVerifyOpenInterview(CompanyId.StudioLajur);
            gp.EditorVerifyForceRefresh();
            yield return WaitFrames(3);
            Assert(SelaFigmaUiRuntime.FindLabelContaining(doc.rootVisualElement, "STUDIO LAJUR") != null, "19 Interview shows Studio Lajur live header", log);
            yield return CaptureComposite(doc, "19_laptop_interview.png", log);
            debugUi.ToolkitClosePanel();
            yield return WaitFrames(2);

            // 10. Dialog 3D — Dita Kamar 06 (dynamic SELA---Item---DialogueChoice!)
            debugUi.EditorVerifyOpenDita();
            gp.EditorVerifyForceRefresh();
            yield return WaitFrames(3);
            Assert(doc.rootVisualElement.Query(className: "sela-item-dialoguechoice").ToList().Count >= 1,
                "10 Dita 3D Dialogue instantiates SELA---Item---DialogueChoice rows", log);
            yield return CaptureComposite(doc, "10_dialog_dita.png", log);
            debugUi.ToolkitClosePanel();
            yield return WaitFrames(2);

            // 08. Sleep Menu (with scheduled interview -> GUGUR stamp!) + 08B Wake Transition
            loop.State.day = 2;
            loop.State.currentHour = 9;
            loop.State.applicationA.status = ApplicationStatus.Scheduled;
            loop.State.applicationA.interviewDay = 2;
            sleep?.OpenDialog();
            yield return WaitFrames(3);
            yield return CaptureComposite(doc, "08_sleep.png", log);
            // Trigger real sleep transition until noon & capture 08B Wake card!
            sleep?.ChooseSleep(SleepTarget.UntilNoon);
            yield return new WaitForSecondsRealtime(0.45f);
            yield return CaptureComposite(doc, "08B_sleep_transition.png", log);
            yield return new WaitForSecondsRealtime(1.1f);
            Assert(loop.State.currentHour == 12 && !SleepMenuController.IsSleeping, "08/08B Sleep transition advances hour to 12:00 cleanly", log);

            // 09B. Jeda Singkat 6/6 -> ResolveJeda()
            loop.State.pressure = 6;
            loop.State.phase = GamePhase.AwaitingJeda;
            yield return WaitFrames(3);
            yield return CaptureComposite(doc, "09B_jeda_6_6.png", log);
            loop.Engine.ResolveJeda();
            yield return WaitFrames(2);
            Assert(loop.State.phase == GamePhase.FreeRoam && loop.State.pressure == 4, "09B ResolveJeda reduces pressure 6 -> 4 and returns to FreeRoam", log);

            // 14. Map Tawaran
            loop.State.day = 5;
            loop.State.applicationA.status = ApplicationStatus.Offered;
            loop.State.offerChoice = OfferChoice.StudioLajur;
            debugUi.ToolkitOpenStation("BagAndOffers");
            yield return WaitFrames(3);
            Assert(SelaFigmaUiRuntime.FindLabelContaining(doc.rootVisualElement, "MAP TAWARAN") != null, "14 Map Tawaran displayed", log);
            yield return CaptureComposite(doc, "14_offers.png", log);
            debugUi.ToolkitClosePanel();
            yield return WaitFrames(2);

            // 20. Keputusan Akhir + 20B Modal Risiko Akses Prima + 21 Epilog + 22 Refleksi
            loop.State.phase = GamePhase.FinalDecision;
            loop.State.offerChoice = OfferChoice.AksesPrima;
            gp.EditorVerifyForceRefresh();
            yield return WaitFrames(4);
            yield return CaptureComposite(doc, "20_ending_decision.png", log);

            gp.EditorVerifyShowRiskModal(true);
            yield return WaitFrames(4);
            Assert(SelaFigmaUiRuntime.FindLabelContaining(doc.rootVisualElement, "Tawaran Akses Prima Berisiko") != null,
                "20B Modal Risiko Akses Prima displayed cleanly", log);
            yield return CaptureComposite(doc, "20B_ending_risk_modal.png", log);

            gp.EditorVerifyShowRiskModal(false);
            loop.Engine.SetOfferChoice(OfferChoice.StudioLajur);
            loop.Engine.SetDecisionNote(DecisionNoteType.WorkMentoringAndScope);
            loop.Engine.ConfirmFinalDecision();
            yield return WaitFrames(4);
            Assert(loop.State.phase == GamePhase.Epilogue, "21 Epilogue entered after ConfirmFinalDecision", log);
            yield return CaptureComposite(doc, "21_ending_epilogue.png", log);

            gp.EditorVerifyShowReflection();
            yield return WaitFrames(4);
            Assert(SelaFigmaUiRuntime.FindLabelContaining(doc.rootVisualElement, "bukan alat diagnosis") != null,
                "22 Reflection shows official ReflectionDisclaimer text", log);
            Assert(SelaFigmaUiRuntime.FindLabelContaining(doc.rootVisualElement, "konselor kampus") != null,
                "22 Reflection shows official ReflectionSupport text", log);
            yield return CaptureComposite(doc, "22_ending_reflection.png", log);

            RestoreManualSaves(save, backups);
        }

        IEnumerator CaptureRiftFlow(StringBuilder log)
        {
            var gp = FindFirstObjectByType<SelaGameplayToolkitController>();
            var doc = gp != null ? gp.GetComponent<UIDocument>() : null;
            var pause = PauseMenuController.Instance;

            Assert(gp != null && doc != null, "Rift scene Toolkit controller mounted", log);
            if (gp == null || doc == null) yield break;

            yield return WaitFrames(4);
            yield return CaptureComposite(doc, "07_hud_rift.png", log);

            pause?.Pause();
            yield return WaitFrames(3);
            Assert(gp.EditorVerifyPauseSaveButton == null || gp.EditorVerifyPauseSaveButton.style.display == DisplayStyle.None,
                "05 Rift Pause hides Simpan Permainan during Rift", log);
            Assert(SelaFigmaUiRuntime.FindButtonContaining(doc.rootVisualElement, "Lewati Adegan Retakan") != null,
                "05 Rift Pause shows Lewati Adegan Retakan button", log);
            yield return CaptureComposite(doc, "05_pause_rift.png", log);
            pause?.Resume();
        }

        static string[] BackupManualSaves(SaveSystem save)
        {
            var backups = new string[SaveSystem.ManualSlotCount];
            for (int s = 1; s <= SaveSystem.ManualSlotCount; s++)
            {
                string p = save.GetManualSlotPath(s);
                if (File.Exists(p))
                {
                    backups[s - 1] = File.ReadAllText(p);
                    File.Delete(p);
                }
            }
            return backups;
        }

        static void RestoreManualSaves(SaveSystem save, string[] backups)
        {
            for (int s = 1; s <= SaveSystem.ManualSlotCount; s++)
            {
                string p = save.GetManualSlotPath(s);
                if (backups[s - 1] != null) File.WriteAllText(p, backups[s - 1]);
                else if (File.Exists(p)) File.Delete(p);
            }
        }

        IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        IEnumerator CaptureComposite(UIDocument doc, string fileName, StringBuilder log)
        {
            const int w = 1280;
            const int h = 720;

            var camRt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var uiRt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            camRt.Create();
            uiRt.Create();

            var ps = doc.panelSettings;
            var prevUiRt = ps.targetTexture;
            ps.targetTexture = uiRt;

            EditorApplication.QueuePlayerLoopUpdate();
            yield return null;
            EditorApplication.QueuePlayerLoopUpdate();
            yield return null;

            var cam = Camera.main;
            if (cam != null)
            {
                var prevCamRt = cam.targetTexture;
                cam.targetTexture = camRt;
                cam.Render();
                cam.targetTexture = prevCamRt;
            }

            var camTex = ReadRT(camRt, w, h);
            var uiTex = ReadRT(uiRt, w, h);

            ps.targetTexture = prevUiRt;

            var camPixels = camTex.GetPixels32();
            var uiPixels = uiTex.GetPixels32();
            var outPixels = new Color32[camPixels.Length];

            for (int i = 0; i < outPixels.Length; i++)
            {
                var bg = camPixels[i];
                var fg = uiPixels[i];
                float a = fg.a / 255f;
                byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(fg.r + bg.r * (1f - a)), 0, 255);
                byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(fg.g + bg.g * (1f - a)), 0, 255);
                byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(fg.b + bg.b * (1f - a)), 0, 255);
                outPixels[i] = new Color32(r, g, b, 255);
            }

            var finalTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            finalTex.SetPixels32(outPixels);
            finalTex.Apply();

            string outPath = Path.Combine(OutputDir, fileName);
            File.WriteAllBytes(outPath, finalTex.EncodeToPNG());
            log.AppendLine($"CAPTURED: {fileName}");

            Destroy(camTex);
            Destroy(uiTex);
            Destroy(finalTex);
            camRt.Release();
            uiRt.Release();
            Destroy(camRt);
            Destroy(uiRt);
        }

        static Texture2D ReadRT(RenderTexture rt, int w, int h)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }
    }
}
#endif
