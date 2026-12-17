namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>One sample's byte region inside its bank and its PCM hash.</summary>
internal sealed record CampAudioSample
{
    internal CampAudioSample(string id, string bankPath, long offset, int length, string pcmSha256)
    {
        Id = id;
        BankPath = bankPath;
        Offset = offset;
        Length = length;
        PcmSha256 = pcmSha256;
    }

    internal string Id { get; }
    internal string BankPath { get; }
    internal long Offset { get; }
    internal int Length { get; }
    internal string PcmSha256 { get; }
}
