using System;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The way of one rigged actor from one side to the other. A turn takes a moment: the head looks first, the body
/// narrows, changes its side half way and opens again. A turn that is called back runs back the way it came, so it can
/// change its mind at any time without a jump.
/// </summary>
internal sealed class RigTurn
{
    /// <summary>Gets the side the body is drawn to, 0 before the first advance.</summary>
    internal int Drawn { get; private set; }

    internal bool Turning { get; private set; }

    /// <summary>Gets whether the body changed its side in the last advance.</summary>
    internal bool Passed { get; private set; }

    /// <summary>Gets the progress of the turn, 0 to 1; the body changes its side at 0.5.</summary>
    internal double Progress { get; private set; }

    /// <summary>Gets the width of the body, least in the middle of the turn.</summary>
    internal double Width
    {
        get
        {
            double away = Math.Abs(value: Progress - 0.5) / NarrowSpan;
            return !Turning || away >= 1 ? 1 : 1 - ((1 - Narrowest) * 0.5 * (1 + Math.Cos(d: Math.PI * away)));
        }
    }

    /// <summary>
    /// Gets the side of the head relative to the drawn body. The head narrows less than the body, so its share is
    /// above one while the body is at its narrowest.
    /// </summary>
    internal double Head
    {
        get
        {
            double side = _head * Drawn;
            double wide = Math.Max(val1: Math.Abs(value: side), val2: NarrowestHead) / Width;
            return side >= 0 ? wide : -wide;
        }
    }

    /// <summary>Moves toward the wanted side; a whole turn takes the given time.</summary>
    internal void Advance(int facing, double delta, double seconds)
    {
        Passed = false;
        if (Drawn == 0)
        {
            Drawn = facing;
            _head = facing;
            return;
        }

        double head = 2 * delta / (HeadShare * seconds);
        _head = Math.Clamp(value: _head + (facing * head), min: -1, max: 1);
        if (!Turning)
        {
            if (facing == Drawn)
            {
                return;
            }

            _from = Drawn;
            Turning = true;
            Progress = 0;
        }

        double goal = facing == _from ? 0 : 1;
        Progress = Math.Clamp(value: Progress + (goal > 0 ? delta / seconds : -delta / seconds), min: 0, max: 1);
        int drawn = Progress < 0.5 ? _from : -_from;
        Passed = drawn != Drawn;
        Drawn = drawn;
        Turning = Math.Abs(value: Progress - goal) > 0;
    }

    private const double Narrowest = 0.56;
    private const double NarrowestHead = 0.62;
    private const double NarrowSpan = 0.36;
    private const double HeadShare = 0.42;

    private double _head;
    private int _from;
}
