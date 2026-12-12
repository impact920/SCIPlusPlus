using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 100;
    public int currentHealth;

    [Header("Invincibility")]
    public float invincibilityDuration = 1.5f;
    public int flashCount = 5;
    public Color flashColor = new Color(1, 0, 0, 0.5f);

    [Header("Sounds and Effects")]
    public GameObject deathEffect;
    public AudioClip hitSound;
    public AudioClip deathSound;

    [Header("Attack")]
    public int attackDamage = 20;
    public float knockbackForce = 5f;
    public float Reach = 5f;

    [Header("Down Attack Hitbox")]
    [Tooltip("Maksymalny zasięg ataku w dół od stóp gracza, w jednostkach Unity.")]
    [Min(0.01f)] public float downAttackRange = 1f;
    [Min(0.01f)] public float downAttackWidth = 1f;
    [Min(0f)] public float downAttackOverlap = 0.2f;
    private readonly HashSet<EnemyHealth> downAttackHitEnemies = new HashSet<EnemyHealth>();

    private AudioSource audioSource;
    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private bool isInvincible = false;
    private bool isDead = false;
    private Rigidbody2D rb;

    // Pola dla systemu checkpointów i Death Menu
    private DeathManager deathManager;
    private PlayerRespawn playerRespawn;

    private PlayerMovement playerMovement;

    [Header("Currency Loss On Death")]
[Range(0f, 100f)] public float minCurrencyLossPercent = 10f;
[Range(0f, 100f)] public float maxCurrencyLossPercent = 20f;


    void Start()
    {

        if (PlayerPrefs.HasKey("PlayerHealth"))
        {   
        currentHealth = PlayerPrefs.GetInt("PlayerHealth");
        }
        else
        {
        currentHealth = maxHealth;
        PlayerPrefs.SetInt("PlayerHealth", currentHealth);
        }

        audioSource = GetComponent<AudioSource>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;

        deathManager = FindObjectOfType<DeathManager>();
        playerRespawn = GetComponent<PlayerRespawn>();

        playerMovement = GetComponent<PlayerMovement>(); // dodaj to

    }

    void Update()
    {
        if (isDead) return;
    }

    

    public void DealDamage()
{
    if (isDead) return;
    if (playerMovement != null && playerMovement.IsDownAttacking())
    {
        DealDownAttackDamage();
        return;
    }

    CameraShake.Instance?.ShakeFromDamage(attackDamage);

    Vector2 attackDirection = playerMovement != null
        ? playerMovement.GetAttackDirection()
        : Vector2.right * (spriteRenderer.flipX ? -1f : 1f);

    bool isVerticalAttack = attackDirection.y != 0f;
    Vector2 capsuleCenter = (Vector2)transform.position + attackDirection * (Reach / 2f);
    Vector2 capsuleSize = isVerticalAttack
        ? new Vector2(1f, Reach)
        : new Vector2(Reach, 1f);

    Collider2D[] hitEnemies = Physics2D.OverlapCapsuleAll(
        capsuleCenter,
        capsuleSize,
        isVerticalAttack ? CapsuleDirection2D.Vertical : CapsuleDirection2D.Horizontal,
        0f
    );

    bool hitEnemy = false;

    foreach (var enemyCollider in hitEnemies)
    {
        EnemyHealth enemy = enemyCollider.GetComponent<EnemyHealth>();
        if (enemy != null)
        {
            Vector2 toEnemy = enemy.transform.position - transform.position;

            if (Vector2.Dot(toEnemy, attackDirection) > 0f)
            {
                enemy.TakeDamage(attackDamage);
                hitEnemy = true;

                Rigidbody2D enemyRb = enemy.GetComponent<Rigidbody2D>();
                if (enemyRb != null)
                {
                    Vector2 knockbackDir = toEnemy.normalized;
                    enemyRb.AddForce(knockbackDir * knockbackForce, ForceMode2D.Impulse);
                }
            }
        }
    }

    // Jedno odbicie na atak, nawet przy trafieniu kilku przeciwników.
    if (hitEnemy && attackDirection.y < 0f && playerMovement != null)
        playerMovement.BounceAfterDownAttack();
}


    public void BeginDownAttack()
    {
        downAttackHitEnemies.Clear();
        DealDownAttackDamage();
    }

    private void FixedUpdate()
    {
        if (!isDead && playerMovement != null && playerMovement.IsDownAttacking())
            DealDownAttackDamage();
    }

    private void GetDownAttackBox(out Vector2 center, out Vector2 size)
    {
        PlayerMovement movement = playerMovement != null
            ? playerMovement : GetComponent<PlayerMovement>();
        Bounds bounds = movement != null
            ? movement.GetPlayerBodyBounds() : new Bounds(transform.position, Vector3.one);
        float reach = Mathf.Max(0.01f, Reach);
        float attackRange = Mathf.Max(0.01f, downAttackRange);
        float overlap = Mathf.Max(0f, downAttackOverlap);
        size = new Vector2(Mathf.Max(downAttackWidth, bounds.size.x), reach + overlap);
        center = new Vector2(bounds.center.x, bounds.min.y + (overlap - reach) / 2f);
        size = new Vector2(Mathf.Max(downAttackWidth, bounds.size.x), attackRange + overlap);
        center = new Vector2(bounds.center.x, bounds.min.y + (overlap - attackRange) / 2f);
    }

    private void DealDownAttackDamage()
    {
        if (isDead || playerMovement == null || !playerMovement.IsDownAttacking())
            return;

        GetDownAttackBox(out Vector2 center, out Vector2 size);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f);
        bool hitEnemy = false;

        foreach (Collider2D hit in hits)
        {
            if (hit.attachedRigidbody == rb) continue;

            // Hurtbox może być na dziecku, a EnemyHealth na głównym obiekcie.
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy == null || !downAttackHitEnemies.Add(enemy)) continue;

            Rigidbody2D enemyRb = enemy.GetComponent<Rigidbody2D>();
            enemy.TakeDamage(attackDamage);
            hitEnemy = true;

            if (enemyRb != null)
                enemyRb.AddForce(Vector2.down * knockbackForce, ForceMode2D.Impulse);
        }

        if (hitEnemy)
        {
            CameraShake.Instance?.ShakeFromDamage(attackDamage);
            // Sprawdzamy trafienie collidera, bez wymagania, by pivot wroga
            // znajdował się poniżej środka gracza.
            playerMovement.BounceAfterDownAttack();
        }
    }

    public void TakeDamage(int damage)
{
    // jeśli gracz jest martwy → ignoruj
    if (isDead)
        return;

    // jeśli zwykła invincibility
    if (isInvincible)
        return;

    // jeśli dash lub charged dash
    if (playerMovement != null)
    {
        if (playerMovement.IsDashing() || playerMovement.isInvulnerable)
            return;
    }

    currentHealth -= damage;
    currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

    if (audioSource && hitSound)
        audioSource.PlayOneShot(hitSound);

    if (CameraShake.Instance != null)
        CameraShake.Instance.ShakeFromDamage(damage);

    if (currentHealth <= 0)
        Die();
    else
        StartCoroutine(InvincibilityCoroutine());

    PlayerPrefs.SetInt("PlayerHealth", currentHealth);
}


    public void Heal(int amount)
    {
        if (isDead) return;

        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        PlayerPrefs.SetInt("PlayerHealth", currentHealth);
    }

    void Die()
{
    if (isDead) return;
    isDead = true;

    LoseCurrencyOnDeath(); // DODAJ TUTAJ

    if (deathEffect)
        Instantiate(deathEffect, transform.position, Quaternion.identity);

    if (audioSource && deathSound)
        audioSource.PlayOneShot(deathSound);

    StartCoroutine(ShowDeathMenuAfterDelay(1f));
}

    IEnumerator ShowDeathMenuAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (deathManager != null)
            deathManager.ShowDeathMenu();
        else
            SceneManager.LoadScene("Main_Menu"); // Awaryjnie
            PlayerPrefs.SetInt("PlayerHealth", maxHealth);
    }

    public void Revive()
    {
        Debug.Log("REVIVE: wywołano odrodzenie gracza");

        currentHealth = maxHealth;
        isDead = false;

        if (playerRespawn != null)
        {
            Debug.Log("REVIVE: playerRespawn znaleziony, odradzam gracza");
            playerRespawn.Respawn();
        }
        else
        {
            Debug.LogError("REVIVE: Brak referencji do PlayerRespawn!");
        }
        PlayerPrefs.SetInt("PlayerHealth", currentHealth);
    }

    private IEnumerator InvincibilityCoroutine()
    {
        isInvincible = true;

        for (int i = 0; i < flashCount; i++)
        {
            if (spriteRenderer)
                spriteRenderer.color = flashColor;
            yield return new WaitForSeconds(invincibilityDuration / (flashCount * 2));
            if (spriteRenderer)
                spriteRenderer.color = originalColor;
            yield return new WaitForSeconds(invincibilityDuration / (flashCount * 2));
        }

        isInvincible = false;
    }


    void OnDrawGizmosSelected()
{
    Gizmos.color = Color.yellow;

    PlayerMovement movement = playerMovement != null
        ? playerMovement
        : GetComponent<PlayerMovement>();
    SpriteRenderer renderer = spriteRenderer != null
        ? spriteRenderer
        : GetComponent<SpriteRenderer>();
    Vector2 attackDirection = Application.isPlaying && movement != null
        ? movement.GetAttackDirection()
        : Vector2.right * (renderer != null && renderer.flipX ? -1f : 1f);

    Vector2 capsuleCenter = (Vector2)transform.position + attackDirection * (Reach / 2f);
    Vector2 capsuleSize = attackDirection.y != 0f
        ? new Vector2(1f, Reach)
        : new Vector2(Reach, 1f);

    if (Application.isPlaying && movement != null && movement.IsDownAttacking())
    {
        GetDownAttackBox(out Vector2 downCenter, out Vector2 downSize);
        Gizmos.DrawWireCube(downCenter, downSize);
    }
    else
    {
        Gizmos.DrawWireCube(capsuleCenter, capsuleSize);
    }
}

void LoseCurrencyOnDeath()
{
    if (CurrencyManager.instance == null) return;

    float percent = Random.Range(minCurrencyLossPercent, maxCurrencyLossPercent);
    int currentMoney = CurrencyManager.instance.currency;

    int amountToLose = Mathf.RoundToInt(currentMoney * (percent / 100f));

    CurrencyManager.instance.AddCurrency(-amountToLose);

    Debug.Log($"Stracono {amountToLose} waluty ({percent}%)");
}

}