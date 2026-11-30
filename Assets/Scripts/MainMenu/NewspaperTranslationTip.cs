using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Shows the English for the newspaper text under the pointer. It reads the pointer instead of raycasting,
// so the texts stay non-raycast and the menu buttons are never covered.
public sealed class NewspaperTranslationTip : MonoBehaviour
{
    [SerializeField] private RectTransform box;
    [SerializeField] private TMP_Text label;
    [SerializeField] private float maxWidth = 440f;
    [SerializeField] private Vector2 padding = new Vector2(18f, 12f);
    [Tooltip("From the pointer to the box corner; mirrored when the box would leave the screen.")]
    [SerializeField] private Vector2 pointerOffset = new Vector2(18f, -30f);

    private readonly List<(TMP_Text text, string english)> entries = new();
    private RectTransform area;
    private string shown;

    public void Clear() => entries.Clear();

    public void Add(TMP_Text text, string english)
    {
        if (!string.IsNullOrEmpty(english)) entries.Add((text, english));
    }

    private void Awake()
    {
        area = (RectTransform)transform;
    }

    private void Update()
    {
        // The menu canvas is screen space overlay, so screen points convert without a camera.
        Vector2 pointer = Mouse.current.position.ReadValue();
        string english = FindEnglish(pointer);
        if (english == null)
        {
            Hide();
            return;
        }

        if (english != shown)
        {
            shown = english;
            label.text = english;
            Vector2 size = label.GetPreferredValues(english, maxWidth, 0f);
            size.x = Mathf.Min(size.x, maxWidth);
            box.sizeDelta = size + padding * 2f;
            box.gameObject.SetActive(true);
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, pointer, null, out Vector2 local);
        Rect rect = area.rect;
        Vector2 boxSize = box.sizeDelta;
        bool left = local.x + pointerOffset.x + boxSize.x > rect.xMax;
        bool up = local.y + pointerOffset.y - boxSize.y < rect.yMin;
        box.pivot = new Vector2(left ? 1f : 0f, up ? 0f : 1f);
        box.anchoredPosition = local + new Vector2(left ? -pointerOffset.x : pointerOffset.x,
            up ? -pointerOffset.y : pointerOffset.y);
    }

    private string FindEnglish(Vector2 pointer)
    {
        foreach (var (text, english) in entries)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(text.rectTransform, pointer, null, out Vector2 local);
            Bounds bounds = text.textBounds;
            if (new Rect(bounds.min, bounds.size).Contains(local)) return english;
        }
        return null;
    }

    private void Hide()
    {
        shown = null;
        box.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        Hide();
    }
}
