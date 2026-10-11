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
    static int phase, frames, checks;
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
                Click("Evolve");
                Check(pets.Collection.equippedId == "sponge_1", "UI evolves equipped pet");
                phase = 3;
            }
            else if (phase == 3)
            {
                CheckTexts(); Capture("02-defense-evolved.png");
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
                Finish(true, "PASS " + checks + " runtime/UI checks");
            }
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }
    static void CheckCombat()
    {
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
        Check(roundtrip.ownedIds.Count == 50 && roundtrip.version == 2, "JSON roundtrip");
        var legacy = JsonUtility.FromJson<PetCollection>("{\"version\":1,\"ownedIds\":[\"sprout\",\"aurora\"],\"equippedId\":\"aurora\"}");
        legacy.Normalize(); Check(legacy.equippedId == "soap_9", "Legacy JSON migration");
        foreach (var pet in PetCatalog.All)
        {
            var sprite = PetArtwork.Get(pet);
            Check(sprite != null && sprite.rect.width > 100 && sprite.rect.height > 100, "Artwork " + pet.Id);
        }
        Object.Destroy(enemyObject);
        pets.Restore(PetCollection.NewGame()); pets.RewardStage(1, 40);
        stats.gold = 25000; stats.currentHP = stats.GetFinalMaxHP();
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
        camera.targetTexture = rt; camera.aspect = (float)width / height;
        Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = rt;
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
        File.WriteAllBytes(Path.Combine(Output, name), image.EncodeToPNG());
        RenderTexture.active = old; camera.targetTexture = null;
        Object.DestroyImmediate(image); rt.Release(); Object.DestroyImmediate(rt);
    }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false); EditorApplication.update -= Poll;
        Directory.CreateDirectory(Output); File.WriteAllText(Path.Combine(Output, "runtime-results.txt"), message);
        Debug.Log(message); EditorApplication.Exit(success ? 0 : 1);
    }
}
