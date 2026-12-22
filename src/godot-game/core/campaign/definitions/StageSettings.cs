namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>One DT-14 stage row: wave sizes per source, the quality row and the archetype weights.</summary>
internal sealed record StageSettings
{
    internal StageSettings(int index, int regular, int retaliation, string quality, WeightTable weights)
    {
        Index = index;
        Regular = regular;
        Retaliation = retaliation;
        Quality = quality;
        Weights = weights;
    }

    internal int Index { get; }
    internal int Regular { get; }
    internal int Retaliation { get; }
    internal string Quality { get; }
    internal WeightTable Weights { get; }
}
