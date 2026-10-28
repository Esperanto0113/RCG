using System;
using System.IO;
using UnityEngine;

public enum PetResetCurrency { Gold, SummonTokens }

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerStats))]
public sealed class PetManager : MonoBehaviour
{
    public event Action CollectionChanged;
    public PetCollection Collection { get; private set; } = PetCollection.NewGame();
    PlayerStats stats;
    readonly System.Random random = new System.Random();
    [SerializeField] PetResetCurrency resetCurrency = PetResetCurrency.Gold;
    public PetResetCurrency ResetCurrency => resetCurrency;
    public string ResetCurrencyName => resetCurrency == PetResetCurrency.Gold ? "골드" : PetCatalog.CurrencyName;
    public bool TransactionsAvailable => !loadBlocked;
    string SavePath => Path.Combine(Application.persistentDataPath, "pet_collection.json");
    bool loadBlocked;
    public string LastMessage { get; private set; } = "";
    bool CanSave => !Application.isBatchMode && !loadBlocked;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
        bool restored = false;
        bool hadSave = CanSave && (File.Exists(SavePath) || File.Exists(SavePath + ".bak"));
        if (CanSave)
            foreach (string path in new[] { SavePath, SavePath + ".bak" })
            {
                if (!File.Exists(path)) continue;
                try
                {
                    var data = JsonUtility.FromJson<PetCollection>(File.ReadAllText(path));
                    if (data != null && data.version > 3) { loadBlocked = true; break; }
                    if (data == null || data.version < 1 || data.ownedIds == null) continue;
                    if (data.version == 1 && !File.Exists(SavePath + ".v1.bak")) File.Copy(path, SavePath + ".v1.bak");
                    data.Normalize(); Collection = data; restored = true; break;
                }
                catch (Exception e) { Debug.LogWarning("펫 저장 불러오기 실패: " + e.Message); }
            }
        if (!restored && hadSave)
        {
            loadBlocked = true;
            LastMessage = "저장 복구 필요 · 기존 파일을 보호하며 이번 변경은 저장하지 않습니다.";
        }
        Apply();
        if (GetComponent<PetFollower>() == null) gameObject.AddComponent<PetFollower>();
    }

    public bool Equip(string id)
    {
        if (!Collection.Equip(id)) return false;
        Changed(); return true;
    }
    public void RewardStage(int chapter, int stage)
    {
        if (Collection.GrantStage(chapter, stage, stats.GetSpecialCurrencyGainMultiplier())) Changed();
    }
    public PetDefinition Draw()
    {
        if (loadBlocked) return null;
        var pet = Collection.Draw(random.NextDouble(), random.NextDouble(), out bool duplicate);
        if (pet == null) { LastMessage = "토큰이 부족하거나 강화 재료 보유 한도에 도달했습니다."; return null; }
        LastMessage = $"{pet.Name} · {PetCatalog.RarityNames[pet.Tier]} " + (duplicate
            ? $"중복! {PetCatalog.MaterialName} +{PetCatalog.DuplicateReward(pet.Tier)}" : "새 친구 획득!");
        Changed(); return pet;
    }
    public bool Enhance(string id)
    {
        if (loadBlocked || !Collection.Enhance(id, random.NextDouble(), out bool success)) return false;
        LastMessage = success ? $"강화 성공! +{Collection.Level(id)}" : "강화 실패 · 단계 유지 · 재료 소모";
        Changed(); return true;
    }
    public bool CanReset(string id)
    {
        long cost = PetCatalog.ResetCost(Collection.Level(id));
        return !loadBlocked && Collection.CanReset(id) && (resetCurrency == PetResetCurrency.Gold
            ? !float.IsNaN(stats.gold) && !float.IsInfinity(stats.gold) && stats.gold >= cost
            : Collection.summonTokens >= cost);
    }
    public bool ResetEnhancement(string id)
    {
        if (!CanReset(id)) return false;
        long refund = Collection.RefundFor(id), cost = PetCatalog.ResetCost(Collection.Level(id));
        if (!Collection.ResetEnhancement(id)) return false;
        if (resetCurrency == PetResetCurrency.Gold) stats.gold -= cost;
        else Collection.summonTokens -= cost;
        LastMessage = $"초기화 완료 · {PetCatalog.MaterialName} {refund:N0}개 환급 (90%)";
        Changed(); return true;
    }
    public void Restore(PetCollection collection)
    {
        if (collection == null || collection.version < 1 || collection.version > 3) return;
        collection.Normalize(); Collection = collection; Apply(); CollectionChanged?.Invoke();
    }
    void Apply() => stats.SetPetBonuses(Collection);
    void Changed()
    {
        Apply(); Save(); CollectionChanged?.Invoke();
    }
    void OnApplicationPause(bool paused) { if (paused) Save(); }
    void OnApplicationQuit() => Save();
    void Save()
    {
        if (!CanSave) return;
        try
        {
            string temporary = SavePath + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(Collection, true));
            if (File.Exists(SavePath)) File.Replace(temporary, SavePath, SavePath + ".bak");
            else File.Move(temporary, SavePath);
        }
        catch (Exception e) { LastMessage = "저장 실패 · 저장 공간과 접근 권한을 확인해 주세요."; Debug.LogWarning("펫 저장 실패: " + e.Message); }
    }
}
