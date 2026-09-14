using UnityEditor;
using UnityEngine;

// Preview the six authored timelines without changing the scene or equipped loadout.
public sealed class SkillMotionPreview : EditorWindow
{
    SkillCatalog catalog;
    bool playing = true;
    double start;
    float time;

    [MenuItem("RCG/Skills/Motion Preview")]
    static void Open() => GetWindow<SkillMotionPreview>("Six Skill Motions");

    void OnEnable()
    {
        minSize = new Vector2(720, 680);
        catalog = AssetDatabase.LoadAssetAtPath<SkillCatalog>("Assets/_Project/Data/Skills/StarterSkillCatalog.asset");
        start = EditorApplication.timeSinceStartup;
        EditorApplication.update += Refresh;
    }

    void OnDisable() => EditorApplication.update -= Refresh;
    void Refresh()
    {
        if (!playing) return;
        time = (float)(EditorApplication.timeSinceStartup - start);
        Repaint();
    }

    void OnGUI()
    {
        if (catalog == null) return;
        bool next = GUILayout.Toggle(playing, "Play all six motions");
        if (next != playing) { playing = next; start = EditorApplication.timeSinceStartup - time; }
        if (!playing) time = EditorGUILayout.Slider("Time", time % 1.8f, 0, 1.8f);
        GUILayout.Label("Character frames + pose offsets. Gold flash = gameplay impact. Effects are shown in Play Mode.");
        float width = (position.width - 24) / 3;
        float height = (position.height - 80) / 2;
        for (int i = 0; i < catalog.skills.Count; i++)
        {
            var skill = catalog.skills[i];
            var motion = skill.motion;
            if (motion == null || !motion.IsValid) continue;
            var panel = new Rect(8 + (i % 3) * (width + 4), 70 + (i / 3) * height, width, height - 4);
            EditorGUI.DrawRect(panel, new Color(0.11f, 0.14f, 0.18f));
            GUI.Label(new Rect(panel.x + 8, panel.y + 6, width - 16, 24), skill.skillName, EditorStyles.boldLabel);
            float elapsed = time % 1.8f;
            float frameStart = 0;
            int frame = 0;
            while (frame < motion.frames.Length - 1 && elapsed >= frameStart + motion.frameDurations[frame])
                frameStart += motion.frameDurations[frame++];
            bool hit = motion.impactFrames != null && System.Array.IndexOf(motion.impactFrames, frame) >= 0 && elapsed < motion.Duration;
            GUI.Label(new Rect(panel.x + 8, panel.y + 32, width - 16, 24),
                $"{motion.Duration:F2}s   Frame {frame + 1}/{motion.frames.Length}" + (hit ? "   HIT" : ""));
            float scale = Mathf.Min(3f, (width - 24) / 68f);
            Vector2 pivot = new Vector2(panel.center.x, panel.yMax - 85);
            Vector2 offset = motion.offsets != null && motion.offsets.Length > 0 ? motion.offsets[frame] * (48 * scale) : Vector2.zero;
            pivot += new Vector2(offset.x, -offset.y);
            var sprite = motion.frames[frame];
            var rect = new Rect(pivot.x - sprite.pivot.x * scale,
                pivot.y - (sprite.rect.height - sprite.pivot.y) * scale, 68 * scale, 68 * scale);
            var previous = GUI.matrix;
            float angle = motion.rotations != null && motion.rotations.Length > 0 ? motion.rotations[frame] : 0;
            GUIUtility.RotateAroundPivot(-angle, pivot);
            GUI.DrawTexture(rect, sprite.texture, ScaleMode.StretchToFill, true);
            GUI.matrix = previous;
            float progress = Mathf.Clamp01(elapsed / motion.Duration);
            EditorGUI.DrawRect(new Rect(panel.x + 8, panel.yMax - 24, (width - 16) * progress, 4),
                hit ? new Color(1f, 0.8f, 0.3f) : new Color(0.35f, 0.8f, 0.85f));
        }
    }
}
