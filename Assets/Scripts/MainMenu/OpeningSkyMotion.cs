using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public sealed class OpeningSkyMotion : MonoBehaviour
{
    [SerializeField] private Volume sourceVolume;
    [SerializeField] private Volume skyVolume;
    [SerializeField] private float sweepAngle = 120f;
    [Tooltip("The 1980 newspaper photo has clear air; the plant's haze and sand come back with the sky.")]
    [SerializeField] private LocalVolumetricFog sandstorm;
    [Tooltip("The heat haze pass draws on every camera, the menu's too, so it fades in with the time lapse like the sand.")]
    [SerializeField] private Material heatHaze;
    [SerializeField, Min(1f)] private float clearMeanFreePath = 1500f;

    private static readonly int Density = Shader.PropertyToID("_Density");
    private static readonly int HazeIntensity = Shader.PropertyToID("_Intensity");

    private VolumeProfile profile;
    private HDRISky sky;
    private Fog fog;
    private Material sandstormMaterial;
    private Material hiddenSand;
    private float hiddenSandDensity;
    private float targetRotation;
    private float hazeMeanFreePath;
    private float sandstormDensity;
    private float heatHazeIntensity;
    public float Progress { get; private set; } = 1f;

    public void Prepare()
    {
        Restore();
        sourceVolume.sharedProfile.TryGet(out HDRISky original);
        targetRotation = original.rotation.value;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "Opening Sky Motion";
        profile.hideFlags = HideFlags.DontSave;
        sky = profile.Add<HDRISky>();
        // Environment lighting and sky-coloured fog follow the rotation, so nothing jumps when the override is removed.
        sky.rotation.Override(Mathf.Repeat(targetRotation - sweepAngle, 360f));

        sourceVolume.sharedProfile.TryGet(out Fog originalFog);
        hazeMeanFreePath = originalFog.meanFreePath.value;
        fog = profile.Add<Fog>();
        fog.meanFreePath.Override(clearMeanFreePath);

        // The sand's density lives in its material. It is faded in place rather than on a swapped-in copy,
        // because swapping the fog's material drops the sand for one frame; Restore puts the density back.
        sandstormMaterial = sandstorm.parameters.materialMask;
        sandstormDensity = sandstormMaterial.GetFloat(Density);
        sandstormMaterial.SetFloat(Density, 0f);
        heatHazeIntensity = heatHaze.GetFloat(HazeIntensity);
        heatHaze.SetFloat(HazeIntensity, 0f);

        skyVolume.sharedProfile = profile;
        skyVolume.enabled = true;
        Progress = 0f;
    }

    public void SetProgress(float progress)
    {
        Progress = Mathf.Clamp01(progress);
        if (Progress == 1f)
        {
            Restore();
            return;
        }

        sky.rotation.value = Mathf.Repeat(targetRotation - sweepAngle * (1f - Progress), 360f);
        // Mean free path reads as distance, so it eases on a ratio; a plain lerp would stay clear until the very end.
        fog.meanFreePath.value = clearMeanFreePath * Mathf.Pow(hazeMeanFreePath / clearMeanFreePath, Progress);
        sandstormMaterial.SetFloat(Density, sandstormDensity * Progress);
        heatHaze.SetFloat(HazeIntensity, heatHazeIntensity * Progress);
    }

    public void Restore()
    {
        if (profile == null) return;
        skyVolume.enabled = false;
        skyVolume.sharedProfile = null;
        sandstormMaterial.SetFloat(Density, sandstormDensity);
        heatHaze.SetFloat(HazeIntensity, heatHazeIntensity);
        CoreUtils.Destroy(sky);
        CoreUtils.Destroy(fog);
        CoreUtils.Destroy(profile);
        sky = null;
        fog = null;
        profile = null;
        Progress = 1f;
    }

    // The opening camera jumps into the sand box at the gate while it looks at the sky; hiding the sand
    // there keeps the sky from browning at once, and the sand comes back as the camera comes down.
    public void HideSand()
    {
        Material material = sandstorm.parameters.materialMask;
        if (hiddenSand == null)
        {
            hiddenSand = material;
            hiddenSandDensity = material.GetFloat(Density);
        }
        material.SetFloat(Density, 0f);
    }

    public Tween ReturnSand(float duration)
    {
        if (hiddenSand == null) return null;
        Material material = hiddenSand;
        float density = hiddenSandDensity;
        return DOTween.To(() => 0f, value => material.SetFloat(Density, density * value), 1f, duration)
            .OnKill(ShowSand);
    }

    public void ShowSand()
    {
        if (hiddenSand == null) return;
        hiddenSand.SetFloat(Density, hiddenSandDensity);
        hiddenSand = null;
    }

    private void OnDisable()
    {
        Restore();
        ShowSand();
    }
}
