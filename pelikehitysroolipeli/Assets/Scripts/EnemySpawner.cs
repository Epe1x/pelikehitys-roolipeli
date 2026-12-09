using System.Collections;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public GameObject spawnedEnemy;

    public int totalEnemies = 20;
    public int firstWaveSize = 5;
    public float spawnInterval = 1f;
    public float spawnRadius = 1f;

    private int spawnedCount = 0;
    private int aliveCount = 0;
    private bool activated = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (activated) return;
        if (!other.CompareTag("Player")) return;

        activated = true;
        StartCoroutine(SpawnFirstWave());
    }

    private IEnumerator SpawnFirstWave()
    {
        for (int i = 0; i < firstWaveSize; i++)
        {
            SpawnEnemy();
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    private void SpawnEnemy()
    {
        if (spawnedCount >= totalEnemies) return;

        Vector3 position = transform.position + (Vector3)(Random.insideUnitCircle * spawnRadius);
        GameObject enemy = Instantiate(spawnedEnemy, position, Quaternion.identity);
        spawnedCount++;
        aliveCount++;

        // Kytketään vihollisen kuolemistapahtuma omaan funktioon
        IDamageable damageable = enemy.GetComponent<IDamageable>();
        if (damageable != null)
        {
            damageable.GetDeathEvent().AddListener(OnEnemyDead);
        }
        else
        {
            Debug.LogWarning("EnemySpawner: spawnedEnemy has no IDamageable component!");
        }
    }

    void OnEnemyDead()
    {
        aliveCount--;

        if (spawnedCount < totalEnemies)
        {
            SpawnEnemy();
        }
        else if (aliveCount <= 0)
        {
            Destroy(gameObject);
        }
    }
}
