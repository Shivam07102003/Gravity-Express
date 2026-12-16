using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class AsteroidMovement : MonoBehaviour
{
    [Header("Orbit Settings")]
    public bool enableOrbit = true;

    public Transform orbitCenter;

    public float orbitSpeed = 15f;

    public Vector3 orbitAxis = Vector3.up;

    [Header("Self Rotation")]
    public bool enableSelfRotation = true;

    public Vector3 rotationAxis = new Vector3(1f, 1f, 0f);

    public float rotationSpeed = 30f;

    private Rigidbody rb;

    private Vector3 initialOffset;
    private float orbitAngle;

    private Quaternion initialRotation;
    private float spinAngle;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.useGravity = false;
        rb.isKinematic = true;

        initialRotation = rb.rotation;
    }

    void Start()
    {
        if (orbitCenter != null)
        {
            initialOffset =
                rb.position - orbitCenter.position;
        }
    }

    void FixedUpdate()
    {
        Vector3 targetPosition = rb.position;

        Quaternion targetRotation = rb.rotation;

        // ORBIT MOVEMENT
        if (enableOrbit &&
            orbitCenter != null &&
            orbitAxis.sqrMagnitude > 0.0001f)
        {
            orbitAngle +=
                orbitSpeed * Time.fixedDeltaTime;

            Quaternion orbitRotation =
                Quaternion.AngleAxis(
                    orbitAngle,
                    orbitAxis.normalized
                );

            targetPosition =
                orbitCenter.position +
                orbitRotation * initialOffset;
        }

        // SELF ROTATION
        if (enableSelfRotation &&
            rotationAxis.sqrMagnitude > 0.0001f)
        {
            spinAngle +=
                rotationSpeed * Time.fixedDeltaTime;

            Quaternion spinRotation =
                Quaternion.AngleAxis(
                    spinAngle,
                    rotationAxis.normalized
                );

            targetRotation =
                initialRotation * spinRotation;
        }

        rb.MovePosition(targetPosition);
        rb.MoveRotation(targetRotation);
    }
}