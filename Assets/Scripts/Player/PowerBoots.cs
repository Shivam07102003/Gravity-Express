using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PowerBoots : MonoBehaviour
{
    [Header("References")]
    public Transform cameraTransform;
    public PlayerMovement playerMovement;
    public PlanetGravity planetGravity;

    [Header("Charged Jump")]
    public float maxChargeTime = 1.2f;
    public float minimumPower = 10f;
    public float maximumPower = 42f;

    [Header("Adjustable Power")]
    public float selectedPower = 45f;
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

    [Header("Air Steering")]
    public float steeringAcceleration = 12f;
    private const float BoostSpeed = 18f;
    private bool boostUsed;

    [Header("Boost Recharge")]
    [Tooltip("Completed high-power flights needed to recharge the boost.")]
    [Range(2, 3)] public int longJumpsPerBoost = 3;
    [Tooltip("Minimum launch impulse that counts as a proper long jump.")]
    public float longJumpPowerThreshold = 55f;
    private int longJumpsSinceBoost;
    private bool currentJumpCanRecharge;

    [Header("Landing and Recovery")]
    public float minimumFlightTime = 0.35f;
    public float groundCheckDistance = 1.7f;
    public LayerMask groundLayers = ~0;
    public KeyCode recoverKey = KeyCode.R;

    [Header("Checkpoint")]
    private const float DeepSpaceTimeout = 40f;
    private const float SpaceCruiseSpeed = 65f;
    private const float CoastDrag = .055f;
    private const float ReverseBrakeFraction = .2f;
    private const float DescentDrag = 3f;
    private float timeOutsideGravity;
    private const float MissedJumpTimeout = 10f;
    private float timeOffCourse;
    private float RecoveryRemaining => Mathf.Min(DeepSpaceTimeout - timeOutsideGravity,
        timeOffCourse > 0f ? MissedJumpTimeout - timeOffCourse : float.PositiveInfinity);

    public bool IsFlying { get; private set; }
    public bool IsCharging => charging;
    private float firstMarkerPower;
    public bool LaunchedAboveMarkerLimit { get; private set; }

    public void RecordLandingMarker()
    {
        if (charging && firstMarkerPower == 0f)
            firstMarkerPower = selectedPower;
    }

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
    private float lastFlightEndTime = -999f;

    private Vector2 movementInput;
    private float verticalFlightInput;

    // Saved launch checkpoint.
    private Vector3 savedLaunchPosition;
    private Quaternion savedLaunchRotation;
    private PlanetBody savedLaunchPlanet;

    private bool hasCheckpoint;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;

    private void Start()
    {
        spawnPosition = rb.position;
        spawnRotation = rb.rotation;
    }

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
        verticalFlightInput = IsFlying
            ? (Input.GetKey(KeyCode.Space) ? 1f : 0f) -
              (Input.GetKey(KeyCode.LeftControl) ? 1f : 0f)
            : 0f;

        if (Input.GetKeyDown(recoverKey) && hasCheckpoint && !IsFlying && playerMovement.IsGrounded)
        {
            Recover();
            return;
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
        {
            if (Input.GetKeyDown(KeyCode.F)) Boost();
            return;
        }

        if (Input.GetKeyDown(KeyCode.LeftShift) &&
            Grounded())
        {
            charging = true;
            firstMarkerPower = 0f;
            GameAudio.PlayCharge();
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
        LaunchedAboveMarkerLimit = firstMarkerPower > 0f && selectedPower > 2f * firstMarkerPower;
        currentJumpCanRecharge = impulse.magnitude >= longJumpPowerThreshold;

        IsFlying = true;
        hasLeftGround = false;

        launchTime = Time.time;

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

    private void Boost()
    {
        if (!IsFlying || boostUsed || Time.timeScale == 0f) return;
        boostUsed = true;
        longJumpsSinceBoost = 0;
        Vector3 aim = cameraTransform != null ? cameraTransform.forward : transform.forward;
        rb.AddForce(aim * BoostSpeed, ForceMode.VelocityChange);
        GameAudio.PlayBoost();
    }

    private void SaveLaunchCheckpoint()
    {
        savedLaunchPosition = rb.position;
        savedLaunchRotation = rb.rotation;

        // Identify the planet underneath the astronaut.
        savedLaunchPlanet = FindGroundPlanet();
        if (savedLaunchPlanet != null)
        {
            Transform planet = savedLaunchPlanet.transform;
            savedLaunchPosition = planet.InverseTransformPoint(rb.position);
            savedLaunchRotation = Quaternion.Inverse(planet.rotation) * rb.rotation;
        }
        GetComponent<PackagePickup>()?.SaveCheckpoint();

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
        if (planetGravity.IsInGravityField || playerMovement.IsGrounded)
        {
            timeOutsideGravity = 0f;
            timeOffCourse = 0f;
        }
        else
        {
            int previousSecond = Mathf.CeilToInt(RecoveryRemaining);
            timeOutsideGravity += Time.fixedDeltaTime;
            timeOffCourse = planetGravity.HasGravityFieldAhead(rb.position, rb.linearVelocity)
                ? 0f : timeOffCourse + Time.fixedDeltaTime;
            int remainingSeconds = Mathf.CeilToInt(RecoveryRemaining);
            if (remainingSeconds < previousSecond && remainingSeconds > 0 && remainingSeconds <= 5)
                GameAudio.PlayWarning();
            if (RecoveryRemaining <= 0f)
            {
                Recover();
                return;
            }
        }

        float dragSpeedLoss = 0f;
        if (IsFlying || !playerMovement.IsGrounded)
        {
            Vector3 velocity = rb.linearVelocity;
            Vector3 afterDrag = ApplyFlightDrag(velocity, rb.position,
                planetGravity.CurrentPlanet, Time.fixedDeltaTime);
            dragSpeedLoss = Mathf.Max(0f, velocity.magnitude - afterDrag.magnitude);
            rb.linearVelocity = afterDrag;
        }

        if (!IsFlying)
        {
            if (!playerMovement.IsGrounded)
                ApplyAirSteering(dragSpeedLoss);
            return;
        }

        if (!Grounded())
            hasLeftGround = true;

        if (hasLeftGround &&
            Time.time - launchTime >= minimumFlightTime &&
            Grounded())
        {
            EndFlight();
            return;
        }

        ApplyAirSteering(dragSpeedLoss);
    }

    public static Vector3 ApplyFlightDrag(Vector3 velocity, Vector3 position, PlanetBody planet, float step)
    {
        velocity *= Mathf.Exp(-CoastDrag * step);
        if (planet == null) return velocity;

        Vector3 toCenter = planet.Center - position;
        Vector3 inward = toCenter.normalized;
        float descentSpeed = Vector3.Dot(velocity, inward);
        if (descentSpeed <= 0f) return velocity;

        // Increase braking through the atmosphere while preserving lateral steering.
        float depth = Mathf.InverseLerp(planet.GravityRadius, planet.SurfaceRadius, toCenter.magnitude);
        float braking = 1f - Mathf.Exp(-DescentDrag * depth * step);
        return velocity - inward * (descentSpeed * braking);
    }

    private void ApplyAirSteering(float dragSpeedLoss)
    {
        if (cameraTransform == null)
            return;

        Vector3 desiredDirection =
            cameraTransform.right * movementInput.x +
            cameraTransform.forward * movementInput.y;

        if (IsFlying)
            desiredDirection += cameraTransform.up * verticalFlightInput;

        if (!IsFlying && planetGravity.IsInGravityField)
            desiredDirection = Vector3.ProjectOnPlane(desiredDirection, planetGravity.Up);

        if (desiredDirection.sqrMagnitude < 0.001f)
            return;

        desiredDirection.Normalize();

        float velocityChange = Mathf.Min(
            steeringAcceleration * Time.fixedDeltaTime,
            Mathf.Max(0f, SpaceCruiseSpeed - Vector3.Dot(rb.linearVelocity, desiredDirection))
        );

        Vector3 steering = desiredDirection * velocityChange;
        Vector3 heading = rb.linearVelocity.normalized;
        float opposing = -Vector3.Dot(steering, heading);
        float brakeLimit = dragSpeedLoss * ReverseBrakeFraction;
        if (opposing > brakeLimit)
            steering += heading * (opposing - brakeLimit);

        rb.AddForce(steering, ForceMode.VelocityChange);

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

        RegisterLongJumpLanding();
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
        hasLeftGround = false;
    }

    private void RegisterLongJumpLanding()
    {
        if (!boostUsed || !currentJumpCanRecharge)
            return;

        longJumpsSinceBoost++;
        currentJumpCanRecharge = false;
        if (longJumpsSinceBoost >= Mathf.Clamp(longJumpsPerBoost, 2, 3))
        {
            boostUsed = false;
            longJumpsSinceBoost = 0;
            Debug.Log("Power Boots boost recharged after long jumps.");
        }
    }

    private void Recover()
    {
        LaunchedAboveMarkerLimit = false;
        GameAudio.PlayRecovery();
        // Stop the existing flight.
        EndFlight();
        timeOutsideGravity = 0f;
        timeOffCourse = 0f;

        // Restore last launch position.
        rb.position = hasCheckpoint ? savedLaunchPosition : spawnPosition;
        rb.rotation = hasCheckpoint ? savedLaunchRotation : spawnRotation;
        if (hasCheckpoint && savedLaunchPlanet != null)
        {
            Transform planet = savedLaunchPlanet.transform;
            rb.position = planet.TransformPoint(savedLaunchPosition);
            rb.rotation = planet.rotation * savedLaunchRotation;
        }
        if (hasCheckpoint) GetComponent<PackagePickup>()?.RestoreCheckpoint();

        // Remove all existing momentum.
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        Physics.SyncTransforms();

        Debug.Log(
            "Recovered to " +
            (savedLaunchPlanet != null
                ? savedLaunchPlanet.name
                : hasCheckpoint ? "last launch position" : "starting position")
        );
    }

    private void OnGUI()
    {
        if (Time.timeScale == 0f) return;
        float remaining = RecoveryRemaining;
        if (remaining <= 5f)
        {
            GUI.Box(new Rect(Screen.width / 2f - 125f, 16f, 250f, 28f),
                $"Deep space recovery in {Mathf.CeilToInt(remaining)}");
        }

        if (IsFlying)
        {
            var button = new Rect(15, PlanetMinimap.Bottom + 4, 160, 30);
            if (boostUsed)
                GUI.Box(button, $"Boost recharging {longJumpsSinceBoost}/{Mathf.Clamp(longJumpsPerBoost, 2, 3)}");
            else if (GUI.Button(button, "Boost [F]"))
                Boost();
            GUI.Label(new Rect(15, PlanetMinimap.Bottom + 36, 245, 24),
                "Space: Up  |  Left Ctrl: Down");
            return;
        }

        GUIStyle powerStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Bold,
            padding = new RectOffset(14, 14, 6, 6)
        };
        powerStyle.normal.textColor = new Color(.66f, .95f, 1f, 1f);
        GUI.color = new Color(.01f, .06f, .13f, .9f);
        GUI.Box(new Rect(15, PlanetMinimap.Bottom + 4, 360, 34), "", powerStyle);
        GUI.color = Color.white;
        GUI.Label(new Rect(29, PlanetMinimap.Bottom + 8, 332, 25),
            "BOOT POWER  //  " + selectedPower.ToString("F0") + "%", powerStyle);

        GUIStyle hintStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Normal
        };
        hintStyle.normal.textColor = new Color(.72f, .8f, .9f, 1f);
        GUI.Label(new Rect(29, PlanetMinimap.Bottom + 39, 330, 20),
            "SCROLL  //  ADJUST THRUST", hintStyle);

        if (!charging)
            return;

        GUI.Label(
            new Rect(15, PlanetMinimap.Bottom + 32, 330, 25),
            "THRUST CHARGE  //  " +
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
