using UnityEngine;

// A one-off sound of something in the scene, such as the guardhouse door creaking or the gate chain snapping,
// played from a UnityEvent through Play. Sits on its own object next to the thing it belongs to, so it keeps
// playing when that thing is switched off, as the cut chain is. 3D or 2D is the AudioSource's Spatial Blend.
[RequireComponent(typeof(AudioSource))]
public sealed class PropSound : MonoBehaviour
{
    [SerializeField] private AudioClip[] clips;
    [Tooltip("Seconds from Play to the sound, to line it up with what it belongs to.")]
    [SerializeField, Min(0f)] private float delay;

    private AudioSource source;
    private AudioClip lastClip;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    public void Play()
    {
        if (clips.Length == 0) return;
        source.clip = PickClip();
        source.PlayDelayed(delay);
    }

    // Random clip, never the same one twice in a row.
    private AudioClip PickClip()
    {
        int index = Random.Range(0, clips.Length);
        if (clips[index] == lastClip && clips.Length > 1) index = (index + 1) % clips.Length;

        lastClip = clips[index];
        return lastClip;
    }
}
