using System;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// How exhausted one rigged actor looks. The public fatigue starts at half the stamina and comes in steps of ten
/// percent; from there the body sinks into its steps. An empty actor that stands leans on its thighs until it has some
/// breath back. Zombies do not tire: a dead body that pants would look alive.
/// </summary>
internal sealed class RigFatigue
{
    /// <summary>Gets how tired the body moves, 0 to 1.</summary>
    internal double Tired { get; private set; }

    /// <summary>Gets whether the actor is out of breath; it ends well above the point where it began.</summary>
    internal bool Spent { get; private set; }

    internal void Advance(int? stamina, bool hostile, double delta)
    {
        int left = hostile ? 100 : stamina ?? 100;
        Spent = Spent ? left < RecoveredPercent : left <= SpentPercent;
        double goal = Math.Clamp(value: (FreshPercent - left) / (double)(FreshPercent - SpentPercent), min: 0, max: 1);
        Tired += Math.Clamp(value: goal - Tired, min: -delta * EaseRate, max: delta * EaseRate);
    }

    private const int FreshPercent = 50;
    private const int SpentPercent = 10;
    private const int RecoveredPercent = 40;
    private const double EaseRate = 0.9;
}
