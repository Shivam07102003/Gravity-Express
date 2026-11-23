
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PackageGravity : MonoBehaviour
{
    public Transform planet;
    public float gravityStrength = 25f;

    private Rigidbody rb;
    private Package package;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        package = GetComponent<Package>();

        rb.useGravity = false;
    }

    void FixedUpdate()
    {
        if (planet == null) return;

        if (package != null && package.isCarried)
            return;

        if (rb.isKinematic)
            return;

        Vector3 direction =
            (planet.position - rb.position).normalized;

        rb.AddForce(
            direction * gravityStrength,
            ForceMode.Acceleration
        );
    }
}
