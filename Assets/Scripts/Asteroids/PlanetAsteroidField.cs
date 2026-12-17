using UnityEngine;

public class PlanetAsteroidField : MonoBehaviour
{
    [Header("Asteroid Prefabs")]
    public GameObject[] asteroidPrefabs;

    [Header("Asteroid Count")]
    [Range(0, 500)]
    public int asteroidCount = 48;

    [Header("Planet Gravity")]
    [Tooltip("PlanetBody component containing gravityRange.")]
    public PlanetBody planetBody;

    [Tooltip("Extra clearance beyond the gravity aura.")]
    [Min(0f)]
    public float auraClearance = 1f;

    [Header("Orbit Distance")]
    [Tooltip("How far the asteroid field extends beyond its inner orbit.")]
    [Min(0f)]
    public float orbitWidth = 6f;

    [Header("Orbital Movement")]
    public float minOrbitSpeed = 5f;
    public float maxOrbitSpeed = 20f;

    [Header("Orbit Orientation")]
    [Range(0f, 180f)]
    public float maximumOrbitTilt = 90f;

    [Header("Asteroid Size")]
    // The imported asteroid mesh is intentionally authored very small, so
    // these values keep generated rocks visible at the game's world scale.
    public float minAsteroidScale = 5f;
    public float maxAsteroidScale = 14f;

    [Header("Self Rotation")]
    public float minRotationSpeed = 15f;
    public float maxRotationSpeed = 60f;

    [Header("Generation")]
    public int randomSeed = 12345;
    public bool generateOnStart = true;

    [Header("Route Hazard Network")]
    [Tooltip("When enabled on the master field, creates hazard belts around the named route planets.")]
    public bool spawnNamedHazards = false;
    public string[] hazardPlanetNames = { "Planet_H", "Planet_N", "Planet_R", "Planet_Z", "Planet_AD" };
    [Range(2, 60)] public int hazardAsteroidsPerPlanet = 7;

    private Transform asteroidContainer;

    private void Awake()
    {
        if (planetBody == null)
        {
            planetBody = GetComponent<PlanetBody>();
        }
    }

    private void Start()
    {
        if (generateOnStart)
        {
            GenerateAsteroids();
        }

        if (spawnNamedHazards)
            CreateNamedHazardBelts();
    }

    private void CreateNamedHazardBelts()
    {
        if (hazardPlanetNames == null) return;

        for (int hazardIndex = 0; hazardIndex < hazardPlanetNames.Length; hazardIndex++)
        {
            string planetName = hazardPlanetNames[hazardIndex];
            GameObject target = GameObject.Find(planetName);
            PlanetBody body = target != null ? target.GetComponent<PlanetBody>() : null;
            if (body == null || body == planetBody) continue;

            PlanetAsteroidField field = body.GetComponent<PlanetAsteroidField>();
            if (field == null)
                field = body.gameObject.AddComponent<PlanetAsteroidField>();

            field.asteroidPrefabs = asteroidPrefabs;
            // Every hazard region has its own readable identity: density,
            // size, tilt, orbit width and speed all vary by route sector.
            field.asteroidCount = hazardAsteroidsPerPlanet + (hazardIndex % 4) * 3;
            field.randomSeed = randomSeed + StableSeed(planetName);
            field.auraClearance = auraClearance;
            field.orbitWidth = orbitWidth + (hazardIndex % 3) * 2f;
            field.minOrbitSpeed = minOrbitSpeed + hazardIndex * .7f;
            field.maxOrbitSpeed = maxOrbitSpeed + hazardIndex * 2.5f;
            field.maximumOrbitTilt = Mathf.Clamp(maximumOrbitTilt - hazardIndex * 8f, 28f, 90f);
            float sizeFactor = 0.8f + (hazardIndex % 4) * .15f;
            field.minAsteroidScale = minAsteroidScale * sizeFactor;
            field.maxAsteroidScale = maxAsteroidScale * (1f + (hazardIndex % 3) * .2f);
            field.minRotationSpeed = minRotationSpeed + hazardIndex * 4f;
            field.maxRotationSpeed = maxRotationSpeed + hazardIndex * 8f;
            field.planetBody = body;
            field.spawnNamedHazards = false;
            field.GenerateAsteroids();
        }
    }

    public void GenerateAsteroids()
    {
        // Validate asteroid prefabs.
        if (asteroidPrefabs == null ||
            asteroidPrefabs.Length == 0)
        {
            Debug.LogWarning(
                "No asteroid prefabs assigned to " + name,
                this
            );

            return;
        }

        // Find PlanetBody automatically if needed.
        if (planetBody == null)
        {
            planetBody = GetComponent<PlanetBody>();
        }

        if (planetBody == null)
        {
            Debug.LogError(
                "PlanetBody is missing on " + name,
                this
            );

            return;
        }

        // -----------------------------------------
        // STEP 1: CALCULATE PLANET RADIUS
        // -----------------------------------------

        SphereCollider planetCollider =
            planetBody.GetComponent<SphereCollider>();

        float planetRadius;

        if (planetCollider != null)
        {
            Vector3 scale =
                planetCollider.transform.lossyScale;

            float largestScale = Mathf.Max(
                Mathf.Abs(scale.x),
                Mathf.Abs(scale.y),
                Mathf.Abs(scale.z)
            );

            planetRadius =
                planetCollider.radius * largestScale;
        }
        else
        {
            // Fallback if there is no SphereCollider.
            Vector3 scale = transform.lossyScale;

            planetRadius = Mathf.Max(
                Mathf.Abs(scale.x),
                Mathf.Abs(scale.y),
                Mathf.Abs(scale.z)
            ) * 0.5f;

            Debug.LogWarning(
                "No SphereCollider found on " + name +
                ". Estimating radius from Transform scale.",
                this
            );
        }

        // -----------------------------------------
        // STEP 2: CALCULATE GRAVITY AURA RADIUS
        // -----------------------------------------

        // Assumes gravityRange extends outward
        // from the planet's surface.
        float gravityRange =
            Mathf.Max(0f, planetBody.gravityRange);

        // Inner orbit = Planet radius + Gravity range + 1.
        float innerOrbitRadius =
            planetBody.GravityRadius +
            Mathf.Max(0f, auraClearance);

        // Outer orbit is adjustable.
        float outerOrbitRadius =
            innerOrbitRadius +
            Mathf.Max(0f, orbitWidth);

        // -----------------------------------------
        // STEP 3: CREATE ASTEROID CONTAINER
        // -----------------------------------------

        if (asteroidContainer != null)
        {
            Destroy(asteroidContainer.gameObject);
        }

        GameObject container =
            new GameObject("GeneratedAsteroids");

        asteroidContainer = container.transform;

        asteroidContainer.SetParent(transform, false);

        asteroidContainer.position = transform.position;
        asteroidContainer.rotation = Quaternion.identity;

        // -----------------------------------------
        // STEP 4: SET RANDOM GENERATION SEED
        // -----------------------------------------

        System.Random random =
            new System.Random(randomSeed);

        int generatedCount = 0;

        // -----------------------------------------
        // STEP 5: GENERATE ASTEROIDS
        // -----------------------------------------

        for (int i = 0; i < asteroidCount; i++)
        {
            GameObject prefab =
                asteroidPrefabs[
                    random.Next(asteroidPrefabs.Length)
                ];

            if (prefab == null)
                continue;

            // Choose orbit radius.
            float radius = Mathf.Lerp(
                innerOrbitRadius,
                outerOrbitRadius,
                (float)random.NextDouble()
            );

            // Random starting angle.
            float startAngle =
                (float)random.NextDouble() * 360f;

            // Random orbit tilt.
            float tilt = Mathf.Lerp(
                -maximumOrbitTilt,
                maximumOrbitTilt,
                (float)random.NextDouble()
            );

            // Random orientation of orbital plane.
            float planeDirection =
                (float)random.NextDouble() * 360f;

            Quaternion planeRotation =
                Quaternion.AngleAxis(
                    planeDirection,
                    Vector3.up
                ) *
                Quaternion.AngleAxis(
                    tilt,
                    Vector3.forward
                );

            // Independent orbit axis.
            Vector3 orbitAxis =
                (planeRotation * Vector3.up).normalized;

            // Initial position inside orbital plane.
            Vector3 flatOffset = new Vector3(
                Mathf.Cos(startAngle * Mathf.Deg2Rad),
                0f,
                Mathf.Sin(startAngle * Mathf.Deg2Rad)
            ) * radius;

            Vector3 offset =
                planeRotation * flatOffset;

            Vector3 spawnPosition =
                transform.position + offset;

            Quaternion spawnRotation =
                RandomRotation(random);

            // Instantiate asteroid.
            GameObject asteroid = Instantiate(
                prefab,
                spawnPosition,
                spawnRotation,
                asteroidContainer
            );

            asteroid.name =
                "Asteroid_" + (i + 1);

            // Random size while preserving
            // the prefab's original proportions.
            float scale = Mathf.Lerp(
                minAsteroidScale,
                maxAsteroidScale,
                (float)random.NextDouble()
            );

            asteroid.transform.localScale =
                Vector3.Scale(
                    prefab.transform.localScale,
                    Vector3.one * scale
                );

            // -------------------------------------
            // CONFIGURE ASTEROID MOVEMENT
            // -------------------------------------

            AsteroidMovement movement =
                asteroid.GetComponent<AsteroidMovement>();

            if (movement != null)
            {
                movement.enableOrbit = true;

                movement.orbitCenter = transform;

                movement.orbitAxis = orbitAxis;

                float orbitSpeed = Mathf.Lerp(
                    minOrbitSpeed,
                    maxOrbitSpeed,
                    (float)random.NextDouble()
                );

                // Random orbit direction.
                if (random.Next(2) == 0)
                {
                    orbitSpeed *= -1f;
                }

                movement.orbitSpeed = orbitSpeed;

                movement.enableSelfRotation = true;

                movement.rotationSpeed = Mathf.Lerp(
                    minRotationSpeed,
                    maxRotationSpeed,
                    (float)random.NextDouble()
                );

                // Random independent spin axis.
                Vector3 spinAxis = new Vector3(
                    RandomRange(random, -1f, 1f),
                    RandomRange(random, -1f, 1f),
                    RandomRange(random, -1f, 1f)
                );

                if (spinAxis.sqrMagnitude < 0.001f)
                {
                    spinAxis = Vector3.up;
                }

                movement.rotationAxis =
                    spinAxis.normalized;
            }
            else
            {
                Debug.LogWarning(
                    prefab.name +
                    " does not have AsteroidMovement.",
                    this
                );
            }

            generatedCount++;
        }

        // -----------------------------------------
        // STEP 6: DEBUG INFORMATION
        // -----------------------------------------

        Debug.Log(
            "Generated " + generatedCount +
            " asteroids around " + name +
            " | Planet Radius: " + planetRadius +
            " | Gravity Range: " + gravityRange +
            " | Inner Orbit: " + innerOrbitRadius +
            " | Outer Orbit: " + outerOrbitRadius,
            this
        );
    }

    private float RandomRange(
        System.Random random,
        float min,
        float max
    )
    {
        return Mathf.Lerp(
            min,
            max,
            (float)random.NextDouble()
        );
    }

    private static int StableSeed(string value)
    {
        unchecked
        {
            int hash = 17;
            for (int i = 0; i < value.Length; i++)
                hash = hash * 31 + value[i];
            return hash;
        }
    }

    private Quaternion RandomRotation(
        System.Random random
    )
    {
        return Quaternion.Euler(
            (float)random.NextDouble() * 360f,
            (float)random.NextDouble() * 360f,
            (float)random.NextDouble() * 360f
        );
    }
}
