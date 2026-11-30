using TMPro;
using UnityEngine;

// The English for writing under the pointer, in a box beside it like the newspaper menu's tip.
// Used for an inspected sheet and for a photo of it in the album. The box and label take no raycasts.
public sealed class TranslationTip : MonoBehaviour
{
    [SerializeField] private RectTransform box;
    [SerializeField] private TMP_Text label;
    [SerializeField] private float maxWidth = 440f;
    [SerializeField] private Vector2 padding = new Vector2(18f, 12f);
    [Tooltip("From the pointer to the box corner; mirrored when the box would leave the screen.")]
    [SerializeField] private Vector2 pointerOffset = new Vector2(18f, -30f);

    private RectTransform screen;
    private string shown;

    public void Show(string english, Vector2 pointer)
    {
        if (english != shown)
        {
            shown = english;
            label.text = english;
            Vector2 size = label.GetPreferredValues(english, maxWidth, 0f);
            size.x = Mathf.Min(size.x, maxWidth);
            box.sizeDelta = size + padding * 2f;
            box.gameObject.SetActive(true);
        }

        // The in-game canvas is screen space overlay, so screen points convert without a camera.
        // The box flips against the whole screen, whatever rect the tip sits in.
        if (screen == null) screen = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(screen, pointer, null, out Vector2 local);
        Rect rect = screen.rect;
        Vector2 boxSize = box.sizeDelta;
        bool left = local.x + pointerOffset.x + boxSize.x > rect.xMax;
        bool up = local.y + pointerOffset.y - boxSize.y < rect.yMin;
        box.pivot = new Vector2(left ? 1f : 0f, up ? 0f : 1f);
        box.position = screen.TransformPoint(local + new Vector2(left ? -pointerOffset.x : pointerOffset.x,
            up ? -pointerOffset.y : pointerOffset.y));
    }

    public void Hide()
    {
        shown = null;
        box.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        Hide();
    }
}
