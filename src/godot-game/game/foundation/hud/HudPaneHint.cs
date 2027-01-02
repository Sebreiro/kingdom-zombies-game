using Godot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// Gives the hint of the scene its place. Its box grows with the text down to the action row. A text that is even
/// longer ends there with an ellipsis; ours never gets near it.
/// </summary>
internal static class HudPaneHint
{
    internal static void Put(Label hint, Rect2 at, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        float floor = hint.GetViewportRect().Size.Y - ViewPlaces.ActionsTop - Clearance;
        int line = hint.GetLineHeight();
        int gap = hint.GetThemeConstant(name: "line_spacing");
        float frame = hint.GetThemeStylebox(name: "normal").GetMinimumSize().Y;
        int most = ViewPlaces.HintLines(room: floor - at.Position.Y - frame, line: line, gap: gap);
        bool cut = hint.GetLineCount() > most;
        hint.MaxLinesVisible = cut ? most : -1;
        hint.TextOverrunBehavior = cut ? TextServer.OverrunBehavior.TrimEllipsis
                : TextServer.OverrunBehavior.NoTrimming;
        hint.Position = at.Position;
        hint.Size = new Vector2(x: at.Size.X, y: cut ? frame + (most * (line + gap)) - gap : at.Size.Y);
    }

    /// <summary>The room between the hint and the action row.</summary>
    private const int Clearance = 8;
}
