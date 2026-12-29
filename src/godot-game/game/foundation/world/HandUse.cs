namespace KingdomZombies.Foundation.World;

/// <summary>
/// What the button of a hand does with the thing that the hand holds. <see cref="FoundationHandInput"/> asks for it
/// at every press and while the button is held, so a new kind of use needs one more value here and its own answers to
/// a press, a hold and a release there.
/// </summary>
internal enum HandUse
{
    /// <summary>
    /// A press strikes and a held button strikes again: a free hand, a melee weapon and every thing that the host
    /// may still refuse.
    /// </summary>
    Strike,

    /// <summary>A press draws, a held button moves the aim and a release shoots: a bow that can shoot now.</summary>
    Draw,

    /// <summary>
    /// A press asks the host once, and its answer names the reason: arrows without a bow, a bow that cannot shoot,
    /// or no survivor.
    /// </summary>
    Ask,

    /// <summary>
    /// A press raises the shield, the held button keeps it up and a release lowers it: a shield. A broken one is
    /// asked for once, and the host answers that it is broken.
    /// </summary>
    Guard,

    /// <summary>
    /// A press does nothing and shows nothing: the arrows beside a bow in the other hand. They are a part of the
    /// bow, and their button only lets a drawn string down.
    /// </summary>
    Rest,
}
