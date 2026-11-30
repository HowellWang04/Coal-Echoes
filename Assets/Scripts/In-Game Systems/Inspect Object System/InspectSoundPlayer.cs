using UnityEngine;

// What an inspected item is made of, which decides how it sounds when picked up and put back.
public enum InspectMaterial
{
    Paper,        // the duty log and the mountain road map, until they get their own clips
    HeavyMetal,   // the Bolt Cutter
    LightMetal,   // the Lock Pick
    Can           // the Oil Can
}

// Plays the pick up and put back sounds of inspected items through one source under Managers, like
// UISoundPlayer. A material with no clips stays silent. An item can bring its own clip instead.
public sealed class InspectSoundPlayer : MonoBehaviour
{
    [System.Serializable]
    private class Family
    {
        public InspectMaterial material;
        public AudioClip[] pickUp;
        public AudioClip[] putDown;
        [Range(0f, 1f)] public float volume = 1f;
    }

    private static InspectSoundPlayer instance;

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

    // ownClip is the item's own sound, such as the duty log's; it plays at full volume in place of the material's.
    public static void Play(InspectMaterial material, bool pickUp, AudioClip ownClip = null)
    {
        if (instance == null) return;

        if (ownClip != null)
        {
            instance.source.PlayOneShot(ownClip);
            return;
        }

        Family family = instance.FamilyFor(material);
        if (family == null) return;
        AudioClip[] clips = pickUp ? family.pickUp : family.putDown;
        if (clips == null || clips.Length == 0) return;

        float volume = family.volume * Random.Range(1f - instance.volumeVariation, 1f);
        instance.source.PlayOneShot(instance.PickClip(clips), volume);
    }

    private Family FamilyFor(InspectMaterial material)
    {
        foreach (Family family in families)
        {
            if (family.material == material) return family;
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
