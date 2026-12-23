using System;
using System.Collections.Immutable;
using KingdomZombies.Foundation.Sound;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Decides the in-run menu without the engine: the open page, the focused entry, what each key and each click does,
/// and when the volumes are saved. Leaving and quitting always need a second, separate confirmation whose first focus
/// is the harmless entry. The start menu shows the sound page alone.
/// </summary>
internal sealed class RunMenuModel
{
    internal RunMenuModel(SoundSettings sound)
    {
        _sound = sound;
    }

    internal bool Open => Page is not null;

    /// <summary>Gets the shown page, or null while the menu is closed.</summary>
    internal RunMenuPage? Page { get; private set; }

    internal RunMenuEntry Focused { get; private set; }

    /// <summary>Gets the entries of the shown page in their order, or none while the menu is closed.</summary>
    internal ImmutableArray<RunMenuEntry> Entries => Page is { } page ? EntriesOf(page: page) : [];

    internal static ImmutableArray<RunMenuEntry> EntriesOf(RunMenuPage page)
    {
        return page switch
        {
            RunMenuPage.Main => [RunMenuEntry.Resume, RunMenuEntry.Sound, RunMenuEntry.Leave, RunMenuEntry.Quit],
            RunMenuPage.Sound => [RunMenuEntry.Master, RunMenuEntry.Effects, RunMenuEntry.Ambience,
                RunMenuEntry.Music, RunMenuEntry.Mute, RunMenuEntry.Reset, RunMenuEntry.Back],
            RunMenuPage.Leave or RunMenuPage.Quit => [RunMenuEntry.Stay, RunMenuEntry.Confirm],
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(page)),
        };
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

    /// <summary>Opens the menu on its first page with Resume focused.</summary>
    internal void Show()
    {
        _alone = false;
        Go(page: RunMenuPage.Main, focus: RunMenuEntry.Resume);
    }

    /// <summary>Opens only the sound page, from the start menu; leaving the page closes the menu.</summary>
    internal void ShowSound()
    {
        _alone = true;
        Go(page: RunMenuPage.Sound, focus: RunMenuEntry.Master);
    }

    /// <summary>Opens only the leave question, from the victory card; staying closes the menu.</summary>
    internal void ShowLeave()
    {
        _alone = true;
        Go(page: RunMenuPage.Leave, focus: RunMenuEntry.Stay);
    }

    internal void Close()
    {
        if (Open)
        {
            _sound.Save();
            Page = null;
        }
    }

    /// <summary>Moves the focus to an entry of the shown page; an entry of another page changes nothing.</summary>
    internal void Focus(RunMenuEntry entry)
    {
        if (Entries.Contains(item: entry))
        {
            Focused = entry;
        }
    }

    internal RunMenuAction Press(RunMenuKey key, long now)
    {
        if (!Open)
        {
            return RunMenuAction.None;
        }

        switch (key)
        {
            case RunMenuKey.Previous:
                Step(offset: -1);
                return RunMenuAction.None;
            case RunMenuKey.Next:
                Step(offset: 1);
                return RunMenuAction.None;
            case RunMenuKey.Lower:
                Turn(steps: -1, now: now);
                return RunMenuAction.None;
            case RunMenuKey.Raise:
                Turn(steps: 1, now: now);
                return RunMenuAction.None;
            case RunMenuKey.Accept:
                return Activate(entry: Focused, now: now);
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

        Focused = entry;
        switch (entry)
        {
            case RunMenuEntry.Resume:
                Close();
                break;
            case RunMenuEntry.Sound:
                Go(page: RunMenuPage.Sound, focus: RunMenuEntry.Master);
                break;
            case RunMenuEntry.Leave:
                Go(page: RunMenuPage.Leave, focus: RunMenuEntry.Stay);
                break;
            case RunMenuEntry.Quit:
                Go(page: RunMenuPage.Quit, focus: RunMenuEntry.Stay);
                break;
            case RunMenuEntry.Mute:
                _sound.Change(volumes: _sound.Current with { Muted = !_sound.Current.Muted }, now: now);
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
                return action;
        }

        return RunMenuAction.None;
    }

    /// <summary>Sets one bus of the sound page to the step nearest to a percentage.</summary>
    internal void Turn(SoundBus bus, int percent, long now)
    {
        if (Page is RunMenuPage.Sound)
        {
            _sound.Change(volumes: _sound.Current.With(bus: bus, percent: percent), now: now);
        }
    }

    private readonly SoundSettings _sound;
    private bool _alone;

    private void Go(RunMenuPage page, RunMenuEntry focus)
    {
        Page = page;
        Focused = focus;
    }

    private void Step(int offset)
    {
        ImmutableArray<RunMenuEntry> entries = Entries;
        Focused = entries[(entries.IndexOf(item: Focused) + offset + entries.Length) % entries.Length];
    }

    private void Turn(int steps, long now)
    {
        if (BusOf(entry: Focused) is { } bus)
        {
            Turn(bus: bus, percent: _sound.Current.Percent(bus: bus) + steps * SoundVolumes.Step, now: now);
        }
    }

    /// <summary>Goes one page back to the entry that opened it; a first page closes the menu.</summary>
    private void Return()
    {
        switch (Page)
        {
            case RunMenuPage.Sound when !_alone:
                _sound.Save();
                Go(page: RunMenuPage.Main, focus: RunMenuEntry.Sound);
                break;
            case RunMenuPage.Leave when !_alone:
                Go(page: RunMenuPage.Main, focus: RunMenuEntry.Leave);
                break;
            case RunMenuPage.Quit:
                Go(page: RunMenuPage.Main, focus: RunMenuEntry.Quit);
                break;
            default:
                Close();
                break;
        }
    }
}
