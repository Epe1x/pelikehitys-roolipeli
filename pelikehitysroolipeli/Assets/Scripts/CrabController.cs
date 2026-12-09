using UnityEngine;
using UnityEngine.Events;

public class CrabController : MonoBehaviour, IDamageable
{
    public int health = 20;

    private UnityEvent deathEvent = new UnityEvent();
    private bool isDead = false;

    public UnityEvent GetDeathEvent()
    {
        return deathEvent;
    }

    public void TakeDamage(int amount)
    {
        if (isDead) return;

        health -= amount;

        if (health <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        isDead = true;
        AudioManager.Play(SoundEffect.EnemyDeath);
        deathEvent.Invoke();
        Destroy(gameObject);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            collision.gameObject.GetComponent<IDamageable>()?.TakeDamage(20);
        }
    }
}
