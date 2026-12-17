using UnityEngine;

// Lightweight transform-based motion for the generated landable moons.
// Moons are not rigidbodies, so this avoids fighting the physics system while
// keeping their orbit and spin smooth and inexpensive.
public sealed class MoonOrbit : MonoBehaviour
{
    public Transform orbitCenter;
    public Vector3 orbitAxis = Vector3.up;
    public float orbitSpeed = 4f;
    public Vector3 rotationAxis = Vector3.up;
    public float selfRotationSpeed = 10f;

    private Vector3 initialOffset;
    private float orbitAngle;

    private void Start()
    {
        if (orbitCenter != null)
            initialOffset = transform.position - orbitCenter.position;
    }

    private void Update()
    {
        if (orbitCenter != null && orbitAxis.sqrMagnitude > .0001f)
        {
            orbitAngle += orbitSpeed * Time.deltaTime;
            Quaternion orbitRotation = Quaternion.AngleAxis(orbitAngle, orbitAxis.normalized);
            transform.position = orbitCenter.position + orbitRotation * initialOffset;
        }

        if (rotationAxis.sqrMagnitude > .0001f)
            transform.Rotate(rotationAxis.normalized, selfRotationSpeed * Time.deltaTime, Space.Self);
    }
}
