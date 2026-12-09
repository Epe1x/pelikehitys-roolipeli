using UnityEngine;

// Taikasauvan ampuma tuli- tai jääammus. Ei ole esine, jota voisi käyttää tai kantaa.
public class MagicMissile : Projectile
{
    private void Reset()
    {
        weight = 0f;
        volume = 0f;
    }

    public override bool Use(PlayerController player)
    {
        return false;
    }
}
