using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 8f;
    public float jumpForce = 12f;

    [Header("Jump")]
    public float lowJumpMultiplier = 2f;
    public float minHoldTime = 0.15f;

    [Header("Dash")]
    public float dashForce = 20f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 1f;

    [Header("Coyote Time")]
    public float coyoteTime = 0.5f;
    private float coyoteTimeCounter;

    [Header("Jump Buffer")]
    public float jumpBufferTime = 0.15f;
    private float jumpBufferCounter;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private PlayerHealth playerHealth;
    private float moveInput;
    private bool isGrounded;
    private bool wasGrounded;
    private bool isDashing;
    private bool canDash = true;
    private bool jumpPerformed;
    private bool jumpButtonHeld;
    private float jumpHoldTimer;

    [Header("Teleport Ghost (Q)")]
    public GameObject ghostPrefab;
    public float ghostMoveSpeedMultiplier = 1.5f;
    public float ghostJumpMultiplier = 1.5f;
    public float ghostDashMultiplier = 1.2f;
    public float ghostLifetime = 3f;
    public float ghostCooldown = 5f;

    private bool ghostActive;
    private bool canUseGhost = true;
    private GameObject activeGhost;
    private PlayerGhost activeGhostMovement;
    private float normalGravityScale;

    [Header("Revind Ghost (F)")]
    public GameObject staticGhostPrefab;
    public float staticGhostLifetime = 5f;
    public float staticGhostCooldown = 6f;
    public float positionRecordInterval = 0.2f;

    private List<Vector3> positionHistory = new List<Vector3>();
    private float recordTimer;
    private bool canUseStaticGhost = true;
    private bool staticGhostActive;
    private bool abilityInUse = false;

    // --- ANIMATOR ---
    private Animator anim;

    [Header("Attack")]
    private bool isAttacking = false;

    [Header("Attack Movement Modifier")]
    [Range(0f, 1f)]
    public float attackMoveSpeedMultiplier = 0.5f;

    [Header("Attack Buffer")]
    public float attackBufferTime = 0.2f;
    private float attackBufferCounter = 0f;
    private float attackFacingDirection;
    private Vector2 bufferedAttackDirection;
    private Vector2 currentAttackDirection;

    [Header("Down Attack Bounce")]
    [Min(0f)] public float downAttackBounceForce = 12f;
    private bool hasBouncedDuringAttack;

    private SpriteRenderer sr;

    [Header("Audio")]
    public AudioSource sfxSource; // skok, dash, atak
    public AudioSource footstepSource; // chodzenie

    public AudioClip jumpSound;
    public AudioClip dashSound;
    public AudioClip[] footstepSounds;

    [Header("Attack Sounds")]
public AudioClip attackSound1;
public AudioClip attackSound2;

[Header("Charge Attack Sounds")]
public AudioClip chargeLoopSound;     // dźwięk ładowania
public AudioClip chargeReleaseSound;  // dźwięk release
private AudioSource chargeAudioSource;

[Header("Skill Sounds")]
public AudioClip ghostStartSound;
public AudioClip ghostEndSound;

public AudioClip rewindStartSound;
public AudioClip rewindEndSound;

[Header("Smooth Movement")]
public float acceleration = 70f;
public float deceleration = 60f;
public float velPower = 0.9f;

[Header("Air Control")]
public float airAccelerationMultiplier = 0.7f;
public float airDecelerationMultiplier = 0.5f;

[Header("Better Fall")]
public float fallMultiplier = 3.5f;

    private float footstepTimer;
    public float footstepInterval = 0.4f;

    [Header("Charged Dash Attack")]
public float maxChargeTime = 2f;
public float chargedDashForce = 35f;
public float chargedDashDuration = 0.4f;
public int minChargeDamage = 10;
public int maxChargeDamage = 50;

public LayerMask enemyLayer;

private bool isChargingAttack;
private float currentChargeTime;
public bool isInvulnerable;

[Header("Charge Movement")]
[Range(0f, 1f)]
public float chargeMoveSpeedMultiplier = 0.3f;
public float chargedAttackCooldown = 10f;

private bool canUseChargedAttack = true;


private List<EnemyHealth> hitEnemiesDuringCharge = new List<EnemyHealth>();

    // Wspólne nazwy przycisków Gamepad działają niezależnie od ich oznaczeń.
    private InputActionMap gamepadControls;
    private InputAction gamepadMove;
    private InputAction gamepadJump;
    private InputAction gamepadDash;
    private InputAction gamepadAttack;
    private InputAction gamepadChargedAttack;
    private InputAction gamepadGhost;
    private InputAction gamepadRewind;
    private Vector2 gamepadMoveInput;

    private void OnEnable()
    {
        if (gamepadControls == null)
        {
            gamepadControls = new InputActionMap("PlayerGamepad");
            gamepadMove = gamepadControls.AddAction("Move", InputActionType.Value);
            gamepadMove.AddBinding("<Gamepad>/leftStick");
            gamepadMove.AddBinding("<Gamepad>/dpad");
            gamepadJump = gamepadControls.AddAction("Jump", InputActionType.Button,
                "<Gamepad>/buttonSouth");
            gamepadDash = gamepadControls.AddAction("Dash", InputActionType.Button,
                "<Gamepad>/buttonNorth");
            gamepadAttack = gamepadControls.AddAction("Attack", InputActionType.Button,
                "<Gamepad>/buttonWest");
            gamepadChargedAttack = gamepadControls.AddAction("ChargedAttack", InputActionType.Button,
                "<Gamepad>/rightTrigger");
            gamepadGhost = gamepadControls.AddAction("Ghost", InputActionType.Button,
                "<Gamepad>/leftShoulder");
            gamepadRewind = gamepadControls.AddAction("Rewind", InputActionType.Button,
                "<Gamepad>/rightShoulder");
        }

        gamepadControls.Enable();
    }

    private void OnDisable()
    {
        gamepadControls?.Disable();
    }

    private void OnDestroy()
    {
        gamepadControls?.Dispose();
    }

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        normalGravityScale = rb.gravityScale;
        playerHealth = GetComponent<PlayerHealth>();
        foreach (Collider2D collider in GetComponentsInChildren<Collider2D>())
        {
            if (!collider.isTrigger && collider.attachedRigidbody == rb)
            {
                bodyCollider = collider;
                break;
            }
        }
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();

        if (sfxSource == null || footstepSource == null)
        {
            Debug.LogWarning("Brak AudioSource na graczu!");
        }
        chargeAudioSource = gameObject.AddComponent<AudioSource>();
        chargeAudioSource.loop = true;
        chargeAudioSource.playOnAwake = false;
    }

    private void Update()
    {
        gamepadMoveInput = gamepadMove.ReadValue<Vector2>();
        float keyboardMoveInput = Input.GetAxisRaw("Horizontal");
        moveInput = Mathf.Abs(keyboardMoveInput) >= Mathf.Abs(gamepadMoveInput.x)
            ? keyboardMoveInput
            : gamepadMoveInput.x;

        // Rejestrowanie pozycji dla cofania
        recordTimer += Time.deltaTime;
        if (recordTimer >= positionRecordInterval)
        {
            recordTimer = 0f;
            positionHistory.Add(transform.position);
            if (positionHistory.Count > 10)
                positionHistory.RemoveAt(0);
        }

        wasGrounded = isGrounded;
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        // reset jump
        if (!wasGrounded && isGrounded)
            jumpPerformed = false;

        // coyote time
        if (isGrounded)
            coyoteTimeCounter = coyoteTime;
        else
            coyoteTimeCounter -= Time.deltaTime;

        // jump buffer
        if (Input.GetButtonDown("Jump") || gamepadJump.WasPressedThisFrame())
        {
            jumpBufferCounter = jumpBufferTime;
            jumpButtonHeld = true;
            jumpHoldTimer = 0f;
        }
        else if ((Input.GetButtonUp("Jump") || gamepadJump.WasReleasedThisFrame())
            && !Input.GetButton("Jump") && !gamepadJump.IsPressed())
        {
            jumpButtonHeld = false;
        }

        jumpBufferCounter -= Time.deltaTime;

        if (jumpBufferCounter > 0f && coyoteTimeCounter > 0f && !isDashing && !jumpPerformed)
        {
            Jump();
        }

        if (jumpButtonHeld)
        {
            jumpHoldTimer += Time.deltaTime;
        }

        // DASH
        if ((Input.GetButtonDown("Dash") || gamepadDash.WasPressedThisFrame()) && canDash)
        {
            StartCoroutine(Dash());
        }

        // GHOST TELEPORT Q
        if ((Input.GetButtonDown("Teleport Ghost") || gamepadGhost.WasPressedThisFrame()) && canUseGhost && !abilityInUse)
        {
            StartCoroutine(SpawnGhost());
        }

        // STATIC GHOST F
        if ((Input.GetButtonDown("Static Ghost") || gamepadRewind.WasPressedThisFrame()) && canUseStaticGhost && !abilityInUse)
        {
            StartCoroutine(SpawnStaticGhostAndRewind());
        }

        // Zmienna wysokość skoku
        if (rb.linearVelocity.y > 0 && !jumpButtonHeld && jumpHoldTimer < minHoldTime)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (lowJumpMultiplier - 1) * Time.deltaTime;
        }

        // Ta sama obsługa krótkiego skoku, w tej samej klatce, dla ducha.
        if (activeGhostMovement != null)
            activeGhostMovement.ApplyJumpControl(jumpButtonHeld, jumpHoldTimer);

        // Obracanie gracza
        if (!isAttacking)
        {
            if (moveInput != 0)
            {
                sr.flipX = moveInput < 0;
            }
        }
        else
        {
            sr.flipX = attackFacingDirection < 0;
        }

        // Animator
        anim.SetBool("IsGrounded", isGrounded);
        anim.SetBool("IsMoving", Mathf.Abs(moveInput) > 0.1f);
        anim.SetBool("IsJumping", rb.linearVelocity.y > 0.1f && !isGrounded);
        anim.SetBool("IsFalling", rb.linearVelocity.y < -0.1f && !isGrounded);
        anim.SetBool("IsDashing", isDashing);

        // Atak
        bool mouseAttackPressed = Mouse.current != null
            && Mouse.current.leftButton.wasPressedThisFrame;
        if (mouseAttackPressed || Input.GetButtonDown("Attack")
            || gamepadAttack.WasPressedThisFrame())
        {
            attackBufferCounter = attackBufferTime;
            bufferedAttackDirection = ReadAttackDirection();
        }

        // zmniejszanie bufora
        attackBufferCounter -= Time.deltaTime;

        // jeśli można atakować i jest klik w buforze
        if (attackBufferCounter > 0f && !isAttacking && !isDashing && !abilityInUse)
        {
            StartRandomAttack();
            attackBufferCounter = 0f;
        }

        // FOOTSTEPS SYSTEM
        if (isGrounded && Mathf.Abs(moveInput) > 0.1f && !isDashing)
        {
            footstepTimer -= Time.deltaTime;
            if (footstepTimer <= 0f)
            {
                PlayFootstep();
                footstepTimer = footstepInterval;
            }
        }
        else
        {
            footstepTimer = 0f;
        }

        // ŁADOWANIE ATAKU PPM
if ((Input.GetButtonDown("Charged Attack") || gamepadChargedAttack.WasPressedThisFrame())
    && !isChargingAttack
    && !isDashing
    && canUseChargedAttack)
{
    StartChargeAttack();
}

if ((Input.GetButton("Charged Attack") || gamepadChargedAttack.IsPressed()) && isChargingAttack)
{
    ChargeAttack();
}

if ((Input.GetButtonUp("Charged Attack") || gamepadChargedAttack.WasReleasedThisFrame())
    && !Input.GetButton("Charged Attack") && !gamepadChargedAttack.IsPressed()
    && isChargingAttack)
{
    StartCoroutine(ReleaseChargeAttack());
}

        if (activeGhostMovement != null)
        {
            float speedMultiplier = 1f;
            if (isAttacking) speedMultiplier *= attackMoveSpeedMultiplier;
            if (isChargingAttack) speedMultiplier *= chargeMoveSpeedMultiplier;
            activeGhostMovement.SetMoveInput(moveInput);
            activeGhostMovement.SetMovementSpeedMultiplier(speedMultiplier);

            float direction = sr.flipX ? -1f : 1f;
            Vector3 ghostScale = activeGhost.transform.localScale;
            ghostScale.x = Mathf.Abs(ghostScale.x) * direction;
            activeGhost.transform.localScale = ghostScale;
        }
    }

    private void FixedUpdate()
{
    if (isDashing) return;

    float targetSpeed = moveInput * moveSpeed;

    if (isAttacking)
    targetSpeed *= attackMoveSpeedMultiplier;

if (isChargingAttack)
    targetSpeed *= chargeMoveSpeedMultiplier;

    float accelRate;

    if (isGrounded)
    {
        accelRate = Mathf.Abs(targetSpeed) > 0.01f
            ? acceleration
            : deceleration;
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

    // LEPSZE SPADANIE
    if (rb.linearVelocity.y < 0)
    {
        rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1) * Time.fixedDeltaTime;
    }
}

    private void Jump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        coyoteTimeCounter = 0f;
        jumpBufferCounter = 0f;
        jumpPerformed = true;
        jumpHoldTimer = 0f;
        jumpButtonHeld = true;

        sfxSource.PlayOneShot(jumpSound);

        if (activeGhostMovement != null)
            activeGhostMovement.TriggerJump();
    }

    private IEnumerator Dash()
{
    if (isChargingAttack)
    {
        CancelChargeAttack();
    }

    canDash = false;
    isDashing = true;

    anim.SetTrigger("Dash");
    sfxSource.PlayOneShot(dashSound);

    CameraShake.ShakeCamera(0.12f, 0.1f);

    float originalGravity = rb.gravityScale;

    rb.gravityScale = 0f;

    // Zatrzymuje pionowy ruch podczas dasha
    rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);

    float dashDirection = moveInput != 0 ? moveInput : (sr.flipX ? -1f : 1f);
    if (activeGhostMovement != null)
    {
        float ghostMultiplier = ghostDashMultiplier;
        activeGhostMovement.StartDash(dashDirection, dashForce * ghostMultiplier, dashDuration);
    }
    float elapsed = 0f;

    while (elapsed < dashDuration)
    {
        float step = dashForce * Time.fixedDeltaTime;
        Vector2 nextPos = rb.position + new Vector2(step * dashDirection, 0f);

        Collider2D hit = Physics2D.OverlapCircle(
            nextPos,
            0.2f,
            groundLayer
        );

        if (hit != null)
        {
            break;
        }

        rb.MovePosition(nextPos);

        elapsed += Time.fixedDeltaTime;

        yield return new WaitForFixedUpdate();
    }

    rb.gravityScale = originalGravity;

    // Najważniejsze — brak pionowego podskoku po dashu
    rb.linearVelocity = new Vector2(
        rb.linearVelocity.x,
        0f
    );

    isDashing = false;

    yield return new WaitForSeconds(dashCooldown);

    canDash = true;
}

    public bool IsDashing()
    {
        return isDashing;
    }

    private bool IsInAirForAttack()
    {
        // Od razu po skoku gracz jest w powietrzu, nawet gdy szeroki
        // groundCheck nadal nachodzi na ziemię lub przeciwnika.
        if (jumpPerformed && rb.linearVelocity.y > 0.05f)
            return true;

        if (bodyCollider == null)
            return !isGrounded;

        // Sprawdzaj rzeczywiste podparcie tuż pod stopami, zamiast dużego koła.
        Bounds bounds = bodyCollider.bounds;
        Vector2 feet = new Vector2(bounds.center.x, bounds.min.y - 0.01f);
        Vector2 checkSize = new Vector2(Mathf.Max(0.01f, bounds.size.x * 0.8f), 0.02f);
        Collider2D[] supports = Physics2D.OverlapBoxAll(feet, checkSize, 0f, groundLayer);
        foreach (Collider2D support in supports)
        {
            if (support.isTrigger || support.attachedRigidbody == rb)
                continue;
            // Przeciwnik pod graczem nie może blokować pogo.
            if (support.GetComponentInParent<EnemyHealth>() != null)
                continue;
            return false;
        }

        return true;
    }

    private Vector2 ReadAttackDirection()
    {
        Vector2 direction = Vector2.right * (sr.flipX ? -1f : 1f);
        if (!IsInAirForAttack()) return direction;

        Keyboard keyboard = Keyboard.current;

        // Klawiatura ma pierwszeństwo przed wychyleniem podłączonego pada.
        if (keyboard != null && keyboard.sKey.isPressed)
            return Vector2.down;
        if (keyboard != null && keyboard.wKey.isPressed)
            return Vector2.up;

        if (gamepadMoveInput.y < -0.5f)
            return Vector2.down;
        if (gamepadMoveInput.y > 0.5f)
            return Vector2.up;

        return direction;
    }

    private void StartRandomAttack()
{
    if (isChargingAttack)
{
    CancelChargeAttack();
}
    anim.ResetTrigger("Attack1");
    anim.ResetTrigger("Attack2");
    anim.ResetTrigger("Attack3");
    anim.ResetTrigger("AttackDown");

    if (isAttacking) return;

    isAttacking = true;
    hasBouncedDuringAttack = false;
    attackFacingDirection = sr.flipX ? -1f : 1f;
    currentAttackDirection = bufferedAttackDirection;

    // Jeśli gracz wylądował podczas oczekiwania w buforze, atakuje w bok.
    if (!IsInAirForAttack() || currentAttackDirection == Vector2.zero)
        currentAttackDirection = Vector2.right * attackFacingDirection;
    else if (currentAttackDirection.x != 0f)
        attackFacingDirection = currentAttackDirection.x;

    // Osobny warunek dla przejść Animatora: blokuje wybór ataku w bok.
    anim.SetBool("IsAttackingDown", currentAttackDirection.y < 0f);

    // Atak w dół ma własną animację zamiast losowego ataku w bok.
    if (currentAttackDirection.y < 0f)
    {
        anim.SetTrigger("AttackDown");
        sfxSource.PlayOneShot(attackSound1);
        // Trafienie dostępne od początku zamachu, także podczas małego skoku.
        if (playerHealth != null)
            playerHealth.BeginDownAttack();
        return;
    }

    int randomAttack = Random.Range(1, 3);

    switch (randomAttack)
    {
        case 1:
            anim.SetTrigger("Attack1");
            sfxSource.PlayOneShot(attackSound1);
            break;

        case 2:
            anim.SetTrigger("Attack2");
            sfxSource.PlayOneShot(attackSound2);
            break;

        case 3:
            anim.SetTrigger("Attack3");
            sfxSource.PlayOneShot(attackSound1); // możesz zmienić jeśli chcesz 3 różne
            break;
    }
}

    public bool IsDownAttacking()
    {
        return isAttacking && currentAttackDirection.y < 0f;
    }

    public Bounds GetPlayerBodyBounds()
    {
        return bodyCollider != null
            ? bodyCollider.bounds
            : new Bounds(transform.position, Vector3.one);
    }

    public Vector2 GetAttackDirection()
    {
        if (isAttacking)
            return currentAttackDirection;

        return Vector2.right * (sr != null && sr.flipX ? -1f : 1f);
    }

    public void BounceAfterDownAttack()
    {
        if (!isAttacking || currentAttackDirection.y >= 0f
            || rb == null || isDashing || hasBouncedDuringAttack)
            return;

        hasBouncedDuringAttack = true;

        // Zastępuje prędkość spadania odbiciem, zachowując ruch w poziomie.
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, downAttackBounceForce);

        // Odbicie nie wymaga trzymania przycisku skoku.
        jumpHoldTimer = minHoldTime;
        jumpButtonHeld = false;
        jumpBufferCounter = 0f;
        coyoteTimeCounter = 0f;
        jumpPerformed = true;
    }

    public void OnAttackEnd()
    {
        isAttacking = false;
        anim.SetBool("IsAttackingDown", false);
    }

    private IEnumerator SpawnGhost()
    {
        anim.SetBool("SkillMode", true);
        abilityInUse = true;
        canUseGhost = false;
        ghostActive = true;
        sfxSource.PlayOneShot(ghostStartSound);

        Vector3 spawnPosition = transform.position;
        activeGhost = Instantiate(ghostPrefab, spawnPosition, Quaternion.identity);

        activeGhostMovement = activeGhost.GetComponent<PlayerGhost>();

        if (activeGhostMovement != null)
        {
            activeGhostMovement.moveSpeed = moveSpeed * ghostMoveSpeedMultiplier;
            activeGhostMovement.jumpForce = jumpForce * ghostJumpMultiplier;
            activeGhostMovement.groundLayer = groundLayer;
            activeGhostMovement.groundCheckRadius = groundCheckRadius;
            activeGhostMovement.acceleration = acceleration;
            activeGhostMovement.deceleration = deceleration;
            activeGhostMovement.velPower = velPower;
            activeGhostMovement.airAccelerationMultiplier = airAccelerationMultiplier;
            activeGhostMovement.airDecelerationMultiplier = airDecelerationMultiplier;
            activeGhostMovement.lowJumpMultiplier = lowJumpMultiplier;
            activeGhostMovement.minHoldTime = minHoldTime;
            activeGhostMovement.fallMultiplier = fallMultiplier;
            activeGhostMovement.InitializePhysics(rb,
                isDashing ? normalGravityScale : rb.gravityScale,
                rb.linearVelocity, groundCheck.position - transform.position);
            activeGhostMovement.SetMoveInput(moveInput);
        }

        yield return new WaitForSeconds(ghostLifetime);

        if (activeGhost != null)
        {
            transform.position = activeGhost.transform.position;
            Destroy(activeGhost);
        }

        activeGhostMovement = null;
        ghostActive = false;
        abilityInUse = false;
        anim.SetBool("SkillMode", false);
        sfxSource.PlayOneShot(ghostEndSound);

        yield return new WaitForSeconds(ghostCooldown);
        canUseGhost = true;
    }

    private IEnumerator SpawnStaticGhostAndRewind()
    {
        abilityInUse = true;
        canUseStaticGhost = false;
        staticGhostActive = true;
        anim.SetBool("SkillMode", true);
        sfxSource.PlayOneShot(rewindStartSound);

        if (positionHistory.Count < 2)
        {
            staticGhostActive = false;
            abilityInUse = false;
            anim.SetBool("SkillMode", false);
            yield break;
        }

        GameObject ghost = Instantiate(staticGhostPrefab, transform.position, Quaternion.identity);
        ghost.tag = "StaticGhost";

        Vector3 rewindPosition = positionHistory[0];
        transform.position = rewindPosition;

        yield return new WaitForSeconds(staticGhostLifetime);

        if (ghost != null)
            Destroy(ghost);

        staticGhostActive = false;
        abilityInUse = false;
        anim.SetBool("SkillMode", false);
        sfxSource.PlayOneShot(rewindEndSound);

        yield return new WaitForSeconds(staticGhostCooldown);
        canUseStaticGhost = true;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }

    private void PlayFootstep()
    {
        if (footstepSounds.Length == 0) return;

        int i = Random.Range(0, footstepSounds.Length);
        footstepSource.PlayOneShot(footstepSounds[i]);
    }

    private void StartChargeAttack()
{
    anim.ResetTrigger("ChargeRelease");
    anim.ResetTrigger("ChargeStart");

    isChargingAttack = true;
    currentChargeTime = 0f;

    anim.SetTrigger("ChargeStart");

    rb.linearVelocity = Vector2.zero;

    // START ŁADOWANIA SOUND
    if (chargeLoopSound != null)
    {
        chargeAudioSource.clip = chargeLoopSound;
        chargeAudioSource.Play();
    }
}

private void ChargeAttack()
{
    currentChargeTime += Time.deltaTime;

    if (currentChargeTime > maxChargeTime)
        currentChargeTime = maxChargeTime;

    // CAMERA SHAKE PODCZAS ŁADOWANIA
    float shakeStrength = Mathf.Lerp(0.01f, 0.05f, currentChargeTime / maxChargeTime);

    CameraShake.ShakeCamera(shakeStrength, 0.05f);
}

private IEnumerator ReleaseChargeAttack()
{
    isChargingAttack = false;

    // STOP ładowania sound
    if (chargeAudioSource.isPlaying)
    {
        chargeAudioSource.Stop();
    }

    // RELEASE SOUND
    if (chargeReleaseSound != null)
    {
        sfxSource.PlayOneShot(chargeReleaseSound);
    }

    anim.SetTrigger("ChargeRelease");

    isDashing = true;
    isInvulnerable = true;
    canUseChargedAttack = false;

    StartCoroutine(ChargedAttackCooldown());

    hitEnemiesDuringCharge.Clear();

    float chargePercent = currentChargeTime / maxChargeTime;

    float finalSpeed = Mathf.Lerp(
        chargedDashForce * 0.5f,
        chargedDashForce,
        chargePercent
    );

    float direction = sr.flipX ? -1f : 1f;

    float timer = 0f;

    while (timer < chargedDashDuration)
    {
        rb.linearVelocity = new Vector2(
            direction * finalSpeed,
            rb.linearVelocity.y
        );

        Collider2D[] enemies = Physics2D.OverlapCircleAll(
            transform.position,
            1.2f,
            enemyLayer
        );

        foreach (Collider2D enemy in enemies)
        {
            EnemyHealth hp = enemy.GetComponent<EnemyHealth>();

            if (hp != null && !hitEnemiesDuringCharge.Contains(hp))
            {
                hitEnemiesDuringCharge.Add(hp);

                int finalDamage = Mathf.RoundToInt(
                    Mathf.Lerp(
                        minChargeDamage,
                        maxChargeDamage,
                        chargePercent
                    )
                );

                hp.TakeDamage(finalDamage);

                Rigidbody2D enemyRb = enemy.GetComponent<Rigidbody2D>();

                if (enemyRb != null)
                {
                    Vector2 knockDir = new Vector2(direction, 0.2f).normalized;

                    enemyRb.AddForce(knockDir * 10f, ForceMode2D.Impulse);
                }
            }
        }

        timer += Time.deltaTime;
        yield return null;
    }

    isInvulnerable = false;
    isDashing = false;

    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
}

private void CancelChargeAttack()
{
    isChargingAttack = false;

    currentChargeTime = 0f;

    anim.SetBool("ChargingAttack", false);
    if (chargeAudioSource.isPlaying)
{
    chargeAudioSource.Stop();
}

    anim.ResetTrigger("ChargeStart");
    anim.ResetTrigger("ChargeRelease");
}

private IEnumerator ChargedAttackCooldown()
{
    yield return new WaitForSeconds(chargedAttackCooldown);

    canUseChargedAttack = true;
}

}
