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
    /// Follows the session once per frame. The notice of a silent host stands as long as the silence, and the one
    /// about a world that stands still (<paramref name="stopped"/>) as long as the world does. Only the host reads that
    /// one, because it alone has the world and its saves. After a lost run (<paramref name="lost"/>) nothing is told
    /// any more, and what still comes in is dropped, so it does not show later either.
    /// </summary>
    internal static void Step(FoundationCoordinator coordinator, NoticeLedger ledger, FoundationCampCopy copy, long now,
            bool lost, bool stopped)
    {
        ImmutableArray<SessionNotice> notices = coordinator.IsHost ? coordinator.Admission.TakeNotices()
                : coordinator.Replica.TakeNotices();
        Hold(kind: NoticeKind.HostSilent, id: "notice.host-silent", stands: coordinator.WaitingForHost && !lost);
        Hold(kind: NoticeKind.WorldStopped, id: "notice.world-stopped",
                stands: stopped && coordinator.IsHost && !lost);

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

        void Hold(NoticeKind kind, string id, bool stands)
        {
            if (stands)
            {
                ledger.Add(kind: kind, text: copy.Text(id: id), now: now);
            }
            else
            {
                ledger.Remove(kind: kind);
            }
        }
    }
}
