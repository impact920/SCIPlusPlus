using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BottleProjectile : MonoBehaviour
{
    [Header("Damage And Flight")]
    public int damage = 15;
    [Min(0.01f)] public float gravityScale = 1.5f;
    public float spinSpeed = -360f;
    [Min(0.1f)] public float maxLifetime = 8f;

    [Header("Break Effect (optional)")]
    public GameObject breakEffect;
    [Min(0.1f)] public float breakEffectLifetime = 2f;
    public AudioClip breakSound;
    [Range(0f, 1f)] public float breakVolume = 1f;

    private Rigidbody2D rb;
    private bool launched;
    private bool broken;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(Vector2 target, float arcHeight, GameObject owner)
    {
        if (launched || broken) return;
        launched = true;

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.simulated = true;
        rb.gravityScale = Mathf.Max(0.01f, gravityScale);
        rb.linearDamping = 0f;
        rb.angularDamping = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        if (owner != null)
        {
            Collider2D[] bottleColliders = GetComponentsInChildren<Collider2D>();
            Collider2D[] ownerColliders = owner.GetComponentsInChildren<Collider2D>();
            foreach (Collider2D bottleCollider in bottleColliders)
            {
                foreach (Collider2D ownerCollider in ownerColliders)
                    Physics2D.IgnoreCollision(bottleCollider, ownerCollider);
            }
        }

        rb.linearVelocity = CalculateLaunchVelocity(rb.position, target,
            Physics2D.gravity.y * rb.gravityScale, arcHeight);
        rb.angularVelocity = spinSpeed;
        Destroy(gameObject, Mathf.Max(0.1f, maxLifetime));
    }

    public static Vector2 CalculateLaunchVelocity(Vector2 origin, Vector2 target,
        float gravityY, float arcHeight)
    {
        float gravity = Mathf.Max(0.01f, -gravityY);
        float peakY = Mathf.Max(origin.y, target.y) + Mathf.Max(0.05f, arcHeight);
        float upSpeed = Mathf.Sqrt(2f * gravity * (peakY - origin.y));
        float fallSpeedAtTarget = Mathf.Sqrt(2f * gravity * (peakY - target.y));
        float flightTime = (upSpeed + fallSpeedAtTarget) / gravity;
        return new Vector2((target.x - origin.x) / flightTime, upSpeed);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!launched || broken) return;
        broken = true;

        PlayerHealth playerHealth = collision.collider.GetComponentInParent<PlayerHealth>();
        if (playerHealth != null)
            playerHealth.TakeDamage(damage);

        BreakBottle();
    }

    private void BreakBottle()
    {
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.simulated = false;

        foreach (Collider2D bottleCollider in GetComponentsInChildren<Collider2D>())
            bottleCollider.enabled = false;
        foreach (Renderer bottleRenderer in GetComponentsInChildren<Renderer>())
            bottleRenderer.enabled = false;

        if (breakEffect != null)
        {
            GameObject effect = Instantiate(breakEffect, transform.position, Quaternion.identity);
            Destroy(effect, Mathf.Max(0.1f, breakEffectLifetime));
        }

        if (breakSound != null)
        {
            GameObject soundObject = new GameObject("BottleBreakSound");
            AudioSource source = soundObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = breakVolume;
            source.clip = breakSound;
            source.Play();
            Destroy(soundObject, breakSound.length + 0.1f);
        }

        Destroy(gameObject);
    }
}
