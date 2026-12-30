namespace KingdomZombies.Foundation.Hud;

/// <summary>Knows what the HUD says about a refused action, and which part of it the notice marks.</summary>
internal static class HudNotices
{
    /// <summary>
    /// Gets the key of the text and the marked part for the answer <paramref name="status"/> to an action, or null when
    /// the player needs no notice about it.
    /// </summary>
    internal static (string key, HudNoticePart part)? For(string kind, string status)
    {
        return (kind, status) switch
        {
            ("attack", "Cooldown") => ("hud.blocked.attack.cooldown", HudNoticePart.Hands),
            ("attack", "InsufficientStamina") => ("hud.blocked.attack.stamina", HudNoticePart.Hands),
            ("attack", "BrokenWeapon") => ("hud.blocked.attack.broken", HudNoticePart.Hands),
            ("attack", "HandsBusy" or "IncompatibleHands") => ("hud.blocked.attack.hands", HudNoticePart.Hands),
            ("food", "Cooldown") => ("hud.blocked.food.cooldown", HudNoticePart.None),
            ("food", "StaleFood" or "InvalidFood") => ("hud.blocked.food.stale", HudNoticePart.None),
            ("jump", "Overloaded") => ("hud.blocked.jump.load", HudNoticePart.Load),
            ("jump", "InsufficientStamina") => ("hud.blocked.jump.stamina", HudNoticePart.Stamina),
            ("sprint", "Overloaded") => ("hud.blocked.sprint.load", HudNoticePart.Load),
            ("sprint", "InsufficientStamina") => ("hud.blocked.sprint.stamina", HudNoticePart.Stamina),
            _ => null,
        };
    }
}
