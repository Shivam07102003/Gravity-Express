
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LaunchTrajectoryPreview : MonoBehaviour
{
    [Header("References")]
    public PowerBoots boots;
    public Rigidbody playerRigidbody;
    public PlanetBody[] planets;

    [Header("Prediction")]
    [Range(20, 600)]
    public int predictionSteps = 420;

    [Range(0.01f, 0.1f)]
    public float timeStep = 0.04f;

    public LayerMask planetSurfaceMask;

    [Header("Appearance")]
    public float lineWidth = 0.12f;
    public Color trajectoryColor = Color.yellow;
    public float landingMarkerSize = 1.2f;

    private LineRenderer line;
    private GameObject landingMarker;
    private Material previewMaterial;
    private Material markerMaterial;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();

        if (boots == null)
            boots = GetComponent<PowerBoots>();

        if (playerRigidbody == null)
            playerRigidbody = GetComponent<Rigidbody>();

        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
            shader = Shader.Find(
                "Universal Render Pipeline/Unlit"
            );

        if (shader != null)
        {
            previewMaterial = new Material(shader);
            previewMaterial.color = Color.white;
            line.material = previewMaterial;

            markerMaterial = new Material(shader);
            markerMaterial.color = Color.white;
        }

        line.useWorldSpace = true;
        line.loop = false;
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;
        line.startColor = trajectoryColor;
        line.endColor = trajectoryColor;
        line.numCapVertices = 4;

        CreateLandingMarker();

        line.enabled = false;
    }

    private void CreateLandingMarker()
    {
        landingMarker = GameObject.CreatePrimitive(
            PrimitiveType.Sphere
        );

        landingMarker.name = "PredictedLandingMarker";

        Collider markerCollider =
            landingMarker.GetComponent<Collider>();

        if (markerCollider != null)
            Destroy(markerCollider);

        landingMarker.transform.localScale =
            Vector3.one * landingMarkerSize;

        Renderer markerRenderer =
            landingMarker.GetComponent<Renderer>();

        if (markerMaterial != null)
            markerRenderer.material = markerMaterial;

        markerRenderer.material.color = Color.white;

        markerRenderer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        landingMarker.SetActive(false);
    }

    private void LateUpdate()
    {
        if (boots == null || playerRigidbody == null ||
            !boots.IsCharging)
        {
            line.enabled = false;

            if (landingMarker != null)
                landingMarker.SetActive(false);

            return;
        }

        PredictTrajectory();
    }

    private void PredictTrajectory()
    {
        Color lowPowerColor = new Color(.45f, .9f, .96f, 1f);
        Color highPowerColor = new Color(1f, .58f, .52f, 1f);
        Color powerColor = Color.Lerp(lowPowerColor, highPowerColor, boots.SelectedPower01);

        line.enabled = true;
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;
        line.startColor = powerColor;
        line.endColor = powerColor;
        if (previewMaterial != null)
            previewMaterial.color = powerColor;

        Vector3 position = playerRigidbody.position;

        // A VelocityChange impulse adds to current velocity.
        Vector3 velocity =
            playerRigidbody.linearVelocity +
            boots.GetLaunchImpulse();

        line.positionCount = predictionSteps + 1;
        line.SetPosition(0, position);

        bool foundLanding = false;
        Vector3 landingPosition = Vector3.zero;
        Vector3 landingNormal = Vector3.up;

        int usedPoints = 1;

        for (int step = 1; step <= predictionSteps; step++)
        {
            Vector3 acceleration =
                CalculateGravity(position, out PlanetBody planet);

            // Semi-implicit Euler integration.
            velocity = PowerBoots.ApplyFlightDrag(velocity, position, planet, timeStep);
            velocity += acceleration * timeStep;

            Vector3 nextPosition =
                position + velocity * timeStep;

            if (Physics.Linecast(
                position,
                nextPosition,
                out RaycastHit hit,
                planetSurfaceMask,
                QueryTriggerInteraction.Ignore))
            {
                line.SetPosition(step, hit.point);
                usedPoints++;

                landingPosition = hit.point;
                landingNormal = hit.normal;
                foundLanding = true;
                break;
            }

            position = nextPosition;

            line.SetPosition(step, position);
            usedPoints++;
        }

        line.positionCount = usedPoints;

        landingMarker.SetActive(foundLanding);

        if (foundLanding)
        {
            boots.RecordLandingMarker();
            // Put the marker just above the surface so the white sphere is
            // not buried inside the planet collider.
            landingMarker.transform.position =
                landingPosition + landingNormal * (landingMarkerSize * .45f);
        }
    }

    private Vector3 CalculateGravity(Vector3 position, out PlanetBody strongestPlanet)
    {
        strongestPlanet = null;
        float strongestGravity = 0f;

        foreach (PlanetBody planet in planets)
        {
            if (planet == null ||
                !planet.isActiveAndEnabled)
                continue;

            float strength =
                planet.GetGravityStrengthAt(position);

            if (strength > strongestGravity)
            {
                strongestGravity = strength;
                strongestPlanet = planet;
            }
        }

        if (strongestPlanet == null)
            return Vector3.zero;

        return strongestPlanet.GetGravityDirection(
            position
        ) * strongestGravity;
    }

    private void OnDestroy()
    {
        if (landingMarker != null)
            Destroy(landingMarker);

        if (previewMaterial != null)
            Destroy(previewMaterial);

        if (markerMaterial != null)
            Destroy(markerMaterial);
    }
}
