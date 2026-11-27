using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class FootstepAudio : MonoBehaviour
{
    [Header("Audio")]
    public AudioClip[] daftarSuaraLangkah;
    [Range(0f, 1f)] public float volume = 0.7f;

    [Header("Pengaturan Langkah")]
    public float jarakPerLangkah = 1.1f;
    public float kecepatanMinimal = 0.2f;
    public bool suara3D = true;
    public bool klipRekamanPanjang = false;

    AudioSource audioSource;
    Vector3 posisiSebelumnya;
    float akumulasiJarak;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = klipRekamanPanjang;
        audioSource.spatialBlend = suara3D ? 1f : 0f;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = 12f;
        posisiSebelumnya = transform.position;
    }

    void Update()
    {
        Vector3 selisih = transform.position - posisiSebelumnya;
        selisih.y = 0f;
        posisiSebelumnya = transform.position;

        float jarakFrame = selisih.magnitude;
        float kecepatan = Time.deltaTime > 0f ? jarakFrame / Time.deltaTime : 0f;

        if (kecepatan < kecepatanMinimal || kecepatan > 10f)
        {
            akumulasiJarak = jarakPerLangkah * 0.85f;
            if (audioSource.isPlaying) audioSource.Stop();
            return;
        }

        if (klipRekamanPanjang)
        {
            if (!audioSource.isPlaying) PutarLangkah();
            return;
        }

        akumulasiJarak += jarakFrame;

        if (akumulasiJarak >= jarakPerLangkah)
        {
            akumulasiJarak = 0f;
            PutarLangkah();
        }
    }

    void PutarLangkah()
    {
        if (daftarSuaraLangkah == null || daftarSuaraLangkah.Length == 0) return;

        AudioClip klip = daftarSuaraLangkah[Random.Range(0, daftarSuaraLangkah.Length)];
        if (klip != null)
        {
            audioSource.clip = klip;
            audioSource.volume = volume;
            audioSource.pitch = klipRekamanPanjang ? 1f : Random.Range(0.92f, 1.08f);
            audioSource.Play();
        }
    }
}
