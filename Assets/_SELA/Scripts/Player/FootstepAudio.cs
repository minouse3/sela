using UnityEngine;
using UnityEngine.InputSystem;

public class FootstepAudio : MonoBehaviour
{
    public AudioSource footstepSource;
    public AudioClip walkClip;
    public AudioClip runClip;

    private CharacterController controller;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        if (footstepSource != null)
        {
            footstepSource.loop = true; // Putar berulang selama tombol jalan ditahan
        }
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || controller == null || footstepSource == null) return;

        bool isMoving = controller.isGrounded && controller.velocity.magnitude > 0.2f;
        bool isRunning = isMoving && kb.leftShiftKey.isPressed;

        if (isMoving)
        {
            AudioClip targetClip = (isRunning && runClip != null) ? runClip : walkClip;

            // Ganti klip jika berpindah antara jalan dan lari
            if (footstepSource.clip != targetClip)
            {
                footstepSource.clip = targetClip;
                footstepSource.Play();
            }
            else if (!footstepSource.isPlaying)
            {
                footstepSource.Play();
            }
        }
        else
        {
            // Langsung hentikan suara seketika pemain berhenti bergerak
            if (footstepSource.isPlaying)
            {
                footstepSource.Stop();
            }
        }
    }
}
