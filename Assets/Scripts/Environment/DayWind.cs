using UnityEngine;

// The daytime wind: farther and duller outside the gate in level 1, nearer once inside the factory,
// and muffled behind walls. WindGusts sets the volume and cutoff in Update; this scales them after it.
[RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
public sealed class DayWind : MonoBehaviour
{
    [SerializeField] private Transform player;
    [Tooltip("Rooms the player can stand in, such as the guardhouse and room 207. Standing on any collider " +
             "under one of these counts as being indoors.")]
    [SerializeField] private Transform[] indoorRoots;

    [Header("Outside the gate (level 1)")]
    [Tooltip("Volume as a share of the inside-the-factory wind.")]
    [SerializeField, Range(0f, 1f)] private float gateVolume = 0.7f;
    [SerializeField] private float gateCutoff = 3500f;

    [Header("Indoors")]
    [SerializeField, Range(0f, 1f)] private float indoorVolume = 0.35f;
    [SerializeField] private float indoorCutoff = 600f;
    [SerializeField] private float fadeSeconds = 1f;

    private AudioSource source;
    private AudioLowPassFilter lowPass;
    private float gate;
    private float indoors;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        lowPass = GetComponent<AudioLowPassFilter>();
    }

    private void OnEnable()
    {
        // Comes back from the night or a load already where the player stands, without fading in.
        gate = GameProgress.Level == 1 ? 1f : 0f;
        indoors = IsIndoors() ? 1f : 0f;
    }

    private void LateUpdate()
    {
        float step = Time.deltaTime / fadeSeconds;
        gate = Mathf.MoveTowards(gate, GameProgress.Level == 1 ? 1f : 0f, step);
        indoors = Mathf.MoveTowards(indoors, IsIndoors() ? 1f : 0f, step);

        source.volume *= Mathf.Lerp(1f, gateVolume, gate) * Mathf.Lerp(1f, indoorVolume, indoors);
        float cutoff = lowPass.cutoffFrequency;
        cutoff = Mathf.Lerp(cutoff, Mathf.Min(cutoff, gateCutoff), gate);
        lowPass.cutoffFrequency = Mathf.Lerp(cutoff, Mathf.Min(cutoff, indoorCutoff), indoors);
    }

    // The same ground check as the footsteps.
    private bool IsIndoors()
    {
        if (!Physics.Raycast(player.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;

        foreach (Transform root in indoorRoots)
        {
            if (hit.collider.transform.IsChildOf(root)) return true;
        }

        return false;
    }
}
