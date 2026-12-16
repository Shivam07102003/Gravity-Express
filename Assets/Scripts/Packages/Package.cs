
using UnityEngine;

public class Package : MonoBehaviour
{
    public bool isCarried = false;
    public int Condition { get; private set; } = 100;

    private Rigidbody rb;
    private Collider packageCollider;
    private float slipRemaining;
    private const float SlipDuration = 0.35f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        packageCollider = GetComponent<Collider>();
    }

    public void PickUp(Transform holdPoint)
    {
        isCarried = true;

        rb.isKinematic = true;
        packageCollider.enabled = false;

        transform.SetParent(holdPoint);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public void Slip()
    {
        slipRemaining = SlipDuration;
    }

    private void LateUpdate()
    {
        if (!isCarried || slipRemaining <= 0f)
            return;

        slipRemaining = Mathf.Max(0f, slipRemaining - Time.deltaTime);
        float dip = Mathf.Sin(Mathf.PI * (1f - slipRemaining / SlipDuration));
        transform.localPosition = Vector3.down * (0.2f * dip);
        transform.localRotation = Quaternion.Euler(20f * dip, 0f, 0f);
    }

    public void DropFromImpact(PlanetBody planet, int damage, Vector3 velocity, Vector3 spin)
    {
        Drop();
        Condition = Mathf.Max(0, Condition - damage);
        if (TryGetComponent(out PackageGravity gravity))
            gravity.planet = planet.transform;
        rb.linearVelocity = velocity;
        rb.angularVelocity = spin;
    }

    public void Drop()
    {
        isCarried = false;
        slipRemaining = 0f;

        transform.SetParent(null);

        packageCollider.enabled = true;
        rb.isKinematic = false;
    }
}
