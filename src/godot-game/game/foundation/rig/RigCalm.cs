namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// What a rigged actor does when nothing happens: it blinks every few seconds, and when it has stood in peace for a
/// moment it looks around, shifts its weight or rolls its shoulders. The moments follow from the game clock and the
/// actor's own offset, so every machine shows the same ones.
/// </summary>
internal sealed class RigCalm
{
    internal RigCalm(double offset)
    {
        _offset = offset;
    }

    /// <summary>Gets the small act of a calm actor and the position in it. Any unrest ends it at once.</summary>
    internal (string? Clip, double Seek) Fidget(long elapsed, bool calm)
    {
        if (!calm)
        {
            _calmAt = null;
            return (null, 0);
        }

        _calmAt ??= elapsed;
        long clock = elapsed + (long)(_offset * FidgetMilliseconds);
        long moment = clock / FidgetMilliseconds;
        long start = (long)(RigChance.Of(moment: moment, offset: _offset, kind: 1) * FidgetSpread);
        long age = (clock % FidgetMilliseconds) - start;
        if (age < 0 || age >= RigNames.FidgetSeconds * 1000 || elapsed - age < _calmAt.Value + SettleMilliseconds)
        {
            return (null, 0);
        }

        string clip = (int)(RigChance.Of(moment: moment, offset: _offset, kind: 2) * 3) switch
        {
            0 => "fidget_a",
            1 => "fidget_b",
            _ => "fidget_c",
        };
        return (clip, age / 1000.0);
    }

    internal bool Blinks(long elapsed)
    {
        long clock = elapsed + (long)(_offset * BlinkMilliseconds);
        long start = (long)(RigChance.Of(moment: clock / BlinkMilliseconds, offset: _offset, kind: 3)
                * (BlinkMilliseconds - ShutMilliseconds));
        long age = (clock % BlinkMilliseconds) - start;
        return age is >= 0 and < ShutMilliseconds;
    }

    private const long FidgetMilliseconds = 17000;
    private const long FidgetSpread = 8000;
    private const long SettleMilliseconds = 1500;
    private const long BlinkMilliseconds = 3700;
    private const long ShutMilliseconds = 110;

    private readonly double _offset;
    private long? _calmAt;
}
