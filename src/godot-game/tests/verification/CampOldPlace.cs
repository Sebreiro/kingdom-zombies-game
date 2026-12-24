using KingdomZombies.Core.Camp;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// A stand-in for the refusal of a job change for a survivor away from the main building, which row 10 of quick
/// task 261223-m4l removed from the core (specification 17.9, Job change anywhere). It only keeps old tests
/// compiling. Every user states an old fact. Its constant <see cref="Away"/> equals no status, because a stale
/// test must not pass by chance. Row 24 restates each user and deletes this file.
/// </summary>
internal static class CampOldPlace
{
    /// <summary>
    /// Stands where the removed status of the survivor's place stood. It is a value that no status has, so a test
    /// that still compares with it fails. A stale test must not pass by chance.
    /// </summary>
    internal const CampActionStatus Away = (CampActionStatus)(-2);
}
