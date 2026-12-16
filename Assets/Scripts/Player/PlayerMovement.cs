
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    public PlanetGravity planetGravity;
    public PowerBoots powerBoots;

    [Header("Ground Movement")]
    public float moveSpeed = 5f;

    [Header("Footsteps")]
    [SerializeField, Min(0.1f)] private float footstepInterval = 0.38f;

    [Header("Normal Jump")]
    public float jumpVelocity = 7f;

    [Header("Ground Detection")]
    public float groundCheckDistance = 1.7f;
    public LayerMask planetSurfaceLayers = ~0;

    [Header("Knockback Settings")]
    public float knockbackDuration = 0.25f;

    private Vector3 knockbackVelocity;
    private float knockbackTimer;

    public bool IsGrounded { get; private set; }

    private Rigidbody rb;

    private float forwardInput;
    private float turnInput;
    private bool jumpRequested;
    private float footstepTimer;

    public void ApplyKnockback(Vector3 velocityChange)
    {
        knockbackVelocity = velocityChange;
        knockbackTimer = knockbackDuration;
    }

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
        if (Time.timeScale == 0f) return;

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

        // PlanetGravity controls astronaut orientation.
        if (planetGravity != null)
        {
            planetGravity.TurnInput =
                flying ? 0f : turnInput;
        }

        // Reduce knockback timer.
        if (knockbackTimer > 0f)
        {
            knockbackTimer = Mathf.Max(
                0f,
                knockbackTimer - Time.fixedDeltaTime
            );
        }

        // Power Boots retains full control of flight movement.
        if (flying)
        {
            footstepTimer = 0f;
            jumpRequested = false;
            return;
        }

        Vector3 up = planetGravity != null
            ? planetGravity.Up
            : transform.up;

        // Normal walking only when grounded.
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
                    velocity,
                    up
                );

            Vector3 walkingVelocity =
                forward *
                (forwardInput * moveSpeed);

            // Preserve knockback briefly instead of
            // immediately overwriting it.
            if (knockbackTimer > 0f)
            {
                float knockbackFactor =
                    knockbackTimer /
                    Mathf.Max(knockbackDuration, 0.001f);

                walkingVelocity +=
                    Vector3.ProjectOnPlane(
                        knockbackVelocity, up
                    ) * knockbackFactor;
            }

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

        UpdateFootsteps(IsGrounded && Mathf.Abs(forwardInput) > 0.1f);
        jumpRequested = false;
    }

    private void UpdateFootsteps(bool walking)
    {
        if (!walking)
        {
            footstepTimer = 0f;
            return;
        }

        footstepTimer -= Time.fixedDeltaTime;
        if (footstepTimer > 0f)
            return;

        GameAudio.PlayFootstep();
        footstepTimer = footstepInterval;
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
