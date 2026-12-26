using System;
using System.Linq;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the drawn time of a guest: smooth between the host's states, short behind them, never ahead.
/// </summary>
[Trait("Tier", "1")]
public sealed class AppearanceTimelineTests
{
    /// <summary>
    /// A runner at 5 u/s. The host publishes every 16 to 17 ms, or a large world every 50 ms, and the network adds a
    /// varying wait. Drawing the newest state moves the runner by nothing in one frame and by two states in the next.
    /// </summary>
    [Theory]
    [InlineData(1, 60.1, 3.0, 45)]
    [InlineData(1, 59.8, 6.0, 50)]
    [InlineData(3, 60.0, 4.0, 90)]
    [InlineData(1, 144.0, 3.0, 45)]
    public void Next_MovesEvenlyBetweenTheStates(int every, double rate, double jitter, double longest)
    {
        const double Speed = 5;
        double step = 1000 / rate;
        (double Raw, double Drawn, double Delay) worst = (0, 0, 0);
        var timeline = new AppearanceTimeline();
        (double? raw, double? drawn) = (null, null);
        for (int index = 200; index < 6000; index++)
        {
            double now = index * step;
            EquipmentProjectionFrame newest = Newest(now: now, every: every, jitter: jitter, speed: Speed);
            EquipmentProjectionFrame shown = timeline.Next(newest: newest, now: now, direct: false);
            (double before, double after) = (newest.Actors[0].At.x, shown.Actors[0].At.x);
            after.ShouldBeLessThanOrEqualTo(expected: before, customMessage: "never ahead of the host");
            shown.Elapsed.ShouldBeLessThanOrEqualTo(expected: newest.Elapsed);
            if (index > 2000 && raw is { } lastRaw && drawn is { } lastDrawn)
            {
                after.ShouldBeGreaterThanOrEqualTo(expected: lastDrawn, customMessage: "never back");
                worst = (Math.Max(val1: worst.Raw, val2: Math.Abs(value: before - lastRaw - (Speed * step))),
                        Math.Max(val1: worst.Drawn, val2: Math.Abs(value: after - lastDrawn - (Speed * step))),
                        Math.Max(val1: worst.Delay, val2: now - (after / Speed)));
            }

            (raw, drawn) = (before, after);
        }

        worst.Raw.ShouldBeGreaterThan(expected: Speed * Math.Min(val1: step, val2: 16) * 0.9,
                customMessage: "the newest state stutters by a whole frame");
        worst.Drawn.ShouldBeLessThan(expected: Speed * step * 0.15, customMessage: "the drawn state does not");
        worst.Delay.ShouldBeLessThan(expected: longest);
    }

    /// <summary>
    /// The first second of a guest is rough: it builds its world in long frames while the host stops to do the same.
    /// Now and then a single state is late. None of it may keep the guest far behind afterwards.
    /// </summary>
    [Fact]
    public void Next_ForgetsHitches()
    {
        var timeline = new AppearanceTimeline();
        double now = 0;
        double worst = 0;
        double last = 0;
        double arrived = 40;
        for (int index = 0; now < 30_000; index++)
        {
            now += index is 1 or 5 ? 450 : 16.6;
            double late = now < 1600 ? 130 : index % 200 is 0 ? 90 : 0;
            arrived = Math.Max(val1: arrived, val2: now - late);
            EquipmentProjectionFrame newest = Newest(now: arrived, every: 1, jitter: 3, speed: 5);
            EquipmentProjectionFrame shown = timeline.Next(newest: newest, now: now, direct: false);
            shown.Actors[0].At.x.ShouldBeGreaterThanOrEqualTo(expected: last);
            last = shown.Actors[0].At.x;
            worst = now > 5000 && late is 0 ? Math.Max(val1: worst, val2: now - (last / 5)) : worst;
        }

        worst.ShouldBeLessThan(expected: 60);
    }

    /// <summary>
    /// A guest that stops for seconds, or that hears nothing for seconds, gets the states of that time afterwards, 16
    /// of them in a frame. When they are read the guest is back close behind the host, and it stays there.
    /// </summary>
    [Theory]
    [InlineData(1500, true, 20_000)]
    [InlineData(3000, true, 20_000)]
    [InlineData(5000, true, 20_000)]
    [InlineData(20_000, true, 20_000)]
    [InlineData(3000, true, 500)]
    [InlineData(400, true, 20_000)]
    [InlineData(400, false, 20_000)]
    [InlineData(1500, false, 20_000)]
    [InlineData(5000, false, 20_000)]
    public void Next_CatchesUpWithTheStatesOfAStall(double stall, bool own, double start)
    {
        (double after, double worst) = Recovery(stall: stall, own: own, start: start, trickle: 0);
        after.ShouldBeLessThan(expected: (stall / 1000 * 60 / 15 * 16.6) + 150,
                customMessage: "back when the waiting states are read");
        worst.ShouldBeLessThan(expected: 60);
    }

    /// <summary>
    /// States that wait in the network can come as slowly as new ones for a while before the rest follows. The guest
    /// takes that for a held clock of the host at first, and jumps ahead when it was not.
    /// </summary>
    [Fact]
    public void Next_JumpsWhenALateBacklogArrives()
    {
        (double after, double worst) = Recovery(stall: 3000, own: false, start: 20_000, trickle: 900);
        after.ShouldBeLessThan(expected: 3500);
        worst.ShouldBeLessThan(expected: 60);
    }

    /// <summary>
    /// A network that was slow for a while is fast again. The guest waited longer because of it and forgets that wait
    /// about a second later. Else it would see everything, its own steps too, in the past for many seconds more.
    /// </summary>
    [Theory]
    [InlineData(600, 1500)]
    [InlineData(700, 5000)]
    [InlineData(700, 20_000)]
    public void Next_SlowNetworkIsFastAgain_ForgetsTheWait(double late, double lasting)
    {
        const double Start = 20_000;
        double arrived = 0;
        LongestWait(end: Start + lasting, newest: now =>
        {
            arrived = Math.Max(val1: arrived, val2: now - (now >= Start && now < Start + lasting ? late : 5));
            return arrived;
        }).ShouldBeLessThan(expected: 1200);
    }

    /// <summary>
    /// The host's clock leaps far forward and then runs as before. A second later the guest shows the present again,
    /// so a survivor who came in the leap is not missing on its screen for many seconds.
    /// </summary>
    [Fact]
    public void Next_HostClockLeapsForward_ShowsThePresentSoon()
    {
        LongestWait(end: 21_200, newest: now => now - 5 + (Math.Clamp(value: (now - 20_000) / 1200, min: 0, max: 1)
                * 29_000)).ShouldBeLessThan(expected: 1200);
    }

    /// <summary>A host draws the state it has just made.</summary>
    [Fact]
    public void Next_HostDrawsItsOwnState()
    {
        var timeline = new AppearanceTimeline();
        for (long elapsed = 0; elapsed < 200; elapsed += 16)
        {
            EquipmentProjectionFrame newest = Frame(elapsed: elapsed, x: elapsed);
            timeline.Next(newest: newest, now: elapsed, direct: true).ShouldBeSameAs(expected: newest);
        }
    }

    /// <summary>A pause of the host is held at its last state and forgotten afterwards.</summary>
    [Fact]
    public void Next_PausedHostHoldsAndGoesOn()
    {
        var timeline = new AppearanceTimeline();
        double last = 0;
        for (int index = 0; index < 400; index++)
        {
            long elapsed = index < 100 ? index * 16L : index < 200 ? 1600 : (index - 100) * 16L;
            EquipmentProjectionFrame shown = timeline.Next(newest: Frame(elapsed: elapsed, x: elapsed),
                    now: index * 16, direct: false);
            shown.Elapsed.ShouldBeLessThanOrEqualTo(expected: elapsed);
            shown.Actors[0].At.x.ShouldBeGreaterThanOrEqualTo(expected: last);
            last = shown.Actors[0].At.x;
        }

        (299 * 16 - last).ShouldBeLessThan(expected: 40, customMessage: "caught up after the pause");
    }

    /// <summary>Only places move between two states; an arrow that ended flies to its end.</summary>
    [Fact]
    public void Next_KeepsTheStateBeforeAndPlacesOnlyMovement()
    {
        EquipmentProjectionArrow[] flying = [Arrow(id: 1, x: 100), Arrow(id: 2, x: 0), Arrow(id: 3, x: 50)];
        EquipmentProjectionArrow[] left = [Arrow(id: 1, x: 2100)];
        var end = new EquipmentProjectionImpact(id: 2, at: (1000, 0), velocity: (20, 0), kind: "Terrain",
                target: "ground", time: 1050);
        EquipmentProjectionFrame before = Frame(elapsed: 1000, x: 0, arrows: flying);
        EquipmentProjectionFrame after = Frame(elapsed: 1100, x: 400, movement: "faster", far: 9000, arrows: left,
                impacts: [end]);
        EquipmentProjectionFrame shown = Settled(before: before, after: after, elapsed: 1075);

        shown.Elapsed.ShouldBeInRange(from: 1070, to: 1080);
        double share = (shown.Actors[0].At.x) / 400;
        share.ShouldBeInRange(from: 0.70, to: 0.81);
        shown.Actors[0].Movement.ShouldBe(expected: "walk", customMessage: "a pose starts with its own state");
        shown.Actors[1].At.x.ShouldBe(expected: 0, customMessage: "a leap is not a movement");
        shown.Arrows.Select(selector: arrow => arrow.At.x).ShouldBe(expected: [100 + (2000 * share), 1000, 50],
                tolerance: 0.001);
    }

    /// <summary>
    /// A spit is placed between two states like an arrow, and one that ended flies on to its impact. Both stay
    /// a spit, and the arrow beside them stays an arrow.
    /// </summary>
    [Fact]
    public void Next_FlyingSpit_KeepsItsType()
    {
        EquipmentProjectionArrow[] flying = [Arrow(id: 1, x: 100) with { Type = "Spit" }, Arrow(id: 2, x: 0) with
        { Type = "Spit" }, Arrow(id: 3, x: 100)];
        EquipmentProjectionArrow[] left = [Arrow(id: 1, x: 2100) with { Type = "Spit" }, Arrow(id: 3, x: 2100)];
        var end = new EquipmentProjectionImpact(id: 2, at: (1000, 0), velocity: (20, 0), kind: "Terrain",
                target: "ground", time: 1090)
        {
            Type = "Spit",
        };
        EquipmentProjectionFrame shown = Settled(before: Frame(elapsed: 1000, x: 0, arrows: flying),
                after: Frame(elapsed: 1100, x: 400, arrows: left, impacts: [end]), elapsed: 1050);
        shown.Arrows.Select(selector: arrow => arrow.Type).ShouldBe(expected: ["Spit", "Spit", "Arrow"]);
        shown.Arrows[0].At.ShouldBe(expected: shown.Arrows[2].At);
        shown.Arrows[0].At.x.ShouldBeInRange(from: 900, to: 1300);
        shown.Arrows[1].At.x.ShouldBeInRange(from: 450, to: 700);
    }

    /// <summary>
    /// When many characters are gone in one state, every row after the first gap has another index. Those that stay are
    /// still between their two places, and those that are gone stand where they were last.
    /// </summary>
    [Fact]
    public void Next_ManyDeathsInOneState_KeepsEveryPlace()
    {
        EquipmentProjectionFrame shown = Settled(before: Crowd(elapsed: 1000, moved: 0, gaps: false),
                after: Crowd(elapsed: 1100, moved: 400, gaps: true), elapsed: 1050);
        double share = shown.Actors[0].At.x / 400;
        share.ShouldBeInRange(from: 0.45, to: 0.6);
        shown.Actors.Length.ShouldBe(expected: 300);
        for (int index = 0; index < 300; index++)
        {
            shown.Actors[index].Id.ShouldBe(expected: "zombie-" + index);
            shown.Actors[index].At.x.ShouldBe(expected: (index * 1000) + (index % 7 == 6 ? 0 : 400 * share),
                    tolerance: 0.001, customMessage: "zombie-" + index);
        }
    }

    /// <summary>The name of a player goes with the figure, also while a guest draws the figure in the past.</summary>
    [Fact]
    public void Trail_FigureBehindItsActor_TakesTheNameAlong()
    {
        EquipmentProjectionFrame shown = Settled(before: Frame(elapsed: 1000, x: 0),
                after: Frame(elapsed: 1100, x: 400), elapsed: 1050);
        double at = shown.Actors[0].At.x;
        at.ShouldBeInRange(from: 190, to: 230);
        FoundationPresentation.Trail(drawn: shown, participant: Player(binding: "a", position: 400))
                .ShouldBe(expected: at - 400, tolerance: 0.001);
        FoundationPresentation.Trail(drawn: shown, participant: Player(binding: "dead", position: 400))
                .ShouldBe(expected: 0, customMessage: "no figure to follow");
        FoundationPresentation.Trail(drawn: null, participant: Player(binding: "a", position: 400))
                .ShouldBe(expected: 0, customMessage: "nothing drawn yet");
        var moved = new EquipmentProjectionFrame(revision: 1, elapsed: 1, origin: 5000, ground: 0,
                actors: shown.Actors, corpses: [], arrows: []);
        FoundationPresentation.Trail(drawn: moved, participant: Player(binding: "a", position: -5000))
                .ShouldBe(expected: at, tolerance: 0.001, customMessage: "places of actors start at the origin");
    }

    /// <summary>Runs a paused pair of states until the drawn time is at the moment.</summary>
    private static EquipmentProjectionFrame Settled(EquipmentProjectionFrame before, EquipmentProjectionFrame after,
            long elapsed)
    {
        var timeline = new AppearanceTimeline();
        _ = timeline.Next(newest: before, now: 0, direct: false);
        EquipmentProjectionFrame shown = before;
        for (int guard = 0; guard < 200 && shown.Elapsed < elapsed; guard++)
        {
            shown = timeline.Next(newest: after, now: (guard + 1) * 4, direct: false);
        }

        return shown;
    }

    /// <summary>
    /// Plays 25 seconds after a stall of the guest itself or of the network, in which the drawn time never goes back.
    /// Gets how long after the end of the stall the guest was last far behind, and the longest delay of the last ten
    /// seconds. In the trickle after the stall only one state comes in a frame.
    /// </summary>
    private static (double After, double Worst) Recovery(double stall, bool own, double start, double trickle)
    {
        const double Step = 16.6;
        var timeline = new AppearanceTimeline();
        (double now, double end, double last) = (0, start + stall, 0);
        (double after, double worst) = (0, 0);
        long read = 0;
        while (now < end + 25_000)
        {
            now += own && now < start && now + Step >= start ? stall + Step : Step;
            int most = !own && now >= start && now < end ? 0 : now >= end && now < end + trickle ? 1 : 16;
            read = Math.Min(val1: (long)((now - 5) * 60 / 1000), val2: read + most);
            long elapsed = read * 1000 / 60;
            EquipmentProjectionFrame shown = timeline.Next(newest: Frame(elapsed: elapsed, x: elapsed), now: now,
                    direct: false);
            shown.Actors[0].At.x.ShouldBeGreaterThanOrEqualTo(expected: last);
            last = shown.Actors[0].At.x;
            after = now >= end && now - last > 100 ? now - end : after;
            worst = now > end + 15_000 ? Math.Max(val1: worst, val2: now - last) : worst;
        }

        return (after, worst);
    }

    /// <summary>Gets the newest state that has arrived at a guest whose clock is 40 ms ahead of the host's.</summary>
    private static EquipmentProjectionFrame Newest(double now, int every, double jitter, double speed)
    {
        const double HostStep = 1000 / 60.0;
        for (int index = (int)(now / HostStep / every) + 1; ; index--)
        {
            double sent = index * every * HostStep;
            if (sent + 1 + (jitter * (((index * 7) % 5) / 4.0)) <= now)
            {
                return Frame(elapsed: (long)sent, x: (long)sent * speed);
            }
        }
    }

    /// <summary>
    /// Gets how long after <paramref name="end"/> a guest was still more than 100 ms behind the newest state. What it
    /// draws never goes back.
    /// </summary>
    private static double LongestWait(double end, Func<double, double> newest)
    {
        const double Step = 16.6;
        var timeline = new AppearanceTimeline();
        (double last, double wait) = (0, 0);
        for (double now = Step; now < end + 20_000; now += Step)
        {
            long elapsed = (long)(newest(arg: now) * 60 / 1000) * 1000 / 60;
            double shown = timeline.Next(newest: Frame(elapsed: elapsed, x: elapsed), now: now, direct: false)
                    .Actors[0].At.x;
            shown.ShouldBeGreaterThanOrEqualTo(expected: last, customMessage: "never back");
            last = shown;
            wait = now >= end && elapsed - last > 100 ? now - end : wait;
        }

        return wait;
    }

    private static EquipmentProjectionFrame Frame(long elapsed, double x, string movement = "walk", double far = 0,
            EquipmentProjectionArrow[]? arrows = null, EquipmentProjectionImpact[]? impacts = null)
    {
        return new EquipmentProjectionFrame(revision: elapsed, elapsed: elapsed, origin: 0, ground: 0,
                actors: [Subject(id: "a", x: x, movement: movement), Subject(id: "b", x: far, movement: movement)],
                corpses: [], arrows: [.. arrows ?? []], impacts: [.. impacts ?? []]);
    }

    /// <summary>Gets 300 characters, or those that are left when every seventh is gone.</summary>
    private static EquipmentProjectionFrame Crowd(long elapsed, double moved, bool gaps)
    {
        return new EquipmentProjectionFrame(revision: elapsed, elapsed: elapsed, origin: 0, ground: 0,
                actors: [.. Enumerable.Range(start: 0, count: 300).Where(predicate: index => !gaps || index % 7 != 6)
                        .Select(selector: index => Subject(id: "zombie-" + index, x: (index * 1000) + moved,
                                movement: "walk"))], corpses: [], arrows: []);
    }

    private static EquipmentProjectionSubject Subject(string id, double x, string movement)
    {
        return new EquipmentProjectionSubject(id: id, body: "CH-01", at: (x, 0), facing: 1, layers: [],
                crowned: true, hostile: false, movement: movement)
        {
            Binding = id,
        };
    }

    private static FoundationParticipantState Player(string binding, long position)
    {
        return new FoundationParticipantState(bindingId: binding, label: "Player", slot: 1, ready: true,
                actor: new FoundationActorState(sessionId: "s", playerId: "player", actorId: "actor",
                        positionSubunits: position, facing: 1, elapsedMilliseconds: 0));
    }

    private static EquipmentProjectionArrow Arrow(long id, double x)
    {
        return new EquipmentProjectionArrow(id: id, at: (x, 0), velocity: (20, 0));
    }
}
