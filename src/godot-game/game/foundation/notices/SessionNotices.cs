using System;
using System.Collections.Immutable;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Notices;

/// <summary>
/// Turns what happens to the other players of the session into notices, on the host and on a guest alike. The host
/// decides what happened; nobody compares two rosters.
/// </summary>
internal static class SessionNotices
{
    /// <summary>
    /// Follows the session once per frame. After a lost run (<paramref name="lost"/>) nothing is told any more, and
    /// what still comes in is dropped, so it does not show later either.
    /// </summary>
    internal static void Step(FoundationCoordinator coordinator, NoticeLedger ledger, FoundationCampCopy copy, long now,
            bool lost)
    {
        ImmutableArray<SessionNotice> notices = coordinator.IsHost ? coordinator.Admission.TakeNotices()
                : coordinator.Replica.TakeNotices();
        if (lost)
        {
            return;
        }

        foreach (SessionNotice notice in notices)
        {
            string name = FoundationDisplay.Label(value: FoundationDisplay.Line(value: notice.Name));
            ledger.Add(kind: notice.Kind, text: copy.Format(id: notice.Kind switch
            {
                NoticeKind.Joined => "notice.joined",
                NoticeKind.Left => "notice.left",
                NoticeKind.Lost => "notice.lost",
                _ => throw new ArgumentException(message: "NOTICE_KIND", paramName: nameof(coordinator)),
            }, arguments: [CampCopyArgument.Label(name: "name", value: name)]), now: now, brief: name);
        }
    }
}
