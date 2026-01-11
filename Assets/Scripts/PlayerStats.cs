using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("플레이어 기본 정보")] // 플레이어 기본 정보

    public float CurrentExp = 0; //현재 경험치
    public float MaxExp = 0; //다음 레벨업까지 필요한 경험치
    public float Level;
    public float balance = 0; //잔고
    public float attackPower = 100f; //기본 공격력 
    public float attackSpeed = 1f; //기본 공격 속도 (초당 공격 횟수)

    // 경험치 계산식 y = a + a(n%)
    // y = 다음 레벨업까지 필요한 경험치
    // a = 내 현재 경험치
    // ex) 다음 레벨까지 쌓아야하는 경험치 = 현재 경험치(100) + 현재 경험치(100) * (레벨업 퍼센트(n%)) = 
    // 몇퍼센트로 설정할지 생각해 놓을 것

    [Header("기본 스텟")] // 기본 스텟 //레벨로 업

    public float maxHP = 1000f;          // 최대 체력
    public float currentHP;              // 현재 체력
    public float defense = 0f;           // 방어력 (적 공격 시 사용)

    public float attackPowerlev = 1f;    // 스탯으로 올리는 공격력 스킬빌드
    public float attackSpeedlev = 0f;        // 스탯으로 올리는 공격 속도 (초당 공격 횟수) 평타빌드

    [Header("보조 스텟")] // 보조 스텟 //골드로 업

    [Range(0f, 100f)] //치확 범위 제한

    public float criticalChance = 0f;   // 치명타 확률 (%) 우리가 필수로 100까지 채워야하는거
    public float criticalDamage = 150f;  // 치명타 데미지 (%) 공용
    public float armorIgnoreRate = 0f;    // 방어력 무시율 (%) 우리가 필수로 100까지 채워야하는거

    public float attackPowergold = 1f;    // 골드로 올리는 공격력 스킬빌드
    public float attackSpeedgold = 0f;        // 골드로 올리는 공격 속도 (초당 공격 횟수) 평타빌드

    [Header("성장 보조 스텟")] // 성장 보조 스텟

    public float rewardGainRate = 100f;   // 재화 획득률 (%)
    public float expGainRate = 100f;      // 경험치 획득률 (%)

    void Awake() // 체력 초기화
    {
        currentHP = maxHP;
        attackPower += (attackPowerlev + attackPowergold);//기본 공격력에 스탯과 골드로 올리는 공격력 더함
        attackSpeed += (attackSpeedlev + attackSpeedgold);//기본 공격속도에 스탯과 골드로 올리는 공격속도 더함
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

