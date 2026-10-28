using UnityEngine;

public enum PetMotionState { Idle, Walk, Run }

// Flipbook animation: every pose, including blinking, is drawn in the sprite sheet.
// The character's scale, mesh and UVs are never animated.
public sealed class PetSpriteAnimator : MonoBehaviour
{
    Sprite[] poses;
    PetDefinition pet;
    double clock;
    SpriteRenderer[] sparkles;
    static Sprite sparkleSprite;
    public SpriteRenderer Renderer { get; private set; }
    public PetMotionState State { get; private set; }
    public int FrameIndex { get; private set; }
    public bool EffectsVisible { get; private set; }
    public Sprite SourceSprite => poses != null ? poses[0] : null;
    // 15fps divides evenly into common 30/60/120Hz displays (2/4/8 refreshes per pose).
    public static float CycleDuration(PetMotionState state) => (float)PreciseCycleDuration(state);
    static double PreciseCycleDuration(PetMotionState state) => state == PetMotionState.Idle ? 3.7 : state == PetMotionState.Walk ? .64 : 8.0 / 15.0;

    public void Initialize()
    {
        if (Renderer != null) return;
        Renderer = gameObject.AddComponent<SpriteRenderer>();
        sparkles = new SpriteRenderer[5];
        for (int i = 0; i < sparkles.Length; i++)
        {
            var child = new GameObject("Idle sparkle " + i); child.layer = gameObject.layer;
            child.transform.SetParent(transform, false);
            sparkles[i] = child.AddComponent<SpriteRenderer>(); sparkles[i].sprite = Sparkle();
        }
    }
    public void Bind(PetDefinition definition)
    {
        Initialize();
        if (pet == definition && poses != null && Renderer.sprite != null) return;
        pet = definition; poses = PetSpriteAnimation.Get(pet); clock = 0;
        if (poses == null) { Renderer.sprite = null; SetVisible(false); return; }
        Sample(PetMotionState.Idle, 0, Renderer.flipX, true);
    }
    public void Advance(PetMotionState state, float deltaTime, bool faceRight, bool effectsAllowed)
    {
        if (deltaTime <= 0 || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
        // Cosmetic motion must not skip several poses or rush to catch up after an
        // asset-loading/render hitch. Resume from the next pose at the normal rate.
        double elapsed = deltaTime;
        if (state != PetMotionState.Idle)
            elapsed = System.Math.Min(elapsed, PreciseCycleDuration(state) / PetSpriteAnimation.FrameCount(state));
        if (state != State)
        {
            // The run is a complete hop rather than alternating footsteps. Enter
            // its ready pose instead of starting halfway through the airborne arc.
            clock = 0;
        }
        SampleAt(state, clock + elapsed, faceRight, effectsAllowed);
    }
    public void Sample(PetMotionState state, float seconds, bool faceRight, bool effectsAllowed)
        => SampleAt(state, seconds, faceRight, effectsAllowed);

    void SampleAt(PetMotionState state, double seconds, bool faceRight, bool effectsAllowed)
    {
        if (poses == null) return;
        double duration = PreciseCycleDuration(state);
        State = state; clock = seconds - System.Math.Floor(seconds / duration) * duration;
        int frame;
        if (state == PetMotionState.Idle)
            frame = clock < 2.6f ? 0 : clock < 2.78f ? 1 : clock < 2.9f ? 2 : clock < 3.08f ? 3 : 0;
        // Keep accumulated time in double precision so repeated loop wraps cannot
        // turn a regular 2/4/8-refresh cadence into alternating short/long poses.
        else frame = (int)System.Math.Floor(clock / duration * 8 + .000001) % 8;
        FrameIndex = PetSpriteAnimation.FrameOffset(state) + frame;
        Renderer.sprite = poses[FrameIndex]; Renderer.flipX = faceRight;
        EffectsVisible = state == PetMotionState.Idle && effectsAllowed && Renderer.enabled;
        float width = SourceSprite.bounds.size.x, height = SourceSprite.bounds.size.y;
        float effectTime = (float)seconds;
        for (int i = 0; i < sparkles.Length; i++)
        {
            var star = sparkles[i]; star.enabled = EffectsVisible;
            star.sortingLayerID = Renderer.sortingLayerID; star.sortingOrder = Renderer.sortingOrder + 1;
            float t = Mathf.Repeat(effectTime * .35f + i * .2f, 1);
            float alpha = Mathf.Sin(t * Mathf.PI) * .65f;
            float side = i % 2 == 0 ? -1 : 1;
            star.transform.localPosition = new Vector3(side * width * (.36f + .1f * Mathf.Sin(i + effectTime)),
                height * (.15f + t * .7f), -.01f);
            star.transform.localScale = Vector3.one * (.035f + .018f * Mathf.Sin(t * Mathf.PI));
            star.transform.localRotation = Quaternion.Euler(0, 0, effectTime * 18 + i * 33);
            star.color = pet.Family == PetFamily.Attack || pet.Family == PetFamily.Resource
                ? new Color(1, .84f, .44f, alpha) : new Color(.6f, 1, .9f, alpha);
        }
    }
    public void SetVisible(bool visible)
    {
        Initialize(); Renderer.enabled = visible && poses != null;
        if (!Renderer.enabled) { EffectsVisible = false; foreach (var star in sparkles) star.enabled = false; }
    }
    static Sprite Sparkle()
    {
        if (sparkleSprite != null) return sparkleSprite;
        var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var pixels = new Color[256];
        for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
        {
            float dx = Mathf.Abs(x - 7.5f), dy = Mathf.Abs(y - 7.5f);
            if ((dx <= 1 && dy <= 6) || (dy <= 1 && dx <= 6) || dx + dy <= 3) pixels[y * 16 + x] = Color.white;
        }
        texture.SetPixels(pixels); texture.Apply(false, true);
        sparkleSprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(.5f, .5f), 16);
        return sparkleSprite;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearCache()
    {
        if (sparkleSprite != null) { Destroy(sparkleSprite.texture); Destroy(sparkleSprite); }
        sparkleSprite = null;
    }
}
