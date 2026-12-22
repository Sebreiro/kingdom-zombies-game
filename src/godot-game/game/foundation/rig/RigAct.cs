namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// One action of the arms or the whole body: its clip, the position in it, how fast the body goes into it and out of
/// it, and what the hands hold meanwhile.
/// </summary>
internal sealed record RigAct
{
    internal RigAct(string clip, double seek)
    {
        Clip = clip;
        Seek = seek;
    }

    internal string Clip { get; }
    internal double Seek { get; }

    /// <summary>Gets the seconds the body takes to go into the action.</summary>
    internal double Into { get; init; } = 0.12;

    /// <summary>Gets the seconds the body takes to come out of the action.</summary>
    internal double Out { get; init; } = 0.16;

    internal string? Tool { get; init; }
    internal string? Food { get; init; }
    internal bool HideLeft { get; init; }
    internal bool HideRight { get; init; }
    internal bool PackFront { get; init; }
}
