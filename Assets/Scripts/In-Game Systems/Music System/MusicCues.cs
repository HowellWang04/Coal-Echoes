using System;
using UnityEngine;

// Decides when MusicPlayer plays what, by watching the same state the menu and level flow watch, so none of that
// flow changes. Everywhere else only the ambience plays.
// Menu: while the newspaper menu takes clicks; it fades as Start New Game hands over to the opening, or as Continue
// closes the menu.
// Gate: once, when the gate chain is cut this session; it is not looped and ends by itself.
// Ride: from climbing into a bucket until the arrival cutscene starts.
// Ending: in level 4 from the ending text on, looping on the ridge afterwards, also after Continue. Leaving for the
// main menu fades it out with the screen.
public sealed class MusicCues : MonoBehaviour
{
    // Must match Level4HintFlowManager's record of the ending having been read.
    private const string EndingReadId = "ending_read";

    [Serializable]
    private class Cue
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.3f;
        public bool loop;
        public float fadeIn = 3f;
        public float fadeOut = 3f;
    }

    private enum Piece { None, Menu, Gate, Ride, Ending }

    [SerializeField] private MusicPlayer player;

    [Header("Where")]
    [SerializeField] private MainMenuUIManager mainMenu;
    // The newspaper menu's own group, which stops taking clicks once Start New Game is pressed.
    [SerializeField] private CanvasGroup menuGroup;
    [SerializeField] private ItemUsePoint gateChain;
    [SerializeField] private ItemUsePoint boardingPoint;
    [SerializeField] private CablewayRideManager ride;
    [SerializeField] private CutsceneTextUI cutscene;
    // MainMenuReturnUI's full-screen black image.
    [SerializeField] private CanvasGroup mainMenuReturnFade;

    [Header("Music")]
    [SerializeField] private Cue menu;
    [SerializeField] private Cue gate;
    [SerializeField] private Cue rideUp;
    [SerializeField] private Cue ending;

    private Piece playing;
    private bool started;
    private bool gateWasCut;
    private bool wasBoarded;
    private bool riding;

    private void Update()
    {
        // ItemUsePoint restores a saved use in Start, so the first look is here.
        if (!started)
        {
            started = true;
            gateWasCut = gateChain.Used;
            wasBoarded = boardingPoint.Used;
        }

        bool gateCut = gateChain.Used && !gateWasCut;
        gateWasCut = gateChain.Used;
        if (boardingPoint.Used && !wasBoarded) riding = true;
        wasBoarded = boardingPoint.Used;
        if (ride.ArrivalStarted || GameProgress.Level != 3) riding = false;

        bool menuShowing = mainMenu.isActiveAndEnabled && menuGroup.interactable;
        bool endingShowing = !mainMenu.isActiveAndEnabled && GameProgress.Level == 4
            && (cutscene.IsPlaying || GameProgress.IsUsed(EndingReadId));

        Piece wanted = menuShowing ? Piece.Menu : endingShowing ? Piece.Ending : riding ? Piece.Ride : Piece.None;
        if (gateCut) Play(Piece.Gate);
        if (wanted != Piece.None && wanted != playing) Play(wanted);
        else if (wanted == Piece.None && playing != Piece.None && playing != Piece.Gate)
        {
            player.Stop(CueOf(playing).fadeOut);
            playing = Piece.None;
        }

        player.MasterScale = 1f - mainMenuReturnFade.alpha;
    }

    private void Play(Piece piece)
    {
        Cue cue = CueOf(piece);
        player.Play(cue.clip, cue.volume, cue.loop, cue.fadeIn);
        playing = piece;
    }

    private Cue CueOf(Piece piece) => piece switch
    {
        Piece.Menu => menu,
        Piece.Gate => gate,
        Piece.Ride => rideUp,
        _ => ending
    };
}
