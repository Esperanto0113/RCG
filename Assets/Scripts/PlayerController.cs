using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public enum PlayerState
    {
        Moving,     // 자동 이동 중 (전투 탐색 상태)
        Fighting    // 전투 중 (이동 정지)
    }

    [Header("Movement")] // 이동 관련 설정을 header로 묶음
    public float moveSpeed = 2f;

    public int moveDirection = 1; // 1 오른쪽 -1 왼쪽

    [Header("Battle Detection")] // 전투 감지 관련 설정
    public float battleStartDistance = 1.5f; // 이 거리 이내면 전투 시작

    [Header("State")] // 상태 관련 설정
    public PlayerState currentState = PlayerState.Moving;

    private Rigidbody rb;
    private GameObject currentTargetEnemy; // 현재 전투 중인 적

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        //회전 방지
        rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    //Rigidbody 조작은 FixedUpdate가 정석
    void FixedUpdate()
    {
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

        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

        float closestDistance = Mathf.Infinity;
        GameObject closestEnemy = null;

        foreach (GameObject enemy in enemies)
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
    }

    public void ExitBattle() // 전투 종료
    {
        currentTargetEnemy = null;

        // 다시 자동 이동 상태로 복귀
        currentState = PlayerState.Moving;
    }
}
