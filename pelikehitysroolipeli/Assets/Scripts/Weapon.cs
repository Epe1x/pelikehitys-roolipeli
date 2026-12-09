using UnityEngine;

public class Weapon : Tavara
{
    public WeaponDataSO data;

    public string WeaponName { get; private set; }
    public WeaponType Type { get; private set; }
    public int Damage { get; private set; }
    public float Range { get; private set; }
    public Sprite Sprite { get; private set; }
    public GameObject ProjectilePrefab { get; private set; }
    public float Cooldown { get; private set; }
    public float ProjectileSpeed { get; private set; }

    public bool UsesArrows => Type == WeaponType.Ranged && ProjectilePrefab == null;

    public bool IsReady => Time.time >= lastAttackTime + Cooldown;

    private float lastAttackTime = float.NegativeInfinity;

    protected virtual void Awake()
    {
        ReadData();
    }

    protected virtual void Start()
    {
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && data != null)
        {
            spriteRenderer.sprite = data.sprite;
        }
    }

    private void ReadData()
    {
        if (data == null)
        {
            Debug.LogWarning(name + ": aseelta puuttuu WeaponDataSO");
            return;
        }

        WeaponName = data.weaponName;
        Type = data.weaponType;
        Damage = data.damage;
        Range = data.range;
        Sprite = data.sprite;
        ProjectilePrefab = data.projectilePrefab;
        Cooldown = data.cooldown;
        ProjectileSpeed = data.projectileSpeed;

        if (string.IsNullOrEmpty(itemName))
        {
            itemName = WeaponName;
        }
    }

    public override bool Use(PlayerController player)
    {
        PlayerWeaponManager weaponManager = player.GetComponent<PlayerWeaponManager>();
        if (weaponManager == null)
        {
            Debug.LogError("Pelaajalta puuttuu PlayerWeaponManager");
            return false;
        }

        weaponManager.SetWeapon(this);
        return true;
    }

    public bool Attack(Vector2 direction, Vector3 origin, Transform shooter, Projectile ammo = null)
    {
        if (data == null || !IsReady)
        {
            return false;
        }

        if (direction == Vector2.zero)
        {
            direction = Vector2.right;
        }

        GameObject projectileObject;
        if (ammo != null)
        {
            projectileObject = ammo.gameObject;
            projectileObject.transform.position = origin;
        }
        else if (ProjectilePrefab != null)
        {
            projectileObject = Instantiate(ProjectilePrefab, origin, Quaternion.identity);
        }
        else
        {
            Debug.Log(WeaponName + " tarvitsee ammuksia");
            return false;
        }

        ProjectileController controller = projectileObject.GetComponent<ProjectileController>();
        if (controller == null)
        {
            Debug.LogError(projectileObject.name + ": ammukselta puuttuu ProjectileController");
            if (ammo == null) Destroy(projectileObject);
            return false;
        }

        controller.Launch(direction.normalized, shooter, data);
        lastAttackTime = Time.time;
        AudioManager.Play(data.attackSound);
        return true;
    }
}
