using TMPro;
using UnityEngine;

// Evens out the lines of a wrapped text, so a paragraph never ends on a line with a single word.
// The text keeps the number of lines it takes at its full width, and its side margins close in to the
// narrowest width that still fits that many lines. The rect is left alone, so layout groups and anything
// placed around the text stay where they are. Call it after setting the text, once the rect has its width;
// it replaces the text's left and right margins and leaves the mesh up to date.
public static class BalancedTextWrap
{
    public static void Apply(TMP_Text text)
    {
        SetSideMargin(text, 0f);
        text.ForceMeshUpdate(true);
        int lineCount = text.textInfo.lineCount;
        if (lineCount < 2) return;

        float fullWidth = text.rectTransform.rect.width;
        float tooNarrow = 0f;
        float wideEnough = fullWidth;
        for (int i = 0; i < 10; i++)
        {
            float width = (tooNarrow + wideEnough) * 0.5f;
            SetSideMargin(text, fullWidth - width);
            text.ForceMeshUpdate(true);
            if (text.textInfo.lineCount > lineCount) tooNarrow = width;
            else wideEnough = width;
        }

        SetSideMargin(text, fullWidth - wideEnough);
        text.ForceMeshUpdate(true);
    }

    // Centred text closes in from both sides, anything else from the right.
    private static void SetSideMargin(TMP_Text text, float total)
    {
        bool centred = text.horizontalAlignment == HorizontalAlignmentOptions.Center
            || text.horizontalAlignment == HorizontalAlignmentOptions.Geometry;
        Vector4 margin = text.margin;
        margin.x = centred ? total * 0.5f : 0f;
        margin.z = centred ? total * 0.5f : total;
        text.margin = margin;
    }
}
