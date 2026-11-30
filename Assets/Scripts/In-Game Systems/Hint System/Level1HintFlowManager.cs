using System.Linq;
using UnityEngine;

// Reports level 1 progress to the hint popup and plays the matching inner monologue lines.
// State checks run every frame; the popup ignores tasks that are not part of the hint
// currently showing, and the monologue ignores lines it has already played.
// Steps done on a game object are reported from a UnityEvent on that object:
// HintPopupUIManager.CompleteTask for T1.5_match_photo (the gate's echo), T1.8_open_guardhouse,
// T1.10_cut_gate_chain, InnerMonologueUIManager.Play for M1.6 (photo retaken), M1.8 (duty log), M1.10 (gate open).
// T1.11_enter_plant is ticked by Level2HintFlowManager, which owns the zone inside the gate and starts level 2;
// level 2's hints have no T1 ids, so the checks here then leave every tab open, the storage box, the Bolt Cutter
// and both tool points locked, and the retake echo off.
public sealed class Level1HintFlowManager : MonoBehaviour
{
    // The Group Photo goes into the Photo Album under this fixed file name.
    public const string GroupPhotoFileName = "GroupPhoto_1980.png";
    // Must match the saveId on the gate chain's ItemUsePoint in the scene.
    private const string GateChainSaveId = "gate_chain";
    private const string LockPickItemId = "lock_pick";
    private const string BoltCutterItemId = "bolt_cutter";

    // Cutting the gate chain ends level 1, so its saved use is the level's completion record:
    // it comes back on Continue and goes away with Start New Game.
    public static bool LevelComplete => GameProgress.IsUsed(GateChainSaveId);

    [SerializeField] private HintPopupUIManager hintPopup;
    [SerializeField] private InnerMonologueUIManager monologue;
    [SerializeField] private MainMenuUIManager mainMenu;
    [SerializeField] private PlayerPanelUIManager playerPanel;
    [SerializeField] private CameraSystemManager cameraSystemManager;
    [SerializeField] private CameraPhotoAlbumUIManager photoAlbum;
    [SerializeField] private GrandpaDiaryPickup storageBox;
    [SerializeField] private InspectableItem boltCutter;
    [SerializeField] private ItemUsePoint guardhouseLock;
    [SerializeField] private ItemUsePoint gateChain;
    [SerializeField] private EchoTrigger groupPhotoRetake;
    [SerializeField] private GameObject retakeCircle;

    private int scrapBookPhotoCount;
    private bool levelStarted;

    private void Start()
    {
        scrapBookPhotoCount = ScrapBookDataManager.Instance.Photos.Count;
        ScrapBookDataManager.Instance.OnPhotosChanged += HandleScrapBookPhotosChanged;
        ScrapBookDraggable.OnPhotoPlaced += HandlePhotoPlaced;
        ItemBackpackSlot.OnItemInspected += HandleBackpackItemInspected;
    }

    private void OnDestroy()
    {
        if (ScrapBookDataManager.Instance != null)
            ScrapBookDataManager.Instance.OnPhotosChanged -= HandleScrapBookPhotosChanged;
        ScrapBookDraggable.OnPhotoPlaced -= HandlePhotoPlaced;
        ItemBackpackSlot.OnItemInspected -= HandleBackpackItemInspected;
    }

    private void Update()
    {
        if (!levelStarted)
        {
            // The main menu switches itself off when the opening hands control to the player.
            if (mainMenu != null && mainMenu.isActiveAndEnabled) return;
            levelStarted = true;
            // A level 2 save begins its hints from Level2HintFlowManager, after M2.1.
            if (GameProgress.Level == 1)
            {
                monologue.Play("M1.1");
                hintPopup.Begin();
            }
        }

        if (GrandpaDiaryProgress.HasDiary) hintPopup.CompleteTask("T1.1_grandpa_diary");
        if (photoAlbum.HasPhoto(GroupPhotoFileName)) hintPopup.CompleteTask("T1.1_group_photo");
        if (ItemBackpackManager.Instance.HasItem(LockPickItemId))
        {
            hintPopup.CompleteTask("T1.1_lock_pick");
            monologue.Play("M1.2");
        }
        if (ItemBackpackManager.Instance.HasItem(BoltCutterItemId)) monologue.Play("M1.9");

        if (playerPanel.IsOpen)
        {
            hintPopup.CompleteTask("T1.2_open_panel");
            // T1.3 waits for this line, so the diary is read after it has been clicked away.
            if (hintPopup.CurrentHintId == "T1.2") monologue.Play("M1.3");
        }
        else
        {
            hintPopup.CompleteTask("T1.5_close_panel");
        }

        // Seeing the diary's first page while T1.3 shows, even if it was already open, plays M1.4, a short line
        // the player reads the page under, with M1.5 queued behind it. The page counts as read once that line is
        // clicked away and M1.5 comes up. Both are marked played as they are queued, so a save made before M1.5
        // came up ticks T1.3 on Continue instead of leaving it waiting for a line that will not play again.
        if (hintPopup.CurrentHintId == "T1.3")
        {
            bool onDiaryFirstPage = playerPanel.IsOpen && playerPanel.IsGrandpaDiaryTabActive
                && playerPanel.CurrentGrandpaDiaryPageIndex == 0;
            if (onDiaryFirstPage)
            {
                monologue.Play("M1.4");
                monologue.Play("M1.5");
            }
            if (monologue.ShowingLineId == "M1.5"
                || (!monologue.IsBusy && GameProgress.PlayedMonologues.Contains("M1.5")))
                hintPopup.CompleteTask("T1.3_diary_first_page");
        }

        // The gate retake is the first echo; right after M1.6 the next line suggests keeping it in the scrapbook,
        // which T1.6 then asks for.
        if (hintPopup.CurrentHintId == "T1.5" && hintPopup.IsTaskDone("T1.5_match_photo")) monologue.Play("M1.7");

        if (cameraSystemManager.CurrentState != CameraModeState.Disabled)
        {
            hintPopup.CompleteTask("T1.5_raise_camera");
            if (cameraSystemManager.CurrentViewMode == CameraViewMode.Fullscreen)
                hintPopup.CompleteTask("T1.5_fullscreen");
        }

        UpdatePanelAccess();

        // Each step's F interaction is there only once its hint shows, which is after the monologue before it
        // has been clicked away; a tool used any earlier would also leave its hint unable to tick it.
        storageBox.Allowed = hintPopup.HasReached("T1.1");
        boltCutter.Allowed = hintPopup.HasReached("T1.10");
        guardhouseLock.Allowed = hintPopup.HasReached("T1.8");
        gateChain.Allowed = hintPopup.HasReached("T1.10");

        // The gate is the Group Photo echo, and its circle glows, only while T1.5 waits for the retake,
        // so loading a save past T1.5 leaves the circle gone without a separate record.
        bool retakeOpen = hintPopup.CurrentHintId == "T1.5" && !hintPopup.IsTaskDone("T1.5_match_photo");
        groupPhotoRetake.enabled = retakeOpen;
        retakeCircle.SetActive(retakeOpen);
    }

    // Player's Panel tabs open one at a time in the order the hints teach them: the panel itself
    // after the storage box, then the diary, the album and the scrapbook at T1.4, the album again for the echo at T1.6,
    // and the backpack at T1.7.
    private void UpdatePanelAccess()
    {
        playerPanel.OpenAllowed = GrandpaDiaryProgress.HasDiary;

        const PlayerPanelTabs diary = PlayerPanelTabs.GrandpaDiary;
        const PlayerPanelTabs album = PlayerPanelTabs.Album;
        const PlayerPanelTabs scrapBook = PlayerPanelTabs.ScrapBook;
        string hint = hintPopup.CurrentHintId;
        // Before level 1's first hint shows, the panel is at its start; in level 2 every tab stays open.
        if (hint == null && !hintPopup.Finished && GameProgress.Level == 1) hint = "T1.1";
        switch (hint)
        {
            case "T1.1":
            case "T1.2":
            case "T1.3":
                playerPanel.SetTabAccess(diary, diary);
                break;
            case "T1.4":
                if (hintPopup.IsTaskDone("T1.4_add_to_scrapbook"))
                    playerPanel.SetTabAccess(diary | album | scrapBook, scrapBook);
                else
                    playerPanel.SetTabAccess(diary | album, album);
                break;
            case "T1.5":
                playerPanel.SetTabAccess(diary | album | scrapBook, PlayerPanelTabs.None);
                break;
            case "T1.6":
                playerPanel.SetTabAccess(PlayerPanelTabs.All,
                    hintPopup.IsTaskDone("T1.6_add_echo_to_scrapbook") ? scrapBook : album);
                break;
            case "T1.7":
                playerPanel.SetTabAccess(PlayerPanelTabs.All, PlayerPanelTabs.Backpack);
                break;
            default:
                playerPanel.SetTabAccess(PlayerPanelTabs.All, PlayerPanelTabs.None);
                break;
        }
    }

    private void HandleScrapBookPhotosChanged()
    {
        int count = ScrapBookDataManager.Instance.Photos.Count;
        if (count > scrapBookPhotoCount)
        {
            hintPopup.CompleteTask("T1.4_add_to_scrapbook");
            // Only the photo that caught an echo counts for T1.6, so a plain photo added instead leaves it open.
            string added = ScrapBookDataManager.Instance.Photos[count - 1];
            if (EchoPhotoStorage.Find(added) != null) hintPopup.CompleteTask("T1.6_add_echo_to_scrapbook");
        }
        scrapBookPhotoCount = count;
    }

    private void HandlePhotoPlaced(string fileName)
    {
        hintPopup.CompleteTask("T1.4_place_in_scrapbook");
        if (EchoPhotoStorage.Find(fileName) != null) hintPopup.CompleteTask("T1.6_place_echo_in_scrapbook");
    }

    private void HandleBackpackItemInspected(BackpackItemDefinition item)
    {
        if (item.ItemId == LockPickItemId) hintPopup.CompleteTask("T1.7_view_lock_pick");
    }
}
