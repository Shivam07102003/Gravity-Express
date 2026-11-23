
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlanetGravity : MonoBehaviour
{
    [Header("Planet Settings")]
    public Transform planet;
    public float gravityStrength = 25f;

    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
    }

    void FixedUpdate()
    {
        if (planet == null) return;

        Vector3 gravityDirection =
            (planet.position - rb.position).normalized;

        rb.AddForce(
            gravityDirection * gravityStrength,
            ForceMode.Acceleration
        );
    }
}
