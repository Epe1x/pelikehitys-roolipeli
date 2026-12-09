using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class PlayerWeaponManager : MonoBehaviour
{
    [SerializeField]
    private Weapon currentWeapon;

    [Tooltip("Kuinka kaukaa pelaajasta ammus lähtee")]
    public float attackDistance = 0.6f;
    public Transform firePoint;

    public Weapon CurrentWeapon => currentWeapon;

    private PlayerController player;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
    }

    private void Start()
    {
        if (currentWeapon == null && PlayerDataManager.Instance != null)
        {
            currentWeapon = PlayerDataManager.Instance.equippedWeapon;
        }
    }

    public void SetWeapon(Weapon weapon)
    {
        currentWeapon = weapon;
        if (PlayerDataManager.Instance != null)
        {
            PlayerDataManager.Instance.equippedWeapon = weapon;
        }
        Debug.Log("Ase valittu: " + (weapon != null ? weapon.WeaponName : "ei mitään"));
    }

    public bool Attack(Vector3 target)
    {
        if (currentWeapon == null)
        {
            Debug.Log("Ei asetta valittuna. Valitse ase inventaariosta.");
            AudioManager.Play(SoundEffect.InvalidAction);
            return false;
        }

        if (!currentWeapon.IsReady)
        {
            return false;
        }

        Vector2 direction = ((Vector2)(target - transform.position)).normalized;
        if (direction == Vector2.zero)
        {
            direction = Vector2.right;
        }

        Vector3 origin = transform.position + (Vector3)(direction * attackDistance);
        if (firePoint != null)
        {
            firePoint.position = origin;
            firePoint.right = direction;
        }

        Projectile ammo = null;
        if (currentWeapon.UsesArrows)
        {
            ammo = player.TakeArrow(origin);
            if (ammo == null)
            {
                Debug.Log("Ei nuolia! Poimi tai osta nuolia.");
                AudioManager.Play(SoundEffect.InvalidAction);
                return false;
            }
        }

        return currentWeapon.Attack(direction, origin, transform, ammo);
    }
}
