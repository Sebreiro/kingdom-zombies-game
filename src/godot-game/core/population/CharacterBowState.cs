using System;

namespace KingdomZombies.Core.Population;

/// <summary>
/// Holds the bow layer of a <see cref="CharacterPresentation"/>: the aim, the visible arrow stacks, their usability
/// and stack identity, the spent visual arrows and the released, committed, intrinsic and hold-unloaded flags; it
/// derives from the current hand selection whether an arrow is nocked, which hand holds the bow and the bow stage.
/// </summary>
internal sealed class CharacterBowState
{
    /// <summary>The aim of the bow in radians.</summary>
    internal double Aim => _aim;

    /// <summary>The visible arrows of the left hand's stack.</summary>
    internal int LeftArrows => _leftArrows;

    /// <summary>The visible arrows of the right hand's stack.</summary>
    internal int RightArrows => _rightArrows;

    /// <summary>The visual arrows released since the stacks were reconciled.</summary>
    internal int Spent => _spent;

    /// <summary>Whether the left hand's arrows are usable.</summary>
    internal bool LeftUsable => _leftUsable;

    /// <summary>Whether the right hand's arrows are usable.</summary>
    internal bool RightUsable => _rightUsable;

    /// <summary>Whether the current shot is released.</summary>
    internal bool Released => _released;

    /// <summary>Whether the current shot was accepted by the run authority.</summary>
    internal bool CommittedBow => _committedBow;

    /// <summary>Whether the bow shoots intrinsic ammunition without an inventory stack.</summary>
    internal bool IntrinsicAmmunition => _intrinsicAmmunition;

    /// <summary>Whether an unloaded bow is held at aim.</summary>
    internal bool HoldUnloaded => _holdUnloaded;

    /// <summary>The identity of the reconciled arrow stack.</summary>
    internal string StackIdentity => _stack;

    internal static string BowHand(string left, string right)
    {
        return left is "IT-07" ? "left" : right is "IT-07" ? "right" : "none";
    }

    internal bool BowReady(string action, string left, string right)
    {
        return action is "bow" && (_intrinsicAmmunition || left is "IT-07" && _leftUsable && right is "IT-02"
                && _rightArrows > _spent || right is "IT-07" && _rightUsable && left is "IT-02"
                        && _leftArrows > _spent);
    }

    internal string BowStage(string action, string left, string right, double actionTime,
            CharacterDefinitionCheck definitions)
    {
        if (action is not "bow")
        {
            return "inactive";
        }

        if (!BowReady(action: action, left: left, right: right) && !_released)
        {
            return _holdUnloaded ? "aim" : "inactive";
        }

        double fraction = actionTime / definitions.Intervals["IT-07"];
        return _released ? "recovery" : fraction < definitions.Bow.GetProperty(
                propertyName: "prepareFraction").GetDouble() ? "prepare" : "aim";
    }

    /// <summary>Whether the stacks, their usability, the stack identity or the ammunition mode would change.</summary>
    internal bool Differs(int leftArrows, int rightArrows, bool leftUsable, bool rightUsable, string stackIdentity,
            bool intrinsicAmmunition)
    {
        return _leftArrows != leftArrows || _rightArrows != rightArrows || _leftUsable != leftUsable
                || _rightUsable != rightUsable || !StringComparer.Ordinal.Equals(x: _stack, y: stackIdentity)
                || _intrinsicAmmunition != intrinsicAmmunition;
    }

    /// <summary>Restarts the shot after the stacks changed: no spent arrow, no release and no committed shot.</summary>
    internal void RestartShot()
    {
        _spent = 0;
        _released = false;
        _committedBow = false;
    }

    /// <summary>Takes the reconciled aim, stacks, usability, stack identity, ammunition mode and hold.</summary>
    internal void Reconcile(double aimRadians, int leftArrows, int rightArrows, bool leftUsable, bool rightUsable,
            string stackIdentity, bool intrinsicAmmunition, bool holdUnloaded)
    {
        _aim = aimRadians;
        _leftArrows = leftArrows;
        _rightArrows = rightArrows;
        _leftUsable = leftUsable;
        _rightUsable = rightUsable;
        _stack = stackIdentity;
        _intrinsicAmmunition = intrinsicAmmunition;
        _holdUnloaded = holdUnloaded;
    }

    /// <summary>Clears the shot, ammunition mode and hold when the presentation selection is replaced.</summary>
    internal void ResetSelection()
    {
        _spent = 0;
        _released = false;
        _committedBow = false;
        _intrinsicAmmunition = false;
        _holdUnloaded = false;
    }

    /// <summary>Releases one visual arrow.</summary>
    internal void Release()
    {
        _released = true;
        _spent = checked(_spent + 1);
    }

    /// <summary>Clears the release when the action track starts its next cycle.</summary>
    internal void NextCycle()
    {
        _released = false;
    }

    /// <summary>Marks the shot as released and accepted by the run authority.</summary>
    internal void CommitRelease()
    {
        _released = true;
        _committedBow = true;
    }

    private double _aim;
    private int _leftArrows;
    private int _rightArrows;
    private int _spent;
    private bool _leftUsable = true;
    private bool _rightUsable = true;
    private bool _released;
    private bool _committedBow;
    private bool _intrinsicAmmunition;
    private bool _holdUnloaded;
    private string _stack = "initial";
}
