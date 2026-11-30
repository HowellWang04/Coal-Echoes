using UnityEngine;

// The cableway's sounds in levels 3 and 4. It follows the cableway and CablewayRideManager rather than being called:
// the bucket at the lower station creaks while everything is still; the drive winds up when the cableway starts;
// boarding thuds on the bucket floor; riding runs a loop, clacks at each tower and lifts the day wind as the bucket
// climbs; the black screen before the summit fades the ride and the day wind out and brings the night wind in
// slowly; the stop at the summit winds the drive down and ends the ride loop. By night the wind whistles in the
// ropes, rising and falling with the night wind's gusts.
// Runs after DayWind so it can scale the volume DayWind has already set this frame.
[DefaultExecutionOrder(100)]
public sealed class CablewaySound : MonoBehaviour
{
    [SerializeField] private CablewayMovementManager cableway;
    [SerializeField] private CablewayRideManager ride;
    [SerializeField] private AudioSource dayWind;
    [SerializeField] private AudioSource nightWind;

    [Header("Lower station")]
    [Tooltip("3D loop at the bucket waiting at the station's mouth; plays while the cableway has never moved.")]
    [SerializeField] private AudioSource idleSource;
    [Tooltip("3D at the drive motor; plays its clip each time the cableway starts.")]
    [SerializeField] private AudioSource startSource;

    [Header("Ride")]
    [Tooltip("2D loop of the grip running on the rope.")]
    [SerializeField] private AudioSource rideSource;
    [SerializeField] private AudioSource oneShotSource;
    [SerializeField] private AudioClip climbClip;
    [SerializeField, Range(0f, 1f)] private float climbVolume = 0.8f;
    [SerializeField] private AudioClip stopClip;
    [SerializeField, Range(0f, 1f)] private float stopVolume = 0.8f;
    [SerializeField] private AudioClip[] towerClips;
    [SerializeField, Range(0f, 1f)] private float towerVolume = 0.7f;
    [SerializeField] private Transform[] towers;
    [Tooltip("A tower clacks when the bucket comes this close along the line, so the clip's lead-in lines up.")]
    [SerializeField] private float towerLead = 0.5f;
    [Tooltip("Towers farther than this to the side of the bucket are another line's.")]
    [SerializeField] private float towerSideReach = 8f;
    [Tooltip("The day wind's volume is multiplied by this while riding, high above the ground.")]
    [SerializeField] private float rideWindBoost = 1.4f;
    [SerializeField] private float rideFadeSeconds = 1f;

    [Header("Night")]
    [Tooltip("Seconds the night wind takes to come in after the black screen before the summit.")]
    [SerializeField] private float nightWindFadeSeconds = 6f;
    [Tooltip("2D loop of the wind whistling in the ropes.")]
    [SerializeField] private AudioSource whistleSource;
    [Tooltip("The whistle's volume as a share of the night wind's current volume, so it follows the gusts.")]
    [SerializeField] private float whistleShare = 0.5f;

    private float rideVolume;
    private float rideLevel;
    private float dayWindScale = 1f;
    private float nightWindScale = 1f;
    private bool wasMoving;
    private bool wasNight;
    private CablewayRideManager.Stage lastStage;
    private float[] towerAhead;

    private void Awake()
    {
        rideVolume = rideSource.volume;
        towerAhead = new float[towers.Length];
    }

    private void Start()
    {
        wasMoving = cableway.IsMoving;
        wasNight = nightWind.isActiveAndEnabled;
        lastStage = ride.CurrentStage;
    }

    private void LateUpdate()
    {
        CablewayRideManager.Stage stage = ride.CurrentStage;
        UpdateStation();
        UpdateStage(stage);
        UpdateRide(stage);
        UpdateWind(stage);
        lastStage = stage;
    }

    private void UpdateStation()
    {
        bool still = !cableway.IsMoving && !ride.ArrivalStarted;
        if (still && !idleSource.isPlaying) idleSource.Play();
        else if (!still && idleSource.isPlaying) idleSource.Stop();

        // Stopping for the black screen is not a start, and nothing starts it again after that.
        if (cableway.IsMoving && !wasMoving && !ride.ArrivalStarted) startSource.Play();
        wasMoving = cableway.IsMoving;
    }

    private void UpdateStage(CablewayRideManager.Stage stage)
    {
        if (stage == lastStage) return;

        if (stage == CablewayRideManager.Stage.Riding)
        {
            oneShotSource.PlayOneShot(climbClip, climbVolume);
            rideLevel = 0f;
            rideSource.volume = 0f;
            rideSource.Play();
            // Towers already passed or level with the bucket at boarding stay quiet.
            for (int i = 0; i < towers.Length; i++) towerAhead[i] = AheadOf(towers[i]);
        }
        else if (stage == CablewayRideManager.Stage.Turning)
        {
            oneShotSource.PlayOneShot(stopClip, stopVolume);
        }
    }

    private void UpdateRide(CablewayRideManager.Stage stage)
    {
        if (!rideSource.isPlaying) return;

        bool running = stage == CablewayRideManager.Stage.Riding || stage == CablewayRideManager.Stage.Arriving;
        // Out quickly when the bucket stops at the summit, under the stop clip.
        float seconds = stage == CablewayRideManager.Stage.Turning ? 0.3f : rideFadeSeconds;
        rideLevel = Mathf.MoveTowards(rideLevel, running ? 1f : 0f, Time.deltaTime / seconds);
        rideSource.volume = rideVolume * rideLevel;
        if (stage >= CablewayRideManager.Stage.Turning && rideLevel <= 0f) rideSource.Stop();

        for (int i = 0; i < towers.Length; i++)
        {
            float ahead = AheadOf(towers[i]);
            // While the screen is black the bucket is moved on, which is not passing a tower.
            if (running && towerAhead[i] > towerLead && ahead <= towerLead && SideOf(towers[i]) < towerSideReach)
                oneShotSource.PlayOneShot(towerClips[Random.Range(0, towerClips.Length)], towerVolume);
            towerAhead[i] = ahead;
        }
    }

    private void UpdateWind(CablewayRideManager.Stage stage)
    {
        // Higher on the line by day, gone before the night wind comes in on the black screen.
        float dayTarget = stage == CablewayRideManager.Stage.Riding ? rideWindBoost
            : stage == CablewayRideManager.Stage.Cutscene ? 0f : 1f;
        dayWindScale = Mathf.MoveTowards(dayWindScale, dayTarget, Time.deltaTime / rideFadeSeconds);
        if (dayWind.isActiveAndEnabled) dayWind.volume = Mathf.Min(1f, dayWind.volume * dayWindScale);

        bool night = nightWind.isActiveAndEnabled;
        if (night && !wasNight && stage == CablewayRideManager.Stage.Cutscene) nightWindScale = 0f;
        wasNight = night;
        nightWindScale = Mathf.MoveTowards(nightWindScale, 1f, Time.deltaTime / nightWindFadeSeconds);
        if (night) nightWind.volume *= nightWindScale;

        if (night && !whistleSource.isPlaying) whistleSource.Play();
        else if (!night && whistleSource.isPlaying) whistleSource.Stop();
        if (night) whistleSource.volume = whistleShare * nightWind.volume;
    }

    // How far ahead of the riding bucket a tower is along its way, on the ground plane.
    private float AheadOf(Transform tower)
    {
        Transform bucket = ride.RidingBucket;
        if (bucket == null) return 0f;
        Vector3 offset = tower.position - bucket.position;
        Vector3 forward = bucket.forward;
        offset.y = 0f;
        forward.y = 0f;
        return Vector3.Dot(offset, forward.normalized);
    }

    private float SideOf(Transform tower)
    {
        Transform bucket = ride.RidingBucket;
        Vector3 offset = tower.position - bucket.position;
        Vector3 right = bucket.right;
        offset.y = 0f;
        right.y = 0f;
        return Mathf.Abs(Vector3.Dot(offset, right.normalized));
    }
}
