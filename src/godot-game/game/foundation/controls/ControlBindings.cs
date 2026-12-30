using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Controls;

/// <summary>
/// The buttons of every action. Two actions that listen in the same place never share a button, so a press always means
/// one thing; the world and the panels can use the same button.
/// </summary>
internal sealed record ControlBindings
{
    public bool Equals(ControlBindings? other)
    {
        return other is not null && _bindings.SequenceEqual(second: other._bindings);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (ControlBinding binding in _bindings)
        {
            hash.Add(value: binding);
        }

        return hash.ToHashCode();
    }

    internal static ImmutableArray<ControlAction> Actions { get; } = [.. Enum.GetValues<ControlAction>()];

    /// <summary>Gets the shipped buttons (specification section 13.2).</summary>
    internal static ControlBindings Defaults { get; } = new(bindings: [.. Actions.Select(selector: Default)]);

    /// <summary>Gets the actions without any button, in their order.</summary>
    internal ImmutableArray<ControlAction> Unset => [.. Actions.Where(predicate: action => !Of(action: action).Set)];

    internal static ControlContext ContextOf(ControlAction action)
    {
        return action switch
        {
            ControlAction.Interact or ControlAction.Inventory or ControlAction.Map => ControlContext.Both,
            ControlAction.Rotate or ControlAction.QuickMove or ControlAction.Split => ControlContext.Panel,
            _ => ControlContext.World,
        };
    }

    /// <summary>Gets whether two different actions listen in the same place and so cannot share a button.</summary>
    internal static bool Conflict(ControlAction one, ControlAction other)
    {
        ControlContext first = ContextOf(action: one);
        ControlContext second = ContextOf(action: other);
        return one != other && (first == second || first is ControlContext.Both || second is ControlContext.Both);
    }

    /// <summary>
    /// Gets whether the action can have the button. Moving and splitting are held during a click or a drag, so the left
    /// or the right mouse button would turn every plain click into them; and the left one is already down while the
    /// player rotates an item.
    /// </summary>
    internal static bool Allowed(ControlAction action, int code)
    {
        return ControlButton.Assignable(code: code) && action switch
        {
            ControlAction.QuickMove or ControlAction.Split => code is not (ControlButton.LeftMouse
                    or ControlButton.RightMouse),
            ControlAction.Rotate => code is not ControlButton.LeftMouse,
            _ => true,
        };
    }

    /// <summary>
    /// Builds valid bindings from the ones a file holds. Buttons that an action cannot have are dropped, and one
    /// earlier in the order keeps a button that a later one names too. An action without a stored binding gets its
    /// defaults that are still free.
    /// </summary>
    internal static ControlBindings Repair(IReadOnlyDictionary<ControlAction, ControlBinding> stored)
    {
        var repaired = new ControlBindings(bindings: [.. Actions.Select(selector: _ => new ControlBinding())]);
        foreach (ControlAction action in Actions.OrderByDescending(keySelector: stored.ContainsKey))
        {
            ControlBinding wanted = stored.TryGetValue(key: action, value: out ControlBinding? found) ? found
                    : Default(action: action);
            foreach (ControlField field in Enum.GetValues<ControlField>())
            {
                if (wanted.At(field: field) is { } code && repaired.Free(action: action, code: code))
                {
                    repaired = repaired.With(action: action, binding: repaired.Of(action: action).With(field: field,
                            code: code));
                }
            }
        }

        return repaired;
    }

    internal ControlBinding Of(ControlAction action)
    {
        return _bindings[(int)action];
    }

    /// <summary>Gets the action a button has in the world, or null.</summary>
    internal ControlAction? InWorld(int code)
    {
        foreach (ControlAction action in Actions)
        {
            if (ContextOf(action: action) is not ControlContext.Panel && Of(action: action).Has(code: code))
            {
                return action;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets the first key that closes an open window with the action, or null. A mouse button does nothing there, and a
    /// key that works inside menus belongs to the window; only the map closes with every key it has.
    /// </summary>
    internal int? Closing(ControlAction action)
    {
        ControlBinding binding = Of(action: action);
        return new[] { binding.Primary, binding.Secondary }.FirstOrDefault(predicate: code => code > 0
                && (action is ControlAction.Map || !ControlButton.MenuKeys.Contains(item: code.Value)));
    }

    /// <summary>
    /// Gives a field a button and takes that button from the other field of the action and from every action that
    /// conflicts with it. It also returns the actions that lost the button. A button that the action cannot have
    /// changes nothing.
    /// </summary>
    internal (ControlBindings bindings, ImmutableArray<ControlAction> lost) Assign(ControlAction action,
            ControlField field, int code)
    {
        if (!Allowed(action: action, code: code))
        {
            return (this, []);
        }

        ImmutableArray<ControlAction> lost = [.. Actions.Where(predicate: other => Conflict(one: action, other: other)
                && Of(action: other).Has(code: code))];
        ControlBindings changed = With(action: action, binding: Of(action: action).Without(code: code).With(
                field: field, code: code));
        foreach (ControlAction other in lost)
        {
            changed = changed.With(action: other, binding: Of(action: other).Without(code: code));
        }

        return (changed, lost);
    }

    internal ControlBindings Clear(ControlAction action, ControlField field)
    {
        return With(action: action, binding: Of(action: action).With(field: field, code: null));
    }

    private readonly ImmutableArray<ControlBinding> _bindings;

    private ControlBindings(ImmutableArray<ControlBinding> bindings)
    {
        _bindings = bindings;
    }

    private static ControlBinding Default(ControlAction action)
    {
        return action switch
        {
            ControlAction.MoveLeft => new ControlBinding(primary: 'A', secondary: ControlButton.LeftArrow),
            ControlAction.MoveRight => new ControlBinding(primary: 'D', secondary: ControlButton.RightArrow),
            ControlAction.Sprint or ControlAction.Split => new ControlBinding(primary: ControlButton.Shift),
            ControlAction.Jump => new ControlBinding(primary: ' '),
            ControlAction.RightHand => new ControlBinding(primary: ControlButton.LeftMouse),
            ControlAction.LeftHand => new ControlBinding(primary: ControlButton.RightMouse),
            ControlAction.HeavyBlow or ControlAction.QuickMove => new ControlBinding(primary: ControlButton.Ctrl),
            ControlAction.Shove => new ControlBinding(primary: 'F'),
            ControlAction.CancelShot => new ControlBinding(primary: 'Q'),
            ControlAction.Interact => new ControlBinding(primary: 'E'),
            ControlAction.Inventory => new ControlBinding(primary: 'I'),
            ControlAction.Rotate => new ControlBinding(primary: 'R'),
            ControlAction.Food1 => new ControlBinding(primary: '1'),
            ControlAction.Food2 => new ControlBinding(primary: '2'),
            ControlAction.Food3 => new ControlBinding(primary: '3'),
            ControlAction.Food4 => new ControlBinding(primary: '4'),
            ControlAction.Map => new ControlBinding(primary: 'M'),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(action)),
        };
    }

    private bool Free(ControlAction action, int code)
    {
        return Allowed(action: action, code: code) && !Actions.Any(predicate: other => (other == action
                || Conflict(one: action, other: other)) && Of(action: other).Has(code: code));
    }

    private ControlBindings With(ControlAction action, ControlBinding binding)
    {
        return new ControlBindings(bindings: _bindings.SetItem(index: (int)action, item: binding));
    }
}
