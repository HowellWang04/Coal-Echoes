using DG.Tweening;
using UnityEngine;

// The sound under the menu and the opening. While the 1980 photo is up the plant is heard at work far
// below; as the decades pass it recedes into nothing under a rising wind; the high wind holds while the
// camera looks at the sky, then hands over to the level's own wind as the camera comes down to the gate.
// The level winds set their volume every frame, so this runs after them and scales what they wrote.
[DefaultExecutionOrder(1000)]
public sealed class MenuAmbience : MonoBehaviour
{
    [SerializeField] private AudioSource factory;
    [SerializeField] private AudioLowPassFilter factoryLowPass;
    [SerializeField] private AudioSource skyWind;
    [SerializeField] private AudioLowPassFilter skyWindLowPass;
    [Tooltip("The level's wind loops, kept silent from the menu until the camera comes down to the gate.")]
    [SerializeField] private AudioSource[] levelWinds;

    [SerializeField] private float menuFadeIn = 2f;
    [Tooltip("Low-pass cutoff of the plant on the menu, and once it has receded into the distance.")]
    [SerializeField] private float factoryCutoff = 5000f;
    [SerializeField] private float factoryFarCutoff = 300f;
    [Tooltip("Low-pass cutoff of the high wind as it rises, and once it blows in full.")]
    [SerializeField] private float windStartCutoff = 800f;
    [SerializeField] private float windCutoff = 12000f;
    [Tooltip("Seconds of the cross-fade from the high wind to the level's wind, from the start of the descent.")]
    [SerializeField] private float landingDuration = 3f;
    [Tooltip("Seconds to bring the level's wind back when the menu closes early, as with Continue.")]
    [SerializeField] private float closeDuration = 1f;

    private float factoryVolume;
    private float skyWindVolume;
    private float factoryLevel;
    private float factoryDistance;
    private float windLevel;
    private float windRise;
    private float groundLevel = 1f;
    private Sequence sequence;

    private void Awake()
    {
        // The Inspector volumes are the full levels; the clips stay silent until called on.
        factoryVolume = factory.volume;
        skyWindVolume = skyWind.volume;
    }

    public void PlayMenu()
    {
        Restart();
        factoryLevel = 0f;
        factoryDistance = 0f;
        windLevel = 0f;
        groundLevel = 0f;
        factory.Play();
        sequence.Append(DOTween.To(() => factoryLevel, value => factoryLevel = value, 1f, menuFadeIn));
    }

    // Decades pass in a few seconds: the plant fades and dulls into the distance while the wind swells.
    public void PassTime(float duration)
    {
        Restart();
        skyWind.Play();
        sequence.Join(DOTween.To(() => factoryLevel, value => factoryLevel = value, 0f, duration).SetEase(Ease.InSine))
            .Join(DOTween.To(() => factoryDistance, value => factoryDistance = value, 1f, duration).SetEase(Ease.OutSine))
            .Join(DOTween.To(() => windLevel, value => windLevel = value, 1f, duration).SetEase(Ease.InQuad))
            .Join(DOTween.To(() => windRise, value => windRise = value, 1f, duration).SetEase(Ease.InQuad))
            .AppendCallback(factory.Stop);
    }

    // The two winds are unrelated recordings, so an equal-power fade keeps the loudness steady.
    public void Land() => CrossFadeToGround(landingDuration);

    // The menu is closing; whatever is still playing gives way to the level's wind.
    public void Close()
    {
        if (groundLevel < 1f) CrossFadeToGround(closeDuration);
    }

    private void CrossFadeToGround(float duration)
    {
        Restart();
        float startFactory = factoryLevel;
        float startWind = windLevel;
        float startGround = groundLevel;
        sequence.Append(DOTween.To(() => 0f, t =>
            {
                float fadeOut = Mathf.Cos(t * Mathf.PI * 0.5f);
                factoryLevel = startFactory * fadeOut;
                windLevel = startWind * fadeOut;
                groundLevel = Mathf.Lerp(startGround, 1f, Mathf.Sin(t * Mathf.PI * 0.5f));
            }, 1f, duration))
            .AppendCallback(() =>
            {
                factory.Stop();
                skyWind.Stop();
            });
    }

    private void Restart()
    {
        sequence?.Kill();
        sequence = DOTween.Sequence().SetUpdate(true);
    }

    private void LateUpdate()
    {
        factory.volume = factoryVolume * factoryLevel;
        factoryLowPass.cutoffFrequency = ExpLerp(factoryCutoff, factoryFarCutoff, factoryDistance);
        skyWind.volume = skyWindVolume * windLevel;
        skyWindLowPass.cutoffFrequency = ExpLerp(windStartCutoff, windCutoff, windRise);
        // Only a running wind has its volume rewritten each frame; scaling a switched-off one would keep.
        foreach (AudioSource wind in levelWinds)
            if (wind.isActiveAndEnabled) wind.volume *= groundLevel;
    }

    // Cutoffs are heard by octave, so they sweep evenly in log frequency.
    private static float ExpLerp(float from, float to, float t) => from * Mathf.Pow(to / from, t);

    private void OnDestroy() => sequence?.Kill();
}
