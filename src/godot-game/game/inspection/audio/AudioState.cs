using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace KingdomZombies.Inspection.Audio;

/// <summary>The loaded data, the controls and the mix state that the classes of one audio preview share.</summary>
internal sealed class AudioState
{
    internal Dictionary<string, JsonElement> Routes { get; } = new(comparer: StringComparer.Ordinal);

    internal Dictionary<string, (JsonElement Sample, JsonElement Bank, string Source)> Samples { get; } = new(
            comparer: StringComparer.Ordinal);

    internal Dictionary<string, byte[]> Banks { get; } = new(comparer: StringComparer.Ordinal);

    internal Dictionary<long, (AudioStreamPlayer Player, AudioStreamWav Stream, string Route,
            string Sample, int Priority, bool State)> Players
    { get; } = [];

    internal List<string> Errors { get; } = [];

    internal List<string> Visible { get; } = [];

    internal JsonElement Definition { get; set; }

    internal JsonElement Catalog { get; set; }

    internal VBoxContainer? Panel { get; set; }

    internal OptionButton? Selector { get; set; }

    internal Label? Status { get; set; }

    internal TextEdit? Details { get; set; }

    internal CheckButton? Loop { get; set; }

    internal CheckButton? Mute { get; set; }

    internal long Epoch { get; set; }

    internal int OneShots { get; set; }

    internal double Time { get; set; }

    internal double Master { get; set; } = 80;

    internal double Effects { get; set; } = 80;

    internal double Ambience { get; set; } = 60;

    internal bool Closed { get; set; }

    internal uint VariantState { get; set; } = 290029;
}
