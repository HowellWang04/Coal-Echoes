using TMPro;
using UnityEngine;

// Key hints shown while the camera is up: V fullscreen and R flash in handheld mode,
// V handheld, 1 put away, R flash and right click for the camera settings in the fullscreen view.
public sealed class CameraKeyHintUI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private CameraSystemManager cameraSystemManager;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private GameObject handheldHints;
    [SerializeField] private GameObject fullscreenHints;
    [SerializeField] private TMP_Text flashLabel;
    [SerializeField] private TMP_Text fullscreenFlashLabel;
    // Right click frees the cursor to adjust the settings, then takes it back for shooting.
    [SerializeField] private PhotoModeInputRouter inputRouter;
    [SerializeField] private TMP_Text tweakLabel;

    [Header("Fade")]
    [SerializeField] private float fadeSpeed = 6f;

    private void Awake()
    {
        canvasGroup.alpha = 0f;
    }

    private void Update()
    {
        bool show = cameraSystemManager.CurrentState == CameraModeState.Active
            && !cameraSystemManager.IsViewTransitioning;
        canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, show ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);

        // The two sets swap while faded out for the view transition, or at once when there is none.
        if (canvasGroup.alpha == 0f || !cameraSystemManager.UsesAnimatedViewTransition)
        {
            bool fullscreen = cameraSystemManager.CurrentViewMode == CameraViewMode.Fullscreen;
            handheldHints.SetActive(!fullscreen);
            fullscreenHints.SetActive(fullscreen);
        }

        string flash = cameraSystemManager.FlashEnabled ? "Flash On" : "Flash Off";
        flashLabel.text = flash;
        fullscreenFlashLabel.text = flash;
        if (tweakLabel != null && inputRouter != null)
            tweakLabel.text = inputRouter.CursorMode ? "Back to Shooting" : "Adjust Camera";
    }
}
