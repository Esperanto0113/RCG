using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("Base Combat Stats")] // 기본 스텟

    public float attackPower = 100f;    // 공격력
    public float maxHP = 1000f;          // 최대 체력
    public float currentHP;              // 현재 체력
    public float defense = 0f;           // 방어력 (적 공격 시 사용)

    [Header("Offensive Stats")] // 보조 스텟

    [Range(0f, 100f)] //치확 범위 제한
    public float criticalChance = 0f;   // 치명타 확률 (%)

    public float criticalDamage = 150f;  // 치명타 데미지 (%)

    public float armorIgnoreRate = 0f;    // 방어력 무시율 (%)

    public float attackSpeed = 1f;        // 공격 속도 (초당 공격 횟수)

    [Header("Growth Stats")] // 성장 보조 스텟

    public float rewardGainRate = 100f;   // 재화 획득률 (%)
    public float expGainRate = 100f;      // 경험치 획득률 (%)

    void Awake() // 체력 초기화
    {
        currentHP = maxHP;
    }

    public void TakeDamage(float damage) // 피해처리
    {
        currentHP -= damage;
        currentHP = Mathf.Clamp(currentHP, 0f, maxHP);

        if (currentHP <= 0f) // 사망
        {
            OnDeath();
        }
    }

    void OnDeath()
    {
        Debug.Log("플레이어 사망");

        //playercontroller가 존재하면 죽음을 호출(" ? " 는 null조건 연산자임)
        GetComponent<PlayerController>()?.OnDeath();
    }


    public bool IsCriticalHit() // 치명타 확률 적용
    {
        return Random.Range(0f, 100f) <= criticalChance;
    }

    public float GetFinalAttackPower() // 치명타 포함된 최종 공격력
    {
        if (IsCriticalHit())
        {
            return attackPower * (criticalDamage / 100f);
        }

        return attackPower;
    }
}

