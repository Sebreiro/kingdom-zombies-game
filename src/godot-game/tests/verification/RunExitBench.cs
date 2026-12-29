using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Setup;

namespace KingdomZombies.Verification.Tests;

/// <summary>Holds one way out of a run and writes each of its calls into one list.</summary>
internal sealed class RunExitBench
{
    /// <summary>Stands alone: the test answers each save by hand.</summary>
    internal RunExitBench()
    {
        Exit = new RunExit(save: ended =>
        {
            Calls.Add(item: "save");
            Ended.Add(item: ended);
            return Answer;
        }, close: () => Calls.Add(item: "close"), closed: () => Closed, arrive: Arrive);
    }

    /// <summary>Saves through the real service of a bench, as the game does.</summary>
    internal RunExitBench(SaveServiceBench saves)
    {
        _saves = saves;
        Func<Action<SaveReason?>, SaveAnswer> through = RunExit.Through(saves: saves.Service,
                session: () => Closing ? null : saves.Session, run: () => saves.Run);
        Exit = new RunExit(save: ended =>
        {
            Calls.Add(item: "save");
            return through(arg: reason =>
            {
                Results.Add(item: reason);
                ended(obj: reason);
            });
        }, close: () =>
        {
            Calls.Add(item: "close");
            Closing = true;
        }, closed: () => Closed, arrive: Arrive);
    }

    internal RunExit Exit { get; }

    /// <summary>Gets the calls in their order.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the receiver of each save.</summary>
    internal List<Action<SaveReason?>> Ended { get; } = [];

    /// <summary>Gets the results that the real service gave out.</summary>
    internal List<SaveReason?> Results { get; } = [];

    internal SaveAnswer Answer { get; set; } = SaveAnswer.Started;

    /// <summary>Gets or sets whether nothing closes any more.</summary>
    internal bool Closed { get; set; }

    /// <summary>Gets whether the session of the bench was closed.</summary>
    internal bool Closing { get; private set; }

    /// <summary>Gets the number of exit files on the disk.</summary>
    internal int ExitFiles => (_saves?.Names() ?? []).Count(predicate: name => name.EndsWith(value: "-exit.kzsave",
            comparisonType: StringComparison.Ordinal));

    /// <summary>Lets the worker do one job, then goes on by one frame in the order of the game.</summary>
    internal void Settle()
    {
        (_saves ?? throw new InvalidOperationException(message: "no service")).Settle();
        Exit.Step();
    }

    /// <summary>Goes on by some frames without a new result.</summary>
    internal void Frames(int count)
    {
        for (int frame = 0; frame < count; frame++)
        {
            _saves?.Step();
            Exit.Step();
        }
    }

    private readonly SaveServiceBench? _saves;

    private void Arrive(ExitTarget target)
    {
        Calls.Add(item: string.Create(provider: CultureInfo.InvariantCulture, handler: $"arrive {target}"));
    }
}
