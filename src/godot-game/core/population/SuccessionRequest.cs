namespace KingdomZombies.Core.Population;

internal sealed record SuccessionRequest
{
    internal SuccessionRequest(string sessionId, string bindingId, long deathGeneration, long sequence)
    {
        SessionId = sessionId;
        BindingId = bindingId;
        DeathGeneration = deathGeneration;
        Sequence = sequence;
    }

    internal string SessionId { get; }
    internal string BindingId { get; }
    internal long DeathGeneration { get; }
    internal long Sequence { get; }
}
