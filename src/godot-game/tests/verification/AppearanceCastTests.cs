using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves which figure shows which character or body, and that a death keeps the figure.</summary>
[Trait("Tier", "1")]
public sealed class AppearanceCastTests
{
    /// <summary>
    /// A guest draws a little behind the newest state, which already has the body of its own dead character. Its living
    /// figure stays until the drawn state has the body and then goes on as that body, in every single frame.
    /// </summary>
    [Fact]
    public void Follow_DeathOnAGuest_KeepsTheFigure()
    {
        AppearanceCast<Figure> cast = Cast();
        var timeline = new AppearanceTimeline();
        var figures = new List<(Figure Figure, bool Body)>();
        for (int index = 0; index < 200; index++)
        {
            long elapsed = index * 1000 / 60;
            EquipmentProjectionFrame newest = elapsed < 2000 ? Frame(elapsed: elapsed, living: ["a", "b"])
                    : Frame(elapsed: elapsed, living: ["b"], bodies: ["a"]);
            EquipmentProjectionFrame shown = timeline.Next(newest: newest, now: index * 16.67, direct: false);
            cast.Follow(frame: shown);
            if (index > 1)
            {
                bool body = shown.Corpses.Length > 0;
                Figure figure = cast.Find(subject: body ? shown.Corpses[0] : shown.Actors[0]).ShouldNotBeNull(
                        customMessage: "frame " + index);
                figure.Disposed.ShouldBeFalse();
                figures.Add(item: (figure, body));
            }
        }

        figures.Select(selector: item => item.Figure).Distinct().Count().ShouldBe(expected: 1);
        figures.Count(predicate: item => item.Body).ShouldBeGreaterThan(expected: 50);
        figures[^1].Figure.Name.ShouldBe(expected: "corpse-a");
    }

    /// <summary>
    /// A body belongs to the character that died, not to another one of the same kind beside it, and a body that nobody
    /// saw alive gets a figure of its own.
    /// </summary>
    [Fact]
    public void Follow_DeathInACrowd_TakesTheRightFigure()
    {
        AppearanceCast<Figure> cast = Cast();
        for (int index = 0; index < 4; index++)
        {
            cast.Follow(frame: Frame(elapsed: index, living: ["a", "b", "c"]));
        }

        string[] names = ["a", "b", "c"];
        Figure[] living = [.. names.Select(selector: id => cast.Find(subject: Living(id: id)).ShouldNotBeNull())];
        EquipmentProjectionFrame after = Frame(elapsed: 5, living: ["a"], bodies: ["c", "b", "stranger"]);
        cast.Follow(frame: after);
        cast.Find(subject: after.Corpses[0]).ShouldBeSameAs(expected: living[2]);
        cast.Find(subject: after.Corpses[1]).ShouldBeSameAs(expected: living[1]);
        cast.Find(subject: after.Corpses[2]).ShouldNotBeNull().Name.ShouldBe(expected: "corpse-stranger");
        after.Actors.Concat(second: after.Corpses).ShouldAllBe(elementPredicate: subject =>
                cast.Find(subject: subject) != null);
        living.ShouldAllBe(elementPredicate: figure => !figure.Disposed);
    }

    /// <summary>One figure is made in a frame, and one that nobody shows any more goes away.</summary>
    [Fact]
    public void Follow_MakesOneFigureAFrameAndDropsTheGone()
    {
        AppearanceCast<Figure> cast = Cast();
        EquipmentProjectionFrame frame = Frame(elapsed: 0, living: ["a", "b"], bodies: ["c"]);
        for (int made = 1; made <= 3; made++)
        {
            cast.Follow(frame: frame);
            frame.Actors.Concat(second: frame.Corpses).Count(predicate: subject => cast.Find(subject: subject)
                    is not null).ShouldBe(expected: made);
        }

        Figure gone = cast.Find(subject: frame.Actors[1]).ShouldNotBeNull();
        cast.Follow(frame: Frame(elapsed: 1, living: ["a"], bodies: ["c"]));
        gone.Disposed.ShouldBeTrue();
        cast.Find(subject: frame.Actors[1]).ShouldBeNull();
        Figure body = cast.Find(subject: frame.Corpses[0]).ShouldNotBeNull();
        cast.Clear();
        body.Disposed.ShouldBeTrue();
    }

    /// <summary>
    /// The player's own character has its figure after the first state, however many others the state names before it.
    /// </summary>
    [Fact]
    public void Follow_FirstState_MakesTheOwnFigure()
    {
        AppearanceCast<Figure> cast = Cast();
        EquipmentProjectionFrame frame = Frame(elapsed: 0, living: ["a", "b", "own", "c"], bodies: ["d"]);
        cast.Follow(frame: frame, own: "own");
        cast.Find(subject: frame.Actors[2]).ShouldNotBeNull().Name.ShouldBe(expected: "own");
        cast.Find(subject: frame.Actors[0]).ShouldBeNull();
        cast.Follow(frame: frame, own: "own");
        cast.Find(subject: frame.Actors[0]).ShouldNotBeNull();
    }

    /// <summary>
    /// In a crowd the caller names the order, how many figures a frame may make, and who stays. A figure that nobody
    /// shows or that is out of range goes to the retire action. A death keeps the figure also at the edge of the range.
    /// </summary>
    [Fact]
    public void Follow_Crowd_BuildsInOrderAndRetires()
    {
        var retired = new List<Figure>();
        var cast = new AppearanceCast<Figure>(create: subject => new Figure { Name = subject.Id },
                fall: (figure, corpse) => figure.Name = corpse.Id, retire: retired.Add);
        EquipmentProjectionFrame frame = Frame(elapsed: 0, living: ["a", "b", "c", "d", "e"], bodies: ["f"]);
        EquipmentProjectionSubject[] order = [frame.Corpses[0], frame.Actors[4], frame.Actors[1], frame.Actors[0]];
        cast.Follow(frame: frame, order: order, may: made => made < 3, stays: _ => true);
        Names(cast: cast, frame: frame).ShouldBe(expected: ["b", "e", "corpse-f"]);
        cast.Follow(frame: frame, order: order, may: made => made < 3, stays: _ => true);
        Names(cast: cast, frame: frame).ShouldBe(expected: ["a", "b", "e", "corpse-f"]);
        Figure dying = cast.Find(subject: frame.Actors[1]).ShouldNotBeNull();
        Figure far = cast.Find(subject: frame.Actors[4]).ShouldNotBeNull();
        Figure gone = cast.Find(subject: frame.Actors[0]).ShouldNotBeNull();
        EquipmentProjectionFrame after = Frame(elapsed: 1, living: ["c", "d", "e"], bodies: ["f", "b"]);
        cast.Follow(frame: after, order: [], may: _ => true, stays: subject => subject.Id is not "e");
        Names(cast: cast, frame: after).ShouldBe(expected: ["corpse-f", "corpse-b"]);
        cast.Find(subject: after.Corpses[1]).ShouldBeSameAs(expected: dying);
        retired.ShouldBe(expected: [gone, far], ignoreOrder: true);
        cast.Follow(frame: after, order: [], may: _ => true, stays: subject => subject.Id is not "corpse-b");
        retired[^1].ShouldBeSameAs(expected: dying);
        retired.ShouldAllBe(elementPredicate: figure => !figure.Disposed);
    }

    /// <summary>The own figure comes first, however many others there are, even when a frame makes only one.</summary>
    [Fact]
    public void Follow_Crowd_MakesTheOwnFigureFirst()
    {
        AppearanceCast<Figure> cast = Cast();
        EquipmentProjectionFrame frame = Frame(elapsed: 0,
                living: [.. Enumerable.Range(start: 0, count: 300).Select(selector: index => "a" + index), "own"]);
        cast.Follow(frame: frame, order: CrowdBudget.Order(subjects: frame.Actors, own: "own", camera: 0),
                may: made => made < 1, stays: _ => true);
        Names(cast: cast, frame: frame).ShouldBe(expected: ["own"]);
    }

    private static string[] Names(AppearanceCast<Figure> cast, EquipmentProjectionFrame frame)
    {
        return [.. frame.Actors.Concat(second: frame.Corpses).Select(selector: cast.Find).OfType<Figure>()
                .Select(selector: figure => figure.Name)];
    }

    private static AppearanceCast<Figure> Cast()
    {
        return new AppearanceCast<Figure>(create: subject => new Figure { Name = subject.Id },
                fall: (figure, corpse) => figure.Name = corpse.Id);
    }

    private static EquipmentProjectionFrame Frame(long elapsed, string[] living, string[]? bodies = null)
    {
        return new EquipmentProjectionFrame(revision: elapsed, elapsed: elapsed, origin: 0, ground: 0,
                actors: [.. living.Select(selector: Living)], corpses: [.. (bodies ?? []).Select(selector: id =>
                        new EquipmentProjectionSubject(id: "corpse-" + id, body: "CH-01", at: (0, 0), facing: 1,
                                layers: [], crowned: false, hostile: false, movement: "idle", diedAt: elapsed)
                        {
                            Survivor = id,
                        })], arrows: []);
    }

    private static EquipmentProjectionSubject Living(string id)
    {
        return new EquipmentProjectionSubject(id: id, body: "CH-01", at: (0, 0), facing: 1, layers: [],
                crowned: true, hostile: false, movement: "walk");
    }

    private sealed class Figure : IDisposable
    {
        public void Dispose()
        {
            Disposed = true;
        }

        internal required string Name { get; set; }
        internal bool Disposed { get; private set; }
    }
}
