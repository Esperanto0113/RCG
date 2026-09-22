using System;
using System.Collections.Generic;
using UnityEngine;

// Atlas pixels remain unchanged; authored rectangles and pivots select the frames.
public sealed class ChapterFrameAnimation
{
    [Serializable] sealed class Data
    {
        public float referenceHeight;
        public Frame[] frames;
        public Clip idle, attack, hit, death;
    }
    [Serializable] sealed class Frame
    {
        public int x, y, width, height;
        public float pivotX, pivotY;
        public int[] meshQuads;
    }
    [Serializable] sealed class Clip
    {
        public float duration;
        public int[] frames;
        public float[] starts;
    }
    static readonly Dictionary<string, ChapterFrameAnimation> Cache = new Dictionary<string, ChapterFrameAnimation>();
    readonly Data data;
    readonly Sprite[] sprites;
    readonly Texture2D texture;
    public float ReferenceHeight => data.referenceHeight / 128f;
    public int FrameCount => sprites.Length;

    ChapterFrameAnimation(Texture2D texture, Data source, string key)
    {
        this.texture = texture;
        data = source;
        sprites = new Sprite[data.frames.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            var frame = data.frames[i];
            sprites[i] = Sprite.Create(texture, new Rect(frame.x, frame.y, frame.width, frame.height),
                new Vector2(frame.pivotX, frame.pivotY), 128, 0, SpriteMeshType.FullRect);
            sprites[i].name = key + "_frame_" + i;
            if (Application.isPlaying && frame.meshQuads != null && frame.meshQuads.Length > 0)
            {
                var quads = frame.meshQuads;
                if (quads.Length % 4 != 0 || quads.Length > 60000)
                    throw new InvalidOperationException("Invalid frame geometry: " + key);
                var vertices = new Vector2[quads.Length];
                var triangles = new ushort[quads.Length / 4 * 6];
                for (int q = 0; q < quads.Length; q += 4)
                {
                    float x = quads[q];
                    float y = quads[q + 1];
                    float w = quads[q + 2], h = quads[q + 3];
                    vertices[q] = new Vector2(x, y);
                    vertices[q + 1] = new Vector2(x + w, y);
                    vertices[q + 2] = new Vector2(x + w, y + h);
                    vertices[q + 3] = new Vector2(x, y + h);
                    int t = q / 4 * 6;
                    triangles[t] = (ushort)q; triangles[t + 1] = (ushort)(q + 2); triangles[t + 2] = (ushort)(q + 1);
                    triangles[t + 3] = (ushort)q; triangles[t + 4] = (ushort)(q + 3); triangles[t + 5] = (ushort)(q + 2);
                }
                sprites[i].OverrideGeometry(vertices, triangles);
                if (sprites[i].vertices.Length != vertices.Length || sprites[i].triangles.Length != triangles.Length)
                    throw new InvalidOperationException("Frame geometry override failed: " + key + " frame " + i);
            }
        }
    }

    // A chapter transition has already removed or disabled the previous encounter.
    // Keep only the current chapter's atlas textures instead of retaining all 91 in memory.
    public static void RetainChapter(int chapter)
    {
        string prefix = $"ch{chapter:00}-";
        var stale = new List<string>();
        foreach (var entry in Cache)
            if (!entry.Key.StartsWith(prefix, StringComparison.Ordinal)) stale.Add(entry.Key);
        foreach (string key in stale)
        {
            var animation = Cache[key];
            foreach (var sprite in animation.sprites)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(sprite);
                else UnityEngine.Object.DestroyImmediate(sprite);
            }
            Resources.UnloadAsset(animation.texture);
            Cache.Remove(key);
        }
    }

    public static ChapterFrameAnimation Load(string key)
    {
        if (Cache.TryGetValue(key, out var cached)) return cached;
        string path = "ChapterArt/Animations/" + key;
        var manifest = Resources.Load<TextAsset>(path);
        if (manifest == null) return null;
        var texture = Resources.Load<Texture2D>(path + "_sheet");
        var source = JsonUtility.FromJson<Data>(manifest.text);
        if (texture == null || source == null || source.frames == null || source.referenceHeight <= 0)
            throw new InvalidOperationException("Invalid original frame atlas: " + key);
        foreach (var frame in source.frames)
            if (frame.width <= 0 || frame.height <= 0 || frame.x < 0 || frame.y < 0 ||
                frame.x + frame.width > texture.width || frame.y + frame.height > texture.height)
                throw new InvalidOperationException("Frame outside atlas: " + key);
        foreach (var clip in new[] { source.idle, source.attack, source.hit, source.death })
        {
            if (clip == null || clip.duration <= 0 || clip.frames == null || clip.starts == null ||
                clip.frames.Length == 0 || clip.frames.Length != clip.starts.Length)
                throw new InvalidOperationException("Invalid original animation clip: " + key);
            for (int i = 0; i < clip.frames.Length; i++)
                if (clip.frames[i] < 0 || clip.frames[i] >= source.frames.Length || clip.starts[i] < 0 ||
                    clip.starts[i] >= clip.duration || (i > 0 && clip.starts[i] <= clip.starts[i - 1]))
                    throw new InvalidOperationException("Invalid original animation timing: " + key);
        }
        if (Mathf.Abs(source.attack.duration - .68f) > .0001f || Mathf.Abs(source.hit.duration - .12f) > .0001f || Mathf.Abs(source.death.duration - .24f) > .0001f)
            throw new InvalidOperationException("Animation timing disagrees with combat: " + key);
        var result = new ChapterFrameAnimation(texture, source, key);
        Cache.Add(key, result);
        return result;
    }

    public bool Owns(Sprite sprite) => Array.IndexOf(sprites, sprite) >= 0;
    public Sprite Sample(float idleTime, float attackTime, float hitRemaining, bool dying, float deathTime)
    {
        Clip clip = dying ? data.death : hitRemaining > 0 ? data.hit : attackTime >= 0 ? data.attack : data.idle;
        float time = dying ? deathTime : hitRemaining > 0 ? data.hit.duration - hitRemaining : attackTime >= 0 ? attackTime : idleTime % clip.duration;
        int index = 0;
        while (index + 1 < clip.starts.Length && time >= clip.starts[index + 1]) index++;
        return sprites[clip.frames[index]];
    }
}
