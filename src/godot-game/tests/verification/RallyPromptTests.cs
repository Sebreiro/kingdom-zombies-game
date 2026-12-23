using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Command = KingdomZombies.Foundation.InputWorkspaceCommand;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves which target E uses near a rally, what the prompt says about the squad, and that one press sends exactly the
/// command that the prompt shows (AC-37, AC-38, AC-43, AC-52, E145, E146).
/// </summary>
[Trait("Tier", "1")]
public sealed class RallyPromptTests
{
    /// <summary>
    /// Tracer: in a real solo run with a known portal, eight ready warriors and 25 carried money, one press at the
    /// banner sends the shown squad for the shown price.
    /// </summary>
    [Fact]
    public void RallyTracer_PressAtTheBanner_StartsOneOrder()
    {
        (FoundationCoordinator solo, long epoch) = AtTheBanner();
        var prompt = new RallyPrompt();
        RallyOfferView offer = Offer(coordinator: solo, epoch: epoch).ShouldNotBeNull();
        (offer.Row.Ready, offer.Money, offer.Row.State).ShouldBe(expected: (8, 25L, "None"));
        prompt.Observe(offer: offer, now: 0);
        CampWindowTerms terms = prompt.Press(now: 0).ShouldNotBeNull();
        terms.Kind.ShouldBe(expected: "camp-assault");
        terms.Request.GetRawText().ShouldBe(
                expected: """{"Rally":"left.rally","Price":25,"Target":"left.portal.1"}""");
        solo.SubmitRunAction(kind: terms.Kind, request: terms.Request).ShouldNotBeNull().status
                .ShouldBe(expected: "Accepted");
        solo.Update(elapsedMilliseconds: 0);
        RallyOfferView sent = Offer(coordinator: solo, epoch: epoch).ShouldNotBeNull();
        (sent.Row.State, sent.Row.Out, sent.Row.Target, sent.Money).ShouldBe(
                expected: ("Out", 8, "left.portal.1", 0L));
        sent.CanRecall.ShouldBeTrue();
    }

    /// <summary>
    /// E145: of a rally and a site the nearer one wins, and at the same distance the smaller ID, whatever the order of
    /// the rows. At the main building neither wins.
    /// </summary>
    [Fact]
    public void Phase08_E145_RallyAndSiteAtTheSameDistance_SmallerIdWins()
    {
        foreach (bool reversed in new[] { false, true })
        {
            Winner(readback: Near(rally: -9000, site: -10_000, actor: -9500, reversed: reversed))
                    .ShouldBe(expected: "left.rally");
            Winner(readback: Near(rally: -9000, site: -10_000, actor: -9501, reversed: reversed)).ShouldBeNull();
            Winner(readback: Near(rally: -9000, site: -10_000, actor: -9499, reversed: reversed))
                    .ShouldBe(expected: "left.rally");
            Winner(readback: Near(rally: -9000, site: -10_000, actor: -9500, reversed: reversed, tower: "a.tower"))
                    .ShouldBeNull();
            Winner(readback: Near(rally: -9000, site: -10_000, actor: -9499, reversed: reversed, tower: "a.tower"))
                    .ShouldBe(expected: "left.rally");
            Winner(readback: Near(rally: -9000, site: -10_000, actor: -9000, reversed: reversed, main: true))
                    .ShouldBeNull();
        }
    }

    /// <summary>E146: without a rally in reach, a scope, a survivor or a readable row nobody gets the key.</summary>
    [Fact]
    public void Phase08_E146_NothingInReach_GivesNoWinner()
    {
        FoundationRunReadback near = Near(rally: -9000, site: -10_000, actor: -9000);
        Winner(readback: near).ShouldBe(expected: "left.rally");
        RallyReach.Winner(readback: null, epoch: Epoch, survivor: Owner).ShouldBeNull();
        RallyReach.Winner(readback: near, epoch: Epoch + 1, survivor: Owner).ShouldBeNull();
        RallyReach.Winner(readback: near, epoch: 0, survivor: null).ShouldBeNull(customMessage: "spectator");
        RallyReach.Winner(readback: near, epoch: Epoch, survivor: null).ShouldBeNull(customMessage: "nobody");
        RallyReach.Winner(readback: near, epoch: Epoch, survivor: "survivor-99").ShouldBeNull(customMessage: "gone");
        Winner(readback: Near(rally: null, site: -10_000, actor: -9000)).ShouldBeNull(customMessage: "no public row");
        Winner(readback: Near(rally: -9000, site: -10_000, actor: -9000, offered: false)).ShouldBeNull(
                customMessage: "out of reach");
        Winner(readback: new FoundationRunReadback(roster: near.Roster, world: near.World,
                views: near.Views.Remove(key: Model.CampScope), feedback: null))
                .ShouldBeNull(customMessage: "no scope");
        foreach (string rows in new[] { """[{"Id":"left.rally","X":"x"}]""", """[{"X":1}]""", "3" })
        {
            Winner(readback: Changed(readback: near, change: world => world["Rallies"] = JsonNode.Parse(json: rows)))
                    .ShouldBeNull(customMessage: rows);
        }
    }

    /// <summary>
    /// A rally that wins takes the hint and the key from the site. A nearer site keeps both, and an open site panel
    /// stays as it is.
    /// </summary>
    [Fact]
    public void Signal_RallyWins_SilencesTheSite()
    {
        Model rally = Camp(readback: Near(rally: -9000, site: -10_000, actor: -9000));
        rally.Current.ShouldNotBeNull().Rally.ShouldBe(expected: "left.rally");
        rally.Sites.ShouldBe(expected: ["left.tower.1", "z.tower"]);
        rally.ReachId.ShouldBeNull();
        rally.DecideSite(command: Command.Interact, workspaceOpen: false)
                .ShouldBe(expected: CampWindowSiteRoute.None);

        Model site = Camp(readback: Near(rally: -9000, site: -10_000, actor: -9900));
        site.Current.ShouldNotBeNull().Rally.ShouldBeNull();
        site.ReachId.ShouldBe(expected: Model.SiteHintCopy);
        site.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: CampWindowSiteRoute.Open);
        site.SiteState.ShowSite(epoch: Epoch).ShouldBeTrue();
        _ = site.Observe(signal: Signal(readback: Near(rally: -9000, site: -10_000, actor: -9000)), epoch: Epoch,
                connected: true);
        site.DecideSite(command: Command.Interact, workspaceOpen: false)
                .ShouldBe(expected: CampWindowSiteRoute.Consume);
    }

    private const string Owner = SurvivorsMeleeTests.Owner;
    private const long Epoch = 4;

    /// <summary>The roster of a plain run; no rule here reads it.</summary>
    private static readonly Lazy<FoundationSnapshot> _roster = new(valueFactory: () => SurvivorsMeleeTests.Start()
            .ReadRunPublic().ShouldNotBeNull().roster);

    /// <summary>
    /// Starts a solo run as a player does, gives the left side eight warriors, makes the map known and puts the player
    /// with 25 money at the left rally.
    /// </summary>
    private static (FoundationCoordinator solo, long epoch) AtTheBanner()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, read: SurvivorsLoadTests.Resource);
        solo.Update(elapsedMilliseconds: 0);
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: solo);
        CampRecruitTests.Grow(session: session, count: 1, role: session.Definitions.InitialRole);
        long rally = RallyOrderTests.Offer(session: session).X;
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: Owner, x: CampOrderTests.Relative(session: session, x: rally));
            string[] warriors = RallyOrderTests.Ids(first: 2, count: 8);
            foreach (string id in warriors)
            {
                CampSafetyTests.Move(root: root, id: id, x: CampOrderTests.Relative(session: session, x: rally));
                CampSafetyTests.Survivor(root: root, id: id)["Role"] = "melee-warrior";
            }

            JsonObject campaign = CampaignRootTests.Section(root: root);
            campaign["Warriors"] = new JsonArray(items: [.. warriors.Select(selector: id => new JsonObject
            {
                ["SurvivorId"] = id,
                ["Side"] = (int)SiteSide.Left,
            })]);
            campaign["Explored"] = JsonNode.Parse(json: """[{"From":-120000,"To":120000}]""");
        });
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 0);
        return (solo, solo.LocalRunControl.ShouldNotBeNull().generation);
    }

    /// <summary>Reads the offer of the rally that E uses, as the panel does.</summary>
    private static RallyOfferView? Offer(FoundationCoordinator coordinator, long epoch)
    {
        FoundationRunReadback readback = coordinator.ReadRunRender().ShouldNotBeNull();
        string? survivor = coordinator.LocalRunControl?.survivorId;
        return RallyOfferView.Read(world: CampaignWorld.Read(readback: readback, binding: coordinator.BindingId),
                readback: readback, epoch: epoch, survivor: survivor, rally: RallyReach.Winner(readback: readback,
                        epoch: epoch, survivor: survivor));
    }

    private static string? Winner(FoundationRunReadback readback)
    {
        return RallyReach.Winner(readback: readback, epoch: Epoch, survivor: Owner);
    }

    private static CampWindowSignal? Signal(FoundationRunReadback readback)
    {
        return Model.Read(readback: readback, epoch: Epoch, survivor: Owner);
    }

    /// <summary>Lets the camp window see one frame of a player away from the main building.</summary>
    private static Model Camp(FoundationRunReadback readback)
    {
        var model = new Model();
        _ = model.Observe(signal: Signal(readback: readback), epoch: Epoch, connected: true);
        _ = model.SiteState.ObserveSites(sites: FoundationCampSites.InReach(readback: readback, epoch: Epoch,
                survivor: Owner), cleared: false, epoch: Epoch, connected: true);
        return model;
    }

    /// <summary>
    /// Builds a world with the left rally, a tower and the own survivor, and a camp scope that has rows for both. The
    /// second rally stands far away and comes first or last.
    /// </summary>
    private static FoundationRunReadback Near(long? rally, long site, long actor, bool reversed = false,
            string tower = "left.tower.1", bool main = false, bool offered = true)
    {
        object[] rallies = [new { Id = "right.rally", X = 90_000 }, .. rally is { } x
                ? new object[] { new { Id = "left.rally", X = x } } : []];
        object[] sites = [Tower(id: "z.tower", x: site - 1000), Tower(id: tower, x: site)];
        object[] rows =
        [
            new { Kind = "camp-build", TargetId = "z.tower", Price = 20, Status = "Accepted" },
            new { Kind = "camp-build", TargetId = tower, Price = 20, Status = "Accepted" },
            .. offered ? new object[]
            {
                new { Kind = "camp-assault", TargetId = "left.rally", Price = 25, Status = "NoTarget" },
                new { Kind = "camp-recall", TargetId = "left.rally", Price = 0, Status = "SquadReturning" },
            } : [],
        ];
        if (reversed)
        {
            Array.Reverse(array: rallies);
            Array.Reverse(array: sites);
            Array.Reverse(array: rows);
        }

        var scope = new FoundationRunView(revision: 1, epoch: Epoch, token: 0,
                header: JsonSerializer.SerializeToElement(value: new { AtMainBuilding = main }),
                rows: [.. rows.Select(selector: row => JsonSerializer.SerializeToElement(value: row))]);
        return new FoundationRunReadback(roster: _roster.Value, world: JsonSerializer.SerializeToElement(value: new
        {
            Ground = 0L,
            Actors = new[] { new { Id = Owner, X = actor, Y = 0 } },
            Sites = sites,
            Rallies = rallies,
        }), views: ImmutableDictionary<string, FoundationRunView>.Empty.Add(key: Model.CampScope, value: scope),
                feedback: null);
    }

    private static object Tower(string id, long x)
    {
        return new
        {
            Id = id,
            Kind = "Tower",
            Side = "Left",
            X = x,
            Tier = 0,
            State = "Unbuilt",
            Health = (double?)null,
            Maximum = (double?)null,
            Order = (string?)null,
            OrderTier = (int?)null,
            WorkDone = (double?)null,
            WorkTotal = (double?)null,
            Workers = 0,
            Waiting = (string?)null,
        };
    }

    private static FoundationRunReadback Changed(FoundationRunReadback readback, Action<JsonObject> change)
    {
        JsonObject world = JsonNode.Parse(json: readback.World.ShouldNotBeNull().GetRawText()).ShouldNotBeNull()
                .AsObject();
        change(obj: world);
        return new FoundationRunReadback(roster: readback.Roster, world: JsonSerializer.SerializeToElement(
                value: world), views: readback.Views, feedback: null);
    }
}
