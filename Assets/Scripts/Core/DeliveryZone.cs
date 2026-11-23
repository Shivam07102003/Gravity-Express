
using UnityEngine;

public class DeliveryZone : MonoBehaviour
{
    private bool delivered = false;

    void OnTriggerEnter(Collider other)
    {
        CheckDelivery(other);
    }

    void OnTriggerStay(Collider other)
    {
        CheckDelivery(other);
    }

    void CheckDelivery(Collider other)
    {
        if (delivered) return;

        PackagePickup player =
            other.GetComponentInParent<PackagePickup>();

        if (player == null) return;

        if (player.HasPackage)
        {
            if (player.DeliverPackage())
            {
                delivered = true;

                Debug.Log(
                    "Gravity Express: Delivery completed!"
                );
            }
        }
    }
}
