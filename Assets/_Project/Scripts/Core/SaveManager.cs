// 역할: 플레이어 저장/불러오기를 담당하려던 코드입니다.
// 현재는 전체가 주석 처리되어 있어 실제 게임에서는 동작하지 않습니다.
/*using UnityEngine;
using System.IO;

public static class SaveManager
{
    static string SavePath =>
        Path.Combine(Application.persistentDataPath, "player_save.json");

    /* ================= 저장 ================= 

    public static void SavePlayer(PlayerStats stats)
    {
        PlayerSaveData data = new PlayerSaveData
        {
            level = stats.level,
            currentExp = stats.currentExp,
            maxExp = stats.maxExp,
            gold = stats.gold,

            baseAttackPower = stats.baseAttackPower,
            levelAttackPower = stats.levelAttackPower,

            baseAttackSpeed = stats.baseAttackSpeed,
            levelAttackSpeed = stats.levelAttackSpeed,

            maxHP = stats.maxHP,
            currentHP = stats.currentHP,
            defense = stats.defense,

            baseHPRegen = stats.baseHPRegen,
            levelHPRegen = stats.levelHPRegen
        };

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(SavePath, json);

        Debug.Log($"[SAVE] 저장 완료 → {SavePath}");
    }

    /* ================= 불러오기 ================= 

    public static void LoadPlayer(PlayerStats stats)
    {
        if (!File.Exists(SavePath))
        {
            Debug.Log("[LOAD] 저장 데이터 없음 (새 게임)");
            return;
        }

        string json = File.ReadAllText(SavePath);
        PlayerSaveData data = JsonUtility.FromJson<PlayerSaveData>(json);

        stats.level = data.level;
        stats.currentExp = data.currentExp;
        stats.maxExp = data.maxExp;
        stats.gold = data.gold;

        stats.baseAttackPower = data.baseAttackPower;
        stats.levelAttackPower = data.levelAttackPower;

        stats.baseAttackSpeed = data.baseAttackSpeed;
        stats.levelAttackSpeed = data.levelAttackSpeed;

        stats.maxHP = data.maxHP;
        stats.currentHP = data.currentHP;
        stats.defense = data.defense;

        stats.baseHPRegen = data.baseHPRegen;
        stats.levelHPRegen = data.levelHPRegen;

        Debug.Log("[LOAD] 플레이어 데이터 로드 완료");
    }
} */
 
