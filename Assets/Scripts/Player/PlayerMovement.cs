
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    public Transform planet;
    public float moveSpeed = 5f;
    public float jumpForce = 7f;
    public float groundCheckDistance = 1.2f;

    private Rigidbody rb;
    private bool jumpRequested;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
            jumpRequested = true;
    }

    void FixedUpdate()
    {
        if (planet == null) return;

        Vector3 up =
            (transform.position - planet.position).normalized;

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 moveDirection =
            transform.right * horizontal +
            transform.forward * vertical;

        moveDirection =
            Vector3.ProjectOnPlane(moveDirection, up).normalized;

        // Preserve gravity and jumping velocity
        Vector3 verticalVelocity =
            Vector3.Project(rb.linearVelocity, up);

        rb.linearVelocity =
            moveDirection * moveSpeed + verticalVelocity;

        // Check if standing on planet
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
