using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;

namespace KingdomZombies.Foundation.Session;

/// <summary>Passes on errors that waited until other work was done. None of them gets lost.</summary>
internal static class ErrorGroup
{
    /// <summary>Gets what makes two errors the same: their kind and their text.</summary>
    internal static string Key(Exception error)
    {
        return error.GetType().Name + " " + error.Message;
    }

    /// <summary>Throws one error as it was and several different ones as one error that holds all of them.</summary>
    internal static void Throw(IEnumerable<Exception> errors)
    {
        Exception[] all = [.. errors.DistinctBy(keySelector: Key, comparer: StringComparer.Ordinal)];
        if (all is [var only])
        {
            ExceptionDispatchInfo.Throw(source: only);
        }

        if (all.Length > 0)
        {
            throw new AggregateException(innerExceptions: all);
        }
    }
}
