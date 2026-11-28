using UnityEngine;

public class KipasController : MonoBehaviour
{
    public AudioSource audioKipas;
    private bool isNyala = true; // Sesuaikan dengan kondisi awal kipas

    public void ToggleKipas()
    {
        isNyala = !isNyala;

        if (isNyala)
        {
            audioKipas.Play(); // Nyalakan suara kipas
        }
        else
        {
            audioKipas.Stop(); // Matikan suara kipas
        }
    }
}
