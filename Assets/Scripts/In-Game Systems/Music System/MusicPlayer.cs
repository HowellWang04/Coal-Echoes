using UnityEngine;

// Plays the game's few pieces of music on two 2D sources, so a new piece crossfades with the one before it.
// MusicCues decides what plays when. While music plays the wind is turned down a little, never off: the wind
// sources listed here have their volume rewritten every frame by WindGusts and DayWind, and this scales it after them.
[DefaultExecutionOrder(1000)]
public sealed class MusicPlayer : MonoBehaviour
{
    // Two sources, so the one fading out and the one fading in can overlap.
    [SerializeField] private AudioSource[] sources = new AudioSource[2];
    [Tooltip("Only sources whose volume is set afresh every frame, such as the day and night wind with WindGusts.")]
    [SerializeField] private AudioSource[] windSources;
    [Tooltip("Share of the wind's volume left while music plays at full level.")]
    [SerializeField, Range(0f, 1f)] private float windDuck = 0.75f;

    private readonly float[] levels = new float[2];
    private readonly float[] targets = new float[2];
    private readonly float[] speeds = new float[2];
    private readonly float[] volumes = new float[2];
    private int active;

    // Scales all music, for a fade to black that takes everything with it.
    public float MasterScale { get; set; } = 1f;

    public bool IsPlaying(AudioClip clip) =>
        sources[active].clip == clip && sources[active].isPlaying && targets[active] > 0f;

    public void Play(AudioClip clip, float volume, bool loop, float fadeIn)
    {
        if (clip == null || IsPlaying(clip)) return;

        FadeTo(active, 0f, fadeIn);
        active = 1 - active;
        AudioSource source = sources[active];
        source.clip = clip;
        source.loop = loop;
        source.volume = 0f;
        source.Play();
        volumes[active] = volume;
        levels[active] = 0f;
        FadeTo(active, 1f, fadeIn);
    }

    public void Stop(float fadeOut) => FadeTo(active, 0f, fadeOut);

    private void FadeTo(int index, float target, float seconds)
    {
        targets[index] = target;
        speeds[index] = seconds > 0f ? 1f / seconds : float.PositiveInfinity;
    }

    private void LateUpdate()
    {
        float loudest = 0f;
        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource source = sources[i];
            if (!source.isPlaying) continue;

            levels[i] = Mathf.MoveTowards(levels[i], targets[i], speeds[i] * Time.unscaledDeltaTime);
            if (levels[i] <= 0f && targets[i] <= 0f)
            {
                source.Stop();
                continue;
            }
            // Squared, so a fade sounds even rather than hanging loud and dropping away at the end.
            source.volume = levels[i] * levels[i] * volumes[i] * MasterScale;
            loudest = Mathf.Max(loudest, levels[i] * MasterScale);
        }

        float windScale = Mathf.Lerp(1f, windDuck, loudest);
        foreach (AudioSource wind in windSources)
            if (wind.isActiveAndEnabled) wind.volume *= windScale;
    }
}
