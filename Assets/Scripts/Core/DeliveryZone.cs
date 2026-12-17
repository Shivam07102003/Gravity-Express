
using UnityEngine;

public class DeliveryZone : MonoBehaviour
{
    [SerializeField] private PlanetBody destination;
    [SerializeField] private Shader beamShader;
    [SerializeField] private bool showDeliveryStation = true;
    public PlanetBody Destination => delivered ? null : destination;
    public static readonly Color MarkerColor = new Color(1f, .62f, .08f);

    private bool delivered = false;
    private LineRenderer beam;
    private Material beamMaterial;
    private GameObject stationVisuals;

    private void Start()
    {
        SnapToDestinationPlanet();

        if (showDeliveryStation)
            CreateDeliveryStation();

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

    private void SnapToDestinationPlanet()
    {
        if (destination == null) return;

        Vector3 outward = Vector3.up;
        transform.position = destination.Center
            + outward * (destination.SurfaceRadius + .35f);
        transform.rotation = Quaternion.FromToRotation(Vector3.up, outward);
    }

    private void LateUpdate()
    {
        // PlanetAutoManager applies the final route layout at runtime. Keep
        // the station attached if that reposition happens after Start.
        if (!delivered)
        {
            SnapToDestinationPlanet();
            if (beam != null && destination != null)
            {
                Vector3 up = (transform.position - destination.Center).normalized;
                beam.SetPosition(0, transform.position + up * 2f);
                beam.SetPosition(1, transform.position + up * 55f);
            }
        }
    }

    private void OnDestroy()
    {
        if (beamMaterial != null) Destroy(beamMaterial);
    }

    private void CreateDeliveryStation()
    {
        stationVisuals = new GameObject("DeliveryStation");
        stationVisuals.transform.SetParent(transform, false);

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material material = shader != null ? new Material(shader) : null;
        if (material != null)
            material.color = new Color(1f, .68f, .35f, .9f);

        GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        platform.name = "DeliveryPad";
        platform.transform.SetParent(stationVisuals.transform, false);
        platform.transform.localPosition = Vector3.down * .32f;
        platform.transform.localScale = new Vector3(2.8f, .04f, 2.8f);
        Destroy(platform.GetComponent<Collider>());
        if (material != null)
            platform.GetComponent<Renderer>().sharedMaterial = material;

        GameObject ringObject = new GameObject("DeliveryRing");
        ringObject.transform.SetParent(stationVisuals.transform, false);
        LineRenderer ring = ringObject.AddComponent<LineRenderer>();
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = 40;
        ring.startWidth = .07f;
        ring.endWidth = .07f;
        ring.sharedMaterial = material;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / ring.positionCount;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * 2.1f, -.2f, Mathf.Sin(angle) * 2.1f));
        }

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "DeliveryMarker";
        marker.transform.SetParent(stationVisuals.transform, false);
        marker.transform.localPosition = Vector3.up * .22f;
        marker.transform.localScale = new Vector3(.28f, .08f, .28f);
        Destroy(marker.GetComponent<Collider>());
        if (material != null)
            marker.GetComponent<Renderer>().sharedMaterial = material;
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
