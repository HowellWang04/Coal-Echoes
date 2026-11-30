using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Bottom-right "Hold for Main Menu" hint, the way back to the newspaper menu once the ending has been read. It is the
// same SkipPromptUI as the "Hold to Skip" hint on the ride, with the Esc key icon; Level4HintFlowManager decides when
// it is available. Held long enough, the screen fades to black and the scene reloads, which brings the menu up the way
// it comes up on launch: every system loads the save again, and Continue picks the game up on the ridge.
public sealed class MainMenuReturnUI : MonoBehaviour
{
    [SerializeField] private PlayerInputProvider inputProvider;
    [SerializeField] private SkipPromptUI prompt;
    // A full-screen black image on its own canvas, above the cutscene's and below the main menu's.
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private float holdDuration = 1.2f;
    [SerializeField] private float fadeDuration = 0.6f;

    private float held;
    private bool leaving;

    public bool Available { get; set; }

    private void Awake()
    {
        fade.alpha = 0f;
        fade.blocksRaycasts = false;
    }

    private void Update()
    {
        if (leaving) return;

        prompt.Visible = Available;
        held = Available && inputProvider.Controls.Gameplay.MainMenu.IsPressed() ? held + Time.unscaledDeltaTime : 0f;
        prompt.Progress = held / holdDuration;
        if (held >= holdDuration) StartCoroutine(Leave());
    }

    private IEnumerator Leave()
    {
        leaving = true;
        prompt.Visible = false;
        inputProvider.Controls.Gameplay.Disable();
        fade.blocksRaycasts = true;
        for (float time = 0f; time < fadeDuration; time += Time.unscaledDeltaTime)
        {
            fade.alpha = time / fadeDuration;
            yield return null;
        }
        fade.alpha = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
