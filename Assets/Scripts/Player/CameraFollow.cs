using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smooth = 5f;

    float fixedY;
    float fixedZ;
    float offsetX;

    void Start()
    {
        fixedY = transform.position.y;
        fixedZ = transform.position.z;
        offsetX = transform.position.x - target.position.x;
    }

    void LateUpdate()
    {
        float targetX = target.position.x + offsetX;

        Vector3 desiredPos = new Vector3(
            targetX,
            fixedY,
            fixedZ
        );

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPos,
            smooth * Time.deltaTime
        );
    }
}


