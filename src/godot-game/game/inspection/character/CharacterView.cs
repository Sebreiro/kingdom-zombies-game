using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Inspection.Character;

/// <summary>The state a character preview shares with the classes that draw, project and control it.</summary>
internal sealed class CharacterView
{
    internal CharacterView(Node2D root, JsonElement fits, JsonElement bodies, JsonElement[] packs, string body)
    {
        Root = root;
        Fits = fits;
        Bodies = bodies;
        Packs = packs;
        Body = body;
    }

    internal Node2D Root { get; }

    internal string[] Empty { get; } = ["Empty"];

    internal JsonElement Fits { get; }

    internal JsonElement Bodies { get; }

    internal JsonElement[] Packs { get; }

    internal Dictionary<string, OptionButton> Controls { get; } = new(comparer: StringComparer.Ordinal);

    internal Dictionary<string, Texture2D> Textures { get; } = new(comparer: StringComparer.Ordinal);

    internal Dictionary<string, Button> Buttons { get; } = new(comparer: StringComparer.Ordinal);

    internal List<Texture2D> OwnedTextures { get; } = [];

    internal string Body { get; set; }

    internal bool Attached { get; set; }

    internal CharacterPresentation? Presentation { get; set; }

    internal bool Playing { get; set; }

    internal JsonElement Sample { get; set; }

    internal string Equipment { get; set; } = "";

    internal JsonElement Bow { get; set; }

    internal double Aim { get; set; }

    internal string AimPreset { get; set; } = "0";

    internal JsonElement Work { get; set; }

    internal long WorkGeneration { get; set; }

    internal bool Composition { get; set; }

    internal IReadOnlySet<string>? CompositionBroken { get; set; }

    internal SceneTree? Tree { get; set; }
}
