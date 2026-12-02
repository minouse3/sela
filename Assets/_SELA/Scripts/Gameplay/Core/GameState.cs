using System;
using System.Collections.Generic;
using UnityEngine;

namespace SELA.Core
{
    [Serializable]
    public class CvDraftState
    {
        public ClaimChoice claim1 = ClaimChoice.Honest;
        public ClaimChoice claim2 = ClaimChoice.Honest;
        public bool attachE0;
        public bool attachE1;
        public bool attachE2;

        public bool HasExaggeratedClaim =>
            claim1 == ClaimChoice.Exaggerated || claim2 == ClaimChoice.Exaggerated;
    }

    [Serializable]
    public class ApplicationRecord
    {
        public CompanyId company;
        public ApplicationStatus status = ApplicationStatus.NotSent;
        public int submittedDay;
        public int submittedHour;
        public SessionType submittedSession;
        public int interviewDay;
        public int interviewHour = GameState.InterviewHour;

        // Frozen snapshot captured at submission time (read-only afterward).
        public ClaimChoice snapshotClaim1;
        public ClaimChoice snapshotClaim2;
        public bool snapshotHasE1;
        public bool snapshotHasE2;

        // Interview outcome tracking.
        public bool claimsCorrectedInInterview;
        public int q1Score;
        public int q2Score;
        public bool missedInterview;
        public List<string> rejectionReasons = new List<string>();

        public bool SnapshotHasExaggeration =>
            snapshotClaim1 == ClaimChoice.Exaggerated || snapshotClaim2 == ClaimChoice.Exaggerated;

        public bool HasUncorrectedExaggeration =>
            SnapshotHasExaggeration && !claimsCorrectedInInterview;
    }

    [Serializable]
    public class VerificationRecord
    {
        public CompanyId company;
        public bool isVerified;
        public RiskTag tasksTag = RiskTag.Unmarked;
        public RiskTag compensationTag = RiskTag.Unmarked;
        public RiskTag workHoursTag = RiskTag.Unmarked;
        public RiskTag documentsTag = RiskTag.Unmarked;

        public RiskTag GetTag(VerificationAspect aspect)
        {
            switch (aspect)
            {
                case VerificationAspect.Tasks: return tasksTag;
                case VerificationAspect.Compensation: return compensationTag;
                case VerificationAspect.WorkHoursAndRest: return workHoursTag;
                case VerificationAspect.PersonalDocuments: return documentsTag;
                default: return RiskTag.Unmarked;
            }
        }

        public void SetTag(VerificationAspect aspect, RiskTag tag)
        {
            switch (aspect)
            {
                case VerificationAspect.Tasks: tasksTag = tag; break;
                case VerificationAspect.Compensation: compensationTag = tag; break;
                case VerificationAspect.WorkHoursAndRest: workHoursTag = tag; break;
                case VerificationAspect.PersonalDocuments: documentsTag = tag; break;
            }
        }
    }

    [Serializable]
    public struct DialogueLogEntry
    {
        public string speaker;
        public string text;

        public DialogueLogEntry(string speaker, string text)
        {
            this.speaker = speaker;
            this.text = text;
        }
    }

    [Serializable]
    public struct PhoneChatReplyRecord
    {
        public PhoneContact contact;
        public int day;
        public string replyKey;
        public string rakaText;
        public string contactReply;
        public string sentTime;

        public PhoneChatReplyRecord(PhoneContact contact, int day, string replyKey, string rakaText, string contactReply, string sentTime)
        {
            this.contact = contact;
            this.day = day;
            this.replyKey = replyKey;
            this.rakaText = rakaText;
            this.contactReply = contactReply;
            this.sentTime = sentTime;
        }
    }

    [Serializable]
    public class GameState
    {
        public const int CurrentSaveVersion = 2;
        public const int MinDay = 1;
        public const int MaxDay = 7;
        public const int EarlyFinalizationMinDay = 4;

        public const int StartHour = 8;      // 08:00 (Pagi)
        public const int SiangStartHour = 12; // 12:00 (Siang)
        public const int InterviewHour = 13;  // 13:00 (Siang interview start)
        public const int MalamStartHour = 18; // 18:00 (Malam — sleep available)
        public const int OvertimeHour = 20;   // 20:00 (Overtime extra pressure)
        public const int DitaCutoffHour = 21; // 21:00 (Dita resting)
        public const int LateNightHour = 22;  // 22:00 (Late-night cutoff)

        public const int MinEnergy = 0;
        public const int MaxEnergy = 4;
        public const int MinPressure = 0;
        public const int MaxPressure = 6;
        public const int RiftPressureThreshold = 5;
        public const int EvidenceStepsRequired = 2;

        public int saveVersion = CurrentSaveVersion;
        public long savedUtcTicks;

        public string EvidenceSummary
        {
            get
            {
                var parts = new List<string>(3);
                if (hasE0) parts.Add("E0");
                if (hasE1) parts.Add("E1");
                if (hasE2) parts.Add("E2");
                return parts.Count > 0 ? string.Join(", ", parts) : "Belum ada";
            }
        }
        public int day = 1;
        public int currentHour = StartHour;
        public SessionType session = SessionType.Pagi; // Environment time-of-day synced from currentHour
        public bool sessionResolved;                   // True at LateNightHour (22:00)
        public GamePhase phase = GamePhase.FreeRoam;

        public int energy = 3;
        public int pressure = 1;

        // Evidence set: E0, E1 & E2 each require 2 grind stages (0..2).
        public bool hasE0;
        public bool hasE1;
        public bool hasE2;
        public int e0Progress;
        public int e1Progress;
        public int e2Progress;

        // Day 1 semi-guided onboarding milestones.
        public bool readOpeningMotherMessage;
        public bool inspectedEvidenceBoard;
        public bool openedLaptopOnce;

        public CvDraftState cvDraft = new CvDraftState();

        // Applications for A (Studio Lajur) and B (Koperasi Pijar).
        public ApplicationRecord applicationA = new ApplicationRecord { company = CompanyId.StudioLajur };
        public ApplicationRecord applicationB = new ApplicationRecord { company = CompanyId.KoperasiPijar };

        // Verification records for A, B, and C (Akses Prima).
        public VerificationRecord verificationA = new VerificationRecord { company = CompanyId.StudioLajur };
        public VerificationRecord verificationB = new VerificationRecord { company = CompanyId.KoperasiPijar };
        public VerificationRecord verificationC = new VerificationRecord { company = CompanyId.AksesPrima };

        public OfferChoice offerChoice = OfferChoice.None;
        public DecisionNoteType decisionNote = DecisionNoteType.None;
        public EndingType ending = EndingType.None;

        // Retakan Ruang progress (indices 0, 1, 2 for Rifts 1, 2, 3).
        public bool[] riftSolved = new bool[3];
        public int activeRiftIndex; // 0 = none, 1..3 = active rift

        // Daily flags (reset on sleep).
        public bool deskTidiedToday;
        public bool showeredToday;
        public bool jedaTriggeredToday;
        public bool ditaCalledToday;
        public bool riftTriggeredToday;

        // Track desk visual state & read messages.
        public bool isDeskTidy;
        public List<string> readMessageIds = new List<string>();
        public List<PhoneChatReplyRecord> phoneChatReplies = new List<PhoneChatReplyRecord>();
        public List<DialogueLogEntry> dialogueLog = new List<DialogueLogEntry>();
        public int sitObservationsSeen;
        public int tidyObservationsSeen;
        public int showerObservationsSeen;

        public string FormattedTime => $"{currentHour:00}:00";
        public bool IsLateNight => currentHour >= LateNightHour;
        public bool CanSleepNow => currentHour >= MalamStartHour;
        public bool IsNightFinished => IsLateNight;
        public bool HasSafeOffer => HasOffer(CompanyId.StudioLajur) || HasOffer(CompanyId.KoperasiPijar);

        static string PhoneMessageId(PhoneContact contact, int messageDay)
        {
            string sender = contact switch
            {
                PhoneContact.Mother => "ibu",
                PhoneContact.Dita => "dita",
                PhoneContact.Arman => "arman",
                PhoneContact.Landlord => "hendi",
                _ => "other"
            };
            return $"phone.{sender}.{messageDay}";
        }

        public bool HasRepliedToPhoneKey(string replyKey)
        {
            if (phoneChatReplies == null || string.IsNullOrEmpty(replyKey)) return false;
            for (int i = 0; i < phoneChatReplies.Count; i++)
                if (phoneChatReplies[i].replyKey == replyKey) return true;
            return false;
        }

        public bool HasRepliedToContactOnDay(PhoneContact contact, int targetDay)
        {
            if (phoneChatReplies == null) return false;
            for (int i = 0; i < phoneChatReplies.Count; i++)
                if (phoneChatReplies[i].contact == contact && phoneChatReplies[i].day == targetDay)
                    return true;
            return false;
        }

        public bool IsPhoneMessageRead(PhoneContact contact, int messageDay)
        {
            // Saves made before thread tracking still carry the opening milestone.
            if (contact == PhoneContact.Mother && messageDay == MinDay && readOpeningMotherMessage)
                return true;

            return readMessageIds != null && readMessageIds.Contains(PhoneMessageId(contact, messageDay));
        }

        internal bool MarkPhoneMessagesRead(PhoneContact contact, int throughDay)
        {
            bool changed = false;
            if (readMessageIds == null) readMessageIds = new List<string>();
            for (int messageDay = MinDay; messageDay <= throughDay; messageDay++)
            {
                if (IsPhoneMessageRead(contact, messageDay)) continue;
                readMessageIds.Add(PhoneMessageId(contact, messageDay));
                changed = true;
            }

            if (contact == PhoneContact.Mother && !readOpeningMotherMessage)
            {
                readOpeningMotherMessage = true;
                changed = true;
            }

            return changed;
        }

        public static GameState CreateInitial()
        {
            var state = new GameState();
            state.SyncTimeOfDay();
            return state;
        }

        public static SessionType GetTimeOfDayForHour(int hour)
        {
            if (hour < SiangStartHour) return SessionType.Pagi;
            if (hour < MalamStartHour) return SessionType.Siang;
            return SessionType.Malam;
        }

        public GameState Clone()
        {
            string json = JsonUtility.ToJson(this);
            return JsonUtility.FromJson<GameState>(json);
        }

        public void SyncTimeOfDay()
        {
            currentHour = Mathf.Clamp(currentHour, StartHour, LateNightHour);
            session = GetTimeOfDayForHour(currentHour);
            sessionResolved = currentHour >= LateNightHour;
        }

        public void ClampStats()
        {
            day = Mathf.Clamp(day, MinDay, MaxDay);
            energy = Mathf.Clamp(energy, MinEnergy, MaxEnergy);
            pressure = Mathf.Clamp(pressure, MinPressure, MaxPressure);
            SyncEvidenceProgress();
            SyncTimeOfDay();
        }

        public void SyncEvidenceProgress()
        {
            if (hasE0 && e0Progress < EvidenceStepsRequired) e0Progress = EvidenceStepsRequired;
            if (hasE1 && e1Progress < EvidenceStepsRequired) e1Progress = EvidenceStepsRequired;
            if (hasE2 && e2Progress < EvidenceStepsRequired) e2Progress = EvidenceStepsRequired;
            e0Progress = Mathf.Clamp(e0Progress, 0, EvidenceStepsRequired);
            e1Progress = Mathf.Clamp(e1Progress, 0, EvidenceStepsRequired);
            e2Progress = Mathf.Clamp(e2Progress, 0, EvidenceStepsRequired);
            hasE0 = e0Progress >= EvidenceStepsRequired;
            hasE1 = e1Progress >= EvidenceStepsRequired;
            hasE2 = e2Progress >= EvidenceStepsRequired;
            if (cvDraft != null && !hasE0) cvDraft.attachE0 = false;
        }

        public int GetEvidenceProgress(EvidenceId id)
        {
            SyncEvidenceProgress();
            switch (id)
            {
                case EvidenceId.E0: return e0Progress;
                case EvidenceId.E1: return e1Progress;
                case EvidenceId.E2: return e2Progress;
                default: return 0;
            }
        }

        public bool AdvanceEvidence(EvidenceId id)
        {
            SyncEvidenceProgress();
            switch (id)
            {
                case EvidenceId.E0:
                    e0Progress = Mathf.Min(EvidenceStepsRequired, e0Progress + 1);
                    hasE0 = e0Progress >= EvidenceStepsRequired;
                    return hasE0;
                case EvidenceId.E1:
                    e1Progress = Mathf.Min(EvidenceStepsRequired, e1Progress + 1);
                    hasE1 = e1Progress >= EvidenceStepsRequired;
                    return hasE1;
                case EvidenceId.E2:
                    e2Progress = Mathf.Min(EvidenceStepsRequired, e2Progress + 1);
                    hasE2 = e2Progress >= EvidenceStepsRequired;
                    return hasE2;
                default:
                    return true;
            }
        }

        public bool HasEvidence(EvidenceId id)
        {
            switch (id)
            {
                case EvidenceId.E0: return hasE0;
                case EvidenceId.E1: return hasE1;
                case EvidenceId.E2: return hasE2;
                default: return false;
            }
        }

        public void AddEvidence(EvidenceId id)
        {
            switch (id)
            {
                case EvidenceId.E0: hasE0 = true; e0Progress = EvidenceStepsRequired; break;
                case EvidenceId.E1: hasE1 = true; e1Progress = EvidenceStepsRequired; break;
                case EvidenceId.E2: hasE2 = true; e2Progress = EvidenceStepsRequired; break;
            }
        }

        public ApplicationRecord GetApplication(CompanyId company)
        {
            switch (company)
            {
                case CompanyId.StudioLajur: return applicationA;
                case CompanyId.KoperasiPijar: return applicationB;
                default: return null;
            }
        }

        public VerificationRecord GetVerification(CompanyId company)
        {
            switch (company)
            {
                case CompanyId.StudioLajur: return verificationA;
                case CompanyId.KoperasiPijar: return verificationB;
                case CompanyId.AksesPrima: return verificationC;
                default: return null;
            }
        }

        public bool HasOffer(CompanyId company)
        {
            switch (company)
            {
                case CompanyId.StudioLajur: return applicationA.status == ApplicationStatus.Offered;
                case CompanyId.KoperasiPijar: return applicationB.status == ApplicationStatus.Offered;
                case CompanyId.AksesPrima: return day >= 4;
                default: return false;
            }
        }

        public bool HasScheduledInterviewOn(int targetDay, out CompanyId scheduledCompany)
        {
            if (applicationA.status == ApplicationStatus.Scheduled && applicationA.interviewDay == targetDay)
            {
                scheduledCompany = CompanyId.StudioLajur;
                return true;
            }
            if (applicationB.status == ApplicationStatus.Scheduled && applicationB.interviewDay == targetDay)
            {
                scheduledCompany = CompanyId.KoperasiPijar;
                return true;
            }
            scheduledCompany = CompanyId.StudioLajur;
            return false;
        }

        public bool IsRiftSolved(int riftNumber)
        {
            if (riftNumber < 1 || riftNumber > 3 || riftSolved == null || riftSolved.Length < 3)
                return false;
            return riftSolved[riftNumber - 1];
        }

        public void MarkRiftSolved(int riftNumber)
        {
            if (riftSolved == null || riftSolved.Length < 3)
                riftSolved = new bool[3];
            if (riftNumber >= 1 && riftNumber <= 3)
                riftSolved[riftNumber - 1] = true;
        }
    }
}
