using UnityEngine;
using UnityEngine.InputSystem;

public class BedSitAudio : MonoBehaviour
{
    private bool sedangDudukAtauTidur = false;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        // Jika sedang duduk/tidur dan pemain menekan Q untuk berdiri
        if (sedangDudukAtauTidur && kb.qKey.wasPressedThisFrame)
        {
            Berdiri();
        }
    }

    // Panggil fungsi ini dari On Interact () saat pemain menekan E
    public void MulaiDudukAtauTidur()
    {
        if (!sedangDudukAtauTidur)
        {
            sedangDudukAtauTidur = true;
            if (SFXManager.instance != null)
            {
                SFXManager.instance.PlaySFX(SFXManager.instance.bed);
            }
        }
    }

    void Berdiri()
    {
        sedangDudukAtauTidur = false;
        if (SFXManager.instance != null)
        {
            SFXManager.instance.PlaySFX(SFXManager.instance.bed);
        }
    }
}
