using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Decides the run settings screen without the engine: what stands in its fields and beside them, its focus and what
/// each press does. With the name of a save it is the locked form of a run that is loaded.
/// </summary>
internal sealed class SetupModel
{
    internal SetupModel(FoundationCampCopy copy, bool hosted, SetupForm form, string? save = null)
    {
        _copy = copy;
        _save = save;
        Hosted = hosted;
        Form = form;
        Focus = First;
    }

    /// <summary>Gets whether other players may join the run.</summary>
    internal bool Hosted { get; }

    /// <summary>Gets what the host typed, or what the save holds.</summary>
    internal SetupForm Form { get; }

    /// <summary>Gets what has the focus.</summary>
    internal SetupFocus Focus { get; private set; }

    /// <summary>Gets whether the values belong to a save, so nothing can be changed.</summary>
    internal bool Locked => _save is not null;

    /// <summary>Gets whether the field with the focus takes letters. The first Escape ends that.</summary>
    internal bool Editing { get; private set; }

    /// <summary>Gets whether the run is about to open. Until then nothing takes a press.</summary>
    internal bool Starting => _starting > 0;

    /// <summary>
    /// Gets whether Start works. With a wrong file it does, because the press reads the files again. A save cannot be
    /// corrected.
    /// </summary>
    internal bool CanStart => !Starting && (Locked ? Form.Files.Error is null
            : Form.Files.Error is not null || Form.Faults.IsEmpty);

    /// <summary>Gets the key of the title.</summary>
    internal string Title => "run-settings.title." + (Locked ? "load-" : "new-") + (Hosted ? "hosted" : "solo");

    internal ImmutableArray<SetupRow> Rows => [.. SetupForm.Rows.Select(selector: Row)];

    /// <summary>
    /// Gets every wrong value from top to bottom. A wrong file stands first and has no row.
    /// </summary>
    internal ImmutableArray<(SetupFocus? field, DefinitionFault fault)> Errors
    {
        get
        {
            ImmutableArray<(SetupFocus? field, DefinitionFault fault)>.Builder errors = ImmutableArray
                    .CreateBuilder<(SetupFocus? field, DefinitionFault fault)>();
            if ((Form.Files.Fault ?? _fault) is { } file)
            {
                errors.Add(item: (null, file));
            }

            if (!Locked)
            {
                errors.AddRange(items: Form.Faults.Select(selector: row => ((SetupFocus?)row.field, row.fault)));
            }

            return errors.ToImmutable();
        }
    }

    /// <summary>
    /// Gets the panel beside the values, the strongest use first: a wrong file or a failed start, the first wrong
    /// value, and help for the field that had the focus last.
    /// </summary>
    internal SetupSide Side
    {
        get
        {
            if (Form.Files.Error is not null)
            {
                return Form.Files.Fault is { } file ? FaultText.Side(fault: file, copy: _copy,
                        title: Locked ? "config.error.saved-title" : FaultText.FileTitle)
                        : Failure(id: "run-settings.error.start");
            }

            if (_fault is not null)
            {
                return FaultText.Side(fault: _fault, copy: _copy, title: FaultText.FileTitle);
            }

            if (_failure is not null)
            {
                return Failure(id: _failure);
            }

            if (_save is not null)
            {
                return new SetupSide
                {
                    Title = "run-settings.locked.title",
                    Sentences = [_copy.Text(id: "run-settings.locked.note"), _copy.Format(
                            id: "run-settings.locked.save", arguments:
                                    [CampCopyArgument.Label(name: "save", value: _save)])],
                };
            }

            return Form.Faults is [var wrong, ..] ? FaultText.Side(fault: wrong.fault, copy: _copy,
                    title: "config.error.input-title") : SetupSide.Help(field: _helped, form: Form, copy: _copy);
        }
    }

    /// <summary>Uses a key. True means that the player wants to leave the screen.</summary>
    internal bool Press(RunMenuKey key)
    {
        if (Starting)
        {
            return false;
        }

        switch (key)
        {
            case RunMenuKey.Escape when Editing:
                Editing = false;
                break;
            case RunMenuKey.Escape:
                return true;
            case RunMenuKey.Accept when Focus is SetupFocus.Start or SetupFocus.Reset or SetupFocus.Back:
                return Click(target: Focus);
            case RunMenuKey.Forward or RunMenuKey.Accept:
                Tab(step: 1);
                break;
            case RunMenuKey.Backward:
                Tab(step: _circle.Length - 1);
                break;
            case RunMenuKey.Previous or RunMenuKey.Next when RowOf(field: Focus) is { } row:
                Step(row: row, up: key is RunMenuKey.Previous);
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

        Look(target: target);
        switch (target)
        {
            case SetupFocus.Start:
                (_failure, _fault) = (null, null);
                _starting = 1;
                break;
            case SetupFocus.Reset:
                Form.Reset();
                Changed();
                break;
        }

        return target is SetupFocus.Back;
    }

    /// <summary>Moves the focus to a control when it works now. A field takes letters at once.</summary>
    internal void Look(SetupFocus target)
    {
        if (Starting || !Enabled(target: target))
        {
            return;
        }

        Focus = target;
        Editing = target is SetupFocus.Name || RowOf(field: target) is not null;
        _helped = Editing ? target : _helped;
    }

    internal void Rename(string text)
    {
        if (!Starting && !Locked)
        {
            Form.Rename(text: text);
            Changed();
        }
    }

    /// <summary>Takes the content of a field.</summary>
    internal void Type(RunSetting row, string text)
    {
        if (!Starting && !Locked)
        {
            Form.Type(row: row, text: text);
            Changed();
        }
    }

    /// <summary>Moves a value by one step. False means that it is at its end or cannot be changed.</summary>
    internal bool Step(RunSetting row, bool up)
    {
        if (Starting || Locked || Form.Next(row: row, up: up) is not { } next)
        {
            return false;
        }

        Look(target: Field(row: row));
        Type(row: row, text: next.ToString(format: "0.####", provider: CultureInfo.InvariantCulture));
        return true;
    }

    /// <summary>
    /// Counts a frame after a press of Start. It is true once, when one picture with the pressed button was drawn. The
    /// screen stays as it is until the run opens or <see cref="Stop"/> ends the start.
    /// </summary>
    internal bool Due()
    {
        _starting += _starting is 1 or 2 or 3 ? 1 : 0;
        return _starting == 3;
    }

    /// <summary>
    /// Ends a start that did not work. The values stay, and Start has the focus while it works.
    /// <paramref name="failure"/> is the key of a sentence, or null when a wrong value says it all.
    /// <paramref name="fault"/> is a wrong value of a file that the form does not hold. It shows instead of the text.
    /// </summary>
    internal void Stop(string? failure, DefinitionFault? fault = null)
    {
        _starting = 0;
        _failure = failure;
        _fault = fault;
        Editing = false;
        Focus = First;
    }

    /// <summary>Gets the field of a row.</summary>
    internal static SetupFocus Field(RunSetting row)
    {
        return Enum.Parse<SetupFocus>(value: row.ToString());
    }

    /// <summary>Makes the fault of a field that holds no number.</summary>
    internal static DefinitionFault NoNumber(RunSetting row, string text)
    {
        bool wave = row is RunSetting.NightWaves or RunSetting.RetaliationWaves;
        return new DefinitionFault(file: wave ? "zombie-progression.json" : "time.json", field: row.ToString(),
                value: text, reason: text.Length == 0 ? DefinitionReason.Empty : DefinitionReason.Number);
    }

    /// <summary>
    /// Gets what is wrong with a name, or null. Its characters are counted as a player sees them. The network and a
    /// save take no more than <see cref="LongestWire"/> units.
    /// </summary>
    internal static DefinitionFault? WrongName(string name)
    {
        string trimmed = name.Trim();
        DefinitionReason? reason = trimmed.Length == 0 ? DefinitionReason.NameEmpty
                : trimmed.Length > LongestWire || SetupForm.Length(text: trimmed) > SetupForm.LongestName
                        ? DefinitionReason.NameLong : null;
        return reason is { } known ? new DefinitionFault(file: "", field: FaultText.NameField, value: trimmed,
                reason: known) : null;
    }

    private const int LongestWire = 256;
    private static readonly SetupFocus[] _circle = Enum.GetValues<SetupFocus>();
    private readonly FoundationCampCopy _copy;
    private readonly string? _save;

    /// <summary>The field whose help shows.</summary>
    private SetupFocus _helped = SetupFocus.Name;

    /// <summary>The key of the sentence about a start that failed. It goes with the next change.</summary>
    private string? _failure;

    /// <summary>The wrong value that ended the start, in a file that the form does not hold.</summary>
    private DefinitionFault? _fault;
    private int _starting;

    private SetupFocus First => Enabled(target: SetupFocus.Start) ? SetupFocus.Start : SetupFocus.Back;

    private static RunSetting? RowOf(SetupFocus field)
    {
        return Enum.TryParse(value: field.ToString(), result: out RunSetting row) ? row : null;
    }

    private SetupSide Failure(string id)
    {
        return new SetupSide { Title = FaultText.FileTitle, Error = true, Sentences = [_copy.Text(id: id)] };
    }

    private SetupRow Row(RunSetting row)
    {
        string text = Form.Text(row: row);
        if (Locked)
        {
            return new SetupRow { Setting = row, Text = text };
        }

        HostRange? range = Form.Files.Ranges?.Of(setting: row);
        return new SetupRow
        {
            Setting = row,
            Text = text,
            Range = range is null ? "" : _copy.Format(id: "run-settings.range", arguments:
            [
                CampCopyArgument.Number(name: "minimum", value: decimal.ToDouble(d: range.Minimum)),
                CampCopyArgument.Number(name: "maximum", value: decimal.ToDouble(d: range.Maximum)),
            ]),
            Changed = Form.Changed(row: row) is { } own ? _copy.Format(id: "run-settings.changed", arguments:
                    [CampCopyArgument.Label(name: "value", value: own)]) : "",
            Wrong = Form.Faults.Any(predicate: fault => fault.field == Field(row: row)),
            Lower = !Starting && Form.Next(row: row, up: false) is not null,
            Raise = !Starting && Form.Next(row: row, up: true) is not null,
            Enabled = !Starting && Form.Enabled(row: row),
        };
    }

    private bool Enabled(SetupFocus target)
    {
        return target switch
        {
            SetupFocus.Start => CanStart,
            SetupFocus.Back => true,
            SetupFocus.Reset => !Locked && Form.Touched,
            SetupFocus.Name => !Locked,
            _ => !Locked && RowOf(field: target) is { } row && Form.Enabled(row: row),
        };
    }

    private void Tab(int step)
    {
        int at = Array.IndexOf(array: _circle, value: Focus);
        do
        {
            at = (at + step) % _circle.Length;
        }
        while (!Enabled(target: _circle[at]));
        Look(target: _circle[at]);
    }

    /// <summary>Follows a change of the values. A button that no longer works loses the focus.</summary>
    private void Changed()
    {
        (_failure, _fault) = (null, null);
        Focus = Enabled(target: Focus) ? Focus : First;
    }
}
