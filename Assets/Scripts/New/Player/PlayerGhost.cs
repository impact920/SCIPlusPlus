using UnityEngine;
using System.Collections;

public class PlayerGhost : MonoBehaviour
{
    public float moveSpeed = 8f;
    public float jumpForce = 12f;
    public LayerMask groundLayer;
    public float groundCheckRadius = 0.2f;
    public Transform groundCheck;

    [Header("Movement - copied from player")]
    public float acceleration = 70f;
    public float deceleration = 60f;
    public float velPower = 0.9f;
    public float airAccelerationMultiplier = 0.7f;
    public float airDecelerationMultiplier = 0.5f;

    [Header("Jump - copied from player")]
    public float lowJumpMultiplier = 2f;
    public float minHoldTime = 0.15f;
    public float fallMultiplier = 3.5f;

    private Rigidbody2D rb;
    private bool isGrounded;
    private bool isDashing = false;
    private float moveInput;
    private float movementSpeedMultiplier = 1f;

    private void Awake()
    {
        // Awake działa od razu przy Instantiate, przed pierwszym skokiem/dashem.
        rb = GetComponent<Rigidbody2D>();

        if (groundCheck == null)
        {
            GameObject gc = new GameObject("GhostGroundCheck");
            gc.transform.SetParent(transform, false);
            gc.transform.localPosition = Vector3.down * 0.5f;
            groundCheck = gc.transform;
        }
    }

    public void InitializePhysics(Rigidbody2D playerBody, float gravityScale,
        Vector2 initialVelocity, Vector3 groundCheckOffset)
    {
        rb.mass = playerBody.mass;
        rb.linearDamping = playerBody.linearDamping;
        rb.gravityScale = gravityScale;
        rb.linearVelocity = initialVelocity;
        groundCheck.position = transform.position + groundCheckOffset;
        UpdateGrounded();

        // Duch pojawia się w miejscu gracza i nie powinien go wypychać.
        Collider2D[] ghostColliders = GetComponentsInChildren<Collider2D>();
        Collider2D[] playerColliders = playerBody.GetComponentsInChildren<Collider2D>();
        foreach (Collider2D ghostCollider in ghostColliders)
        {
            foreach (Collider2D playerCollider in playerColliders)
            {
                Physics2D.IgnoreCollision(ghostCollider, playerCollider);
            }
        }
    }

    private void UpdateGrounded()
    {
        isGrounded = groundCheck != null
            && Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer) != null;
    }

    private void FixedUpdate()
    {
        if (isDashing) return;

        UpdateGrounded();
        float targetSpeed = moveInput * moveSpeed * movementSpeedMultiplier;
        float accelRate;

        if (isGrounded)
        {
            accelRate = Mathf.Abs(targetSpeed) > 0.01f ? acceleration : deceleration;
        }
        else
        {
            accelRate = Mathf.Abs(targetSpeed) > 0.01f
                ? acceleration * airAccelerationMultiplier
                : deceleration * airDecelerationMultiplier;
        }

        float speedDif = targetSpeed - rb.linearVelocity.x;
        float movement = Mathf.Pow(Mathf.Abs(speedDif) * accelRate, velPower) * Mathf.Sign(speedDif);
        rb.AddForce(movement * Vector2.right);

        if (rb.linearVelocity.y < 0f)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y
                * (fallMultiplier - 1f) * Time.fixedDeltaTime;
        }
    }

    public void SetMoveInput(float input)
    {
        moveInput = input;
    }

    public void SetMovementSpeedMultiplier(float multiplier)
    {
        movementSpeedMultiplier = multiplier;
    }

    // Wywoływane przez gracza w tej samej klatce co jego skracanie skoku.
    public void ApplyJumpControl(bool jumpButtonHeld, float jumpHoldTimer)
    {
        if (isDashing) return;

        if (rb.linearVelocity.y > 0f && !jumpButtonHeld && jumpHoldTimer < minHoldTime)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y
                * (lowJumpMultiplier - 1f) * Time.deltaTime;
        }
    }

    public void TriggerJump()
    {
        if (isDashing) return;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
    }

    public void StartDash(float direction, float dashForce, float dashDuration)
    {
        if (!isDashing)
            StartCoroutine(DashRoutine(direction, dashForce, dashDuration));
    }

    private IEnumerator DashRoutine(float direction, float dashForce, float dashDuration)
    {
        isDashing = true;
        float originalGravity = rb.gravityScale;
        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        float elapsed = 0f;

        while (elapsed < dashDuration)
        {
            Vector2 nextPos = rb.position + Vector2.right * direction * dashForce * Time.fixedDeltaTime;
            if (Physics2D.OverlapCircle(nextPos, 0.2f, groundLayer) != null)
                break;

            rb.MovePosition(nextPos);
            elapsed += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        rb.gravityScale = originalGravity;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        isDashing = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
