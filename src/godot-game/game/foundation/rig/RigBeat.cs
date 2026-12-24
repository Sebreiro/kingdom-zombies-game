namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// One audible moment of a rigged actor's motion in the frame it happens: a foot that comes down, a take-off, a
/// landing, a turn, a skid or a hand that goes into the ground. The motion finds it from the same phase that poses the
/// body, so the sound falls on the drawn contact. Every other sound of a character follows from its published state.
/// </summary>
internal sealed record RigBeat
{
    internal RigBeat(RigBeatKind kind, double strength)
    {
        Kind = kind;
        Strength = strength;
    }

    internal RigBeatKind Kind { get; }

    /// <summary>Gets the force from 0 to 1: for a step the share of the running speed, for a landing of a full fall.
    /// </summary>
    internal double Strength { get; }
}
