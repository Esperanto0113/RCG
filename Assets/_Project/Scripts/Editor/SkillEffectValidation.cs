using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Isolated batch Play Mode: -executeMethod SkillEffectValidation.Run, no -quit.
[InitializeOnLoad]
public static class SkillEffectValidation
{
    const string Key = "RCG.SkillEffectValidation.Active";
    static readonly List<GameObject> objects = new List<GameObject>();
    static bool running;
    static int checks;
    static double deadline;
    static PlayerSkillManager manager;
    static CleanerSpriteAnimator animator;
    static PlayerStats player;
    static SkillCatalog catalog;

    static SkillEffectValidation() { if (SessionState.GetBool(Key, false)) PollStart(); }
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch only; exits the Editor.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true); PollStart(); EditorApplication.isPlaying = true;
    }
    static void PollStart()
    {
        deadline = EditorApplication.timeSinceStartup + 120;
        EditorApplication.update -= Poll; EditorApplication.update += Poll;
    }
    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Finish(false, "Timeout"); return; }
        if (running || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        running = true; Application.runInBackground = true;
        var host = new GameObject("Effect validation host", typeof(EnemyStats), typeof(EnemyController));
        Object.DontDestroyOnLoad(host);
        host.GetComponent<EnemyController>().StartCoroutine(Execute(Scenarios()));
    }
    static IEnumerator Execute(IEnumerator routine)
    {
        while (true)
        {
            object next;
            try { if (!routine.MoveNext()) break; next = routine.Current; }
            catch (Exception error) { Finish(false, error.ToString()); yield break; }
            yield return next;
        }
        Finish(true, checks + " checks passed");
    }

    static IEnumerator Scenarios()
    {
        catalog = AssetDatabase.LoadAssetAtPath<SkillCatalog>("Assets/_Project/Data/Skills/StarterSkillCatalog.asset");
        Require(catalog != null && catalog.IsValid(out _), "All fifteen skills have valid matching motion/effect timelines");
        Require(typeof(PlayerController).Assembly.GetType("TripleStrikeEffect") == null &&
            !File.Exists("Assets/_Project/Scripts/Player/TripleStrikeEffect.cs"), "Dummy effect type and source removed");
        Require(SortingLayer.GetLayerValueFromID(SortingLayer.NameToID(SkillSpriteEffect.SortingLayerName)) >
            SortingLayer.GetLayerValueFromID(SortingLayer.NameToID("Default")), "SkillEffects sorting layer is above actors");

        foreach (SkillData skill in catalog.skills)
        {
            var effect = skill.visualEffect;
            string role = skill.category.ToString();
            Vector2 size = role == "Sweep" ? new Vector2(192, 96) : role == "Wipe" ? new Vector2(96, 96) : new Vector2(64, 64);
            Vector2 pivot = role == "Sweep" ? new Vector2(16, 36) : role == "Wipe" ? new Vector2(12, 10) : new Vector2(38, 10);
            Require(effect.name == role + "_Effect" && effect.frames.Length == 10 &&
                Mathf.Abs(effect.Duration - skill.motion.Duration) < 0.001f, "Correct category, frame count and duration: " + skill.skillId);
            foreach (var sprite in effect.frames)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                Require(sprite.rect.size == size && Vector2.Distance(sprite.pivot, pivot) < 0.001f &&
                    sprite.pixelsPerUnit == 48 && sprite.texture.filterMode == FilterMode.Point &&
                    sprite.texture.mipmapCount == 1 && importer.textureCompression == TextureImporterCompression.Uncompressed,
                    "PNG dimensions, scale, pivot, Point filtering and no compression: " + role + "/" + sprite.name);
            }
            Require(Blank(effect.frames[0]) && Blank(effect.frames[9]), "First and final frames are truly transparent: " + role);

            NewPlayer(skill.skillId);
            var enemy = Enemy(1.5f, 10000);
            var foregroundEnemy = Enemy(4f, 10000);
            foregroundEnemy.transform.position += Vector3.back * 0.7f;
            Require(manager.TryCast(enemy, 1), "Skill starts with visual: " + skill.skillId);
            var visual = animator.ActiveSkillEffect;
            Require(visual != null && visual.Data == effect && visual.Renderer.sprite == effect.frames[0], "Effect starts with the motion, during transparent anticipation");
            Transform expectedAnchor = effect.anchor == SkillEffectAnchor.CasterFeet || skill.behavior == SkillBehavior.Shield ? player.transform : enemy.transform;
            Require(Mathf.Abs(visual.transform.position.x - expectedAnchor.position.x - effect.positionOffset.x) < 0.001f &&
                Mathf.Abs(visual.transform.position.y - (expectedAnchor.GetComponent<Collider>().bounds.min.y + effect.positionOffset.y)) < 0.001f,
                "Authored X/Y offset at correct caster/target feet: " + skill.skillId);
            Require(visual.transform.position.z < foregroundEnemy.GetComponent<Renderer>().bounds.min.z &&
                visual.transform.position.z < player.transform.position.z &&
                visual.Renderer.sortingLayerName == SkillSpriteEffect.SortingLayerName && visual.Renderer.sortingOrder == 100,
                "Effect Z and sorting place it ahead of player and all enemies");
            int peak = role == "Spray" ? 4 : 3;
            float peakTime = 0f;
            for (int i = 0; i < peak; i++) peakTime += effect.frameDurations[i];
            Advance(peakTime + 0.001f);
            Require(visual.Renderer.sprite == effect.frames[peak], "Peak uses the animator clock: " + role);
            if (skill.displayOrder == 0) Capture(role);
            float before = visual.transform.position.x;
            expectedAnchor.position += Vector3.right * 0.1f;
            Advance(0.001f);
            Require(Mathf.Abs(visual.transform.position.x - before - 0.1f) < 0.001f, "Effect follows its anchor without resetting the timeline");
            Vector3 originalOffset = effect.positionOffset;
            try
            {
                effect.positionOffset += Vector3.right * 0.25f;
                Advance(0.001f);
                Require(Mathf.Abs(visual.transform.position.x - before - 0.35f) < 0.001f, "Inspector X adjustment is applied during playback");
            }
            finally { effect.positionOffset = originalOffset; }
            Advance(animator.SkillTimeRemaining - 0.01f);
            Require(visual.Renderer.sprite == effect.frames[9] && animator.IsPlayingSkill && !manager.TryCast(enemy, 1),
                "Effect is clear while final motion hold still blocks another skill");
            Advance(0.02f);
            Require(!animator.IsPlayingSkill && animator.ActiveSkillEffect == null && !visual.Renderer.enabled,
                "Completion disables effect immediately and releases skill lock");
            yield return null;
            Require(visual == null, "Completed effect object is destroyed");
            Cleanup();
        }

        NewPlayer("spray_detergent");
        var left = Enemy(-1.5f, 10000);
        Require(manager.TryCast(left, -1), "Left-facing spray starts");
        var fx = animator.ActiveSkillEffect;
        Advance(0.501f);
        Require(fx.transform.localScale.x < 0f && Mathf.Abs(fx.transform.position.x - left.transform.position.x + fx.Data.positionOffset.x) < 0.001f,
            "Direction mirrors both the sprite and X offset around the target feet");
        Vector3 last = fx.transform.position;
        Object.DestroyImmediate(left.gameObject);
        Advance(0.01f);
        Require(fx.transform.position == last, "Externally removed target retains last effect position without exception");
        animator.CancelSkill();
        Require(!fx.Renderer.enabled && animator.ActiveSkillEffect == null, "Cancel clears effect immediately");
        Cleanup();

        NewPlayer("sweep_basic", "wipe_focus");
        var corpse = Enemy(1.5f, 1);
        var survivor = Enemy(5f, 10000);
        Require(manager.TryCast(corpse, 1) && corpse.IsDead, "Lethal sweep starts its visual before damage");
        fx = animator.ActiveSkillEffect;
        yield return null;
        Require(corpse != null && player.gold == 0 && animator.IsPlayingSkill, "Dead enemy remains until the player finishes");
        Advance(animator.SkillTimeRemaining + 0.001f);
        Require(!fx.Renderer.enabled && manager.TryCast(survivor, 1) && manager.LastCastId == "wipe_focus",
            "Next skill starts only after previous effect and action are complete");
        yield return null; yield return null;
        Require(corpse == null && player.gold == 3, "Death and reward finalize once despite immediate next skill");
        fx = animator.ActiveSkillEffect;
        animator.PlayDefeat();
        Require(!fx.Renderer.enabled && !animator.IsPlayingSkill, "Defeat cancels current effect and motion");
        animator.ResetAfterDefeat(); manager.ResetCombat();
        Require(manager.TryCast(survivor, 1), "Restart has no stale effect or cast lock");
        fx = animator.ActiveSkillEffect; animator.enabled = false;
        Require(!fx.Renderer.enabled && animator.ActiveSkillEffect == null, "Disabling animator clears effect immediately");
        animator.enabled = true; manager.ResetCombat(); manager.TryCast(survivor, 1);
        fx = animator.ActiveSkillEffect; manager.enabled = false;
        Require(!fx.Renderer.enabled && animator.ActiveSkillEffect == null, "Disabling skill manager clears effect immediately");
        Require(Object.FindObjectsByType<LineRenderer>().Length == 0, "No dummy lines were created in any scenario");
        Cleanup();
    }

    static bool Blank(Sprite sprite)
    {
        var image = new Texture2D(2, 2);
        image.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite)));
        bool blank = Array.TrueForAll(image.GetPixels32(), pixel => pixel.a == 0);
        Object.DestroyImmediate(image); return blank;
    }
    static void Capture(string role)
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        var cameraObject = Make("Effect preview camera");
        var camera = cameraObject.AddComponent<Camera>();
        camera.transform.position = new Vector3(1.5f, 0f, -8f);
        camera.orthographic = true; camera.orthographicSize = 1.4f;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.055f, 0.106f, 0.125f);
        var target = new RenderTexture(1000, 500, 24);
        var texture = new Texture2D(1000, 500, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            if (GraphicsSettings.currentRenderPipeline != null)
                RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
            else camera.Render();
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, 1000, 500), 0, 0); texture.Apply();
            Directory.CreateDirectory("Logs");
            File.WriteAllBytes("Logs/SkillEffect_" + role + ".png", texture.EncodeToPNG());
            Debug.Log("[SkillEffectValidation] Rendered " + role);
        }
        finally
        {
            RenderTexture.active = previous; camera.targetTexture = null;
            target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(texture); Object.DestroyImmediate(cameraObject);
        }
    }
    static void NewPlayer(params string[] ids)
    {
        var obj = Make("Effect validation player"); obj.tag = "Player";
        obj.transform.position = Vector3.forward * 2; obj.transform.localScale = new Vector3(1, 1, 0.001f);
        obj.AddComponent<BoxCollider>();
        player = obj.AddComponent<PlayerStats>(); player.currentHP = player.maxHP = 100000;
        player.baseHPRegen = 0; player.criticalChance = -1; player.maxExp = 100000;
        manager = obj.AddComponent<PlayerSkillManager>(); manager.catalog = catalog; manager.persistLoadout = false;
        manager.EnsureInitialized(); StarterSkillsValidation.Prepare(manager, ids);
        animator = obj.GetComponent<CleanerSpriteAnimator>();
    }
    static EnemyStats Enemy(float x, float hp)
    {
        var obj = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Enemy.prefab"));
        objects.Add(obj); obj.transform.position = new Vector3(x, 0, 2);
        var stats = obj.GetComponent<EnemyStats>(); stats.maxHP = stats.currentHP = hp;
        return stats;
    }
    static void Advance(float time) => typeof(CleanerSpriteAnimator).GetMethod("UpdateSkillAnimation", BindingFlags.Instance | BindingFlags.NonPublic)
        .Invoke(animator, new object[] { time });
    static GameObject Make(string name) { var obj = new GameObject(name); objects.Add(obj); return obj; }
    static void Cleanup()
    {
        foreach (var obj in objects) if (obj != null) Object.DestroyImmediate(obj);
        objects.Clear();
    }
    static void Require(bool condition, string text)
    {
        if (!condition) throw new Exception(text);
        checks++; Debug.Log("[SkillEffectValidation] PASS " + text);
    }
    static void Finish(bool success, string text)
    {
        SessionState.SetBool(Key, false); EditorApplication.update -= Poll;
        Debug.Log("[SkillEffectValidation] " + (success ? "SUCCESS " : "FAIL ") + text);
        EditorApplication.Exit(success ? 0 : 1);
    }
}
