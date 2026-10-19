using System.Collections.Generic;
using UnityEngine;

// Original enhancement-material icon only. Companions use PetArtwork, never generated substitute characters.
public static class PetPixelArt
{
    const int Size = 48;
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static Color32 C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
    static readonly Color32 Outline = C("263F43"), Cream = C("FFF1CE"), Mint = C("77EBD0"), Gold = C("F4C85F");
    sealed class Pixels
    {
        public readonly Color32[] data = new Color32[Size * Size];
        public void Rect(int x, int y, int w, int h, Color32 c)
        { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) if (i >= 0 && i < Size && j >= 0 && j < Size) data[j * Size + i] = c; }
        public void Oval(int x, int y, int rx, int ry, Color32 c)
        { for (int j = -ry; j <= ry; j++) for (int i = -rx; i <= rx; i++) if ((float)i * i / (rx * rx) + (float)j * j / (ry * ry) <= 1) Rect(x + i, y + j, 1, 1, c); }
        public void Gem(int x, int y, int radius, Color32 c)
        { for (int j = -radius; j <= radius; j++) Rect(x - radius + Mathf.Abs(j), y + j, (radius - Mathf.Abs(j)) * 2 + 1, 1, c); }
        public void Star(int x, int y, Color32 c) { Rect(x - 2, y, 5, 1, c); Rect(x, y - 2, 1, 5, c); }
        public Sprite Finish(string name)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(data); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(.5f, 0), Size);
            sprite.name = name; cache[name] = sprite; return sprite;
        }
    }
    public static Sprite MaterialIcon
    {
        get
        {
            const string key = "sparkle-paw-crystal";
            if (cache.TryGetValue(key, out var sprite)) return sprite;
            var p = new Pixels();
            p.Gem(24, 23, 19, Outline); p.Gem(24, 24, 16, C("319D9C"));
            p.Gem(23, 25, 13, Mint); p.Gem(20, 28, 8, C("B9FFEB"));
            p.Oval(25, 20, 5, 4, Cream);
            p.Oval(18, 26, 2, 3, Cream); p.Oval(24, 29, 2, 3, Cream); p.Oval(30, 27, 2, 3, Cream);
            p.Star(9, 36, Gold); p.Star(39, 13, Cream); p.Rect(18, 33, 3, 2, Color.white);
            return p.Finish(key);
        }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        foreach (var sprite in cache.Values) if (sprite != null) { Object.Destroy(sprite.texture); Object.Destroy(sprite); }
        cache.Clear();
    }
}
