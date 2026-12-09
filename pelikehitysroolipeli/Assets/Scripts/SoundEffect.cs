// Kaikki pelin ääniefektit. AudioManager omistaa äänitiedostot, muu koodi pyytää ääntä tällä nimellä.
// HUOM: lisää uudet arvot loppuun, koska Unity tallentaa enumit numeroina.
public enum SoundEffect
{
    PlayerHitWall,
    DoorOpen,
    DoorClose,
    DoorLock,
    InvalidAction,
    MerchantFound,
    Purchase,
    ItemPickup,
    SwordSwing,
    BowShoot,
    FireCast,
    IceCast,
    EnemyHit,
    EnemyDeath,
    PlayerHurt,
    Footsteps,
    GameSaved,
    Victory
}
