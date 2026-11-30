using UnityEngine;
using UnityEngine.UI;

// A dashed line around its rect, such as the outline an Echo photo's note shows while the photo is being dragged.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class DashedOutlineGraphic : MaskableGraphic
{
    [SerializeField] private float thickness = 1.5f;
    [SerializeField] private float dash = 5f;
    [SerializeField] private float gap = 4f;

    public void Configure(float lineThickness, float dashLength, float gapLength)
    {
        thickness = lineThickness;
        dash = dashLength;
        gap = gapLength;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        Vector2 a = new Vector2(r.xMin, r.yMin), b = new Vector2(r.xMax, r.yMin);
        Vector2 c = new Vector2(r.xMax, r.yMax), d = new Vector2(r.xMin, r.yMax);
        AddDashes(vh, d, c);
        AddDashes(vh, c, b);
        AddDashes(vh, b, a);
        AddDashes(vh, a, d);
    }

    // Dashes run along one edge, inset by half the thickness so the line stays inside the rect.
    private void AddDashes(VertexHelper vh, Vector2 from, Vector2 to)
    {
        float length = Vector2.Distance(from, to);
        if (length <= 0f || dash <= 0f) return;
        Vector2 along = (to - from) / length;
        Vector2 inward = new Vector2(along.y, -along.x) * thickness; // the edges run clockwise
        for (float start = 0f; start < length; start += dash + gap)
        {
            Vector2 p0 = from + along * start;
            Vector2 p1 = from + along * Mathf.Min(start + dash, length);
            int index = vh.currentVertCount;
            vh.AddVert(p0, color, Vector4.zero);
            vh.AddVert(p1, color, Vector4.zero);
            vh.AddVert(p1 + inward, color, Vector4.zero);
            vh.AddVert(p0 + inward, color, Vector4.zero);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
