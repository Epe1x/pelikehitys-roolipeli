using UnityEngine;

public class Nuoli : Projectile
{
    // Nuolet jäävät maahan ja ne voi poimia uudelleen
    public override bool StaysAfterLanding => true;

    public ArrowType ArrowType;

    public GameObject arrowPrefab;
    public override bool Use(PlayerController player)
    {
        player.chosenArrow = this;
        Debug.Log("Selected arrow: " + itemName);
        return true;
    }
}
