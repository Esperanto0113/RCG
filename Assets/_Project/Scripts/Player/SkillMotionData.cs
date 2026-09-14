using UnityEngine;

// 프레임과 시간을 함께 보관해 표시되는 모션과 스킬 간 행동 잠금이 같은 시계를 사용합니다.
[CreateAssetMenu(fileName = "SkillMotion", menuName = "RCG/Skill Motion")]
public sealed class SkillMotionData : ScriptableObject
{
    public Sprite[] frames;
    public float[] frameDurations;
    // Optional per-frame pose offsets affect only the visual child, never the collider.
    public Vector2[] offsets;
    public float[] rotations;
    public int[] impactFrames;

    public bool IsValid
    {
        get
        {
            if (frames == null || frames.Length == 0 || frameDurations == null ||
                frames.Length != frameDurations.Length) return false;
            for (int i = 0; i < frames.Length; i++)
                if (frames[i] == null || frameDurations[i] <= 0 ||
                    float.IsNaN(frameDurations[i]) || float.IsInfinity(frameDurations[i])) return false;
            if (offsets != null && offsets.Length != 0 && offsets.Length != frames.Length) return false;
            if (rotations != null && rotations.Length != 0 && rotations.Length != frames.Length) return false;
            if (offsets != null)
                foreach (var offset in offsets)
                    if (!Finite(offset.x) || !Finite(offset.y)) return false;
            if (rotations != null)
                foreach (float angle in rotations) if (!Finite(angle)) return false;
            if (impactFrames != null)
                for (int i = 0; i < impactFrames.Length; i++)
                    if (impactFrames[i] < 0 || impactFrames[i] >= frames.Length ||
                        (i > 0 && impactFrames[i] <= impactFrames[i - 1])) return false;
            return true;
        }
    }

    public float Duration
    {
        get
        {
            float duration = 0f;
            if (frameDurations != null)
                foreach (float time in frameDurations) duration += time;
            return duration;
        }
    }

    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
