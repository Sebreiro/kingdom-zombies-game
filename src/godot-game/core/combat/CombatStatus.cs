namespace KingdomZombies.Core.Combat;

internal enum CombatStatus
{
    Accepted,
    AccessLost,
    StaleRequest,
    Cooldown,
    InsufficientStamina,
    HandsBusy,
    BrokenWeapon,
    IncompatibleHands,
    EmptyAmmo,
    InvalidAim,
    Rejected,
}
