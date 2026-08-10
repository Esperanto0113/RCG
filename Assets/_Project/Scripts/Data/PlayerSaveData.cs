[System.Serializable]
// 역할: 저장 파일에 넣을 플레이어 주요 값을 담는 데이터 전용 클래스입니다.
public class PlayerSaveData
{
    public int level;
    public float currentExp;
    public float maxExp;
    public float gold;

    public float baseAttackPower;
    public float levelAttackPower;

    public float baseAttackSpeed;
    public float levelAttackSpeed;

    public float maxHP;
    public float currentHP;
    public float defense;

    public float baseHPRegen;
    public float levelHPRegen;
}
