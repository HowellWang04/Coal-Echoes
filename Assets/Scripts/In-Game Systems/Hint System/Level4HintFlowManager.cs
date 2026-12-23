using System.Collections.Generic;
using System.Linq;
using Controller.FinalCharacterController;
using UnityEngine;

// Reports level 4 progress to the hint popup and plays the matching inner monologue lines, checking state every
// frame like Level3HintFlowManager. CablewayRideManager starts level 4 and shows the chapter title once the player
// stands on the upper station's platform; when the title has gone the hint popup shows T4.1, with no monologue
// before it. Continue in level 4 puts the player back on the lookout once they have reached it, otherwise on the
// platform, then shows the saved hint.
// Stepping onto the boardwalk ticks T4.1_find_boardwalk; reaching the lookout at its top ticks both T4.1 subtasks,
// plays M4.1 and records it. Opening the diary's last page while T4.2 shows plays M4.2, a short line to read the
// page under, and T4.2 ticks when it is clicked away and M4.3 comes up.
// The two photos from the lookout are echoes that count only while their hint waits, like the map in level 2:
// the dormitory's echo ticks all three T4.3 subtasks and plays M4.4, the night view's echo ticks T4.4 and plays
// M4.5, both from their onCaptured. T4.3_frame_dormitory and T4.3_focus_dormitory also tick here as the dormitory
// is framed and brought into focus. T4.5 asks for both of those photos in the scrapbook: its subtasks tick once a
// photo of each echo has been added to the scrapbook, and once one of each lies on a page.
// Once every hint has shown and the Player's Panel is closed, the ending cutscene plays over the stars, the view
// tilted up to the sky and back down after, on the lookout, where the player may stay as long as they like. Reading it is recorded, so it plays once. From then on
// MainMenuReturnUI offers the way back to the main menu whenever the player is free to walk about.
public sealed class Level4HintFlowManager : MonoBehaviour
{
    private const string LookoutId = "summit_lookout";
    private const string EndingReadId = "ending_read";
    private const string EndingCutsceneId = "ending";
    // Page four of the diary, the one ending on the day the plant stopped.
    private const int DiaryLastPageIndex = 3;

    [SerializeField] private HintPopupUIManager hintPopup;
    [SerializeField] private InnerMonologueUIManager monologue;
    [SerializeField] private MainMenuUIManager mainMenu;
    [SerializeField] private PlayerPanelUIManager playerPanel;
    [SerializeField] private ChapterTitleUI chapterTitle;
    [SerializeField] private CutsceneTextUI cutscene;
    [SerializeField] private Transform player;
    [SerializeField] private PlayerMovementManager playerMovement;
    // Where CablewayRideManager lands the player on arrival.
    [SerializeField] private Transform summitPlatformSpawn;

    [Header("Ridge")]
    // A trigger box over the start of the boardwalk, just past the back edge of the station's foundation.
    [SerializeField] private BoxCollider boardwalkZone;
    // A trigger box over the lookout platform at the top of the boardwalk.
    [SerializeField] private BoxCollider lookoutZone;
    [SerializeField] private Transform lookoutSpawn;
    [SerializeField] private EchoTrigger dormitoryEcho;
    [SerializeField] private EchoTrigger nightViewEcho;
    [SerializeField] private EchoTargetDetector echoTargetDetector;
    // The scrapbook page, asked which photos lie on it when one is placed.
    [SerializeField] private ScrapBookCanvas scrapBookCanvas;

    [Header("Main Menu")]
    [SerializeField] private MainMenuReturnUI mainMenuReturn;
    [SerializeField] private PhotoModeInputRouter photoInput;

    private bool continueChecked;
    private bool continued;
    private bool levelStarted;

    private void Start()
    {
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

        // Each photo from the lookout counts as an echo only while its hint waits for it.
        dormitoryEcho.enabled = hintPopup.CurrentHintId == "T4.3" && !hintPopup.IsTaskDone("T4.3_photo_dormitory");
        nightViewEcho.enabled = hintPopup.CurrentHintId == "T4.4" && !hintPopup.IsTaskDone("T4.4_photo_night_view");

        if (!continueChecked)
        {
            continueChecked = true;
            // A save already in level 4 is a Continue; otherwise the level starts on arrival, this session.
            continued = GameProgress.Level == 4;
        }
        if (GameProgress.Level != 4) return;

        if (!levelStarted)
        {
            if (chapterTitle.IsShowing) return;
            levelStarted = true;
            // Position is not saved, so Continue puts the player on the lookout once they have reached it,
            // otherwise on the platform where the ride left them. A level started this session already stands
            // there and may have walked on while the title showed.
            if (continued)
                playerMovement.TeleportTo(GameProgress.IsUsed(LookoutId) ? lookoutSpawn : summitPlatformSpawn);
            hintPopup.Begin();
        }

        if (IsInside(boardwalkZone, player.position)) hintPopup.CompleteTask("T4.1_find_boardwalk");
        if (IsInside(lookoutZone, player.position))
        {
            // The boardwalk is the only way up, so the lookout also covers a missed step onto it.
            hintPopup.CompleteTask("T4.1_find_boardwalk");
            hintPopup.CompleteTask("T4.1_reach_ridge");
            monologue.Play("M4.1");
            GameProgress.MarkUsed(LookoutId);
        }

        // Seeing the diary's last page while T4.2 shows, even if it was already open, plays M4.2, a short line
        // the player reads the page under, with M4.3 queued behind it, as T1.3 does for the first page. The page
        // counts as read once that line is clicked away and M4.3 comes up. Both are marked played as they are
        // queued, so a save made before M4.3 came up ticks T4.2 on Continue instead of leaving it waiting for a
        // line that will not play again.
        if (hintPopup.CurrentHintId == "T4.2")
        {
            bool onLastPage = playerPanel.IsOpen && playerPanel.IsGrandpaDiaryTabActive
                && playerPanel.CurrentGrandpaDiaryPageIndex == DiaryLastPageIndex;
            if (onLastPage)
            {
                monologue.Play("M4.2");
                monologue.Play("M4.3");
            }
            if (monologue.ShowingLineId == "M4.3"
                || (!monologue.IsBusy && GameProgress.PlayedMonologues.Contains("M4.3")))
                hintPopup.CompleteTask("T4.2_diary_last_page");
        }

        bool dormitorySharp = echoTargetDetector.CurrentTarget == dormitoryEcho;
        if (dormitorySharp || echoTargetDetector.OutOfFocusTarget == dormitoryEcho)
            hintPopup.CompleteTask("T4.3_frame_dormitory");
        if (dormitorySharp) hintPopup.CompleteTask("T4.3_focus_dormitory");

        if (hintPopup.Finished && !playerPanel.IsOpen && !cutscene.IsPlaying && !GameProgress.IsUsed(EndingReadId))
            cutscene.PlayUnderSky(EndingCutsceneId, () => GameProgress.MarkUsed(EndingReadId));

        // Its hint sits where the camera's key hints do, so it stays away while the camera is up, like the skip hint.
        mainMenuReturn.Available = GameProgress.IsUsed(EndingReadId) && !cutscene.IsPlaying && !playerPanel.IsOpen
            && playerMovement.AllowControl && !photoInput.CameraUp && !photoInput.CameraBusy;
    }

    // T4.5 asks for both of tonight's echo photos, so each step waits until the scrapbook holds a photo of the
    // dormitory and one of the night view; plain photos and other echoes do not count.
    private void HandleScrapBookPhotosChanged()
    {
        if (HasBothRidgePhotos(ScrapBookDataManager.Instance.Photos)) hintPopup.CompleteTask("T4.5_add_to_scrapbook");
    }

    private void HandlePhotoPlaced(string fileName)
    {
        var placed = scrapBookCanvas.GetAllElementData().Where(element => element.type == "photo").Select(element => element.id);
        if (HasBothRidgePhotos(placed)) hintPopup.CompleteTask("T4.5_place_in_scrapbook");
    }

    // A photo's echo entry keeps the scrapbook text of the echo it caught, which tells whose photo it is.
    private bool HasBothRidgePhotos(IEnumerable<string> fileNames)
    {
        bool dormitory = false, nightView = false;
        foreach (string fileName in fileNames)
        {
            EchoPhotoEntry entry = EchoPhotoStorage.Find(fileName);
            if (entry == null) continue;
            dormitory |= entry.scrapbookContents.Contains(dormitoryEcho.scrapbookContent);
            nightView |= entry.scrapbookContents.Contains(nightViewEcho.scrapbookContent);
        }
        return dormitory && nightView;
    }

    // Checked by position rather than trigger callbacks, the same way every other step is checked.
    private static bool IsInside(BoxCollider zone, Vector3 point) => zone.ClosestPoint(point) == point;
}
