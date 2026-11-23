
using UnityEngine;

public class PlanetGravity : MonoBehaviour
{
    public float gravityStrength = 20f;

    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
    }

    void FixedUpdate()
    {
        GameObject planet = GameObject.Find("Planet");

        if (planet == null) return;

        Vector3 direction =
            (planet.transform.position - transform.position).normalized;

        rb.AddForce(direction * gravityStrength, ForceMode.Acceleration);

        Quaternion targetRotation =
            Quaternion.FromToRotation(transform.up, -direction)
            * transform.rotation;

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            10f * Time.fixedDeltaTime
        );
    }
}
