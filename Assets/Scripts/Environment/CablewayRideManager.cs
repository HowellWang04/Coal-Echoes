using System.Collections;
using Controller.FinalCharacterController;
using UnityEngine;

// Level 3's ride up the cableway, from boarding to standing on the summit platform.
// Once T3.4 shows, the boarding point beside the LineB rope at the north end of the lower station offers F while a
// bucket passes through the boarding zone; its onUsed ticks T3.4 and calls Board, which puts the player in that
// bucket. Any bucket will do, so a player who misses one takes the next. The zone starts where buckets have cleared
// the station's roller frame. The player stands at the same spot in
// every bucket and can look around and take photos but not walk.
// Holding Space skips the ride once the camera is put away. Before the viewpoint, the first skip is a quick blink to
// it: still day, high over the plant with the valley below, facing the plant, so it can be photographed before the
// terrain hides it. A skip from there on, or riding on to a few seconds short of the summit, lowering the camera
// first if it is up, goes to the summit. Either way the
// ride_to_summit cutscene plays, and on the black screen night falls and the bucket is put those few seconds short
// of the stop point, at the summit station's mouth. After the text it runs through the roller frame into the station
// to the stop point beside the LineA shed, where the whole cableway stops for good; the view turns to the shed's
// walkway and the player lands on it, which ends level 3 and shows the chapter four title.
public sealed class CablewayRideManager : MonoBehaviour
{
    public enum Stage { Boarding, Riding, Cutscene, Arriving, Turning, Arrived }

    private const string ArrivalCutsceneId = "ride_to_summit";

    [SerializeField] private HintPopupUIManager hintPopup;
    [SerializeField] private CablewayMovementManager cableway;
    [SerializeField] private Transform player;
    [SerializeField] private PlayerMovementManager playerMovement;
    [SerializeField] private PlayerInputProvider inputProvider;

    [Header("Boarding")]
    // A trigger box over the rope; a bucket counts by its pivot, at the rope grip.
    [SerializeField] private BoxCollider boardingZone;
    [SerializeField] private ItemUsePoint boardingPoint;
    // The boarding point's prompt anchor, moved onto the bucket in the zone.
    [SerializeField] private Transform boardingPrompt;
    // The player's feet in bucket space: on the floor at the front end, off to the side away from the other line.
    // The hanger comes down on that side at mid-length and crosses back under the rope at chest height, so the
    // feet are as far forward as the trough allows, which keeps it out of the player's face when turning round.
    [SerializeField] private Vector3 standOffset = new Vector3(0.24f, -2.55f, 0.60f);
    // The prompt shows this far above the feet, about the bucket's rim.
    [SerializeField] private float promptHeight = 1f;

    [Header("Mid Ride")]
    // How far short of the stop point the ride counts as halfway, where M3.6 looks out over the empty country.
    // Nearer than the viewpoint, so a rider who skips there still gets the line, a little after the blink.
    [SerializeField] private float midRideDistance = 560f;

    [Header("Skip")]
    [SerializeField] private SkipPromptUI skipPrompt;
    [SerializeField] private float skipHoldDuration = 1.2f;
    // How far short of the stop point the first skip lands. From about 750 to 450 metres out the whole plant is in
    // view, more than 100 metres below; nearer the summit the terrain hides it.
    [SerializeField] private float viewpointDistance = 620f;
    [SerializeField] private Transform viewpointFacing;
    [SerializeField] private PhotoModeInputRouter photoInput;

    [Header("Arrival")]
    [SerializeField] private CutsceneTextUI cutscene;
    [SerializeField] private MoonlightController moonlight;
    [SerializeField] private ChapterTitleUI chapterTitle;
    // Where the bucket's pivot stops, on the route inside the summit station, past the roller frame beside the LineA
    // shed and short of the return wheel's bend.
    [SerializeField] private Transform stopPoint;
    // On the LineA shed's walkway beside the stopped bucket; the view turns to its forward before the player lands here.
    [SerializeField] private Transform platformSpawn;
    // How long the bucket runs after the cutscene before it stops.
    [SerializeField] private float arrivalSeconds = 3f;
    [SerializeField] private float pauseBeforeTurn = 0.6f;
    [SerializeField] private float turnDuration = 1.2f;
    [SerializeField] private float pauseBeforeLanding = 0.4f;
    [SerializeField] private string chapterLabel = "Chapter Four";
    [SerializeField] private string levelName = "The Upper Station";

    private Stage stage;
    private Transform passingBucket;
    private Transform ridingBucket;
    private float skipHeld;
    private bool blinking;
    // The travel the cableway is driven through after the cutscene, kept unwrapped so it never jumps the route's end.
    private float arrivalTravel;
    private float stopTravel;

    // From the black screen before the summit on, and in any game that has reached the summit, the cableway stays
    // stopped; Level3HintFlowManager does not start it again.
    public bool ArrivalStarted => stage >= Stage.Cutscene || GameProgress.IsUsed(MoonlightController.SummitArrivalId);

    // For CablewaySound, which follows the ride rather than being called by it.
    public Stage CurrentStage => stage;
    public Transform RidingBucket => ridingBucket;
    // For Level3HintFlowManager, which plays M3.5 on the first once the blink has cleared, and M3.6 on the second.
    public bool SkippedToViewpoint { get; private set; }
    public bool PastMidRide => stage == Stage.Riding && !blinking
        && cableway.DistanceUntil(ridingBucket, stopPoint.position) <= midRideDistance;

    private float ArrivalDistance => cableway.Speed * arrivalSeconds;

    private void Update()
    {
        if (stage == Stage.Boarding) UpdateBoarding();
        else if (stage == Stage.Riding) UpdateRiding();
        else if (stage == Stage.Arriving) UpdateArriving();
    }

    // After CablewayMovementManager has moved the buckets in Update.
    private void LateUpdate()
    {
        if (ridingBucket != null) player.position = ridingBucket.TransformPoint(standOffset);
    }

    private void UpdateBoarding()
    {
        // Board takes the bucket seen here, so it is never one that left the zone after F became available.
        passingBucket = BucketInZone();
        boardingPoint.Allowed = passingBucket != null && hintPopup.HasReached("T3.4");
        if (passingBucket != null)
            boardingPrompt.position = passingBucket.TransformPoint(standOffset) + Vector3.up * promptHeight;
    }

    public void Board()
    {
        ridingBucket = passingBucket;
        stage = Stage.Riding;
        moonlight.HideHeatHaze();
        playerMovement.AllowMovement = false;
        // Facing the way the bucket travels, up the line.
        playerMovement.TeleportTo(ridingBucket.TransformPoint(standOffset), ridingBucket.eulerAngles.y);
    }

    private void UpdateRiding()
    {
        // Not while a monologue, the panel or the inspect view has the player, so typing a space cannot skip,
        // nor with the camera up, whose key hints sit where the skip prompt does.
        if (blinking) return;
        bool canSkip = playerMovement.AllowControl && !photoInput.CameraUp && !photoInput.CameraBusy;
        skipPrompt.Visible = canSkip;
        skipHeld = canSkip && inputProvider.Controls.Gameplay.Skip.IsPressed() ? skipHeld + Time.unscaledDeltaTime : 0f;
        skipPrompt.Progress = skipHeld / skipHoldDuration;

        float remaining = cableway.DistanceUntil(ridingBucket, stopPoint.position);
        if (skipHeld >= skipHoldDuration && remaining > viewpointDistance + ArrivalDistance)
        {
            SkipToViewpoint();
            return;
        }
        if (skipHeld < skipHoldDuration && remaining > ArrivalDistance) return;
        // Riding on can reach this with the camera up; it is lowered once it has settled, under the cutscene's fade.
        if (photoInput.CameraBusy) return;
        if (photoInput.CameraUp) photoInput.LowerCamera();

        stage = Stage.Cutscene;
        skipPrompt.Visible = false;
        cutscene.Play(ArrivalCutsceneId, OnArrivalBlack, OnArrivalCutsceneFinished);
    }

    private void SkipToViewpoint()
    {
        blinking = true;
        skipHeld = 0f;
        skipPrompt.Progress = 0f;
        skipPrompt.Visible = false;
        cutscene.Blink(OnViewpointBlack, OnViewpointShown);
    }

    private void OnViewpointShown()
    {
        blinking = false;
        SkippedToViewpoint = true;
    }

    // The cableway keeps running from here; only the travel jumps ahead.
    private void OnViewpointBlack()
    {
        float remaining = cableway.DistanceUntil(ridingBucket, stopPoint.position);
        cableway.SampleMovement(cableway.TravelDistance + remaining - viewpointDistance);
        Vector3 stand = ridingBucket.TransformPoint(standOffset);
        Vector3 toPlant = viewpointFacing != null ? viewpointFacing.position - stand : ridingBucket.forward;
        playerMovement.TeleportTo(stand, Mathf.Atan2(toPlant.x, toPlant.z) * Mathf.Rad2Deg);
    }

    // The bucket kept going while the screen faded, so a rider who did not skip is set back to the same place.
    private void OnArrivalBlack()
    {
        cableway.StopMovement();
        stopTravel = cableway.TravelDistance + cableway.DistanceUntil(ridingBucket, stopPoint.position);
        arrivalTravel = stopTravel - ArrivalDistance;
        cableway.SampleMovement(arrivalTravel);
        playerMovement.TeleportTo(ridingBucket.TransformPoint(standOffset), ridingBucket.eulerAngles.y);
        moonlight.SetNight(true);
    }

    // The cutscene hands control back; the player only watches until landing on the platform.
    private void OnArrivalCutsceneFinished()
    {
        inputProvider.Controls.Gameplay.Disable();
        playerMovement.SetPlayerMovementControl(false);
        stage = Stage.Arriving;
    }

    private void UpdateArriving()
    {
        arrivalTravel = Mathf.MoveTowards(arrivalTravel, stopTravel, cableway.Speed * Time.deltaTime);
        cableway.SampleMovement(arrivalTravel);
        if (arrivalTravel < stopTravel) return;

        stage = Stage.Turning;
        StartCoroutine(TurnAndLand());
    }

    // Look is locked, so PlayerMovementManager leaves the rotation alone while it turns here.
    private IEnumerator TurnAndLand()
    {
        yield return new WaitForSeconds(pauseBeforeTurn);

        Quaternion from = player.rotation;
        Quaternion to = Quaternion.Euler(0f, platformSpawn.eulerAngles.y, 0f);
        for (float time = 0f; time < turnDuration; time += Time.deltaTime)
        {
            player.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, time / turnDuration));
            yield return null;
        }
        player.rotation = to;
        yield return new WaitForSeconds(pauseBeforeLanding);

        ridingBucket = null;
        stage = Stage.Arrived;
        playerMovement.TeleportTo(platformSpawn);
        playerMovement.AllowMovement = true;
        playerMovement.SetPlayerMovementControl(true);
        inputProvider.Controls.Gameplay.Enable();

        GameProgress.MarkUsed(MoonlightController.SummitArrivalId);
        GameProgress.StartLevel(4);
        chapterTitle.Show(chapterLabel, levelName);
    }

    private Transform BucketInZone()
    {
        foreach (Transform bucket in cableway.Buckets)
            if (boardingZone.ClosestPoint(bucket.position) == bucket.position) return bucket;
        return null;
    }
}
