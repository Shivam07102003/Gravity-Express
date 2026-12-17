using UnityEngine;

// Attach this component to EVERY planet that the astronaut can land on.
// Put a non-trigger SphereCollider on the same object and assign it below.
[DisallowMultipleComponent]
public class PlanetBody : MonoBehaviour
{
    private void Start() => PlanetLandmarks.Build(this);

    [Header("Planet Surface")]
    public SphereCollider surfaceCollider;
    public float fallbackSurfaceRadius = 10f;

    [Header("Gravity")]
    public float gravityStrength = 14f;
    [Tooltip("Makes larger planets pull more strongly and small planets feel lighter.")]
    public bool scaleGravityWithSize = true;
    [Min(0.1f)] public float gravityReferenceRadius = 10f;
    [Min(1f)] public float maxSizeGravityMultiplier = 2.5f;
    [Min(1f)] public float maxGravityRangeMultiplier = 3.5f;
    [Tooltip("Larger planets receive a wider atmosphere/gravity aura, keeping meteor belts away from their surfaces.")]
    public bool scaleGravityRangeWithSize = true;
    [Tooltip("How far gravity extends beyond the physical surface, in world units")]
    public float gravityRange = 28f;
    [Tooltip("Gravity fades near the outside of the gravity field")]
    public float edgeFadeDistance = 10f;

    [Header("Scene View Visualization")]
    public bool showGravityBoundary = true;
    public Color boundaryColor = new Color(0.2f, 0.9f, 1f, 0.6f);

    private SphereCollider Surface
    {
        get
        {
            if (surfaceCollider == null)
                surfaceCollider = GetComponent<SphereCollider>();
            return surfaceCollider;
        }
    }

    public Vector3 Center
    {
        get
        {
            SphereCollider sc = Surface;
            return sc != null ? sc.transform.TransformPoint(sc.center) : transform.position;
        }
    }

    public float SurfaceRadius
    {
        get
        {
            SphereCollider sc = Surface;
            if (sc == null) return Mathf.Max(0.1f, fallbackSurfaceRadius);
            Vector3 scale = sc.transform.lossyScale;
            float biggestScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            return sc.radius * biggestScale;
        }
    }

    public float GravityRadius
    {
        get
        {
            float sizeMultiplier = scaleGravityRangeWithSize
                ? Mathf.Min(maxGravityRangeMultiplier, SurfaceRadius / Mathf.Max(0.1f, gravityReferenceRadius))
                : 1f;
            return SurfaceRadius + Mathf.Max(0f, gravityRange) * sizeMultiplier;
        }
    }

    // Kept for compatibility with scripts using these method names.
    public Vector3 GetGravityDirection(Vector3 position)
    {
        return (Center - position).normalized;
    }

    public float GetDistance(Vector3 position)
    {
        return Vector3.Distance(Center, position);
    }

    public float GetGravityStrengthAt(Vector3 position)
    {
        float distance = GetDistance(position);
        if (distance >= GravityRadius) return 0f;

        float fade = Mathf.Clamp01((GravityRadius - distance) /
            Mathf.Max(0.01f, edgeFadeDistance));
        fade = fade * fade * (3f - 2f * fade); // smooth falloff at outer edge
        float sizeMultiplier = scaleGravityWithSize
            ? Mathf.Min(maxSizeGravityMultiplier, SurfaceRadius / Mathf.Max(0.1f, gravityReferenceRadius))
            : 1f;
        return Mathf.Max(0f, gravityStrength) * sizeMultiplier * fade;
    }

    private void OnDrawGizmos()
    {
        if (!showGravityBoundary) return;
        Gizmos.color = boundaryColor;
        Gizmos.DrawWireSphere(Center, GravityRadius);
    }
}
