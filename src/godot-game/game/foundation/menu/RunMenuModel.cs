using System;
using System.Collections.Immutable;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Setup;
using KingdomZombies.Foundation.Sound;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Decides the in-run menu without the engine: the open page, the focused entry, what each key and each click does,
/// and when the volumes are saved. Saving the run changes neither the page nor the focus. Leaving and quitting always
/// need a second, separate confirmation whose first focus is the harmless entry. Then a run of this player is saved
/// first, and the page for that follows the way out. In the start menu the first page has only the ways to the sound,
/// the picture and the controls.
/// </summary>
internal sealed class RunMenuModel
{
    /// <summary>Makes the menu. Without the settings of the picture their switches change nothing.</summary>
    internal RunMenuModel(SoundSettings sound, ControlSettings? controls = null, PictureSettings? picture = null)
    {
        _sound = sound;
        Picture = picture ?? new PictureSettings(defaults: new PictureSwitches(blood: true, shock: true),
                apply: _ => { });
        Controls = new ControlsPageModel(settings: controls ?? new ControlSettings());
    }

    internal bool Open => Page is not null;

    /// <summary>Gets the fields of the controls page and the focus among them.</summary>
    internal ControlsPageModel Controls { get; }

    /// <summary>Gets the switches of the picture page.</summary>
    internal PictureSettings Picture { get; }

    /// <summary>Gets the shown page, or null while the menu is closed.</summary>
    internal RunMenuPage? Page { get; private set; }

    internal RunMenuEntry Focused => Page is RunMenuPage.Controls ? Controls.Spot.Entry : _focused;

    /// <summary>Gets the entries of the shown page in their order, or none while the menu is closed.</summary>
    internal ImmutableArray<RunMenuEntry> Entries => Page switch
    {
        null => [],
        RunMenuPage.Main when !_saves => EntriesOf(page: RunMenuPage.Main).Remove(item: RunMenuEntry.Save),
        { } page => EntriesOf(page: page),
    };

    /// <summary>Gets the highest number of a save whose result this visit does not show.</summary>
    internal long Seen { get; private set; }

    /// <summary>Gets every entry that a page can have.</summary>
    internal static ImmutableArray<RunMenuEntry> EntriesOf(RunMenuPage page)
    {
        return page switch
        {
            RunMenuPage.Main => [RunMenuEntry.Resume, RunMenuEntry.Save, RunMenuEntry.Sound, RunMenuEntry.Picture,
                RunMenuEntry.Controls, RunMenuEntry.Leave, RunMenuEntry.Quit],
            RunMenuPage.Settings => [RunMenuEntry.Sound, RunMenuEntry.Picture, RunMenuEntry.Controls,
                RunMenuEntry.Back],
            RunMenuPage.Sound => [RunMenuEntry.Master, RunMenuEntry.Effects, RunMenuEntry.Ambience,
                RunMenuEntry.Music, RunMenuEntry.Mute, RunMenuEntry.Reset, RunMenuEntry.Back],
            RunMenuPage.Picture => [RunMenuEntry.Blood, RunMenuEntry.Shock, RunMenuEntry.Back],
            RunMenuPage.Controls => [RunMenuEntry.Binding, RunMenuEntry.Reset, RunMenuEntry.Back],
            RunMenuPage.Leave or RunMenuPage.Quit => [RunMenuEntry.Stay, RunMenuEntry.Confirm],
            RunMenuPage.Saving => [],
            RunMenuPage.ExitFailed => [RunMenuEntry.Retry, RunMenuEntry.ReturnToPlay, RunMenuEntry.LeaveUnsaved],
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(page)),
        };
    }

    /// <summary>
    /// Gets the height of the scroll area of a page. The card with everything beside the rows is at most 640 px high,
    /// but three buttons always stay in view.
    /// </summary>
    internal static double ScrollHeight(double rows, double beside, double tallest = TallestCard)
    {
        return Math.Min(val1: rows, val2: Math.Max(val1: LeastScroll, val2: Math.Min(val1: TallestCard, val2: tallest)
                - beside));
    }

    /// <summary>Gets the volume bus of a slider entry, or null for every other entry.</summary>
    internal static SoundBus? BusOf(RunMenuEntry entry)
    {
        return entry switch
        {
            RunMenuEntry.Master => SoundBus.Master,
            RunMenuEntry.Effects => SoundBus.Effects,
            RunMenuEntry.Ambience => SoundBus.Ambience,
            RunMenuEntry.Music => SoundBus.Music,
            _ => null,
        };
    }

    /// <summary>
    /// Opens the menu on its first page with Resume focused. Only a player who can save the run gets the entry for it.
    /// The results of saves up to the number <paramref name="seen"/> belong to an earlier visit.
    /// </summary>
    internal void Show(bool saves, long seen)
    {
        _first = RunMenuPage.Main;
        _saves = saves;
        Seen = seen;
        _refusedAt = null;
        Go(page: RunMenuPage.Main, focus: RunMenuEntry.Resume);
    }

    /// <summary>Opens the settings page from the start menu. Leaving it closes the menu.</summary>
    internal void ShowSettings()
    {
        _first = RunMenuPage.Settings;
        Go(page: RunMenuPage.Settings, focus: RunMenuEntry.Sound);
    }

    /// <summary>
    /// Opens only the leave question, from the victory card; staying closes the menu. <paramref name="saves"/> tells
    /// whether the run belongs to this player and is saved before the end.
    /// </summary>
    internal void ShowLeave(bool saves)
    {
        _first = RunMenuPage.Leave;
        _saves = saves;
        Go(page: RunMenuPage.Leave, focus: RunMenuEntry.Stay);
    }

    /// <summary>
    /// Keeps the page equal to the way out of the run, once per frame. It opens and closes only the pages of the way
    /// out. The page for the save stays until the session is closed off, and for a game that ends until its end. The
    /// choices after a failure close for every target. True means that the page changed.
    /// </summary>
    internal bool Follow(ExitState state, ExitTarget target)
    {
        RunMenuPage? wanted = state switch
        {
            ExitState.Saving => RunMenuPage.Saving,
            ExitState.Failed => RunMenuPage.ExitFailed,
            ExitState.Leaving or ExitState.Done when target is ExitTarget.Quit && Page is RunMenuPage.Saving => Page,
            _ => null,
        };
        if (Page == wanted || (wanted is null && Page is not (RunMenuPage.Saving or RunMenuPage.ExitFailed)))
        {
            return false;
        }

        Close();
        if (wanted is { } page)
        {
            _first = page;
            Go(page: page, focus: page is RunMenuPage.ExitFailed ? RunMenuEntry.Retry : RunMenuEntry.Confirm);
        }

        return true;
    }

    internal void Close()
    {
        if (Open)
        {
            Controls.Cancel();
            _sound.Save();
            Page = null;
        }
    }

    /// <summary>
    /// Moves the focus to an entry of the shown page; an entry of another page changes nothing. The controls page moves
    /// its own focus.
    /// </summary>
    internal void Focus(RunMenuEntry entry)
    {
        if (Entries.Contains(item: entry))
        {
            _focused = entry;
        }
    }

    internal RunMenuAction Press(RunMenuKey key, long now)
    {
        if (Entries.IsEmpty || (Controls.Listening && key is not RunMenuKey.Escape))
        {
            return RunMenuAction.None;
        }

        switch (key)
        {
            case RunMenuKey.Previous or RunMenuKey.Backward:
                Step(offset: -1);
                return RunMenuAction.None;
            case RunMenuKey.Next or RunMenuKey.Forward:
                Step(offset: 1);
                return RunMenuAction.None;
            case RunMenuKey.Lower:
                Turn(steps: -1, now: now);
                return RunMenuAction.None;
            case RunMenuKey.Raise:
                Turn(steps: 1, now: now);
                return RunMenuAction.None;
            case RunMenuKey.Clear:
                if (Page is RunMenuPage.Controls)
                {
                    Controls.Clear();
                }

                return RunMenuAction.None;
            case RunMenuKey.Accept:
                return Activate(entry: Focused, now: now);
            case RunMenuKey.Escape when Page is RunMenuPage.ExitFailed:
                return Activate(entry: RunMenuEntry.ReturnToPlay, now: now);
            case RunMenuKey.Escape:
                Return();
                return RunMenuAction.None;
            default:
                throw new ArgumentOutOfRangeException(paramName: nameof(key));
        }
    }

    /// <summary>Uses an entry of the shown page by Enter or by a click. A slider has no use of its own.</summary>
    internal RunMenuAction Activate(RunMenuEntry entry, long now)
    {
        if (!Entries.Contains(item: entry))
        {
            return RunMenuAction.None;
        }

        _focused = entry;
        switch (entry)
        {
            case RunMenuEntry.Resume:
                Close();
                break;
            case RunMenuEntry.Save:
                return RunMenuAction.SaveRun;
            case RunMenuEntry.Sound or RunMenuEntry.Picture or RunMenuEntry.Controls or RunMenuEntry.Leave
                    or RunMenuEntry.Quit:
                Visit(entry: entry);
                break;
            case RunMenuEntry.Blood or RunMenuEntry.Shock:
                Picture.Change(switches: Picture.Current.Turned(entry: entry));
                break;
            case RunMenuEntry.Binding:
                Controls.Listen();
                break;
            case RunMenuEntry.Mute:
                _sound.Change(volumes: _sound.Current with { Muted = !_sound.Current.Muted }, now: now);
                break;
            case RunMenuEntry.Reset when Page is RunMenuPage.Controls:
                Controls.Settings.Reset();
                break;
            case RunMenuEntry.Reset:
                _sound.Change(volumes: _sound.Defaults, now: now);
                break;
            case RunMenuEntry.Back or RunMenuEntry.Stay:
                Return();
                break;
            case RunMenuEntry.Confirm:
                RunMenuAction action = Page is RunMenuPage.Quit ? RunMenuAction.QuitGame : RunMenuAction.LeaveRun;
                Close();
                if (_saves)
                {
                    Go(page: RunMenuPage.Saving, focus: RunMenuEntry.Confirm);
                }

                return action;
            case RunMenuEntry.Retry:
                Go(page: RunMenuPage.Saving, focus: RunMenuEntry.Confirm);
                return RunMenuAction.RetrySave;
            case RunMenuEntry.ReturnToPlay or RunMenuEntry.LeaveUnsaved:
                Close();
                return entry is RunMenuEntry.LeaveUnsaved ? RunMenuAction.LeaveUnsaved : RunMenuAction.StayInRun;
        }

        return RunMenuAction.None;
    }

    /// <summary>Remembers that a press on Save was refused because a save still runs.</summary>
    internal void Refuse(long now)
    {
        _refusedAt = now;
    }

    /// <summary>Gets whether the refusal still shows. It does for three seconds.</summary>
    internal bool Busy(long now)
    {
        return now - _refusedAt < RefusalTime;
    }

    /// <summary>Sets one bus of the sound page to the step nearest to a percentage.</summary>
    internal void Turn(SoundBus bus, int percent, long now)
    {
        if (Page is RunMenuPage.Sound)
        {
            _sound.Change(volumes: _sound.Current.With(bus: bus, percent: percent), now: now);
        }
    }

    private const int TallestCard = 640;

    /// <summary>Three buttons of 48 px with two gaps of 12 px.</summary>
    private const int LeastScroll = 168;
    private const int RefusalTime = 3000;
    private readonly SoundSettings _sound;
    private RunMenuEntry _focused;

    /// <summary>The page that opened with the menu. Leaving it closes the menu.</summary>
    private RunMenuPage _first;
    private bool _saves;

    /// <summary>When the last press on Save was refused in this visit, or null.</summary>
    private long? _refusedAt;

    /// <summary>Opens the page of an entry with the focus on the entry where it starts.</summary>
    private void Visit(RunMenuEntry entry)
    {
        (RunMenuPage page, RunMenuEntry focus) = entry switch
        {
            RunMenuEntry.Sound => (RunMenuPage.Sound, RunMenuEntry.Master),
            RunMenuEntry.Picture => (RunMenuPage.Picture, RunMenuEntry.Blood),
            RunMenuEntry.Controls => (RunMenuPage.Controls, RunMenuEntry.Binding),
            RunMenuEntry.Leave => (RunMenuPage.Leave, RunMenuEntry.Stay),
            _ => (RunMenuPage.Quit, RunMenuEntry.Stay),
        };
        Go(page: page, focus: focus);
    }

    private void Go(RunMenuPage page, RunMenuEntry focus)
    {
        Page = page;
        _focused = focus;
        Controls.Start();
    }

    private void Step(int offset)
    {
        if (Page is RunMenuPage.Controls)
        {
            Controls.Step(offset: offset);
            return;
        }

        ImmutableArray<RunMenuEntry> entries = Entries;
        _focused = entries[(entries.IndexOf(item: Focused) + offset + entries.Length) % entries.Length];
    }

    private void Turn(int steps, long now)
    {
        if (Page is RunMenuPage.Controls)
        {
            Controls.Choose(field: steps < 0 ? ControlField.Primary : ControlField.Secondary);
            return;
        }

        if (BusOf(entry: Focused) is { } bus)
        {
            Turn(bus: bus, percent: _sound.Current.Percent(bus: bus) + steps * SoundVolumes.Step, now: now);
        }
    }

    /// <summary>
    /// Goes one page back to the entry that opened it; a first page closes the menu. A field that waits for a button
    /// only stops waiting.
    /// </summary>
    private void Return()
    {
        if (Page is RunMenuPage.Controls && Controls.Listening)
        {
            Controls.Cancel();
            return;
        }

        RunMenuEntry? opener = Page switch
        {
            RunMenuPage.Sound => RunMenuEntry.Sound,
            RunMenuPage.Picture => RunMenuEntry.Picture,
            RunMenuPage.Controls => RunMenuEntry.Controls,
            RunMenuPage.Leave => RunMenuEntry.Leave,
            RunMenuPage.Quit => RunMenuEntry.Quit,
            _ => null,
        };
        if (Page == _first || opener is not { } focus)
        {
            Close();
            return;
        }

        if (Page is RunMenuPage.Sound)
        {
            _sound.Save();
        }

        Go(page: _first, focus: focus);
    }
}
