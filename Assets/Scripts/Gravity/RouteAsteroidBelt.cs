using UnityEngine;
using System.Collections.Generic;

// A single broad, rotating asteroid belt that spans the route instead of
// placing a separate ring around one planet.
public sealed class RouteAsteroidBelt : MonoBehaviour
{
    public GameObject[] asteroidPrefabs;
    public int asteroidCount = 260;
    public float beltRadius = 1450f;
    public float beltWidth = 140f;
    public float verticalWidth = 90f;
    [Tooltip("Horizontal route direction used to align the belt with entry and exit jumps.")]
    public Vector3 corridorDirection = Vector3.right;
    // Asteroid.obj is authored at a small import scale. These values produce
    // readable rocks without making the belt feel like a wall of debris.
    public float minAsteroidScale = 100f;
    public float maxAsteroidScale = 600f;
    public float minOrbitSpeed = .35f;
    public float maxOrbitSpeed = 1.6f;
    public int randomSeed = 74321;

    private struct VisualRock
    {
        public Transform transform;
        public Vector3 offset, spinAxis;
        public Quaternion rotation;
        public float orbitSpeed, spinSpeed;
    }

    private readonly List<VisualRock> visualRocks = new List<VisualRock>();
    private float visualTime;
    private float nextVisualUpdate;

    private void Update()
    {
        visualTime += Time.deltaTime;
        if (visualTime < nextVisualUpdate) return;
        nextVisualUpdate = visualTime + 1f / 30f;
        foreach (VisualRock rock in visualRocks)
        {
            Quaternion orbit = Quaternion.AngleAxis(visualTime * rock.orbitSpeed, Vector3.up);
            Quaternion spin = Quaternion.AngleAxis(visualTime * rock.spinSpeed, rock.spinAxis);
            rock.transform.SetLocalPositionAndRotation(orbit * rock.offset, rock.rotation * spin);
        }
    }

    private void Start()
    {
        if (asteroidPrefabs == null || asteroidPrefabs.Length == 0 || asteroidCount <= 0) return;

        GameObject anchorObject = new GameObject("AsteroidBeltOrbitCenter");
        anchorObject.transform.SetParent(transform, false);
        anchorObject.transform.position = transform.position;
        Transform orbitCenter = anchorObject.transform;
        Quaternion beltOrientation = Quaternion.LookRotation(
            Vector3.ProjectOnPlane(corridorDirection, Vector3.up).normalized,
            Vector3.up);

        Transform container = new GameObject("RouteAsteroidBelt_Asteroids").transform;
        container.SetParent(transform, false);

        System.Random random = new System.Random(randomSeed);
        for (int i = 0; i < asteroidCount; i++)
        {
            GameObject prefab = asteroidPrefabs[random.Next(asteroidPrefabs.Length)];
            if (prefab == null) continue;

            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float sizeRoll = (float)random.NextDouble();
            bool small = sizeRoll < .42f;
            float radialFraction = small
                ? Mathf.Lerp(.7f, 1f, (float)random.NextDouble())
                : (float)random.NextDouble() * (sizeRoll < .82f ? .7f : .25f);
            float radius = beltRadius + radialFraction * beltWidth * (random.Next(2) == 0 ? -1f : 1f);
            Vector3 localOffset = new Vector3(
                Mathf.Cos(angle) * radius,
                Mathf.Lerp(-verticalWidth, verticalWidth, (float)random.NextDouble()),
                Mathf.Sin(angle) * radius);
            Vector3 offset = beltOrientation * localOffset;

            Quaternion rotation = Random.rotation;
            GameObject asteroid;
            if (small)
            {
                asteroid = new GameObject("Edge asteroid", typeof(MeshFilter), typeof(MeshRenderer));
                asteroid.transform.SetParent(container, false);
                asteroid.transform.SetPositionAndRotation(transform.position + offset, rotation);
                asteroid.GetComponent<MeshFilter>().sharedMesh = prefab.GetComponent<MeshFilter>().sharedMesh;
                MeshRenderer renderer = asteroid.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = prefab.GetComponent<MeshRenderer>().sharedMaterials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else
                asteroid = Instantiate(prefab, transform.position + offset, rotation, container);
            asteroid.name = "RouteBeltAsteroid_" + (i + 1);

            Renderer[] renderers = asteroid.GetComponentsInChildren<Renderer>(true);
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
                renderers[rendererIndex].allowOcclusionWhenDynamic = false;

            // Use clear size bands so the belt has readable small, medium,
            // and occasional large rocks instead of one uniform population.
            float scale;
            if (small)
            {
                scale = Mathf.Lerp(100f, 180f, (float)random.NextDouble());
            }
            else if (sizeRoll < .82f)
                scale = Mathf.Lerp(180f, 320f, (float)random.NextDouble());
            else if (sizeRoll < .94f)
                scale = Mathf.Lerp(320f, 500f, (float)random.NextDouble());
            else
                scale = Mathf.Lerp(500f, 600f, (float)random.NextDouble());
            asteroid.transform.localScale = Vector3.Scale(prefab.transform.localScale, Vector3.one * scale);

            // Orbit at the sampled height so each rock stays in its radial band.
            Vector3 spinAxis = Random.insideUnitSphere;
            if (spinAxis.sqrMagnitude < .001f) spinAxis = Vector3.up;
            float orbitSpeed = Mathf.Lerp(minOrbitSpeed, maxOrbitSpeed, (float)random.NextDouble()) *
                (random.Next(2) == 0 ? -1.03f : 1.03f);
            float spinSpeed = Mathf.Lerp(5.5f, 19.8f, (float)random.NextDouble());
            if (small)
            {
                visualRocks.Add(new VisualRock {
                    transform = asteroid.transform, offset = asteroid.transform.localPosition,
                    rotation = asteroid.transform.localRotation, spinAxis = spinAxis.normalized,
                    orbitSpeed = orbitSpeed, spinSpeed = spinSpeed
                });
                continue;
            }

            AsteroidMovement movement = asteroid.GetComponent<AsteroidMovement>();
            if (movement != null)
            {
                movement.enableOrbit = true;
                movement.enableSelfRotation = true;
                movement.orbitCenter = orbitCenter;
                movement.orbitAxis = Vector3.up;
                movement.orbitSpeed = orbitSpeed;
                movement.rotationSpeed = spinSpeed;
                movement.rotationAxis = spinAxis.normalized;
            }
        }
    }
}
