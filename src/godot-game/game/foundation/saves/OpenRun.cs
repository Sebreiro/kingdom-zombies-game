using KingdomZombies.Core.Content;

namespace KingdomZombies.Foundation.Saves;

/// <summary>Holds what the owner of a run knows about it beside its world. A guest has none.</summary>
internal sealed record OpenRun
{
    /// <summary>Gets the ID of the run, which stays the same in all its saves and sessions.</summary>
    internal required string RunId { get; init; }

    /// <summary>Gets the name of the run in the form of <see cref="Fit"/>.</summary>
    internal required string Name { get; init; }

    /// <summary>Gets whether other players may join.</summary>
    internal required bool Hosted { get; init; }

    /// <summary>Gets the values that the host chose for the run.</summary>
    internal required RunSettings Settings { get; init; }

    /// <summary>
    /// Trims a name and cuts it to the 256 UTF-16 units that a save can hold. The cut never goes through a letter of
    /// two units.
    /// </summary>
    internal static string Fit(string name)
    {
        string trimmed = name.Trim();
        return trimmed.Length <= Longest ? trimmed
                : trimmed[..(char.IsHighSurrogate(c: trimmed[Longest - 1]) ? Longest - 1 : Longest)];
    }

    private const int Longest = 256;
}
