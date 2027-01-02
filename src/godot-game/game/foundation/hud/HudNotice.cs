namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// Keeps the first answer about a refused action while its notice shows, because the reason stays true after the
/// survivor has got up again. A guest can get the answer before the state that has the reason, so a missing one is
/// asked again.
/// </summary>
internal sealed class HudNotice
{
    /// <summary>Gets the key of the text and the marked part, or null when the refusal says nothing.</summary>
    internal (string key, HudNoticePart part)? Read(HudStateFight fight,
            (long at, string kind, string status, string? hand) refused)
    {
        if (_shown is not { } shown || shown.refused != refused)
        {
            _shown = HudNotices.For(fight: fight, kind: refused.kind, status: refused.status) is { } told
                    ? (refused, told) : null;
        }

        return _shown?.told;
    }

    private ((long at, string kind, string status, string? hand) refused, (string key, HudNoticePart part) told)?
            _shown;
}
