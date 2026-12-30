using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Fight.Drawing;

/// <summary>
/// Paints blood on the pictures of one body or one weapon. The blood lies in the picture itself, so it has exactly the
/// outline of the piece and moves with every bone, and a stained figure needs no further node. A clean one has no
/// material and costs nothing. Main thread only.
/// </summary>
internal sealed class StainPaint : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        Clear();
        _material.Dispose();
    }

    /// <summary>The seed gives each body its own spots. The shader is shared, see <see cref="Shader"/>.</summary>
    internal StainPaint(Shader shader, int seed, double opacity, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _material = new ShaderMaterial { Shader = shader };
        _material.SetShaderParameter(param: _seedName, value: seed % 97 * 13.7f);
        _material.SetShaderParameter(param: _opacityName, value: (float)opacity);
    }

    /// <summary>Makes the shader that all paints share.</summary>
    internal static Shader Shader(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        return new Shader { Code = Code };
    }

    /// <summary>
    /// Shows the stain on the visible pictures of a body. Call it each frame, or whenever the clothes change; only a
    /// changed stain or a changed list costs something.
    /// </summary>
    internal void Body(IReadOnlyList<Polygon2D> pieces, FightStain stain)
    {
        _gateway.RequireThread();
        Paint(pieces: pieces, stain: stain);
    }

    /// <summary>
    /// Shows the stain on the picture of a weapon, most of it at the end that hits. The grip is the place of the hand
    /// in the space of the picture.
    /// </summary>
    internal void Weapon(Polygon2D piece, Vector2 grip, FightStain stain)
    {
        _gateway.RequireThread();
        if (stain.Level > 0 && (_pieces.Length != 1 || _pieces[0] != piece))
        {
            Vector2[] corners = piece.Polygon;
            Vector2[] places = piece.UV;
            int[] order = [.. Enumerable.Range(start: 0, count: Math.Min(val1: corners.Length, val2: places.Length))
                    .OrderBy(keySelector: index => corners[index].DistanceSquaredTo(to: grip))];
            if (order.Length > 1)
            {
                _material.SetShaderParameter(param: _gripName, value: places[order[0]]);
                _material.SetShaderParameter(param: _tipName, value: places[order[^1]]);
            }
        }

        Paint(pieces: [piece], stain: stain);
    }

    /// <summary>Cleans the pictures, for a rig that goes to another actor.</summary>
    internal void Clear()
    {
        _gateway.RequireThread();
        foreach (Polygon2D piece in _pieces)
        {
            if (GodotObject.IsInstanceValid(instance: piece) && piece.Material == _material)
            {
                piece.Material = null;
            }
        }

        _pieces = [];
        _shown = null;
    }

    /// <summary>
    /// Mixes the colour of the blood into the picture. The spots come from a smooth noise over the pixels of the sheet,
    /// so they stay where they are on the cloth. They shrink as the stain fades, and even the strongest stain leaves
    /// about half of the cloth, so that a figure keeps its colours. The picture keeps a part of its own light and
    /// shade, which makes the blood soak in instead of lying on top like paint.
    /// </summary>
    private const string Code = """
            shader_type canvas_item;
            uniform vec3 blood = vec3(0.4, 0.03, 0.03);
            uniform float level = 0.0;
            uniform float opacity = 0.8;
            uniform float seed = 0.0;
            uniform vec2 grip = vec2(0.0);
            uniform vec2 tip = vec2(0.0);

            float grain(vec2 at) {
                return fract(sin(dot(at, vec2(12.9898, 78.233)) + seed) * 43758.5453);
            }

            float cloud(vec2 at) {
                vec2 cell = floor(at);
                vec2 part = smoothstep(0.0, 1.0, fract(at));
                return mix(mix(grain(cell), grain(cell + vec2(1.0, 0.0)), part.x),
                        mix(grain(cell + vec2(0.0, 1.0)), grain(cell + vec2(1.0, 1.0)), part.x), part.y);
            }

            void fragment() {
                vec2 at = UV / TEXTURE_PIXEL_SIZE;
                float spots = cloud(at / 17.0) * 0.65 + cloud(at / 6.0 + 31.0) * 0.35;
                float reach = level * 0.46;
                vec2 way = tip - grip;
                if (dot(way, way) > 0.0) {
                    float along = clamp(dot(at - grip, way) / dot(way, way), 0.0, 1.0);
                    reach = level * 1.15 * smoothstep(0.3, 0.95, along);
                }
                float thick = 0.75 + 0.25 * grain(floor(at / 3.0));
                float wet = smoothstep(0.86 - reach, 1.0 - reach, spots) * thick * step(0.001, reach);
                float light = dot(COLOR.rgb, vec3(0.3, 0.59, 0.11));
                COLOR.rgb = mix(COLOR.rgb, blood * (0.5 + 0.7 * light), wet * opacity);
            }
            """;

    /// <summary>A smaller change of the stain is not worth a call to the engine.</summary>
    private const double LevelStep = 0.004;

    private static readonly StringName _bloodName = "blood";
    private static readonly StringName _levelName = "level";
    private static readonly StringName _opacityName = "opacity";
    private static readonly StringName _seedName = "seed";
    private static readonly StringName _gripName = "grip";
    private static readonly StringName _tipName = "tip";

    private readonly MainThreadGateway _gateway;
    private readonly ShaderMaterial _material;
    private Polygon2D[] _pieces = [];

    /// <summary>What the shader has, or null when the next stain must be written in any case.</summary>
    private FightStain? _shown;

    private void Paint(IReadOnlyList<Polygon2D> pieces, FightStain stain)
    {
        _gateway.RequireThread();
        if (!(stain.Level > 0))
        {
            if (_pieces.Length > 0)
            {
                Clear();
            }

            return;
        }

        if (!pieces.SequenceEqual(second: _pieces))
        {
            Clear();
            _pieces = [.. pieces];
            foreach (Polygon2D piece in _pieces)
            {
                piece.Material = _material;
            }
        }

        if (_shown is not { } shown || Math.Abs(value: stain.Level - shown.Level) > LevelStep
                || stain.Colour != shown.Colour)
        {
            _shown = stain;
            _material.SetShaderParameter(param: _levelName, value: (float)stain.Level);
            _material.SetShaderParameter(param: _bloodName, value: new Vector3(x: (float)stain.Colour.Red,
                    y: (float)stain.Colour.Green, z: (float)stain.Colour.Blue));
        }
    }
}
