
using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;

    public float distance = 8f;
    public float height = 3f;
    public float smoothSpeed = 5f;

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 up = target.up;

        Vector3 desiredPosition =
            target.position
            - target.forward * distance
            + up * height;

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            smoothSpeed * Time.deltaTime
        );

        Vector3 lookTarget = target.position + up * 1f;

        transform.rotation = Quaternion.LookRotation(
            lookTarget - transform.position,
            up
        );
    }
}
