using System;
using System.Collections.Generic;
using Interaction = KingdomZombies.Foundation.Camp.FoundationCampInteraction;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// The camp window's action request lifetime: the one guest request still waiting for its action result and the last
/// result of each tab. A window or site panel close clears both through <see cref="Clear"/>.
/// </summary>
internal sealed class CampWindowRequests
{
    /// <summary>Gets the one guest request still waiting for its action result (UIC-05; one per window).</summary>
    internal CampWindowSubmission? InFlight { get; private set; }

    /// <summary>
    /// Tracks one submitted request. Without a receipt nothing was sent. A guest receipt (Pending) waits in flight
    /// for its action result; any other status is the host's own result, stored and returned at once.
    /// </summary>
    internal CampWindowOutcome? Track(CampWindowTab tab, CampWindowTerms terms, (long sequence, string status)? receipt,
            long watermark, long now)
    {
        if (receipt is not { } sent)
        {
            return null;
        }

        var submission = new CampWindowSubmission(sequence: sent.sequence, tab: tab, terms: terms,
                watermark: watermark);
        if (StringComparer.Ordinal.Equals(x: sent.status, y: PendingStatus))
        {
            InFlight = submission;
            return null;
        }

        return Store(outcome: new CampWindowOutcome(submission: submission, status: sent.status, at: now));
    }

    /// <summary>
    /// Resolves the request in flight from the readback feedback: its own sequence gives its outcome; a newer sequence
    /// means the result was superseded, so the request clears without a feedback line; anything else changes nothing.
    /// </summary>
    internal CampWindowOutcome? Resolve((long sequence, string status, bool replayed)? feedback, long now)
    {
        if (InFlight is not { } submission || feedback is not { } result || result.sequence < submission.Sequence)
        {
            return null;
        }

        InFlight = null;
        return result.sequence == submission.Sequence
                ? Store(outcome: new CampWindowOutcome(submission: submission, status: result.status, at: now)) : null;
    }

    /// <summary>
    /// Gets the tab's last result: a success until its time plus <see cref="Interaction.NoticeMilliseconds"/>, a
    /// rejection until <see cref="Dismiss"/> or the window closes.
    /// </summary>
    internal CampWindowOutcome? Result(CampWindowTab tab, long now)
    {
        return _results.TryGetValue(key: tab, value: out CampWindowOutcome? outcome)
                && (!outcome.Accepted || now < outcome.At + Interaction.NoticeMilliseconds) ? outcome : null;
    }

    /// <summary>Clears the tab's result: every interaction in that tab calls it first.</summary>
    internal void Dismiss(CampWindowTab tab)
    {
        _ = _results.Remove(key: tab);
    }

    /// <summary>Clears the request in flight and every stored result, as a window or site panel close does.</summary>
    internal void Clear()
    {
        InFlight = null;
        _results.Clear();
    }

    private const string PendingStatus = "Pending";
    private readonly Dictionary<CampWindowTab, CampWindowOutcome> _results = [];

    private CampWindowOutcome Store(CampWindowOutcome outcome)
    {
        _results[outcome.Submission.Tab] = outcome;
        return outcome;
    }
}
