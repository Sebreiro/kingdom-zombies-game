using System;
using System.Collections.Immutable;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Sound;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Decides the in-run menu without the engine: the open page, the focused entry, what each key and each click does,
/// and when the volumes are saved. Leaving and quitting always need a second, separate confirmation whose first focus
/// is the harmless entry. The start menu shows the sound page, the picture page or the controls page alone.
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
    internal ImmutableArray<RunMenuEntry> Entries => Page is { } page ? EntriesOf(page: page) : [];

    internal static ImmutableArray<RunMenuEntry> EntriesOf(RunMenuPage page)
    {
        return page switch
        {
            RunMenuPage.Main => [RunMenuEntry.Resume, RunMenuEntry.Sound, RunMenuEntry.Picture,
                RunMenuEntry.Controls, RunMenuEntry.Leave, RunMenuEntry.Quit],
            RunMenuPage.Sound => [RunMenuEntry.Master, RunMenuEntry.Effects, RunMenuEntry.Ambience,
                RunMenuEntry.Music, RunMenuEntry.Mute, RunMenuEntry.Reset, RunMenuEntry.Back],
            RunMenuPage.Picture => [RunMenuEntry.Blood, RunMenuEntry.Shock, RunMenuEntry.Back],
            RunMenuPage.Controls => [RunMenuEntry.Binding, RunMenuEntry.Reset, RunMenuEntry.Back],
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

    /// <summary>Opens only the picture page, from the start menu; leaving the page closes the menu.</summary>
    internal void ShowPicture()
    {
        _alone = true;
        Go(page: RunMenuPage.Picture, focus: RunMenuEntry.Blood);
    }

    /// <summary>Opens only the leave question, from the victory card; staying closes the menu.</summary>
    internal void ShowLeave()
    {
        _alone = true;
        Go(page: RunMenuPage.Leave, focus: RunMenuEntry.Stay);
    }

    /// <summary>Opens only the controls page, from the start menu; leaving the page closes the menu.</summary>
    internal void ShowControls()
    {
        _alone = true;
        Go(page: RunMenuPage.Controls, focus: RunMenuEntry.Binding);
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
        if (!Open || (Controls.Listening && key is not RunMenuKey.Escape))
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
            case RunMenuKey.Clear:
                if (Page is RunMenuPage.Controls)
                {
                    Controls.Clear();
                }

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

        _focused = entry;
        switch (entry)
        {
            case RunMenuEntry.Resume:
                Close();
                break;
            case RunMenuEntry.Sound:
                Go(page: RunMenuPage.Sound, focus: RunMenuEntry.Master);
                break;
            case RunMenuEntry.Picture:
                Go(page: RunMenuPage.Picture, focus: RunMenuEntry.Blood);
                break;
            case RunMenuEntry.Blood:
                Picture.Change(switches: Picture.Current with { Blood = !Picture.Current.Blood });
                break;
            case RunMenuEntry.Shock:
                Picture.Change(switches: Picture.Current with { Shock = !Picture.Current.Shock });
                break;
            case RunMenuEntry.Controls:
                Go(page: RunMenuPage.Controls, focus: RunMenuEntry.Binding);
                break;
            case RunMenuEntry.Binding:
                Controls.Listen();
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
    private RunMenuEntry _focused;
    private bool _alone;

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
        switch (Page)
        {
            case RunMenuPage.Sound when !_alone:
                _sound.Save();
                Go(page: RunMenuPage.Main, focus: RunMenuEntry.Sound);
                break;
            case RunMenuPage.Picture when !_alone:
                Go(page: RunMenuPage.Main, focus: RunMenuEntry.Picture);
                break;
            case RunMenuPage.Controls when Controls.Listening:
                Controls.Cancel();
                break;
            case RunMenuPage.Controls when !_alone:
                Go(page: RunMenuPage.Main, focus: RunMenuEntry.Controls);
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
