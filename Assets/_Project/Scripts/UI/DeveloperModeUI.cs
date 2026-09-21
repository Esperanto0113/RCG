using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Runtime-only test panel. No scene wiring or save-data changes are required.
public sealed class DeveloperModeUI : MonoBehaviour
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    readonly Dictionary<string, string> inputs = new Dictionary<string, string>();
    static readonly float[] gameSpeeds = { 1f, 2f, 3f, 5f, 10f };
    float previousTimeScale;
    bool hasSpeedOverride;
    PlayerStats player;
    PlayerSkillManager skills;
    bool visible;
    ContentMenuUI workshopMenu;
    Vector2 scroll;
    GUISkin panelSkin;
    string stage = "1";
    string message = "변경 사항은 현재 실행 중에만 적용됩니다.";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (Application.isBatchMode || FindAnyObjectByType<DeveloperModeUI>() != null) return;
        var host = new GameObject("Developer Mode");
        DontDestroyOnLoad(host);
        host.AddComponent<DeveloperModeUI>();
    }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame) visible = !visible;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.F8)) visible = !visible;
#endif
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerStats>();
            if (player != null) { skills = player.GetComponent<PlayerSkillManager>(); inputs.Clear(); }
        }
        if (workshopMenu == null)
        {
            workshopMenu = FindAnyObjectByType<ContentMenuUI>();
            if (workshopMenu != null)
            {
                var entry = new ContentMenuUI.ContentEntry { id = "developer", displayName = "개발자 모드" };
                entry.onOpen.AddListener(() => visible = !visible);
                workshopMenu.RegisterContent(entry);
            }
        }
    }

    void OnDisable()
    {
        if (skills != null) skills.DevelopmentNoCooldown = false;
        if (hasSpeedOverride)
        {
            Time.timeScale = previousTimeScale;
            hasSpeedOverride = false;
        }
    }

    void OnGUI()
    {
        if (panelSkin == null)
        {
            panelSkin = Instantiate(GUI.skin);
            Font koreanFont = Resources.Load<Font>("Fonts/NotoSansCJKkr-Regular");
            if (koreanFont != null) panelSkin.font = koreanFont;
            foreach (var style in new[] { panelSkin.label, panelSkin.button, panelSkin.textField, panelSkin.toggle, panelSkin.box })
            {
                style.fontSize = 22;
                if (koreanFont != null) style.font = koreanFont;
                style.padding = new RectOffset(10, 10, 8, 8);
            }
            panelSkin.label.wordWrap = true;
            panelSkin.button.wordWrap = true;
            panelSkin.toggle.wordWrap = true;
            panelSkin.toggle.padding.left = 26;
            panelSkin.verticalScrollbar.fixedWidth = 24;
            panelSkin.verticalScrollbarThumb.fixedWidth = 24;
        }
        var previousSkin = GUI.skin;
        var previousMatrix = GUI.matrix;
        int previousDepth = GUI.depth;
        // Keep readable text in small Game views and scale up on high-resolution displays.
        float scale = Mathf.Clamp(Screen.height / 1080f, 1f, 2f);
        try
        {
            GUI.skin = panelSkin;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            DrawPanel(Screen.width / scale, Screen.height / scale);
        }
        finally
        {
            GUI.skin = previousSkin;
            GUI.matrix = previousMatrix;
            GUI.depth = previousDepth;
        }
    }

    void OnDestroy()
    {
        if (panelSkin != null) Destroy(panelSkin);
    }

    void DrawPanel(float screenWidth, float screenHeight)
    {
        GUI.depth = -1000;
        if ((visible || workshopMenu == null) && GUI.Button(new Rect(10, 10, 230, 48), visible ? "개발자 모드 닫기 [F8]" : "개발자 모드 [F8]")) visible = !visible;
        if (!visible) return;
        float width = Mathf.Min(760, screenWidth - 20);
        GUILayout.BeginArea(new Rect(10, 66, width, Mathf.Max(100, screenHeight - 78)), GUI.skin.box);
        GUILayout.Label("개발자 모드 · 현재 실행에만 적용");
        DrawGameSpeed();
        if (player == null) { GUILayout.Label("플레이어를 불러오는 중입니다..."); GUILayout.EndArea(); return; }
        scroll = GUILayout.BeginScrollView(scroll);
        GUILayout.Label("능력치 · 기본 수치에 장비·성장 보너스가 추가됩니다.");
        Number("기본 공격력", () => player.baseAttackPower, v => player.baseAttackPower = v);
        Number("기본 공격 속도", () => player.baseAttackSpeed, v => player.baseAttackSpeed = v, .01f, 100);
        Number("기본 최대 체력", () => player.maxHP, v => player.maxHP = v, 1);
        Number("기본 방어력", () => player.defense, v => player.defense = v);
        Number("기본 체력 재생", () => player.baseHPRegen, v => player.baseHPRegen = v);
        Number("치명타 확률 (%)", () => player.criticalChance, v => player.criticalChance = v, 0, 100);
        Number("치명타 피해 (%)", () => player.criticalDamage, v => player.criticalDamage = v);
        Number("방어 무시 (%)", () => player.armorIgnoreRate, v => player.armorIgnoreRate = v, 0, 100);
        Number("골드", () => player.gold, v => player.gold = v);
        Number("자유 능력치 포인트", () => player.freeStatPoint, v => player.freeStatPoint = (int)v, 0, 1000000, true);
        Number("레벨", () => player.level, v => player.level = (int)v, 1, 10000, true);
        Number("골드 획득량 (%)", () => player.goldGainPercent, v => player.goldGainPercent = v);
        Number("경험치 획득량 (%)", () => player.expGainPercent, v => player.expGainPercent = v);
        GUILayout.Label($"최종 공격력 {player.GetFinalAttackPower():G5} / 공격 속도 {player.GetFinalAttackSpeed():G4} / 체력 {player.currentHP:G5}/{player.GetFinalMaxHP():G5}");
        if (GUILayout.Button("체력 모두 회복"))
        {
            if (player.currentHP > 0) { player.currentHP = player.GetFinalMaxHP(); }
            else message = "사망 후 재시작이 끝날 때까지 기다려 주세요.";
        }
        GUILayout.Space(12);
        GUILayout.Label("스테이지 이동 · 1~500 / 새 라운드 시작 / 클리어 보상 없음");
        GUILayout.BeginHorizontal();
        stage = GUILayout.TextField(stage, 8);
        if (GUILayout.Button("이동", GUILayout.Width(90)))
            message = int.TryParse(stage, out int value) && StageManager.Instance != null &&
                StageManager.Instance.DevelopmentJumpToStage(value)
                ? "스테이지 이동을 시작했습니다." : "1~500을 입력하세요. 전환·사망 중에는 완료 후 이동할 수 있습니다.";
        GUILayout.EndHorizontal();
        GUILayout.Space(12);
        GUILayout.Label("스킬 · 해금·장착 없이 사용 / 거리와 관계없이 가장 가까운 적 대상");
        if (skills != null && skills.EnsureInitialized())
        {
            skills.DevelopmentNoCooldown = GUILayout.Toggle(skills.DevelopmentNoCooldown, "재사용 대기시간 무시 (장착 스킬 자동 사용에도 적용)");
            GUILayout.Label("현재 스킬 동작이 끝난 후 사용하세요. 보호막 외에는 살아 있는 적이 필요합니다.");
            foreach (var data in skills.catalog.skills)
                if (GUILayout.Button($"{data.skillName} 사용   [대기 {skills.GetCooldown(data.skillId):0.0}초]"))
                    message = skills.DevelopmentCast(data.skillId) ? "스킬 사용: " + data.skillName : "사용할 수 없습니다. 적, 대기시간, 스킬 동작, 스테이지 전환 상태를 확인하세요.";
        }
        else GUILayout.Label("스킬 데이터를 불러올 수 없습니다.");
        GUILayout.Space(10);
        GUILayout.Label(message);
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    void DrawGameSpeed()
    {
        GUILayout.Label($"게임 속도 · 현재 {Time.timeScale:0.##}배속");
        GUILayout.BeginHorizontal();
        foreach (float speed in gameSpeeds)
        {
            string label = Mathf.Approximately(Time.timeScale, speed) ? $"[{speed:0}x]" : $"{speed:0}x";
            if (GUILayout.Button(label))
            {
                if (!hasSpeedOverride)
                {
                    previousTimeScale = Time.timeScale;
                    hasSpeedOverride = true;
                }
                // Keep the physics timestep unchanged to preserve simulation precision at higher speeds.
                Time.timeScale = speed;
            }
        }
        GUILayout.EndHorizontal();
        GUILayout.Label("전투·이동·스킬 대기시간에 적용됩니다. 패널을 닫아도 유지되며, 1x로 복구합니다.");
        GUILayout.Space(12);
    }

    void Number(string label, Func<float> get, Action<float> set, float min = 0, float max = 1e12f, bool integer = false)
    {
        if (!inputs.ContainsKey(label)) inputs[label] = get().ToString("R", CultureInfo.InvariantCulture);
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(220));
        inputs[label] = GUILayout.TextField(inputs[label], 24);
        if (GUILayout.Button("적용", GUILayout.Width(72)))
        {
            if (float.TryParse(inputs[label], NumberStyles.Float, CultureInfo.InvariantCulture, out float value) &&
                !float.IsNaN(value) && !float.IsInfinity(value) && value >= min && value <= max &&
                (!integer || value == Mathf.Floor(value)))
            {
                set(value);
                player.currentHP = Mathf.Min(player.currentHP, player.GetFinalMaxHP());

                message = label + " 변경 완료";
            }
            else message = $"{min}~{max} 사이의 {(integer ? "정수" : "숫자")}를 입력하세요.";
        }
        GUILayout.EndHorizontal();
    }
#endif
}
