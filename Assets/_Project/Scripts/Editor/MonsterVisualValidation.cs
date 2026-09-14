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
            animator.PlayAttack(enemy.transform.position + Vector3.left);
            Set(animator, "attackTime", EnemySpriteAnimator.AttackImpactTime);
            Invoke(animator, "Update");
            Require(body.transform.localPosition.x < -0.2f, "Attack lunges toward target");
            animator.CancelAttack();
            Set(animator, "hitTime", 0.275f);
            Invoke(animator, "Update");
            Require(body.color.a < 1f, "Hit blinks transparent");
            Set(animator, "hitTime", 0f);
            Invoke(animator, "Update");
            Require(body.color.a == 1f, "Hit restores opacity");
            animator.PlayDeath();
            Set(animator, "deathTime", 0.4f);
            Invoke(animator, "Update");
            Require(body.transform.localScale.y < body.transform.localScale.x, "Death collapses");
            Set(animator, "deathTime", 1f);
            Invoke(animator, "Update");
            Require(animator.DeathComplete && body.color.a == 0f, "Death completes invisible");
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
