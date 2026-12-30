namespace KingdomZombies.Foundation.Hud;

/// <summary>Knows what the HUD says about a refused action, and which part of it the notice marks.</summary>
internal static class HudNotices
{
    /// <summary>
    /// Gets the notice of a refused action of a survivor in a fight. The host does not say that the survivor is down or
    /// staggers, so then its state names the reason. A rejected action without such a reason has no notice.
    /// </summary>
    internal static (string key, HudNoticePart part)? For(HudStateFight fight, string kind, string status)
    {
        HudNoticePart part = kind switch
        {
            "attack" => HudNoticePart.Hands,
            "shove" => HudNoticePart.Shove,
            _ => HudNoticePart.None,
        };
        return status is "Rejected" or "Cooldown" && fight.Fall.HasValue ? ("hud.blocked.down", part)
                : status is "Cooldown" && fight.Held && part is not HudNoticePart.None
                        ? ("hud.blocked.staggered", part) : For(kind: kind, status: status);
    }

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
            ("shove", "Cooldown") => ("hud.blocked.shove.cooldown", HudNoticePart.Shove),
            ("shove", "InsufficientStamina") => ("hud.blocked.shove.stamina", HudNoticePart.Shove),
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
