using UnityEngine;
using UnityEngine.EventSystems;

public class UIButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
{
    public bool bedakanNadaHover = true;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (SFXManager.instance == null || SFXManager.instance.sfxSource == null) return;

        AudioClip suaraHover = SFXManager.instance.hover != null
            ? SFXManager.instance.hover
            : SFXManager.instance.click;

        if (suaraHover != null)
        {
            SFXManager.instance.sfxSource.pitch = bedakanNadaHover ? 1.25f : 1f;
            SFXManager.instance.sfxSource.volume = bedakanNadaHover ? 0.4f : 1f;
            SFXManager.instance.PlaySFX(suaraHover);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (SFXManager.instance == null || SFXManager.instance.sfxSource == null) return;

        if (SFXManager.instance.click != null)
        {
            SFXManager.instance.sfxSource.pitch = 1f;
            SFXManager.instance.sfxSource.volume = 1f;
            SFXManager.instance.PlaySFX(SFXManager.instance.click);
        }
    }
}
