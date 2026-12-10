namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>One guards.json frame: start time, body and arms parts and the frame anchor.</summary>
internal sealed record CampGuardFrame
{
    internal CampGuardFrame(double time, string body, string arms, (int X, int Y) anchor)
    {
        Time = time;
        Body = body;
        Arms = arms;
        Anchor = anchor;
    }

    internal double Time { get; }
    internal string Body { get; }
    internal string Arms { get; }
    internal (int X, int Y) Anchor { get; }
}
