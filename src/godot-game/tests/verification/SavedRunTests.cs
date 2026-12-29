using System.Text;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that a run goes through the bytes of a save and goes on as if nothing had happened.</summary>
[Trait("Tier", "1")]
public sealed class SavedRunTests
{
    /// <summary>
    /// An ordinary run from the shipped files is saved after five seconds. The opened run has equal bytes, and both are
    /// still equal after ten more seconds.
    /// </summary>
    [Fact]
    public void SavedRun_SoloRun_OpensAndGoesOn()
    {
        FoundationSession session = Started();
        FoundationSession opened = Again(session: session);
        opened.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
        CampCoherenceTests.LockStep(first: session, second: opened, steps: [5000, 5000]);
    }

    /// <summary>The content that is read back gives the same bytes again.</summary>
    [Fact]
    public void SavedRun_BodyTwice_IsEqual()
    {
        byte[] body = Body(session: Started());
        SavedRun.FromBody(json: body).ToBody().ShouldBe(expected: body);
    }

    /// <summary>
    /// A run that is opened with other IDs names the old session, player and actor nowhere. Only the list of known
    /// players has the old host, with the survivor that it had.
    /// </summary>
    [Fact]
    public void SavedRun_OpenedWithNewIds_HasNoOldId()
    {
        FoundationSession opened = RunResume.Open(saved: SavedRun.FromBody(json: Body(session: Started())),
                sessionId: "second-session", playerId: "second-player", actorId: "second-actor", label: "Second");
        opened.Persistence.Links.Capture().ShouldHaveSingleItem().PlayerId.ShouldBe(expected: "first-player");
        opened.Persistence.Links = SessionLinks.Empty;
        string capture = Encoding.UTF8.GetString(bytes: opened.CaptureRunSnapshot());
        capture.ShouldNotContain(expected: "first-", customMessage: "an old ID is left");
        capture.ShouldContain(expected: "second-session");
        opened.Snapshot.Participants[0].Label.ShouldBe(expected: "Second");
        opened.Actor.PlayerId.ShouldBe(expected: "second-player");
        opened.Actor.ActorId.ShouldBe(expected: "second-actor");
    }

    /// <summary>Saves the present moment of a session as the bytes of a save.</summary>
    internal static byte[] Body(FoundationSession session)
    {
        return RunPin.Take(session: session).ShouldNotBeNull()
                .Build(settings: RunSettings.From(documents: session.Documents)).ToBody();
    }

    /// <summary>Saves a session and opens it again with its own session, player, actor and name.</summary>
    internal static FoundationSession Again(FoundationSession session)
    {
        return RunResume.Open(saved: SavedRun.FromBody(json: Body(session: session)),
                sessionId: session.Snapshot.SessionId, playerId: session.Actor.PlayerId,
                actorId: session.Actor.ActorId, label: session.Snapshot.Participants[0].Label);
    }

    /// <summary>Starts an ordinary run from the shipped files and steps it for five seconds.</summary>
    private static FoundationSession Started()
    {
        var session = FoundationSession.CreateFromResources(sessionId: "first-session", playerId: "first-player",
                actorId: "first-actor", secret: "saved-run", read: SurvivorsLoadTests.Resource);
        session.Step(elapsedMilliseconds: 5000);
        return session;
    }
}
