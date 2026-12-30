using System;

namespace KingdomZombies.Foundation.Saves;

/// <summary>Follows the folder of the chosen profile. It knows no engine.</summary>
internal sealed class RunRecovery
{
    /// <summary>
    /// Takes the folder of the chosen profile, or null without one. It runs once per frame and is true when it is
    /// another folder than before.
    /// </summary>
    internal bool Select(string? folder)
    {
        if (StringComparer.Ordinal.Equals(x: folder, y: _folder))
        {
            return false;
        }

        _folder = folder;
        return true;
    }

    private string? _folder;
}
