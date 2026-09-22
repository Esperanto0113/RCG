using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ChapterOriginalArtValidation
{
    [MenuItem("RCG/Validate All Chapter Original Art")]
    public static void Run() => Validate(false);
    public static void RunAvailable() => Validate(true);
    static void Validate(bool partial)
    {
        int monsters = 0, backgrounds = 0;
        var enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Enemy.prefab"));
        try
        {
            var animator = enemy.GetComponent<EnemySpriteAnimator>();
            if (enemy.transform.Find("EnemyVisual") == null) Invoke(animator, "Awake");
            var body = enemy.transform.Find("EnemyVisual").GetComponent<SpriteRenderer>();
            for (int chapter = 0; chapter <= 15; chapter++)
            {
                foreach (EncounterMode mode in Enum.GetValues(typeof(EncounterMode)))
                {
                    if (chapter == 0 && mode != EncounterMode.Promotion) continue;
                    var background = ChapterArtLibrary.Background(chapter, mode);
                    if (partial && background == null) continue;
                    Require(background != null, ChapterArtLibrary.BackgroundKey(chapter, mode));
                    Require(background.width > background.height && background.width >= 1024, "Panoramic original background");
                    backgrounds++;
                }
                int roles = chapter == 0 ? 1 : 6;
                for (int role = 0; role < roles; role++)
                {
                    bool last = chapter == 0 || role >= 3;
                    EncounterMode mode = chapter == 0 || role == 5 ? EncounterMode.Promotion : role == 4 ? EncounterMode.ChapterBoss : EncounterMode.Normal;
                    int index = last ? 99 : role;
                    var sprite = ChapterArtLibrary.Monster(chapter, mode, index, last);
                    if (partial && sprite == null) continue;
                    Require(sprite != null, ChapterArtLibrary.MonsterKey(chapter, mode, index, last));
                    var kind = last ? mode == EncounterMode.Normal ? EnemySpriteAnimator.MonsterKind.Elite : EnemySpriteAnimator.MonsterKind.Boss : EnemySpriteAnimator.MonsterKind.Dust;
                    animator.Configure(kind);
                    animator.SetOriginalArtwork(sprite);
                    Require(animator.HasOriginalArtwork && (body.sprite == sprite || animator.OwnsCurrentFrame), "Original applied");
                    Require(body.color == Color.white, "Original colors are not chapter-tinted");
                    float bottom = float.MaxValue;
                    foreach (Vector2 vertex in sprite.vertices)
                        bottom = Mathf.Min(bottom, body.transform.localPosition.y + vertex.y * body.transform.localScale.y);
                    if (!animator.HasFrameAnimation) Require(Mathf.Abs(bottom + .5f) < .001f, "Transparent padding does not move feet");
                    animator.PlayAttack(enemy.transform.position + Vector3.left);
                    Invoke(animator, "Advance", .24f);
                    Require(body.sprite == sprite || animator.OwnsCurrentFrame, "Attack retains identity");
                    animator.PlayHit();
                    Require(body.sprite == sprite || animator.OwnsCurrentFrame, "Hit retains identity");
                    animator.PlayDeath();
                    Invoke(animator, "Advance", .25f);
                    Require(animator.DeathComplete, "Original art death completes");
                    monsters++;
                }
            }
            if (!partial) Require(monsters == 91 && backgrounds == 46, "All reachable art slots covered");
            Debug.Log($"PASS original chapter art: {monsters} unique monster slots, {backgrounds} original backgrounds; pose, alpha mesh baseline and death checks");
        }
        finally { Object.DestroyImmediate(enemy); }
    }
    static void Invoke(object target, string method, params object[] args) => target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, args);
    static void Require(bool value, string name) { if (!value) throw new Exception("Chapter art validation: " + name); }
}
