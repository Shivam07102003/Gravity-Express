
using UnityEngine;

public class GravityAtmosphereShell : MonoBehaviour
{
    [Header("Planet Reference")]
    public PlanetBody planet;

    [Header("Appearance")]
    public float radiusMultiplier = 1f;

    private void LateUpdate()
    {
        UpdateShell();
    }

    private void Start()
    {
        UpdateShell();
    }

    private void UpdateShell()
    {
        if (planet == null)
            return;

        transform.position = planet.Center;
        transform.rotation = Quaternion.identity;

        // Unity's default sphere has a diameter of 1.
        float diameter =
            planet.GravityRadius * 2f *
            radiusMultiplier;

        // This script assumes the atmosphere sphere
        // is a root GameObject with no scaled parent.
        transform.localScale =
            Vector3.one * diameter;
    }
}
