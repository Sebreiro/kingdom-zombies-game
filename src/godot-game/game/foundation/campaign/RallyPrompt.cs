using KingdomZombies.Foundation.Camp;
using Reader = KingdomZombies.Foundation.Camp.CampOrderReader;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Keeps one press to one command. It remembers only when the offer changed, the one request on its way and its last
/// result; everything else comes from the offer of the current frame. Every time is the clock that the caller gives.
/// </summary>
internal sealed class RallyPrompt
{
    internal RallyPrompt(FoundationCampCopy copy)
    {
        _copy = copy;
    }

    /// <summary>
    /// Follows the offer of one frame, or null away from a rally. A change between a send and a recall, or to another
    /// order, starts a wait, so a press that was meant for the old line does nothing. A rally that comes into reach
    /// needs no wait, unless the player left it with another offer within that time. The wait stands still while the
    /// prompt is not shown, behind the map, a panel or the victory card, so nobody uses an offer that he could not
    /// read. An offer that was away for that time counts as a new visit, also when a panel lay over the prompt then. A
    /// message of a done command goes with the first world that no longer agrees with it. Another control forgets all.
    /// </summary>
    internal void Observe(RallyOfferView? offer, long control, long now, bool shown = true)
    {
        if (control != _control)
        {
            Reset();
            _control = control;
        }

        if (!_visible && _changedAt is { } changed)
        {
            _changedAt = changed + now - _observedAt;
        }

        _visible = shown && offer is not null;
        _observedAt = now;
        bool stays = offer is not null && Shows(offer: offer);
        if (!stays)
        {
            _message = null;
        }

        if (offer is not null)
        {
            if (!stays)
            {
                _notice = null;
            }

            if (!Reader.Same(left: _seen?.Row.Id, right: offer.Row.Id) || !stays && now - _seenAt >= WaitMilliseconds)
            {
                _changedAt = null;
            }
            else if (_seen?.Form != offer.Form)
            {
                _changedAt = now;
            }

            if (_message is { } told && _seen is { } seen && RallyText.Outdated(message: told.id, before: seen.Row,
                    now: offer.Row))
            {
                _message = null;
            }

            _seen = offer;
            _seenAt = now;
        }

        _offer = offer;
        Settle(now: now);
    }

    /// <summary>
    /// Takes the newest answer of the host to a camp command. It works also away from a rally, so a request that was
    /// on its way when the player left still ends.
    /// </summary>
    internal void Resolve((long sequence, string status, bool replayed)? feedback, long now)
    {
        if (_requests.InFlight is null)
        {
            return;
        }

        CampWindowOutcome? outcome = _requests.Resolve(feedback: feedback, now: now);
        if (outcome is not null)
        {
            Answer(outcome: outcome, now: now);
        }
        else if (_requests.InFlight is null)
        {
            _sent = null;
        }
    }

    /// <summary>
    /// Gets the shown prompt, or null away from a rally. With several targets in reach the line names no key.
    /// </summary>
    internal RallyView? Show(long now, bool several = false)
    {
        if (_offer is not { } offer)
        {
            return null;
        }

        return RallyText.View(copy: _copy, offer: offer, waits: _sent is not null
                || _changedAt is { } changed && now - changed < WaitMilliseconds,
                sending: _sent is { } sent && Shows(offer: sent) ? sent.Terms().Kind : null,
                message: _message is { } message && now < message.until ? (message.id, message.text, message.refused)
                        : null, several: several);
    }

    /// <summary>
    /// Gets the shown prompt with text IDs in place of texts, or null away from a rally. A side whose squad comes back
    /// reports a send, because that is what it offers next.
    /// </summary>
    internal RallyReport? Report(long now)
    {
        return Show(now: now) is not { } view || _offer is not { Row: var row } offer ? null : new RallyReport
        {
            Id = row.Id,
            Action = row.State is RallyOfferView.Out ? "Recall" : "Send",
            State = row.State,
            Stationed = row.Stationed,
            Ready = row.Ready,
            Needed = row.Needed,
            Melee = row.Melee,
            Archers = row.Archers,
            Unarmed = row.Unarmed,
            Out = row.Out,
            OnTheWay = row.OnTheWay,
            Price = offer.Price,
            Next = row.Next,
            Order = row.Order,
            Target = row.Target,
            Reason = view.ReasonId,
            Message = view.MessageId,
        };
    }

    /// <summary>Gets the text for the notice slot while it shows: a refusal that came after the player left.</summary>
    internal string? Notice(long now)
    {
        return _notice is { } notice && now < notice.until ? notice.text : null;
    }

    /// <summary>Shows a text in the notice slot for the usual time.</summary>
    internal void Tell(string text, long now)
    {
        _notice = (text, now + FoundationCampInteraction.NoticeMilliseconds);
    }

    /// <summary>Takes the notice away, because another one needs the slot.</summary>
    internal void DropNotice()
    {
        _notice = null;
    }

    /// <summary>Gets the shown command, or null when the line does not say that E sends one.</summary>
    internal CampWindowTerms? Press(long now)
    {
        return Show(now: now)?.CanPress == true ? _offer?.Terms() : null;
    }

    /// <summary>
    /// Follows a command that was handed over in this frame. Without a receipt nothing was sent and nothing changes.
    /// </summary>
    internal void Track(CampWindowTerms terms, (long sequence, string status)? receipt, long now)
    {
        if (receipt is null || _offer is not { } offer)
        {
            return;
        }

        _message = null;
        _sent = offer;
        if (_requests.Track(tab: CampWindowTab.Main, terms: terms, receipt: receipt, watermark: 0, now: now)
                is { } outcome)
        {
            Answer(outcome: outcome, now: now);
        }
    }

    /// <summary>Forgets the offer, the request and every message.</summary>
    internal void Reset()
    {
        _requests.Clear();
        _control = 0;
        _offer = null;
        _seen = null;
        _changedAt = null;
        _sent = null;
        _acceptedAt = null;
        _message = null;
        _notice = null;
    }

    /// <summary>How long a changed offer cannot be used.</summary>
    private const long WaitMilliseconds = 1000;

    /// <summary>How long an accepted command waits at most for the world that shows it.</summary>
    private const long SettleMilliseconds = 1000;

    private const long RefusalMilliseconds = 6000;

    private readonly FoundationCampCopy _copy;
    private readonly CampWindowRequests _requests = new();
    private long _control;
    private RallyOfferView? _offer;

    /// <summary>The last offer that showed, which stays known for a moment after the player left.</summary>
    private RallyOfferView? _seen;
    private long _seenAt;
    private long? _changedAt;

    /// <summary>Whether the last observed frame showed the prompt, and its time.</summary>
    private bool _visible;
    private long _observedAt;

    /// <summary>The offer whose command is on its way, until its answer and a world that shows it are here.</summary>
    private RallyOfferView? _sent;
    private long? _acceptedAt;
    private (string id, string text, bool refused, long until)? _message;
    private (string text, long until)? _notice;

    private bool Shows(RallyOfferView offer)
    {
        return Reader.Same(left: _offer?.Row.Id, right: offer.Row.Id);
    }

    /// <summary>
    /// Takes the answer to the command. A refusal is worded with the numbers of the shown offer, and goes to the
    /// notice slot when the prompt of that rally is gone.
    /// </summary>
    private void Answer(CampWindowOutcome outcome, long now)
    {
        if (_sent is not { } sent)
        {
            return;
        }

        if (outcome.Accepted)
        {
            _acceptedAt = now;
            Settle(now: now);
            return;
        }

        _sent = null;
        bool shown = Shows(offer: sent);
        (string id, string text) = RallyText.Refused(copy: _copy, kind: outcome.Submission.Terms.Kind,
                status: outcome.Status, offer: shown && _offer is { } offer ? offer : sent);
        if (shown)
        {
            _message = (id, text, true, now + RefusalMilliseconds);
        }
        else
        {
            _notice = (text, now + FoundationCampInteraction.NoticeMilliseconds);
        }
    }

    /// <summary>
    /// Ends an accepted command with the first world that shows another state or order, at the latest after a fixed
    /// time. Its message begins then, because only this world knows how many warriors come back.
    /// </summary>
    private void Settle(long now)
    {
        if (_sent is not { } sent || _acceptedAt is not { } accepted)
        {
            return;
        }

        bool shown = Shows(offer: sent);
        if ((!shown || _offer?.Form == sent.Form) && now - accepted < SettleMilliseconds)
        {
            return;
        }

        if (shown && _offer is { } offer)
        {
            _message = RallyText.Done(copy: _copy, sent: sent, offer: offer) is not (var id, var text) ? null
                    : (id, text, false, now + FoundationCampInteraction.NoticeMilliseconds);
        }

        _sent = null;
        _acceptedAt = null;
    }
}
