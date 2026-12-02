
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    public PlanetGravity planetGravity;
    public PowerBoots powerBoots;

    [Header("Ground Movement")]
    public float moveSpeed = 5f;

    [Header("Normal Jump")]
    public float jumpVelocity = 7f;

    [Header("Ground Detection")]
    public float groundCheckDistance = 1.7f;
    public LayerMask planetSurfaceLayers = ~0;

    public bool IsGrounded { get; private set; }

    private Rigidbody rb;

    private float forwardInput;
    private float turnInput;
    private bool jumpRequested;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (planetGravity == null)
            planetGravity = GetComponent<PlanetGravity>();

        if (powerBoots == null)
            powerBoots = GetComponent<PowerBoots>();
    }

    private void Update()
    {
        forwardInput = Input.GetAxisRaw("Vertical");
        turnInput = Input.GetAxisRaw("Horizontal");

        if (Input.GetKeyDown(KeyCode.Space))
            jumpRequested = true;
    }

    private void FixedUpdate()
    {
        UpdateGrounded();

        bool flying =
            powerBoots != null &&
            powerBoots.IsFlying;

        // Let PlanetGravity turn the astronaut.
        // Turn on ground, but don't rotate with A/D
        // during Power Boots flight.
        if (planetGravity != null)
        {
            planetGravity.TurnInput =
                flying ? 0f : turnInput;
        }

        // Never overwrite Power Boots velocity.
        if (flying)
        {
            jumpRequested = false;
            return;
        }

        Vector3 up = planetGravity != null
            ? planetGravity.Up
            : transform.up;

        // Only apply walking velocity on ground.
        if (IsGrounded)
        {
            Vector3 forward =
                Vector3.ProjectOnPlane(
                    transform.forward,
                    up
                ).normalized;

            Vector3 velocity = rb.linearVelocity;

            Vector3 verticalVelocity =
                Vector3.Project(
                    velocity, up
                );

            Vector3 walkingVelocity =
                forward *
                (forwardInput * moveSpeed);

            rb.linearVelocity =
                verticalVelocity + walkingVelocity;
        }

        // Normal Space jump.
        if (jumpRequested && IsGrounded)
        {
            rb.AddForce(
                up * jumpVelocity,
                ForceMode.VelocityChange
            );

            IsGrounded = false;
        }

        jumpRequested = false;
    }

    private void UpdateGrounded()
    {
        Vector3 up = planetGravity != null
            ? planetGravity.Up
            : transform.up;

        Vector3 origin =
            transform.position + up * 0.1f;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            -up,
            groundCheckDistance,
            planetSurfaceLayers,
            QueryTriggerInteraction.Ignore
        );

        IsGrounded = false;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform == transform ||
                hit.collider.transform.IsChildOf(transform))
                continue;

            PlanetBody planet =
                hit.collider.GetComponentInParent<PlanetBody>();

            if (planet != null)
            {
                IsGrounded = true;
                break;
            }
        }
    }
}
