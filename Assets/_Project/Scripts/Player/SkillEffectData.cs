using UnityEngine;

public enum SkillEffectAnchor { CasterFeet, TargetFeet }

[CreateAssetMenu(fileName = "SkillEffect", menuName = "RCG/Skill Effect")]
public sealed class SkillEffectData : ScriptableObject
{
    [Header("도트 프레임 / 모션 시작 기준 시간")]
    public Sprite[] frames;
    public float[] frameDurations;
    [Range(0f, .95f), Tooltip("Normalized action progress before the effect becomes visible.")]
    public float startProgress;
    [Range(.05f, 1f), Tooltip("Normalized action progress at which the effect finishes.")]
    public float endProgress = 1f;
    public float StartDelay => Duration * startProgress;
    public float EndTime => Duration * endProgress;

    [Header("이펙트 위치 조정")]
    public SkillEffectAnchor anchor = SkillEffectAnchor.TargetFeet;
    [Tooltip("월드 단위. X: 진행 방향으로 이동, Y: 발 기준 높이, Z: 캐릭터/적 앞면 기준 깊이. 음수 Z가 카메라 쪽입니다.")]
    public Vector3 positionOffset = new Vector3(0f, 0f, -0.15f);
    [Min(0.01f)] public float scale = 1f;
    [Min(0.01f), Tooltip("Horizontal size multiplier; vertical size is unchanged.")]
    public float horizontalScale = 1f;
    [Tooltip("스프라이트 중심 기준 Z 회전각. 음수는 시계방향이며 왼쪽 시전에서는 반전됩니다.")]
    public float rotationDegrees;
    [Tooltip("SkillEffects 정렬 레이어 안에서의 순서입니다.")]
    public int sortingOrder = 100;

    public float Duration
    {
        get
        {
            float total = 0f;
            if (frameDurations != null)
                foreach (float duration in frameDurations) total += duration;
            return total;
        }
    }

    public bool IsValid
    {
        get
        {
            if (frames == null || frames.Length == 0 || frameDurations == null ||
                frames.Length != frameDurations.Length || !Finite(scale) || scale <= 0f ||
                !Finite(horizontalScale) || horizontalScale <= 0f || !Finite(rotationDegrees) ||
                !Finite(startProgress) || startProgress < 0f || startProgress >= 1f ||
                !Finite(endProgress) || endProgress <= startProgress || endProgress > 1f ||
                !Finite(positionOffset.x) || !Finite(positionOffset.y) || !Finite(positionOffset.z) ||
                (anchor != SkillEffectAnchor.CasterFeet && anchor != SkillEffectAnchor.TargetFeet)) return false;
            for (int i = 0; i < frames.Length; i++)
                if (frames[i] == null || !Finite(frameDurations[i]) || frameDurations[i] <= 0f) return false;
            return true;
        }
    }

    public int FrameAt(float elapsed)
    {
        if (elapsed < 0f || !Finite(elapsed)) return -1;
        if (elapsed < StartDelay || elapsed >= EndTime) return -1;
        // Fit the complete effect into the authored strike window.
        elapsed = (elapsed - StartDelay) / (endProgress - startProgress);
        for (int i = 0; i < frameDurations.Length; i++)
        {
            if (elapsed < frameDurations[i]) return i;
            elapsed -= frameDurations[i];
        }
        return -1;
    }

    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
