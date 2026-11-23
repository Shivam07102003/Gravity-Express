
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlanetGravity : MonoBehaviour
{
    public Transform planet;
    public float gravityStrength = 25f;
    public float rotationSpeed = 10f;

    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.useGravity = false;

        // Prevent physics from tipping the capsule over
        rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    void FixedUpdate()
    {
        if (planet == null) return;

        // Direction away from the planet's center
        Vector3 up =
            (rb.position - planet.position).normalized;

        // Pull the player toward the planet
        rb.AddForce(
            -up * gravityStrength,
            ForceMode.Acceleration
        );

        // Align the capsule with the planet's surface
        Quaternion targetRotation =
            Quaternion.FromToRotation(transform.up, up)
            * rb.rotation;

        rb.MoveRotation(
            Quaternion.Slerp(
                rb.rotation,
                targetRotation,
                rotationSpeed * Time.fixedDeltaTime
            )
        );
    }
}
