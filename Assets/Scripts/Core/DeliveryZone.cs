
using UnityEngine;

public class DeliveryZone : MonoBehaviour
{
    [SerializeField] private PlanetBody destination;
    [SerializeField] private Shader beamShader;
    public PlanetBody Destination => delivered ? null : destination;
    public static readonly Color MarkerColor = new Color(1f, .62f, .08f);

    private bool delivered = false;
    private LineRenderer beam;
    private Material beamMaterial;

    private void Start()
    {
        if (destination == null || beamShader == null) return;
        beamMaterial = new Material(beamShader);
        beamMaterial.SetColor("_BaseColor", MarkerColor);
        var beacon = new GameObject("Destination beam");
        beacon.transform.SetParent(transform, false);
        beam = beacon.AddComponent<LineRenderer>();
        beam.sharedMaterial = beamMaterial;
        beam.startWidth = 1.4f;
        beam.endWidth = .35f;
        beam.positionCount = 2;
        Vector3 up = (transform.position - destination.Center).normalized;
        beam.SetPosition(0, transform.position + up * 2f);
        beam.SetPosition(1, transform.position + up * 55f);
    }

    private void OnDestroy()
    {
        if (beamMaterial != null) Destroy(beamMaterial);
    }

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
                    if (beam != null) beam.enabled = false;

                Debug.Log(
                    "Gravity Express: Delivery completed!"
                );
            }
        }
    }
}
