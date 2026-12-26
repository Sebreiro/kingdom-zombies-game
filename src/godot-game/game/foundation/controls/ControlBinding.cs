namespace KingdomZombies.Foundation.Controls;

/// <summary>The buttons of one action, as <see cref="ControlButton"/> codes. An empty field is null.</summary>
internal sealed record ControlBinding
{
    internal ControlBinding(int? primary = null, int? secondary = null)
    {
        Primary = primary;
        Secondary = secondary;
    }

    internal int? Primary { get; }

    internal int? Secondary { get; }

    /// <summary>Gets whether the action has any button.</summary>
    internal bool Set => First.HasValue;

    /// <summary>Gets the button that a text names, or null when the action has none.</summary>
    internal int? First => Primary ?? Secondary;

    internal int? At(ControlField field)
    {
        return field is ControlField.Primary ? Primary : Secondary;
    }

    internal bool Has(int code)
    {
        return Primary == code || Secondary == code;
    }

    /// <summary>
    /// Gets whether the modifier flags of a click count as this action. Only the modifier keys have such a flag; any
    /// other button counts while it is held.
    /// </summary>
    internal bool Flagged(bool ctrl, bool shift, bool alt, bool meta)
    {
        return (ctrl && Has(code: ControlButton.Ctrl)) || (shift && Has(code: ControlButton.Shift))
                || (alt && Has(code: ControlButton.Alt)) || (meta && Has(code: ControlButton.Meta));
    }

    internal ControlBinding With(ControlField field, int? code)
    {
        return field is ControlField.Primary ? new ControlBinding(primary: code, secondary: Secondary)
                : new ControlBinding(primary: Primary, secondary: code);
    }

    internal ControlBinding Without(int code)
    {
        return new ControlBinding(primary: Primary == code ? null : Primary,
                secondary: Secondary == code ? null : Secondary);
    }
}
