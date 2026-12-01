using UnityEngine;
using UnityEngine.InputSystem;

public class BedSitAudio : MonoBehaviour
{
    bool sedangDudukAtauTidur;
    bool handledBySeatInteraction;

    void Awake()
    {
        // SeatInteraction already plays SFXManager.instance.bed on Sit() and StandUp().
        handledBySeatInteraction = GetComponent<SeatInteraction>() != null;
    }

    void Update()
    {
        if (handledBySeatInteraction) return;
        var kb = Keyboard.current;
        if (kb == null) return;

        if (sedangDudukAtauTidur && kb.qKey.wasPressedThisFrame)
            Berdiri();
    }

    public void MulaiDudukAtauTidur()
    {
        if (handledBySeatInteraction || sedangDudukAtauTidur) return;
        sedangDudukAtauTidur = true;
        if (SFXManager.instance != null)
            SFXManager.instance.PlaySFX(SFXManager.instance.bed);
    }

    void Berdiri()
    {
        sedangDudukAtauTidur = false;
        if (SFXManager.instance != null)
            SFXManager.instance.PlaySFX(SFXManager.instance.bed);
    }
}
