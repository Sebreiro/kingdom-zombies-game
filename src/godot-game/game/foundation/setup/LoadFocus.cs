namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Everything that can have the focus on the Load screen. A list has it as a whole, on its selected row.
/// </summary>
internal enum LoadFocus
{
    Runs,
    Saves,
    Solo,
    Hosted,
    DeleteSave,
    DeleteRun,
    Back,

    /// <summary>The answer of the question that changes nothing.</summary>
    Keep,

    /// <summary>The answer of the question that deletes.</summary>
    Delete,
}
