using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Automation;

/// <summary>Judges whether the text of a drawn control is whole.</summary>
internal static class DrawTexts
{
    /// <summary>
    /// Gets whether a text needs more room than its control has. A text that wraps needs height, and every other one
    /// needs width. A button that wraps is never cut: the engine makes it as high as its text, and the record of what
    /// lies over what finds a button that grew over another one.
    /// </summary>
    internal static bool Cut(Control control, string text, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        Vector2 size = control.GetGlobalRect().Size;
        float measured = control.GetThemeFont(name: "font").GetMultilineStringSize(
                text: control is Label { Uppercase: true } ? text.ToUpperInvariant() : text,
                fontSize: control.GetThemeFontSize(name: "font_size")).X;
        float room = control.Size.X - (control is Label or Button
                ? control.GetThemeStylebox(name: "normal").GetMinimumSize().X : 0);
        return text.Length > 0 && (size.X <= 0 || size.Y <= 0 || control switch
        {
            Label shown => shown.GetLineCount() > shown.GetVisibleLineCount()
                    || (shown.AutowrapMode == TextServer.AutowrapMode.Off && measured > room + Slack),
            Button { AutowrapMode: TextServer.AutowrapMode.Off } => measured > room + Slack,
            _ => false,
        });
    }

    /// <summary>Gets whether a text that is too long ends with an ellipsis.</summary>
    internal static bool Ellipsis(Control control, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        TextServer.OverrunBehavior overrun = control switch
        {
            Label label => label.TextOverrunBehavior,
            Button button => button.TextOverrunBehavior,
            _ => TextServer.OverrunBehavior.NoTrimming,
        };
        return overrun is not TextServer.OverrunBehavior.NoTrimming;
    }

    private const float Slack = 0.5f;
}
