using UnityEngine;

// Lähitaisteluaseen "ammus": isku, joka lentää vain hyvin lyhyen matkan. Ei ole esine.
public class MeleeStrike : Projectile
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
