using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PowerBoots : MonoBehaviour
{
    [Header("References")]
    public Transform cameraTransform;
    public PlayerMovement playerMovement;
    public PlanetGravity planetGravity;

    [Header("Charged Jump")]
    public float maxChargeTime = 1.6f;
    public float minimumPower = 10f;
    public float maximumPower = 42f;

    [Header("Adjustable Power")]
    public float selectedPower = 30f;
    public float lowestSelectablePower = 5f;
    public float highestSelectablePower = 100f;
    public float scrollPowerStep = 2f;

    public float SelectedPower01 => Mathf.InverseLerp(
        lowestSelectablePower,
        highestSelectablePower,
        selectedPower);

    [Header("Launch Direction")]
    public float upwardWeight = 0.85f;
    public float forwardWeight = 1.5f;

    [Range(0.05f, 0.8f)]
    public float minimumUpwardAngle = 0.25f;

    [Header("Limited Air Steering")]
    public float steeringAcceleration = 4f;
    public float totalSteeringBudget = 8f;

    [Header("Landing and Recovery")]
    public float minimumFlightTime = 0.35f;
    public float groundCheckDistance = 1.7f;
    public LayerMask groundLayers = ~0;
    public KeyCode recoverKey = KeyCode.R;

    [Header("Checkpoint")]
    public bool allowRecoveryAnytime = true;

    public bool IsFlying { get; private set; }
    public bool IsCharging => charging;

    // Small grace window lets landing-related collision scripts observe the
    // flight landing even if Power Boots ends the flight first.
    public bool IsLandingWindow =>
        IsFlying || Time.time - lastFlightEndTime < 0.2f;

    public float Charge01 =>
        Mathf.Clamp01(
            chargeTime /
            Mathf.Max(0.01f, maxChargeTime)
        );

    private Rigidbody rb;

    private bool charging;
    private bool hasLeftGround;

    private float chargeTime;
    private float launchTime;
    private float steeringUsed;
    private float lastFlightEndTime = -999f;

    private Vector2 movementInput;

    // Saved launch checkpoint.
    private Vector3 savedLaunchPosition;
    private Quaternion savedLaunchRotation;
    private PlanetBody savedLaunchPlanet;

    private bool hasCheckpoint;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (playerMovement == null)
            playerMovement = GetComponent<PlayerMovement>();

        if (planetGravity == null)
            planetGravity = GetComponent<PlanetGravity>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        rb.useGravity = false;
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        movementInput = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );

        // Recovery works even if IsFlying became false.
        if (Input.GetKeyDown(recoverKey))
        {
            if (hasCheckpoint &&
                (allowRecoveryAnytime || IsFlying))
            {
                Recover();
                return;
            }
        }

        // Scroll to adjust jump power.
        if (!IsFlying)
        {
            float scroll =
                Input.GetAxis("Mouse ScrollWheel");

            if (Mathf.Abs(scroll) > 0.001f)
            {
                selectedPower +=
                    Mathf.Sign(scroll) * scrollPowerStep;

                selectedPower = Mathf.Clamp(
                    selectedPower,
                    lowestSelectablePower,
                    highestSelectablePower
                );
            }
        }

        if (IsFlying)
            return;

        if (Input.GetKeyDown(KeyCode.LeftShift) &&
            Grounded())
        {
            charging = true;
            chargeTime = 0f;
        }

        if (!charging)
            return;

        if (!Grounded())
        {
            charging = false;
            return;
        }

        if (Input.GetKey(KeyCode.LeftShift))
        {
            chargeTime = Mathf.Min(
                maxChargeTime,
                chargeTime + Time.deltaTime
            );
        }

        if (Input.GetKeyUp(KeyCode.LeftShift))
        {
            Launch();
            charging = false;
        }
    }

    private bool Grounded()
    {
        Vector3 up = transform.up;

        Vector3 origin =
            transform.position + up * 0.1f;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            -up,
            groundCheckDistance,
            groundLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform == transform ||
                hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.collider.GetComponentInParent<PlanetBody>() != null)
                return true;
        }

        return false;
    }

    // Shared with LaunchTrajectoryPreview.
    public Vector3 GetLaunchImpulse()
    {
        Vector3 up = transform.up;

        Vector3 aim = cameraTransform != null
            ? cameraTransform.forward
            : transform.forward;

        Vector3 direction = (
            aim * forwardWeight +
            up * upwardWeight
        ).normalized;

        float upwardAmount =
            Vector3.Dot(direction, up);

        if (upwardAmount < minimumUpwardAngle)
        {
            Vector3 horizontal =
                Vector3.ProjectOnPlane(
                    direction,
                    up
                );

            if (horizontal.sqrMagnitude < 0.001f)
                horizontal = Vector3.ProjectOnPlane(
                    transform.forward,
                    up
                );

            if (horizontal.sqrMagnitude < 0.001f)
                horizontal = Vector3.Cross(up, Vector3.right);

            direction = (
                horizontal.normalized *
                Mathf.Sqrt(
                    1f -
                    minimumUpwardAngle *
                    minimumUpwardAngle
                ) +
                up * minimumUpwardAngle
            ).normalized;
        }

        float maximum = Mathf.Clamp(
            selectedPower,
            lowestSelectablePower,
            highestSelectablePower
        );

        float minimum = Mathf.Min(
            minimumPower,
            maximum * 0.25f
        );

        float power = Mathf.Lerp(
            minimum,
            maximum,
            Charge01
        );

        return direction * power;
    }

    private void Launch()
    {
        // Save checkpoint before launching.
        SaveLaunchCheckpoint();

        Vector3 impulse = GetLaunchImpulse();

        IsFlying = true;
        hasLeftGround = false;

        launchTime = Time.time;
        steeringUsed = 0f;

        rb.AddForce(
            impulse,
            ForceMode.VelocityChange
        );
        GameAudio.PlayLaunch();

        Debug.Log(
            "Power Boots launched with power " +
            impulse.magnitude.ToString("F1")
        );
    }

    private void SaveLaunchCheckpoint()
    {
        savedLaunchPosition = rb.position;
        savedLaunchRotation = rb.rotation;

        // Identify the planet underneath the astronaut.
        savedLaunchPlanet = FindGroundPlanet();

        hasCheckpoint = true;

        Debug.Log(
            "Checkpoint saved on " +
            (savedLaunchPlanet != null
                ? savedLaunchPlanet.name
                : "unknown planet")
        );
    }

    private PlanetBody FindGroundPlanet()
    {
        Vector3 up = transform.up;

        Vector3 origin =
            transform.position + up * 0.1f;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            -up,
            groundCheckDistance,
            groundLayers,
            QueryTriggerInteraction.Ignore
        );

        PlanetBody nearestPlanet = null;
        float nearestDistance = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform == transform ||
                hit.collider.transform.IsChildOf(transform))
                continue;

            PlanetBody planet =
                hit.collider.GetComponentInParent<PlanetBody>();

            if (planet != null &&
                hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                nearestPlanet = planet;
            }
        }

        return nearestPlanet;
    }

    private void FixedUpdate()
    {
        if (!IsFlying)
            return;

        if (!Grounded())
            hasLeftGround = true;

        if (hasLeftGround &&
            Time.time - launchTime >= minimumFlightTime &&
            Grounded())
        {
            EndFlight();
            return;
        }

        ApplyAirSteering();
    }

    private void ApplyAirSteering()
    {
        if (cameraTransform == null)
            return;

        if (movementInput.sqrMagnitude < 0.01f)
            return;

        float remainingBudget =
            totalSteeringBudget - steeringUsed;

        if (remainingBudget <= 0f)
            return;

        Vector3 desiredDirection =
            cameraTransform.right * movementInput.x +
            cameraTransform.forward * movementInput.y;

        if (desiredDirection.sqrMagnitude < 0.001f)
            return;

        desiredDirection.Normalize();

        float velocityChange = Mathf.Min(
            steeringAcceleration * Time.fixedDeltaTime,
            remainingBudget
        );

        rb.AddForce(
            desiredDirection * velocityChange,
            ForceMode.VelocityChange
        );

        steeringUsed += velocityChange;
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryLand(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        TryLand(collision);
    }

    private void TryLand(Collision collision)
    {
        if (!IsFlying ||
            Time.time - launchTime < minimumFlightTime)
            return;

        PlanetBody planet =
            collision.collider.GetComponentInParent<PlanetBody>();

        if (planet == null)
            return;

        EndFlight();
        GameAudio.PlayLanding();

        Debug.Log("Landed on " + planet.name);
    }

    private void EndFlight()
    {
        IsFlying = false;
        lastFlightEndTime = Time.time;
        charging = false;
        chargeTime = 0f;
        steeringUsed = 0f;
        hasLeftGround = false;
    }

    private void Recover()
    {
        if (!hasCheckpoint)
        {
            Debug.LogWarning("No launch checkpoint saved.");
            return;
        }

        // Stop the existing flight.
        EndFlight();

        // Restore last launch position.
        rb.position = savedLaunchPosition;
        rb.rotation = savedLaunchRotation;

        // Remove all existing momentum.
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        Physics.SyncTransforms();

        Debug.Log(
            "Recovered to " +
            (savedLaunchPlanet != null
                ? savedLaunchPlanet.name
                : "last launch position")
        );
    }

    private void OnGUI()
    {
        if (IsFlying)
            return;

        GUI.Label(
            new Rect(15, PlanetMinimap.Bottom + 4, 340, 25),
            "BOOT POWER: " +
            selectedPower.ToString("F0") +
            " | Scroll to adjust"
        );

        if (!charging)
            return;

        GUI.Label(
            new Rect(15, PlanetMinimap.Bottom + 32, 330, 25),
            "CHARGE: " +
            Mathf.RoundToInt(Charge01 * 100f) + "%"
        );

        GUI.Box(
            new Rect(15, PlanetMinimap.Bottom + 62, 220, 24),
            ""
        );

        GUI.Box(
            new Rect(
                17, PlanetMinimap.Bottom + 64,
                216f * Charge01,
                20
            ),
            ""
        );
    }
}
