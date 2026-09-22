using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class MonsterVisualValidation
{
    // -executeMethod MonsterVisualValidation.RunAll (omit -quit for play-mode checks).
    public static void RunAll()
    {
        Run();
        CombatSkillValidation.Run();
    }

    // Batch-mode resource/pose checks; does not edit scenes or player saves.
    [MenuItem("RCG/Validate Monster Animations")]
    public static void Run()
    {
        GameObject enemy = null;
        try
        {
            enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Enemies/Enemy.prefab"));
            var stats = enemy.GetComponent<EnemyStats>();
            Invoke(stats, "Awake");
            var animator = enemy.GetComponent<EnemySpriteAnimator>();
            if (enemy.transform.Find("EnemyVisual") == null) Invoke(animator, "Awake");
            var body = enemy.transform.Find("EnemyVisual").GetComponent<SpriteRenderer>();
            Require(!enemy.GetComponent<MeshRenderer>().enabled, "Legacy quad hidden");
            Require(enemy.GetComponentsInChildren<SpriteRenderer>().Length == 1,
                "Exactly one sprite renderer per enemy");
            Require(body.spriteSortPoint == SpriteSortPoint.Pivot,
                "Overlap sorting uses the planted root");
            foreach (EnemySpriteAnimator.MonsterKind kind in Enum.GetValues(typeof(EnemySpriteAnimator.MonsterKind)))
            {
                animator.Configure(kind);
                Require(body.sprite != null, kind + " sprite loads");
                Require(body.sprite.texture.alphaIsTransparency, kind + " alpha import");
                float bottom = float.MaxValue, top = float.MinValue;
                foreach (Vector2 vertex in body.sprite.vertices)
                {
                    float y = body.transform.TransformPoint(vertex).y;
                    bottom = Mathf.Min(bottom, y);
                    top = Mathf.Max(top, y);
                }
                Require(Mathf.Abs(top - bottom - 0.92f * ((int)kind + 1)) < 0.001f,
                    kind + " visible height matches 1x / 2x / 3x");
                Require(Mathf.Abs(bottom - (enemy.transform.position.y - 0.5f)) < 0.001f,
                    kind + " feet remain grounded after scaling");
            }
            enemy.AddComponent<EliteMonster>().ApplyTo(stats);
            Require(animator.Kind == EnemySpriteAnimator.MonsterKind.Elite, "Elite selects grime");
            enemy.AddComponent<BossMonster>().ApplyTo(stats);
            Require(animator.Kind == EnemySpriteAnimator.MonsterKind.Boss && stats.isBoss, "Boss selects filth");
            foreach (EnemySpriteAnimator.MonsterKind kind in Enum.GetValues(typeof(EnemySpriteAnimator.MonsterKind)))
            {
                animator.Configure(kind);
                Vector3 position = body.transform.localPosition, scale = body.transform.localScale;
                var seen = new System.Collections.Generic.HashSet<Sprite>();
                bool stableRoot = true, stableTint = true;
                for (float time = 0f; time < 1.8f; time += 1f / 120f)
                {
                    Set(animator, "clock", time);
                    Advance(animator, 0f);
                    seen.Add(body.sprite);
                    stableRoot &= body.transform.localPosition == position && body.transform.localScale == scale &&
                        body.transform.localRotation == Quaternion.identity;
                    stableTint &= body.color == Color.white;
                }
                Require(seen.Count == 12, kind + " twelve coherent idle drawings");
                Require(stableRoot && stableTint, kind + " idle keeps root and display color fixed");
                Set(animator, "clock", 0f);
                Advance(animator, 0f);
                Sprite neutral = body.sprite;
                animator.PlayAttack(enemy.transform.position + Vector3.left);
                Require(body.sprite == neutral, kind + " attack starts from neutral drawing");
                Require(!body.flipX, kind + " faces left");
                Advance(animator, EnemySpriteAnimator.AttackImpactTime - 0.001f);
                Sprite windup = body.sprite;
                Advance(animator, 0.001f);
                Require(body.sprite != windup && body.sprite.name.EndsWith("_attack_5"),
                    kind + " impact drawing matches damage boundary");
                Require(body.transform.localPosition == position && body.transform.localScale == scale,
                    kind + " attack articulates without moving root");
                animator.CancelAttack();
                Require(body.sprite.name.Contains("idle"), kind + " cancel restores idle immediately");
                animator.PlayAttack(enemy.transform.position + Vector3.right);
                Require(body.flipX, kind + " faces right");
                Advance(animator, 0.7f);
                Require(body.sprite.name.Contains("idle"), kind + " recovery finishes");
                Require(body.sprite == neutral, kind + " attack recovery joins first idle drawing");
                animator.PlayAttack(enemy.transform.position + Vector3.left);
                seen.Clear();
                for (int step = 0; step < 80; step++)
                {
                    Advance(animator, 1f / 120f);
                    seen.Add(body.sprite);
                }
                Require(seen.Count == 13, kind + " twelve coherent attack drawings plus neutral are visible");
                Advance(animator, 0.1f);
                animator.PlayHit();
                Advance(animator, 0.04f);
                Require(body.color.a == 1f, kind + " hit never makes the body transparent");
                bool opaque = true;
                for (int tick = 0; tick < 24; tick++)
                {
                    Advance(animator, 0.005f);
                    opaque &= body.color.a == 1f;
                }
                Advance(animator, 0.2f);
                Require(opaque && body.color == Color.white, kind + " hit stays opaque and restores neutral color");
                animator.PlayDeath();
                Vector3 root = enemy.transform.position;
                Advance(animator, 0.015f);
                Require(body.color.a == 1f && body.transform.localScale.x > scale.x,
                    kind + " body squashes briefly before splashing");
                Sprite remains = body.sprite;
                Advance(animator, 0.02f);
                var pieces = Array.FindAll(enemy.GetComponentsInChildren<SpriteRenderer>(), r => r != body);
                Require(pieces.Length == 12 && Array.TrueForAll(pieces, r => r.enabled) && body.color.a == 0f,
                    kind + " splash replaces body with twelve droplets");
                Require(Array.TrueForAll(pieces, r => r.sprite == pieces[0].sprite &&
                    r.transform.localScale.x == r.transform.localScale.y && r.sprite.rect.width == 8f &&
                    r.sprite.texture.filterMode == FilterMode.Point),
                    kind + " splash uses eight-pixel sprites with square texels and point filtering");
                Vector3 firstPosition = pieces[0].transform.localPosition;
                Sprite firstSplashFrame = pieces[0].sprite;
                animator.PlayAttack(enemy.transform.position + Vector3.left);
                animator.CancelAttack();
                animator.PlayHit();
                animator.PlayDeath();
                Require(body.sprite == remains, kind + " death cannot be interrupted by attack");
                Advance(animator, 0.1f);
                Require(!animator.DeathComplete && pieces[0].transform.localPosition != firstPosition &&
                    pieces[0].color.a == 1f && pieces[0].sprite != firstSplashFrame && enemy.transform.position == root,
                    kind + " pixel droplets scatter and change silhouette while gameplay root stays fixed");
                Require(Array.TrueForAll(pieces, r =>
                    Mathf.Abs(Mathf.DeltaAngle(r.transform.localEulerAngles.z,
                        Mathf.Round(r.transform.localEulerAngles.z / 90f) * 90f)) < 0.01f),
                    kind + " splash keeps pixel edges axis aligned");
                Advance(animator, 0.104f);
                Require(!animator.DeathComplete, kind + " splash remains active just before 0.24 seconds");
                Advance(animator, 0.002f);
                Require(animator.DeathComplete && body.color.a == 0f && Array.TrueForAll(pieces, r => !r.enabled),
                    kind + " death completes invisible at 0.24 seconds");
                animator.Configure(kind);
                Require(enemy.GetComponentsInChildren<SpriteRenderer>().Length == 1 &&
                    body.color.a == 1f && body.transform.localScale == scale,
                    kind + " reconfiguration cleans up droplets and restores body");
            }
            Debug.Log("[MonsterVisualValidation] SUCCESS");
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            throw;
        }
        finally
        {
            if (enemy != null) Object.DestroyImmediate(enemy);
        }
    }

    static void Advance(EnemySpriteAnimator target, float dt) => typeof(EnemySpriteAnimator).GetMethod("Advance",
        BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, new object[] { dt });
    static void Invoke(object target, string method) => target.GetType().GetMethod(method,
        BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    static void Set(object target, string field, object value) => target.GetType().GetField(field,
        BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    static void Require(bool value, string message)
    {
        if (!value) throw new Exception(message);
        Debug.Log("[MonsterVisualValidation] PASS " + message);
    }
}
