using System.Collections.Generic;
using UnityEngine;

// Small unlit geometric accents keep the existing pixel character readable.
// All transient effects belong to the caster and release their material on cleanup.
public sealed class SkillCastEffect : MonoBehaviour
{
    readonly List<LineRenderer> lines = new List<LineRenderer>();
    Material material;
    Transform owner;
    PlayerSkillManager manager;
    SkillBehavior behavior;
    Color tint;
    float elapsed;
    float duration;
    int direction;

    public static void Show(Transform owner, List<EnemyStats> targets, SkillBehavior behavior, int direction)
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) return;
        var effect = new GameObject("SkillEffect_" + behavior).AddComponent<SkillCastEffect>();
        effect.owner = owner;
        effect.manager = owner.GetComponent<PlayerSkillManager>();
        effect.behavior = behavior;
        effect.direction = direction < 0 ? -1 : 1;
        effect.material = new Material(shader);
        effect.duration = behavior == SkillBehavior.Shield ? 6f : 0.36f;
        effect.tint = behavior == SkillBehavior.Detergent ? new Color(0.45f, 1f, 0.55f, 0.9f) :
            behavior == SkillBehavior.Shield ? new Color(0.45f, 0.7f, 1f, 0.75f) :
            behavior == SkillBehavior.ArmorStrip ? new Color(1f, 0.55f, 0.22f, 0.9f) :
            behavior == SkillBehavior.Focus ? new Color(1f, 0.9f, 0.55f, 0.9f) :
            new Color(0.45f, 1f, 1f, 0.9f);
        effect.transform.position = owner.position;
        if (behavior == SkillBehavior.Shield)
        {
            effect.Arc(Vector3.up * 0.08f, 0.62f, 0, 360, 32, 0.035f);
            effect.Arc(Vector3.up * 0.08f, 0.69f, 15, 150, 12, 0.02f);
        }
        else if (behavior == SkillBehavior.Cleave || behavior == SkillBehavior.Chain)
        {
            effect.Arc(new Vector3(0.2f * effect.direction, 0.1f, 0), 0.85f, -70, 70, 12, 0.065f);
            if (behavior == SkillBehavior.Chain)
                for (int i = 0; i < targets.Count; i++)
                    effect.Arc(targets[i].transform.position - owner.position, 0.36f, -65, 65, 8, 0.045f);
        }
        else foreach (var target in targets)
        {
            Vector3 center = target.transform.position - owner.position + Vector3.up * 0.15f;
            if (behavior == SkillBehavior.Detergent)
            {
                for (int i = 0; i < 4; i++)
                    effect.Arc(center + new Vector3((i % 2 - 0.5f) * 0.3f, (i / 2) * 0.22f, 0),
                        0.07f + i * 0.018f, 0, 360, 8, 0.025f);
            }
            else
            {
                effect.Stroke(center + new Vector3(-0.23f, -0.23f, 0), center + new Vector3(0.23f, 0.23f, 0));
                effect.Stroke(center + new Vector3(-0.23f, 0.23f, 0), center + new Vector3(0.23f, -0.23f, 0));
                if (behavior == SkillBehavior.ArmorStrip)
                    effect.Arc(center, 0.4f, 35, 300, 8, 0.045f);
            }
        }
    }

    LineRenderer Line(int count, float width)
    {
        var child = new GameObject("Accent");
        child.transform.SetParent(transform, false);
        var line = child.AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.useWorldSpace = false;
        line.positionCount = count;
        line.startWidth = width;
        line.endWidth = width * 0.45f;
        line.startColor = line.endColor = tint;
        line.sortingOrder = 30;
        lines.Add(line);
        return line;
    }

    void Stroke(Vector3 a, Vector3 b)
    {
        var line = Line(2, 0.05f);
        line.SetPosition(0, a); line.SetPosition(1, b);
    }

    void Arc(Vector3 center, float radius, float from, float to, int segments, float width)
    {
        var line = Line(segments + 1, width);
        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.Lerp(from, to, (float)i / segments) * Mathf.Deg2Rad;
            line.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius * direction, Mathf.Sin(angle) * radius, 0));
        }
    }

    void Update()
    {
        if (owner == null || !owner.gameObject.activeInHierarchy || manager == null || !manager.isActiveAndEnabled ||
            owner.GetComponent<PlayerStats>().currentHP <= 0)
        { Destroy(gameObject); return; }
        elapsed += Time.deltaTime;
        if (behavior == SkillBehavior.Shield)
        {
            if (manager.ShieldAmount <= 0) { Destroy(gameObject); return; }
            transform.position = owner.position;
            transform.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(elapsed * 5f));
            return;
        }
        if (elapsed >= duration) { Destroy(gameObject); return; }
        Color color = tint; color.a *= 1f - elapsed / duration;
        foreach (var line in lines) line.startColor = line.endColor = color;
        if (behavior == SkillBehavior.Detergent) transform.position += Vector3.up * (Time.deltaTime * 0.35f);
    }

    void OnDestroy() { if (material != null) Destroy(material); }
}
