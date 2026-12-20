using System.Collections.Generic;
using Godot;

namespace KingdomZombies.Inspection.Building;

/// <summary>
/// Records every region texture the building preview creates and disposes each one on the main thread, when it is
/// replaced or when the preview retires them. None is left to the garbage collector, whose finalizer thread would
/// release the atlas they hold (the hub exit texture leak in docs/workflow/engine-defects.md).
/// </summary>
internal sealed class BuildingTextures
{
    /// <summary>Shows a region texture the preview created and disposes the one it replaces.</summary>
    internal void Show(Sprite2D sprite, AtlasTexture texture)
    {
        Texture2D? previous = sprite.Texture;
        sprite.Texture = texture;
        _created.Add(item: texture);
        if (previous is AtlasTexture replaced && _created.Remove(item: replaced))
        {
            replaced.Dispose();
        }
    }

    /// <summary>Disposes every recorded region texture; the sprites that showed them are being freed.</summary>
    internal void Retire()
    {
        foreach (AtlasTexture texture in _created)
        {
            texture.Dispose();
        }

        _created.Clear();
    }

    private readonly List<AtlasTexture> _created = [];
}
