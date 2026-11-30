using UnityEngine;

// The camera's own sounds: a real object in the hand, so mechanical rather than the paper and pencil of the UI.
// The echo sound is the only one in the game that belongs to neither, so an echo is heard as different.
public enum CameraSound
{
    Handle,
    ViewSwitch,
    Shutter,
    Flash,
    FlashSwitch,
    Dial,
    Button,
    EchoReady
}

// Plays every camera sound through one source under Managers, like UISoundPlayer. A sound with no clips stays silent.
public sealed class CameraSoundPlayer : MonoBehaviour
{
    [System.Serializable]
    private class Family
    {
        public CameraSound sound;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        // A sound asked for again sooner than this is skipped, so dragging a slider ticks instead of buzzing.
        public float minInterval;
        [System.NonSerialized] public float lastPlayed = float.NegativeInfinity;
    }

    private static CameraSoundPlayer instance;

    [SerializeField] private AudioSource source;
    [SerializeField] private Family[] families;
    [SerializeField] private float volumeVariation = 0.1f;

    private AudioClip lastClip;

    private void Awake()
    {
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public static void Play(CameraSound sound)
    {
        if (instance == null) return;

        Family family = instance.FamilyFor(sound);
        if (family == null || family.clips.Length == 0) return;
        if (Time.unscaledTime - family.lastPlayed < family.minInterval) return;

        family.lastPlayed = Time.unscaledTime;
        float volume = family.volume * Random.Range(1f - instance.volumeVariation, 1f);
        instance.source.PlayOneShot(instance.PickClip(family.clips), volume);
    }

    private Family FamilyFor(CameraSound sound)
    {
        foreach (Family family in families)
        {
            if (family.sound == sound) return family;
        }

        return null;
    }

    // Random clip, never the same one twice in a row.
    private AudioClip PickClip(AudioClip[] clips)
    {
        int index = Random.Range(0, clips.Length);
        if (clips[index] == lastClip && clips.Length > 1) index = (index + 1) % clips.Length;

        lastClip = clips[index];
        return lastClip;
    }
}
