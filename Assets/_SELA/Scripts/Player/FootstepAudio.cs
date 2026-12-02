using UnityEngine;
using UnityEngine.InputSystem;

public class FootstepAudio : MonoBehaviour
{
    public AudioSource footstepSource;
    public AudioClip walkClip;
    public AudioClip runClip;

    private CharacterController controller;
    private FirstPersonController fpc;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        fpc = GetComponent<FirstPersonController>();
        if (footstepSource != null)
        {
            footstepSource.loop = true; // Putar berulang selama tombol jalan ditahan
        }
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || controller == null || footstepSource == null) return;

        // Hitung kecepatan datar (X & Z saja) + pastikan tombol WASD/Panah ditekan
        Vector3 gerakDatar = new Vector3(controller.velocity.x, 0f, controller.velocity.z);
        bool tekanJalan = kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed
                       || kb.upArrowKey.isPressed || kb.downArrowKey.isPressed || kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed;

        bool isMoving = controller.isGrounded && gerakDatar.magnitude > 0.2f && tekanJalan;
        bool inRift = fpc != null && fpc.IsMovementSlowedByRift;
        bool isRunning = isMoving && kb.leftShiftKey.isPressed && !inRift;

        if (isMoving)
        {
            AudioClip targetClip = (isRunning && runClip != null) ? runClip : walkClip;
            footstepSource.pitch = inRift ? 0.80f : 1.0f;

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
