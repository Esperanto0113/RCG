using UnityEngine;

// 독립 타이머 없이 CleanerSpriteAnimator가 같은 행동 시각으로 직접 샘플링합니다.
public sealed class SkillSpriteEffect : MonoBehaviour
{
    public const string SortingLayerName = "SkillEffects";
    SkillEffectData data;
    Transform anchor;
    Vector3 anchorOffset;
    Vector3 lastAnchorPosition;
    float foregroundZ;
    int direction;
    SpriteRenderer spriteRenderer;

    public SkillEffectData Data => data;
    public SpriteRenderer Renderer => spriteRenderer;

    public static SkillSpriteEffect Play(SkillEffectData effect, Transform caster, Transform target, int facing)
    {
        if (effect == null || !effect.IsValid || caster == null) return null;
        var instance = new GameObject("SkillEffect_" + effect.name).AddComponent<SkillSpriteEffect>();
        instance.data = effect;
        instance.direction = facing < 0 ? -1 : 1;
        instance.anchor = effect.anchor == SkillEffectAnchor.CasterFeet || target == null ? caster : target;
        instance.lastAnchorPosition = instance.anchor.position;
        instance.anchorOffset = Feet(instance.anchor) - instance.anchor.position;
        instance.foregroundZ = FrontZ(caster, caster.position.z);
        // 광역 파동이 다른 적에게도 가려지지 않도록 현재 적들의 앞면을 포함합니다.
        foreach (var enemy in GameObject.FindGameObjectsWithTag("Enemy"))
            instance.foregroundZ = FrontZ(enemy.transform, instance.foregroundZ);
        if (target != null) instance.foregroundZ = FrontZ(target, instance.foregroundZ);
        instance.spriteRenderer = instance.gameObject.AddComponent<SpriteRenderer>();
        instance.spriteRenderer.sortingLayerName = SortingLayerName;
        instance.spriteRenderer.sortingOrder = effect.sortingOrder;
        instance.Sample(0f);
        return instance;
    }

    public void Sample(float elapsed)
    {
        if (data == null) return;
        if (elapsed >= 0f && (elapsed < data.StartDelay ||
            (data.endProgress < 1f && elapsed >= data.EndTime)))
        {
            spriteRenderer.sprite = null;
            spriteRenderer.enabled = false;
            return;
        }
        int index = data.FrameAt(elapsed);
        if (index < 0) { Stop(); return; }
        spriteRenderer.enabled = true;
        if (anchor != null) lastAnchorPosition = anchor.position;
        Vector3 position = lastAnchorPosition + anchorOffset;
        position.x += data.positionOffset.x * direction;
        position.y += data.positionOffset.y;
        position.z = foregroundZ + data.positionOffset.z;
        var rotation = Quaternion.Euler(0f, 0f, data.rotationDegrees * direction);
        var effectScale = new Vector3(data.scale * data.horizontalScale * direction, data.scale, 1f);
        // Rotate about the fixed canvas center without moving the effect away from its target.
        Vector3 center = data.frames[0].bounds.center;
        center = Vector3.Scale(center, effectScale);
        position += center - rotation * center;
        transform.SetPositionAndRotation(position, rotation);
        transform.localScale = effectScale;
        spriteRenderer.sortingOrder = data.sortingOrder;
        spriteRenderer.sprite = data.frames[index];
    }

    public void Stop()
    {
        data = null;
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = null;
            spriteRenderer.enabled = false;
        }
        if (Application.isPlaying) Destroy(gameObject);
        else DestroyImmediate(gameObject);
    }

    static Vector3 Feet(Transform actor)
    {
        Vector3 result = actor.position;
        var collider = actor.GetComponent<Collider>();
        // 모션마다 달라지는 투명 캔버스 경계 대신 고정된 몸 콜라이더를 기준으로 삼습니다.
        result.y = collider != null && collider.enabled ? collider.bounds.min.y : result.y - 0.5f;
        return result;
    }

    static float FrontZ(Transform actor, float current)
    {
        current = Mathf.Min(current, actor.position.z);
        foreach (var renderer in actor.GetComponentsInChildren<Renderer>())
            if (renderer.enabled && renderer.gameObject.activeInHierarchy)
                current = Mathf.Min(current, renderer.bounds.min.z);
        return current;
    }
}
