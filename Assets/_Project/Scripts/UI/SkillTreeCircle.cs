using UnityEngine;
using UnityEngine.UI;

// Stepped pixel nodes; progress belongs to the player, not the graphic.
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
        // A 16-cell stepped silhouette shares the same grid as the hand-authored icons.
        const int cells = 16;
        float cell = Mathf.Min(rect.width, rect.height) / cells;
        int border = thickness > 3 ? 2 : 1;
        for (int y = 0; y < cells; y++)
        for (int x = 0; x < cells; x++)
        {
            int cut = y == 0 || y == 15 ? 3 : y == 1 || y == 14 ? 1 : 0;
            if (x < cut || x >= cells - cut) continue;
            if (!filled && y >= border && y < cells - border && x >= Mathf.Max(cut + border, border) && x < cells - Mathf.Max(cut + border, border)) continue;
            Vector2 p = rect.min + new Vector2(x * cell, y * cell);
            int v = vh.currentVertCount;
            vh.AddVert(p, color, Vector2.zero); vh.AddVert(p + new Vector2(cell, 0), color, Vector2.zero);
            vh.AddVert(p + new Vector2(cell, cell), color, Vector2.zero); vh.AddVert(p + new Vector2(0, cell), color, Vector2.zero);
            vh.AddTriangle(v, v + 1, v + 2); vh.AddTriangle(v, v + 2, v + 3);
        }
    }
}
