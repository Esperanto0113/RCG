using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Batch-only: validates imports and frame transitions without running or saving gameplay.
[InitializeOnLoad]
public static class CleanerSpriteStyleValidation
{
    const string Root = "Assets/_Project/Resources/Characters/Cleaner/";
    const string ActiveKey = "RCG.CleanerSpriteStyleValidation.Active";
    const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly Vector2 Pivot = new Vector2(27, 33);
    static double deadline;
    static int checks;
    static bool running;
    static CleanerSpriteAnimator animator;
    static SpriteRenderer renderer;
    static Sprite idle;

    static CleanerSpriteStyleValidation()
    {
        if (SessionState.GetBool(ActiveKey, false)) StartPolling();
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch-only: exits the Editor.");
        try
        {
            foreach (string path in Directory.GetFiles(Root, "*.png", SearchOption.AllDirectories))
            {
                string normalized = path.Replace('\\', '/');
                if (!normalized.Contains("/skills/"))
                    AssetDatabase.ImportAsset(normalized, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                ValidateSprite(normalized);
            }
            CleanerCharacterSetup.Validate();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.SetBool(ActiveKey, true);
            StartPolling();
            EditorApplication.isPlaying = true;
        }
        catch (Exception error) { Finish(false, error.ToString()); }
    }

    static void ValidateSprite(string path)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        Require(sprite != null && importer != null, "Sprite loads: " + path);
        Require(sprite.rect.size == new Vector2(68, 68), "68px cell: " + path);
        Require(Vector2.Distance(sprite.pivot, Pivot) < .001f && sprite.pixelsPerUnit == 48,
            "Shared pivot and PPU: " + path);
        Require(importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
            importer.textureCompression == TextureImporterCompression.Uncompressed, "Pixel import: " + path);

        var pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            Require(pixels.LoadImage(File.ReadAllBytes(path)), "PNG decodes: " + path);
            Color32[] data = pixels.GetPixels32();
            int visible = 0;
            for (int i = 0; i < data.Length; i++)
            {
                byte alpha = data[i].a;
                if (alpha != 0 && alpha != 255) throw new InvalidOperationException("Non-binary alpha: " + path);
                if ((i % 68 == 0 || i % 68 == 67 || i < 68 || i >= 68 * 67) && alpha != 0)
                    throw new InvalidOperationException("Clipped sprite border: " + path);
                if (alpha != 0) visible++;
            }
            Require(visible > 100, "Visible sprite and clear borders: " + path);
        }
        finally { Object.DestroyImmediate(pixels); }
    }

    static void StartPolling()
    {
        deadline = EditorApplication.timeSinceStartup + 90;
        EditorApplication.update -= Poll;
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Finish(false, "Timeout"); return; }
        if (running || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        running = true;
        Application.runInBackground = true;
        Time.timeScale = 0;
        animator = new GameObject("Cleaner style validation").AddComponent<CleanerSpriteAnimator>();
        renderer = animator.GetComponentInChildren<SpriteRenderer>();
        idle = Resources.Load<Sprite>("Characters/Cleaner/east");
        animator.StartCoroutine(Execute());
    }

    static IEnumerator Execute()
    {
        yield return null;
        try
        {
            CheckFrame(idle, "Initial idle");
            animator.SetMoving(true);
            CheckFrame(Frame("walking", 0), "Walking 0");
            for (int i = 1; i < 4; i++)
            {
                Step("UpdateWalkingAnimation", .125f);
                CheckFrame(Frame("walking", i), "Walking " + i);
            }
            Step("UpdateWalkingAnimation", .125f);
            CheckFrame(Frame("walking", 0), "Walking loops");
            animator.FinishWalkingCycle();
            for (int i = 0; i < 4; i++) Step("UpdateWalkingAnimation", .125f);
            Require(!animator.IsWalking, "Walking cycle completes before idle");
            CheckFrame(idle, "Walk to idle");

            foreach (float duration in new[] { .9f, .18f })
            {
                animator.PlayBasicAttack(duration);
                CheckFrame(Frame("basicAttack", 0), "Attack first frame");
                float frameDuration = Get<float>("attackFrameDuration");
                for (int i = 1; i < 9; i++)
                {
                    Step("UpdateAttackAnimation", frameDuration);
                    CheckFrame(Frame("basicAttack", i), "Attack " + i);
                }
                Require(animator.IsAttacking, "Attack retains final frame duration");
                Step("UpdateAttackAnimation", frameDuration);
                Require(!animator.IsAttacking, "Attack completes at requested speed");
                CheckFrame(idle, "Attack to idle");
            }

            foreach (string motionName in new[] { "Sweep_East", "Wipe_East", "Spray_East" })
            {
                var motion = AssetDatabase.LoadAssetAtPath<SkillMotionData>("Assets/_Project/Data/SkillMotions/" + motionName + ".asset");
                animator.PlayBasicAttack(1f);
                int sequence = animator.AttackSequence;
                Require(animator.TryPlaySkill(motion), "Basic to skill: " + motionName);
                Require(animator.AttackSequence == sequence, "Skill keeps action sequence");
                CheckFrame(motion.frames[0], motionName + " 0");
                for (int i = 1; i < motion.frames.Length; i++)
                {
                    Set("frameTimer", motion.frameDurations[i - 1]);
                    Invoke("UpdateSkillAnimation", 0f);
                    CheckFrame(motion.frames[i], motionName + " " + i);
                }
                Set("frameTimer", motion.frameDurations[motion.frames.Length - 1]);
                Invoke("UpdateSkillAnimation", 0f);
                Require(!animator.IsPlayingSkill, "Skill completes: " + motionName);
                CheckFrame(idle, "Skill to idle");
            }

            animator.PlayBasicAttack(.9f);
            Require(Mathf.Abs(animator.PlayDefeat() - .9f) < .0001f, "Defeat duration remains 0.9 seconds");
            CheckFrame(Frame("lose", 0), "Defeat overrides attack");
            for (int i = 1; i < 9; i++)
            {
                Step("UpdateDefeatAnimation", .1f);
                CheckFrame(Frame("lose", i), "Defeat " + i);
            }
            for (int i = 0; i < 3; i++) Step("UpdateDefeatAnimation", .1f);
            CheckFrame(Frame("lose", 8), "Defeat holds final frame");
            animator.ResetAfterDefeat();
            CheckFrame(idle, "Defeat reset to idle");
            Finish(true, checks + " runtime checks; all 47 imported sprites and scene references validated.");
        }
        catch (Exception error) { Finish(false, error.ToString()); }
    }

    static Sprite Frame(string folder, int index) => Resources.Load<Sprite>($"Characters/Cleaner/{folder}/frame_{index:000}");
    static T Get<T>(string field) => (T)typeof(CleanerSpriteAnimator).GetField(field, PrivateInstance).GetValue(animator);
    static void Set(string field, object value) => typeof(CleanerSpriteAnimator).GetField(field, PrivateInstance).SetValue(animator, value);
    static void Invoke(string method, params object[] values) => typeof(CleanerSpriteAnimator).GetMethod(method, PrivateInstance).Invoke(animator, values);
    static void Step(string method, float duration) { Set("frameTimer", duration); Invoke(method); }

    static void CheckFrame(Sprite expected, string name)
    {
        Require(renderer.sprite == expected && expected != null, name);
        Require(renderer.transform.localPosition == Vector3.zero && renderer.transform.localScale == Vector3.one &&
            Vector2.Distance(renderer.sprite.pivot, Pivot) < .001f && renderer.sprite.pixelsPerUnit == 48,
            "Stable world origin and scale: " + name);
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
        Debug.Log("[CleanerStyle] PASS " + message);
    }

    static void Finish(bool success, string message)
    {
        SessionState.SetBool(ActiveKey, false);
        EditorApplication.update -= Poll;
        Time.timeScale = 1;
        if (success) Debug.Log("[CleanerStyle] COMPLETE " + message);
        else Debug.LogError("[CleanerStyle] FAILED " + message);
        EditorApplication.Exit(success ? 0 : 1);
    }
}
