using System;
using System.IO;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerStats))]
public sealed class PetManager : MonoBehaviour
{
    public event Action CollectionChanged;
    public PetCollection Collection { get; private set; } = PetCollection.NewGame();
    PlayerStats stats;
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
                    if (data != null && data.version > 2) { loadBlocked = true; break; }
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
    }

    public bool Equip(string id)
    {
        if (!Collection.Equip(id)) return false;
        Changed(); return true;
    }
    public void RewardStage(int chapter, int stage)
    {
        if (Collection.GrantStage(chapter, stage)) Changed();
    }
    public bool Evolve(PetFamily family)
    {
        if (!Collection.Evolve(family, ref stats.gold)) return false;
        if (!loadBlocked) LastMessage = PetCatalog.FamilyNames[(int)family] + " 진화 완료!";
        Changed(); return true;
    }
    public void Restore(PetCollection collection)
    {
        if (collection == null || collection.version < 1 || collection.version > 2) return;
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
