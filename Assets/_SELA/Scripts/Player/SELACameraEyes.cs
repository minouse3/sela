using UnityEngine;

// Pasang di objek Player (yang punya CharacterController).
// Saat lompat/mendarat, kamera (mata) ikut gerakan kepala dari animasi, sehingga mata dan badan tidak "offside".
// Di luar state itu, kamera tetap diatur FirstPersonController seperti biasa.
[DefaultExecutionOrder(200)]
public class SELACameraEyes : MonoBehaviour
{
    public Animator animator;                 // Animator karakter (Ren)
    public Camera cam;                        // kamera pemain
    [Range(0f, 1f)] public float ikutiKepala = 0.9f;   // 0 = diam, 1 = persis kepala
    public float lamaBlend = 0.12f;           // halus masuk/keluar (detik)
    public string[] stateAktif = { "JumpStart", "JumpAir", "JumpLand" };

    Transform head;
    Vector3 headBase, camBase;
    float w;
    bool siap;

    System.Collections.IEnumerator Start()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (cam == null) cam = GetComponentInChildren<Camera>();
        if (animator == null || cam == null) yield break;
        head = animator.GetBoneTransform(HumanBodyBones.Head);
        if (head == null) { Debug.LogWarning("SELACameraEyes: tulang Head tidak ditemukan (avatar Humanoid?).", this); yield break; }
        yield return null;                    // tunggu FirstPersonController menata kamera
        yield return null;
        headBase = transform.InverseTransformPoint(head.position);
        camBase = cam.transform.localPosition;
        siap = true;
    }

    bool Aktif()
    {
        var st = animator.GetCurrentAnimatorStateInfo(0);
        foreach (var n in stateAktif) if (st.IsName(n)) return true;
        if (animator.IsInTransition(0))
        {
            var nx = animator.GetNextAnimatorStateInfo(0);
            foreach (var n in stateAktif) if (nx.IsName(n)) return true;
        }
        return false;
    }

    void LateUpdate()
    {
        if (!siap) return;
        w = Mathf.MoveTowards(w, Aktif() ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, lamaBlend));
        if (w <= 0.001f) return;
        Vector3 delta = transform.InverseTransformPoint(head.position) - headBase;
        Vector3 target = camBase + delta * ikutiKepala;
        cam.transform.localPosition = Vector3.Lerp(cam.transform.localPosition, target, w);
    }
}