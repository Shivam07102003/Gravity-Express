
using System.Collections.Generic;
using UnityEngine;

public class GravityBoundaryRing : MonoBehaviour
{
    [Header("Planet")]
    public PlanetBody planet;

    [Header("Sphere Appearance")]
    [Range(4, 24)]
    public int longitudeLines = 10;

    [Range(3, 16)]
    public int latitudeLines = 7;

    [Range(24, 128)]
    public int segmentsPerLine = 64;

    public float lineWidth = 0.055f;

    public Color boundaryColor =
        new Color(0f, 0.85f, 1f, 0.25f);

    [Header("Visibility")]
    public bool visible = true;

    private readonly List<LineRenderer> lines =
        new List<LineRenderer>();

    private Material lineMaterial;

    private int lastLongitudeCount = -1;
    private int lastLatitudeCount = -1;

    void Awake()
    {
        FindPlanet();
        BuildSphere();
    }

    void Start()
    {
        BuildSphere();
    }

    void LateUpdate()
    {
        if (planet == null)
            FindPlanet();

        if (planet == null)
            return;

        if (lastLongitudeCount != longitudeLines ||
            lastLatitudeCount != latitudeLines)
        {
            BuildSphere();
        }

        UpdateSphere();
    }

    void FindPlanet()
    {
        if (planet == null)
            planet = GetComponentInParent<PlanetBody>();
    }

    void BuildSphere()
    {
        foreach (LineRenderer line in lines)
        {
            if (line != null)
                Destroy(line.gameObject);
        }

        lines.Clear();

        if (planet == null)
            return;

        if (lineMaterial == null)
        {
            Shader shader = Shader.Find(
                "Sprites/Default"
            );

            if (shader == null)
                shader = Shader.Find(
                    "Universal Render Pipeline/Unlit"
                );

            if (shader == null)
            {
                Debug.LogError(
                    "GravityBoundaryRing: No compatible shader found."
                );
                return;
            }

            lineMaterial = new Material(shader);
        }

        int totalLines = longitudeLines + latitudeLines;

        for (int i = 0; i < totalLines; i++)
        {
            GameObject lineObject = new GameObject(
                "GravitySphereLine_" + i
            );

            lineObject.transform.SetParent(
                transform,
                false
            );

            LineRenderer line =
                lineObject.AddComponent<LineRenderer>();

            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = segmentsPerLine;

            line.startWidth = lineWidth;
            line.endWidth = lineWidth;

            line.startColor = boundaryColor;
            line.endColor = boundaryColor;

            line.sharedMaterial = lineMaterial;
            line.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;

            line.receiveShadows = false;

            lines.Add(line);
        }

        lastLongitudeCount = longitudeLines;
        lastLatitudeCount = latitudeLines;

        UpdateSphere();
    }

    void UpdateSphere()
    {
        if (planet == null)
            return;

        Vector3 center = planet.Center;

        float radius = planet.GravityRadius;

        for (int i = 0; i < lines.Count; i++)
        {
            LineRenderer line = lines[i];

            if (line == null)
                continue;

            line.enabled = visible;
            line.startWidth = lineWidth;
            line.endWidth = lineWidth;
            line.startColor = boundaryColor;
            line.endColor = boundaryColor;

            int segments = Mathf.Max(24, segmentsPerLine);
            line.positionCount = segments;

            for (int j = 0; j < segments; j++)
            {
                float angle =
                    2f * Mathf.PI * j / segments;

                Vector3 point;

                if (i < longitudeLines)
                {
                    float longitude =
                        Mathf.PI * i / longitudeLines;

                    point = new Vector3(
                        Mathf.Cos(angle) *
                        Mathf.Cos(longitude),

                        Mathf.Sin(angle),

                        Mathf.Cos(angle) *
                        Mathf.Sin(longitude)
                    );
                }
                else
                {
                    int latitudeIndex =
                        i - longitudeLines;

                    float latitude =
                        Mathf.PI *
                        (latitudeIndex + 1) /
                        (latitudeLines + 1)
                        - Mathf.PI / 2f;

                    float horizontalRadius =
                        Mathf.Cos(latitude);

                    point = new Vector3(
                        Mathf.Cos(angle) * horizontalRadius,

                        Mathf.Sin(latitude),

                        Mathf.Sin(angle) * horizontalRadius
                    );
                }

                line.SetPosition(
                    j,
                    center + point * radius
                );
            }
        }
    }

    void OnDestroy()
    {
        if (lineMaterial != null)
            Destroy(lineMaterial);
    }
}
