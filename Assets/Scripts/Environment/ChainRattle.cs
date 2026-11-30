using System.Collections;
using UnityEngine;

// The locked gate's chain knocking against the iron now and then in the wind. Sits under the chain,
// so it stops once the chain is cut and switched off.
[RequireComponent(typeof(AudioSource))]
public sealed class ChainRattle : MonoBehaviour
{
    [SerializeField] private AudioClip[] clips;
    [SerializeField, Min(0f)] private float minInterval = 4f;
    [SerializeField, Min(0f)] private float maxInterval = 11f;
    [SerializeField, Range(0f, 1f)] private float minVolume = 0.4f;

    private AudioSource source;
    private AudioClip lastClip;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        StartCoroutine(Rattle());
    }

    private IEnumerator Rattle()
    {
        while (clips.Length > 0)
        {
            yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));
            source.PlayOneShot(PickClip(), Random.Range(minVolume, 1f));
        }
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
