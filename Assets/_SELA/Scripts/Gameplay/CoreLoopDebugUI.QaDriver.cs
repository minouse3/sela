#if DEVELOPMENT_BUILD
using SELA.Core;

public partial class CoreLoopDebugUI
{
    public bool QaIsPanelOpen => panelOpen;
    public bool QaHasDialogue => dialogue != null;
    public int QaDialogueChoiceCount => dialogue != null && dialogue.Current != null ? dialogue.Current.ChoiceCount : 0;
    public string QaDialogueCurrentText => dialogue != null && dialogue.Current != null ? $"{dialogue.Current.Speaker}: {dialogue.Current.Text}" : string.Empty;

    public void QaOpenStation(string station)
    {
        OpenStation(station);
    }

    public void QaClosePanel()
    {
        ClosePanel();
    }

    public void QaSetPhonePage(int pageIndex)
    {
        SetPhonePage((PhonePage)pageIndex);
    }

    public void QaSetLaptopPage(int pageIndex)
    {
        SetLaptopPage((LaptopPage)pageIndex);
    }

    public void QaRequestActivity(ActivityRequest req)
    {
        pendingRequest = req;
        scrollPos = UnityEngine.Vector2.zero;
    }

    public void QaConfirmActivity(ActivityRequest req)
    {
        var ctrl = GameLoopController.Instance;
        if (ctrl == null || ctrl.Engine == null || ctrl.State == null) return;
        StartActivity(ctrl.Engine, ctrl.State, req);
    }

    public bool QaAdvanceDialogue(int choiceIndex = -1)
    {
        if (dialogue == null) return false;
        AdvanceDialogue(choiceIndex);
        return true;
    }
}
#endif
