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
        RallyPrompt prompt = Prompt();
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

    /// <summary>Each state of the contract has its line, at most one reason, and sends only when it says so.</summary>
    [Fact]
    public void Offer_EachState_HasItsLine()
    {
        (string name, RallyOfferView offer, string action, string? reason, bool sends)[] lines =
        [
            ("ready", Side(), "E: Send squad · 25 money", null, true),
            ("no target", Side(next: null, send: "NoTarget"), "Send squad · 25 money",
                "No known portal on this side.", false),
            ("seven ready", Side(ready: 7, send: "NotEnoughReady"), "Send squad · 25 money",
                "Only 7 of 8 warriors are ready.", false),
            ("one ready", Side(ready: 1, send: "NotEnoughReady"), "Send squad · 25 money",
                "Only 1 of 8 warriors is ready.", false),
            ("nobody ready", Side(ready: 0, send: "NotEnoughReady"), "Send squad · 25 money",
                "No warriors are ready. A squad needs 8.", false),
            ("too little money", Side(money: 24, send: "InsufficientMoney"), "Send squad · 25 money",
                "Need 25 carried money; you carry 24.", false),
            ("out", Away(), "E: Recall squad · free", null, true),
            ("five return", Back(count: 5), "Returning · 5 warriors on the way", null, false),
            ("one returns", Back(count: 1), "Returning · 1 warrior on the way", null, false),
        ];
        foreach ((string name, RallyOfferView offer, string action, string? reason, bool sends) in lines)
        {
            RallyView view = View(offer: offer);
            (view.Action, view.Reason, view.CanPress).ShouldBe(expected: (action, reason, sends), customMessage: name);
            (view.ReasonId is null).ShouldBe(expected: reason is null, customMessage: name);
            RallyPrompt prompt = Prompt();
            prompt.Observe(offer: offer, now: 0);
            (prompt.Press(now: 0) is not null).ShouldBe(expected: sends, customMessage: name);
        }

        View(offer: Side()).Title.ShouldBe(expected: "Rally point (left)");
        View(offer: Side() with { Row = Side().Row with { Side = "Right" } }).Title
                .ShouldBe(expected: "Rally point (right)");
        (View(offer: Side()).Portal, View(offer: Away()).Portal, View(offer: Back(count: 5)).Portal).ShouldBe(expected:
                ("Next: Portal 1 (left)", "Target: Portal 1 (left)", "Next: Portal 2 (left)"));
    }

    /// <summary>Exactly the squad size and exactly the price are enough, and one less gives its reason.</summary>
    [Fact]
    public void Offer_AtTheLimits_IsUsable()
    {
        View(offer: Side(ready: 8, money: 25)).CanPress.ShouldBeTrue();
        (int ready, long money, string status)[] less = [(7, 25, "NotEnoughReady"), (8, 24, "InsufficientMoney")];
        foreach ((int ready, long money, string status) in less)
        {
            foreach (string answer in new[] { status, "Accepted" })
            {
                View(offer: Side(ready: ready, money: money, send: answer)).CanPress.ShouldBeFalse(
                        customMessage: status + " " + answer);
            }
        }
    }

    /// <summary>One reason shows at a time: the target, then the ready warriors, then the money.</summary>
    [Fact]
    public void Reason_ManyAtOnce_ShowsTargetThenReadyThenMoney()
    {
        View(offer: Side(next: null, ready: 3, money: 0, send: "NoTarget")).ReasonId
                .ShouldBe(expected: "campaign.rally.blocked.target");
        View(offer: Side(ready: 3, money: 0, send: "NotEnoughReady")).ReasonId
                .ShouldBe(expected: "campaign.rally.blocked.ready");
        View(offer: Side(money: 0, send: "InsufficientMoney")).ReasonId.ShouldBe(expected: "camp.money.need");
    }

    /// <summary>
    /// Every status has its own text, and one that this client does not know has the general one. A number that does
    /// not explain the status is never shown as its reason.
    /// </summary>
    [Fact]
    public void Reason_EachStatus_HasItsText()
    {
        (string kind, string status, RallyOfferView offer, string text)[] rows =
        [
            ("camp-assault", "SquadReturning", Back(count: 2), "The last squad is still returning."),
            ("camp-recall", "SquadReturning", Back(count: 2), "The squad is already returning."),
            ("camp-assault", "SquadOut", Away(), "A squad is already out on this side."),
            ("camp-assault", "NoTarget", Side(next: null), "No known portal on this side."),
            ("camp-assault", "NotEnoughReady", Side(ready: 1), "Only 1 of 8 warriors is ready."),
            ("camp-assault", "NotEnoughReady", Side(ready: 0), "No warriors are ready. A squad needs 8."),
            ("camp-assault", "NotEnoughReady", Side(ready: 9), "The offer changed."),
            ("camp-assault", "InsufficientMoney", Side(money: 0), "Need 25 carried money; you carry 0."),
            ("camp-assault", "InsufficientMoney", Side(money: 30), "The offer changed."),
            ("camp-assault", "StaleQuote", Side(), "The offer changed."),
            ("camp-assault", "OutOfReach", Side(), "You are out of reach."),
            ("camp-recall", "OutOfReach", Away(), "You are out of reach."),
            ("camp-assault", "Unheard", Side(), "The rally point is unavailable."),
        ];
        foreach ((string kind, string status, RallyOfferView offer, string text) in rows)
        {
            RallyText.Reason(copy: _english.Value, kind: kind, status: status, offer: offer).text
                    .ShouldBe(expected: text, customMessage: kind + " " + status);
        }

        View(offer: Side(send: "Unheard")).ReasonId.ShouldBe(expected: "campaign.rally.blocked.unavailable");
    }

    /// <summary>
    /// A side without a portal and one whose next portal is unexplored read the same. The host sends no target for
    /// both, and the prompt adds nothing.
    /// </summary>
    [Fact]
    public void Target_UnknownOrNone_ReadsTheSame()
    {
        RallyView view = View(offer: Side(next: null, send: "NoTarget"));
        (view.Portal, view.Action, view.Reason).ShouldBe(expected: ("Next: no known portal", "Send squad · 25 money",
                "No known portal on this side."));

        FoundationSession unexplored = RallyOrderTests.Ready(known: false);
        FoundationSession destroyed = RallyOrderTests.Ready();
        CampOrderTests.Seed(session: destroyed, edit: root =>
        {
            foreach (JsonNode? portal in CampaignRootTests.Rows(root: root, name: "Portals"))
            {
                if (portal.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>().StartsWith(value: "left.",
                        comparisonType: StringComparison.Ordinal))
                {
                    portal["Health"] = 0;
                    portal["DestroyedAt"] = 0;
                }
            }

            foreach (JsonNode? portal in CampSeamTests.Rows(root: root, section: "Territory", name: "Portals"))
            {
                if (portal.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>().StartsWith(value: "left.",
                        comparisonType: StringComparison.Ordinal))
                {
                    portal["Active"] = false;
                }
            }
        });
        Prompted(session: unexplored).ShouldBe(expected: Prompted(session: destroyed));
        Prompted(session: unexplored).Reason.ShouldBe(expected: "No known portal on this side.");
    }

    /// <summary>A squad on its way home blocks the side, even when a full new squad is ready.</summary>
    [Fact]
    public void Returning_WithOthersReady_OffersNoSend()
    {
        RallyOfferView offer = Back(count: 5) with { Send = "SquadReturning" };
        offer = offer with { Row = offer.Row with { Ready = 9, Stationed = 9 } };
        RallyView view = View(offer: offer);
        (view.Action, view.Reason, view.CanPress).ShouldBe(expected:
                ("Returning · 5 warriors on the way", null, false));
        View(offer: offer with { Send = "Accepted", Recall = "Accepted" }).CanPress.ShouldBeFalse();
    }

    /// <summary>The planned squad names unarmed warriors only when there are some, and it is empty without anybody.
    /// </summary>
    [Fact]
    public void Squad_Lines_ShowUnarmedOnlyAboveZero()
    {
        View(offer: Side()).Squad.ShouldBe(expected: "Squad: 4 melee · 4 archers");
        View(offer: Mix(melee: 4, archers: 2, unarmed: 2)).Squad.ShouldBe(
                expected: "Squad: 4 melee · 2 archers · 2 unarmed");
        View(offer: Mix(melee: 0, archers: 0, unarmed: 0)).Squad.ShouldBe(expected: "Squad: 0 melee · 0 archers");
    }

    /// <summary>Counts of zero and one have their forms.</summary>
    [Fact]
    public void Counts_ZeroAndOne_UseTheirForms()
    {
        View(offer: Side(ready: 0)).Counts.ShouldBe(expected: "Stationed 8 · Ready 0");
        RallyOfferView one = Away() with { Row = Away().Row with { Out = 1, Stationed = 0, Ready = 1 } };
        (View(offer: Away()).Squad, View(offer: one).Squad, View(offer: one).Counts).ShouldBe(expected:
                ("Squad out: 8 warriors", "Squad out: 1 warrior", "Stationed 0 · Ready 1"));
        View(offer: Back(count: 0)).Action.ShouldBe(expected: "Returning · 0 warriors on the way");
    }

    /// <summary>
    /// The host answers a recall without a squad with SquadReturning. The public state says that there is none, so the
    /// normal line shows.
    /// </summary>
    [Fact]
    public void Recall_RowWithoutOrder_IsNoSquad()
    {
        RallyOfferView offer = Side();
        offer.Recall.ShouldBe(expected: "SquadReturning");
        (View(offer: offer).Action, View(offer: offer).CanPress).ShouldBe(expected:
                ("E: Send squad · 25 money", true));
    }

    /// <summary>
    /// The public row and the private answers come in different messages. Until they agree the line shows its offer
    /// without the key and without a reason.
    /// </summary>
    [Fact]
    public void Offer_RowsDisagree_SendsNothing()
    {
        (string name, RallyOfferView offer, string action)[] rows =
        [
            ("seven ready, accepted", Side(ready: 7), "Send squad · 25 money"),
            ("no target, accepted", Side(next: null), "Send squad · 25 money"),
            ("little money, accepted", Side(money: 24), "Send squad · 25 money"),
            ("eight ready, refused", Side(send: "NotEnoughReady"), "Send squad · 25 money"),
            ("enough money, refused", Side(send: "InsufficientMoney"), "Send squad · 25 money"),
            ("no squad, still out", Side(send: "SquadOut"), "Send squad · 25 money"),
            ("squad out, send accepted", Away() with { Send = "Accepted", Recall = "SquadReturning" },
                "Recall squad · free"),
            ("squad out without an order", Away() with { Row = Away().Row with { Order = null } },
                "Recall squad · free"),
        ];
        foreach ((string name, RallyOfferView offer, string action) in rows)
        {
            RallyView view = View(offer: offer);
            (view.Action, view.Reason, view.CanPress).ShouldBe(expected: (action, null, false), customMessage: name);
            RallyPrompt prompt = Prompt();
            prompt.Observe(offer: offer, now: 0);
            prompt.Press(now: 0).ShouldBeNull(customMessage: name);
        }
    }

    private const string Owner = SurvivorsMeleeTests.Owner;
    private const long Epoch = 4;

    /// <summary>The roster of a plain run; no rule here reads it.</summary>
    private static readonly Lazy<FoundationSnapshot> _roster = new(valueFactory: () => SurvivorsMeleeTests.Start()
            .ReadRunPublic().ShouldNotBeNull().roster);

    private static readonly Lazy<FoundationCampCopy> _english = new(valueFactory: CampTabTests.English);

    private static RallyPrompt Prompt()
    {
        return new RallyPrompt(copy: _english.Value);
    }

    private static RallyView View(RallyOfferView offer)
    {
        return RallyText.View(copy: _english.Value, offer: offer);
    }

    /// <summary>The left side with a full squad at home, a known portal and enough money, or with a change.</summary>
    private static RallyOfferView Side(int ready = 8, long money = 25, string? next = "left.portal.1",
            string send = "Accepted")
    {
        return new RallyOfferView
        {
            Row = new RallyRow
            {
                Id = "left.rally",
                Side = "Left",
                X = -9000,
                Stationed = 8,
                Ready = ready,
                Needed = 8,
                Melee = 4,
                Archers = 4,
                Next = next,
                State = "None",
            },
            Price = 25,
            Send = send,
            Recall = "SquadReturning",
            Money = money,
        };
    }

    /// <summary>The left side with a squad of eight on its way to the first portal and nobody at home.</summary>
    private static RallyOfferView Away(string order = "assault.left.1")
    {
        RallyOfferView side = Side(money: 0, send: "SquadOut");
        return side with
        {
            Recall = "Accepted",
            Row = side.Row with
            {
                State = "Out",
                Stationed = 0,
                Ready = 0,
                Melee = 0,
                Archers = 0,
                Order = order,
                Target = "left.portal.1",
                Out = 8,
            },
        };
    }

    /// <summary>The left side whose squad comes back from the first portal.</summary>
    private static RallyOfferView Back(int count)
    {
        RallyOfferView away = Away();
        return away with
        {
            Send = "SquadReturning",
            Recall = "SquadReturning",
            Row = away.Row with { State = "Returning", Out = 0, OnTheWay = count, Next = "left.portal.2" },
        };
    }

    private static RallyOfferView Mix(int melee, int archers, int unarmed)
    {
        RallyOfferView side = Side();
        return side with { Row = side.Row with { Melee = melee, Archers = archers, Unarmed = unarmed } };
    }

    /// <summary>Gets the prompt of the left rally from the public row and the answers of a real session.</summary>
    private static RallyView Prompted(FoundationSession session)
    {
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        var read = CampaignWorld.Read(readback: new FoundationRunReadback(roster: _roster.Value,
                world: world, views: [], feedback: null), binding: "local");
        return View(offer: new RallyOfferView
        {
            Row = read.Rallies.Single(predicate: row => row.Side is "Left"),
            Price = RallyOrderTests.Offer(session: session).Price,
            Send = RallyOrderTests.Offer(session: session).Status.ToString(),
            Recall = "SquadReturning",
            Money = 25,
        });
    }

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
