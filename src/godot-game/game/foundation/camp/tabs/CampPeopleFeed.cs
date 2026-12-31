using System;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Holds everything that the People tab and the Main building tab take from outside, so that they know no window. The
/// camp window gives its own values and its one way to submit; the inspection hub gives a camp made by hand and
/// a scripted answer. Every value is read at the moment of its use, never kept.
/// </summary>
internal sealed class CampPeopleFeed
{
    /// <summary>Joins the sources of the tab.</summary>
    /// <param name="readback">Gives the camp and the world of now, or null while there is none.</param>
    /// <param name="epoch">Gives the control epoch whose camp scope counts.</param>
    /// <param name="now">Gives the time of the window in milliseconds.</param>
    /// <param name="survivor">Gives the ID of the survivor of the acting player, or null without one.</param>
    /// <param name="confirm">Plays the sound of a choice.</param>
    /// <param name="submit">Sends the terms of one press; null terms send nothing.</param>
    /// <param name="inText">Puts the buttons in use into a text that names a key. Without it the text stays.</param>
    internal CampPeopleFeed(Func<FoundationRunReadback?> readback, Func<long> epoch, Func<long> now,
            Func<string?> survivor, Action confirm, Action<CampWindowTerms?> submit,
            Func<string, string>? inText = null)
    {
        _readback = readback;
        _epoch = epoch;
        _now = now;
        _survivor = survivor;
        _confirm = confirm;
        _submit = submit;
        _inText = inText;
    }

    internal FoundationRunReadback? Readback => _readback();
    internal long Epoch => _epoch();
    internal long Now => _now();
    internal string? Survivor => _survivor();

    internal void Confirm()
    {
        _confirm();
    }

    /// <summary>Names the buttons in use in a text that names a key.</summary>
    internal string InText(string text)
    {
        return _inText?.Invoke(arg: text) ?? text;
    }

    internal void Submit(CampWindowTerms? terms)
    {
        _submit(obj: terms);
    }

    private readonly Func<FoundationRunReadback?> _readback;
    private readonly Func<long> _epoch;
    private readonly Func<long> _now;
    private readonly Func<string?> _survivor;
    private readonly Action _confirm;
    private readonly Action<CampWindowTerms?> _submit;
    private readonly Func<string, string>? _inText;
}
