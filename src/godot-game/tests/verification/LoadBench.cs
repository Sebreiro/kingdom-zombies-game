using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Setup;

namespace KingdomZombies.Verification.Tests;

/// <summary>Makes saves, runs and Load screens for the tests of their rules.</summary>
internal static class LoadBench
{
    internal const string Name = "Second summer";

    /// <summary>Gives the 32 digits of a run from one letter.</summary>
    internal static string Id(string id)
    {
        return id.PadRight(totalWidth: 32, paddingChar: '0');
    }

    /// <summary>Gives a save whose time is 1000 s behind its number.</summary>
    internal static SaveEntry Good(long sequence, SaveKind kind = SaveKind.Manual, int day = 4, bool night = false,
            bool victory = false)
    {
        return new SaveEntry
        {
            RunId = Id(id: "a"),
            Sequence = sequence,
            Kind = kind,
            Header = new SaveHeader
            {
                Release = "0.1.0",
                RunId = Id(id: "a"),
                RunName = Name,
                Kind = kind,
                Day = day,
                Night = night,
                Victory = victory,
                SavedAt = 1000 + sequence,
                Sequence = sequence,
                Format = 1,
                Compatibility = 1,
            },
            Reason = SaveReason.None,
            SavedAt = 1000 + sequence,
        };
    }

    /// <summary>Gives a save that cannot be loaded, with its facts or without them.</summary>
    internal static SaveEntry Bad(long sequence, SaveReason reason, bool facts = false)
    {
        SaveEntry good = Good(sequence: sequence);
        return good with { Reason = reason, Header = facts ? good.Header : null };
    }

    internal static RunEntry Run(string id = "a", string? name = Name, params SaveEntry[] saves)
    {
        return new RunEntry
        {
            RunId = Id(id: id),
            Name = name,
            Saves = [.. (saves.Length > 0 ? saves : [Good(sequence: 1)]).Select(selector: save => save with
            {
                RunId = Id(id: id),
            })],
        };
    }

    internal static LoadModel Fresh()
    {
        return new LoadModel(copy: CampClockTests.Copy(), text: Texts());
    }

    internal static SaveText Texts()
    {
        return new SaveText(copy: CampClockTests.Copy(),
                time: seconds => "t" + seconds.ToString(provider: CultureInfo.InvariantCulture));
    }

    /// <summary>Gives a model that has just got this list.</summary>
    internal static LoadModel Model(params ImmutableArray<RunEntry> runs)
    {
        LoadModel model = Fresh();
        model.Open(now: 0);
        model.Take(listing: Listing(runs: runs));
        return model;
    }

    internal static RunListing Listing(params ImmutableArray<RunEntry> runs)
    {
        return new RunListing { Runs = runs, Reason = SaveReason.None };
    }

    /// <summary>Presses some keys and gives what the last one asked for.</summary>
    internal static LoadAction Press(LoadModel model, params RunMenuKey[] keys)
    {
        LoadAction last = LoadAction.None;
        foreach (RunMenuKey key in keys)
        {
            last = model.Press(key: key);
        }

        return last;
    }

    /// <summary>Gives the numbers of the shown saves, the selected one last.</summary>
    internal static long[] Numbers(LoadModel model)
    {
        return [.. model.Run?.Saves.Select(selector: save => save.Sequence) ?? [], model.Save?.Sequence ?? 0];
    }
}
