using UnityEngine;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#endif

// Testing switches gathered on one scene object, set in the Inspector before or during Play Mode.
// Leave them at their defaults for a normal run.
[ExecuteAlways]
public sealed class DebugTools : MonoBehaviour
{
    [Header("Main Menu")]
    [Tooltip("Off: Play goes straight into the game, without the menu or the opening.")]
    [SerializeField] private bool showMainMenu = true;

    [Header("Opening")]
    [Tooltip("Off: Start New Game skips the newspaper zoom, the camera move and the opening text.")]
    [SerializeField] private bool playOpening = true;

    [Header("Player's Panel")]
    [SerializeField] private PlayerPanelUIManager playerPanel;
    [Tooltip("Tabs that open from the start, without the diary pickup or the level 1 hint order. Nothing is saved.")]
    [SerializeField] private PlayerPanelTabs unlockedPanelTabs = PlayerPanelTabs.None;

    [Header("Moonlight")]
    [SerializeField] private MoonlightController moonlight;
    [Tooltip("Tick or untick to switch between day and the moonlit night at once, in the editor too. " +
             "Nothing is saved, and the scene file is always written as day.")]
    [SerializeField] private bool moonlitNight;
    private bool appliedMoonlitNight;
    [Tooltip("Shows the moon's brightness in lux and changes it live while dragged, in the editor too. " +
             "Read the value off once it looks right; it is not kept after Play Mode.")]
    [SerializeField, Range(0f, 1.5f)] private float moonIntensity;
    private float appliedMoonIntensity;

    [Header("Cableway")]
    [SerializeField] private CablewayMovementManager cableway;
    [Tooltip("Play Mode only. Tick to set the buckets moving at once, without oiling the motor; untick to stop " +
             "them where they are. Once the motor has been oiled the level starts them again.")]
    [SerializeField] private bool bucketsMoving;
    private bool appliedBucketsMoving;

    public bool ShowMainMenu => showMainMenu;
    public bool PlayOpening => playOpening;

    private void Update()
    {
        if (Application.isPlaying && playerPanel.TestUnlockedTabs != unlockedPanelTabs)
            playerPanel.TestUnlockedTabs = unlockedPanelTabs;

        ApplyMoonlitNight();
        ApplyMoonIntensity();
        if (Application.isPlaying) ApplyBucketsMoving();
    }

    // Only a change of the tick switches, so the level's own start and the stop at the summit are left alone.
    private void ApplyBucketsMoving()
    {
        if (bucketsMoving == appliedBucketsMoving) return;
        appliedBucketsMoving = bucketsMoving;
        if (bucketsMoving) cableway.StartMovement();
        else cableway.StopMovement();
    }

    // Only a change of the tick switches, so a save that already reached the summit stays night.
    private void ApplyMoonlitNight()
    {
        if (moonlitNight == appliedMoonlitNight) return;
        appliedMoonlitNight = moonlitNight;
        moonlight.SetNight(moonlitNight);
    }

    private void ApplyMoonIntensity()
    {
        if (moonIntensity == appliedMoonIntensity) return;
        appliedMoonIntensity = moonIntensity;
        moonlight.MoonIntensity = moonIntensity;
    }

#if UNITY_EDITOR
    // Edit mode does not run Update on every change, so the Inspector tick switches the scene directly.
    private void OnValidate()
    {
        if (Application.isPlaying) return;
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this == null) return;
            ApplyMoonlitNight();
            ApplyMoonIntensity();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        };
    }

    private void OnEnable()
    {
        // The slider starts at the moon's current brightness and only drives it once dragged.
        moonIntensity = appliedMoonIntensity = moonlight.MoonIntensity;
        EditorSceneManager.sceneSaving += SaveAsDay;
        EditorSceneManager.sceneSaved += RestoreAfterSave;
    }

    private void OnDisable()
    {
        EditorSceneManager.sceneSaving -= SaveAsDay;
        EditorSceneManager.sceneSaved -= RestoreAfterSave;
    }

    // A night previewed in the editor is never written into the scene file.
    private void SaveAsDay(Scene scene, string path)
    {
        if (scene == gameObject.scene) moonlight.SetNight(false);
    }

    private void RestoreAfterSave(Scene scene)
    {
        if (scene == gameObject.scene) moonlight.SetNight(appliedMoonlitNight);
    }
#endif
}
