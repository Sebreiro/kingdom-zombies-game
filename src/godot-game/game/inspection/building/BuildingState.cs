using Godot;

namespace KingdomZombies.Inspection.Building;

/// <summary>The scene state that the building presenter classes share.</summary>
internal sealed class BuildingState
{
    internal Texture2D? Atlas { get; set; }

    internal bool Attached { get; set; }

    internal int CompletedTier { get; set; } = 1;

    internal int RequestedTier { get; set; } = 1;

    internal int Sample { get; set; }

    internal int DestructionEvents { get; set; }

    internal double Progress { get; set; }

    internal double Clock { get; set; }

    internal bool Defeated { get; set; }

    internal bool Defense { get; set; }

    internal Texture2D? GuardAtlas { get; set; }

    internal bool DefenseTower { get; set; }

    internal float[] AimX { get; } = [1, -1, 1];

    internal float[] AimY { get; } = [0, 0, 0];

    internal bool[] Firing { get; } = [true, true, true];

    internal long[] LastCycle { get; } = [0, 0, 0];

    internal long[] GuardEvents { get; } = [0, 0, 0];

    internal double[] ReleasedAt { get; } = [-100, -100, -100];

    internal float[] FlightX { get; } = [0, 0, 0];

    internal float[] FlightY { get; } = [0, 0, 0];

    internal float[] OriginX { get; } = [0, 0, 0];

    internal float[] OriginY { get; } = [0, 0, 0];

    /// <summary>Created on first use, so this state can still be built in a process without the engine.</summary>
    internal BuildingTextures Textures => _textures ??= new BuildingTextures();

    private BuildingTextures? _textures;
}
