using UnityEngine;
using UnityEngine.UI;

// A button's own tint reaches only its target graphic; this fades everything under it
// (key icon, label, underline) while it can't be clicked.
[RequireComponent(typeof(Button), typeof(CanvasGroup))]
public sealed class UIButtonGroupFade : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float disabledAlpha = .35f;

    private Button button;
    private CanvasGroup group;

    private void Awake()
    {
        button = GetComponent<Button>();
        group = GetComponent<CanvasGroup>();
    }

    private void LateUpdate()
    {
        group.alpha = button.IsInteractable() ? 1f : disabledAlpha;
    }
}
