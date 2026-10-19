using UnityEngine;

// Cosmetic companion only: no collider, combat target, damage or attack animation.
[DisallowMultipleComponent]
[RequireComponent(typeof(PetManager))]
public sealed class PetFollower : MonoBehaviour
{
    public const float WorldScale = .78f * .8f;
    PetManager manager;
    PlayerController controller;
    PlayerStats stats;
    PetSpriteAnimator animator;
    SpriteRenderer visual;
    PetDefinition pet;
    Vector3 previousPlayerPosition;
    int facing = 1;
    public bool IsMoving { get; private set; }
    public SpriteRenderer Visual => visual;
    public PetSpriteAnimator Animator => animator;
    public bool IsRunning => animator != null && animator.State == PetMotionState.Run;
    void Awake()
    {
        manager = GetComponent<PetManager>(); controller = GetComponent<PlayerController>(); stats = GetComponent<PlayerStats>();
        var child = new GameObject("PetCompanion"); child.layer = gameObject.layer;
        child.transform.SetParent(transform, false);
        animator = child.AddComponent<PetSpriteAnimator>(); animator.Initialize(); visual = animator.Renderer;
        visual.sortingOrder = 9;
        manager.CollectionChanged += Refresh;
        previousPlayerPosition = transform.position;
        Refresh();
    }
    void OnDestroy() { if (manager != null) manager.CollectionChanged -= Refresh; }
    void OnDisable() { if (animator != null) animator.SetVisible(false); }
    void OnEnable() { if (visual != null) Refresh(); }
    void Refresh()
    {
        var next = manager.Collection.Owns(manager.Collection.equippedId) ? PetCatalog.Find(manager.Collection.equippedId) : null;
        bool changed = pet != next;
        pet = next;
        animator.Bind(pet);
        animator.SetVisible(isActiveAndEnabled && pet != null);
        if (changed) SampleMotion(false, 0);
        Position();
    }
    void Position()
    {
        if (controller != null && controller.moveDirection != 0) facing = controller.moveDirection > 0 ? 1 : -1;
        // Match the authored player foot anchor, never the current animation canvas bounds.
        var playerVisual = transform.Find("CleanerVisual")?.GetComponent<SpriteRenderer>();
        float feet = CleanerSpriteAnimator.FootBaseline;
        visual.transform.localPosition = new Vector3(-facing * .65f, feet, -.02f);

        // Catalogue artwork faces left; reflect only when the player faces right.
        // SpriteRenderer mirrors the complete authored frame.
        if (playerVisual != null) { visual.sortingLayerID = playerVisual.sortingLayerID; visual.sortingOrder = playerVisual.sortingOrder - 1; }
    }
    void LateUpdate()
    {
        Vector3 delta = transform.position - previousPlayerPosition;
        previousPlayerPosition = transform.position;
        if (pet == null) return;
        Position();
        if (Time.deltaTime <= 0 || (controller != null && controller.currentState == PlayerController.PlayerState.Paused)) return;
        bool moving = stats.currentHP > 0 && (controller != null
            ? controller.currentState == PlayerController.PlayerState.Moving && controller.moveSpeed != 0 && controller.moveDirection != 0
            : delta.sqrMagnitude > .000001f && delta.sqrMagnitude < 4);
        IsMoving = moving;
        var state = moving ? (controller != null && controller.ShouldRun ? PetMotionState.Run : PetMotionState.Walk) : PetMotionState.Idle;
        visual.transform.localScale = Vector3.one * WorldScale;
        animator.Advance(state, Time.deltaTime, facing > 0, stats.currentHP > 0);
    }
    public void SampleMotion(bool moving, float frame) => SampleMotion(moving ? PetMotionState.Walk : PetMotionState.Idle, frame / 8f);
    public void SampleMotion(PetMotionState state, float seconds)
    {
        IsMoving = state != PetMotionState.Idle;
        visual.transform.localScale = Vector3.one * WorldScale;
        animator.Sample(state, seconds, facing > 0, stats.currentHP > 0);
    }
}
