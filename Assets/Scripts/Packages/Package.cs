
using UnityEngine;

public class Package : MonoBehaviour
{
    public bool isCarried = false;
    [Header("Pickup Station")]
    public bool showPickupStation = false;
    public int Condition { get; private set; } = 100;

    private Rigidbody rb;
    private Collider packageCollider;
    private float slipRemaining;
    private float slipElapsed;
    private int pendingSlipDamage;
    private Vector3 slipStartPosition;
    private Quaternion slipStartRotation;
    private Vector3 slipDirection;
    private GameObject stationVisuals;
    private Transform savedParent, savedGravityTarget;
    private Vector3 savedPosition, savedVelocity, savedSpin;
    private Quaternion savedRotation;
    private bool savedKinematic, savedCarried, savedStationVisible;
    private int savedCondition;

    public void SaveCheckpoint()
    {
        savedParent = transform.parent;
        savedPosition = transform.localPosition;
        savedRotation = transform.localRotation;
        savedCondition = Condition;
        savedCarried = isCarried;
        savedKinematic = rb.isKinematic;
        savedVelocity = rb.linearVelocity;
        savedSpin = rb.angularVelocity;
        savedGravityTarget = GetComponent<PackageGravity>().planet;
        savedStationVisible = stationVisuals != null && stationVisuals.activeSelf;
    }

    public void RestoreCheckpoint()
    {
        Condition = savedCondition;
        isCarried = savedCarried;
        slipRemaining = 0f;
        rb.isKinematic = true;
        transform.SetParent(savedParent, true);
        transform.SetLocalPositionAndRotation(savedCarried ? Vector3.zero : savedPosition,
            savedCarried ? Quaternion.identity : savedRotation);
        packageCollider.enabled = !savedCarried;
        GetComponent<PackageGravity>().planet = savedGravityTarget;
        if (stationVisuals != null) stationVisuals.SetActive(savedStationVisible);
        rb.isKinematic = savedKinematic;
        if (!savedKinematic)
        {
            rb.linearVelocity = savedVelocity;
            rb.angularVelocity = savedSpin;
        }
    }
    private const float SlipDuration = 0.42f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        packageCollider = GetComponent<Collider>();

        if (showPickupStation)
        {
            rb.isKinematic = true;
            CreatePickupStation();
        }
    }

    public void PickUp(Transform holdPoint)
    {
        isCarried = true;

        rb.isKinematic = true;
        packageCollider.enabled = false;
        if (stationVisuals != null)
            stationVisuals.SetActive(false);

        transform.SetParent(holdPoint);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public void Slip()
    {
        Slip(0, Vector3.right);
    }

    public void Slip(int damage, Vector3 direction)
    {
        slipRemaining = SlipDuration;
        slipElapsed = 0f;
        pendingSlipDamage = Mathf.Max(0, damage);
        slipStartPosition = transform.localPosition;
        slipStartRotation = transform.localRotation;
        slipDirection = direction.sqrMagnitude > 0.001f
            ? direction.normalized
            : Vector3.right;

        // The package remains attached: this is the astronaut catching it,
        // rather than a full drop and respawn cycle.
        if (pendingSlipDamage > 0)
            Condition = Mathf.Max(0, Condition - pendingSlipDamage);
    }

    private void LateUpdate()
    {
        if (!isCarried || slipRemaining <= 0f)
            return;

        slipElapsed += Time.deltaTime;
        slipRemaining = Mathf.Max(0f, SlipDuration - slipElapsed);
        float progress = Mathf.Clamp01(slipElapsed / SlipDuration);
        float dip = Mathf.Sin(Mathf.PI * progress);
        float catchTilt = Mathf.Sin(Mathf.PI * progress) * (1f - progress * .35f);
        transform.localPosition = slipStartPosition
            + slipDirection * (.16f * dip)
            + Vector3.down * (.12f * dip);
        transform.localRotation = slipStartRotation
            * Quaternion.Euler(22f * catchTilt, 8f * catchTilt, -12f * catchTilt);

        if (slipRemaining <= 0f)
        {
            transform.localPosition = slipStartPosition;
            transform.localRotation = slipStartRotation;
            pendingSlipDamage = 0;
        }
    }

    public void DropFromImpact(PlanetBody planet, int damage, Vector3 velocity, Vector3 spin)
    {
        Vector3 releasePoint = transform.position;
        Drop(planet);
        Condition = Mathf.Max(0, Condition - damage);
        GameAudio.PlayDamage();
        // Start clear of the surface so the landing callback cannot pin the
        // cargo to the planet on the same step as the throw.
        Vector3 radial = releasePoint - planet.Center;
        Vector3 outward = radial.normalized;
        Vector3 throwDirection = Vector3.ProjectOnPlane(velocity, outward).normalized;
        float clearance = packageCollider.bounds.extents.magnitude + .25f;
        rb.position = planet.Center + outward * Mathf.Max(radial.magnitude, planet.SurfaceRadius + clearance)
            + throwDirection * clearance;
        rb.linearVelocity = Vector3.ClampMagnitude(velocity, 28f);
        rb.maxAngularVelocity = 16f;
        rb.angularVelocity = Vector3.ClampMagnitude(spin, rb.maxAngularVelocity);
    }

    public void Drop(PlanetBody planet)
    {
        isCarried = false;
        slipRemaining = 0f;

        var player = GetComponentInParent<PackagePickup>();
        transform.SetParent(null, true);
        GetComponent<PackageGravity>().planet = planet.transform;

        packageCollider.enabled = true;
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        if (player != null)
            foreach (var collider in player.GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(packageCollider, collider);
    }

    private void OnCollisionStay(Collision collision)
    {
        if (isCarried || rb.isKinematic) return;
        var surface = collision.collider.GetComponentInParent<PlanetBody>();
        if (surface == null) return;
        if (surface.surfaceCollider != null && collision.collider != surface.surfaceCollider) return;
        Vector3 outward = (rb.position - surface.Center).normalized;
        if (Vector3.Dot(rb.linearVelocity, outward) > .5f) return;
        // Let the box bounce and roll before anchoring it to a moving planet.
        float friction = Mathf.Exp(-2f * Time.fixedDeltaTime);
        rb.linearVelocity *= friction;
        rb.angularVelocity *= friction;
        if (rb.linearVelocity.sqrMagnitude > .36f || rb.angularVelocity.sqrMagnitude > .36f) return;

        // Resolve penetration before freezing the box at its resting pose.
        if (Physics.ComputePenetration(packageCollider, rb.position, rb.rotation,
            collision.collider, collision.collider.transform.position, collision.collider.transform.rotation,
            out Vector3 direction, out float distance))
            rb.position += direction * (distance + .01f);
        rb.isKinematic = true;
        transform.SetParent(surface.transform, true);
    }

    private void CreatePickupStation()
    {
        stationVisuals = new GameObject("PastelPickupStation");
        stationVisuals.transform.SetParent(transform, false);

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material material = shader != null ? new Material(shader) : null;
        if (material != null)
            material.color = new Color(.45f, .9f, .95f, .8f);

        GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pad.name = "StationPad";
        pad.transform.SetParent(stationVisuals.transform, false);
        pad.transform.localPosition = Vector3.down * .42f;
        pad.transform.localScale = new Vector3(2.4f, .035f, 2.4f);
        Destroy(pad.GetComponent<Collider>());
        if (material != null) pad.GetComponent<Renderer>().sharedMaterial = material;

        GameObject beacon = new GameObject("StationBeacon");
        beacon.transform.SetParent(stationVisuals.transform, false);
        LineRenderer line = beacon.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = 32;
        line.startWidth = .045f;
        line.endWidth = .045f;
        line.sharedMaterial = material;
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / line.positionCount;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * 1.55f, -.3f, Mathf.Sin(angle) * 1.55f));
        }

        Light light = stationVisuals.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(.5f, .9f, 1f);
        light.range = 5f;
        light.intensity = 1.5f;
    }
}
