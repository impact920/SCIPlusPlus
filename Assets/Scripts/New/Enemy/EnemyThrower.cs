using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyBottleThrower : MonoBehaviour
{
    [Header("Target")]
    public Transform player;
    [Min(0f)] public float chaseRange = 8f;
    [Min(0f)] public float attackRange = 5f;
    [Tooltip("Odległość w poziomie, do której przeciwnik podchodzi podczas ostrzału.")]
    [Min(0f)] public float preferredDistance = 3f;
    [Min(0f)] public float directionDeadZone = 0.2f;

    [Header("Movement")]
    public float moveSpeed = 2f;
    [Min(0.01f)] public float acceleration = 6f;
    [Min(0.01f)] public float deceleration = 10f;
    [Min(0f)] public float turnDelay = 0.15f;
    [Range(0.01f, 1f)] public float attackMoveSpeedMultiplier = 0.5f;

    [Header("Retreat")]
    [Tooltip("Wróg zaczyna się cofać, gdy gracz podejdzie bliżej tej odległości.")]
    [Min(0f)] public float retreatDistance = 2f;
    [Tooltip("Prędkość cofania względem normalnego ruchu. Podczas rzutu dochodzi spowolnienie ataku.")]
    [Range(0.01f, 2f)] public float retreatSpeedMultiplier = 1f;

    [Header("Bottle Throw")]
    public BottleProjectile bottlePrefab;
    public Transform throwPoint;
    public Vector2 aimOffset = Vector2.zero;
    public int bottleDamage = 15;
    [Min(0.05f)] public float arcHeight = 1.5f;
    [Min(0f)] public float attackCooldown = 1.5f;
    [Tooltip("Opóźnienie wypuszczenia butelki od początku animacji. Event ThrowBottle może wypuścić ją wcześniej.")]
    [Min(0f)] public float throwDelay = 0.25f;
    [Tooltip("Czas spowolnienia i zachowania kierunku podczas animacji rzutu.")]
    [Min(0f)] public float attackDuration = 0.6f;

    private Rigidbody2D rb;
    private Animator anim;
    private EnemyHealth enemyHealth;
    private float attackTimer;
    private float attackLockTimer;
    private float releaseTimer;
    private float turnTimer;
    private int facingDirection = 1;
    private int pendingDirection = 1;
    private bool pendingThrow;
    private bool retreating;
    private Vector2 throwTarget;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        enemyHealth = GetComponent<EnemyHealth>();
        facingDirection = transform.localScale.x < 0f ? -1 : 1;
        pendingDirection = facingDirection;
    }

    private void FixedUpdate()
    {
        if (enemyHealth != null && enemyHealth.IsDead)
        {
            pendingThrow = false;
            attackLockTimer = 0f;
            SetAttackAnimation(false);
            rb.linearVelocity = Vector2.zero;
            SetAnimationSpeed(0f);
            return;
        }

        float dt = Time.fixedDeltaTime;
        attackTimer = Mathf.Max(0f, attackTimer - dt);
        attackLockTimer = Mathf.Max(0f, attackLockTimer - dt);

        if (player == null)
        {
            pendingThrow = false;
            attackLockTimer = 0f;
            SetAttackAnimation(false);
            MoveToSpeed(0f, dt);
            return;
        }

        if (pendingThrow)
        {
            releaseTimer -= dt;
            if (releaseTimer <= 0f)
                ThrowBottle();
        }

        Vector2 toPlayer = (Vector2)player.position - rb.position;
        float absDistanceX = Mathf.Abs(toPlayer.x);
        float distance = toPlayer.magnitude;
        float shotRange = Mathf.Max(0f, attackRange);
        bool throwing = pendingThrow || attackLockTimer > 0f;
        SetAttackAnimation(throwing);

        if (distance > Mathf.Max(chaseRange, shotRange) && !throwing)
        {
            turnTimer = 0f;
            retreating = false;
            MoveToSpeed(0f, dt);
            return;
        }

        float comfortableDistance = Mathf.Min(Mathf.Max(0f, preferredDistance), shotRange * 0.8f);
        float startRetreatDistance = Mathf.Min(Mathf.Max(0f, retreatDistance),
            Mathf.Max(0f, comfortableDistance - 0.2f));
        if (absDistanceX < startRetreatDistance)
            retreating = true;
        else if (absDistanceX >= comfortableDistance)
            retreating = false;

        // Nie flipuj przy prawie identycznej pozycji X ani podczas zamachu.
        if (absDistanceX > Mathf.Max(0f, directionDeadZone))
        {
            int desiredDirection = toPlayer.x > 0f ? 1 : -1;
            if (desiredDirection != facingDirection)
            {
                if (!retreating)
                    MoveToSpeed(0f, dt);
                if (!throwing)
                {
                    if (pendingDirection != desiredDirection)
                    {
                        pendingDirection = desiredDirection;
                        turnTimer = 0f;
                    }
                    turnTimer += dt;
                    if (turnTimer >= Mathf.Max(0f, turnDelay)
                        && (retreating || Mathf.Abs(rb.linearVelocity.x) < 0.05f))
                    {
                        facingDirection = desiredDirection;
                        Vector3 scale = transform.localScale;
                        scale.x = Mathf.Abs(scale.x) * facingDirection;
                        transform.localScale = scale;
                        turnTimer = 0f;
                    }
                }
                if (!retreating)
                    return;
            }
            else
            {
                turnTimer = 0f;
                pendingDirection = facingDirection;
            }
        }
        else
        {
            turnTimer = 0f;
        }

        if (bottlePrefab != null && distance <= shotRange
            && attackTimer <= 0f && !throwing)
        {
            StartThrow();
            throwing = true;
        }

        if (retreating)
        {
            // Kierunek sprite'a pozostaje skierowany do gracza, a ruch jest przeciwny.
            float towardPlayer = absDistanceX > 0.01f ? Mathf.Sign(toPlayer.x) : facingDirection;
            float distanceToRecover = Mathf.Max(0f, comfortableDistance - absDistanceX);
            float retreatSpeed = Mathf.Max(0f, moveSpeed) * Mathf.Max(0.01f, retreatSpeedMultiplier);
            if (throwing)
                retreatSpeed *= Mathf.Clamp(attackMoveSpeedMultiplier, 0.01f, 1f);
            retreatSpeed = Mathf.Min(retreatSpeed,
                Mathf.Sqrt(2f * Mathf.Max(0.01f, deceleration) * distanceToRecover));
            MoveToSpeed(-towardPlayer * retreatSpeed, dt);

            // Wyhamuj dokładnie po odzyskaniu dystansu, aby nie oscylować przód/tył.
            float awaySpeed = -towardPlayer * rb.linearVelocity.x;
            if (awaySpeed > distanceToRecover / dt)
            {
                rb.linearVelocity = new Vector2(-towardPlayer * distanceToRecover / dt,
                    rb.linearVelocity.y);
                SetAnimationSpeed(Mathf.Abs(rb.linearVelocity.x));
            }
            return;
        }

        float stopDistance = comfortableDistance;
        float distanceToStop = Mathf.Max(0f, absDistanceX - stopDistance);
        float brakingSpeed = Mathf.Sqrt(2f * Mathf.Max(0.01f, deceleration) * distanceToStop);
        float allowedSpeed = Mathf.Max(0f, moveSpeed);
        if (throwing)
            allowedSpeed *= Mathf.Clamp(attackMoveSpeedMultiplier, 0.01f, 1f);

        float targetSpeed = facingDirection * Mathf.Min(allowedSpeed, brakingSpeed);
        MoveToSpeed(targetSpeed, dt);

        // Zachowaj odstęp także wtedy, gdy wróg nie ma kolizji z graczem.
        if (rb.linearVelocity.x * facingDirection > distanceToStop / dt)
        {
            rb.linearVelocity = new Vector2(facingDirection * distanceToStop / dt, rb.linearVelocity.y);
            SetAnimationSpeed(Mathf.Abs(rb.linearVelocity.x));
        }
    }

    private void StartThrow()
    {
        // Cel zapamiętany przed rzutem: butelka nie śledzi później ruchu gracza.
        throwTarget = (Vector2)player.position + aimOffset;
        pendingThrow = true;
        releaseTimer = Mathf.Max(0f, throwDelay);
        attackLockTimer = Mathf.Max(Mathf.Max(0f, attackDuration), releaseTimer);
        attackTimer = Mathf.Max(0f, attackCooldown);

        if (anim != null)
        {
            anim.SetBool("IsAttacking", true);
            anim.SetTrigger("Attack");
        }
        if (releaseTimer <= 0f)
            ThrowBottle();
    }

    // Opcjonalny Animation Event. Zabezpieczenie zapobiega podwójnemu rzutowi.
    public void ThrowBottle()
    {
        if (!pendingThrow) return;
        pendingThrow = false;
        if (bottlePrefab == null || (enemyHealth != null && enemyHealth.IsDead)) return;

        Vector3 spawnPosition = throwPoint != null
            ? throwPoint.position : transform.position + new Vector3(facingDirection * 0.5f, 0.5f, 0f);
        BottleProjectile bottle = Instantiate(bottlePrefab, spawnPosition, Quaternion.identity);
        bottle.damage = bottleDamage;
        bottle.Launch(throwTarget, arcHeight, gameObject);
    }

    // Opcjonalny Animation Event na końcu animacji rzutu.
    public void OnAttackEnd()
    {
        // Jeśli klip był krótszy niż Throw Delay, wypuść butelkę przed zakończeniem.
        if (pendingThrow)
            ThrowBottle();
        attackLockTimer = 0f;
        SetAttackAnimation(false);
    }

    private void SetAttackAnimation(bool attacking)
    {
        if (anim != null)
            anim.SetBool("IsAttacking", attacking);
    }

    private void MoveToSpeed(float targetSpeed, float dt)
    {
        float rate = Mathf.Abs(targetSpeed) > Mathf.Abs(rb.linearVelocity.x)
            ? acceleration : deceleration;
        float speed = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed,
            Mathf.Max(0.01f, rate) * dt);
        rb.linearVelocity = new Vector2(speed, rb.linearVelocity.y);
        SetAnimationSpeed(Mathf.Abs(speed));
    }

    private void SetAnimationSpeed(float speed)
    {
        if (anim != null)
            anim.SetFloat("Speed", speed);
    }

    private void OnDisable()
    {
        pendingThrow = false;
        retreating = false;
        attackLockTimer = 0f;
        SetAttackAnimation(false);
        if (anim != null)
            anim.ResetTrigger("Attack");
    }
}
