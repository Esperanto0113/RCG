using UnityEngine;

// 프레임과 시간을 함께 보관해 표시되는 모션과 스킬 간 행동 잠금이 같은 시계를 사용합니다.
[CreateAssetMenu(fileName = "SkillMotion", menuName = "RCG/Skill Motion")]
public sealed class SkillMotionData : ScriptableObject
{
    public Sprite[] frames;
    public float[] frameDurations;

    public bool IsValid
    {
        get
        {
            if (frames == null || frames.Length == 0 || frameDurations == null ||
                frames.Length != frameDurations.Length) return false;
            for (int i = 0; i < frames.Length; i++)
                if (frames[i] == null || frameDurations[i] <= 0 ||
                    float.IsNaN(frameDurations[i]) || float.IsInfinity(frameDurations[i])) return false;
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
}
