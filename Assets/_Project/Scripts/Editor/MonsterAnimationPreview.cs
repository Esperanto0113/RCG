using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Read-only preview: no scene objects, combat, or player save data are touched.
public sealed class MonsterAnimationPreview : EditorWindow
{
    [Serializable] sealed class Atlas { public float referenceHeight; public Frame[] frames; public Clip idle, attack, death; }
    [Serializable] sealed class Frame { public int x, y, width, height; public float pivotX; }
    [Serializable] sealed class Clip { public float duration; public int[] frames; public float[] starts; }
    static readonly string[] Kinds = { "dust", "grime", "boss" };
    static readonly string[] Labels = { "일반", "엘리트", "보스" };
    readonly Texture2D[] textures = new Texture2D[3];
    readonly Atlas[] atlases = new Atlas[3];
    int state = 1;
    float time, speed = 0.25f;
    bool playing = true, candidate;
    double lastTime;
    string error;

    [MenuItem("RCG/Monster Animation Preview")]
    public static void Open()
    {
        var window = GetWindow<MonsterAnimationPreview>("Monster 12 Frames");
        window.minSize = new Vector2(840f, 440f);
        window.Show();
    }

    void OnEnable() { lastTime = EditorApplication.timeSinceStartup; Reload(); }
    void OnDisable() { DisposeTextures(); }
    void DisposeTextures()
    {
        for (int i = 0; i < textures.Length; i++)
            if (textures[i] != null) { DestroyImmediate(textures[i]); textures[i] = null; }
    }
    void Reload()
    {
        DisposeTextures();
        error = null;
        try
        {
            string folder = Path.Combine(Application.dataPath, candidate
                ? "../Docs/Design/monster-animation-source/v2/packed"
                : "_Project/Resources/Characters/Monsters/Animation");
            for (int i = 0; i < 3; i++)
            {
                atlases[i] = JsonUtility.FromJson<Atlas>(File.ReadAllText(Path.Combine(folder, Kinds[i] + ".json")));
                textures[i] = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    hideFlags = HideFlags.HideAndDontSave
                };
                if (!textures[i].LoadImage(File.ReadAllBytes(Path.Combine(folder, Kinds[i] + "_sheet.png"))))
                    throw new Exception("Cannot load " + Kinds[i]);
            }
            time = 0f;
        }
        catch (Exception e) { error = e.Message; }
        Repaint();
    }
    Clip GetClip(Atlas atlas) => state == 0 ? atlas.idle : state == 1 ? atlas.attack : atlas.death;
    static int Sample(Clip clip, float t)
    {
        for (int i = clip.starts.Length - 1; i > 0; i--) if (t + 0.000001f >= clip.starts[i]) return i;
        return 0;
    }
    void Update()
    {
        double now = EditorApplication.timeSinceStartup;
        if (playing && error == null && atlases[0] != null)
        {
            time = (time + (float)Math.Min(now - lastTime, 0.1) * speed) % GetClip(atlases[0]).duration;
            Repaint();
        }
        lastTime = now;
    }
    void OnGUI()
    {
        // Editor textures can be invalidated by a play-mode or domain transition.
        if (error == null && (textures[0] == null || textures[1] == null || textures[2] == null)) Reload();
        EditorGUILayout.LabelField("한 칸에 한 마리 · 12프레임 자세 / 발 위치 검수", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            int nextState = GUILayout.Toolbar(state, new[] { "대기", "공격", "사망" }, GUILayout.Width(210));
            if (nextState != state) { state = nextState; time = 0; }
            if (GUILayout.Button(playing ? "일시정지" : "재생", GUILayout.Width(80))) playing = !playing;
            if (GUILayout.Button("다음 프레임", GUILayout.Width(100)) && atlases[0] != null)
            {
                playing = false;
                Clip clip = GetClip(atlases[0]);
                time = clip.starts[(Sample(clip, time) + 1) % clip.starts.Length];
            }
            speed = EditorGUILayout.Slider(speed, 0.1f, 1f, GUILayout.Width(150));
            bool nextCandidate = GUILayout.Toggle(candidate, "적용 전 후보", GUILayout.Width(100));
            if (nextCandidate != candidate) { candidate = nextCandidate; Reload(); }
            if (GUILayout.Button("다시 읽기", GUILayout.Width(80))) Reload();
        }
        if (error != null) { EditorGUILayout.HelpBox(error, MessageType.Error); return; }
        if (atlases[0] == null) return;
        EditorGUI.BeginChangeCheck();
        float selectedTime = EditorGUILayout.Slider("재생 위치 (초)", time, 0, GetClip(atlases[0]).duration);
        if (EditorGUI.EndChangeCheck()) { time = selectedTime; playing = false; }
        Rect area = GUILayoutUtility.GetRect(800, 350, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        for (int i = 0; i < 3; i++)
        {
            Atlas atlas = atlases[i];
            Clip clip = GetClip(atlas);
            int index = clip.frames[Sample(clip, time)];
            Frame frame = atlas.frames[index];
            Rect panel = new Rect(area.x + i * area.width / 3, area.y, area.width / 3 - 8, area.height);
            EditorGUI.DrawRect(panel, new Color(0.14f, 0.16f, 0.19f));
            float floor = panel.yMax - 36f, root = panel.x + panel.width * 0.6f;
            float scale = Mathf.Min((panel.height - 80f) / atlas.referenceHeight, (panel.width - 30f) / (atlas.referenceHeight * 1.45f));
            EditorGUI.DrawRect(new Rect(panel.x + 8, floor, panel.width - 16, 1), Color.gray);
            GUI.Label(new Rect(panel.x + 12, panel.y + 10, panel.width - 24, 25), Labels[i] + " · " + (index % 12 + 1) + "/12");
            GUI.color = new Color(1, 1, 1, state == 2 ? 1f - Mathf.Clamp01((time - .9f) / .15f) : 1f);
            GUI.DrawTextureWithTexCoords(new Rect(root - frame.width * frame.pivotX * scale, floor - frame.height * scale,
                frame.width * scale, frame.height * scale), textures[i], new Rect((float)frame.x / textures[i].width,
                (float)frame.y / textures[i].height, (float)frame.width / textures[i].width, (float)frame.height / textures[i].height));
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 12, floor + 7, panel.width - 24, 22), time.ToString("F3") + " s");
        }
    }
}
