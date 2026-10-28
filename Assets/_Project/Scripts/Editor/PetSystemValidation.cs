using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Run in an isolated batch project. Never reads or writes real player progress.
[InitializeOnLoad]
public static class PetSystemValidation
{
    const string Key = "RCG.PetSystemValidation";
    static int phase, frames, checks, motionIndex;
    static bool polling;
    static double deadline;
    static PetManager pets;
    static PlayerStats stats;
    static PetCollectionUI window;
    static ContentPopupUI popup;
    static Canvas canvas;
    static Camera camera;
    static string Output => Environment.GetEnvironmentVariable("RCG_PET_VALIDATION_OUTPUT") ?? Path.GetFullPath("Logs/PetValidation");
    static PetSystemValidation() { if (SessionState.GetBool(Key, false)) Listen(); }
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true); Listen(); EditorApplication.isPlaying = true;
    }
    static void Listen()
    {
        deadline = EditorApplication.timeSinceStartup + 150;
        EditorApplication.update -= Poll; EditorApplication.update += Poll;
    }
    static void Check(bool valid, string description)
    { if (!valid) throw new Exception(description); checks++; }
    static void Near(float actual, float expected, string description) => Check(Mathf.Abs(actual - expected) < .001f, description + ": " + actual);
    static void Poll()
    {
        // Resource/shader imports may pump EditorApplication.update recursively.
        // A second fixture used to leave a stationary duplicate over every animation capture.
        if (polling) return;
        polling = true;
        try { PollFrame(); } finally { polling = false; }
    }
    static void PollFrame()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Finish(false, "Timeout"); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (phase == 0)
            {
                CheckCombat(); BuildUI(); Time.timeScale = 0; phase = 1; frames = 0; return;
            }
            if (++frames < 8) return;
            frames = 0;
            if (phase == 1)
            {
                CheckTexts(); Capture("01-attack.png");
                window.SelectFamily(PetFamily.Defense); phase = 2;
            }
            else if (phase == 2)
            {
                Click("Equip");
                Check(pets.Collection.equippedId == "sponge_0", "UI equips defense");
                long tokens = pets.Collection.summonTokens;
                Click("Draw");
                Check(pets.Collection.summonTokens == tokens - PetCatalog.DrawCost, "UI draw spends tokens");
                window.SelectFamily(PetFamily.Defense);
                Click("Tier_0"); Click("Enhance");
                Check(pets.Collection.Level("sponge_0") == 1, "UI enhances selected pet");
                Near(stats.PetBonus(PetBuff.Defense), 3.06f, "Enhancement applies to combat");
                long materials = pets.Collection.enhancementMaterial;
                float gold = stats.gold;
                Click("ResetEnhancement");
                Check(pets.Collection.Level("sponge_0") == 0 && pets.Collection.enhancementMaterial == materials + 9, "UI reset refunds 90%");
                Near(stats.gold, gold - 1100, "Reset charges gold");
                Check(!pets.ResetEnhancement("sponge_0"), "Manager prevents double refund");
                phase = 3;
            }
            else if (phase == 3)
            {
                CheckTexts(); Capture("02-defense-reset.png");
                pets.Collection.ownedIds.Remove("soap_9");
                window.SelectFamily(PetFamily.Universal); phase = 4;
            }
            else if (phase == 4)
            {
                Click("Tier_9"); phase = 5;
            }
            else if (phase == 5)
            {
                Check(!FindButton("Equip").interactable, "Locked form cannot equip");
                CheckTexts(); Capture("03-universal-preview.png");
                popup.ContentRoot.GetComponentInChildren<ScrollRect>().verticalNormalizedPosition = 0;
                phase = 6;
            }
            else if (phase == 6)
            {
                Capture("04-universal-effects.png");
                ((RectTransform)canvas.transform).sizeDelta = new Vector2(750, 1334);
                camera.orthographicSize = 667;
                window.SelectFamily(PetFamily.Resource); phase = 7;
            }
            else if (phase == 7)
            {
                CheckTexts(); Capture("05-compact-resource.png", 750, 1334);
                PrepareMotionCapture(); phase = 8;
            }
            else if (phase == 8)
            {
                var state = (PetMotionState)(motionIndex / 16);
                int frame = motionIndex % 16;
                Capture($"motion-{state}-{frame:00}.png", 960, 540);
                if (motionIndex == 0) Capture("06-world-companion.png", 960, 540);
                if (motionIndex == 6) Capture("09-pet-idle-blink.png", 960, 540);
                motionIndex++;
                if (motionIndex == 48) Finish(true, "PASS " + checks + " runtime/UI checks");
                else SetMotionCapture();
            }
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }
    static void CheckCombat()
    {
        // Enter-play/domain reload can retain a cloned fixture. Reset only our batch-owned object.
        foreach (var old in Object.FindObjectsByType<PetManager>(FindObjectsSortMode.None))
            if (old.name == "Pet test player") Object.DestroyImmediate(old.gameObject);
        var player = new GameObject("Pet test player"); stats = player.AddComponent<PlayerStats>();
        pets = player.AddComponent<PetManager>();
        var data = PetCollection.NewGame();
        foreach (var p in PetCatalog.All) data.Grant(p.Id);
        data.version = 2; data.Equip("duster_9"); pets.Restore(data);
        Near(stats.GetFinalAttackPower(), 6.5f, "Attack buff");
        Near(stats.GetFinalAttackSpeed(), 1.15f, "Speed buff");
        Near(stats.GetFinalCriticalChance(), 5, "Crit chance");
        Near(stats.GetFinalCriticalDamage(), 130, "Crit damage");
        Near(stats.GetPetCooldownMultiplier(), .9f, "Cooldown reduction");
        stats.currentHP = 50;
        pets.Equip("sponge_9"); Near(stats.currentHP, 70, "HP ratio on switch");
        Near(stats.GetFinalMaxHP(), 140, "MaxHP"); Near(stats.GetFinalDefense(), 6.5f, "Defense");
        Near(stats.GetFinalHPRegen(), 1.5f, "Regeneration");
        stats.TickPetShield(4.9f); Near(stats.PetShield, 0, "Shield waits for interval");
        stats.TickPetShield(.1f); Near(stats.PetShield, 14, "Shield capacity");
        stats.TickPetShield(15); Near(stats.PetShield, 14, "Shield never stacks");
        stats.TakeDamage(26.5f); Near(stats.currentHP, 66, "Reduction then shield absorption");
        Near(stats.PetShield, 0, "Shield consumed");
        stats.TickPetShield(5); Near(stats.PetShield, 14, "Shield refills");
        pets.Equip("recycler_9"); Near(stats.PetShield, 0, "Shield removed on swap");
        Near(stats.GetGoldGainMultiplier(), 1.4f, "Gold multiplier"); Near(stats.GetExpGainMultiplier(), 1.4f, "Exp multiplier");
        Near(stats.GetEquipmentDropChance(5), 7.5f, "Drop chance relative scaling");
        Near(stats.GetEquipmentDropChance(100), 100, "Drop capped"); Near(stats.GetSpecialCurrencyGainMultiplier(), 1.3f, "Reserved currency hook");
        pets.Equip("vacuum_9");
        var enemyObject = new GameObject("Boss damage test"); enemyObject.SetActive(false);
        var enemy = enemyObject.AddComponent<EnemyStats>();
        enemy.isBoss = true; enemy.defenseRate = 20;
        Near(enemy.CalculatePlayerDamage(stats, 100, 0), 144, "Boss damage then defense");
        enemy.isBoss = false; Near(enemy.CalculatePlayerDamage(stats, 100, 0), 80, "Normal enemy unchanged");
        pets.Equip("soap_9"); Near(stats.GetPetCooldownMultiplier(), .96f, "Universal lower CDR");
        Near(stats.GetBossDamageMultiplier(true), 1.32f, "Universal boss bonus");
        stats.currentHP = 0; pets.Equip("sponge_9"); stats.TickPetShield(5);
        Near(stats.currentHP, 0, "Equip cannot resurrect"); Near(stats.PetShield, 0, "No shield recharge while dead");
        pets.Equip(""); Near(stats.GetFinalAttackPower(), 5, "Unequip removes attack");
        Near(stats.GetFinalMaxHP(), 100, "Unequip removes HP");
        string json = JsonUtility.ToJson(data);
        var roundtrip = JsonUtility.FromJson<PetCollection>(json); roundtrip.Normalize();
        Check(roundtrip.ownedIds.Count == 50 && roundtrip.version == 3, "JSON roundtrip");
        var legacy = JsonUtility.FromJson<PetCollection>("{\"version\":1,\"ownedIds\":[\"sprout\",\"aurora\"],\"equippedId\":\"aurora\"}");
        legacy.Normalize(); Check(legacy.equippedId == "soap_9", "Legacy JSON migration");
        foreach (var pet in PetCatalog.All)
        {
            var sprite = PetArtwork.Get(pet);
            Check(sprite != null && sprite.rect.width > 100 && sprite.rect.height > 100, "Artwork " + pet.Id);
        }
        var follower = player.GetComponent<PetFollower>();
        Check(player.GetComponents<PetFollower>().Length == 1 && player.GetComponents<PetManager>().Length == 1, "One manager and follower per player");
        Check(player.transform.Cast<Transform>().Count(t => t.name == "PetCompanion") == 1, "One world companion object");
        Check(follower != null && !follower.Visual.enabled, "Unequip hides world companion");
        pets.Equip("duster_0");
        Check(follower.Visual.enabled && follower.Animator.SourceSprite != null, "Equip shows companion");
        Check(follower.Visual.GetComponent<Collider>() == null, "Companion is not a combat target");
        foreach (var pet in PetCatalog.All)
        {
            var world = PetArtwork.GetWorld(pet);
            Check(world != null && world.name == pet.Id + "_world", "World uses correct catalogue pet " + pet.Id);
            Near(world.pivot.y, 0, "Foot pivot " + pet.Id);
            Check(world.texture.GetPixels().Any(c => c.a == 0), "Transparent backdrop " + pet.Id);
            pets.Equip(pet.Id);
            var poses = PetSpriteAnimation.Get(pet);
            Check(poses != null && poses.Length == 20, "Four idle and sixteen movement poses " + pet.Id);
            Check(follower.Animator.SourceSprite == poses[0], "Equipped species and tier atlas " + pet.Id);
            Check(follower.Visual.GetComponent<MeshFilter>() == null, "No deformation mesh " + pet.Id);
            float floor = follower.Visual.transform.localPosition.y;
            for (int state = 0; state < 3; state++)
            {
                var motion = (PetMotionState)state;
                for (int frame = 0; frame < PetSpriteAnimation.FrameCount(motion); frame++)
                {
                    float seconds = state == 0 ? new[] { 0, 2.7f, 2.85f, 3f }[frame]
                        : (frame + .1f) / 8 * PetSpriteAnimator.CycleDuration(motion);
                    follower.SampleMotion(motion, seconds);
                    Check(follower.Visual.sprite == poses[PetSpriteAnimation.FrameOffset(motion) + frame], "Sprite flipbook selection " + pet.Id);
                    Near(follower.Visual.transform.localPosition.y, floor, "Fixed ground anchor " + pet.Id);
                    Check(follower.Visual.transform.localScale == Vector3.one * (.78f * .8f), "Eighty percent size without scale animation " + pet.Id);
                    Check(follower.Visual.sprite.texture.filterMode == FilterMode.Point, "Point sampled pixels " + pet.Id);
                }
            }
            Check(poses.Select(p => p.rect).Distinct().Count() == 20, "Distinct atlas cells " + pet.Id);
            follower.SampleMotion(PetMotionState.Walk, .4f);
            follower.Animator.Advance(PetMotionState.Run, .001f, true, true);
            Check(follower.Animator.FrameIndex == PetSpriteAnimation.FrameOffset(PetMotionState.Run), "Enter hop at ready pose " + pet.Id);
            Check(follower.IsRunning && !follower.Animator.EffectsVisible, "Running hides idle effects " + pet.Id);
            follower.Animator.Advance(PetMotionState.Idle, .01f, true, true);
            Check(follower.Animator.FrameIndex == 0 && follower.Animator.EffectsVisible, "Stop on open-eye idle " + pet.Id);
            var pausedPose = follower.Visual.sprite;
            follower.Animator.Advance(PetMotionState.Run, 0, true, true);
            Check(follower.Visual.sprite == pausedPose, "Pause freezes sprite " + pet.Id);


        }
        CheckPlaybackCadence(follower.Animator);
        CheckHopLoopSeams();
        CheckScaledAtlases();
        Check(PetPixelArt.MaterialIcon != null, "Original enhancement material icon");
        var ledger = PetCollection.NewGame(); ledger.enhancementMaterial = 100;
        ledger.Enhance("duster_0", 0, out _); ledger.Enhance("duster_0", .999, out _);
        ledger = JsonUtility.FromJson<PetCollection>(JsonUtility.ToJson(ledger)); ledger.Normalize();
        Check(ledger.Level("duster_0") == 1 && ledger.Enhancement("duster_0").spent == 26 && ledger.enhancementMaterial == 74 && ledger.RefundFor("duster_0") == 23, "JSON preserves success, failure spend and refund");
        ledger.Enhancement("duster_0").level = 150;
        ledger = JsonUtility.FromJson<PetCollection>(JsonUtility.ToJson(ledger)); ledger.Normalize();
        Check(ledger.Level("duster_0") == 150, "JSON retains uncapped enhancement");
        Object.Destroy(enemyObject);
        pets.Restore(PetCollection.NewGame()); pets.RewardStage(1, 40);
        pets.Collection.Grant("sponge_0"); pets.Collection.enhancementMaterial = 100;
        stats.gold = 25000; stats.currentHP = stats.GetFinalMaxHP();
    }
    static void CheckHopLoopSeams()
    {
        for (int tier = 0; tier < PetCatalog.TierCount; tier++)
        {
            // Runtime atlases are intentionally not CPU-readable. Decode the source
            // only in this batch validator, then verify the actual sprite geometry.
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            image.LoadImage(File.ReadAllBytes($"Assets/_Project/Resources/Pets/Animation/tier-{tier}.png"));
            foreach (var pet in PetCatalog.All.Where(p => p.Tier == tier))
            {
                var poses = PetSpriteAnimation.Get(pet);
                var first = poses[12]; var last = poses[19];
                Color[] Pixels(Sprite sprite)
                {
                    var r = sprite.rect;
                    return image.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height);
                }
                var opening = Pixels(first);
                Check(opening.SequenceEqual(Pixels(last)), "Exact first/last hop drawing and position " + pet.Id);
                Check(first.pivot == last.pivot && first.pixelsPerUnit == last.pixelsPerUnit,
                    "Exact first/last hop world geometry " + pet.Id);
                Check(!opening.SequenceEqual(Pixels(poses[15])), "Hop contains a distinct airborne pose " + pet.Id);
            }
            Object.DestroyImmediate(image);
        }
    }
    static void CheckPlaybackCadence(PetSpriteAnimator animator)
    {
        const int offset = 12;
        float frameDuration = PetSpriteAnimator.CycleDuration(PetMotionState.Run) / 8;
        // Continuous playback, not isolated Sample calls: cover multiple wraps at
        // each common refresh rate, including exact frame-boundary timestamps.
        foreach (int refresh in new[] { 30, 60, 120 })
        {
            int ticksPerPose = refresh / 15;
            animator.Sample(PetMotionState.Run, 0, true, true);
            for (int tick = 1; tick <= ticksPerPose * 8 * 6; tick++)
            {
                animator.Advance(PetMotionState.Run, 1f / refresh, true, true);
                Check(animator.FrameIndex == offset + (tick / ticksPerPose) % 8,
                    "Uniform run cadence through loop seam at " + refresh + "Hz tick " + tick);
            }
        }
        for (int frame = 0; frame < 8; frame++)
        {
            animator.Sample(PetMotionState.Run, (frame + .25f) * frameDuration, true, true);
            animator.Advance(PetMotionState.Run, .4f, true, true);
            int next = offset + (frame + 1) % 8;
            Check(animator.FrameIndex == next, "Hitch advances one pose, including loop seam " + frame);
            animator.Advance(PetMotionState.Run, frameDuration * .25f, true, true);
            Check(animator.FrameIndex == next, "Hitch does not queue accelerated catch-up " + frame);
        }
        int paused = animator.FrameIndex;
        foreach (float delta in new[] { 0f, -.1f, float.NaN, float.PositiveInfinity })
        {
            animator.Advance(PetMotionState.Run, delta, true, true);
            Check(animator.FrameIndex == paused, "Paused or invalid delta cannot disrupt the clock");
        }
        animator.Sample(PetMotionState.Idle, 0, true, true);
    }
    static void CheckScaledAtlases()
    {
        for (int tier = 0; tier < PetCatalog.TierCount; tier++)
        {
            string path = $"Assets/_Project/Resources/Pets/Animation/tier-{tier}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Check(importer.GetDefaultPlatformTextureSettings().maxTextureSize >= 4096, "Atlas import keeps full size " + tier);
            var android = importer.GetPlatformTextureSettings("Android");
            Check(!android.overridden || android.maxTextureSize >= 4096, "Android does not truncate atlas " + tier);
            var atlas = Resources.Load<Texture2D>("Pets/Animation/tier-" + tier);
            Check(atlas.width == 3840 && atlas.height == 960, "Imported atlas dimensions " + tier);
        }
        var create = typeof(PetSpriteAnimation).GetMethod("CreateFrames", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        // Exercise the actual sprite creation path with the dimensions produced by 2048/1024
        // import limits, including non-integer height rounding. These used to return no poses.
        foreach (var size in new[] { new Vector2Int(2048, 512), new Vector2Int(1024, 256) })
        {
            var scaled = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
            foreach (var pet in PetCatalog.All)
            {
                var normal = PetSpriteAnimation.Get(pet);
                var poses = (Sprite[])create.Invoke(null, new object[] { pet, scaled });
                Check(poses != null && poses.Length == 20, "Scaled atlas still provides poses " + pet.Id);
                for (int index = 0; index < poses.Length; index++)
                {
                    var pose = poses[index];
                    Check(pose.rect.xMin >= 0 && pose.rect.yMin >= 0 && pose.rect.xMax <= size.x && pose.rect.yMax <= size.y,
                        "Scaled pose stays inside loaded texture " + pose.name);
                    Check(Mathf.Abs(pose.bounds.size.y - normal[index].bounds.size.y) <= 1f / pose.pixelsPerUnit + .0001f,
                        "Scaled atlas preserves world size " + pose.name);
                    Object.DestroyImmediate(pose);
                }
            }
            Object.DestroyImmediate(scaled);
        }
    }
    static void BuildUI()
    {
        canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080, 1920);
        camera = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
        camera.transform.position = new Vector3(0, 0, -1000); camera.orthographic = true; camera.orthographicSize = 960;
        camera.nearClipPlane = .1f; camera.farClipPlane = 2000; camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.035f, .09f, .065f); camera.enabled = false;
        canvas.worldCamera = camera;
        var host = PixelWorkshopTheme.Rect("ContentHost", canvas.transform); PixelWorkshopTheme.Stretch(host);
        popup = host.gameObject.AddComponent<ContentPopupUI>();
        window = canvas.gameObject.AddComponent<PetCollectionUI>(); window.Open(pets, popup);
    }
    static Button FindButton(string name) => popup.ContentRoot.GetComponentsInChildren<Button>().First(b => b.name == name);
    static void Click(string name) { var b = FindButton(name); Check(b.interactable, "Interactable " + name); b.onClick.Invoke(); }
    static void CheckTexts()
    {
        Canvas.ForceUpdateCanvases();
        foreach (var t in popup.ContentRoot.GetComponentsInChildren<TMP_Text>())
        { t.ForceMeshUpdate(); Check(!t.isTextTruncated, "Text fits " + t.name + ": " + t.text); }
    }
    static void Capture(string name, int width = 1080, int height = 1920)
    {
        Directory.CreateDirectory(Output);
        var rt = new RenderTexture(width, height, 24);
        var old = RenderTexture.active;
        rt.Create(); RenderTexture.active = rt; GL.Clear(true, true, camera.backgroundColor); RenderTexture.active = old;
        camera.targetTexture = rt; camera.aspect = (float)width / height;
        Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = rt;
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
        File.WriteAllBytes(Path.Combine(Output, name), image.EncodeToPNG());
        RenderTexture.active = old; camera.targetTexture = null;
        Object.DestroyImmediate(image); rt.Release(); Object.DestroyImmediate(rt);
    }
    static void PrepareMotionCapture()
    {
        canvas.gameObject.SetActive(false);
        pets.Equip("duster_0");
        pets.gameObject.AddComponent<CleanerSpriteAnimator>();
        var follower = pets.GetComponent<PetFollower>();
        follower.SendMessage("LateUpdate");
        var playerVisual = pets.transform.Find("CleanerVisual").GetComponent<SpriteRenderer>();
        float floor = follower.Visual.transform.localPosition.y;
        playerVisual.sprite = Resources.Load<Sprite>("Characters/FormalCleaner/basicAttack/frame_006");
        follower.SendMessage("LateUpdate");
        Near(follower.Visual.transform.localPosition.y, floor, "Attack canvas cannot change pet height");
        Near(floor, CleanerSpriteAnimator.FootBaseline, "Player and pet share authored floor");
        playerVisual.sprite = Resources.Load<Sprite>("Characters/FormalCleaner/walk/frame_000");
        stats.currentHP = stats.GetFinalMaxHP();
        camera.transform.position = new Vector3(-.35f, -.05f, -10); camera.orthographicSize = .9f;
        Check(Object.FindObjectsByType<PetManager>(FindObjectsSortMode.None).Length == 1, "One player fixture, no overlapping static duplicate");
        motionIndex = 0; SetMotionCapture();
    }
    static void SetMotionCapture()
    {
        var state = (PetMotionState)(motionIndex / 16);
        int frame = motionIndex % 16;
        float seconds = state == PetMotionState.Idle ? 2.6f + frame * .03f : (frame + .1f) / 16f * PetSpriteAnimator.CycleDuration(state);
        pets.GetComponent<PetFollower>().SampleMotion(state, seconds);
    }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false); EditorApplication.update -= Poll;
        Directory.CreateDirectory(Output); File.WriteAllText(Path.Combine(Output, "runtime-results.txt"), message);
        Debug.Log(message); EditorApplication.Exit(success ? 0 : 1);
    }
}
