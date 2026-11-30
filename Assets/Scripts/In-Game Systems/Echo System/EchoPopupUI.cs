using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Top-right notice for a newly discovered echo. The ECHO stamp that marks echo photos in the album and
// scrapbook drops onto the screen, presses a little too far and springs back; the message types out
// beside it, and once it has stayed a while the message fades, the stamp's ink last.
public class EchoPopupUI : MonoBehaviour
{
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private TMP_Text contentText;
    [SerializeField] private string popupMessage = "New Echo Discovered";
    [SerializeField] private float displayDuration = 2f; // How long the message stays once it is fully typed.

    [Header("Stamp")]
    [SerializeField] private Image stamp;
    [SerializeField] private Vector2 tiltRange = new(-9f, -4f);

    [Header("Timing")]
    [SerializeField] private float dropScale = 1.6f;
    [SerializeField] private float pressScale = 0.92f;
    [SerializeField] private float dropDuration = 0.14f;
    [SerializeField] private float settleDuration = 0.12f;
    [SerializeField] private float charactersPerSecond = 30f;
    [SerializeField] private float textFadeDuration = 0.35f;
    [SerializeField] private float stampFadeDelay = 0.2f;
    [SerializeField] private float stampFadeDuration = 0.6f;

    private float age = -1f; // Seconds since Show; -1 while hidden.

    private void Awake()
    {
        Hide();
    }

    public void Show()
    {
        contentText.text = popupMessage;
        stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(tiltRange.x, tiltRange.y));

        age = 0f;
        popupRoot.SetActive(true);
        Animate();
    }

    public void Hide()
    {
        age = -1f;
        popupRoot.SetActive(false);
    }

    private void Update()
    {
        if (age < 0f) return;

        float previous = age;
        age += Time.unscaledDeltaTime;
        if (previous < dropDuration && age >= dropDuration) UISoundPlayer.Play(UISound.Stamp);
        Animate();
    }

    private void Animate()
    {
        float typeStart = dropDuration + settleDuration;
        float fadeStart = typeStart + popupMessage.Length / charactersPerSecond + displayDuration;
        if (age >= fadeStart + stampFadeDelay + stampFadeDuration)
        {
            Hide();
            return;
        }

        // The stamp drops in gathering speed, then springs back from the press.
        float scale;
        float stampAlpha;
        if (age < dropDuration)
        {
            float t = age / dropDuration;
            scale = Mathf.Lerp(dropScale, pressScale, t * t);
            stampAlpha = t;
        }
        else
        {
            float t = Mathf.Clamp01((age - dropDuration) / settleDuration);
            scale = Mathf.Lerp(pressScale, 1f, 1f - (1f - t) * (1f - t));
            stampAlpha = 1f - Mathf.Clamp01((age - fadeStart - stampFadeDelay) / stampFadeDuration);
        }
        stamp.rectTransform.localScale = Vector3.one * scale;
        stamp.canvasRenderer.SetAlpha(stampAlpha);

        contentText.maxVisibleCharacters = Mathf.Clamp(Mathf.FloorToInt((age - typeStart) * charactersPerSecond), 0, popupMessage.Length);
        contentText.canvasRenderer.SetAlpha(1f - Mathf.Clamp01((age - fadeStart) / textFadeDuration));
    }
}
