using System;
using System.Collections.Generic;
using UnityEngine;

// Authored poses only: one atlas per rarity, one row per species. No mesh deformation.
public static class PetSpriteAnimation
{
    public const int TotalFrames = 20;
    public static int FrameCount(PetMotionState state) => state == PetMotionState.Idle ? 4 : 8;
    public static int FrameOffset(PetMotionState state) => state == PetMotionState.Idle ? 0 : state == PetMotionState.Walk ? 4 : 12;
    [Serializable] sealed class Pose
    {
        public int x, y, width, height, bodyHeight;
        public float pivotX, pivotY;
        public float pixelScale = 1;
    }
    [Serializable] sealed class Entry
    {
        public string id;
        public int atlasWidth, atlasHeight;
        public Pose[] poses;
    }
    [Serializable] sealed class Layout { public Entry[] pets; }
    static readonly Dictionary<string, Sprite[]> frames = new Dictionary<string, Sprite[]>();
    static Dictionary<string, Entry> layouts;

    public static Sprite[] Get(PetDefinition pet)
    {
        if (pet == null) return null;
        if (frames.TryGetValue(pet.Id, out var cached)) return cached;
        var atlas = Resources.Load<Texture2D>("Pets/Animation/tier-" + pet.Tier);
        var result = CreateFrames(pet, atlas);
        if (result != null) frames.Add(pet.Id, result);
        return result;
    }
    static Sprite[] CreateFrames(PetDefinition pet, Texture2D atlas)
    {
        if (layouts == null)
        {
            var source = Resources.Load<TextAsset>("Pets/Animation/layout");
            if (source == null) { Debug.LogError("Missing pet sprite layout"); return null; }
            layouts = new Dictionary<string, Entry>();
            foreach (var entry in JsonUtility.FromJson<Layout>(source.text).pets) layouts.Add(entry.id, entry);
        }
        if (!layouts.TryGetValue(pet.Id, out var layout) || layout.poses.Length != TotalFrames)
        { Debug.LogError("Missing pet poses: " + pet.Id); return null; }
        if (atlas == null)
        { Debug.LogError("Missing pet animation atlas: " + pet.Id); return null; }
        // Platform import limits can resize an atlas. Layout coordinates describe the source
        // PNG, so map them to the loaded texture instead of hiding the equipped companion.
        float sx = atlas.width / (float)layout.atlasWidth;
        float sy = atlas.height / (float)layout.atlasHeight;
        // Match the catalogue size. Separately authored movement poses share one fixed
        // pixel-density correction; the shorter run posture keeps its actual height.
        float idleHeight = 0;
        for (int i = 0; i < 4; i++) idleHeight += layout.poses[i].bodyHeight / 4f;
        var portrait = PetArtwork.GetWorld(pet);
        float worldHeight = portrait != null ? portrait.rect.height / portrait.pixelsPerUnit : .9f;
        float ppu = idleHeight / worldHeight * sy;
        var result = new Sprite[TotalFrames];
        for (int frame = 0; frame < result.Length; frame++)
        {
            var p = layout.poses[frame];
            float x0 = Mathf.Round(p.x * sx), y0 = Mathf.Round(p.y * sy);
            float x1 = Mathf.Round((p.x + p.width) * sx), y1 = Mathf.Round((p.y + p.height) * sy);
            result[frame] = Sprite.Create(atlas, new Rect(x0, y0, x1 - x0, y1 - y0),
                new Vector2(p.pivotX, p.pivotY), ppu * (p.pixelScale > 0 ? p.pixelScale : 1), 0, SpriteMeshType.FullRect);
            var state = frame < 4 ? PetMotionState.Idle : frame < 12 ? PetMotionState.Walk : PetMotionState.Run;
            result[frame].name = pet.Id + "_" + state + "_" + (frame - FrameOffset(state));
        }
        return result;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear()
    {
        foreach (var sequence in frames.Values) foreach (var sprite in sequence)
            if (sprite != null) UnityEngine.Object.Destroy(sprite);
        frames.Clear(); layouts = null;
    }
}
