using UnityEngine;
using UnityEngine.Events;

public class VictoryGoal : MonoBehaviour
{
    public UnityEvent onPlayerEntered = new UnityEvent();

    private bool used = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (used) return;
        if (!other.CompareTag("Player")) return;

        used = true;
        onPlayerEntered.Invoke();
    }
}
