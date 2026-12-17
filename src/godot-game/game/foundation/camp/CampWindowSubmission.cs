namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds one sent request: its sequence, tab, terms and the camp event watermark at submit time.</summary>
internal sealed record CampWindowSubmission
{
    internal CampWindowSubmission(long sequence, CampWindowTab tab, CampWindowTerms terms, long watermark)
    {
        Sequence = sequence;
        Tab = tab;
        Terms = terms;
        Watermark = watermark;
    }

    internal long Sequence { get; init; }
    internal CampWindowTab Tab { get; init; }
    internal CampWindowTerms Terms { get; init; }
    internal long Watermark { get; init; }
}
