using System;
using System.Collections.Generic;
using Godot;

namespace KingdomZombies.Inspection.Data;

/// <summary>The controls, selection and failure a data/text preview shares with its pane and its restore.</summary>
internal sealed class DataTextView
{
    internal Dictionary<string, OptionButton.ItemSelectedEventHandler> Selectors { get; } =
            new(comparer: StringComparer.Ordinal);

    internal string Status => Failure.Length > 0 ? "Unavailable — " + Failure
            : "Partial — read-only data/text; actual readability acceptance pending";

    internal string Failure { get; set; } = "";

    internal string State { get; set; } = "populated";

    internal bool Closed { get; set; }

    internal long SampleIndex { get; set; }

    internal VBoxContainer? Body { get; set; }

    internal TextEdit? Detail { get; set; }

    internal Label? Identity { get; set; }
}
