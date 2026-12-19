using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// Picks the melee clip for what the two hands hold: a knife thrusts, a club, machete or bat swings, and a free
/// hand punches when neither hand holds a usable weapon.
/// </summary>
internal static class RigStrike
{
    internal static string Clip(EquipmentProjectionLayer left, EquipmentProjectionLayer right)
    {
        string front = Style(hand: right);
        string back = Style(hand: left);
        if (front is None && back is None)
        {
            bool rightBusy = right.Item is not "Empty" && !right.Broken;
            bool leftFree = left.Item is "Empty" || left.Broken;
            if (rightBusy && leftFree)
            {
                back = Punch;
            }
            else
            {
                front = Punch;
            }
        }

        return "strike_" + front + "_" + back;
    }

    private const string None = "none";
    private const string Punch = "punch";

    private static string Style(EquipmentProjectionLayer hand)
    {
        return hand.Broken ? None : hand.Item switch
        {
            "IT-03" => "thrust",
            "IT-04" or "IT-05" or "IT-06" => "swing",
            _ => None,
        };
    }
}
