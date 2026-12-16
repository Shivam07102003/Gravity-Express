
using System.Collections.Generic;
using UnityEngine;

public class PackagePickup : MonoBehaviour
{
    [Header("Pickup Settings")]
    public Transform holdPoint;
    public float pickupRange = 4f;

    [Header("Landing Impact Speeds")]
    [SerializeField, Min(0f)] private float roughSpeed = 8f;
    [SerializeField, Min(0f)] private float dangerousSpeed = 14f;
    [SerializeField, Min(0f)] private float hardSpeed = 22f;
    [SerializeField, Min(0f)] private float crashSpeed = 32f;

    private Package carriedPackage;
    private bool deliveryCompleted = false;
    private readonly HashSet<Collider> planetContacts = new();

    public bool HasPackage => carriedPackage != null;

    private void OnCollisionEnter(Collision collision)
    {
        PlanetBody planet = collision.collider.GetComponentInParent<PlanetBody>();
        if (planet == null)
            return;

        bool firstContact = planetContacts.Count == 0;
        planetContacts.Add(collision.collider);
        if (!firstContact || !HasPackage || collision.contactCount == 0)
            return;

        Vector3 outward = (transform.position - planet.Center).normalized;
        float speed = 0f;
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;
            if (Vector3.Dot(normal, outward) > 0.5f)
                speed = Mathf.Max(speed, Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal)));
        }

        if (speed < roughSpeed)
            return;

        if (speed < dangerousSpeed)
        {
            carriedPackage.Slip();
            return;
        }

        int damage = speed >= crashSpeed ? 20 : speed >= hardSpeed ? 10 : 5;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, outward).normalized;
        Vector3 velocity = forward * (0.7f * damage) + outward * (2f + 0.2f * damage);
        carriedPackage.DropFromImpact(planet, damage, velocity, transform.right * (0.55f * damage));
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
            carriedPackage.Drop();
            carriedPackage = null;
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

            Debug.Log("Package picked up!");
        }
    }

    public bool DeliverPackage()
    {
        if (carriedPackage == null ||
            deliveryCompleted)
            return false;

        Package delivered = carriedPackage;
        int condition = delivered.Condition;

        carriedPackage = null;
        deliveryCompleted = true;

        delivered.transform.SetParent(null);
        Destroy(delivered.gameObject);

        FindAnyObjectByType<PauseMenuManager>()?.ShowDeliveryResults(condition);

        Debug.Log("DELIVERY SUCCESSFUL!");

        return true;
    }

    void OnGUI()
    {
        if (deliveryCompleted || Time.timeScale == 0f)
            return;

        string message = "";

        if (carriedPackage != null)
        {
            message = $"Package condition: {carriedPackage.Condition}%   |   Q: Drop";
        }
        else if (FindNearestPackage() != null)
        {
            message = "Press E to Pick Up";
        }

        if (string.IsNullOrEmpty(message))
            return;

        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = 22;
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = Color.white;

        GUI.Box(
            new Rect(
                Screen.width / 2f - 180,
                Screen.height - 100,
                360,
                50
            ),
            message,
            style
        );
    }
}
