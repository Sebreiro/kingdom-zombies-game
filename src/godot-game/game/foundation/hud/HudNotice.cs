namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// Keeps the first text of a notice while it shows, because the reason of a refusal stays true after the survivor has
/// got up again. A guest can get the answer before the state that has the reason, so a missing text is asked again.
/// </summary>
internal sealed class HudNotice
{
    /// <summary>Gets the text for a refusal, or null when it says nothing.</summary>
    internal string? Read(FoundationHudState state, (long at, string kind, string text, string? hand) refused)
    {
        if (_shown is not { } shown || shown.refused != refused)
        {
            _shown = state.Notice(kind: refused.kind, text: refused.text) is { } text ? (refused, text) : null;
        }

        return _shown?.text;
    }

    private ((long at, string kind, string text, string? hand) refused, string text)? _shown;
}
