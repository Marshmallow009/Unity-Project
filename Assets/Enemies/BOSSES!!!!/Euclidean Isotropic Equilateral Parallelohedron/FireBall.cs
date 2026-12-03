using UnityEngine;

public class HomingFireball : MonoBehaviour
{
    [Header("Projectile Settings")]
    public int damage = 10;
    public float speed = 15f;
    public float rotationSpeed = 2f; 
    public float lifetime = 5f;

    [Tooltip("Explodes if it gets too close (prevents hovering)")]
    public float minimumDistanceToExplode = 1.2f;

    [Tooltip("Explodes if velocity magnitude drops below this")]
    public float minVelocityBeforeExplode = 1.0f;

    [Header("Explosion Settings")]
    public float explosionRadius = 3f;
    public GameObject explosionEffect;
    public LayerMask playerLayer; // Assign your Player's layer in the Inspector

    private Transform player;
    private Rigidbody rb;
    private float elapsedTime = 0f;
    private float homingDuration;
    private bool isHoming = true;
    private bool hasExploded = false;

    // Non-allocating physics array to prevent memory/garbage collection spikes
    private readonly Collider[] hitColliders = new Collider[1]; 

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    // Call this from your Enemy/Spawner script when creating the fireball
    public void Initialize(Transform targetPlayer)
    {
        player = targetPlayer;
        elapsedTime = 0f;
        isHoming = true;
        hasExploded = false;
        homingDuration = lifetime * 0.15f;
    }

    void FixedUpdate()
    {
        elapsedTime += Time.fixedDeltaTime;

        if (player == null)
        {
            Explode();
            return;
        }

        // --------------------------
        // HOMING LOGIC
        // --------------------------
        if (isHoming && elapsedTime <= homingDuration)
        {
            Vector3 direction = (player.position - transform.position).normalized;

            direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized +
                        Vector3.up * Mathf.Clamp(direction.y, -0.5f, 0.5f);

            Quaternion targetRot = Quaternion.LookRotation(direction);
            
            rb.rotation = Quaternion.RotateTowards(
                rb.rotation,
                targetRot,
                rotationSpeed * 10f * Time.fixedDeltaTime 
            );
        }
        else
        {
            isHoming = false;
        }

        rb.linearVelocity = transform.forward * speed;

        // Optimization: sqrMagnitude is significantly faster than Vector3.Distance
        float sqrDist = (player.position - transform.position).sqrMagnitude;
        if (sqrDist <= (minimumDistanceToExplode * minimumDistanceToExplode))
        {
            Explode();
            return;
        }

        // Wait 0.2 seconds after spawning to check for slowdowns (prevents instant exploding)
        if (elapsedTime > 0.2f && rb.linearVelocity.sqrMagnitude < (minVelocityBeforeExplode * minVelocityBeforeExplode))
        {
            Explode();
            return;
        }

        if (elapsedTime >= lifetime)
        {
            Explode();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (hasExploded) return;

        // Direct hit tracking
        if (other.CompareTag("Player"))
        {
            EvaluateDamage(other.gameObject);
        }

        Explode();
    }

    void Explode()
    {
        if (hasExploded) return;
        hasExploded = true;

        if (explosionEffect != null)
        {
            GameObject expl = Instantiate(explosionEffect, transform.position, Quaternion.identity);
            Destroy(expl, 2f);
        }

        // Area of Effect (AoE) Explosion tracking using optimal memory settings
        int numColliders = Physics.OverlapSphereNonAlloc(transform.position, explosionRadius, hitColliders, playerLayer);

        if (numColliders > 0)
        {
            EvaluateDamage(hitColliders[0].gameObject);
        }

        Destroy(gameObject);
    }

    private void EvaluateDamage(GameObject target)
    {
        // Hunt aggressively: Check object, then check its parent/children hierarchies
        PlayerStats stats = target.GetComponent<PlayerStats>();
        
        if (stats == null)
        {
            stats = target.GetComponentInParent<PlayerStats>();
        }
        
        if (stats == null)
        {
            stats = target.GetComponentInChildren<PlayerStats>();
        }

        // Debug messages to completely isolate where the breakdown is happening
        if (stats != null)
        {
            stats.TakeDamage(damage);
            Debug.Log($"🎯 Fireball successfully called TakeDamage on {target.name}!");
        }
        else
        {
            Debug.LogWarning($"💥 Fireball hit {target.name}, but couldn't find a PlayerStats component anywhere in its hierarchy!");
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}