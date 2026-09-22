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
        if (target != null) offset = transform.position - target.position;
    }

    Vector3 FollowPosition()
    {
        float targetX = target.position.x + offset.x;

        // 마지노선 적용
        if (limitX) targetX = Mathf.Min(targetX, maxX);

        return new Vector3(
            targetX,
            transform.position.y,
            transform.position.z
        );
    }

    // Call while the screen is black so a teleport never becomes a visible camera pan.
    public void SnapToTarget()
    {
        if (target != null) transform.position = FollowPosition();
    }

    void LateUpdate()
    {
        if (target == null) return;

        transform.position = Vector3.Lerp(
            transform.position,
            FollowPosition(),
            smooth * Time.deltaTime
        );
    }
}
