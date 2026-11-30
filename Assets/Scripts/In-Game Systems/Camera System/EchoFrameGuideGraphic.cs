using UnityEngine;
using UnityEngine.UI;

// A dashed outline that shows where to put a sheet that has to fill the viewfinder frame, such as the Room 207 map:
// the sheet's own shape at the size it is in the view right now, drawn in the middle of the view. Its rect covers
// the whole view; EchoTargetingUI feeds it the four corners every frame.
[RequireComponent(typeof(CanvasRenderer))]
public class EchoFrameGuideGraphic : MaskableGraphic
{
    [SerializeField] private float thickness = 2.5f;
    [SerializeField] private float dashLength = 14f;
    [SerializeField] private float gapLength = 9f;
    [Tooltip("How far outside the sheet's edge the line runs, so it still shows once the sheet sits inside it.")]
    [SerializeField] private float padding = 7f;

    private readonly Vector2[] corners = new Vector2[4];

    // The corners in order round the sheet, as offsets from the middle of the view in viewport units.
    public void SetOutline(Vector2[] outline)
    {
        Rect rect = rectTransform.rect;
        Vector2 middle = Vector2.zero;
        for (int i = 0; i < 4; i++)
        {
            corners[i] = rect.center + Vector2.Scale(outline[i], rect.size);
            middle += corners[i] * .25f;
        }
        for (int i = 0; i < 4; i++) corners[i] += (corners[i] - middle).normalized * padding;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = corners[i];
            Vector2 b = corners[(i + 1) % 4];
            float length = Vector2.Distance(a, b);
            if (length <= 0f) continue;
            Vector2 along = (b - a) / length;
            // A whole number of dashes per edge, with half a dash at each end so the corners are always drawn.
            int count = Mathf.Max(1, Mathf.RoundToInt(length / (dashLength + gapLength)));
            float period = length / count;
            float dash = period * dashLength / (dashLength + gapLength);
            for (int k = 0; k <= count; k++)
            {
                float from = Mathf.Max(k * period - dash * .5f, -thickness * .5f);
                float to = Mathf.Min(k * period + dash * .5f, length + thickness * .5f);
                AddDash(vh, a + along * from, a + along * to, along);
            }
        }
    }

    private void AddDash(VertexHelper vh, Vector2 a, Vector2 b, Vector2 along)
    {
        Vector2 across = new Vector2(-along.y, along.x) * (thickness * .5f);
        int start = vh.currentVertCount;
        vh.AddVert(a - across, color, Vector2.zero);
        vh.AddVert(a + across, color, Vector2.zero);
        vh.AddVert(b + across, color, Vector2.zero);
        vh.AddVert(b - across, color, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }
}
