using System.Collections.Generic;

namespace KingdomZombies.Foundation.Session;

/// <summary>Holds framework-only runtime feedback and the engine's sampled monotonic clock.</summary>
internal sealed class FoundationRuntimeState
{
    internal bool Hosting { get; set; }
    internal long NowMilliseconds { get; set; }

    /// <summary>Gets or sets why the last session or the last attempt to join one ended.</summary>
    internal SessionRefusal End { get; set; } = SessionRefusal.None;

    /// <summary>Gets or sets the day on which the run that showed last was lost, or null.</summary>
    internal int? DefeatDay { get; set; }

    /// <summary>Gets or sets the part of a millisecond that the last frame left over.</summary>
    internal double Remainder { get; set; }

    /// <summary>Gets or sets how many runs this program started.</summary>
    internal long Generation { get; set; }

    /// <summary>
    /// Enters an own run or the run of somebody else. Nothing of the run before stays known, so its end and its defeat
    /// can never be told as those of the new one.
    /// </summary>
    internal void Enter(bool hosting, long now)
    {
        NowMilliseconds = now;
        End = SessionRefusal.None;
        DefeatDay = null;
        Hosting = hosting;
    }

    internal void Retire(ref FoundationCoordinator? current, ref FoundationCoordinator? closing)
    {
        if (current is null)
        {
            return;
        }

        if (closing is not null && !closing.Closed)
        {
            _retired.Add(item: closing);
        }

        closing = current;
        closing.RequestClose();
        current = null;
    }

    internal void TickRetired()
    {
        for (int index = _retired.Count - 1; index >= 0; index--)
        {
            _retired[index].Update(elapsedMilliseconds: 0);
            if (_retired[index].Closed)
            {
                _retired.RemoveAt(index: index);
            }
        }
    }

    /// <summary>
    /// Gets whether every session is closed: <paramref name="closing"/> and all that were retired before it.
    /// </summary>
    internal bool Settled(FoundationCoordinator? closing)
    {
        return closing?.Closed != false && _retired.TrueForAll(match: coordinator => coordinator.Closed);
    }

    internal void CloseRetired()
    {
        foreach (FoundationCoordinator coordinator in _retired)
        {
            coordinator.Close();
        }

        _retired.Clear();
    }

    private readonly List<FoundationCoordinator> _retired = [];
}
