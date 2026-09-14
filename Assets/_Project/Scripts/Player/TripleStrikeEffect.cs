using System.Collections.Generic;
using UnityEngine;

// 전용 아트 없이 시험 타격을 구분하기 위한 짧은 청록색 연결선입니다.
public sealed class TripleStrikeEffect : MonoBehaviour
{
    const float Duration = 0.25f;
    Material material;
    LineRenderer[] lines;
    float elapsed;
    Color tint;

    public static void Show(Vector3 origin, List<EnemyStats> targets)
        => Show(origin, targets, new Color(0.2f, 1f, 1f, 0.9f));

    public static void Show(Vector3 origin, List<EnemyStats> targets, Color color)
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) return;

        var effect = new GameObject("TripleStrikeEffect").AddComponent<TripleStrikeEffect>();
        effect.tint = color;
        effect.material = new Material(shader);
        effect.lines = new LineRenderer[targets.Count];
        for (int i = 0; i < targets.Count; i++)
        {
            var beam = new GameObject("Hit " + (i + 1));
            beam.transform.SetParent(effect.transform, false);
            var line = beam.AddComponent<LineRenderer>();
            line.sharedMaterial = effect.material;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = 0.09f;
            line.endWidth = 0.04f;
            line.sortingOrder = 30;
            line.startColor = line.endColor = color;
            line.SetPosition(0, origin + Vector3.up * 0.25f);
            line.SetPosition(1, targets[i].transform.position + Vector3.up * 0.25f);
            effect.lines[i] = line;
        }
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= Duration)
        {
            Destroy(gameObject);
            return;
        }

        Color color = tint;
        color.a *= 1f - elapsed / Duration;
        foreach (LineRenderer line in lines)
            line.startColor = line.endColor = color;
    }

    void OnDestroy()
    {
        if (material != null) Destroy(material);
    }
}
