using UnityEngine;

// Makes a steady wind loop come in gusts. A gust is louder and brighter at once, as real wind is,
// so the volume and a low-pass cutoff follow the same slowly wandering strength.
[RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
public sealed class WindGusts : MonoBehaviour
{
    [Tooltip("Rough seconds from one gust to the next.")]
    [SerializeField] private float gustPeriod = 8f;
    [Tooltip("Volume between gusts, as a share of the AudioSource's own volume.")]
    [SerializeField, Range(0f, 1f)] private float calmVolume = 0.4f;
    [SerializeField] private float calmCutoff = 1200f;
    [SerializeField] private float gustCutoff = 8000f;

    private AudioSource source;
    private AudioLowPassFilter lowPass;
    private float fullVolume;
    private float seed;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        lowPass = GetComponent<AudioLowPassFilter>();
        fullVolume = source.volume;
        seed = Random.value * 100f;
    }

    private void OnEnable() => Apply();

    private void Update() => Apply();

    private void Apply()
    {
        float t = Time.time / gustPeriod;
        // Slow swells, with quicker flurries riding on them.
        float noise = Mathf.PerlinNoise(seed, t) * 0.75f + Mathf.PerlinNoise(seed + 50f, t * 3f) * 0.25f;
        float strength = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.7f, noise));

        source.volume = fullVolume * Mathf.Lerp(calmVolume, 1f, strength);
        lowPass.cutoffFrequency = Mathf.Lerp(calmCutoff, gustCutoff, strength * strength);
    }
}
