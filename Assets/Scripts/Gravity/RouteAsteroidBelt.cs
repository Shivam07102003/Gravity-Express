using UnityEngine;

// A single broad, rotating asteroid belt that spans the route instead of
// placing a separate ring around one planet.
public sealed class RouteAsteroidBelt : MonoBehaviour
{
    public GameObject[] asteroidPrefabs;
    public int asteroidCount = 260;
    public float beltRadius = 1450f;
    public float beltWidth = 140f;
    public float verticalWidth = 90f;
    [Tooltip("Horizontal route direction used to align the belt with entry and exit jumps.")]
    public Vector3 corridorDirection = Vector3.right;
    // Asteroid.obj is authored at a small import scale. These values produce
    // readable rocks without making the belt feel like a wall of debris.
    public float minAsteroidScale = 100f;
    public float maxAsteroidScale = 600f;
    public float minOrbitSpeed = .35f;
    public float maxOrbitSpeed = 1.6f;
    public int randomSeed = 74321;

    private void Start()
    {
        if (asteroidPrefabs == null || asteroidPrefabs.Length == 0 || asteroidCount <= 0) return;

        GameObject anchorObject = new GameObject("AsteroidBeltOrbitCenter");
        anchorObject.transform.SetParent(transform, false);
        anchorObject.transform.position = transform.position;
        Transform orbitCenter = anchorObject.transform;
        Quaternion beltOrientation = Quaternion.LookRotation(
            Vector3.ProjectOnPlane(corridorDirection, Vector3.up).normalized,
            Vector3.up);

        Transform container = new GameObject("RouteAsteroidBelt_Asteroids").transform;
        container.SetParent(transform, false);

        System.Random random = new System.Random(randomSeed);
        for (int i = 0; i < asteroidCount; i++)
        {
            GameObject prefab = asteroidPrefabs[random.Next(asteroidPrefabs.Length)];
            if (prefab == null) continue;

            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float radius = beltRadius + Mathf.Lerp(-beltWidth, beltWidth, (float)random.NextDouble());
            Vector3 localOffset = new Vector3(
                Mathf.Cos(angle) * radius,
                Mathf.Lerp(-verticalWidth, verticalWidth, (float)random.NextDouble()),
                Mathf.Sin(angle) * radius);
            Vector3 offset = beltOrientation * localOffset;

            GameObject asteroid = Instantiate(prefab, transform.position + offset,
                Random.rotation, container);
            asteroid.name = "RouteBeltAsteroid_" + (i + 1);

            Renderer[] renderers = asteroid.GetComponentsInChildren<Renderer>(true);
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
                renderers[rendererIndex].allowOcclusionWhenDynamic = false;

            // Use clear size bands so the belt has readable small, medium,
            // and occasional large rocks instead of one uniform population.
            float sizeRoll = (float)random.NextDouble();
            float scale;
            if (sizeRoll < .42f)
                scale = Mathf.Lerp(100f, 180f, (float)random.NextDouble());
            else if (sizeRoll < .82f)
                scale = Mathf.Lerp(180f, 320f, (float)random.NextDouble());
            else if (sizeRoll < .94f)
                scale = Mathf.Lerp(320f, 500f, (float)random.NextDouble());
            else
                scale = Mathf.Lerp(500f, 600f, (float)random.NextDouble());
            asteroid.transform.localScale = Vector3.Scale(prefab.transform.localScale, Vector3.one * scale);

            // Give each rock its own slightly tilted orbital plane so the
            // belt reads as a real volume instead of a flat sprite ring.
            Quaternion tilt = Quaternion.Euler(
                Mathf.Lerp(-18f, 18f, (float)random.NextDouble()),
                Mathf.Lerp(0f, 360f, (float)random.NextDouble()),
                Mathf.Lerp(-18f, 18f, (float)random.NextDouble()));
            Vector3 spinAxis = Random.insideUnitSphere;
            if (spinAxis.sqrMagnitude < .001f) spinAxis = Vector3.up;

            AsteroidMovement movement = asteroid.GetComponent<AsteroidMovement>();
            if (movement != null)
            {
                movement.enableOrbit = true;
                movement.enableSelfRotation = true;
                movement.orbitCenter = orbitCenter;
                movement.orbitAxis = (beltOrientation * tilt * Vector3.up).normalized;
                movement.orbitSpeed = Mathf.Lerp(minOrbitSpeed, maxOrbitSpeed, (float)random.NextDouble()) *
                    (random.Next(2) == 0 ? -1f : 1f);
                movement.rotationSpeed = Mathf.Lerp(5f, 18f, (float)random.NextDouble());
                movement.rotationAxis = spinAxis.normalized;
            }
        }
    }
}
