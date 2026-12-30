using System;
using System.Globalization;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves which players have a label above their survivor, what it says, and how high it stands. A Chinese letter is
/// 16 px wide here and every other one 8 px.
/// </summary>
[Trait("Tier", "1")]
public sealed class PlayerLabelTests
{
    /// <summary>
    /// The own survivor and those of the others have a label. A dead player has none until the state in which it
    /// controls its next survivor.
    /// </summary>
    [Fact]
    public void Label_OfADeadPlayer_ComesBackWithTheNextSurvivor()
    {
        FoundationSession session = CampDefeatTests.Away();
        _ = SurvivorsDeathTests.Join(session: session);
        _ = SurvivorsDeathTests.Join(session: session, binding: "third");
        Labels(session: session).ShouldBe(expected: ["P1 · You", "P2 · guest", "P3 · third"]);
        ControlLease lease = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull();
        CampDefeatTests.Slay(session: session, victims: lease.SurvivorId);
        Labels(session: session).ShouldBe(expected: ["P1 · You", "P3 · third"]);
        session.Step(elapsedMilliseconds: (long)session.Definitions.RespawnDelay);
        Labels(session: session).ShouldBe(expected: ["P1 · You", "P3 · third"]);
        session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat", bindingId: "guest",
                deathGeneration: lease.Generation, sequence: 1)]).ShouldHaveSingleItem().Status.ShouldBe(
                        expected: SuccessionStatus.Assigned);
        Labels(session: session).ShouldBe(expected: ["P1 · You", "P2 · guest", "P3 · third"]);
    }

    /// <summary>A player has no label while it loads. It has one in the first state in which it plays.</summary>
    [Fact]
    public void Label_OfALoadingPlayer_ComesWhenItIsReady()
    {
        FoundationSession session = CampDefeatTests.Away();
        session.AddParticipant(bindingId: "guest", playerId: "guest", actorId: "guest-actor", label: "Ann")
                .ShouldBeTrue();
        session.Population.FindLivingControl(bindingId: "guest").ShouldNotBeNull();
        Labels(session: session).ShouldBe(expected: ["P1 · You"]);
        session.MarkReady(bindingId: "guest").ShouldBeTrue();
        Labels(session: session).ShouldBe(expected: ["P1 · You", "P2 · Ann"]);
    }

    /// <summary>A player who only watches stands nowhere, so it has no label.</summary>
    [Fact]
    public void Label_OfAWatcher_IsNone()
    {
        FoundationSession session = CampDefeatTests.Away();
        CampDefeatTests.Slay(session: session, victims: [.. session.Population.Candidates().Select(selector: survivor =>
                survivor.Id)]);
        session.AddParticipant(bindingId: "guest", playerId: "guest", actorId: "guest-actor", label: "Ann")
                .ShouldBeTrue();
        session.MarkReady(bindingId: "guest").ShouldBeTrue();
        Labels(session: session).ShouldBe(expected: ["P1 · You"]);
    }

    /// <summary>
    /// A player leaves and another one takes over its survivor. Nothing of the old label stays. While nobody controls
    /// the survivor it has none.
    /// </summary>
    [Fact]
    public void Label_OfATakenSurvivor_NamesTheNewPlayer()
    {
        FoundationSession session = CampDefeatTests.Away();
        _ = SurvivorsDeathTests.Join(session: session);
        string survivor = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        Labels(session: session).ShouldBe(expected: ["P1 · You"]);
        SurvivorsDeathTests.Remember(session: session, player: "new", survivor: survivor);
        session.AddParticipant(bindingId: "again", playerId: "new", actorId: "new-actor", label: "Bob").ShouldBeTrue();
        session.MarkReady(bindingId: "again").ShouldBeTrue();
        session.Population.FindLease(bindingId: "again").ShouldNotBeNull().SurvivorId.ShouldBe(expected: survivor);
        Labels(session: session).ShouldBe(expected: ["P1 · You", "P2 · Bob"]);
        FoundationPresentation.HasLabel(drawn: null, participant: session.Snapshot.Participants[0]).ShouldBeFalse(
                customMessage: "nothing is drawn yet");
    }

    /// <summary>
    /// UI 40: forty Chinese letters are far too wide. As many as fit stay, the number stays whole, and an ellipsis ends
    /// the label.
    /// </summary>
    [Fact]
    public void Text_LongName_IsCutAndKeepsTheNumber()
    {
        string name = Repeat(text: "\u5821", count: 40);
        Text(name: name).ShouldBe(expected: "P2 · " + name[..11] + "…");
        Text(name: name[..11] + "a").ShouldBe(expected: "P2 · " + name[..11] + "a", customMessage: "exactly 224 px");
        Text(name: name[..11] + "ab").ShouldBe(expected: "P2 · " + name[..11] + "…");
        Text(name: "Ann").ShouldBe(expected: "P2 · Ann");
        Text(name: "[b]A\nnn").ShouldBe(expected: "P2 · [b]A nn", customMessage: "plain text in one line");
        Text(name: name, own: true).ShouldBe(expected: "P2 · You");
    }

    /// <summary>A cut goes through no letter, also when it has several parts.</summary>
    [Theory]
    [InlineData("1F9D1")]
    [InlineData("65 301")]
    [InlineData("1F468 200D 1F469 200D 1F467")]
    public void Text_LettersOfSeveralParts_AreNeverSplit(string parts)
    {
        string letter = string.Concat(values: parts.Split(separator: ' ').Select(selector: part =>
                char.ConvertFromUtf32(utf32: int.Parse(s: part, style: NumberStyles.HexNumber,
                        provider: CultureInfo.InvariantCulture))));
        string text = Text(name: Repeat(text: letter, count: 60));
        string kept = text["P2 · ".Length..^1];
        (text[^1], kept.Length % letter.Length).ShouldBe(expected: ('…', 0));
        kept.Length.ShouldBeGreaterThan(expected: 0);
        kept.ShouldBe(expected: Repeat(text: letter, count: kept.Length / letter.Length));
        Measure(text: text).ShouldBeLessThanOrEqualTo(expected: 224);
        Measure(text: text + letter).ShouldBeGreaterThan(expected: 224);
    }

    /// <summary>
    /// The words of the expanded catalog alone are too wide. The label takes more lines then, so a name that fits a
    /// line stays whole.
    /// </summary>
    [Fact]
    public void Text_LongWordsOfTheCatalog_KeepTheName()
    {
        var copy = FoundationCampCopy.Parse(catalog: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/expanded.json")), catalogId: "TXT-02");
        FoundationParticipantState player = Player(slot: 2, name: "Ann");
        string text = FoundationPresentation.LabelText(copy: copy, participant: player, own: false, measure: Measure);
        Measure(text: text).ShouldBeGreaterThan(expected: 224);
        text.ShouldContain(expected: "Ann", customMessage: text);
        text.ShouldNotContain(expected: "…", customMessage: text);
        text = FoundationPresentation.LabelText(copy: copy, participant: Player(slot: 2, name: Repeat(text: "\u5821",
                count: 40)), own: false, measure: Measure);
        text.ShouldContain(expected: Repeat(text: "\u5821", count: 13) + "…", customMessage: text);
    }

    /// <summary>The box grows with the text from 96 px to 240 px, with 8 px at each side.</summary>
    [Theory]
    [InlineData(10, 96)]
    [InlineData(80, 96)]
    [InlineData(80.5, 97)]
    [InlineData(224, 240)]
    [InlineData(700, 240)]
    public void Width_AnyText_StaysInItsLimits(float text, float width)
    {
        FoundationPresentation.LabelWidth(text: text).ShouldBe(expected: width);
    }

    /// <summary>
    /// Labels of 240 px stand on two levels when their figures are 239 px apart, and on one when they are 240 px apart.
    /// The rule compares the drawn places, so two labels that are pushed inward at the edge of the screen count too,
    /// although their figures are 250 px apart. The higher number is lifted, whatever the order of the players is.
    /// </summary>
    [Fact]
    public void Level_OverlappingLabels_LiftsTheHigherNumber()
    {
        Levels(figures: [600, 839]).ShouldBe(expected: [0, 28]);
        Levels(figures: [839, 600]).ShouldBe(expected: [0, 28]);
        Levels(figures: [600, 840]).ShouldBe(expected: [0, 0]);
        Levels(figures: [10, 260]).ShouldBe(expected: [0, 28]);
        Levels(figures: [130, 380]).ShouldBe(expected: [0, 0]);
        Levels(figures: [600, 600, 600, 600]).ShouldBe(expected: [0, 28, 56, 84]);
        Levels(figures: [400, 600, 800]).ShouldBe(expected: [0, 28, 0]);
        Levels(figures: [600, 600], height: 76).ShouldBe(expected: [0, 72]);
    }

    private static readonly FoundationCampCopy _copy = CampClockTests.Copy();

    private static string[] Labels(FoundationSession session)
    {
        EquipmentProjectionFrame drawn = FoundationEquipmentProjection.Read(revision: 1,
                world: CampClockTests.World(session: session));
        return [.. session.Snapshot.Participants.Where(predicate: player => FoundationPresentation.HasLabel(
                drawn: drawn, participant: player)).Select(selector: player => FoundationPresentation.LabelText(
                        copy: _copy, participant: player, own: player.BindingId is "local", measure: Measure))];
    }

    private static string Text(string name, bool own = false)
    {
        return FoundationPresentation.LabelText(copy: _copy, participant: Player(slot: 2, name: name), own: own,
                measure: Measure);
    }

    /// <summary>Gets how far each label is lifted. The players have the numbers 1, 2 and so on.</summary>
    private static float[] Levels(float[] figures, float height = 32)
    {
        (int slot, float left, float width, float height)[] boxes = [.. figures.Select(selector: (figure, index) =>
                (index + 1, figure + FoundationPresentation.MarkerOffset(actorScreenX: figure, markerWidth: 240,
                        viewportWidth: 1280), 240f, height)).Reverse()];
        return [.. figures.Select(selector: (_, index) => FoundationPresentation.LabelOffset(boxes: boxes,
                slot: index + 1))];
    }

    private static FoundationParticipantState Player(int slot, string name)
    {
        return new FoundationParticipantState(bindingId: "b", label: name, slot: slot, ready: true,
                actor: new FoundationActorState(sessionId: "s", playerId: "player", actorId: "actor",
                        positionSubunits: 0, facing: 1, elapsedMilliseconds: 0));
    }

    private static float Measure(string text)
    {
        return text.EnumerateRunes().Sum(selector: letter => letter.Value is > 0x2E80 and < 0x1F000 ? 16 : 8);
    }

    private static string Repeat(string text, int count)
    {
        return string.Concat(values: Enumerable.Repeat(element: text, count: count));
    }
}
