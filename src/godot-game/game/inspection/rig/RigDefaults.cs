using System;
using System.IO;

namespace KingdomZombies.Inspection.Rig;

/// <summary>
/// What the rig page shows when it opens for an obligation: which body, which clip at which time and which worn
/// or held layers. A body obligation shows that body idle; an animation obligation shows its own motion.
/// </summary>
internal static class RigDefaults
{
    internal static bool Handles(string id)
    {
        return id is "CH-01" or "CH-02" or "CH-03" or "CH-04" or "CH-05" or "CH-06" or "CH-07" or "CH-08"
                or "AN-01" or "AN-02" or "AN-03" or "AN-04" or "AN-05" or "AN-06" or "AN-07" or "AN-08"
                or "AN-10" or "AN-11" or "AN-12" or "AN-13" or "AN-14" or "AN-15" or "AN-16";
    }

    internal static string Body(string id)
    {
        if (!Handles(id: id))
        {
            throw new InvalidDataException(message: "CHARACTER_OBLIGATION " + id);
        }

        return id switch
        {
            "AN-15" => "CH-06",
            "AN-16" => "CH-08",
            _ => id.StartsWith(value: "CH-", comparisonType: StringComparison.Ordinal) ? id : "CH-01",
        };
    }

    internal static (string Clip, double Seconds) Clip(string id)
    {
        return id switch
        {
            "AN-02" => ("walk", 0),
            "AN-03" => ("jump", 0.4),
            "AN-04" => ("strike_right_punch_a", Contact),
            "AN-05" => ("strike_left_thrust_a", Contact),
            "AN-06" => ("strike_both_swing_thrust", SwingContact),
            "AN-07" => ("bow_hold_back", Level),
            "AN-08" => ("bow_drawn_back", Level),
            "AN-10" => ("sit", 0),
            "AN-11" => ("gather", 0),
            "AN-12" => ("hammer", 0),
            "AN-13" => ("reach", 0.5),
            "AN-14" => ("eat", 0.5),
            "AN-15" => ("spit", 0.5),
            "AN-16" => ("death", 0.5),
            _ => ("idle", 0),
        };
    }

    internal static (string Slot, string Item)[] Layers(string id)
    {
        return id switch
        {
            "AN-05" => [("left", "IT-03")],
            "AN-06" => [("left", "IT-03"), ("right", "IT-04")],
            "AN-07" or "AN-08" => [("left", "IT-07"), ("right", "IT-02"), ("left-arrow", "IT-02")],
            "AN-12" => [("tool", "hammer")],
            _ => [],
        };
    }

    /// <summary>The moments a straight blow and a swing land, as the rigs give them.</summary>
    private const double Contact = 0.18;
    private const double SwingContact = 0.21;
    private const double Level = 0.5;
}
