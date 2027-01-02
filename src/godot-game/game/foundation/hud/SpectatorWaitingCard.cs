using System;
using System.Collections.Immutable;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// The part of the spectator card for a player who never had a survivor. It stands in the place of Respawn and says
/// that the next free survivor comes by itself, so there is nothing to press.
/// </summary>
internal sealed class SpectatorWaitingCard
{
    internal SpectatorWaitingCard(FoundationCampCopy copy, MainThreadGateway gateway)
    {
        _copy = copy;
        _gateway = gateway;
    }

    /// <summary>
    /// Puts the two texts into the card. They stay hidden until <see cref="Show"/>.
    /// </summary>
    /// <param name="card">The card with its final width.</param>
    /// <param name="replaced">The parts that hide while the texts show.</param>
    /// <param name="below">The parts that move down when the texts need more lines.</param>
    internal void Attach(Panel card, ImmutableArray<Control> replaced, ImmutableArray<Control> below)
    {
        _gateway.RequireThread();
        _card = card;
        _replaced = replaced;
        _below = below;
        _state = Line(card: card, name: "Waiting", text: "spectator.waiting");
        _note = Line(card: card, name: "WaitingNote", text: "spectator.waiting-note");
    }

    /// <summary>
    /// Shows the texts in place of Respawn, or Respawn again. Longer texts take more lines: then everything below them
    /// moves down and the card grows. The answer is whether the card has changed.
    /// </summary>
    internal bool Show(bool waiting)
    {
        _gateway.RequireThread();
        if (waiting == _shown || _card is null || _state is null || _note is null)
        {
            return false;
        }

        _shown = waiting;
        float used = Fit(line: _state, top: Top);
        used += Fit(line: _note, top: Top + used);
        var extra = new Vector2(x: 0, y: Math.Max(val1: 0, val2: used - Height) * (waiting ? 1 : -1));
        foreach (Control part in _below)
        {
            part.Position += extra;
        }

        _card.Size += extra;
        _state.Visible = waiting;
        _note.Visible = waiting;
        foreach (Control part in _replaced)
        {
            part.Visible = !waiting;
        }

        return true;
    }

    /// <summary>The place of Respawn in the card, with room for two texts of one line each.</summary>
    private const float Left = 14;
    private const float Top = 54;
    private const float Height = 46;

    /// <summary>The space at the right edge of the card.</summary>
    private const float Right = 16;
    private readonly FoundationCampCopy _copy;
    private readonly MainThreadGateway _gateway;
    private Panel? _card;
    private Label? _state;
    private Label? _note;
    private ImmutableArray<Control> _replaced = [];
    private ImmutableArray<Control> _below = [];
    private bool _shown;

    private Label Line(Panel card, string name, string text)
    {
        _gateway.RequireThread();
        var line = new Label
        {
            Name = name,
            Text = _copy.Text(id: text),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            VerticalAlignment = VerticalAlignment.Center,
            Position = new Vector2(x: Left, y: Top),
            Size = new Vector2(x: card.Size.X - Left - Right, y: Height / 2),
            Visible = false,
        };
        line.AddThemeFontSizeOverride(name: "font_size", fontSize: 16);
        card.AddChild(node: line);
        return line;
    }

    /// <summary>Lays a text at this height, as high as its lines need, and gives the height.</summary>
    private float Fit(Label line, float top)
    {
        _gateway.RequireThread();
        float height = Math.Max(val1: Height / 2, val2: line.GetMinimumSize().Y);
        line.Position = new Vector2(x: Left, y: top);
        line.Size = new Vector2(x: line.Size.X, y: height);
        return height;
    }
}
