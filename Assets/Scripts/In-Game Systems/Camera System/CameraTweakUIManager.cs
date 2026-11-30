using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public class CameraTweakUIManager : MonoBehaviour
{
    [Header("Camera Ref")]
    [SerializeField] private Camera photoCamera;

    [Header("Photo Volume Refs")]
    [SerializeField] private Volume previewVolume;
    [SerializeField] private Volume fullscreenVolume;

    [Header("UI Components Refs")]
    [SerializeField] private GameObject cameraTab;
    [SerializeField] private GameObject postTab;
    [SerializeField] private Button cameraTabButton;
    [SerializeField] private Button postTabButton;
    [SerializeField] private Button resetButton;
    [SerializeField] private Toggle gridToggle;
    [SerializeField] private GameObject gridOverlay;

    [Header("Focal Length")]
    [SerializeField] private Slider focalLengthSlider;
    [SerializeField] private TMP_Text focalLengthText;

    [Header("Range (mm)")]
    [SerializeField] private float minFocalLength = 7f;
    [SerializeField] private float maxFocalLength = 275f;

    [Header("Depth of Field")]
    [SerializeField] private Slider apertureSlider;
    [SerializeField] private TMP_Text apertureText;
    [SerializeField] private float minAperture = 1.4f;
    [SerializeField] private float maxAperture = 16f;

    [Header("Focus Distance")]
    [SerializeField] private Slider focusDistanceSlider;
    [SerializeField] private TMP_Text focusDistanceText;
    [SerializeField] private float minFocusDistance = 0.1f;
    [SerializeField] private float maxFocusDistance = 1000f;

    // Yellow bands on the three sliders mark the settings that would frame and focus a guide target and keep
    // all of it sharp: the Room 207 map and the two photos from the ridge, each an active echo only while its
    // hint waits for the photo, so one at most is guided at a time.
    [Header("Echo Range Bands")]
    [SerializeField] private EchoTargetDetector echoTargetDetector;
    [SerializeField] private EchoTrigger[] rangeGuideTargets;
    [SerializeField] private RectTransform focalLengthBand;
    [SerializeField] private RectTransform apertureBand;
    [SerializeField] private RectTransform focusDistanceBand;
    // When a slider's handle enters its band, the band hops: it grows taller, then settles with a small squash.
    [SerializeField] private float bandHopHeight = 2f;
    [SerializeField] private float bandHopDuration = .45f;
    // While the handle is still outside its band, the band beats like a pulse, two quick swells then a rest,
    // so the eye goes to it; it holds still once the handle is inside.
    [SerializeField] private float bandPulseHeight = .7f;
    [SerializeField] private float bandPulsePeriod = 1.1f;
    // Focus assist: while the guide target is in the frame and the dial is within its focus tolerance, the lens
    // glides onto the target, so a setting that counts also looks sharp, during the task and after the photo.
    // This is how fast it glides there and back.
    [SerializeField] private float focusAssistSpeed = 10f;

    private bool focalInBand;
    private bool apertureInBand;
    private bool focusInBand;

    [Header("Vignette")]
    [SerializeField] private Slider vignetteSlider;
    [SerializeField] private TMP_Text vignetteText;
    [SerializeField] private float minVignette = 0f;
    [SerializeField] private float maxVignette = 1f;

    [Header("Exposure")]
    [SerializeField] private Slider exposureSlider;
    [SerializeField] private TMP_Text exposureText;
    [SerializeField] private float minExposure = -3f;
    [SerializeField] private float maxExposure = 3f;

    [Header("Bloom")]
    [SerializeField] private Slider bloomSlider;
    [SerializeField] private TMP_Text bloomText;
    [SerializeField] private float minBloom = 0f;
    [SerializeField] private float maxBloom = 10f;

    [Header("Saturation")]
    [SerializeField] private Slider saturationSlider;
    [SerializeField] private TMP_Text saturationText;
    [SerializeField] private float minSaturation = -100f;
    [SerializeField] private float maxSaturation = 100f;

    private DepthOfField previewDepthOfField;
    private DepthOfField fullscreenDepthOfField;
    private float defaultFocusDistance;

    private Vignette previewVignette;
    private Vignette fullscreenVignette;
    private ColorAdjustments previewColorAdjustments;
    private ColorAdjustments fullscreenColorAdjustments;
    private Bloom previewBloom;
    private Bloom fullscreenBloom;

    private float defaultFocalLength;
    private float defaultAperture;
    private float defaultVignetteIntensity;
    private float defaultExposure;
    private float defaultBloomIntensity;
    private float defaultSaturation;

    private bool defaultsSaved = false;
    private UITabTransition cameraTabTransition;
    private UITabTransition postTabTransition;
    private UITabTransition activeTabTransition;

    // 35mm full-frame sensor height (24mm)
    private const float SensorHalfHeight = 12f;

    // The distance the slider reads. Echo focus is judged by it; the lens itself may sit on the guide target
    // while focus assist holds it there.
    public float FocusDistance => dialedFocusDistance;
    public float MaxAperture => maxAperture;
    private float dialedFocusDistance;
    private float lensFocusDistance;

    private void Awake()
    {
        if (gridToggle != null) gridToggle.SetIsOnWithoutNotify(false);
        OnGridToggleChanged(false);
        Initialize();
        ConfigureTabTransitions();
    }

    private void Initialize()
    {
        if (defaultsSaved) return;

        if (previewVolume != null)
        {
            previewVolume.profile.TryGet(out previewDepthOfField);
            previewVolume.profile.TryGet(out previewVignette);
            previewVolume.profile.TryGet(out previewColorAdjustments);
            previewVolume.profile.TryGet(out previewBloom);
        }
        if (fullscreenVolume != null)
        {
            fullscreenVolume.profile.TryGet(out fullscreenDepthOfField);
            fullscreenVolume.profile.TryGet(out fullscreenVignette);
            fullscreenVolume.profile.TryGet(out fullscreenColorAdjustments);
            fullscreenVolume.profile.TryGet(out fullscreenBloom);
        }
        DepthOfField startDof = previewDepthOfField != null ? previewDepthOfField : fullscreenDepthOfField;
        if (startDof != null) dialedFocusDistance = lensFocusDistance = startDof.focusDistance.value;
        if (photoCamera != null)
        {
            float fieldOfView = photoCamera.fieldOfView;
            photoCamera.focalLength = FocalLengthFromFov(fieldOfView);
            photoCamera.fieldOfView = fieldOfView;
        }
        SaveDefaults();
    }

    private void OnEnable()
    {
        if (focalLengthSlider != null)
        {
            focalLengthSlider.minValue = 0f;
            focalLengthSlider.maxValue = 1f;
            focalLengthSlider.wholeNumbers = false;
            focalLengthSlider.onValueChanged.AddListener(OnFocalLengthChanged);
            SyncFocalLengthSlider();
        }

        if (apertureSlider != null)
        {
            apertureSlider.minValue = 0f;
            apertureSlider.maxValue = 1f;
            apertureSlider.wholeNumbers = false;
            apertureSlider.onValueChanged.AddListener(OnApertureChanged);
            SyncApertureSlider();
        }

        if (focusDistanceSlider != null)
        {
            focusDistanceSlider.minValue = 0f;
            focusDistanceSlider.maxValue = 1f;
            focusDistanceSlider.wholeNumbers = false;
            focusDistanceSlider.onValueChanged.AddListener(OnFocusDistanceChanged);
            SyncFocusDistanceSlider();
        }

        if (vignetteSlider != null)
        {
            vignetteSlider.minValue = minVignette;
            vignetteSlider.maxValue = maxVignette;
            vignetteSlider.onValueChanged.AddListener(OnVignetteChanged);
            SyncVignetteSlider();
        }

        if (exposureSlider != null)
        {
            exposureSlider.minValue = minExposure;
            exposureSlider.maxValue = maxExposure;
            exposureSlider.onValueChanged.AddListener(OnExposureChanged);
            SyncExposureSlider();
        }

        if (bloomSlider != null)
        {
            bloomSlider.minValue = minBloom;
            bloomSlider.maxValue = maxBloom;
            bloomSlider.onValueChanged.AddListener(OnBloomChanged);
            SyncBloomSlider();
        }

        if (saturationSlider != null)
        {
            saturationSlider.minValue = minSaturation;
            saturationSlider.maxValue = maxSaturation;
            saturationSlider.onValueChanged.AddListener(OnSaturationChanged);
            SyncSaturationSlider();
        }

        // One wheel notch moves a reading by the smallest amount it shows: 1 mm, f/0.1, 0.1 m (1 m from 100 m),
        // 1 %, 0.1 EV, 1 % and 1.
        AddWheelStep(focalLengthSlider, (value, direction) =>
            LogStep(value, direction, minFocalLength, maxFocalLength, _ => 1f));
        AddWheelStep(apertureSlider, (value, direction) =>
            LogStep(value, direction, minAperture, maxAperture, _ => 0.1f));
        AddWheelStep(focusDistanceSlider, (value, direction) =>
            LogStep(value, direction, minFocusDistance, maxFocusDistance,
                distance => (direction > 0 ? distance >= 99.95f : distance > 100.05f) ? 1f : 0.1f));
        AddWheelStep(vignetteSlider, (value, direction) => NextOnGrid(value, direction, 0.01f));
        AddWheelStep(exposureSlider, (value, direction) => NextOnGrid(value, direction, 0.1f));
        AddWheelStep(bloomSlider, (value, direction) =>
            minBloom + NextOnGrid(value - minBloom, direction, (maxBloom - minBloom) * 0.01f));
        AddWheelStep(saturationSlider, (value, direction) => NextOnGrid(value, direction, 1f));

        if (cameraTabButton != null) cameraTabButton.onClick.AddListener(ShowCameraTab);
        if (postTabButton != null)   postTabButton.onClick.AddListener(ShowPostTab);
        if (resetButton != null)     resetButton.onClick.AddListener(ResetCameraTweaks);
        if (gridToggle != null)      gridToggle.onValueChanged.AddListener(OnGridToggleChanged);
        // These keep the camera's mechanical click instead of the UI's pencil, see UIAnimationScope.ownSoundButtons.
        if (cameraTabButton != null) cameraTabButton.onClick.AddListener(PlayButtonSound);
        if (postTabButton != null)   postTabButton.onClick.AddListener(PlayButtonSound);
        if (resetButton != null)     resetButton.onClick.AddListener(PlayButtonSound);
        if (gridToggle != null)      gridToggle.onValueChanged.AddListener(PlayToggleSound);

        ShowCameraTab();
    }

    private void OnDisable()
    {
        if (activeTabTransition != null)
            CompleteTabTransitionState();

        if (focalLengthSlider != null) focalLengthSlider.onValueChanged.RemoveListener(OnFocalLengthChanged);
        if (apertureSlider != null)    apertureSlider.onValueChanged.RemoveListener(OnApertureChanged);
        if (focusDistanceSlider != null) focusDistanceSlider.onValueChanged.RemoveListener(OnFocusDistanceChanged);
        if (vignetteSlider != null)    vignetteSlider.onValueChanged.RemoveListener(OnVignetteChanged);
        if (exposureSlider != null)    exposureSlider.onValueChanged.RemoveListener(OnExposureChanged);
        if (bloomSlider != null)       bloomSlider.onValueChanged.RemoveListener(OnBloomChanged);
        if (saturationSlider != null)  saturationSlider.onValueChanged.RemoveListener(OnSaturationChanged);
        if (cameraTabButton != null)   cameraTabButton.onClick.RemoveListener(ShowCameraTab);
        if (postTabButton != null)     postTabButton.onClick.RemoveListener(ShowPostTab);
        if (resetButton != null)       resetButton.onClick.RemoveListener(ResetCameraTweaks);
        if (gridToggle != null)        gridToggle.onValueChanged.RemoveListener(OnGridToggleChanged);
        if (cameraTabButton != null)   cameraTabButton.onClick.RemoveListener(PlayButtonSound);
        if (postTabButton != null)     postTabButton.onClick.RemoveListener(PlayButtonSound);
        if (resetButton != null)       resetButton.onClick.RemoveListener(PlayButtonSound);
        if (gridToggle != null)        gridToggle.onValueChanged.RemoveListener(PlayToggleSound);
    }

    // ── Echo Range Bands ──────────────────────────────────────────

    private void Update()
    {
        float minFocal = 0f, maxFocal = 0f, nearFocus = 0f, farFocus = 0f;
        EchoTrigger guided = null;
        if (echoTargetDetector != null)
            foreach (var target in rangeGuideTargets)
                if (echoTargetDetector.TryGetLensRange(target, out minFocal, out maxFocal, out nearFocus, out farFocus))
                {
                    guided = target;
                    break;
                }
        bool show = guided != null;
        // From the f-number that keeps the whole sheet sharp to the slider's end; no band for a target that asks none.
        float apertureNeeded = show ? echoTargetDetector.ApertureNeeded(guided) : 0f;
        bool focalShown = ShowBand(focalLengthBand, show, minFocal, maxFocal, minFocalLength, maxFocalLength);
        bool apertureShown = ShowBand(apertureBand, apertureNeeded > 0f, apertureNeeded, maxAperture, minAperture, maxAperture);
        // A target that needs no focus gives an empty window, which hides the band.
        bool focusShown = ShowBand(focusDistanceBand, show, nearFocus, farFocus, minFocusDistance, maxFocusDistance);
        focalInBand = HopOnEntry(focalLengthBand, focalLengthSlider, focalShown, focalInBand);
        apertureInBand = HopOnEntry(apertureBand, apertureSlider, apertureShown, apertureInBand);
        focusInBand = HopOnEntry(focusDistanceBand, focusDistanceSlider, focusShown, focusInBand);
        Pulse(focalLengthBand, focalShown, focalInBand);
        Pulse(apertureBand, apertureShown, apertureInBand);
        Pulse(focusDistanceBand, focusShown, focusInBand);

        // Unlike the bands, assist outlasts the echo: once the map is photographed it still pulls the lens onto it.
        // Only a target judged by a focus tolerance gets it; the ridge photos go by the blur circle, which is sharp
        // as it is.
        float targetDepth = 0f;
        bool assist = false;
        if (echoTargetDetector != null)
            foreach (var target in rangeGuideTargets)
            {
                assist = target.FocusTolerance > 0f && echoTargetDetector.TryGetFocusDepth(target, out targetDepth)
                    && Mathf.Abs(dialedFocusDistance - targetDepth) <= target.FocusTolerance;
                if (assist) break;
            }
        float lensTarget = assist ? targetDepth : dialedFocusDistance;
        if (lensFocusDistance != lensTarget)
        {
            lensFocusDistance = Mathf.Lerp(lensFocusDistance, lensTarget, 1f - Mathf.Exp(-focusAssistSpeed * Time.unscaledDeltaTime));
            if (Mathf.Abs(lensFocusDistance - lensTarget) < .001f) lensFocusDistance = lensTarget;
            ApplyLensFocus(lensFocusDistance);
        }
    }

    private bool HopOnEntry(RectTransform band, Slider slider, bool shown, bool wasInside)
    {
        if (band == null || slider == null) return false;
        float value = slider.normalizedValue;
        bool inside = shown && value >= band.anchorMin.x && value <= band.anchorMax.x;
        if (inside && !wasInside) Hop(band);
        return inside;
    }

    private void Pulse(RectTransform band, bool shown, bool inside)
    {
        if (band == null || !shown || DOTween.IsTweening(band)) return;
        float height = 1f;
        if (!inside)
        {
            float phase = Time.unscaledTime / bandPulsePeriod % 1f;
            height += bandPulseHeight * (Beat(phase, .1f) + .6f * Beat(phase, .3f));
        }
        band.localScale = new Vector3(1f, height, 1f);
    }

    private static float Beat(float phase, float at)
    {
        float d = (phase - at) / .06f;
        return Mathf.Exp(-d * d);
    }

    // A quick rise eased out like a throw, then a fall that overshoots a little below its height and settles.
    private void Hop(RectTransform band)
    {
        band.DOKill();
        band.localScale = Vector3.one;
        DOTween.Sequence()
            .Append(band.DOScaleY(bandHopHeight, bandHopDuration * .3f).SetEase(Ease.OutQuad))
            .Append(band.DOScaleY(1f, bandHopDuration * .7f).SetEase(Ease.OutBack, 2.5f))
            .SetTarget(band)
            .SetUpdate(true);
    }

    // The band spans the readings from low to high on the slider's log scale; nothing reachable hides it.
    private static bool ShowBand(RectTransform band, bool show, float low, float high, float min, float max)
    {
        if (band == null) return false;
        low = Mathf.Max(low, min);
        high = Mathf.Min(high, max);
        show &= low < high;
        if (band.gameObject.activeSelf != show) band.gameObject.SetActive(show);
        if (!show)
        {
            band.DOKill();
            band.localScale = Vector3.one;
            return false;
        }
        band.anchorMin = new Vector2(Mathf.Log(low / min) / Mathf.Log(max / min), band.anchorMin.y);
        band.anchorMax = new Vector2(Mathf.Log(high / min) / Mathf.Log(max / min), band.anchorMax.y);
        return true;
    }

    // ── Sounds ────────────────────────────────────────────────────

    // A slider ticks each time its reading changes, so the clicks follow the numbers like detents on a lens ring.
    private static void ShowReading(TMP_Text label, string reading)
    {
        if (label == null || label.text == reading) return;
        label.text = reading;
        CameraSoundPlayer.Play(CameraSound.Dial);
    }

    private static void PlayButtonSound() => CameraSoundPlayer.Play(CameraSound.Button);

    // ── Wheel ─────────────────────────────────────────────────────

    private static void AddWheelStep(Slider slider, System.Func<float, int, float> step)
    {
        if (slider == null) return;
        var wheel = slider.GetComponent<SliderWheelStep>();
        if (wheel == null) wheel = slider.gameObject.AddComponent<SliderWheelStep>();
        wheel.Step = step;
    }

    // The next multiple of unit strictly past x, so a notch always moves even from an off-grid drag.
    private static float NextOnGrid(float x, int direction, float unit)
    {
        float steps = x / unit;
        steps = direction > 0 ? Mathf.Floor(steps + 1e-3f) + 1f : Mathf.Ceil(steps - 1e-3f) - 1f;
        return steps * unit;
    }

    // For sliders that read on a log scale: step the real reading, then map it back to the slider.
    private static float LogStep(float value, int direction, float min, float max, System.Func<float, float> unitAt)
    {
        float reading = min * Mathf.Pow(max / min, value);
        float next = Mathf.Clamp(NextOnGrid(reading, direction, unitAt(reading)), min, max);
        return Mathf.Log(next / min) / Mathf.Log(max / min);
    }

    private static void PlayToggleSound(bool isOn) => CameraSoundPlayer.Play(CameraSound.Button);

    // ── Focal Length ────────────────────────────────────────────

    private float FovFromFocalLength(float mm) =>
        2f * Mathf.Atan(SensorHalfHeight / mm) * Mathf.Rad2Deg;

    private float FocalLengthFromFov(float fov) =>
        SensorHalfHeight / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);

    private void OnFocalLengthChanged(float value)
    {
        if (photoCamera == null) return;
        float mm = minFocalLength * Mathf.Pow(maxFocalLength / minFocalLength, value);
        photoCamera.focalLength = mm;
        photoCamera.fieldOfView = FovFromFocalLength(mm);
        ShowReading(focalLengthText, $"{mm:F0}mm");
    }

    private void SyncFocalLengthSlider()
    {
        if (photoCamera == null || focalLengthSlider == null) return;
        float mm = Mathf.Clamp(FocalLengthFromFov(photoCamera.fieldOfView), minFocalLength, maxFocalLength);
        float value = Mathf.Log(mm / minFocalLength) / Mathf.Log(maxFocalLength / minFocalLength);
        focalLengthSlider.SetValueWithoutNotify(value);
        if (focalLengthText != null) focalLengthText.text = $"{mm:F0}mm";
    }

    // ── Aperture ─────────────────────────────────────────────────

    private void OnApertureChanged(float value)
    {
        float aperture = minAperture * Mathf.Pow(maxAperture / minAperture, value);
        if (photoCamera != null) photoCamera.aperture = aperture;
        ShowReading(apertureText, $"{aperture:F1}");
    }

    private void SyncApertureSlider()
    {
        if (photoCamera == null || apertureSlider == null) return;
        float aperture = Mathf.Clamp(photoCamera.aperture, minAperture, maxAperture);
        float value = Mathf.Log(aperture / minAperture) / Mathf.Log(maxAperture / minAperture);
        apertureSlider.SetValueWithoutNotify(value);
        if (apertureText != null) apertureText.text = $"{photoCamera.aperture:F1}";
    }

    // ── Vignette ──────────────────────────────────────────────────

    private void OnFocusDistanceChanged(float value)
    {
        float distance = minFocusDistance * Mathf.Pow(maxFocusDistance / minFocusDistance, value);
        SetFocusDistance(distance);
        ShowReading(focusDistanceText, distance >= 100f ? $"{distance:F0} m" : $"{distance:F1} m");
    }

    // The dial changes at once; the lens follows it in Update, easing onto the guide target when focus assist holds.
    private void SetFocusDistance(float distance) => dialedFocusDistance = distance;

    private void ApplyLensFocus(float distance)
    {
        if (previewDepthOfField != null) previewDepthOfField.focusDistance.Override(distance);
        if (fullscreenDepthOfField != null) fullscreenDepthOfField.focusDistance.Override(distance);
    }

    private void SyncFocusDistanceSlider()
    {
        if (focusDistanceSlider == null) return;
        float distance = Mathf.Clamp(dialedFocusDistance, minFocusDistance, maxFocusDistance);
        float value = Mathf.Log(distance / minFocusDistance) / Mathf.Log(maxFocusDistance / minFocusDistance);
        focusDistanceSlider.SetValueWithoutNotify(value);
        if (focusDistanceText != null) focusDistanceText.text = distance >= 100f ? $"{distance:F0} m" : $"{distance:F1} m";
    }

    private void OnVignetteChanged(float value)
    {
        if (previewVignette != null) previewVignette.intensity.Override(value);
        if (fullscreenVignette != null) fullscreenVignette.intensity.Override(value);
        ShowReading(vignetteText, value <= 0f ? "Off" : $"{value * 100f:F0}%");
    }

    private void SyncVignetteSlider()
    {
        Vignette vignette = previewVignette != null ? previewVignette : fullscreenVignette;
        if (vignette == null || vignetteSlider == null) return;
        vignetteSlider.SetValueWithoutNotify(vignette.intensity.value);
        if (vignetteText != null) vignetteText.text = vignette.intensity.value <= 0f ? "Off" : $"{vignette.intensity.value * 100f:F0}%";
    }

    // ── Exposure ──────────────────────────────────────────────────

    private void OnExposureChanged(float value)
    {
        if (previewColorAdjustments != null) previewColorAdjustments.postExposure.Override(value);
        if (fullscreenColorAdjustments != null) fullscreenColorAdjustments.postExposure.Override(value);
        ShowReading(exposureText, $"{value:+0.0;−0.0;0.0} EV");
    }

    private void SyncExposureSlider()
    {
        ColorAdjustments colorAdjustments = previewColorAdjustments != null
            ? previewColorAdjustments
            : fullscreenColorAdjustments;
        if (colorAdjustments == null || exposureSlider == null) return;
        exposureSlider.SetValueWithoutNotify(colorAdjustments.postExposure.value);
        if (exposureText != null) exposureText.text = $"{colorAdjustments.postExposure.value:+0.0;−0.0;0.0} EV";
    }

    // ── Bloom ─────────────────────────────────────────────────────

    private void OnBloomChanged(float value)
    {
        if (previewBloom != null) previewBloom.intensity.Override(Mathf.InverseLerp(minBloom, maxBloom, value));
        if (fullscreenBloom != null) fullscreenBloom.intensity.Override(Mathf.InverseLerp(minBloom, maxBloom, value));
        ShowReading(bloomText, value <= minBloom ? "Off" : $"{Mathf.InverseLerp(minBloom, maxBloom, value) * 100f:F0}%");
    }

    private void SyncBloomSlider()
    {
        Bloom bloom = previewBloom != null ? previewBloom : fullscreenBloom;
        if (bloom == null || bloomSlider == null) return;
        float value = Mathf.Lerp(minBloom, maxBloom, bloom.intensity.value);
        bloomSlider.SetValueWithoutNotify(value);
        if (bloomText != null) bloomText.text = value <= minBloom ? "Off" : $"{Mathf.InverseLerp(minBloom, maxBloom, value) * 100f:F0}%";
    }

    // ── Saturation ────────────────────────────────────────────────

    private void OnSaturationChanged(float value)
    {
        if (previewColorAdjustments != null) previewColorAdjustments.saturation.Override(value);
        if (fullscreenColorAdjustments != null) fullscreenColorAdjustments.saturation.Override(value);
        ShowReading(saturationText, Mathf.RoundToInt(value) == 0 ? "Normal" : $"{value:+0;−0;0}");
    }

    private void SyncSaturationSlider()
    {
        ColorAdjustments colorAdjustments = previewColorAdjustments != null
            ? previewColorAdjustments
            : fullscreenColorAdjustments;
        if (colorAdjustments == null || saturationSlider == null) return;
        saturationSlider.SetValueWithoutNotify(colorAdjustments.saturation.value);
        if (saturationText != null) saturationText.text = Mathf.RoundToInt(colorAdjustments.saturation.value) == 0 ? "Normal" : $"{colorAdjustments.saturation.value:+0;−0;0}";
    }

    // ── Tabs & Grid ───────────────────────────────────────────────

    private void ShowCameraTab()
    {
        SwitchTab(cameraTabTransition);
    }

    private void ShowPostTab()
    {
        SwitchTab(postTabTransition);
    }

    private void ConfigureTabTransitions()
    {
        var animationScope = GetComponentInParent<UIAnimationScope>();
        cameraTabTransition = animationScope.RegisterTab(cameraTab);
        postTabTransition = animationScope.RegisterTab(postTab);
        cameraTabTransition.HideImmediate();
        postTabTransition.HideImmediate();
    }

    private void SwitchTab(UITabTransition nextTab)
    {
        if (activeTabTransition == nextTab) return;

        activeTabTransition?.Hide();
        nextTab.Show();
        activeTabTransition = nextTab;
    }

    private void CompleteTabTransitionState()
    {
        cameraTabTransition.HideImmediate();
        postTabTransition.HideImmediate();
        activeTabTransition.ShowImmediate();
    }

    private void OnGridToggleChanged(bool isOn)
    {
        if (gridOverlay != null) gridOverlay.SetActive(isOn);
    }

    // ── Defaults ──────────────────────────────────────────────────

    private void SaveDefaults()
    {
        if (defaultsSaved) return;
        defaultsSaved = true;

        DepthOfField dof = previewDepthOfField != null ? previewDepthOfField : fullscreenDepthOfField;
        if (dof != null) defaultFocusDistance = dof.focusDistance.value;

        if (photoCamera != null)
            defaultFocalLength = FocalLengthFromFov(photoCamera.fieldOfView);
        Vignette vignette = previewVignette != null ? previewVignette : fullscreenVignette;
        ColorAdjustments colorAdjustments = previewColorAdjustments != null
            ? previewColorAdjustments
            : fullscreenColorAdjustments;
        Bloom bloom = previewBloom != null ? previewBloom : fullscreenBloom;
        if (photoCamera != null)
            defaultAperture = photoCamera.aperture;
        if (vignette != null)
            defaultVignetteIntensity = vignette.intensity.value;
        if (colorAdjustments != null)
        {
            defaultExposure    = colorAdjustments.postExposure.value;
            defaultSaturation  = colorAdjustments.saturation.value;
        }
        if (bloom != null)
            defaultBloomIntensity = bloom.intensity.value;
    }

    public void ResetCameraTweaks()
    {
        Initialize();

        if (photoCamera != null)
        {
            photoCamera.focalLength = defaultFocalLength;
            photoCamera.fieldOfView = FovFromFocalLength(defaultFocalLength);
        }
        if (photoCamera != null) photoCamera.aperture = defaultAperture;
        SetFocusDistance(defaultFocusDistance);
        lensFocusDistance = defaultFocusDistance;
        ApplyLensFocus(defaultFocusDistance);
        if (previewVignette != null) previewVignette.intensity.Override(defaultVignetteIntensity);
        if (fullscreenVignette != null) fullscreenVignette.intensity.Override(defaultVignetteIntensity);
        if (previewColorAdjustments != null)
        {
            previewColorAdjustments.postExposure.Override(defaultExposure);
            previewColorAdjustments.saturation.Override(defaultSaturation);
        }
        if (fullscreenColorAdjustments != null)
        {
            fullscreenColorAdjustments.postExposure.Override(defaultExposure);
            fullscreenColorAdjustments.saturation.Override(defaultSaturation);
        }
        if (previewBloom != null) previewBloom.intensity.Override(defaultBloomIntensity);
        if (fullscreenBloom != null) fullscreenBloom.intensity.Override(defaultBloomIntensity);

        SyncFocalLengthSlider();
        SyncApertureSlider();
        SyncFocusDistanceSlider();
        SyncVignetteSlider();
        SyncExposureSlider();
        SyncBloomSlider();
        SyncSaturationSlider();
    }
}
