using System.Collections.Immutable;
using Godot;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Cloth.Drawing;

/// <summary>One hung cloth of the camp: its motion and its picture. Main thread only.</summary>
internal sealed class CampClothHung
{
    internal CampClothHung(Node2D parent, CampClothPiece piece, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        Piece = piece;
        Sheet = new ClothSheet(shape: piece.Shape, settings: piece.Settings);
        Sheet.Lose(cells: Lost());
        _canvas = new ClothCanvas(parent: parent, name: piece.Id, colours: piece.Colours, gateway: gateway);
    }

    internal CampClothPiece Piece { get; private set; }
    internal ClothSheet Sheet { get; }

    /// <summary>
    /// Takes over what changed about the cloth. A new day and a repaired building give a whole one again, as far as the
    /// building is whole.
    /// </summary>
    internal void Follow(CampClothPiece piece, bool renewed)
    {
        bool better = piece.Wear < Piece.Wear;
        bool worse = piece.Wear > Piece.Wear;
        Piece = piece;
        if (renewed || better)
        {
            Sheet.Mend();
        }

        if (renewed || better || worse)
        {
            Sheet.Lose(cells: Lost());
        }
    }

    /// <summary>
    /// Moves the cloth on by some short steps and draws it. The ground is the middle of the camp in pixels of the world
    /// layer.
    /// </summary>
    internal void Show(ClothStep step, int count, Godot.Vector2 ground)
    {
        _gateway.RequireThread();
        for (int index = 0; index < count; index++)
        {
            double time = step.Time + (index * step.Seconds);
            foreach (int pin in Piece.Kind is CampClothKind.Washing ? Piece.Shape.Pins : [])
            {
                Sheet.Pin(point: pin, at: CampClothPlan.OnLine(x: Piece.At.X + Piece.Shape.Points[pin].X,
                        seconds: time) - Piece.At);
            }

            Sheet.Step(step: step with { Time = time });
        }

        _canvas.Node.Position = ground + (new Godot.Vector2(x: Piece.At.X, y: Piece.At.Y)
                * FoundationSpectator.PixelsPerUnit);
        _canvas.Draw(sheet: Sheet);
    }

    internal void Free()
    {
        _gateway.RequireThread();
        _canvas.Node.GetParent()?.RemoveChild(node: _canvas.Node);
        _canvas.Node.QueueFree();
    }

    private readonly MainThreadGateway _gateway;
    private readonly ClothCanvas _canvas;

    private ImmutableArray<int> Lost()
    {
        return ClothWear.Lost(shape: Piece.Shape, share: Piece.Wear, seed: Piece.Id[^1]);
    }
}
