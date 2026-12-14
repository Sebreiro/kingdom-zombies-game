namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>One packaged PCM bank file and its frame count.</summary>
internal sealed record CampAudioBank
{
    internal CampAudioBank(string path, long frames)
    {
        Path = path;
        Frames = frames;
    }

    internal string Path { get; }
    internal long Frames { get; }
}
