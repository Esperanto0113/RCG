#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Object = UnityEngine.Object;

// Run in an isolated clone: -batchmode -executeMethod RevisedSkillsValidation.Run (no -quit).
[InitializeOnLoad]
public static class RevisedSkillsValidation
{
    const string Key = "RCG.RevisedSkillsValidation";
    static readonly List<GameObject> objects = new List<GameObject>();
    static int checks;
    static double deadline;
    static SkillCatalog catalog;
    static PlayerSkillManager skills;
    static PlayerStats player;
    static CleanerSpriteAnimator animator;
    static Canvas previewCanvas;
    static int phase;
    static RevisedSkillsValidation() { if (SessionState.GetBool(Key, false)) Start(); }
    public static void Run()
    {
        if (!Application.isBatchMode) throw new Exception("Batch only");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true); Start(); EditorApplication.isPlaying = true;
    }
    static void Start() { deadline = EditorApplication.timeSinceStartup + 120; EditorApplication.update -= Poll; EditorApplication.update += Poll; }
    static void Poll()
    {
        if (EditorApplication.isCompiling || !EditorApplication.isPlaying)
        { if (EditorApplication.timeSinceStartup > deadline) Finish(false, "Timeout"); return; }
        try
        {
            if (phase == 0) { CheckAll(); CheckTreeUI(); phase = 1; return; }
            if (++phase < 4) return;
            CaptureTree();
            Finish(true, "PASS " + checks + " revised skill checks");
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }
    static void Finish(bool ok, string text)
    {
        Debug.Log("[RevisedSkillsValidation] " + text);
        SessionState.SetBool(Key, false); EditorApplication.update -= Poll; Cleanup(); EditorApplication.Exit(ok ? 0 : 1);
    }
    static void Require(bool value, string text) { if (!value) throw new Exception(text); checks++; }
    static void Near(float a, float b, string text) => Require(Mathf.Abs(a-b) < .05f, text + ": " + a + " != " + b);
    static void Cleanup() { foreach (var o in objects) if (o != null) Object.DestroyImmediate(o); objects.Clear(); }
    static void Fresh()
    {
        Cleanup();
        var o = new GameObject("Revised skill test player", typeof(PlayerStats), typeof(PlayerSkillManager)); objects.Add(o); o.tag = "Player";
        player = o.GetComponent<PlayerStats>(); player.baseAttackPower = 100; player.criticalChance = 0; player.criticalDamage = 100; player.baseHPRegen = 0;
        player.currentHP = player.GetFinalMaxHP();
        skills = o.GetComponent<PlayerSkillManager>(); skills.catalog = catalog; skills.persistLoadout = false; skills.DevelopmentNoCooldown = true; skills.EnsureInitialized();
        animator = o.GetComponent<CleanerSpriteAnimator>();
    }
    static EnemyStats Enemy(float x = 1, float hp = 10000)
    {
        var o = new GameObject("Revised enemy"); objects.Add(o); o.tag = "Enemy"; o.transform.position = new Vector3(x,0,0);
        var e = o.AddComponent<EnemyStats>(); e.maxHP = e.currentHP = hp; return e;
    }
    static void Advance(float t) => typeof(CleanerSpriteAnimator).GetMethod("UpdateSkillAnimation", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(animator, new object[] {t});
    static void Cast(string id)
    {
        Require(skills.DevelopmentCast(id), "Cast " + id);
        Require(skills.IsCasting && !skills.DevelopmentCast(id), "Action lock " + id);
        Advance(catalog.Find(id).ActionDuration * .5f);
    }
    static void End() { Advance(animator.SkillTimeRemaining + .001f); Require(!skills.IsCasting, "Action ends"); }
    static void CheckAll()
    {
        catalog = AssetDatabase.LoadAssetAtPath<SkillCatalog>("Assets/_Project/Data/Skills/StarterSkillCatalog.asset");
        Require(catalog != null && catalog.IsValid(out _) && catalog.skills.Count == 26, "26 valid skills");
        foreach (var data in catalog.skills)
        {
            Require(data.motion != null && data.motion.IsValid, "Approved skill animation binding");
            if (data.category == SkillCategory.Sweep)
            {
                Require(data.visualEffect != null && data.visualEffect.IsValid && data.visualEffect.frames.Length == 12,
                    "Approved sweep dust wave binding");
                Require(data.visualEffect.anchor == SkillEffectAnchor.CasterFeet && data.visualEffect.rotationDegrees == 0,
                    "Ground-aligned caster sweep effect");
                var dust = data.visualEffect;
                Near(dust.horizontalScale, .7475f, "Sweep width increased by thirty percent");
                Near(dust.frames[0].bounds.size.x * dust.scale * dust.horizontalScale, 2.99f,
                    "Sweep canvas spans thirty percent beyond the three-enemy footprint");
                Require(dust.FrameAt(0f) == -1 && dust.FrameAt(dust.StartDelay - .001f) == -1,
                    "Sweep effect hidden during windup");
                Require(dust.FrameAt(dust.StartDelay) == 0 && dust.FrameAt(dust.Duration + .001f) == -1,
                    "Delayed sweep starts at first frame and finishes on time");
            }
            Require(data.PlaybackDuration + .00001f >= data.motion.Duration * 1.15f,
                "Do not compress approved motion " + data.skillId + ": " + data.PlaybackDuration);
            Near(data.RecoveryDuration, .25f, "Readable gap between skills");
            Require(data.category != SkillCategory.Wipe ||
                (data.visualEffect != null && data.visualEffect.IsValid && data.visualEffect.frames.Length == 12 &&
                 data.visualEffect.name == "Wipe_PaleDown"), "Descending pale wipe water binding");
            if (data.category == SkillCategory.Spray)
            {
                var water = data.visualEffect;
                Require(water != null && water.IsValid && water.frames.Length == 12 &&
                    water.name == "Spray_WaterColumn", "Approved water column binding");
                Near(water.startProgress, .24f, "Water waits until bottle is aimed");
                Near(water.endProgress, .54f, "Water ends before bottle recovery");
                Require(water.FrameAt(water.StartDelay - .001f) == -1 &&
                    water.FrameAt(water.StartDelay) == 0 && water.FrameAt(water.EndTime) == -1,
                    "Water visibility follows the shooting window");
                Fresh();
                var waterFx = SkillSpriteEffect.Play(water, player.transform, null, 1);
                Require(waterFx != null && !waterFx.Renderer.enabled, "Water initially hidden");
                waterFx.Sample(water.StartDelay + .001f);
                Require(waterFx.Renderer.enabled && waterFx.Renderer.sprite == water.frames[0], "Full column starts immediately");
                Near(waterFx.transform.position.x - player.transform.position.x, .36f, "Water aligns horizontally with nozzle");
                Near(waterFx.transform.position.y - player.transform.position.y, .195f, "Water lowered to requested chest height");
                Near(waterFx.transform.localScale.x, .6f, "Water horizontal length reduced to sixty percent");
                Near(waterFx.transform.localScale.y, .7f, "Water thickness reduced by thirty percent");
                waterFx.Sample(water.EndTime + .001f);
                Require(!waterFx.Renderer.enabled, "No residual water during recovery");
                waterFx.Stop();
            }
            Fresh(); var e = Enemy(); Cast(data.skillId);
            Require(data.damageMultiplier == 0 || e.currentHP < e.maxHP, "Skill deals damage " + data.skillName);
            End();
        }
        Fresh(); var first = Enemy(); var second = Enemy(2); var third=Enemy(3); var fourth=Enemy(4);
        Cast("sweep_intro_frenzy");
        Near(first.currentHP,9760,"Restored 240% total"); Near(second.currentHP,9760,"Restored second target");
        Near(fourth.currentHP,10000,"Restored max three targets"); Require(skills.LastDamageTicks==9,"Three hits per target"); End();
        Fresh(); first=Enemy(1,50); second=Enemy(2,60); third=Enemy(3);
        Cast("sweep_intro_chain"); Require(first.IsDead && second.IsDead,"Restored kill chain"); Near(third.currentHP,9910,"Only unused 90 damage transfers"); End();
        Fresh(); first=Enemy(); second=Enemy(2); Cast("sweep_intro_chain"); Near(second.currentHP,10000,"Restored chain stops on survivor"); End();
        Fresh();
        var saved=new SkillLoadoutData { version=2, earnedTreePoints=new[]{1,1,1}, equippedSkillIds=new[]{"sweep_basic"},
            nodeRanks=new List<SkillNodeRank>{new SkillNodeRank{nodeId="sweep_basic",rank=1}} };
        Require(skills.RestoreLoadout(saved) && skills.GetEquipped(0).skillId=="sweep_basic", "Migration preserves equipped national sweep");
        Require(skills.NodeRank("sweep_intro_combo")==1 && skills.TreePoints(SkillCategory.Sweep)==0,"Migration preserves balance and prerequisites");
        Require(skills.CaptureLoadout().version==4,"Updated save version");
        Fresh(); var enemies = new List<EnemyStats>();
        for(int i=0;i<20;i++) enemies.Add(Enemy(1+i*.65f));
        var other = Enemy(1.1f); other.AssignSpawnGroup(null, 7);
        Cast("sweep_creation");
        Require(skills.LastHitCount == 20, "Hits full group");
        foreach(var e in enemies) Near(e.currentHP,9200,"800% per target");
        Near(other.currentHP,10000,"Other group excluded"); End();
        Fresh(); var target=Enemy(); Cast("sweep_frenzy"); Near(target.currentHP,9520,"Full health bonus"); End();
        target.currentHP=5000; Cast("sweep_serious"); Near(target.currentHP,4550,"Missing health bonus"); End();
        Fresh(); target=Enemy(); target.defenseRate=50; Cast("wipe_combo"); Near(target.currentHP,8080,"60% armor ignore"); End();
        Fresh(); target=Enemy(); Cast("wipe_armor_strip"); End();
        var fx=target.GetComponent<EnemySkillEffects>(); Require(fx.WearCount==2,"Two wear stacks");
        skills.Tick(1); Near(target.currentHP,9610,"Wear damage 90/s without extra minimum per frame");
        Cast("wipe_serious"); End(); Require(fx.WearCount==5,"Five-stack cap");
        Cast("wipe_creation"); Near(target.currentHP,4960,"Burst 2400 + settlement 1800"); Require(fx.WearCount==0,"Wear consumed"); End();
        float hp=target.currentHP; skills.Tick(8); Near(target.currentHP,hp,"No duplicate settlement");
        Fresh(); target=Enemy(); Cast("wipe_armor_strip"); End(); Cast("spray_combo"); End();
        hp=target.currentHP; skills.Tick(1); Near(hp-target.currentHP,126,"Wear vulnerability once");
        Fresh(); target=Enemy(1,1000); Cast("wipe_causality"); Require(target.IsDead,"Normal 20% execute"); End();
        Fresh(); target=Enemy(); target.isBoss=true; target.currentHP=1100; Cast("wipe_causality"); Require(target.IsDead,"Boss 3% execute"); End();
        Fresh(); target=Enemy(); target.isBoss=true; target.currentHP=1200; Cast("wipe_causality"); Require(!target.IsDead,"Boss above threshold survives"); End();
        Fresh(); target=Enemy(); Cast("spray_strong"); End(); Cast("wipe_focus"); Near(target.currentHP,9055,"Wet 35% boosts direct damage");
        Require(target.GetComponent<EnemySkillEffects>().WetRemaining==0,"Wet consumed"); End();
        Fresh(); target=Enemy(); float speed=player.GetFinalAttackSpeed(); Cast("spray_creation"); End();
        Near(player.GetFinalAttackSpeed(),speed*1.3f,"Speed buff"); Near(player.GetFinalCriticalChance(),15,"Crit buff"); Near(player.GetFinalCriticalDamage(),150,"Crit damage buff");
        Cast("spray_frenzy"); End(); Near(player.GetFinalAttackSpeed(),speed*1.3f,"Buff doesn't stack");
        player.currentHP=player.GetFinalMaxHP()*.5f; hp=player.currentHP; skills.Tick(8); Near(player.currentHP-hp,player.GetFinalMaxHP()*.04f,"Four percent healing");
        skills.Tick(4); Near(player.GetFinalAttackSpeed(),speed,"Buff expires");
        Fresh(); target=Enemy(); Cast("spray_detergent"); Require(target.GetComponent<EnemySkillEffects>().AttackReductionPercent==20,"Attack weakness"); End();
        Fresh();
        for(int i=0;i<8;i++) foreach(var kind in new[]{"walk","run"})
        {
            var sprite=Resources.Load<Sprite>($"Characters/FormalCleaner/{kind}/frame_{i:000}");
            Require(sprite!=null && sprite.texture.filterMode==FilterMode.Point,"Imported movement " + kind + i);
            Require(sprite.texture.width==256 && sprite.texture.height==288,"Approved preview frame dimensions " + kind + i);
            Near(sprite.pivot.x,128,"Approved preview horizontal anchor");
            Near(sprite.pivot.y,26f+23f/48f*224f,"Approved preview world foot baseline");
        }
        Require(Resources.LoadAll<Sprite>("Characters/FormalCleaner").Length==58,"16 locomotion, 34 skill and 8 basic attack poses");
        Require(Resources.LoadAll<Sprite>("Characters/Cleaner/basicAttack").Length==0,"Unused attack sprites removed");
        var visual=player.GetComponentInChildren<SpriteRenderer>(); Require(visual.sprite.name=="frame_000","New idle pose");
        var idlePose=visual.sprite;
        int basicHits=0;
        animator.PlayBasicAttack(.9f,()=>basicHits++);
        Require(visual.sprite==Resources.Load<Sprite>("Characters/FormalCleaner/basicAttack/frame_000"),"Basic floor sweep starts");
        Require(animator.ActiveBasicEffect != null && animator.ActiveBasicEffect.Renderer.enabled,"Small basic dust starts separately");
        Near(animator.ActiveBasicEffect.Renderer.sprite.pixelsPerUnit,224f,"Basic dust shares character pixel scale");
        var initialPosition=player.transform.position;
        typeof(CleanerSpriteAnimator).GetField("frameTimer",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(animator,.61f);
        typeof(CleanerSpriteAnimator).GetMethod("UpdateAttackAnimation",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(animator,null);
        Require(basicHits==1 && visual.sprite!=idlePose,"Basic motion retains exactly one damage callback");
        Require(player.transform.position==initialPosition,"Floor sweeping does not move the player root");
        Require(animator.ActiveBasicEffect.Renderer.sprite==animator.ActiveBasicEffect.Data.frames[5],"Dust follows the return pose");
        typeof(CleanerSpriteAnimator).GetField("frameTimer",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(animator,1f);
        typeof(CleanerSpriteAnimator).GetMethod("UpdateAttackAnimation",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(animator,null);
        Require(!animator.IsAttacking && basicHits==1 && visual.sprite==idlePose && animator.ActiveBasicEffect==null,"Basic attack ends without duplicate damage or dust");
        animator.PlayBasicAttack(.9f,()=>basicHits++);
        Require(animator.TryPlayTimedSkill(.5f,null),"Skill interrupts basic sweep");
        Require(animator.ActiveBasicEffect==null,"Skill interruption clears basic dust");
        animator.CancelSkill();
        animator.PlayBasicAttack(.9f,()=>basicHits++);
        animator.PlayDefeat();
        Require(animator.ActiveBasicEffect==null,"Defeat clears basic dust");
        typeof(CleanerSpriteAnimator).GetMethod("UpdateAttackAnimation",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(animator,null);
        Require(basicHits==1,"Defeat cancels pending basic impact");
        animator.ResetAfterDefeat();
        CheckApprovedMotionPlayback();
        CaptureApprovedSkills();
        player.gameObject.AddComponent<Rigidbody>().useGravity=false;
        var controller=player.gameObject.AddComponent<PlayerController>(); controller.moveSpeed=1; animator.SetMoving(true);
        Require(animator.IsWalking,"Walking starts");
        CheckRunDelay(controller);
        CaptureCharacter();
    }

    static void CheckApprovedMotionPlayback()
    {
        var data = catalog.Find("wipe_focus");
        var visual = player.GetComponentInChildren<SpriteRenderer>();
        var idle = visual.sprite;
        int hits = 0;
        Require(animator.TryPlayTimedSkill(1f, () => hits++, data.motion, data.visualEffect), "Wipe playback starts");
        Require(visual.sprite == data.motion.frames[0], "Approved opening pose");
        Require(animator.ActiveSkillEffect != null && !animator.ActiveSkillEffect.Renderer.enabled,
            "Wipe effect waits for raised rag");
        Advance(.25f);
        Require(visual.sprite != data.motion.frames[0] && hits == 0, "Poses advance before unchanged impact time");
        Require(!animator.ActiveSkillEffect.Renderer.enabled, "Wipe water remains hidden in preparation");
        Advance(.25f);
        Require(hits == 1 && animator.IsPlayingSkill, "Exactly one midpoint impact");
        Require(animator.ActiveSkillEffect.Renderer.enabled && animator.ActiveSkillEffect.Renderer.sprite != null,
            "Water is visible on downward wipe");
        Advance(.2f);
        Require(animator.IsPlayingSkill && animator.ActiveSkillEffect != null &&
            !animator.ActiveSkillEffect.Renderer.enabled && animator.ActiveSkillEffect.Renderer.sprite == null,
            "Wipe water finishes before character recovery");
        Advance(.3f);
        Require(!animator.IsPlayingSkill && animator.ActiveSkillEffect == null && visual.sprite == idle, "Motion and effect finish together");
        Require(animator.TryPlayTimedSkill(1f, () => hits++, data.motion, data.visualEffect), "Wipe restarts");
        animator.CancelSkill(); Advance(2f);
        Require(hits == 1 && !animator.IsPlayingSkill && animator.ActiveSkillEffect == null && visual.sprite == idle, "Cancel clears pose, effect and pending damage");
        Require(animator.TryPlayTimedSkill(1f, () => hits++, data.motion, data.visualEffect, null, 1, .25f), "Recovery playback starts");
        Advance(1f);
        Require(animator.IsPlayingSkill && animator.ActiveSkillEffect == null && visual.sprite == idle && hits == 2, "Recovery is idle without residual effect");
        Require(!animator.TryPlayTimedSkill(1f, null), "Next skill blocked during recovery");
        Near(animator.SkillTimeRemaining, .25f, "Recovery remains on action clock");
        Advance(.24f); Require(animator.IsPlayingSkill, "Recovery holds until boundary");
        Advance(.02f); Require(!animator.IsPlayingSkill && hits == 2, "Recovery completes without duplicate damage");
    }

    static void CheckTornadoTarget(SkillData data)
    {
        var effect = data.visualEffect;
        Require(effect.anchor == SkillEffectAnchor.TargetFeet, "Tornado follows target feet");
        Near(effect.Duration, 2.02f, "Authored tornado timing");
        for (int i = 0; i < 8; i++)
            Require(effect.frames[2+i] == effect.frames[10+i], "Two matching sustain cycles");
        var target = Enemy(1.5f);
        var box = target.gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(.7f, 1.2f, .2f);
        var targetVisual = target.gameObject.AddComponent<SpriteRenderer>();
        targetVisual.sprite = Resources.Load<Sprite>("Characters/Monsters/grime");
        Require(targetVisual.sprite != null, "Target preview sprite");
        targetVisual.sortingOrder = 10;
        float height = targetVisual.sprite.bounds.size.y;
        target.transform.localScale = Vector3.one * (1.2f / height);
        Require(animator.TryPlayTimedSkill(data.PlaybackDuration, null, data.motion, effect, target.transform), "Targeted tornado starts");
        Advance(data.PlaybackDuration * .35f);
        var fx = animator.ActiveSkillEffect;
        Near(fx.Renderer.bounds.center.x, target.transform.position.x, "Rotated tornado stays centered on target");
        Near(fx.Renderer.bounds.center.y, box.bounds.min.y + effect.frames[0].bounds.center.y * effect.scale, "Rotation preserves height");
        Vector3 flow = fx.transform.TransformDirection(Vector3.up);
        Require(flow.x > .6f && flow.y < -.6f, "Right-facing tornado points down-right");
        target.transform.position += Vector3.right * .2f;
        Advance(.01f);
        Near(fx.Renderer.bounds.center.x, target.transform.position.x, "Rotated tornado follows moving target");
        var go = new GameObject("Tornado target preview", typeof(Camera));
        var cam = go.GetComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 1.35f;
        cam.transform.position = new Vector3(.9f,.4f,-10);
        cam.backgroundColor = new Color(.18f,.22f,.25f); cam.clearFlags = CameraClearFlags.SolidColor;
        var rt = new RenderTexture(800,500,24); cam.targetTexture = rt;
        var old = RenderTexture.active;
        cam.Render(); RenderTexture.active = rt;
        var image = new Texture2D(800,500,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,800,500),0,0); image.Apply();
        System.IO.Directory.CreateDirectory("Logs");
        System.IO.File.WriteAllBytes("Logs/WipeTornado.png",image.EncodeToPNG());
        RenderTexture.active = old; cam.targetTexture = null;
        Object.DestroyImmediate(image); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        animator.CancelSkill();
        Require(animator.ActiveSkillEffect == null, "Target tornado cleared on cancel");
        Require(animator.TryPlayTimedSkill(data.PlaybackDuration, null, data.motion, effect, target.transform, -1), "Left-facing tornado starts");
        var mirrored = animator.ActiveSkillEffect;
        flow = mirrored.transform.TransformDirection(Vector3.up);
        Require(flow.x < -.6f && flow.y < -.6f, "Left-facing tornado mirrors down-left");
        Near(mirrored.Renderer.bounds.center.x, target.transform.position.x, "Mirrored tornado stays centered");
        animator.CancelSkill();
        Object.DestroyImmediate(target.gameObject);
    }

    static void CaptureApprovedSkills()
    {
        var go = new GameObject("Approved skill preview", typeof(Camera));
        var cam = go.GetComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 1.3f;
        cam.transform.position = new Vector3(.65f, .45f, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.18f,.22f,.25f);
        var rt = new RenderTexture(480, 400, 24); cam.targetTexture = rt;
        var sheet = new Texture2D(1440, 800, TextureFormat.RGB24, false);
        var old = RenderTexture.active;
        var ids = new[] { "sweep_basic", "wipe_focus", "spray_strong" };
        for (int column = 0; column < ids.Length; column++)
        {
            var data = catalog.Find(ids[column]);
            for (int row = 0; row < 2; row++)
            {
                animator.TryPlayTimedSkill(1f, null, data.motion, data.visualEffect);
                Advance(row == 0 ? .35f : .7f);
                cam.Render(); RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0,0,480,400), column * 480, (1-row)*400);
                animator.CancelSkill();
            }
        }
        sheet.Apply(); System.IO.Directory.CreateDirectory("Logs");
        System.IO.File.WriteAllBytes("Logs/ApprovedSkills.png", sheet.EncodeToPNG());
        RenderTexture.active = old; cam.targetTexture = null;
        Object.DestroyImmediate(sheet); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
    }

    static void CheckPixelFont(TMP_Text label)
    {
        var font=label.font;
        Require(font!=null && !EditorUtility.IsPersistent(font),"Pixel font atlas is runtime-only");
        Require(font.faceInfo.familyName=="NeoDunggeunmo" && font.faceInfo.pointSize==16 && font.atlasPadding==8,
            "Original Korean pixel font size and glyph padding");
        Require(font.atlasRenderMode==UnityEngine.TextCore.LowLevel.GlyphRenderMode.RASTER_HINTED,
            "Pixel font uses hinted bitmap glyphs");
        var hangul=new char[11172];
        for(int i=0;i<hangul.Length;i++) hangul[i]=(char)(0xAC00+i);
        Require(font.TryAddCharacters(new string(hangul)),"All Korean syllables populate runtime atlases");
        label.ForceMeshUpdate(true,true);
        int atlasCount=0;
        foreach(var atlas in font.atlasTextures)
        {
            if(atlas==null) continue;
            atlasCount++;
            Require(atlas.filterMode==FilterMode.Point,"Additional font pages retain Point filtering");
        }
        Require(atlasCount>1,"Font test covers dynamic multi-atlas growth");
    }

    static void CheckTreeUI()
    {
        Fresh();
        var go=new GameObject("Tree preview",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster)); objects.Add(go);
        previewCanvas=go.GetComponent<Canvas>(); previewCanvas.renderMode=RenderMode.WorldSpace;
        ((RectTransform)go.transform).sizeDelta=new Vector2(1080,1920);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/ContentMenu.prefab");
        var menu=Object.Instantiate(prefab,go.transform);
        var window=menu.GetComponent<SkillWindowUI>(); var popup=menu.GetComponent<ContentPopupUI>();
        window.Open(); Canvas.ForceUpdateCanvases();
        var root=popup.ContentRoot.Find("SkillWindow");
        CheckPixelFont(root.Find("SkillDetails/Title").GetComponent<TMP_Text>());
        var scroll=root.Find("SkillScroll").GetComponent<ScrollRect>();
        Near(scroll.verticalNormalizedPosition,1,"Tree opens at top");
        Require(root.GetComponentsInChildren<SkillTreeCircle>(true).Length==60,"60 nodes in UI");
        var position=typeof(SkillWindowUI).GetMethod("NodePosition",BindingFlags.Static|BindingFlags.NonPublic);
        foreach(var node in SkillTreeDefinition.Nodes)
        foreach(string parentId in node.parents)
        {
            var parent=SkillTreeDefinition.Find(parentId);
            var a=(Vector2)position.Invoke(null,new object[]{parent,500f});
            var b=(Vector2)position.Invoke(null,new object[]{node,500f});
            Require(a.y>b.y,"Every connection descends: " + parentId + " -> " + node.id);
        }
        var invest=root.Find("SkillDetails/Actions/Invest").GetComponent<Button>();
        Require(invest.interactable,"Fresh starter unlock available"); invest.onClick.Invoke();
        Require(skills.NodeRank("sweep_intro_basic")==1,"UI unlocks restored first skill");
        var equip=root.Find("SkillDetails/Actions/Equip").GetComponent<Button>(); equip.onClick.Invoke();
        Require(skills.GetEquipped(0)?.skillId=="sweep_intro_basic","UI equips restored first skill");
        var unequip=root.Find("SkillDetails/Actions/Unequip").GetComponent<Button>();
        window.OpenCategory(1);
        root.Find("EquippedPanel/Slots/EquippedSlot_1").GetComponent<Button>().onClick.Invoke();
        Require(root.Find("SkillDetails/Title").GetComponent<TMP_Text>().text.Contains("열심히 쓸기"),
            "Occupied slot selects its equipped skill even from another category");
        Require(unequip.interactable && unequip.GetComponentInChildren<TMP_Text>().text=="1번 해제",
            "Selected occupied slot exposes an explicit unequip action");
        unequip.onClick.Invoke();
        Require(skills.GetEquipped(0)==null && skills.NodeRank("sweep_intro_basic")==1,
            "Unequip clears only the slot, not the unlocked skill");
        var cooldowns=(Dictionary<string,float>)typeof(PlayerSkillManager).GetField("cooldowns",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(skills);
        cooldowns["sweep_intro_basic"]=3.5f;
        for(int slot=0;slot<PlayerSkillManager.SlotCount;slot++)
        {
            window.OpenSlot(slot);
            Require(equip.interactable && equip.GetComponentInChildren<TMP_Text>().text==(slot+1)+"번 장착",
                "Empty slot retains the selected unlocked skill " + slot);
            equip.onClick.Invoke();
            Require(skills.GetEquipped(slot)?.skillId=="sweep_intro_basic","Equip into slot " + slot);
            Require(!skills.Equip("sweep_intro_basic",(slot+1)%PlayerSkillManager.SlotCount),"Duplicate skill blocked " + slot);
            Require(unequip.interactable,"Unequip remains available " + slot);
            unequip.onClick.Invoke();
            Require(skills.GetEquipped(slot)==null && !unequip.interactable,"Unequip updates selected slot " + slot);
            Near(skills.GetCooldown("sweep_intro_basic"),3.5f,"Re-equipping cannot reset cooldown");
        }
        cooldowns["sweep_intro_basic"]=0;
        window.OpenSlot(0); equip.onClick.Invoke();
        popup.Close(); window.OpenSlot(0);
        Require(skills.GetEquipped(0)?.skillId=="sweep_intro_basic" && unequip.interactable,
            "Closing and reopening retains the equipped skill and unequip action");
        window.OpenCategory(1); Near(scroll.verticalNormalizedPosition,1,"Category starts at top");
        Near(scroll.content.sizeDelta.y,1920,"Short tree has no excess scroll tail");
        window.OpenCategory(0); Near(scroll.content.sizeDelta.y,3320,"Extended sweep tree height");
        // Keep the actual prefab and window, but stabilize the preview layout for rendering.
        popup.enabled=false; popup.ContentRoot.parent.parent.gameObject.SetActive(true);
        menu.GetComponent<ContentMenuUI>().enabled=false; menu.transform.Find("MenuRoot").gameObject.SetActive(false);
        var panel=(RectTransform)popup.ContentRoot.parent; panel.sizeDelta=new Vector2(972,1728); panel.anchoredPosition=Vector2.zero;
        popup.ContentRoot.anchorMin=Vector2.zero; popup.ContentRoot.anchorMax=Vector2.one;
        popup.ContentRoot.offsetMin=new Vector2(32,32); popup.ContentRoot.offsetMax=new Vector2(-32,-178);
        Canvas.ForceUpdateCanvases();
        typeof(SkillWindowUI).GetMethod("Layout",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(window,null);
        Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition=1;
    }

    static void CaptureTree()
    {
        var go=new GameObject("Tree camera",typeof(Camera)); objects.Add(go);
        var cam=go.GetComponent<Camera>(); cam.orthographic=true; cam.orthographicSize=960;
        cam.transform.position=new Vector3(0,0,-10); cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.12f,.16f,.2f);
        previewCanvas.worldCamera=cam;
        var rt=new RenderTexture(1080,1920,24); cam.targetTexture=rt; Canvas.ForceUpdateCanvases(); cam.Render();
        var before=RenderTexture.active; RenderTexture.active=rt;
        var tex=new Texture2D(1080,1920,TextureFormat.RGB24,false); tex.ReadPixels(new Rect(0,0,1080,1920),0,0); tex.Apply();
        System.IO.Directory.CreateDirectory("Logs"); System.IO.File.WriteAllBytes("Logs/TopDownSkillTree.png",tex.EncodeToPNG());
        RenderTexture.active=before; cam.targetTexture=null; Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
    }

    static void CheckRunDelay(PlayerController controller)
    {
        var tick=typeof(PlayerController).GetMethod("UpdateRunReadiness",BindingFlags.NonPublic|BindingFlags.Instance);
        Action<float> advance=t=>{tick.Invoke(controller,new object[]{t});animator.SetMoving(true);};
        controller.moveSpeed=2;
        advance(1.49f);
        Require(!controller.ShouldRun && !animator.IsRunning,"High speed still walks before 1.5 seconds");
        controller.moveSpeed=1;
        advance(.02f);
        Require(controller.ShouldRun && animator.IsRunning,"Normal speed runs after 1.5 seconds");
        Require(player.GetComponentInChildren<SpriteRenderer>().sprite==Resources.Load<Sprite>("Characters/FormalCleaner/run/frame_000"),"Run sprite switches immediately");
        Near(controller.moveSpeed,1,"Run animation does not change movement speed");
        controller.currentState=PlayerController.PlayerState.Fighting;
        tick.Invoke(controller,new object[]{5f});
        Require(!controller.ShouldRun,"Battle cooldown cannot accumulate run time");
        controller.ExitBattle();
        controller.currentState=PlayerController.PlayerState.Moving;
        advance(1.49f);Require(!animator.IsRunning,"Walk after battle ends");
        advance(.02f);Require(animator.IsRunning,"Run again after combat delay");
        controller.SetMoveEnabled(false);
        tick.Invoke(controller,new object[]{10f});
        Require(!animator.IsRunning && !controller.ShouldRun,"Pause stops running and resets timer");
        controller.SetMoveEnabled(true);
        controller.currentState=PlayerController.PlayerState.Moving;
        advance(0f);Require(!animator.IsRunning,"Resume starts walking");
        advance(1.5f);Require(animator.IsRunning,"Exact delay boundary starts running");
        controller.moveDirection=0;animator.SetMoving(false);
        Require(!controller.ShouldRun && !animator.IsRunning,"No direction cannot run");
        controller.moveDirection=1;
        controller.ExitBattle();animator.SetMoving(false);
        Require(animator.TryPlayTimedSkill(.5f,null),"Test skill starts");
        controller.currentState=PlayerController.PlayerState.Recovering;
        tick.Invoke(controller,new object[]{5f});
        Require(!controller.ShouldRun,"Skill recovery does not charge run timer");
        Advance(.6f);controller.currentState=PlayerController.PlayerState.Moving;
        advance(1.49f);Require(!animator.IsRunning,"Finished skill starts a fresh walk window");
        advance(.02f);Require(animator.IsRunning,"Run resumes after skill delay");
        controller.RestoreAfterRoundRestart();
        Require(!controller.ShouldRun && !animator.IsRunning,"Round restart resets locomotion");
        controller.SetMoveEnabled(true);controller.currentState=PlayerController.PlayerState.Moving;
        advance(1.5f);
    }

    static void CaptureCharacter()
    {
        var go=new GameObject("Preview camera"); objects.Add(go);
        var camera=go.AddComponent<Camera>(); camera.orthographic=true; camera.orthographicSize=.9f;
        camera.transform.position=new Vector3(0,0,-10); camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.12f,.16f,.20f);
        var rt=new RenderTexture(640,640,24); camera.targetTexture=rt;
        camera.Render(); var before=RenderTexture.active; RenderTexture.active=rt;
        var tex=new Texture2D(640,640,TextureFormat.RGB24,false); tex.ReadPixels(new Rect(0,0,640,640),0,0); tex.Apply();
        System.IO.Directory.CreateDirectory("Logs"); System.IO.File.WriteAllBytes("Logs/RevisedCharacter.png",tex.EncodeToPNG());
        RenderTexture.active=before; camera.targetTexture=null; Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
    }
}
#endif
