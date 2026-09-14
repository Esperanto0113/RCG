using UnityEngine;

// 역할: 플레이어를 부드럽게 따라가되, 카메라가 지정된 X 위치를 넘지 않게 제한합니다.
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smooth = 5f;

    [Header("카메라 X 제한")]
    public bool limitX = true;
    public float maxX = 11.3f;

    Vector3 offset;

    void Start()
    {
        // 시작 위치 차이를 기억해 플레이어와 카메라 간 거리를 유지합니다.
        offset = transform.position - target.position;
    }

    void LateUpdate()
    {
        // 플레이어 이동이 끝난 뒤 카메라 위치를 보정합니다.
        float targetX = target.position.x + offset.x;

        // 마지노선 적용
        if (limitX) targetX = Mathf.Min(targetX, maxX);

        Vector3 targetPos = new Vector3(
            targetX,
            transform.position.y,
            transform.position.z
        );

        transform.position = Vector3.Lerp(
            transform.position,
            targetPos,
            smooth * Time.deltaTime
        );
    }
}
