
using System.Collections.Generic;
using UnityEngine;

// Gravity Express - Planet Auto Manager
// Automatically discovers planets by tag.
// Atmosphere colors are manually editable
// in the Unity Inspector.

public class PlanetAutoManager : MonoBehaviour
{
    [Header("Automatic Planet Detection")]
    public string planetTag = "Planet";

    [Min(0.25f)]
    public float refreshInterval = 2f;

    [Header("Atmosphere Material")]
    public Material atmosphereMaterial;

    [Header("Atmosphere Radius")]
    [Min(0.1f)]
    public float radiusMultiplier = 1f;

    [Header("World Scale")]
    [Tooltip("Makes landing targets and their gravity wells more forgiving without changing route positions.")]
    [Min(1f)] public float planetSizeMultiplier = 1.65f;

    [Header("Landable Moons")]
    public bool spawnLandableMoons = true;
    public string[] moonPlanetNames =
    {
        "Planet_C", "Planet_E", "Planet_H", "Planet_J",
        "Planet_K", "Planet_N", "Planet_R", "Planet_Z", "Planet_AD"
    };
    [Range(1, 2)] public int moonsPerPlanet = 1;

    [Header("Route Asteroid Belt")]
    public bool spawnRouteAsteroidBelt = true;
    public GameObject[] asteroidPrefabs;
    public int routeAsteroidCount = 3420;
    // RouteAsteroidBelt treats this as the radial half-width of a broad,
    // diffuse annulus like the Mars-Jupiter main asteroid belt.
    public float routeBeltWidth = 35f;
    // Empty space between the outermost contained planet and the belt's
    // innermost asteroid edge.
    [Min(0f)] public float routePlanetClearance = 80f;

    [Header("Galaxy Starfield")]
    public bool spawnGalaxyStars = true;
    [Min(100)] public int galaxyStarCount = 1800;

    [Header("Base Map Layout")]
    [Tooltip("Applies the approved four-band base-map arrangement at runtime.")]
    public bool applyBaseMapLayout = true;
    [Min(0f)] public float minimumAdjacentPlanetDistance = 200f;
    [Min(0f)] public float maximumAdjacentPlanetDistance = 600f;


    [Header("Fallback Color")]
    public Color defaultAtmosphereColor =
        new Color32(100, 190, 255, 255);

    [Header("Gameplay References")]
    public PlanetGravity playerGravity;
    public LaunchTrajectoryPreview trajectoryPreview;

    [Header("Debug")]
    public bool logDetectedPlanets = true;

    private readonly List<PlanetBody> foundPlanets =
        new List<PlanetBody>();

    private readonly Dictionary<PlanetBody, Renderer>
        atmospheres = new Dictionary<PlanetBody, Renderer>();
    private readonly HashSet<PlanetBody> scaledPlanets = new HashSet<PlanetBody>();
    private readonly List<GameObject> spawnedMoons = new List<GameObject>();

    private MaterialPropertyBlock propertyBlock;

    private float nextRefreshTime;

    private static readonly int AtmosphereColorID =
        Shader.PropertyToID("_AtmosphereColor");

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
    }

    private void Start()
    {
        if (playerGravity == null)
        {
            playerGravity =
                FindAnyObjectByType<PlanetGravity>();
        }

        if (trajectoryPreview == null)
        {
            trajectoryPreview =
                FindAnyObjectByType<LaunchTrajectoryPreview>();
        }

        if (applyBaseMapLayout)
            ApplyBaseMapLayout();

        if (spawnLandableMoons)
            CreateLandableMoons();

        // Apply final planet scaling and discover the complete route before
        // belt radii are calculated against gravity/atmosphere shells.
        RefreshPlanets();

        if (spawnRouteAsteroidBelt)
            CreateRouteAsteroidBelt();

        if (spawnGalaxyStars)
            CreateGalaxyStarfield();

        nextRefreshTime =
            Time.time + Mathf.Max(0.25f, refreshInterval);
    }

    private void CreateGalaxyStarfield()
    {
        if (FindAnyObjectByType<GalaxyStarfield>() != null)
            return;

        GameObject stars = new GameObject("Galaxy Starfield");
        GalaxyStarfield starfield = stars.AddComponent<GalaxyStarfield>();
        starfield.starCount = galaxyStarCount;
    }

    private void CreateRouteAsteroidBelt()
    {
        if (asteroidPrefabs == null || asteroidPrefabs.Length == 0)
            return;

        List<PlanetBody> routePlanets = new List<PlanetBody>();
        PlanetBody[] discovered = FindObjectsByType<PlanetBody>();
        DeliveryZone deliveryZone = FindAnyObjectByType<DeliveryZone>();
        PlanetBody deliveryPlanet = deliveryZone != null ? deliveryZone.Destination : null;
        for (int i = 0; i < discovered.Length; i++)
        {
            PlanetBody planet = discovered[i];
            if (planet == null || planet.name.Contains("_Moon_")) continue;
            if (planet.name == "Planet_A" || planet.name == "Planet_B" || planet == deliveryPlanet)
                continue;
            routePlanets.Add(planet);
        }

        routePlanets.Sort((a, b) => a.Center.x.CompareTo(b.Center.x));
        if (routePlanets.Count < 6) return;

        // Two eligible planets per belt: start/pickup/delivery are excluded
        // above, keeping each belt compact and easy to read.
        CreateRouteBelt("Starting Cluster", routePlanets.GetRange(0, 2));
        int middleStart = Mathf.Clamp(routePlanets.Count / 2 - 1, 2, routePlanets.Count - 4);
        CreateRouteBelt("Middle Cluster", routePlanets.GetRange(middleStart, 2));
        CreateRouteBelt("End Cluster", routePlanets.GetRange(routePlanets.Count - 2, 2));
    }

    private void CreateRouteBelt(string label, List<PlanetBody> cluster)
    {
        GameObject beltObject = new GameObject("Route Asteroid Belt " + label);
        Vector3 center = Vector3.zero;
        for (int i = 0; i < cluster.Count; i++)
            center += cluster[i].Center;
        center /= cluster.Count;
        beltObject.transform.position = center;

        RouteAsteroidBelt belt = beltObject.AddComponent<RouteAsteroidBelt>();
        belt.asteroidPrefabs = asteroidPrefabs;
        belt.asteroidCount = Mathf.Max(1, routeAsteroidCount / 3);
        belt.beltWidth = routeBeltWidth;
        Vector3 corridor = cluster[cluster.Count - 1].Center - cluster[0].Center;
        belt.corridorDirection = Vector3.ProjectOnPlane(corridor, Vector3.up).normalized;
        if (belt.corridorDirection.sqrMagnitude < .001f)
            belt.corridorDirection = Vector3.right;
        float radius = 0f;
        for (int i = 0; i < cluster.Count; i++)
        {
            PlanetBody planet = cluster[i];
            Vector3 delta = planet.Center - center;
            float planarDistance = new Vector3(delta.x, 0f, delta.z).magnitude;
            // Clear the entire gravity/atmosphere shell, not just the solid
            // surface, before placing the belt's innermost asteroid edge.
            float protectedRadius = Mathf.Max(planet.SurfaceRadius, planet.GravityRadius);
            radius = Mathf.Max(radius, planarDistance + protectedRadius + routePlanetClearance);
        }

        // beltWidth is a half-width. Add the full half-width here so the
        // actual inner edge remains routePlanetClearance away from planets.
        belt.beltRadius = Mathf.Max(120f, radius + routeBeltWidth);
        // Keep the rocks packed around the circumference. A controlled
        // vertical thickness preserves a 3D belt without turning it into a
        // loose spherical cloud.
        belt.verticalWidth = Mathf.Max(55f, routeBeltWidth * 1.8f);
    }

    private void ApplyBaseMapLayout()
    {
        // A loose four-band arrangement based on the approved map image.
        // A is the start world, B is the pickup world, and I is the delivery
        // world. The remaining planets form main-route and helper choices.
        Vector3[] layout =
        {
            new Vector3(0f, 0f, 0f),
            new Vector3(390f, 0f, 0f),
            // Give the first jump choices a strong vertical split so the
            // route reads as a real branch instead of a tight cluster.
            new Vector3(650f, -260f, -260f),
            new Vector3(780f, 260f, 260f),
            new Vector3(930f, 380f, 420f),
            new Vector3(1080f, 300f, 560f),
            new Vector3(1210f, -340f, -360f),
            new Vector3(1360f, 0f, 80f),
            new Vector3(3400f, 0f, 0f),
            new Vector3(1510f, 190f, 110f),
            new Vector3(1660f, 230f, 210f),
            new Vector3(1810f, -130f, 110f),
            new Vector3(1960f, -180f, 220f),
            new Vector3(2110f, 60f, 80f),
            new Vector3(2260f, 120f, -50f),
            new Vector3(2410f, -120f, 120f),
            new Vector3(2560f, 150f, 210f),
            new Vector3(2710f, -140f, -70f),
            new Vector3(2860f, 100f, 160f),
            new Vector3(3010f, -90f, 40f),
            new Vector3(3150f, 120f, 210f),
            new Vector3(3260f, -120f, -100f),
            new Vector3(3180f, 230f, 100f),
            new Vector3(2920f, -220f, 260f),
            new Vector3(2470f, 260f, -160f),
            new Vector3(2050f, -260f, -120f),
            new Vector3(1730f, 300f, -100f),
            new Vector3(1420f, -260f, 220f),
            new Vector3(1010f, -260f, 80f),
            new Vector3(820f, 280f, -120f)
        };

        for (int i = 0; i < layout.Length; i++)
        {
            // Preserve the 390-unit A-to-B onboarding jump while keeping the
            // pickup planet close enough to the next route planets to test the
            // first belt without a long empty flight.
            // Keep the first three route planets close to the pickup planet so
            // the second jump is testable. The later route keeps its existing
            // spacing pattern but is translated toward the first belt as a
            // group, removing the oversized gap after that belt.
            if (i >= 5)
            {
                layout[i] *= 1.7f;
                layout[i] += new Vector3(-500f, 0f, 0f);
            }

            // Keep every consecutive route jump inside the requested window.
            // The original direction is preserved, only the distance changes.
            if (i > 0)
            {
                Vector3 delta = layout[i] - layout[i - 1];
                float distance = delta.magnitude;
                float targetDistance = Mathf.Clamp(
                    distance,
                    minimumAdjacentPlanetDistance,
                    maximumAdjacentPlanetDistance);

                Vector3 direction = distance > 0.001f
                    ? delta / distance
                    : Vector3.right;

                layout[i] = layout[i - 1] + direction * targetDistance;
            }

            string name = i == 0
                ? "Planet_A"
                : i == 1
                    ? "Planet_B"
                    : i == 8
                        ? "Planet_I"
                        : "Planet_" + IndexToPlanetSuffix(i);

            GameObject planet = GameObject.Find(name);
            if (planet != null)
                planet.transform.localPosition = layout[i];
        }

        // Also prevent non-adjacent map planets from visually collapsing into
        // one another. Moons are runtime objects and are intentionally not in
        // this layout array, so they remain exempt.
        for (int i = 1; i < layout.Length; i++)
        {
            for (int j = 0; j < i; j++)
            {
                Vector3 delta = layout[i] - layout[j];
                float distance = delta.magnitude;
                if (distance >= minimumAdjacentPlanetDistance) continue;

                Vector3 direction = distance > 0.001f ? delta / distance : Vector3.right;
                layout[i] = layout[j] + direction * minimumAdjacentPlanetDistance;
            }
        }

        // Delivery is the final destination: place Planet I beyond the last
        // non-delivery route planet and beyond the third belt.
        float farRightX = float.MinValue;
        for (int i = 0; i < layout.Length; i++)
        {
            if (i == 8) continue;
            farRightX = Mathf.Max(farRightX, layout[i].x);
        }
        layout[8] = new Vector3(farRightX + 500f, 0f, 0f);

        for (int i = 0; i < layout.Length; i++)
        {
            string name = i == 0
                ? "Planet_A"
                : i == 1
                    ? "Planet_B"
                    : i == 8
                        ? "Planet_I"
                        : "Planet_" + IndexToPlanetSuffix(i);
            GameObject planet = GameObject.Find(name);
            if (planet != null)
                planet.transform.localPosition = layout[i];
        }
    }

    private static string IndexToPlanetSuffix(int index)
    {
        if (index < 26)
            return ((char)('A' + index)).ToString();

        int first = index / 26 - 1;
        int second = index % 26;
        return ((char)('A' + first)).ToString() + ((char)('A' + second)).ToString();
    }

    private void CreateLandableMoons()
    {
        if (moonPlanetNames == null) return;

        for (int parentIndex = 0; parentIndex < moonPlanetNames.Length; parentIndex++)
        {
            GameObject parentObject = GameObject.Find(moonPlanetNames[parentIndex]);
            PlanetBody parent = parentObject != null
                ? parentObject.GetComponent<PlanetBody>()
                : null;
            if (parent == null) continue;

            for (int moonIndex = 0; moonIndex < moonsPerPlanet; moonIndex++)
            {
                float angle = (parentIndex * 137f + moonIndex * 181f) * Mathf.Deg2Rad;
                Vector3 direction = new Vector3(
                    Mathf.Cos(angle),
                    Mathf.Sin(angle * 1.73f) * .55f,
                    Mathf.Sin(angle)).normalized;

                float moonRadius = Mathf.Clamp(parent.SurfaceRadius * .18f, 5f, 14f);
                float orbitDistance = parent.GravityRadius + moonRadius + 18f + moonIndex * 12f;

                GameObject moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                moon.name = parent.name + "_Moon_" + (moonIndex + 1);
                moon.tag = planetTag;
        // Keep moons on the same surface layer as the authored planets so
        // landing checks and trajectory previews can hit them.
        moon.layer = parent.gameObject.layer;
                moon.transform.position = parent.Center + direction * orbitDistance;
                moon.transform.localScale = Vector3.one * moonRadius * 2f;

                Renderer parentRenderer = parent.GetComponent<MeshRenderer>();
                Renderer moonRenderer = moon.GetComponent<MeshRenderer>();
                if (parentRenderer != null && moonRenderer != null)
                    moonRenderer.sharedMaterial = parentRenderer.sharedMaterial;

                PlanetBody moonBody = moon.AddComponent<PlanetBody>();
                moonBody.surfaceCollider = moon.GetComponent<SphereCollider>();
                moonBody.gravityStrength = Mathf.Max(7f, parent.gravityStrength * .55f);
                moonBody.gravityRange = Mathf.Clamp(parent.gravityRange * .55f, 10f, 22f);
                moonBody.edgeFadeDistance = 7f;
                moonBody.showGravityBoundary = true;
                moonBody.boundaryColor = new Color(.5f, .8f, 1f, .35f);

                MoonOrbit orbit = moon.AddComponent<MoonOrbit>();
                orbit.orbitCenter = parent.transform;
                orbit.orbitAxis = Quaternion.Euler(
                    18f + parentIndex * 11f,
                    parentIndex * 37f,
                    -12f + moonIndex * 23f) * Vector3.up;
                // Deliberately slow, but varied enough that moons do not look
                // locked into one synchronized animation.
                orbit.orbitSpeed = 2.2f + ((parentIndex * 17 + moonIndex * 29) % 40) * .12f;
                orbit.rotationAxis = new Vector3(
                    .35f + (parentIndex % 3) * .2f,
                    1f,
                    .2f + moonIndex * .25f).normalized;
                orbit.selfRotationSpeed = 5f + ((parentIndex * 13 + moonIndex * 19) % 30) * .35f;

                spawnedMoons.Add(moon);
            }
        }
    }

    private void Update()
    {
        if (Time.time >= nextRefreshTime)
        {
            RefreshPlanets();

            nextRefreshTime =
                Time.time + Mathf.Max(0.25f, refreshInterval);
        }

        UpdateAtmospheres();
    }

    // -----------------------------------------
    // AUTOMATIC PLANET DISCOVERY
    // -----------------------------------------

    public void RefreshPlanets()
    {
        foundPlanets.Clear();

        GameObject[] objects;

        try
        {
            objects = GameObject.FindGameObjectsWithTag(
                planetTag
            );
        }
        catch (UnityException)
        {
            Debug.LogError(
                "PlanetAutoManager: Create the Planet tag."
            );
            return;
        }

        foreach (GameObject obj in objects)
        {
            PlanetBody body =
                obj.GetComponent<PlanetBody>();

            if (body == null || !body.isActiveAndEnabled)
                continue;

            if (!foundPlanets.Contains(body))
                foundPlanets.Add(body);

            if (!scaledPlanets.Contains(body))
            {
                body.transform.localScale *= Mathf.Max(1f, planetSizeMultiplier);
                scaledPlanets.Add(body);
            }

            if (!atmospheres.ContainsKey(body) ||
                atmospheres[body] == null)
            {
                CreateAtmosphere(body);
            }
        }

        // Remove atmospheres from removed planets.
        List<PlanetBody> removed =
            new List<PlanetBody>();

        foreach (var pair in atmospheres)
        {
            if (pair.Key == null ||
                !foundPlanets.Contains(pair.Key))
            {
                if (pair.Value != null)
                    Destroy(pair.Value.gameObject);

                removed.Add(pair.Key);
            }
        }

        foreach (PlanetBody body in removed)
            atmospheres.Remove(body);

        // Refresh gravity's automatic planet list.
        if (playerGravity != null)
            playerGravity.RefreshPlanets();

        // Refresh trajectory prediction.
        if (trajectoryPreview != null)
            trajectoryPreview.planets =
                foundPlanets.ToArray();
    }


    // -----------------------------------------
    // CREATE ATMOSPHERE
    // -----------------------------------------

    private void CreateAtmosphere(PlanetBody body)
    {
        if (body == null)
            return;

        if (atmosphereMaterial == null)
        {
            Debug.LogWarning(
                "PlanetAutoManager: Assign atmosphere material."
            );
            return;
        }

        // Keep this safe during domain reloads and when the manager is
        // invoked by another component before Awake has completed.
        if (propertyBlock == null)
            propertyBlock = new MaterialPropertyBlock();

        GameObject sphere =
            GameObject.CreatePrimitive(
                PrimitiveType.Sphere
            );

        sphere.name = "AutoAtmosphere_" + body.name;

        // Prevent aura from interfering
        // with astronaut collisions and raycasts.
        Collider sphereCollider =
            sphere.GetComponent<Collider>();

        if (sphereCollider != null)
        {
            sphereCollider.enabled = false;
            Destroy(sphereCollider);
        }

        Renderer renderer =
            sphere.GetComponent<Renderer>();

        if (renderer == null)
        {
            Destroy(sphere);
            return;
        }

        renderer.sharedMaterial = atmosphereMaterial;

        var surface = body.GetComponent<MeshRenderer>();
        var material = surface != null ? surface.sharedMaterial : null;
        Color tint = material != null && material.HasProperty("_BaseColor")
            ? material.GetColor("_BaseColor")
            : defaultAtmosphereColor;
        propertyBlock.Clear();
        propertyBlock.SetColor(AtmosphereColorID, tint);
        renderer.SetPropertyBlock(propertyBlock);

        renderer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        renderer.receiveShadows = false;

        atmospheres[body] = renderer;

        UpdateOneAtmosphere(body, renderer);

        if (logDetectedPlanets)
        {
            Debug.Log(
                "Atmosphere created for " + body.name
            );
        }
    }

    // -----------------------------------------
    // UPDATE COLOR, POSITION AND SCALE
    // -----------------------------------------

    private void UpdateAtmospheres()
    {
        foreach (PlanetBody body in foundPlanets)
        {
            if (body == null)
                continue;

            if (atmospheres.TryGetValue(
                body, out Renderer renderer))
            {
                if (renderer != null)
                    UpdateOneAtmosphere(body, renderer);
            }
        }
    }

    private void UpdateOneAtmosphere(
        PlanetBody body,
        Renderer renderer)
    {
        if (body == null || renderer == null)
            return;

        // Match the planet's actual gravity radius.
        float radius =
            Mathf.Max(0.1f, body.GravityRadius) *
            radiusMultiplier;

        renderer.transform.position = body.Center;

        // Unity sphere diameter is 1 unit.
        renderer.transform.localScale =
            Vector3.one * radius * 2f;

    }

    // -----------------------------------------
    // CLEANUP
    // -----------------------------------------

    private void OnDestroy()
    {
        foreach (Renderer renderer in atmospheres.Values)
        {
            if (renderer != null)
                Destroy(renderer.gameObject);
        }

        atmospheres.Clear();
        foundPlanets.Clear();
        scaledPlanets.Clear();
        spawnedMoons.Clear();
    }
}
