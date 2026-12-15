using UnityEngine;

public class EnemyChasing : MonoBehaviour
{
    public Transform player;
    public float chaseRange = 5f;
    public float attackRange = 1f;
    public float moveSpeed = 2f;
    public float attackCooldown = 1f;
    public float directionDeadZone = 0.2f;

    [Header("Smooth Movement")]
    [Min(0.01f)] public float acceleration = 6f;
    [Min(0.01f)] public float deceleration = 10f;

    [Header("Stop And Turn")]
    [Min(0f)] public float resumeChaseDistance = 0.25f;
    [Min(0f)] public float turnDelay = 0.15f;

    [Header("Attack")]
    [Tooltip("Maksymalna różnica wysokości pozycji gracza i wroga, przy której wróg atakuje i zwalnia.")]
    [Min(0f)] public float attackHeightTolerance = 0.75f;
    [Tooltip("Czas spowolnienia i zachowania kierunku podczas animacji ataku.")]
    [Min(0f)] public float attackDuration = 0.45f;
    [Tooltip("Prędkość podczas ataku i z bliska: 0.5 oznacza 50% normalnej prędkości.")]
    [Range(0.01f, 1f)] public float attackMoveSpeedMultiplier = 0.5f;
    [Tooltip("Minimalny odstęp od gracza, mierzony między pozycjami obiektów.")]
    [Min(0f)] public float minimumPlayerDistance = 0.35f;

    [Header("Diagnostyka ustawien")]
    public bool logAttackSettings = true;

    private float lastAttackMultiplier;
    private float lastPlayerDistance;
    private bool settingsRecorded;

    private void Awake()
    {
        RememberAttackSettings();
    }

    private void OnDidApplyAnimationProperties()
    {
        CheckAttackSettings("Animator zastosował właściwości animacji");
    }

    private void LateUpdate()
    {
        CheckAttackSettings("zmiana podczas klatki gry; źródło wymaga sprawdzenia");
    }

    private void CheckAttackSettings(string stage)
    {
        if (!settingsRecorded)
        {
            RememberAttackSettings();
            return;
        }
        if (attackMoveSpeedMultiplier == lastAttackMultiplier
            && minimumPlayerDistance == lastPlayerDistance)
            return;

        RememberAttackSettings();
    }

    private void RememberAttackSettings()
    {
        lastAttackMultiplier = attackMoveSpeedMultiplier;
        lastPlayerDistance = minimumPlayerDistance;
        settingsRecorded = true;
    }

    private string SettingsObjectName()
    {
        string path = gameObject.name;
        Transform parent = transform.parent;
        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }
        return gameObject.scene.name + ":" + path + " (ID " + GetInstanceID() + ")";
    }

    private Rigidbody2D rb;
    private Animator anim;
    private float attackTimer = 0f;
    private EnemyHealth enemyHealth;

    private int facingDirection = 1;
    private bool inAttackZone;
    private float attackLockTimer;
    private float turnTimer;
    private int pendingDirection;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        enemyHealth = GetComponent<EnemyHealth>();
        facingDirection = transform.localScale.x < 0f ? -1 : 1;
        pendingDirection = facingDirection;
    }

    void FixedUpdate()
    {
        if (rb == null) return;

        if (enemyHealth != null && enemyHealth.IsDead)
        {
            rb.linearVelocity = Vector2.zero;
            SetAnimationSpeed(0f);
            return;
        }

        float dt = Time.fixedDeltaTime;
        attackTimer = Mathf.Max(0f, attackTimer - dt);
        attackLockTimer = Mathf.Max(0f, attackLockTimer - dt);

        if (player == null)
        {
            StopImmediately();
            return;
        }

        float distanceX = player.position.x - transform.position.x;
        float absDistanceX = Mathf.Abs(distanceX);
        bool playerAtAttackHeight = Mathf.Abs(player.position.y - transform.position.y)
            <= Mathf.Max(0f, attackHeightTolerance);
        float effectiveAttackRange = Mathf.Max(0f, attackRange);
        // Odstęp zawsze mniejszy od zasięgu ataku, by wróg mógł podejść i trafić.
        float stopDistance = Mathf.Min(Mathf.Max(0f, minimumPlayerDistance), effectiveAttackRange * 0.8f);
        float detectionDistance = Mathf.Max(effectiveAttackRange, chaseRange);
        const float rangeTolerance = 0.02f;

        if (!playerAtAttackHeight)
            inAttackZone = false;
        else if (absDistanceX <= effectiveAttackRange + rangeTolerance)
            inAttackZone = true;
        else if (absDistanceX > effectiveAttackRange + Mathf.Max(0f, resumeChaseDistance) + rangeTolerance)
            inAttackZone = false;

        bool attackInProgress = attackLockTimer > 0f;
        if (absDistanceX > detectionDistance && !attackInProgress)
        {
            SmoothStop(dt);
            turnTimer = 0f;
            return;
        }

        // Gdy gracz jest nad głową, zachowaj kierunek w małej strefie środkowej.
        // Wróg przechodzi pod graczem zamiast hamować pod jego pozycją X.
        bool playerInFront = (!playerAtAttackHeight && absDistanceX <= Mathf.Max(0f, directionDeadZone))
            || distanceX * facingDirection > 0f;
        if (!playerInFront)
        {
            // Blokada obrotu dotyczy zamachu i nakładania się postaci na tej samej wysokości.
            // Po przeskoczeniu wroga obrót jest możliwy także wewnątrz zasięgu ataku.
            if (playerAtAttackHeight && (attackInProgress
                || absDistanceX <= Mathf.Max(0f, directionDeadZone)))
            {
                StopImmediately();
                return;
            }

            SmoothStop(dt);
            int desiredDirection = distanceX > 0f ? 1 : -1;
            if (pendingDirection != desiredDirection)
            {
                pendingDirection = desiredDirection;
                turnTimer = 0f;
            }
            turnTimer += dt;

            if (turnTimer >= Mathf.Max(0f, turnDelay) && Mathf.Abs(rb.linearVelocity.x) < 0.05f)
            {
                facingDirection = desiredDirection;
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x) * facingDirection;
                transform.localScale = scale;
                turnTimer = 0f;
            }
            return;
        }

        if (playerAtAttackHeight && absDistanceX <= effectiveAttackRange + rangeTolerance
            && attackTimer <= 0f && !attackInProgress)
        {
            if (anim != null)
                anim.SetTrigger("Attack");
            attackTimer = Mathf.Max(0f, attackCooldown);
            attackLockTimer = Mathf.Max(0f, attackDuration);
            attackInProgress = attackLockTimer > 0f;
        }

        pendingDirection = facingDirection;
        turnTimer = 0f;

        float distanceToStop = Mathf.Max(0f, absDistanceX - stopDistance);
        // Prędkość pozwalająca wyhamować przed graczem.
        float brakingSpeed = playerAtAttackHeight
            ? Mathf.Sqrt(2f * Mathf.Max(0.01f, deceleration) * distanceToStop)
            : Mathf.Max(0f, moveSpeed);
        float allowedSpeed = Mathf.Max(0f, moveSpeed);
        if (playerAtAttackHeight && (attackInProgress || inAttackZone))
            allowedSpeed *= Mathf.Clamp(attackMoveSpeedMultiplier, 0.01f, 1f);
        float targetSpeed = facingDirection * Mathf.Min(allowedSpeed, brakingSpeed);
        float rate = Mathf.Abs(targetSpeed) > Mathf.Abs(rb.linearVelocity.x)
            ? acceleration : deceleration;
        float nextSpeed = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed,
            Mathf.Max(0.01f, rate) * dt);

        // Nie przejedź przez dystans zatrzymania nawet bez fizycznego hitboxa.
        float maxApproachSpeed = distanceToStop / dt;
        if (playerAtAttackHeight && nextSpeed * facingDirection > maxApproachSpeed)
            nextSpeed = facingDirection * maxApproachSpeed;

        rb.linearVelocity = new Vector2(nextSpeed, rb.linearVelocity.y);
        SetAnimationSpeed(Mathf.Abs(nextSpeed));
    }

    private void StopImmediately()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        turnTimer = 0f;
        SetAnimationSpeed(0f);
    }

    private void SmoothStop(float dt)
    {
        float speed = Mathf.MoveTowards(rb.linearVelocity.x, 0f,
            Mathf.Max(0.01f, deceleration) * dt);
        rb.linearVelocity = new Vector2(speed, rb.linearVelocity.y);
        SetAnimationSpeed(Mathf.Abs(speed));
    }

    private void SetAnimationSpeed(float speed)
    {
        if (anim != null)
            anim.SetFloat("Speed", speed);
    }
}
