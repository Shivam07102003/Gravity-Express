
using System.Collections.Generic;
using UnityEngine;

public class PackagePickup : MonoBehaviour
{
    [Header("Pickup Settings")]
    public Transform holdPoint;
    public float pickupRange = 4f;

    [Header("Landing Impact Speeds")]
    // Normal powered landings should not damage the package. Damage begins
    // only once the impact is clearly outside a controlled landing.
    [SerializeField, Min(0f)] private float roughSpeed = 12f;
    [SerializeField, Min(0f)] private float dangerousSpeed = 25f;
    [SerializeField, Min(0f)] private float mediumHardSpeed = 32f;
    [SerializeField, Min(0f)] private float hardSpeed = 35f;
    [SerializeField, Min(0f)] private float hardVeryHardSpeed = 38f;
    [SerializeField, Min(0f)] private float veryHardSpeed = 40f;
    [SerializeField, Min(0f)] private float superFastSpeed = 48f;

    private Package carriedPackage;
    private Package markedPackage;
    private float markerUntil;
    private string impactNotice;
    private float noticeUntil;
    private PowerBoots powerBoots;
    private Rigidbody playerRigidbody;
    private PlanetBody atmospherePlanet;
    private bool insideAtmosphere;
    private bool deliveryCompleted = false;
    private readonly HashSet<Collider> planetContacts = new();

    public bool HasPackage => carriedPackage != null;

    private Package[] checkpointPackages;
    private Package checkpointCargo;

    public void SaveCheckpoint()
    {
        checkpointCargo = carriedPackage;
        checkpointPackages = FindObjectsByType<Package>();
        foreach (Package package in checkpointPackages) package.SaveCheckpoint();
    }

    public void RestoreCheckpoint()
    {
        if (checkpointPackages == null) return;
        foreach (Package package in checkpointPackages)
            if (package != null) package.RestoreCheckpoint();
        carriedPackage = checkpointCargo;
        markedPackage = null;
        noticeUntil = markerUntil = 0f;
        insideAtmosphere = false;
        atmospherePlanet = null;
        planetContacts.Clear();
    }

    private void Awake()
    {
        powerBoots = GetComponent<PowerBoots>();
        playerRigidbody = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        if (!HasPackage || powerBoots == null || !powerBoots.IsFlying)
        {
            insideAtmosphere = false;
            atmospherePlanet = null;
            return;
        }

        PlanetBody candidate = powerBoots.planetGravity != null
            ? powerBoots.planetGravity.CurrentPlanet
            : null;

        bool inField = candidate != null &&
            Vector3.Distance(transform.position, candidate.Center) <= candidate.GravityRadius;

        if (inField && !insideAtmosphere)
        {
            atmospherePlanet = candidate;
        }

        insideAtmosphere = inField;
    }

    private void OnCollisionEnter(Collision collision)
    {
        PlanetBody planet = collision.collider.GetComponentInParent<PlanetBody>();
        if (planet == null)
            return;

        bool firstContact = planetContacts.Count == 0;
        planetContacts.Add(collision.collider);
        if (!firstContact || !HasPackage || collision.contactCount == 0)
            return;

        // Walking, standing, and ordinary gravity contact must never damage
        // the package. Only a Power Boots landing can arm impact damage.
        if (powerBoots != null && !powerBoots.IsLandingWindow)
            return;

        Vector3 outward = (transform.position - planet.Center).normalized;
        float speed = 0f;
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;
            if (Vector3.Dot(normal, outward) > 0.5f)
                speed = Mathf.Max(speed, Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal)));
        }

        if (powerBoots != null && powerBoots.LaunchedAboveMarkerLimit)
            speed = Mathf.Max(speed, dangerousSpeed);

        if (speed < roughSpeed)
            return;

        float impactSpeed = speed;

        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, outward).normalized;
        Vector3 slipDirection = Vector3.ProjectOnPlane(
            transform.forward + collision.relativeVelocity * .04f,
            outward);

        // Soft landing: no damage and no drop. The catch animation is purely
        // visual and gives the player feedback without punishing control.
        if (impactSpeed < dangerousSpeed)
        {
            carriedPackage.Slip(0, slipDirection);
            GameAudio.PlayLanding();
            return;
        }

        // Medium landing: 1-5% damage.
        if (impactSpeed < mediumHardSpeed)
        {
            int damage = Random.Range(1, 6);
            DropPackage(planet, damage, forward, outward, 7f, "Firm");
            return;
        }

        // Medium-to-hard landing: 6-10% damage.
        if (impactSpeed < hardSpeed)
        {
            int damage = Random.Range(6, 11);
            DropPackage(planet, damage, forward, outward, 10f, "Rough");
            return;
        }

        // Hard landing: 11-15% damage.
        if (impactSpeed < hardVeryHardSpeed)
        {
            int damage = Random.Range(11, 16);
            DropPackage(planet, damage, forward, outward, 14f, "Hard");
            return;
        }

        // Hard-to-very-hard landing: 16-20% damage.
        if (impactSpeed < veryHardSpeed)
        {
            int damage = Random.Range(16, 21);
            DropPackage(planet, damage, forward, outward, 18f, "Severe");
            return;
        }

        // Very-hard landing: 21-30% damage.
        if (impactSpeed < superFastSpeed)
        {
            int damage = Random.Range(21, 31);
            DropPackage(planet, damage, forward, outward, 23f, "Very hard");
            return;
        }

        // Super-fast landing: 30-45% damage.
        int catastrophicDamage = Random.Range(30, 46);
        DropPackage(planet, catastrophicDamage, forward, outward, 28f, "Extreme");
    }

    private void DropPackage(
        PlanetBody planet,
        int damage,
        Vector3 forward,
        Vector3 outward,
        float throwSpeed,
        string severity)
    {
        if (forward.sqrMagnitude < .001f)
            forward = Vector3.Cross(transform.right, outward).normalized;
        Vector3 velocity = (forward + outward * .7f).normalized * throwSpeed;
        Vector3 spin = (transform.right + outward * .45f).normalized * (.55f * throwSpeed);
        int before = carriedPackage.Condition;
        carriedPackage.DropFromImpact(planet, damage, velocity, spin);
        impactNotice = $"{severity} landing   −{before - carriedPackage.Condition}%   |   Condition {carriedPackage.Condition}%";
        noticeUntil = Time.time + 4f;
        markedPackage = carriedPackage;
        markerUntil = Time.time + 9f;
        carriedPackage = null;
    }

    private void OnCollisionExit(Collision collision)
    {
        planetContacts.Remove(collision.collider);
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        if (deliveryCompleted) return;

        if (Input.GetKeyDown(KeyCode.E) &&
            carriedPackage == null)
        {
            TryPickup();
        }

        if (Input.GetKeyDown(KeyCode.Q) &&
            carriedPackage != null)
        {
            PlanetBody surface = powerBoots.planetGravity.CurrentPlanet;
            if (surface == null || !powerBoots.playerMovement.IsGrounded)
            {
                impactNotice = "Land before setting down the package";
                noticeUntil = Time.time + 2f;
                return;
            }
            carriedPackage.Drop(surface);
            carriedPackage = null;
            GameAudio.PlayDrop();
        }
    }

    Package FindNearestPackage()
    {
        Package[] packages =
            FindObjectsByType<Package>();

        Package nearest = null;
        float closestDistance = pickupRange;

        foreach (Package package in packages)
        {
            if (package.isCarried) continue;

            float distance = Vector3.Distance(
                transform.position,
                package.transform.position
            );

            if (distance <= closestDistance)
            {
                closestDistance = distance;
                nearest = package;
            }
        }

        return nearest;
    }

    void TryPickup()
    {
        if (holdPoint == null)
        {
            Debug.LogError(
                "PackageHoldPoint is not assigned!"
            );
            return;
        }

        Package nearest = FindNearestPackage();

        if (nearest != null)
        {
            nearest.PickUp(holdPoint);
            carriedPackage = nearest;
            markedPackage = null;
            GameAudio.PlayPickup();

            Debug.Log("Package picked up!");
        }
    }

    public bool DeliverPackage()
    {
        if (carriedPackage == null || deliveryCompleted)
            return false;

        Package delivered = carriedPackage;
        int condition = delivered.Condition;

        carriedPackage = null;
        deliveryCompleted = true;

        delivered.transform.SetParent(null);
        Destroy(delivered.gameObject);

        GameAudio.PlayDelivery();
        FindAnyObjectByType<PauseMenuManager>()?.ShowDeliveryResults(condition);

        Debug.Log("DELIVERY SUCCESSFUL!");

        return true;
    }

    void OnGUI()
    {
        if (deliveryCompleted || Time.timeScale == 0f)
            return;

        string message = "";

        if (markedPackage != null && Time.time < markerUntil && Camera.main != null)
        {
            Vector3 point = Camera.main.WorldToScreenPoint(markedPackage.transform.position);
            if (point.z < 0f) point.x = Screen.width - point.x;
            float x = Mathf.Clamp(point.x - 55f, 4f, Screen.width - 114f);
            float y = Mathf.Clamp(Screen.height - point.y - 32f, 4f, Screen.height - 30f);
            int distance = Mathf.RoundToInt(Vector3.Distance(transform.position, markedPackage.transform.position));
            GUI.Box(new Rect(x, y, 110f, 25f), $"Package  {distance} m");
        }

        if (Time.time < noticeUntil)
        {
            GUIStyle impactStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 17,
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(12, 12, 5, 5)
            };
            impactStyle.normal.textColor = new Color(1f, .76f, .38f, 1f);
            GUI.color = new Color(.18f, .045f, .015f, .94f);
            Rect impactRect = new Rect(Screen.width / 2f - 230, Screen.height - 144, 460, 38);
            GUI.Box(impactRect, "", impactStyle);
            GUI.color = Color.white;
            GUI.Label(impactRect, "IMPACT REPORT  //  " + impactNotice, impactStyle);
        }

        if (carriedPackage != null)
        {
            message = $"CARGO INTEGRITY  //  {carriedPackage.Condition}%";
        }
        else if (FindNearestPackage() != null)
        {
            message = "E  //  ACQUIRE CARGO";
        }

        if (string.IsNullOrEmpty(message))
            return;

        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = 18;
        style.fontStyle = FontStyle.Bold;
        style.padding = new RectOffset(14, 14, 7, 7);
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = new Color(.72f, .95f, 1f, 1f);

        GUI.color = new Color(.01f, .06f, .13f, .92f);
        Rect cargoRect = new Rect(
            Screen.width / 2f - 180,
            Screen.height - 100,
            360,
            50
        );
        GUI.Box(cargoRect, "", style);
        GUI.color = Color.white;
        GUI.Label(cargoRect, message, style);
    }
}
