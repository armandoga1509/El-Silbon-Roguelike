using UnityEngine;

// El Silbón: jefe final. Su silbido invierte la lógica habitual del audio, siguiendo la leyenda:
// "si lo oyes cerca, está lejos; si lo oyes lejos, está cerca".
// Aquí: suena fuerte cuando está lejos y casi se apaga cuando se acerca.
[RequireComponent(typeof(EnemyAI))]
[RequireComponent(typeof(Health))]
public class SilbonBoss : MonoBehaviour
{
    [Header("Silbido")]
    [Tooltip("Pon aquí tu propio sonido grabado. Si queda vacío se usa un silbido generado por código (placeholder).")]
    public AudioClip customWhistle;
    public float loudDistance = 30f;     // a esta distancia o más suena a todo volumen
    public float silentDistance = 4f;    // a esta distancia o menos casi se apaga
    [Range(0f, 1f)] public float maxVolume = 0.8f;
    [Range(0f, 0.3f)] public float minVolume = 0.04f;

    [Header("Fase 2")]
    [Range(0f, 1f)] public float phase2Threshold = 0.5f;
    public float phase2SpeedMultiplier = 1.3f;
    public float phase2CooldownMultiplier = 0.7f;

    AudioSource src;
    EnemyAI ai;
    Health hp;
    Transform player;
    bool phase2;

    void Start()
    {
        ai = GetComponent<EnemyAI>();
        hp = GetComponent<Health>();
        var p = FindObjectOfType<PlayerController>();
        if (p != null) player = p.transform;

        src = gameObject.AddComponent<AudioSource>();
        src.clip = customWhistle != null ? customWhistle : GenerateWhistle();
        src.loop = true;
        src.spatialBlend = 1f;                       // 3D: se oye de qué lado viene
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 200f;                      // sin atenuación por distancia del motor:
        src.maxDistance = 250f;                      // el volumen lo controlamos nosotros
        src.dopplerLevel = 0f;
        src.volume = minVolume;
        src.Play();
    }

    void Update()
    {
        if (player == null || src == null) return;

        // Volumen invertido: lejos = fuerte, cerca = casi silencio
        float dist = Vector3.Distance(player.position, transform.position);
        float t = Mathf.InverseLerp(silentDistance, loudDistance, dist);
        src.volume = Mathf.Lerp(minVolume, maxVolume, t);

        if (!phase2 && hp.Current <= hp.maxHealth * phase2Threshold)
            EnterPhase2();
    }

    void EnterPhase2()
    {
        phase2 = true;
        ai.moveSpeed *= phase2SpeedMultiplier;
        ai.attackCooldown *= phase2CooldownMultiplier;
        src.pitch = 1.15f;   // el silbido se vuelve más agudo
    }

    // Silbido de placeholder: glissando ascendente, nota sostenida con vibrato y descenso, con un poco de aire.
    // Termina en silencio, así que el loop no hace clic.
    static AudioClip GenerateWhistle()
    {
        const int rate = 44100;
        const float dur = 3f;
        int n = Mathf.RoundToInt(rate * dur);
        float[] data = new float[n];
        double phase = 0.0;
        var rng = new System.Random(7);

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            float f, a;
            if (t < 1.2f)      { float k = t / 1.2f; f = Mathf.Lerp(600f, 1500f, k * k); a = Mathf.Sin(k * Mathf.PI * 0.5f); }
            else if (t < 1.7f) { f = 1500f; a = 1f; }
            else if (t < 2.6f) { float k = (t - 1.7f) / 0.9f; f = Mathf.Lerp(1500f, 700f, k); a = 1f - k; }
            else               { f = 700f; a = 0f; }

            f += Mathf.Sin(t * 2f * Mathf.PI * 6f) * 18f;   // vibrato
            phase += 2.0 * System.Math.PI * f / rate;
            if (phase > 2.0 * System.Math.PI) phase -= 2.0 * System.Math.PI;

            float breath = ((float)rng.NextDouble() * 2f - 1f) * 0.03f;
            data[i] = (Mathf.Sin((float)phase) * 0.6f + breath) * a * 0.8f;
        }

        var clip = AudioClip.Create("SilbonWhistle", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
