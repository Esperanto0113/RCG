using System;
using UnityEngine;

// Chapter originals use authored frames; legacy atlases remain a fallback. Death never moves the collider.
[DisallowMultipleComponent]
public sealed class EnemySpriteAnimator : MonoBehaviour
{
    public enum MonsterKind { Dust, Elite, Boss }
    public const float AttackImpactTime = 0.24f;
    const float AttackDuration = 0.68f;
    const float HitDuration = 0.12f;
    const float BlinkDuration = 0.36f;
    const int BlinkCount = 3;
    const float DeathDuration = 0.24f;
    const float BurstTime = 0.03f;
    const float GroundY = -0.5f;
    static readonly string[] Paths = { "dust", "grime", "boss" };
    static readonly float[] Heights = { 0.92f, 1.84f, 2.76f };
    static readonly float[] OriginalHeights = { 0.92f, 1.55f, 2.25f };
    float VisualHeight => originalArtwork != null ? OriginalHeights[(int)kind] : Heights[(int)kind];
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

    Color chapterTint = Color.white;
    public void SetChapterTint(Color tint) { chapterTint = tint; RenderFrame(); }
    Sprite originalArtwork;
    ChapterFrameAnimation frameAnimation;
    public bool HasFrameAnimation => frameAnimation != null;
    public bool OwnsCurrentFrame => frameAnimation != null && frameAnimation.Owns(body.sprite);
    float artworkMinY;
    public bool HasOriginalArtwork => originalArtwork != null;
    public string ArtworkName => originalArtwork != null ? originalArtwork.name : "legacy";

    public void SetOriginalArtwork(Sprite sprite)
    {
        if (sprite == null || body == null) return;
        originalArtwork = sprite;
        chapterTint = Color.white;
        float minY = float.MaxValue, maxY = float.MinValue;
        foreach (Vector2 vertex in sprite.vertices)
        {
            minY = Mathf.Min(minY, vertex.y);
            maxY = Mathf.Max(maxY, vertex.y);
        }
        artworkMinY = minY;
        float scale = OriginalHeights[(int)kind] / Mathf.Max(.01f, maxY - minY);
        restingScale = new Vector3(scale, scale, 1);
        body.sprite = sprite;
        frameAnimation = ChapterFrameAnimation.Load(sprite.name);
        if (frameAnimation != null)
        {
            float frameScale = OriginalHeights[(int)kind] / frameAnimation.ReferenceHeight;
            restingScale = new Vector3(frameScale, frameScale, 1);
        }
        RenderFrame();
    }

    SpriteRenderer body;
    Sprite[] frames;
    AtlasData atlas;
    MonsterKind kind;
    float clock;
    float attackTime = -1f;
    float hitTime;
    float blinkTime;
    float deathTime;
    bool dying;
    Vector3 restingScale;
    BurstFragment[] fragments;
    Sprite[] dropletFrames;
    Texture2D dropletTexture;
    sealed class BurstFragment
    {
        public SpriteRenderer renderer;
        public Vector3 origin, velocity;
        public float size;
    }
    public bool IsAttackPlaying => !dying && attackTime >= 0f;
    public bool IsHitReacting => !dying && hitTime > 0f;
    public bool AttackImpactReached { get; private set; }
    public int AttackSequence { get; private set; }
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
        originalArtwork = null;
        frameAnimation = null;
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
                Mathf.Abs(data.attack.duration - AttackDuration) > 0.0001f)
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
        ClearBurst();
        dying = false;
        deathTime = hitTime = blinkTime = 0f;
        attackTime = -1f;
        body.sprite = frames[0];
        float scale = Heights[index] * 128f / atlas.referenceHeight;
        body.transform.localScale = new Vector3(scale, scale, 1f);
        restingScale = body.transform.localScale;
        body.transform.localPosition = new Vector3(0f, GroundY, -0.02f);
        body.transform.localRotation = Quaternion.identity;
        body.color = Color.white;
    }

    public void PlayAttack(Vector3 target)
    {
        if (dying || hitTime > 0f || attackTime >= 0f || frames == null) return;
        body.flipX = target.x > transform.position.x;
        attackTime = 0f;
        AttackImpactReached = false;
        AttackSequence++;
        RenderFrame();
    }

    public void CancelAttack()
    {
        AttackSequence++;
        AttackImpactReached = false;
        attackTime = -1f;
        clock = 0f;
        if (!dying) RenderFrame();
    }

    // Visual pulses have their own timer so they never extend combat hit-stun.
    public void PlayHit()
    {
        if (dying) return;
        if (hitTime <= 0f) hitTime = HitDuration;
        if (blinkTime <= 0f) blinkTime = BlinkDuration;
        RenderFrame();
    }

    public void PlayDeath()
    {
        if (dying) return;
        dying = true;
        deathTime = 0f;
        attackTime = -1f;
        hitTime = 0f;
        blinkTime = 0f;
        if (frameAnimation == null) CreateBurst();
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
            float attackDelta = Mathf.Max(0f, dt - hitTime);
            if (attackTime >= 0f)
            {
                attackTime += attackDelta;
                if (attackTime >= AttackImpactTime) AttackImpactReached = true;
                if (attackTime >= AttackDuration) { attackTime = -1f; clock = 0f; }
            }
            hitTime = Mathf.Max(0f, hitTime - dt);
            blinkTime = Mathf.Max(0f, blinkTime - dt);
        }
        RenderFrame();
    }

    void RenderFrame()
    {
        if (body == null || frames == null) return;
        if (frameAnimation != null)
        {
            // Damage changes opacity only; never switch to authored recoil frames.
            body.sprite = frameAnimation.Sample(clock, attackTime, 0f, dying, deathTime);
            body.transform.localScale = restingScale;
            body.transform.localPosition = new Vector3(0, GroundY, -.02f);
            body.transform.localRotation = Quaternion.identity;
            body.color = HitBlink(Color.white);
            return;
        }
        if (dying) { RenderBurst(); return; }
        if (originalArtwork != null) { RenderOriginalArtwork(); return; }
        ClipData clip = attackTime >= 0f ? atlas.attack : atlas.idle;
        float time = attackTime >= 0f ? attackTime : clock % clip.duration;
        int index = clip.frames[Sample(time, clip.starts)];
        body.sprite = frames[index];
        FrameData frame = atlas.frames[index];
        Color tint = new Color(frame.tintR, frame.tintG, frame.tintB, 1f);
        if (QualitySettings.activeColorSpace == ColorSpace.Gamma) tint = tint.gamma;
        body.color = HitBlink(chapterTint * tint);
    }

    Color HitBlink(Color color)
    {
        // Three smooth opacity dips: fully visible -> slightly faded -> fully visible.
        // Incoming hits do not rewind an active sequence.
        if (!dying && blinkTime > 0f)
        {
            float progress = 1f - blinkTime / BlinkDuration;
            float pulse = .5f - .5f * Mathf.Cos(progress * BlinkCount * Mathf.PI * 2f);
            color.a *= Mathf.Lerp(1f, .55f, pulse);
        }
        return color;
    }

    void RenderOriginalArtwork()
    {
        body.sprite = originalArtwork;
        // Sprite-pose animation keeps the authored identity in every combat state.
        float pulse = Mathf.Sin(clock * 3.5f) * .018f;
        float strike = 0f, anticipation = 0f;
        if (attackTime >= 0f)
        {
            if (attackTime < AttackImpactTime) anticipation = attackTime / AttackImpactTime;
            else strike = Mathf.Sin(Mathf.Clamp01((attackTime - AttackImpactTime) / (AttackDuration - AttackImpactTime)) * Mathf.PI);
        }
        float sx = 1f + pulse - anticipation * .05f + strike * .09f;
        float sy = 1f - pulse + anticipation * .035f - strike * .05f;
        body.transform.localScale = Vector3.Scale(restingScale, new Vector3(sx, sy, 1));
        float direction = body.flipX ? 1 : -1;
        float lunge = direction * VisualHeight * (.09f * strike - .025f * anticipation);
        body.transform.localPosition = new Vector3(lunge,
            GroundY - artworkMinY * restingScale.y * sy, -.02f);
        body.transform.localRotation = Quaternion.identity;
        body.color = HitBlink(Color.white);
    }

    void CreateBurst()
    {
        if (body == null || body.sprite == null) return;
        CreateDropletSprite();
        const int count = 12;
        fragments = new BurstFragment[count];
        float height = VisualHeight;
        Vector3 center = new Vector3(0, GroundY + height * .46f, -.02f);
        for (int i = 0; i < count; i++)
        {
            var piece = new GameObject("DeathDroplet");
            piece.transform.SetParent(transform, false);
            var renderer = piece.AddComponent<SpriteRenderer>();
            renderer.sprite = dropletFrames[0];
            renderer.sharedMaterial = body.sharedMaterial;
            renderer.sortingLayerID = body.sortingLayerID;
            renderer.sortingOrder = body.sortingOrder + 1;
            renderer.enabled = false;
            float angle = (i * 137.5f + 18f) * Mathf.Deg2Rad;
            Vector3 radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            float speed = 2.1f + (i % 3) * 0.45f;
            fragments[i] = new BurstFragment
            {
                renderer = renderer,
                origin = center + radial * (height * 0.09f),
                velocity = (radial * speed + Vector3.up * 0.9f) * height,
                size = height / 8f * (i % 3 == 0 ? 2f : 1f)
            };
        }
    }

    // Hand-authored 8x8 silhouettes: a liquid streak, a blob, then a few solid pixels.
    // Keep every texel opaque or transparent and use a fixed three-color palette.
    void CreateDropletSprite()
    {
        const int resolution = 8;
        string[][] shapes =
        {
            new[] { "........", "....##..", "..##oo#.", ".#o++oo#", "#oooooo#", ".##ooo#.", "...###..", "........" },
            new[] { "........", "...##...", "..#++#..", ".#oooo#.", ".#oooo#.", "..#oo#..", "...##...", "........" },
            new[] { "........", "........", "........", "...o#...", "...##...", "........", "........", "........" }
        };
        dropletTexture = new Texture2D(resolution * shapes.Length, resolution, TextureFormat.RGBA32, false)
        {
            name = "EnemyPixelSplash",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color[resolution * resolution * shapes.Length];
        Color outline = new Color32(52, 47, 54, 255);
        Color ink = new Color32(87, 79, 87, 255);
        Color highlight = new Color32(171, 156, 150, 255);
        for (int frame = 0; frame < shapes.Length; frame++)
        for (int y = 0; y < resolution; y++)
        for (int x = 0; x < resolution; x++)
        {
            char pixel = shapes[frame][resolution - 1 - y][x];
            pixels[y * resolution * shapes.Length + frame * resolution + x] =
                pixel == '#' ? outline : pixel == 'o' ? ink : pixel == '+' ? highlight : Color.clear;
        }
        dropletTexture.SetPixels(pixels);
        dropletTexture.Apply(false, true);
        dropletFrames = new Sprite[shapes.Length];
        for (int frame = 0; frame < shapes.Length; frame++)
            dropletFrames[frame] = Sprite.Create(dropletTexture,
                new Rect(frame * resolution, 0, resolution, resolution),
                new Vector2(0.5f, 0.5f), resolution, 0, SpriteMeshType.FullRect);
    }

    void RenderBurst()
    {
        float anticipation = Mathf.Clamp01(deathTime / BurstTime);
        body.transform.localScale = Vector3.Scale(restingScale,
            new Vector3(1f + 0.22f * anticipation, 1f - 0.08f * anticipation, 1f));
        body.color = new Color(1f, 1f, 1f, deathTime < BurstTime ? 1f : 0f);
        if (fragments == null) return;
        // Fit ten pixel poses into the shorter lifetime, preserving the full splash distance.
        float progress = Mathf.Clamp01((deathTime - BurstTime) / (DeathDuration - BurstTime));
        progress = Mathf.Floor(progress * 10f) / 10f;
        float elapsed = progress * 0.42f;
        float travel = (1f - Mathf.Exp(-5f * elapsed)) / 5f;
        foreach (BurstFragment fragment in fragments)
        {
            var renderer = fragment.renderer;
            renderer.enabled = deathTime >= BurstTime && deathTime < DeathDuration;
            Vector3 position = fragment.origin + fragment.velocity * travel
                + Vector3.down * (VisualHeight * elapsed * elapsed * 1.4f);
            float pixelSize = fragment.size / 8f;
            position.x = Mathf.Round(position.x / pixelSize) * pixelSize;
            position.y = Mathf.Round(position.y / pixelSize) * pixelSize;
            renderer.transform.localPosition = position;
            float angle = Mathf.Atan2(fragment.velocity.y, fragment.velocity.x) * Mathf.Rad2Deg;
            renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Round(angle / 90f) * 90f);
            renderer.sprite = dropletFrames[progress < 0.3f ? 0 : progress < 0.7f ? 1 : 2];
            renderer.transform.localScale = new Vector3(fragment.size, fragment.size, 1f);
            renderer.color = Color.white;
        }
    }

    void OnDestroy() => ClearBurst();

    void ClearBurst()
    {
        if (fragments == null) return;
        foreach (BurstFragment fragment in fragments)
        {
            if (fragment.renderer == null) continue;
            fragment.renderer.enabled = false;
            if (Application.isPlaying)
            {
                Destroy(fragment.renderer.gameObject);
            }
            else
            {
                DestroyImmediate(fragment.renderer.gameObject);
            }
        }
        fragments = null;
        if (Application.isPlaying)
        {
            foreach (Sprite frame in dropletFrames) Destroy(frame);
            Destroy(dropletTexture);
        }
        else
        {
            foreach (Sprite frame in dropletFrames) DestroyImmediate(frame);
            DestroyImmediate(dropletTexture);
        }
        dropletFrames = null;
        dropletTexture = null;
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
