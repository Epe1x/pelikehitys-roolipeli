using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ProjectileController : MonoBehaviour
{
    public float speed = 14f;

    [Tooltip("Nuolen kuva osoittaa ylöspäin, joten sitä käännetään -90 astetta lentosuuntaan nähden")]
    public float spriteAngleOffset = -90f;

    public bool IsFlying { get; private set; }

    Rigidbody2D rb;
    Collider2D col;
    Projectile projectile;
    Vector2 startPosition;
    Vector2 flyDirection;
    Transform shooter;
    int damage;
    float maxDistance;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        projectile = GetComponent<Projectile>();

        MakePickup();
    }

    void MakePickup()
    {
        IsFlying = false;
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        col.isTrigger = true;
    }

    public void Launch(Vector2 direction, Transform shotBy, WeaponDataSO weapon = null)
    {
        shooter = shotBy;
        flyDirection = direction.normalized;
        startPosition = transform.position;

        damage = projectile != null ? projectile.damage : 1;
        maxDistance = projectile != null ? projectile.range : 10f;
        float launchSpeed = speed;

        if (weapon != null)
        {
            damage = weapon.weaponType == WeaponType.Ranged ? damage + weapon.damage : weapon.damage;
            maxDistance = weapon.range;
            launchSpeed = weapon.projectileSpeed;
        }

        IsFlying = true;

        float angle = Mathf.Atan2(flyDirection.y, flyDirection.x) * Mathf.Rad2Deg + spriteAngleOffset;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        rb.bodyType = RigidbodyType2D.Kinematic;
        col.isTrigger = true;
        rb.linearVelocity = flyDirection * launchSpeed;
    }

    void Update()
    {
        if (IsFlying && Vector2.Distance(startPosition, transform.position) >= maxDistance)
        {
            Land();
        }
    }

    void Land()
    {
        if (projectile != null && projectile.StaysAfterLanding)
        {
            MakePickup();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsFlying) return;
        if (other.isTrigger) return;

        if (shooter != null && other.transform.IsChildOf(shooter)) return;
        if (other.GetComponentInParent<PlayerController>() != null) return;

        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null)
        {
            Debug.Log(name + " hit " + other.gameObject.name + " for " + damage);
            AudioManager.Play(SoundEffect.EnemyHit);
            damageable.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        transform.position = (Vector2)transform.position - flyDirection * 0.3f;
        Land();
    }
}
