namespace KingdomZombies.Core.Content;

internal sealed record ItemAppearance
{
    internal ItemAppearance(string pack, string canonicalIcon, string? fitFile, string? fitItem)
    {
        Pack = pack;
        CanonicalIcon = canonicalIcon;
        FitFile = fitFile;
        FitItem = fitItem;
    }

    internal string Pack { get; }
    internal string CanonicalIcon { get; }
    internal string? FitFile { get; }
    internal string? FitItem { get; }
}
