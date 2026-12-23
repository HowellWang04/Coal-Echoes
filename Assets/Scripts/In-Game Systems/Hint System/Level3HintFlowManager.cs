using Controller.FinalCharacterController;
using UnityEngine;

// Reports level 3 progress to the hint popup and plays the matching inner monologue lines, checking state every
// frame like Level2HintFlowManager. Leaving Room 207 ends level 2 in a black screen that reads on into level 3's
// follow_map cutscene and leaves the player at the end of the main road; once level 2's hints have all shown,
// level 3 starts here and shows the chapter title. When the title has gone M3.1 plays, and the hint popup shows T3.1
// after it. Continue in level 3 skips the title, plays M3.1 if it never played, puts the player back by whether they
// had reached the lower station, then shows the saved hint.
// Walking into the lower station ticks T3.1, plays M3.2 and records it. Picking up the Oil Can ticks
// T3.2_pick_up_oil and plays M3.3; the drive motor's ItemUsePoint ticks T3.2_oil_motor and plays M3.4 from its onUsed.
// The cableway is started here once the motor has been used, never from the use point's onRestored, which runs while
// the main menu is still up; the one check covers both the first oiling and Continue. Once the ride has reached the
// summit, CablewayRideManager keeps the cableway stopped and it is not started again. The motor's coupling drum
// turns while the cableway runs. The first skip on the ride plays M3.5 at the
// viewpoint it lands on, and halfway up M3.6 plays.
public sealed class Level3HintFlowManager : MonoBehaviour
{
    private const string LowerStationId = "lower_station";
    private const string OilCanItemId = "oil_can";

    [SerializeField] private HintPopupUIManager hintPopup;
    [SerializeField] private InnerMonologueUIManager monologue;
    [SerializeField] private MainMenuUIManager mainMenu;
    [SerializeField] private ChapterTitleUI chapterTitle;
    [SerializeField] private Transform player;
    [SerializeField] private PlayerMovementManager playerMovement;
    // Where the follow_map cutscene leaves the player, just before the path to the lower station turns off.
    [SerializeField] private Transform mainRoadEndSpawn;

    [Header("Lower Station")]
    // A trigger box over the north end of both station sheds, where the paths from the main road come up.
    [SerializeField] private BoxCollider lowerStationZone;
    [SerializeField] private Transform lowerStationSpawn;
    [SerializeField] private InspectableItem oilCan;
    [SerializeField] private ItemUsePoint driveMotor;
    [SerializeField] private CablewayMovementManager cableway;
    [SerializeField] private CablewayRideManager cablewayRide;
    // The coupling drum between the motor and the gearbox; it turns about its local X.
    [SerializeField] private Transform motorRotor;
    [SerializeField] private float rotorDegreesPerSecond = 360f;

    [Header("Chapter Title")]
    [SerializeField] private string chapterLabel = "Chapter Three";
    [SerializeField] private string levelName = "The Lower Station";

    private bool levelStarted;
    private bool startedThisSession;

    private void Update()
    {
        // The main menu switches itself off when the opening hands control to the player.
        if (mainMenu != null && mainMenu.isActiveAndEnabled) return;

        // Each step's F interaction is there only once its hint shows, after the monologue before it;
        // a tool used any earlier would also leave its hint unable to tick it.
        oilCan.Allowed = hintPopup.HasReached("T3.2");
        driveMotor.Allowed = hintPopup.HasReached("T3.2");

        if (driveMotor.Used && !cableway.IsMoving && !cablewayRide.ArrivalStarted) cableway.StartMovement();
        if (driveMotor.Used && cableway.IsMoving) motorRotor.Rotate(Vector3.right, rotorDegreesPerSecond * Time.deltaTime, Space.Self);

        if (GameProgress.Level == 2)
        {
            // Waiting for level 2's hints keeps its last one from landing in level 3's progress.
            if (Level2HintFlowManager.LevelComplete && hintPopup.Finished)
            {
                GameProgress.StartLevel(3);
                startedThisSession = true;
                chapterTitle.Show(chapterLabel, levelName);
            }
            return;
        }
        if (GameProgress.Level != 3) return;

        if (!levelStarted)
        {
            if (chapterTitle.IsShowing) return;
            levelStarted = true;
            monologue.Play("M3.1");
            // Position is not saved, so Continue puts the player at the lower station once they have reached it,
            // otherwise at the end of the main road. A level started this session already stands where the
            // cutscene left them and may have walked on while the title showed.
            if (!startedThisSession)
                playerMovement.TeleportTo(GameProgress.IsUsed(LowerStationId) ? lowerStationSpawn : mainRoadEndSpawn);
            hintPopup.Begin();
        }

        if (IsInside(lowerStationZone, player.position))
        {
            hintPopup.CompleteTask("T3.1_reach_station");
            monologue.Play("M3.2");
            GameProgress.MarkUsed(LowerStationId);
        }

        if (ItemBackpackManager.Instance.HasItem(OilCanItemId))
        {
            hintPopup.CompleteTask("T3.2_pick_up_oil");
            monologue.Play("M3.3");
        }

        if (cablewayRide.SkippedToViewpoint) monologue.Play("M3.5");
        if (cablewayRide.PastMidRide) monologue.Play("M3.6");
    }

    // Checked by position rather than trigger callbacks, the same way every other step is checked.
    private static bool IsInside(BoxCollider zone, Vector3 point) => zone.ClosestPoint(point) == point;
}
