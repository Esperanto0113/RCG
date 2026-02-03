using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class SpawnArea : MonoBehaviour
{
    public BoxCollider areaCollider;

    void Awake()
    {
        areaCollider = GetComponent<BoxCollider>();
        areaCollider.isTrigger = true;

        Debug.Log($"[SpawnArea] 생성됨 | Center:{areaCollider.bounds.center} Size:{areaCollider.bounds.size}");
    }

    // 스폰 가능한 랜덤 좌표 반환
    public Vector3 GetRandomPosition()
    {
        Bounds bounds = areaCollider.bounds;

        float x = Random.Range(bounds.min.x, bounds.max.x);
        float y = bounds.center.y;
        float z = bounds.center.z;

        return new Vector3(x, y, z);
    }

#if UNITY_EDITOR
    // 씬 뷰에서 스폰 영역 시각화
    void OnDrawGizmos()
    {
        if (areaCollider == null)
            areaCollider = GetComponent<BoxCollider>();

        Gizmos.color = new Color(1f, 0f, 0f, 0.25f);
        Gizmos.DrawCube(areaCollider.bounds.center, areaCollider.bounds.size);
    }
#endif
}
