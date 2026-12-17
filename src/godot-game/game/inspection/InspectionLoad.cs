using System;
using System.Collections.Generic;
using KingdomZombies.Core;
using KingdomZombies.Inspection.World;

namespace KingdomZombies.Inspection;

/// <summary>Holds the packaged bytes read so far, the pack built from them and the hub's selection memory.</summary>
internal sealed class InspectionLoad
{
    internal Dictionary<string, byte[]?> Files { get; } = new(comparer: StringComparer.Ordinal);

    internal Dictionary<string, string> Selections { get; } = new(comparer: StringComparer.Ordinal);

    internal List<string> ReadErrors { get; } = [];

    internal Dictionary<string, (string Query, string Status, double Scroll)> Views { get; } = new(
            comparer: StringComparer.Ordinal);

    internal WorldItemScenes Scenes { get; } = new();

    internal ContentPack Pack { get; set; } = ContentPack.Load(index: null, expectations: null, read: _ => null);

    internal Queue<string>? Pending { get; set; }
}
