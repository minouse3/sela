using System.IO;
using NUnit.Framework;
using SELA.Core;
using SELA.Narrative;

namespace SELA.Core.Tests
{
    public class CoreLoopTests
    {
        string tempSaveDir;
        SaveSystem saveSystem;
        GameLoopEngine engine;

        [SetUp]
        public void SetUp()
        {
            tempSaveDir = Path.Combine(Path.GetTempPath(), "SELA_CoreTests_" + System.Guid.NewGuid().ToString("N"));
            saveSystem = new SaveSystem(tempSaveDir);
            engine = new GameLoopEngine(saveSystem);
            engine.StartNewGame(saveInitialCheckpoints: true);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(tempSaveDir))
                Directory.Delete(tempSaveDir, true);
        }

        [Test]
        public void PhoneThreads_TrackEachSenderAndDayAcrossAutosaveAndCheckpoint()
        {
            Assert.IsFalse(engine.State.IsPhoneMessageRead(PhoneContact.Mother, 1));
            Assert.IsTrue(engine.MarkPhoneThreadRead(PhoneContact.Dita));
            Assert.IsFalse(engine.State.readOpeningMotherMessage);
            Assert.IsTrue(engine.State.IsPhoneMessageRead(PhoneContact.Dita, 1));

            Assert.IsTrue(engine.MarkPhoneThreadRead(PhoneContact.Mother));
            Assert.IsTrue(engine.State.readOpeningMotherMessage);
            Assert.IsFalse(engine.MarkPhoneThreadRead(PhoneContact.Mother));
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilNight).Executed);
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilMorning).Executed);
            Assert.IsFalse(engine.State.IsPhoneMessageRead(PhoneContact.Mother, 2));
            Assert.IsTrue(engine.MarkPhoneThreadRead(PhoneContact.Mother));

            var resumed = new GameLoopEngine(saveSystem);
            Assert.IsTrue(resumed.LoadAutosave().Success);
            Assert.IsTrue(resumed.State.IsPhoneMessageRead(PhoneContact.Mother, 2));
            Assert.IsTrue(resumed.State.IsPhoneMessageRead(PhoneContact.Dita, 1));
            Assert.IsFalse(resumed.State.IsPhoneMessageRead(PhoneContact.Dita, 2));
            Assert.IsTrue(resumed.LoadDayStartCheckpoint().Success);
            Assert.IsFalse(resumed.State.IsPhoneMessageRead(PhoneContact.Mother, 2));
            Assert.IsTrue(resumed.State.IsPhoneMessageRead(PhoneContact.Mother, 1));
        }

        [Test]
        public void PhoneThreads_HonorOpeningMilestoneFromOlderSave()
        {
            File.WriteAllText(saveSystem.AutosavePath,
                "{\"saveVersion\":2,\"day\":2,\"currentHour\":8,\"readOpeningMotherMessage\":true}");

            Assert.IsTrue(engine.LoadAutosave().Success);
            Assert.IsTrue(engine.State.IsPhoneMessageRead(PhoneContact.Mother, 1));
            Assert.IsFalse(engine.State.IsPhoneMessageRead(PhoneContact.Mother, 2));
            Assert.IsFalse(engine.State.IsPhoneMessageRead(PhoneContact.Dita, 1));
        }

        [Test]
        public void CalmPlaythrough_KeepsPressureLow_AvoidsAllRifts_AndReachesPulangEnding()
        {
            for (int day = 1; day <= 7; day++)
            {
                Assert.AreEqual(day, engine.State.day);
                Assert.AreEqual(GameState.StartHour, engine.State.currentHour);
                Assert.AreEqual(SessionType.Pagi, engine.State.session);

                // 08:00 -> 10:00 (Pagi), 10:00 -> 12:00 (Siang), 12:00 -> 14:00 (Siang),
                // 14:00 -> 16:00 (Siang), 16:00 -> 18:00 (Malam) -> Sleep early!
                Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.Rest)).Executed);
                Assert.AreEqual(10, engine.State.currentHour);
                Assert.AreEqual(SessionType.Pagi, engine.State.session);

                Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.Rest)).Executed);
                Assert.AreEqual(12, engine.State.currentHour);
                Assert.AreEqual(SessionType.Siang, engine.State.session);

                Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.Shower)).Executed); // 12->13
                Assert.IsTrue(engine.State.showeredToday);
                Assert.IsFalse(engine.ExecuteActivity(new ActivityRequest(ActivityType.Shower)).Executed); // max 1x/day

                Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.CallDita)).Executed); // 13->15
                Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.Rest)).Executed);     // 15->17
                Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.SitWithoutScreen)).Executed); // 17->18 (Malam)
                Assert.AreEqual(SessionType.Malam, engine.State.session);
                Assert.IsTrue(engine.State.CanSleepNow);

                // Option B: Calm player never hits Tekanan >= 5, so NO Rift triggers!
                Assert.AreEqual(GamePhase.FreeRoam, engine.State.phase);
                Assert.IsFalse(engine.State.IsRiftSolved(1));

                // Sleep early at 18:00 (Days 1-6) or open FinalDecision on Day 7 Malam
                Assert.IsTrue(engine.SleepOrOpenFinalDecision());
            }

            Assert.AreEqual(GamePhase.FinalDecision, engine.State.phase);
            Assert.IsTrue(engine.SetDecisionNote(DecisionNoteType.HomeOrganizeEvidence));
            Assert.IsTrue(engine.ConfirmFinalDecision());
            Assert.AreEqual(EndingType.PulangBukanSelesai, engine.State.ending);
            Assert.AreEqual(GamePhase.Epilogue, engine.State.phase);

            // Continue after epilogue returns to Day 7 pre-finalization state.
            var reload = engine.LoadAutosave();
            Assert.IsTrue(reload.Success);
            Assert.AreEqual(7, engine.State.day);
            Assert.AreEqual(GamePhase.FinalDecision, engine.State.phase);
            Assert.AreEqual(DecisionNoteType.HomeOrganizeEvidence, engine.State.decisionNote);
            Assert.AreEqual(EndingType.None, engine.State.ending);
        }

        [Test]
        public void OptionB_HighPressureTriggersRift_AndSolvingLowersPressureTo3()
        {
            // Day 1: push Tekanan to 5 -> Rift 1 triggers automatically!
            engine.State.pressure = 4;
            engine.State.energy = 2;

            var preview = engine.GetPreview(new ActivityRequest(ActivityType.ImproveUiExample));
            Assert.AreEqual(5, preview.PressureAfter);
            Assert.AreEqual(1, preview.WillTriggerRift);

            var res = engine.ExecuteActivity(new ActivityRequest(ActivityType.ImproveUiExample));
            Assert.IsTrue(res.Executed);
            Assert.AreEqual(1, res.TriggeredRift);
            Assert.AreEqual(GamePhase.InRift, engine.State.phase);
            Assert.AreEqual(1, engine.State.activeRiftIndex);

            // Solving Rift 1 grounds Raka: Tekanan -> 3, Tenaga >= 1.
            Assert.IsTrue(engine.ResolveRift(skippedViaHelp: false));
            Assert.AreEqual(GamePhase.FreeRoam, engine.State.phase);
            Assert.IsTrue(engine.State.IsRiftSolved(1));
            Assert.AreEqual(3, engine.State.pressure);
            Assert.GreaterOrEqual(engine.State.energy, 1);

            // Hitting Tekanan 6 again same day (no Rift eligible) -> Jeda fallback triggers!
            engine.State.pressure = 5;
            engine.State.energy = 1;
            var res2 = engine.ExecuteActivity(new ActivityRequest(ActivityType.SubmitApplication, CompanyId.StudioLajur));
            Assert.IsTrue(res2.Executed);
            Assert.AreEqual(0, res2.TriggeredRift);
            Assert.IsTrue(res2.TriggeredJeda);
            Assert.AreEqual(GamePhase.AwaitingJeda, engine.State.phase);

            Assert.IsTrue(engine.ResolveJeda());
            Assert.AreEqual(4, engine.State.pressure);
            Assert.GreaterOrEqual(engine.State.energy, 1);
            Assert.IsTrue(engine.State.jedaTriggeredToday);
        }

        [Test]
        public void EarlyFinalization2A_AllowedFromDay4ViaFinalPrepSession()
        {
            // Blocked before Day 4
            Assert.IsFalse(engine.ExecuteActivity(new ActivityRequest(ActivityType.FinalPrep)).Executed);

            // On Day 4 with an offer, FinalPrep opens FinalDecision immediately without waiting for Day 7!
            engine.State.day = 4;
            engine.State.currentHour = 10;
            engine.State.applicationA.status = ApplicationStatus.Offered;
            engine.State.ClampStats();

            Assert.IsTrue(engine.SetOfferChoice(OfferChoice.StudioLajur));
            var prepRes = engine.ExecuteActivity(new ActivityRequest(ActivityType.FinalPrep));
            Assert.IsTrue(prepRes.Executed);
            Assert.IsTrue(prepRes.OpenedFinalDecision);
            Assert.AreEqual(GamePhase.FinalDecision, engine.State.phase);
            Assert.AreEqual(12, engine.State.currentHour);

            Assert.IsTrue(engine.SetDecisionNote(DecisionNoteType.WorkMentoringAndScope));
            Assert.IsTrue(engine.ConfirmFinalDecision());
            Assert.AreEqual(EndingType.MulaiDenganBatas, engine.State.ending);
        }

        [Test]
        public void ClockInterviewAt1300_AllowsEarlyStartAndWarnsIfOvershooting()
        {
            // Day 1: complete 2-stage E1 (08->10, 10->12), rest/shower to avoid Rift, attach E1 with exaggerated claim, submit A -> Day 2 13:00 interview.
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.ImproveUiExample)).Executed);
            Assert.IsFalse(engine.State.hasE1);
            Assert.AreEqual(1, engine.State.e1Progress);
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.ImproveUiExample)).Executed);
            Assert.IsTrue(engine.State.hasE1);
            Assert.AreEqual(2, engine.State.e1Progress);

            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.Shower)).Executed); // 12->13, recovers energy & pressure
            engine.UpdateCvDraft(ClaimChoice.Exaggerated, ClaimChoice.Honest, attachE1: true, attachE2: false);
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.SubmitApplication, CompanyId.StudioLajur)).Executed); // 13->15

            // Edit CV draft afterward -> must NOT mutate submitted snapshot
            engine.UpdateCvDraft(ClaimChoice.Honest, ClaimChoice.Honest, attachE1: false, attachE2: false);
            Assert.AreEqual(ClaimChoice.Exaggerated, engine.State.applicationA.snapshotClaim1);
            Assert.IsTrue(engine.State.applicationA.snapshotHasE1);

            // Jump to Day 2 08:00
            engine.State.currentHour = 18;
            engine.State.ClampStats();
            Assert.IsTrue(engine.SleepOrOpenFinalDecision());
            Assert.AreEqual(2, engine.State.day);
            Assert.AreEqual(8, engine.State.currentHour);

            // At 12:00, a 2h activity (12->14) crosses 13:00 and warns of missed interview!
            engine.State.currentHour = 12;
            engine.State.ClampStats();
            var missPreview = engine.GetPreview(new ActivityRequest(ActivityType.VerifyCompany, CompanyId.StudioLajur));
            Assert.IsTrue(missPreview.Availability.WillMissScheduledInterview);

            // Attending interview at 12:00 jumps cleanly to 13:00 -> finishes 15:00 (Siang)
            var intRes = engine.ExecuteActivity(
                new ActivityRequest(ActivityType.AttendInterview, CompanyId.StudioLajur),
                new InterviewInput { CorrectExaggeratedClaims = true, Question1ChoiceIndex = 0, Question2ChoiceIndex = 0 });

            Assert.IsTrue(intRes.Executed);
            Assert.IsTrue(intRes.InterviewOutcome.HasValue && intRes.InterviewOutcome.Value.Offered);
            Assert.AreEqual(15, engine.State.currentHour);
            Assert.AreEqual(SessionType.Siang, engine.State.session);
            Assert.AreEqual(ApplicationStatus.Offered, engine.State.applicationA.status);
        }

        [TestCase(CompanyId.StudioLajur, true, 1, 0, ApplicationStatus.Offered)]
        [TestCase(CompanyId.KoperasiPijar, true, 0, 1, ApplicationStatus.Offered)]
        [TestCase(CompanyId.KoperasiPijar, true, 0, 2, ApplicationStatus.Rejected)]
        [TestCase(CompanyId.StudioLajur, false, 0, 0, ApplicationStatus.Rejected)]
        public void InterviewDialogue_RequiresBothAnswersAndRetainsTheirScoring(
            CompanyId company, bool correctClaim, int firstAnswer, int secondAnswer, ApplicationStatus expectedStatus)
        {
            engine.State.day = 4;
            var app = engine.State.GetApplication(company);
            app.status = ApplicationStatus.Scheduled;
            app.interviewDay = 4;
            app.snapshotClaim1 = ClaimChoice.Exaggerated;
            app.snapshotHasE1 = true;
            app.snapshotHasE2 = true;

            var interview = NarrativeContent.StartInterview(app);
            interview.Session.Advance();
            Assert.IsFalse(interview.Session.Advance(), "The CV correction requires an explicit choice.");
            interview.Session.Advance(correctClaim ? 0 : 1);
            interview.Session.Advance(firstAnswer);
            Assert.IsFalse(interview.Session.Advance(), "The second question cannot use an implicit answer.");
            Assert.IsFalse(interview.TryGetAnswers(out _), "An abandoned interview must not produce a submission.");
            Assert.AreEqual(ApplicationStatus.Scheduled, app.status);
            Assert.AreEqual(GameState.StartHour, engine.State.currentHour);

            interview.Session.Advance(secondAnswer);
            Assert.IsTrue(interview.TryGetAnswers(out var answers));
            var result = engine.ExecuteActivity(new ActivityRequest(ActivityType.AttendInterview, company), answers);
            Assert.IsTrue(result.Executed);
            Assert.AreEqual(expectedStatus, app.status);
            Assert.AreEqual(correctClaim, app.claimsCorrectedInInterview);
            Assert.AreEqual(15, engine.State.currentHour);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DitaDialogue_PresentsTheSelectedReplyBeforeFinishing(bool wantsToBeHeard)
        {
            var session = NarrativeContent.StartDitaConversation(alreadyTalkedToday: false);
            Assert.IsFalse(session.WillFinishOnAdvance);
            session.Advance();
            session.Advance(wantsToBeHeard ? 1 : 0);
            Assert.IsFalse(session.IsComplete);
            StringAssert.Contains(wantsToBeHeard ? "Cerita aja" : "bagian yang kamu kerjakan", session.Current.Text);
            Assert.IsTrue(session.WillFinishOnAdvance);
            session.Advance();
            Assert.IsTrue(session.IsComplete);
        }

        [Test]
        public void DialogueLog_SavesOnlyTheLinesSeenAndTheAnswerChosen()
        {
            var dialogue = NarrativeContent.StartDitaConversation(alreadyTalkedToday: false);
            dialogue.RecordTo(engine.State.dialogueLog);
            var opening = dialogue.Current.Text;
            dialogue.Advance();
            var prompt = dialogue.Current.Text;
            var answer = dialogue.Current.ChoiceAt(1).Text;
            var unchosenAnswer = dialogue.Current.ChoiceAt(0).Text;
            Assert.IsFalse(dialogue.Advance(99));
            Assert.IsTrue(dialogue.Advance(1));
            var reply = dialogue.Current.Text;
            dialogue.Advance();

            Assert.IsTrue(saveSystem.SaveAutosave(engine.State).Success);
            Assert.IsTrue(engine.LoadAutosave().Success);
            var entries = engine.State.dialogueLog;
            Assert.AreEqual(4, entries.Count);
            Assert.AreEqual(opening, entries[0].text);
            Assert.AreEqual(prompt, entries[1].text);
            Assert.AreEqual("Raka", entries[2].speaker);
            Assert.AreEqual(answer, entries[2].text);
            Assert.AreNotEqual(unchosenAnswer, entries[2].text);
            Assert.AreEqual(reply, entries[3].text);
        }

        [Test]
        public void DialogueLog_CanStartRecordingFromAnOlderSave()
        {
            File.WriteAllText(saveSystem.AutosavePath, "{\"saveVersion\":2,\"day\":2,\"currentHour\":8}");
            Assert.IsTrue(engine.LoadAutosave().Success);
            var dialogue = NarrativeContent.StartDitaConversation(alreadyTalkedToday: false);
            dialogue.RecordTo(engine.State.dialogueLog);
            Assert.AreEqual(dialogue.Current.Text, engine.State.dialogueLog[0].text);
        }

        [Test]
        public void MandiAction3A_Relieves2PressureAndIsOncePerDay()
        {
            engine.State.pressure = 4;
            engine.State.energy = 1;

            var res = engine.ExecuteActivity(new ActivityRequest(ActivityType.Shower));
            Assert.IsTrue(res.Executed);
            Assert.AreEqual(9, engine.State.currentHour); // 1 jam
            Assert.AreEqual(3, engine.State.energy);      // +2
            Assert.AreEqual(3, engine.State.pressure);    // -1
            Assert.IsTrue(engine.State.showeredToday);

            // Cannot shower twice on same day
            Assert.IsFalse(engine.ExecuteActivity(new ActivityRequest(ActivityType.Shower)).Executed);
        }

        [Test]
        public void GrindingE0_RequiresTwoStagesAndAutoAttachesToCv()
        {
            Assert.IsFalse(engine.State.hasE0);
            Assert.AreEqual(0, engine.State.e0Progress);
            Assert.IsFalse(engine.State.cvDraft.attachE0);
            Assert.AreEqual("Belum ada", engine.State.EvidenceSummary);

            // Stage 1 (08->10): E0 progress 1/2, +1 pressure
            var s1 = engine.ExecuteActivity(new ActivityRequest(ActivityType.PrepareCollegeProject));
            Assert.IsTrue(s1.Executed);
            Assert.IsFalse(engine.State.hasE0);
            Assert.AreEqual(1, engine.State.e0Progress);
            Assert.AreEqual(2, engine.State.pressure);

            // Stage 2 (10->12): E0 complete (2/2), auto-attached to CV, +1 pressure
            var s2 = engine.ExecuteActivity(new ActivityRequest(ActivityType.PrepareCollegeProject));
            Assert.IsTrue(s2.Executed);
            Assert.IsTrue(engine.State.hasE0);
            Assert.AreEqual(2, engine.State.e0Progress);
            Assert.IsTrue(engine.State.cvDraft.attachE0);
            Assert.AreEqual("E0", engine.State.EvidenceSummary);

            // Cannot grind E0 again once finished
            Assert.IsFalse(engine.ExecuteActivity(new ActivityRequest(ActivityType.PrepareCollegeProject)).Executed);
        }

        [Test]
        public void SaveSystem_FallsBackToDayStart_WhenAutosaveCorrupted()
        {
            File.WriteAllText(saveSystem.AutosavePath, "{ broken json");
            var loaded = engine.LoadAutosave(allowFallback: true);

            Assert.IsTrue(loaded.Success);
            Assert.IsTrue(loaded.LoadedFromDayStartFallback);
            Assert.AreEqual(1, engine.State.day);
            Assert.AreEqual(GameState.StartHour, engine.State.currentHour);
            Assert.AreEqual(SessionType.Pagi, engine.State.session);
        }

        [Test]
        public void Autosave_FailedReplacementKeepsExistingProgress()
        {
            var priorSave = File.ReadAllText(saveSystem.AutosavePath);
            engine.State.day = 2;

            // Deny replacement while the old autosave is open on Windows.
            if (System.Environment.OSVersion.Platform != System.PlatformID.Win32NT)
                Assert.Ignore("Requires Windows file-sharing rules.");
            using (File.Open(saveSystem.AutosavePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.IsFalse(saveSystem.SaveAutosave(engine.State).Success);

            Assert.AreEqual(priorSave, File.ReadAllText(saveSystem.AutosavePath));
            Assert.AreEqual(1, saveSystem.LoadAutosave(allowFallbackToDayStart: false).State.day);

            Assert.IsTrue(saveSystem.SaveAutosave(engine.State).Success);
            Assert.AreEqual(2, saveSystem.LoadAutosave(allowFallbackToDayStart: false).State.day);
        }

        [Test]
        public void FinalPrep_AutosavesDecisionAndReturningToRoomPersistsThatChange()
        {
            engine.State.day = 4;
            engine.State.currentHour = 10;
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.FinalPrep)).OpenedFinalDecision);

            var resumed = new GameLoopEngine(saveSystem);
            Assert.IsTrue(resumed.LoadAutosave(allowFallback: false).Success);
            Assert.AreEqual(GamePhase.FinalDecision, resumed.State.phase);
            Assert.AreEqual(12, resumed.State.currentHour);

            resumed.ReturnFromFinalDecision();
            Assert.AreEqual(GamePhase.FreeRoam, resumed.State.phase);
            Assert.IsTrue(resumed.LoadAutosave(allowFallback: false).Success);
            Assert.AreEqual(GamePhase.FreeRoam, resumed.State.phase);
            Assert.AreEqual(12, resumed.State.currentHour);
        }

        [Test]
        public void RiskyOfferC_RequiresAcknowledgementAndResolvesToKontrakYangMengunci()
        {
            engine.State.day = 4;
            engine.State.currentHour = 18;
            engine.State.ClampStats();

            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.FinalPrep)).Executed);
            Assert.AreEqual(GamePhase.FinalDecision, engine.State.phase);
            Assert.IsTrue(engine.SetOfferChoice(OfferChoice.AksesPrima));

            // Cannot confirm without acknowledging risky terms
            Assert.IsFalse(engine.ConfirmFinalDecision());

            Assert.IsTrue(engine.SetDecisionNote(DecisionNoteType.RiskyOfferAcknowledged));
            Assert.IsTrue(engine.ConfirmFinalDecision());
            Assert.AreEqual(EndingType.KontrakYangMengunci, engine.State.ending);
        }

        [Test]
        public void SleepUntil_SupportsNoonNightAndMorning_AndHandlesMissedInterview()
        {
            // Day 1 08:00 (Pagi): Sleep until Noon -> 12:00 (Siang)
            engine.State.energy = 1;
            engine.State.pressure = 3;
            var noonRes = engine.SleepUntil(SleepTarget.UntilNoon);
            Assert.IsTrue(noonRes.Executed);
            Assert.AreEqual(1, engine.State.day);
            Assert.AreEqual(12, engine.State.currentHour);
            Assert.AreEqual(SessionType.Siang, engine.State.session);
            Assert.AreEqual(3, engine.State.energy);   // +2
            Assert.AreEqual(2, engine.State.pressure); // -1

            // Noon is no longer available once at 12:00
            Assert.IsFalse(engine.SleepUntil(SleepTarget.UntilNoon).Executed);

            // Schedule a Day 2 13:00 interview and sleep until Night on Day 1 (12 -> 18)
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.SubmitApplication, CompanyId.StudioLajur)).Executed); // 12->14
            var nightRes = engine.SleepUntil(SleepTarget.UntilNight);
            Assert.IsTrue(nightRes.Executed);
            Assert.AreEqual(18, engine.State.currentHour);
            Assert.AreEqual(SessionType.Malam, engine.State.session);

            // Night is no longer available once at 18:00
            Assert.IsFalse(engine.SleepUntil(SleepTarget.UntilNight).Executed);

            // Sleep until Morning -> Day 2 08:00 (Pagi), daily flags reset
            engine.State.showeredToday = true;
            var morningRes = engine.SleepUntil(SleepTarget.UntilMorning);
            Assert.IsTrue(morningRes.Executed);
            Assert.IsTrue(morningRes.AdvancedDay);
            Assert.AreEqual(2, engine.State.day);
            Assert.AreEqual(8, engine.State.currentHour);
            Assert.AreEqual(SessionType.Pagi, engine.State.session);
            Assert.IsFalse(engine.State.showeredToday);

            // Day 2 has scheduled 13:00 interview: sleeping until Night warns & misses it
            var missPreview = engine.GetSleepPreview(SleepTarget.UntilNight);
            Assert.IsTrue(missPreview.WillMissScheduledInterview);
            var missRes = engine.SleepUntil(SleepTarget.UntilNight);
            Assert.IsTrue(missRes.Executed);
            Assert.IsTrue(missRes.MissedInterview);
            Assert.AreEqual(ApplicationStatus.Rejected, engine.State.applicationA.status);
        }

        [Test]
        public void RushingE1AndApplyingOnDay1_OrganicallyTriggersRift1_AndOvertimeAddsPressure()
        {
            // Day 1 starts at Energy=3, Pressure=1.
            // Stage 1 E1 (08->10): E=2, P=2.
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.ImproveUiExample)).Executed);
            Assert.AreEqual(2, engine.State.energy);
            Assert.AreEqual(2, engine.State.pressure);

            // Stage 2 E1 (10->12): E=1, P=3, hasE1=true.
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.ImproveUiExample)).Executed);
            Assert.IsTrue(engine.State.hasE1);
            Assert.AreEqual(1, engine.State.energy);
            Assert.AreEqual(3, engine.State.pressure);

            // Submitting application while Energy == 1 adds +1 base +1 low-energy overtime -> Pressure = 5 -> triggers Rift 1!
            engine.UpdateCvDraft(ClaimChoice.Honest, ClaimChoice.Honest, attachE1: true, attachE2: false);
            var preview = engine.GetPreview(new ActivityRequest(ActivityType.SubmitApplication, CompanyId.StudioLajur));
            Assert.AreEqual(5, preview.PressureAfter);
            Assert.AreEqual(1, preview.WillTriggerRift);
            StringAssert.Contains("tenaga tipis", preview.PressureNote);

            var subRes = engine.ExecuteActivity(new ActivityRequest(ActivityType.SubmitApplication, CompanyId.StudioLajur));
            Assert.IsTrue(subRes.Executed);
            Assert.AreEqual(1, subRes.TriggeredRift);
            Assert.AreEqual(GamePhase.InRift, engine.State.phase);
        }

        [Test]
        public void SleepPressure_ReflectsMessyDesk_AndDay4DeadlineWithoutSafeOffer()
        {
            // Day 1 messy desk: overnight sleep gives 0 pressure relief instead of -1
            engine.State.currentHour = 18;
            engine.State.pressure = 3;
            engine.State.isDeskTidy = false;
            engine.State.ClampStats();

            var messyPreview = engine.GetSleepPreview(SleepTarget.UntilMorning);
            Assert.AreEqual(3, messyPreview.PressureAfter);
            StringAssert.Contains("berantakan", messyPreview.PressureNote);

            // Tidying desk restores -1 pressure relief on Day 1->2
            engine.State.isDeskTidy = true;
            var tidyPreview = engine.GetSleepPreview(SleepTarget.UntilMorning);
            Assert.AreEqual(2, tidyPreview.PressureAfter);

            // Day 3->4 without a safe offer adds +1 deadline pressure on wake-up
            engine.State.day = 3;
            engine.State.pressure = 2;
            engine.State.ClampStats();
            var deadlinePreview = engine.GetSleepPreview(SleepTarget.UntilMorning);
            Assert.AreEqual(3, deadlinePreview.PressureAfter);
            StringAssert.Contains("tanpa tawaran", deadlinePreview.PressureNote);

            // Having a safe offer removes deadline penalty
            engine.State.applicationA.status = ApplicationStatus.Offered;
            var safePreview = engine.GetSleepPreview(SleepTarget.UntilMorning);
            Assert.AreEqual(1, safePreview.PressureAfter);
        }

        [Test]
        public void SemiGuidedOnboarding_AndDitaNightCutoff_FollowRules()
        {
            StringAssert.Contains("Ponsel", ActivitySystem.GetObjectiveHint(engine.State));
            Assert.IsTrue(engine.MarkOpeningMotherMessageRead());

            StringAssert.Contains("Papan Bukti", ActivitySystem.GetObjectiveHint(engine.State));
            Assert.IsTrue(engine.MarkEvidenceBoardInspected());

            StringAssert.Contains("Laptop", ActivitySystem.GetObjectiveHint(engine.State));
            Assert.IsTrue(engine.MarkLaptopOpened());

            StringAssert.Contains("E1", ActivitySystem.GetObjectiveHint(engine.State));

            // E2 unlocks starting Day 2
            Assert.IsFalse(ActivitySystem.CheckAvailability(engine.State, new ActivityRequest(ActivityType.CompleteTestNotes)).IsAvailable);
            engine.State.day = 2;
            engine.State.ClampStats();
            Assert.IsTrue(ActivitySystem.CheckAvailability(engine.State, new ActivityRequest(ActivityType.CompleteTestNotes)).IsAvailable);

            // Dita unavailable at 21:00+
            engine.State.currentHour = 21;
            engine.State.ClampStats();
            var ditaCheck = ActivitySystem.CheckAvailability(engine.State, new ActivityRequest(ActivityType.CallDita));
            Assert.IsFalse(ditaCheck.IsAvailable);
            StringAssert.Contains("istirahat", ditaCheck.Reason);
        }

        [Test]
        public void NarrativeContent_ProvidesDailyPhoneMessages_AndContextualDay5Insert()
        {
            engine.State.day = 1;
            Assert.AreEqual(1, NarrativeContent.GetMotherMessages(engine.State).Count);
            Assert.AreEqual(1, NarrativeContent.GetDitaMessages(engine.State).Count);

            engine.State.day = 5;
            var motherNoOffer = NarrativeContent.GetMotherMessages(engine.State);
            Assert.AreEqual(5, motherNoOffer.Count);
            StringAssert.Contains("terminal", motherNoOffer[4].Text);
            Assert.AreEqual(5, NarrativeContent.GetDitaMessages(engine.State).Count);

            engine.State.applicationA.status = ApplicationStatus.Offered;
            var motherWithOffer = NarrativeContent.GetMotherMessages(engine.State);
            Assert.AreEqual(5, motherWithOffer.Count);
            StringAssert.Contains("lega", motherWithOffer[4].Text);

            engine.State.day = 7;
            Assert.AreEqual(7, NarrativeContent.GetMotherMessages(engine.State).Count);
            Assert.AreEqual(7, NarrativeContent.GetDitaMessages(engine.State).Count);
        }

        [Test]
        public void NarrativeContent_ProvidesDynamicDitaScenarios_WorkEmails_AndFourEpilogues()
        {
            // Day 1-2 default Dita scenario
            engine.State.day = 1;
            var d1 = NarrativeContent.StartDitaConversation(engine.State);
            Assert.IsFalse(d1.IsComplete);
            d1.Advance();
            d1.Advance(0);
            Assert.IsFalse(d1.IsComplete);
            d1.Advance();
            Assert.IsTrue(d1.IsComplete);

            // Day 4+ offer comparison / Akses Prima scenario
            engine.State.day = 4;
            var dRisky = NarrativeContent.StartDitaConversation(engine.State);
            StringAssert.Contains("tawaran", dRisky.Current.Text);
            dRisky.Advance();
            StringAssert.Contains("Akses Prima", dRisky.Current.ChoiceAt(0).Text);

            // Day 7 final evening scenario
            engine.State.day = 7;
            var dFinal = NarrativeContent.StartDitaConversation(engine.State);
            StringAssert.Contains("sewa kamarmu", dFinal.Current.Text);

            // Work emails reflect scheduled/offered + Day 4 Akses Prima warning
            engine.State.day = 4;
            engine.State.applicationA.status = ApplicationStatus.Offered;
            var emails = NarrativeContent.GetWorkEmails(engine.State);
            Assert.IsTrue(emails.Count >= 2);
            bool foundWarning = false;
            foreach (var e in emails)
                if (e.IsWarning && e.Sender.Contains("Akses Prima")) foundWarning = true;
            Assert.IsTrue(foundWarning);

            // 4-aspect verification for all 3 companies
            Assert.AreEqual(4, NarrativeContent.GetVerificationAspects(CompanyId.StudioLajur).Length);
            Assert.AreEqual(4, NarrativeContent.GetVerificationAspects(CompanyId.KoperasiPijar).Length);
            var riskyAspects = NarrativeContent.GetVerificationAspects(CompanyId.AksesPrima);
            Assert.AreEqual(4, riskyAspects.Length);
            Assert.IsTrue(riskyAspects[3].IsRisky);

            // All 4 epilogue routes have distinct non-empty titles & bodies
            var routes = new (EndingType ending, OfferChoice choice, string titleMustContain)[]
            {
                (EndingType.MulaiDenganBatas, OfferChoice.StudioLajur, "Studio Lajur"),
                (EndingType.MulaiDenganBatas, OfferChoice.KoperasiPijar, "Koperasi Pijar"),
                (EndingType.KontrakYangMengunci, OfferChoice.AksesPrima, "Akses Prima"),
                (EndingType.PulangBukanSelesai, default(OfferChoice), "Pulang")
            };
            foreach (var r in routes)
            {
                engine.State.ending = r.ending;
                engine.State.offerChoice = r.choice;
                string title = NarrativeContent.GetEpilogueTitle(engine.State);
                string body = NarrativeContent.GetEpilogueBody(engine.State);
                StringAssert.Contains(r.titleMustContain, title);
                Assert.IsFalse(string.IsNullOrWhiteSpace(body));
            }
        }

        [Test]
        public void NarrativeContent_ProvidesRiftMonologuesHintsAndAnchorCaptions()
        {
            for (int r = 1; r <= 3; r++)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(NarrativeContent.GetRiftTitle(r)));
                Assert.IsFalse(string.IsNullOrWhiteSpace(NarrativeContent.GetRiftOpening(r, engine.State)));
                Assert.IsFalse(string.IsNullOrWhiteSpace(NarrativeContent.GetRiftHint(r)));
                Assert.IsFalse(string.IsNullOrWhiteSpace(NarrativeContent.GetRiftAnchorCaption(r)));
            }
            StringAssert.Contains("Diterima", NarrativeContent.GetRiftWrongTargetLine(2, 0));
            StringAssert.Contains("Terlambat", NarrativeContent.GetRiftWrongTargetLine(2, 1));
            StringAssert.Contains("Kursi", NarrativeContent.GetRiftWrongTargetLine(3, 0));
        }

        [Test]
        public void ObjectiveHint_TracksOnboardingInterviewOfferAndRiftStates()
        {
            // Onboarding sequence -> normal gameplay objective
            Assert.IsTrue(engine.MarkOpeningMotherMessageRead());
            Assert.IsTrue(engine.MarkEvidenceBoardInspected());
            Assert.IsTrue(engine.MarkLaptopOpened());

            // Scheduled interview today highlights interview
            engine.State.day = 2;
            engine.State.applicationA.status = ApplicationStatus.Scheduled;
            engine.State.applicationA.interviewDay = 2;
            engine.State.applicationA.interviewHour = 13;
            StringAssert.Contains("13:00", ActivitySystem.GetObjectiveHint(engine.State));

            // Offer received on Day 4+ highlights Map Tawaran / keputusan
            engine.State.day = 4;
            engine.State.applicationA.status = ApplicationStatus.Offered;
            Assert.IsFalse(string.IsNullOrWhiteSpace(ActivitySystem.GetObjectiveHint(engine.State)));

            // Active Rift phase returns Rift objective guidance
            engine.State.phase = GamePhase.InRift;
            engine.State.activeRiftIndex = 2;
            Assert.IsFalse(string.IsNullOrWhiteSpace(ActivitySystem.GetObjectiveHint(engine.State)));
        }

        [Test]
        public void EndToEnd_Route1_StudioLajur_EarlyFinalizationDay4_AndPostEpilogueReload()
        {
            // Day 1: complete 2-stage E1, shower to keep pressure safe, verify & apply Studio Lajur
            Assert.IsTrue(engine.MarkOpeningMotherMessageRead());
            Assert.IsTrue(engine.MarkEvidenceBoardInspected());
            Assert.IsTrue(engine.MarkLaptopOpened());
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.ImproveUiExample)).Executed); // 08->10
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.ImproveUiExample)).Executed); // 10->12, E1 done
            Assert.IsTrue(engine.State.hasE1);
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.Shower)).Executed);           // 12->13
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.VerifyCompany, CompanyId.StudioLajur)).Executed); // 13->14
            engine.UpdateCvDraft(ClaimChoice.Honest, ClaimChoice.Honest, attachE1: true, attachE2: false);
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.SubmitApplication, CompanyId.StudioLajur)).Executed); // 14->16
            Assert.AreEqual(ApplicationStatus.Scheduled, engine.State.applicationA.status);
            Assert.AreEqual(2, engine.State.applicationA.interviewDay);

            // Sleep until Day 2 morning, attend 13:00 interview with Nara -> Offered
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilNight).Executed);
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilMorning).Executed);
            Assert.AreEqual(2, engine.State.day);
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilNoon).Executed);
            var interview = NarrativeContent.StartInterview(engine.State.applicationA);
            interview.Session.Advance();
            interview.Session.Advance(0);
            interview.Session.Advance(0);
            Assert.IsTrue(interview.TryGetAnswers(out var ans));
            var intRes = engine.ExecuteActivity(new ActivityRequest(ActivityType.AttendInterview, CompanyId.StudioLajur), ans);
            Assert.IsTrue(intRes.Executed);
            Assert.AreEqual(ApplicationStatus.Offered, engine.State.applicationA.status);

            // Advance to Day 4 and finalize early with Studio Lajur
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilNight).Executed);
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilMorning).Executed); // Day 3
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilNight).Executed);
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilMorning).Executed); // Day 4
            Assert.AreEqual(4, engine.State.day);

            Assert.IsTrue(engine.SetOfferChoice(OfferChoice.StudioLajur));
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.FinalPrep)).Executed);
            Assert.AreEqual(GamePhase.FinalDecision, engine.State.phase);
            Assert.IsTrue(engine.SetDecisionNote(DecisionNoteType.WorkMentoringAndScope));
            Assert.IsTrue(engine.ConfirmFinalDecision());

            Assert.AreEqual(GamePhase.Epilogue, engine.State.phase);
            Assert.AreEqual(EndingType.MulaiDenganBatas, engine.State.ending);
            StringAssert.Contains("Studio Lajur", NarrativeContent.GetEpilogueTitle(engine.State));
            StringAssert.Contains("Nara", NarrativeContent.GetEpilogueBody(engine.State));

            engine.ReviewPreviousDecision();
            Assert.AreEqual(GamePhase.FinalDecision, engine.State.phase);
            Assert.AreEqual(OfferChoice.StudioLajur, engine.State.offerChoice);
            Assert.AreEqual(DecisionNoteType.WorkMentoringAndScope, engine.State.decisionNote);
            Assert.AreEqual(EndingType.None, engine.State.ending);

            // Show the saved decision directly after reviewing the epilogue.
            Assert.IsTrue(engine.LoadAutosave(true).Success);
            Assert.AreEqual(4, engine.State.day);
            Assert.AreEqual(GamePhase.FinalDecision, engine.State.phase);
            Assert.AreEqual(OfferChoice.StudioLajur, engine.State.offerChoice);
            Assert.AreEqual(DecisionNoteType.WorkMentoringAndScope, engine.State.decisionNote);
            Assert.AreEqual(EndingType.None, engine.State.ending);
        }

        [Test]
        public void EndToEnd_Route2_KoperasiPijar_WithE1AndE2_FullInterviewToEpilogue()
        {
            // Day 1: E1 (2 stages)
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.ImproveUiExample)).Executed);
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.Shower)).Executed);
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.ImproveUiExample)).Executed);
            Assert.IsTrue(engine.State.hasE1);
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilNight).Executed);
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilMorning).Executed); // Day 2

            // Day 2: E2 (2 stages)
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.CompleteTestNotes)).Executed);
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.Shower)).Executed);
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.CompleteTestNotes)).Executed);
            Assert.IsTrue(engine.State.hasE2);
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilNight).Executed);
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilMorning).Executed); // Day 3

            // Day 3: Koperasi Pijar opens -> verify & submit with E1+E2
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.VerifyCompany, CompanyId.KoperasiPijar)).Executed);
            engine.UpdateCvDraft(ClaimChoice.Honest, ClaimChoice.Honest, attachE1: true, attachE2: true);
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.SubmitApplication, CompanyId.KoperasiPijar)).Executed);
            Assert.AreEqual(ApplicationStatus.Scheduled, engine.State.applicationB.status);
            Assert.AreEqual(4, engine.State.applicationB.interviewDay);

            // Day 4: interview with Bagas -> Offered
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilNight).Executed);
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilMorning).Executed); // Day 4
            Assert.IsTrue(engine.SleepUntil(SleepTarget.UntilNoon).Executed);
            var interview = NarrativeContent.StartInterview(engine.State.applicationB);
            interview.Session.Advance();
            interview.Session.Advance(0);
            interview.Session.Advance(0);
            Assert.IsTrue(interview.TryGetAnswers(out var ans));
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.AttendInterview, CompanyId.KoperasiPijar), ans).Executed);
            Assert.AreEqual(ApplicationStatus.Offered, engine.State.applicationB.status);

            // Finalize with Koperasi Pijar + Overtime Approval note
            Assert.IsTrue(engine.SetOfferChoice(OfferChoice.KoperasiPijar));
            Assert.IsTrue(engine.ExecuteActivity(new ActivityRequest(ActivityType.FinalPrep)).Executed);
            Assert.IsTrue(engine.SetDecisionNote(DecisionNoteType.WorkOvertimeApproval));
            Assert.IsTrue(engine.ConfirmFinalDecision());

            Assert.AreEqual(GamePhase.Epilogue, engine.State.phase);
            Assert.AreEqual(EndingType.MulaiDenganBatas, engine.State.ending);
            StringAssert.Contains("Koperasi Pijar", NarrativeContent.GetEpilogueTitle(engine.State));
            StringAssert.Contains("Bagas", NarrativeContent.GetEpilogueBody(engine.State));
        }

        [Test]
        public void EndToEnd_AllThreeRifts_NormalSkipAndForceQuitRecovery()
        {
            // Day 1 -> Trigger Rift 1 and solve normally
            engine.State.pressure = 4;
            engine.State.energy = 2;
            var r1 = engine.ExecuteActivity(new ActivityRequest(ActivityType.ImproveUiExample));
            Assert.AreEqual(1, r1.TriggeredRift);
            Assert.AreEqual(GamePhase.InRift, engine.State.phase);
            Assert.IsTrue(engine.ResolveRift(skippedViaHelp: false));
            Assert.IsTrue(engine.State.IsRiftSolved(1));
            Assert.AreEqual(3, engine.State.pressure);

            // Day 3 -> Trigger Rift 2 (eligible Day 3+) and resolve via Pause Skip
            engine.State.day = 3;
            engine.State.currentHour = 10;
            engine.State.riftTriggeredToday = false;
            engine.State.pressure = 4;
            engine.State.energy = 2;
            engine.State.ClampStats();
            var r2 = engine.ExecuteActivity(new ActivityRequest(ActivityType.CompleteTestNotes));
            Assert.AreEqual(2, r2.TriggeredRift);
            Assert.AreEqual(GamePhase.InRift, engine.State.phase);
            Assert.IsTrue(engine.ResolveRift(skippedViaHelp: true));
            Assert.IsTrue(engine.State.IsRiftSolved(2));
            Assert.AreEqual(3, engine.State.pressure);

            // Day 5 -> Trigger Rift 3 (eligible Day 5+), simulate force-quit mid-Rift via LoadAutosave, then resolve cleanly
            engine.State.day = 5;
            engine.State.currentHour = 10;
            engine.State.riftTriggeredToday = false;
            engine.State.pressure = 4;
            engine.State.energy = 2;
            engine.State.ClampStats();
            var r3 = engine.ExecuteActivity(new ActivityRequest(ActivityType.ImproveUiExample));
            Assert.AreEqual(3, r3.TriggeredRift);
            Assert.AreEqual(GamePhase.InRift, engine.State.phase);

            var resumed = new GameLoopEngine(saveSystem);
            Assert.IsTrue(resumed.LoadAutosave(allowFallback: false).Success);
            Assert.AreEqual(5, resumed.State.day);
            Assert.AreEqual(12, resumed.State.currentHour);
            Assert.IsTrue(resumed.State.hasE1);
            Assert.IsTrue(resumed.State.IsRiftSolved(1));
            Assert.IsTrue(resumed.State.IsRiftSolved(2));
            Assert.AreEqual(GamePhase.InRift, resumed.State.phase);
            Assert.AreEqual(3, resumed.State.activeRiftIndex);
            Assert.IsFalse(resumed.State.IsRiftSolved(3));

            Assert.IsTrue(resumed.ResolveRift(skippedViaHelp: false));
            Assert.IsTrue(resumed.LoadAutosave(allowFallback: false).Success);
            Assert.AreEqual(GamePhase.FreeRoam, resumed.State.phase);
            Assert.AreEqual(0, resumed.State.activeRiftIndex);
            Assert.IsTrue(resumed.State.IsRiftSolved(3));
        }

        [Test]
        public void ManualSaveSlots_SupportSaveLoadTopSlotContinueAndDelete()
        {
            var manualEngine = new GameLoopEngine(saveSystem) { AutoSaveEnabled = false };
            manualEngine.StartNewGame(saveInitialCheckpoints: false);

            // Initially no manual save exists -> Continue should not be shown.
            Assert.IsFalse(saveSystem.HasAnyManualSave());
            Assert.AreEqual(-1, saveSystem.GetTopManualSlotIndex());
            Assert.AreEqual(0, saveSystem.GetManualSaveCount());

            // Advance Day 1 and save to Slot 2
            Assert.IsTrue(manualEngine.ExecuteActivity(new ActivityRequest(ActivityType.Rest)).Executed);
            Assert.IsTrue(manualEngine.SaveManualSlot(2).Success);
            Assert.IsTrue(saveSystem.HasAnyManualSave());
            Assert.AreEqual(2, saveSystem.GetTopManualSlotIndex());
            Assert.AreEqual(1, saveSystem.GetManualSaveCount());

            // Advance further to Day 2 and save to Slot 1 -> Slot 1 becomes top-most slot!
            manualEngine.State.day = 2;
            manualEngine.State.currentHour = 14;
            manualEngine.State.energy = 3;
            Assert.IsTrue(manualEngine.SaveManualSlot(1).Success);
            Assert.AreEqual(1, saveSystem.GetTopManualSlotIndex());
            Assert.AreEqual(2, saveSystem.GetManualSaveCount());

            // Continue (LoadTopManualSlot) loads Slot 1 (Day 2 · 14:00)
            var loadedTop = new GameLoopEngine(saveSystem) { AutoSaveEnabled = false };
            Assert.IsTrue(loadedTop.LoadTopManualSlot().Success);
            Assert.AreEqual(2, loadedTop.State.day);
            Assert.AreEqual(14, loadedTop.State.currentHour);

            // Explicit Load Slot 2 restores Day 1 · 10:00
            Assert.IsTrue(loadedTop.LoadManualSlot(2).Success);
            Assert.AreEqual(1, loadedTop.State.day);
            Assert.AreEqual(10, loadedTop.State.currentHour);

            // Deleting Slot 1 promotes Slot 2 back to top-most
            Assert.IsTrue(loadedTop.DeleteManualSlot(1));
            Assert.AreEqual(2, saveSystem.GetTopManualSlotIndex());
            Assert.AreEqual(1, saveSystem.GetManualSaveCount());

            // Deleting Slot 2 leaves zero manual saves
            Assert.IsTrue(loadedTop.DeleteManualSlot(2));
            Assert.IsFalse(saveSystem.HasAnyManualSave());
            Assert.AreEqual(-1, saveSystem.GetTopManualSlotIndex());
        }
    }
}
