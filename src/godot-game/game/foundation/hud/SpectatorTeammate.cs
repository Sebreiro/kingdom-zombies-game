using System;

namespace KingdomZombies.Foundation.Hud;

internal sealed record SpectatorTeammate
{
    internal SpectatorTeammate(string binding, string survivor, int slot, string label)
    {
        Binding = binding;
        Survivor = survivor;
        Slot = slot;
        Label = label;
    }

    internal string Binding { get; }
    internal string Survivor { get; }
    internal int Slot { get; }
    internal string Label { get; }

    internal bool Same(SpectatorTeammate other)
    {
        return StringComparer.Ordinal.Equals(x: Binding, y: other.Binding)
                && StringComparer.Ordinal.Equals(x: Survivor, y: other.Survivor);
    }
}
