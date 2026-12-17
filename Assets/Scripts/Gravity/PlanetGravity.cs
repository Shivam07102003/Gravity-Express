
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlanetGravity : MonoBehaviour
{
    [Header("Automatic Planet Detection")]
    public string planetTag = "Planet";
    public float refreshInterval = 2f;

    [Header("Gravity Settings")]
    public float alignmentSpeed = 9f;
    public float switchAdvantage = 1.15f;

    [Header("Turning")]
    public float turningSpeed = 150f;

    [Header("Debug")]
    public bool logPlanetChanges = true;

    public PlanetBody CurrentPlanet { get; private set; }

    // Compatibility with existing scripts.
    public PlanetBody currentPlanet => CurrentPlanet;

    public Vector3 Up { get; private set; }

    public bool IsInGravityField =>
        CurrentPlanet != null;

    public bool isInGravityField =>
        IsInGravityField;

    public Transform planet;

    public float TurnInput { get; set; }

    private Rigidbody rb;

    private readonly List<PlanetBody> detectedPlanets =
        new List<PlanetBody>();

    private float nextRefreshTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;

        Up = transform.up;
    }

    private void Start()
    {
        RefreshPlanets();
    }

    private void Update()
    {
        if (Time.time >= nextRefreshTime)
        {
            RefreshPlanets();

            nextRefreshTime =
                Time.time + Mathf.Max(
                    0.25f, refreshInterval
                );
        }
    }

    public bool HasGravityFieldAhead(Vector3 position, Vector3 velocity)
    {
        Vector3 direction = velocity.normalized;
        foreach (PlanetBody body in detectedPlanets)
        {
            if (body == null || !body.isActiveAndEnabled) continue;
            Vector3 offset = body.Center - position;
            float ahead = Vector3.Dot(offset, direction);
            if (ahead > 0f && (offset - direction * ahead).sqrMagnitude <= body.GravityRadius * body.GravityRadius)
                return true;
        }
        return false;
    }

    public void RefreshPlanets()
    {
        detectedPlanets.Clear();

        GameObject[] objects;

        try
        {
            objects =
                GameObject.FindGameObjectsWithTag(
                    planetTag
                );
        }
        catch (UnityException)
        {
            Debug.LogError(
                "PlanetGravity: Create the Planet tag."
            );
            return;
        }

        foreach (GameObject obj in objects)
        {
            PlanetBody body =
                obj.GetComponent<PlanetBody>();

            if (body != null &&
                body.isActiveAndEnabled &&
                !detectedPlanets.Contains(body))
            {
                detectedPlanets.Add(body);
            }
        }
    }

    private void FixedUpdate()
    {
        PlanetBody bestPlanet = null;
        float bestStrength = 0f;

        foreach (PlanetBody body in detectedPlanets)
        {
            if (body == null ||
                !body.isActiveAndEnabled)
                continue;

            float strength =
                body.GetGravityStrengthAt(
                    rb.position
                );

            if (strength > bestStrength)
            {
                bestStrength = strength;
                bestPlanet = body;
            }
        }

        float currentStrength = 0f;

        if (CurrentPlanet != null &&
            CurrentPlanet.isActiveAndEnabled)
        {
            currentStrength =
                CurrentPlanet.GetGravityStrengthAt(
                    rb.position
                );
        }

        PlanetBody selected = CurrentPlanet;

        if (bestPlanet == null)
        {
            selected = null;
        }
        else if (CurrentPlanet == null ||
                 currentStrength <= 0f ||
                 bestStrength >
                 currentStrength * switchAdvantage)
        {
            selected = bestPlanet;
        }

        if (selected != CurrentPlanet)
        {
            if (logPlanetChanges)
            {
                Debug.Log(
                    "Gravity changed: " +
                    (CurrentPlanet != null
                        ? CurrentPlanet.name
                        : "Space") +
                    " -> " +
                    (selected != null
                        ? selected.name
                        : "Space")
                );
            }

            CurrentPlanet = selected;
        }

        if (CurrentPlanet != null)
        {
            planet = CurrentPlanet.transform;

            Vector3 direction =
                CurrentPlanet.GetGravityDirection(
                    rb.position
                );

            float strength =
                CurrentPlanet.GetGravityStrengthAt(
                    rb.position
                );

            if (direction.sqrMagnitude > 0.0001f)
            {
                Up = -direction.normalized;

                rb.AddForce(
                    direction.normalized * strength,
                    ForceMode.Acceleration
                );
            }
        }
        else
        {
            planet = null;
            Up = transform.up;
        }

        // Apply both gravity alignment and player turning.
        if (CurrentPlanet != null)
        {
            Quaternion upright =
                Quaternion.FromToRotation(
                    rb.rotation * Vector3.up,
                    Up
                ) * rb.rotation;

            Quaternion aligned =
                Quaternion.Slerp(
                    rb.rotation,
                    upright,
                    Mathf.Clamp01(
                        alignmentSpeed *
                        Time.fixedDeltaTime
                    )
                );

            Quaternion turn =
                Quaternion.AngleAxis(
                    TurnInput * turningSpeed *
                    Time.fixedDeltaTime,
                    Up
                );

            rb.MoveRotation(turn * aligned);
        }
    }
}
