using UnityEngine;
using UnityEngine.UI;

// Stepped pixel nodes; progress belongs to the player, not the graphic.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SkillTreeCircle : MaskableGraphic
{
    bool filled;
    bool selected;
    float thickness = 3;
    public void SetStyle(bool fill, bool selected)
    {
        float next = selected ? 6 : 3;
        if (filled == fill && thickness == next && this.selected == selected) return;
        filled = fill; this.selected = selected; thickness = next; SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect rect = GetPixelAdjustedRect();
        // Square stepped frames match the workshop controls; icon artwork is supplied separately.
        const int cells = 16;
        float cell = Mathf.Min(rect.width, rect.height) / cells;
        int border = thickness > 3 ? 2 : 1;
        for (int y = 0; y < cells; y++)
        for (int x = 0; x < cells; x++)
        {
            int cut = y == 0 || y == 15 ? 1 : 0;
            if (x < cut || x >= cells - cut) continue;
            if (!filled && y >= border && y < cells - border && x >= Mathf.Max(cut + border, border) && x < cells - Mathf.Max(cut + border, border)) continue;
            Vector2 p = rect.min + new Vector2(x * cell, y * cell);
            bool edge = y < border || y >= cells - border || x < cut + border || x >= cells - cut - border;
            Color pixel = selected && edge ? PixelWorkshopTheme.Orange : color;
            int v = vh.currentVertCount;
            vh.AddVert(p, pixel, Vector2.zero); vh.AddVert(p + new Vector2(cell, 0), pixel, Vector2.zero);
            vh.AddVert(p + new Vector2(cell, cell), pixel, Vector2.zero); vh.AddVert(p + new Vector2(0, cell), pixel, Vector2.zero);
            vh.AddTriangle(v, v + 1, v + 2); vh.AddTriangle(v, v + 2, v + 3);
        }
    }
}
