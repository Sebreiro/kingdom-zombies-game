using System;

namespace KingdomZombies.Foundation.Session;

/// <summary>
/// Keeps a value that was read from the rule files, and reads it again when other files count. An object that lives
/// longer than a run uses it, so it never shows the numbers of the last run. It belongs to the main thread.
/// </summary>
internal sealed class RuleCache<T>
{
    /// <summary><paramref name="build"/> reads the value. When it fails, the next use tries again.</summary>
    internal RuleCache(RuleSource source, Func<T> build)
    {
        _source = source;
        _build = build;
    }

    /// <summary>Gets the value for the files that count now.</summary>
    internal T Value
    {
        get
        {
            if (_kept is not { } kept || kept.version != _source.Version)
            {
                kept = (version: _source.Version, value: _build());
                _kept = kept;
            }

            return kept.value;
        }
    }

    private readonly RuleSource _source;
    private readonly Func<T> _build;
    private (int version, T value)? _kept;
}
