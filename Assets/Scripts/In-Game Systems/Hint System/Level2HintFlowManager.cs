using Controller.FinalCharacterController;
using UnityEngine;

// Reports level 2 progress to the hint popup and plays the matching inner monologue lines,
// checking state every frame like Level1HintFlowManager. Once the gate chain is cut, level 1's last hint T1.11
// asks the player to walk in; walking into the zone inside the factory gate ticks it, and once level 1's hints
// have all shown level 2 starts and shows the chapter title; when the title has gone M2.1 plays,
// and the hint popup shows T2.1 after it. Continue in level 2 skips the title,
// plays M2.1 if it never played, then the saved hint.
// Reaching the dormitory steps plays M2.2. The entrance's ItemUsePoint ticks T2.1_open_dormitory and calls
// EnterDormitory from its onUsed: the enter_dormitory cutscene moves the player into Room 207 while the screen
// is black, and M2.3 plays as it fades back in, before the hint popup moves on to T2.3.
// T2.3_check_diary ticks on the diary's second page. The map in the drawer reports the rest from its own events:
// putting it down after looking ticks both T2.3 subtasks and plays M2.4, its echo ticks all four T2.4 subtasks and plays M2.5.
// The map is put down on the desk rather than back in the drawer, and stays there.
// T2.4 teaches focusing: the map's echo needs focus, so T2.4_frame_map ticks here once it is framed big enough,
// T2.4_focus_map once the focus distance is on it, and T2.4_aperture_map once the aperture is closed far enough
// to keep the whole sheet sharp; the echo ticks them too, in case the shutter beat this check.
// T2.5 then asks for that photo in the scrapbook, as T1.6 does for the gate retake: its subtasks tick when a photo
// that caught an echo is added to the scrapbook and when one is placed on the page.
// The Room 207 door's ItemUsePoint ticks T2.6_leave_room, swings the door open onto the corridor and calls
// LeaveDormitory: a moment later the leave_dormitory cutscene,
// read on into level 3's follow_map in the same black screen, moves the player to the end of the main road,
// where level 3 starts, and level 2 is over.
// Continue puts the player back by the two use points.
public sealed class Level2HintFlowManager : MonoBehaviour
{
    // Must match the saveIds on the dormitory entrance's and the Room 207 door's ItemUsePoints in the scene.
    private const string DormEntranceSaveId = "dorm_entrance";
    private const string Room207DoorSaveId = "room207_door";

    // Leaving Room 207 ends level 2, so its saved use is the level's completion record, like the gate chain in level 1.
    public static bool LevelComplete => GameProgress.IsUsed(Room207DoorSaveId);

    [SerializeField] private HintPopupUIManager hintPopup;
    [SerializeField] private InnerMonologueUIManager monologue;
    [SerializeField] private MainMenuUIManager mainMenu;
    [SerializeField] private PlayerPanelUIManager playerPanel;
    [SerializeField] private ChapterTitleUI chapterTitle;
    [SerializeField] private CutsceneTextUI cutscene;
    [SerializeField] private Transform player;
    [SerializeField] private PlayerMovementManager playerMovement;
    // A trigger box inside the gate, a few metres in, so standing at the gate after cutting the chain does not count.
    [SerializeField] private BoxCollider gateEntryZone;

    [Header("Dormitory")]
    [SerializeField] private ItemUsePoint dormEntrance;
    // A trigger box in front of the entrance steps.
    [SerializeField] private BoxCollider dormEntranceZone;
    [SerializeField] private Transform room207Spawn;
    [Tooltip("Seconds from picking the lock to the cutscene, so the entrance doors are seen swinging open first.")]
    [SerializeField, Min(0f)] private float enterDormitoryDelay = 2f;
    [SerializeField] private InspectableItem mapInspectable;
    [SerializeField] private EchoTrigger mapEcho;
    [SerializeField] private EchoTargetDetector echoTargetDetector;
    [SerializeField] private ItemUsePoint room207Door;
    [Tooltip("Seconds from pushing the Room 207 door to the cutscene, so it is seen swinging open onto the corridor first.")]
    [SerializeField, Min(0f)] private float leaveDormitoryDelay = 1.3f;
    // Level 3's start, just before the path to the lower station turns off the main road.
    [SerializeField] private Transform mainRoadEndSpawn;

    [Header("Chapter Title")]
    [SerializeField] private string chapterLabel = "Chapter Two";
    [SerializeField] private string levelName = "The Dormitory";

    private bool levelStarted;
    private int scrapBookPhotoCount;

    private void Start()
    {
        scrapBookPhotoCount = ScrapBookDataManager.Instance.Photos.Count;
        ScrapBookDataManager.Instance.OnPhotosChanged += HandleScrapBookPhotosChanged;
        ScrapBookDraggable.OnPhotoPlaced += HandlePhotoPlaced;
    }

    private void OnDestroy()
    {
        if (ScrapBookDataManager.Instance != null)
            ScrapBookDataManager.Instance.OnPhotosChanged -= HandleScrapBookPhotosChanged;
        ScrapBookDraggable.OnPhotoPlaced -= HandlePhotoPlaced;
    }

    private void Update()
    {
        // The main menu switches itself off when the opening hands control to the player.
        if (mainMenu != null && mainMenu.isActiveAndEnabled) return;

        // Each step's F or E interaction is there only once its hint shows, after the monologue before it;
        // a tool used any earlier would also leave its hint unable to tick it.
        dormEntrance.Allowed = hintPopup.HasReached("T2.1");
        mapInspectable.Allowed = hintPopup.HasReached("T2.3");
        room207Door.Allowed = hintPopup.CurrentHintId == "T2.6";
        // The map counts as an echo only while T2.4 waits for its photo, like the Group Photo retake in level 1.
        mapEcho.enabled = hintPopup.CurrentHintId == "T2.4" && !hintPopup.IsTaskDone("T2.4_photo_map");
        // Putting the map down leaves it on the desk, where it is easier to photograph; a later save finds it there too.
        if (GameProgress.Level > 2 || hintPopup.HasReached("T2.4")) mapInspectable.MoveToPutBackSpot();

        if (GameProgress.Level == 1)
        {
            if (!Level1HintFlowManager.LevelComplete) return;
            if (IsInside(gateEntryZone, player.position)) hintPopup.CompleteTask("T1.11_enter_plant");
            // Waiting for level 1's hints keeps its last one from landing in level 2's progress.
            if (hintPopup.Finished)
            {
                GameProgress.StartLevel(2);
                chapterTitle.Show(chapterLabel, levelName);
            }
            return;
        }

        // A level 3 save is placed and started by Level3HintFlowManager.
        if (!levelStarted && GameProgress.Level == 2)
        {
            if (chapterTitle.IsShowing) return;
            levelStarted = true;
            monologue.Play("M2.1");
            // Position is not saved: Continue goes by the use points, and before the entrance the player
            // starts outside the gate as usual. M2.3 plays if the game was left during the cutscene into 207.
            // Left in the black screen out of 207, the level number is still 2 and level 3 starts from here.
            if (LevelComplete)
            {
                playerMovement.TeleportTo(mainRoadEndSpawn);
            }
            else if (GameProgress.IsUsed(DormEntranceSaveId))
            {
                playerMovement.TeleportTo(room207Spawn);
                monologue.Play("M2.3");
            }
            hintPopup.Begin();
        }

        if (IsInside(dormEntranceZone, player.position)) monologue.Play("M2.2");

        // The second page is where Grandpa wrote that Jianguo kept the map in the drawer.
        if (playerPanel.IsOpen && playerPanel.IsGrandpaDiaryTabActive && playerPanel.CurrentGrandpaDiaryPageIndex == 1)
            hintPopup.CompleteTask("T2.3_check_diary");

        bool mapSharp = echoTargetDetector.CurrentTarget == mapEcho;
        bool mapFramed = mapSharp || echoTargetDetector.OutOfFocusTarget == mapEcho;
        if (mapFramed) hintPopup.CompleteTask("T2.4_frame_map");
        if (mapSharp || (mapFramed && echoTargetDetector.IsOnFocusDistance(mapEcho)))
            hintPopup.CompleteTask("T2.4_focus_map");
        if (mapSharp) hintPopup.CompleteTask("T2.4_aperture_map");
    }

    // Only a photo that caught an echo counts for T2.5, so a plain photo added instead leaves it open.
    private void HandleScrapBookPhotosChanged()
    {
        int count = ScrapBookDataManager.Instance.Photos.Count;
        if (count > scrapBookPhotoCount && EchoPhotoStorage.Find(ScrapBookDataManager.Instance.Photos[count - 1]) != null)
            hintPopup.CompleteTask("T2.5_add_to_scrapbook");
        scrapBookPhotoCount = count;
    }

    private void HandlePhotoPlaced(string fileName)
    {
        if (EchoPhotoStorage.Find(fileName) != null) hintPopup.CompleteTask("T2.5_place_in_scrapbook");
    }

    // Called from the dormitory entrance's onUsed, after it ticks T2.1.
    public void EnterDormitory() => StartCoroutine(EnterDormitoryAfterDoors());

    // T2.3 is held back until the player is in Room 207, or it would show while the entrance doors swing open.
    private System.Collections.IEnumerator EnterDormitoryAfterDoors()
    {
        hintPopup.Held = true;
        yield return new WaitForSeconds(enterDormitoryDelay);
        cutscene.Play("enter_dormitory",
            () => playerMovement.TeleportTo(room207Spawn),
            () =>
            {
                monologue.Play("M2.3");
                hintPopup.Held = false;
            });
    }

    // Called from the Room 207 door's onUsed, after it ticks T2.6. The hint popup closes once the cutscene is over,
    // the way it closes after level 1's last hint.
    // Level 3's follow_map cutscene, following the map down the main road, is read on in the same black screen;
    // level 3's chapter title as it fades in is level 3's work.
    public void LeaveDormitory() => StartCoroutine(LeaveDormitoryAfterDoor());

    // The popup stays as it is until the cutscene has started, which then holds it itself.
    private System.Collections.IEnumerator LeaveDormitoryAfterDoor()
    {
        hintPopup.Held = true;
        yield return new WaitForSeconds(leaveDormitoryDelay);
        cutscene.Play(new[] { "leave_dormitory", "follow_map" },
            () => playerMovement.TeleportTo(mainRoadEndSpawn), null);
        hintPopup.Held = false;
    }

    // Checked by position rather than trigger callbacks, the same way every other step is checked.
    private static bool IsInside(BoxCollider zone, Vector3 point) => zone.ClosestPoint(point) == point;
}
