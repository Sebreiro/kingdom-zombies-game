using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// The work words of a DT-07 job (table 7.1 and section 17.9 of the specification). The camp code decides what a
/// job does by the words of its work list and never by a job ID, and it names a word only through this type. So
/// the jobs reader checks the same words that the code reads: it refuses a word that is not listed here, and it
/// ties each word that decides something to the jobs that may hold it.
/// </summary>
internal static class JobWork
{
    /// <summary>Opens the walk to the fire and the wait there while the job has nothing else to do.</summary>
    internal const string IdleHauling = "idle-hauling";

    /// <summary>Opens the gathering duty.</summary>
    internal const string GatherFood = "gather-food";

    /// <summary>Names the search for other food of a gatherer. No code decides by it.</summary>
    internal const string Forage = "forage";

    /// <summary>Names the delivery of what a job produces. No code decides by it.</summary>
    internal const string Deliver = "deliver";

    /// <summary>Opens the hunting duty.</summary>
    internal const string Hunt = "hunt";

    /// <summary>Names the meat collection of a hunter. No code decides by it.</summary>
    internal const string CollectMeat = "collect-meat";

    /// <summary>Makes a guard: a job with this word is no civilian, stands at a post and is armed to fight.</summary>
    internal const string Defend = "defend";

    /// <summary>Names the assault of a guard. No code decides by it.</summary>
    internal const string Assault = "assault";

    /// <summary>Opens the building duty. Only the configured worker job may hold it.</summary>
    internal const string Construction = "construction";

    /// <summary>Names the repair work of the worker job. The building duty does it.</summary>
    internal const string Repair = "repair";

    /// <summary>Names the clearing work of the worker job. The building duty does it.</summary>
    internal const string Clearing = "clearing";

    /// <summary>Ties a job to the sawmill: the sawmill levels give the job its limit.</summary>
    internal const string SawWood = "saw-wood";

    /// <summary>Ties a job to the workshop: the workshop gives the job its limit.</summary>
    internal const string Craft = "craft";

    /// <summary>Gets every work word. A job may hold no other word.</summary>
    internal static ImmutableArray<string> Words { get; } =
    [
        IdleHauling, GatherFood, Forage, Deliver, Hunt, CollectMeat, Defend, Assault, Construction, Repair,
        Clearing, SawWood, Craft,
    ];
}
