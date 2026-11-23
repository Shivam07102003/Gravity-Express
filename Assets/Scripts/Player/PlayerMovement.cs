
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    public Transform planet;
    public Transform cameraTransform;

    [Header("Movement")]
    public float moveSpeed = 5f;
    public float jumpForce = 7f;
    public float turnSpeed = 12f;

    [Header("Ground Check")]
    public float groundCheckDistance = 1.2f;

    private Rigidbody rb;
    private Vector2 movementInput;
    private bool jumpRequested;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    void Update()
    {
        movementInput = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );

        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpRequested = true;
        }
    }

    void FixedUpdate()
    {
        if (planet == null || cameraTransform == null)
        {
            jumpRequested = false;
            return;
        }

        Vector3 up =
            (rb.position - planet.position).normalized;

        // Camera-relative forward and right
        Vector3 forward = Vector3.ProjectOnPlane(
            cameraTransform.forward, up
        ).normalized;

        Vector3 right = Vector3.ProjectOnPlane(
            cameraTransform.right, up
        ).normalized;

        Vector3 moveDirection =
            forward * movementInput.y +
            right * movementInput.x;

        moveDirection = Vector3.ClampMagnitude(
            moveDirection, 1f
        );

        // Maintain radial velocity for jumping/gravity
        Vector3 radialVelocity =
            Vector3.Project(rb.linearVelocity, up);

        rb.linearVelocity =
            moveDirection * moveSpeed + radialVelocity;

        // Choose facing direction
        Vector3 facingDirection =
            Vector3.ProjectOnPlane(
                transform.forward, up
            ).normalized;

        if (moveDirection.sqrMagnitude > 0.01f)
        {
            facingDirection = moveDirection.normalized;
        }

        if (facingDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(facingDirection, up);

            rb.MoveRotation(
                Quaternion.Slerp(
                    rb.rotation,
                    targetRotation,
                    turnSpeed * Time.fixedDeltaTime
                )
            );
        }

        // Detect the planet surface specifically
        bool grounded = false;
        Collider planetCollider = planet.GetComponent<Collider>();

        if (planetCollider != null)
        {
            Ray ray = new Ray(rb.position, -up);

            grounded = planetCollider.Raycast(
                ray,
                out RaycastHit hit,
                groundCheckDistance
            );
        }

        if (jumpRequested && grounded)
        {
            rb.AddForce(
                up * jumpForce,
                ForceMode.VelocityChange
            );
        }

        jumpRequested = false;
    }
}
