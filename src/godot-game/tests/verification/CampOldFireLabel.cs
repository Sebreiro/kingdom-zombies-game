using System;
using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// A stand-in for the fire label that row 19 of quick task 261223-m4l removed from the People header (specification
/// 17.9, Places: the places of the camp are the only limit on people). It only keeps old tests compiling. Every
/// user states an old fact, and both values are chosen so that each of these assertions fails: a stale test must
/// not pass by chance. Row 20 restates each user and deletes this file.
/// </summary>
internal static class CampOldFireLabel
{
    /// <summary>Stands where the text of the removed label was read. No label of the header has this text.</summary>
    internal static string Text(CampRosterHeader header)
    {
        ArgumentNullException.ThrowIfNull(argument: header);
        return "The People header has no fire label since row 19.";
    }

    /// <summary>Stands where the removed flag of a fire above its limit was read. It always says true.</summary>
    internal static bool Over(CampRosterHeader header)
    {
        ArgumentNullException.ThrowIfNull(argument: header);
        return true;
    }
}
