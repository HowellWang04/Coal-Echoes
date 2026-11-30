using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Switches the scene between day and the moonlit night of level four and the ending.
// The night sky, exposure, fog and grading live in the moonlight Volume's profile; this turns that
// Volume on and makes the sun into the moon. The sky cubemap changes in one frame, so switch
// while the screen is black.
public sealed class MoonlightController : MonoBehaviour
{
    // Progress id the level three ride marks on reaching the summit station.
    public const string SummitArrivalId = "summit_arrival";

    [SerializeField] private Volume moonlightVolume;
    [SerializeField] private Light sunLight;
    [SerializeField] private Light cameraFlash;
    [Tooltip("Looping wind that plays on wake; it is switched on with the night.")]
    [SerializeField] private AudioSource nightWind;
    [Tooltip("Looping daytime wind that plays on wake; it is switched off with the night.")]
    [SerializeField] private AudioSource dayWind;
    [Tooltip("The sand haze over the factory; it is there only by day.")]
    [SerializeField] private GameObject sandstorm;
    [Tooltip("The heat shimmer over the factory; it goes when the player boards the cableway and stays off through the night.")]
    [SerializeField] private GameObject heatHaze;
    [Tooltip("The realtime probes seen both by day and by night: the one over the factory and the guardhouse's. " +
             "They capture only when enabled, so they are enabled again after each switch; otherwise the night " +
             "exposure blows the day they hold up to white.")]
    [SerializeField] private HDProbe[] reflectionProbes;

    [Header("Night")]
    [Tooltip("Points from the moon in the night HDRI; turn the HDRI rotation with it.")]
    [SerializeField] private Vector3 moonRotation;
    [SerializeField, Min(0f)] private float moonIntensity = 0.5f;
    [SerializeField] private float moonTemperature = 8000f;
    [Tooltip("Scaled down with the night exposure, so the flash lights a photo as it does by day.")]
    [SerializeField, Min(0f)] private float nightFlashIntensity = 150f;

    // The day as it was before the switch; serialized so a night previewed in the editor
    // still finds its way back after a script reload.
    [SerializeField, HideInInspector] private Quaternion sunRotation;
    [SerializeField, HideInInspector] private float sunIntensity;
    [SerializeField, HideInInspector] private float sunTemperature;
    [SerializeField, HideInInspector] private float dayFlashIntensity;

    public bool IsNight => moonlightVolume.weight > 0f;

    // Debug Tools drags this while tuning the night; the moon follows at once.
    public float MoonIntensity
    {
        get => moonIntensity;
        set
        {
            moonIntensity = value;
            if (IsNight) sunLight.intensity = value;
        }
    }

    private void OnEnable()
    {
        GameSaveManager.SavesCleared += SetDay;
    }

    private void OnDisable()
    {
        GameSaveManager.SavesCleared -= SetDay;
    }

    private void Start()
    {
        SetNight(GameProgress.IsUsed(SummitArrivalId));
    }

    private void SetDay() => SetNight(false);

    // Looking back at the plant from the bucket, the shimmer would only blur it.
    public void HideHeatHaze() => heatHaze.SetActive(false);

    public void SetNight(bool night)
    {
        if (night == IsNight) return;
        if (night)
        {
            sunRotation = sunLight.transform.rotation;
            sunIntensity = sunLight.intensity;
            sunTemperature = sunLight.colorTemperature;
            dayFlashIntensity = cameraFlash.intensity;
        }

        moonlightVolume.weight = night ? 1f : 0f;
        sunLight.transform.rotation = night ? Quaternion.Euler(moonRotation) : sunRotation;
        sunLight.intensity = night ? moonIntensity : sunIntensity;
        sunLight.colorTemperature = night ? moonTemperature : sunTemperature;
        cameraFlash.intensity = night ? nightFlashIntensity : dayFlashIntensity;
        nightWind.gameObject.SetActive(night);
        dayWind.gameObject.SetActive(!night);
        sandstorm.SetActive(!night);
        heatHaze.SetActive(!night);
        foreach (var probe in reflectionProbes)
        {
            probe.enabled = false;
            probe.enabled = true;
        }
    }
}
