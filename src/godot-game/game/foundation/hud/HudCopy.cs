using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Hud;

/// <summary>Turns the codes of the status and of the world into the words of the HUD.</summary>
internal static class HudCopy
{
    /// <summary>Gets the name of a load, for example "Heavy".</summary>
    internal static string Load(string code, FoundationCampCopy copy)
    {
        return copy.Text(id: code switch
        {
            "Overloaded" => "hud.load.overloaded",
            "Heavy" => "hud.load.heavy",
            _ => "hud.load.normal",
        });
    }

    /// <summary>Gets the carried weight and its next limit, for example "11.4 / 20 kg".</summary>
    internal static string LoadLimit(FoundationHudState state, FoundationCampCopy copy)
    {
        return Shown(id: "hud.load.value", shown: state.LoadText, copy: copy);
    }

    /// <summary>Gets what the survivor does about its stamina, for example "Resting".</summary>
    internal static string Rest(string code, FoundationCampCopy copy)
    {
        return copy.Text(id: code switch
        {
            "Unsafe" => "hud.rest.unsafe",
            "Resting" => "hud.rest.resting",
            _ => "hud.rest.recovering",
        });
    }

    /// <summary>Puts one shown value into a text.</summary>
    internal static string Shown(string id, string shown, FoundationCampCopy copy)
    {
        return copy.Format(id: id, arguments: CampCopyArgument.Label(name: "shown", value: shown));
    }

    /// <summary>
    /// Appends the reach and rest lines to the movement instructions. A caller-supplied <paramref name="reach"/> line
    /// (the TXT-01 main-building hint, UA-6) replaces the stash sentence on host and solo and is the guest's state
    /// line. A guest has no <paramref name="place"/>, because only the host knows where it stands.
    /// </summary>
    internal static string World((long elapsedMilliseconds, bool insideCamp, bool safeDistance,
            bool stashReachable)? place, FoundationCampCopy copy, string instructions, string? reach = null)
    {
        if (place is not { } state)
        {
            return reach is null ? instructions : instructions + "\n" + reach;
        }

        string stash = reach ?? copy.Text(id: state.stashReachable ? "hud.stash.near" : "hud.stash.far");
        string rest = copy.Text(id: !state.safeDistance ? "hud.rest.enemy" : state.insideCamp ? "hud.rest.safe"
                : "hud.rest.outside");
        return instructions + "\n" + stash + " " + rest;
    }
}
