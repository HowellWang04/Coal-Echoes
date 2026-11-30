using UnityEngine;
using Controller.FinalCharacterController;

public class PlayerFootstepAudio : MonoBehaviour
{
    [System.Serializable]
    private class SurfaceSounds
    {
        public FootstepSurfaceType surface;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Header("Refs")]
    [SerializeField] private PlayerMovementManager movementManager;

    [Header("Audio")]
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private SurfaceSounds[] surfaceSounds;
    // Terrain and any ground without a FootstepSurface.
    [SerializeField] private FootstepSurfaceType defaultSurface = FootstepSurfaceType.Dirt;

    [Header("Steps")]
    [SerializeField] private float stepDistance = 1.4f;
    [SerializeField] private float pitchVariation = 0.05f;
    [SerializeField] private float volumeVariation = 0.15f;

    private Vector3 lastPosition;
    private float distanceSinceStep;
    private AudioClip lastClip;

    private void Awake()
    {
        lastPosition = transform.position;
    }

    private void Update()
    {
        if (movementManager == null || footstepSource == null) return;

        Vector3 moved = transform.position - lastPosition;
        lastPosition = transform.position;

        bool walking = movementManager.AllowControl && movementManager.AllowMovement
                       && movementManager.IsGrounded && movementManager.IsMoving;
        if (!walking)
        {
            // Most of a stride already counted, so the first step lands soon after setting off.
            distanceSinceStep = stepDistance * 0.7f;
            return;
        }

        // Walking into a wall moves nothing, so it makes no steps.
        distanceSinceStep += new Vector2(moved.x, moved.z).magnitude;
        if (distanceSinceStep < stepDistance) return;

        distanceSinceStep = 0f;
        PlayStep();
    }

    private void PlayStep()
    {
        SurfaceSounds sounds = SoundsFor(SurfaceUnderfoot());
        if (sounds == null || sounds.clips.Length == 0) return;

        footstepSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        footstepSource.PlayOneShot(PickClip(sounds.clips), sounds.volume * Random.Range(1f - volumeVariation, 1f));
    }

    private FootstepSurfaceType SurfaceUnderfoot()
    {
        // Starts inside the player's own capsule, which a ray cast from inside doesn't hit.
        if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            FootstepSurface marker = hit.collider.GetComponentInParent<FootstepSurface>();
            if (marker != null) return marker.Surface;
        }

        return defaultSurface;
    }

    private SurfaceSounds SoundsFor(FootstepSurfaceType surface)
    {
        foreach (SurfaceSounds sounds in surfaceSounds)
        {
            if (sounds.surface == surface) return sounds;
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
