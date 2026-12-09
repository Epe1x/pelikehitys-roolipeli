using UnityEngine;

public class Projectile : Tavara
{
    public int damage = 10;
    public float range = 10f;

    public virtual bool StaysAfterLanding => false;
}
