using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Notices;

/// <summary>Says to a player which survivor it controls now, and why it is not the old one.</summary>
internal static class EntryText
{
    /// <summary>Gets the sentence with the shown name of the survivor. The internal ID is not in it.</summary>
    internal static string Of(FoundationCampCopy copy, EntryKind kind, long ordinal)
    {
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
