using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One checkbox line in the hint popup. Lives on the row prefab.
// Finishing the task scribbles the box in with a pencil, stroke by stroke from the top left to the bottom right:
// the mark's material (HintMarkScribble.shader) draws its sprite in stroke order as _Progress goes from 0 to 1.
public sealed class HintTaskRow : MonoBehaviour
{
    private static readonly int ProgressId = Shader.PropertyToID("_Progress");

    [SerializeField] private Image mark;
    [SerializeField] private TMP_Text label;
    [SerializeField] private HorizontalLayoutGroup layout;
    [SerializeField] private float fillDuration = 0.45f;

    private Material markMaterial;
    private float fillTime = -1f;

    public float FillDuration => fillDuration;

    private void OnDestroy()
    {
        Destroy(markMaterial);
    }

    public void Setup(string text, int indent)
    {
        label.text = text;
        layout.padding.left = indent;
        // Every row scribbles on its own, so each needs its own copy of the material. Made here, not in Awake:
        // the first hint's rows are created while the popup is still hidden, and Awake waits until it shows.
        markMaterial = new Material(mark.material);
        mark.material = markMaterial;
        markMaterial.SetFloat(ProgressId, 0f);
    }

    // Called once the popup's layout has given the label its width.
    public void BalanceLabel() => BalancedTextWrap.Apply(label);

    // Tasks restored from a save come back filled without replaying the animation.
    public void SetDone(bool animate)
    {
        if (animate)
        {
            fillTime = 0f;
            UISoundPlayer.Play(UISound.PencilStroke);
        }
        else markMaterial.SetFloat(ProgressId, 1f);
    }

    private void Update()
    {
        if (fillTime < 0f) return;
        fillTime += Time.deltaTime;
        float t = Mathf.Clamp01(fillTime / fillDuration);
        markMaterial.SetFloat(ProgressId, 1f - (1f - t) * (1f - t));
        if (t >= 1f) fillTime = -1f;
    }
}
