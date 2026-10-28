using System.Collections.Generic;
using UnityEngine;

// Use the approved concept sheet directly. Sprite rects exclude labels and grid borders;
// the original artwork is preserved, without recoloring or regenerating the characters.
public static class PetArtwork
{
    static Texture2D sheet;
    static readonly Dictionary<string, Sprite> worldCache = new Dictionary<string, Sprite>();
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static readonly float[] columns = { 105, 244, 384, 526, 669, 816, 966, 1121, 1274, 1434, 1610 };
    static readonly float[] top = { 151, 303, 460, 614, 783 };
    static readonly float[] bottom = { 295, 452, 606, 775, 940 };
    public static Sprite Get(PetDefinition pet)
    {
        if (pet == null) return null;
        if (cache.TryGetValue(pet.Id, out var sprite) && sprite != null) return sprite;
        if (sheet == null) sheet = Resources.Load<Texture2D>("Pets/Cleaning/evolution-sheet");
        if (sheet == null) return null;
        int row = (int)pet.Family;
        float sx = sheet.width / 1620f, sy = sheet.height / 971f;
        float left = columns[pet.Tier] + 4;
        float width = columns[pet.Tier + 1] - columns[pet.Tier] - 8;
        var rect = new Rect(left * sx, (971 - bottom[row]) * sy, width * sx, (bottom[row] - top[row]) * sy);
        sprite = Sprite.Create(sheet, rect, new Vector2(.5f, .5f), 128, 0, SpriteMeshType.FullRect);
        sprite.name = pet.Id; cache[pet.Id] = sprite; return sprite;
    }
    // Display the very same catalogue pixels in the world. Only edge-connected green background
    // is masked, so enclosed dark green details on shells/equipment are retained.
    public static Sprite GetWorld(PetDefinition pet)
    {
        if (pet == null) return null;
        if (worldCache.TryGetValue(pet.Id, out var cached) && cached != null) return cached;
        var portrait = Get(pet);
        if (portrait == null) return null;
        Rect r = portrait.rect;
        int x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y);
        int width = Mathf.FloorToInt(r.width), height = Mathf.FloorToInt(r.height);
        var pixels = sheet.GetPixels(x0, y0, width, height);
        var visited = new bool[pixels.Length];
        var queue = new Queue<int>();
        System.Action<int> enqueue = index =>
        {
            if (visited[index]) return;
            Color c = pixels[index];
            // The source backdrop is dark forest green. Do not key orange/brown outlines.
            bool backdrop = c.r < .16f && c.g < .29f && c.b < .23f &&
                c.g > c.r + .012f && c.g >= c.b;
            if (!backdrop && c.a > .01f) return;
            visited[index] = true; queue.Enqueue(index);
        };
        for (int x = 0; x < width; x++) { enqueue(x); enqueue((height - 1) * width + x); }
        for (int y = 0; y < height; y++) { enqueue(y * width); enqueue(y * width + width - 1); }
        while (queue.Count > 0)
        {
            int i = queue.Dequeue(), x = i % width, y = i / width;
            pixels[i].a = 0;
            if (x > 0) enqueue(i - 1); if (x + 1 < width) enqueue(i + 1);
            if (y > 0) enqueue(i - width); if (y + 1 < height) enqueue(i + width);
        }
        int minX = width, minY = height, maxX = 0, maxY = 0;
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
        {
            if (pixels[y * width + x].a <= .01f) continue;
            minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
            minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
        }
        if (minX > maxX || minY > maxY) return null;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { name = pet.Id + "_catalogue_world", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels(pixels); texture.Apply(false, false);
        // Crop to visible pixels so the bottom pivot is the same floor for every species/tier.
        var rect = new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
        var sprite = Sprite.Create(texture, rect, new Vector2(.5f, 0), 128f * sheet.height / 971f, 0, SpriteMeshType.FullRect);
        sprite.name = pet.Id + "_world"; worldCache[pet.Id] = sprite;
        return sprite;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        foreach (var sprite in cache.Values) if (sprite != null) Object.Destroy(sprite);
        cache.Clear(); sheet = null;
        foreach (var sprite in worldCache.Values) if (sprite != null) { Object.Destroy(sprite.texture); Object.Destroy(sprite); }
        worldCache.Clear();
    }
}
