using System;
using UnityEngine;

// All movement is drawn into the atlas frames. The visual root and collider stay fixed.
[DisallowMultipleComponent]
public sealed class EnemySpriteAnimator : MonoBehaviour
{
    public enum MonsterKind { Dust, Elite, Boss }
    public const float AttackImpactTime = 0.24f;
    const float AttackDuration = 0.68f;
    const float DeathDuration = 1.05f;
    const float GroundY = -0.5f;
    static readonly string[] Paths = { "dust", "grime", "boss" };
    static readonly float[] Heights = { 0.92f, 1.84f, 2.76f };
    static readonly Sprite[][] CachedFrames = new Sprite[3][];
    static readonly AtlasData[] CachedData = new AtlasData[3];

    [Serializable] sealed class AtlasData
    {
        public float referenceHeight;
        public FrameData[] frames;
        public ClipData idle, attack, death;
    }
    [Serializable] sealed class ClipData
    {
        public float duration;
        public int[] frames;
        public float[] starts;
    }
    [Serializable] sealed class FrameData { public int x, y, width, height; public float pivotX; public float tintR = 1f, tintG = 1f, tintB = 1f; }

    SpriteRenderer body;
    Sprite[] frames;
    AtlasData atlas;
    MonsterKind kind;
    float clock;
    float attackTime = -1f;
    float hitTime;
    float deathTime;
    bool dying;
    public bool DeathComplete => dying && (deathTime >= DeathDuration || body == null || body.sprite == null);
    public MonsterKind Kind => kind;

    void Awake()
    {
        var visual = new GameObject("EnemyVisual");
        visual.transform.SetParent(transform, false);
        body = visual.AddComponent<SpriteRenderer>();
        body.sortingOrder = 9;
        // Sorting follows the planted root, not changing attack-frame bounds.
        body.spriteSortPoint = SpriteSortPoint.Pivot;
        foreach (MeshRenderer legacy in GetComponentsInChildren<MeshRenderer>()) legacy.enabled = false;
        clock = UnityEngine.Random.value * 1.8f;
        Configure(MonsterKind.Dust);
    }

    public void Configure(MonsterKind monsterKind)
    {
        kind = monsterKind;
        if (body == null) return;
        int index = (int)kind;
        if (CachedFrames[index] == null)
        {
            string path = "Characters/Monsters/Animation/" + Paths[index];
            var texture = Resources.Load<Texture2D>(path + "_sheet");
            var manifest = Resources.Load<TextAsset>(path);
            if (texture == null || manifest == null)
            {
                Debug.LogError("Missing monster animation atlas: " + path, this);
                body.sprite = null;
                return;
            }
            var data = JsonUtility.FromJson<AtlasData>(manifest.text);
            if (data.frames == null || data.frames.Length < 36 || data.referenceHeight <= 0f ||
                !ValidClip(data.idle, data.frames.Length) || !ValidClip(data.attack, data.frames.Length) ||
                !ValidClip(data.death, data.frames.Length) ||
                Mathf.Abs(data.attack.duration - AttackDuration) > 0.0001f ||
                Mathf.Abs(data.death.duration - DeathDuration) > 0.0001f)
            {
                Debug.LogError("Invalid monster animation manifest: " + path, this);
                body.sprite = null;
                return;
            }
            var sprites = new Sprite[data.frames.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                FrameData frame = data.frames[i];
                // Rects are trimmed mechanically; the pivot is the authored foot anchor.
                sprites[i] = Sprite.Create(texture, new Rect(frame.x, frame.y, frame.width, frame.height),
                    new Vector2(frame.pivotX, 0f), 128f, 0, SpriteMeshType.FullRect);
                sprites[i].name = Paths[index] + "_" + (i < 12 ? "idle" : i < 24 ? "attack" : "death") + "_" + i % 12;
            }
            CachedFrames[index] = sprites;
            CachedData[index] = data;
        }
        frames = CachedFrames[index];
        atlas = CachedData[index];
        dying = false;
        deathTime = hitTime = 0f;
        attackTime = -1f;
        body.sprite = frames[0];
        float scale = Heights[index] * 128f / atlas.referenceHeight;
        body.transform.localScale = new Vector3(scale, scale, 1f);
        body.transform.localPosition = new Vector3(0f, GroundY, -0.02f);
        body.transform.localRotation = Quaternion.identity;
        body.color = Color.white;
    }

    public void PlayAttack(Vector3 target)
    {
        if (dying || frames == null) return;
        body.flipX = target.x > transform.position.x;
        attackTime = 0f;
        RenderFrame();
    }

    public void CancelAttack()
    {
        attackTime = -1f;
        clock = 0f;
        if (!dying) RenderFrame();
    }

    public void PlayHit() { if (!dying) { hitTime = 0.12f; RenderFrame(); } }

    public void PlayDeath()
    {
        if (dying) return;
        dying = true;
        deathTime = 0f;
        attackTime = -1f;
        hitTime = 0f;
        RenderFrame();
    }

    void Update()
    {
        Advance(Time.deltaTime);
    }

    // Kept separate from Update so editor validation can sample exact combat boundaries.
    void Advance(float dt)
    {
        clock += dt;
        if (dying) deathTime += dt;
        else
        {
            if (attackTime >= 0f)
            {
                attackTime += dt;
                if (attackTime >= AttackDuration) { attackTime = -1f; clock = 0f; }
            }
            hitTime = Mathf.Max(0f, hitTime - dt);
        }
        RenderFrame();
    }

    void RenderFrame()
    {
        if (body == null || frames == null) return;
        ClipData clip = dying ? atlas.death : attackTime >= 0f ? atlas.attack : atlas.idle;
        float time = dying ? deathTime : attackTime >= 0f ? attackTime : clock % clip.duration;
        int index = clip.frames[Sample(time, clip.starts)];
        body.sprite = frames[index];
        FrameData frame = atlas.frames[index];
        // Hold the fully collapsed remains before fading them out.
        float alpha = dying ? 1f - Mathf.Clamp01((deathTime - 0.9f) / 0.15f) : 1f;
        // A single gentle warm pulse replaces repeated transparency strobes.
        float hit = Mathf.SmoothStep(0f, 1f, hitTime / 0.12f);
        Color tint = new Color(frame.tintR, frame.tintG, frame.tintB, 1f);
        if (QualitySettings.activeColorSpace == ColorSpace.Gamma) tint = tint.gamma;
        body.color = new Color(tint.r, tint.g * (1f - 0.10f * hit),
            tint.b * (1f - 0.16f * hit), alpha);
    }

    static bool ValidClip(ClipData clip, int count)
    {
        if (clip == null || clip.duration <= 0f || clip.frames == null || clip.starts == null ||
            clip.frames.Length == 0 || clip.frames.Length != clip.starts.Length || clip.starts[0] != 0f)
            return false;
        for (int i = 0; i < clip.frames.Length; i++)
            if (clip.frames[i] < 0 || clip.frames[i] >= count ||
                float.IsNaN(clip.starts[i]) || clip.starts[i] >= clip.duration ||
                (i > 0 && clip.starts[i] <= clip.starts[i - 1])) return false;
        return true;
    }

    static int Sample(float time, float[] starts)
    {
        for (int i = starts.Length - 1; i > 0; i--) if (time >= starts[i]) return i;
        return 0;
    }
}
