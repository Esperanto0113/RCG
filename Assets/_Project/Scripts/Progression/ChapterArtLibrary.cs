using UnityEngine;

// Stable content keys shared by the generation manifest, spawner and editor validation.
public static class ChapterArtLibrary
{
    public static string MonsterKey(int chapter, EncounterMode mode, int index, bool last)
    {
        string role = !last ? "normal" + index % 3 :
            mode == EncounterMode.Normal ? "elite" : mode == EncounterMode.ChapterBoss ? "boss" : "promotion";
        return $"ChapterArt/Monsters/ch{chapter:00}-{role}";
    }

    public static string BackgroundKey(int chapter, EncounterMode mode)
    {
        string role = mode == EncounterMode.Normal ? "normal" : mode == EncounterMode.ChapterBoss ? "boss" : "promotion";
        return $"ChapterArt/Backgrounds/ch{chapter:00}-{role}";
    }

    [System.Serializable] sealed class Layout { public Floor[] backgrounds; }
    [System.Serializable] sealed class Floor { public string key; public float groundFromBottom = .30f; }
    static Layout layout;
    public static float GroundFromBottom(int chapter, EncounterMode mode)
    {
        if (layout == null)
        {
            var source = Resources.Load<TextAsset>("ChapterArt/layout");
            layout = source != null ? JsonUtility.FromJson<Layout>(source.text) : new Layout();
        }
        string key = BackgroundKey(chapter, mode).Substring("ChapterArt/Backgrounds/".Length);
        if (layout.backgrounds != null)
            foreach (var entry in layout.backgrounds)
                if (entry.key == key) return Mathf.Clamp(entry.groundFromBottom, .05f, .60f);
        return .30f;
    }

    public static Sprite Monster(int chapter, EncounterMode mode, int index, bool last) =>
        Resources.Load<Sprite>(MonsterKey(chapter, mode, index, last));

    public static Texture2D Background(int chapter, EncounterMode mode) =>
        Resources.Load<Texture2D>(BackgroundKey(chapter, mode));
}
