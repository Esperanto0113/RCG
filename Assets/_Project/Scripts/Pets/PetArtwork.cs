using System.Collections.Generic;
using UnityEngine;

// Use the approved concept sheet directly. Sprite rects exclude labels and grid borders;
// the original artwork is preserved, without recoloring or regenerating the characters.
public static class PetArtwork
{
    static Texture2D sheet;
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
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        foreach (var sprite in cache.Values) if (sprite != null) Object.Destroy(sprite);
        cache.Clear(); sheet = null;
    }
}
