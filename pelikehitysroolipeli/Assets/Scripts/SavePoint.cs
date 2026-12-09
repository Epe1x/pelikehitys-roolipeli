using UnityEngine;

public class SavePoint : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (PlayerDataManager.Instance == null) return;

        if (PlayerDataManager.Instance.SaveData())
        {
            Toast.Show("Peli tallennettu");
            AudioManager.Play(SoundEffect.GameSaved);
        }
    }
}
