namespace KingdomZombies.Core.Saves;

/// <summary>Says why a save was made. A file holds the name in small letters, never the number.</summary>
public enum SaveKind
{
    /// <summary>A player saved the run.</summary>
    Manual,

    /// <summary>The game saved the run at dawn.</summary>
    Dawn,

    /// <summary>The game saved the run because the host left it.</summary>
    Exit,
}
