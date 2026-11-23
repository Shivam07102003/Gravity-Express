
using UnityEngine;

public class Package : MonoBehaviour
{
    public bool isCarried = false;

    private Rigidbody rb;
    private Collider packageCollider;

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

    public void Drop()
    {
        isCarried = false;

        transform.SetParent(null);

        packageCollider.enabled = true;
        rb.isKinematic = false;
    }
}
