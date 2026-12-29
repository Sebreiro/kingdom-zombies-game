using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Decides the run settings screen without the engine: what stands in its fields, its focus and what each press does.
/// </summary>
internal sealed class SetupModel
{
    internal SetupModel(FoundationCampCopy copy, bool hosted, string profile, RunDocuments documents)
    {
        Hosted = hosted;
        Form = new SetupForm(name: DefaultName(copy: copy, profile: profile), documents: documents);
    }

    /// <summary>Gets whether other players may join the run.</summary>
    internal bool Hosted { get; }

    /// <summary>Gets what the host typed.</summary>
    internal SetupForm Form { get; }

    /// <summary>Gets what has the focus.</summary>
    internal SetupFocus Focus { get; private set; } = SetupFocus.Start;

    /// <summary>Gets whether the run is about to open. Until then nothing takes a press.</summary>
    internal bool Starting => _starting > 0;

    /// <summary>Gets whether Start works.</summary>
    internal bool CanStart => !Starting && Form.Settings is not null && Form.Name.Trim().Length > 0;

    internal ImmutableArray<SetupRow> Rows => [.. SetupForm.Rows.Select(selector: row => new SetupRow
    {
        Setting = row,
        Text = Form.Text(row: row),
    })];

    /// <summary>Uses a key. True means that the player wants to leave the screen.</summary>
    internal bool Press(RunMenuKey key)
    {
        if (Starting)
        {
            return false;
        }

        switch (key)
        {
            case RunMenuKey.Escape:
                return true;
            case RunMenuKey.Accept when Focus is SetupFocus.Start or SetupFocus.Back:
                return Click(target: Focus);
            case RunMenuKey.Forward or RunMenuKey.Accept:
                Tab(step: 1);
                break;
            case RunMenuKey.Backward:
                Tab(step: _circle.Length - 1);
                break;
        }

        return false;
    }

    /// <summary>Presses a button. True means that the player wants to leave the screen.</summary>
    internal bool Click(SetupFocus target)
    {
        if (Starting || !Enabled(target: target))
        {
            return false;
        }

        Focus = target;
        _starting = target is SetupFocus.Start ? 1 : 0;
        return target is SetupFocus.Back;
    }

    /// <summary>Moves the focus to a control when it works now.</summary>
    internal void Look(SetupFocus target)
    {
        Focus = !Starting && Enabled(target: target) ? target : Focus;
    }

    /// <summary>
    /// Counts a frame after a press of Start. It is true once, when one picture with the pressed button was drawn.
    /// </summary>
    internal bool Due()
    {
        if (_starting == 0)
        {
            return false;
        }

        _starting = _starting == 1 ? 2 : 0;
        return _starting == 0;
    }

    /// <summary>Gets the name that a new run has at first.</summary>
    internal static string DefaultName(FoundationCampCopy copy, string profile)
    {
        const int Longest = 40;
        const string Id = "run-settings.name.default";
        int room = Longest - new StringInfo(value: copy.Format(id: Id, arguments:
                [CampCopyArgument.Label(name: "name", value: "")])).LengthInTextElements;
        var name = new StringInfo(value: profile.Trim());
        string part = name.LengthInTextElements <= room ? name.String
                : name.SubstringByTextElements(startingTextElement: 0, lengthInTextElements: room).TrimEnd();
        return copy.Format(id: Id, arguments: [CampCopyArgument.Label(name: "name", value: part)]);
    }

    private static readonly SetupFocus[] _circle =
    [
        .. Enum.GetValues<SetupFocus>().Where(predicate: target => target is not SetupFocus.Reset),
    ];
    private int _starting;

    private bool Enabled(SetupFocus target)
    {
        return target is not SetupFocus.Start || CanStart;
    }

    private void Tab(int step)
    {
        int at = Array.IndexOf(array: _circle, value: Focus);
        do
        {
            at = (at + step) % _circle.Length;
        }
        while (!Enabled(target: _circle[at]));
        Focus = _circle[at];
    }
}
