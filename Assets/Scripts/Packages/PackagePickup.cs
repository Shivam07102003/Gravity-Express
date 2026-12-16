
using UnityEngine;

public class PackagePickup : MonoBehaviour
{
    [Header("Pickup Settings")]
    public Transform holdPoint;
    public float pickupRange = 4f;

    private Package carriedPackage;
    private bool deliveryCompleted = false;

    public bool HasPackage => carriedPackage != null;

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

        carriedPackage = null;
        deliveryCompleted = true;

        delivered.transform.SetParent(null);
        Destroy(delivered.gameObject);

        Debug.Log("DELIVERY SUCCESSFUL!");

        return true;
    }

    void OnGUI()
    {
        string message = "";

        if (deliveryCompleted)
        {
            message = "DELIVERY COMPLETE!";
        }
        else if (carriedPackage != null)
        {
            message = "Press Q to Drop Package";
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
