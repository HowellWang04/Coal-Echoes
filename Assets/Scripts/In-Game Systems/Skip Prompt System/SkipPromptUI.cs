using UnityEngine;

// Bottom-right "Hold to Skip" hint while riding the cableway up in level 3, styled like the camera key hints:
// the Space key icon and a label with a line under it. CablewayRideManager decides when it shows and how long
// Space has been held; the line under the label fills from the left as it is held. MainMenuReturnUI drives a copy
// with the Esc key icon, "Hold for Main Menu", after the ending.
public sealed class SkipPromptUI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private CanvasGroup canvasGroup;
    // Pivoted on its left edge, so scaling it along X fills it from the left.
    [SerializeField] private RectTransform progressFill;

    [Header("Fade")]
    [SerializeField] private float fadeSpeed = 6f;

    private bool drawing;

    public bool Visible { get; set; }

    public float Progress
    {
        set => progressFill.localScale = new Vector3(Mathf.Clamp01(value), 1f, 1f);
    }

    private void Awake()
    {
        canvasGroup.alpha = 0f;
        Progress = 0f;
    }

    private void Update()
    {
        canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, Visible ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);

        // Checked here because the ride can arrive mid-hold, and then nothing updates Progress again.
        bool lineGrowing = Visible && progressFill.localScale.x > 0f && progressFill.localScale.x < 1f;
        if (lineGrowing == drawing) return;
        drawing = lineGrowing;
        UISoundPlayer.SetLoop(UISound.PencilLong, drawing);
    }
}
