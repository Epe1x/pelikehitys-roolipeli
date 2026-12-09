using UnityEngine.Events;

public interface IDamageable
{
    void TakeDamage(int amount);

    UnityEvent GetDeathEvent();
}
