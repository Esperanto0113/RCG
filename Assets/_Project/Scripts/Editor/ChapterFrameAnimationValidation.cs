using System;
using System.Reflection;
using System.Collections;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class ChapterFrameAnimationValidation
{
    const string Key = "RCG.FrameAnimationValidation";
    static bool running;
    static double deadline;
    static ChapterFrameAnimationValidation() { if (SessionState.GetBool(Key, false)) Listen(); }
    public static void Run() => Begin(false);
    public static void RunAvailable() => Begin(true);
    static void Begin(bool partial)
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use a separate batch project.");
        SessionState.SetBool(Key + ".Partial", partial);
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/SampleScene.unity");
        SessionState.SetBool(Key, true); Listen(); EditorApplication.isPlaying = true;
    }
    static void Listen()
    {
        deadline = EditorApplication.timeSinceStartup + 300;
        EditorApplication.update -= Poll; EditorApplication.update += Poll;
    }
    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Finish(new Exception("Frame validation timed out")); return; }
        if (running || !EditorApplication.isPlaying || StageManager.Instance == null) return;
        running = true; StageManager.Instance.StartCoroutine(Execute());
    }
    static IEnumerator Execute()
    {
        // OverrideGeometry must run inside the player loop, as it does when enemies spawn.
        yield return null;
        Exception failure = null;
        try { Validate(SessionState.GetBool(Key + ".Partial", false)); }
        catch (Exception error) { failure = error; }
        Finish(failure);
    }
    static void Finish(Exception error)
    {
        EditorApplication.update -= Poll; SessionState.SetBool(Key, false);
        if (error != null) Debug.LogException(error);
        EditorApplication.Exit(error == null ? 0 : 1);
    }
    static void ValidateTiming()
    {
        var host = new GameObject("Timing validation");
        var visual = host.AddComponent<EnemySpriteAnimator>();
        visual.PlayAttack(Vector3.left);
        Invoke(visual, "Advance", .10f);
        visual.PlayHit();
        int sequence = visual.AttackSequence;
        Invoke(visual, "Advance", .06f);
        visual.PlayHit();
        visual.PlayAttack(Vector3.right);
        Require(visual.AttackSequence == sequence && !visual.AttackImpactReached, "Hit blocks new attacks");
        Invoke(visual, "Advance", .061f);
        Require(!visual.IsHitReacting && !visual.AttackImpactReached, "Repeated hits do not rewind recoil or advance windup");
        Invoke(visual, "Advance", .14f);
        Require(visual.AttackImpactReached, "Enemy impact follows resumed windup");
        visual.PlayDeath();
        visual.PlayHit(); visual.PlayAttack(Vector3.left);
        Require(!visual.IsAttackPlaying && !visual.IsHitReacting, "Death overrides every living motion");
        Object.Destroy(host);

        var player = new GameObject("Player timing validation");
        var cleaner = player.AddComponent<CleanerSpriteAnimator>();
        int hits = 0;
        cleaner.PlayBasicAttack(9f, () => hits++);
        Require(hits == 0, "Basic attack does not hit on startup");
        typeof(CleanerSpriteAnimator).GetField("frameTimer", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(cleaner, 5f);
        Invoke(cleaner, "UpdateAttackAnimation");
        Require(hits == 0, "Basic windup deals no damage");
        typeof(CleanerSpriteAnimator).GetField("frameTimer", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(cleaner, 1f);
        Invoke(cleaner, "UpdateAttackAnimation");
        Require(hits == 1, "Basic contact frame applies damage exactly once");
        typeof(CleanerSpriteAnimator).GetField("frameTimer", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(cleaner, 20f);
        Invoke(cleaner, "UpdateAttackAnimation");
        Require(hits == 1, "Skipping frames does not repeat impact");
        cleaner.PlayBasicAttack(9f, () => hits++);
        cleaner.PlayDefeat();
        typeof(CleanerSpriteAnimator).GetField("frameTimer", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(cleaner, 20f);
        Invoke(cleaner, "UpdateAttackAnimation");
        Require(hits == 1, "Defeat cancels pending damage");
        cleaner.ResetAfterDefeat();
        var motion = ScriptableObject.CreateInstance<SkillMotionData>();
        var sprite = Resources.Load<Sprite>("Characters/FormalCleaner/walk/frame_000");
        motion.frames = new[] { sprite, sprite, sprite };
        motion.frameDurations = new[] { .2f, .2f, .2f };
        motion.impactFrames = new[] { 1 };
        Require(cleaner.TryPlaySkill(motion), "Skill timing fixture starts");
        cleaner.BindSkillImpact(() => hits++);
        Invoke(cleaner, "UpdateSkillAnimation", .19f);
        Require(hits == 1, "Skill startup deals no damage");
        Invoke(cleaner, "UpdateSkillAnimation", .02f);
        Require(hits == 2, "Skill uses authored impact frame");
        Invoke(cleaner, "UpdateSkillAnimation", 1f);
        Require(hits == 2, "Skill impact occurs once even when frames skip");
        Object.Destroy(player); Object.Destroy(motion);
        Debug.Log("PASS combat timing: recoil exclusion, non-restarting hits, delayed basic/skill impacts, defeat cancellation");
    }

    static void Validate(bool partial)
    {
        ValidateTiming();
        int count = 0;
        string firstKey = null;
        var enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Enemy.prefab"));
        try
        {
            var animator = enemy.GetComponent<EnemySpriteAnimator>();
            if (enemy.transform.Find("EnemyVisual") == null) Invoke(animator, "Awake");
            var body = enemy.transform.Find("EnemyVisual").GetComponent<SpriteRenderer>();
            foreach (var sprite in Resources.LoadAll<Sprite>("ChapterArt/Monsters"))
            {
                var animation = ChapterFrameAnimation.Load(sprite.name);
                if (partial && animation == null) continue;
                Require(animation != null, "Missing frames for " + sprite.name);
                Require(animation.FrameCount == 16, "16 authored cells");
                Require(animation.Sample(0, -1, 0, false, 0).vertices.Length > 4, "Tight frame geometry is imported: " + sprite.name);
                if (firstKey == null) firstKey = sprite.name;
                Require(animation.Sample(0, -1, 0, false, 0) != animation.Sample(.24f, -1, 0, false, 0), "Idle frame changes");
                Require(animation.Sample(0, .239f, 0, false, 0) != animation.Sample(0, .24f, 0, false, 0), "Attack impact frame at .24s");
                Require(animation.Sample(0, -1, .12f, false, 0) != animation.Sample(0, -1, .04f, false, 0), "Hit frame changes");
                Require(animation.Sample(0, -1, 0, true, 0) != animation.Sample(0, -1, 0, true, .18f), "Death frame changes");
                animator.Configure(EnemySpriteAnimator.MonsterKind.Boss);
                animator.SetOriginalArtwork(sprite);
                Require(animator.HasFrameAnimation && animation.Owns(body.sprite), "Runtime uses authored frames");
                Vector3 root = enemy.transform.position;
                animator.PlayAttack(root + Vector3.left);
                Invoke(animator, "Advance", .24f);
                Require(body.sprite == animation.Sample(0, .24f, 0, false, 0), "Runtime impact pose");
                var attackSprite = body.sprite;
                var posePosition = body.transform.localPosition;
                var poseScale = body.transform.localScale;
                animator.PlayHit();
                Require(body.sprite == attackSprite, "Hit preserves attack pose instead of selecting recoil frames");
                Require(body.transform.localPosition == posePosition && body.transform.localScale == poseScale,
                    "Hit never shakes or squashes the enemy");
                Require(Mathf.Approximately(body.color.a, 1f), "Blink starts at normal opacity");
                for (int pulse = 0; pulse < 3; pulse++)
                {
                    Invoke(animator, "Advance", .06f);
                    Require(Mathf.Abs(body.color.a - .55f) < .001f, "Each pulse gently fades the enemy");
                    animator.PlayHit();
                    Require(Mathf.Abs(body.color.a - .55f) < .001f, "Repeated hits do not rewind an active pulse");
                    Invoke(animator, "Advance", .06f);
                    Require(Mathf.Abs(body.color.a - 1f) < .001f, "Each of three pulses restores opacity");
                }
                Invoke(animator, "Advance", .04f);
                Require(Mathf.Approximately(body.color.a, 1f), "Opacity remains normal after the third pulse");
                animator.PlayHit();
                Invoke(animator, "Advance", .06f);
                animator.PlayDeath();
                Require(Mathf.Approximately(body.color.a, 1f), "Death clears hit transparency");
                Invoke(animator, "Advance", .25f);
                Require(animator.DeathComplete && body.sprite == animation.Sample(0, -1, 0, true, .25f), "Runtime death finishes");
                Require(enemy.transform.position == root, "Animation never moves combat root");
                count++;
            }
            Require(partial ? count > 0 : count == 91, "Expected animation coverage");
            Debug.Log($"PASS original frame animations: {count} characters, {count * 16} frames; idle, attack impact, hit, death, runtime ownership and fixed root");
        }
        finally { Object.DestroyImmediate(enemy); }
        ChapterFrameAnimation.RetainChapter(-1);
        Require(ChapterFrameAnimation.Load(firstKey) != null, "Atlas reloads after chapter cache release");
        ChapterFrameAnimation.RetainChapter(-1);
    }
    static void Invoke(object target, string method, params object[] args) => target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, args);
    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
}
