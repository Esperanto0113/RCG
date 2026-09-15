using UnityEngine;
using UnityEngine.UI;

// Resolution-independent circles; progress belongs to the player, not the graphic.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SkillTreeCircle : MaskableGraphic
{
    bool filled;
    float thickness = 3;
    public void SetStyle(bool fill, bool selected)
    {
        float next = selected ? 6 : 3;
        if (filled == fill && thickness == next) return;
        filled = fill; thickness = next; SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect rect = GetPixelAdjustedRect();
        Vector2 center = rect.center;
        float radius = Mathf.Min(rect.width, rect.height) * .5f;
        float inner = filled ? 0 : Mathf.Max(0, radius - thickness);
        const int segments = 64;
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2 / segments, b = (i + 1) * Mathf.PI * 2 / segments;
            Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), q = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
            int v = vh.currentVertCount;
            vh.AddVert(center + p * radius, color, Vector2.zero);
            vh.AddVert(center + q * radius, color, Vector2.zero);
            vh.AddVert(center + q * inner, color, Vector2.zero);
            vh.AddVert(center + p * inner, color, Vector2.zero);
            vh.AddTriangle(v, v + 1, v + 2); vh.AddTriangle(v, v + 2, v + 3);
        }
    }
}
