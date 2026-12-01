using UnityEngine;
using UnityEngine.EventSystems;

public class UIButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
{
    public bool bedakanNadaHover = true;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (SFXManager.instance != null)
            SFXManager.instance.PlayUIHover(bedakanNadaHover);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (SFXManager.instance != null)
            SFXManager.instance.PlayUIClick();
    }
}
