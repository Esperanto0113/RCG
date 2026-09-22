using UnityEngine;

// Code-authored pixel scenery. No external art dependency; map families have distinct silhouettes.
public static class ChapterBackdrop
{
    public static Texture2D Create(int chapter, int district, EncounterMode mode)
    {
        const int w = 480, h = 120;
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
        { name = $"Chapter_{chapter}_{district}_{mode}", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        Color accent = ChapterCatalog.Tint(chapter);
        Color sky = Color.Lerp(new Color(.08f, .10f, .17f), accent, .22f);
        Color stone = Color.Lerp(new Color(.15f, .16f, .20f), accent, .28f);
        Color light = Color.Lerp(accent, Color.white, .25f);
        var pixels = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            pixels[y * w + x] = Color.Lerp(stone, sky, y / (float)h);
        void Box(int x, int y, int width, int height, Color c)
        {
            for (int yy = Mathf.Max(0, y); yy < Mathf.Min(h, y + height); yy++)
            for (int xx = Mathf.Max(0, x); xx < Mathf.Min(w, x + width); xx++) pixels[yy * w + xx] = c;
        }
        void Pillar(int x, int height)
        {
            Box(x, 14, 12, height, stone * .7f); Box(x + 2, 14, 3, height, stone * 1.4f);
            Box(x - 3, 14 + height, 18, 4, light * .65f);
        }
        Box(0, 0, w, 17, stone * .7f); Box(0, 16, w, 2, light * .6f);
        for (int x = 0; x < w; x += 16) Box(x, 2 + x % 3, 1, 12, sky);
        for (int x = 12; x < w; x += 60)
        {
            int tall = 38 + ((x / 60 + district) % 3) * 12;
            if (chapter <= 1) // homes, shutters, bins
            {
                Box(x, 18, 46, tall, stone); Box(x + 5, 30, 12, 17, light * .65f);
                Box(x + 26, 20, 14, 28, sky); Box(x - 2, 18 + tall, 50, 4, stone * .6f);
                Box(x + 42, 18, 10, 13, accent * .45f);
            }
            else if (chapter <= 6 || chapter == 8) // pipes, factory shafts, industrial bays
            {
                Pillar(x, tall + 15); Box(x, 72, 60, 7, stone * 1.4f);
                Box(x + 20, 20, 27, tall, stone * .65f); Box(x + 24, 25, 19, 4, light * .5f);
                for (int yy = 35; yy < tall + 15; yy += 8) Box(x + 24, yy, 19, 2, sky);
            }
            else if (chapter == 9 || chapter == 10) // branching world-tree / dragon mountain teeth
            {
                for (int yy = 18; yy < 18 + tall; yy++)
                    Box(x + (yy - 18) / 3, yy, Mathf.Max(4, 35 - (yy - 18) / 2), 1, stone * .65f);
                if (chapter == 9) { Box(x - 5, tall, 43, 17, accent * .35f); Box(x + 8, tall + 14, 25, 12, accent * .45f); }
                else Box(x + 23, tall + 2, 4, 7, light * .6f);
            }
            else if (chapter >= 14) // floating fragments and dimensional seams
            {
                Box(x, tall, 28, 5, stone * 1.4f); Box(x + 5, tall - 8, 16, 8, stone);
                for (int yy = 30; yy < 100; yy += 4) Box(x + 40 + (yy / 4 % 3), yy, 2, 5, light * .75f);
                Box(x + 17, 103, 2, 2, light);
            }
            else // royal halls, demon citadels, celestial sanctuaries
            {
                Pillar(x, 75); Box(x + 10, 86, 50, 6, stone);
                Box(x + 25, 45, 17, 34, accent * .5f); Box(x + 32, 45, 3, 34, light * .75f);
                if (chapter == 11 || chapter == 13) Box(x + 27, 18, 13, 8, new Color(.7f, .25f, .22f));
            }
        }
        // Trial arenas and chapter-boss arenas use different central architecture.
        if (mode != EncounterMode.Normal)
        {
            Box(180, 18, 120, 6, light * .55f);
            Pillar(177, 87); Pillar(290, 87);
            if (mode == EncounterMode.Promotion)
            {
                Box(205, 54, 70, 4, light); Box(238, 35, 4, 56, light);
                Box(220, 43, 40, 3, light * .8f); Box(220, 68, 40, 3, light * .8f);
            }
            else { Box(212, 24, 56, 12, stone * .45f); Box(228, 36, 24, 7, accent * .5f); }
        }
        texture.SetPixels(pixels); texture.Apply(false, true);
        return texture;
    }
}
