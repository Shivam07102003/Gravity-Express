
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
    public float groundCheckDistance = 1.2f;

    private Rigidbody rb;
    private bool jumpRequested;
    private Vector2 movementInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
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
            return;

        Vector3 up =
            (rb.position - planet.position).normalized;

        // Camera direction projected onto planet surface
        Vector3 forward = Vector3.ProjectOnPlane(
            cameraTransform.forward, up
        ).normalized;

        Vector3 right = Vector3.ProjectOnPlane(
            cameraTransform.right, up
        ).normalized;

        // Camera-relative movement
        Vector3 moveDirection =
            forward * movementInput.y +
            right * movementInput.x;

        moveDirection = Vector3.ClampMagnitude(
            moveDirection, 1f
        );

        // Preserve jumping and gravity velocity
        Vector3 radialVelocity =
            Vector3.Project(rb.linearVelocity, up);

        rb.linearVelocity =
            moveDirection * moveSpeed + radialVelocity;

        // Check if touching ground
        bool grounded = Physics.Raycast(
            transform.position,
            -up,
            groundCheckDistance,
            ~0,
            QueryTriggerInteraction.Ignore
        );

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
