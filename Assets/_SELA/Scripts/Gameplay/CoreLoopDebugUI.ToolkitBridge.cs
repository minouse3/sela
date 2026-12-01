using System;
using UnityEngine;
using SELA.Core;
using SELA.Narrative;

public partial class CoreLoopDebugUI
{
    public bool ToolkitIsPanelOpen => panelOpen;
    public string ToolkitActiveSection => activeSection;
    public bool ToolkitIsLaptopOpen => laptop != null && panelOpen;
#if UNITY_EDITOR
    bool editorVerifyPhoneMode;
    public bool ToolkitIsPhoneOpen => (phoneOwner != null || editorVerifyPhoneMode) && panelOpen;
#else
    public bool ToolkitIsPhoneOpen => phoneOwner != null && panelOpen;
#endif
    public bool ToolkitIsDitaOpen => (ditaShot != null || ditaPanelActive) && panelOpen;
    public bool ToolkitIsDitaQuickChat => ditaIsQuickChat;
    public ActivityRequest? ToolkitPendingRequest => pendingRequest;
    public DialogueSession ToolkitDialogue => dialogue;
    public int ToolkitDialogueChoice => dialogueChoice;
    public CompanyId ToolkitInterviewCompany => interviewCompany;
    public bool ToolkitCanShowThought => CanShowThought;
    public DialogueLine ToolkitThought => thought;
    public ActivityPreview ToolkitDitaPreview => ditaPreview;

    public int ToolkitLaptopPageIndex => (int)laptopPage;
    public int ToolkitPhonePageIndex => (int)phonePage;
    public CompanyId ToolkitSelectedJobCompany
    {
        get => selectedJobCompany;
        set => selectedJobCompany = value;
    }

    public void ToolkitSetLaptopPage(int pageIndex)
    {
        SetLaptopPage((LaptopPage)Mathf.Clamp(pageIndex, 0, 4));
    }

    public void ToolkitSetPhonePage(int pageIndex)
    {
        SetPhonePage((PhonePage)Mathf.Clamp(pageIndex, 0, 5));
    }

    public bool ToolkitSendPhoneReply(PhoneContact contact, PhoneQuickReplyOption option)
    {
        var ctrl = GameLoopController.Instance;
        if (ctrl == null || ctrl.Engine == null) return false;
        bool sent = ctrl.Engine.SendPhoneChatReply(
            contact,
            option.ReplyKey,
            option.RakaText,
            option.ContactReply,
            PhoneChatContent.GetContactShortName(contact));
        if (sent && !string.IsNullOrWhiteSpace(option.ThoughtAfter))
            ShowNoticeThought(option.ThoughtAfter);
        return sent;
    }

    public void ToolkitClosePanel()
    {
#if UNITY_EDITOR
        editorVerifyPhoneMode = false;
#endif
        ClosePanel();
    }
    public void ToolkitBackOrClose() => BackOrClose();
    public void ToolkitBackFromConfirmation() => BackFromConfirmation();

    public void ToolkitRequestActivity(ActivityRequest req)
    {
        pendingRequest = req;
    }

    public void ToolkitStartPendingActivity()
    {
        if (!pendingRequest.HasValue) return;
        var ctrl = GameLoopController.Instance;
        if (ctrl == null || ctrl.Engine == null || ctrl.State == null) return;
        StartActivity(ctrl.Engine, ctrl.State, pendingRequest.Value);
    }

    public void ToolkitStartActivityDirect(ActivityRequest req)
    {
        var ctrl = GameLoopController.Instance;
        if (ctrl == null || ctrl.Engine == null || ctrl.State == null) return;
        StartActivity(ctrl.Engine, ctrl.State, req);
    }

    public void ToolkitAdvanceDialogue(int choice = -1)
    {
        if (dialogue != null)
            AdvanceDialogue(choice);
    }

    public void ToolkitOpenStation(string station)
    {
#if UNITY_EDITOR
        editorVerifyPhoneMode = false;
#endif
        if (panelOpen) ClosePanel();
        OpenStation(station);
    }

#if UNITY_EDITOR
    public void EditorVerifyOpenLaptop(int page)
    {
        editorVerifyPhoneMode = false;
        var lap = FindFirstObjectByType<LaptopInteraction>();
        if (lap != null)
        {
            ResetPage();
            laptop = lap;
            laptopPage = (LaptopPage)Mathf.Clamp(page, 0, 4);
            panelOpen = true;
            SyncCursorAndBlock();
        }
    }

    public void EditorVerifyOpenPhone(int page)
    {
        ResetPage();
        phoneOwner = null;
        editorVerifyPhoneMode = true;
        phonePage = (PhonePage)Mathf.Clamp(page, 0, 5);
        panelOpen = true;
        SyncCursorAndBlock();
    }

    public void EditorVerifyOpenInterview(CompanyId company)
    {
        var ctrl = GameLoopController.Instance;
        var lap = FindFirstObjectByType<LaptopInteraction>();
        if (ctrl == null || ctrl.State == null || lap == null) return;
        ResetPage();
        laptop = lap;
        laptopPage = LaptopPage.Applications;
        interviewCompany = company;
        var iv = NarrativeContent.StartInterview(ctrl.State.GetApplication(company));
        dialogue = iv.Session;
        dialogueChoice = 0;
        panelOpen = true;
        SyncCursorAndBlock();
    }

    public void EditorVerifyOpenDita(bool quickChat = false)
    {
        var ctrl = GameLoopController.Instance;
        if (ctrl == null || ctrl.State == null) return;
        ResetPage();
        ditaPanelActive = true;
        ditaIsQuickChat = quickChat;
        dialogue = quickChat
            ? DitaExtendedDialogue.StartQuickChat(ctrl.State)
            : DitaExtendedDialogue.StartConversation(ctrl.State);
        dialogueChoice = 0;
        panelOpen = true;
        SyncCursorAndBlock();
    }
#endif
}
