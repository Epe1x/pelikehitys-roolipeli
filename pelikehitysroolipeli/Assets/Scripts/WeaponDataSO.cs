using UnityEngine;

public enum WeaponType
{
    Melee,
    Ranged,
    Magic
}

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Weapons/Weapon Data")]
public class WeaponDataSO : ScriptableObject
{
    [Header("Perustiedot")]
    public string weaponName;
    public WeaponType weaponType;
    public Sprite sprite;

    [Header("Hyökkäys")]
    public int damage;
    public float range;
    public float cooldown = 0.5f;
    public float projectileSpeed = 12f;
    public SoundEffect attackSound = SoundEffect.SwordSwing; // Hyökkäyksen ääni

    [Tooltip("Aseen ampuma ammus. Ranged-aseet ampuvat repussa olevia nuolia, joten niille tämä voi olla tyhjä.")]
    public GameObject projectilePrefab;
}
