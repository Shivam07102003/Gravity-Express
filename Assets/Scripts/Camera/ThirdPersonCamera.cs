
using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;

    [Header("Camera Settings")]
    public float distance = 8f;
    public float height = 2f;
    public float mouseSensitivity = 3f;
    public float smoothSpeed = 8f;

    [Header("Vertical Rotation")]
    public float minPitch = -30f;
    public float maxPitch = 70f;

    private float yaw;
    private float pitch = 15f;

    void LateUpdate()
    {
        if (target == null || Time.timeScale == 0f) return;

        yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        Vector3 up = target.up;

        // Orient the camera relative to the planet's surface
        Quaternion surfaceRotation =
            Quaternion.FromToRotation(Vector3.up, up);

        Quaternion orbitRotation =
            surfaceRotation * Quaternion.Euler(pitch, yaw, 0f);

        Vector3 desiredPosition =
            target.position
            - orbitRotation * Vector3.forward * distance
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
