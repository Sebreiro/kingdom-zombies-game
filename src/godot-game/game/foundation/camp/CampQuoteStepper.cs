namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds one quantity button: its label, its tooltip and accessible name, and its enabled flag.</summary>
internal sealed record CampQuoteStepper
{
    internal CampQuoteStepper(string text, string tooltip, bool enabled)
    {
        Text = text;
        Tooltip = tooltip;
        Enabled = enabled;
    }

    internal string Text { get; init; }
    internal string Tooltip { get; init; }
    internal bool Enabled { get; init; }
}
