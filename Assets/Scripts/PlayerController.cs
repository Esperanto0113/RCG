using UnityEngine;
using System.Collections;

public class PlayerController : MonoBehaviour
{
    public enum PlayerState
    {
        Moving,     // 자동 이동 중 (전투 탐색 상태)
        Fighting,    // 전투 중 (이동 정지)
        Dead        // 사망 상태 (이동 불가)
    }

    [Header("Movement")] // 이동 관련 설정을 header로 묶음
    public float moveSpeed = 2f;

    public int moveDirection = 1; // 1 오른쪽 -1 왼쪽

    [Header("Battle Detection")] // 전투 감지 관련 설정
    public float battleStartDistance = 15f; // 이 거리 이내면 전투 시작

    [Header("State")] // 상태 관련 설정
    public PlayerState currentState = PlayerState.Moving;

    private Rigidbody rb;
    private PlayerStats playerStats; // 플레이어 스텟 스크립트 참조
    private GameObject currentTargetEnemy; // 현재 전투 중인 적
    private Coroutine attackCoroutine; // 공속 딜레이(코루틴)

    void Awake() // 초기화
    {
        rb = GetComponent<Rigidbody>();
        playerStats = GetComponent<PlayerStats>();
        //회전 방지
        rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    //Rigidbody 조작은 FixedUpdate가 정석
    void FixedUpdate()
    {
        if (currentState == PlayerState.Dead) // 죽으면 정지
        {
            StopMove();
            return;
        }

        if (currentState == PlayerState.Moving)
        {
            AutoMove();
            CheckEnemyDistance(); // 이동 중 적과의 거리 체크
        }
        else
        {
            StopMove();
        }
    }

    void AutoMove() // 자동이동 
    {
        rb.linearVelocity = new Vector3(
            moveDirection * moveSpeed, // 좌우 이동
            rb.linearVelocity.y,       // 중력/낙하 유지
            0f                         // Z축 고정
        );
    }

    void StopMove() // 이동 정지
    {
        rb.linearVelocity = new Vector3(
            0f,
            rb.linearVelocity.y,
            0f
        );
    }

    void CheckEnemyDistance()
    {
        // 이미 전투 중이면 검사하지 않음
        if (currentTargetEnemy != null) return;
        
        //씬에 존재하는 모든 적을 배열로 가져옴(나중에 에너미 매니저로 대체)
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

        float closestDistance = Mathf.Infinity; // 가장 가까운 적과의 거리 초기화
        GameObject closestEnemy = null;

        foreach (GameObject enemy in enemies) // 모든 적을 하나씩 검사 후 직선거리 계산
        {
            float distance = Vector3.Distance(transform.position, enemy.transform.position);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestEnemy = enemy;
            }
        }

        // 전투 시작 거리 이내라면 전투 진입
        if (closestEnemy != null && closestDistance <= battleStartDistance)
        {
            EnterBattle(closestEnemy);
        }
    }

    // 전투 상태 시작
    void EnterBattle(GameObject enemy)
    {
        // 이동 중단
        currentState = PlayerState.Fighting;
        currentTargetEnemy = enemy;

        Debug.Log($"전투 시작 : {enemy.name}");

        attackCoroutine = StartCoroutine(AttackRoutine());
    }

    IEnumerator AttackRoutine() // 공속 기반 자동 공격 루프
    {
        float attackInterval = 1f / playerStats.attackSpeed; // 공격 딜레이 계산

        while (currentState == PlayerState.Fighting)
        {
            Debug.Log($"공격 발생! (공격속도: {playerStats.attackSpeed})");
            yield return new WaitForSeconds(attackInterval);
        }
    }

    public void ExitBattle() // 전투 종료
    {
        if (attackCoroutine != null) // 공격 정지
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }

        currentTargetEnemy = null; // 타겟(적) 초기화
        currentState = PlayerState.Moving; // 다시 움직이도록
    }

    public void OnDeath() //playerstats에서 사망시 호출
    {
        if (attackCoroutine != null) // 공격 정지
        {
            StopCoroutine(attackCoroutine);
        }

        currentState = PlayerState.Dead; // 상태를 사망으로 변경
        currentTargetEnemy = null; // 타겟 초기화

        StopMove(); // 이동 정지

        Debug.Log("플레이어 사망 - 모든 행동 중단");
    }
}
