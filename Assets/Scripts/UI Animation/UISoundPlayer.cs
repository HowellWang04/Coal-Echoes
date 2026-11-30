using UnityEngine;

// The only sounds the menus and in-game UI use: paper and pencil, since every screen is a newspaper or a notebook.
public enum UISound
{
    PencilTap,
    PencilStroke,
    PencilLong,
    PaperTurn,
    PaperSlide,
    PaperDrop,
    Press,
    Stamp,
    TaskDone,
    TapeStick
}

// Plays every UI sound through one pair of sources. It sits under Managers because panels and popups are switched
// off while their sounds still ring. A sound with no clips stays silent, so callers never check.
public sealed class UISoundPlayer : MonoBehaviour
{
    [System.Serializable]
    private class Family
    {
        public UISound sound;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
    }

    private static UISoundPlayer instance;

    [SerializeField] private AudioSource oneShotSource;
    [SerializeField] private AudioSource loopSource;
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

    public static void Play(UISound sound)
    {
        if (instance == null) return;

        Family family = instance.FamilyFor(sound);
        if (family == null || family.clips.Length == 0) return;

        float volume = family.volume * Random.Range(1f - instance.volumeVariation, 1f);
        instance.oneShotSource.PlayOneShot(instance.PickClip(family.clips), volume);
    }

    // For a sound that lasts as long as something is held.
    public static void SetLoop(UISound sound, bool playing)
    {
        if (instance == null) return;

        if (!playing)
        {
            instance.loopSource.Stop();
            return;
        }

        Family family = instance.FamilyFor(sound);
        if (family == null || family.clips.Length == 0) return;

        instance.loopSource.clip = instance.PickClip(family.clips);
        instance.loopSource.volume = family.volume;
        instance.loopSource.Play();
    }

    private Family FamilyFor(UISound sound)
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
