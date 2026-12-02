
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

    [Header("Manual Planet Colors")]
    public Color planetAColor =
        new Color32(67, 214, 160, 255);

    public Color planetBColor =
        new Color32(230, 107, 85, 255);

    public Color planetCColor =
        new Color32(116, 200, 243, 255);

    public Color planetDColor =
        new Color32(130, 157, 187, 255);

    public Color planetEColor =
        new Color32(244, 171, 98, 255);

    public Color planetFColor =
        new Color32(179, 139, 255, 255);

    public Color planetGColor =
        new Color32(85, 214, 193, 255);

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

        RefreshPlanets();

        nextRefreshTime =
            Time.time + Mathf.Max(0.25f, refreshInterval);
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
    // CHOOSE MANUAL PLANET COLOR
    // -----------------------------------------

    private Color GetAtmosphereColor(string planetName)
    {
        switch (planetName.Trim().ToUpperInvariant())
        {
            case "PLANET_A":
                return planetAColor;

            case "PLANET_B":
                return planetBColor;

            case "PLANET_C":
                return planetCColor;

            case "PLANET_D":
                return planetDColor;

            case "PLANET_E":
                return planetEColor;

            case "PLANET_F":
                return planetFColor;

            case "PLANET_G":
                return planetGColor;

            default:
                return defaultAtmosphereColor;
        }
    }

    // -----------------------------------------
    // CREATE ATMOSPHERE
    // -----------------------------------------

    private void CreateAtmosphere(PlanetBody body)
    {
        if (atmosphereMaterial == null)
        {
            Debug.LogWarning(
                "PlanetAutoManager: Assign atmosphere material."
            );
            return;
        }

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

        renderer.sharedMaterial = atmosphereMaterial;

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
        // Match the planet's actual gravity radius.
        float radius =
            Mathf.Max(0.1f, body.GravityRadius) *
            radiusMultiplier;

        renderer.transform.position = body.Center;

        // Unity sphere diameter is 1 unit.
        renderer.transform.localScale =
            Vector3.one * radius * 2f;

        // Apply individual planet color.
        Color auraColor =
            GetAtmosphereColor(body.name);

        propertyBlock.Clear();

        propertyBlock.SetColor(
            AtmosphereColorID,
            auraColor
        );

        renderer.SetPropertyBlock(propertyBlock);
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
    }
}
