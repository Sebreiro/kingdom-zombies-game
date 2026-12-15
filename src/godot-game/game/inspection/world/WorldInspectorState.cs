using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace KingdomZombies.Inspection.World;

/// <summary>The state a world inspector shares: its selection, choices, fixture and the views it opened.</summary>
internal sealed class WorldInspectorState
{
    internal WorldInspectorState(Func<string, byte[]?> read, Dictionary<string, string> choices,
            WorldItemScenes? itemScenes, bool inspector)
    {
        Read = read;
        Choices = choices;
        ItemScenes = itemScenes;
        Inspector = inspector;
    }

    internal Func<string, byte[]?> Read { get; }
    internal Dictionary<string, string> Choices { get; }
    internal WorldItemScenes? ItemScenes { get; }
    internal bool Inspector { get; }
    internal JsonElement Fixture { get; set; }
    internal WorldPreview? View { get; set; }
    internal BuildingPreview? Building { get; set; }
    internal Control? Item { get; set; }
    internal string ActiveId { get; set; } = "";
    internal string InspectorStatus { get; set; } = "Empty — choose a resource";
    internal string[] States { get; set; } = [];
    internal long SelectionEpoch { get; set; }
    internal float Pan { get; set; }
    internal float Zoom { get; set; } = 1;
    internal bool Restoring { get; set; }
    internal bool Closed { get; set; }
}
