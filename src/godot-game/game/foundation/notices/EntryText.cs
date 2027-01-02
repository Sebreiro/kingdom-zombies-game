using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Notices;

/// <summary>Says which survivor a player controls now, why it is not the old one, or that nobody is free.</summary>
internal static class EntryText
{
    /// <summary>Gets the sentence with the shown name of the survivor. The internal ID is not in it.</summary>
    internal static string Of(FoundationCampCopy copy, EntryKind kind, long ordinal)
    {
        if (kind is EntryKind.Waiting)
        {
            return copy.Text(id: "entry.spectate");
        }

        string id = kind switch
        {
            EntryKind.Returned => "entry.back",
            EntryKind.AssignedDead => "entry.control-dead",
            EntryKind.AssignedTaken => "entry.control-taken",
            _ => "entry.control",
        };
        return copy.Format(id: id, arguments: [CampCopyArgument.Label(name: "name", value: copy.SurvivorName(
                ordinal: ordinal))]);
    }
}
