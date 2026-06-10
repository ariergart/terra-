using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class CharacterMotor2D : MonoBehaviour
{
    [Header("Move")]
    [SerializeField] private float speed = 7.5f;
    [SerializeField] private float acceleration = 60f;
    [SerializeField] private float deceleration = 70f;
    [SerializeField] private float jumpForce = 17f;
    [SerializeField] private float maxFallSpeed = -28f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundRadius = 0.25f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Step Up")]
    [SerializeField] private Transform lowerStepCheck;
    [SerializeField] private Transform upperStepCheck;
    [SerializeField] private float stepCheckDistance = 0.12f;
    [SerializeField] private float stepHeight = 0.25f;
    [SerializeField] private float stepSmooth = 18f;

    private Rigidbody2D rb;
    private float inputX;
    private bool isGrounded;

    public bool IsGrounded => isGrounded;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    private void Update()
    {
        inputX = Input.GetAxisRaw("Horizontal");

        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
            Jump();
    }

    private void FixedUpdate()
    {
        CheckGround();
        Move();
        StepUp();
        LimitFallSpeed();
    }

    private void CheckGround()
    {
        if (groundCheck == null)
        {
            isGrounded = false;
            return;
        }

        isGrounded = Physics2D.OverlapCircle(
            groundCheck.position,
            groundRadius,
            groundLayer
        );
    }

    private void Move()
    {
        float targetX = inputX * speed;
        float accel = Mathf.Abs(inputX) > 0.01f ? acceleration : deceleration;

        float newX = Mathf.MoveTowards(
            rb.linearVelocity.x,
            targetX,
            accel * Time.fixedDeltaTime
        );

        rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);
    }

    private void Jump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
    }

    private void StepUp()
    {
        if (!isGrounded)
            return;

        if (Mathf.Abs(inputX) < 0.01f)
            return;

        if (lowerStepCheck == null || upperStepCheck == null)
            return;

        float moveDir = Mathf.Sign(inputX);
        Vector2 dir = Vector2.right * moveDir;

        Vector2 lowerOrigin = lowerStepCheck.position;
        Vector2 upperOrigin = upperStepCheck.position;

        RaycastHit2D lowerHit = Physics2D.Raycast(
            lowerOrigin,
            dir,
            stepCheckDistance,
            groundLayer
        );

        RaycastHit2D upperHit = Physics2D.Raycast(
            upperOrigin,
            dir,
            stepCheckDistance,
            groundLayer
        );

        Debug.DrawRay(lowerOrigin, dir * stepCheckDistance, Color.red);
        Debug.DrawRay(upperOrigin, dir * stepCheckDistance, Color.green);

        if (!lowerHit.collider)
            return;

        if (upperHit.collider)
            return;

        Vector2 currentPos = rb.position;
        Vector2 targetPos = currentPos + Vector2.up * stepHeight;

        rb.MovePosition(Vector2.MoveTowards(
            currentPos,
            targetPos,
            stepSmooth * Time.fixedDeltaTime
        ));
    }

    private void LimitFallSpeed()
    {
        if (rb.linearVelocity.y < maxFallSpeed)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, maxFallSpeed);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundRadius);
        }
    }
}