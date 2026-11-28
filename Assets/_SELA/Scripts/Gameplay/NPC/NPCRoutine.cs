using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum NPCAktivitas { Jalan, Diam, Duduk, Mengetik, Tidur, Jongkok, PegangBarang }

[System.Serializable]
public class NPCLangkah
{
    public string nama = "Langkah";
    public NPCAktivitas aktivitas = NPCAktivitas.Diam;
    [Tooltip("Tujuan. Panah biru (sumbu Z) = arah hadap NPC saat tiba. Kosong = beraktivitas di tempat.")]
    public Transform titik;
    [Tooltip("Lama beraktivitas (detik), dipilih acak antara Min dan Max. Tidak berlaku untuk Jalan.")]
    public float durasiMin = 5f;
    public float durasiMax = 8f;
}

public class NPCRoutine : MonoBehaviour
{
    [Header("Referensi")]
    public Animator animator;
    [Tooltip("Centang bila NPC punya NavMeshAgent dan lantai sudah di-bake. Kosong = berjalan lurus ke titik.")]
    public bool pakaiNavMesh = false;

    [Header("Gerak")]
    [Tooltip("Samakan dengan kecepatan klip Jalan (1,6 m/detik) supaya kaki tidak meluncur.")]
    public float kecepatanJalan = 1.6f;
    public float kecepatanPutar = 240f;
    public float jarakTiba = 0.08f;
    public float batasWaktuJalan = 40f;

    [Header("Rutinitas")]
    public List<NPCLangkah> rutinitas = new List<NPCLangkah>();
    public bool ulang = true;
    [Tooltip("Pilih langkah secara acak, bukan berurutan.")]
    public bool acak = false;
    [Tooltip("Jeda awal acak (0..nilai ini) supaya beberapa NPC tidak serempak.")]
    public float jedaAwalAcak = 2f;

    [Header("Lama animasi peralihan (detik)")]
    public float waktuDuduk = 1.7f;
    public float waktuBerdiriDariDuduk = 1.6f;
    public float waktuTidur = 2.4f;
    public float waktuBangun = 2.3f;
    public float waktuAmbil = 0.9f;
    public float waktuTaruh = 2.0f;

    [Header("Audio NPC (Opsional - 3D)")]
    public AudioSource npcAudioSource;
    public AudioClip suaraJalan;
    public AudioClip suaraMengetik;
    public AudioClip suaraDudukTidur;

    NavMeshAgent agent;
    Vector3 lastPos;
    float speedParam;
    bool sedangNgobrol;
    Transform targetNgobrol;
    bool sedangPosisiFurnitur;

    public void SetNgobrol(bool aktif, Transform pemain = null)
    {
        sedangNgobrol = aktif;
        targetNgobrol = pemain;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = aktif;
            if (aktif) agent.velocity = Vector3.zero;
        }
    }

    IEnumerator Start()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;

        agent = GetComponent<NavMeshAgent>();
        if (pakaiNavMesh && agent == null)
        {
            Debug.LogWarning("NPCRoutine: 'Pakai Nav Mesh' dicentang tapi tidak ada NavMeshAgent. Memakai jalan lurus.", this);
            pakaiNavMesh = false;
        }
        if (agent != null)
        {
            agent.enabled = pakaiNavMesh;
            if (pakaiNavMesh)
            {
                agent.speed = kecepatanJalan; agent.angularSpeed = kecepatanPutar;
                agent.acceleration = 8f; agent.stoppingDistance = jarakTiba;
            }
        }

        lastPos = transform.position;

        if (npcAudioSource != null)
        {
            npcAudioSource.loop = true;
            npcAudioSource.playOnAwake = false;
        }

        if (rutinitas.Count == 0) { Debug.LogWarning("NPCRoutine: daftar Rutinitas kosong.", this); yield break; }

        yield return new WaitForSeconds(Random.Range(0f, jedaAwalAcak));

        int i = 0;
        while (true)
        {
            while (sedangNgobrol) yield return null;
            NPCLangkah l = acak ? rutinitas[Random.Range(0, rutinitas.Count)] : rutinitas[i];
            yield return Jalankan(l);
            i++;
            if (i >= rutinitas.Count)
            {
                if (!ulang) yield break;
                i = 0;
            }
        }
    }

    void Update()
    {
        if (sedangNgobrol && targetNgobrol != null && !sedangPosisiFurnitur)
        {
            Vector3 arah = targetNgobrol.position - transform.position;
            arah.y = 0f;
            if (arah.sqrMagnitude > 0.001f)
            {
                Quaternion rot = Quaternion.LookRotation(arah);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, kecepatanPutar * Time.deltaTime);
            }
        }

        if (animator == null) return;
        Vector3 d = transform.position - lastPos; d.y = 0f; lastPos = transform.position;
        float s = (sedangNgobrol || Time.deltaTime <= 0f) ? 0f : Mathf.Min(d.magnitude / Time.deltaTime, 10f);
        speedParam = Mathf.Lerp(speedParam, s / kecepatanJalan, Time.deltaTime * 10f);
        animator.SetFloat("Speed", Mathf.Clamp(speedParam, 0f, 2f));

        if (npcAudioSource != null && suaraJalan != null)
        {
            bool sedangBerjalan = !sedangNgobrol && !sedangPosisiFurnitur && s > 0.15f;
            if (sedangBerjalan)
            {
                if (npcAudioSource.clip != suaraJalan)
                {
                    npcAudioSource.clip = suaraJalan;
                    npcAudioSource.loop = true;
                    npcAudioSource.Play();
                }
                else if (!npcAudioSource.isPlaying)
                {
                    npcAudioSource.Play();
                }
            }
            else if (npcAudioSource.clip == suaraJalan && npcAudioSource.isPlaying)
            {
                npcAudioSource.Stop();
            }
        }
    }

    IEnumerator TungguDenganJeda(float detik)
    {
        float sisa = detik;
        while (sisa > 0f)
        {
            if (!sedangNgobrol) sisa -= Time.deltaTime;
            yield return null;
        }
    }

    IEnumerator Jalankan(NPCLangkah l)
    {
        yield return PergiKe(l.titik);
        while (sedangNgobrol) yield return null;

        float lama = Random.Range(l.durasiMin, Mathf.Max(l.durasiMin, l.durasiMax));

        bool butuhPresisi = (l.aktivitas == NPCAktivitas.Duduk || l.aktivitas == NPCAktivitas.Mengetik || l.aktivitas == NPCAktivitas.Tidur);
        sedangPosisiFurnitur = butuhPresisi;
        if (butuhPresisi && l.titik != null)
        {
            if (agent != null && agent.enabled) agent.enabled = false;
            yield return PosisikanTepat(l.titik);
        }

        switch (l.aktivitas)
        {
            case NPCAktivitas.Diam:
                yield return TungguDenganJeda(lama);
                break;

            case NPCAktivitas.Duduk:
                B("IsSitting", true);
                yield return TungguDenganJeda(waktuDuduk + lama);
                while (sedangNgobrol) yield return null;
                B("IsSitting", false);
                yield return new WaitForSeconds(waktuBerdiriDariDuduk);
                break;

            case NPCAktivitas.Mengetik:
                B("IsSitting", true);
                yield return new WaitForSeconds(waktuDuduk);
                B("IsTyping", true);
                yield return TungguDenganJeda(lama);
                while (sedangNgobrol) yield return null;
                B("IsTyping", false);
                yield return new WaitForSeconds(0.3f);
                B("IsSitting", false);
                yield return new WaitForSeconds(waktuBerdiriDariDuduk);
                break;

            case NPCAktivitas.Tidur:
                B("IsLying", true);
                yield return TungguDenganJeda(waktuTidur + lama);
                while (sedangNgobrol) yield return null;
                B("IsLying", false);
                yield return new WaitForSeconds(waktuBangun);
                break;

            case NPCAktivitas.Jongkok:
                B("IsCrouching", true);
                yield return TungguDenganJeda(lama);
                while (sedangNgobrol) yield return null;
                B("IsCrouching", false);
                yield return new WaitForSeconds(0.6f);
                break;

            case NPCAktivitas.PegangBarang:
                if (animator) animator.SetTrigger("Interact");
                yield return new WaitForSeconds(waktuAmbil);
                B("IsHolding", true);
                yield return TungguDenganJeda(lama);
                while (sedangNgobrol) yield return null;
                B("IsHolding", false);
                yield return new WaitForSeconds(waktuTaruh);
                break;

            case NPCAktivitas.Jalan:
                break;
        }

        sedangPosisiFurnitur = false;
        if (butuhPresisi && pakaiNavMesh && agent != null)
        {
            agent.enabled = true;
            if (agent.isOnNavMesh) agent.Warp(transform.position);
        }
    }

    IEnumerator PosisikanTepat(Transform t)
    {
        Vector3 awalPos = transform.position;
        Quaternion awalRot = transform.rotation;
        Quaternion targetRot = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
        float durasi = 0.25f;
        float elapsed = 0f;

        while (elapsed < durasi)
        {
            elapsed += Time.deltaTime;
            float k = elapsed / durasi;
            transform.position = Vector3.Lerp(awalPos, t.position, k);
            transform.rotation = Quaternion.Slerp(awalRot, targetRot, k);
            yield return null;
        }
        transform.position = t.position;
        transform.rotation = targetRot;
    }

    IEnumerator PergiKe(Transform t)
    {
        if (t == null) yield break;
        float mulai = Time.time;

        if (pakaiNavMesh && agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(t.position);
            yield return null;
            while ((agent.pathPending || agent.remainingDistance > jarakTiba + 0.02f) && Time.time - mulai < batasWaktuJalan)
            {
                if (sedangNgobrol)
                {
                    agent.isStopped = true;
                    while (sedangNgobrol) yield return null;
                    agent.isStopped = false;
                    agent.SetDestination(t.position);
                    yield return null;
                }
                yield return null;
            }
            agent.isStopped = true;
            agent.ResetPath();
        }
        else
        {
            Vector3 tujuan = new Vector3(t.position.x, transform.position.y, t.position.z);
            while (Time.time - mulai < batasWaktuJalan)
            {
                if (sedangNgobrol) { yield return null; continue; }
                Vector3 ke = tujuan - transform.position; ke.y = 0f;
                if (ke.magnitude <= jarakTiba) break;
                Quaternion hadap = Quaternion.LookRotation(ke);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, hadap, kecepatanPutar * Time.deltaTime);
                                if (Quaternion.Angle(transform.rotation, hadap) < 40f)
                    transform.position = Vector3.MoveTowards(transform.position, tujuan, kecepatanJalan * Time.deltaTime);
                yield return null;
            }
        }
        while (sedangNgobrol) yield return null;
        yield return Hadap(t.rotation);
    }

    IEnumerator Hadap(Quaternion arah)
    {
        Quaternion target = Quaternion.Euler(0f, arah.eulerAngles.y, 0f);
        while (Quaternion.Angle(transform.rotation, target) > 1f)
        {
            if (sedangNgobrol) { yield return null; continue; }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, kecepatanPutar * Time.deltaTime);
            yield return null;
        }
        transform.rotation = target;
    }

    void B(string nama, bool nilai) { if (animator != null) animator.SetBool(nama, nilai); }

    void OnDrawGizmosSelected()
    {
        Vector3 prev = transform.position;
        for (int i = 0; i < rutinitas.Count; i++)
        {
            var l = rutinitas[i];
            if (l.titik == null) continue;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(prev + Vector3.up * 0.1f, l.titik.position + Vector3.up * 0.1f);
            Gizmos.DrawWireSphere(l.titik.position + Vector3.up * 0.1f, 0.15f);
            Gizmos.color = Color.blue;
            Gizmos.DrawRay(l.titik.position + Vector3.up * 0.1f, l.titik.forward * 0.4f);
            prev = l.titik.position;
#if UNITY_EDITOR
            UnityEditor.Handles.Label(l.titik.position + Vector3.up * 0.4f, (i + 1) + ". " + l.nama + " (" + l.aktivitas + ")");
#endif
        }
    }
}

