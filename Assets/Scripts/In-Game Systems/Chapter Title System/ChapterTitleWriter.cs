using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

// Writes the chapter title in from left to right, one line after another, by sweeping a soft edge
// across each line's vertex alpha. The edge is reapplied whenever TMP rebuilds a line's mesh.
public sealed class ChapterTitleWriter : MonoBehaviour
{
    [SerializeField] private TMP_Text[] lines;
    [Tooltip("How far the writing edge moves per second, in multiples of the line's font size.")]
    [SerializeField] private float writeSpeed = 6f;
    [Tooltip("Width of the fading edge, in multiples of the line's font size.")]
    [SerializeField] private float edgeSoftness = 1.5f;
    [SerializeField] private float linePause = 0.2f;

    private float[] edges;
    private Action<TMP_TextInfo>[] edgeAppliers;

    private void Awake()
    {
        edges = new float[lines.Length];
        edgeAppliers = new Action<TMP_TextInfo>[lines.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            int line = i;
            edges[line] = float.PositiveInfinity;
            edgeAppliers[line] = info => ApplyEdge(line, info);
            lines[line].OnPreRenderText += edgeAppliers[line];
        }
    }

    private void OnDestroy()
    {
        for (int i = 0; i < lines.Length; i++)
            lines[i].OnPreRenderText -= edgeAppliers[i];
    }

    // Hides every line and returns a sequence that writes them in order. Call with the title active
    // and its text already set.
    public Sequence Write()
    {
        var sequence = DOTween.Sequence();
        for (int i = 0; i < lines.Length; i++)
        {
            int line = i;
            var text = lines[line];
            text.ForceMeshUpdate();

            float start = float.MaxValue;
            float end = float.MinValue;
            var info = text.textInfo;
            for (int c = 0; c < info.characterCount; c++)
            {
                if (!info.characterInfo[c].isVisible) continue;
                start = Mathf.Min(start, info.characterInfo[c].vertex_BL.position.x);
                end = Mathf.Max(end, info.characterInfo[c].vertex_TR.position.x);
            }
            end += edgeSoftness * text.fontSize;
            SetEdge(line, start);

            if (line > 0) sequence.AppendInterval(linePause);
            sequence.AppendCallback(() => UISoundPlayer.Play(UISound.PencilLong));
            sequence.Append(DOTween.To(() => edges[line], x => SetEdge(line, x), end,
                (end - start) / (writeSpeed * text.fontSize)).SetEase(Ease.Linear));
        }
        return sequence;
    }

    private void SetEdge(int line, float x)
    {
        edges[line] = x;
        ApplyEdge(line, lines[line].textInfo);
        lines[line].UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
    }

    // Vertices left of the edge are written; alpha ramps from the line's own color to zero across the soft edge.
    private void ApplyEdge(int line, TMP_TextInfo info)
    {
        float softness = edgeSoftness * lines[line].fontSize;
        for (int c = 0; c < info.characterCount; c++)
        {
            var character = info.characterInfo[c];
            if (!character.isVisible) continue;

            var mesh = info.meshInfo[character.materialReferenceIndex];
            for (int v = character.vertexIndex; v < character.vertexIndex + 4; v++)
            {
                float written = Mathf.Clamp01((edges[line] - mesh.vertices[v].x) / softness);
                mesh.colors32[v].a = (byte)(character.color.a * written);
            }
        }
    }
}
